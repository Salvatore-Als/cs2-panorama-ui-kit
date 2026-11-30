using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Status;

/// <summary>
/// A status layout: <see cref="Slots"/> ability statuses at the bottom centre, three side by side per row, the next
/// row above. The bar is a
/// ladder of <see cref="Steps"/> clip classes. Contract "status" (docs/CONTRACTS.md). Declare it once, reuse the instance.
/// </summary>
public sealed class StatusLayout : UiLayout
{
    /// <summary>A status has no transition, so there is no exit to wait for.</summary>
    public StatusLayout()
    {
        ExitSeconds = 0f;
        EntrySeconds = 0f;
    }

    public override string Component => "status";

    /// <summary>Statuses, in show order: the bottom row left to right, then the row above. A new key on a full layout pushes the oldest out.</summary>
    public int Slots { get; init; } = 6;

    /// <summary><c>step-0</c>..<c>step-{Steps}</c> classes: the resolution of <see cref="StatusOptions.Progress"/> is 1/Steps.</summary>
    public int Steps { get; init; } = 50;

    /// <summary>
    /// Longest timed bar the stylesheet has a duration for: <c>ds-1</c>..<c>ds-{MaxTimedSeconds*10}</c>, tenths of a
    /// second, written by <c>python -m uikit durations</c>. A longer run starts as if it had this much left.
    /// </summary>
    public float MaxTimedSeconds { get; init; } = 60f;
}
