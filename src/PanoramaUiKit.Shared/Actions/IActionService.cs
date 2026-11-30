using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Actions;

/// <summary>
/// Key prompts in the player's view: "[E] Pick up", "[R] Reload", "HOLD [F] Search". One stack per placement
/// and player; showing again at the same placement repaints it in place and sends only what changed, so it
/// can be called whenever what the player aims at changes.
///
/// <para>A held prompt (<see cref="ActionPrompt.Hold"/>) fills its keycap. The server knows when the key is
/// pressed: start the fill with <see cref="Hold"/> (the client runs it alone), or push a value with
/// <see cref="SetProgress"/>, and empty it with <see cref="Release"/> when the key is let go.</para>
/// </summary>
public interface IActionService
{
    /// <summary>Shows or repaints the stack at <see cref="ActionOptions.Placement"/>. Empty prompts hide it.</summary>
    IUiHandle Show(CCSPlayerController player, ActionOptions options);

    /// <summary>Same prompts to every connected human.</summary>
    void ShowAll(ActionOptions options);

    /// <summary>
    /// Starts the fill of prompt <paramref name="index"/>: empty to full in <paramref name="seconds"/>, run by the
    /// client (snaps to the layout's nearest <c>dur-N</c>). Restarting it while it runs starts it over.
    /// Nothing happens when that prompt is not on screen. Null placement = every stack; null layout = every action layout.
    /// </summary>
    void Hold(CCSPlayerController player, int index, float seconds, ActionPlacement? placement = null, ActionLayout? layout = null);

    /// <summary>Sets the fill of prompt <paramref name="index"/> to <paramref name="value"/> (0 to 1), stopping a running one.</summary>
    void SetProgress(CCSPlayerController player, int index, float value, ActionPlacement? placement = null, ActionLayout? layout = null);

    /// <summary>Empties the fill of prompt <paramref name="index"/>: the key was let go.</summary>
    void Release(CCSPlayerController player, int index, ActionPlacement? placement = null, ActionLayout? layout = null);

    /// <summary>True while a stack is on this player's screen, at that placement or any when null, on that layout or any when null.</summary>
    bool IsShowing(CCSPlayerController player, ActionPlacement? placement = null, ActionLayout? layout = null);

    /// <summary>Hides this player's stack at that placement, or every stack when null. Null layout = on every action layout.</summary>
    void Hide(CCSPlayerController player, ActionPlacement? placement = null, ActionLayout? layout = null);

    void HideAll(ActionPlacement? placement = null, ActionLayout? layout = null);
}
