"""
Writes the inventory item icons and the ITEMS block of uikit_inventory.css.

    python tools/inventory_icons.py

Each icon is a list of shapes in a 64x64 box. A shape is one <path> (a subpath inside another cuts a hole), optionally
with a transform, which is baked into the coordinates so the SVG holds nothing but white paths. The stylesheet tints
them with wash-color. Edit the shapes here, never the .svg files or the ITEMS block by hand.

Style: the game's own equipment icons. A solid silhouette of the real object, seen from the side, that reads at 32px
(about 4-6 units for a thin part). Detail comes from the outline and from a gap between two parts (2.5-3 units), not
from a picture punched out of a block: a hole is kept for what is a hole on the object (a trigger guard, a key ring, a
handle, an eye socket). No strokes, no text.

What is written is the plainest SVG there is, for Panorama's rasteriser: absolute M, L, C and Z only (arcs and
quadratics are converted), no fill-rule (a hole is a subpath wound the other way, which fills the same under nonzero
and evenodd), no transform, no style.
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


def S(*pts: tuple, r: float = 1.5) -> str:
    """Polygon with rounded corners: (x, y) uses r, (x, y, r) its own radius. What most silhouettes are made of."""
    out = []
    for i, p in enumerate(pts):
        x, y = p[0], p[1]
        rr = p[2] if len(p) > 2 else r
        (px, py), (nx, ny) = pts[i - 1][:2], pts[(i + 1) % len(pts)][:2]
        ax, ay, bx, by = px - x, py - y, nx - x, ny - y
        la, lb = math.hypot(ax, ay), math.hypot(bx, by)
        angle = math.acos(max(-1.0, min(1.0, (ax * bx + ay * by) / (la * lb))))
        t = min(rr / math.tan(angle / 2), la / 2, lb / 2) if rr > 0 and angle < math.pi - 1e-3 else 0
        if t <= 0:
            out.append(f"L{n(x)} {n(y)}")
            continue
        out.append(f"L{n(x + ax / la * t)} {n(y + ay / la * t)} Q{n(x)} {n(y)} {n(x + bx / lb * t)} {n(y + by / lb * t)}")
    return "M" + out[0][1:] + " " + " ".join(out[1:]) + " Z"


def cap(x1: float, y1: float, x2: float, y2: float, w: float) -> str:
    """A bar of width w with round ends, from one point to another."""
    length = math.hypot(x2 - x1, y2 - y1)
    a = math.degrees(math.atan2(y2 - y1, x2 - x1))
    return bake(R(-w / 2, -w / 2, length + w, w, w / 2), then(rot(a, 0, 0), move(x1, y1)))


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
    """One path of several subpaths: one inside another cuts a hole."""
    return " ".join(parts)


# Plain path data (what is written) --------------------------------------------------------------------------------------


def _arc(p0: tuple, rx: float, ry: float, phi: float, large: int, sweep: int, p1: tuple) -> list[tuple]:
    """An SVG arc as cubic segments: [(c1, c2, end), ...]."""
    if p0 == p1:
        return []
    if rx == 0 or ry == 0:
        return [(p0, p1, p1)]
    rx, ry, phi = abs(rx), abs(ry), math.radians(phi)
    cp, sp = math.cos(phi), math.sin(phi)
    dx, dy = (p0[0] - p1[0]) / 2, (p0[1] - p1[1]) / 2
    x1, y1 = cp * dx + sp * dy, -sp * dx + cp * dy
    lam = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry)
    if lam > 1:
        rx, ry = rx * math.sqrt(lam), ry * math.sqrt(lam)
    num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1
    k = math.sqrt(max(0.0, num / (rx * rx * y1 * y1 + ry * ry * x1 * x1))) * (-1 if large == sweep else 1)
    cxp, cyp = k * rx * y1 / ry, -k * ry * x1 / rx
    cx, cy = cp * cxp - sp * cyp + (p0[0] + p1[0]) / 2, sp * cxp + cp * cyp + (p0[1] + p1[1]) / 2
    a0 = math.atan2((y1 - cyp) / ry, (x1 - cxp) / rx)
    da = math.atan2((-y1 - cyp) / ry, (-x1 - cxp) / rx) - a0
    if sweep and da < 0:
        da += 2 * math.pi
    elif not sweep and da > 0:
        da -= 2 * math.pi
    steps = max(1, math.ceil(abs(da) / (math.pi / 2) - 1e-9))
    step = da / steps
    t = 4 / 3 * math.tan(step / 4)

    def at(a: float, ox: float = 0, oy: float = 0) -> tuple:
        x, y = rx * (math.cos(a) + ox), ry * (math.sin(a) + oy)
        return cx + cp * x - sp * y, cy + sp * x + cp * y

    out = []
    for i in range(steps):
        a, b = a0 + i * step, a0 + (i + 1) * step
        out.append((at(a, -t * math.sin(a), t * math.cos(a)), at(b, t * math.sin(b), -t * math.cos(b)), at(b)))
    out[-1] = (out[-1][0], out[-1][1], p1)
    return out


def subpaths(d: str) -> list[list]:
    """Path data as subpaths: [start, seg, ...], a seg being (end,) for a line or (c1, c2, end) for a cubic."""
    tokens = _TOKEN.findall(d)
    out, i, cmd, cur = [], 0, "", (0.0, 0.0)
    while i < len(tokens):
        if tokens[i].isalpha():
            cmd = tokens[i]
            i += 1
            if cmd == "Z":
                continue
        v = [float(t) for t in tokens[i:i + _ARGS[cmd]]]
        i += _ARGS[cmd]
        if cmd == "M":
            cur = (v[0], v[1])
            out.append([cur])
            cmd = "L"
            continue
        if cmd == "H":
            segs = [((v[0], cur[1]),)]
        elif cmd == "V":
            segs = [((cur[0], v[0]),)]
        elif cmd == "L":
            segs = [((v[0], v[1]),)]
        elif cmd == "Q":
            q, e = (v[0], v[1]), (v[2], v[3])
            segs = [((cur[0] + 2 / 3 * (q[0] - cur[0]), cur[1] + 2 / 3 * (q[1] - cur[1])),
                     (e[0] + 2 / 3 * (q[0] - e[0]), e[1] + 2 / 3 * (q[1] - e[1])), e)]
        elif cmd == "C":
            segs = [((v[0], v[1]), (v[2], v[3]), (v[4], v[5]))]
        else:
            segs = _arc(cur, v[0], v[1], v[2], int(v[3]), int(v[4]), (v[5], v[6]))
        for seg in segs:
            if seg[-1] != cur or len(seg) == 3:
                out[-1].append(seg)
            cur = seg[-1]
    return [sub for sub in out if len(sub) > 2]


def outline(sub: list, steps: int = 10) -> list[tuple]:
    """A subpath as a polygon, curves sampled."""
    pts, cur = [sub[0]], sub[0]
    for seg in sub[1:]:
        if len(seg) == 3:
            (ax, ay), (bx, by), (ex, ey) = seg
            for j in range(1, steps + 1):
                t = j / steps
                u = 1 - t
                pts.append((u ** 3 * cur[0] + 3 * u * u * t * ax + 3 * u * t * t * bx + t ** 3 * ex,
                            u ** 3 * cur[1] + 3 * u * u * t * ay + 3 * u * t * t * by + t ** 3 * ey))
        else:
            pts.append(seg[0])
        cur = seg[-1]
    return pts


def _area(poly: list[tuple]) -> float:
    return sum(x0 * y1 - x1 * y0 for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1])) / 2


def _crossings(poly: list[tuple], y: float) -> list[float]:
    return sorted(x0 + (y - y0) * (x1 - x0) / (y1 - y0)
                  for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]) if (y0 > y) != (y1 > y))


def _inside(poly: list[tuple]) -> tuple:
    """A point strictly inside the polygon (not a vertex: a hole may share an edge with what it cuts)."""
    ys = [y for _, y in poly]
    y = (min(ys) + max(ys)) / 2 + 0.0137
    xs = _crossings(poly, y)
    return (xs[0] + xs[1]) / 2, y


def _reverse(sub: list) -> list:
    pts = [sub[0]] + [seg[-1] for seg in sub[1:]]
    out = [pts[-1]]
    for k in range(len(sub) - 1, 0, -1):
        seg = sub[k]
        out.append((seg[1], seg[0], pts[k - 1]) if len(seg) == 3 else (pts[k - 1],))
    return out


def plain(d: str) -> str:
    """Path data as absolute M, L, C, Z, each subpath wound for its depth: a solid one way, a hole the other."""
    subs = subpaths(d)
    polys = [outline(sub) for sub in subs]
    out = []
    for k, sub in enumerate(subs):
        if abs(_area(polys[k])) < 0.01:
            continue
        x, y = _inside(polys[k])
        # Only a larger subpath can hold this one: the point may well sit in one of its own holes.
        depth = sum(1 for j, other in enumerate(polys)
                    if j != k and abs(_area(other)) > abs(_area(polys[k]))
                    and sum(1 for cx in _crossings(other, y) if cx < x) % 2 == 1)
        if (_area(polys[k]) > 0) != (depth % 2 == 0):
            sub = _reverse(sub)
        parts = [f"M{n(sub[0][0])} {n(sub[0][1])}"]
        for seg in sub[1:]:
            parts.append(("C" if len(seg) == 3 else "L") + " ".join(f"{n(px)} {n(py)}" for px, py in seg))
        out.append(" ".join(parts) + " Z")
    return " ".join(out)


# Icons ----------------------------------------------------------------------------------------------------------------
# name: list of shapes; a shape is path data, or (path data, transform). An icon can also be (shapes, transform).

FLASHLIGHT = [
    R(8, 27, 26, 10, 3), R(15, 23, 8, 5, 1.5), S((35.5, 27), (44, 21), (44, 43), (35.5, 37), r=1), R(45.5, 18, 5.5, 28, 2),
]


def trigger_guard(x: float, y: float, w: float = 12, h: float = 9.5) -> str:
    """A trigger guard hanging under a receiver at (x, y): the one closed hole a gun really has."""
    return J(S((x, y), (x + w, y), (x + w, y + h - 3), (x + w - 2.5, y + h), (x + 1, y + h), r=2),
             S((x + 3, y + 2.5), (x + w - 2.5, y + 2.5), (x + w - 2.5, y + h - 4), (x + w - 3.5, y + h - 2.5),
               (x + 3.5, y + h - 2.5), r=1))


def pin_ring(cx: float, cy: float, r: float = 5.8) -> list[str]:
    """A grenade's pull ring and its link, to the right of it."""
    return [J(C(cx, cy, r), C(cx, cy, r - 2.7)), R(cx + r - 1, cy - 1.25, 5.5, 2.5)]


