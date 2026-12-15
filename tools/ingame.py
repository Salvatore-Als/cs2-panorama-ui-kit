"""
Writes an in-game look of every bundled layout: previews/ingame/<layout>.html, and previews/ingame/manifest.js for the
playground's gallery.

    python3 tools/ingame.py

Each page renders the real layout and its real stylesheets on a 1920 x 1080 stage (Panorama's reference) over a game
view, with the addon's own pictures (white SVGs tinted by wash-color, map PNGs). A side panel drives what the kit would
drive: every class group of the contract (at-*, style-*, kind-*, the hd-* / x-* / rot-* ladders...), the flags
(show, open, fade...), hidden, and every {s:...} text slot. Ladders get a slider and a play button.

Drop a screenshot of the game at previews/ingame/backdrop.jpg (1920 x 1080) and every page uses it as the backdrop.

It is a translation, not Panorama: flexbox stands in for flow-children, the fonts are substituted, clip: radial() is a
conic mask. Judge layout, colour and motion here; judge the rest in game.
"""

from __future__ import annotations

import base64
import html
import json
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from uikit.checker import Marker  # noqa: E402
from uikit.contracts import ContractSet  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
PANORAMA = ROOT / "workshop" / "panorama"
LAYOUTS = PANORAMA / "layout" / "custom_game"
STYLES = PANORAMA / "styles" / "custom_game"
OUT = ROOT / "previews" / "ingame"

TAGS = {"Panel": "div", "Label": "div", "Button": "button", "Image": "div"}

# Panel classes the kit turns on to reveal or run something: on by default in the preview.
REVEAL = {"show", "open", "in", "visible", "on", "active", "reveal", "run"}

SAMPLES: list[tuple[str, str]] = [
    (r"deg$", "247"),
    (r"dir$", "WSW"),
    (r"dist", "140m"),
    (r"(^|_)key$", "E"),
    (r"glyph", "E"),
    (r"sub$", "CZ75-Auto"),
    (r"(timer|time|clock|countdown|left)$", "0:42"),
    (r"(score|kills|count|qty|num)$", "12"),
    (r"(pct|percent|value|val)$", "75%"),
    (r"(title|head|heading)$", "Zone qui se referme"),
    (r"(desc|description|body|text|line|info|msg|message)$", "Rejoins la zone avant la fin du compte à rebours"),
    (r"(name|player|who|killer|victim)$", "Salvatore"),
    (r"(label|action)", "Ramasser"),
    (r"(place|rank|pos)$", "#1"),
    (r"(footer|hint)$", "Appuie sur E pour fermer"),
]


# Per component: a spec var (as in the contract) -> one text, or a list cycled over its instances.
SAMPLES_BY: dict[str, dict[str, str | list[str]]] = {
    "abilities": {"ab_{n}_key": ["1", "2", "3", "4", "Q", "E", "R", "F"], "ab_{n}_name": ["Dash", "Soin", "Bouclier", "Grappin", "Mine"],
                  "ab_{n}_cd": ["", "4", "", "12", ""]},
    "action": {"ac_{p}_{n}_glyph": ["E", "F", "R"], "ac_{p}_{n}_text": ["Ramasser", "Fouiller la caisse", "Recharger"],
               "ac_{p}_{n}_sub": ["CZ75-Auto", "", ""], "ac_{p}_{n}_tag": ["", "", ""]},
    "announce": {"a_title": "Manche 3", "a_kicker": "Objectif", "a_desc": "Survivez jusqu'à la fermeture de la zone"},
    "banner": {"b_text": "La zone se referme dans 30 secondes", "b_kicker": "Alerte"},
    "card": {"c_{p}_title": "Caisse de ravitaillement", "c_{p}_desc": "Contenu aléatoire, ouvre-la vite",
             "c_{p}_line_{n}_label": ["Rareté", "Poids", "Valeur", "Propriétaire"], "c_{p}_line_{n}_value": ["Épique", "4 kg", "1200 $", "Personne"]},
    "comms": {"cm_text": "Vous pensiez vraiment pouvoir vous échapper ?", "cm_kicker": "Transmission entrante", "cm_name": "Le Gardien",
              "cm_footer": "Signal crypté · 04:12"},
    "compass": {"cp_deg": "247", "cp_dir": "WSW", "cp_pin_{n}_dist": ["140m", "62m", "1.2km", "310m"]},
    "dial": {"dl_{p}_label": "Recharge", "dl_{p}_value": "3.2s"},
    "inventory": {"inv_{n}_count": ["3", "", "1", "12", "0", "2"], "inv_{n}_key": [""],
                  "inv_{n}_name": ["Munitions", "Kit médical", "Bandage", "Batterie", "Grenade", "Lampe"]},
    "killfeed": {"kf_{n}_victim": ["Bravo", "Nova", "Kilo", "Echo", "Delta"], "kf_{n}_attacker": ["Salvatore", "Ghost", "", "Viper", "Salvatore"],
                 "kf_{n}_tag": ["AK-47", "HS", "Zone", "AWP", "Couteau"]},
    "match": {"m_center": "1:42", "m_center_sub": "Manche 7", "m_left_value": "4", "m_left_label": "Vivants", "m_left_score": "6",
              "m_right_value": "3", "m_right_label": "Vivants", "m_right_score": "5"},
    "menu": {"mn_title": "Boutique", "mn_subtitle": "Choisis ton équipement", "mn_path": "Accueil › Armes", "mn_page": "1 / 3",
             "mn_item_{n}_label": ["AK-47", "M4A1-S", "AWP", "Desert Eagle", "Gilet", "Grenades", "Kit", "Zeus"],
             "mn_item_{n}_desc": ["2700 $", "2900 $", "4750 $", "700 $", "650 $", "300 $", "400 $", "200 $"],
             "mn_item_{n}_value": ["", "", "", "", "ON", "", "", ""], "mn_choice_{n}_{c}_label": ["Rouge", "Bleu", "Vert", "Noir", "Or", "Blanc"]},
    "minimap": {"mm_title": "de_dust2", "mm_mark_{m}_label": ["", "Bravo", "Caisse", "", ""],
                "mm_draw_key": "Clic", "mm_draw_label": "Tracer", "mm_erase_key": "Clic droit", "mm_erase_label": "Tout effacer"},
    "panel": {"p_title": "Statistiques", "p_subtitle": "Saison 4", "p_hint": "Échap pour fermer",
              "p_page_{n}_label": ["Général", "Armes", "Cartes", "Succès", "Réglages"],
              "p_stat_{s}_key": ["Kills", "Morts", "K/D", "Victoires"], "p_stat_{s}_value": ["482", "301", "1.60", "37"],
              "p_row_{r}_title": ["Profil", "Afficher le HUD", "Sensibilité", "Pseudo", "Annonces", "Réinitialiser"],
              "p_row_{r}_desc": ["", "Masque les éléments du kit", "Souris", "Visible par tous", "Son des annonces", "Remet tout à zéro"],
              "p_row_{r}_value": ["", "", "2.4", "Salvatore", "", ""], "p_row_{r}_btn": ["", "", "", "", "", "Reset"]},
    "progress": {"pg_{p}_label": "Désamorçage", "pg_{p}_value": "62%"},
    "recap": {"rc_title": "Partie terminée", "rc_kicker": "Battle Royale", "rc_place": "#2", "rc_place_total": "/ 24", "rc_player": "Salvatore",
              "rc_player_sub": "Escouade Alpha", "rc_stat_{n}_value": ["7", "1240", "42%", "12:31", "3", "2", "18", "4.1 km"],
              "rc_stat_{n}_label": ["Kills", "Dégâts", "Précision", "Survie", "Assists", "Réanimations", "Headshots", "Distance"],
              "rc_row_{r}_name": ["Salvatore", "Ghost", "Viper", "Nova"], "rc_row_{r}_sub": ["Toi", "", "", ""],
              "rc_row_{r}_stat_{s}_value": ["7", "1240", "42%", "12:31"], "rc_row_{r}_stat_{s}_label": ["Kills", "Dégâts", "Précision", "Survie"],
              "rc_restart_label": "Nouvelle partie dans", "rc_restart_eta": "0:15"},
    "roulette": {"r_title": "Caisse Opération", "r_kicker": "Ouverture",
                 "r_cell_{n}_name": ["AK-47 | Redline", "AWP | Asiimov", "M4A4 | Howl", "Glock | Fade", "Deagle | Blaze"],
                 "r_cell_{n}_sub": ["Classifié", "Secret", "Contrebande", "Restreint", "Secret"],
                 "r_result_label": "Tu as obtenu", "r_result_name": "AWP | Asiimov", "r_result_sub": "Secret"},
    "squad": {"sq_{n}_name": ["Salvatore", "Bobinette", "xXSniperXx", "Alice", "Zed", "Momo", "Lilou_FR", "Tank", "Pépito", "Ghost"],
              "sq_{n}_armor": ["100", "42", "", "", "", "100", "67", "23", "", ""]},
    "target": {"tg_{p}_text": "Salvatore · 100 HP"},
    "toast": {"t_{p}_{n}_title": ["Zone qui se referme", "Kill confirmé", "Objectif atteint", "Nouvelle arme"],
              "t_{p}_{n}_kicker": ["Alerte", "+100", "Mission", "Loot"],
              "t_{p}_{n}_desc": ["Rejoins la zone sûre", "Headshot sur Bravo", "Le site B est sécurisé", "AWP ramassée"]},
    "victory": {"v_title": "Victoire", "v_kicker": "Manche 7", "v_subtitle": "Les Terroristes remportent la manche",
                "v_chip_{n}_label": ["MVP", "Kills", "Dégâts", "Clutch"], "v_chip_{n}_name": ["Salvatore", "Ghost", "Viper", "Nova"],
                "v_restart_label": "Manche suivante dans", "v_restart_eta": "0:05"},
    "vote": {"vt_title": "Prochaine carte ?", "vt_kicker": "Vote", "vt_time": "0:18", "vt_total": "9 votes", "vt_page": "1 / 1",
             "vt_choice_{n}_label": ["Dust II", "Mirage", "Inferno", "Nuke", "Ancient"], "vt_choice_{n}_sub": ["Classique", "", "", "", ""],
             "vt_choice_{n}_count": ["4", "2", "2", "1", "0"], "vt_choice_{n}_pct": ["44%", "22%", "22%", "11%", "0%"]},
    "hint": {"h_{p}_{n}_title": ["Téléportation derrière l'ennemi", "Dégâts augmentés", "Retour temporel", "Bouclier"],
             "h_{p}_{n}_badge": ["Prêt", "Actif", "4.2s", "2/3"],
             "h_{p}_{n}_desc": ["", "Dégâts augmentés de 98%", "Recharge en cours", "Absorbe le prochain coup"]},
    "status": {"st_{n}_title": ["Retour temporel", "Invisibilité", "Bouclier", "Sprint", "Vampire", "Radar"],
               "st_{n}_state": ["Prêt", "Visible", "Actif", "Recharge", "Prêt", "Actif"],
               "st_{n}_label": ["Charges", "Temps restant", "Points", "Prêt dans", "Charges", "Portée"],
               "st_{n}_value": ["2", "1.9s", "40", "3.2s", "1", "30m"]},
    "loadout": {"ld_kicker": "Manche 3", "ld_title": "Deux pouvoirs verrouillés",
                "ld_{e}_kicker": ["Pouvoir 01", "Pouvoir 02", "Pouvoir 03"],
                "ld_{e}_title": ["Dieu du tonnerre", "Retour temporel", "Marche fantôme"],
                "ld_{e}_badge": ["Passif", "Actif", "Actif"],
                "ld_{e}_desc": ["Ton Zeus a une portée illimitée et se recharge toutes les 6 secondes",
                                "Reviens où tu étais quelques secondes plus tôt, à la main ou pour esquiver un coup fatal",
                                "Invisible tant que tu restes immobile ou que tu marches"],
                "ld_{e}_fact_{f}": ["Remonte 5.3s dans le passé", "Retours disponibles : 2", "Recharge : 20 s", "Charges : 1",
                                    "Silencieux", "Visible des alliés", "Casse au tir", "Dure 6 secondes"]},
    "randomizer": {"rz_kicker": "Manche 3", "rz_title": "Tirage des pouvoirs", "rz_{p}_label": {'0': 'Passif 01', '1': 'Actif 02', '2': 'Passif 03', '3': 'Actif 04', '4': 'Passif 05', '5': 'Actif 06', '6': 'Passif 07', '7': 'Actif 08'},
                   "rz_{p}_cell_{n}_name": {'0': ['Tête dure', 'Dégâts augmentés', 'Dieu du tonnerre', 'Colosse', 'Carapace', 'Vampire', 'Œil de lynx', 'Pas de velours'], '1': ['Réanimation', 'Retour temporel', 'Téléportation', 'Flash', 'Wallhack', 'Spider-Man', 'Demi-tour', 'Invisibilité totale'], '2': ['Dieu du tonnerre', 'Colosse', 'Carapace', 'Vampire', 'Œil de lynx', 'Pas de velours', 'Tête dure', 'Dégâts augmentés'], '3': ['Téléportation', 'Flash', 'Wallhack', 'Spider-Man', 'Demi-tour', 'Invisibilité totale', 'Réanimation', 'Retour temporel'], '4': ['Carapace', 'Vampire', 'Œil de lynx', 'Pas de velours', 'Tête dure', 'Dégâts augmentés', 'Dieu du tonnerre', 'Colosse'], '5': ['Wallhack', 'Spider-Man', 'Demi-tour', 'Invisibilité totale', 'Réanimation', 'Retour temporel', 'Téléportation', 'Flash'], '6': ['Œil de lynx', 'Pas de velours', 'Tête dure', 'Dégâts augmentés', 'Dieu du tonnerre', 'Colosse', 'Carapace', 'Vampire'], '7': ['Demi-tour', 'Invisibilité totale', 'Réanimation', 'Retour temporel', 'Téléportation', 'Flash', 'Wallhack', 'Spider-Man']}},
    "zone": {"zn_phase": "Phase 3", "zn_state": "Fermeture", "zn_timer": "1:24", "zn_info": "Zone sûre à 240 m",
             "zn_alert_kicker": "Alerte", "zn_alert_title": "La zone se referme", "zn_alert_desc": "Rejoins la zone sûre"},
}

