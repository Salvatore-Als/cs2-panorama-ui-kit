using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Actions;

/// <summary>
/// One key prompt: a keycap and what it does.
/// <list type="bullet">
/// <item><see cref="Key"/>: the key, a name of <see cref="ActionKeys"/> (<c>ActionKeys.E</c>, <c>ActionKeys.Mouse1</c>).
/// A name it does not know is written on a keycap as given ("X1").</item>
/// <item><see cref="Text"/>: slot <c>{s:ac_&lt;p&gt;_&lt;n&gt;_text}</c>, "Pick up". Blank collapses it.</item>
/// </list>
/// </summary>
public sealed record ActionPrompt(string Key, string Text)
{
    /// <summary>
    /// A word after the text in the prompt's colour, "CZ75-Auto" in "[E] Pick up CZ75-Auto".
    /// Slot <c>{s:ac_&lt;p&gt;_&lt;n&gt;_sub}</c>. Blank collapses it.
    /// </summary>
    public string? Sub { get; init; }

    /// <summary>Small label before the keycap ("HOLD"). Slot <c>{s:ac_&lt;p&gt;_&lt;n&gt;_tag}</c>. Blank collapses it.</summary>
    public string? Tag { get; init; }

    /// <summary>
    /// A held prompt: the keycap shows its fill (class <c>hold</c>), empty until <see cref="Progress"/> is set or
    /// <see cref="IActionService.Hold"/> runs it.
    /// </summary>
    public bool Hold { get; init; }

    /// <summary>Pushed hold value, 0 to 1. Set implies <see cref="Hold"/>. Null leaves the fill as it is (empty, or running).</summary>
    public float? Progress { get; init; }

    /// <summary>The prompt's accent: <c>style-*</c> on the row, the colour of the hold ring, <see cref="Sub"/> and <see cref="Tag"/>.</summary>
    public string Style { get; init; } = UiStyle.Gold;
}

/// <summary>
/// A stack of key prompts at one placement. <see cref="UiContent.Style"/> (the colour of the prompts' text) and
/// <see cref="UiContent.Classes"/> go on <c>ac_&lt;p&gt;</c>: the bundled stylesheet has other looks as classes there,
/// see <see cref="ActionVariants"/>; <see cref="UiContent.Texts"/> are written as
/// <c>ac_&lt;p&gt;_&lt;key&gt;</c>.
/// </summary>
public sealed record ActionOptions : UiContent
{
    /// <summary>Prompts, top to bottom. Only the first layout <c>Rows</c> are shown. Empty hides the stack.</summary>
    public IReadOnlyList<ActionPrompt> Prompts { get; init; } = [];

    /// <summary>Falls back to the layout's first placement when the layout does not have this one.</summary>
    public ActionPlacement Placement { get; init; } = ActionPlacement.Right;

    /// <summary>Keycap and text size. Applied as <c>size-sm|md|lg</c>.</summary>
    public ActionSize Size { get; init; } = ActionSize.Medium;

    /// <summary>Seconds on screen. Zero or less stays until hidden.</summary>
    public float Seconds { get; init; }

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required ActionLayout Layout { get; init; }
}
