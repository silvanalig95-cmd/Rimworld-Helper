#!/usr/bin/env python3
"""
A design preview of hired help with the world and goods (Source/ColonyCouncil/Services/HiredBoard.cs, WorldBoard.cs,
WorldWindow.cs), drawn with Pillow in Rimfolk's own look: on the left the Defense window's Hired help view with the third
group of tiles, "The world and goods" (scouts, a guide, a messenger, an order for goods, a commissioned piece), and three
contracts under way as cards (scouts out searching with the ring they search on a small world-map sketch, an order of steel
on the road with the town on the sketch, a longsword being made with the quality hoped for and the craftsman's skill), on
the right the request window for a commissioned piece (the kind, the pieces by their icons, the material, the quality hoped
for as pills and the odds of each quality as a bar, the offer and who hears it). The palette is read from UI/SkinMath.cs,
the words from the English language files, the prices and odds from the knobs in Services/ServiceMath.cs (the quality odds
are HiredWorldMath.QualityOdds, ported), and Rimfolk's glyphs from Textures/ColonyCouncil/Icons, so the preview follows
them. It is not the game's own rendering: the game's icons (silver, steel, a longsword, a parka, a sculpture, an armchair,
the letter, the materials), the peoples' icons, the world map under the sketch and the portraits are drawn as simple
stand-ins where the RimWorld wiki has no copy (Tools/preview_icons.py), and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): two outriders of the Fenwatch Rangers out seven days looking for ruins; an order
of 200 steel from Brackwater of the Saltmere Traders, half paid up front; a good steel longsword commissioned from a guild
smith of the Kiln Guild; a request for a longsword hoped good, posted to anyone.

    python3 Tools/services_world_preview.py       # writes docs/services-world-preview.png

Needs Pillow.
"""
import math
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from preview_icons import paste as game_paste  # the game's own icons from the RimWorld wiki, or None offline

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "services-world-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
knobs = read("Services/ServiceMath.cs")
caller = read("Visitors/CallerMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def array(name):
    m = re.search(r"\b" + name + r"\s*=\s*\{([^}]*)\}", knobs)
    return [float(v.strip().rstrip("f")) for v in m.group(1).split(",")]


def const(name, text_=None):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f?", text_ or knobs)
    return float(m.group(1))


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe", "Soon", "Danger", "Link", "World", "Done")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, WARM, WORLD = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"]), rgb(P["World"])
FENWATCH = rgb("#6f9a5a")  # sample: the Fenwatch Rangers' colour
SALTMERE = rgb("#5a86b0")  # sample: the Saltmere Traders' colour
KILN = rgb("#b07a4a")      # sample: the Kiln Guild's colour
SILVER = rgb("#c9ccd1")

