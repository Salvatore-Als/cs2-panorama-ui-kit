"""
Writes the key pictograms of the action component and the KEYS block of uikit_action.css.

    python3 tools/action_keys.py

A keycap in the action layout is drawn in two parts:

- the frame is CSS (the cap-* classes of uikit_action.css: border, radius, background), so it never
  depends on a picture loading;
- what is on the cap is either a Label (ac_<p>_<n>_glyph: E, 4, F5, Ctrl, Esc, Num 7...) or, for a key
  that has no text, a pictogram: an SVG on ac_<p>_<n>_icon, set by the class key-<name>.

Text inside an SVG does not survive Panorama's SVG compiler reliably, and a font baked into paths would
be one more thing to keep in step with the Label's font. So letters, digits, F-keys and word keys are
Labels, and only these keys have a picture: mouse buttons and wheel, arrows, Space, Enter, Shift,
Backspace, Tab (and the numpad Enter, which reuses Enter).

Pictograms are white, filled paths only (no stroke, no text), tinted with wash-color like the kit's
other icons. They go to panorama/images/custom_game/uikit/keys/<name>.svg, compiled by Workshop Tools to
<name>.vsvg_c. Never edit the block or the pictures by hand: edit KEYS below and run this. The names
must match ActionKeys in src/PanoramaUiKit.Shared/Action/ActionKeys.cs.
"""

from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PICTURES = ROOT / "workshop" / "panorama" / "images" / "custom_game" / "uikit" / "keys"
STYLESHEET = ROOT / "workshop" / "panorama" / "styles" / "custom_game" / "uikit_action.css"
URL = "s2r://panorama/images/custom_game/uikit/keys"
BEGIN, END = "/* KEYS:BEGIN */", "/* KEYS:END */"
WHITE = "#ffffff"


# Shapes ---------------------------------------------------------------------------------------------

def rrect(x: float, y: float, w: float, h: float, r: float) -> str:
    """Rounded rectangle, clockwise."""
    r = min(r, w / 2, h / 2)
    return (
        f"M{x + r} {y} H{x + w - r} A{r} {r} 0 0 1 {x + w} {y + r} V{y + h - r} "
        f"A{r} {r} 0 0 1 {x + w - r} {y + h} H{x + r} A{r} {r} 0 0 1 {x} {y + h - r} "
        f"V{y + r} A{r} {r} 0 0 1 {x + r} {y} Z"
    )


def svg(paths: list[str], width: int = 64, height: int = 64) -> str:
    body = "\n".join(f'\t<path fill="{WHITE}" fill-rule="evenodd" d="{d}" />' for d in paths)
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" '
        f'viewBox="0 0 {width} {height}">\n{body}\n</svg>\n'
    )


def mouse(x: float, y: float, w: float, h: float) -> dict[str, str]:
    """A mouse seen from above: its outline, the button split, and each part on its own to fill."""
    t = 4.0  # outline thickness
    r = w / 2
    ix, iy, iw, ih = x + t, y + t, w - 2 * t, h - 2 * t
    split = y + h * 0.48  # where the buttons end
    mid = x + w / 2
    outline = rrect(x, y, w, h, r) + " " + rrect(ix, iy, iw, ih, r - t)
    divider = f"M{mid - 1.5} {iy} H{mid + 1.5} V{split} H{mid - 1.5} Z"
    seam = f"M{ix} {split - 1.5} H{ix + iw} V{split + 1.5} H{ix} Z"
    gap = 2.0
    ir = r - t
    left = (
        f"M{ix + gap} {split - gap} V{iy + ir} A{ir - gap} {ir - gap} 0 0 1 {mid - gap} {iy + gap} "
        f"V{split - gap} Z"
    )
    right = (
        f"M{mid + gap} {iy + gap} A{ir - gap} {ir - gap} 0 0 1 {ix + iw - gap} {iy + ir} "
        f"V{split - gap} H{mid + gap} Z"
    )
    wheel = rrect(mid - 3.5, iy + 4, 7, (split - iy) - 8, 3.5)
    return {"outline": outline, "divider": divider, "seam": seam, "left": left, "right": right, "wheel": wheel}


def mouse_button(which: str) -> str:
    m = mouse(14, 4, 36, 56)
    parts = [m["outline"], m["divider"], m["seam"]]
    if which == "left":
        parts.append(m["left"])
    elif which == "right":
        parts.append(m["right"])
    elif which == "wheel":
        # The wheel filled, the divider gives way to it.
        parts = [m["outline"], m["seam"], m["wheel"]]
    return svg(parts)


