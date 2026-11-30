using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Status;

namespace PanoramaUiKit.Channels;

/// <summary>What a status writes.</summary>
internal sealed record StatusContent(
    string? Title,
    string? State,
    string? Label,
    string? Value,
    string? Icon,
    float? Progress,
    float Seconds,
    UiContent Extras) : KeyedContent(Seconds, Extras);

/// <summary>Ability statuses on one status layout (contract "status"): one row, <c>st_&lt;n&gt;</c> left to right.</summary>
internal sealed class StatusChannel : KeyedChannel<StatusContent>
{
    /// <summary>The row is the only group.</summary>
    public const string Row = "row";

    private readonly int _steps;

    public StatusChannel(BasePlugin plugin, StatusLayout layout) : base(plugin, layout, [Row], layout.Slots)
    {
        _steps = layout.Steps;
    }

    protected override string SlotId(string group, int index) => $"st_{index}";

    protected override void Paint(CCSPlayerController player, ClientState client, string id, StatusContent content)
    {
        client.OptionalText(player, $"{id}_title", content.Title);
        client.OptionalText(player, $"{id}_state", content.State);
        client.OptionalText(player, $"{id}_label", content.Label);
        client.OptionalText(player, $"{id}_value", content.Value);
        Fills.Icon(player, client, $"{id}_icon", content.Icon);
        Fills.Bar(player, client, $"{id}_bar", $"{id}_fill", content.Progress, _steps);
        client.Class(player, id, "has-bar", content.Progress.HasValue);

        client.ExtraTexts(player, id, content.Extras.Texts);
        client.Group(player, id, "style", Names.StyleOrNeutral(content.Extras.Style));
        client.FreeClasses(player, id, content.Extras.Classes);
    }
}