# Pools: how many instances of a repeated panel show at first. Placements: which one shows first.
POOL_SHOW = {"inventory": 6, "roulette": 61, "menu": 6, "panel": 6, "abilities": 5, "victory": 4, "recap": 4, "vote": 5,
             "killfeed": 4, "card": 4, "minimap": 0, "action": 3, "toast": 3, "compass": 3, "hint": 3, "status": 6,
             "loadout": 2, "randomizer": 20, "squad": 5}
DEFAULT_OPTIONS = ["neutral", "md", "sq"]
"""A class group with one of these options starts on it (style-neutral, size-md, cap-sq)."""
CYCLE = ("item-", "face-", "icon-", "scare-")
"""Picture groups: each instance starts on the next picture, so a pool shows them all."""
PREFERRED = {"action": "r", "toast": "tc", "card": "tr", "dial": "c", "progress": "b", "target": "r", "hint": "l"}


def sample(var: str) -> str:
    for pattern, text in SAMPLES:
        if re.search(pattern, var):
            return text
    word = re.sub(r"^[a-z]+_", "", var).replace("_", " ")
    return word[:1].upper() + word[1:]


# Pictures --------------------------------------------------------------------------------------------------------

_svg_cache: dict[Path, str] = {}


def picture(url: str) -> tuple[str, bool] | None:
    """An s2r:// picture as (css url, tintable). None when the addon does not ship it (game pictures)."""
    rel = url.removeprefix("s2r://panorama/")
    path = PANORAMA / rel
    stem = re.sub(r"\.(vsvg|vsvg_c|vtex|vtex_c|png|svg|vtex_c)$", "", str(path))
    stem = re.sub(r"_png$", "", stem)
    svg, png = Path(stem + ".svg"), Path(stem + ".png")
    if svg.is_file():
        if svg not in _svg_cache:
            data = base64.b64encode(svg.read_bytes()).decode("ascii")
            _svg_cache[svg] = f'url("data:image/svg+xml;base64,{data}")'
        return _svg_cache[svg], True
    if png.is_file():
        return f'url("{Path("../..") / png.relative_to(ROOT)}")', False
    return None


# CSS -------------------------------------------------------------------------------------------------------------

