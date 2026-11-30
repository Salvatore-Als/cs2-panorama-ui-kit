"""
Duration classes for bars the client runs by itself, written into the stylesheets that have them.

A server can only toggle classes (PanoramaManager has no style setter), so a timed bar's duration is a class:
``ds-N`` is N tenths of a second (``ds-73`` = 7.3s), from 0.1s to 60s. The kit snaps a duration to the nearest
tenth. The block sits between markers in each stylesheet and is rewritten here, never by hand:

    python -m uikit durations
"""

from __future__ import annotations

from pathlib import Path

from uikit.paths import STYLES_DIR

BEGIN = "/* TIMED:BEGIN */"
END = "/* TIMED:END */"

MAX_TENTHS = 600
"""ds-1 .. ds-600: 0.1s to 60s. HintLayout / StatusLayout.MaxTimedSeconds must match."""

SHEETS: dict[str, str] = {
    "uikit_hint.css": "hint-fill",
    "uikit_status.css": "status-fill",
}
"""Stylesheet -> class of its bar fill."""


def block(fill: str) -> str:
    lines = [BEGIN, "/* Written by `python -m uikit durations`. Do not edit. */"]
    for tenths in range(1, MAX_TENTHS + 1):
        lines.append(f".{fill}.timed.ds-{tenths} {{ transition-duration: {tenths / 10:.1f}s; }}")
    lines.append(END)
    return "\n".join(lines)


def write(styles_dir: Path = STYLES_DIR) -> list[Path]:
    """Rewrites the block of every sheet in SHEETS. A sheet without the markers is an error: add them first."""
    written = []
    for name, fill in SHEETS.items():
        path = styles_dir / name
        css = path.read_text(encoding="utf-8")
        if BEGIN not in css or END not in css:
            raise ValueError(f"{name}: no {BEGIN} / {END} markers")
        start, end = css.index(BEGIN), css.index(END) + len(END)
        path.write_text(css[:start] + block(fill) + css[end:], encoding="utf-8")
        written.append(path)
    return written
