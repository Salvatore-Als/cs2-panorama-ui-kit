namespace PanoramaUiKit.Shared.Actions;

/// <summary>Enum to layout name mapping. These strings are the contract with the .xml / .css.</summary>
public static class ActionNames
{
    public static string Code(this ActionPlacement placement) => placement switch
    {
        ActionPlacement.Right => "r",
        ActionPlacement.Left => "l",
        ActionPlacement.Above => "t",
        ActionPlacement.Below => "b",
        ActionPlacement.Bottom => "bc",
        _ => "r",
    };

    public static string Class(this ActionSize size) => size switch
    {
        ActionSize.Small => "size-sm",
        ActionSize.Large => "size-lg",
        _ => "size-md",
    };
}
