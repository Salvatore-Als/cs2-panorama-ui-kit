using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Status;

/// <summary>
/// One ability status at the bottom centre:
/// <code>
///      Time Rewind
///   READY  CHARGES 2
///      ━━━━━━
/// </code>
/// Every part but <see cref="Key"/> is optional and collapses on its own. Showing a key that is up rewrites it in
/// place: push it every tick for a countdown. <see cref="UiContent.Style"/> colours the state and the rule or bar;
/// <see cref="UiContent.Classes"/> go on the status (the bundled layouts know <c>plate</c>, a soft dark backing).
/// </summary>
public sealed record StatusOptions : UiContent
{
    /// <summary>Yours: names the status, to rewrite or hide it later. One status per key and player.</summary>
    public required string Key { get; init; }

    /// <summary>The ability's name. Slot <c>{s:st_&lt;n&gt;_title}</c>. Collapsed when blank.</summary>
    public string? Title { get; init; }

    /// <summary>The state, in the style colour (READY, ACTIVE, VISIBLE). Slot <c>{s:st_&lt;n&gt;_state}</c>. Collapsed when blank.</summary>
    public string? State { get; init; }

    /// <summary>Muted word before <see cref="Value"/> (CHARGES, TIME LEFT). Slot <c>{s:st_&lt;n&gt;_label}</c>. Collapsed when blank.</summary>
    public string? Label { get; init; }

    /// <summary>The figure (2, 1.9s). Slot <c>{s:st_&lt;n&gt;_value}</c>. Collapsed when blank.</summary>
    public string? Value { get; init; }

    /// <summary>Small picture before the name: an <c>InventoryItems</c> name, drawn as <c>icon-&lt;name&gt;</c>. None when blank.</summary>
    public string? Icon { get; init; }

    /// <summary>Bar under the status, 0 to 1 (clamped). Null: a short rule in the style colour instead.</summary>
    public float? Progress { get; init; }

    /// <summary>Seconds on screen. Zero or less stays until hidden.</summary>
    public float Seconds { get; init; }

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required StatusLayout Layout { get; init; }
}