WORDS = {}
for f in ("Rimfolk_Hired.xml", "Rimfolk_Services.xml", "Rimfolk_HiredWork.xml", "Rimfolk_HiredWorld.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def cap(s):
    return s[:1].upper() + s[1:]


# ---------------------------------------------------------------- the rules, from the knobs (HiredWorldMath, ported)

MED = 1  # the sample peoples are medieval


def round10(v):
    return max(10, int(round(v / 10.0)) * 10)


QUALITY = ["Awful", "Poor", "Normal", "Good", "Excellent", "Masterwork", "Legendary"]
QUALITY_VALUE = array("QualityValue")
MARKUP = const("CommissionFactor", caller)
CENTER = [0.7, 1.1, 1.5, 1.8, 2.0, 2.2, 2.4, 2.6, 2.8, 2.95, 3.1, 3.25, 3.4, 3.5, 3.6, 3.7, 3.8, 3.9, 4.0, 4.1, 4.2]


def phi(z):
    return 0.5 * (1.0 + math.erf(z / math.sqrt(2.0)))


def spread(c, lower, upper):
    def cdf(x):
        if x == -math.inf:
            return 0.0
        if x == math.inf:
            return 1.0
        return phi((x - c) / (lower if x <= c else upper))
    out = []
    for q in range(6):
        lo = -math.inf if q == 0 else q
        hi = math.inf if q == 5 else q + 1
        out.append(max(0.0, cdf(hi) - cdf(lo)))
    return out


def quality_odds(skill):
    c = CENTER[max(0, min(20, skill))]
    first, again = spread(c, 0.6, 0.8), spread(c, 0.6, 0.95)
    odds = [first[q] + first[5] * 0.5 * again[q] for q in range(5)]
    odds.append(first[5] * 0.5 + first[5] * 0.5 * again[5])
    odds.append(0.0)
    return odds


def skill_factor(skill):
    step, low, high = const("SkillRateStep"), const("SkillRateLow"), const("SkillRateHigh")
    return max(low, min(high, 1 + (skill - 10) * step))


def commission_price(normal, quality, skill):
    worth = normal * QUALITY_VALUE[quality] / QUALITY_VALUE[2]
    return max(10, round10(worth * MARKUP * skill_factor(skill)))


scout_day = array("ScoutDayWageByAge")[MED]
scout_fee = array("ScoutFindFeeByAge")[MED]
guide_day = array("GuideDayWageByAge")[MED]
msg_trip = round10(array("MessengerFeeByAge")[MED] + array("MessengerDayWageByAge")[MED] * 1)
haul_day = array("HandDayWageByAge")[MED]
road_fee = round10(1 * haul_day * (2 * 20 / const("HaulTilesPerDay") + 1))
sword_normal = 255  # a steel longsword at normal quality, about (the game's own worth of its steel and work)
sword_price = commission_price(sword_normal, 3, 11)
steel_price = int(round(380 * const("TownSells")))
steel_road = round10(2 * haul_day * (2 * 10 / const("HaulTilesPerDay") + 1))

# ---------------------------------------------------------------- drawing

def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

W_BOARD, W_WIN, GAP, H = 900, 600, 24, 1330
img = Image.new("RGB", (W_BOARD + W_WIN + GAP * 3, H), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def icon(name, x, y, size, color):
    key = (name, int(size))
    if key not in icon_cache:
        path = os.path.join(ICONS, name + ".png")
        icon_cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = icon_cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c)


def wrap(s, f, width):
    lines, cur = [], ""
    for word in s.split(" "):
        t = (cur + " " + word).strip()
        if cur and tw(t, f) > width:
            lines.append(cur)
            cur = word
        else:
            cur = t
    lines.append(cur)
    return lines


def para(x, y, s, f=SMALL, c=INK, width=400):
    yy = y
    for ln in wrap(s, f, width):
        d.text((x, yy), ln, font=f, fill=c)
        yy += LINE[f]
    return yy - y


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


def card(x, y, w, h, accent=None, lit=False):
    rbox(x, y, w, h, RAISED, GOLD if lit else EDGE, 8, 2 if lit else 1)
    if accent:
        rbox(x, y, 4, h, accent, None, 2)


def pill(x, y, label, color):
    w = tw(label, TINY) + 22
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    disc(x + 9, y + 9, 3, color)
    text(x + 16, y + 3, label, TINY, INK)
    return w


# ---------------------------------------------------------------- the game's icons, as stand-ins

def coin(x, y, s=16):
    for i in range(3):
        d.ellipse([x + 1, y + s - 6 - i * 4, x + s - 1, y + s - i * 4], fill=SILVER, outline=(120, 124, 130, 255))


def steel(x, y, s=16):
    k = s / 16
    d.polygon([(x + 2 * k, y + 6 * k), (x + s - 2 * k, y + 6 * k), (x + s - 5 * k, y + 12 * k), (x + 5 * k, y + 12 * k)], fill=rgb("#7a8ea0"), outline=rgb("#4a5a6a"))


def plasteel(x, y, s=16):
    k = s / 16
    d.polygon([(x + 2 * k, y + 6 * k), (x + s - 2 * k, y + 6 * k), (x + s - 5 * k, y + 12 * k), (x + 5 * k, y + 12 * k)], fill=rgb("#a8c8c8"), outline=rgb("#5a7a7a"))


def bar_of(color, edge):
    def draw(x, y, s=16):
        k = s / 16
        d.polygon([(x + 2 * k, y + 6 * k), (x + s - 2 * k, y + 6 * k), (x + s - 5 * k, y + 12 * k), (x + 5 * k, y + 12 * k)], fill=rgb(color), outline=rgb(edge))
    return draw


def sword(x, y, s=16):
    k = s / 16
    d.line([x + 3 * k, y + s - 3 * k, x + s - 3 * k, y + 3 * k], fill=rgb("#c8ccd4"), width=max(2, int(2 * k)))
    d.line([x + 3 * k, y + 9 * k, x + 7 * k, y + 13 * k], fill=rgb("#8a6a3a"), width=max(2, int(2 * k)))


def axe(x, y, s=16):
    k = s / 16
    d.line([x + 4 * k, y + s - 2 * k, x + 11 * k, y + 3 * k], fill=rgb("#8a6a3a"), width=max(2, int(2 * k)))
    d.pieslice([x + 7 * k, y + 1 * k, x + 15 * k, y + 9 * k], 200, 20, fill=rgb("#b0b4bc"))


def spear(x, y, s=16):
    k = s / 16
    d.line([x + 2 * k, y + s - 2 * k, x + s - 4 * k, y + 4 * k], fill=rgb("#8a6a3a"), width=max(1, int(2 * k)))
    d.polygon([(x + s - 1 * k, y + 1 * k), (x + s - 7 * k, y + 4 * k), (x + s - 4 * k, y + 7 * k)], fill=rgb("#c8ccd4"))


def mace(x, y, s=16):
    k = s / 16
    d.line([x + 4 * k, y + s - 2 * k, x + 10 * k, y + 6 * k], fill=rgb("#8a6a3a"), width=max(2, int(2 * k)))
    disc(x + 11 * k, y + 5 * k, 4 * k, rgb("#9aa0a8"))


def bow(x, y, s=16):
    k = s / 16
    d.arc([x + 2 * k, y + 1 * k, x + 14 * k, y + 15 * k], 270, 90, fill=rgb("#8a6a3a"), width=max(2, int(2 * k)))
    d.line([x + 8 * k, y + 1 * k, x + 8 * k, y + 15 * k], fill=rgb("#d8d0c0"), width=1)


def gun(x, y, s=16):
    k = s / 16
    d.polygon([(x + 1 * k, y + s / 2 - 2 * k), (x + s - 1 * k, y + s / 2 - 2 * k), (x + s - 1 * k, y + s / 2 + 1 * k), (x + 7 * k, y + s / 2 + 1 * k), (x + 5 * k, y + s - 3 * k),
               (x + 2 * k, y + s - 3 * k)], fill=rgb("#6a6a70"))


def parka(x, y, s=16):
    k = s / 16
    d.polygon([(x + 5 * k, y + 2 * k), (x + 11 * k, y + 2 * k), (x + 15 * k, y + 7 * k), (x + 13 * k, y + 14 * k), (x + 3 * k, y + 14 * k), (x + 1 * k, y + 7 * k)], fill=rgb("#7a6a4a"))


def sculpture(x, y, s=16):
    k = s / 16
    rbox(x + 4 * k, y + 12 * k, 8 * k, 3 * k, rgb("#8a8a8a"), None, 1)
    d.ellipse([x + 5 * k, y + 2 * k, x + 11 * k, y + 12 * k], fill=rgb("#c8c0b0"))


def chair(x, y, s=16):
    k = s / 16
    rbox(x + 3 * k, y + 2 * k, 10 * k, 7 * k, rgb("#8a5a3a"), None, 2)
    rbox(x + 2 * k, y + 8 * k, 12 * k, 5 * k, rgb("#a06a42"), None, 2)


def letter(x, y, s=16):
    k = s / 16
    rbox(x + 1 * k, y + 3 * k, s - 2 * k, s - 6 * k, rgb("#e8e0c8"), rgb("#8a8270"), 2)
    d.line([x + 1 * k, y + 3 * k, x + s / 2, y + 9 * k, x + s - 1 * k, y + 3 * k], fill=rgb("#8a8270"), width=1)


def ruins(x, y, s=16):
    k = s / 16
    for i, hh in enumerate((9, 5, 7)):
        d.rectangle([x + (2 + i * 4.5) * k, y + (15 - hh) * k, x + (5 + i * 4.5) * k, y + 15 * k], fill=rgb("#a08a74"), outline=rgb("#6b5a4a"))


def game_first(key, stand_in):
    """The game's own icon for a thing where the wiki has it (Tools/preview_icons.py), else the drawn stand-in."""
    def draw(x, y, s=16):
        if not game_paste(img, key, x, y, int(s)):
            stand_in(x, y, s)
    return draw


coin = game_first("silver", coin)
steel = game_first("steel", steel)
plasteel = game_first("plasteel", plasteel)
sword = game_first("longsword", sword)
spear = game_first("spear", spear)
mace = game_first("mace", mace)
bow = game_first("short bow", bow)
gun = game_first("revolver", gun)
parka = game_first("parka", parka)
sculpture = game_first("small sculpture", sculpture)
chair = game_first("armchair", chair)


def gl(name, color=None):
    return lambda a, b, c: icon(name, a, b, c, color or HEAD)


def chip(x, y, draw_icon, main, per=None, lit=False):
    """An icon chip (HiredUi.Chip): the thing's own icon, the amount in ink, what it is for in faint ink."""
    w = 22 + 6 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 8
    rbox(x, y, w, 22, PANEL, GOLD if lit else EDGE, 4, 2 if lit else 1)
    draw_icon(x + 4, y + 3, 16)
    text(x + 25, y + 2, main, SMALL, INK)
    if per:
        text(x + 25 + tw(main, SMALL) + 4, y + 6, per, TINY, FAINT)
    return w


def people(x, y, name, color, glyph):
    w = 22 + 10 + tw(name, SMALL)
    rbox(x, y, w, 22, alpha(color, 0.12), alpha(color, 0.45), 6)
    disc(x + 11, y + 11, 8, color)
    text(x + 7 if len(glyph) == 1 else x + 4, y + 4, glyph, TINY, (255, 255, 255, 255))
    text(x + 26, y + 2, name, SMALL, LINK)
    return w


def face(x, y, s, initials, ring, skin_=None):
    disc(x + s / 2, y + s / 2, s / 2, ring)
    disc(x + s / 2, y + s / 2, s / 2 - 2, skin_ or rgb("#6d7480"))
    text(x + s / 2 - tw(initials, TINY) / 2, y + s / 2 - 7, initials, TINY, (230, 230, 230, 255))


def meter(x, y, w, fill, color, label, value, draw_icon=None):
    lx = x
    if draw_icon:
        draw_icon(x, y - 1, 14)
        lx += 18
    text(lx, y, label, TINY, FAINT)
    text(x + w - tw(value, TINY), y, value, TINY, color)
    rbox(x, y + 17, w, 8, alpha(INK, 0.08), EDGE, 4)
    if fill > 0:
        rbox(x + 1, y + 18, max(6, (w - 2) * fill), 6, alpha(color, 0.9), None, 3)


def button(x, y, w, label, dim=False):
    rbox(x, y, w, 26, alpha(GOLD, 0.16) if not dim else RAISED, alpha(GOLD, 0.6) if not dim else EDGE, 6)
    text(x + w / 2 - tw(label, SMALL) / 2, y + 4, label, SMALL, INK if not dim else DIM)


def dots(x, y, lit, color):
    for i in range(3):
        d.rectangle([x + i * 11, y + 5, x + i * 11 + 7, y + 12], fill=color if i < lit else alpha(FAINT, 0.3))


def steps(x, y, words, at):
    sx = x
    for i, s in enumerate(words):
        disc(sx + 6, y + 7, 6, GOLD if i <= at else alpha(FAINT, 0.4))
        text(sx + 16, y, s, TINY, INK if i == at else FAINT)
        sx += tw(s, TINY) + 26
        if i < len(words) - 1:
            d.line([sx - 12, y + 7, sx - 3, y + 7], fill=EDGE, width=2)


def heading(x, y, w, label, count=None, draw_icon=None):
    hx = x
    if draw_icon:
        draw_icon(x, y + 2, 16)
        hx += 22
    text(hx, y + 1, label, SMALL, HEAD)
    if count is not None:
        text(hx + 6 + tw(label, SMALL), y + 3, str(count), TINY, FAINT)
    d.line([x, y + 23, x + w, y + 23], fill=EDGE)
    return 30


def acts(right, y, labels, dim=()):
    ax = right
    for label in labels:
        w = tw(label, SMALL) + 24
        ax -= w
        button(ax, y, w, label, label in dim)
        ax -= 8


def sketch(x, y, s, place, reach=None, half=20.0):
    """WorldBoard.Sketch: the region around home, the cross through home, north marked; home a gold dot; a ring for a reach; the place a dot."""
    rbox(x, y, s, s, alpha(WORLD, 0.07), alpha(WORLD, 0.35), 6)
    # a stand-in for the land: a few blotches
    for bx_, by_, br in ((0.3, 0.35, 0.16), (0.68, 0.62, 0.2), (0.25, 0.75, 0.12)):
        disc(x + s * bx_, y + s * by_, s * br, alpha(rgb("#4a5a3a"), 0.35))
    cx, cy = x + s / 2, y + s / 2
    d.line([x + 8, cy, x + s - 8, cy], fill=alpha(FAINT, 0.25))
    d.line([cx, y + 8, cx, y + s - 8], fill=alpha(FAINT, 0.25))
    text(cx - 3, y + 1, "N", TINY, alpha(FAINT, 0.8))
    scale = (s / 2 - 8) / half
    if reach:
        r = reach * scale
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=alpha(WORLD, 0.8), width=1)
    if place:
        px, py = cx + place[0] * scale, cy - place[1] * scale
        d.line([cx, cy, px, py], fill=alpha(WORLD, 0.5), width=1)
        disc(px, py, 4, WORLD)
    disc(cx, cy, 4, GOLD)


