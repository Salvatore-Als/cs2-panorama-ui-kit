"""
Writes the LADDERS block of uikit_compass.css: hd-N (the strip under the caret) and rel-N / edge-l / edge-r (pins).

    python tools/compass_css.py

The look is hand-written in the stylesheet; the sizes the ladders depend on are here, and must match it.
CompassChannel writes the classes: hd-N = heading 2.5*N-90 (N of 0..216), rel-N = 2.5*N-90 degrees from the caret
(N of 0..72).
"""

from __future__ import annotations

from pathlib import Path

TARGET = Path(__file__).resolve().parent.parent / "workshop" / "panorama" / "styles" / "custom_game" / "uikit_compass.css"
BEGIN = "/* LADDERS:BEGIN */"
END = "/* LADDERS:END */"

VIEW = 432
"""Viewport width, px (.compass-view, .compass-frame, .compass-pins)."""
PX_PER_DEGREE = 2.4
CELL_DEGREES = 5
"""One .compass-cell per 5 degrees: 12px."""
FIRST = -180
"""Heading of the strip's first cell (tools/uikit/layouts/builders.py, compass)."""
STEP = 2.5
"""Degrees per class: CompassChannel.StepDegrees."""
HEADINGS = 216
PINS = 72
PIN_WIDTH = 40
EDGE_INSET = 6
"""A pin at an edge: its centre this far in from the viewport's edge, plus half its width."""


def ladders() -> str:
    cell = CELL_DEGREES * PX_PER_DEGREE
    centre = VIEW / 2
    out = [
        BEGIN,
        "/* Written by tools/compass_css.py. Do not edit. */",
        "",
        f"/* Heading: hd-N = {STEP:g}*N-90 degrees under the caret ({STEP:g} degrees a step, for a smooth turn). */",
    ]
    for n in range(HEADINGS + 1):
        heading = STEP * n - 90
        x = centre - (heading - FIRST) * PX_PER_DEGREE - cell / 2
        out.append(f".compass-strip.hd-{n} {{ transform: translateX( {round(x)}px ); }}")
    out += ["", f"/* Pin heading from the caret: rel-N = {STEP:g}*N-90 degrees. */"]
    for n in range(PINS + 1):
        x = centre + (STEP * n - 90) * PX_PER_DEGREE - PIN_WIDTH / 2
        out.append(f".compass-pin.rel-{n} {{ transform: translateX( {round(x)}px ); }}")
    out += [
        "",
        f".compass-pin.edge-l {{ transform: translateX( {-PIN_WIDTH // 2 + EDGE_INSET}px ); }}",
        f".compass-pin.edge-r {{ transform: translateX( {VIEW - PIN_WIDTH // 2 - EDGE_INSET}px ); }}",
        END,
    ]
    return "\n".join(out)


def main() -> None:
    css = TARGET.read_text(encoding="utf-8")
    start, end = css.index(BEGIN), css.index(END) + len(END)
    TARGET.write_text(css[:start] + ladders() + css[end:], encoding="utf-8")
    print(f"wrote {TARGET}")


if __name__ == "__main__":
    main()
