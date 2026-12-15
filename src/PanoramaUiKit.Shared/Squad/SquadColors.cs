namespace PanoramaUiKit.Shared.Squad;

/// <summary>
/// Dot colours the bundled stylesheet has a rule for, beside the <see cref="Common.UiStyle"/> names: pass one as
/// <see cref="SquadMember.Color"/> (<c>style-&lt;name&gt;</c> on the row). The same names as the minimap's marker
/// colours, so a member has the same colour on the list and on the map. A custom layout can add its own.
/// </summary>
public static class SquadColors
{
    public const string Yellow = "yellow";
    public const string Red = "red";
    public const string Green = "green";
    public const string Blue = "blue";
    public const string Pink = "pink";
    public const string Orange = "orange";
    public const string Cyan = "cyan";
    public const string Purple = "purple";
    public const string White = "white";
    public const string Gold = "gold";

    /// <summary>A member without a colour takes the one of its row: the five team colours first, then five more.</summary>
    public static readonly IReadOnlyList<string> Default = [Yellow, Red, Green, Blue, Pink, Orange, Cyan, Purple, White, Gold];
}