def gradient(m: re.Match[str]) -> str:
    body = m.group(1)
    stops = re.findall(r"(?:from|to)\(\s*(#[0-9a-fA-F]+)\s*\)", body)
    mid = [f"{c} {float(at) * 100:g}%" for at, c in re.findall(r"color-stop\(\s*([\d.]+)\s*,\s*(#[0-9a-fA-F]+)\s*\)", body)]
    cols = ([stops[0]] + mid + stops[1:]) if len(stops) >= 2 else stops
    if m.group(0).lstrip().startswith("gradient( radial") or re.match(r"gradient\(\s*radial", m.group(0)):
        pts = re.findall(r"(-?[\d.]+)%\s+(-?[\d.]+)%", body)
        shape = f"{pts[2][0]}% {pts[2][1]}% at {pts[0][0]}% {pts[0][1]}%" if len(pts) >= 3 else "ellipse at center"
        return f"radial-gradient({shape}, {', '.join(cols) or '#444'})"
    points = re.findall(r"(-?[\d.]+)%\s+(-?[\d.]+)%", body)
    angle = "to bottom"
    if len(points) >= 2:
        (x1, y1), (x2, y2) = [(float(a), float(b)) for a, b in points[:2]]
        dx, dy = x2 - x1, y2 - y1
        if abs(dx) > abs(dy):
            angle = "to right" if dx > 0 else "to left"
        else:
            angle = "to bottom" if dy >= 0 else "to top"
    return f"linear-gradient({angle}, {', '.join(cols) or '#444'})"


def declaration(prop: str, value: str) -> str:
    """One Panorama declaration as web CSS."""
    v = value.strip()
    if "gradient(" in v and not v.startswith(("linear-", "radial-")):
        v = re.sub(r"gradient\(\s*(?:linear|radial)\s*,(.*)\)\s*$", gradient, v)

    if prop == "background-color" and "gradient(" in v:
        return f"background:{v}"
    if prop == "background-image":
        m = re.search(r'url\(\s*"(s2r://[^"]+)"\s*\)', v)
        if not m:
            return f"background-image:{v}"
        found = picture(m.group(1))
        if found is None:
            return "background-image:linear-gradient(135deg,#ffffff1a,#ffffff08)"
        url, tint = found
        if tint:
            return (f"background-image:none;--pv-img:{url};-webkit-mask-image:{url};mask-image:{url};"
                    "background-color:var(--pv-wash,#ffffff)")
        return f"background-image:{url};-webkit-mask-image:none;mask-image:none"
    if prop in ("background-size", "background-position", "background-repeat"):
        v = v.replace("contains", "contain")
        mask = prop.replace("background", "mask")
        return f"{prop}:{v};-webkit-{mask}:{v};{mask}:{v}"
    if prop == "wash-color":
        return f"--pv-wash:{v}"
    if prop in ("box-shadow",):
        m = re.match(r"(inset\s+|fill\s+)?(#[0-9a-fA-F]+)\s+(.*)$", v)
        if m:
            inset = "inset " if m.group(1) and "inset" in m.group(1) else ""
            return f"box-shadow:{inset}{m.group(3)} {m.group(2)}"
        return f"box-shadow:{v}"
    if prop == "text-shadow":
        m = re.match(r"(-?[\d.]+px)\s+(-?[\d.]+px)\s+([\d.]+px)\s+[\d.]+\s+(#[0-9a-fA-F]+)", v)
        return f"text-shadow:{m.group(1)} {m.group(2)} {m.group(3)} {m.group(4)}" if m else f"text-shadow:{v}"
    if prop == "flow-children":
        return {
            "down": "display:flex;--pv-d:flex;flex-direction:column",
            "up": "display:flex;--pv-d:flex;flex-direction:column-reverse",
            "right": "display:flex;--pv-d:flex;flex-direction:row",
            "left": "display:flex;--pv-d:flex;flex-direction:row-reverse",
            "right-wrap": "display:flex;--pv-d:flex;flex-direction:row;flex-wrap:wrap",
            "down-wrap": "display:flex;--pv-d:flex;flex-direction:column;flex-wrap:wrap",
            "none": "display:grid;--pv-d:grid",
        }.get(v, "")
    if prop in ("width", "height"):
        if v.startswith("fill-parent-flow"):
            return "flex:1 1 auto"
        if v == "fit-children":
            return f"{prop}:max-content"
        if v.startswith(("height-percentage", "width-percentage")):
            # A square (every use in the kit is 100%): the other side sets the size.
            return f"{prop}:auto;aspect-ratio:1/1"
        return f"{prop}:{v}"
    if prop == "visibility":
        return "display:none" if v == "collapse" else "display:var(--pv-d)"
    if prop == "horizontal-align":
        return {"center": "justify-self:center;margin-left:auto;margin-right:auto",
                "right": "justify-self:end;margin-left:auto",
                "left": "justify-self:start;margin-right:auto"}.get(v, "")
    if prop == "vertical-align":
        return {"center": "align-self:center", "top": "align-self:start", "bottom": "align-self:end"}.get(v, "")
    if prop == "x":
        return f"position:relative;left:{v}"
    if prop == "y":
        return f"position:relative;top:{v}"
    if prop == "transition-property":
        return "transition-property:" + v.replace("position", "left, top").replace("clip", "-webkit-mask-image").replace("blur", "filter")
    if prop == "overflow":
        return {"noclip": "overflow:visible", "clip": "overflow:hidden", "squish": "overflow:hidden",
                "scroll": "overflow:auto"}.get(v.split()[0], "")
    if prop == "font-family":
        weight = 700 if re.search(r"bold|black", v, re.I) else 500
        mono = "Mono" in v
        family = "'JetBrains Mono',ui-monospace,monospace" if mono else "'Barlow Condensed',system-ui,sans-serif"
        return f"font-family:{family};font-weight:{weight}"
    if prop == "brightness":
        return f"filter:brightness({v})"
    if prop == "blur":
        radius = max((float(n) for n in re.findall(r"[\d.]+", v)[:2]), default=0.0)
        return f"filter:blur({radius:g}px)"
    if prop == "perspective":
        return f"perspective:{v}px"
    if prop == "saturation":
        return f"filter:saturate({v})"
    if prop == "ui-scale":
        return f"zoom:{v}"
    if prop == "pre-transform-scale2d":
        return f"scale:{v}"
    if prop == "-s2-mix-blend-mode":
        return "mix-blend-mode:" + {"additive": "screen", "multiply": "multiply", "screen": "screen"}.get(v, "normal")
    if prop == "ignore-parent-flow":
        # Its parents in the kit layer their children anyway: the one-cell grid already does it.
        return ""
    if prop == "clip":
        m = re.match(r"radial\(\s*([\d.]+%)\s+([\d.]+%)\s*,\s*(-?[\d.]+)deg\s*,\s*(-?[\d.]+)deg\s*\)", v)
        if m:
            cx, cy, start, sweep = m.group(1), m.group(2), float(m.group(3)), float(m.group(4))
            if sweep < 0:
                start, sweep = start + sweep, -sweep
            cone = f"conic-gradient(from {start:g}deg at {cx} {cy}, #000 0deg {sweep:g}deg, transparent {sweep:g}deg)"
            return f"-webkit-mask-image:{cone};mask-image:{cone}"
        m = re.match(r"rect\(\s*(-?[\d.]+)%\s*,\s*(-?[\d.]+)%\s*,\s*(-?[\d.]+)%\s*,\s*(-?[\d.]+)%\s*\)", v)
        if m:
            top, right, bottom, left = (float(g) for g in m.groups())
            return f"clip-path:inset({top:g}% {100 - right:g}% {100 - bottom:g}% {left:g}%)"
        return ""
    if prop in ("sound", "world-blur", "img-shadow", "opacity-mask", "text-overflow", "tooltip-position"):
        return ""
    return f"{prop}:{v}"


def translate(css: str) -> str:
    css = re.sub(r"/\*.*?\*/", "", css, flags=re.S)
    css = re.sub(r"@keyframes\s+'([^']+)'", r"@keyframes \1", css)

    def block(m: re.Match[str]) -> str:
        out = []
        for decl in m.group(1).split(";"):
            if ":" not in decl:
                continue
            prop, value = decl.split(":", 1)
            web = declaration(prop.strip(), value)
            if web:
                out.append(web)
        return "{" + ";".join(out) + "}"

    return re.sub(r"\{([^{}]*)\}", block, css)


def scope(css: str) -> str:
    """Every top-level selector under #stage; @-blocks (keyframes) copied as they are."""
    out, i, n = [], 0, len(css)
    while i < n:
        j = css.find("{", i)
        if j < 0:
            break
        head = css[i:j].strip()
        depth, k = 1, j + 1
        while k < n and depth:
            depth += {"{": 1, "}": -1}.get(css[k], 0)
            k += 1
        block = css[j:k]
        if head.startswith("@"):
            out.append(head + block)
        elif head:
            out.append(",".join("#stage " + sel.strip() for sel in head.split(",")) + block)
        i = k
    return "\n".join(out)


# Layout ----------------------------------------------------------------------------------------------------------

SLOT = re.compile(r"\{s:([^}]+)\}")


