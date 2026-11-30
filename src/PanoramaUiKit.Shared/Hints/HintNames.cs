namespace PanoramaUiKit.Shared.Hints;

/// <summary>Enum to layout name mapping. These strings are the contract with the .xml / .css.</summary>
public static class HintNames
{
    public static string Code(this HintPlacement placement) => placement switch
    {
        HintPlacement.Left => "l",
        HintPlacement.Right => "r",
        _ => "l",
    };

    /// <summary>Hint id: <c>h_l_0</c>, the first hint of the left edge. Every other slot of the hint is this plus a suffix.</summary>
    public static string HintId(HintPlacement placement, int index) => $"h_{placement.Code()}_{index}";
}
