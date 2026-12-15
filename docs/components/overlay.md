# Overlay

A full-screen effect over the player's view: frozen, burning, poisoned, hurt, outside the zone, a zombie's vision... or one of your own, such as your mode's logo, through a custom effect. One effect per player at a time; showing another replaces it.

Bundled layout: `uikit_overlay`. Demo command: `css_uikit_demo_overlay <effect|next|prev|off> [seconds]`.

## Declare the layout

```csharp
static readonly OverlayLayout Overlays = new() { Name = "uikit_overlay" };
```

## Show an effect

```csharp
kit.Overlay(player, Overlays, OverlayEffects.Freeze, seconds: 4);
```

The full form:

```csharp
IUiHandle handle = kit.Overlays.Show(player, new OverlayOptions
{
    Layout = Overlays,
    Effect = OverlayEffects.Knocked,
    Seconds = 0,
    KeepOnDeath = false,
});
```

| Option | Default | Meaning |
|---|---|---|
| `Effect` | required | The effect, class `fx-<name>` on `ov_fx`. See below. Blank hides the overlay. |
| `Seconds` | `0` | Time on screen. `0` or less keeps it until it is hidden. |
| `Transition` | `Instant` | `Instant`: on and off at once. `Fade`: fades in, and fades out over 0.4 s before it goes. |
| `KeepOnDeath` | `false` | Most states end with the player: by default the effect goes when they die. |

## The effects

`OverlayEffects`, one per state. An effect is a layer on top of the view, never a filter on it: nothing darkens or tints the world. Each one is a glow in the state's colour coming in from the edges (the middle stays clear) and one thing of its own: frost, embers, a heart monitor's trace. Each constant's summary says what it looks like; the playground (`previews/ingame/uikit_overlay.html`) shows them moving.

| Name | Look |
|---|---|
| `freeze` | White-blue frost coming in from the edges and corners, twinkling ice |
| `burn` | Orange heat rising from the bottom, flickering edges, embers |
| `poison` | Acid green glow on the edges pulsing slowly, rising bubbles |
| `zombie` | Greenish glow on the edges, red claw marks on the right, slow red heartbeat |
| `hurt` | Red glow on the edges and a rim, beating like a heart |
| `zone` | Radioactive storm: red dust blown across the whole screen, red static |
| `shock` | Electric arcs reaching in from the edges, crackling blue rim, short flashes |
| `flashbang` | White screen fading out over 3 s. One cycle lasts 30 s: shown longer, it flashes again |
| `stun` | A short white flash, then a throbbing white veil over a blurred world |
| `knocked` | A heart monitor low in the middle, its trace sweeping on each beat; red glow beating on the edges |
| `heal` | Soft breathing green halo, rising particles |
| `shield` | Crisp blue rim, blue glow on the edges |
| `adrenaline` | Fast-beating gold rim, warm edges |
| `smoke` | Light grey veil, denser patches swelling slowly |
| `nightvision` | World brightened in green, fine scanlines, green glow on the edges |
| Custom | `custom1` .. `custom8` (`OverlayEffects.Custom(n)`) |
| Checks | `debug1`, `debug2` |

## Your own effect: a logo, a splash

`custom1` to `custom8` draw a picture your addon ships, over the whole screen, with nothing to change in the kit:

```
panorama/images/custom_game/uikit/overlay/custom/custom_1.png        1920 x 1080, transparent around what it shows
panorama/images/custom_game/uikit/overlay/custom/custom_1_png.vtex   a copy of any of the kit's _png.vtex, m_fileName pointing at the PNG
```

```csharp
kit.Overlay(player, Overlays, OverlayEffects.Custom(1));   // your logo, until hidden
```

Draw the picture at the screen's size and put the logo where you want it on it (a corner, the middle): the kit stretches it over the screen. For anything more (an animated effect, several layers), add it to `EFFECTS` in `tools/overlay_fx.py` and run the script.

## Your own layout: a live screen (a drone camera, a scope)

`Effect` is any name: it only puts `fx-<name>` on `ov_fx`. A layout of your own that follows the contract can draw anything inside `ov_fx` and drive it from `Classes` and `Texts`, both written on every `Show`:

- `Classes` are free classes on `ov_fx` (a cursor position, a damage level, an alert colour); only the ones that changed are sent.
- `Texts["hp"]` is written to the text slot `{s:ov_fx_hp}`; a key left out of the next `Show` is blanked.

```csharp
static readonly OverlayLayout DroneHud = new() { Name = "myplugin_drone" };

kit.Overlays.Show(player, new OverlayOptions
{
    Layout = DroneHud,
    Effect = "drone",
    Texts = new Dictionary<string, string> { ["hp"] = "220", ["head"] = "219" },
    Classes = ["head-12", "dmg-1"],
});
```

Call it again to update the readout (several times a second is fine), `Hide` when the screen goes.

## When an effect does not show

`debug1` is a plain magenta screen written in `uikit_overlay.css`, `debug2` a plain cyan one in `uikit_overlay_fx.css`:

- both show: the stylesheets load, the problem is in that effect's rules;
- only `debug1`: `uikit_overlay_fx.css` did not load (check the addon compiled it);
- neither: the overlay itself is not shown (`css_uikit_status`, the client console).

## Other calls

- `kit.Overlays.ShowAll(options)` shows the same effect to every connected player.
- `kit.Overlays.IsShowing(player, layout)` tells whether an effect is up (`null` layout = any).
- `kit.Overlays.Hide(player, layout)` takes it off; `kit.Overlays.HideAll(layout)` for everyone.
- `handle.Clear()` takes that effect off.

## How it is built

`ov_fx` holds a pool of 8 full-screen layers and 40 particles; `fx-<name>` styles the part it uses: gradients, inner glows, a colour panel with `-s2-mix-blend-mode` to tint the world, `world-blur`, SVG textures, `@keyframes`. The rules (`uikit_overlay_fx.css`), the textures (`uikit/overlay/fx/`) and `OverlayEffects` are written by `python tools/overlay_fx.py` from one list. Not yet verified in game: the blend modes and `world-blur` over the world from a custom layout.
