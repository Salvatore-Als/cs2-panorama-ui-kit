using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Randomizer;

namespace PanoramaUiKit.Channels;

/// <summary>
/// Randomizer reels on one layout (contract "randomizer"), per viewer.
///
/// The targets are the caller's; the reels are the show. Sequence:
/// 1. each strip is a shuffle of its reel's items with the target on cell <see cref="RandomizerLayout.WinnerCell"/>,
///    written a few cells at a time; <c>reels-N</c> sizes the reels; the screen is shown once the cells are in;
/// 2. after <see cref="RandomizerLayout.SpinDelaySeconds"/> "spin" goes on every strip: the stylesheet moves each
///    onto its winner cell in one transition, over its "dur-N", each reel a longer one than the reel before;
/// 3. as each strip stops its reel gets "done" and its winner cell "won"; once the last one has, the screen gets
///    "done", the title becomes the result title and the callback runs. It stays
///    <see cref="RandomizerOptions.HoldSeconds"/>, then leaves.
///
/// The callback runs exactly once: at the stop, or as "interrupted" if the viewer is dropped first.
/// </summary>
internal sealed class RandomizerChannel : LayoutChannel<RandomizerChannel.Viewer>
{
    private const string ScreenId = "rz_screen";

    /// <summary>Cells written per network update.</summary>
    private const int CellsPerWrite = 12;

    /// <summary>The strip has stopped on the client a moment after the server says so: ping, one tick.</summary>
    private const float StopMarginSeconds = 0.1f;

    private sealed record Reel(int Index, RandomizerReel Spec, int[] Strip, float Seconds)
    {
        public string Id => $"rz_{Index}";
    }

    internal sealed class Viewer : ViewerState
    {
        public Viewer(ClientState client) : base(client)
        {
        }

        public CCSPlayerController? Player { get; set; }

        /// <summary>The roll, until its callback has run.</summary>
        public RandomizerOptions? Pending { get; set; }

        /// <summary>The reels of the roll that fit the layout, in order.</summary>
        public IReadOnlyList<RandomizerReel> Shown { get; set; } = [];

        /// <summary>Runs the callback once. No-op when it already has.</summary>
        public void Deliver(bool interrupted)
        {
            if (Pending is not { } options || Player == null)
            {
                return;
            }

            Pending = null;
            List<RandomizerItem> items = [.. Shown.Select(reel => reel.Items[reel.Target])];
            options.OnResult?.Invoke(new RandomizerResult(Player, items, interrupted));
        }

        public override void Release()
        {
            try
            {
                Deliver(interrupted: true);
            }
            finally
            {
                base.Release();
            }
        }
    }

    private readonly RandomizerLayout _layout;

    public RandomizerChannel(BasePlugin plugin, RandomizerLayout layout) : base(plugin, layout)
    {
        _layout = layout;
    }

    protected override Viewer CreateViewer(int slot) => new(NewClient());

    public IUiHandle Roll(CCSPlayerController player, RandomizerOptions options)
    {
        if (player is not { IsValid: true, IsBot: false })
        {
            return UiHandle.Dead;
        }

        List<Reel>? reels = Reels(options);
        if (reels == null)
        {
            return UiHandle.Dead;
        }

        Viewer viewer = Ensure(player, out bool fresh);
        if (!fresh)
        {
            return Replace(player, options);
        }

        UiHandle handle = viewer.NewHandle(player, () => Hide(player));
        viewer.Player = player;
        viewer.Pending = options;
        viewer.Shown = [.. reels.Select(reel => reel.Spec)];

        Paint(player, viewer, options, reels);

        // Cells in a few updates, then the screen, then the spin.
        float written = WriteCells(player, viewer, reels);
        After(viewer, written, () => RevealLater(player, viewer, ScreenId, () => StartSpin(player, viewer, options, reels)));

        return handle;
    }

    /// <summary>The strips and durations, or null when there is no reel or one cannot be drawn.</summary>
    private List<Reel>? Reels(RandomizerOptions options)
    {
        List<RandomizerReel> specs = [.. options.Reels.Take(_layout.Reels)];
        if (specs.Count == 0)
        {
            return null;
        }

        // Each reel takes the next duration, so they stop left to right; past the last, they share it.
        List<float> durations = [.. _layout.Durations.Order()];
        int first = durations.IndexOf(durations.MinBy(d => Math.Abs(d - options.Seconds)));

        List<Reel> reels = [];
        for (int i = 0; i < specs.Count; i++)
        {
            RandomizerReel spec = specs[i];
            int[]? strip = RandomizerDraw.Strip(spec.Items.Count, spec.Target, _layout.Cells, _layout.WinnerCell, Random.Shared);
            if (strip == null)
            {
                return null;
            }

            float seconds = durations[Math.Min(first + i, durations.Count - 1)];
            reels.Add(new Reel(i, spec, strip, seconds));
        }

        return reels;
    }

    /// <summary>A roll while one is up: the old one ends, and the new one starts once the screen has left.</summary>
    private IUiHandle Replace(CCSPlayerController player, RandomizerOptions options)
    {
        Hide(player);

        UiHandle provisional = new(player);
        Later(_layout.ExitSeconds + 0.1f, () => provisional.Link(Roll(player, options)));
        return provisional;
    }

