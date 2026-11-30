using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Actions;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    private const float ActionHoldSeconds = 2f;
    private const float ActionPushStep = 0.25f;

    /// <summary>What the action demo shows each caller: every verb changes one thing and repaints.</summary>
    private sealed class ActionDemoState
    {
        public ActionPlacement Placement = ActionPlacement.Right;
        public ActionSize Size = ActionSize.Medium;
        public string? Look;
        public string Accent = UiStyle.Gold;
        public string TextStyle = UiStyle.Neutral;
        public int Count = 1;
        public int Weapon;

        /// <summary>Bumped by every hold, cancel and push: a pending completion of an older one does nothing.</summary>
        public int Run;
    }

    private static readonly string[] ActionDemoWeapons = ["CZ75-Auto", "AK-47", "AWP", "Desert Eagle", "M4A1-S"];

    private static readonly (string Name, IReadOnlyList<string> Keys)[] ActionKeyGroups =
    [
        ("letters", ActionKeys.All.Where(k => k.Length == 1 && char.IsAsciiLetter(k[0])).ToList()),
        ("digits", ActionKeys.All.Where(k => k.Length == 1 && char.IsAsciiDigit(k[0])).ToList()),
        ("fkeys", ActionKeys.All.Where(k => k.Length >= 2 && k[0] == 'f' && char.IsAsciiDigit(k[1])).ToList()),
        ("specials", [ActionKeys.Escape, ActionKeys.Tab, ActionKeys.CapsLock, ActionKeys.Shift, ActionKeys.Ctrl, ActionKeys.Alt,
            ActionKeys.Space, ActionKeys.Enter, ActionKeys.Backspace, ActionKeys.Insert, ActionKeys.Delete, ActionKeys.Home,
            ActionKeys.End, ActionKeys.PageUp, ActionKeys.PageDown, ActionKeys.Up, ActionKeys.Down, ActionKeys.Left, ActionKeys.Right]),
        ("mouse", [ActionKeys.Mouse1, ActionKeys.Mouse2, ActionKeys.Mouse3, ActionKeys.Mouse4, ActionKeys.Mouse5,
            ActionKeys.WheelUp, ActionKeys.WheelDown]),
        ("numpad", ActionKeys.All.Where(k => k.StartsWith("kp", StringComparison.Ordinal)).ToList()),
    ];

    private readonly Dictionary<int, ActionDemoState> _actions = new();

    /// <summary>
    /// Key prompts. Every verb changes one thing of the caller's stack and repaints it in place:
    /// <list type="bullet">
    /// <item><c>1|2|3</c>: that many stacked prompts ([E] Pick up, [R] Reload, HOLD [F] Search).</item>
    /// <item><c>at right|left|above|below|bottom</c>, <c>size sm|md|lg</c>, <c>look none|plate|minimal|neon</c>,
    /// <c>accent &lt;style&gt;</c> (ring and sub-label), <c>text &lt;style&gt;</c> (label colour).</item>
    /// <item><c>update</c>: another weapon in the sub-label, same stack.</item>
    /// <item><c>hold [seconds]</c>: the ring of the hold prompt runs, then completes; <c>cancel</c> lets go of it;
    /// <c>push</c> fills it from the server in steps.</item>
    /// <item><c>keys [letters|digits|fkeys|specials|mouse|numpad]</c>: walks through every shipped key, three a second.</item>
    /// <item><c>off</c>: hides it.</item>
    /// </list>
    /// </summary>
    [ConsoleCommand("css_uikit_demo_action", "Key prompts: placements, looks, 1-3 prompts, hold, every key.")]
    [CommandHelper(usage: "[1|2|3 | at <placement> | size <sm|md|lg> | look <name> | accent <style> | text <style> | update | hold [s] | cancel | push | keys [group] | off]",
        whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoAction(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string verb = command.ArgCount > 1 ? command.GetArg(1).ToLowerInvariant() : string.Empty;
        string arg = command.ArgCount > 2 ? command.GetArg(2).ToLowerInvariant() : string.Empty;
        string loop = $"action-keys-{target.Slot}";

        if (!_actions.TryGetValue(target.Slot, out ActionDemoState? state))
        {
            state = new ActionDemoState();
            _actions[target.Slot] = state;
        }

        if (verb == "off")
        {
            StopLoop(loop);
            state.Run++;
            kit.Actions.Hide(target, layout: DemoLayouts.Action);
            return;
        }

        if (verb == "keys")
        {
            ShowActionKeys(kit, target, state, arg, loop);
            return;
        }

        // Anything else is the prompt stack: the key walk stops.
        StopLoop(loop);

        switch (verb)
        {
            case "1" or "2" or "3":
                state.Count = verb[0] - '0';
                break;
            case "at" when TryActionPlacement(arg, out ActionPlacement placement):
                kit.Actions.Hide(target, layout: DemoLayouts.Action);
                state.Placement = placement;
                break;
            case "size":
                state.Size = arg switch { "sm" => ActionSize.Small, "lg" => ActionSize.Large, _ => ActionSize.Medium };
                break;
            case "look":
                state.Look = ActionVariants.All.Contains(arg) ? arg : null;
                break;
            case "accent" when arg.Length > 0:
                state.Accent = arg;
                break;
            case "text" when arg.Length > 0:
                state.TextStyle = arg;
                break;
            case "update":
                state.Weapon = (state.Weapon + 1) % ActionDemoWeapons.Length;
                break;
            case "hold":
                state.Count = 3;
                ShowActionStack(kit, target, state);
                float seconds = float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) && s > 0f
                    ? s
                    : ActionHoldSeconds;
                StartActionHold(kit, target, state, seconds);
                command.ReplyToCommand($"[uikit] action: holding F for {seconds:0.##} s ('cancel' to let go)");
                return;
            case "cancel":
                state.Run++;
                kit.Actions.Release(target, 2, state.Placement, DemoLayouts.Action);
                command.ReplyToCommand("[uikit] action: hold cancelled, ring empty");
                return;
            case "push":
                state.Count = 3;
                ShowActionStack(kit, target, state);
                PushActionHold(kit, target, state, ++state.Run, 0);
                return;
        }

        command.ReplyToCommand($"[uikit] action: {state.Count} prompt(s) {state.Placement}, {state.Size}, look {state.Look ?? "native"}, accent {state.Accent}");
        ShowActionStack(kit, target, state);
    }

    /// <summary>The caller's stack; <paramref name="done"/> replaces the hold prompt's text once it completed.</summary>
    private static void ShowActionStack(IPanoramaUiKit kit, CCSPlayerController player, ActionDemoState state, string? done = null)
    {
        List<ActionPrompt> prompts =
        [
            new(ActionKeys.E, "Pick up") { Sub = ActionDemoWeapons[state.Weapon], Style = state.Accent },
            new(ActionKeys.R, "Reload") { Style = state.Accent },
            new(ActionKeys.F, done ?? "Search") { Hold = true, Tag = done == null ? "Hold" : null, Sub = done == null ? "crate" : null,
                Style = done == null ? state.Accent : UiStyle.Success },
        ];

        kit.Actions.Show(player, new ActionOptions
        {
            Layout = DemoLayouts.Action,
            Placement = state.Placement,
            Size = state.Size,
            Style = state.TextStyle,
            Classes = state.Look != null ? [state.Look] : null,
            Prompts = prompts.Take(state.Count).ToList(),
        });
    }

    /// <summary>The ring runs on the client; the server completes the action when the time is up.</summary>
    private void StartActionHold(IPanoramaUiKit kit, CCSPlayerController player, ActionDemoState state, float seconds)
    {
        int run = ++state.Run;
        kit.Actions.Hold(player, 2, seconds, state.Placement, DemoLayouts.Action);
        Later(seconds, () =>
        {
            if (state.Run != run || player is not { IsValid: true })
            {
                return;
            }

            ShowActionStack(kit, player, state, done: "Searched");
            kit.Actions.SetProgress(player, 2, 1f, state.Placement, DemoLayouts.Action);
        });
    }

    /// <summary>The ring pushed by the server, a step every quarter second, then completed.</summary>
    private void PushActionHold(IPanoramaUiKit kit, CCSPlayerController player, ActionDemoState state, int run, int step)
    {
        if (state.Run != run || player is not { IsValid: true })
        {
            return;
        }

        float value = step / 10f;
        kit.Actions.SetProgress(player, 2, value, state.Placement, DemoLayouts.Action);
        if (value >= 1f)
        {
            ShowActionStack(kit, player, state, done: "Searched");
            return;
        }

        Later(ActionPushStep, () => PushActionHold(kit, player, state, run, step + 1));
    }

    /// <summary>Every shipped key, three at a time, one step a second: each pictogram and glyph can be checked.</summary>
    private void ShowActionKeys(IPanoramaUiKit kit, CCSPlayerController player, ActionDemoState state, string group, string loop)
    {
        List<string> keys = ActionKeyGroups
            .Where(g => group.Length == 0 || g.Name == group)
            .SelectMany(g => g.Keys)
            .ToList();
        if (keys.Count == 0)
        {
            keys = [.. ActionKeys.All];
        }

        int index = 0;
        RunEverySecond(loop, () =>
        {
            if (player is not { IsValid: true } || index >= keys.Count)
            {
                return false;
            }

            List<ActionPrompt> prompts = keys.Skip(index).Take(3)
                .Select(k => new ActionPrompt(k, $"\"{k}\"")
                {
                    Sub = ActionKeys.Art(k).Icon != null ? "picture" : null,
                    Style = state.Accent,
                })
                .ToList();
            index += prompts.Count;

            kit.Actions.Show(player, new ActionOptions
            {
                Layout = DemoLayouts.Action,
                Placement = state.Placement,
                Size = state.Size,
                Style = state.TextStyle,
                Classes = state.Look != null ? [state.Look] : null,
                Prompts = prompts,
            });
            return true;
        });
    }

    private void StopLoop(string key)
    {
        if (_loops.Remove(key, out var timer))
        {
            timer.Kill();
        }
    }

    private static bool TryActionPlacement(string value, out ActionPlacement placement)
    {
        placement = value switch
        {
            "r" or "right" => ActionPlacement.Right,
            "l" or "left" => ActionPlacement.Left,
            "t" or "above" or "top" => ActionPlacement.Above,
            "b" or "below" => ActionPlacement.Below,
            "bc" or "bottom" => ActionPlacement.Bottom,
            _ => (ActionPlacement)(-1),
        };
        return Enum.IsDefined(placement);
    }
}
