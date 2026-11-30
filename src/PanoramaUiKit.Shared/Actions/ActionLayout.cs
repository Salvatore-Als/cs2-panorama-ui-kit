using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Actions;

/// <summary>
/// An action layout: one stack of <see cref="Rows"/> key prompts per <see cref="Placements"/> entry,
/// <c>ac_&lt;p&gt;_0</c>..<c>ac_&lt;p&gt;_{Rows-1}</c>. A held prompt fills its keycap: a ladder of <see cref="Steps"/>
/// clip classes (a pushed value) plus <c>dur-N</c> classes (a fill that runs by itself). Contract "action"
/// (docs/CONTRACTS.md).
/// </summary>
public sealed class ActionLayout : UiLayout
{
    public static readonly IReadOnlyList<ActionPlacement> AllPlacements = Enum.GetValues<ActionPlacement>();

    /// <summary>The <c>dur-*</c> classes the bundled stylesheet defines, in milliseconds.</summary>
    public static readonly IReadOnlyList<int> DefaultDurations = [250, 500, 750, 1000, 1250, 1500, 2000, 2500, 3000, 4000, 5000, 6000, 8000, 10000];

    /// <summary>A prompt has no entry or exit of its own: it is there when <c>hidden</c> goes.</summary>
    public ActionLayout()
    {
        ExitSeconds = 0f;
        EntrySeconds = 0f;
    }

    public override string Component => "action";

    /// <summary>Stacks the layout has. A stack asking for another placement uses the first one.</summary>
    public IReadOnlyList<ActionPlacement> Placements { get; init; } = AllPlacements;

    /// <summary>Prompts per stack. Prompts beyond it are not shown.</summary>
    public int Rows { get; init; } = 3;

    /// <summary><c>step-0</c>..<c>step-{Steps}</c> classes: the resolution of a pushed hold value is 1/Steps.</summary>
    public int Steps { get; init; } = 20;

    /// <summary><c>dur-N</c> classes the fill knows, in milliseconds. A timed hold snaps to the nearest.</summary>
    public IReadOnlyList<int> Durations { get; init; } = DefaultDurations;
}
