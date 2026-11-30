"""
Writes the minimap marker icons and the MARKS block of uikit_minimap.css.

    python tools/minimap_marks.py

Same shape helpers and output as tools/inventory_icons.py (64x64, white evenodd paths, tinted with wash-color), but
for a map: a marker is drawn 14-20 px on the corner map and about 28 px on the big one, so every icon is one bold
silhouette with at most a few big holes (6 units or more, a part 7 or more). The MARKS block gives each kind
(MinimapNames) its picture, colour and stacking order, and re-points loot / npc / npc-boss to the crate / npc / boss
pictures here. Edit the shapes and the table here, never the .svg files or the MARKS block by hand. Run
tools/minimap_css.py afterwards so the big map gets the block too.
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from inventory_icons import C, E, J, P, R, band, cross, flame, line, move, rot, scale, star, svg, then  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
MARKS = ROOT / "workshop" / "panorama" / "images" / "custom_game" / "uikit" / "minimap" / "marks"
CSS = ROOT / "workshop" / "panorama" / "styles" / "custom_game" / "uikit_minimap.css"
URL = "s2r://panorama/images/custom_game/uikit/minimap/marks"
BEGIN = "/* MARKS:BEGIN */"
END = "/* MARKS:END */"

# Kit palette.
DANGER, GOLD, WARN, INFO, SUCCESS, PURPLE, INK, BOSS = (
    "#e0432f", "#e0a24a", "#f0a531", "#56a0dd", "#9ccf4f", "#8847ff", "#f2f4f7", "#ff2a2a")

ICONS: dict[str, object] = {}


def skull_shape() -> str:
    """Skull, 7..57 x 4..59: big eyes, nose, two jaw slots."""
    return J(
        "M32 4 Q57 4 57 28 Q57 39 48 43 V54 Q48 59 43 59 H21 Q16 59 16 54 V43 Q7 39 7 28 Q7 4 32 4 Z",
        E(21, 29, 7.5, 8), E(43, 29, 7.5, 8), P((32, 36), (37, 45), (27, 45)),
        R(26.5, 50, 3.5, 9.5), R(34, 50, 3.5, 9.5),
    )


def bust(hole: str = "") -> list:
    """Head and shoulders; hole: subpaths cut out of the shoulders."""
    return [C(32, 19, 14), J("M6 61 Q6 38 32 38 Q58 38 58 61 Z", hole) if hole else "M6 61 Q6 38 32 38 Q58 38 58 61 Z"]


# Loot ------------------------------------------------------------------------------------------------------------------

ICONS["crate"] = [
    J(R(4, 5, 56, 54, 4),
      P((12, 15), (42, 15), (12, 42)),
      P((52, 22), (52, 49), (22, 49))),
]
ICONS["crate_open"] = [
    (R(6, 15, 52, 9, 2.5), rot(-20, 8, 24)),
    J(R(6, 30, 52, 29, 3), R(13, 41, 38, 6)),
]
ICONS["chest"] = [
    "M5 27 V22 Q5 7 32 7 Q59 7 59 22 V27 Z",
    J(R(5, 32, 54, 26, 3)),
    J(R(24, 21, 16, 20, 3), C(32, 28.5, 3.5), R(30, 29, 4, 8)),
]
ICONS["airdrop"] = [
    "M3 26 Q3 3 32 3 Q61 3 61 26 Q54 21 47 26 Q40 21 32 26 Q24 21 17 26 Q10 21 3 26 Z",
    line(7, 25, 23, 42, 4), line(57, 25, 41, 42, 4), R(30, 24, 4, 16),
    J(R(18, 39, 28, 22, 3), P((23, 44), (35, 44), (23, 56)), P((41, 46), (41, 56), (29, 56))),
]
ICONS["supply"] = [
    J("M22 6 H42 Q45 6 45 9 V15 H40 V11 H24 V15 H19 V9 Q19 6 22 6 Z"),
    J(R(5, 15, 54, 44, 5), cross(32, 37, 14, 5.5)),
]
ICONS["weapon_crate"] = [
    J("M22 10 H42 Q45 10 45 13 V19 H40 V15 H24 V19 H19 V13 Q19 10 22 10 Z"),
    J(R(2, 19, 60, 36, 4),
      "M9 31 H45 V28 H55 V35 H45 V37 H30 L27 46 H20 L22 37 H13 L9 43 Z"),
]
ICONS["ammo_box"] = [
    J("M9 30 V16 Q9 5 15 5 Q21 5 21 16 V30 Z"),
    J("M26 30 V16 Q26 5 32 5 Q38 5 38 16 V30 Z"),
    J("M43 30 V16 Q43 5 49 5 Q55 5 55 16 V30 Z"),
    J(R(4, 33, 56, 26, 3), R(11, 41, 42, 6, 1)),
]
ICONS["bag"] = [
    P((19, 4), (32, 12), (45, 4), (41, 16), (23, 16)),
    J("M23 19 H41 Q60 31 58 47 Q57 60 40 60 H24 Q7 60 6 47 Q4 31 23 19 Z",
      C(32, 42, 9), C(32, 42, 5)),
]
ICONS["coin_pile"] = [
    R(3, 53, 30, 7, 3), R(5, 44, 28, 7, 3), R(3, 35, 30, 7, 3), R(6, 26, 28, 7, 3),
    J(C(45, 38, 17), C(45, 38, 12), C(45, 38, 8)),
]

# Danger ----------------------------------------------------------------------------------------------------------------

ICONS["skull"] = [skull_shape()]
ICONS["skull_crossbones"] = [
    (skull_shape(), then(scale(0.62, 32, 0), move(0, 1))),
    J(line(12, 42, 52, 58, 7), C(9.5, 39, 4.5), C(7, 45, 4.5), C(54.5, 61, 4.5), C(57, 55, 4.5)),
    J(line(52, 42, 12, 58, 7), C(54.5, 39, 4.5), C(57, 45, 4.5), C(9.5, 61, 4.5), C(7, 55, 4.5)),
]
ICONS["danger"] = [
    J("M28 7 Q32 1 36 7 L62 53 Q64 59 58 59 H6 Q0 59 2 53 Z",
      R(28, 21, 8, 21, 3.5), C(32, 50, 4.5)),
]
_burst = [30, 22, 29, 20, 31, 23, 28, 21, 30, 22, 27, 20]
ICONS["explosion"] = [
    J(P(*[(32 + (r if i % 2 == 0 else r * 0.55) * math.cos(math.radians(-90 + i * 15)),
           32 + (r if i % 2 == 0 else r * 0.55) * math.sin(math.radians(-90 + i * 15)))
          for i, r in enumerate(_burst + _burst)]),
      star(32, 33, 11, 6, 6, -90)),
]


def _lobe(a: float) -> str:
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
    return J(C(32 + 12 * ca, 34 + 12 * sa, 15), C(32 + 19 * ca, 34 + 19 * sa, 9.5), C(32, 34, 5))


ICONS["biohazard"] = [_lobe(-90), _lobe(30), _lobe(150)]
ICONS["fire"] = [J(flame(32, 61, 44, 58), flame(31, 59, 16, 22))]

# NPCs ------------------------------------------------------------------------------------------------------------------

ICONS["npc"] = bust()
ICONS["zombie"] = [
    C(20, 13, 9.5),
    "M10 26 H30 V48 H10 Z",
    line(14, 46, 10, 62, 8), line(26, 46, 30, 62, 8),
    R(24, 26, 36, 7, 3.5), R(24, 37, 30, 7, 3.5),
]
ICONS["soldier"] = [
    "M8 27 Q8 4 32 4 Q56 4 56 27 H60 V32 H4 V27 Z",
    "M19 35 H45 V37 Q45 47 32 47 Q19 47 19 37 Z",
    "M5 62 Q5 51 18 51 H46 Q59 51 59 62 Z",
]
ICONS["boss"] = [
    P((12, 17), (12, 3), (22, 10), (32, 1), (42, 10), (52, 3), (52, 17)),
    (skull_shape(), then(scale(0.74, 32, 59), move(0, 3))),
]
ICONS["merchant"] = [
    C(28, 17, 13),
    J("M2 61 Q2 36 28 36 Q50 36 53 50 L53 61 Z", C(47, 47, 15)),
    J(C(47, 47, 11.5), C(47, 47, 6)),
]
ICONS["animal"] = [
    "M32 32 Q46 32 52 46 Q56 58 46 59 Q39 60 32 56 Q25 60 18 59 Q8 58 12 46 Q18 32 32 32 Z",
    E(10, 28, 6.5, 8.5), E(23, 14, 7, 9.5), E(41, 14, 7, 9.5), E(54, 28, 6.5, 8.5),
]
ICONS["robot"] = [
    R(30, 4, 4, 9), C(32, 6, 4.5),
    J(R(10, 14, 44, 40, 6), R(17, 24, 10, 10, 2), R(37, 24, 10, 10, 2), R(21, 41, 22, 6, 2)),
    R(3, 25, 7, 18, 2), R(54, 25, 7, 18, 2),
]
ICONS["ghost"] = [
    J("M7 61 V30 Q7 3 32 3 Q57 3 57 30 V61 L48.7 53 L40.3 61 L32 53 L23.7 61 L15.3 53 Z",
      E(23, 28, 5.5, 7.5), E(41, 28, 5.5, 7.5)),
]
ICONS["guard"] = [
    J("M6 4 H58 V30 Q58 50 32 61 Q6 50 6 30 Z",
      C(32, 20, 7.5), "M18 47 Q18 31 32 31 Q46 31 46 47 Z"),
]

# Places and objectives -------------------------------------------------------------------------------------------------

ICONS["flag"] = [
    R(8, 3, 7, 58, 3),
    "M15 6 Q26 1 36 7 Q47 13 59 7 V37 Q47 43 36 37 Q26 31 15 36 Z",
]
ICONS["target"] = [J(C(32, 32, 29), C(32, 32, 22), C(32, 32, 16), C(32, 32, 10), C(32, 32, 5))]
ICONS["exit"] = [
    J(R(10, 3, 44, 58, 3), R(17, 10, 30, 52)),
    J(P((17, 10), (39, 16), (39, 60), (17, 62)), C(33, 38, 3)),
]
ICONS["house"] = [
    "M32 4 L62 31 H53 V60 H38 V42 H26 V60 H11 V31 H2 Z",
    R(43, 8, 8, 16),
]
ICONS["tent"] = [
    R(29, 2, 6, 10, 2),
    J(P((1, 58), (32, 9), (63, 58)), P((32, 28), (44, 58), (20, 58))),
]
ICONS["vehicle"] = [
    J("M3 45 V34 Q3 29 8 28 L17 27 L24 15 Q26 13 30 13 H44 Q48 13 50 16 L57 27 Q61 28 61 34 V45 H58 "
      "A11 11 0 0 0 36 45 H28 A11 11 0 0 0 6 45 Z",
      P((27, 18), (35, 18), (35, 27), (21, 27)), P((40, 18), (46, 18), (51, 27), (40, 27))),
    C(17, 47, 8), C(47, 47, 8),
]
ICONS["helicopter"] = [
    R(3, 5, 52, 5, 2.5), R(26, 8, 6, 9),
    J(E(27, 30, 18, 13), "M11 28 Q12 20 22 19 V30 H11 Z"),
    line(40, 29, 57, 25, 7), R(53, 15, 7, 17, 3),
    R(16, 42, 5, 11), R(33, 42, 5, 11), R(6, 51, 42, 5, 2.5),
]
ICONS["portal"] = [
    band(32, 32, 22, 29, 180, 360),
    band(39, 32, 15, 22, 0, 180),
    band(32, 32, 8, 15, 180, 360),
    band(39, 32, 1, 8, 0, 180),
    C(4 + 3.5, 32, 3.5),
]
ICONS["objective"] = [J(C(32, 32, 30), C(32, 32, 24), star(32, 34, 20, 8.5))]
ICONS["question"] = [
    band(32, 20, 9, 18, 190, 450),
    R(27.5, 29, 9, 16, 2),
    C(32, 55, 6.5),
]

# Kinds -----------------------------------------------------------------------------------------------------------------
# kind (MinimapNames), picture, colour, z-index. mate 50 and self 60 stay on top; ping 40, npc-boss 30, cluster 25.

KINDS: list[tuple[str, str, str, int]] = [
    ("crate-open", "crate_open", GOLD, 9),
    ("chest", "chest", PURPLE, 11),
    ("airdrop", "airdrop", WARN, 12),
    ("supply", "supply", SUCCESS, 10),
    ("weapon-crate", "weapon_crate", GOLD, 10),
    ("ammo-box", "ammo_box", GOLD, 9),
    ("bag", "bag", GOLD, 8),
    ("coins", "coin_pile", GOLD, 8),
    ("skull", "skull", DANGER, 21),
    ("skull-crossbones", "skull_crossbones", DANGER, 21),
    ("danger", "danger", WARN, 34),
    ("explosion", "explosion", DANGER, 35),
    ("biohazard", "biohazard", SUCCESS, 34),
    ("fire", "fire", WARN, 34),
    ("npc-zombie", "zombie", SUCCESS, 20),
    ("npc-soldier", "soldier", DANGER, 22),
    ("npc-merchant", "merchant", GOLD, 18),
    ("npc-animal", "animal", WARN, 18),
    ("npc-robot", "robot", INFO, 22),
    ("npc-ghost", "ghost", INK, 19),
    ("npc-guard", "guard", INFO, 24),
    ("flag", "flag", INK, 38),
    ("target", "target", DANGER, 38),
    ("exit", "exit", SUCCESS, 16),
    ("house", "house", INK, 14),
    ("tent", "tent", INK, 14),
    ("vehicle", "vehicle", INFO, 16),
    ("helicopter", "helicopter", INFO, 26),
    ("portal", "portal", PURPLE, 32),
    ("objective", "objective", WARN, 39),
    ("question", "question", INK, 15),
]

# Existing kinds re-pointed to a picture here (their colour and order stay in the hand-written rules).
REPOINT = {"loot": "crate", "npc": "npc", "npc-boss": "boss"}


def css_block() -> str:
    out = [BEGIN, "/* Written by tools/minimap_marks.py. Do not edit. */"]
    for kind, file in REPOINT.items():
        out.append(f'.mm-mark.kind-{kind} .mm-mark-icon {{ background-image: url( "{URL}/{file}.vsvg" ); }}')
    for kind, file, colour, z in KINDS:
        out.append(f".mm-mark.kind-{kind} {{ z-index: {z}; }}")
        out.append(f'.mm-mark.kind-{kind} .mm-mark-icon {{ background-image: url( "{URL}/{file}.vsvg" ); '
                   f"wash-color: {colour}; }}")
    out.append(END)
    return "\n".join(out)


def main() -> None:
    used = {file for _, file, _, _ in KINDS} | set(REPOINT.values())
    assert used == set(ICONS), used ^ set(ICONS)
    assert len({k for k, *_ in KINDS}) == len(KINDS)
    MARKS.mkdir(parents=True, exist_ok=True)
    for name, icon in ICONS.items():
        (MARKS / f"{name}.svg").write_text(svg(icon), encoding="utf-8")
    css = CSS.read_text(encoding="utf-8")
    start, end = css.index(BEGIN), css.index(END) + len(END)
    CSS.write_text(css[:start] + css_block() + css[end:], encoding="utf-8")
    print(f"wrote {len(ICONS)} icons to {MARKS.relative_to(ROOT)} and the MARKS block of {CSS.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
