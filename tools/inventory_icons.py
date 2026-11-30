"""
Writes the inventory item icons and the ITEMS block of uikit_inventory.css.

    python tools/inventory_icons.py

Each icon is a list of shapes in a 64x64 box. A shape is one <path> (fill-rule evenodd: a subpath inside another cuts a
hole), optionally with a transform, which is baked into the coordinates so the SVG holds nothing but white paths. The
stylesheet tints them with wash-color. Edit the shapes here, never the .svg files or the ITEMS block by hand.

Style: bold silhouettes that read at 32px (about 4-6 units for a thin part), holes for detail, no strokes or text.
"""

from __future__ import annotations

import math
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ITEMS = ROOT / "workshop" / "panorama" / "images" / "custom_game" / "uikit" / "items"
CSS = ROOT / "workshop" / "panorama" / "styles" / "custom_game" / "uikit_inventory.css"
ICON_CSS = ROOT / "workshop" / "panorama" / "styles" / "custom_game" / "uikit_icons.css"
"""The same pictures as icon-<name> on any .uikit-icon panel: the hint, status, loadout and randomizer include it."""
BEGIN = "/* ITEMS:BEGIN */"
END = "/* ITEMS:END */"


# Shapes ---------------------------------------------------------------------------------------------------------------


def n(v: float) -> str:
    v = round(v, 2)
    return f"{v:g}" if v != int(v) else str(int(v))


def R(x: float, y: float, w: float, h: float, r: float = 0) -> str:
    """Rectangle, corners rounded by r."""
    if r <= 0:
        return f"M{n(x)} {n(y)} H{n(x + w)} V{n(y + h)} H{n(x)} Z"
    r = min(r, w / 2, h / 2)
    return (
        f"M{n(x + r)} {n(y)} H{n(x + w - r)} A{n(r)} {n(r)} 0 0 1 {n(x + w)} {n(y + r)} V{n(y + h - r)} "
        f"A{n(r)} {n(r)} 0 0 1 {n(x + w - r)} {n(y + h)} H{n(x + r)} A{n(r)} {n(r)} 0 0 1 {n(x)} {n(y + h - r)} "
        f"V{n(y + r)} A{n(r)} {n(r)} 0 0 1 {n(x + r)} {n(y)} Z"
    )


def E(cx: float, cy: float, rx: float, ry: float | None = None) -> str:
    """Ellipse (circle when ry is None)."""
    ry = rx if ry is None else ry
    return (
        f"M{n(cx - rx)} {n(cy)} A{n(rx)} {n(ry)} 0 1 0 {n(cx + rx)} {n(cy)} "
        f"A{n(rx)} {n(ry)} 0 1 0 {n(cx - rx)} {n(cy)} Z"
    )


def C(cx: float, cy: float, r: float) -> str:
    return E(cx, cy, r)


def ring(cx: float, cy: float, r1: float, r2: float) -> str:
    return C(cx, cy, r1) + " " + C(cx, cy, r2)


def P(*pts: tuple[float, float]) -> str:
    """Polygon."""
    return "M" + " L".join(f"{n(x)} {n(y)}" for x, y in pts) + " Z"


def _pt(cx: float, cy: float, r: float, a: float) -> tuple[float, float]:
    return cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))


def band(cx: float, cy: float, r1: float, r2: float, a0: float, a1: float) -> str:
    """Arc band between radii r1 < r2, from angle a0 to a1 (degrees, clockwise on screen, 0 = right)."""
    big = 1 if a1 - a0 > 180 else 0
    o0, o1 = _pt(cx, cy, r2, a0), _pt(cx, cy, r2, a1)
    i1, i0 = _pt(cx, cy, r1, a1), _pt(cx, cy, r1, a0)
    return (
        f"M{n(o0[0])} {n(o0[1])} A{n(r2)} {n(r2)} 0 {big} 1 {n(o1[0])} {n(o1[1])} L{n(i1[0])} {n(i1[1])} "
        f"A{n(r1)} {n(r1)} 0 {big} 0 {n(i0[0])} {n(i0[1])} Z"
    )


def line(x1: float, y1: float, x2: float, y2: float, w: float) -> str:
    """A bar of width w from one point to another."""
    dx, dy = x2 - x1, y2 - y1
    k = w / 2 / math.hypot(dx, dy)
    ox, oy = -dy * k, dx * k
    return P((x1 + ox, y1 + oy), (x2 + ox, y2 + oy), (x2 - ox, y2 - oy), (x1 - ox, y1 - oy))


def star(cx: float, cy: float, ro: float, ri: float, points: int = 5, rot: float = -90) -> str:
    pts = []
    for i in range(points * 2):
        pts.append(_pt(cx, cy, ro if i % 2 == 0 else ri, rot + i * 180 / points))
    return P(*pts)


def cross(cx: float, cy: float, s: float, h: float, rot: float = 0) -> str:
    """Plus sign: arms s from the centre, h half-thick, turned by rot degrees."""
    pts = [(h, -s), (h, -h), (s, -h), (s, h), (h, h), (h, s), (-h, s), (-h, h), (-s, h), (-s, -h), (-h, -h), (-h, -s)]
    c, si = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    return P(*[(cx + x * c - y * si, cy + x * si + y * c) for x, y in pts])


def heart(cx: float, cy: float, s: float) -> str:
    """Heart about 2s wide, centred on (cx, cy)."""
    d = (
        "M0 0.9 C-0.38 0.58 -0.88 0.25 -0.88 -0.25 C-0.88 -0.56 -0.62 -0.75 -0.38 -0.75 "
        "C-0.19 -0.75 -0.06 -0.62 0 -0.5 C0.06 -0.62 0.19 -0.75 0.38 -0.75 "
        "C0.62 -0.75 0.88 -0.56 0.88 -0.25 C0.88 0.25 0.38 0.58 0 0.9 Z"
    )
    return bake(d, (s, 0, 0, s, cx, cy))


def bolt(cx: float, cy: float, s: float) -> str:
    """Lightning bolt about s tall, centred on (cx, cy)."""
    pts = [(0.12, -0.5), (-0.26, 0.06), (-0.02, 0.06), (-0.12, 0.5), (0.28, -0.12), (0.04, -0.12), (0.18, -0.5)]
    return P(*[(cx + x * s, cy + y * s) for x, y in pts])


def flame(cx: float, bottom: float, w: float, h: float) -> str:
    """Flame: a teardrop whose tip leans right, base width w."""
    x0, x1 = cx - w / 2, cx + w / 2
    return (
        f"M{n(cx)} {n(bottom)} C{n(x0 - w * 0.1)} {n(bottom)} {n(x0 - w * 0.05)} {n(bottom - h * 0.45)} "
        f"{n(cx - w * 0.1)} {n(bottom - h * 0.7)} C{n(cx)} {n(bottom - h * 0.82)} {n(cx + w * 0.05)} "
        f"{n(bottom - h * 0.9)} {n(cx + w * 0.08)} {n(bottom - h)} C{n(x1 + w * 0.15)} {n(bottom - h * 0.6)} "
        f"{n(x1 + w * 0.1)} {n(bottom)} {n(cx)} {n(bottom)} Z"
    )


def arrow_arc(cx: float, cy: float, r1: float, r2: float, a0: float, a1: float, head: float = 9) -> list[str]:
    """Arc band from a0 to a1 (clockwise) ending in an arrowhead that points on, clockwise."""
    mid = (r1 + r2) / 2
    base_in, base_out = _pt(cx, cy, r1 - 4, a1), _pt(cx, cy, r2 + 4, a1)
    tip = _pt(cx, cy, mid, a1 + math.degrees(head / mid))
    return [band(cx, cy, r1, r2, a0, a1 + 1), P(base_in, base_out, tip)]


