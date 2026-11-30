# Icons

Every picture the kit ships is a white SVG in `panorama/images/custom_game/uikit/items/<name>.svg`, tinted by the
stylesheet (`wash-color`). Name them by what they show, never by the power that uses them: one picture serves any
power, item or mode.

- On an inventory tile: `item-<name>` (`InventoryItems.Class(name)`).
- On the hint, status, loadout and randomizer: `icon-<name>` (`InventoryItems.IconClass(name)`), from `uikit_icons.css`.
- In C#: `Icon = InventoryItems.Fist`.

The SVGs, the `ITEMS` block of `uikit_inventory.css` and `uikit_icons.css` are written by `python3 tools/inventory_icons.py`:
add or change a picture there, never in the files. Rules: 64 x 64, white fills only, 4px margin, no part thinner than 4.

## Abilities

| Icon | Shows | For instance |
|---|---|---|
| `lightning` | a bolt | Flash |
| `speed` | double chevron and speed lines | dash, sprint |
| `ghost` | a ghost | Ghost |
| `rewind` | a clock with a backward arrow | Rewind |
| `shield` | a shield | Armored |
| `crate` | a wooden crate | Builder |
| `taser` | a taser with a bolt | Infinite Zeus |
| `fist` | a fist | Increased Damage |
| `teleport` | a figure between two rings | teleport |
| `hourglass` | an hourglass | slow time |
| `web` | a web on a thread | Spider-Man |
| `stab` | a knife in a back | Backstab |
| `pin` | a location pin | Beacon |
| `swap` | two arrows swapping | Jetpack (swap places) |
| `crosshair_warp` | a crosshair with an arrow coming in | Hunter |
| `footstep_mute` | a footprint struck through | Silent Steps |
| `turtle_shell` | a turtle seen from above | Shell |
| `muscle` | a flexed arm | Colossus |
| `heal_up` | a medical cross with a rising arrow | Regeneration |
| `drumstick` | a chicken leg | Feast |
| `fangs` | fangs with a drop | Vampire |
| `double_axe` | a double axe | Berserker |
| `bullet_line` | a bullet on a straight line | Straight Line |
| `magazine_infinite` | a magazine over an infinity sign | Infinite Ammo |
| `cat_eye` | a slit eye in a crosshair | Lynx Eye |
| `gun_drop` | a pistol falling from a hand | Disarm |
| `grenade_arc` | a launcher tube, a grenade in an arc | Grenade Launcher |
| `grenade_cluster` | a grenade in a star of small ones | Cluster |
| `grenade_cycle` | three grenades in a circular arrow | Arsenal |
| `toxic_cloud` | a cloud with the toxic sign | Toxic |
| `x_ray` | a figure behind a brick wall | Wallhack |
| `radar` | a radar screen with blips | Radar |
| `eagle` | an eagle, wings spread | Eagle View |
| `grenade_camera` | a decoy grenade and a camera | Decoy Camera |
| `rotate_360` | a figure in a full circular arrow | Turn Around |

Every other name (medkit, pistol, skull, eye...) is in `InventoryItems.All`.