def odds_bar(x, y, w, skill, hoped):
    """WorldBoard.Odds: the odds of each quality as a stacked bar in the game's quality colours, labelled below."""
    colors = [DANGER, SOON, FAINT, GOOD, COOL, GOLD, WARM]
    odds = quality_odds(skill)
    rbox(x, y, w, 12, alpha(INK, 0.08), EDGE, 3)
    bx_ = x + 1
    for q, o in enumerate(odds):
        pw = (w - 2) * o
        if pw <= 0.5:
            continue
        d.rectangle([bx_, y + 1, bx_ + pw, y + 10], fill=alpha(colors[q], 0.95 if q >= hoped else 0.45))
        bx_ += pw
    lx = x
    for q in range(6):
        if odds[q] < 0.005:
            continue
        s = "%s %d%%" % (QUALITY[q], round(odds[q] * 100))
        sw = tw(s, TINY) + 14
        if lx + sw > x + w:
            break
        d.rectangle([lx, y + 20, lx + 8, y + 28], fill=colors[q])
        text(lx + 11, y + 16, s, TINY, INK if q >= hoped else FAINT)
        lx += sw + 6
    return 36, sum(odds[hoped:])


# ---------------------------------------------------------------- the board (left)

bx, by = GAP, GAP
rbox(bx, by, W_BOARD, H - 2 * GAP, PANEL, EDGE, 10)
tx = bx + 12
for label, ic, on in (("Defenses", "Defenses", False), (K("CC_Tab_Hired"), "Promise", True)):
    w = tw(label, SMALL) + 44
    rbox(tx, by + 10, w, 30, RAISED if on else PANEL, GOLD if on else EDGE, 6, 2 if on else 1)
    icon(ic, tx + 8, by + 17, 16, GOLD if on else FAINT)
    text(tx + 30, by + 15, label, SMALL, INK if on else FAINT)
    tx += w + 6
