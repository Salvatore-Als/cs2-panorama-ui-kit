using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Squad;

namespace PanoramaUiKit.Services;

internal sealed class SquadService(LayoutRegistry registry) : ComponentService<SquadChannel, SquadLayout>(registry), ISquadService
{
    public IUiHandle Show(CCSPlayerController player, SquadOptions options)
    {
        SquadChannel? channel = Channel(options.Layout);

        // No one to list, nothing on screen.
        if (options.Members.Count == 0)
        {
            channel?.Hide(player, SquadChannel.Key);
            return Dead;
        }

        SquadContent content = new(options.Members, options.Size, options.Placement, options.RadarSize, options);
        return WhenWarm(channel, player, squad => squad.Show(player, SquadChannel.Key, content));
    }

    public void Hide(CCSPlayerController player, SquadLayout? layout = null)
    {
        foreach (SquadChannel channel in Targets(layout))
        {
            channel.HideAll(player);
        }
    }

    public void HideAll(SquadLayout? layout = null)
    {
        foreach (SquadChannel channel in Targets(layout))
        {
            channel.HideEveryone();
        }
    }
}