def render(node: ET.Element, out: list[str], texts: dict[str, str]) -> None:
    tag = TAGS.get(node.tag, "div")
    attrs = []
    if node.get("class"):
        attrs.append(f'class="{html.escape(node.get("class"))}"')
    if node.get("id"):
        attrs.append(f'id="{html.escape(node.get("id"))}"')
    if node.get("hittest") == "false":
        # Panorama lets the mouse through: a map-sized marker panel must not hide the buttons under it.
        attrs.append('data-nohit="1"')
    text = node.get("text", "")
    body = ""
    if text:
        def slot(m: re.Match[str]) -> str:
            var = m.group(1)
            texts.setdefault(var, sample(var))
            return f'<span data-var="{html.escape(var)}">{html.escape(texts[var])}</span>'
        body = SLOT.sub(slot, html.escape(text)) if SLOT.search(text) else html.escape(text)
        if node.tag == "Label":
            attrs.append('data-label="1"')
    out.append(f"<{tag} {' '.join(attrs)}>{body}")
    for child in node:
        render(child, out, texts)
    out.append(f"</{tag}>")


def css_classes(css: str) -> set[str]:
    css = re.sub(r"/\*.*?\*/", "", css, flags=re.S)
    selectors = "".join(re.findall(r"([^{}]*)\{", css))
    return set(re.findall(r"\.([A-Za-z_][\w-]*)", selectors))


def controls(contract, params, ids: set[str], classes: set[str]) -> list[dict]:
    """The contract's panels as control groups: one entry per id template, its concrete ids, groups and flags."""
    panels = []
    for spec in contract.panels:
        concrete = [i for i in contract.expand(spec.id, params) if i in ids]
        if not concrete:
            continue
        groups, flags = [], []
        for cls in spec.classes:
            if cls.endswith(("-*", "-N")):
                prefix = cls[:-1]
                options = sorted(c for c in classes if c.startswith(prefix) and c != prefix)
                if not options:
                    continue
                suffixes = [o[len(prefix):] for o in options]
                numeric = all(re.fullmatch(r"-?\d+", s) for s in suffixes)
                if numeric:
                    values = sorted(int(s) for s in suffixes)
                    groups.append({"prefix": prefix, "numeric": True, "min": values[0], "max": values[-1]})
                else:
                    groups.append({"prefix": prefix, "numeric": False, "options": suffixes})
            elif cls not in ("empty",):
                flags.append(cls)
        panels.append({"template": spec.id, "ids": concrete, "groups": groups, "flags": flags, "doc": spec.doc})
    return panels


