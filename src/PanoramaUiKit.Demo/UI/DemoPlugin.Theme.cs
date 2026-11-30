using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    /// <summary>
    /// Switches every demo to a theme (UiThemes): night, the default, or dark. What is on screen is cleared, the
    /// theme's layouts are spawned, and the next demo draws on them. Without an argument, the other theme.
    /// </summary>
    [ConsoleCommand("css_uikit_demo_theme", "Switches the demos to a theme: night (default) or dark.")]
    [CommandHelper(usage: "[night|dark]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoTheme(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string asked = command.ArgCount > 1 ? command.GetArg(1).Trim().ToLowerInvariant() : "";
        string theme = UiThemes.All.Contains(asked) ? asked
            : DemoLayouts.Theme == UiThemes.Night ? UiThemes.Dark : UiThemes.Night;

        RunDemo(target, "css_uikit_demo_clear");
        RunDemo(target, "css_uikit_demo_minimap off");
        RunDemo(target, "css_uikit_demo_overlay off");

        DemoLayouts.Theme = theme;
        foreach (UiLayout layout in DemoLayouts.All)
        {
            kit.Preload(layout);
        }

        command.ReplyToCommand($"[uikit] theme: {theme} (the demos now draw on {UiThemes.Layout("uikit_<component>", theme)})");
    }
}
