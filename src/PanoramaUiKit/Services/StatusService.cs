using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Status;

namespace PanoramaUiKit.Services;

internal sealed class StatusService(LayoutRegistry registry) : ComponentService<StatusChannel, StatusLayout>(registry), IStatusService
{
    public IUiHandle Show(CCSPlayerController player, StatusOptions options)
    {
        StatusChannel? channel = Channel(options.Layout);
        if (string.IsNullOrWhiteSpace(options.Key))
        {
            return Dead;
        }

        StatusContent content = new(options.Title, options.State, options.Label, options.Value, options.Icon,
            options.Progress, options.ProgressSeconds, options.ProgressTarget, options.Seconds, options);
        return WhenWarm(channel, player, row => row.Show(player, StatusChannel.Row, options.Key, content));
    }

    public void ShowAll(StatusOptions options) => ForEachHuman(player => Show(player, options));

    public void Hide(CCSPlayerController player, string? key = null, StatusLayout? layout = null)
    {
        foreach (StatusChannel channel in Targets(layout))
        {
            channel.Hide(player, key);
        }
    }

    public void HideAll(string? key = null, StatusLayout? layout = null)
    {
        foreach (StatusChannel channel in Targets(layout))
        {
            channel.HideEveryone(key);
        }
    }
}
