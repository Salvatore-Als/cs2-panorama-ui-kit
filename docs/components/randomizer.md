# Randomizer

One to eight reels side by side, joined by a +. Each reel scrolls a shuffle of its own list and stops on the item **you** chose: the draw is yours, the reels are the show. They stop left to right, each half a second after the one before. The result comes back in a callback.

The fewer reels, the wider they are (`reels-N` on the screen): one or two take 460px each, eight take 180px, and from five on a cell stacks its picture over its name.

It is not the [roulette](roulette.md): the roulette draws a winner from weights on one horizontal strip. The randomizer takes your targets and rolls several lists at once, vertically: the cell before and after the frame show faded, like a slot machine.

Bundled layout: `uikit_randomizer`. Demo command: `css_uikit_demo_randomizer [one|two|four|eight|fast|slow]`.

## Declare the layout

```csharp
static readonly RandomizerLayout Randomizers = new() { Name = "uikit_randomizer" };
```

| Property | Default | Meaning |
|---|---|---|
| `Reels` | `8` | Reels the layout has. Must match the layout's `reels=`. |
| `Cells` | `16` | Cells per strip. Must match the layout's `cells=`. |
| `WinnerCell` | `12` | The cell a strip stops on. Must match the layout's `winner=`. |
| `Durations` | 2 to 12 s by half seconds | `dur-N` classes (N tenths) the strips know. |
| `LandSeconds` | `2` | How long a strip slows down onto its cell; before that it loops under `whirl`. `0` for a layout without `whirl`: one scroll, as long as the roll. |
| `SpinDelaySeconds` | `0.5` | Wait after the screen shows before the reels start. |

## Roll

```csharp
kit.Randomizers.Roll(player, new RandomizerOptions
{
    Layout = Randomizers,
    Title = "Rolling your powers",
    ResultTitle = "Two powers locked",
    Reels =
    [
        new RandomizerReel { Items = passives, Target = pickedPassive, Label = "Passive" },
        new RandomizerReel { Items = actives, Target = pickedActive, Label = "Active" },
    ],
    Seconds = 4,
    OnResult = result =>
    {
        if (!result.Interrupted)
        {
            Give(result.Player, result.Items);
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
| `Reels` | required | 1 to 8 `RandomizerReel { Items, Target, Label }`, left to right. `Target` is an index in `Items`. More than the layout has are dropped. |
| `Mode` | `Reels` | How the picks are shown: `Reels`, or one card per reel with `Chest` (out of a chest), `Cards` (turned over) or `Cascade` (dropped in). The card shows the reel's `Label`, and its target's picture and name. |
| `Blur` | `false` | `Reels` only: a strip is blurred while it whirls and sharpens as it lands. |
| `Seconds` | `4` | `Reels`: how long the first strip rolls, whirl and landing; each next reel takes the next duration (half a second more). Card modes: how long the whole draw takes. |
| `HoldSeconds` | `3` | Time the result stays once stopped. `0` or less keeps it until cleared. |
| `OnResult` | none | Called once: `RandomizerResult(Player, Items, Interrupted)`, the target of each reel in order. |

No reel, a reel with no items, or a target that is not one of them gives a dead handle and nothing is shown. The strip never puts the target next to the frame, so the stop never looks one off.

Eight reels are 128 cells to write: the screen shows about 1.3 s after the call, once they are in (two reels: about 0.3 s).

## Other calls

- `kit.Randomizers.RollAll(options)` rolls for every connected player.
- `kit.Randomizers.Hide(player, layout)`, `kit.Randomizers.HideAll(layout)`, `handle.Clear()`: the callback then gets `Interrupted`.

The result screen of a roll is the [loadout](loadout.md) with `Wide = true` (up to three entries).

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
