using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Inventory;
using PanoramaUiKit.Shared.Status;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    private const float StatusDemoSeconds = 10f;
    private const float StatusVisibleSeconds = 6f;

    /// <summary>
    /// Ability statuses at the bottom centre. <c>one</c>: Time Rewind, READY with its charges. <c>two</c> (default): the
    /// same, plus Conditional Invisibility beside it, its TIME LEFT and bar pushed every 0.1 s until it runs out and
    /// turns HIDDEN. They go after 10 seconds; <c>off</c> takes them away now.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_status", "Ability statuses at the bottom centre. Arguments: one | two (default) | off.")]
    [CommandHelper(usage: "[one|two|off]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoStatus(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = command.GetArg(1).ToLowerInvariant();
        string loop = $"status:{target.Slot}";
        if (mode == "off")
        {
            StopLoop(loop);
            kit.Status.Hide(target, layout: DemoLayouts.Status);
            return;
        }

        kit.Status.Hide(target, layout: DemoLayouts.Status);
        kit.Status.Show(target, new StatusOptions
        {
            Layout = DemoLayouts.Status,
            Key = "rewind",
            Icon = InventoryItems.Rewind,
            Title = "Time Rewind",
            State = "Ready",
            Label = "Charges",
            Value = "2",
            Style = UiStyle.Success,
        });

        bool two = mode != "one";
        float elapsed = 0f;
        RunEvery(loop, 0.1f, () =>
        {
            if (!target.IsValid)
            {
                return false;
            }

            if (elapsed >= StatusDemoSeconds)
            {
                kit.Status.Hide(target, layout: DemoLayouts.Status);
                return false;
            }

            if (two)
            {
                float left = Math.Max(0f, StatusVisibleSeconds - elapsed);
                bool visible = left > 0f;
                kit.Status.Show(target, new StatusOptions
                {
                    Layout = DemoLayouts.Status,
                    Key = "invisibility",
                    Icon = InventoryItems.Ghost,
                    Title = "Conditional Invisibility",
                    State = visible ? "Visible" : "Hidden",
                    Label = visible ? "Time left" : null,
                    Value = visible ? $"{left:0.0}s" : null,
                    Progress = visible ? left / StatusVisibleSeconds : null,
                    Style = visible ? UiStyle.Warn : UiStyle.Info,
                });
            }

            elapsed += 0.1f;
            return true;
        });
    }
}
