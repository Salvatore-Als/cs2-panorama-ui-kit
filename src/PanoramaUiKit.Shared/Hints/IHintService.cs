using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Hints;

/// <summary>
/// Sticky hints down the left or right edge, keyed per player. A Show with a key that is up rewrites it in place,
/// so it is safe to call every tick; a new key goes under the others, and pushes the oldest out of a full edge.
/// A hint leaves its place to the ones under it when it is hidden.
/// </summary>
public interface IHintService
{
    IUiHandle Show(CCSPlayerController player, HintOptions options);

    /// <summary>Same hint to every connected human.</summary>
    void ShowAll(HintOptions options);

    /// <summary>Hides this player's hint with that key, or every hint when null. Null layout = on every hint layout.</summary>
    void Hide(CCSPlayerController player, string? key = null, HintLayout? layout = null);

    void HideAll(string? key = null, HintLayout? layout = null);
}
