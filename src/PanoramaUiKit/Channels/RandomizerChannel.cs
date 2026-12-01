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
///    written a few cells at a time; <c>reels-N</c> sizes the reels; once the cells are in each strip gets its
///    "dur-N" and the screen is shown;
/// 2. after <see cref="RandomizerLayout.SpinDelaySeconds"/> "whirl" goes on every strip: each loops, fast and
///    steady, a little longer than the reel before. Then "spin" replaces it: the stylesheet lands the strip on its
///    winner cell in one transition, over its "dur-N" (<see cref="RandomizerLayout.LandSeconds"/>);
/// 3. as each strip stops its reel gets "done" and its winner cell "won"; once the last one has, the screen gets
///    "done", the title becomes the result title and the callback runs. It stays
///    <see cref="RandomizerOptions.HoldSeconds"/>, then leaves.
///
/// The callback runs exactly once: at the stop, or as "interrupted" if the viewer is dropped first.
///
/// <para>The card modes (<see cref="RandomizerMode"/>) skip the strips: "mode-*" on the screen swaps the reels for
/// one card per reel, painted with the reel's target. Each card gets "in" (the stylesheet brings it in the way the
/// mode does) then "won"; the chest shakes and opens first. The end is the same: "done", the title, the callback.</para>
///
/// <para>A strip is one transition both ways: take "spin" off while its "dur-N" is on and it scrolls back for
/// that long, and a "spin" sent meanwhile starts from wherever it is. PanoramaManager keeps a viewer's classes
/// on a close and takes them off at the next open, so a strip is put back at rest here, without its "dur-N",
/// before the panel is closed; and "dur-N" is never written in the update that opens the panel.</para>
/// </summary>
internal sealed class RandomizerChannel : LayoutChannel<RandomizerChannel.Viewer>
{
    private const string ScreenId = "rz_screen";
    private const string ChestId = "rz_chest";

    /// <summary>The chest's build-up: <c>shake</c> for this long (the stylesheet's five shakes), then <c>open</c>.</summary>
    private const float ChestShakeSeconds = 1.25f;

    /// <summary>The lid is up and the light is on before the first card leaves.</summary>
    private const float ChestOpenSeconds = 0.25f;

    /// <summary>Cards of a card mode come no closer together than this, and no further apart.</summary>
    private const float MinCardStepSeconds = 0.25f;
    private const float MaxCardStepSeconds = 0.8f;

    /// <summary>Cells written per network update.</summary>
    private const int CellsPerWrite = 12;

    /// <summary>The strip has stopped on the client a moment after the server says so: ping, one tick.</summary>
    private const float StopMarginSeconds = 0.1f;

    /// <summary>Between closing the panel and opening it again for a queued roll: the client misses a shorter off-then-on.</summary>
    private const float ReopenGapSeconds = 0.3f;

    /// <summary>A whirl shorter than this is not worth showing: the strip only lands.</summary>
    private const float MinWhirlSeconds = 0.25f;

    /// <summary><c>Seconds</c> is the whole roll of the reel, <c>Whirl</c> the part of it spent looping before the landing.</summary>
    private sealed record Reel(int Index, RandomizerReel Spec, int[] Strip, float Seconds, float Whirl)
    {
        public string Id => $"rz_{Index}";

        public float Land => Seconds - Whirl;
    }

    /// <summary>A roll asked for while another was up, waiting for the screen to leave.</summary>
    private sealed record Queued(CCSPlayerController Player, RandomizerOptions Options, UiHandle Handle);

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

        /// <summary>The exit is playing: the panel closes when it ends.</summary>
        public bool Leaving { get; set; }

        /// <summary>Runs the callback once. No-op when it already has.</summary>
        public void Deliver(bool interrupted)
        {
            if (Pending is not { } options || Player == null)
            {
                return;
            }

            Pending = null;
            options.OnResult?.Invoke(new RandomizerResult(Player, Targets(Shown), interrupted));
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
    private readonly Dictionary<int, Queued> _queued = new();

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

        if (_queued.ContainsKey(player.Slot) || TryOpenViewer(player, out _))
        {
            return Replace(player, options);
        }

        Viewer viewer = Attach(player);
        UiHandle handle = viewer.NewHandle(player, () => Hide(player));
        viewer.Player = player;
        viewer.Pending = options;
        viewer.Shown = [.. reels.Select(reel => reel.Spec)];

        Paint(player, viewer, options, reels);

        if (options.Mode != RandomizerMode.Reels)
        {
            // The cards one update after the rest, then the screen, then the draw.
            After(viewer, WriteGapSeconds, () =>
            {
                if (!IsCurrent(player, viewer))
                {
                    return;
                }

                PaintCards(player, viewer, reels);
                RevealLater(player, viewer, ScreenId, () => StartDraw(player, viewer, options, reels));
            });

            return handle;
        }

        // Cells in a few updates, then the durations and the screen, then the spin.
        float written = WriteCells(player, viewer, reels);
        After(viewer, written, () =>
        {
            if (!IsCurrent(player, viewer))
            {
                return;
            }

            foreach (Reel reel in reels)
            {
                viewer.Client.Group(player, $"{reel.Id}_strip", "dur", $"dur-{(int)Math.Round(reel.Land * 10f)}");
            }

            RevealLater(player, viewer, ScreenId, () => StartSpin(player, viewer, options, reels));
        });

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
        float land = _layout.LandSeconds > 0f ? durations.MinBy(d => Math.Abs(d - _layout.LandSeconds)) : 0f;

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
            float whirl = land > 0f && seconds - land >= MinWhirlSeconds ? seconds - land : 0f;
            reels.Add(new Reel(i, spec, strip, seconds, whirl));
        }