PAGE = """<!doctype html>
<html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{title} in game</title>
<link href="https://fonts.googleapis.com/css2?family=Barlow+Condensed:wght@400;500;600;700;800&family=JetBrains+Mono:wght@500;700&display=swap" rel="stylesheet">
<style>
*{{box-sizing:border-box;margin:0;padding:0;border:0 solid transparent}}
html,body{{height:100%;background:#0b0e12;color:#f2f4f7;font-family:'Barlow Condensed',system-ui,sans-serif;overflow:hidden}}
#app{{display:grid;grid-template-columns:1fr 340px;height:100%}}
body.thumb #app{{grid-template-columns:1fr}} body.thumb #side,body.thumb #bar{{display:none}}
#view{{position:relative;overflow:hidden;display:flex;align-items:center;justify-content:center}}
#bar{{position:absolute;left:12px;top:10px;z-index:10;display:flex;gap:6px;align-items:center;font-size:14px;letter-spacing:.06em}}
#bar a,#bar button{{color:#9aa2ac;text-decoration:none;background:#12171ecc;border:1px solid #ffffff1a;border-radius:4px;padding:4px 10px;font:600 13px 'Barlow Condensed';letter-spacing:.08em;text-transform:uppercase;cursor:pointer}}
#bar a:hover,#bar button:hover{{color:#f2f4f7}} #bar b{{font-size:18px;letter-spacing:.08em;text-transform:uppercase;margin:0 6px;text-shadow:0 1px 3px #000}}
#stage{{position:absolute;left:50%;top:50%;width:1920px;height:1080px;transform-origin:0 0;overflow:hidden;
  background:#4a3826 var(--bd) center/cover no-repeat}}
#stage.scene{{background:
    radial-gradient(120% 80% at 50% 120%,#3a2a1a 0%,transparent 60%),
    linear-gradient(90deg,transparent 0 18%,#00000030 18% 30%,transparent 30% 64%,#00000022 64% 72%,transparent 72%),
    linear-gradient(180deg,#5b6f86 0%,#9aa7ad 38%,#b59a74 52%,#7a5f40 53%,#4a3826 100%)}}
#stage.dark{{background:#1b1f24}}
#stage.light{{background:linear-gradient(180deg,#c9d3db,#e8e2d6 55%,#b9a68a)}}
.pv-vignette{{position:absolute;inset:0;pointer-events:none;background:radial-gradient(90% 90% at 50% 50%,transparent 55%,#00000090 100%)}}
.pv-xhair{{position:absolute;left:960px;top:540px;width:22px;height:22px;margin:-11px 0 0 -11px;pointer-events:none;z-index:0}}
.pv-xhair i{{position:absolute;background:#7cff7c;box-shadow:0 0 0 1px #000a}}
.pv-xhair i:nth-child(1){{left:10px;top:0;width:2px;height:7px}}.pv-xhair i:nth-child(2){{left:10px;bottom:0;width:2px;height:7px}}
.pv-xhair i:nth-child(3){{top:10px;left:0;width:7px;height:2px}}.pv-xhair i:nth-child(4){{top:10px;right:0;width:7px;height:2px}}
#clicklog{{position:absolute;left:12px;bottom:12px;z-index:10;display:grid;gap:4px;pointer-events:none}}
#clicklog div{{background:#12171ef0;border:1px solid #e0a24a88;border-radius:3px;padding:5px 10px;font:600 13px 'JetBrains Mono';color:#f2f4f7}}
#side{{overflow:auto;background:#0f1318;border-left:1px solid #1f2630;padding:14px 14px 40px;font-size:14px}}
#side h2{{font-size:20px;font-weight:800;letter-spacing:.06em;text-transform:uppercase}}
#side p.sum{{color:#9aa2ac;font-size:13px;line-height:1.35;margin:4px 0 10px}}
#side h3{{font-size:12px;color:#61686f;letter-spacing:.16em;text-transform:uppercase;margin:16px 0 6px}}
details{{border:1px solid #1f2630;border-radius:5px;margin-bottom:6px;background:#12171e}}
summary{{cursor:pointer;padding:6px 9px;font:600 13px 'JetBrains Mono';color:#d6dbe1;list-style:none;display:flex;justify-content:space-between;gap:6px}}
summary::-webkit-details-marker{{display:none}} summary small{{color:#61686f;font-weight:500}}
.ctl{{padding:4px 9px 9px;display:grid;gap:6px}}
.row{{display:grid;grid-template-columns:76px 1fr auto;gap:6px;align-items:center;font-size:13px;color:#9aa2ac}}
.row span{{font:500 12px 'JetBrains Mono';color:#9aa2ac;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}}
select,input[type=text]{{width:100%;background:#0b0e12;color:#f2f4f7;border:1px solid #262e38;border-radius:3px;padding:3px 5px;font:500 12px 'JetBrains Mono'}}
input[type=range]{{width:100%;accent-color:#e0a24a}}
.row output{{font:600 11px 'JetBrains Mono';color:#e0a24a;min-width:34px;text-align:right}}
.play{{background:#1b222b;color:#e0a24a;border:1px solid #2a333e;border-radius:3px;font-size:11px;padding:2px 6px;cursor:pointer}}
.play.on{{background:#e0a24a;color:#12171e}}
.flags{{display:flex;flex-wrap:wrap;gap:4px 10px}} .flags label{{display:flex;gap:4px;align-items:center;font:500 12px 'JetBrains Mono';color:#c5cbd2;cursor:pointer}}
.flags input{{accent-color:#e0a24a}}
.tx{{display:grid;grid-template-columns:110px 1fr;gap:5px;align-items:center;margin-bottom:5px}} .tx span{{font:500 11px 'JetBrains Mono';color:#9aa2ac;overflow:hidden;text-overflow:ellipsis}}
.tools{{display:flex;gap:6px;flex-wrap:wrap}} .tools button{{background:#1b222b;color:#d6dbe1;border:1px solid #2a333e;border-radius:3px;padding:4px 8px;font:600 12px 'Barlow Condensed';letter-spacing:.08em;text-transform:uppercase;cursor:pointer}}
.tools button.on{{background:#e0a24a;color:#12171e}}
/* ---- the kit's stylesheets, translated ---- */
#stage div,#stage button{{display:grid;--pv-d:grid;grid-template:minmax(0,1fr) / minmax(0,1fr);min-width:0;min-height:0}}
#stage div>*,#stage button>*{{grid-area:1/1;justify-self:start;align-self:start}}
#stage [data-label]{{display:block;white-space:pre-wrap}}
#stage span[data-var]{{display:inline}}
#stage button{{background:none;font:inherit;color:inherit;text-align:inherit;cursor:pointer;pointer-events:auto}}
#stage [data-nohit]{{pointer-events:none}}
#stage{{font-family:'Barlow Condensed',system-ui,sans-serif;color:#fff;font-size:16px;line-height:1.15}}
{css}
#stage .hidden{{display:none !important}}
</style></head>
<body><div id="app"><div id="view">
<div id="bar"><a href="../playground.html">◀ Galerie</a><a href="{prev}.html">‹</a><b>{title}</b><a href="{next}.html">›</a>
{themebtn}<button id="bdBtn">Fond</button><button id="xhBtn">Viseur</button><button id="rsBtn">Reset</button></div>
<div id="stage" class="scene"><div class="pv-xhair"><i></i><i></i><i></i><i></i></div>{body}<div class="pv-vignette"></div></div>
</div><aside id="side"><h2>{title}</h2><p class="sum">{summary}</p>
<h3>Textes</h3><div id="texts"></div><h3>Panneaux</h3><div id="panels"></div></aside></div>
<script>
const DATA = {data};
const stage = document.getElementById('stage'), view = document.getElementById('view');
if (new URLSearchParams(location.search).has('thumb')) document.body.classList.add('thumb');
function fit(){{ const s = Math.min(view.clientWidth/1920, view.clientHeight/1080);
  stage.style.transformOrigin = '50% 50%'; stage.style.transform = `translate(-50%,-50%) scale(${{s}})`; }}
addEventListener('resize', fit); fit();

/* backdrop: a screenshot if one is there, else the drawn scene */
const BDS = ['photo','scene','dark','light']; let bd = 'scene';
const probe = new Image(); probe.onload = () => {{ stage.style.setProperty('--bd', 'url(backdrop.jpg)'); setBd('photo'); }}; probe.src = 'backdrop.jpg';
function setBd(v){{ bd = v; stage.classList.remove('scene','dark','light'); if (v !== 'photo') stage.classList.add(v); }}
document.getElementById('bdBtn').onclick = () => {{ let i = BDS.indexOf(bd); do {{ i = (i+1) % BDS.length; }} while (BDS[i]==='photo' && !stage.style.getPropertyValue('--bd')); setBd(BDS[i]); }};
document.getElementById('xhBtn').onclick = () => {{ const x = stage.querySelector('.pv-xhair'); x.style.display = x.style.display === 'none' ? '' : 'none'; }};
document.getElementById('rsBtn').onclick = () => location.reload();

/* A click on a layout button: what the plugin would receive (PanelAction.Button, ElementId). */
const log = document.createElement('div'); log.id = 'clicklog'; view.appendChild(log);
stage.addEventListener('click', e => {{
  const b = e.target.closest('#stage button[id]'); if (!b || b.classList.contains('mm-cell')) return;
  const mark = b.closest('.mm-mark');
  if (mark && !mark.classList.contains('click')) return;
  const label = b.querySelector('[data-var]')?.textContent;
  const line = document.createElement('div');
  line.textContent = `▶ Button ${{b.id}}` + (label ? `  ·  ${{label}}` : '') + (mark ? '  →  MinimapOptions.OnClick' : '');
  log.prepend(line); setTimeout(() => line.remove(), 4000);
}});

/* The map's trace, as MinimapChannel draws it: a click on a cell adds a point, right click or the hint erases. */
const trace = [];
const cells = document.querySelectorAll('#stage .mm-draw-row').length;
/* the curve through the clicks, in quarter cells (MinimapChannel.Smooth) */
function smooth(){{
  const out = [], max = cells * 4, at = i => {{ const [c, r] = trace[Math.max(0, Math.min(trace.length - 1, i))]; return [(c + .5) * 4, (r + .5) * 4]; }};
  const add = (x, y) => {{ const p = [Math.max(0, Math.min(max, Math.round(x))), Math.max(0, Math.min(max, Math.round(y)))];
    const l = out[out.length - 1]; if (!l || l[0] !== p[0] || l[1] !== p[1]) out.push(p); }};
  add(...at(0));
  for (let i = 0; i + 1 < trace.length; i++){{
    const [x0, y0] = at(i - 1), [x1, y1] = at(i), [x2, y2] = at(i + 1), [x3, y3] = at(i + 2);
    const steps = Math.max(1, Math.min(6, Math.ceil(Math.hypot(x2 - x1, y2 - y1) / 4 / 1.5)));
    for (let k = 1; k <= steps; k++){{
      const t = k / steps, t2 = t * t, t3 = t2 * t;
      const f = (a, b, c, d) => .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3);
      add(f(x0, x1, x2, x3), f(y0, y1, y2, y3));
    }}
  }}
  return out;
}}
function segment(drawn, i){{
  const [x, y] = drawn[i], [fx, fy] = i ? drawn[i - 1] : drawn[i];
  const seg = el(`mm_seg_${{i}}`); if (!seg) return;
  const len = Math.round(Math.hypot(x - fx, y - fy) * 8 / 4);
  const ang = len ? (Math.round(Math.atan2(y - fy, x - fx) * 180 / Math.PI * 2) + 720) % 720 : 0;
  setGroup(seg, 'gx-', fx); setGroup(el(`mm_seg_${{i}}_y`), 'gy-', fy);
  const bar = el(`mm_seg_${{i}}_bar`); setGroup(bar, 'len-', len); setGroup(bar, 'ang-', ang);
  seg.classList.remove('hidden');
}}
function paintTrace(){{
  const drawn = smooth();
  stage.querySelectorAll('.mm-seg').forEach(s => s.classList.add('hidden'));
  drawn.forEach((_, i) => segment(drawn, i));
}}
function eraseTrace(){{ trace.length = 0; stage.querySelectorAll('.mm-seg').forEach(s => s.classList.add('hidden')); }}
if (cells){{
  stage.addEventListener('click', e => {{
    const b = e.target.closest('#stage button[id]'); if (!b) return;
    if (b.id === 'mm_draw_clear') return eraseTrace();
    const m = b.id.match(/^mm_cell_(\\d+)_(\\d+)$/); if (!m) return;
    const p = [+m[1], +m[2]], last = trace[trace.length - 1];
    if (last && last[0] === p[0] && last[1] === p[1]) return;
    trace.push(p);
    if (!el(`mm_seg_${{smooth().length - 1}}`)) {{ trace.pop(); return; }}
    paintTrace();
  }});
  stage.addEventListener('contextmenu', e => {{ e.preventDefault(); eraseTrace(); }});
}}

const el = id => document.getElementById(id);

/* starting state: what the kit shows after a Show */
for (const [id, add, remove] of DATA.start){{
  const n = el(id); if (!n) continue;
  remove.forEach(c => n.classList.remove(c));
  add.forEach(c => {{ const g = c.match(/^([a-z]+-)/); if (g && !/^(edge|kind|style)-/.test(c)) [...n.classList].filter(x => x.startsWith(g[1])).forEach(x => n.classList.remove(x)); n.classList.add(c); }});
}}
function setGroup(node, prefix, value){{
  [...node.classList].filter(c => c.startsWith(prefix)).forEach(c => node.classList.remove(c));
  if (value !== null && value !== '') node.classList.add(prefix + value);
}}
function current(node, prefix){{ const c = [...node.classList].find(c => c.startsWith(prefix)); return c ? c.slice(prefix.length) : ''; }}

/* a blank text gets "empty" on its label, as the kit does */
function setText(v, t){{
  stage.querySelectorAll(`[data-var="${{v}}"]`).forEach(n => {{
    n.textContent = t;
    const label = n.closest('[data-label]'); if (label && label.id) label.classList.toggle('empty', t === '');
  }});
}}
DATA.empties.forEach(v => setText(v, ''));

/* placement switcher */
if (DATA.axis.length){{
  const a = DATA.axis[0];
  const h = document.createElement('h3'); h.textContent = 'Position'; el('texts').before(h);
  const box = document.createElement('div'); box.className = 'tools'; h.after(box);
  for (const v of a.values){{
    const b = document.createElement('button'); b.textContent = v; if (v === a.current) b.classList.add('on');
    b.onclick = () => {{
      box.querySelectorAll('button').forEach(x => x.classList.toggle('on', x === b));
      for (const [val, ids] of Object.entries(a.ids)) ids.forEach(id => {{ const n = el(id); if (n) n.classList.toggle('hidden', val !== v); }});
    }};
    box.appendChild(b);
  }}
}}

/* texts: one input per slot of the contract, written to all its instances */
const texts = el('texts');
for (const spec of DATA.texts){{
  const row = document.createElement('label'); row.className = 'tx'; row.title = spec.doc;
  const many = spec.vars.length > 1;
  row.innerHTML = `<span>${{spec.var}}</span><input type="text" placeholder="${{many ? 'tous (' + spec.vars.length + ')' : ''}}">`;
  const inp = row.querySelector('input'); if (!many) inp.value = spec.vars[0][1];
  inp.oninput = () => spec.vars.forEach(([v]) => setText(v, inp.value));
  texts.appendChild(row);
}}

/* panels */
const timers = new Map();
function play(btn, node, g, slider, out){{
  const key = node.id + g.prefix;
  if (timers.has(key)){{ clearInterval(timers.get(key)); timers.delete(key); btn.classList.remove('on'); return; }}
  btn.classList.add('on'); let dir = 1, t = 0;
  timers.set(key, setInterval(() => {{
    t += 0.05;
    const span = g.max - g.min, mid = g.min + span/2;
    const v = Math.round(mid + Math.sin(t*0.9) * span * 0.42 + Math.sin(t*2.3) * span * 0.06);
    slider.value = v; out.textContent = v; setGroup(node, g.prefix, v);
  }}, 50));
}}
const panels = el('panels');
for (const p of DATA.panels){{
  const d = document.createElement('details'); if (p.ids.length === 1) d.open = true;
  d.innerHTML = `<summary><span>${{p.template}}</span><small>${{p.ids.length > 1 ? p.ids.length + ' ×' : ''}}</small></summary><div class="ctl"></div>`;
  d.title = p.doc;
  const ctl = d.querySelector('.ctl');
  let node = el(p.ids[0]);
  let pick = null;
  if (p.ids.length > 1){{
    const r = document.createElement('div'); r.className = 'row';
    r.innerHTML = `<span>instance</span><select>${{p.ids.map(i => `<option>${{i}}</option>`).join('')}}</select><span></span>`;
    pick = r.querySelector('select'); ctl.appendChild(r);
  }}
  const syncs = [];
  for (const f of p.flags){{
    const wrap = ctl.querySelector('.flags') || ctl.appendChild(Object.assign(document.createElement('div'), {{className:'flags'}}));
    const l = document.createElement('label'); l.innerHTML = `<input type="checkbox"> ${{f}}`;
    const cb = l.querySelector('input'); cb.onchange = () => node.classList.toggle(f, cb.checked);
    syncs.push(() => cb.checked = node.classList.contains(f)); wrap.appendChild(l);
  }}
  for (const g of p.groups){{
    const r = document.createElement('div'); r.className = 'row';
    if (g.numeric){{
      r.innerHTML = `<span>${{g.prefix}}N</span><input type="range" min="${{g.min}}" max="${{g.max}}"><span><button class="play">▶</button> <output></output></span>`;
      const s = r.querySelector('input'), o = r.querySelector('output'), b = r.querySelector('.play');
      s.oninput = () => {{ o.textContent = s.value; setGroup(node, g.prefix, s.value); }};
      b.onclick = () => play(b, node, g, s, o);
      syncs.push(() => {{ const c = current(node, g.prefix); s.value = c === '' ? g.min : c; o.textContent = c === '' ? '–' : c; }});
    }} else {{
      r.innerHTML = `<span>${{g.prefix}}*</span><select><option value="">—</option>${{g.options.map(o => `<option>${{o}}</option>`).join('')}}</select><span></span>`;
      const s = r.querySelector('select'); s.onchange = () => setGroup(node, g.prefix, s.value);
      syncs.push(() => s.value = current(node, g.prefix));
    }}
    ctl.appendChild(r);
  }}
  if (pick) pick.onchange = () => {{ node = el(pick.value); syncs.forEach(f => f()); }};
  syncs.forEach(f => f());
  panels.appendChild(d);
}}

/* The randomizer's roll, as RandomizerChannel plays it: the cells in, "whirl" a little longer on each reel, then "spin"
   over the landing's dur-N, "done" and "won" as each stops, "done" on the screen after the last. LAND is
   RandomizerLayout.LandSeconds: 0 is one scroll as long as the roll, no whirl. The winner cell and the durations come
   from the layout. A card mode (RandomizerOptions.Mode) plays draw() instead: "mode-*" on the screen, the chest's
   "shake" then "open", each card "in" then "won", spread over the seconds. */
if (el('rz_screen')){{
  const screen = el('rz_screen'), WIN = 12, STYLES = ['neutral','info','success','warn','danger','purple','gold'];
  const reel = p => ({{ root: el(`rz_${{p}}`), strip: el(`rz_${{p}}_strip`), join: el(`rz_${{p}}_join`),
    cells: [...document.querySelectorAll(`#rz_${{p}}_strip > .rz-cell`)] }});
  const all = []; for (let p = 0; el(`rz_${{p}}`); p++) all.push(reel(p));
  const items = all.map(r => r.cells.map(c => [c.querySelector('[data-var]').textContent, current(c.querySelector('.rz-cell-icon'), 'icon-')]));
  const title = stage.querySelector('[data-var="rz_title"]')?.textContent ?? '';
  const labels = all.map((_, p) => stage.querySelector(`[data-var="rz_${{p}}_label"]`)?.textContent ?? '');
  const chest = el('rz_chest'), cards = all.map((_, p) => el(`rz_card_${{p}}`));
  let pending = [], mode = '', blur = false;
  const later = (s, f) => pending.push(setTimeout(f, s * 1000));
  function rest(){{
    pending.forEach(clearTimeout); pending = [];
    screen.classList.remove('done'); setText('rz_title', title);
    for (const r of all){{
      setGroup(r.strip, 'dur-', null); r.strip.classList.remove('whirl', 'spin'); r.root.classList.remove('done');
      r.cells.forEach(c => c.classList.remove('won'));
    }}
    cards.forEach(c => c?.classList.remove('in', 'won')); chest?.classList.remove('shake', 'open');
  }}
  function draw(count, seconds){{
    cards.forEach((c, p) => {{
      if (!c) return;
      c.classList.toggle('hidden', p >= count); if (p >= count) return;
      const [name, icon] = items[p][Math.floor(Math.random() * items[p].length)], pic = el(`rz_card_${{p}}_icon`);
      setText(`rz_card_${{p}}_name`, name); setText(`rz_card_${{p}}_label`, labels[p]);
      setGroup(pic, 'icon-', icon); pic.classList.remove('hidden');
      setGroup(c, 'style-', STYLES[Math.floor(Math.random() * STYLES.length)]);
    }});
    let first = 0.5;
    if (mode === 'chest'){{
      later(first, () => chest.classList.add('shake'));
      later(first + 1.25, () => {{ chest.classList.remove('shake'); chest.classList.add('open'); }});
      first += 1.5;
    }}
    const settle = {{ chest: 0.45, cards: 0.38, cascade: 0.28 }}[mode];
    const step = Math.min(0.8, Math.max(0.25, (seconds - (first - 0.5)) / count));
    for (let p = 0; p < count; p++){{
      later(first + p * step, () => cards[p].classList.add('in'));
      later(first + p * step + settle, () => cards[p].classList.add('won'));
    }}
    later(first + (count - 1) * step + settle + 0.25, () => {{ screen.classList.add('done'); setText('rz_title', 'Pouvoirs verrouillés'); }});
  }}
  function roll(count, seconds){{
    rest();
    setGroup(screen, 'reels-', count); setGroup(screen, 'mode-', mode || null); screen.classList.toggle('blur', blur && !mode);
    if (mode) return draw(count, seconds);
    all.forEach((r, p) => {{
      r.root.classList.toggle('hidden', p >= count); if (r.join) r.join.classList.toggle('hidden', p >= count);
      const pool = [...new Map(items[p].map(i => [i[0], i])).values()].sort(() => Math.random() - .5);
      r.cells.forEach((c, n) => {{ const [name, icon] = pool[n % pool.length];
        c.querySelector('[data-var]').textContent = name; setGroup(c.querySelector('.rz-cell-icon'), 'icon-', icon); }});
      setGroup(r.cells[WIN], 'style-', STYLES[Math.floor(Math.random() * STYLES.length)]);
    }});
    let last = 0;
    all.slice(0, count).forEach((r, p) => {{
      const tenths = Math.min(120, Math.round(seconds * 10) + 5 * p), stop = 0.5 + tenths / 10 + 0.1; last = stop;
      const whirl = land > 0 && tenths / 10 - land >= 0.25 ? tenths / 10 - land : 0;
      later(0.45, () => setGroup(r.strip, 'dur-', tenths - Math.round(whirl * 10)));
      later(0.5, () => r.strip.classList.add(whirl > 0 ? 'whirl' : 'spin'));
      if (whirl > 0) later(0.5 + whirl, () => {{ r.strip.classList.remove('whirl'); r.strip.classList.add('spin'); }});
      later(stop, () => {{ r.root.classList.add('done'); r.cells[WIN].classList.add('won'); }});
    }});
    later(last, () => {{ screen.classList.add('done'); setText('rz_title', 'Pouvoirs verrouillés'); }});
  }}
  const h = document.createElement('h3'); h.textContent = 'Tirage'; el('texts').previousElementSibling.before(h);
  const box = document.createElement('div'); box.className = 'tools'; h.after(box);
  let count = 2, seconds = 4, land = 2;
  const button = (text, f) => {{ const b = document.createElement('button'); b.textContent = text; b.onclick = () => f(b); box.appendChild(b); return b; }};
  button('▶ Lancer', () => roll(count, seconds));
  const pickers = [1, 2, 3, 4, 5, 6, 7, 8].map(n => button(String(n), () => {{ count = n; pickers.forEach((b, i) => b.classList.toggle('on', i + 1 === n)); roll(count, seconds); }}));
  pickers[1].classList.add('on');
  const speeds = [['Rapide', 2], ['Normal', 4], ['Lent', 7]].map(([t, v]) => button(t, () => {{ seconds = v; speeds.forEach((b, i) => b.classList.toggle('on', i === [2, 4, 7].indexOf(v))); roll(count, seconds); }}));
  speeds[1].classList.add('on');
  const kinds = [['Boîte à items', 2], ['Défilement', 0]].map(([t, v]) => button(t, () => {{ land = v; kinds.forEach((b, i) => b.classList.toggle('on', i === [2, 0].indexOf(v))); roll(count, seconds); }}));
  kinds[0].classList.add('on');
  const modes = [['Rouleaux', ''], ['Coffre', 'chest'], ['Cartes', 'cards'], ['Cascade', 'cascade']].map(([t, v]) => button(t, () => {{ mode = v; modes.forEach((b, i) => b.classList.toggle('on', ['', 'chest', 'cards', 'cascade'][i] === v)); roll(count, seconds); }}));
  modes[0].classList.add('on');
  button('Flou', b => {{ blur = !blur; b.classList.toggle('on', blur); roll(count, seconds); }});
  button('Repos', rest);
}}

</script></body></html>
"""


