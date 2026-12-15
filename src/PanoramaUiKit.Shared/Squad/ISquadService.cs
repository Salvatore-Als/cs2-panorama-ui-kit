using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Squad;

/// <summary>
/// A discreet list of players at the bottom left, above the money: dot, name, health bar, armour, and the state
/// (down, reviving, dead). One list per player; a Show rewrites it in place and only sends what changed, so it is
/// safe to call every tick.
/// </summary>
public interface ISquadService
{
    IUiHandle Show(CCSPlayerController player, SquadOptions options);

    /// <summary>Hides this player's list. Null layout = on every squad layout.</summary>
    void Hide(CCSPlayerController player, SquadLayout? layout = null);

    void HideAll(SquadLayout? layout = null);
}
