using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Squad;

/// <summary>A squad layout: up to <see cref="Rows"/> members at the bottom left, above the money. Contract "squad".</summary>
public sealed class SquadLayout : UiLayout
{
    /// <summary>The <c>dur-*</c> classes the bundled stylesheet defines for the revive fill.</summary>
    public static readonly IReadOnlyList<int> DefaultDurations = [1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 30];

    /// <summary>The list has no transition of its own, so there is no exit to wait for.</summary>
    public SquadLayout()
    {
        ExitSeconds = 0f;
        EntrySeconds = 0f;
    }

    public override string Component => "squad";

    /// <summary>Rows the layout has. Must match the layout's <c>rows=</c>; members beyond it are not shown.</summary>
    public int Rows { get; init; } = 10;

    /// <summary><c>dur-N</c> classes of the revive fill. A revive's duration snaps to the nearest.</summary>
    public IReadOnlyList<int> Durations { get; init; } = DefaultDurations;
}