def hex_ring(cx: float, cy: float, r: float, w: float) -> str:
    """Hexagon outline, w thick, pointy top."""
    def hexagon(radius: float) -> str:
        return P(*[_pt(cx, cy, radius, -90 + 60 * i) for i in range(6)])
    return J(hexagon(r + w / 2), hexagon(r - w / 2))


def chord_in_ellipse(cx: float, cy: float, rx: float, ry: float, x1: float, y1: float, x2: float, y2: float,
                     inset: float = 0.0) -> tuple[tuple[float, float], tuple[float, float]]:
    """The part of the segment inside the ellipse shrunk by inset: a hole cut along a line stays inside the shape."""
    inside = []
    for i in range(401):
        t = i / 400
        x, y = x1 + (x2 - x1) * t, y1 + (y2 - y1) * t
        if ((x - cx) / (rx - inset)) ** 2 + ((y - cy) / (ry - inset)) ** 2 <= 1:
            inside.append((x, y))
    return inside[0], inside[-1]


def icon_at(name: str, k: float, dx: float, dy: float, a: float = 0) -> list[str]:
    """Another icon, scaled by k about its centre, turned by a, then moved: to build one icon out of others."""
    shapes, outer = ICONS[name] if isinstance(ICONS[name], tuple) else (ICONS[name], None)
    out = []
    for shape in shapes:
        d, m = shape if isinstance(shape, tuple) else (shape, None)
        out.append((d, then(*[t for t in (m, outer) if t is not None], scale(k), rot(a), move(dx, dy))))
    return out


# Transforms (baked into the path data) --------------------------------------------------------------------------------


def rot(a: float, cx: float = 32, cy: float = 32) -> tuple:
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
    return (c, s, -s, c, cx - c * cx + s * cy, cy - s * cx - c * cy)


def move(dx: float, dy: float) -> tuple:
    return (1, 0, 0, 1, dx, dy)


def scale(k: float, cx: float = 32, cy: float = 32) -> tuple:
    return (k, 0, 0, k, cx - k * cx, cy - k * cy)


def then(*ms: tuple) -> tuple:
    """Compose: the first applied first."""
    a, b, c, d, e, f = 1, 0, 0, 1, 0, 0
    for A, B, Cc, D, Ee, F in ms:
        a, b, c, d, e, f = (A * a + Cc * b, B * a + D * b, A * c + Cc * d, B * c + D * d,
                            A * e + Cc * f + Ee, B * e + D * f + F)
    return (a, b, c, d, e, f)


_TOKEN = re.compile(r"[MLHVQCAZ]|-?\d*\.?\d+(?:e-?\d+)?")
_ARGS = {"M": 2, "L": 2, "H": 1, "V": 1, "Q": 4, "C": 6, "A": 7, "Z": 0}


def bake(d: str, m: tuple) -> str:
    """Apply an affine matrix (rotation, translation and uniform scale only) to absolute path data."""
    a, b, c, dd, e, f = m
    k = math.hypot(a, b)
    angle = math.degrees(math.atan2(b, a))

    def tp(x: float, y: float) -> str:
        return f"{n(a * x + c * y + e)} {n(b * x + dd * y + f)}"

    tokens = _TOKEN.findall(d)
    out, i, cmd = [], 0, ""
    cur = (0.0, 0.0)
    while i < len(tokens):
        if tokens[i].isalpha():
            cmd = tokens[i]
            i += 1
            if cmd == "Z":
                out.append("Z")
                continue
        v = [float(t) for t in tokens[i:i + _ARGS[cmd]]]
        i += _ARGS[cmd]
        if cmd == "H":
            cur = (v[0], cur[1])
            out.append("L" + tp(*cur))
        elif cmd == "V":
            cur = (cur[0], v[0])
            out.append("L" + tp(*cur))
        elif cmd == "A":
            cur = (v[5], v[6])
            out.append(f"A{n(v[0] * k)} {n(v[1] * k)} {n(v[2] + angle)} {int(v[3])} {int(v[4])} {tp(*cur)}")
        else:
            pairs = [tp(v[j], v[j + 1]) for j in range(0, len(v), 2)]
            cur = (v[-2], v[-1])
            out.append(cmd + " ".join(pairs))
    return " ".join(out)


def J(*parts: str) -> str:
    """One path of several subpaths (evenodd: an inner one cuts a hole)."""
    return " ".join(parts)


# Icons ----------------------------------------------------------------------------------------------------------------
# name: list of shapes; a shape is path data, or (path data, transform). An icon can also be (shapes, transform).

FLASHLIGHT = [
    R(11, 27, 23, 10, 3), R(17, 22, 8, 4), P((35, 27), (43, 21), (43, 43), (35, 37)), R(44, 18, 6, 28, 2),
]

ICONS: dict[str, object] = {}

# Medical ----------------------------------------------------------------------------------------------------------------

ICONS["medkit"] = [
    "M24 8 H40 Q43 8 43 11 V16 H38 V13 H26 V16 H21 V11 Q21 8 24 8 Z",
    J(R(6, 16, 52, 40, 5), cross(32, 36, 12, 5)),
]
ICONS["bandage"] = ([
    J("M12 22 H52 Q60 22 60 32 Q60 42 52 42 H12 Q4 42 4 32 Q4 22 12 22 Z", R(23, 26, 18, 12)),
    J(C(28, 30, 1.6), C(36, 30, 1.6), C(32, 32, 1.6), C(28, 34, 1.6), C(36, 34, 1.6)),
], rot(-45))
ICONS["syringe"] = ([
    J(R(15, 24, 30, 16, 2), R(20, 24, 2.5, 6), R(26, 24, 2.5, 6), R(32, 24, 2.5, 6), R(38, 24, 2.5, 6)),
    R(11, 19, 4, 26, 1.5),
    R(4, 29, 8, 6),
    R(1, 21, 4, 22, 1.5),
    P((45, 26), (51, 29), (51, 35), (45, 38)),
    R(51, 30.5, 12, 3),
], rot(-45))
ICONS["pills"] = [
    (J(R(4, 23, 40, 18, 9), "M24 26 H35 A6 6 0 0 1 35 38 H24 Z"), rot(-45, 24, 32)),
    (J(C(46, 46, 13), R(33.2, 44.5, 25.6, 3)), rot(-45, 46, 46)),
]
ICONS["adrenaline"] = ([
    J(R(4, 23, 40, 18, 5), R(14, 28, 22, 8, 2)),
    R(46, 23, 10, 18, 3),
    R(57, 27, 5, 10, 2),
], rot(-45))
ICONS["splint"] = ([
    R(12, 21, 40, 8), C(11, 20, 5.5), C(11, 30, 5.5), C(53, 20, 5.5), C(53, 30, 5.5),
    R(4, 37, 56, 9, 2),
    R(19, 17, 8, 33, 2), R(37, 17, 8, 33, 2),
], then(move(0, -1), rot(-35)))
ICONS["defibrillator"] = [
    J(R(20, 4, 24, 14, 5), R(25, 9, 14, 9, 2)),
    J(R(4, 14, 56, 44, 6), heart(32, 37, 19), bolt(32, 37, 22)),
]
ICONS["energy_drink"] = [
    R(19, 4, 26, 5, 2),
    J(R(16, 10, 32, 50, 5), bolt(32, 35, 34)),
]
ICONS["painkillers"] = [
    J(R(14, 4, 36, 13, 2), R(20, 4, 3, 7), R(27, 4, 3, 7), R(34, 4, 3, 7), R(41, 4, 3, 7)),
    J(R(17, 19, 30, 41, 4), (cross(32, 39, 9, 3.5))),
]

