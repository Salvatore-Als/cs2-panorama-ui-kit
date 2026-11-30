using CounterStrikeSharp.API.Core;

namespace PanoramaUiKit.Shared.Randomizer;

/// <summary>What <see cref="RandomizerOptions.OnResult"/> is called with.</summary>
/// <param name="Player">Who rolled. May be gone by now when <paramref name="Interrupted"/>.</param>
/// <param name="Left">The left reel's target, the same instance that was in its items.</param>
/// <param name="Right">The right reel's target, null with one reel.</param>
/// <param name="Interrupted">
/// True when it ended before the reels stopped: cleared, replaced, the player left, or the round restarted.
/// The targets were still yours: award them or not, your call.
/// </param>
public sealed record RandomizerResult(CCSPlayerController Player, RandomizerItem Left, RandomizerItem? Right, bool Interrupted);
