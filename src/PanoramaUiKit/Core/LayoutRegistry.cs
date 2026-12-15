using CounterStrikeSharp.API.Core;
using Microsoft.Extensions.Logging;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Shared.Abilities;
using PanoramaUiKit.Shared.Actions;
using PanoramaUiKit.Shared.Announcements;
using PanoramaUiKit.Shared.Banners;
using PanoramaUiKit.Shared.Cards;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Comms;
using PanoramaUiKit.Shared.Compass;
using PanoramaUiKit.Shared.Dials;
using PanoramaUiKit.Shared.Hints;
using PanoramaUiKit.Shared.Inventory;
using PanoramaUiKit.Shared.KillFeed;
using PanoramaUiKit.Shared.Loadout;
using PanoramaUiKit.Shared.Match;
using PanoramaUiKit.Shared.Menus;
using PanoramaUiKit.Shared.Minimap;
using PanoramaUiKit.Shared.Overlays;
using PanoramaUiKit.Shared.Panels;
using PanoramaUiKit.Shared.Progress;
using PanoramaUiKit.Shared.Randomizer;
using PanoramaUiKit.Shared.Recap;
using PanoramaUiKit.Shared.Roulette;
using PanoramaUiKit.Shared.Screamers;
using PanoramaUiKit.Shared.Squad;
using PanoramaUiKit.Shared.Status;
using PanoramaUiKit.Shared.Targets;
using PanoramaUiKit.Shared.Toasts;
using PanoramaUiKit.Shared.Victory;
using PanoramaUiKit.Shared.Votes;
using PanoramaUiKit.Shared.Zone;

namespace PanoramaUiKit.Core;

/// <summary>
/// One channel (one layout entity) per layout file, whoever asks for it. Spawned on first use.
///
/// Refuses, once and loudly in the log, what would fail silently in game: one file used as two
/// different components, and a layout whose declared shape cannot work. Root ids are derived from
/// the file name (<c>&lt;name&gt;_root</c>), so one file per channel also means one root id per channel:
/// no two layouts can share text slots.
/// </summary>
internal sealed class LayoutRegistry : IDisposable
{
    private readonly BasePlugin _plugin;
    private readonly ILogger _logger;
    private readonly Dictionary<string, LayoutChannel> _channels = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _reported = new();

    public LayoutRegistry(BasePlugin plugin, ILogger logger)
    {
        _plugin = plugin;
        _logger = logger;
        Maps.Changed += () =>
        {
            foreach (MinimapChannel minimap in _channels.Values.OfType<MinimapChannel>())
            {
                minimap.RefreshMaps();
            }
        };
    }

    /// <summary>How each map is drawn on the minimaps (dev, plugin, official), shared by every minimap layout.</summary>
    public MapCatalog Maps { get; } = new();

    public IEnumerable<LayoutChannel> Channels => _channels.Values;

    private readonly List<(LayoutChannel Channel, Action Action)> _waiting = new();

    /// <summary>Raised when a layout entity has to be spawned: a channel was created, or a call is waiting on one.</summary>
    public event Action? WarmWanted;

    /// <summary>Runs <paramref name="action"/> now if the layout entity exists, else once it has been warmed up.</summary>
    public void WhenWarm(LayoutChannel channel, Action action)
    {
        if (channel.IsWarm)
        {
            action();
            return;
        }

        _waiting.Add((channel, action));
        WarmWanted?.Invoke();
    }

    /// <summary>Warms the next layout whose entity is not spawned yet. False when none is left.</summary>
    public bool WarmNext(CCSPlayerController player)
    {
        LayoutChannel? cold = _channels.Values.FirstOrDefault(c => !c.IsWarm);
        if (cold == null)
        {
            return false;
        }

        cold.WarmUp(player);
        if (cold.IsWarm)
        {
            Release(cold);
        }

        return _channels.Values.Any(c => !c.IsWarm);
    }

    /// <summary>Runs the calls that waited for this channel, in the order they came.</summary>
    private void Release(LayoutChannel channel)
    {
        List<Action> ready = _waiting.Where(w => w.Channel == channel).Select(w => w.Action).ToList();
        _waiting.RemoveAll(w => w.Channel == channel);
        foreach (Action action in ready)
        {
            action();
        }
    }

    /// <summary>New map: every layout entity is gone, and the calls that waited for one with it.</summary>
    public void CoolAll()
    {
        _waiting.Clear();
        foreach (LayoutChannel channel in _channels.Values)
        {
            channel.Cool();
        }
    }

    /// <summary>
    /// The channels a call targets: the one for <paramref name="layout"/> (spawned if needed), or with
    /// a null layout every live channel drawing a <typeparamref name="TLayout"/>.
    /// </summary>
    public IReadOnlyList<TChannel> Resolve<TChannel, TLayout>(TLayout? layout)
        where TChannel : LayoutChannel
        where TLayout : UiLayout
    {
        if (layout != null)
        {
            TChannel? channel = Get<TChannel>(layout);
            if (channel == null)
            {
                return [];
            }

            return [channel];
        }

        return _channels.Values.OfType<TChannel>().Where(c => c.Layout is TLayout).ToList();
    }