# Weapons ----------------------------------------------------------------------------------------------------------------

ICONS["pistol"] = [
    R(8, 15, 50, 12, 2),
    R(53, 12, 4, 4), R(9, 12, 5, 4),
    P((10, 27), (30, 27), (27, 54), (8, 54)),
    J(R(28, 26, 16, 14, 6), R(32, 30.5, 8, 5.5, 2.5)),
]
ICONS["revolver"] = [
    R(36, 17, 26, 8, 1.5), R(57, 13, 4, 5),
    R(22, 14, 15, 16, 3),
    P((12, 17), (22, 15), (22, 30), (12, 30)),
    P((9, 10), (15, 9), (19, 16), (13, 18)),
    P((12, 28), (25, 28), (21, 54), (6, 54), (5, 48)),
    J(R(22, 27, 16, 14, 6), R(26, 30, 8, 6, 3)),
]
ICONS["smg"] = [
    R(14, 16, 38, 14, 2), R(52, 20, 10, 6),
    R(40, 12, 8, 5),
    J(R(2, 17, 13, 12, 2), R(5, 21, 8, 4)),
    R(36, 30, 8, 26, 1.5),
    P((16, 30), (27, 30), (24, 50), (13, 50)),
    J(R(25, 27, 13, 12, 5), R(28, 30, 6, 5.5, 2.5)),
]
ICONS["rifle"] = [
    R(36, 23, 27, 5),
    R(20, 21, 18, 10, 1.5),
    P((22, 21), (22, 35), (15, 35), (5, 42), (1, 42), (1, 27), (10, 24)),
    P((38, 27), (55, 27), (55, 31), (38, 33)),
    R(26, 15, 16, 6, 2),
    J(R(30, 30, 4, 6), C(32, 37, 3)),
    J(R(19, 30, 11, 9, 4), R(22, 31, 5, 5, 2)),
]
ICONS["assault_rifle"] = [
    R(19, 20, 27, 11, 1.5),
    R(46, 21, 11, 9, 2), R(57, 23.5, 6, 4),
    R(49, 15, 4, 6),
    J(R(25, 13, 16, 7, 2), R(28, 16, 10, 4)),
    P((1, 20), (19, 22), (19, 30), (3, 35), (1, 35)),
    P((35, 31), (43, 31), (47, 50), (39, 52)),
    P((21, 31), (29, 31), (26, 46), (18, 46)),
]
ICONS["shotgun"] = [
    R(26, 19, 37, 5),
    R(30, 25, 28, 3.5),
    R(38, 23, 16, 9, 2.5),
    R(19, 18, 13, 12, 1.5),
    P((1, 24), (20, 19), (20, 30), (5, 39), (1, 39)),
    J(R(20, 28, 11, 9, 4), R(23, 28, 5, 5.5, 2)),
]
ICONS["sniper"] = [
    R(34, 25, 24, 4), R(57, 23.5, 6, 7, 1),
    R(18, 23, 18, 9, 1.5),
    J(R(21, 13, 22, 7, 2), R(17, 11, 6, 11, 2), R(41, 10, 7, 13, 2)),
    R(25, 19, 4, 5), R(36, 19, 4, 5),
    P((1, 24), (18, 24), (18, 34), (12, 34), (4, 42), (1, 42)),
    line(50, 29, 56, 44, 3.5), line(50, 29, 44, 44, 3.5),
]
ICONS["lmg"] = [
    R(15, 19, 27, 12, 1.5),
    J(R(42, 20, 12, 10, 2), R(44, 23, 2.5, 4), R(48.5, 23, 2.5, 4)),
    R(54, 23, 9, 4),
    R(30, 14, 8, 5),
    R(25, 31, 14, 14, 1.5),
    P((1, 20), (15, 21), (15, 31), (1, 35)),
    P((16, 31), (23, 31), (21, 45), (13, 45)),
    line(52, 28, 58, 44, 3.5), line(52, 28, 46, 44, 3.5),
]
ICONS["knife"] = ([
    "M30 25 H52 L62 31 Q55 39 30 39 Z",
    R(25, 19, 5, 26, 2),
    J(R(6, 25, 19, 14, 4), R(10, 30.5, 11, 3, 1.5)),
    R(2, 24, 5, 16, 2),
], rot(-45))
ICONS["machete"] = ([
    "M24 24 H48 Q60 22 63 30 Q60 42 46 42 Q36 42 24 40 Z",
    J(R(4, 26, 21, 12, 4), C(11, 32, 2), C(18, 32, 2)),
], rot(-45))
ICONS["axe"] = ([
    R(28.5, 10, 7, 52, 3),
    "M28 10 L14 4 Q6 16 14 32 L28 25 Z",
    R(27, 9, 10, 17, 2),
    R(36, 11, 6, 11, 2),
], rot(30))
ICONS["bat"] = ([
    C(6, 32, 4.5),
    R(7, 29, 20, 6, 2),
    "M25 29 L50 25 Q62 24 62 32 Q62 40 50 39 L25 35 Z",
], rot(-45))
ICONS["crossbow"] = [
    J("M4 28 Q32 8 60 28 L60 35 Q32 15 4 35 Z"),
    line(6, 32, 32, 44, 2.5), line(58, 32, 32, 44, 2.5),
    R(28.5, 10, 7, 48, 2),
    P((32, 1), (38, 11), (26, 11)),
    P((27, 44), (37, 44), (40, 62), (24, 62)),
]
ICONS["bow"] = [
    "M14 3 Q34 10 38 26 L44 26 L44 38 L38 38 Q34 54 14 61 L12 56 Q30 48 32 32 Q30 16 12 8 Z",
    R(12, 6, 2.5, 52),
    R(6, 30.5, 48, 3),
    P((52, 25), (63, 32), (52, 39)),
    P((2, 24), (9, 24), (16, 30.5), (8, 30.5)), P((2, 40), (9, 40), (16, 33.5), (8, 33.5)),
]
ICONS["arrow"] = ([
    R(12, 29.5, 40, 5),
    P((48, 22), (63, 32), (48, 42)),
    P((2, 21), (11, 21), (22, 29.5), (12, 29.5)),
    P((2, 43), (11, 43), (22, 34.5), (12, 34.5)),
], rot(-45))
ICONS["rocket_launcher"] = [
    R(4, 22, 48, 12, 2), R(1, 19, 6, 18, 1.5),
    "M52 20 Q63 20 63 28 Q63 36 52 36 Z",
    J(R(26, 13, 10, 9, 1.5), R(29, 16, 4, 3)),
    P((18, 34), (25, 34), (23, 48), (16, 48)),
    P((34, 34), (41, 34), (39, 44), (32, 44)),
]
ICONS["flamethrower"] = [
    R(6, 24, 30, 10, 2),
    R(36, 26, 8, 6),
    J(flame(52, 40, 18, 30), flame(51, 37, 7, 14)),
    P((10, 34), (17, 34), (15, 46), (8, 46)),
    R(24, 34, 7, 8, 1),
    R(14, 46, 26, 10, 5),
    R(28, 41, 4, 6),
]
ICONS["taser"] = [
    R(12, 17, 34, 14, 3),
    R(46, 18, 7, 4, 1), R(46, 26, 7, 4, 1),
    P((14, 31), (27, 31), (24, 54), (10, 54)),
    J(R(25, 28, 14, 12, 5), R(28, 31, 7, 5.5, 2.5)),
    P((58, 10), (63, 10), (59, 21), (63, 21), (53, 38), (56, 25), (52, 25)),
]

