namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// How a randomizer shows the picks. The draw is the same in every mode: <see cref="RandomizerReel.Target"/> of each
/// reel, in order. Only <see cref="Reels"/> scrolls through the other items; the three card modes show one card per
/// reel, with the reel's label, the target's picture and its name.
/// </summary>
public enum RandomizerMode
{
    /// <summary>Reels side by side: each whirls, then lands on its target, left to right.</summary>
    Reels,

    /// <summary>A chest shakes and opens; the cards come out of it one by one and line up.</summary>
    Chest,

    /// <summary>The cards are dealt face down and turned over one by one.</summary>
    Cards,

    /// <summary>The cards drop into place one by one.</summary>
    Cascade,
}