    /// <summary>The channel for this layout, spawned if needed. Null when refused (already logged).</summary>
    public T? Get<T>(UiLayout layout) where T : LayoutChannel
    {
        if (_channels.TryGetValue(layout.Name, out LayoutChannel? existing))
        {
            if (existing is T typed && existing.Layout.GetType() == layout.GetType())
            {
                // The first declaration of a name wins: a later one with other settings draws with the first's.
                if (existing.Layout is MinimapLayout first && layout is MinimapLayout later
                    && (first.Interactive, first.DrawCells, first.DrawSegments) != (later.Interactive, later.DrawCells, later.DrawSegments)
                    && _reported.Add($"{layout.Name}|settings"))
                {
                    _logger.LogWarning(
                        "Panorama UI Kit: minimap layout '{Name}' was first declared with Interactive={Interactive}, DrawCells={Cells}, DrawSegments={Segments}; a later declaration's settings are ignored.",
                        layout.Name, first.Interactive, first.DrawCells, first.DrawSegments);
                }

                return typed;
            }

            Refuse(layout, $"already used as a '{existing.Layout.Component}' layout");
            return null;
        }

        string? problem = Check(layout);
        if (problem != null)
        {
            Refuse(layout, problem);
            return null;
        }

        LayoutChannel channel = Create(layout);
        _channels[layout.Name] = channel;
        _logger.LogInformation("Panorama UI Kit: {Component} layout '{Name}' spawned ({Path}, root '{Root}')",
            layout.Component, layout.Name, layout.Path, layout.RootPanelId);
        WarmWanted?.Invoke();
        return (T)channel;
    }

    private LayoutChannel Create(UiLayout layout) => layout switch
    {
        ToastLayout toast => new ToastChannel(_plugin, toast),
        BannerLayout => new CardChannel(_plugin, layout, CardBehaviour.Banner),
        AnnounceLayout => new CardChannel(_plugin, layout, CardBehaviour.Announce),
        AbilityLayout abilities => new AbilityChannel(_plugin, abilities),
        MatchLayout match => new MatchChannel(_plugin, match),
        KillFeedLayout feed => new KillFeedChannel(_plugin, feed),
        VictoryLayout victory => new VictoryChannel(_plugin, victory),
        RouletteLayout roulette => new RouletteChannel(_plugin, roulette),
        VoteLayout vote => new VoteChannel(_plugin, vote),
        PanelLayout panel => new PanelChannel(_plugin, panel),
        MenuLayout menu => new MenuChannel(_plugin, menu),
        CardLayout card => new HudCardChannel(_plugin, card),
        TargetLayout target => new TargetChannel(_plugin, target, target.Positions.Select(p => p.Code()).ToList()),
        ProgressLayout progress => new FillChannel(_plugin, progress, progress.Placements.Select(p => p.Code()).ToList(), "pg", progress.Steps, progress.Durations),
        DialLayout dial => new FillChannel(_plugin, dial, dial.Placements.Select(p => p.Code()).ToList(), "dl", dial.Steps, dial.Durations),
        ScreamerLayout screamer => new ScreamerChannel(_plugin, screamer),
        OverlayLayout overlay => new OverlayChannel(_plugin, overlay),
        CompassLayout compass => new CompassChannel(_plugin, compass),
        InventoryLayout inventory => new InventoryChannel(_plugin, inventory),
        ZoneLayout zone => new ZoneChannel(_plugin, zone),
        CommsLayout comms => new CommsChannel(_plugin, comms),
        RecapLayout recap => new RecapChannel(_plugin, recap),
        MinimapLayout minimap => new MinimapChannel(_plugin, minimap, Maps),
        ActionLayout action => new ActionChannel(_plugin, action),
        HintLayout hint => new HintChannel(_plugin, hint),
        StatusLayout status => new StatusChannel(_plugin, status),
        LoadoutLayout loadout => new LoadoutChannel(_plugin, loadout),
        RandomizerLayout randomizer => new RandomizerChannel(_plugin, randomizer),
        SquadLayout squad => new SquadChannel(_plugin, squad),
        _ => throw new ArgumentOutOfRangeException(nameof(layout), layout.GetType().Name, "Unknown layout type"),
    };

