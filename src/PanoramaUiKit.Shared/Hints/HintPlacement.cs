using System.Text.Json.Serialization;

namespace PanoramaUiKit.Shared.Hints;

/// <summary>The screen edge a hint stacks on.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HintPlacement>))]
public enum HintPlacement
{
    Left,
    Right,
}