x0, y = bx + 18, by + 56
icon("Promise", x0, y, 28, HEAD)
text(x0 + 38, y - 2, K("CC_Hire_Board_Title"), BIG, INK)
text(x0 + 38, y + 25, K("CC_Hire_Board_Sub"), TINY, FAINT)
stat = K("CC_Hire_Board_Stat", LIVE=3, OPEN=1)
text(bx + W_BOARD - 30 - tw(stat, SMALL), y + 4, stat, SMALL, GOLD)
y += 58
inner = W_BOARD - 36
# The defence tiles and work and skills, folded small here: the preview is about the world and goods.
for title_key, glyph, names in (("CC_Hire_Board_Defence", "Defenses", ("CC_Hire_Ask_Guards", "CC_Hire_Ask_Escort", "CC_Hire_Ask_Bounty")),
                                ("CC_Work_Board_Title", "Making", ("CC_Work_Ask_Builders", "CC_Work_Ask_Harvest", "CC_Work_Ask_Haulers", "CC_Work_Ask_Doctor",
                                                                   "CC_Work_Ask_Teacher", "CC_Work_Ask_Tamer"))):
    y += heading(x0, y, inner, K(title_key), None, gl(glyph))
    per_row = 6
    tile_w = (inner - 10 * (per_row - 1)) / per_row
    for i, key in enumerate(names):
        card(x0 + i * (tile_w + 10), y, tile_w, 30)
        text(x0 + i * (tile_w + 10) + 10, y + 7, K(key), TINY, FAINT, tile_w - 16)
    y += 42
