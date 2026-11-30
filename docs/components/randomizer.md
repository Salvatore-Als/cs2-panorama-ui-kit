# Randomizer

One or two reels side by side, joined by a +. Each reel scrolls a shuffle of its own list and stops on the item **you** chose: the draw is yours, the reels are the show. The right reel stops a beat after the left one. The result comes back in a callback.

It is not the [roulette](roulette.md): the roulette draws a winner from weights on one horizontal strip. The randomizer takes your targets and rolls two lists at once, vertically: the cell before and after the frame show faded, like a slot machine.

Bundled layout: `uikit_randomizer`. Demo command: `css_uikit_demo_randomizer [one|fast|slow]`.

## Declare the layout

```csharp
static readonly RandomizerLayout Randomizers = new() { Name = "uikit_randomizer" };
```

| Property | Default | Meaning |
|---|---|---|
| `Cells` | `20` | Cells per strip. Must match the layout's `cells=`. |
| `WinnerCell` | `16` | The cell a strip stops on. Must match the layout's `winner=`. |
| `Durations` | 2 to 10 s | `dur-N` classes the strips know. |
| `SpinDelaySeconds` | `0.5` | Wait after the screen shows before the reels start. |

## Roll

```csharp
kit.Randomizers.Roll(player, new RandomizerOptions
{
    Layout = Randomizers,
    Title = "Rolling your powers",
    ResultTitle = "Two powers locked",
    Left = new RandomizerReel { Items = passives, Target = pickedPassive, Label = "Passive" },
    Right = new RandomizerReel { Items = actives, Target = pickedActive, Label = "Active" },
    Seconds = 4,
    OnResult = result =>
    {
        if (!result.Interrupted)
        {
            Give(result.Player, result.Left, result.Right);
        }
    },
});
```

`RandomizerItem(Name, Icon, Style, Tag)`: the text of the cell, an `InventoryItems` name for its picture, its colour once it has won, and a tag of yours that comes back in the result.

| Option | Default | Meaning |
|---|---|---|
| `Title` | required | Title while the reels roll. |
| `ResultTitle` | none | Written over the title once every reel has stopped. |
| `Kicker` | none | Small line above the title. |
| `Left` | required | The left reel, or the only one: `Items`, `Target` (index in `Items`), `Label`. |
| `Right` | `null` | The right reel. `null`: one reel, no +. |
| `Seconds` | `4` | How long the left strip scrolls; the right one takes the next duration. |
| `HoldSeconds` | `3` | Time the result stays once stopped. `0` or less keeps it until cleared. |
| `OnResult` | none | Called once: `RandomizerResult(Player, Left, Right, Interrupted)`. |

A reel with no items, or a target that is not one of them, gives a dead handle and nothing is shown. The strip never puts the target next to the frame, so the stop never looks one off.

## Other calls

- `kit.Randomizers.RollAll(options)` rolls for every connected player.
- `kit.Randomizers.Hide(player, layout)`, `kit.Randomizers.HideAll(layout)`, `handle.Clear()`: the callback then gets `Interrupted`.

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
