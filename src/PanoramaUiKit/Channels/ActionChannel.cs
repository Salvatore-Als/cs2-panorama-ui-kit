using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Actions;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Channels;

internal sealed record ActionContent(IReadOnlyList<ActionPrompt> Prompts, ActionSize Size, float Seconds, UiContent Extras) : BoxContent
{
    public override float Lifetime => Seconds;
}

/// <summary>
/// Key prompts on one action layout (contract "action"): one box per placement (<c>ac_&lt;p&gt;</c>), a pool of
/// prompt rows in each (<c>ac_&lt;p&gt;_&lt;n&gt;</c>).
///
/// A held prompt's fill follows the progress bar's choreography (<see cref="FillChannel"/>), per row:
/// - pushed: a <c>step-N</c> class on <c>_fill</c>.
/// - timed: <c>timed</c> first, <c>dur-N</c> once the last reset of that fill is at least
///   <see cref="RestartSeconds"/> old, <c>run</c> one update after it. A release drops <c>dur-*</c> and
///   <c>run</c> together, so the fill snaps back to empty instead of sliding.
/// </summary>
internal sealed class ActionChannel : AnchoredChannel<ActionContent>
{
    /// <summary>Measured minimum for an off-then-on class restart to reach the client.</summary>
    private const float RestartSeconds = 0.35f;

    /// <summary>Between the duration landing and <c>run</c>: the fill needs a frame at its start state.</summary>
    private const float RunGapSeconds = 0.12f;

    /// <summary>The hold fill of one row, for one viewer.</summary>
    private sealed class RowFill
    {
        public bool Timed;
        public float ResetAt = float.MinValue;

        /// <summary>Bumped on every start and drop: a timer of an older run does nothing.</summary>
        public int Generation;

        /// <summary>Key the row was painted with: another key on the same row is another prompt, its fill starts empty.</summary>
        public string? Key;

        public readonly List<SafeTimer> Timers = [];

        public void KillTimers()
        {
            foreach (SafeTimer timer in Timers)
            {
                timer.Kill();
            }

            Timers.Clear();
        }
    }

    private readonly ActionLayout _layout;

    /// <summary>Slot -> row id -> fill. Dropped with the viewer.</summary>
    private readonly Dictionary<int, Dictionary<string, RowFill>> _fills = new();

    public ActionChannel(BasePlugin plugin, ActionLayout layout)
        : base(plugin, layout, layout.Placements.Select(p => p.Code()).ToList())
    {
        _layout = layout;
    }

    protected override string BoxId(string key) => $"ac_{key}";

    public bool IsShowing(CCSPlayerController player, string? key)
    {
        if (player is not { IsValid: true } || !Viewers.TryGetValue(player.Slot, out BoxViewer<ActionContent>? viewer))
        {
            return false;
        }

        return viewer.Boxes.Values.Any(b => b.Visible && (key == null || b.Key == key));
    }

    protected override void Paint(CCSPlayerController player, BoxViewer<ActionContent> viewer, Box<ActionContent> box,
                                  ActionContent content)
    {
        ClientState client = viewer.Client;
        string id = box.Id;

        client.Group(player, id, "size", content.Size.Class());
        client.Group(player, id, "style", Names.StyleOrNeutral(content.Extras.Style));
        client.FreeClasses(player, id, content.Extras.Classes);
        client.ExtraTexts(player, id, content.Extras.Texts);

        int count = Math.Min(content.Prompts.Count, _layout.Rows);
        for (int i = 0; i < _layout.Rows; i++)
        {
            string row = $"{id}_{i}";
            if (i >= count)
            {
                DropFill(player, viewer, row, empty: false);
                client.Class(player, row, "hidden", true);
                continue;
            }

            PaintRow(player, viewer, row, content.Prompts[i]);
            client.Class(player, row, "hidden", false);
        }
    }

    private void PaintRow(CCSPlayerController player, BoxViewer<ActionContent> viewer, string row, ActionPrompt prompt)
    {
        ClientState client = viewer.Client;
        ActionKeyArt art = ActionKeys.Art(prompt.Key);
        string? icon = Names.Token(art.Icon);

        client.Group(player, $"{row}_cap", "cap", art.Cap);
        client.Group(player, $"{row}_icon", "key", icon != null ? ActionKeys.Class(icon) : null);
        client.Class(player, $"{row}_icon", "empty", icon == null);
        client.OptionalText(player, $"{row}_glyph", art.Glyph);
        client.OptionalText(player, $"{row}_tag", prompt.Tag);
        client.OptionalText(player, $"{row}_text", prompt.Text);
        client.OptionalText(player, $"{row}_sub", prompt.Sub);
        client.Group(player, row, "style", Names.StyleOrNeutral(prompt.Style));
        client.Class(player, row, "hold", prompt.Hold || prompt.Progress != null);

        RowFill fill = Fill(player, row);
        string key = prompt.Key?.Trim().ToLowerInvariant() ?? string.Empty;
        bool sameKey = fill.Key == key;
        fill.Key = key;

        if (prompt.Progress is { } value)
        {
            Push(player, viewer, row, fill, value);
        }
        else if (!sameKey || !fill.Timed)
        {
            // Another prompt on this row, or nothing running: the fill starts empty.
            DropFill(player, viewer, row, empty: true);
        }
    }

    // Hold ------------------------------------------------------------------------------------------

