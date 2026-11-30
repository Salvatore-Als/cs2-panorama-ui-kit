using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Randomizer;

namespace PanoramaUiKit.Services;

internal sealed class RandomizerService(LayoutRegistry registry) : ComponentService<RandomizerChannel, RandomizerLayout>(registry), IRandomizerService
{
    public IUiHandle Roll(CCSPlayerController player, RandomizerOptions options) =>
        WhenWarm(Channel(options.Layout), player, channel => channel.Roll(player, options));

    public void RollAll(RandomizerOptions options) => ForEachHuman(player => Roll(player, options));

    public void Hide(CCSPlayerController player, RandomizerLayout? layout = null)
    {
        foreach (RandomizerChannel channel in Targets(layout))
        {
            channel.Hide(player);
        }
    }

    public void HideAll(RandomizerLayout? layout = null)
    {
        foreach (RandomizerChannel channel in Targets(layout))
        {
            channel.HideEveryone();
        }
    }
}
