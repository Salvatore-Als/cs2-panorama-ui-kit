"""
Writes the overlay effects: the EFFECTS block of uikit_overlay.css and the textures they use.

    python tools/overlay_fx.py

Writes uikit_overlay_fx.css (its own stylesheet, so the overlay does not depend on it) and the textures.

An effect is a full-screen look (frozen, burning, poisoned...) drawn by the overlay layout's one effect panel, ov_fx:
the kit puts fx-<name> on it (IOverlayService.Show), the stylesheet does the rest. ov_fx holds a fixed pool -
LAYERS full-screen panels, PARTICLES small ones, a title and a text label - and each effect styles the part of the
pool it uses; everything else stays collapsed.

The effects were picked from the overlay lab page (one HTML proposal each); this file is their Panorama translation:
gradients as gradient( radial | linear ), inner glows as box-shadow inset, tints as a colour panel with
-s2-mix-blend-mode, blur as world-blur, patterns as SVG textures (written to images/custom_game/uikit/overlay/fx/,
compiled to .vsvg_c by Workshop Tools). Never edit the block or the textures by hand: edit EFFECTS below, run this.

Sizes assume Panorama's 1920 x 1080 reference: 1 cqw of the lab page = 19.2px.
"""

from __future__ import annotations

import math
import random
from dataclasses import dataclass, field, replace
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "workshop" / "panorama"
STYLESHEET = ROOT / "styles" / "custom_game" / "uikit_overlay_fx.css"
"""Its own stylesheet, included after uikit_overlay.css: a rule Panorama refuses here cannot take the overlay down with it."""
BASE = ROOT / "styles" / "custom_game" / "uikit_overlay.css"
TEXTURES = ROOT / "images" / "custom_game" / "uikit" / "overlay" / "fx"
TEXTURE_URL = "s2r://panorama/images/custom_game/uikit/overlay/fx"
CSHARP = Path(__file__).resolve().parent.parent / "src" / "PanoramaUiKit.Shared" / "Overlays" / "OverlayEffects.cs"

LAYERS = 8
PARTICLES = 40
INTENSITY = 0.9
W, H = 1920, 1080
CQW = W / 100
BEGIN, END = "/* EFFECTS:BEGIN */", "/* EFFECTS:END */"


def clear(c: str) -> str:
    return c[:7] + "00"


def ascii_only(text: str) -> str:
    import unicodedata
    return unicodedata.normalize("NFKD", text).encode("ascii", "ignore").decode("ascii")


def num(v: float) -> str:
    return f"{v:.3f}".rstrip("0").rstrip(".")


# Layers ---------------------------------------------------------------------------------------------

@dataclass
class Layer:
    css: list[str]
    opacity: float = 1.0
    anim: tuple | None = None

    def a(self, name: str, dur: float, timing: str = "ease-in-out", delay: float = 0.0) -> "Layer":
        return replace(self, anim=(name, dur, timing, delay))


@dataclass
class Particles:
    n: int
    color: str
    size: float
    anim: str
    dur: float
    area: str = "all"
    sx: float | None = None


@dataclass
class Title:
    css: list[str]
    anim: tuple | None = None


@dataclass
class Effect:
    name: str
    doc: str
    layers: list = field(default_factory=list)


def radial(c: str, a: float = 35, b: float = 100, at=(50, 50)) -> Layer:
    """Clear in the middle, colour at the edges: a vignette."""
    return Layer([f"background-color: gradient( radial, {at[0]}% {at[1]}%, 0% 0%, 71% 71%, from( {clear(c)} ), "
                  f"color-stop( {num(a / 100)}, {clear(c)} ), to( {c} ) );"])


def spot(c: str, stop: float = 30, at=(50, 50), rx: float = 71, ry: float = 71) -> Layer:
    """Colour in the middle, clear at the edges."""
    return Layer([f"background-color: gradient( radial, {at[0]}% {at[1]}%, 0% 0%, {rx}% {ry}%, from( {c} ), "
                  f"color-stop( {num(stop / 100)}, {clear(c)} ), to( {clear(c)} ) );"])


SIDES = {"to top": ("0% 100%", "0% 0%"), "to bottom": ("0% 0%", "0% 100%"), "to right": ("0% 0%", "100% 0%"), "to left": ("100% 0%", "0% 0%")}


def edge(direction: str, c: str, stop: float = 35) -> Layer:
    start, end = SIDES[direction]
    return Layer([f"background-color: gradient( linear, {start}, {end}, from( {c} ), color-stop( {num(stop / 100)}, {clear(c)} ), to( {clear(c)} ) );"])


