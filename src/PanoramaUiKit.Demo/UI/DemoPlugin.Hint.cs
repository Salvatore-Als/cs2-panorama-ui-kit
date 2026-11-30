using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Hints;
using PanoramaUiKit.Shared.Inventory;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    private const float HintDemoSeconds = 15f;
    private const float HintCooldownSeconds = 6f;
    private const float HintTickSeconds = 0.2f;

    /// <summary>
    /// Three hints on one edge: a ready ability (title and badge), an active buff (with a description), and a cooldown
    /// whose bar is timed, run by the client, then turns READY. The cooldown is resent every 0.2 s with the seconds
    /// left: the same run, so the bar stays smooth while the badge counts down.
    /// They go after 15 seconds; <c>off</c> takes them away now.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_hint", "Sticky hints on an edge. Arguments: left (default) | right | off.")]
    [CommandHelper(usage: "[left|right|off]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoHint(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = command.GetArg(1).ToLowerInvariant();
        string loop = $"hint:{target.Slot}";
        if (mode == "off")
        {
            StopLoop(loop);
            kit.Hints.Hide(target, layout: DemoLayouts.Hint);
            return;
        }

        HintPlacement placement = HintPlacement.Left;
        if (mode == "right")
        {
            placement = HintPlacement.Right;
        }

        kit.Hints.Show(target, new HintOptions
        {
            Layout = DemoLayouts.Hint,
            Key = "teleport",
            Placement = placement,
            Icon = InventoryItems.Teleport,
            Title = "Teleport Behind Enemy",
            Badge = "Ready",
            Style = UiStyle.Success,
        });

        kit.Hints.Show(target, new HintOptions
        {
            Layout = DemoLayouts.Hint,
            Key = "damage",
            Placement = placement,
            Icon = InventoryItems.Fist,
            Title = "Increased Damage",
            Badge = "Active",
            Description = "Damage increased by 98%",
            Style = UiStyle.Warn,
        });

        float elapsed = 0f;
        RunEvery(loop, HintTickSeconds, () =>
        {
            if (!target.IsValid)
            {
                return false;
            }

            if (elapsed >= HintDemoSeconds)
            {
                kit.Hints.Hide(target, layout: DemoLayouts.Hint);
                return false;
            }

            kit.Hints.Show(target, RewindHint(placement, HintCooldownSeconds - elapsed));
            elapsed += HintTickSeconds;
            return true;
        });
    }

    /// <summary>Time Rewind with <paramref name="left"/> seconds of cooldown: a timed bar filling up, then READY.</summary>
    private static HintOptions RewindHint(HintPlacement placement, float left)
    {
        if (left <= 0f)
        {
            return new HintOptions
            {
                Layout = DemoLayouts.Hint,
                Key = "rewind",
                Placement = placement,
                Icon = InventoryItems.Rewind,
                Title = "Time Rewind",
                Badge = "Ready",
                Description = "Press F to rewind 5 seconds",
                Style = UiStyle.Success,
            };
        }

        return new HintOptions
        {
            Layout = DemoLayouts.Hint,
            Key = "rewind",
            Placement = placement,
            Icon = InventoryItems.Rewind,
            Title = "Time Rewind",
            Badge = $"{left:0.0}s",
            Description = "Recharging",
            Progress = 1f - left / HintCooldownSeconds,
            ProgressSeconds = left,
            ProgressTarget = 1f,
            Style = UiStyle.Info,
        };
    }
}
