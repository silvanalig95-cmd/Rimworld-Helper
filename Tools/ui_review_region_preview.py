#!/usr/bin/env python3
"""
A design preview of the region window's review for looks (docs/ui-review/region.md; Source/ColonyCouncil/UI/UiKitRegion.cs
and the pages it changed), drawn with Pillow in Rimfolk's own look as before and after strips, one pair for each change: a
world event's changes as chips with the game's picture of what they name and their signed amount; the weather's chips with
the colony's crop, solar panels and wind turbines; Here and away with each person by their face and a caravan by its own
icon with its people as a band of faces and the town it heads for by its chip; the web of who stands with whom with each
people's icon in its colour; a town on a people's Towns tab with its head by their face; a town's row in the Map's Stance
list with the faces of its people known by name; World history's lines with the people each is about.

The palette is read from UI/SkinMath.cs, the words from the English language files, Rimfolk's glyphs from
Textures/ColonyCouncil/Icons and the peoples' icons from Textures/ColonyCouncil/Peoples (tinted in their colours as the game
tints them), and the game's own icons (silver, wood, herbal medicine, a rice plant, a solar generator, a wind turbine) come
through Tools/preview_icons.py. It is not the game's own rendering: the portraits and the game's caravan icon are drawn as
simple stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): the Kiln Guild's town of Ashford in a hard winter, a caravan of the colony's on the
way there, two visitors at the colony, the colony's rice and its panels and turbines on a wet day.

    python3 Tools/ui_review_region_preview.py       # writes docs/ui-review-region-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

from preview_icons import icon as game_icon

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
PEOPLES = os.path.join(ROOT, "Textures", "ColonyCouncil", "Peoples")
OUT = os.path.join(ROOT, "docs", "ui-review-region-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
kit_math = read("UI/UiKitRegionMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def fconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", kit_math)
    return float(m.group(1))


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe", "Soon", "Danger", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def frac(r, g, b):
    return (int(r * 255), int(g * 255), int(b * 255), 255)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, BAD = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"])
WARM = GOOD
MAP_GROUND = rgb("#141618")

# The sample's peoples: Rimfolk's own, with their icons and the first colour of their spectrum (Defs/PeopleDefs).
PEOPLE = {
    "Kiln Guild": ("KilnGuild", frac(0.74, 0.54, 0.12)),
    "river folk": ("RiverFolk", frac(0.06, 0.36, 0.60)),
    "road league": ("League", frac(0.16, 0.50, 0.54)),
    "Ashen Banner": ("AshenBanner", frac(0.52, 0.50, 0.47)),
    "lantern wardens": ("Wardens", frac(0.58, 0.13, 0.09)),
    "Mossborn": ("Mossborn", frac(0.24, 0.36, 0.14)),
    "herding folk": ("Herders", frac(0.66, 0.36, 0.20)),
    "Choir of the Spire": ("Choir", frac(0.74, 0.70, 0.86)),
}

WORDS = {}
for f in os.listdir(os.path.join(ROOT, "Languages", "English", "Keyed")):
    if f.endswith(".xml"):
        try:
            for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
                WORDS[e.tag] = e.text or ""
        except ET.ParseError:
            pass


def K(key, *pos, **args):
    s = WORDS[key]
    for i, v in enumerate(pos):
        s = s.replace("{%d}" % i, str(v))
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def cap(s):
    return s[:1].upper() + s[1:]


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
SMALL_B = font(14, True)

GAP = 24
COL = 700
W = GAP * 3 + COL * 2
H = 1760
img = Image.new("RGB", (W, H), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
_icon_cache = {}


def tinted(path, size, color):
    key = (path, int(size), color)
    if key not in _icon_cache:
        if not os.path.exists(path):
            _icon_cache[key] = None
        else:
            im = Image.open(path).convert("RGBA")
            im.thumbnail((int(size), int(size)), Image.LANCZOS)
            sq = Image.new("RGBA", (int(size), int(size)), (0, 0, 0, 0))
            sq.paste(im, ((int(size) - im.width) // 2, (int(size) - im.height) // 2), im)
            t = Image.new("RGBA", sq.size, color[:3] + (255,))
            t.putalpha(Image.eval(sq.split()[3], lambda v: v * color[3] // 255))
            _icon_cache[key] = t
    return _icon_cache[key]


def glyph(name, x, y, size, color):
    """One of Rimfolk's glyphs, tinted as UiKit.Icon tints it."""
    im = tinted(os.path.join(ICONS, name + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def people_icon(name, x, y, size, town=False):
    """A people's icon (or its town's world icon) in its colour, as the game draws FactionIcon and ExpandingIcon."""
    tex, color = PEOPLE[name]
    im = tinted(os.path.join(PEOPLES, tex + ("Town" if town else "") + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def thing(key, x, y, size):
    """The game's own icon of a thing (Tools/preview_icons.py); a grey square where it can't be had."""
    im = game_icon(key, int(size))
    if im is None:
        rbox(x + 2, y + 2, size - 4, size - 4, alpha(FAINT, 0.4), None, 3)
        return
    img.paste(im, (int(x), int(y)), im)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c)


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


def ring(cx, cy, r, c, width=2):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=width)


PILL_H = 18


def pill(x, y, label, color, glyph_name=None, max_w=None):
    """UiKit.Pill: a small frame, its glyph in its colour (or a dot), its words in ink."""
    w = tw(label, TINY) + (26 if glyph_name else 22)
    if max_w:
        w = min(w, max_w)
    rbox(x, y, w, PILL_H, RAISED, EDGE, 6)
    if glyph_name:
        glyph(glyph_name, x + 5, y + 3, 12, color)
        text(x + 20, y + 3, label, TINY, INK, w - 22)
    else:
        disc(x + 9, y + 9, 3, color)
        text(x + 16, y + 3, label, TINY, INK, w - 18)
    return w


def change_chip(x, y, amount, rest, draw_pic, sign):
    """UiKitRegion.ChangePill: the game's picture, the signed amount in the colour of up or down, what it is in ink."""
    side = PILL_H - 4
    w = 6 + side + 4 + tw(amount, TINY) + 3 + tw(rest, TINY) + 7
    rbox(x, y, w, PILL_H, RAISED, EDGE, 6)
    draw_pic(x + 5, y + 2, side)
    tx = x + 5 + side + 3
    text(tx, y + 3, amount, TINY, GOOD if sign > 0 else BAD if sign < 0 else FAINT)
    tx += tw(amount, TINY) + 4
    text(tx, y + 3, rest, TINY, INK)
    return w


def picture_pill(x, y, label, color, draw_pic):
    """UiKitRegion.PicturePill: the dot of its colour, the game's picture, its words in ink."""
    side = PILL_H - 4
    w = tw(label, TINY) + 12 + 9 + side + 3
    rbox(x, y, w, PILL_H, RAISED, EDGE, 6)
    disc(x + 9, y + 9, 3, color)
    draw_pic(x + 15, y + 2, side)
    text(x + 15 + side + 3, y + 3, label, TINY, INK)
    return w


def face(x, y, s, ring_c, skin=(196, 160, 128, 255), hair=(70, 52, 40, 255), alpha_=1.0):
    """A stand-in for a portrait (UiKit.Portrait): a disc of the ground, a head and shoulders, ringed in its colour."""
    cx, cy, r = x + s / 2, y + s / 2, s / 2
    disc(cx, cy, r, alpha(ring_c, 0.9 * alpha_))
    disc(cx, cy, r - 1.5, alpha((52, 58, 64, 255), alpha_))
    hr = s * 0.2
    d.pieslice([cx - s * 0.34, cy + s * 0.12, cx + s * 0.34, cy + s * 0.75], 180, 360, fill=alpha((90, 110, 140, 255), alpha_))
    disc(cx, cy - s * 0.06, hr, alpha(skin, alpha_))
    d.pieslice([cx - hr - 1, cy - s * 0.06 - hr - 1, cx + hr + 1, cy - s * 0.06 + hr * 0.6], 180, 360, fill=alpha(hair, alpha_))


def caravan_icon(x, y, s, color):
    """A stand-in for the game's caravan icon on the world map (Caravan.ExpandingIcon), in the colony's colour."""
    d.rounded_rectangle([x + s * 0.12, y + s * 0.28, x + s * 0.88, y + s * 0.68], radius=int(s * 0.18), fill=color)
    d.rectangle([x + s * 0.12, y + s * 0.52, x + s * 0.88, y + s * 0.68], fill=color)
    disc(x + s * 0.3, y + s * 0.76, s * 0.11, color)
    disc(x + s * 0.7, y + s * 0.76, s * 0.11, color)
    disc(x + s * 0.3, y + s * 0.76, s * 0.05, MAP_GROUND)
    disc(x + s * 0.7, y + s * 0.76, s * 0.05, MAP_GROUND)


def icon_button(x, y, name):
    rbox(x, y, 26, 26, RAISED, EDGE, 6)
    glyph(name, x + 5, y + 5, 16, INK)


def thing_chip(x, y, label, draw_pic):
    """UiKit.ThingChip: its picture (a people's icon in their colour), its name as a link."""
    w = 20 + 2 + tw(label, TINY) + 8
    rbox(x, y, w, 20, RAISED, EDGE, 6)
    draw_pic(x + 2, y + 2, 16)
    text(x + 22, y + 3, label, TINY, LINK)
    d.line([x + 22, y + 16, x + 22 + tw(label, TINY) - 2, y + 16], fill=alpha(LINK, 0.5), width=1)
    return w


def zebra(x, y, w, h, i):
    if i % 2 == 1:
        d.rectangle([x, y, x + w, y + h - 1], fill=alpha(INK, 0.03))


# ---------------------------------------------------------------- the frame of each pair

def section(y, title, note):
    text(GAP, y, title, MEDIUM, HEAD)
    text(GAP + tw(title, MEDIUM) + 12, y + 5, note, SMALL, DIM)
    return y + 30


def panels(y, h):
    for i, label in enumerate(("Before", "After")):
        x = GAP + i * (COL + GAP)
        rbox(x, y, COL, h, PANEL, EDGE, 8)
        rbox(x + COL - 62, y - 25, 60, 18, alpha(GOLD if i else FAINT, 0.15), alpha(GOLD if i else FAINT, 0.5), 9)
        text(x + COL - 32 - tw(label, TINY) / 2, y - 23, label, TINY, GOLD if i else FAINT)
    return GAP + 14, GAP * 2 + COL + 14


y = 20
text(GAP, y, "The region window, reviewed for looks", BIG, HEAD)
y += 30
text(GAP, y, "The game's own pictures beside what they name: goods, peoples, towns, caravans and faces. Each pair: the page before the review, then after it.", SMALL, DIM)
y += 34

# ================================================================ 1. World events: what came of it

y = section(y, "World events", K("CC_WEv_CameOf") + ": what a step or an ending changed")
H1 = 92
bx, ax = panels(y, H1)
changes = [
    ("-40", "silver", lambda x, yy, s: thing("silver", x, yy, s), -1),
    ("+100", "wood", lambda x, yy, s: thing("wood", x, yy, s), 1),
    ("+3", "herbal medicine", lambda x, yy, s: thing("herbal medicine", x, yy, s), 1),
    ("+1", K("CC_WS_Moved_Goodwill", "", "the Kiln Guild").strip(), lambda x, yy, s: people_icon("Kiln Guild", x, yy, s), 1),
    ("+6", K("CC_WS_Moved_Fortune", "", "Ashford").strip(), lambda x, yy, s: people_icon("Kiln Guild", x, yy, s, town=True), 1),
]
for i, (x0, after) in enumerate(((bx, False), (ax, True))):
    yy = y + 14
    text(x0, yy, "A hard winter at Ashford", SMALL_B, INK)
    text(x0, yy + 20, "The guild bought wood and herbs from the colony to see the town through the cold.", TINY, FAINT)
    cx, cy = x0, yy + 44
    for amount, rest, pic, sign in changes:
        if after:
            w = change_chip(cx, cy, amount, rest, pic, sign)
        else:
            w = pill(cx, cy, amount + " " + rest, GOOD if sign > 0 else BAD, "TrendUp" if sign > 0 else "TrendDown")
        cx += w + 4
y += H1 + 26

# ================================================================ 2. Weather: the chips of today

y = section(y, "Weather", K("CC_WPage_Today") + ": what the weather does to the colony")
H2 = 74
bx, ax = panels(y, H2)
chips = [
    (K("CC_WPage_Fx_CropsSlow"), SOON, "WxSprout", lambda x, yy, s: thing("Rice plant.png", x, yy, s)),
    (K("CC_WPage_Fx_SolarDim"), COOL, "WxSolar", lambda x, yy, s: thing("Solar generator.png", x, yy, s)),
    (K("CC_WPage_Fx_WindFull"), WARM, "WxTurbine", lambda x, yy, s: thing("Wind turbine.png", x, yy, s)),
    (K("CC_WPage_Fx_FiresOut"), WARM, "WxFireOut", None),
    (K("CC_WPage_Fx_SlowWalk"), COOL, "WxSteps", None),
]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    text(x0, yy, "Rain, for the last 6 hours", SMALL_B, INK)
    cx, cy = x0, yy + 26
    for label, color, g, pic in chips:
        if cx + tw(label, TINY) + 40 > x0 + COL - 28:
            cx, cy = x0, cy + PILL_H + 4
        w = picture_pill(cx, cy, label, color, pic) if after and pic else pill(cx, cy, label, color, g)
        cx += w + 4
y += H2 + 26

# ================================================================ 3. Here and away

y = section(y, "Here and away", "who is here and who is away, by their faces; a caravan by its own icon and its band")
H3 = 336
bx, ax = panels(y, H3)
here_rows = [
    (K("CC_Dip_Here", PAWN="Edda Marsh", PEOPLE="the Kiln Guild", WHY="trading at the colony"), (196, 160, 128, 255), (110, 70, 40, 255)),
    (K("CC_Dip_Here", PAWN="Tamsin Reed", PEOPLE="the river folk", WHY="a guest for the night"), (226, 196, 170, 255), (200, 170, 90, 255)),
]
away_map = (K("CC_Dip_Away_Map", PAWN="Joss", PLACE="the old mine"), (180, 140, 110, 255), (40, 30, 26, 255))
band = ["Ada", "Bram", "Cole", "Dena", "Ewan", "Fern"]
band_skins = [(196, 160, 128, 255), (226, 196, 170, 255), (150, 110, 80, 255), (210, 176, 150, 255), (180, 140, 110, 255), (226, 196, 170, 255)]
caravan = "Caravan of Ada"

for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rw = COL - 28
    text(x0, yy, K("CC_Dip_Here_Title"), SMALL_B, HEAD)
    text(x0 + tw(K("CC_Dip_Here_Title"), SMALL_B) + 8, yy + 2, "2", TINY, FAINT)
    yy += 26
    for words, skin, hair in here_rows:
        if after:
            face(x0 + 8, yy, 28, COOL, skin, hair)
            text(x0 + 44, yy + 6, words, SMALL, COOL)
            yy += 34
        else:
            text(x0 + 8, yy, words, SMALL, COOL)
            yy += 22
    yy += 10
    text(x0, yy, K("CC_Away_Ours"), SMALL_B, HEAD)
    text(x0 + tw(K("CC_Away_Ours"), SMALL_B) + 8, yy + 2, "2" if after else "8", TINY, FAINT)
    yy += 26
    words, skin, hair = away_map
    if after:
        face(x0 + 8, yy, 28, COOL, skin, hair)
        text(x0 + 44, yy + 6, words, SMALL, COOL)
        yy += 38
    else:
        text(x0 + 8, yy, words, SMALL, COOL)
        yy += 22
        for name in band:
            text(x0 + 8, yy, K("CC_Dip_Away_Caravan", PAWN=name, CARAVAN=caravan), SMALL, COOL)
            yy += 20
        yy += 6
    # The caravan's own row.
    line = K("CC_JourneysPg_People", len(band)) + " · " + K("CC_JourneysPg_HeadingTo", PLACE="Ashford")
    if after:
        rh = 58
        zebra(x0 - 4, yy, rw + 8, rh, 1)
        caravan_icon(x0 + 3, yy + 9, 26, rgb("#d8d4c8"))
        text(x0 + 38, yy + 5, caravan, SMALL, HEAD)
        cx = x0 + 38 + tw(caravan, SMALL) + 8
        cx += pill(cx, yy + 6, K("CC_JourneysPg_OnTheMove"), COOL) + 6
        to = K("CC_UiRegion_HeadingTo")
        text(cx, yy + 8, to, TINY, FAINT)
        cx += tw(to, TINY) + 6
        thing_chip(cx, yy + 5, "Ashford", lambda x, yy_, s: people_icon("Kiln Guild", x, yy_, s))
        size, gap_ = fconst("BandFace"), fconst("BandGap")
        fx = x0 + 38
        for i, name in enumerate(band):
            face(fx, yy + 30, size, GOOD if i != 2 else SOON, band_skins[i])
            fx += size + gap_
        icon_button(x0 + rw - 30, yy + 15, "ModeMap")
        text(x0 + 38, yy + rh + 6, "Faces ringed by how each one is; the town by its people's icon in their colour.", TINY, DIM)
    else:
        rh = 46
        glyph("Trader", x0 + 4, yy + 12, 20, GOLD)
        text(x0 + 32, yy + 3, caravan, SMALL, HEAD)
        text(x0 + 32, yy + 24, line, TINY, FAINT)
        icon_button(x0 + rw - 30, yy + 10, "ModeMap")
y += H3 + 26

# ================================================================ 4. Peoples: the web, and a town on the Towns tab

y = section(y, "Peoples", K("CC_PplV_Web").lower() + ", and a town on a people's " + K("CC_PplP_Tab_Towns") + " tab")
H4 = 262
bx, ax = panels(y, H4)
import math

order = list(PEOPLE.keys())
ties = [(-1, 0, "ally"), (-1, 1, "ally"), (-1, 4, "war"), (2, 3, "ally"), (4, 5, "war"), (6, 7, "ally"), (0, 6, "ally")]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    ww = 300
    d.line([x0, yy, x0 + ww, yy], fill=EDGE, width=1)
    text(x0, yy + 3, K("CC_PplV_Web"), TINY, HEAD)
    cxm, cym, rx, ry = x0 + ww / 2, yy + 26 + 92, ww / 2 - 30, 78
    pts = []
    for i in range(len(order)):
        a = -math.pi / 2 + 2 * math.pi * i / len(order)
        pts.append((cxm + rx * math.cos(a), cym + ry * math.sin(a)))
    for a, b, tie in ties:
        pa = (cxm, cym) if a < 0 else pts[a]
        pb = pts[b]
        d.line([pa, pb], fill=alpha(GOOD, 0.75) if tie == "ally" else alpha(BAD, 0.6), width=2 if tie == "ally" else 1)
    disc(cxm, cym, 5, GOLD)
    chosen = 0
    for i, name in enumerate(order):
        px, py = pts[i]
        on = i == chosen
        if after:
            s = fconst("WebIconChosen") if on else fconst("WebIcon")
            disc(px, py, s / 2 + 3, MAP_GROUND)
            people_icon(name, px - s / 2, py - s / 2, s)
            if i == 4:
                ring(px, py, s / 2 + 4, BAD, 1)
            if on:
                ring(px, py, s / 2 + 5, GOLD, 2)
        else:
            s = 12 if on else 9
            disc(px, py, s / 2 + 1.5, MAP_GROUND)
            disc(px, py, s / 2, PEOPLE[name][1])
            if i == 4:
                ring(px, py, s / 2 + 3, BAD, 1)
            if on:
                ring(px, py, s / 2 + 4, GOLD, 2)
    px, py = pts[chosen]
    lab = order[chosen]
    lw = tw(lab, TINY) + 8
    off = 12 if after else 7
    d.rectangle([px - lw / 2, py + off, px + lw / 2, py + off + 15], fill=alpha(GROUND, 0.82))
    text(px - lw / 2 + 4, py + off + 1, lab, TINY, (255, 255, 255, 255))
    text(x0, yy + 26 + 190, K("CC_PplV_WebLegend"), TINY, DIM, ww)

    # A town on the Towns tab.
    tx0, ty = x0 + ww + 24, yy
    tw_ = COL - 28 - ww - 24
    d.line([tx0, ty, tx0 + tw_, ty], fill=EDGE, width=1)
    text(tx0, ty + 3, K("CC_PplP_Tab_Towns") + " of the Kiln Guild", TINY, HEAD)
    ty += 26
    for j, (town, size_, head, ring_c, reach) in enumerate((
            ("Ashford", "a large town", "Edda Marsh, head", GOOD, "A rider takes a letter there in about 2 days."),
            ("Kilnbridge", "a small town", None, None, "A rider takes a letter there in about 5 days."))):
        rh = 48
        zebra(tx0 - 4, ty, tw_ + 8, rh, j)
        people_icon("Kiln Guild", tx0, ty + 6, 26, town=True)
        nx = tx0 + 34
        text(nx, ty + 3, town, SMALL, LINK)
        sx = nx + tw(town, SMALL) + 8
        speaks = K("CC_Route_TownRow_Head", HEAD=head) if head else K("CC_Route_TownRow_NoHead")
        if after and head:
            face(sx, ty + 3, 20, ring_c)
            sx += 24
        text(sx, ty + 6, size_ + " · " + speaks, TINY, FAINT, tx0 + tw_ - sx - 4)
        text(nx, ty + 26, reach, TINY, DIM, tw_ - 40)
        ty += rh
    if after:
        text(tx0, ty + 8, "The head by their face, ringed by how they regard the", TINY, DIM)
        text(tx0, ty + 22, "colony; the lines made once a second, not each frame.", TINY, DIM)
y += H4 + 26

# ================================================================ 5. Map: the Stance and ties list

y = section(y, "Map", K("CC_Lens_Stance") + ", as a list: a town's people known by name")
H5 = 88
bx, ax = panels(y, H5)
notables = [("Edda Marsh", "head", GOOD), ("Corin Vale", "smith", COOL), ("Hale", "priest", BAD)]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    rw = COL - 28
    zebra(x0 - 4, yy, rw + 8, 44, 1)
    people_icon("Kiln Guild", x0 + 2, yy + 7, 28, town=True)
    x = x0 + 40
    text(x, yy + 3, "Ashford", SMALL, HEAD)
    cx = x + tw("Ashford", SMALL) + 8
    rbox(cx, yy + 4, tw("friendly", TINY) + 22, PILL_H, alpha(GOOD, 0.12), alpha(GOOD, 0.5), 6)
    disc(cx + 9, yy + 13, 3, GOOD)
    text(cx + 16, yy + 7, "friendly", TINY, INK)
    dist = "2 days"
    text(x0 + rw - 34 - tw(dist, TINY), yy + 14, dist, TINY, FAINT)
    icon_button(x0 + rw - 28, yy + 9, "ModeMap")
    lx = x
    if after:
        for i, (_, _, rc) in enumerate(notables):
            face(lx, yy + 24, 17, rc, [(196, 160, 128, 255), (150, 110, 80, 255), (226, 196, 170, 255)][i])
            lx += 19
        lx += 3
    line = " · ".join(K("CC_Lens_Notable", NAME=n, TITLE=t) for n, t, _ in notables)
    parts = line.split(" · ")
    for k, p in enumerate(parts):
        name, rest = p.split(", ", 1)
        text(lx, yy + 26, name, TINY, LINK)
        lx += tw(name, TINY)
        text(lx, yy + 26, ", " + rest + (" · " if k < len(parts) - 1 else ""), TINY, FAINT)
        lx += tw(", " + rest + (" · " if k < len(parts) - 1 else ""), TINY)
    if after:
        text(x0, yy + 54, "Faces ringed by how each regards the colony (as the tooltip says in words), never more than a share of the line.", TINY, DIM)
y += H5 + 26

# ================================================================ 6. World history

y = section(y, "World history", K("CC_WHist_Sub"))
H6 = 140
bx, ax = panels(y, H6)
hist = [
    ("Day 12, Winter", "Trend", COOL, "Kiln Guild", "Ashford of the Kiln Guild came through a hard winter."),
    ("Day 9, Winter", "Raid", BAD, "lantern wardens", "The lantern wardens raided Millbrook of the river folk."),
    ("Day 3, Winter", "Visitor", INK, "road league", "Traders of the road league reached the colony."),
    ("Day 28, Fall", "History", INK, None, "The colony sent its first caravan out."),
]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    rw = COL - 28
    date_w = 96
    text_x = date_w + 40 if after else date_w + 22
    for i, (date, g, color, people_, words) in enumerate(hist):
        zebra(x0 - 4, yy, rw + 8, 26, i)
        text(x0 + 4, yy + 5, date, TINY, FAINT)
        glyph(g, x0 + date_w, yy + 6, 14, color)
        if after and people_:
            people_icon(people_, x0 + date_w + 19, yy + 5, 16)
        text(x0 + text_x, yy + 4, words, SMALL, color if color != INK else INK)
        yy += 26
    if after:
        text(x0 + 4, yy + 6, "Each line by the people it is about, in their colour; none for the colony's own lines.", TINY, DIM)
y += H6 + 26

text(GAP, y, "Sample data, drawn from the code's layout and words; the portraits and the game's caravan icon are stand-ins here, the other pictures the game's and Rimfolk's own.", TINY, DIM)
y += 24

img = img.crop((0, 0, W, y))
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT), img.size)