    /// <summary>Ends the roll for this viewer, interrupted if it had not stopped, then closes the panel.</summary>
    public void Hide(CCSPlayerController player)
    {
        if (player is { IsValid: true } && Viewers.TryGetValue(player.Slot, out Viewer? viewer))
        {
            Dismiss(player, viewer, ScreenId);
            viewer.Deliver(interrupted: true);
        }
    }

    public void HideEveryone()
    {
        foreach (CCSPlayerController player in Humans())
        {
            Hide(player);
        }
    }

    /// <summary>Everything but the cells: texts, styles, which reels are used, each strip's duration.</summary>
    private void Paint(CCSPlayerController player, Viewer viewer, RandomizerOptions options, List<Reel> reels)
    {
        ClientState client = viewer.Client;

        client.OptionalText(player, "rz_kicker", options.Kicker);
        client.OptionalText(player, "rz_title", options.Title);
        client.ExtraTexts(player, "rz", options.Texts);
        client.Group(player, ScreenId, "style", Names.StyleOrNeutral(options.Style));
        client.Group(player, ScreenId, "reels", $"reels-{reels.Count}");
        client.FreeClasses(player, ScreenId, options.Classes);

        for (int i = 0; i < _layout.Reels; i++)
        {
            bool used = i < reels.Count;
            client.Class(player, $"rz_{i}", "hidden", !used);
            if (i > 0)
            {
                client.Class(player, $"rz_{i}_join", "hidden", !used);
            }
        }

        foreach (Reel reel in reels)
        {
            client.OptionalText(player, $"{reel.Id}_label", reel.Spec.Label);
            client.Group(player, $"{reel.Id}_strip", "dur", $"dur-{(int)Math.Round(reel.Seconds * 10f)}");
        }
    }

    /// <summary>Writes the cells in groups, one network update apart. Returns how long that takes.</summary>
    private float WriteCells(CCSPlayerController player, Viewer viewer, List<Reel> reels)
    {
        List<(Reel Reel, int Cell)> cells = reels.SelectMany(r => Enumerable.Range(0, r.Strip.Length).Select(i => (r, i))).ToList();
        float delay = 0f;
        for (int from = 0; from < cells.Count; from += CellsPerWrite)
        {
            List<(Reel Reel, int Cell)> batch = cells.Skip(from).Take(CellsPerWrite).ToList();
            if (delay <= 0f)
            {
                PaintCells(player, viewer, batch);
            }
            else
            {
                After(viewer, delay, () => PaintCells(player, viewer, batch));
            }

            delay += WriteGapSeconds;
        }

        return delay;
    }

    private void PaintCells(CCSPlayerController player, Viewer viewer, List<(Reel Reel, int Cell)> batch)
    {
        if (!IsCurrent(player, viewer))
        {
            return;
        }

        ClientState client = viewer.Client;
        foreach ((Reel reel, int cell) in batch)
        {
            RandomizerItem item = reel.Spec.Items[reel.Strip[cell]];
            string id = $"{reel.Id}_cell_{cell}";

            client.Text(player, $"{id}_name", item.Name.Trim());
            Fills.Icon(player, client, $"{id}_icon", item.Icon);
            client.Group(player, id, "style", Names.StyleOrNeutral(item.Style));
        }
    }

    private void StartSpin(CCSPlayerController player, Viewer viewer, RandomizerOptions options, List<Reel> reels)
    {
        After(viewer, _layout.SpinDelaySeconds, () =>
        {
            if (!IsCurrent(player, viewer))
            {
                return;
            }

            foreach (Reel reel in reels)
            {
                viewer.Client.Class(player, $"{reel.Id}_strip", "spin", true);
            }

            float last = reels.Max(r => r.Seconds);
            foreach (Reel reel in reels)
            {
                Reel stopping = reel;
                After(viewer, reel.Seconds + StopMarginSeconds, () => Stop(player, viewer, stopping));
            }

            After(viewer, last + StopMarginSeconds + 0.05f, () => Finish(player, viewer, options));
        });
    }

    private void Stop(CCSPlayerController player, Viewer viewer, Reel reel)
    {
        if (IsCurrent(player, viewer))
        {
            viewer.Client.Class(player, reel.Id, "done", true);
            viewer.Client.Class(player, $"{reel.Id}_cell_{_layout.WinnerCell}", "won", true);
        }
    }

    private void Finish(CCSPlayerController player, Viewer viewer, RandomizerOptions options)
    {
        if (!IsCurrent(player, viewer))
        {
            return;
        }

        ClientState client = viewer.Client;
        client.Class(player, ScreenId, "done", true);
        if (!string.IsNullOrWhiteSpace(options.ResultTitle))
        {
            client.OptionalText(player, "rz_title", options.ResultTitle);
        }

        if (options.HoldSeconds > 0f)
        {
            After(viewer, options.HoldSeconds, () => Hide(player));
        }

        // Last: the callback may clear the handle or start another roll.
        viewer.Deliver(interrupted: false);
    }

}