# Ammo -------------------------------------------------------------------------------------------------------------------

ICONS["ammo"] = [
    s for x in (12, 27, 42)
    for s in (f"M{x} 28 V22 Q{x} 12 {x + 5} 9 Q{x + 10} 12 {x + 10} 22 V28 Z", R(x, 31, 10, 20), R(x - 1, 53, 12, 4))
]
ICONS["ammo_pistol"] = [
    s for x in (7, 25, 43)
    for s in (f"M{x} 28 Q{x} 16 {x + 7} 16 Q{x + 14} 16 {x + 14} 28 Z", R(x, 30, 14, 16), R(x - 1, 48, 16, 4, 1))
]
ICONS["ammo_rifle"] = [
    s for x in (12, 36)
    for s in (f"M{x + 3} 22 Q{x + 3} 10 {x + 8} 3 Q{x + 13} 10 {x + 13} 22 Z",
              P((x + 3, 24), (x + 13, 24), (x + 13, 27), (x + 16, 31), (x + 16, 55), (x, 55), (x, 31), (x + 3, 27)),
              R(x - 1, 57, 18, 4, 1))
]
ICONS["ammo_shotgun"] = [
    s for x in (6, 25, 44)
    for s in (J(R(x, 8, 14, 34, 2), R(x + 3, 11, 8, 3)), R(x, 44, 14, 10, 1), R(x - 1, 55, 16, 4, 1))
]
ICONS["ammo_sniper"] = ([
    "M27 19 Q27 8 32 1 Q37 8 37 19 Z",
    P((27, 21), (37, 21), (37, 25), (42, 30), (42, 56), (22, 56), (22, 30), (27, 25)),
    R(21, 58, 22, 5, 1),
], rot(45))
ICONS["magazine"] = ([
    "M18 2 H38 Q46 2 50 5.5 Q46 9 38 9 H18 Z",
    R(15, 10, 26, 4, 1),
    J("M16 15 H40 V34 Q40 46 46 54 L30 60 Q22 48 20 36 Z",
      R(25, 20, 9, 3, 1.5), R(25, 26, 9, 3, 1.5), R(26, 32, 9, 3, 1.5)),
    P((28, 61), (48, 54), (50, 58), (30, 64)),
], move(4, 0))
ICONS["arrows_quiver"] = ([
    J(R(18, 26, 28, 36, 5), R(18, 34, 28, 3)),
    R(21.5, 10, 4, 17), R(30, 6, 4, 21), R(38.5, 10, 4, 17),
    P((23.5, 2), (28, 11), (19, 11)), P((32, 0), (36.5, 8), (27.5, 8)), P((40.5, 2), (45, 11), (36, 11)),
], rot(20))

# Throwables -------------------------------------------------------------------------------------------------------------

ICONS["grenade"] = [
    J(C(20, 12, 5), C(20, 12, 2.5)),
    R(24, 14, 12, 7),
    "M36 14 H44 Q50 14 50 20 V31 H46 V21 Q46 18 43 18 H36 Z",
    J(C(30, 40, 18), R(12, 33, 36, 2.5), R(12, 44.5, 36, 2.5)),
]
ICONS["smoke"] = [
    J(C(12, 12, 6), C(12, 12, 3)),
    R(14, 18, 24, 7, 2),
    R(36, 19, 5, 24, 2),
    J(R(11, 26, 30, 34, 4), R(11, 34, 30, 3), R(11, 49, 30, 3)),
    J(C(52, 12, 9), C(47, 25, 6), C(57, 26, 6.5)),
]
ICONS["flashbang"] = [
    J(C(12, 10, 6), C(12, 10, 3)),
    R(18, 14, 22, 7, 2),
    R(38, 15, 5, 26, 2),
    J(R(14, 22, 30, 38, 4),
      R(19, 28, 5, 9, 2), R(26.5, 28, 5, 9, 2), R(34, 28, 5, 9, 2),
      R(19, 43, 5, 9, 2), R(26.5, 43, 5, 9, 2), R(34, 43, 5, 9, 2)),
    line(47, 10, 58, 3, 4), line(49, 22, 62, 22, 4), line(47, 32, 58, 39, 4),
]
ICONS["molotov"] = [
    flame(32, 14, 14, 14),
    R(26, 14, 12, 4, 1),
    R(27, 18, 10, 9),
    J("M20 33 Q20 27 28 27 H36 Q44 27 44 33 V57 Q44 61 40 61 H24 Q20 61 20 57 Z", R(24, 38, 16, 13, 2)),
]
ICONS["decoy"] = [
    J(C(10, 14, 5), C(10, 14, 2.5)),
    R(15, 17, 12, 6, 1.5),
    J(C(21, 40, 16), R(6.4, 34, 29.2, 2.5), R(6.4, 43.5, 29.2, 2.5)),
    band(21, 40, 21, 26, -45, 45), band(21, 40, 31, 36, -45, 45),
]
ICONS["c4"] = [
    "M18 20 Q16 8 28 8 H36 V12 H28 Q21 12 22 20 Z",
    "M42 20 Q44 10 52 10 L54 6 L57 8 L54 14 Q47 14 46 20 Z",
    J(R(4, 20, 56, 40, 3),
      R(21.5, 20, 2.5, 8), R(40, 20, 2.5, 8), R(21.5, 52, 2.5, 8), R(40, 52, 2.5, 8),
      R(10, 28, 44, 24, 2), R(13, 31, 38, 18, 1), R(17, 34, 30, 7, 1),
      C(20, 45, 1.6), C(26, 45, 1.6), C(32, 45, 1.6), C(38, 45, 1.6), C(44, 45, 1.6)),
]
ICONS["mine"] = [
    R(25, 14, 14, 7, 2),
    J("M8 35 Q8 23 32 23 Q56 23 56 35 Z", E(32, 23, 9, 2.5)),
    J("M4 38 H60 V44 Q60 54 32 54 Q4 54 4 44 Z", R(11, 42, 3, 7, 1.5), R(20, 43, 3, 8, 1.5), R(30.5, 43, 3, 8, 1.5),
      R(41, 43, 3, 8, 1.5), R(50, 42, 3, 7, 1.5)),
]
ICONS["claymore"] = [
    R(19, 8, 6, 9, 1), R(39, 8, 6, 9, 1),
    J("M6 17 Q32 25 58 17 V43 Q32 51 6 43 Z", "M12 30 Q32 36 52 30 V34 Q32 40 12 34 Z"),
    P((14, 45), (19, 46), (14, 60), (9, 60)), P((45, 46), (50, 45), (55, 60), (50, 60)),
]

# Gear -------------------------------------------------------------------------------------------------------------------