def inset(c: str, blur: float = 6, spread: float = 1) -> Layer:
    return Layer([f"box-shadow: inset {c} 0px 0px {round(blur * CQW)}px {round(spread * CQW)}px;"])


def fill(c: str, blend: str = "normal", o: float = 1) -> Layer:
    css = [f"background-color: {c};"]
    if blend != "normal":
        css.append(f"-s2-mix-blend-mode: {blend};")
    return Layer(css, o)


def blur(cqw: float) -> Layer:
    std = min(10, round(cqw * 20))
    return Layer([f"world-blur: gaussian( {std}.0 );"])


def texture(name: str, o: float = 1) -> Layer:
    # wash-color in the texture's own colour: no change in game, and the preview (which tints the kit's SVGs) gets it right.
    wash = TEXTURE_SPECS[name][1]
    return Layer([f'background-image: url( "{TEXTURE_URL}/{name}.vsvg" );', "background-size: 100% 100%;", "background-repeat: no-repeat;",
                  f"wash-color: {wash};"], o)


def corners(c: str, r: float = 40) -> list[Layer]:
    diag = math.hypot(W, H)
    rx, ry = round(r / 100 * diag / W * 100), round(r / 100 * diag / H * 100)
    return [Layer([f"background-color: gradient( radial, {x}% {y}%, 0% 0%, {rx}% {ry}%, from( {c} ), to( {clear(c)} ) );"])
            for x, y in ((0, 0), (100, 0), (0, 100), (100, 100))]


# Textures (SVG, 1920 x 1080 viewBox stretched over the screen) ---------------------------------------

def svg(body: str) -> str:
    return f"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 160 90' preserveAspectRatio='none'>{body}</svg>\n"


def tex_scan(_: random.Random, c: str) -> str:
    return svg("".join(f"<rect x='0' y='{y * .9:.1f}' width='160' height='.25' fill='{c}'/>" for y in range(100)))


def tex_noise(r: random.Random, c: str, n: int = 500) -> str:
    return svg("".join(f"<rect x='{r.random() * 160:.1f}' y='{r.random() * 90:.1f}' width='.6' height='.6' fill='{c}' fill-opacity='{r.random() * .9:.2f}'/>" for _ in range(n)))


def tex_ecg(_: random.Random, c: str) -> str:
    """A heart monitor's trace, low in the middle: flat, a beat, flat. The 160 x 90 box keeps the screen's ratio."""
    y = 80
    beat = [(0, 0), (3, 0), (4.5, -1.2), (6, 0), (7.5, 0), (8.3, 1.4), (9.6, -9), (11, 5), (12, 0), (14, 0), (16, -2.2), (18.5, 0), (21, 0)]
    pts = [(56, y)] + [(70 + dx, y + dy) for dx, dy in beat] + [(104, y)]
    d = "M" + " L".join(f"{x:.1f} {yy:.1f}" for x, yy in pts)
    return svg(f"<path d='{d}' fill='none' stroke='{c}' stroke-opacity='.35' stroke-width='1.6' stroke-linejoin='round'/>"
               f"<path d='{d}' fill='none' stroke='{c}' stroke-width='.45' stroke-linejoin='round'/>")


def tex_claws(_: random.Random, c: str) -> str:
    """Three claw marks across the right of the screen, thin at both ends."""
    marks = ""
    for i in range(3):
        x0, y0 = 118 + i * 7, 14 + i * 3
        x1, y1 = x0 + 16, y0 + 52
        mx, my = (x0 + x1) / 2 + 3.5, (y0 + y1) / 2
        marks += (f"<path d='M{x0:.1f} {y0:.1f} Q{mx + 1.4:.1f} {my:.1f} {x1:.1f} {y1:.1f} Q{mx - 1.4:.1f} {my:.1f} {x0:.1f} {y0:.1f} Z' "
                  f"fill='{c}' fill-opacity='.85'/>")
    return svg(marks)


def tex_bolts(r: random.Random, c: str) -> str:
    """Jagged sparks reaching in from the four edges."""
    d = ""
    for x, y, dx, dy in ((0, 20, 1, .3), (0, 66, 1, -.2), (160, 30, -1, .2), (160, 74, -1, -.3), (44, 0, .2, 1), (118, 90, -.2, -1)):
        d += f"M{x} {y}"
        for _ in range(6):
            x += dx * (3 + r.random() * 3) + (r.random() - .5) * 3 * abs(dy)
            y += dy * (3 + r.random() * 3) + (r.random() - .5) * 3 * abs(dx)
            d += f" L{x:.1f} {y:.1f}"
    return svg(f"<path d='{d}' fill='none' stroke='{c}' stroke-opacity='.35' stroke-width='1.4' stroke-linejoin='round'/>"
               f"<path d='{d}' fill='none' stroke='#ffffff' stroke-width='.35' stroke-linejoin='round'/>")


