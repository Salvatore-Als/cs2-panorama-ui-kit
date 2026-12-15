# Components

| Component | What it is | Scope |
|---|---|---|
| [Toast](toast.md) | Stacked notifications that dismiss themselves | Per player |
| [Banner](banner.md) | One sticky line across the top | Per player or everyone |
| [Announce](announce.md) | Big centred card: reveal, objective, round intro | Per player or everyone |
| [Ability bar](abilities.md) | Ability tiles with cooldown and hold gauges | Per player |
| [Match bar](match.md) | Top status bar: two sides and a timer | Everyone |
| [Kill feed](killfeed.md) | Feed of short events, newest on top | Everyone |
| [Victory screen](victory.md) | End-of-round screen with chips and a countdown | Per player or everyone |
| [Roulette](roulette.md) | Case-opening strip on a weighted draw | Per player |
| [Vote](vote.md) | Question, choices with live counts, countdown | Per player |
| [Panel](panel.md) | Modal with pages and typed rows | Per player |
| [Menu](menu.md) | Paginated menu with sub-menus | Per player |
| [Card](card.md) | Info card in a screen corner: title, description, lines | Per player or everyone |
| [Target](target.md) | Text next to the crosshair | Per player or everyone |
| [Action](action.md) | Key prompts: keycap and text, stacked, with a hold ring | Per player or everyone |
| [Progress bar](progress.md) | Bar pushed by value, or timed and run by the client | Per player or everyone |
| [Dial](dial.md) | Radial ring for cooldowns and charges, pushed or timed | Per player or everyone |
| [Screamer](screamer.md) | Full-screen picture with its sound | Per player |
| [Overlay](overlay.md) | Full-screen effect over the view: frozen, burning, knocked down, poisoned, or your own picture | Per player or everyone |
| [Compass](compass.md) | Heading strip at the top that follows the view, with pins | Per player |
| [Inventory](inventory.md) | Row of item tiles: icon, count, key hint, selection | Per player |
| [Zone](zone.md) | Safe zone status under the compass, countdown, bar and alerts | Per player or everyone |
| [Comms](comms.md) | Radio transmission, villain face as a glitching hologram | Per player or everyone |
| [Recap](recap.md) | End of match screen: placement, name and stat tiles with icons | Per player |
| [Hint](hint.md) | Sticky hints on the left or right edge: icon, title, badge, description, bar | Per player |
| [Ability status](status.md) | Ability state at the bottom centre, no plate, up to six | Per player |
| [Loadout](loadout.md) | Picked powers, centred (or wide after a roll): icon tile, badge, description, up to 8 facts | Per player |
| [Randomizer](randomizer.md) | Up to eight reels that shuffle their lists and stop on your targets | Per player |
| [Squad](squad.md) | Discreet player list at the bottom left, above the money: colour dot, name, health bar, armour; down, reviving, dead | Per player |
| [Minimap](minimap.md) | Map in a corner: zones (red / white), the player's arrow, markers, optional zoom on the player | Zones and marks for everyone, map per player |

Open `previews/uikit_<component>.preview.html` in a browser for a rough look at each bundled layout.

## Common concepts

**Layouts.** Every call names the layout file it draws on, through a layout object declared once:

```csharp
static readonly ToastLayout Toasts = new() { Name = "uikit_toast" };
```

`Name` is the file name without folder or extension: `uikit_toast` is `panorama/layout/custom_game/uikit_toast.xml`. Any other file that follows the same contract can replace it without changing the calls. See [the contracts](../contracts/README.md).

**Preload.** Call `kit.Preload(layout)` for every layout your plugin uses, from `OnAllPluginsLoaded`. Creating a layout on first use sends the client one big burst in the same tick.

**Handles.** `Show`, `Open` and `Spin` return an `IUiHandle`. `handle.IsVisible` tells whether it is still on screen, `handle.Clear()` dismisses it early. It is safe to keep and clear after it is gone.

**Every options record also takes:**

- `Style`: a colour name, applied as the class `style-<name>`. The bundled layouts define `UiStyle.Neutral`, `Info`, `Success`, `Warn`, `Danger`, `Purple` and `Gold`. A custom layout can define its own.
- `Texts`: extra text slots for a custom layout. `Texts["footer"]` is written to the component's `<prefix>_footer` slot.
- `Classes`: extra classes on the component's main panel, for a custom layout's variants (`"compact"`, `"pulse"`).

**Icons.** The hint, status, loadout and randomizer take an icon by name: [the list](icons.md).

**Clearing everything.** `kit.ClearAll(player)` removes everything the kit shows to a player, `kit.ClearEveryone()` to everyone.

**Threads.** Native calls are not thread-safe. After an `await`, come back through `Server.NextFrame` before calling the kit.
