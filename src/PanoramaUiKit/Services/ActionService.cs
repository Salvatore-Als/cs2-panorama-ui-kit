using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels;
using PanoramaUiKit.Core;
using PanoramaUiKit.Shared.Actions;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Services;

internal sealed class ActionService(LayoutRegistry registry) : ComponentService<ActionChannel, ActionLayout>(registry), IActionService
{
    public IUiHandle Show(CCSPlayerController player, ActionOptions options)
    {
        ActionLayout layout = options.Layout;
        ActionChannel? channel = Channel(layout);
        string key = Placement(layout, options.Placement).Code();

        // Nothing to prompt, nothing on screen.
        if (options.Prompts.Count == 0)
        {
            channel?.Hide(player, key);
            return Dead;
        }

        ActionContent content = new(options.Prompts.ToList(), options.Size, options.Seconds, options);
        return WhenWarm(channel, player, action => action.Show(player, key, content));
    }

    public void ShowAll(ActionOptions options) => ForEachHuman(player => Show(player, options));

    public void Hold(CCSPlayerController player, int index, float seconds, ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        foreach ((ActionChannel channel, string key) in Stacks(placement, layout))
        {
            channel.Hold(player, key, index, seconds);
        }
    }

    public void SetProgress(CCSPlayerController player, int index, float value, ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        foreach ((ActionChannel channel, string key) in Stacks(placement, layout))
        {
            channel.SetProgress(player, key, index, value);
        }
    }

    public void Release(CCSPlayerController player, int index, ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        foreach ((ActionChannel channel, string key) in Stacks(placement, layout))
        {
            channel.Release(player, key, index);
        }
    }

    public bool IsShowing(CCSPlayerController player, ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        return player is { IsValid: true } && Targets(layout).Any(channel => channel.IsShowing(player, placement?.Code()));
    }

    public void Hide(CCSPlayerController player, ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        foreach (ActionChannel channel in Targets(layout))
        {
            if (placement == null)
            {
                channel.HideAll(player);
            }
            else
            {
                channel.Hide(player, placement.Value.Code());
            }
        }
    }

    public void HideAll(ActionPlacement? placement = null, ActionLayout? layout = null)
    {
        foreach (ActionChannel channel in Targets(layout))
        {
            if (placement == null)
            {
                channel.HideEveryone();
                continue;
            }

            ForEachHuman(player => channel.Hide(player, placement.Value.Code()));
        }
    }

    /// <summary>The placement the layout has: the one asked for, else its first.</summary>
    private static ActionPlacement Placement(ActionLayout layout, ActionPlacement asked)
    {
        if (layout.Placements.Contains(asked) || layout.Placements.Count == 0)
        {
            return asked;
        }

        return layout.Placements[0];
    }

    /// <summary>Every (channel, placement code) a fill call targets: one placement, or each the layout has.</summary>
    private IEnumerable<(ActionChannel Channel, string Key)> Stacks(ActionPlacement? placement, ActionLayout? layout)
    {
        foreach (ActionChannel channel in Targets(layout))
        {
            ActionLayout drawn = (ActionLayout)channel.Layout;
            if (placement != null)
            {
                yield return (channel, Placement(drawn, placement.Value).Code());
                continue;
            }

            foreach (ActionPlacement each in drawn.Placements)
            {
                yield return (channel, each.Code());
            }
        }
    }
}