TEXTURE_KINDS = {"scan": tex_scan, "noise": tex_noise, "ecg": tex_ecg, "claws": tex_claws, "bolts": tex_bolts}

TEXTURE_SPECS = {
    "scan_green": ("scan", "#2bff6a"), "noise_red": ("noise", "#ff3b2b"), "ecg_red": ("ecg", "#ff3b3b"),
    "claws_red": ("claws", "#b3001b"), "bolts_blue": ("bolts", "#7fd8ff"),
}


# The effects ------------------------------------------------------------------------------------------

def title(color: str, glow: str, anim: tuple | None = None, size: int = 144, top: int | None = None) -> Title:
    css = [f"color: {color};", f"font-size: {size}px;", f"text-shadow: 0px 0px 24px 2.0 {glow};"]
    if top is not None:
        css += ["vertical-align: top;", f"margin-top: {top}px;"]
    return Title(css, anim)


EFFECTS: list[Effect] = [
    # An effect is a layer on top of the view, never a filter on it: no darkening, no multiply. Each one is a glow in the
    # state's colour coming in from the edges (the middle stays clear) and one thing of its own (frost, embers, a heart
    # monitor's trace...), with at most a slow animation or two.
    Effect("freeze", "Gelé : givre blanc-bleu qui entre par les bords et les coins, paillettes de glace qui scintillent.",
           [radial("#cfeaffcc", 45).a("soft", 4), *corners("#ffffff99", 24), inset("#e8f7ffb3", 2.5, .2),
            Particles(16, "#ffffff", .25, "twinkle", 2.6)]),
    Effect("burn", "En feu : chaleur orange qui monte du bas, bords qui vacillent, braises.",
           [edge("to top", "#ff4d00cc", 30).a("soft", 1.4), radial("#ff5a1480", 50).a("soft", 1.9, "ease-in-out", .5),
            inset("#ff7a1a80", 2.5, .2), Particles(16, "#ffb347", .3, "spark", 2.6, area="bottom")]),
    Effect("poison", "Empoisonné : lueur vert acide sur les bords qui pulse lentement, bulles qui montent.",
           [radial("#5be01fb3", 45).a("soft", 2.4), inset("#9dff5c66", 2.5, .2), Particles(14, "#b6ff7a", .3, "rise", 5)]),
    Effect("zombie", "Zombie : lueur verdâtre sur les bords, griffures rouges à droite, battement rouge lent.",
           [radial("#7fae3a99", 48), radial("#c0101066", 55).a("throb", 1.8), texture("claws_red", .85)]),
    Effect("hurt", "Blessé : lueur rouge sur les bords et liseré qui battent comme un cœur.",
           [radial("#e0101ccc", 45).a("throb", 1.1), inset("#ff1a1a8c", 2.5, .2).a("throb", 1.1)]),
    Effect("zone", "Hors zone, tempête radioactive : poussière rouge chassée par le vent sur tout l'écran, grésillement rouge.",
           [texture("noise_red", .45).a("flicker", .3, "linear"), Particles(40, "#ff4a3a", .35, "storm", 1.8)]),
    Effect("shock", "Électrocuté : arcs électriques qui partent des bords, liseré bleu qui grésille, flashs brefs.",
           [radial("#4fb8ff80", 50), texture("bolts_blue").a("bolt", 1.4, "linear"), inset("#6fd3ffcc", 2.5, .25).a("flicker", .4, "linear"),
            fill("#dff4ff", "normal", .35).a("bolt", 1.4, "linear")]),
    Effect("flashbang", "Aveuglé : écran blanc qui s'efface en 3 s. Un cycle de 30 s : au-delà, le flash revient.",
           [fill("#ffffff", "normal", 1).a("blind", 30, "ease-out")]),
    Effect("stun", "Sonné : éclair blanc bref, puis voile blanc qui palpite et monde flou.",
           [blur(.15), fill("#ffffff", "normal", .9).a("blind", 30, "ease-out"), fill("#ffffff", "normal", .18).a("soft", 1.2)]),
    Effect("knocked", "À terre : moniteur cardiaque en bas au centre, le tracé passe à chaque battement ; lueur rouge qui bat.",
           [radial("#c0101080", 50).a("throb", 1.6), texture("ecg_red", .25), texture("ecg_red").a("sweep", 1.6, "linear")]),
    Effect("heal", "Soin : halo vert doux qui respire, particules qui montent.",
           [radial("#2ecc71a6", 42).a("soft", 2), inset("#7dffb059", 2.5, .2), Particles(14, "#7dffb0", .3, "rise", 3.2)]),
    Effect("shield", "Bouclier : liseré bleu net et lueur bleue sur les bords.",
           [radial("#1f6fff80", 48).a("soft", 2.6), inset("#5aa2ffcc", 2, .2)]),
    Effect("adrenaline", "Adrénaline : liseré doré qui bat vite, chaleur sur les bords.",
           [radial("#ffb80066", 50), inset("#ffd60acc", 2.5, .25).a("throb", .7)]),
    Effect("smoke", "Fumée : voile gris clair, nappes plus denses qui gonflent lentement.",
           [fill("#c3c9cc", "normal", .4).a("soft", 4), spot("#d0d5d8cc", 45, (25, 70), 60, 80).a("breathe", 6),
            spot("#c3c9cccc", 45, (78, 35), 55, 75).a("breathe", 7, "ease-in-out", 2)]),
    Effect("nightvision", "Vision nocturne : monde éclairci en vert, lignes fines, lueur verte sur les bords.",
           [fill("#1f7a1f", "additive", .55), texture("scan_green", .12), radial("#2bff6a66", 50)]),
    # Custom: a full-screen picture your addon ships (a logo, a splash), nothing to change in the kit.
    *(Effect(f"custom{n}", f"Effet perso {n} : l'image panorama/images/custom_game/uikit/overlay/custom/custom_{n}.png (1920 x 1080, transparente "
             f"autour de ce qu'elle montre) + custom_{n}_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.",
             [Layer([f'background-image: url( "s2r://panorama/images/custom_game/uikit/overlay/custom/custom_{n}_png.vtex" );',
                     "background-size: 100% 100%;", "background-repeat: no-repeat;"], 1 / INTENSITY)]) for n in range(1, 9)),
    # Check: one plain cyan screen from this stylesheet (its twin debug1 is in uikit_overlay.css).
    Effect("debug2", "Témoin : écran cyan uni, écrit dans uikit_overlay_fx.css. S'il ne s'affiche pas mais que debug1 oui, cette feuille ne charge pas.",
           [Layer(["background-color: #00e5ff;"], .5)]),
]