# The world and goods: five tiles, each by its icon, the price from and the act.
y += heading(x0, y, inner, K("CC_Far_Board_Title"), None, gl("Search"))
tile_w, th = (inner - 20) / 3, 148
tiles = ((gl("Search"), "Scouts", "%d" % scout_day, K("CC_Far_Per_ScoutDay")),
         (gl("WevRoads"), "Guide", "%d" % guide_day, K("CC_Hire_Per_DayAway")),
         (letter, "Messenger", "%d" % msg_trip, K("CC_Far_Per_Trip")),
         (gl("Trader"), "Order", "%d" % road_fee, K("CC_Far_Per_RoadFee")),
         (gl("Making"), "Commission", "%d" % commission_price(95, 2, const("CraftSkillLeast")), K("CC_Far_Per_Piece")))
for i, (draw, kind, amount, per) in enumerate(tiles):
    tx, ty = x0 + i % 3 * (tile_w + 10), y + i // 3 * (th + 10)
    card(tx, ty, tile_w, th)
    rbox(tx + 10, ty + 10, 28, 28, PANEL, None, 4)
    draw(tx + 12, ty + 12, 24)
    text(tx + 46, ty + 8, K("CC_Far_Ask_" + kind), SMALL, INK, tile_w - 54)
    para(tx + 46, ty + 28, K("CC_Far_Ask_" + kind + "_Line"), TINY, FAINT, tile_w - 56)
    text(tx + 10, ty + th - 58, K("CC_Hire_Ask_From"), TINY, FAINT)
    chip(tx + 46, ty + th - 62, coin, amount, per if tw(per, TINY) < tile_w - 110 else per.split(",")[0])
    button(tx + 10, ty + th - 34, tile_w - 20, K("CC_Far_Ask_" + kind + "_Act"))
