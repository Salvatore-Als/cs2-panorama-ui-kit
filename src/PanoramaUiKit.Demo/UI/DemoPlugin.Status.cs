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
    private const float StatusRechargeSeconds = 7.3f;
    private const float StatusRechargeFrom = 0.3f;
    private const float StatusTickSeconds = 0.2f;

    /// <summary>
    /// Ability statuses at the bottom centre.
    /// <list type="bullet">
    /// <item><c>one</c>: Time Rewind, READY with its charges.</item>
    /// <item><c>two</c> (default): the same, plus Conditional Invisibility beside it, its TIME LEFT and a pushed bar,
    /// written every 0.1 s, until it runs out and turns HIDDEN.</item>
    /// <item><c>six</c>: six statuses at once, three per row, the bottom row first.</item>
    /// <item><c>timed</c>: timed bars, run by the client. Time Rewind recharges from 30% over 7.3 s, and the
    /// invisibility drains over 6 s. Both are resent every 0.2 s with the current value and the seconds left: the
    /// same run, so the bars must stay smooth and never restart.</item>
    /// </list>
    /// They go after 10 seconds; <c>off</c> takes them away now.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_status", "Ability statuses at the bottom centre. Arguments: one | two (default) | six | timed | off.")]
    [CommandHelper(usage: "[one|two|six|timed|off]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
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
        if (mode == "timed")
        {
            RunTimedStatusDemo(kit, target, loop);
            return;
        }

        if (mode == "six")
        {
            ShowSixStatuses(kit, target);
            return;
        }

        kit.Status.Show(target, ReadyRewind());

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
                kit.Status.Show(target, Invisibility(left, timed: false));
            }

            elapsed += 0.1f;
            return true;
        });
    }

    /// <summary>The timed bars: every tick sends where the bar is and the seconds left, the same run each time.</summary>
    private void RunTimedStatusDemo(IPanoramaUiKit kit, CCSPlayerController target, string loop)
    {
        float elapsed = 0f;
        RunEvery(loop, StatusTickSeconds, () =>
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

            float rechargeLeft = StatusRechargeSeconds - elapsed;
            if (rechargeLeft > 0f)
            {
                float done = elapsed / StatusRechargeSeconds;
                kit.Status.Show(target, new StatusOptions
                {
                    Layout = DemoLayouts.Status,
                    Key = "rewind",
                    Icon = InventoryItems.Rewind,
                    Title = "Time Rewind",
                    State = "Recharging",
                    Label = "Ready in",
                    Value = $"{rechargeLeft:0.0}s",
                    Progress = StatusRechargeFrom + (1f - StatusRechargeFrom) * done,
                    ProgressSeconds = rechargeLeft,
                    ProgressTarget = 1f,
                    Style = UiStyle.Info,
                });
            }
            else
            {
                kit.Status.Show(target, ReadyRewind());
            }

            float visibleLeft = Math.Max(0f, StatusVisibleSeconds - elapsed);
            kit.Status.Show(target, Invisibility(visibleLeft, timed: true));

            elapsed += StatusTickSeconds;
            return true;
        });
    }

    /// <summary>Six at once: the bottom row fills first, the next three go on the row above.</summary>
    private static void ShowSixStatuses(IPanoramaUiKit kit, CCSPlayerController target)
    {
        StatusOptions[] statuses =
        [
            ReadyRewind(),
            Invisibility(4.2f, timed: false),
            new() { Layout = DemoLayouts.Status, Key = "shield", Icon = InventoryItems.Shield, Title = "Armored", State = "Active", Label = "Points", Value = "40", Style = UiStyle.Info },
            new() { Layout = DemoLayouts.Status, Key = "speed", Icon = InventoryItems.Speed, Title = "Flash", State = "Recharging", Label = "Ready in", Value = "3.2s", Progress = 0.4f, Style = UiStyle.Info },
            new() { Layout = DemoLayouts.Status, Key = "vampire", Icon = InventoryItems.Fangs, Title = "Vampire", State = "Ready", Label = "Charges", Value = "1", Style = UiStyle.Danger },
            new() { Layout = DemoLayouts.Status, Key = "radar", Icon = InventoryItems.Radar, Title = "Radar", State = "Active", Label = "Range", Value = "30m", Style = UiStyle.Success },
        ];

        foreach (StatusOptions status in statuses)
        {
            kit.Status.Show(target, status with { Seconds = StatusDemoSeconds });
        }
    }

    private static StatusOptions ReadyRewind() => new()
    {
        Layout = DemoLayouts.Status,
        Key = "rewind",
        Icon = InventoryItems.Rewind,
        Title = "Time Rewind",
        State = "Ready",
        Label = "Charges",
        Value = "2",
        Style = UiStyle.Success,
    };

    /// <summary>Conditional Invisibility with <paramref name="left"/> seconds left; a timed bar drains on the client.</summary>
    private static StatusOptions Invisibility(float left, bool timed)
    {
        if (left <= 0f)
        {
            return new StatusOptions
            {
                Layout = DemoLayouts.Status,
                Key = "invisibility",
                Icon = InventoryItems.Ghost,
                Title = "Conditional Invisibility",
                State = "Hidden",
                Style = UiStyle.Info,
            };
        }

        float? seconds = null;
        if (timed)
        {
            seconds = left;
        }

        return new StatusOptions
        {
            Layout = DemoLayouts.Status,
            Key = "invisibility",
            Icon = InventoryItems.Ghost,
            Title = "Conditional Invisibility",
            State = "Visible",
            Label = "Time left",
            Value = $"{left:0.0}s",
            Progress = left / StatusVisibleSeconds,
            ProgressSeconds = seconds,
            ProgressTarget = 0f,
            Style = UiStyle.Warn,
        };
    }
}