# Keyframes: opacity ones are written for the layer's own opacity, so one name per (animation, opacity). -----

OPACITY = {
    "pulse": [((0, 100), .45), ((50,), 1)],
    "soft": [((0, 100), .7), ((50,), 1)],
    "blind": [((0, 3), 1), ((12, 100), 0)],
    "throb": [((0, 45, 100), .35), ((9,), 1), ((18,), .55), ((27,), .95)],
    "flicker": [((0, 51, 100), 1), ((12,), .45), ((22,), .9), ((37,), .55), ((66,), .35), ((81,), .85)],
    "flash": [((0,), 1), ((22, 100), 0)],
    "bolt": [((0, 5, 9, 13, 100), 0), ((2, 7, 11), 1)],
    "tick": [((0,), 1), ((35, 100), .15)],
}

TRANSFORM = {
    "breathe": [((0, 100), "scale3d( 1, 1, 1 )"), ((50,), "scale3d( 1.09, 1.09, 1 )")],
}


def letters(n: int) -> str:
    """A number as letters for an animation name: Panorama names are kept to plain words (90 -> 'jA')."""
    digits = "ABCDEFGHIJ"
    return "".join(digits[int(d)] for d in str(n))


class Keyframes:
    def __init__(self) -> None:
        self.rules: dict[str, str] = {}

    def add(self, name: str, steps: list[tuple[tuple, str]]) -> str:
        if name not in self.rules:
            # One block per step: Panorama refuses "0%, 100% { }" (Invalid keyframe selector).
            ordered = sorted(((p, css) for at, css in steps for p in at), key=lambda step: step[0])
            body = "\n".join(f"    {p}% {{ {css} }}" for p, css in ordered)
            self.rules[name] = f"@keyframes '{name}' {{\n{body}\n}}"
        return name

    def layer(self, anim: str, opacity: float) -> str:
        if anim in OPACITY:
            o = round(opacity * 100)
            return self.add(f"fx{anim}{letters(o)}", [(at, f"opacity: {num(opacity * f)};") for at, f in OPACITY[anim]])
        if anim == "sweep":
            # The trace sits between 35% and 65% of the width (tex_ecg): uncover it left to right, then let it fade.
            o = round(opacity * 100)
            return self.add(f"fxsweep{letters(o)}", [((0,), f"clip: rect( 0%, 35%, 100%, 0% ); opacity: {num(opacity)};"),
                                                     ((60,), f"clip: rect( 0%, 65%, 100%, 0% ); opacity: {num(opacity)};"),
                                                     ((100,), "clip: rect( 0%, 65%, 100%, 0% ); opacity: 0;")])
        return self.add(f"fx{anim}", [(at, f"transform: {css};") for at, css in TRANSFORM[anim]])

    def particle(self, anim: str, opacity: float, sx: int) -> str:
        o, op = round(opacity * 100), num(opacity)
        name = f"fxp{anim}{letters(o)}{'left' if sx < 0 else 'right' if sx > 0 else 'mid'}{letters(abs(sx))}"
        if anim == "rise":
            return self.add(name, [((0,), "transform: translate3d( 0px, 0px, 0px ); opacity: 0;"), ((15,), f"opacity: {op};"), ((100,), "transform: translate3d( 0px, -1140px, 0px ); opacity: 0;")])
        if anim == "fall":
            return self.add(name, [((0,), "transform: translate3d( 0px, -130px, 0px ); opacity: 0;"), ((10,), f"opacity: {op};"),
                                   ((100,), f"transform: translate3d( {sx}px, 1170px, 0px ); opacity: {num(opacity * .6)};")])
        if anim == "spark":
            return self.add(name, [((0,), f"transform: translate3d( 0px, 0px, 0px ); opacity: {op};"), ((100,), f"transform: translate3d( {sx}px, -370px, 0px ); opacity: 0;")])
        if anim == "storm":
            return self.add(name, [((0,), "transform: translate3d( -200px, 0px, 0px ); opacity: 0;"), ((20, 80), f"opacity: {op};"),
                                   ((100,), "transform: translate3d( 700px, 90px, 0px ); opacity: 0;")])
        if anim == "floaty":
            return self.add(name, [((0, 100), f"transform: translate3d( 0px, 0px, 0px ); opacity: {op};"), ((50,), f"transform: translate3d( {sx}px, -54px, 0px ); opacity: {op};")])
        if anim == "twinkle":
            return self.add(name, [((0, 100), "transform: scale3d( 0.3, 0.3, 1 ); opacity: 0;"), ((50,), f"transform: scale3d( 1, 1, 1 ); opacity: {op};")])
        raise ValueError(anim)


