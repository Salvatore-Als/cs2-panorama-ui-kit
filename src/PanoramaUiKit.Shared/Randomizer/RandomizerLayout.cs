using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// Contract "randomizer": two reels <c>rz_l</c> and <c>rz_r</c> of <see cref="Cells"/> cells each. The stylesheet
/// scrolls a strip far enough to bring cell <see cref="WinnerCell"/> into the frame, so those two numbers must be the
/// ones the layout was built with (the <c>cells=</c> and <c>winner=</c> in its marker).
/// </summary>
public sealed class RandomizerLayout : UiLayout
{
    public static readonly IReadOnlyList<int> DefaultDurations = [2, 3, 4, 5, 6, 7, 8, 9, 10];

    /// <summary>Exit default matches the bundled stylesheet's transition, plus a margin.</summary>
    public RandomizerLayout()
    {
        ExitSeconds = 0.45f;
    }

    public override string Component => "randomizer";

    /// <summary>Cells <c>rz_&lt;reel&gt;_cell_0</c>..<c>rz_&lt;reel&gt;_cell_{Cells-1}</c> on each strip.</summary>
    public int Cells { get; init; } = 20;

    /// <summary>The cell a strip stops on. Always the target; the other cells are a shuffle of the reel's items.</summary>
    public int WinnerCell { get; init; } = 16;

    /// <summary><c>dur-N</c> classes a strip knows. <see cref="RandomizerOptions.Seconds"/> snaps to the nearest.</summary>
    public IReadOnlyList<int> Durations { get; init; } = DefaultDurations;

    /// <summary>Wait after <c>show</c> before the strips start: the entry transition plus a beat.</summary>
    public float SpinDelaySeconds { get; init; } = 0.5f;
}
