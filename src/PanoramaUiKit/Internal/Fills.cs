using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;

namespace PanoramaUiKit.Internal;

/// <summary>Small parts several components draw the same way: a picture class and a pushed clip bar (timed bars: KeyedChannel).</summary>
internal static class Fills
{
    /// <summary><c>icon-&lt;name&gt;</c> on a <c>.uikit-icon</c> panel (uikit_icons.css); <c>hidden</c> without one.</summary>
    public static void Icon(CCSPlayerController player, ClientState client, string panelId, string? icon)
    {
        string? token = Names.Token(icon);
        client.Group(player, panelId, "icon", token == null ? null : $"icon-{token}");
        client.Class(player, panelId, "hidden", token == null);
    }

    /// <summary>A bar pushed by value: <c>step-N</c> on the fill, the track <c>hidden</c> when there is no value.</summary>
    public static void Bar(CCSPlayerController player, ClientState client, string trackId, string fillId, float? value, int steps)
    {
        client.Class(player, trackId, "hidden", !value.HasValue);
        if (value.HasValue)
        {
            int step = (int)Math.Round(Math.Clamp(value.Value, 0f, 1f) * steps);
            client.Group(player, fillId, "step", $"step-{step}");
        }
    }
}
