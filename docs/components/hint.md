# Hint

A toast that stays: a hint on the left or right edge of the screen, for what the player can do right now. Each hint has a picture, a title, a boxed badge (READY, ACTIVE, 4.2s), a muted description and a thin bar. Every part but the key is optional.

Hints are keyed. Showing a key that is already up rewrites that hint where it is, so a cooldown can be pushed every tick. A new key goes under the others; on a full edge it pushes the oldest out. When a hint is hidden, the ones under it move up. Per player.

Bundled layout: `uikit_hint`. Demo command: `css_uikit_demo_hint [left|right|off]`.

## Declare the layout

```csharp
static readonly HintLayout Hints = new() { Name = "uikit_hint" };
```

| Property | Default | Meaning |
|---|---|---|
| `Placements` | `Left`, `Right` | Edges the layout has a stack for. Any other one falls back to the first. |
| `Depth` | `4` | Hints per edge. |
| `Steps` | `50` | `step-N` classes of the bar: its resolution is 1/Steps. |

## Show a hint

```csharp
kit.Hints.Show(player, new HintOptions
{
    Layout = Hints,
    Key = "damage",
    Placement = HintPlacement.Left,
    Icon = InventoryItems.Fist,
    Title = "Increased Damage",
    Badge = "Active",
    Description = "Damage increased by 98%",
    Style = UiStyle.Warn,
});
```

A cooldown, pushed every tick under the same key:

```csharp
kit.Hints.Show(player, new HintOptions
{
    Layout = Hints,
    Key = "rewind",
    Icon = InventoryItems.Rewind,
    Title = "Time Rewind",
    Badge = ready ? "Ready" : $"{left:0.0}s",
    Progress = ready ? null : elapsed / cooldown,
    Style = ready ? UiStyle.Success : UiStyle.Info,
});
```

| Option | Default | Meaning |
|---|---|---|
| `Key` | required | Names the hint, to rewrite or hide it. One hint per key and player. |
| `Title` | none | Bold line. Collapsed when blank. |
| `Badge` | none | Boxed word on the right of the title, in the style colour. Collapsed when blank. |
| `Description` | none | Muted line under the title, wraps. Collapsed when blank. |
| `Icon` | none | An `InventoryItems` name (`fist`, `rewind`, `ghost`, `teleport`, `speed`, `hourglass` and every item). No picture when blank. |
| `Progress` | `null` | Bar under the hint, 0 to 1. `null`: no bar. |
| `Placement` | `Left` | `Left` or `Right`. Showing a key on the other edge moves it. |
| `Seconds` | `0` | Time on screen. `0` or less keeps it until it is hidden. |

`Style` colours the outer edge, the badge and the bar.

## Other calls

- `kit.Hints.ShowAll(options)` shows the same hint to every connected player.
- `kit.Hints.Hide(player, key, layout)` hides one hint. With `key = null` it hides every hint. With `layout = null` it hides on every hint layout.
- `kit.Hints.HideAll(key, layout)` does the same for everyone.
- `handle.Clear()` hides that hint, if it has not been rewritten since.

After a round restart, hints without `Seconds` come back in their order; timed ones are dropped.

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
