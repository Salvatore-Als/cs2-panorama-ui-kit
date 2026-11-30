using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Hints;

namespace PanoramaUiKit.Channels;

/// <summary>What a hint writes.</summary>
internal sealed record HintContent(
    string? Title,
    string? Badge,
    string? Description,
    string? Icon,
    float? Progress,
    float? ProgressSeconds,
    float ProgressTarget,
    float Seconds,
    UiContent Extras) : KeyedContent(Seconds, Extras, Progress, ProgressSeconds, ProgressTarget);

/// <summary>Sticky hints on one hint layout (contract "hint"): a stack per edge, <c>h_&lt;edge&gt;_&lt;n&gt;</c>.</summary>
internal sealed class HintChannel : KeyedChannel<HintContent>
{
    public HintChannel(BasePlugin plugin, HintLayout layout)
        : base(plugin, layout, layout.Placements.Select(p => p.Code()).ToList(), layout.Depth, layout.Steps, layout.MaxTimedSeconds)
    {
    }

    protected override string SlotId(string group, int index) => $"h_{group}_{index}";

    protected override void Paint(CCSPlayerController player, ClientState client, string id, HintContent content)
    {
        client.OptionalText(player, $"{id}_title", content.Title);
        client.OptionalText(player, $"{id}_badge", content.Badge);
        client.OptionalText(player, $"{id}_desc", content.Description);
        Fills.Icon(player, client, $"{id}_icon", content.Icon);

        client.ExtraTexts(player, id, content.Extras.Texts);
        client.Group(player, id, "style", Names.StyleOrNeutral(content.Extras.Style));
        client.FreeClasses(player, id, content.Extras.Classes);
    }
}
