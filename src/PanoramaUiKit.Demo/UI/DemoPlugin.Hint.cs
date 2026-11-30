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

    /// <summary>
    /// Three hints on one edge: a ready ability (title and badge), an active buff (with a description), and a cooldown
    /// that fills its bar and turns READY, pushed every 0.2 s: the same key rewritten in place.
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

        HintPlacement placement = mode == "right" ? HintPlacement.Right : HintPlacement.Left;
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
        RunEvery(loop, 0.2f, () =>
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

            float left = HintCooldownSeconds - elapsed;
            bool ready = left <= 0f;
            kit.Hints.Show(target, new HintOptions
            {
                Layout = DemoLayouts.Hint,
                Key = "rewind",
                Placement = placement,
                Icon = InventoryItems.Rewind,
                Title = "Time Rewind",
                Badge = ready ? "Ready" : $"{left:0.0}s",
                Description = ready ? "Press F to rewind 5 seconds" : "Recharging",
                Progress = ready ? null : elapsed / HintCooldownSeconds,
                Style = ready ? UiStyle.Success : UiStyle.Info,
            });

            elapsed += 0.2f;
            return true;
        });
    }
}
