# Ability status

The state of one ability at the bottom centre, where the [ability bar](abilities.md) sits, just above it. No plate: text over the game with a heavy shadow, like CS2's own centre messages.

```
      Time Rewind
   READY  CHARGES 2
      ━━━━━━            a short rule in the style colour, or the bar when there is a progress
```

The state, the label and the value share one line, so a status is three short lines. Up to **six**: three side by side on the bottom row, the next three on a row above it. With fewer, they stay centred, and a row with nothing on it takes no height.

Statuses are keyed. Showing a key that is up rewrites it in place: push it every tick for a countdown. A new key goes after the others (to the right, then on the row above); on a full layout it pushes the oldest out. Per player.

Bundled layout: `uikit_status`. Demo command: `css_uikit_demo_status [one|two|six|timed|off]`.

## Declare the layout

```csharp
static readonly StatusLayout Statuses = new() { Name = "uikit_status" };
```

| Property | Default | Meaning |
|---|---|---|
| `Slots` | `6` | Statuses, three per row. Must match the layout's `slots=`. |
| `Steps` | `50` | `step-N` classes of the bar: its resolution is 1/Steps. |

## Show a status

```csharp
kit.Status.Show(player, new StatusOptions
{
    Layout = Statuses,
    Key = "rewind",
    Icon = InventoryItems.Rewind,
    Title = "Time Rewind",
    State = "Ready",
    Label = "Charges",
    Value = "2",
    Style = UiStyle.Success,
});
```

A countdown with its bar, pushed every 0.1 s:

```csharp
kit.Status.Show(player, new StatusOptions
{
    Layout = Statuses,
    Key = "invisibility",
    Title = "Conditional Invisibility",
    State = "Visible",
    Label = "Time left",
    Value = $"{left:0.0}s",
    Progress = left / duration,
    Style = UiStyle.Warn,
});
```

| Option | Default | Meaning |
|---|---|---|
| `Key` | required | Names the status, to rewrite or hide it. One status per key and player. |
| `Title` | none | The ability's name. Collapsed when blank. |
| `State` | none | In the style colour (READY, ACTIVE, VISIBLE). Collapsed when blank. |
| `Label` | none | Muted word before the value (CHARGES, TIME LEFT). Collapsed when blank. |
| `Value` | none | The figure (2, 1.9s). Collapsed when blank. |
| `Icon` | none | An `InventoryItems` name, small before the name. |
| `Progress` | `null` | Bar under the status, 0 to 1. `null`: the short rule instead. Timed: see below. |
| `Seconds` | `0` | Time on screen. `0` or less keeps it until it is hidden. |

`Classes = ["plate"]` adds a soft dark backing, for bright maps.

## Timed bar

A bar pushed every tick moves in steps: the writes reach the client in bursts. For a recharge or a countdown, let the
client run it: give `ProgressSeconds`, and the bar goes from `Progress` now to `ProgressTarget` in that many seconds,
smoothly, with no writes while it runs.

```csharp
kit.Status.Show(player, new StatusOptions
{
    Layout = Statuses,
    Key = "rewind",
    Title = "Time Rewind",
    State = "Recharging",
    Label = "Ready in",
    Value = $"{left:0.0}s",
    Progress = done,            // where the bar is now
    ProgressSeconds = left,     // seconds until it gets there
    ProgressTarget = 1f,        // 1 fills (recharge), 0 drains (time left)
});
```

Resend it every tick with the current `Progress` and the seconds left: a Show with the same target and an end within
0.25 s of the running one changes nothing on the bar, only the texts. Another target or end starts a new run from
`Progress`; dropping `ProgressSeconds` goes back to the pushed bar.

| Option | Default | Meaning |
|---|---|---|
| `ProgressSeconds` | `null` | Timed bar: seconds to go from `Progress` to `ProgressTarget`. `null` or `0`: pushed. |
| `ProgressTarget` | `1` | Where a timed bar ends: `1` fills, `0` drains. |

Durations snap to a tenth of a second, 0.1 to 60 s (`ds-1`..`ds-600`, `StatusLayout.MaxTimedSeconds`): the server can
only toggle classes, so each duration is a class, written by `python -m uikit durations` (run by `./build.sh`).
A run starts about 0.4 s after the Show, from where it is by then, so it still ends on time.

Demo: `css_uikit_demo_status timed` (a recharge from 30% over 7.3 s, resent every 0.2 s).

## Other calls

- `kit.Status.ShowAll(options)` shows the same status to every connected player.
- `kit.Status.Hide(player, key, layout)` hides one status, or all of them with `key = null`.
- `kit.Status.HideAll(key, layout)` does the same for everyone.
- `handle.Clear()` hides that status, if it has not been rewritten since.

See [Common concepts](README.md#common-concepts) for `Style`, `Texts` and `Classes`.
