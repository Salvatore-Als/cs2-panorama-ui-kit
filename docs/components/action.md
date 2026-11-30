# Action

Key prompts in the player's view, the way CS2 draws its own: a small light keycap with a dark glyph, then what the key does, `[E] Pick up CZ75-Auto`. No plate and no frame by default. Up to three prompts stacked per placement, and a prompt can be a hold: a thin ring around its keycap fills while the player holds the key.

Per player, one stack per placement, so a stack right of the crosshair and one at the bottom can be up at once. Showing again at the same placement repaints it in place and sends only what changed.

Bundled layout: `uikit_action`. Demo command: `css_uikit_demo_action` (see [Demo](#demo)).

## Declare the layout

```csharp
static readonly ActionLayout Actions = new() { Name = "uikit_action" };
```

| Property | Default | Meaning |
|---|---|---|
| `Placements` | all 5 | Stacks the layout has. Any other placement falls back to the first one. |
| `Rows` | `3` | Prompts per stack. Prompts beyond it are not shown. |
| `Steps` | `20` | Resolution of a pushed hold value (`step-0`..`step-20`). |
| `Durations` | 250 ms .. 10 s | `dur-N` classes (milliseconds) a timed hold snaps to. |

## Show prompts

```csharp
kit.KeyPrompt(player, Actions, ActionKeys.E, "Pick up", sub: "CZ75-Auto");
```

The full form:

```csharp
IUiHandle handle = kit.Actions.Show(player, new ActionOptions
{
    Layout = Actions,
    Placement = ActionPlacement.Right,
    Prompts =
    [
        new ActionPrompt(ActionKeys.E, "Pick up") { Sub = "CZ75-Auto" },
        new ActionPrompt(ActionKeys.R, "Reload"),
        new ActionPrompt(ActionKeys.F, "Search") { Hold = true, Tag = "Hold" },
    ],
});
```

| Option | Default | Meaning |
|---|---|---|
| `Prompts` | empty | Top to bottom. Empty hides the stack. |
| `Placement` | `Right` | `Right` (beside the crosshair), `Left`, `Above`, `Below`, `Bottom` (above the inventory bar). |
| `Size` | `Medium` | `Small`, `Medium`, `Large` (`size-sm`, `size-md`, `size-lg`). |
| `Seconds` | `0` | Time on screen. `0` or less keeps it until hidden. |
| `Style` | `Neutral` | Colour of the prompts' text. |
| `Classes` | none | Other looks of the bundled stylesheet: `ActionVariants.Plate`, `Minimal`, `Neon`. |

Each `ActionPrompt`:

| Field | Default | Meaning |
|---|---|---|
| `Key` | required | A name of `ActionKeys`. Any other name is written on the keycap as given. |
| `Text` | required | What the key does. |
| `Sub` | none | A word after the text in the prompt's colour ("CZ75-Auto"). |
| `Tag` | none | Small label before the keycap ("Hold"). |
| `Hold` | `false` | The keycap gets its ring, empty until a hold runs. |
| `Progress` | none | Pushed ring value, 0 to 1. Implies `Hold`. |
| `Style` | `Gold` | The prompt's accent: ring, sub-label, tag. |

## Keys

`ActionKeys` has every key: `A`..`Z`, `D0`..`D9`, `F1`..`F12`, `Escape`, `Tab`, `CapsLock`, `Shift`, `Ctrl`, `Alt`, `Space`, `Enter`, `Backspace`, `Insert`, `Delete`, `Home`, `End`, `PageUp`, `PageDown`, the arrows, `Mouse1`..`Mouse5` (`LeftMouse`, `RightMouse`, `MiddleMouse`), `WheelUp`, `WheelDown`, and the numpad (`Kp0`..`Kp9`, `KpPlus`, `KpMinus`, `KpMultiply`, `KpDivide`, `KpDecimal`, `KpEnter`).

The keycap itself is CSS, so it always draws. On it, a key with text (letters, digits, F-keys, Ctrl, Esc, Num 7...) is a Label; a key without text (mouse buttons and wheel, arrows, Space, Enter, Shift, Backspace, Tab) is a white SVG pictogram tinted with `wash-color`, from `panorama/images/custom_game/uikit/keys/`. Text inside an SVG does not render reliably in Panorama, which is why glyphs are not pictures. The pictograms and their CSS rules are written by `tools/action_keys.py`; `ActionKeys.Art(key)` tells how a key is drawn.

## Hold

The server knows when the key is held. Start the ring when the player presses it, empty it when they let go:

```csharp
kit.Actions.Hold(player, index: 2, seconds: 2f, ActionPlacement.Right, Actions);   // the client runs the ring
kit.Actions.Release(player, 2, ActionPlacement.Right, Actions);                   // let go: empty again
kit.Actions.SetProgress(player, 2, 0.4f, ActionPlacement.Right, Actions);         // or push a value yourself
```

`Hold` snaps to the layout's nearest `dur-N`. Completing the action is yours: when the time is up, do it and show the next prompts.

## Other calls

- `kit.Actions.ShowAll(options)` shows the same prompts to every connected player.
- `kit.Actions.IsShowing(player, placement, layout)`.
- `kit.Actions.Hide(player, placement, layout)` hides one stack, or every stack with `placement = null`. With `layout = null` on every action layout.
- `kit.Actions.HideAll(placement, layout)` does the same for everyone.
- `handle.Clear()` hides that stack.

## Demo

`css_uikit_demo_action` (also in the showcase: HUD > Key prompts). Each verb changes one thing of your stack and repaints it:

| Verb | Effect |
|---|---|
| `1`, `2`, `3` | That many prompts. |
| `at right\|left\|above\|below\|bottom` | Placement. |
| `look none\|plate\|minimal\|neon` | Look. |
| `accent <style>`, `text <style>` | Prompt accent, text colour. |
| `size sm\|md\|lg` | Size. |
| `update` | Another weapon in the sub-label, in place. |
| `hold [seconds]`, `cancel`, `push` | Timed ring that completes, let go, ring pushed by the server. |
| `keys [letters\|digits\|fkeys\|specials\|mouse\|numpad]` | Every shipped key, three a second. |
| `off` | Hide. |

The layout assumes the crosshair is at the screen centre. To move a stack, edit the margins in `uikit_action.css`.

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