        return reels;
    }

    /// <summary>
    /// A roll while one is up, leaving, or already waiting: the old one ends, and the new one starts once the
    /// screen has left and the panel has closed. Only the last roll asked for is kept.
    /// </summary>
    private IUiHandle Replace(CCSPlayerController player, RandomizerOptions options)
    {
        int slot = player.Slot;
        Unqueue(slot);
        Exit(player);

        UiHandle provisional = new(player) { OnClear = () => Unqueue(slot) };
        _queued[slot] = new Queued(player, options, provisional);
        return provisional;
    }

    /// <summary>Starts the roll waiting on this slot, if it still is and its player is still there.</summary>
    private void StartQueued(int slot)
    {
        if (!_queued.TryGetValue(slot, out Queued? queued))
        {
            return;
        }

        if (queued.Player is not { IsValid: true } || queued.Player.Slot != slot)
        {
            Unqueue(slot);
            return;
        }

        _queued.Remove(slot);
        queued.Handle.Link(Roll(queued.Player, queued.Options));
    }

    /// <summary>Drops the roll waiting on this slot: it never ran, so its callback gets "interrupted".</summary>
    private void Unqueue(int slot)
    {
        if (!_queued.Remove(slot, out Queued? queued))
        {
            return;
        }

        queued.Handle.MarkGone();
        List<RandomizerReel> reels = [.. queued.Options.Reels.Take(_layout.Reels)];
        queued.Options.OnResult?.Invoke(new RandomizerResult(queued.Player, Targets(reels), true));
    }

    private static List<RandomizerItem> Targets(IEnumerable<RandomizerReel> reels) => [.. reels.Select(reel => reel.Items[reel.Target])];

    /// <summary>
    /// Ends the roll for this viewer, interrupted if it had not stopped, then closes the panel. A roll waiting
    /// behind it is dropped too.
    /// </summary>
    public void Hide(CCSPlayerController player)
    {
        if (player is { IsValid: true })
        {
            Unqueue(player.Slot);
            Exit(player);
        }
    }

    public void HideEveryone()
    {
        foreach (CCSPlayerController player in Humans())
        {
            Hide(player);
        }
    }

    /// <summary>Plays the exit once; the panel closes when it ends. No-op while it is already playing.</summary>
    private void Exit(CCSPlayerController player)
    {
        if (!Viewers.TryGetValue(player.Slot, out Viewer? viewer) || viewer.Leaving)
        {
            return;
        }

        viewer.Leaving = true;
        Dismiss(player, viewer, ScreenId);

        // Durations off now, "spin" off once the screen has left (ClearAll): the strips go back in one step.
        if (Panel.IsOpenFor(player))
        {
            for (int i = 0; i < viewer.Shown.Count; i++)
            {
                viewer.Client.Group(player, $"rz_{i}_strip", "dur", null);
            }
        }

        viewer.Deliver(interrupted: true);
    }

    /// <summary>Strips back at rest and nothing lit, so the next open has nothing to undo.</summary>
    public override void ClearAll(CCSPlayerController player)
    {
        if (player is { IsValid: true } && Viewers.TryGetValue(player.Slot, out Viewer? viewer) && Panel.IsOpenFor(player))
        {
            ClientState client = viewer.Client;
            for (int i = 0; i < viewer.Shown.Count; i++)
            {
                client.Group(player, $"rz_{i}_strip", "dur", null);
                client.Class(player, $"rz_{i}_strip", "whirl", false);
                client.Class(player, $"rz_{i}_strip", "spin", false);
                client.Class(player, $"rz_{i}", "done", false);
                client.Class(player, $"rz_{i}_cell_{_layout.WinnerCell}", "won", false);
                client.Class(player, $"rz_card_{i}", "in", false);
                client.Class(player, $"rz_card_{i}", "won", false);
            }

            client.Class(player, ChestId, "shake", false);
            client.Class(player, ChestId, "open", false);

            client.Class(player, ScreenId, "done", false);
        }

        base.ClearAll(player);
    }

    /// <summary>The viewer is gone: a roll waiting behind it starts once the close has reached the client.</summary>
    public override bool Forget(int slot)
    {
        bool tracked = base.Forget(slot);
        if (tracked && _queued.ContainsKey(slot))
        {
            Later(ReopenGapSeconds, () => StartQueued(slot));
        }

        return tracked;
    }

    public override void Dispose()
    {
        foreach (int slot in _queued.Keys.ToList())
        {
            Unqueue(slot);
        }

        base.Dispose();
    }

    /// <summary>Everything but the cells and the durations: texts, styles, which reels are used.</summary>
    private void Paint(CCSPlayerController player, Viewer viewer, RandomizerOptions options, List<Reel> reels)
    {
        ClientState client = viewer.Client;

        client.OptionalText(player, "rz_kicker", options.Kicker);
        client.OptionalText(player, "rz_title", options.Title);
        client.ExtraTexts(player, "rz", options.Texts);
        client.Group(player, ScreenId, "style", Names.StyleOrNeutral(options.Style));
        client.Group(player, ScreenId, "reels", $"reels-{reels.Count}");
        client.Group(player, ScreenId, "mode", ModeClass(options.Mode));
        client.Class(player, ScreenId, "blur", options.Blur && options.Mode == RandomizerMode.Reels);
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
        }
    }

    private static string? ModeClass(RandomizerMode mode) => mode switch
    {
        RandomizerMode.Chest => "mode-chest",
        RandomizerMode.Cards => "mode-cards",
        RandomizerMode.Cascade => "mode-cascade",
        _ => null,
    };

    /// <summary>One card per reel, showing the reel's target: its label, picture, name and style.</summary>
    private void PaintCards(CCSPlayerController player, Viewer viewer, List<Reel> reels)
    {
        ClientState client = viewer.Client;
        for (int i = 0; i < _layout.Reels; i++)
        {
            client.Class(player, $"rz_card_{i}", "hidden", i >= reels.Count);
        }

        foreach (Reel reel in reels)
        {
            RandomizerItem item = reel.Spec.Items[reel.Spec.Target];
            string id = $"rz_card_{reel.Index}";

            client.OptionalText(player, $"{id}_label", reel.Spec.Label);
            client.Text(player, $"{id}_name", item.Name.Trim());
            Fills.Icon(player, client, $"{id}_icon", item.Icon);
            client.Group(player, id, "style", Names.StyleOrNeutral(item.Style));
        }
    }

    /// <summary>
    /// A card mode's draw: the chest's build-up if there is one, then each card "in" and, once it has settled, "won".
    /// The cards are spread over <see cref="RandomizerOptions.Seconds"/>.
    /// </summary>
    private void StartDraw(CCSPlayerController player, Viewer viewer, RandomizerOptions options, List<Reel> reels)
    {
        After(viewer, _layout.SpinDelaySeconds, () =>
        {
            if (!IsCurrent(player, viewer))
            {
                return;
            }

            float first = 0f;
            if (options.Mode == RandomizerMode.Chest)
            {
                viewer.Client.Class(player, ChestId, "shake", true);
                After(viewer, ChestShakeSeconds, () =>
                {
                    if (IsCurrent(player, viewer))
                    {
                        viewer.Client.Class(player, ChestId, "shake", false);
                        viewer.Client.Class(player, ChestId, "open", true);
                    }
                });

                first = ChestShakeSeconds + ChestOpenSeconds;
            }

            // How long the stylesheet takes to bring a card in, per mode: the lock comes right after.
            float settle = options.Mode switch
            {
                RandomizerMode.Chest => 0.45f,
                RandomizerMode.Cards => 0.38f,
                _ => 0.28f,
            };

            float step = Math.Clamp((options.Seconds - first) / reels.Count, MinCardStepSeconds, MaxCardStepSeconds);
            foreach (Reel reel in reels)
            {
                string card = $"rz_card_{reel.Index}";
                float at = first + reel.Index * step;
                After(viewer, at, () => CardClass(player, viewer, card, "in"));
                After(viewer, at + settle, () => CardClass(player, viewer, card, "won"));
            }

            After(viewer, first + (reels.Count - 1) * step + settle + 0.25f, () => Finish(player, viewer, options));
        });
    }

    private void CardClass(CCSPlayerController player, Viewer viewer, string card, string className)
    {
        if (IsCurrent(player, viewer))
        {
            viewer.Client.Class(player, card, className, true);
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
                if (reel.Whirl > 0f)
                {
                    Reel landing = reel;
                    viewer.Client.Class(player, $"{reel.Id}_strip", "whirl", true);
                    After(viewer, reel.Whirl, () => Land(player, viewer, landing));
                }
                else
                {
                    viewer.Client.Class(player, $"{reel.Id}_strip", "spin", true);
                }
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

    private void Land(CCSPlayerController player, Viewer viewer, Reel reel)
    {
        if (IsCurrent(player, viewer))
        {
            viewer.Client.Class(player, $"{reel.Id}_strip", "whirl", false);
            viewer.Client.Class(player, $"{reel.Id}_strip", "spin", true);
        }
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
