namespace PanoramaUiKit.Shared.Squad;

/// <summary>One row of the list.</summary>
public sealed record SquadMember
{
    /// <summary>The player's name. Slot <c>{s:sq_&lt;n&gt;_name}</c>. Shrinks, then ellipsis, when too long.</summary>
    public required string Name { get; init; }

    /// <summary>Health, 0 to 100: the bar, in 5 % steps. Above 50 green, above 25 orange, red below.</summary>
    public int Health { get; init; } = 100;

    /// <summary>Armour, 0 to 100. Slot <c>{s:sq_&lt;n&gt;_armor}</c>. Zero hides the icon and the amount.</summary>
    public int Armor { get; init; }

    /// <summary>Kevlar and helmet: the double shield instead of the shield (<c>helmet</c>).</summary>
    public bool Helmet { get; init; }

    public SquadState State { get; init; } = SquadState.Alive;

    /// <summary>
    /// <see cref="SquadState.Reviving"/>: seconds the revive takes. The client fills the bar over them, from the Show
    /// that starts it, with no writes while it runs; resending the same member changes nothing. Zero or less: no fill.
    /// Snaps to the nearest of <see cref="SquadLayout.Durations"/>.
    /// </summary>
    public float ReviveSeconds { get; init; }

    /// <summary>Dot colour, a <see cref="SquadColors"/> name. Null: the row's own (<see cref="SquadColors.Default"/>).</summary>
    public string? Color { get; init; }

    /// <summary>The viewer's own row: its name in full white.</summary>
    public bool Self { get; init; }
}