ICONS["armor"] = [
    J("M32 5 L55 12 V30 Q55 48 32 59 Q9 48 9 30 V12 Z", "M32 11 L15 16.5 V30 Q15 44 32 52.5 Q49 44 49 30 V16.5 Z"),
    "M32 17 L43 20.5 V30 Q43 40 32 46 Z",
]
ICONS["helmet"] = [
    J("M6 40 Q6 12 32 12 Q56 12 58 36 L62 39 Q63 44 58 44 H9 Q6 44 6 40 Z", R(5.5, 33, 50.5, 3)),
    "M14 46 Q18 58 32 58 H44 V53 H32 Q23 53 20 46 Z",
]
ICONS["backpack"] = [
    J(R(23, 4, 18, 12, 5), R(27, 8, 10, 8, 2)),
    J(R(13, 12, 38, 50, 9), R(13, 24, 38, 3), R(19, 33, 26, 23, 4), R(22.5, 36.5, 19, 16, 2), R(22.5, 41, 19, 2.5)),
    R(8, 28, 5, 24, 2), R(51, 28, 5, 24, 2),
]
ICONS["vest"] = [
    J("M16 5 H26 Q27 14 32 14 Q37 14 38 5 H48 V16 Q55 18 56 26 V56 Q56 61 51 61 H13 Q8 61 8 56 V26 Q9 18 16 16 Z",
      R(8, 36, 48, 3), R(20.5, 39, 3, 22), R(40.5, 39, 3, 22), R(16, 23, 3, 10), R(45, 23, 3, 10)),
]
ICONS["gas_mask"] = [
    J("M32 4 Q53 4 55 24 Q56 40 44 48 H20 Q8 40 9 24 Q11 4 32 4 Z", C(22, 23, 7.5), C(42, 23, 7.5)),
    J(R(21, 41, 22, 19, 5), R(25, 47, 14, 2.5), R(25, 52, 14, 2.5)),
]
ICONS["night_vision"] = [
    R(19, 4, 26, 8, 3),
    R(28, 10, 8, 16),
    J(R(4, 24, 56, 28, 10), C(19, 38, 8.5), C(19, 38, 4), C(45, 38, 8.5), C(45, 38, 4)),
]
ICONS["binoculars"] = [
    R(11, 8, 14, 10, 2), R(39, 8, 14, 10, 2),
    J(R(6, 19, 24, 40, 8), R(6, 46, 24, 3)),
    J(R(34, 19, 24, 40, 8), R(34, 46, 24, 3)),
    R(28, 25, 8, 14, 2),
]
ICONS["scope"] = [
    J(C(32, 32, 28), C(32, 32, 23)),
    R(29.5, 2, 5, 22), R(29.5, 40, 5, 22), R(2, 29.5, 22, 5), R(40, 29.5, 22, 5),
    C(32, 32, 3.5),
]
ICONS["radio"] = [
    R(36, 2, 6, 16, 2),
    R(13, 24, 5, 14, 2),
    J(R(17, 14, 30, 47, 5), R(23, 20, 18, 3, 1.5), R(23, 26, 18, 3, 1.5), R(23, 32, 18, 3, 1.5),
      R(23, 41, 18, 12, 2)),
]
ICONS["compass"] = [
    J(R(28, 1, 8, 8, 3), R(30.5, 3.5, 3, 3)),
    J(C(32, 35, 27), C(32, 35, 22)),
    P((32, 16), (38.5, 35), (25.5, 35)),
    J(P((25.5, 35), (38.5, 35), (32, 54)), P((29.5, 37.5), (34.5, 37.5), (32, 46))),
]
ICONS["map"] = [
    J(P((3, 14), (22, 8), (42, 14), (61, 8), (61, 50), (42, 56), (22, 50), (3, 56)),
      P((20.5, 9), (23.5, 9), (23.5, 51), (20.5, 51)), P((40.5, 13), (43.5, 13), (43.5, 55), (40.5, 55)),
      cross(51, 24, 6, 1.8, 45), C(10, 42, 2.2), C(16, 36, 2.2), C(30, 34, 2.2), C(35, 28, 2.2)),
]
ICONS["gps"] = [
    R(39, 1, 6, 8, 1.5),
    J(R(15, 7, 34, 54, 6), R(20, 12, 24, 27, 2),
      "M32 34 L25.5 25 A8 8 0 1 1 38.5 25 Z", C(32, 21.5, 3),
      C(25, 49, 4), C(39, 49, 4)),
]
ICONS["parachute"] = [
    "M3 28 Q3 4 32 4 Q61 4 61 28 Q54 22 46.5 28 Q39 22 32 28 Q25 22 17.5 28 Q10 22 3 28 Z",
    line(5, 27, 28, 48, 2.5), line(59, 27, 36, 48, 2.5), line(18.5, 27, 30, 48, 2.5), line(45.5, 27, 34, 48, 2.5),
    J(R(24, 47, 16, 14, 2), R(24, 53, 16, 2.5)),
]
ICONS["rope"] = [
    J(C(28, 28, 25), C(28, 28, 19.5), C(28, 28, 15), C(28, 28, 9.5)),
    R(46, 38, 7, 24, 3.5),
    R(44, 52, 11, 4, 1),
]
ICONS["toolbox"] = [
    J(R(20, 8, 24, 16, 4), R(25, 13, 14, 11, 2)),
    J(R(4, 22, 56, 36, 4), R(4, 32, 56, 3), R(28, 28, 8, 11, 1.5), R(30.5, 28, 3, 8)),
]
ICONS["wrench"] = ([
    "M60.25 28 A11 11 0 1 0 60.25 36 L50 36 V28 Z",
    R(14, 28, 34, 8, 3),
    J(C(11, 32, 9), C(11, 32, 4.5)),
], rot(-45))
ICONS["lockpick"] = ([
    J(R(2, 15, 24, 11, 4), C(8, 20.5, 2.5)),
    R(25, 18.5, 26, 4),
    P((48, 18.5), (54, 12), (58, 14), (52, 22.5)),
    R(8, 38, 48, 5),
    R(51, 38, 5, 13),
], rot(-25))
ICONS["key"] = [
    J(C(17, 32, 13), C(17, 32, 6)),
    R(29, 29, 31, 6), R(45, 35, 5, 8), R(53, 35, 5, 11),
]
ICONS["keycard"] = [
    J(R(4, 10, 56, 44, 5), R(26, 13, 12, 4, 2),
      R(10, 24, 17, 22, 2), C(18.5, 31, 4), "M12 44 Q12 37 18.5 37 Q25 37 25 44 Z",
      R(32, 26, 22, 4, 2), R(32, 34, 22, 4, 2), R(32, 42, 14, 4, 2)),
]
ICONS["battery"] = [
    J(R(8, 18, 44, 28, 4), R(12, 22, 36, 20)),
    R(53, 26, 4, 12, 1),
    R(15, 25, 7, 14), R(25, 25, 7, 14), R(35, 25, 7, 14),
]
ICONS["flashlight_on"] = ([
    *[(s, move(-6, 0)) for s in FLASHLIGHT],
    P((47, 24), (58, 8), (62, 11), (50, 27)), R(48, 30, 15, 4), P((47, 40), (50, 37), (62, 53), (58, 56)),
], scale(0.82))
ICONS["flashlight_off"] = ([(s, move(3, 0)) for s in FLASHLIGHT], None)
ICONS["lantern"] = [
    band(32, 12, 6.5, 10.5, 180, 360),
    P((20, 18), (44, 18), (39, 11), (25, 11)),
    J(R(17, 20, 30, 30, 4), R(22, 25, 20, 20, 2), flame(32, 43, 10, 15)),
    R(14, 52, 36, 8, 2),
    R(20, 49, 24, 4),
]
ICONS["flare"] = [
    (J(R(4, 26, 38, 12, 2), R(30, 26, 3, 12)), rot(-45)),
    star(47, 17, 15, 6, 8, -90),
]
ICONS["campfire"] = [
    (R(6, 46, 52, 9, 4.5), rot(15, 32, 50)),
    (R(6, 46, 52, 9, 4.5), rot(-15, 32, 50)),
    J("M32 4 Q47 16 46 30 Q46 44 32 44 Q18 44 18 32 Q18 22 26 14 Q26 23 31 26 Q28 14 32 4 Z",
      "M32 25 Q39 32 38 37 Q37 41 32 41 Q27 41 26 37 Q26 31 32 25 Z"),
]