ICONS: dict[str, object] = {}

# Medical ----------------------------------------------------------------------------------------------------------------

ICONS["medkit"] = [
    J(R(21, 7, 22, 15, 4.5), R(25.5, 11.5, 13, 10.5, 1.5)),
    J(R(5, 19, 54, 38, 5), cross(32, 38, 11.5, 4.5)),
]
ICONS["bandage"] = ([
    S((3, 22, 10), (20, 22, 0), (20, 42, 0), (3, 42, 10)),
    R(22.5, 22, 19, 20),
    S((44, 22, 0), (61, 22, 10), (61, 42, 10), (44, 42, 0)),
], rot(-45))
ICONS["syringe"] = ([
    R(17, 25, 28, 14, 2),
    R(12.5, 20, 3.5, 24, 1.5),
    R(4, 30, 9, 4),
    R(1, 23, 3.5, 18, 1.5),
    S((45, 27.5), (50, 30), (50, 34), (45, 36.5), r=0.6),
    P((50, 30.6), (63, 32), (50, 33.4)),
], rot(-45))
ICONS["pills"] = [
    (S((3, 23, 9), (22.5, 23, 0), (22.5, 41, 0), (3, 41, 9)), rot(-45, 24, 32)),
    (S((25.5, 23, 0), (45, 23, 9), (45, 41, 9), (25.5, 41, 0)), rot(-45, 24, 32)),
    ("M34 45 A12 12 0 0 1 58 45 Z", rot(-45, 46, 46)),
    ("M34 48 H58 A12 12 0 0 1 34 48 Z", rot(-45, 46, 46)),
]
ICONS["adrenaline"] = ([
    R(10, 24, 35, 16, 4),
    R(47, 24, 11, 16, 3.5),
    R(3, 28.5, 6, 7, 1.5),
], rot(-45))
ICONS["splint"] = ([
    R(3, 21, 58, 8, 2), R(3, 35, 58, 8, 2),
    R(14, 17, 8, 30, 2.5), R(42, 17, 8, 30, 2.5),
], rot(-35))
ICONS["defibrillator"] = [J(heart(32, 34, 31), bolt(32, 31, 30))]
ICONS["energy_drink"] = [
    R(20, 4, 24, 4.5, 1.5),
    J("M20 10.5 H44 Q48 12.5 48 17 V54 Q48 57.5 44 59.5 H20 Q16 57.5 16 54 V17 Q16 12.5 20 10.5 Z", bolt(32, 35, 32)),
]
ICONS["painkillers"] = [
    R(16, 4, 32, 12, 2.5),
    S((14, 18.5, 5), (50, 18.5, 5), (50, 26, 0), (14, 26, 0)),
    R(14, 28.5, 36, 19),
    S((14, 50, 0), (50, 50, 0), (50, 60, 5), (14, 60, 5)),
]

# Weapons: side view, muzzle to the right ------------------------------------------------------------------------------

ICONS["pistol"] = [
    J(S((4, 15), (58, 15), (58, 24.5), (49, 24.5), (48, 28), (42, 29), (41, 36.5), (38, 39.5), (28.5, 39.5),
        (25.5, 57), (11.5, 57), (14, 34), (7.5, 29), (4, 25), r=1.5),
      S((30.5, 29), (38.5, 29), (38, 35), (36.5, 36.5), (30, 36.5), r=1.2)),
    R(6, 13.2, 4, 3.5, 0.8), R(53, 13.2, 2.5, 3.5, 0.8),
]
ICONS["revolver"] = [
    S((36, 15.5), (62, 15.5), (62, 23), (36, 23), r=1),
    S((56.5, 12.5), (59.5, 12.5), (60, 16.5), (55.5, 16.5), r=0.6),
    R(39, 22, 15, 4.5, 1.5),
    S((19, 14.5), (38, 14.5), (38, 32), (19, 32), r=2.5),
    S((13.5, 11.5), (19.5, 10), (21.5, 16), (16, 18), r=1),
    "M12 19 L21 17 L24 31 Q19.5 37 21 46 L22.5 55 Q23 58 20 58.5 L9.5 60 Q6 60 6.5 56.5 Q9.5 44 9.5 36 Q9.5 27 12 19 Z",
    trigger_guard(23, 30.5, 15, 11),
]
ICONS["smg"] = [
    S((2, 18), (15, 18), (15, 27), (9, 28), (5.5, 35), (2, 35), r=1.4),
    S((14, 17), (46, 17), (46, 28), (14, 28), r=1.5),
    S((44.5, 18.5), (55, 18.5), (55, 27), (44.5, 27), r=2),
    R(54.5, 21, 8, 3.6, 0.8),
    S((51, 13), (54, 13), (54.5, 19), (50, 19), r=0.6),
    R(18, 14, 6, 4, 1),
    "M35.5 27 H44 Q45 38 49.5 47 L42.5 50.5 Q37 40 35.5 27 Z",
    S((21, 27), (29.5, 27), (27.5, 45.5), (18, 45.5), r=1.6),
    R(27.5, 32.5, 10, 2, 1),
]
ICONS["rifle"] = [
    S((1, 27), (12, 23), (22, 21), (50, 21), (50, 26), (47, 29), (32, 29.5), (27, 31), (21, 36.5), (13, 35.5),
      (4, 43), (1, 43), r=1.5),
    R(48, 21, 15, 3.6, 1),
    R(60, 18.3, 2.2, 3.5, 0.5),
    trigger_guard(23.5, 28.5),
    cap(30, 21.5, 35, 17.5, 2.6), C(35.6, 17, 2.4),
]
ICONS["assault_rifle"] = [
    S((1, 21.5), (16.5, 22), (16.5, 28.5), (5, 34.5), (1, 34.5), r=1.2),
    S((15, 20), (41, 20), (41, 29), (15, 29), r=1.2),
    R(32.5, 17.2, 5.5, 4, 0.8),
    S((42.5, 21), (53.5, 21), (53.5, 28), (42.5, 28), r=1.5),
    R(40, 18, 15.5, 3.6, 1.2),
    R(53, 22.8, 10, 3.2, 0.6),
    S((57, 17), (59.6, 17), (60.2, 23.5), (56, 23.5), r=0.5),
    S((18, 28), (25.5, 28), (23, 43.5), (15.5, 42.5), r=1.5),
    "M29.5 28 H38.5 Q40.5 39 47.5 48 L40.5 52.5 Q32.5 42 29.5 28 Z",
    R(23.5, 32.3, 9, 2, 1),
]
ICONS["shotgun"] = [
    S((1, 23), (18, 19), (18, 30), (13, 31), (6, 39.5), (1, 39.5), r=1.5),
    S((17, 18), (32, 18), (32, 30), (17, 30), r=1.5),
    R(26, 19, 37, 4.2, 1),
    R(30, 24.6, 29, 3.6, 1),
    S((39, 23), (55, 23), (55, 31.5), (39, 31.5), r=2.6),
    trigger_guard(19, 28.5, 12.5, 9),
]
ICONS["sniper"] = [
    S((1, 23), (14.5, 22.5), (14.5, 31), (11.5, 32.5), (9.5, 42), (1, 42), r=1.5),
    S((13, 22.5), (40, 22.5), (40, 28), (36, 31), (13, 31), r=1.5),
    R(38, 24.4, 21, 3.4, 0.6),
    R(57.5, 22.8, 5.5, 6.6, 1.3),
    R(25, 30, 7.5, 7, 1.2),
    R(10.5, 34, 16, 2, 1),
    R(18, 14, 23, 4.8, 2), R(14.5, 12.4, 6.5, 8, 2), R(38, 11.4, 8.5, 10, 2.6),
    R(23.5, 17.5, 3.2, 6), R(32, 17.5, 3.2, 6),
]
ICONS["lmg"] = [
    S((1, 20.5), (14.5, 21), (14.5, 30), (1, 34), r=1.2),
    S((13, 19), (43, 19), (43, 30), (13, 30), r=1.5),
    R(25, 15.3, 11, 5, 1.3),
    S((44.5, 21), (54.5, 21), (54.5, 28), (44.5, 28), r=1.5),
    R(54, 22.8, 9, 3.2, 0.6),
    S((23.5, 31.5), (39, 31.5), (39, 45.5), (23.5, 45.5), r=2),
    S((14.5, 29), (21.5, 29), (19.5, 42.5), (12.5, 42.5), r=1.5),
    cap(50.5, 26, 46, 45, 2.8), cap(50.5, 26, 56.5, 45, 2.8),
]
ICONS["rocket_launcher"] = [
    R(9, 25.5, 38, 5.6, 1),
    S((1, 21), (10.5, 25.5), (10.5, 31.1), (1, 35.6), r=1),
    R(15, 24, 13, 8.6, 2),
    "M44.5 28.3 L50 21 Q58 21.8 63 28.3 Q58 34.8 50 35.6 Z",
    S((30, 30.5), (35.2, 30.5), (34.2, 42.5), (29, 42.5), r=1.2),
    S((19.5, 31.5), (24.3, 31.5), (23.3, 40), (18.5, 40), r=1.2),
    R(31, 18.5, 3.2, 8, 1),
]
ICONS["flamethrower"] = [
    R(3, 24.5, 28, 9, 2.5),
    R(30, 27, 10, 4),
    R(39, 25, 4.5, 8, 1.2),
    (flame(45, 29, 22, 18.5), rot(90, 45, 29)),
    S((7, 32.5), (14.5, 32.5), (13, 45.5), (5, 45.5), r=1.4),
    R(24, 32.5, 5, 6),
    R(17.5, 37.5, 26, 13, 6.5),
]
ICONS["taser"] = [
    S((7, 18), (43.5, 18), (46, 21), (46, 28.5), (43.5, 31), (7, 31), r=2),
    R(45, 19.6, 6, 3, 0.8), R(45, 26.4, 6, 3, 0.8),
    S((10, 30), (23.5, 30), (20.5, 54), (6.5, 54), r=2),
    R(21, 37.5, 14, 2.2, 1.1), R(32.8, 30, 2.2, 9.7, 1.1),
    P((57, 9), (62.5, 9), (58.8, 19.5), (63, 19.5), (53, 37), (55.6, 24.2), (52, 24.2)),
]
ICONS["crossbow"] = [
    "M3 27 Q32 7 61 27 L61 33 Q32 14 3 33 Z",
    line(4.5, 31, 32, 44, 2), line(59.5, 31, 32, 44, 2),
    R(28.8, 10, 6.4, 46, 2),
    S((32, 1), (37.5, 10.5), (26.5, 10.5), r=0.6),
    S((27, 44), (37, 44), (39.5, 62), (24.5, 62), r=1.5),
]
ICONS["bow"] = [
    band(18, 32, 27, 31, -62, 62),
    R(30.8, 6.6, 1.6, 50.8),
    R(44.5, 26.5, 6, 11, 2.5),
    R(18, 30.8, 37, 2.4),
    S((53.5, 26), (63, 32), (53.5, 38), r=0.6),
    P((11, 25.5), (18, 25.5), (23, 30.8), (16, 30.8)), P((11, 38.5), (18, 38.5), (23, 33.2), (16, 33.2)),
]
ICONS["arrow"] = ([
    R(10, 30, 42, 4),
    S((48, 23), (63, 32), (48, 41), r=0.8),
    P((1, 21.5), (10, 21.5), (19, 30), (10, 30)),
    P((1, 42.5), (10, 42.5), (19, 34), (10, 34)),
], rot(-45))
ICONS["knife"] = ([
    "M29 25.5 H50 L62 29 Q56 38.5 45 38.5 H29 Z",
    R(23.5, 21, 4, 22, 1.5),
    S((7, 26.5), (22, 26.5), (22, 37.5), (7, 37.5), r=2.5),
    R(2, 25, 3.5, 14, 1.5),
], rot(-45))
ICONS["machete"] = ([
    "M23.5 28 L59 24.5 Q63.5 30 58.5 37.5 Q54.5 41.5 48 40.5 L23.5 36.5 Z",
    "M5 27 Q2 27 2 30 V40 Q2 42 4 42 H7 Q9 42 9 40 V37.5 H21.5 V27 Z",
], rot(-45))
ICONS["axe"] = ([
    R(29, 8, 6, 54, 3),
    "M36.5 9 V25.5 H28 L14 33.5 Q6.5 19.5 14 5 L28 12 V9 Z",
], rot(30))
ICONS["bat"] = ([
    R(2, 27.5, 4.5, 9, 2),
    "M5 30 L38 27.5 Q48 26 55.5 26 Q62 26 62 32 Q62 38 55.5 38 Q48 38 38 36.5 L5 34 Z",
], rot(-45))

