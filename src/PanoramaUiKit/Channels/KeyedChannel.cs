using CounterStrikeSharp.API.Core;
using PanoramaManager;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Channels;

/// <summary>What a keyed slot is told to show. <see cref="Seconds"/> is how long it stays up; zero or less, until hidden.</summary>
internal abstract record KeyedContent(float Seconds, UiContent Extras);

/// <summary>
/// Keyed slots on one layout, per viewer: the hint (a stack per edge) and status (one row) contracts. Each group is a
/// fixed pool of panels authored hidden; its entries fill it in the order they came, so slot n always holds the n-th.
///
/// A Show with a key that is up rewrites that entry where it is: the caller can push it every tick, and the client
/// state only sends what changed. A new key goes last, pushing the oldest of a full group out. Hiding one moves the
/// ones after it up. The layout is closed for a viewer once their last entry is gone.
/// </summary>
internal abstract class KeyedChannel<TContent> : LayoutChannel<KeyedChannel<TContent>.Viewer> where TContent : KeyedContent
{
    internal sealed class Entry
    {
        public required string Key;
        public required string Group;
        public required TContent Content;
        public required UiHandle Handle;
        public SafeTimer? Timer;

        public void Retire()
        {
            Timer?.Kill();
            Timer = null;
            Handle.MarkGone();
        }
    }

    internal sealed class Viewer : ViewerState
    {
        public Viewer(ClientState client) : base(client)
        {
        }

        public Dictionary<string, List<Entry>> Groups { get; } = new();

        public IEnumerable<Entry> Entries => Groups.Values.SelectMany(g => g);

        public override void Release()
        {
            foreach (Entry entry in Entries)
            {
                entry.Retire();
            }

            Groups.Clear();
            base.Release();
        }
    }

    private readonly IReadOnlyList<string> _groups;
    private readonly int _depth;

    /// <param name="groups">Group codes of the layout (<c>l</c>, <c>r</c>), one pool each.</param>
    /// <param name="depth">Slots per group.</param>
    protected KeyedChannel(BasePlugin plugin, UiLayout layout, IReadOnlyList<string> groups, int depth) : base(plugin, layout)
    {
        _groups = groups;
        _depth = depth;
    }

    protected override Viewer CreateViewer(int slot) => new(NewClient());

    /// <summary>Panel id of slot <paramref name="index"/> of a group: <c>h_l_0</c>, <c>st_1</c>.</summary>
    protected abstract string SlotId(string group, int index);

    /// <summary>Writes the content's text and classes into a slot. The slot is shown by the caller afterwards.</summary>
    protected abstract void Paint(CCSPlayerController player, ClientState client, string id, TContent content);

    public IUiHandle Show(CCSPlayerController player, string group, string key, TContent content)
    {
        if (player is not { IsValid: true, IsBot: false })
        {
            return UiHandle.Dead;
        }

        Viewer viewer = Ensure(player, out bool fresh);
        UiHandle handle = new(player);

        Entry? entry = viewer.Entries.FirstOrDefault(e => e.Key == key);
        if (entry != null && entry.Group != group)
        {
            // Moved to another group: out of the old one, which closes up.
            Remove(viewer, entry);
            Repaint(player, viewer, entry.Group);
            entry = null;
        }

        if (entry == null)
        {
            List<Entry> entries = Pool(viewer, group);
            while (entries.Count >= _depth)
            {
                Remove(viewer, entries[0]);
            }

            entry = new Entry { Key = key, Group = group, Content = content, Handle = handle };
            entries.Add(entry);
        }
        else
        {
            entry.Retire();
            entry.Handle = handle;
            entry.Content = content;
        }

        Entry shown = entry;
        handle.OnClear = () => Retire(player, viewer, shown, handle);
        if (content.Seconds > 0f)
        {
            entry.Timer = viewer.Track(Later(content.Seconds, () => Retire(player, viewer, shown, handle)));
        }

        // A layout just opened shows whatever its slots were left with: every group is written, not only this one.
        if (fresh)
        {
            foreach (string other in _groups)
            {
                Repaint(player, viewer, other);
            }
        }
        else
        {
            Repaint(player, viewer, group);
        }

        return handle;
    }

    /// <summary>Hides one entry of one player, or all of them when <paramref name="key"/> is null.</summary>
    public void Hide(CCSPlayerController player, string? key)
    {
        if (player is not { IsValid: true } || !Viewers.TryGetValue(player.Slot, out Viewer? viewer))
        {
            return;
        }

        if (key == null)
        {
            ClearAll(player);
            return;
        }

        if (viewer.Entries.FirstOrDefault(e => e.Key == key) is { } entry)
        {
            Retire(player, viewer, entry, entry.Handle);
        }
    }

    public void HideEveryone(string? key)
    {
        foreach (CCSPlayerController player in Humans())
        {
            Hide(player, key);
        }
    }

    private List<Entry> Pool(Viewer viewer, string group)
    {
        if (!viewer.Groups.TryGetValue(group, out List<Entry>? entries))
        {
            entries = [];
            viewer.Groups[group] = entries;
        }

        return entries;
    }

    private static void Remove(Viewer viewer, Entry entry)
    {
        entry.Retire();
        if (viewer.Groups.TryGetValue(entry.Group, out List<Entry>? entries))
        {
            entries.Remove(entry);
        }
    }

    /// <summary>Hides <paramref name="entry"/> if <paramref name="handle"/> is still what it shows.</summary>
    private void Retire(CCSPlayerController player, Viewer viewer, Entry entry, UiHandle handle)
    {
        if (!IsCurrent(player, viewer) || entry.Handle != handle || !viewer.Entries.Contains(entry))
        {
            return;
        }

        Remove(viewer, entry);

        // The last one: close the layout instead of writing "hidden" first.
        if (!viewer.Entries.Any())
        {
            ClearAll(player);
            return;
        }

        Repaint(player, viewer, entry.Group);
    }

    /// <summary>Slot n gets the n-th entry of the group; the slots past the last one are hidden.</summary>
    private void Repaint(CCSPlayerController player, Viewer viewer, string group)
    {
        List<Entry> entries = Pool(viewer, group);
        for (int i = 0; i < _depth; i++)
        {
            string id = SlotId(group, i);
            bool used = i < entries.Count;
            if (used)
            {
                Paint(player, viewer.Client, id, entries[i].Content);
            }

            viewer.Client.Class(player, id, "hidden", !used);
        }
    }

    /// <summary>
    /// After a round restart the library reopens the layout with every class scrubbed. Entries without a lifetime
    /// are shown again, in their order; timed ones are dropped.
    /// </summary>
    protected override void OnPanelEvent(PanelEvent e)
    {
        if (e.Action == PanelAction.Restored && Viewers.TryGetValue(e.Player.Slot, out Viewer? viewer))
        {
            List<Entry> sticky = viewer.Entries.Where(entry => entry.Content.Seconds <= 0f).ToList();

            Forget(e.Player.Slot);
            foreach (Entry entry in sticky)
            {
                Show(e.Player, entry.Group, entry.Key, entry.Content);
            }

            if (sticky.Count == 0)
            {
                Panel.Close(e.Player);
            }

            return;
        }

        base.OnPanelEvent(e);
    }
}
