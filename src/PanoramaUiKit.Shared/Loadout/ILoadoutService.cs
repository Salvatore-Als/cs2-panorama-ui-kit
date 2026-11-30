using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Loadout;

/// <summary>
/// The loadout screen: a headline and the player's powers, centred. One per player: a Show while it is up
/// rewrites it in place.
/// </summary>
public interface ILoadoutService
{
    IUiHandle Show(CCSPlayerController player, LoadoutOptions options);

    /// <summary>Same loadout to every connected human.</summary>
    void ShowAll(LoadoutOptions options);

    /// <summary>Slides it out. Null layout = every loadout layout.</summary>
    void Hide(CCSPlayerController player, LoadoutLayout? layout = null);

    void HideAll(LoadoutLayout? layout = null);
}
