using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Hints;

/// <summary>
/// A hint: a toast that stays. Every part but <see cref="Key"/> is optional and collapses on its own.
/// Showing a key that is already up rewrites it in place, where it is: a cooldown can push it every tick.
/// <see cref="UiContent.Style"/> colours the edge, the badge and the bar; <see cref="UiContent.Classes"/> go on the hint.
/// </summary>
public sealed record HintOptions : UiContent
{
    /// <summary>Yours: names the hint, to rewrite or hide it later ("teleport", "dmg-boost"). One hint per key and player.</summary>
    public required string Key { get; init; }

    /// <summary>Slot <c>{s:h_&lt;edge&gt;_&lt;n&gt;_title}</c>. Collapsed when blank.</summary>
    public string? Title { get; init; }

    /// <summary>Boxed word on the right of the title (READY, ACTIVE, 2/3). Slot <c>{s:h_&lt;edge&gt;_&lt;n&gt;_badge}</c>. Collapsed when blank.</summary>
    public string? Badge { get; init; }

    /// <summary>Muted line under the title, wraps. Slot <c>{s:h_&lt;edge&gt;_&lt;n&gt;_desc}</c>. Collapsed when blank.</summary>
    public string? Description { get; init; }

    /// <summary>Picture on the left: an <c>InventoryItems</c> name, drawn as <c>icon-&lt;name&gt;</c> (uikit_icons.css). None when blank.</summary>
    public string? Icon { get; init; }

    /// <summary>Thin bar under the hint, 0 to 1 (clamped). Null: no bar.</summary>
    public float? Progress { get; init; }

    /// <summary>Falls back to the layout's first placement when the layout does not have this one.</summary>
    public HintPlacement Placement { get; init; } = HintPlacement.Left;

    /// <summary>Seconds on screen. Zero or less stays until hidden (the usual case).</summary>
    public float Seconds { get; init; }

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required HintLayout Layout { get; init; }
}
