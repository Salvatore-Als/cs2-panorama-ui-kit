using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Loadout;

/// <summary>
/// The powers (perks, roles, modifiers) a player has: a headline and one entry each, centred on the screen.
/// <see cref="UiContent.Style"/> and <see cref="UiContent.Classes"/> go on <c>ld_screen</c>;
/// <see cref="UiContent.Texts"/> are written as <c>ld_&lt;key&gt;</c>.
/// </summary>
public sealed record LoadoutOptions : UiContent
{
    /// <summary>Small line above the headline. Slot <c>{s:ld_kicker}</c>. Collapsed when blank.</summary>
    public string? Kicker { get; init; }

    /// <summary>The headline (TWO POWERS LOCKED). Slot <c>{s:ld_title}</c>. Collapsed when blank.</summary>
    public string? Title { get; init; }

    /// <summary>The entries, top to bottom. More than <see cref="LoadoutLayout.Entries"/> are dropped.</summary>
    public required IReadOnlyList<LoadoutEntry> Entries { get; init; }

    /// <summary>
    /// Across the screen instead of the centred block: headline centred, a + between entries, badges on the right edge.
    /// The look of a randomizer's result. Class <c>wide</c> on <c>ld_screen</c>.
    /// </summary>
    public bool Wide { get; init; }

    /// <summary>Seconds on screen. Zero or less stays until hidden.</summary>
    public float Seconds { get; init; } = 8f;

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required LoadoutLayout Layout { get; init; }
}
