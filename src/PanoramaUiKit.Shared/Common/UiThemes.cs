namespace PanoramaUiKit.Shared.Common;

/// <summary>
/// The bundled themes. A theme is a set of layout files on the same contracts, written by tools/theme.py:
/// <c>uikit_&lt;component&gt;</c> is <see cref="Night"/>, <c>uikit_dark_&lt;component&gt;</c> is <see cref="Dark"/>.
/// Pick one by naming the layout: <c>new ToastLayout { Name = UiThemes.Layout("uikit_toast", UiThemes.Dark) }</c>.
/// </summary>
public static class UiThemes
{
    /// <summary>The default: a night-blue panel, the hand-written uikit_* files.</summary>
    public const string Night = "night";

    /// <summary>CS2's own HUD: neutral greys and black, the same accents.</summary>
    public const string Dark = "dark";

    public static readonly IReadOnlyList<string> All = [Night, Dark];

    /// <summary>
    /// A bundled layout's name in <paramref name="theme"/>: <c>uikit_toast</c> in dark is <c>uikit_dark_toast</c>.
    /// Night, an unknown theme or a name that is not a bundled one (no <c>uikit_</c> prefix) comes back as it is.
    /// </summary>
    public static string Layout(string name, string theme)
    {
        const string prefix = "uikit_";
        if (theme == Night || !All.Contains(theme) || !name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return name;
        }

        return $"{prefix}{theme}_{name[prefix.Length..]}";
    }
}
