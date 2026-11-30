using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// A randomizer: one to eight reels side by side, joined by a +. Each scrolls a shuffle of its own items and stops on
/// its <see cref="RandomizerReel.Target"/>, left to right, each a beat after the one before. The fewer reels, the
/// wider they are. <see cref="UiContent.Style"/> and <see cref="UiContent.Classes"/> go on <c>rz_screen</c>;
/// <see cref="UiContent.Texts"/> are written as <c>rz_&lt;key&gt;</c>.
/// </summary>
public sealed record RandomizerOptions : UiContent
{
    /// <summary>Slot <c>{s:rz_title}</c> while the reels roll (ROLLING POWERS).</summary>
    public required string Title { get; init; }

    /// <summary>Written over <see cref="Title"/> once every reel has stopped (TWO POWERS LOCKED). Blank keeps the title.</summary>
    public string? ResultTitle { get; init; }

    /// <summary>Slot <c>{s:rz_kicker}</c>. Blank collapses it.</summary>
    public string? Kicker { get; init; }

    /// <summary>The reels, left to right: at least one, at most <see cref="RandomizerLayout.Reels"/> (8 by default).</summary>
    public required IReadOnlyList<RandomizerReel> Reels { get; init; }

    /// <summary>
    /// How long the first strip scrolls. Snaps to the nearest of <see cref="RandomizerLayout.Durations"/> (2 to 12 s by
    /// half seconds); each next reel takes the next duration, so it stops half a second later.
    /// </summary>
    public float Seconds { get; init; } = 4f;

    /// <summary>How long the result stays once every reel has stopped. Zero or less keeps it until the handle is cleared.</summary>
    public float HoldSeconds { get; init; } = 3f;

    /// <summary>Called once, when every reel has stopped (or with <see cref="RandomizerResult.Interrupted"/>). Server thread.</summary>
    public Action<RandomizerResult>? OnResult { get; init; }

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required RandomizerLayout Layout { get; init; }
}