    /// <summary>Starts the timed fill of one prompt of the stack at <paramref name="key"/>. False when it is not on screen.</summary>
    public bool Hold(CCSPlayerController player, string key, int index, float seconds)
    {
        if (!TryRow(player, key, index, out BoxViewer<ActionContent> viewer, out string row))
        {
            return false;
        }

        ClientState client = viewer.Client;
        string fillId = $"{row}_fill";
        RowFill fill = Fill(player, row);

        fill.KillTimers();
        int generation = ++fill.Generation;
        client.Group(player, fillId, "step", null);

        // Restarted while running: back to empty first, and give that reset time to be seen.
        if (fill.Timed)
        {
            client.Group(player, fillId, "dur", null);
            client.Class(player, fillId, "run", false);
            fill.ResetAt = Server.CurrentTime;
        }

        client.Class(player, row, "hold", true);
        client.Class(player, fillId, "timed", true);
        fill.Timed = true;

        string duration = $"dur-{NearestDuration(seconds)}";
        float wait = Math.Max(0f, fill.ResetAt + RestartSeconds - Server.CurrentTime);
        if (wait <= 0f)
        {
            Start(player, viewer, fill, fillId, generation, duration);
        }
        else
        {
            fill.Timers.Add(Later(wait, () => Start(player, viewer, fill, fillId, generation, duration)));
        }

        return true;
    }

    /// <summary>Sets the fill of one prompt to a pushed value. False when it is not on screen.</summary>
    public bool SetProgress(CCSPlayerController player, string key, int index, float value)
    {
        if (!TryRow(player, key, index, out BoxViewer<ActionContent> viewer, out string row))
        {
            return false;
        }

        viewer.Client.Class(player, row, "hold", true);
        Push(player, viewer, row, Fill(player, row), value);
        return true;
    }

    /// <summary>Empties the fill of one prompt. False when it is not on screen.</summary>
    public bool Release(CCSPlayerController player, string key, int index)
    {
        if (!TryRow(player, key, index, out BoxViewer<ActionContent> viewer, out string row))
        {
            return false;
        }

        DropFill(player, viewer, row, empty: true);
        return true;
    }

    private void Start(CCSPlayerController player, BoxViewer<ActionContent> viewer, RowFill fill, string fillId, int generation,
                       string duration)
    {
        if (!IsCurrent(player, viewer) || fill.Generation != generation)
        {
            return;
        }

        viewer.Client.Group(player, fillId, "dur", duration);
        fill.Timers.Add(Later(RunGapSeconds, () =>
        {
            if (IsCurrent(player, viewer) && fill.Generation == generation)
            {
                viewer.Client.Class(player, fillId, "run", true);
            }
        }));
    }

    private void Push(CCSPlayerController player, BoxViewer<ActionContent> viewer, string row, RowFill fill, float value)
    {
        if (fill.Timed)
        {
            DropFill(player, viewer, row, empty: false);
        }

        int step = (int)Math.Round(Math.Clamp(value, 0f, 1f) * _layout.Steps);
        viewer.Client.Group(player, $"{row}_fill", "step", $"step-{step}");
    }

    /// <summary>
    /// Back to a plain fill: duration and run dropped together, so it snaps instead of sliding back.
    /// <paramref name="empty"/> also pushes <c>step-0</c>.
    /// </summary>
    private void DropFill(CCSPlayerController player, BoxViewer<ActionContent> viewer, string row, bool empty)
    {
        ClientState client = viewer.Client;
        string fillId = $"{row}_fill";
        RowFill fill = Fill(player, row);

        fill.KillTimers();
        fill.Generation++;
        if (fill.Timed)
        {
            client.Group(player, fillId, "dur", null);
            client.Class(player, fillId, "run", false);
            client.Class(player, fillId, "timed", false);
            fill.Timed = false;
            fill.ResetAt = Server.CurrentTime;
        }

        if (empty)
        {
            client.Group(player, fillId, "step", "step-0");
        }
    }

    /// <summary>The viewer and row id of prompt <paramref name="index"/> of a visible stack.</summary>
    private bool TryRow(CCSPlayerController player, string key, int index, out BoxViewer<ActionContent> viewer, out string row)
    {
        row = string.Empty;
        if (player is not { IsValid: true }
            || !TryOpenViewer(player, out viewer)
            || !viewer.Boxes.TryGetValue(key, out Box<ActionContent>? box)
            || box is not { Visible: true, Content: not null }
            || index < 0
            || index >= Math.Min(box.Content.Prompts.Count, _layout.Rows))
        {
            viewer = null!;
            return false;
        }

        row = $"{box.Id}_{index}";
        return true;
    }

    private RowFill Fill(CCSPlayerController player, string row)
    {
        if (!_fills.TryGetValue(player.Slot, out Dictionary<string, RowFill>? rows))
        {
            rows = new Dictionary<string, RowFill>();
            _fills[player.Slot] = rows;
        }

        if (!rows.TryGetValue(row, out RowFill? fill))
        {
            fill = new RowFill();
            rows[row] = fill;
        }

        return fill;
    }

    private int NearestDuration(float seconds)
    {
        int ms = (int)Math.Round(seconds * 1000f);
        return _layout.Durations.MinBy(d => Math.Abs(d - ms));
    }

    // Lifecycle -------------------------------------------------------------------------------------

    /// <summary>The stack is about to be hidden: its running fills stop with it.</summary>
    protected override void Unpaint(CCSPlayerController player, BoxViewer<ActionContent> viewer, Box<ActionContent> box)
    {
        if (!_fills.TryGetValue(player.Slot, out Dictionary<string, RowFill>? rows))
        {
            return;
        }

        for (int i = 0; i < _layout.Rows; i++)
        {
            string row = $"{box.Id}_{i}";
            if (rows.ContainsKey(row))
            {
                DropFill(player, viewer, row, empty: false);
                rows[row].Key = null;
            }
        }
    }

    public override bool Forget(int slot)
    {
        if (_fills.Remove(slot, out Dictionary<string, RowFill>? rows))
        {
            foreach (RowFill fill in rows.Values)
            {
                fill.KillTimers();
            }
        }

        return base.Forget(slot);
    }
}
