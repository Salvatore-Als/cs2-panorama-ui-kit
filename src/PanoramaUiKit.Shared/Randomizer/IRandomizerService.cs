using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>
/// Randomizer reels. Per player; the targets are chosen by the caller, the reels only show them.
/// </summary>
public interface IRandomizerService
{
    /// <summary>
    /// Plays the reels. A roll while one is running ends the first (its callback gets
    /// <see cref="RandomizerResult.Interrupted"/>) and starts the new one once the screen has left.
    /// Returns a dead handle when there is no reel, or a reel has no items or a target that is not one of them.
    /// </summary>
    IUiHandle Roll(CCSPlayerController player, RandomizerOptions options);

    void RollAll(RandomizerOptions options);

    /// <summary>Ends the roll, running or not. Null layout = every randomizer layout.</summary>
    void Hide(CCSPlayerController player, RandomizerLayout? layout = null);

    void HideAll(RandomizerLayout? layout = null);
}