# Survival ---------------------------------------------------------------------------------------------------------------

ICONS["food"] = [
    J(C(32, 9, 4), C(32, 9, 1.8)),
    J(R(14, 15, 36, 43, 4), R(14, 22, 36, 3), R(14, 48, 36, 3), R(21, 30, 22, 13)),
]
ICONS["water"] = [
    R(25, 2, 14, 7, 1.5),
    P((26, 10), (38, 10), (44, 17), (20, 17)),
    J(R(17, 18, 30, 43, 6), "M32 28 Q41 39 41 44 A9 9 0 0 1 23 44 Q23 39 32 28 Z"),
]
ICONS["canned_food"] = [
    J(E(30, 34, 22, 6), E(30, 34, 18, 3.8)),
    J("M8 37 Q12 44 30 44 Q48 44 52 37 V54 Q52 62 30 62 Q8 62 8 54 Z", R(8, 48, 44, 3)),
    (J(E(30, 34, 18, 4), C(16, 34, 2.5)), then(rot(-35, 48, 34), move(4, -16))),
]
ICONS["meat"] = ([
    J(E(24, 32, 20, 16), "M10 26 Q14 18 24 17 L23 21 Q16 22 13 28 Z"),
    R(40, 28, 14, 8),
    C(55, 27, 5.5), C(55, 37, 5.5),
], rot(-40))
ICONS["apple"] = [
    "M32 18 Q40 12 48 16 Q60 22 57 38 Q53 57 42 59 Q36 60 32 57 Q28 60 22 59 Q11 57 7 38 Q4 22 16 16 Q24 12 32 18 Z",
    (R(29.5, 4, 5, 14, 2), rot(10, 32, 12)),
    "M36 13 Q41 2 53 5 Q48 15 36 13 Z",
]
ICONS["coffee"] = [
    J(R(42, 28, 17, 20, 8), R(46, 32, 9, 12, 4.5)),
    J("M8 24 H46 V50 Q46 60 36 60 H18 Q8 60 8 50 Z"),
    "M15 20 Q10 14 15 8 Q19 3 15 -2 L19 -2 Q23 3 19 8 Q14 14 19 20 Z",
    "M26 20 Q21 14 26 8 Q30 3 26 -2 L30 -2 Q34 3 30 8 Q25 14 30 20 Z",
    "M37 20 Q32 14 37 8 Q41 3 37 -2 L41 -2 Q45 3 41 8 Q36 14 41 20 Z",
]
ICONS["coffee"][2:] = [(s, then(move(0, 2), scale(0.85, 26, 20))) for s in ICONS["coffee"][2:]]
ICONS["tent"] = [
    R(30, 3, 4, 8, 1),
    J(P((2, 57), (32, 8), (62, 57)), P((32, 26), (43, 57), (21, 57))),
    R(1, 57, 62, 4, 1),
]
ICONS["fuel"] = [
    P((14, 14), (22, 4), (29, 8), (21, 18)),
    J("M22 12 H50 Q54 12 54 16 V58 Q54 62 50 62 H14 Q10 62 10 58 V24 Z",
      R(32, 17, 6, 8, 2), R(42, 17, 6, 8, 2),
      cross(32, 43, 13, 2.2, 45)),
]
ICONS["matches"] = [
    J(R(3, 36, 46, 25, 3), R(3, 41, 46, 3), R(3, 55, 46, 3)),
    (R(21, 30, 40, 5, 1.5), rot(-40, 21, 32.5)),
    (E(52.5, 32.5, 7, 5), rot(-40, 21, 32.5)),
]

# Misc -------------------------------------------------------------------------------------------------------------------

ICONS["coin"] = [J(C(32, 32, 28), C(32, 32, 23), C(32, 32, 19.5), star(32, 33, 13, 5.5))]
ICONS["cash"] = [
    J(R(2, 10, 54, 32, 3), R(6, 14, 46, 24, 2), R(9, 17, 40, 18, 1), E(29, 26, 7, 8), E(29, 26, 3, 4)),
    R(6, 45, 54, 5, 1.5),
    R(10, 53, 52, 5, 1.5),
]
ICONS["gem"] = [
    J(P((14, 8), (50, 8), (62, 24), (32, 59), (2, 24)),
      P((4, 22), (60, 22), (60, 25), (4, 25)),
      P((22, 9), (25, 9), (19, 22), (16, 22)), P((39, 9), (42, 9), (48, 22), (45, 22)),
      P((19, 25), (22, 25), (33, 54), (31, 56))),
]
ICONS["trophy"] = [
    J(R(3, 11, 16, 20, 7), R(8, 15, 7, 11, 3.5)),
    J(R(45, 11, 16, 20, 7), R(49, 15, 7, 11, 3.5)),
    J("M13 6 H51 V22 Q51 42 32 44 Q13 42 13 22 Z", star(32, 23, 10, 4.2)),
    R(28, 43, 8, 8),
    R(17, 51, 30, 9, 2),
]
ICONS["crate"] = [
    J(R(6, 6, 52, 52, 3), R(12, 12, 40, 40),
      P((12, 46), (46, 12), (52, 12), (52, 18), (18, 52), (12, 52))),
]
ICONS["skull"] = [
    J("M32 3 Q57 3 57 28 Q57 39 48 43 V53 Q48 58 43 58 H21 Q16 58 16 53 V43 Q7 39 7 28 Q7 3 32 3 Z",
      C(21.5, 29, 7), C(42.5, 29, 7), P((32, 37), (36.5, 45), (27.5, 45)),
      R(25, 50, 2.5, 8), R(30.75, 50, 2.5, 8), R(36.5, 50, 2.5, 8)),
]
ICONS["eye"] = [J("M2 32 Q32 2 62 32 Q32 62 2 32 Z", C(32, 32, 13), C(32, 32, 8), C(35.5, 28.5, 2.5))]
ICONS["shield"] = [
    J("M6 5 H58 V30 Q58 50 32 61 Q6 50 6 30 Z", star(32, 29, 15, 6.5)),
]
ICONS["lightning"] = [P((38, 2), (12, 36), (29, 36), (23, 62), (53, 24), (36, 24), (46, 2))]
ICONS["heart"] = [heart(32, 33, 32)]

# Powers -----------------------------------------------------------------------------------------------------------------

