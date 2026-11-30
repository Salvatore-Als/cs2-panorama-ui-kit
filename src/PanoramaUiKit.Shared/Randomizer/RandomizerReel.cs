namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// One reel: every item it can show, and the one it stops on. The draw is yours; the reel is the show. The strip is
/// a shuffle of <see cref="Items"/> with <see cref="Target"/> on the cell it stops on.
/// </summary>
public sealed record RandomizerReel
{
    /// <summary>Everything the reel scrolls through. At least one.</summary>
    public required IReadOnlyList<RandomizerItem> Items { get; init; }

    /// <summary>Index in <see cref="Items"/> of the item the reel stops on.</summary>
    public required int Target { get; init; }

    /// <summary>Caption over the reel (Power 01). Slot <c>{s:rz_&lt;reel&gt;_label}</c>. Collapsed when blank.</summary>
    public string? Label { get; init; }
}