def animation(name: str, dur: float, timing: str, delay: float) -> list[str]:
    css = [f"animation-name: {name};", f"animation-duration: {num(dur)}s;", f"animation-timing-function: {timing};", "animation-iteration-count: infinite;"]
    if delay:
        # Positive only: a negative delay is not used anywhere in Panorama's own stylesheets.
        css.append(f"animation-delay: {num(abs(delay))}s;")
    return css


def render(effects: list[Effect]) -> str:
    kf = Keyframes()
    out = [BEGIN, "/* Written by tools/overlay_fx.py. Do not edit: edit EFFECTS there and run it. */", ""]
    for fx in effects:
        sel = f".ov-fx.fx-{fx.name}"
        # Plain ASCII in the stylesheet: the docs are French, the compiler gets no accents.
        out.append(f"/* {fx.name}: {ascii_only(fx.doc)} */")
        n = 0
        for part in fx.layers:
            if isinstance(part, Layer):
                if n >= LAYERS:
                    raise SystemExit(f"{fx.name}: more than {LAYERS} layers")
                opacity = part.opacity * INTENSITY
                css = ["visibility: visible;", *part.css, f"opacity: {num(opacity)};"]
                if part.anim:
                    name, dur, timing, delay = part.anim
                    css += animation(kf.layer(name, opacity), dur, timing, delay)
                out.append(f"{sel} .ov-fx-l{n} {{ {' '.join(css)} }}")
                n += 1
            elif isinstance(part, Particles):
                r = random.Random(fx.name)
                opacity = INTENSITY
                for i in range(min(part.n, PARTICLES)):
                    x = r.random() * 100
                    y = (70 + r.random() * 30 if part.area == "bottom" else -5 + r.random() * 10 if part.anim == "fall"
                         else 75 + r.random() * 30 if part.anim == "rise" else r.random() * 100)
                    size = round(part.size * (.6 + r.random() * .8) * CQW)
                    dur = part.dur * (.7 + r.random() * .6)
                    sx = round(part.sx * CQW) if part.sx is not None else (-96, 0, 96)[i % 3]
                    css = ["visibility: visible;", f"x: {round(x / 100 * W)}px;", f"y: {round(y / 100 * H)}px;", f"width: {size}px;", f"height: {size}px;",
                           f"border-radius: {size}px;", f"background-color: {part.color};"]
                    if part.size > 2:
                        css.append(f"blur: gaussian( {min(10, round(size * .1))}.0 );")
                    css += animation(kf.particle(part.anim, opacity, sx), dur, "linear", round(r.random() * dur, 2))
                    out.append(f"{sel} .ov-fx-p.p{i} {{ {' '.join(css)} }}")
            elif isinstance(part, Title):
                css = list(part.css)
                if part.anim:
                    name, dur, timing, delay = part.anim
                    css += animation(kf.layer(name, 1), dur, timing, delay)
                out.append(f"{sel} .ov-fx-title {{ {' '.join(css)} }}")
        out.append("")
    out += list(kf.rules.values())
    out.append(END)
    return "\n".join(out)