# Ammo -------------------------------------------------------------------------------------------------------------------

ICONS["ammo"] = [
    s for x in (10, 27, 44)
    for s in (f"M{x} 27 V22 Q{x} 12 {x + 5} 7 Q{x + 10} 12 {x + 10} 22 V27 Z", R(x, 29.5, 10, 22), R(x - 1, 53.5, 12, 4.5, 1))
]
ICONS["ammo_pistol"] = [
    s for x in (6, 25, 44)
    for s in (f"M{x} 27 Q{x} 14 {x + 7} 14 Q{x + 14} 14 {x + 14} 27 Z", R(x, 29.5, 14, 17), R(x - 1, 48.5, 16, 4.5, 1))
]
ICONS["ammo_rifle"] = [
    s for x in (11, 37)
    for s in (f"M{x + 3} 21 Q{x + 3} 10 {x + 8} 2 Q{x + 13} 10 {x + 13} 21 Z",
              S((x + 3, 23.5), (x + 13, 23.5), (x + 13, 27), (x + 16, 31), (x + 16, 54.5), (x, 54.5), (x, 31),
                (x + 3, 27), r=0.8),
              R(x - 1, 56.5, 18, 4.5, 1))
]
ICONS["ammo_shotgun"] = [
    s for x in (6, 25, 44)
    for s in (S((x, 8, 2.5), (x + 14, 8, 2.5), (x + 14, 40, 0), (x, 40, 0)), R(x, 42.5, 14, 10), R(x - 1, 54, 16, 4.5, 1))
]
ICONS["ammo_sniper"] = ([
    "M27 19 Q27 8 32 0 Q37 8 37 19 Z",
    S((27, 21.5), (37, 21.5), (37, 25.5), (42, 30.5), (42, 55.5), (22, 55.5), (22, 30.5), (27, 25.5), r=0.8),
    R(21, 57.5, 22, 5, 1),
], rot(45))
ICONS["magazine"] = ([
    "M19 2 H37 Q45 2 49 5.5 Q45 9 37 9 H19 Z",
    R(15, 11, 26, 3.5, 1),
    "M16 16.5 H40 V34 Q40 45.5 45.5 53 L29.5 59 Q22 48 20 36 Z",
    S((28.5, 61.5), (47, 54.8), (49, 59), (30.5, 65.5), r=0.8),
], then(move(4, -1), scale(0.97)))
ICONS["arrows_quiver"] = ([
    S((18, 26, 0), (46, 26, 0), (46, 32, 0), (18, 32, 0)),
    S((18, 34.5, 0), (46, 34.5, 0), (46, 62, 6), (18, 62, 6)),
    R(21.5, 10, 4, 14.5), R(30, 6, 4, 18.5), R(38.5, 10, 4, 14.5),
    P((23.5, 1), (28, 10), (19, 10)), P((32, -2), (36.5, 6), (27.5, 6)), P((40.5, 1), (45, 10), (36, 10)),
], then(rot(20), scale(0.94)))

# Throwables -------------------------------------------------------------------------------------------------------------

ICONS["grenade"] = [
    *pin_ring(14, 14),
    R(24.5, 11.5, 9.5, 7, 1),
    R(23, 17.5, 12, 5.5, 1),
    "M34 11.5 H43 Q50.5 12.5 51.5 21 L53.5 36 L49.5 36.5 L47.5 22.5 Q47 16.5 42.5 16.5 H34 Z",
    C(29, 42, 17.5),
]
ICONS["smoke"] = [
    *pin_ring(8.5, 12, 5.3),
    R(18, 11.5, 9, 7, 1),
    "M27 11.5 H35 Q42 12 42.5 19 V40 H39 V20.5 Q39 16 35 16 H27 Z",
    R(13, 18.5, 20, 5.5, 1.5),
    R(10, 26, 26, 35, 3.5),
    C(53.5, 14, 8.5), C(47.5, 26.5, 6), C(57.5, 27.5, 5.5),
]
ICONS["flashbang"] = [
    *pin_ring(10, 9, 5.3),
    R(20, 8.5, 9, 7, 1),
    "M29 8.5 H37.5 Q44.5 9 45 16 V40 H41.5 V17.5 Q41.5 13 37.5 13 H29 Z",
    S((11, 20), (39, 20), (39, 26), (11, 26), r=2),
    R(15, 27.5, 20, 26),
    S((11, 55), (39, 55), (39, 61), (11, 61), r=2),
    cap(50, 14, 58, 7, 3.4), cap(52, 25, 62, 25, 3.4), cap(50, 36, 58, 43, 3.4),
]
ICONS["molotov"] = [
    flame(31.5, 17, 16, 17),
    "M27 19.5 H37 V28 Q46 30 46 38 V57 Q46 61.5 41.5 61.5 H22.5 Q18 61.5 18 57 V38 Q18 30 27 28 Z",
]
ICONS["decoy"] = [
    *pin_ring(9, 20, 5),
    R(17.5, 17.5, 9, 6.5, 1),
    R(16, 23, 12, 5, 1),
    C(22, 44, 15),
    band(22, 44, 21.5, 26, -42, 42), band(22, 44, 31.5, 36, -42, 42),
]
ICONS["c4"] = [
    cap(39.5, 14, 47, 5, 2.6),
    R(21, 12.5, 22, 11.5, 2),
    R(25.5, 23, 3, 5), R(35.5, 23, 3, 5),
    R(5, 27, 16, 32, 2), R(24, 27, 16, 32, 2), R(43, 27, 16, 32, 2),
    R(3, 38, 58, 9, 1.5),
]
ICONS["mine"] = [
    R(25.5, 15, 13, 6, 2),
    "M9 34 Q9 23 32 23 Q55 23 55 34 Z",
    S((3, 37), (61, 37), (61, 45), (54, 51), (10, 51), (3, 45), r=2),
]
ICONS["claymore"] = [
    R(19.5, 8, 5.5, 14, 1.2), R(39, 8, 5.5, 14, 1.2),
    "M5 17.5 Q32 26 59 17.5 V42 Q32 50.5 5 42 Z",
    cap(16, 45, 10, 60, 3.6), cap(16, 45, 22, 60, 3.6), cap(48, 45, 42, 60, 3.6), cap(48, 45, 54, 60, 3.6),
]

# Gear -------------------------------------------------------------------------------------------------------------------

