using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Inventory;
using PanoramaUiKit.Shared.Loadout;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    private static readonly LoadoutEntry ThunderGod = new(
        "Thunder God",
        "Your Zeus has unlimited range and recharges every 6 seconds",
        InventoryItems.Lightning,
        Badge: "Passive",
        Style: UiStyle.Info);

    private static readonly LoadoutEntry TimeRewind = new(
        "Time Rewind",
        "Rewind to where you were seconds ago, manually or to dodge a lethal hit",
        InventoryItems.Rewind,
        Badge: "Active",
        Facts: ["Rewind reaches 5.3s into the past", "Rewinds available: 2"],
        Style: UiStyle.Info);

    private static readonly LoadoutEntry GhostWalk = new(
        "Ghost Walk",
        "Turn invisible while you stand still or walk",
        InventoryItems.Ghost,
        Badge: "Active",
        Facts:
        [
            "Fades in 0.8s", "Breaks on shooting", "Footsteps silenced", "Lasts 6 seconds",
            "Cooldown: 20 seconds", "Charges: 1", "Allies see you", "Knife stays visible",
        ],
        Style: UiStyle.Purple);

    /// <summary>
    /// The loadout screen: <c>two</c> (default) the two powers of the reference, <c>three</c> adds an entry with all
    /// eight facts, <c>wide</c> spreads the two across the screen (the randomizer's result look). Numbered kickers
    /// (POWER 01) are written here, the layout only prints them. 8 seconds.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_loadout", "Loadout screen. Arguments: two (default) | three | wide | off.")]
    [CommandHelper(usage: "[two|three|wide|off]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoLoadout(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = command.GetArg(1).ToLowerInvariant();
        if (mode == "off")
        {
            kit.Loadout.Hide(target, DemoLayouts.Loadout);
            return;
        }

        LoadoutEntry[] entries = mode == "three" ? [ThunderGod, TimeRewind, GhostWalk] : [ThunderGod, TimeRewind];
        ShowDemoLoadout(kit, target, entries, wide: mode == "wide");
    }

    private static void ShowDemoLoadout(IPanoramaUiKit kit, CCSPlayerController target, IReadOnlyList<LoadoutEntry> entries,
                                        bool wide = false)
    {
        string[] counts = ["Zero", "One", "Two", "Three"];
        kit.Loadout.Show(target, new LoadoutOptions
        {
            Layout = DemoLayouts.Loadout,
            Kicker = "Round 3",
            Title = $"{counts[Math.Min(entries.Count, counts.Length - 1)]} powers locked",
            Entries = [.. entries.Select((e, i) => e with { Kicker = $"Power {i + 1:00}" })],
            Style = UiStyle.Info,
            Wide = wide,
            Seconds = 8f,
        });
    }
}
