using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// Contract "randomizer": up to <see cref="Reels"/> reels <c>rz_0</c>..<c>rz_{Reels-1}</c> of <see cref="Cells"/> cells each.
/// The stylesheet scrolls a strip far enough to bring cell <see cref="WinnerCell"/> into the frame, so those numbers
/// must be the ones the layout was built with (the <c>reels=</c>, <c>cells=</c> and <c>winner=</c> in its marker).
/// </summary>
public sealed class RandomizerLayout : UiLayout
{
    /// <summary>2 to 12 seconds by half seconds: the <c>dur-N</c> classes (N tenths) the bundled stylesheet has.</summary>
    public static readonly IReadOnlyList<float> DefaultDurations =
        [.. Enumerable.Range(4, 21).Select(half => half / 2f)];

    /// <summary>Exit default matches the bundled stylesheet's transition, plus a margin.</summary>
    public RandomizerLayout()
    {
        ExitSeconds = 0.45f;
    }

    public override string Component => "randomizer";

    /// <summary>Reels the layout has. More in <see cref="RandomizerOptions.Reels"/> are dropped.</summary>
    public int Reels { get; init; } = 8;

    /// <summary>Cells <c>rz_&lt;reel&gt;_cell_0</c>..<c>rz_&lt;reel&gt;_cell_{Cells-1}</c> on each strip.</summary>
    public int Cells { get; init; } = 16;

    /// <summary>The cell a strip stops on. Always the target; the other cells are a shuffle of the reel's items.</summary>
    public int WinnerCell { get; init; } = 12;

    /// <summary>
    /// Seconds a strip can scroll, each a <c>dur-N</c> class (N tenths). <see cref="RandomizerOptions.Seconds"/> snaps to
    /// the nearest for the first reel; each next reel takes the next one, so they stop one after the other.
    /// </summary>
    public IReadOnlyList<float> Durations { get; init; } = DefaultDurations;

    /// <summary>
    /// The landing: how long a strip takes to slow down onto its cell, snapped to the nearest of <see cref="Durations"/>.
    /// Before it the strip loops under <c>whirl</c>. Zero or less for a layout without a <c>whirl</c> class: the strip
    /// then scrolls once, in one transition as long as the roll.
    /// </summary>
    public float LandSeconds { get; init; } = 2f;

    /// <summary>Wait after <c>show</c> before the strips start: the entry transition plus a beat.</summary>
    public float SpinDelaySeconds { get; init; } = 0.5f;
}