ICONS["armor"] = [
    J("M32 4 L56 11 V30 Q56 49 32 60 Q8 49 8 30 V11 Z", "M32 9.5 L51 15 V30 Q51 45 32 54.5 Q13 45 13 30 V15 Z"),
    "M32 15.5 L45.5 19.4 V30 Q45.5 41 32 48 Q18.5 41 18.5 30 V19.4 Z",
]
ICONS["helmet"] = [
    "M6 39.5 Q4.5 12.5 31 12 Q53.5 12 57.5 33 L62 37.5 Q62.5 42 58 42 H9 Q6 42 6 39.5 Z",
    S((11, 44.8), (33, 44.8), (30, 54), (16, 54), r=2.5),
]
ICONS["vest"] = [
    "M17 4 H26 Q27 13.5 32 13.5 Q37 13.5 38 4 H47 V15 Q54.5 17 55.5 25 V34.5 H8.5 V25 Q9.5 17 17 15 Z",
    S((8.5, 37.5, 0), (22.5, 37.5, 0), (22.5, 60, 0), (8.5, 60, 4)),
    R(25.2, 37.5, 13.6, 22.5),
    S((41.5, 37.5, 0), (55.5, 37.5, 0), (55.5, 60, 4), (41.5, 60, 0)),
]
ICONS["backpack"] = [
    J(R(23, 3, 18, 14, 5.5), R(27.2, 7.2, 9.6, 9.8, 2.5)),
    "M22 12 H42 Q51 12 51 21 V34.5 H13 V21 Q13 12 22 12 Z",
    "M13 37.5 H51 V53 Q51 61 43 61 H21 Q13 61 13 53 Z",
    R(5.5, 27, 5, 24, 2.5), R(53.5, 27, 5, 24, 2.5),
]
ICONS["gas_mask"] = [
    J("M32 2 Q53 2 55 21 Q56 32 48 38 H16 Q8 32 9 21 Q11 2 32 2 Z", C(22, 20.5, 7.2), C(42, 20.5, 7.2)),
    J(C(32, 51.5, 11.5), C(32, 51.5, 7)), C(32, 51.5, 3.6),
]
ICONS["night_vision"] = [
    R(25, 4, 14, 9, 2.5),
    S((11, 11.5), (53, 11.5), (53, 31), (11, 31), r=4.5),
    J(C(18.5, 43.5, 14.5), C(18.5, 43.5, 7.5)), J(C(45.5, 43.5, 14.5), C(45.5, 43.5, 7.5)),
]
ICONS["binoculars"] = [
    R(11, 5, 13, 10, 2), R(40, 5, 13, 10, 2),
    S((10, 17.5), (25, 17.5), (28.5, 28), (28.5, 59), (4.5, 59), (4.5, 30), r=3.5),
    S((39, 17.5), (54, 17.5), (59.5, 30), (59.5, 59), (35.5, 59), (35.5, 28), r=3.5),
    R(27, 28, 10, 11),
]
ICONS["scope"] = [
    J(C(32, 32, 28), C(32, 32, 22.5)),
    R(29.8, 2, 4.4, 21), R(29.8, 41, 4.4, 21), R(2, 29.8, 21, 4.4), R(41, 29.8, 21, 4.4),
    C(32, 32, 3.6),
]
ICONS["radio"] = [
    R(21, 1, 5.5, 15, 2.5),
    R(35, 9, 7, 7, 1.5),
    S((17, 15, 4), (47, 15, 4), (47, 35.5, 0), (17, 35.5, 0)),
    S((17, 38.5, 0), (47, 38.5, 0), (47, 61, 4), (17, 61, 4)),
    R(12, 22, 3.5, 11, 1.5),
]
ICONS["compass"] = [
    J(R(26.5, 1, 11, 10, 4), R(30, 4.3, 4, 4.2, 1.5)),
    J(C(32, 36, 26), C(32, 36, 20.5)),
    (P((32, 19.5), (37.8, 36), (32, 52.5), (26.2, 36)), rot(35, 32, 36)),
]
ICONS["map"] = [
    P((3, 14), (20.5, 8.5), (20.5, 50.5), (3, 56)),
    P((23.3, 8.5), (40.7, 14), (40.7, 56), (23.3, 50.5)),
    P((43.5, 14), (61, 8.5), (61, 50.5), (43.5, 56)),
]
ICONS["gps"] = [
    R(37.5, 1, 6.5, 10, 2),
    J(R(15, 8, 34, 54, 6), R(20.5, 13.5, 23, 27, 2), C(25.5, 51, 3.6), C(38.5, 51, 3.6)),
    "M32 37.5 L27.2 28.7 A5.5 5.5 0 1 1 36.8 28.7 Z",
]
ICONS["parachute"] = [
    "M3 28 Q3 4 32 4 Q61 4 61 28 Q54 22 46.5 28 Q39 22 32 28 Q25 22 17.5 28 Q10 22 3 28 Z",
    line(5, 27, 28, 48, 2.2), line(59, 27, 36, 48, 2.2), line(18.5, 27, 30, 48, 2.2), line(45.5, 27, 34, 48, 2.2),
    R(24.5, 47, 15, 14, 2.5),
]
ICONS["rope"] = [
    J(R(16, 3, 32, 58, 16), R(25.5, 12.5, 13, 39, 6.5)),
    R(11, 25, 42, 14, 3.5),
]
ICONS["toolbox"] = [
    J(R(21, 8, 22, 17, 4.5), R(25.5, 12.5, 13, 12.5, 1.5)),
    S((4, 21, 3.5), (60, 21, 3.5), (60, 31, 0), (4, 31, 0)),
    S((4, 34, 0), (60, 34, 0), (60, 58, 3.5), (4, 58, 3.5)),
    R(27.5, 27.5, 9, 11.5, 1.5),
]
ICONS["wrench"] = ([
    "M60.25 28 A11 11 0 1 0 60.25 36 L50 36 V28 Z",
    R(14, 28, 34, 8, 3),
    J(C(11, 32, 9), C(11, 32, 4.5)),
], rot(-45))
ICONS["lockpick"] = ([
    R(2, 15, 24, 11, 4),
    R(25, 18.5, 26, 4),
    P((48, 18.5), (54, 12), (58, 14), (52, 22.5)),
    R(8, 38, 48, 5, 1.5),
    R(51, 38, 5, 13, 1.5),
], rot(-25))
ICONS["key"] = [
    J(C(17, 32, 13.5), C(17, 32, 6)),
    R(29, 29, 32, 6, 1), R(45, 34, 5.5, 9, 1), R(54, 34, 5.5, 12, 1),
]
ICONS["keycard"] = [
    J(R(3, 11, 58, 42, 5.5), R(7.5, 15.5, 49, 33, 2)),
    C(20.5, 27.5, 5.2), "M12 43.5 Q12 35 20.5 35 Q29 35 29 43.5 Z",
    R(34, 22.5, 18, 4.4, 2.2), R(34, 30.3, 18, 4.4, 2.2), R(34, 38.1, 11, 4.4, 2.2),
]
ICONS["battery"] = [
    J(R(4, 17, 50, 30, 5), R(8.5, 21.5, 41, 21, 1.5)),
    R(55.5, 25, 5, 14, 1.5),
    R(12, 25, 9.5, 14, 1), R(24.2, 25, 9.5, 14, 1), R(36.5, 25, 9.5, 14, 1),
]
ICONS["flashlight_on"] = ([
    *[(s, move(-6, 0)) for s in FLASHLIGHT],
    cap(48.5, 25, 58, 12, 3.6), cap(50, 32, 62, 32, 3.6), cap(48.5, 39, 58, 52, 3.6),
], scale(0.96, 4, 32))
ICONS["flashlight_off"] = ([(s, move(5, 0)) for s in FLASHLIGHT], None)
ICONS["lantern"] = [
    band(32, 12.5, 7, 10.5, 180, 360),
    S((19, 19), (45, 19), (40, 11.5), (24, 11.5), r=1),
    J(R(16, 21, 32, 31, 4), R(21, 26, 22, 21, 1.5)),
    flame(32, 45, 11, 16),
    R(13, 54, 38, 7, 2),
]
ICONS["flare"] = [
    (R(3, 25.5, 26, 13, 2), rot(-45)),
    (R(31, 25.5, 11, 13, 2), rot(-45)),
    star(47.5, 16.5, 15, 6.5, 8, -90),
]
ICONS["campfire"] = [
    (R(5, 46, 54, 9, 4.5), rot(14, 32, 50.5)),
    (R(5, 46, 54, 9, 4.5), rot(-14, 32, 50.5)),
    "M32 2 Q47 15 46.5 28 Q46 41.5 32 41.5 Q17.5 41.5 17.5 29.5 Q17.5 21 25 13.5 Q25.5 22 30.5 24.5 Q27.5 12.5 32 2 Z",
]

# Survival ---------------------------------------------------------------------------------------------------------------

ICONS["food"] = [
    R(13, 6, 38, 6.5, 2),
    S((14.5, 15, 0), (49.5, 15, 0), (49.5, 23, 0), (14.5, 23, 0)),
    R(14.5, 25.8, 35, 19),
    S((14.5, 47.6, 0), (49.5, 47.6, 0), (49.5, 59, 3), (14.5, 59, 3)),
]
ICONS["water"] = [
    R(26, 2, 12, 6.5, 1.5),
    R(24.5, 10.5, 15, 3, 1),
    "M25.5 15.5 H38.5 Q47 18.5 47 26.5 V33.5 H17 V26.5 Q17 18.5 25.5 15.5 Z",
    "M17 36.5 H47 V55.5 Q47 61.5 41 61.5 H23 Q17 61.5 17 55.5 Z",
]
ICONS["canned_food"] = [
    (E(31, 27, 20, 6.2), rot(-24, 11, 27)),
    R(7, 31, 44, 6, 2.5),
    "M9 39.5 H49 V56 Q49 61.5 43.5 61.5 H14.5 Q9 61.5 9 56 Z",
]
ICONS["meat"] = ([
    E(32, 32, 19, 14.5),
    R(4, 28.8, 12, 6.4), C(5, 27.6, 4.3), C(5, 36.4, 4.3),
    R(48, 28.8, 12, 6.4), C(59, 27.6, 4.3), C(59, 36.4, 4.3),
], rot(-35))
ICONS["apple"] = [
    "M32 19 Q40 13 48 17 Q60 23 57 39 Q53 57.5 42 59.5 Q36 60.5 32 57.5 Q28 60.5 22 59.5 Q11 57.5 7 39 Q4 23 16 17 "
    "Q24 13 32 19 Z",
    (R(29.7, 5, 4.6, 12, 2), rot(-12, 32, 16)),
    "M35.5 13.5 Q40.5 2.5 53 5.5 Q48 16 35.5 13.5 Z",
]
ICONS["coffee"] = [
    J(R(41, 28, 19, 21, 8.5), R(46, 32.5, 9, 12, 4.5)),
    "M7 25 H46 V50 Q46 60 36 60 H17 Q7 60 7 50 Z",
    "M15.5 20.5 Q11 14.5 15.5 9.5 Q19 5.5 16 1.5 L20 1.5 Q23.5 5.5 19.5 10 Q15.5 14.5 19.5 20.5 Z",
    "M26.5 20.5 Q22 14.5 26.5 9.5 Q30 5.5 27 1.5 L31 1.5 Q34.5 5.5 30.5 10 Q26.5 14.5 30.5 20.5 Z",
    "M37.5 20.5 Q33 14.5 37.5 9.5 Q41 5.5 38 1.5 L42 1.5 Q45.5 5.5 41.5 10 Q37.5 14.5 41.5 20.5 Z",
]
ICONS["tent"] = [
    cap(34.5, 12, 28, 2.5, 2.6), cap(29.5, 12, 36, 2.5, 2.6),
    S((2, 58), (32, 9), (62, 58), (43.5, 58), (32, 33), (20.5, 58), r=1.2),
]
ICONS["fuel"] = [
    S((11.5, 15.5), (19, 5.5), (26.5, 11), (19, 21), r=1.5),
    J("M23.5 12 H49 Q54 12 54 17 V56.5 Q54 61.5 49 61.5 H15 Q10 61.5 10 56.5 V25.5 Z", R(28, 17.5, 20, 6.5, 3.2)),
]
ICONS["matches"] = [
    S((4, 36, 3), (48, 36, 3), (48, 51, 0), (4, 51, 0)),
    S((4, 53.6, 0), (48, 53.6, 0), (48, 61, 3), (4, 61, 3)),
    cap(25, 30, 49, 12, 3.2),
    (E(52.5, 9.5, 6.2, 4.6), rot(-37, 52.5, 9.5)),
]
# Misc -------------------------------------------------------------------------------------------------------------------

