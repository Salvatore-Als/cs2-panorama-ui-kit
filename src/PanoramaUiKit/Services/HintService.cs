using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Hints;

namespace PanoramaUiKit.Services;

internal sealed class HintService(LayoutRegistry registry) : ComponentService<HintChannel, HintLayout>(registry), IHintService
{
    public IUiHandle Show(CCSPlayerController player, HintOptions options)
    {
        HintLayout layout = options.Layout;
        HintChannel? channel = Channel(layout);
        if (string.IsNullOrWhiteSpace(options.Key))
        {
            return Dead;
        }

        HintPlacement placement = layout.Placements.Count > 0 ? layout.Placements[0] : options.Placement;
        if (layout.Placements.Contains(options.Placement))
        {
            placement = options.Placement;
        }

        HintContent content = new(options.Title, options.Badge, options.Description, options.Icon, options.Progress,
            options.ProgressSeconds, options.ProgressTarget, options.Seconds, options);
        return WhenWarm(channel, player, hints => hints.Show(player, placement.Code(), options.Key, content));
    }

    public void ShowAll(HintOptions options) => ForEachHuman(player => Show(player, options));

    public void Hide(CCSPlayerController player, string? key = null, HintLayout? layout = null)
    {
        foreach (HintChannel channel in Targets(layout))
        {
            channel.Hide(player, key);
        }
    }

    public void HideAll(string? key = null, HintLayout? layout = null)
    {
        foreach (HintChannel channel in Targets(layout))
        {
            channel.HideEveryone(key);
        }
    }
}
