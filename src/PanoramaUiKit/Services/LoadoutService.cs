using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Loadout;

namespace PanoramaUiKit.Services;

internal sealed class LoadoutService(LayoutRegistry registry) : ComponentService<LoadoutChannel, LoadoutLayout>(registry), ILoadoutService
{
    public IUiHandle Show(CCSPlayerController player, LoadoutOptions options) =>
        WhenWarm(Channel(options.Layout), player, channel => channel.Show(player, options));

    public void ShowAll(LoadoutOptions options) => ForEachHuman(player => Show(player, options));

    public void Hide(CCSPlayerController player, LoadoutLayout? layout = null)
    {
        foreach (LoadoutChannel channel in Targets(layout))
        {
            channel.Hide(player);
        }
    }

    public void HideAll(LoadoutLayout? layout = null)
    {
        foreach (LoadoutChannel channel in Targets(layout))
        {
            channel.HideEveryone();
        }
    }
}