def mouse_side(upper: bool) -> str:
    """Mouse 4 (back, the lower side button) or Mouse 5 (forward, the upper one), on the left flank."""
    m = mouse(20, 4, 36, 56)
    parts = [m["outline"], m["divider"], m["seam"]]
    parts.append(rrect(7, 18 if upper else 34, 10, 12, 3))
    return svg(parts)


def wheel(up: bool) -> str:
    """The mouse with its wheel filled and an arrow beside it."""
    m = mouse(6, 6, 32, 52)
    parts = [m["outline"], m["seam"], m["wheel"]]
    if up:
        parts.append("M50 8 L62 24 H54 V40 H46 V24 H38 Z")
    else:
        parts.append("M50 56 L62 40 H54 V24 H46 V40 H38 Z")
    return svg(parts)


def arrow(direction: str) -> str:
    up = "M32 8 L54 32 H39 V56 H25 V32 H10 Z"
    paths = {
        "up": up,
        "down": "M32 56 L54 32 H39 V8 H25 V32 H10 Z",
        "left": "M8 32 L32 10 V25 H56 V39 H32 V54 Z",
        "right": "M56 32 L32 10 V25 H8 V39 H32 V54 Z",
    }
    return svg([paths[direction]])


SHIFT = svg([
    "M32 6 L60 36 H45 V58 H19 V36 H4 Z "
    "M32 16 L49 31 H39 V52 H25 V31 H15 Z"
])
ENTER = svg(["M44 8 H54 V42 H26 V54 L6 37 L26 20 V32 H44 Z"])
def cross(cx: float, cy: float, arm: float, half: float) -> str:
    """An X centred on (cx, cy): two bars of half-width ``half`` reaching ``arm`` from the centre."""
    a, h = arm, half
    pts = [
        (cx - a, cy - a + h), (cx - a + h, cy - a), (cx, cy - h), (cx + a - h, cy - a), (cx + a, cy - a + h),
        (cx + h, cy), (cx + a, cy + a - h), (cx + a - h, cy + a), (cx, cy + h), (cx - a + h, cy + a),
        (cx - a, cy + a - h), (cx - h, cy),
    ]
    return "M" + " L".join(f"{x:g} {y:g}" for x, y in pts) + " Z"


BACKSPACE = svg([
    "M22 12 H60 V52 H22 L4 32 Z "
    "M25 18 L12 32 L25 46 H54 V18 Z",
    cross(38, 32, 9, 3),
])
TAB = svg([
    "M4 27 H36 V14 L54 32 L36 50 V37 H4 Z",
    "M54 12 H61 V52 H54 Z",
])
SPACE = svg(["M6 6 H14 V22 H82 V6 H90 V30 H6 Z"], width=96, height=36)


KEYS: dict[str, str] = {
    "mouse1": mouse_button("left"),
    "mouse2": mouse_button("right"),
    "mouse3": mouse_button("wheel"),
    "mouse4": mouse_side(upper=False),
    "mouse5": mouse_side(upper=True),
    "mwheelup": wheel(up=True),
    "mwheeldown": wheel(up=False),
    "up": arrow("up"),
    "down": arrow("down"),
    "left": arrow("left"),
    "right": arrow("right"),
    "space": SPACE,
    "enter": ENTER,
    "shift": SHIFT,
    "backspace": BACKSPACE,
    "tab": TAB,
}
"""Key name (class key-<name>) -> picture. The file is <name>.svg."""

ALIASES: dict[str, str] = {
    "kpenter": "enter",
}
"""Keys drawn with another key's picture: name -> picture name."""


def css_block() -> str:
    lines = [BEGIN, "/* GENERATED by tools/action_keys.py - edit KEYS there, not here. */", ""]
    for name in [*KEYS, *ALIASES]:
        picture = ALIASES.get(name, name)
        lines.append(f".action-icon.key-{name} {{")
        lines.append(f'    background-image: url( "{URL}/{picture}.vsvg" );')
        lines.append("}")
        lines.append("")
    lines.append(END)
    return "\n".join(lines)


def main() -> None:
    PICTURES.mkdir(parents=True, exist_ok=True)
    for name, picture in KEYS.items():
        (PICTURES / f"{name}.svg").write_text(picture, encoding="utf-8")

    text = STYLESHEET.read_text(encoding="utf-8")
    start, end = text.index(BEGIN), text.index(END) + len(END)
    STYLESHEET.write_text(text[:start] + css_block() + text[end:], encoding="utf-8")
    print(f"action_keys: {len(KEYS)} picture(s) in {PICTURES.relative_to(ROOT)}, "
          f"{len(KEYS) + len(ALIASES)} rule(s) in {STYLESHEET.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
