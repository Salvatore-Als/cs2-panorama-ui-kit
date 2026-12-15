namespace PanoramaUiKit.Shared.Squad;

/// <summary>What a member's row shows beside the name. Applied as <c>st-alive|down|revive|dead</c>.</summary>
public enum SquadState
{
    /// <summary>The health bar and the armour.</summary>
    Alive,

    /// <summary>Knocked down: name and bar orange, a body on the ground instead of the armour.</summary>
    Down,

    /// <summary>Being revived: name green, a green fill over the bar run by the client (<see cref="SquadMember.ReviveSeconds"/>), a pulsing cross.</summary>
    Reviving,

    /// <summary>Out: name grey, an empty bar, a hollow dot and a small skull.</summary>
    Dead,
}