ICONS["fist"] = [
    J(R(12, 10, 40, 22, 7), R(21.5, 10, 2.5, 13), R(30.75, 10, 2.5, 13), R(40, 10, 2.5, 13)),
    R(16, 28, 34, 24, 6),
    R(6, 26, 20, 11, 5.5),
    R(22, 52, 24, 8, 2),
]
ICONS["rewind"] = [
    band(32, 32, 19, 26, -70, 215),
    P((4, 15), (20, 22), (8, 32)),
    line(32, 33, 32, 19, 5),
    line(32, 33, 41, 40, 5),
    C(32, 33, 4),
]
ICONS["ghost"] = [
    J("M10 30 Q10 6 32 6 Q54 6 54 30 V58 L47 51 L40 58 L32 51 L24 58 L17 51 L10 58 Z",
      E(24, 28, 4.5, 6), E(40, 28, 4.5, 6)),
]
ICONS["teleport"] = [
    C(32, 15, 7),
    R(23, 24, 18, 22, 7),
    J(E(32, 52, 22, 7), E(32, 52, 16, 3.5)),
    J(E(32, 7, 16, 4.5), E(32, 7, 11, 2)),
]
ICONS["speed"] = [
    P((26, 10), (50, 32), (26, 54), (18, 54), (40, 32), (18, 10)),
    P((44, 10), (62, 32), (44, 54), (37, 54), (55, 32), (37, 10)),
    R(2, 18, 16, 5, 2.5), R(0, 29.5, 20, 5, 2.5), R(2, 41, 16, 5, 2.5),
]
ICONS["hourglass"] = [
    R(12, 4, 40, 7, 2),
    R(12, 53, 40, 7, 2),
    J(P((16, 11), (48, 11), (48, 16), (36, 32), (48, 48), (48, 53), (16, 53), (16, 48), (28, 32), (16, 16)),
      P((22, 16), (42, 16), (32, 29)), P((32, 37), (43, 49), (21, 49))),
    P((25, 18), (39, 18), (32, 27)),
    P((32, 41), (40, 49), (24, 49)),
]

# Abilities: one picture per idea, named after what it shows so any power can use it. 4px margin, parts >= 4 thick.

ICONS["web"] = [
    hex_ring(32, 25, 9, 4), hex_ring(32, 25, 18, 4),
    *[line(32, 25, *_pt(32, 25, 21, -90 + 60 * i), 4) for i in range(6)],
    R(30, 44, 4, 10), C(32, 55, 5),
]
_SOLE = (35, 27, 11, 16)
_SLASH = (8, 8, 56, 56)
_CUT = chord_in_ellipse(*_SOLE, *_SLASH, inset=1.5)
ICONS["footstep_mute"] = [
    J(E(*_SOLE), line(*_CUT[0], *_CUT[1], 11)),
    E(24, 51, 8, 9),
    line(*_SLASH, 5),
]
ICONS["stab"] = [
    C(26, 15, 9),
    J("M6 60 V46 Q6 30 22 28 H30 Q46 30 46 46 V60 Z", line(42, 30, 32, 44, 5)),
    line(58, 8, 47, 21, 8),
    line(40, 18, 51, 29, 5),
]
ICONS["pin"] = [
    J("M32 60 C26 50 12 38 12 25 A20 20 0 0 1 52 25 C52 38 38 50 32 60 Z", C(32, 25, 8)),
]
ICONS["swap"] = [
    R(6, 17, 36, 8, 2), P((40, 8), (58, 21), (40, 34)),
    R(22, 39, 36, 8, 2), P((24, 30), (6, 43), (24, 56)),
]
ICONS["crosshair_warp"] = [
    J(C(28, 36, 17), C(28, 36, 12)),
    R(26, 13, 4, 10), R(26, 49, 4, 11), R(4, 34, 11, 4), R(41, 34, 8, 4),
    C(28, 36, 3.5),
    line(58, 6, 45, 19, 5),
    P((38, 26), (49.5, 23.5), (40.5, 14.5)),
]
ICONS["turtle_shell"] = [
    C(32, 10, 6),
    C(13, 22, 5.5), C(51, 22, 5.5), C(13, 48, 5.5), C(51, 48, 5.5),
    P((29, 52), (35, 52), (32, 60)),
    J(E(32, 35, 22, 19),
      J(*[P(*[_pt(32, 35, 9.5 + d, -90 + 60 * i) for i in range(6)]) for d in (0,)]),
      *[line(*_pt(32, 35, 11, -90 + 60 * i), *_pt(32, 35, 17, -90 + 60 * i), 3) for i in range(6)]),
]
ICONS["muscle"] = [
    J("M4 60 V40 C6 20 26 16 31 30 Q33 27 35 25 L33 14 Q32 5 41 5 H50 Q57 5 57 12 V20 Q57 25 52 26 "
      "L55 44 Q57 60 40 60 Z",
      R(40, 11, 12, 3, 1.5), "M12 42 Q20 32 29 38 Q22 44 12 42 Z"),
]
ICONS["heal_up"] = [
    cross(24, 38, 18, 6.5),
    R(47, 22, 7, 30, 2),
    P((40, 24), (50.5, 8), (61, 24)),
]
ICONS["drumstick"] = [
    (E(26, 26, 19, 15), rot(-45, 26, 26)),
    line(36, 36, 48, 48, 7),
    C(48, 55, 5), C(55, 48, 5),
]
ICONS["fangs"] = [
    "M6 12 Q32 30 58 12 L58 21 Q32 40 6 21 Z",
    P((14, 21.5), (25, 27.5), (19.5, 46)),
    P((39, 27.5), (50, 21.5), (44.5, 46)),
    "M44.5 47 C48 52 50 55 50 57 A5.5 5.5 0 0 1 39 57 C39 55 41 52 44.5 47 Z",
]
ICONS["double_axe"] = [
    R(29, 4, 6, 56, 3),
    "M29 14 Q18 6 7 10 Q3 24 7 38 Q18 42 29 34 Z",
    "M35 14 Q46 6 57 10 Q61 24 57 38 Q46 42 35 34 Z",
]
ICONS["bullet_line"] = [
    R(4, 29.5, 22, 5, 2.5),
    R(28, 21, 6, 22, 1.5),
    "M36 21 H46 Q58 21 60 32 Q58 43 46 43 H36 Z",
    R(4, 22, 4, 20, 2),
]
ICONS["magazine_infinite"] = [
    R(24, 4, 12, 6, 3),
    J(P((18, 11), (40, 11), (45, 34), (23, 34)), R(25, 18, 12, 3, 1.5), R(26.5, 25, 12, 3, 1.5)),
    J(C(24, 48, 10), C(23, 48, 4)),
    J(C(40, 48, 10), C(41, 48, 4)),
    P((28, 44), (36, 52), (36, 44), (28, 52)),
]
ICONS["cat_eye"] = [
    J("M10 32 Q32 8 54 32 Q32 56 10 32 Z", C(32, 32, 13)),
    J(C(32, 32, 10), E(32, 32, 3, 9)),
    R(30, 4, 4, 8, 2), R(30, 52, 4, 8, 2), R(4, 30, 8, 4, 2), R(52, 30, 8, 4, 2),
]
ICONS["gun_drop"] = [
    R(4, 6, 16, 15, 5), R(16, 6, 18, 5, 2.5), R(16, 12, 20, 5, 2.5), R(8, 17, 6, 11, 3),
    *icon_at("pistol", 0.62, 14, 16, 28),
    R(46, 6, 4, 9, 2), R(54, 10, 4, 9, 2),
]
ICONS["grenade_arc"] = [
    (R(4, 44, 30, 12, 3), rot(-25, 19, 50)),
    C(30, 31, 3), C(36, 23, 3), C(43, 17, 3),
    *icon_at("grenade", 0.42, 18, -16),
]
ICONS["grenade_cluster"] = [
    *icon_at("grenade", 0.48, 0, 2),
    *[C(*_pt(32, 34, 24, -90 + 60 * i), 4.5) for i in range(6)],
]
ICONS["grenade_cycle"] = [
    *arrow_arc(32, 32, 23, 28, -40, 250),
    *icon_at("grenade", 0.3, 0, -10),
    *icon_at("grenade", 0.3, -10, 7),
    *icon_at("grenade", 0.3, 10, 7),
]
ICONS["toxic_cloud"] = [
    J("M12 53 A11 11 0 0 1 10 31 A16 16 0 0 1 40 18 A13 13 0 0 1 55 35 A9 9 0 0 1 52 53 Z",
      band(32, 39, 4.5, 12, -120, -60), band(32, 39, 4.5, 12, 0, 60), band(32, 39, 4.5, 12, 120, 180),
      C(32, 39, 2.5)),
]
ICONS["x_ray"] = [
    C(32, 13, 8),
    "M16 31 Q16 23 26 22 H38 Q48 23 48 31 Z",
    J(R(4, 34, 56, 26, 2), R(6, 45.5, 52, 3), R(20, 36, 3, 9.5), R(41, 36, 3, 9.5),
      R(11, 48.5, 3, 9.5), R(30.5, 48.5, 3, 9.5), R(50, 48.5, 3, 9.5)),
]
ICONS["radar"] = [
    J(C(32, 32, 28), C(32, 32, 23)),
    J(C(32, 32, 14), C(32, 32, 10.5)),
    band(32, 32, 3, 21, -80, -20),
    C(32, 32, 3.5),
    C(20, 43, 4), C(44, 44, 3),
]
_EAGLE = [(32, 7), (28, 11), (28, 20), (24, 24), (4, 12), (8, 22), (5, 24), (12, 30), (9, 32), (18, 36), (15, 38),
          (26, 40), (26, 48), (21, 58), (32, 54)]
