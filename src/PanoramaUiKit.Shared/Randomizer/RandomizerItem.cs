using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// One item of a reel: <see cref="Name"/> in <c>{s:rz_&lt;reel&gt;_cell_&lt;n&gt;_name}</c>, <see cref="Icon"/> as
/// <c>icon-&lt;name&gt;</c> on <c>rz_&lt;reel&gt;_cell_&lt;n&gt;_icon</c>, <see cref="Style"/> as <c>style-*</c> on the cell.
/// </summary>
/// <param name="Name">The text of the cell.</param>
/// <param name="Icon">An <c>InventoryItems</c> name. Blank: no picture.</param>
/// <param name="Style">See <see cref="UiStyle"/>: the cell's accent once it has won.</param>
/// <param name="Tag">Yours: comes back untouched in <see cref="RandomizerResult"/>.</param>
public sealed record RandomizerItem(string Name, string? Icon = null, string Style = UiStyle.Neutral, object? Tag = null);
