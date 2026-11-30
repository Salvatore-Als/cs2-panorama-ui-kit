using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Loadout;

/// <summary>
/// One entry of a loadout, a power for instance:
/// <code>
/// [icon] POWER 01                                   [ PASSIVE ]
///        Thunder God
///        Your Zeus has unlimited range and recharges every 6 seconds
///        | Range: unlimited          | Recharge: 6 s
/// </code>
/// Every part is optional and collapses on its own, but an entry with neither a title nor a description is skipped.
/// </summary>
/// <param name="Title">Slot <c>{s:ld_&lt;e&gt;_title}</c>.</param>
/// <param name="Description">Slot <c>{s:ld_&lt;e&gt;_desc}</c>. Wraps.</param>
/// <param name="Icon">An <c>InventoryItems</c> name, drawn as <c>icon-&lt;name&gt;</c> in the tile. Blank leaves the tile empty.</param>
/// <param name="Kicker">Small line above the title (POWER 01). Slot <c>{s:ld_&lt;e&gt;_kicker}</c>.</param>
/// <param name="Badge">Boxed word on the right (PASSIVE, ACTIVE). Slot <c>{s:ld_&lt;e&gt;_badge}</c>.</param>
/// <param name="Facts">Short facts, two per line, up to <see cref="LoadoutLayout.Facts"/>. Blank ones are skipped.</param>
/// <param name="Style">See <see cref="UiStyle"/>: tile accent, kicker, badge edge and the ticks of the facts.</param>
public sealed record LoadoutEntry(
    string? Title,
    string? Description = null,
    string? Icon = null,
    string? Kicker = null,
    string? Badge = null,
    IReadOnlyList<string>? Facts = null,
    string Style = UiStyle.Neutral);
