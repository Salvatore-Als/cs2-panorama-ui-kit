using System.Reflection;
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

namespace PanoramaUiKit.Demo;

/// <summary>
/// The layout file each demo draws on, named explicitly: there is no default. <c>Name</c> is the
/// file name without folder or extension - <c>uikit_toast</c> is
/// <c>panorama/layout/custom_game/uikit_toast.xml</c>. To draw on your own file, change the name
/// (and the pool sizes if your layout declares other ones, see docs/CONTRACTS.md).
/// </summary>
internal static class DemoLayouts
{
    public static ToastLayout Toast => Theme == UiThemes.Dark ? DarkToast : NightToast;
    private static readonly ToastLayout NightToast = new() { Name = "uikit_toast" };
    private static readonly ToastLayout DarkToast = Themed(NightToast);

    /// <summary>
    /// A toast layout of our own, to try the customisation: the same contract as <see cref="Toast"/> with
    /// another file, another look and only two placements. Its pool sizes are the ones it was built with.
    /// </summary>
    public static readonly ToastLayout NeonToast = new()
    {
        Name = "neon_toast",
        Placements = [ToastPlacement.TopCenter, ToastPlacement.BottomLeft],
        Depth = 3,
    };

    public static BannerLayout Banner => Theme == UiThemes.Dark ? DarkBanner : NightBanner;
    private static readonly BannerLayout NightBanner = new() { Name = "uikit_banner" };
    private static readonly BannerLayout DarkBanner = Themed(NightBanner);

    public static AnnounceLayout Announce => Theme == UiThemes.Dark ? DarkAnnounce : NightAnnounce;
    private static readonly AnnounceLayout NightAnnounce = new() { Name = "uikit_announce" };
    private static readonly AnnounceLayout DarkAnnounce = Themed(NightAnnounce);

    public static AbilityLayout Abilities => Theme == UiThemes.Dark ? DarkAbilities : NightAbilities;
    private static readonly AbilityLayout NightAbilities = new() { Name = "uikit_abilities" };
    private static readonly AbilityLayout DarkAbilities = Themed(NightAbilities);

    public static MatchLayout Match => Theme == UiThemes.Dark ? DarkMatch : NightMatch;
    private static readonly MatchLayout NightMatch = new() { Name = "uikit_match" };
    private static readonly MatchLayout DarkMatch = Themed(NightMatch);

    public static KillFeedLayout KillFeed => Theme == UiThemes.Dark ? DarkKillFeed : NightKillFeed;
    private static readonly KillFeedLayout NightKillFeed = new() { Name = "uikit_killfeed" };
    private static readonly KillFeedLayout DarkKillFeed = Themed(NightKillFeed);

    public static VictoryLayout Victory => Theme == UiThemes.Dark ? DarkVictory : NightVictory;
    private static readonly VictoryLayout NightVictory = new() { Name = "uikit_victory" };
    private static readonly VictoryLayout DarkVictory = Themed(NightVictory);

    public static RouletteLayout Roulette => Theme == UiThemes.Dark ? DarkRoulette : NightRoulette;
    private static readonly RouletteLayout NightRoulette = new() { Name = "uikit_roulette" };
    private static readonly RouletteLayout DarkRoulette = Themed(NightRoulette);

    public static VoteLayout Vote => Theme == UiThemes.Dark ? DarkVote : NightVote;
    private static readonly VoteLayout NightVote = new() { Name = "uikit_vote" };
    private static readonly VoteLayout DarkVote = Themed(NightVote);

    public static PanelLayout Panel => Theme == UiThemes.Dark ? DarkPanel : NightPanel;
    private static readonly PanelLayout NightPanel = new() { Name = "uikit_panel" };
    private static readonly PanelLayout DarkPanel = Themed(NightPanel);

    public static MenuLayout Menu => Theme == UiThemes.Dark ? DarkMenu : NightMenu;
    private static readonly MenuLayout NightMenu = new() { Name = "uikit_menu" };
    private static readonly MenuLayout DarkMenu = Themed(NightMenu);

    public static CardLayout Card => Theme == UiThemes.Dark ? DarkCard : NightCard;
    private static readonly CardLayout NightCard = new() { Name = "uikit_card" };
    private static readonly CardLayout DarkCard = Themed(NightCard);

    public static TargetLayout Target => Theme == UiThemes.Dark ? DarkTarget : NightTarget;
    private static readonly TargetLayout NightTarget = new() { Name = "uikit_target" };
    private static readonly TargetLayout DarkTarget = Themed(NightTarget);

    public static ProgressLayout Progress => Theme == UiThemes.Dark ? DarkProgress : NightProgress;
    private static readonly ProgressLayout NightProgress = new() { Name = "uikit_progress" };
    private static readonly ProgressLayout DarkProgress = Themed(NightProgress);

    public static DialLayout Dial => Theme == UiThemes.Dark ? DarkDial : NightDial;
    private static readonly DialLayout NightDial = new() { Name = "uikit_dial" };
    private static readonly DialLayout DarkDial = Themed(NightDial);

    public static ScreamerLayout Screamer => Theme == UiThemes.Dark ? DarkScreamer : NightScreamer;
    private static readonly ScreamerLayout NightScreamer = new() { Name = "uikit_screamer" };
    private static readonly ScreamerLayout DarkScreamer = Themed(NightScreamer);

