using System.Text.Json.Serialization;

namespace PanoramaUiKit.Shared.Squad;

/// <summary>Size of the whole list, applied as <c>size-sm</c>, <c>size-md</c>, <c>size-lg</c> or <c>size-xl</c>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SquadSize>))]
public enum SquadSize
{
    Small,
    Medium,
    Large,
    ExtraLarge,
}

public static class SquadNames
{
    public static string Class(this SquadSize size) => size switch
    {
        SquadSize.Small => "size-sm",
        SquadSize.Large => "size-lg",
        SquadSize.ExtraLarge => "size-xl",
        _ => "size-md",
    };
}