ICONS["eagle"] = [
    J(P(*_EAGLE, *[(64 - x, y) for x, y in reversed(_EAGLE[1:-1])]), C(32, 13, 1.8)),
    P((30, 16), (34, 16), (32, 21)),
]
ICONS["grenade_camera"] = [
    *icon_at("decoy", 0.55, -12, -10),
    R(36, 30, 10, 6, 2),
    J(R(26, 34, 34, 24, 4), C(43, 46, 7.5), C(43, 46, 4)),
]
ICONS["rotate_360"] = [
    C(32, 23, 6.5),
    "M21 46 Q21 33 32 33 Q43 33 43 46 Z",
    *arrow_arc(32, 34, 22, 27, -30, 255),
]

# Drawn a little past the 4px margin: brought back in about the centre.
for _name, _k in {"stab": 0.96, "heal_up": 0.96, "fangs": 0.91, "gun_drop": 0.83, "grenade_arc": 0.97,
                  "grenade_cluster": 0.91, "grenade_cycle": 0.92, "toxic_cloud": 0.87, "rotate_360": 0.96}.items():
    ICONS[_name] = (ICONS[_name], scale(_k))


# Output -----------------------------------------------------------------------------------------------------------------

GROUPS = {
    "Medical": ["medkit", "bandage", "syringe", "pills", "adrenaline", "painkillers", "splint", "defibrillator",
                "energy_drink"],
    "Weapons": ["pistol", "revolver", "smg", "rifle", "assault_rifle", "shotgun", "sniper", "lmg", "rocket_launcher",
                "flamethrower", "taser", "crossbow", "bow", "arrow", "knife", "machete", "axe", "bat"],
    "Ammo": ["ammo", "ammo_pistol", "ammo_rifle", "ammo_shotgun", "ammo_sniper", "magazine", "arrows_quiver"],
    "Throwables": ["grenade", "smoke", "flashbang", "molotov", "decoy", "c4", "mine", "claymore"],
    "Gear": ["armor", "helmet", "vest", "backpack", "gas_mask", "night_vision", "binoculars", "scope", "radio",
             "compass", "map", "gps", "parachute", "rope", "toolbox", "wrench", "lockpick", "key", "keycard",
             "battery", "flashlight_on", "flashlight_off", "lantern", "flare", "campfire"],
    "Survival": ["food", "water", "canned_food", "meat", "apple", "coffee", "tent", "fuel", "matches"],
    "Misc": ["coin", "cash", "gem", "trophy", "crate", "skull", "eye", "shield", "lightning", "heart"],
    "Powers": ["fist", "rewind", "ghost", "teleport", "speed", "hourglass"],
    "Abilities": ["web", "footstep_mute", "stab", "pin", "swap", "crosshair_warp", "turtle_shell", "muscle", "heal_up",
                  "drumstick", "fangs", "double_axe", "bullet_line", "magazine_infinite", "cat_eye", "gun_drop",
                  "grenade_arc", "grenade_cluster", "grenade_cycle", "toxic_cloud", "x_ray", "radar", "eagle",
                  "grenade_camera", "rotate_360"],
}
ORDER = [name for names in GROUPS.values() for name in names]


def paths(icon: object) -> list[str]:
    shapes, outer = icon if isinstance(icon, tuple) else (icon, None)
    out = []
    for shape in shapes:
        d, m = shape if isinstance(shape, tuple) else (shape, None)
        if m is not None:
            d = bake(d, m)
        if outer is not None:
            d = bake(d, outer)
        elif m is None:
            d = bake(d, move(0, 0))
        out.append(d)
    return out


def svg(icon: object) -> str:
    body = "".join(f'\t<path fill="#ffffff" fill-rule="evenodd" d="{d}" />\n' for d in paths(icon))
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">\n{body}</svg>\n'


def css_block(selector: str = ".inv-icon.item-") -> str:
    out = [BEGIN, "/* Written by tools/inventory_icons.py. Do not edit. */", ""]
    for name in ORDER:
        out += [
            f"{selector}{name} {{",
            f'    background-image: url( "s2r://panorama/images/custom_game/uikit/items/{name}.vsvg" );',
            "}",
            "",
        ]
    out[-1] = END
    return "\n".join(out)


def main() -> None:
    assert sorted(ORDER) == sorted(ICONS), set(ORDER) ^ set(ICONS)
    assert len(ORDER) == len(set(ORDER))
    ITEMS.mkdir(parents=True, exist_ok=True)
    for name in ORDER:
        (ITEMS / f"{name}.svg").write_text(svg(ICONS[name]), encoding="utf-8")
    css = CSS.read_text(encoding="utf-8")
    start, end = css.index(BEGIN), css.index(END) + len(END)
    CSS.write_text(css[:start] + css_block() + css[end:], encoding="utf-8")
    ICON_CSS.write_text(ICON_SHEET + css_block(".uikit-icon.icon-") + "\n", encoding="utf-8")
    print(f"wrote {len(ORDER)} icons to {ITEMS.relative_to(ROOT)}, the ITEMS block of {CSS.relative_to(ROOT)} "
          f"and {ICON_CSS.relative_to(ROOT)}")


ICON_SHEET = """/*
    uikit_icons - the item pictures (tools/inventory_icons.py) as icon-<name> on a .uikit-icon panel. Shared by
    the hint, status, loadout and randomizer: include it after the component's own sheet. Same names as
    InventoryItems. The panel's own sheet sets its size (keep it square: the picture fills it, 100% 100%; "contains"
    is refused by the game) and wash-color; this one only picks the picture.
    Written by tools/inventory_icons.py. Do not edit.
*/

.uikit-icon {
    background-size: 100% 100%;
    background-repeat: no-repeat;
    background-position: 50% 50%;
}

"""


if __name__ == "__main__":
    main()
