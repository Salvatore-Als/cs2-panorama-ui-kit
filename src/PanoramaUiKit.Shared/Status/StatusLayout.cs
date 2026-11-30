using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Status;

/// <summary>
/// A status layout: a row of <see cref="Slots"/> ability statuses at the bottom centre, side by side. The bar is a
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

    /// <summary>Statuses side by side. A new key on a full row pushes the oldest out.</summary>
    public int Slots { get; init; } = 2;

    /// <summary><c>step-0</c>..<c>step-{Steps}</c> classes: the resolution of <see cref="StatusOptions.Progress"/> is 1/Steps.</summary>
    public int Steps { get; init; } = 50;
}