ICONS["coin"] = [J(C(32, 32, 28), C(32, 32, 22.5)), star(32, 33, 15.5, 6.5)]
ICONS["cash"] = [
    J(R(2, 12, 60, 36, 4.5), R(6.5, 16.5, 51, 27, 1.5)),
    C(32, 30, 8), C(14.5, 30, 2.8), C(49.5, 30, 2.8),
    R(8, 51, 48, 4.5, 2.2),
]
ICONS["gem"] = [
    P((13, 8), (22.5, 8), (17.5, 21), (3, 21)),
    P((25.7, 8), (38.3, 8), (43.3, 21), (20.7, 21)),
    P((41.5, 8), (51, 8), (61, 21), (46.5, 21)),
    P((3.5, 24), (17.6, 24), (28.6, 53)),
    P((20.8, 24), (43.2, 24), (32, 55.5)),
    P((46.4, 24), (60.5, 24), (35.4, 53)),
]
ICONS["trophy"] = [
    J(R(3, 9, 18, 21, 8.5), R(8, 13.5, 9, 12, 4.5)),
    J(R(43, 9, 18, 21, 8.5), R(47, 13.5, 9, 12, 4.5)),
    "M13.5 5 H50.5 V22 Q50.5 41.5 32 43.5 Q13.5 41.5 13.5 22 Z",
    R(28.5, 42, 7, 9),
    R(17.5, 52, 29, 8, 2),
]
ICONS["crate"] = [
    J(R(4, 4, 56, 56, 4.5), R(10, 10, 44, 44, 1)),
    P((13.5, 43), (43, 13.5), (50.5, 13.5), (50.5, 21), (21, 50.5), (13.5, 50.5)),
]
ICONS["skull"] = [
    J("M32 3 Q57 3 57 27 Q57 37.5 48.5 41.5 V46 H15.5 V41.5 Q7 37.5 7 27 Q7 3 32 3 Z",
      C(21.5, 28, 7), C(42.5, 28, 7), P((32, 34.5), (35.8, 42), (28.2, 42))),
    R(15.5, 48.5, 6.5, 11, 2), R(24, 48.5, 6.5, 12.5, 2), R(33.5, 48.5, 6.5, 12.5, 2), R(42, 48.5, 6.5, 11, 2),
]
ICONS["eye"] = [
    J("M1 32 Q32 2 63 32 Q32 62 1 32 Z", "M9 32 Q32 11.5 55 32 Q32 52.5 9 32 Z"),
    C(32, 32, 7.2),
]
ICONS["shield"] = [
    "M30 4 H6 V30 Q6 50 30 61 Z",
    "M34 4 H58 V30 Q58 50 34 61 Z",
]
ICONS["lightning"] = [P((38, 2), (12, 36), (29, 36), (23, 62), (53, 24), (36, 24), (46, 2))]
ICONS["heart"] = [heart(32, 33, 32)]

# Powers -----------------------------------------------------------------------------------------------------------------

ICONS["fist"] = [
    R(11.5, 8, 9.2, 22, 4), R(22.2, 8, 9.2, 22, 4), R(32.9, 8, 9.2, 22, 4), R(43.6, 8, 9.2, 22, 4),
    R(6, 32.5, 32, 10.5, 5.2),
    "M40.5 32.5 H52.8 V47 Q52.8 56.5 43.5 56.5 H23 Q14 56.5 14 47 V45.5 H40.5 Z",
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
    R(11, 3, 42, 6.5, 2), R(11, 54.5, 42, 6.5, 2),
    S((15, 12), (49, 12), (35, 30.5), (29, 30.5), r=2),
    S((29, 33.5), (35, 33.5), (49, 52), (15, 52), r=2),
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
    C(32, 9, 5.5),
    C(12, 22, 5), C(52, 22, 5), C(12, 48, 5), C(52, 48, 5),
    P((29, 55), (35, 55), (32, 62)),
    P(*[_pt(32, 35, 8.5, -90 + 60 * i) for i in range(6)]),
    *[band(32, 35, 11.5, 21, -90 + 60 * i - 26, -90 + 60 * i + 26) for i in range(6)],
]
ICONS["muscle"] = [
    "M4 60 V40 C6 20 26 16 31 30 Q33 27 35 25 L33 14 Q32 5 41 5 H50 Q57 5 57 12 V20 Q57 25 52 26 L55 44 Q57 60 40 60 Z",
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
    P((18, 12), (40, 12), (45, 34), (23, 34)),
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
    R(4, 34, 17, 11.5, 1), R(23.5, 34, 17, 11.5, 1), R(43, 34, 17, 11.5, 1),
    R(4, 48, 7.2, 11.5, 1), R(13.7, 48, 17, 11.5, 1), R(33.2, 48, 17, 11.5, 1), R(52.8, 48, 7.2, 11.5, 1),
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
    P(*_EAGLE, *[(64 - x, y) for x, y in reversed(_EAGLE[1:-1])]),
]
ICONS["grenade_camera"] = [
    *icon_at("decoy", 0.55, -12, -10),
    R(36, 30, 10, 6, 2),
    J(R(26, 34, 34, 24, 4), C(43, 46, 7.5)), C(43, 46, 4),
]
ICONS["rotate_360"] = [
    C(32, 23, 6.5),
    "M21 46 Q21 33 32 33 Q43 33 43 46 Z",
    *arrow_arc(32, 34, 22, 27, -30, 255),
]

# More weapons -----------------------------------------------------------------------------------------------------------

ICONS["sword"] = ([
    "M22 28.5 H54 L62 32 L54 35.5 H22 Z",
    R(16.5, 22, 4.5, 20, 2),
    R(6, 29.5, 10, 5, 1),
    C(4.5, 32, 3.6),
], rot(-45))
ICONS["katana"] = ([
    "M21 29.5 Q44 28.5 62 22 Q52 33.5 21 34.8 Z",
    R(16.5, 26, 3.2, 12.5, 1.5),
    S((2, 31), (15, 29.6), (15, 34.8), (2, 36.4), r=1.4),
], rot(-40))
ICONS["dagger"] = ([
    "M26 26 H44 L60 32 L44 38 H26 Z",
    R(19.5, 20, 4.8, 24, 2.2),
    R(8, 28.5, 10.5, 7, 2),
    C(6, 32, 4.4),
], rot(-45))
ICONS["spear"] = ([
    R(1, 30.4, 43, 3.6, 1.5),
    R(44, 28.2, 3.6, 8, 1),
    "M48 32.2 L53 25 L64 32.2 L53 39.4 Z",
], rot(-45))
ICONS["hammer"] = ([
    R(29.5, 20, 5.5, 42, 2.7),
    R(11, 5, 42, 17, 3.5),
], then(rot(-28), scale(0.86), move(3, 4)))
ICONS["shovel"] = ([
    J(R(23.5, 1, 17, 13.5, 4.5), R(27.7, 5.2, 8.6, 5.6, 1.5)),
    R(30, 13, 4.2, 31),
    "M21 43 H43 V52 Q43 62 32 63.5 Q21 62 21 52 Z",
], rot(-32))
ICONS["pickaxe"] = ([
    R(29.4, 10, 5.4, 52, 2.7),
    "M1 25 Q32 -1 63 25 Q32 12.5 1 25 Z",
    R(26.5, 9, 11, 9.5, 2),
], then(rot(22), scale(0.9), move(-1, 3)))
ICONS["crowbar"] = ([
    R(8, 29.5, 40, 5, 1),
    band(48, 22, 7.5, 12.5, -75, 90),
    P((9, 29.5), (2.5, 25.5), (0.5, 29), (9, 34.5)),
], rot(-45))
ICONS["shuriken"] = [J(star(32, 32, 30, 10.5, 4, -90), C(32, 32, 4.6))]
ICONS["grenade_launcher"] = [
    S((1, 22.5), (18, 21), (18, 30.5), (9, 33), (5, 41), (1, 41), r=1.5),
    S((16.5, 20), (32, 20), (32, 31.5), (16.5, 31.5), r=1.5),
    R(31, 18.5, 31, 12.5, 2.5),
    R(55.5, 14.5, 3.2, 5.5, 0.8),
    R(28, 30, 7, 5.5, 1.5),
    trigger_guard(18, 30, 11.5, 9),
]

# More gear --------------------------------------------------------------------------------------------------------------

ICONS["boots"] = [
    R(15.5, 3, 23, 7.5, 2),
    "M18 13.5 H36 V33.5 L52 39.5 Q60 42.5 60 50 V53 H18 Z",
    R(16, 55.8, 46, 5.2, 1.5),
]
ICONS["headset"] = [
    band(32, 31, 21, 26, 180, 360),
    R(4, 29, 12.5, 23, 4.5), R(47.5, 29, 12.5, 23, 4.5),
    cap(10, 51, 13, 57.5, 3), cap(13, 57.5, 24, 58.8, 3),
    R(23, 55.6, 10, 6.4, 3.2),
]
ICONS["watch"] = [
    S((22, 1, 2), (42, 1, 2), (40.5, 15, 0), (23.5, 15, 0)),
    S((23.5, 49, 0), (40.5, 49, 0), (42, 63, 2), (22, 63, 2)),
    J(C(32, 32, 17.5), C(32, 32, 12)),
    cap(32, 32, 32, 24.5, 2.8), cap(32, 32, 37.5, 34.5, 2.8),
    R(49.5, 29.8, 4, 4.4, 1),
]
ICONS["phone"] = [J(R(15.5, 2.5, 33, 59, 6.5), R(20.5, 9.5, 23, 40, 1.5), C(32, 55.6, 2.6))]
ICONS["laptop"] = [
    J(R(8.5, 10, 47, 32.5, 3.5), R(13, 14.5, 38, 23.5, 1)),
    "M3 45.5 H61 L58.5 52 Q58 53.5 56 53.5 H8 Q6 53.5 5.5 52 Z",
]
ICONS["camera"] = [
    R(8.5, 13, 9.5, 6, 1.5),
    R(22, 10, 20, 10, 2.5),
    J(R(3.5, 17.5, 57, 39, 5.5), C(32, 37, 12.5)),
    C(32, 37, 7.6),
]
ICONS["drone"] = [
    R(1.5, 12.5, 21, 4.2, 2.1), R(41.5, 12.5, 21, 4.2, 2.1),
    R(10, 15, 4, 6), R(50, 15, 4, 6),
    cap(12, 21.5, 26, 30, 4.4), cap(52, 21.5, 38, 30, 4.4),
    R(21.5, 25.5, 21, 13, 4.5),
    C(32, 40, 4.8),
    cap(24.5, 37, 19, 49.5, 3), cap(39.5, 37, 45, 49.5, 3),
]
ICONS["handcuffs"] = [
    J(C(18.5, 20.5, 15.5), C(18.5, 20.5, 9.8)), J(C(45.5, 43.5, 15.5), C(45.5, 43.5, 9.8)),
    cap(28.5, 29, 35.5, 35, 6.5),
    (R(1, 27, 13, 8.5, 2), rot(-45, 7.5, 31.2)), (R(50, 28.5, 13, 8.5, 2), rot(-45, 56.5, 32.7)),
]
ICONS["padlock"] = [
    J(R(16.5, 3, 31, 38, 15.5), R(23, 9.5, 18, 31.5, 9)),
    J(R(9.5, 28, 45, 33, 5.5), "M32 37 A4.6 4.6 0 0 1 34.3 45.6 L35.6 52.5 H28.4 L29.7 45.6 A4.6 4.6 0 0 1 32 37 Z"),
]
ICONS["ladder"] = [
    R(16, 2, 5.4, 60, 2.5), R(42.6, 2, 5.4, 60, 2.5),
    R(20, 10, 24, 4.6), R(20, 22.5, 24, 4.6), R(20, 35, 24, 4.6), R(20, 47.5, 24, 4.6),
]

