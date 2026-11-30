using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Status;

/// <summary>
/// Ability statuses at the bottom centre, keyed per player: up to six, three side by side per row. A Show with a key
/// that is up rewrites it in place, so it is safe to call every tick; a new key goes after the others (to the right,
/// then on the row above), and pushes the oldest out of a full layout.
/// </summary>
public interface IStatusService
{
    IUiHandle Show(CCSPlayerController player, StatusOptions options);

    /// <summary>Same status to every connected human.</summary>
    void ShowAll(StatusOptions options);

    /// <summary>Hides this player's status with that key, or every status when null. Null layout = on every status layout.</summary>
    void Hide(CCSPlayerController player, string? key = null, StatusLayout? layout = null);

    void HideAll(string? key = null, StatusLayout? layout = null);
}
