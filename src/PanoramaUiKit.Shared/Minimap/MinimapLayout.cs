using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Minimap;

/// <summary>
/// A minimap layout: the map <c>mm_map</c>, two zone circles (<c>mm_zone_cur</c>, <c>mm_zone_next</c>) and a pool of
/// <see cref="Marks"/> markers. Positions are a class ladder on a <see cref="Grid"/> x <see cref="Grid"/> grid,
/// radii a ladder of <see cref="Radii"/> steps. Contract "minimap" (docs/CONTRACTS.md).
/// </summary>
public sealed class MinimapLayout : UiLayout
{
    /// <summary>The <c>dur-*</c> classes the bundled stylesheet defines: every 5 s to 2 min, every 30 s to 5 min, then every minute to 10.</summary>
    public static readonly IReadOnlyList<int> DefaultDurations =
    [
        5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100, 105, 110, 115, 120,
        150, 180, 210, 240, 270, 300, 360, 420, 480, 540, 600,
    ];

    /// <summary>Shown and closed at once: a map has no entry to play.</summary>
    public MinimapLayout()
    {
        EntrySeconds = 0f;
        ExitSeconds = 0f;
    }

    public override string Component => "minimap";

    /// <summary>
    /// <c>x-0</c>..<c>x-{Grid-1}</c> and the same for <c>y-*</c>, <c>px-*</c>, <c>py-*</c>. Both bundled stylesheets have 768: one pixel
    /// a cell on the big map, a third of one on the corner map. The same on both, so one layout object fits either.
    /// </summary>
    public int Grid { get; init; } = 768;

    /// <summary>Markers <c>mm_mark_0</c>..<c>mm_mark_{Marks-1}</c>. Marks beyond it are not drawn.</summary>
    public int Marks { get; init; } = 512;

    /// <summary><c>r-0</c>..<c>r-{Radii}</c>: a zone's radius, <c>r-{Radii}</c> being the width of the whole map. 768: a pixel a step on the big map.</summary>
    public int Radii { get; init; } = 768;

    /// <summary><c>zoom-N</c> classes the bundled stylesheet defines, in percent. <see cref="MinimapOptions.Zoom"/> snaps to the nearest.</summary>
    public IReadOnlyList<int> Zooms { get; init; } = [150, 200, 300, 400];

    /// <summary><c>dur-N</c> classes a zone shrink can run over. The time left snaps to the nearest.</summary>
    public IReadOnlyList<int> Durations { get; init; } = DefaultDurations;

    /// <summary>
    /// The layout takes the mouse while open, so <see cref="MinimapMark.Clickable"/> markers can be hovered and clicked
    /// (<see cref="MinimapOptions.OnClick"/>). For a big map the player opens on purpose, not a corner map: while it is
    /// open the player cannot aim. Read once, when the layout is registered.
    /// </summary>
    public bool Interactive { get; init; }

    /// <summary>
    /// Drawing grid of an <see cref="Interactive"/> layout: <c>mm_cell_&lt;c&gt;_&lt;r&gt;</c>, DrawCells x DrawCells buttons over
    /// the map. 0 = no drawing (the corner map). The bundled big map has 48.
    /// </summary>
    public int DrawCells { get; init; }

    /// <summary>
    /// Segments a trace can have: the pool <c>mm_seg_&lt;s&gt;</c>. The trace is a curve through the clicks, cut into
    /// segments by length (one per cell and a half, up to 6 between two clicks); a click that would need more than the
    /// pool is ignored. The bundled big map has 256.
    /// </summary>
    public int DrawSegments { get; init; }
}
