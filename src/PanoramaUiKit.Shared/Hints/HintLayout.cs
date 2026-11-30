using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Hints;

/// <summary>
/// A hint layout: a stack of <see cref="Depth"/> hints on each edge of <see cref="Placements"/>. The bar is a ladder
/// of <see cref="Steps"/> clip classes. Contract "hint" (docs/CONTRACTS.md). Declare it once, reuse the instance.
/// </summary>
public sealed class HintLayout : UiLayout
{
    public static readonly IReadOnlyList<HintPlacement> AllPlacements = Enum.GetValues<HintPlacement>();

    /// <summary>A hint has no transition, so there is no exit to wait for.</summary>
    public HintLayout()
    {
        ExitSeconds = 0f;
        EntrySeconds = 0f;
    }

    public override string Component => "hint";

    /// <summary>Edges the layout has a stack for. A hint asking for another uses the first one.</summary>
    public IReadOnlyList<HintPlacement> Placements { get; init; } = AllPlacements;

    /// <summary>Hints per edge. A new key on a full edge pushes the oldest hint of that edge out.</summary>
    public int Depth { get; init; } = 4;

    /// <summary><c>step-0</c>..<c>step-{Steps}</c> classes: the resolution of <see cref="HintOptions.Progress"/> is 1/Steps.</summary>
    public int Steps { get; init; } = 50;

    /// <summary>
    /// Longest timed bar the stylesheet has a duration for: <c>ds-1</c>..<c>ds-{MaxTimedSeconds*10}</c>, tenths of a
    /// second, written by <c>python -m uikit durations</c>. A longer run starts as if it had this much left.
    /// </summary>
    public float MaxTimedSeconds { get; init; } = 60f;
}
