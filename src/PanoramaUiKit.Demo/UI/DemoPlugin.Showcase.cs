using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Menus;
using PanoramaUiKit.Shared.Minimap;
using PanoramaUiKit.Shared.Overlays;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    /// <summary>
    /// One menu to show every component without typing commands: a sub-menu per group, one entry per demo
    /// and per variant. An entry runs the demo's own command as the caller (css_uikit_demo_&lt;name&gt; args),
    /// so the menu and the console always show the same thing.
    ///
    /// The menu stays open, so you can stack components. Demos that take the mouse or the menu layout
    /// (menu, panel, vote) close it first.
    /// </summary>
    [ConsoleCommand("css_uikit_demo", "Opens the showcase menu: every component, one click each.")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoShowcase(CCSPlayerController? player, CommandInfo command)
    {
        if (TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            kit.Menus.Open(target, ShowcaseRoot());
        }
    }

    private static MenuOptions ShowcaseRoot() => ShowcaseMenu("Panorama UI Kit", "Pick a component to see it", UiStyle.Info,
    [
        MenuEntry.Open("HUD", _ => ShowcaseHud(), "Match bar, compass, zone, minimap, inventory, bars and dials."),
        MenuEntry.Open("Messages", _ => ShowcaseMessages(), "Toasts, banner, announce, cards, hints, comms, kill feed."),
        MenuEntry.Open("Screens", _ => ShowcaseScreens(), "Victory, recap, roulette, randomizer, loadout, screamer, vote, panel, menu."),
        MenuEntry.Open("Full HUD preview", _ => ShowcaseFullHudMenu(),
                       "Everything at once; pick where the zone status goes."),
        MenuEntry.Open("Minimap", _ => ShowcaseMinimap(), "Maps, zones, zoom, your arrow, coloured points, tracked players."),
        MenuEntry.Open("Overlay", _ => ShowcaseOverlay(), "Full-screen effects: frozen, burning, zombie, knocked, other states, custom."),
        Demo("Inventory", "css_uikit_demo_inventory", "Item bar at the bottom; each click changes the selection."),
        MenuEntry.Open("Theme", _ => ShowcaseMenu("Theme", "Every demo draws in it", UiStyle.Info,
        [
            Demo("Night (default)", "css_uikit_demo_theme night", "The night-blue panels: uikit_<component>."),
            Demo("Dark", "css_uikit_demo_theme dark", "CS2's greys and black: uikit_dark_<component>."),
        ])),
        Demo("Diagnostics", "css_panorama_diag", "PanoramaManager's report: open your console to read it."),
        MenuEntry.Button("Clear everything", p =>
        {
            RunDemo(p, "css_uikit_demo_clear");
            RunDemo(p, "css_uikit_demo_minimap off");
            RunDemo(p, "css_uikit_demo_overlay off");
        }, "Removes every kit element on your screen."),
    ]);

    private static MenuOptions ShowcaseHud() => ShowcaseMenu("HUD", "Persistent widgets", UiStyle.Success,
    [
        MenuEntry.Open("Match bar", _ => ShowcaseMenu("Match bar", "40 s countdown", UiStyle.Success,
        [
            Demo("With scores", "css_uikit_demo_match"),
            Demo("Without scores", "css_uikit_demo_match noscore"),
            Demo("Band, no scores", "css_uikit_demo_match noscore band", "Long strip across the top, bar hanging under it."),
            Demo("Band with scores", "css_uikit_demo_match band"),
        ])),
        MenuEntry.Open("Compass", _ => ShowcaseMenu("Compass", "Click again to hide it", UiStyle.Success,
        [
            Demo("Under the HUD, 3 pins", "css_uikit_demo_compass 3"),
            Demo("Under the HUD, 4 pins", "css_uikit_demo_compass 4"),
            Demo("In the band", "css_uikit_demo_compass 3 band", "Pair it with the match bar's band."),
        ])),
        MenuEntry.Open("Zone", _ => ShowcaseMenu("Zone", "Status: waiting, closing, final", UiStyle.Success,
        [
            Demo("Under the HUD", "css_uikit_demo_zone 20"),
            Demo("Under the band", "css_uikit_demo_zone 20 band", "Under the match bar hanging from the band."),
            Demo("Top left", "css_uikit_demo_zone 20 tl"),
            Demo("Top right", "css_uikit_demo_zone 20 tr"),
            Demo("Bottom left", "css_uikit_demo_zone 20 bl"),
            Demo("Bottom right", "css_uikit_demo_zone 20 br"),
            Demo("Right edge", "css_uikit_demo_zone 20 right"),
            Demo("Addon icon slot", "css_uikit_demo_zone 20 slot", "icon-slot-1: empty unless another addon ships it."),
            Demo("Alert alone", "css_uikit_demo_zone alert", "The big card between hazard stripes."),
            Demo("Toggle outside", "css_uikit_demo_zone out"),
            Demo("Hide", "css_uikit_demo_zone off"),
        ])),
        MenuEntry.Open("Minimap", _ => ShowcaseMinimap()),
        MenuEntry.Open("Inventory", _ => ShowcaseMenu("Inventory", "Each show changes the selection", UiStyle.Success,
        [
            Demo("Show / next", "css_uikit_demo_inventory"),
            Demo("Select slot 1", "css_uikit_demo_inventory select 1"),
            Demo("Select slot 3", "css_uikit_demo_inventory select 3"),
            Demo("Hide", "css_uikit_demo_inventory off"),
        ])),
        Demo("Abilities", "css_uikit_demo_abilities", "Cooldown and hold, 12 s."),
        Demo("Progress bars", "css_uikit_demo_progress"),
        Demo("Dials", "css_uikit_demo_dial"),
        MenuEntry.Open("Target text", _ => ShowcaseMenu("Target text", "Around the crosshair", UiStyle.Success,
        [
            Demo("All four", "css_uikit_demo_target"),
            Demo("Above", "css_uikit_demo_target above"),
            Demo("Below", "css_uikit_demo_target below"),
            Demo("Left", "css_uikit_demo_target left"),
            Demo("Right", "css_uikit_demo_target right"),
        ])),
        MenuEntry.Open("Key prompts", _ => ShowcaseAction(), "[E] Pick up: placements, looks, 1-3 prompts, hold, every key."),
        MenuEntry.Open("Ability status", _ => ShowcaseMenu("Ability status", "Bottom centre, up to six", UiStyle.Success,
        [
            Demo("One", "css_uikit_demo_status one", "Time Rewind: READY, CHARGES 2."),
            Demo("Two", "css_uikit_demo_status two", "Plus Conditional Invisibility, its time left and bar."),
            Demo("Six", "css_uikit_demo_status six", "Three per row, the next row above."),
            Demo("Timed bars", "css_uikit_demo_status timed", "Recharge from 30% over 7.3 s, run by the client."),
            Demo("Hide", "css_uikit_demo_status off"),
        ])),
    ]);

    private static MenuOptions ShowcaseAction() => ShowcaseMenu("Key prompts", "Each entry changes one thing of your stack", UiStyle.Success,
    [
        Demo("1 prompt", "css_uikit_demo_action 1"),
        Demo("2 prompts", "css_uikit_demo_action 2"),
        Demo("3 prompts", "css_uikit_demo_action 3"),
        MenuEntry.Open("Placement", _ => ShowcaseMenu("Placement", "Where the stack sits", UiStyle.Success,
        [
            Demo("Right of the crosshair", "css_uikit_demo_action at right"),
            Demo("Left of the crosshair", "css_uikit_demo_action at left"),
            Demo("Above the crosshair", "css_uikit_demo_action at above"),
            Demo("Below the crosshair", "css_uikit_demo_action at below"),
            Demo("Bottom, above the inventory", "css_uikit_demo_action at bottom"),
        ])),
        MenuEntry.Open("Look", _ => ShowcaseMenu("Look", "ActionVariants, classes on the stack", UiStyle.Success,
        [
            Demo("Native (default)", "css_uikit_demo_action look none"),
            Demo("Plate", "css_uikit_demo_action look plate"),
            Demo("Minimal", "css_uikit_demo_action look minimal"),
            Demo("Neon", "css_uikit_demo_action look neon"),
        ])),
        MenuEntry.Open("Accent colour", _ => ShowcaseMenu("Accent colour", "Ring, sub-label and tag (ActionPrompt.Style)", UiStyle.Success,
            [.. new[] { UiStyle.Gold, UiStyle.Neutral, UiStyle.Info, UiStyle.Success, UiStyle.Warn, UiStyle.Danger, UiStyle.Purple }
                .Select(s => Demo(s, $"css_uikit_demo_action accent {s}"))])),
        MenuEntry.Open("Text colour", _ => ShowcaseMenu("Text colour", "The labels (ActionOptions.Style)", UiStyle.Success,
            [.. new[] { UiStyle.Neutral, UiStyle.Info, UiStyle.Success, UiStyle.Warn, UiStyle.Danger, UiStyle.Purple, UiStyle.Gold }
                .Select(s => Demo(s, $"css_uikit_demo_action text {s}"))])),
        MenuEntry.Open("Size", _ => ShowcaseMenu("Size", "size-sm / md / lg", UiStyle.Success,
        [
            Demo("Small", "css_uikit_demo_action size sm"),
            Demo("Medium", "css_uikit_demo_action size md"),
            Demo("Large", "css_uikit_demo_action size lg"),
        ])),
        MenuEntry.Open("Hold", _ => ShowcaseMenu("Hold", "The ring around [F]", UiStyle.Success,
        [
            Demo("Hold 1 s (completes)", "css_uikit_demo_action hold 1"),
            Demo("Hold 2 s (completes)", "css_uikit_demo_action hold 2"),
            Demo("Hold 5 s (completes)", "css_uikit_demo_action hold 5"),
            Demo("Let go (cancel)", "css_uikit_demo_action cancel", "Empties the ring of a running hold."),
            Demo("Pushed by the server", "css_uikit_demo_action push", "SetProgress every 0.25 s."),
        ])),
        Demo("Update in place", "css_uikit_demo_action update", "Another weapon in the sub-label, same stack."),
        MenuEntry.Open("Every key", _ => ShowcaseMenu("Every key", "Three keys a second", UiStyle.Success,
        [
            Demo("All", "css_uikit_demo_action keys"),
            Demo("Letters", "css_uikit_demo_action keys letters"),
            Demo("Digits", "css_uikit_demo_action keys digits"),
            Demo("F-keys", "css_uikit_demo_action keys fkeys"),
            Demo("Specials and arrows", "css_uikit_demo_action keys specials"),
            Demo("Mouse", "css_uikit_demo_action keys mouse"),
            Demo("Numpad", "css_uikit_demo_action keys numpad"),
        ])),
        Demo("Hide", "css_uikit_demo_action off"),
    ]);

    private static MenuOptions ShowcaseMinimap() => ShowcaseMenu("Minimap", "Zones, mate, points of interest", UiStyle.Success,
    [
        Demo("Big map (toggle)", "css_uikit_demo_minimap big", "Centre of the screen: where you are, the zones, everyone."),
        MenuEntry.Open("Maps", _ => ShowcaseMenu("Maps", "Preview a map's picture", UiStyle.Success,
        [
            Demo("Current map", "css_uikit_demo_minimap tr", "Your arrow, everything around you."),
            Demo("Dust II", "css_uikit_demo_minimap tr map de_dust2", "Shipped with the addon."),
            Demo("Mirage", "css_uikit_demo_minimap tr map de_mirage", "Game radar: path not yet verified."),
            Demo("Inferno", "css_uikit_demo_minimap tr map de_inferno"),
            Demo("Nuke", "css_uikit_demo_minimap tr map de_nuke"),
            Demo("Ancient", "css_uikit_demo_minimap tr map de_ancient"),
            Demo("Anubis", "css_uikit_demo_minimap tr map de_anubis"),
            Demo("Overpass", "css_uikit_demo_minimap tr map de_overpass"),
            Demo("Vertigo", "css_uikit_demo_minimap tr map de_vertigo"),
            Demo("Train", "css_uikit_demo_minimap tr map de_train"),
            Demo("Office", "css_uikit_demo_minimap tr map cs_office"),
            Demo("Italy", "css_uikit_demo_minimap tr map cs_italy"),
            Demo("Addon slot 1", "css_uikit_demo_minimap tr map slot-1", "Empty unless another addon ships it."),
        ])),
        Demo("Top right", "css_uikit_demo_minimap tr"),
        Demo("Top left", "css_uikit_demo_minimap tl"),
        Demo("Bottom left", "css_uikit_demo_minimap bl"),
        Demo("Bottom right", "css_uikit_demo_minimap br"),
        Demo("Large, zoom x2", "css_uikit_demo_minimap tr lg zoom 2", "Centred on you, follows you."),
        Demo("Zoom x4", "css_uikit_demo_minimap tr zoom 4"),
        Demo("Shrink the zone", "css_uikit_demo_minimap shrink", "Red zone closes onto the white one over 20 s."),
        Demo("Track other players", "css_uikit_demo_minimap track", "Bots too: kill or kick one and watch its marker."),
        MenuEntry.Open("Your arrow: style", _ => ShowcaseMenu("Your arrow", "The 19 MinimapArrows styles", UiStyle.Success,
            [.. MinimapArrows.All.Select(a => Demo(a, $"css_uikit_demo_minimap tr arrow {a}"))])),
        MenuEntry.Open("Your arrow: size", _ => ShowcaseMenu("Your arrow", "MinimapOptions.SelfScale", UiStyle.Success,
            [.. new[] { "0.5", "0.75", "1", "1.25", "1.5", "2", "2.5" }.Select(s => Demo($"x{s}", $"css_uikit_demo_minimap tr self {s}"))])),
        Demo("Spinning arrow", "css_uikit_demo_minimap spin", "An arrow beside you turns 4 times in 8 s, past north: the rotation glide."),
        Demo("Coloured points", "css_uikit_demo_minimap colors", "One point per MinimapColors colour, in a ring around you."),
        Demo("Follow a list of players", "css_uikit_demo_minimap follow", "TrackPlayersFor with everyone else, one colour each. Again to stop."),
        Demo("Calibrate this map (dev)", "css_uikit_dev", "The kit's dev menu: picture, bounds, landmarks, code, save. Admin.", closeMenu: true),
        Demo("Hide", "css_uikit_demo_minimap off"),
    ]);

    private static MenuOptions ShowcaseOverlay() => ShowcaseMenu("Overlay", "One effect at a time, another replaces it", UiStyle.Warn,
    [
        MenuEntry.Open("Frozen", _ => ShowcaseEffectList("Frozen", e => e.StartsWith("frozen", StringComparison.Ordinal))),
        MenuEntry.Open("Burning", _ => ShowcaseEffectList("Burning", e => e.StartsWith("burn", StringComparison.Ordinal))),
        MenuEntry.Open("Zombie and knocked", _ => ShowcaseEffectList("Zombie and knocked",
            e => e.StartsWith("zombie", StringComparison.Ordinal) || e.StartsWith("knock", StringComparison.Ordinal))),
        MenuEntry.Open("Other states", _ => ShowcaseEffectList("Other states", e => !char.IsDigit(e[^1]))),
        MenuEntry.Open("Custom and checks", _ => ShowcaseMenu("Custom and checks", "Your pictures, and the two plain screens", UiStyle.Warn,
        [
            Demo("debug1 (magenta)", "css_uikit_demo_overlay debug1", "Written in uikit_overlay.css."),
            Demo("debug2 (cyan)", "css_uikit_demo_overlay debug2", "Written in uikit_overlay_fx.css: if only debug1 shows, that file did not load."),
            Demo("debug3 (yellow)", "css_uikit_demo_overlay debug3", "ov_fx itself, no children: the screamer's way."),
            Demo("debug4 (green)", "css_uikit_demo_overlay debug4", "The particle box, a child that is never collapsed."),
            .. Enumerable.Range(1, 6).Select(n => Demo($"custom{n}", $"css_uikit_demo_overlay custom{n}", $"uikit/overlay/custom/custom_{n}.png from your addon.")),
        ])),
        MenuEntry.Open("Transition", _ => ShowcaseMenu("Transition", "OverlayOptions.Transition", UiStyle.Warn,
        [
            Demo("Instant, 3 s", "css_uikit_demo_overlay frozen3 3", "On and off at once."),
            Demo("Fade, 3 s", "css_uikit_demo_overlay frozen3 3 fade", "Fades in, fades out over 0.4 s."),
            Demo("Fade, until off", "css_uikit_demo_overlay burn5 0 fade", "Then Off below: the fade-out runs on a hide too."),
            Demo("Fade, replaced while leaving", "css_uikit_demo_overlay poison 1 fade", "Click again within a second: the new one cancels the exit."),
        ])),
        Demo("Next", "css_uikit_demo_overlay next", "Walks through all the bundled effects."),
        Demo("Previous", "css_uikit_demo_overlay prev"),
        Demo("Off", "css_uikit_demo_overlay off"),
    ]);

    private static MenuOptions ShowcaseEffectList(string title, Func<string, bool> which) =>
        ShowcaseMenu(title, "Click to show it", UiStyle.Warn, [.. OverlayEffects.All.Where(which).Select(e => Demo(e, $"css_uikit_demo_overlay {e}"))]);

    private static MenuOptions ShowcaseMessages() => ShowcaseMenu("Messages", "Timed notices", UiStyle.Warn,
    [
        MenuEntry.Open("Toast", _ => ShowcaseMenu("Toast", "Stacked cards", UiStyle.Warn,
        [
            Demo("Top centre", "css_uikit_demo_toast"),
            Demo("Bottom, every field", "css_uikit_demo_toast bottom"),
            Demo("Several, every style", "css_uikit_demo_toast multi"),
            Demo("Custom layout (neon)", "css_uikit_demo_toast neon"),
        ])),
        Demo("Banner", "css_uikit_demo_banner", "Countdown rewritten in place."),
        Demo("Announce", "css_uikit_demo_announce"),
        Demo("Cards", "css_uikit_demo_card", "One per placement."),
        MenuEntry.Open("Hints", _ => ShowcaseMenu("Hints", "Sticky, on an edge", UiStyle.Warn,
        [
            Demo("Left edge", "css_uikit_demo_hint left", "Ready, active, and a cooldown that fills."),
            Demo("Right edge", "css_uikit_demo_hint right"),
            Demo("Hide", "css_uikit_demo_hint off"),
        ])),
        Demo("Comms", "css_uikit_demo_comms", "Radio transmission, random face."),
        Demo("Comms, villain photo", "css_uikit_demo_comms villain", "Colour photo, untinted."),
        Demo("Kill feed", "css_uikit_demo_killfeed"),
    ]);

    private static MenuOptions ShowcaseScreens() => ShowcaseMenu("Screens", "Full screen and interactive", UiStyle.Danger,
    [
        Demo("Victory", "css_uikit_demo_victory"),
        Demo("Recap, win", "css_uikit_demo_recap win"),
        Demo("Recap, lose", "css_uikit_demo_recap lose"),
        Demo("Recap, duo", "css_uikit_demo_recap duo", "Two player rows instead of one."),
        Demo("Roulette, fast", "css_uikit_demo_roulette fast"),
        Demo("Roulette, slow", "css_uikit_demo_roulette slow"),
        Demo("Randomizer", "css_uikit_demo_randomizer", "Two power reels, then the loadout of what they picked."),
        Demo("Randomizer, one reel", "css_uikit_demo_randomizer one"),
        Demo("Randomizer, four reels", "css_uikit_demo_randomizer four"),
        Demo("Randomizer, eight reels", "css_uikit_demo_randomizer eight", "The most a layout has: the reels narrow."),
        Demo("Randomizer, fast", "css_uikit_demo_randomizer fast"),
        Demo("Loadout, two powers", "css_uikit_demo_loadout two"),
        Demo("Loadout, three powers", "css_uikit_demo_loadout three", "The third with all eight facts."),
        Demo("Loadout, wide", "css_uikit_demo_loadout wide", "Across the screen: the randomizer's result."),
        Demo("Screamer", "css_uikit_demo_screamer"),
        Demo("Vote", "css_uikit_demo_vote", "Closes this menu: the vote takes the mouse.", closeMenu: true),
        Demo("Panel", "css_uikit_demo_panel", "Closes this menu: the panel takes the mouse.", closeMenu: true),
        Demo("Menu demo", "css_uikit_demo_menu", "Replaces this menu.", closeMenu: true),
    ]);

    /// <summary>The whole HUD, the zone status where asked; the minimap takes the top corner the status leaves free.</summary>
    private static MenuOptions ShowcaseFullHudMenu() => ShowcaseMenu("Full HUD preview", "Where does the zone status go?", UiStyle.Info,
    [
        MenuEntry.Button("Under the band", p => ShowcaseFullHud(p, "band", "tr"), "Under the match bar, centred."),
        MenuEntry.Button("Top left", p => ShowcaseFullHud(p, "tl", "tr"), "Minimap top right."),
        MenuEntry.Button("Top right", p => ShowcaseFullHud(p, "tr", "tl"), "Minimap top left."),
        MenuEntry.Button("Bottom left", p => ShowcaseFullHud(p, "bl", "tr")),
        MenuEntry.Button("Bottom right", p => ShowcaseFullHud(p, "br", "tr")),
        Demo("Big map (toggle)", "css_uikit_demo_minimap big", "Over everything, in the centre."),
        MenuEntry.Button("Clear everything", p =>
        {
            RunDemo(p, "css_uikit_demo_clear");
            RunDemo(p, "css_uikit_demo_minimap off");
        }),
    ]);

    private static void ShowcaseFullHud(CCSPlayerController player, string zonePlacement, string minimapCorner)
    {
        RunDemo(player, "css_uikit_demo_match noscore band");
        RunDemo(player, $"css_uikit_demo_minimap {minimapCorner}");
        RunDemo(player, "css_uikit_demo_inventory");
        RunDemo(player, $"css_uikit_demo_zone 20 {zonePlacement}");
        RunDemo(player, "css_uikit_demo_banner");

        // The compass demo toggles: only ask for it when it is not already up.
        if (Kit is { } kit && !kit.Compass.IsShowing(player, DemoLayouts.Compass))
        {
            RunDemo(player, "css_uikit_demo_compass 3 band");
        }
    }

    private static MenuOptions ShowcaseMenu(string title, string subtitle, string style, IReadOnlyList<MenuEntry> entries) => new()
    {
        Layout = DemoLayouts.Menu,
        Title = title,
        Subtitle = subtitle,
        Style = style,
        Entries = entries,
    };

    /// <summary>An entry that runs <paramref name="commandLine"/> as the player, the menu closed first if asked.</summary>
    private static MenuEntry Demo(string label, string commandLine, string? description = null, bool closeMenu = false) =>
        MenuEntry.Button(label, player =>
        {
            if (closeMenu)
            {
                Kit?.Menus.Close(player, DemoLayouts.Menu);
            }

            RunDemo(player, commandLine);
        }, description ?? commandLine);

    /// <summary>Next frame: out of the menu's click handler, so a demo can replace or close the menu.</summary>
    private static void RunDemo(CCSPlayerController player, string commandLine)
    {
        Server.NextFrame(() =>
        {
            if (player.IsValid)
            {
                player.ExecuteClientCommandFromServer(commandLine);
            }
        });
    }
}
