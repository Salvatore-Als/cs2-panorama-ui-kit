using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Inventory;
using PanoramaUiKit.Shared.Loadout;
using PanoramaUiKit.Shared.Randomizer;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    /// <summary>Passive powers: the left reel.</summary>
    private static readonly RandomizerItem[] DemoPassives =
    [
        new("Hard Head", InventoryItems.Helmet),
        new("Increased Damage", InventoryItems.Fist, UiStyle.Warn),
        new("Thunder God", InventoryItems.Lightning, UiStyle.Info),
        new("Iron Lungs", InventoryItems.GasMask),
        new("Scavenger", InventoryItems.Backpack, UiStyle.Success),
        new("Second Wind", InventoryItems.Heart, UiStyle.Danger),
    ];

    /// <summary>Active powers: the right reel.</summary>
    private static readonly RandomizerItem[] DemoActives =
    [
        new("Full Invisibility", InventoryItems.Ghost, UiStyle.Purple),
        new("Ally Revival", InventoryItems.Defibrillator, UiStyle.Success),
        new("Time Rewind", InventoryItems.Rewind, UiStyle.Info),
        new("Teleport Behind Enemy", InventoryItems.Teleport, UiStyle.Purple),
        new("Speed Burst", InventoryItems.Speed, UiStyle.Warn),
        new("Slow Time", InventoryItems.Hourglass, UiStyle.Gold),
    ];

    /// <summary>
    /// Two reels, a passive and an active power. The targets are drawn here (a mode would draw them its own way);
    /// the reels only show them, and the callback puts the two picks on the loadout screen.
    /// <c>one</c>: the left reel alone. <c>fast</c>: 2 seconds. <c>slow</c>: 7 seconds.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_randomizer", "Two power reels. Arguments: one | fast | slow.")]
    [CommandHelper(usage: "[one|fast|slow]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoRandomizer(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = command.GetArg(1).ToLowerInvariant();
        float seconds = mode switch
        {
            "fast" => 2f,
            "slow" => 7f,
            _ => 4f,
        };

        bool one = mode == "one";
        kit.Randomizers.Roll(target, new RandomizerOptions
        {
            Layout = DemoLayouts.Randomizer,
            Kicker = "Round 3",
            Title = one ? "Rolling your power" : "Rolling your powers",
            ResultTitle = one ? "Power locked" : "Two powers locked",
            Left = new RandomizerReel { Items = DemoPassives, Target = Random.Shared.Next(DemoPassives.Length), Label = "Passive" },
            Right = one ? null : new RandomizerReel { Items = DemoActives, Target = Random.Shared.Next(DemoActives.Length), Label = "Active" },
            Seconds = seconds,
            HoldSeconds = 2.5f,
            Style = UiStyle.Info,
            OnResult = result => OnDemoRandomizerResult(kit, result),
        });
    }

    /// <summary>What a mode would do with the picks: give them, then show them.</summary>
    private void OnDemoRandomizerResult(IPanoramaUiKit kit, RandomizerResult result)
    {
        if (result.Interrupted || !result.Player.IsValid)
        {
            return;
        }

        List<LoadoutEntry> entries = [new(result.Left.Name, "Always on.", result.Left.Icon, Badge: "Passive", Style: UiStyle.Info)];
        if (result.Right is { } right)
        {
            entries.Add(new LoadoutEntry(right.Name, "Press F to use it.", right.Icon, Badge: "Active", Style: UiStyle.Info));
        }

        // Right after the reels have left: the result, across the screen like the reels were.
        CCSPlayerController target = result.Player;
        Later(DemoLayouts.Randomizer.ExitSeconds + 2.5f, () =>
        {
            if (target.IsValid)
            {
                ShowDemoLoadout(kit, target, entries, wide: true);
            }
        });
    }
}
