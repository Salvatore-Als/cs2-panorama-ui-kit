using CounterStrikeSharp.API.Core;

namespace PanoramaUiKit.Shared.Minimap;

/// <summary>A click on a <see cref="MinimapMark.Clickable"/> marker of an <see cref="MinimapLayout.Interactive"/> map.</summary>
/// <param name="Viewer">The player who clicked.</param>
/// <param name="Mark">The marker as it was drawn.</param>
/// <param name="Player">The player the marker follows (<see cref="MinimapTrack"/>), when it follows one and they are on the server.</param>
public sealed record MinimapClick(CCSPlayerController Viewer, MinimapMark Mark, CCSPlayerController? Player);
