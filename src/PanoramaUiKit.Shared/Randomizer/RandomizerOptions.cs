using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// A randomizer: one or two reels side by side, joined by a +. Each scrolls a shuffle of its own items and stops on
/// its <see cref="RandomizerReel.Target"/>, the right one a beat after the left one.
/// <see cref="UiContent.Style"/> and <see cref="UiContent.Classes"/> go on <c>rz_screen</c>;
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

    /// <summary>The left reel, or the only one.</summary>
    public required RandomizerReel Left { get; init; }

    /// <summary>The right reel. Null: one reel, no +.</summary>
    public RandomizerReel? Right { get; init; }

    /// <summary>
    /// How long the left strip scrolls; the right one takes the next of <see cref="RandomizerLayout.Durations"/>
    /// (2 to 10 seconds by default), so it stops after. Snaps to the nearest.
    /// </summary>
    public float Seconds { get; init; } = 4f;

    /// <summary>How long the result stays once every reel has stopped. Zero or less keeps it until the handle is cleared.</summary>
    public float HoldSeconds { get; init; } = 3f;

    /// <summary>Called once, when every reel has stopped (or with <see cref="RandomizerResult.Interrupted"/>). Server thread.</summary>
    public Action<RandomizerResult>? OnResult { get; init; }

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required RandomizerLayout Layout { get; init; }
}
