using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using PanoramaManager;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Channels;

/// <summary>
/// What a keyed slot is told to show. <see cref="Seconds"/> is how long it stays up; zero or less, until hidden.
/// The bar: <see cref="Progress"/> alone is pushed; with <see cref="ProgressSeconds"/> above zero it is timed, run by
/// the client from <see cref="Progress"/> to <see cref="ProgressTarget"/>.
/// </summary>
internal abstract record KeyedContent(float Seconds, UiContent Extras, float? Progress, float? ProgressSeconds, float ProgressTarget)
{
    public bool Timed => Progress.HasValue && ProgressSeconds is > 0f;
}

/// <summary>A timed bar: <see cref="From"/> at <see cref="StartAt"/>, <see cref="To"/> at <see cref="EndAt"/>, server time.</summary>
internal sealed record BarRun(float From, float To, float StartAt, float EndAt)
{
    public float ValueAt(float time)
    {
        if (EndAt <= StartAt)
        {
            return To;
        }

        float t = Math.Clamp((time - StartAt) / (EndAt - StartAt), 0f, 1f);
        return From + (To - From) * t;
    }
}

/// <summary>
/// Keyed slots on one layout, per viewer: the hint (a stack per edge) and status (one row) contracts. Each group is a
/// fixed pool of panels authored hidden; its entries fill it in the order they came, so slot n always holds the n-th.
///
/// A Show with a key that is up rewrites that entry where it is: the caller can push it every tick, and the client
/// state only sends what changed. A new key goes last, pushing the oldest of a full group out. Hiding one moves the
/// ones after it up. The layout is closed for a viewer once their last entry is gone.
///
/// The bar of a slot (<c>&lt;slot&gt;_bar</c>, <c>&lt;slot&gt;_fill</c>) is either pushed (<c>step-N</c> follows the value) or
/// timed: the client runs it alone. A timed run belongs to its entry, not to the slot: a Show with the same target
/// and an end within <see cref="SameEndSeconds"/> keeps the run, so resending it every tick writes nothing to the
/// bar. A slot starts a run it is not already playing, from where the run is now (runtime-behaviour.md):
/// 1. <c>timed</c> (no transition) and the start's <c>step-N</c>: the start value snaps in;
/// 2. one update later <c>ds-N</c>, the seconds left in tenths;
/// 3. <see cref="TargetDelaySeconds"/> after 1, the target's <c>step-N</c>: the client runs to it.
/// The start value is the run's value when 3 lands, so the bar ends on time. Going back to pushed drops
/// <c>timed</c> and <c>ds-*</c> together.
/// </summary>
internal abstract class KeyedChannel<TContent> : LayoutChannel<KeyedChannel<TContent>.Viewer> where TContent : KeyedContent
{
    /// <summary>Two Shows of one timed bar with ends this close are the same run.</summary>
    private const float SameEndSeconds = 0.25f;

    /// <summary>Between the start snapping in and the duration: the fill needs an update at its start state.</summary>
    private const float DurationDelaySeconds = 0.12f;

    /// <summary>
    /// Between the start and the target step: the target class may be the one the start just took off, and an
    /// off-then-on of a class needs this long to reach the client (measured, as in the progress bars).
    /// </summary>
    private const float TargetDelaySeconds = 0.4f;

    internal sealed class Entry
    {
        public required string Key;
        public required string Group;
        public required TContent Content;
        public required UiHandle Handle;
        public SafeTimer? Timer;

        /// <summary>The timed bar this entry runs, null when its bar is pushed or absent.</summary>
        public BarRun? Run;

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

        /// <summary>The run each slot's fill is playing, by slot id.</summary>
        public Dictionary<string, BarRun> SlotRuns { get; } = new();

        /// <summary>The pending steps of a slot's run start, killed when the slot gets another bar.</summary>
        public Dictionary<string, List<SafeTimer>> SlotTimers { get; } = new();

        public override void Release()
        {
            foreach (Entry entry in Entries)
            {
                entry.Retire();
            }

            Groups.Clear();
            SlotRuns.Clear();
            SlotTimers.Clear();
            base.Release();
        }
    }

    private readonly IReadOnlyList<string> _groups;
    private readonly int _depth;
    private readonly int _steps;
    private readonly int _maxTenths;

    /// <param name="groups">Group codes of the layout (<c>l</c>, <c>r</c>), one pool each.</param>
    /// <param name="depth">Slots per group.</param>
    /// <param name="steps">The <c>step-N</c> ladder of the bars: <c>step-0</c>..<c>step-{steps}</c>.</param>
    /// <param name="maxTimedSeconds">The longest <c>ds-N</c> duration the stylesheet has.</param>
    protected KeyedChannel(BasePlugin plugin, UiLayout layout, IReadOnlyList<string> groups, int depth, int steps,
                           float maxTimedSeconds) : base(plugin, layout)
    {
        _groups = groups;
        _depth = depth;
        _steps = steps;
        _maxTenths = Math.Max(1, (int)Math.Round(maxTimedSeconds * 10f));
    }

    protected override Viewer CreateViewer(int slot) => new(NewClient());

    /// <summary>Panel id of slot <paramref name="index"/> of a group: <c>h_l_0</c>, <c>st_1</c>.</summary>
    protected abstract string SlotId(string group, int index);

    /// <summary>Writes the content's text and classes into a slot, but not its bar. The slot is shown by the caller.</summary>
    protected abstract void Paint(CCSPlayerController player, ClientState client, string id, TContent content);

    public IUiHandle Show(CCSPlayerController player, string group, string key, TContent content) =>
        Show(player, group, key, content, null);