# More survival ----------------------------------------------------------------------------------------------------------

ICONS["fish"] = [
    J("M3 32 Q18 15 40 25 Q44 27 47 30.5 L61 20 Q57 32 61 44 L47 33.5 Q44 37 40 39 Q18 49 3 32 Z", C(15, 30, 2.6)),
]
ICONS["bread"] = [
    "M12 27 Q4 25 5 17 Q6 8 18 8 H46 Q58 8 59 17 Q60 25 52 27 V52 Q52 56.5 47.5 56.5 H16.5 Q12 56.5 12 52 Z",
]
ICONS["mushroom"] = [
    "M4 31.5 Q4 5 32 5 Q60 5 60 31.5 Q60 35.5 56 35.5 H8 Q4 35.5 4 31.5 Z",
    "M24 38.5 H40 Q40 50 43 55 Q44.5 59.5 40 59.5 H24 Q19.5 59.5 21 55 Q24 50 24 38.5 Z",
]
ICONS["egg"] = ["M32 3.5 C44 3.5 53.5 24 53.5 38 C53.5 51.5 44 60.5 32 60.5 C20 60.5 10.5 51.5 10.5 38 C10.5 24 20 3.5 32 3.5 Z"]
ICONS["carrot"] = ([
    cap(32, 16, 32, 4, 5.4), cap(29, 18, 21.5, 7.5, 5.4), cap(35, 18, 42.5, 7.5, 5.4),
    "M21.5 23.5 Q32 17.5 42.5 23.5 L34.5 59 Q32 63.5 29.5 59 Z",
], rot(35))
ICONS["bone"] = ([
    R(14, 28, 36, 8),
    C(11.5, 25.5, 6.5), C(11.5, 38.5, 6.5), C(52.5, 25.5, 6.5), C(52.5, 38.5, 6.5),
], rot(-45))
ICONS["wood"] = [
    s for cx, cy in ((18.5, 46), (45.5, 46), (32, 22.5))
    for s in (J(C(cx, cy, 13), C(cx, cy, 8.2)), C(cx, cy, 4.2))
]
ICONS["cheese"] = [
    "M4 30.5 L42 11 Q58 13.5 60 30.5 Z",
    J(R(4, 33.5, 56, 20.5, 2.5), C(17, 44, 4.2), C(36, 41, 3), C(48, 46.5, 3.8)),
]

# More misc --------------------------------------------------------------------------------------------------------------

ICONS["star"] = [star(32, 34, 30, 12.8)]
ICONS["crown"] = [
    C(6, 17, 4.2), C(32, 9, 4.2), C(58, 17, 4.2),
    S((6, 21), (19, 33.5), (32, 13), (45, 33.5), (58, 21), (53, 47.5), (11, 47.5), r=1.5),
    R(11, 50.5, 42, 6.5, 2),
]
ICONS["flag"] = [
    R(8.5, 3, 5.4, 58, 2.7),
    "M17 8 Q27 3 37.5 8 Q48 13 58.5 8 V34 Q48 39 37.5 34 Q27 29 17 34 Z",
]
ICONS["bomb"] = [
    C(27, 40.5, 20.5),
    (R(21, 13.5, 12, 9, 1.5), rot(35, 27, 40.5)),
    cap(42, 18.5, 47.5, 11.5, 3.2), cap(47.5, 11.5, 53, 10, 3.2),
    star(56.5, 7.5, 7, 2.8, 6),
]
ICONS["bell"] = [
    R(28.8, 2.5, 6.4, 6.5, 2),
    "M32 8 Q48.5 8 48.5 28 V39.5 L55.5 47.5 V51 H8.5 V47.5 L15.5 39.5 V28 Q15.5 8 32 8 Z",
    "M26 54 H38 A6 6 0 0 1 26 54 Z",
]
ICONS["gift"] = [
    (E(22.5, 9.5, 9.5, 5.2), rot(28, 22.5, 9.5)), (E(41.5, 9.5, 9.5, 5.2), rot(-28, 41.5, 9.5)),
    S((5, 17, 2), (30.5, 17, 0), (30.5, 28.5, 0), (5, 28.5, 2)), S((33.5, 17, 0), (59, 17, 2), (59, 28.5, 2), (33.5, 28.5, 0)),
    S((9, 31.5, 0), (30.5, 31.5, 0), (30.5, 59.5, 0), (9, 59.5, 2.5)),
    S((33.5, 31.5, 0), (55, 31.5, 0), (55, 59.5, 2.5), (33.5, 59.5, 0)),
]
ICONS["dice"] = [
    J(R(4.5, 4.5, 55, 55, 10.5), R(10, 10, 44, 44, 5.5)),
    C(21.5, 21.5, 4.4), C(42.5, 21.5, 4.4), C(32, 32, 4.4), C(21.5, 42.5, 4.4), C(42.5, 42.5, 4.4),
]
ICONS["book"] = [
    "M3 12 Q18 7.5 30.3 14 V55 Q18 48.5 3 52.5 Z",
    "M61 12 Q46 7.5 33.7 14 V55 Q46 48.5 61 52.5 Z",
]
ICONS["cog"] = [
    J(C(32, 32, 20.5), C(32, 32, 8.5)),
    *[(R(26.5, 2.5, 11, 12, 1.5), rot(45 * i)) for i in range(8)],
]
ICONS["potion"] = [
    R(26, 1.5, 12, 6.5, 2),
    R(22.5, 10.5, 19, 4.6, 1.5),
    R(26.5, 14, 11, 12),
    C(32, 42.5, 19),
]
ICONS["medal"] = [
    P((15, 2), (27.5, 2), (36.5, 25), (27, 29)), P((49, 2), (36.5, 2), (27.5, 25), (37, 29)),
    J(C(32, 43.5, 18), C(32, 43.5, 12.6)),
    star(32, 44, 9.4, 4.1),
]
ICONS["dog_tag"] = ([J(R(15, 6, 34, 54, 11), C(32, 17, 4.4))], rot(14))

# Elements ---------------------------------------------------------------------------------------------------------------

ICONS["fire"] = ["M32 2 Q50 17 49.5 36 Q49 60.5 32 60.5 Q14.5 60.5 14.5 40 Q14.5 28 23 18 Q24 30 30 33 Q26 17 32 2 Z"]
ICONS["snowflake"] = [
    s for i in range(3)
    for s in ((cap(32, 5, 32, 59, 4.4), rot(60 * i)),
              (cap(32, 15, 25, 8.5, 3.8), rot(60 * i)), (cap(32, 15, 39, 8.5, 3.8), rot(60 * i)),
              (cap(32, 15, 25, 8.5, 3.8), rot(60 * i + 180)), (cap(32, 15, 39, 8.5, 3.8), rot(60 * i + 180)))
]
ICONS["drop"] = ["M32 3 C40 17 52.5 29.5 52.5 41.5 A20.5 20.5 0 0 1 11.5 41.5 C11.5 29.5 24 17 32 3 Z"]
ICONS["sun"] = [C(32, 32, 13.5), *[(R(29.4, 1.5, 5.2, 11.5, 2.6), rot(45 * i)) for i in range(8)]]
ICONS["moon"] = ["M43.5 8.62 A27 27 0 1 0 53.38 45.5 A22 22 0 0 1 43.5 8.62 Z"]
ICONS["leaf"] = [
    "M11 53 Q6 22 34 10 Q48 5 58.5 5.5 Q60 18 54 32 Q42 57 11 53 Z",
    cap(4.5, 59.5, 13, 51, 3.8),
]
ICONS["wind"] = [
    R(4, 20, 31, 4.5, 2.2), band(35, 14.5, 5.5, 10, -150, 90),
    R(4, 30.5, 44, 4.5, 2.2), band(48, 25, 5.5, 10, -150, 90),
    R(10, 42, 24, 4.5, 2.2), band(34, 52, 5.5, 10, -90, 150),
]
ICONS["magnet"] = [
    R(7.5, 5, 14, 10, 1.5), R(42.5, 5, 14, 10, 1.5),
    R(7.5, 18, 14, 17), R(42.5, 18, 14, 17),
    band(32, 34.5, 10.5, 24.5, 0, 180),
]
ICONS["explosion"] = [star(32, 32, 30.5, 16, 12, -90)]
ICONS["vortex"] = [
    band(32, 32, 22.5, 28.5, 0, 250),
    band(32, 32, 11, 17, 180, 430),
    C(32, 32, 4.6),
]

# Second batch -----------------------------------------------------------------------------------------------------------


def trail(w: float, *pts: tuple[float, float]) -> list[str]:
    """A round line of width w through the points."""
    return [cap(*a, *b, w) for a, b in zip(pts, pts[1:])]


def mirror(d: str) -> str:
    """The shape flipped left to right about the middle of the box."""
    return bake(d, (-1, 0, 0, 1, 64, 0))