    private static string? Check(UiLayout layout)
    {
        if (string.IsNullOrWhiteSpace(layout.Name))
        {
            return "no file name";
        }

        return layout switch
        {
            ToastLayout { Depth: < 1 } => "Depth must be at least 1",
            ToastLayout { Placements.Count: 0 } => "no Placements",
            ToastLayout { Durations.Count: 0 } => "no Durations",
            AbilityLayout { Slots: < 1 } => "Slots must be at least 1",
            AbilityLayout { MaxCooldownSeconds: < 1 } => "MaxCooldownSeconds must be at least 1",
            KillFeedLayout { Rows: < 1 } => "Rows must be at least 1",
            VictoryLayout { Chips: < 0 } => "Chips cannot be negative",
            VoteLayout { Choices: < 2 } => "Choices must be at least 2",
            RouletteLayout { Cells: < 3 } => "Cells must be at least 3",
            RouletteLayout { Durations.Count: 0 } => "no Durations",
            RouletteLayout roulette when roulette.WinnerCell < 0 || roulette.WinnerCell >= roulette.Cells => "WinnerCell must be one of the Cells",
            PanelLayout { Pages: < 1 } => "Pages must be at least 1",
            PanelLayout { Rows: < 1 } => "Rows must be at least 1",
            PanelLayout { Stats: < 0 } => "Stats cannot be negative",
            MenuLayout { Items: < 1 } => "Items must be at least 1",
            MenuLayout { Choices: < 1 } => "Choices must be at least 1",
            CardLayout { Placements.Count: 0 } => "no Placements",
            CardLayout { Lines: < 0 } => "Lines cannot be negative",
            TargetLayout { Positions.Count: 0 } => "no Positions",
            ProgressLayout { Placements.Count: 0 } => "no Placements",
            ProgressLayout { Steps: < 1 } => "Steps must be at least 1",
            ProgressLayout { Durations.Count: 0 } => "no Durations",
            DialLayout { Placements.Count: 0 } => "no Placements",
            DialLayout { Steps: < 1 } => "Steps must be at least 1",
            DialLayout { Durations.Count: 0 } => "no Durations",
            CompassLayout { Pins: < 0 } => "Pins cannot be negative",
            InventoryLayout { Slots: < 1 } => "Slots must be at least 1",
            ZoneLayout { Steps: < 1 } => "Steps must be at least 1",
            ZoneLayout { Durations.Count: 0 } => "no Durations",
            RecapLayout { Stats: < 0 } => "Stats cannot be negative",
            RecapLayout { Rows: < 0 } => "Rows cannot be negative",
            RecapLayout { RowStats: < 0 } => "RowStats cannot be negative",
            MinimapLayout { Grid: < 1 } => "Grid must be at least 1",
            MinimapLayout { Marks: < 0 } => "Marks cannot be negative",
            MinimapLayout { Radii: < 1 } => "Radii must be at least 1",
            MinimapLayout { Durations.Count: 0 } => "no Durations",
            ActionLayout { Placements.Count: 0 } => "no Placements",
            ActionLayout { Rows: < 1 } => "Rows must be at least 1",
            ActionLayout { Steps: < 1 } => "Steps must be at least 1",
            ActionLayout { Durations.Count: 0 } => "no Durations",
            HintLayout { Placements.Count: 0 } => "no Placements",
            HintLayout { Depth: < 1 } => "Depth must be at least 1",
            HintLayout { Steps: < 1 } => "Steps must be at least 1",
            StatusLayout { Slots: < 1 } => "Slots must be at least 1",
            StatusLayout { Steps: < 1 } => "Steps must be at least 1",
            LoadoutLayout { Entries: < 1 } => "Entries must be at least 1",
            LoadoutLayout { Facts: < 0 } => "Facts cannot be negative",
            RandomizerLayout { Reels: < 1 } => "Reels must be at least 1",
            RandomizerLayout { Cells: < 3 } => "Cells must be at least 3",
            RandomizerLayout { Durations.Count: 0 } => "no Durations",
            RandomizerLayout randomizer when randomizer.WinnerCell < 0 || randomizer.WinnerCell >= randomizer.Cells => "WinnerCell must be one of the Cells",
            SquadLayout { Rows: < 1 } => "Rows must be at least 1",
            SquadLayout { Durations.Count: 0 } => "no Durations",
            _ => null,
        };
    }

    private void Refuse(UiLayout layout, string reason)
    {
        if (_reported.Add($"{layout.Name}|{reason}"))
        {
            _logger.LogError("Panorama UI Kit: {Component} layout '{Name}' refused: {Reason}. Nothing will be drawn on it.",
                layout.Component, layout.Name, reason);
        }
    }

    public void ClearAll(CCSPlayerController player)
    {
        foreach (LayoutChannel channel in _channels.Values)
        {
            channel.ClearAll(player);
        }
    }

    public void ClearEveryone()
    {
        foreach (LayoutChannel channel in _channels.Values)
        {
            if (channel is KillFeedChannel feed)
            {
                feed.Clear();
            }
            else if (channel is MatchChannel match)
            {
                match.Hide();
            }
            else
            {
                channel.ClearEveryone();
            }
        }
    }

    public void Forget(int slot)
    {
        foreach (LayoutChannel channel in _channels.Values)
        {
            channel.Forget(slot);
        }
    }

    public void Dispose()
    {
        foreach (LayoutChannel channel in _channels.Values)
        {
            channel.Dispose();
        }

        _channels.Clear();
    }
}