def concrete(contract, params, template: str) -> list[tuple[str, dict[str, str]]]:
    """Every id of a template with the placeholder values that made it, in expansion order."""
    keys = [k for k in contract.repeat if "{" + k + "}" in template]
    out = []
    for cid in contract.expand(template, params):
        pattern = re.escape(template)
        for k in keys:
            pattern = pattern.replace(re.escape("{" + k + "}"), f"(?P<{k}>[a-z0-9]+)")
        m = re.fullmatch(pattern, cid)
        out.append((cid, m.groupdict() if m else {}))
    return out


def shown(contract, params, values: dict[str, str], component: str, placement: str | None) -> bool:
    """Whether an instance shows at first: its placement is the chosen one, its counters within the pool budget."""
    budget = POOL_SHOW.get(component, 3)
    for key, value in values.items():
        param = contract.repeat[key]
        if isinstance(params[param], list):
            if value != placement:
                return False
        elif int(value) >= budget:
            return False
    return True


def start_state(contract, params, panels: list[dict], component: str) -> tuple[list[list], list[dict]]:
    """[id, add, remove] for each panel after a Show, and the placement axes the page can switch between."""
    axes = [k for k, param in contract.repeat.items() if isinstance(params[param], list)]
    placement = None
    if axes:
        values = params[contract.repeat[axes[0]]]
        placement = PREFERRED.get(component, values[0])
    start, switch = [], {}
    for p in panels:
        hideable = any(f == "hidden" for f in p["flags"])
        for cid, values in concrete(contract, params, p["template"]):
            if cid not in p["ids"]:
                continue
            on = shown(contract, params, values, component, placement)
            if axes and axes[0] in values and hideable:
                counters_ok = shown(contract, params, {k: v for k, v in values.items() if k != axes[0]}, component, None)
                if counters_ok:
                    switch.setdefault(values[axes[0]], []).append(cid)
            # What the kit always writes on a Show: the neutral style, a default size or shape, a half-full gauge.
            add = []
            for g in p["groups"]:
                if not g["numeric"] and g["prefix"] in CYCLE:
                    counters = [int(v) for v in values.values() if v.isdigit()]
                    add.append(g["prefix"] + g["options"][(counters[-1] if counters else 0) % len(g["options"])])
                elif not g["numeric"]:
                    pick = next((o for o in DEFAULT_OPTIONS if o in g["options"]), None)
                    if pick:
                        add.append(g["prefix"] + pick)
                elif g["prefix"] in ("step-", "p-", "hold-", "cd-"):
                    add.append(f"{g['prefix']}{round(g['min'] + 0.6 * (g['max'] - g['min']))}")
            if on:
                add += [f for f in p["flags"] if f in REVEAL]
            start.append([cid, add, ["hidden"] if on else []])
    start += PRESETS.get(component, [])
    axis = [{"name": axes[0], "values": params[contract.repeat[axes[0]]], "current": placement, "ids": switch}] if axes else []
    return start, axis


