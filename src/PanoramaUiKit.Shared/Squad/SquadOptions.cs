using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Minimap;

namespace PanoramaUiKit.Shared.Squad;

public sealed record SquadOptions : UiContent
{
    /// <summary>The rows, top to bottom. Beyond <see cref="SquadLayout.Rows"/> they are not shown; empty hides the list.</summary>
    public required IReadOnlyList<SquadMember> Members { get; init; }

    /// <summary>Size of the whole list: dots, names, bars, icons. Applied as <c>size-sm|md|lg|xl</c> on <c>sq_list</c>.</summary>
    public SquadSize Size { get; init; } = SquadSize.Medium;

    /// <summary>Where the list sits. Applied as <c>at-tl|bl|right</c> on <c>sq_list</c>.</summary>
    public SquadPlacement Placement { get; init; } = SquadPlacement.UnderRadar;

    /// <summary>
    /// <see cref="SquadPlacement.UnderRadar"/>: the size of the kit's corner minimap at the top left, so the list
    /// hangs just under it (<c>radar-sm|md|lg</c>). Medium also clears the game's own radar.
    /// </summary>
    public MinimapSize RadarSize { get; init; } = MinimapSize.Medium;

    /// <summary>Layout file to draw on, by name (<c>Name = "uikit_...")</c>. Required: there is no default.</summary>
    public required SquadLayout Layout { get; init; }
}