def pascal(name: str) -> str:
    head = name.rstrip("0123456789")
    return head[:1].upper() + head[1:] + name[len(head):]


def csharp(effects: list[Effect]) -> str:
    consts = "\n\n".join(f"    /// <summary>{fx.doc}</summary>\n    public const string {pascal(fx.name)} = \"{fx.name}\";" for fx in effects)
    names = ", ".join(pascal(fx.name) for fx in effects if not fx.name.startswith(("custom", "debug")))
    return f"""// Written by tools/overlay_fx.py from its EFFECTS list. Do not edit: edit the list and run it.
namespace PanoramaUiKit.Shared.Overlays;

/// <summary>
/// The full-screen effects the bundled overlay stylesheet has a rule for: <c>fx-&lt;name&gt;</c> on <c>ov_fx</c>
/// (<see cref="IOverlayService.Show"/>). A custom layout can add its own names.
/// </summary>
public static class OverlayEffects
{{
{consts}

    /// <summary>Témoin : écran magenta uni, écrit dans uikit_overlay.css (son jumeau <see cref="Debug2"/> est dans uikit_overlay_fx.css).</summary>
    public const string Debug1 = "debug1";

    /// <summary>Témoin : ov_fx lui-même en jaune, sans ses enfants, dans uikit_overlay.css.</summary>
    public const string Debug3 = "debug3";

    /// <summary>Témoin : la boîte des particules en vert (jamais masquée), dans uikit_overlay.css.</summary>
    public const string Debug4 = "debug4";

    /// <summary>Effet perso <paramref name="n"/> (1 à 8) : <c>custom&lt;n&gt;</c>, l'image <c>uikit/overlay/custom/custom_&lt;n&gt;.png</c> de ton addon.</summary>
    public static string Custom(int n) => $"custom{{n}}";

    /// <summary>The bundled looks, without the custom slots and the checks.</summary>
    public static readonly IReadOnlyList<string> All = [{names}];
}}
"""


def main() -> None:
    TEXTURES.mkdir(parents=True, exist_ok=True)
    for name, (kind, color) in TEXTURE_SPECS.items():
        (TEXTURES / f"{name}.svg").write_text(TEXTURE_KINDS[kind](random.Random(name), color), encoding="utf-8")

    header = ("/*\n    uikit_overlay_fx - the overlay's full-screen effects (fx-<name> on ov_fx). Contract \"overlay\".\n"
              "    GENERATED by tools/overlay_fx.py: edit EFFECTS there and run it. Included by uikit_overlay.xml after\n"
              "    uikit_overlay.css, which holds the pool's base rules.\n*/\n\n")
    STYLESHEET.write_text(header + render(EFFECTS) + "\n", encoding="utf-8")

    base = BASE.read_text(encoding="utf-8")
    if BEGIN in base:
        base = base[:base.index(BEGIN)].rstrip("\n") + "\n" + base[base.index(END) + len(END):].lstrip("\n")
        BASE.write_text(base, encoding="utf-8")
    CSHARP.write_text(csharp(EFFECTS), encoding="utf-8")
    print(f"{len(EFFECTS)} effects, {len(TEXTURE_SPECS)} textures -> {STYLESHEET.name}")


if __name__ == "__main__":
    main()
