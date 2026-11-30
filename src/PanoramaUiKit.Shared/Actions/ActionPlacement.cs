using System.Text.Json.Serialization;

namespace PanoramaUiKit.Shared.Actions;

/// <summary>Where a stack of key prompts sits. The crosshair is the screen centre.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ActionPlacement>))]
public enum ActionPlacement
{
    /// <summary>Right of the crosshair, the first prompt level with it. The usual place for "[E] Pick up".</summary>
    Right,

    /// <summary>Left of the crosshair, right-aligned against it.</summary>
    Left,

    /// <summary>Above the crosshair, centred.</summary>
    Above,

    /// <summary>Below the crosshair, centred.</summary>
    Below,

    /// <summary>Bottom centre, above the inventory bar.</summary>
    Bottom,
}

/// <summary>Keycap and text size, applied as <c>size-sm</c>, <c>size-md</c> or <c>size-lg</c> on the stack.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ActionSize>))]
public enum ActionSize
{
    Small,
    Medium,
    Large,
}
