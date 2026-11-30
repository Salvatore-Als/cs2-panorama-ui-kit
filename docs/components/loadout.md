# Loadout

The powers (perks, roles, modifiers) a player has, in the middle of the screen: a headline, then one entry each. It is also the screen that shows a [randomizer](randomizer.md)'s result.

```
TWO POWERS LOCKED
┌──────┐ POWER 01                                   [ PASSIVE ]
│ icon │ Thunder God
└──────┘ Your Zeus has unlimited range and recharges every 6 seconds
         | Rewind reaches 5.3s into the past   | Rewinds available: 2
```

Each entry has an icon tile, a kicker, a title, a badge, a description and up to 8 short facts, two per line. Every part is optional. Each entry is a solid plate. It rises in, and a Show while it is up rewrites it in place. Per player.

`Wide = true` spreads it across the screen, like the reveal after a roll: headline centred, a + between the entries, the badges on the right edge, no plate.

Bundled layout: `uikit_loadout`. Demo command: `css_uikit_demo_loadout [two|three|wide|off]`.

## Declare the layout

```csharp
static readonly LoadoutLayout Loadouts = new() { Name = "uikit_loadout" };
```

| Property | Default | Meaning |
|---|---|---|
| `Entries` | `3` | Entries. Extra ones are dropped. |
| `Facts` | `8` | Facts per entry, two per line. Extra ones are dropped. |

## Show it

```csharp
kit.Loadout.Show(player, new LoadoutOptions
{
    Layout = Loadouts,
    Title = "Two powers locked",
    Entries =
    [
        new LoadoutEntry("Thunder God", "Your Zeus has unlimited range and recharges every 6 seconds",
            InventoryItems.Lightning, Kicker: "Power 01", Badge: "Passive", Style: UiStyle.Info),
        new LoadoutEntry("Time Rewind", "Rewind to where you were seconds ago",
            InventoryItems.Rewind, Kicker: "Power 02", Badge: "Active",
            Facts: ["Rewind reaches 5.3s into the past", "Rewinds available: 2"]),
    ],
    Seconds = 8,
});
```

| Option | Default | Meaning |
|---|---|---|
| `Kicker` | none | Small line above the headline. |
| `Title` | none | The headline. |
| `Entries` | required | `LoadoutEntry(Title, Description, Icon, Kicker, Badge, Facts, Style)`. An entry with neither title nor description is skipped. |
| `Wide` | `false` | Across the screen, the randomizer's result look. |
| `Seconds` | `8` | Time on screen. `0` or less keeps it until it is hidden. |

An entry's `Style` colours its tile accent, kicker, badge edge and the ticks of its facts. The options' `Style` colours the headline's kicker.

## Other calls

- `kit.Loadout.ShowAll(options)`, `kit.Loadout.Hide(player, layout)`, `kit.Loadout.HideAll(layout)`, `handle.Clear()`.

It pairs with the [randomizer](randomizer.md): roll the powers, then show what was picked with `Wide = true` (`css_uikit_demo_randomizer` does).

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