def text_specs(contract, params, component: str) -> list[dict]:
    """Each text slot of the contract with its concrete vars and their starting text."""
    specs = []
    by = SAMPLES_BY.get(component, {})
    for spec in contract.texts:
        if spec.extra:
            continue
        vars_ = []
        for i, (cvar, values) in enumerate(concrete(contract, params, spec.var)):
            given = by.get(spec.var)
            if isinstance(given, dict):
                # Keyed by the first placeholder (a side, a reel): each its own texts.
                first = next(iter(values.values()), None)
                given = given.get(first)
            counters = [int(v) for k, v in values.items() if not isinstance(params[contract.repeat[k]], list)]
            index = counters[-1] if counters else i
            if isinstance(given, list):
                text = given[index % len(given)]
            elif isinstance(given, str):
                text = given
            else:
                text = sample(cvar)
            vars_.append([cvar, text])
        specs.append({"var": spec.var, "doc": spec.doc, "vars": vars_})
    return specs


RZ_ICONS = (["helmet", "fist", "lightning", "muscle", "turtle_shell", "fangs", "cat_eye", "footstep_mute"],
            ["ghost", "defibrillator", "rewind", "teleport", "lightning", "x_ray", "web", "rotate_360"])
"""Randomizer cells: passive reels (even), active reels (odd)."""

