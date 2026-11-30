using CounterStrikeSharp.API.Core;
using PanoramaManager;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Loadout;

namespace PanoramaUiKit.Channels;

/// <summary>
/// The loadout screen on one layout (contract "loadout"), per viewer. It slides in on <c>show</c>; a Show while it is
/// up rewrites it in place, so entries can be added one by one as they are picked. Unused entries and facts are hidden.
/// </summary>
internal sealed class LoadoutChannel : LayoutChannel<LoadoutChannel.Viewer>
{
    private const string ScreenId = "ld_screen";

    internal sealed class Viewer : ViewerState
    {
        public Viewer(ClientState client) : base(client)
        {
        }

        public bool Visible { get; set; }

        public LoadoutOptions? Content { get; set; }
    }

    private readonly LoadoutLayout _layout;

    public LoadoutChannel(BasePlugin plugin, LoadoutLayout layout) : base(plugin, layout)
    {
        _layout = layout;
    }

    protected override Viewer CreateViewer(int slot) => new(NewClient());

    public IUiHandle Show(CCSPlayerController player, LoadoutOptions options)
    {
        if (player is not { IsValid: true, IsBot: false })
        {
            return UiHandle.Dead;
        }

        Viewer viewer = Ensure(player, out _);
        viewer.CancelTimers();
        UiHandle handle = viewer.NewHandle(player, () => Hide(player));

        Paint(player, viewer, options);
        if (!viewer.Visible)
        {
            viewer.Visible = true;
            RevealLater(player, viewer, ScreenId);
        }
        else
        {
            // Back from an exit that was still playing.
            viewer.Client.Class(player, ScreenId, "show", true);
        }

        if (options.Seconds > 0f)
        {
            After(viewer, options.Seconds, () => Hide(player));
        }

        return handle;
    }

    /// <summary>Plays the exit for this viewer, then closes the panel.</summary>
    public void Hide(CCSPlayerController player)
    {
        if (player is { IsValid: true } && Viewers.TryGetValue(player.Slot, out Viewer? viewer))
        {
            viewer.Visible = false;
            Dismiss(player, viewer, ScreenId);
        }
    }

    public void HideEveryone()
    {
        foreach (CCSPlayerController player in Humans())
        {
            Hide(player);
        }
    }

    private void Paint(CCSPlayerController player, Viewer viewer, LoadoutOptions options)
    {
        ClientState client = viewer.Client;
        viewer.Content = options;

        client.OptionalText(player, "ld_kicker", options.Kicker);
        client.OptionalText(player, "ld_title", options.Title);
        client.ExtraTexts(player, "ld", options.Texts);
        client.Group(player, ScreenId, "style", Names.StyleOrNeutral(options.Style));
        client.FreeClasses(player, ScreenId, options.Classes);
        client.Class(player, ScreenId, "wide", options.Wide);

        List<LoadoutEntry> entries = options.Entries
            .Where(e => !string.IsNullOrWhiteSpace(e.Title) || !string.IsNullOrWhiteSpace(e.Description))
            .Take(_layout.Entries)
            .ToList();

        for (int e = 0; e < _layout.Entries; e++)
        {
            string id = $"ld_{e}";
            bool used = e < entries.Count;
            if (used)
            {
                PaintEntry(player, client, id, entries[e]);
            }

            client.Class(player, id, "hidden", !used);
        }
    }

    private void PaintEntry(CCSPlayerController player, ClientState client, string id, LoadoutEntry entry)
    {
        client.OptionalText(player, $"{id}_kicker", entry.Kicker);
        client.OptionalText(player, $"{id}_title", entry.Title);
        client.OptionalText(player, $"{id}_badge", entry.Badge);
        client.OptionalText(player, $"{id}_desc", entry.Description);
        Fills.Icon(player, client, $"{id}_icon", entry.Icon);
        client.Group(player, id, "style", Names.StyleOrNeutral(entry.Style));

        List<string> facts = (entry.Facts ?? []).Where(f => !string.IsNullOrWhiteSpace(f)).Take(_layout.Facts).ToList();
        for (int f = 0; f < _layout.Facts; f++)
        {
            string fact = $"{id}_fact_{f}";
            bool used = f < facts.Count;
            client.Text(player, fact, used ? facts[f].Trim() : string.Empty);
            client.Class(player, fact, "hidden", !used);
        }
    }

    /// <summary>After a round restart a loadout that stays until hidden is shown again; a timed one is dropped.</summary>
    protected override void OnPanelEvent(PanelEvent e)
    {
        if (e.Action == PanelAction.Restored
            && Viewers.TryGetValue(e.Player.Slot, out Viewer? viewer)
            && viewer is { Visible: true, Content: { Seconds: <= 0f } content })
        {
            Forget(e.Player.Slot);
            Show(e.Player, content);
            return;
        }

        base.OnPanelEvent(e);
    }
}
