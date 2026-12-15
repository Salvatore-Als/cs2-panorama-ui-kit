# Squad

A discreet list of players at the bottom left, just above the money: for a battle royale squad, a duo, a team. No
plate: text over the game with a heavy shadow, like CS2's own HUD.

```
● Kriax          ━━━━━━━━  ⛨ 100      kevlar and helmet: the double shield
● Bobinette      ━━━━━───  ⛉ 42       kevlar only: the shield
● xXSniperXx     ━━━─────  ✚          reviving: green, the bar fills by itself, the cross pulses
● Alice          ━━──────  ⎽          down: orange, a body on the ground
○ Zed            ────────  ☠          dead: grey, empty bar, hollow dot, skull
```

One row per member, up to ten, top to bottom; the last row stays just above the money. The dot takes the member's
colour, by default the one of its row: yellow, red, green, blue and pink (the five team colours), then orange, cyan,
purple, white and gold. The health bar is green above 50, orange above 25, red below.

A Show rewrites the whole list in place and only sends what changed: resend it every tick if you like. Per player.

Bundled layout: `uikit_squad`. Demo command: `css_uikit_demo_squad [five|ten|live|off] [sm|md|lg|xl] [radar|money|right] [radar-sm|md|lg]`.

## Declare the layout

```csharp
static readonly SquadLayout Squad = new() { Name = "uikit_squad" };
```

| Property | Default | Meaning |
|---|---|---|
| `Rows` | `10` | Rows of the list. Must match the layout's `rows=`. Members beyond it are not shown. |
| `Durations` | `1..30` | `dur-N` classes of the revive fill (1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 30 s). |

## Show the list

```csharp
kit.Squad.Show(player, new SquadOptions
{
    Layout = Squad,
    Members =
    [
        new() { Name = player.PlayerName, Health = 100, Armor = 100, Helmet = true, Self = true },
        new() { Name = "Bobinette", Health = 64, Armor = 42 },
        new() { Name = "xXSniperXx", State = SquadState.Reviving, ReviveSeconds = 5f },
        new() { Name = "Alice", Health = 30, State = SquadState.Down },
        new() { Name = "Zed", State = SquadState.Dead },
    ],
});
```

| Member | Default | Meaning |
|---|---|---|
| `Name` | required | The player's name. Shrinks, then ends in an ellipsis, when too long. |
| `Health` | `100` | 0 to 100: the bar, in 5 % steps. |
| `Armor` | `0` | 0 to 100: the amount beside the icon. `0` hides both. |
| `Helmet` | `false` | Kevlar and helmet: the double shield instead of the shield. |
| `State` | `Alive` | `Alive`, `Down`, `Reviving` or `Dead`. Down, reviving and dead show their icon instead of the armour. |
| `ReviveSeconds` | `0` | `Reviving`: how long the revive takes; the client fills the bar over it. |
| `Color` | the row's | A `SquadColors` name for the dot. Same names as the minimap's markers, so a member keeps one colour on both. |
| `Self` | `false` | The viewer's own row: the name in full white. |

An empty `Members` hides the list.

`Placement` puts it `UnderRadar` (the default: under the radar, growing downwards, clear of the game's chat; with the
kit's corner minimap at the top left, pass its size as `RadarSize` so the list hangs just under it),
`AboveMoney` (bottom left, growing upwards: the chat prints over it) or `Right` (right edge, centred).

`Size` scales the whole list: `SquadSize.Small`, `Medium` (the default), `Large` or `ExtraLarge` (`size-sm|md|lg|xl` on
`sq_list`). It stays anchored above the money, so a bigger list grows upwards and to the right.

## Revive

The revive fill runs on the client: the row turning `Reviving` starts it, over `ReviveSeconds` (snapped to the nearest
of `Durations`), and nothing more is sent while it runs. Resending the same member every tick changes nothing; the
fill restarts only after the row has left `Reviving` (back to `Down` when the reviver lets go, `Alive` when it is done).
A restart less than 0.35 s after the last one waits for the rest of it, so the client sees the reset.

Demo: `css_uikit_demo_squad live` (a mate is hit, goes down, is revived over 5 s and gets up; another dies).

## Other calls

- `kit.Squad.Hide(player, layout)` hides the player's list (on every squad layout with `layout = null`).
- `kit.Squad.HideAll(layout)` does the same for everyone.
- `handle.Clear()` hides the list, if it has not been shown again since.

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
