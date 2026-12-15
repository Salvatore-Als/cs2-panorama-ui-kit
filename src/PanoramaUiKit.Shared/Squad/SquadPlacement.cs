using System.Text.Json.Serialization;
using PanoramaUiKit.Shared.Minimap;

namespace PanoramaUiKit.Shared.Squad;

/// <summary>Where the list sits: <c>at-*</c> on <c>sq_list</c>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SquadPlacement>))]
public enum SquadPlacement
{
    /// <summary>Left edge, under the radar, growing downwards: clear of the chat. The default.</summary>
    UnderRadar,

    /// <summary>Bottom left, just above the money, growing upwards. The game's chat prints over it.</summary>
    AboveMoney,

    /// <summary>Right edge, vertically centred: away from every part of the game's HUD.</summary>
    Right,
}

public static class SquadPlacementExtensions
{
    /// <summary>Class on the list: <c>at-tl</c>, <c>at-bl</c> or <c>at-right</c>.</summary>
    public static string Class(this SquadPlacement placement) => placement switch
    {
        SquadPlacement.AboveMoney => "at-bl",
        SquadPlacement.Right => "at-right",
        _ => "at-tl",
    };

    /// <summary>Class on the list under the radar: <c>radar-sm</c>, <c>radar-md</c> or <c>radar-lg</c>.</summary>
    public static string RadarClass(this MinimapSize size) => size switch
    {
        MinimapSize.Small => "radar-sm",
        MinimapSize.Large => "radar-lg",
        _ => "radar-md",
    };
}