    /// <param name="keep">A run to keep as it is (a restored entry), instead of the one the content asks for.</param>
    private IUiHandle Show(CCSPlayerController player, string group, string key, TContent content, BarRun? keep)
    {
        if (player is not { IsValid: true, IsBot: false })
        {
            return UiHandle.Dead;
        }

        Viewer viewer = Ensure(player, out bool fresh);
        UiHandle handle = new(player);

        Entry? entry = viewer.Entries.FirstOrDefault(e => e.Key == key);
        BarRun? previous = null;
        if (entry != null)
        {
            previous = entry.Run;
        }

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

        if (keep != null)
        {
            entry.Run = keep;
        }
        else
        {
            entry.Run = NextRun(previous, content, Server.CurrentTime);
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

    /// <summary>The run the content asks for: the previous one when it is the same (target, end), null when pushed.</summary>
    private static BarRun? NextRun(BarRun? previous, TContent content, float now)
    {
        if (!content.Timed)
        {
            return null;
        }

        float target = Math.Clamp(content.ProgressTarget, 0f, 1f);
        float end = now + content.ProgressSeconds!.Value;
        if (previous != null && Math.Abs(previous.To - target) < 0.001f && Math.Abs(previous.EndAt - end) <= SameEndSeconds)
        {
            return previous;
        }

        return new BarRun(Math.Clamp(content.Progress!.Value, 0f, 1f), target, now, end);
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
                PaintBar(player, viewer, id, entries[i]);
            }
            else
            {
                DropRun(player, viewer, id);
            }

            viewer.Client.Class(player, id, "hidden", !used);
        }
    }

    // Bar ------------------------------------------------------------------------------------------------------------

    private void PaintBar(CCSPlayerController player, Viewer viewer, string id, Entry entry)
    {
        BarRun? run = entry.Run;
        if (run == null)
        {
            DropRun(player, viewer, id);
            Fills.Bar(player, viewer.Client, $"{id}_bar", $"{id}_fill", entry.Content.Progress, _steps);
            return;
        }

        viewer.Client.Class(player, $"{id}_bar", "hidden", false);

        // Already playing this run: nothing to write, or the bar would restart.
        if (viewer.SlotRuns.TryGetValue(id, out BarRun? playing) && playing == run)
        {
            return;
        }

        StartRun(player, viewer, id, run);
    }

    private void StartRun(CCSPlayerController player, Viewer viewer, string id, BarRun run)
    {
        ClientState client = viewer.Client;
        string fill = $"{id}_fill";

        KillSlotTimers(viewer, id);
        viewer.SlotRuns[id] = run;

        float landsAt = Server.CurrentTime + TargetDelaySeconds;
        float left = run.EndAt - landsAt;

        // No transition from here on: the start value snaps in.
        client.Group(player, fill, "ds", null);
        client.Class(player, fill, "timed", true);

        if (left < 0.1f)
        {
            client.Group(player, fill, "step", Step(run.To));
            return;
        }

        // Longer than the stylesheet has a duration for: start as if that much were left.
        int tenths = (int)Math.Round(left * 10f);
        float from = run.ValueAt(landsAt);
        if (tenths > _maxTenths)
        {
            tenths = _maxTenths;
            from = run.ValueAt(run.EndAt - _maxTenths / 10f);
        }

        client.Group(player, fill, "step", Step(from));

        string duration = $"ds-{tenths}";
        AddSlotTimer(viewer, id, Later(DurationDelaySeconds, () =>
        {
            if (IsPlaying(player, viewer, id, run))
            {
                client.Group(player, fill, "ds", duration);
            }
        }));
        AddSlotTimer(viewer, id, Later(TargetDelaySeconds, () =>
        {
            if (IsPlaying(player, viewer, id, run))
            {
                client.Group(player, fill, "step", Step(run.To));
            }
        }));
    }

    /// <summary>Back to a plain fill: the run's classes dropped together, its pending steps killed.</summary>
    private void DropRun(CCSPlayerController player, Viewer viewer, string id)
    {
        if (!viewer.SlotRuns.Remove(id))
        {
            return;
        }

        KillSlotTimers(viewer, id);
        string fill = $"{id}_fill";
        viewer.Client.Group(player, fill, "ds", null);
        viewer.Client.Class(player, fill, "timed", false);
    }

    private bool IsPlaying(CCSPlayerController player, Viewer viewer, string id, BarRun run) =>
        IsCurrent(player, viewer) && viewer.SlotRuns.TryGetValue(id, out BarRun? playing) && playing == run;

    private static void AddSlotTimer(Viewer viewer, string id, SafeTimer timer)
    {
        if (!viewer.SlotTimers.TryGetValue(id, out List<SafeTimer>? timers))
        {
            timers = [];
            viewer.SlotTimers[id] = timers;
        }

        timers.Add(viewer.Track(timer));
    }

    private static void KillSlotTimers(Viewer viewer, string id)
    {
        if (viewer.SlotTimers.Remove(id, out List<SafeTimer>? timers))
        {
            foreach (SafeTimer timer in timers)
            {
                timer.Kill();
            }
        }
    }

    private string Step(float value) => $"step-{(int)Math.Round(Math.Clamp(value, 0f, 1f) * _steps)}";

    /// <summary>
    /// After a round restart the library reopens the layout with every class scrubbed. Entries without a lifetime
    /// are shown again, in their order, a timed bar from where its run is now; timed entries are dropped.
    /// </summary>
    protected override void OnPanelEvent(PanelEvent e)
    {
        if (e.Action == PanelAction.Restored && Viewers.TryGetValue(e.Player.Slot, out Viewer? viewer))
        {
            List<Entry> sticky = viewer.Entries.Where(entry => entry.Content.Seconds <= 0f).ToList();

            Forget(e.Player.Slot);
            foreach (Entry entry in sticky)
            {
                Show(e.Player, entry.Group, entry.Key, entry.Content, entry.Run);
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