_CLOUD = "M12 53 A11 11 0 0 1 10 31 A16 16 0 0 1 40 18 A13 13 0 0 1 55 35 A9 9 0 0 1 52 53 Z"

ICONS["medical_cross"] = [cross(32, 32, 27, 9.5)]
ICONS["heartbeat"] = trail(5, (3, 34), (16, 34), (22, 22), (30, 48), (39, 8), (46, 34), (61, 34))
ICONS["thermometer"] = ([
    cap(32, 8, 32, 40, 10.5),
    C(32, 48.5, 12.5),
    R(41.5, 12, 9, 3.8, 1.9), R(41.5, 20.5, 9, 3.8, 1.9), R(41.5, 29, 9, 3.8, 1.9),
], move(-4, 0))
ICONS["blood_bag"] = [
    J(R(25.5, 1, 13, 13, 4), R(29.6, 5, 4.8, 4.8, 1.5)),
    J("M16 12 H48 Q53 12 53 17 V46 Q53 55 44 55 H20 Q11 55 11 46 V17 Q11 12 16 12 Z", R(16.5, 17.5, 31, 32, 4.5)),
    "M32 22.5 C35 28 39.5 32.5 39.5 37.5 A7.5 7.5 0 0 1 24.5 37.5 C24.5 32.5 29 28 32 22.5 Z",
    R(29.8, 54, 4.4, 9),
]
ICONS["vial"] = ([
    R(26, 1, 12, 7.5, 2),
    R(22.5, 11, 19, 4.6, 1.5),
    "M26 18.5 H38 V54 A6 6 0 0 1 26 54 Z",
], rot(30))

ICONS["mace"] = ([
    R(29.4, 30, 5.2, 33, 2.6),
    C(32, 19, 12),
    *[(P((28.6, 9.5), (35.4, 9.5), (32, 1)), rot(45 * i, 32, 19)) for i in range(8)],
], rot(28))
ICONS["trident"] = ([
    R(29.9, 22, 4.2, 41, 2),
    P((32, 0), (35.8, 10), (34.1, 10), (34.1, 25), (29.9, 25), (29.9, 10), (28.2, 10)),
    "M14 4 L17.8 13 H16.1 V20 Q16.1 23.8 20 23.8 H30 V28 H20 Q11.9 28 11.9 20 V13 H10.2 Z",
    "M50 4 L53.8 13 H52.1 V20 Q52.1 28 44 28 H34 V23.8 H44 Q47.9 23.8 47.9 20 V13 H46.2 Z",
], then(rot(25), scale(0.88), move(-1, 3)))
ICONS["scythe"] = [
    cap(47, 60, 23, 9, 4.6),
    "M19 7 Q46 1 62 23 Q44 12.5 21 15.5 Z",
]
ICONS["boomerang"] = [S((5, 49), (25, 11), (35, 7), (59, 43), (50, 50), (31, 25), (15, 56), r=4.5)]
ICONS["slingshot"] = [
    R(28.4, 36, 7.2, 26, 3.6),
    cap(32, 39, 17, 15, 6.6), cap(32, 39, 47, 15, 6.6),
    *trail(2.6, (17, 11.5), (32, 21), (47, 11.5)),
    R(27.5, 18, 9, 6, 2),
]
ICONS["nunchaku"] = [
    cap(13, 56, 21, 25, 8.2), cap(51, 56, 43, 25, 8.2),
    C(24.5, 14, 2.9), C(32, 10.5, 2.9), C(39.5, 14, 2.9),
]
ICONS["minigun"] = [
    R(11, 9.5, 16, 4.4, 2.2), R(11, 9.5, 3.8, 9), R(23.2, 9.5, 3.8, 9),
    S((6, 17), (30, 17), (30, 37), (6, 37), r=3.5),
    R(28, 19.5, 33, 3.4), R(28, 25.3, 33, 3.4), R(28, 31.1, 33, 3.4),
    R(42, 18, 3.8, 18, 1), R(57, 17.5, 4.5, 19, 1.5),
    S((10.5, 36), (18.5, 36), (16.5, 49), (8.5, 49), r=1.5),
]

ICONS["dynamite"] = [
    *trail(3.2, (32, 22), (32, 14), (38, 9)),
    star(43, 6.5, 6.5, 2.6, 6),
    R(9, 24, 13, 35, 2.5), R(25.5, 24, 13, 35, 2.5), R(42, 24, 13, 35, 2.5),
    R(6, 37, 52, 8.5, 1.5),
]
ICONS["bear_trap"] = [
    J(C(32, 32, 28), C(32, 32, 22.5)),
    *[P(_pt(32, 32, 23, a - 9), _pt(32, 32, 23, a + 9), _pt(32, 32, 12.5, a)) for a in range(0, 360, 45)],
    C(32, 32, 6),
]

ICONS["briefcase"] = [
    J(R(21.5, 8, 21, 15, 4.5), R(26, 12.5, 12, 10.5, 1.5)),
    S((4, 20, 4), (60, 20, 4), (60, 35.5, 0), (4, 35.5, 0)),
    S((4, 38.5, 0), (60, 38.5, 0), (60, 57, 4), (4, 57, 4)),
    R(13, 33, 7, 8.5, 1.5), R(44, 33, 7, 8.5, 1.5),
]
ICONS["torch"] = [
    flame(31, 24, 21, 23),
    S((20.5, 26.5), (43.5, 26.5), (40, 35), (24, 35), r=1.2),
    S((26.5, 34), (37.5, 34), (35.2, 62), (28.8, 62), r=1.5),
]
ICONS["megaphone"] = [
    R(5, 23.5, 13, 17, 3.5),
    "M21 23.5 L52 9 Q57 7.5 57 12.5 V51.5 Q57 56.5 52 55 L21 40.5 Z",
    S((10, 43), (17.5, 43), (19.5, 57), (12, 57), r=1.5),
]
ICONS["whistle"] = [
    J(C(13, 16, 6.5), C(13, 16, 3.3)),
    J(C(26, 39, 17), C(26, 39, 6.5)),
    S((26, 22), (60, 22), (60, 34.5), (40, 34.5), r=2),
]
ICONS["anchor"] = [
    J(C(32, 9.5, 7.5), C(32, 9.5, 3.4)),
    R(29.4, 15.5, 5.2, 42),
    R(18, 21.5, 28, 5.2, 2.6),
    band(32, 34, 20, 25.4, 15, 165),
    P((2, 34), (17.5, 36), (7.5, 48.5)), P((62, 34), (46.5, 36), (56.5, 48.5)),
]
ICONS["chain"] = ([
    J(R(1, 24, 24, 16, 8), R(6.5, 29.5, 13, 5, 2.5)),
    R(21, 29.2, 22, 5.6, 2.8),
    J(R(39, 24, 24, 16, 8), R(44.5, 29.5, 13, 5, 2.5)),
], rot(-45))
ICONS["screwdriver"] = ([
    R(2, 24.5, 25, 15, 6.5),
    R(28.5, 28.2, 5, 7.6, 1),
    R(33, 30.1, 23, 3.8),
    P((55.5, 28.6), (62.5, 30.4), (62.5, 33.6), (55.5, 35.4)),
], rot(-45))
ICONS["saw"] = ([
    J(S((2, 17), (24, 17), (24, 46), (2, 46), r=5.5), R(8.5, 25.5, 9, 12, 3)),
    "M22 19 L62 30 V40.5 H22 Z",
    *[P((x, 40), (x + 4.5, 40), (x + 2.25, 45)) for x in (24.5, 29, 33.5, 38, 42.5, 47, 51.5, 56)],
], rot(-12))
ICONS["pliers"] = [
    S((27, 28), (31, 28), (31, 3), (28, 3), (23.5, 12), r=1.2),
    S((33, 28), (37, 28), (40.5, 12), (36, 3), (33, 3), r=1.2),
    C(32, 30, 6.8),
    cap(30.5, 34, 20, 58, 6.8), cap(33.5, 34, 44, 58, 6.8),
]


def _stave(y0: float, y1: float) -> str:
    """A band of a barrel between two hoops: the sides follow the bulge."""
    def half(y: float) -> float:
        return 17 + 6.5 * math.sin(math.pi * (y - 5) / 54)
    ys = [y0 + (y1 - y0) * i / 5 for i in range(6)]
    return P(*[(32 + half(y), y) for y in ys], *[(32 - half(y), y) for y in reversed(ys)])


ICONS["barrel"] = [_stave(5, 17.5), _stave(20.5, 43.5), _stave(46.5, 59)]

ICONS["pot"] = [
    R(27.5, 8, 9, 6, 2),
    "M11 24 Q11 14.5 32 14.5 Q53 14.5 53 24 Z",
    "M9.5 27 H54.5 V46 Q54.5 57 43.5 57 H20.5 Q9.5 57 9.5 46 Z",
    R(1.5, 30, 9.5, 5.4, 2.7), R(53, 30, 9.5, 5.4, 2.7),
]
ICONS["fishing_rod"] = [
    cap(13, 53, 52, 6, 3.4),
    cap(8.5, 57.5, 15, 50, 6.4),
    C(21, 48.5, 5.6),
    R(50.8, 6, 2.4, 36),
    band(47.5, 42, 3.3, 5.9, 0, 200),
]
ICONS["banana"] = [
    "M7 14 Q13 47 50 53 Q59 54 60.5 47.5 Q34 44 19.5 10 Q13 5 7 14 Z",
    (R(8, 4, 5.5, 8, 1.5), rot(-25, 10.5, 8)),
]
ICONS["pizza"] = [
    "M5 14.5 Q32 1.5 59 14.5 L56 21.5 Q32 10.5 8 21.5 Z",
    J("M11.5 25 Q32 15.5 52.5 25 L32 62 Z", C(26, 29.5, 4), C(38.5, 32, 4), C(31.5, 44, 3.6)),
]
ICONS["burger"] = [
    "M6 26.5 Q6 7 32 7 Q58 7 58 26.5 Z",
    R(3.5, 29.5, 57, 8.5, 4.2),
    R(7, 41, 50, 4.6, 2.3),
    S((7, 48.5, 2), (57, 48.5, 2), (57, 58, 6.5), (7, 58, 6.5)),
]

