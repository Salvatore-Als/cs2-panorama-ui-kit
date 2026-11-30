namespace PanoramaUiKit.Shared.Actions;

/// <summary>
/// Other looks of the bundled action stylesheet, as classes on the stack: <c>Classes = [ActionVariants.Plate]</c>.
/// None of them is the default: a small light keycap and plain text, as CS2 draws its own prompts.
/// </summary>
public static class ActionVariants
{
    /// <summary>A dark band fading out behind each prompt, a gold edge on the crosshair side.</summary>
    public const string Plate = "plate";

    /// <summary>An outlined keycap and smaller text.</summary>
    public const string Minimal = "minimal";

    /// <summary>A dark keycap with a cyan glow.</summary>
    public const string Neon = "neon";

    public static readonly IReadOnlyList<string> All = [Plate, Minimal, Neon];
}