# A note in the empty sixth place: what the preview shows.
tx, ty = x0 + 2 * (tile_w + 10), y + th + 10
rbox(tx, ty, tile_w, th, None, alpha(EDGE, 0.8), 8)
para(tx + 12, ty + 12, "Sample prices for a medieval people, read from the knobs in ServiceMath.cs.", TINY, DIM, tile_w - 24)
y += 2 * (th + 10) + 8

# Under way: three cards (WorldBoard.Card at the wide width).
y += heading(x0, y, inner, K("CC_Hire_Board_UnderWay"), 3)
SK = 84
leftW = inner * 0.56 - SK - 12
mx, mw = x0 + inner * 0.58, inner * 0.42 - 24


def card_top(y_, color, glyph, name, ini, status, status_color, about, draw_kind):
    card(x0, y_, inner, 164, color)
    draw_kind(x0 + 12, y_ + 12, 20)
    cx = x0 + 38 + people(x0 + 38, y_ + 10, name, color, ini) + 8
    pill(cx, y_ + 12, status, status_color)
    text(x0 + 12, y_ + 38, cap(about), SMALL, INK, leftW)


# Scouts out searching: who and what they seek as chips, the ring they search on the sketch.
days, scouts = 7, 2
reach = days * const("ScoutTilesPerDay") / 2
about = K("CC_Far_About_Scouts", COUNT=scouts, SEEK=K("CC_Far_Seek_Ruins"), DAYS=days)
card_top(y, FENWATCH, "FR", "the Fenwatch Rangers", "FR", K("CC_Far_Step_Searching"), GOOD, about, gl("Search"))
cx = x0 + 12
cx += chip(cx, y + 64, gl("People", INK), K("CC_Far_Who_Scouts_medieval", COUNT=scouts)) + 6
chip(cx, y + 64, ruins, cap(K("CC_Far_Seek_Ruins")), K("CC_Far_Card_Reach", TILES=round(reach)))
px = x0 + 12
px += chip(px, y + 96, coin, "%d" % (scout_day * scouts * days), K("CC_Far_Per_DaysOut")) + 8
chip(px, y + 96, coin, "%d" % scout_fee, K("CC_Far_Card_FindFee"))
sketch(x0 + 12 + leftW + 12, y + 36, SK, None, reach, max(20, reach * 1.2))
steps(mx, y + 36, (WORDS["CC_Svc_Step_Taken"], K("CC_Far_Step_Gate"), K("CC_Far_Step_Searching"), K("CC_Far_Step_Back")), 2)
meter(mx, y + 66, mw, 3 / days, WORLD, K("CC_Far_Along_Scouts"), K("CC_Far_Along_Days", DAYS=3), gl("Search"))
acts(x0 + inner - 12, y + 164 - 34, (K("CC_Hire_Act_End"),), (K("CC_Hire_Act_End"),))
y += 174
# An order on the road: the goods by their icon and count, the town, half paid; the town on the sketch.
about = K("CC_Far_About_Order", LOAD="200 steel")
card_top(y, SALTMERE, "ST", "the Saltmere Traders", "ST", K("CC_Far_Step_Road"), GOOD, about, gl("Trader"))
cx = x0 + 12
cx += chip(cx, y + 64, steel, "200", "steel") + 6
chip(cx, y + 64, gl("WevRoads", INK), "Brackwater", K("CC_Far_Win_TownDays", DAYS="1.8"))
order_total = int(round(steel_price * const("OrderAhead"))) + steel_road
half = (order_total + 1) // 2
px = x0 + 12
px += chip(px, y + 96, coin, "%d" % order_total, K("CC_Far_Per_HalfAhead").split(",")[0]) + 8
chip(px, y + 96, coin, "%d" % half, K("CC_Hire_PaidSoFar"))
sketch(x0 + 12 + leftW + 12, y + 36, SK, (7, 6))
steps(mx, y + 36, (WORDS["CC_Svc_Step_Taken"], K("CC_Far_Step_Gathering"), K("CC_Far_Step_Road"), K("CC_Far_Step_Gate")), 2)
meter(mx, y + 66, mw, 0.7, WARM, K("CC_Far_Along_Order"), K("CC_Far_Along_Days", DAYS=1), gl("Trader"))
acts(x0 + inner - 12, y + 164 - 34, (K("CC_Hire_Act_End"),), (K("CC_Hire_Act_End"),))
y += 174
# A commissioned piece being made: the piece by its icon, the quality hoped as a pill, the craftsman's skill.
about = K("CC_Far_About_Commission", PIECE=K("CC_Far_Piece", THING="a steel longsword", QUALITY="good"))
card_top(y, KILN, "KG", "the Kiln Guild", "KG", K("CC_Far_Step_Making"), GOOD, about, gl("Making"))
cx = x0 + 12
rbox(cx, y + 61, 28, 28, PANEL, EDGE, 4)
sword(cx + 3, y + 64, 22)
cx += 34
text(cx, y + 66, "Steel longsword", SMALL, INK)
cx += tw("Steel longsword", SMALL) + 8
cx += pill(cx, y + 68, K("CC_Far_Card_Hoped", QUALITY="Good"), GOOD) + 6
chip(cx, y + 64, sword, "Crafting", "11")
px = x0 + 12
px += chip(px, y + 96, coin, "%d" % sword_price, K("CC_Far_Per_HalfAhead").split(",")[0]) + 8
chip(px, y + 96, coin, "%d" % ((sword_price + 1) // 2), K("CC_Hire_PaidSoFar"))
sketch(x0 + 12 + leftW + 12, y + 36, SK, (-9, -5))
steps(mx, y + 36, (WORDS["CC_Svc_Step_Taken"], K("CC_Far_Step_Making"), K("CC_Far_Step_Road"), K("CC_Far_Step_Gate")), 1)
meter(mx, y + 66, mw, 0.35, WARM, K("CC_Far_Along_Commission"), K("CC_Far_Along_Days", DAYS=2), gl("Making"))
acts(x0 + inner - 12, y + 164 - 34, (K("CC_Hire_Act_End"),), (K("CC_Hire_Act_End"),))
y += 174
text(bx + 18, by + H - 2 * GAP - 22, "Sample data, drawn from the code's layout and words; the game's own icons, the world map and portraits are stand-ins here.", TINY, DIM)

# ---------------------------------------------------------------- the request window for a commissioned piece (right)

wx, wy = GAP * 2 + W_BOARD, GAP
rbox(wx, wy, W_WIN, H - 2 * GAP, PANEL, EDGE, 10)
icon("Making", wx + 16, wy + 16, 22, HEAD)
text(wx + 46, wy + 14, K("CC_Far_Win_Title_Commission"), MEDIUM, INK)
x1, y = wx + 18, wy + 56
iw = W_WIN - 36
y += para(x1, y, K("CC_Far_Win_Intro_Commission"), TINY, FAINT, iw) + 10


def wheading(y_, label):
    text(x1, y_, label, SMALL, HEAD)
    d.line([x1, y_ + 23, x1 + iw, y_ + 23], fill=EDGE)
    return y_ + 28


# The kind: four cards by a piece's own icon.
y = wheading(y, K("CC_Far_Win_PieceKind"))
kw = (iw - 18) / 4
for i, (kind, draw) in enumerate((("Weapon", sword), ("Apparel", parka), ("Art", sculpture), ("Furniture", chair))):
    on = i == 0
    card(x1 + i * (kw + 6), y, kw, 40, None, on)
    draw(x1 + i * (kw + 6) + 8, y + 7, 26)
    text(x1 + i * (kw + 6) + 40, y + 11, K("CC_Far_Piece_" + kind), SMALL, GOLD if on else INK, kw - 44)
y += 48
# Which piece: a filter and a grid of the pieces by their icons (the game's and the player's mods').
y = wheading(y, K("CC_Far_Win_Piece", COUNT=164))
rbox(x1, y, 200, 24, GROUND, EDGE, 4)
icon("Search", x1 + 206, y + 3, 18, FAINT)
text(x1 + iw - 150, y + 5, "1 / 5", TINY, FAINT)
button(x1 + iw - 88, y, 40, "<", True)
button(x1 + iw - 44, y, 40, ">")
y += 30
cell = 44
cols = int(iw // cell)
grid = [sword, axe, spear, mace, bow, gun, sword, axe, spear, mace, bow, gun, sword]
for i in range(cols * 3):
    gx, gy = x1 + i % cols * cell, y + i // cols * cell
    on = i == 0
    card(gx, gy, cell - 4, cell - 4, None, on)
    grid[i % len(grid)](gx + 7, gy + 7, 26)
y += 3 * cell + 6
# The piece as it would be, its worth at the quality hoped, the usual skill.
card(x1, y, 56, 56)
sword(x1 + 8, y + 8, 40)
text(x1 + 66, y + 2, "Steel longsword", SMALL, INK)
cx = x1 + 66 + chip(x1 + 66, y + 28, coin, "%d" % round(sword_normal * QUALITY_VALUE[3]), K("CC_Far_Win_PieceWorth")) + 8
chip(cx, y + 28, sword, "Crafting", "11")
y += 64
y = wheading(y, K("CC_Far_Win_Stuff"))
cx = x1
for i, (name, draw) in enumerate((("Steel", steel), ("Plasteel", plasteel), ("Silver", game_first("silver", bar_of("#d8dce2", "#8a8e96"))), ("Gold", game_first("gold", bar_of("#e8c04a", "#a8802a"))),
                                  ("Uranium", game_first("uranium", bar_of("#6a8a6a", "#3a5a3a"))))):
    cx += chip(cx, y, draw, name, None, i == 0) + 6
y += 30
# The quality hoped for, as pills in the game's quality colours, and the odds of each for the skill.
y = wheading(y, K("CC_Far_Win_Quality"))
qcolors = [DANGER, SOON, FAINT, GOOD, COOL, GOLD]
cx = x1
for q in range(6):
    w = pill(cx, y, QUALITY[q], qcolors[q])
    if q == 3:
        rbox(cx - 2, y - 2, w + 4, 22, None, GOLD, 9, 2)
    cx += w + 8
y += 28
h_, at_least = odds_bar(x1, y, iw, 11, 3)
y += h_
y += para(x1, y, K("CC_Far_Win_Odds", SKILL=11, QUALITY="good", PCT=round(at_least * 100)), TINY, FAINT, iw) + 8
# The offer: the price as a silver chip and its parts as a stacked bar.
y = wheading(y, WORDS["CC_Svc_Window_Offer"])
cx = x1 + chip(x1, y, coin, "%d" % sword_price, K("CC_Far_Per_HalfAhead")) + 8
y += 30
worth_part = round(sword_normal * QUALITY_VALUE[3])
parts = ((K("CC_Far_Part_Worth"), worth_part, COOL), (K("CC_Far_Part_Making"), sword_price - worth_part, GOLD))
rbox(x1, y, iw, 10, alpha(INK, 0.08), EDGE, 3)
bxp = x1 + 1
for _, amount, color in parts:
    pw = (iw - 2) * amount / sword_price
    d.rectangle([bxp, y + 1, bxp + pw, y + 8], fill=alpha(color, 0.9))
    bxp += pw
lx = x1
for label, amount, color in parts:
    d.rectangle([lx, y + 18, lx + 8, y + 26], fill=color)
    s = "%s %d" % (label, amount)
    text(lx + 11, y + 15, s, TINY, FAINT)
    lx += tw(s, TINY) + 26
y += 38
chip(x1, y, coin, "1240", K("CC_Hire_Win_Free"))
y += 34
y = wheading(y, WORDS["CC_Svc_Window_Who"])
d.ellipse([x1 + 4, y + 5, x1 + 20, y + 21], outline=GOLD, width=2)
disc(x1 + 12, y + 13, 4, GOLD)
text(x1 + 28, y + 4, WORDS["CC_Svc_To_Anyone"], SMALL, INK)
y += 30
for name, color, glyph, why, lit, lc, who in (("the Kiln Guild", KILN, "KG", K("CC_Far_Reason_Fits"), 2, SOON, K("CC_Far_Who_Commission_medieval")),
                                              ("the Deepwell Union", rgb("#6a7a5a"), "DU", WORDS["CC_Svc_Reason_Peace"], 1, FAINT, K("CC_Far_Who_Commission_industrial")),
                                              ("the Ironwood Tribe", rgb("#6fa35a"), "IT", WORDS["CC_Svc_Reason_Peace"], 1, FAINT, K("CC_Far_Who_Commission_tribal"))):
    d.ellipse([x1 + 4, y + 7, x1 + 20, y + 23], outline=DIM, width=2)
    cx = x1 + 28 + people(x1 + 28, y + 4, name, color, glyph) + 8
    text(cx, y + 8, why, TINY, GOOD if why == K("CC_Far_Reason_Fits") else FAINT)
    dots(cx + 150, y + 6, lit, lc)
    text(cx + 194, y + 8, who, TINY, FAINT)
    y += 32
y = wheading(y, WORDS["CC_Svc_Window_Word"])
face(x1, y, 24, "MI", GOOD, rgb("#7d6656"))
y += para(x1 + 32, y + 3, K("CC_Far_Send_Comms", PAWN="Mira", ABOUT=K("CC_Far_About_Commission", PIECE=K("CC_Far_Piece", THING="a steel longsword", QUALITY="good")),
                              MEANS="a call by comms"), SMALL, INK, iw - 32) + 6
para(x1, y, K("CC_Far_Win_After_Commission"), TINY, FAINT, iw)
fy = wy + H - 2 * GAP - 48
button(x1, fy, 140, "Cancel")
post = K("CC_Work_Win_Post")
button(x1 + iw - 200, fy, 200, post)

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