    public static OverlayLayout Overlay => Theme == UiThemes.Dark ? DarkOverlay : NightOverlay;
    private static readonly OverlayLayout NightOverlay = new() { Name = "uikit_overlay" };
    private static readonly OverlayLayout DarkOverlay = Themed(NightOverlay);

    public static CompassLayout Compass => Theme == UiThemes.Dark ? DarkCompass : NightCompass;
    private static readonly CompassLayout NightCompass = new() { Name = "uikit_compass" };
    private static readonly CompassLayout DarkCompass = Themed(NightCompass);

    public static InventoryLayout Inventory => Theme == UiThemes.Dark ? DarkInventory : NightInventory;
    private static readonly InventoryLayout NightInventory = new() { Name = "uikit_inventory" };
    private static readonly InventoryLayout DarkInventory = Themed(NightInventory);

    public static ActionLayout Action => Theme == UiThemes.Dark ? DarkAction : NightAction;
    private static readonly ActionLayout NightAction = new() { Name = "uikit_action" };
    private static readonly ActionLayout DarkAction = Themed(NightAction);

    public static ZoneLayout Zone => Theme == UiThemes.Dark ? DarkZone : NightZone;
    private static readonly ZoneLayout NightZone = new() { Name = "uikit_zone" };
    private static readonly ZoneLayout DarkZone = Themed(NightZone);

    public static CommsLayout Comms => Theme == UiThemes.Dark ? DarkComms : NightComms;
    private static readonly CommsLayout NightComms = new() { Name = "uikit_comms" };
    private static readonly CommsLayout DarkComms = Themed(NightComms);

    public static RecapLayout Recap => Theme == UiThemes.Dark ? DarkRecap : NightRecap;
    private static readonly RecapLayout NightRecap = new() { Name = "uikit_recap" };
    private static readonly RecapLayout DarkRecap = Themed(NightRecap);

    public static MinimapLayout Minimap => Theme == UiThemes.Dark ? DarkMinimap : NightMinimap;
    private static readonly MinimapLayout NightMinimap = new() { Name = "uikit_minimap" };
    private static readonly MinimapLayout DarkMinimap = Themed(NightMinimap);

    public static HintLayout Hint => Theme == UiThemes.Dark ? DarkHint : NightHint;
    private static readonly HintLayout NightHint = new() { Name = "uikit_hint" };
    private static readonly HintLayout DarkHint = Themed(NightHint);

    public static StatusLayout Status => Theme == UiThemes.Dark ? DarkStatus : NightStatus;
    private static readonly StatusLayout NightStatus = new() { Name = "uikit_status" };
    private static readonly StatusLayout DarkStatus = Themed(NightStatus);

    public static LoadoutLayout Loadout => Theme == UiThemes.Dark ? DarkLoadout : NightLoadout;
    private static readonly LoadoutLayout NightLoadout = new() { Name = "uikit_loadout" };
    private static readonly LoadoutLayout DarkLoadout = Themed(NightLoadout);

    public static RandomizerLayout Randomizer => Theme == UiThemes.Dark ? DarkRandomizer : NightRandomizer;
    private static readonly RandomizerLayout NightRandomizer = new() { Name = "uikit_randomizer" };
    private static readonly RandomizerLayout DarkRandomizer = Themed(NightRandomizer);

    public static SquadLayout Squad => Theme == UiThemes.Dark ? DarkSquad : NightSquad;
    private static readonly SquadLayout NightSquad = new() { Name = "uikit_squad" };
    private static readonly SquadLayout DarkSquad = Themed(NightSquad);

    /// <summary>Same contract, its own stylesheet: the big map in the centre.</summary>
    public static MinimapLayout BigMap => Theme == UiThemes.Dark ? DarkBigMap : NightBigMap;
    private static readonly MinimapLayout NightBigMap = new() { Name = "uikit_bigmap", Interactive = true, DrawCells = 48, DrawSegments = 256 };
    private static readonly MinimapLayout DarkBigMap = Themed(NightBigMap);

    /// <summary>The theme the demo draws in (css_uikit_demo_theme): <see cref="UiThemes.Night"/> by default.</summary>
    public static string Theme { get; set; } = UiThemes.Night;

    /// <summary>The same layout in the dark theme: a copy named <c>uikit_dark_*</c> (UiThemes.Layout), every other setting kept.</summary>
    private static T Themed<T>(T night) where T : UiLayout
    {
        T copy = (T)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(night, null)!;
        typeof(UiLayout).GetProperty(nameof(UiLayout.Name))!.SetValue(copy, UiThemes.Layout(night.Name, UiThemes.Dark));
        return copy;
    }

    /// <summary>Every layout the demo draws on in the current theme, to spawn them at load and on a switch.</summary>
    public static IEnumerable<UiLayout> All =>
    [
        Toast, NeonToast, Banner, Announce, Abilities, Match, KillFeed, Victory, Roulette, Vote, Panel, Menu, Card, Target, Progress, Dial, Screamer, Overlay,
        Compass, Inventory, Action, Zone, Comms, Recap, Minimap, BigMap, Hint, Status, Loadout, Randomizer, Squad,
    ];
}