PRESETS: dict[str, list[list]] = {
    "compass": [["cp_strip", ["hd-110"], []], ["cp_pin_0", ["rel-26", "kind-zone"], []], ["cp_pin_1", ["rel-48", "kind-skull", "style-danger"], []],
                ["cp_pin_2", ["edge-r", "kind-crate", "style-gold"], []]],
    "minimap": [["mm_frame", [], ["hidden"]], ["mm_map", ["map-de_dust2"], []],
                ["mm_mark_0", ["x-260", "kind-self"], ["hidden"]], ["mm_mark_0_y", ["y-560"], []], ["mm_mark_0_icon", ["rot-72"], []],
                ["mm_mark_1", ["x-520", "kind-mate"], ["hidden"]], ["mm_mark_1_y", ["y-300"], []], ["mm_mark_1_icon", ["rot-120"], []],
                ["mm_mark_2", ["x-600", "kind-loot"], ["hidden"]], ["mm_mark_2_y", ["y-160"], []],
                ["mm_mark_3", ["x-150", "kind-npc-boss"], ["hidden"]], ["mm_mark_3_y", ["y-200"], []],
                ["mm_zone_next", ["x-420"], ["hidden"]], ["mm_zone_next_y", ["y-360"], []], ["mm_zone_next_ring", ["r-200"], []],
                ["mm_zone_cur", ["x-400"], ["hidden"]], ["mm_zone_cur_y", ["y-380"], []], ["mm_zone_cur_ring", ["r-330"], []]],
    "overlay": [["ov_fx", ["fx-freeze"], []]],
    # Power pictures (last in uikit_icons.css, so they win over the cycled ones), a bar only on the cooldown.
    "hint": [*[[f"h_{p}_{n}_icon", [f"icon-{name}"], []] for p in ("l", "r") for n, name in enumerate(["teleport", "fist", "rewind"])],
             *[[f"h_{p}_{n}", [style], []] for p in ("l", "r") for n, style in enumerate(["style-success", "style-warn", "style-info"])],
             *[[f"h_{p}_{n}_bar", ["hidden"], []] for p in ("l", "r") for n in (0, 1)]],
    "status": [["st_0", ["style-success"], []], ["st_0_icon", ["icon-rewind"], []], ["st_0_bar", ["hidden"], []],
               ["st_1", ["style-warn", "has-bar"], []], ["st_1_icon", ["icon-ghost"], []],
               ["st_2", ["style-info"], []], ["st_2_icon", ["icon-shield"], []], ["st_2_bar", ["hidden"], []],
               ["st_3", ["style-info", "has-bar"], []], ["st_3_icon", ["icon-speed"], []],
               ["st_4", ["style-danger"], []], ["st_4_icon", ["icon-fangs"], []], ["st_4_bar", ["hidden"], []],
               ["st_5", ["style-success"], []], ["st_5_icon", ["icon-radar"], []], ["st_5_bar", ["hidden"], []]],
    "loadout": [["ld_screen", ["style-info"], []], ["ld_0", ["style-info"], []], ["ld_1", ["style-info"], []],
                ["ld_0_icon", ["icon-lightning"], []], ["ld_1_icon", ["icon-rewind"], []],
                ["ld_0_fact_0", ["hidden"], []], ["ld_0_fact_1", ["hidden"], []]],
    # Eight reels at their stop (the cells before and after the frame show), sized by reels-8.
    "randomizer": [["rz_screen", ["style-info", "reels-8"], []],
                   *[[f"rz_{p}_strip", ["spin"], []] for p in range(8)],
                   *[[f"rz_{p}_cell_{n}_icon", [f"icon-{RZ_ICONS[p % 2][(n + p) % 8]}"], ["hidden"]]
                     for p in range(8) for n in range(16)]],
    # The big map is interactive (MinimapLayout.Interactive): the mate, the loot and the boss are clickable.
    "uikit_bigmap": [["mm_mark_1", ["click"], []], ["mm_mark_2", ["click"], []], ["mm_mark_3", ["click"], []],
                     ["mm_frame", ["draw"], []]],
    # A prompt's accent is gold unless told otherwise (ActionPrompt.Style).
    "action": [[f"ac_{p}_{n}", ["style-gold"], []] for p in ("r", "l", "t", "b", "bc") for n in range(3)],
    "inventory": [["inv_0", ["selected"], []], ["inv_4", ["depleted"], []],
                  *[[f"inv_{i}_icon", [f"item-{name}"], []] for i, name in
                    enumerate(["ammo", "medkit", "bandage", "battery", "grenade", "flashlight_on"])]],
    # One row per state: self with kevlar and helmet, kevlar, reviving, down, dead; then five more for the 10-row pool.
    "squad": [["sq_0", ["st-alive", "hp-hi", "self", "helmet", "style-yellow"], []], ["sq_0_hp", ["step-20"], []],
              ["sq_1", ["st-alive", "hp-hi", "style-red"], []], ["sq_1_hp", ["step-13"], []],
              ["sq_2", ["st-revive", "style-green", "no-armor"], []], ["sq_2_rev", ["dur-5", "run"], []],
              ["sq_3", ["st-down", "hp-mid", "style-blue", "no-armor"], []], ["sq_3_hp", ["step-6"], []],
              ["sq_4", ["st-dead", "style-pink", "no-armor"], []], ["sq_4_hp", ["step-0"], []],
              ["sq_5", ["st-alive", "hp-hi", "helmet", "style-orange"], []], ["sq_5_hp", ["step-18"], []],
              ["sq_6", ["st-alive", "hp-mid", "helmet", "style-cyan"], []], ["sq_6_hp", ["step-9"], []],
              ["sq_7", ["st-alive", "hp-hi", "style-purple"], []], ["sq_7_hp", ["step-20"], []],
              ["sq_8", ["st-alive", "hp-mid", "style-white", "no-armor"], []], ["sq_8_hp", ["step-6"], []],
              ["sq_9", ["st-dead", "style-gold", "no-armor"], []], ["sq_9_hp", ["step-0"], []]],
    # The kit shows the single player (rc_solo + rc_stats) or the rows, never both: the squad here, solo by the flags.
    "recap": [["rc_solo", ["hidden"], []], ["rc_stats", ["hidden"], []], ["rc_rows", [], ["hidden"]]],
}


def build(path: Path, contracts: ContractSet) -> dict | None:
    text = path.read_text(encoding="utf-8")
    marker = Marker.find(text)
    if marker is None:
        return None
    contract = contracts[marker.component]
    params = contract.resolve(marker.overrides)
    root = ET.fromstring(text)

    raw_css = ""
    for inc in root.iter("include"):
        css = STYLES / Path(inc.get("src", "")).name.replace(".vcss_c", ".css")
        if css.is_file():
            raw_css += css.read_text(encoding="utf-8") + "\n"
    web_css = scope(translate(raw_css))

    specs = text_specs(contract, params, contract.component)
    texts: dict[str, str] = {cvar: text for spec in specs for cvar, text in spec["vars"]}
    out: list[str] = []
    for child in root:
        if child.tag not in ("styles", "scripts", "snippets"):
            render(child, out, texts)

    ids = {e.get("id") for e in root.iter() if e.get("id")}
    classes = css_classes(raw_css)
    panels = controls(contract, params, ids, classes)
    start, axis = start_state(contract, params, panels, contract.component)
    base = re.sub(r"^uikit_(dark)_", "uikit_", path.stem)
    start += PRESETS.get(base, [])
    # A preset picture replaces the one the pool cycling gave the panel, rather than sitting beside it.
    picked = {(cid, cls.split("-")[0] + "-") for cid, add, _ in PRESETS.get(contract.component, []) for cls in add
              if any(cls.startswith(prefix) for prefix in CYCLE)}
    for entry in start:
        preset_ids = {cid for cid, _ in picked}
        if entry[0] in preset_ids and entry not in PRESETS.get(contract.component, []):
            entry[1] = [cls for cls in entry[1] if (entry[0], cls.split("-")[0] + "-") not in picked]
    data = {"texts": specs, "panels": panels, "start": start, "axis": axis,
            "empties": [cvar for spec in specs for cvar, text in spec["vars"] if not text]}
    # The layout's anonymous root and the uikit_*_root wrapper start hidden in the file: shown here.
    for e in root.iter():
        if e.get("id", "").endswith("_root"):
            data["start"].insert(0, [e.get("id"), [], ["hidden"]])
    theme = "dark" if path.stem.startswith("uikit_dark_") else "night"
    return {
        "theme": theme,
        "twin": base if theme == "dark" else ("uikit_dark_" + path.stem[len("uikit_"):] if path.stem.startswith("uikit_") else None),
        "name": path.stem,
        "component": contract.component,
        "summary": contract.summary,
        "css": web_css,
        "body": "".join(out),
        "data": data,
    }


def main() -> None:
    contracts = ContractSet.load()
    OUT.mkdir(parents=True, exist_ok=True)
    pages = [p for p in (build(path, contracts) for path in sorted(LAYOUTS.glob("*.xml"))) if p]
    names = {p["name"] for p in pages}
    for page in pages:
        same = [p for p in pages if p["theme"] == page["theme"]]
        i = same.index(page)
        page["prev"], page["next"] = same[i - 1]["name"], same[(i + 1) % len(same)]["name"]
        twin = page["twin"] if page["twin"] in names else None
        page["themebtn"] = (f'<a href="{twin}.html">Thème : {"Dark" if page["theme"] == "night" else "Night"}</a>' if twin else "")
    for page in pages:
        prev, nxt = page["prev"], page["next"]
        (OUT / f"{page['name']}.html").write_text(PAGE.format(
            title=page["name"], summary=html.escape(page["summary"]), css=page["css"], body=page["body"],
            data=json.dumps(page["data"], ensure_ascii=False), prev=prev, next=nxt, themebtn=page["themebtn"]), encoding="utf-8")
    manifest = [{"name": p["name"], "theme": p["theme"], "component": p["component"], "summary": p["summary"]} for p in pages]
    (OUT / "manifest.js").write_text("window.INGAME = " + json.dumps(manifest, ensure_ascii=False, indent=1) + ";\n",
                                     encoding="utf-8")
    print(f"wrote {len(pages)} page(s) to {OUT}")


if __name__ == "__main__":
    main()