ICONS["clock"] = [
    J(C(32, 32, 28), C(32, 32, 22.5)),
    cap(32, 32, 32, 17.5, 4.2), cap(32, 32, 41.5, 38, 4.2),
]
ICONS["envelope"] = [
    J(R(3, 11, 58, 42, 4.5), R(7.5, 15.5, 49, 33, 1)),
    *trail(4.2, (12, 20.5), (32, 36), (52, 20.5)),
]
ICONS["ticket"] = ([
    "M5 15 H39 V49 H5 V38.5 A6.5 6.5 0 0 0 5 25.5 Z",
    "M42 15 H59 V25.5 A6.5 6.5 0 0 0 59 38.5 V49 H42 Z",
], rot(-20))
ICONS["lightbulb"] = [
    "M32 3 C44.5 3 53 12.5 53 24 C53 32 47.5 36.5 44.5 41.5 V44.5 H19.5 V41.5 C16.5 36.5 11 32 11 24 C11 12.5 19.5 3 32 3 Z",
    R(20.5, 47.5, 23, 5.4, 2.2), R(23.5, 55.5, 17, 5.4, 2.7),
]
ICONS["music_note"] = [
    (E(15.5, 50.5, 8.5, 6.3), rot(-20, 15.5, 50.5)), (E(45.5, 44.5, 8.5, 6.3), rot(-20, 45.5, 44.5)),
    R(19.6, 16, 4.2, 34), R(49.6, 10, 4.2, 34),
    P((19.6, 13.5), (53.8, 7), (53.8, 17), (19.6, 23.5)),
]
ICONS["target"] = [
    J(C(32, 32, 28.5), C(32, 32, 22.5)),
    J(C(32, 32, 17), C(32, 32, 11)),
    C(32, 32, 5.6),
]
ICONS["rocket"] = ([
    J("M32 1 Q46.5 15 46.5 35 V46 H17.5 V35 Q17.5 15 32 1 Z", C(32, 24, 5.6)),
    P((15, 34), (4.5, 53), (15, 48.5)), P((49, 34), (59.5, 53), (49, 48.5)),
    P((24.5, 49), (39.5, 49), (32, 63.5)),
], then(rot(45), scale(0.9), move(1.5, -1.5)))
ICONS["paw"] = [
    E(11.5, 29, 5.6, 7.6), E(24, 15.5, 6.2, 8.2), E(40, 15.5, 6.2, 8.2), E(52.5, 29, 5.6, 7.6),
    "M32 29.5 Q46 29.5 50 43.5 Q52.5 57 42 57 Q36 57 32 53.5 Q28 57 22 57 Q11.5 57 14 43.5 Q18 29.5 32 29.5 Z",
]
ICONS["footprints"] = [
    (E(21, 19, 8.2, 12.5), rot(-10, 21, 25)), (E(21, 40.5, 6.4, 5.8), rot(-10, 21, 25)),
    (E(43, 32, 8.2, 12.5), rot(10, 43, 38)), (E(43, 53.5, 6.4, 5.8), rot(10, 43, 38)),
]
ICONS["chest"] = [
    "M7 27 Q7 9 22 9 H42 Q57 9 57 27 V28.5 H7 Z",
    S((7, 31.5, 0), (57, 31.5, 0), (57, 55.5, 3.5), (7, 55.5, 3.5)),
    R(27, 24.5, 10, 13.5, 2),
]

ICONS["cloud"] = [(_CLOUD, then(scale(0.94), move(2, -3)))]
ICONS["rain"] = [
    (_CLOUD, then(scale(0.8), move(0, -9.5))),
    cap(19, 46.5, 15.5, 58, 4.6), cap(33, 46.5, 29.5, 58, 4.6), cap(47, 46.5, 43.5, 58, 4.6),
]
ICONS["wave"] = ["M2 42 Q12 13 36 13 Q53 13 57 27 Q47 20 38.5 26 Q32 32 38 40 Q48 50.5 62 40 V57 H2 Z"]
ICONS["tree"] = [
    S((32, 2), (46.5, 22), (17.5, 22), r=1.2),
    S((32, 13), (52, 38), (12, 38), r=1.2),
    S((32, 27), (57.5, 52.5), (6.5, 52.5), r=1.2),
    R(28, 51, 8, 11.5, 1),
]
ICONS["mountain"] = [
    P((26, 9), (33.2, 23.5), (18.8, 23.5)),
    S((17.3, 26.5, 0), (34.7, 26.5, 0), (49.5, 56, 1.5), (2, 56, 1.5)),
    S((47, 27), (62.5, 56), (43, 56), (38.8, 47.5), r=1.2),
]

_WING = "M30 22 Q15 5 2 9 Q3 18 9.5 22.5 Q4.5 25 4 31.5 Q10 34 16.5 33 Q12.5 38 13.5 44 Q25 44 30 34 Z"
ICONS["wings"] = [_WING, mirror(_WING), R(29.5, 18, 5, 26, 2.5)]
ICONS["jump"] = [
    P((32, 5), (57, 30), (46, 30), (32, 16), (18, 30), (7, 30)),
    P((32, 24), (57, 49), (46, 49), (32, 35), (18, 49), (7, 49)),
    R(12, 54.5, 40, 5.2, 2.6),
]
ICONS["clone"] = [
    C(23, 19, 9.5),
    "M6 57 V46 Q6 32.5 19 31.5 H27 Q40 32.5 40 46 V57 Z",
    C(49, 18, 7.2),
    "M43.5 29.5 H51 Q60 30.5 60 41 V52 H43.5 Z",
]
ICONS["eye_closed"] = ([
    band(32, 18, 23, 28.2, 25, 155),
    *[cap(*_pt(32, 18, 27, a), *_pt(32, 18, 37, a), 4.4) for a in (38, 64, 90, 116, 142)],
], then(scale(0.92), move(0, -4)))
ICONS["snail"] = [
    J(C(25, 33, 17), C(25, 33, 10.5)), C(25, 33, 5.2),
    "M4 54.5 Q4 50 9.5 50 H43 Q49.5 50 49.5 41 V29.5 Q49.5 23.5 55 23.5 Q60.5 23.5 60.5 29.5 V44 Q60.5 59 46 59 H8.5 Q4 59 4 54.5 Z",
    cap(52, 25, 48.5, 13.5, 3.2), cap(57.5, 25, 60, 13.5, 3.2),
]
ICONS["stun"] = [
    star(14.5, 25, 10.5, 4.2, 4, -90), star(32, 13, 12.5, 5, 4, -90), star(49.5, 25, 10.5, 4.2, 4, -90),
    "M13 60 Q13 38.5 32 38.5 Q51 38.5 51 60 Z",
]

# Drawn a little past the 4px margin: brought back in about the centre.
for _name, _k in {"axe": 0.97, "decoy": 0.84, "lockpick": 0.96, "stab": 0.96, "heal_up": 0.96, "fangs": 0.91, "gun_drop": 0.83, "grenade_arc": 0.97,
                  "grenade_cluster": 0.91, "grenade_cycle": 0.92, "toxic_cloud": 0.87, "rotate_360": 0.96}.items():
    _shapes, _outer = ICONS[_name] if isinstance(ICONS[_name], tuple) else (ICONS[_name], None)
    ICONS[_name] = (_shapes, scale(_k) if _outer is None else then(_outer, scale(_k)))


# Output -----------------------------------------------------------------------------------------------------------------

GROUPS = {
    "Medical": ["medkit", "bandage", "syringe", "pills", "adrenaline", "painkillers", "splint", "defibrillator",
                "energy_drink", "medical_cross", "heartbeat", "thermometer", "blood_bag", "vial"],
    "Weapons": ["pistol", "revolver", "smg", "rifle", "assault_rifle", "shotgun", "sniper", "lmg", "rocket_launcher",
                "flamethrower", "taser", "crossbow", "bow", "arrow", "knife", "machete", "axe", "bat", "sword",
                "katana", "dagger", "spear", "hammer", "shovel", "pickaxe", "crowbar", "shuriken",
                "grenade_launcher", "mace", "trident", "scythe", "boomerang", "slingshot", "nunchaku", "minigun"],
    "Ammo": ["ammo", "ammo_pistol", "ammo_rifle", "ammo_shotgun", "ammo_sniper", "magazine", "arrows_quiver"],
    "Throwables": ["grenade", "smoke", "flashbang", "molotov", "decoy", "c4", "mine", "claymore", "dynamite",
                   "bear_trap"],
    "Gear": ["armor", "helmet", "vest", "backpack", "gas_mask", "night_vision", "binoculars", "scope", "radio",
             "compass", "map", "gps", "parachute", "rope", "toolbox", "wrench", "lockpick", "key", "keycard",
             "battery", "flashlight_on", "flashlight_off", "lantern", "flare", "campfire", "boots", "headset",
             "watch", "phone", "laptop", "camera", "drone", "handcuffs", "padlock", "ladder", "briefcase", "torch",
             "megaphone", "whistle", "anchor", "chain", "screwdriver", "saw", "pliers", "barrel"],
    "Survival": ["food", "water", "canned_food", "meat", "apple", "coffee", "tent", "fuel", "matches", "fish",
                 "bread", "mushroom", "egg", "carrot", "bone", "wood", "cheese", "pot", "fishing_rod", "banana",
                 "pizza", "burger"],
    "Misc": ["coin", "cash", "gem", "trophy", "crate", "skull", "eye", "shield", "lightning", "heart", "star",
             "crown", "flag", "bomb", "bell", "gift", "dice", "book", "cog", "potion", "medal", "dog_tag", "clock",
             "envelope", "ticket", "lightbulb", "music_note", "target", "rocket", "paw", "footprints", "chest"],
    "Powers": ["fist", "rewind", "ghost", "teleport", "speed", "hourglass", "wings", "jump", "clone", "eye_closed",
               "snail", "stun"],
    "Elements": ["fire", "snowflake", "drop", "sun", "moon", "leaf", "wind", "magnet", "explosion", "vortex",
                 "cloud", "rain", "wave", "tree", "mountain"],
    "Abilities": ["web", "footstep_mute", "stab", "pin", "swap", "crosshair_warp", "turtle_shell", "muscle",
                  "heal_up", "drumstick", "fangs", "double_axe", "bullet_line", "magazine_infinite", "cat_eye",
                  "gun_drop", "grenade_arc", "grenade_cluster", "grenade_cycle", "toxic_cloud", "x_ray", "radar",
                  "eagle", "grenade_camera", "rotate_360"],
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
    body = "".join(f'<path fill="#FFFFFF" d="{plain(d)}"/>\n' for d in paths(icon))
    return ('<?xml version="1.0" encoding="utf-8"?>\n'
            '<svg version="1.1" xmlns="http://www.w3.org/2000/svg" x="0px" y="0px" width="64px" height="64px" '
            f'viewBox="0 0 64 64">\n{body}</svg>\n')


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
