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
    /// <summary>Passive powers: the first reel, and every other reel after it.</summary>
    private static readonly RandomizerItem[] DemoPassives =
    [
        new("Hard Head", InventoryItems.Helmet),
        new("Increased Damage", InventoryItems.Fist, UiStyle.Warn),
        new("Thunder God", InventoryItems.Lightning, UiStyle.Info),
        new("Colossus", InventoryItems.Muscle, UiStyle.Danger),
        new("Shell", InventoryItems.TurtleShell, UiStyle.Success),
        new("Vampire", InventoryItems.Fangs, UiStyle.Danger),
        new("Lynx Eye", InventoryItems.CatEye, UiStyle.Gold),
        new("Silent Steps", InventoryItems.FootstepMute),
    ];

    /// <summary>Active powers: the second reel, and every other reel after it.</summary>
    private static readonly RandomizerItem[] DemoActives =
    [
        new("Full Invisibility", InventoryItems.Ghost, UiStyle.Purple),
        new("Ally Revival", InventoryItems.Defibrillator, UiStyle.Success),
        new("Time Rewind", InventoryItems.Rewind, UiStyle.Info),
        new("Teleport Behind Enemy", InventoryItems.Teleport, UiStyle.Purple),
        new("Flash", InventoryItems.Lightning, UiStyle.Warn),
        new("Wallhack", InventoryItems.XRay, UiStyle.Gold),
        new("Spider-Man", InventoryItems.Web, UiStyle.Info),
        new("Turn Around", InventoryItems.Rotate360),
    ];

    /// <summary>
    /// Reels of powers, a passive and an active one in turn. The targets are drawn here (a mode would draw them its
    /// own way); the reels only show them, and with three reels or fewer the callback puts the picks on the loadout
    /// screen, wide. <c>one</c>, <c>two</c> (default), <c>four</c>, <c>eight</c>: that many reels. <c>fast</c>: two
    /// reels, 2 seconds. <c>slow</c>: two reels, 7 seconds. <c>blur</c>: two reels, blurred while they whirl.
    /// <c>chest</c>, <c>cards</c>, <c>cascade</c>: the card modes, four cards, or as many as the second argument (1 to 8).
    /// </summary>
    [ConsoleCommand("css_uikit_demo_randomizer", "Power reels. Arguments: one | two (default) | four | eight | fast | slow | blur | chest [n] | cards [n] | cascade [n].")]
    [CommandHelper(usage: "[one|two|four|eight|fast|slow|blur|chest|cards|cascade] [count]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoRandomizer(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = command.GetArg(1).ToLowerInvariant();
        int count = 2;
        float seconds = 4f;
        if (mode == "one")
        {
            count = 1;
        }
        else if (mode == "four")
        {
            count = 4;
            seconds = 3f;
        }
        else if (mode == "eight")
        {
            count = 8;
            seconds = 2.5f;
        }
        else if (mode == "fast")
        {
            seconds = 2f;
        }
        else if (mode == "slow")
        {
            seconds = 7f;
        }

        RandomizerMode draw = mode switch
        {
            "chest" => RandomizerMode.Chest,
            "cards" => RandomizerMode.Cards,
            "cascade" => RandomizerMode.Cascade,
            _ => RandomizerMode.Reels,
        };

        if (draw != RandomizerMode.Reels)
        {
            count = int.TryParse(command.GetArg(2), out int asked) ? Math.Clamp(asked, 1, 8) : 4;
        }

        List<RandomizerReel> reels = [];
        for (int i = 0; i < count; i++)
        {
            RandomizerItem[] items = DemoPassives;
            string label = "Passive";
            if (i % 2 == 1)
            {
                items = DemoActives;
                label = "Active";
            }

            reels.Add(new RandomizerReel { Items = items, Target = Random.Shared.Next(items.Length), Label = $"{label} {i + 1:00}" });
        }

        string title = $"Rolling {count} powers";
        string result = $"{count} powers locked";
        if (count == 1)
        {
            title = "Rolling your power";
            result = "Power locked";
        }

        kit.Randomizers.Roll(target, new RandomizerOptions
        {
            Layout = DemoLayouts.Randomizer,
            Kicker = "Round 3",
            Title = title,
            ResultTitle = result,
            Reels = reels,
            Mode = draw,
            Blur = mode == "blur",
            Seconds = seconds,
            HoldSeconds = 2.5f,
            Style = UiStyle.Info,
            OnResult = rolled => OnDemoRandomizerResult(kit, rolled),
        });
    }

    /// <summary>What a mode would do with the picks: give them, then show them (the loadout has room for three).</summary>
    private void OnDemoRandomizerResult(IPanoramaUiKit kit, RandomizerResult result)
    {
        if (result.Interrupted || !result.Player.IsValid || result.Items.Count > DemoLayouts.Loadout.Entries)
        {
            return;
        }

        List<LoadoutEntry> entries = [];
        for (int i = 0; i < result.Items.Count; i++)
        {
            RandomizerItem item = result.Items[i];
            string badge = "Passive";
            string description = "Always on.";
            if (i % 2 == 1)
            {
                badge = "Active";
                description = "Press F to use it.";
            }

            entries.Add(new LoadoutEntry(item.Name, description, item.Icon, Badge: badge, Style: UiStyle.Info));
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
