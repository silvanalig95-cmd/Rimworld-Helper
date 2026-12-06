#!/usr/bin/env python3
"""
A design preview of a group's page in the inspect pane (NPC mind 7; Source/ColonyCouncil/UI/ITab_Pawn_Group.cs,
GroupPageView.cs, GroupPageMath.cs; Camps/CampPage.cs, StayMoments.cs), drawn with Pillow in Rimfolk's own look: on the
left the Camp tab of a hunting party camped on the colony's land (its food, firewood and room as bars by the game's icons,
what it needs and who of them is at it, its people with what they do and want and their mood, the goods of its trader and
stall, its mark on the land round it, the moments of its stay), on the right the Group tab of a trade caravan (its people,
the trader and the guards on watch, its night's beds and fire, its goods, its stay). Both pages are laid out whole, as if
scrolled through, at 1.2 times their size so they can be read here.

The palette is read from UI/SkinMath.cs, the sizes from UI/GroupPageMath.cs, the words from the English language file
(Languages/English/Keyed/Rimfolk_GroupPage.xml) and Rimfolk's glyphs from Textures/ColonyCouncil/Icons, so the preview
follows them. It is not the game's own rendering: the game's icons (the simple meal, the wood, the shelf, the fell and
hunt orders, silver, the beds and the fire, the goods) come from the RimWorld wiki through Tools/preview_icons.py and are
plain swatches without it; the portraits are face discs with initials, the peoples' icons are the wiki's, and the fonts and
wrapping are close, not exact.

The sample (invented, to show the parts): the Ironwood Tribe's hunting party, three days on the land, and a caravan of the
Ashford Traders that came yesterday and spent the night; the colony's Mara, Edda, Ivo, Rowan and Tomas.

    python3 Tools/camp_page_preview.py       # writes docs/camp-page-preview.png

Needs Pillow.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from preview_icons import icon as game_icon  # the game's own icons from the RimWorld wiki, or None offline

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "camp-page-preview.png")

S = 1.2  # the preview's scale


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
math = read("UI/GroupPageMath.cs")


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    h = m.group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


def size(name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", math)
    return float(m.group(1))


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE, LINK = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Link"))
GOOD, INFO, WARN, BAD = (hexconst(n) for n in ("Ally", "Cool", "Soon", "Foe"))
TONE = [GOOD, INFO, WARN, BAD]
TAB_W, FACE, TIE, ICON, GOODS_ICON, STOCK_ROW = (size(n) for n in ("TabWidth", "FaceSize", "TieSize", "IconSize", "GoodsIcon", "StockRow"))
TRIBE = (111, 163, 90, 255)     # sample: the Ironwood Tribe's colour
TRADERS = (196, 160, 92, 255)   # sample: the Ashford Traders' colour

WORDS = {}
for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", "Rimfolk_GroupPage.xml")).getroot():
    WORDS[e.tag] = e.text or ""


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def font(px, bold=False):
    px = int(round(px * S))
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, px)
    return ImageFont.load_default(size=px)


TINY, SMALL, MEDIUM = font(11), font(14), font(19)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 24}

PAGE_W = int(TAB_W * S)
GAP = 28
img = Image.new("RGB", (PAGE_W * 2 + GAP * 3, 2000), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")


def L(v):
    return int(round(v * S))


# ---------------------------------------------------------------- drawing in the page's own units

def tw(s, f):
    return d.textlength(s, font=f) / S


def text(x, y, s, f=SMALL, c=INK, w=None, right=False):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    if right and w is not None:
        x = x + w - tw(s, f)
    d.text((L(x), L(y)), s, font=f, fill=c)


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


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([L(x), L(y), L(x + w) - 1, L(y + h) - 1], radius=L(r), fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([L(cx - r), L(cy - r), L(cx + r), L(cy + r)], fill=c)


def ring(cx, cy, r, c, width=2):
    d.ellipse([L(cx - r), L(cy - r), L(cx + r), L(cy + r)], outline=c, width=max(1, L(width)))


glyphs = {}


def glyph(name, x, y, s, color):
    """One of Rimfolk's icons, tinted (UiKit.Icon)."""
    key = (name, L(s))
    if key not in glyphs:
        path = os.path.join(ICONS, name + ".png")
        glyphs[key] = Image.open(path).convert("RGBA").resize((L(s), L(s)), Image.LANCZOS) if os.path.exists(path) else None
    im = glyphs[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (L(x), L(y)), tint)


def thing(key, x, y, s, swatch=(150, 140, 120, 255), tint=None):
    """The game's icon for a thing or an order (Widgets.DefIcon, ThingIcon), else a plain swatch."""
    im = game_icon(key, L(s))
    if im is None:
        rbox(x + 2, y + 2, s - 4, s - 4, swatch, None, 3)
        return
    if tint is not None:
        t = Image.new("RGBA", im.size, tint[:3] + (255,))
        t.putalpha(im.split()[3])
        im = t
    img.paste(im, (L(x), L(y)), im)


def bar(x, y, w, h, fill, color):
    """UiKit.Bar in Rimfolk's own look: a rounded track and a rounded fill."""
    rbox(x, y, w, h, GROUND, EDGE, 4)
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * min(1.0, fill)), h - 2, alpha(color, 0.9), None, 3)


def pill_w(label, has_icon=False, dot=True):
    return tw(label, TINY) + 12 + (14 if has_icon else 10 if dot else 0)


def pill(x, y, label, color, glyph_name=None, check=False):
    """A state chip (UiKit.Pill): a frame, its icon or a dot in its colour, the word in ink."""
    has_icon = glyph_name is not None or check
    w = pill_w(label, has_icon)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if check:
        d.line([L(tx), L(y + 9), L(tx + 4), L(y + 13), L(tx + 10), L(y + 5)], fill=color, width=max(2, L(1.8)))
        tx += 14
    elif glyph_name:
        glyph(glyph_name, tx - 1, y + 3, 12, color)
        tx += 14
    else:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 2, label, TINY, INK)
    return w


SKIN = [(198, 160, 128, 255), (141, 98, 72, 255), (226, 190, 160, 255), (110, 76, 56, 255), (180, 140, 110, 255)]


def face(x, y, s, initials, ring_color, n=0):
    """A portrait in a ring (UiKit.Portrait), here a face disc with initials."""
    disc(x + s / 2, y + s / 2, s / 2, RAISED)
    disc(x + s / 2, y + s / 2, s / 2 - s * 0.09, SKIN[n % len(SKIN)])
    f = TINY if s < 30 else SMALL
    if s >= 24:
        text(x + s / 2 - tw(initials, f) / 2, y + s / 2 - (7 if f == TINY else 9), initials, f, (40, 30, 24, 255))
    ring(x + s / 2, y + s / 2, s / 2 - 0.5, ring_color, 2 if s >= 30 else 1.5)


def heading(x, y, w, label, glyph_name, right=None):
    """A section's heading that folds (UiKit.FoldTitle): the caret, its icon, its name, a note on the right, the line."""
    d.polygon([(L(x + 2), L(y + 8)), (L(x + 10), L(y + 8)), (L(x + 6), L(y + 14))], fill=DIM)
    glyph(glyph_name, x + 15, y + 4, 14, HEAD)
    text(x + 35, y + 2, label, SMALL, HEAD)
    if right:
        text(x + w - tw(right, TINY), y + 5, right, TINY, FAINT)
    d.line([L(x), L(y + 22), L(x + w), L(y + 22)], fill=EDGE, width=1)
    return 28


# ---------------------------------------------------------------- the page

def page(px, py, height, tab_label, g):
    """One page: the tab's frame, its head, its sections; the inspect pane's tabs under it, its own one chosen."""
    rbox(px / S, py / S, TAB_W, height, GROUND, EDGE, 0)
    x, w = px / S + 10, TAB_W - 20
    y = py / S + 10
    # The head.
    text(x, y + 2, g["title"], MEDIUM, HEAD)
    d.line([L(x + w - 14), L(y + 4), L(x + w - 4), L(y + 14)], fill=FAINT, width=2)
    d.line([L(x + w - 4), L(y + 4), L(x + w - 14), L(y + 14)], fill=FAINT, width=2)
    y += 32
    name, color, icon_key = g["faction"]
    fw = 22 + 10 + tw(name, SMALL)
    rbox(x, y, fw, 22, alpha(color, 0.1), alpha(color, 0.35), 6)
    thing(icon_key, x + 3, y + 2, 18, color, tint=color)
    text(x + 26, y + 2, name, SMALL, LINK)
    rx = x + w
    label, b = g["mood"]
    rx -= pill_w(label, True)
    pill(rx, y + 2, label, TONE[b], "Moods")
    rx -= 6
    label, b = g["warmth"]
    rx -= pill_w(label, True)
    pill(rx, y + 2, label, TONE[b], "Heart")
    text(x + fw + 8, y + 5, g["count"], TINY, FAINT, rx - x - fw - 14)
    y += 28
    text(x, y, g["since"] + "  ·  " + g["until"], SMALL, INK)
    y += 21
    bar(x, y, w, 6, g["stay"], INFO)
    y += 14
    # The sections, laid out whole (the page scrolls in the game).
    bx, bw = x + 8, w - 8
    for kind, args in g["sections"]:
        y += SECTIONS[kind](x, bx, y, w, bw, *args)
    return y


def stocks(x, bx, y, w, bw, rows):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_Stocks"), "Stock")
    for key, label, level, fill, b, tip in rows:
        thing(key, bx, y + 4, ICON)
        tx = bx + ICON + 8
        text(tx, y, label, SMALL, INK)
        text(bx + bw - 170, y + 3, level, TINY, TONE[b], 170, right=True)
        bar(tx, y + 22, bw - (tx - bx), 8, fill, TONE[b])
        y += STOCK_ROW + 4
    return y - y0 + 8


def needs(x, bx, y, w, bw, rows):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_Needs"), "Wishes")
    for key, need, pressing, why, doing in rows:
        top = y
        thing(key, bx, y + 1, 20)
        tx = bx + 28
        label = K("CC_GroupPage_Pressing" if pressing else "CC_GroupPage_AtIt")
        pw = pill_w(label)
        text(tx, y + 2, need, SMALL, INK)
        pill(bx + bw - pw, y + 2, label, BAD if pressing else WARN)
        y += 22
        text(tx, y, why, TINY, FAINT, bw - 28)
        y += 16
        text(tx, y, doing, TINY, INK, bw - 28)
        y += 16 + 6
    return y - y0 + 8


def people(x, bx, y, w, bw, rows, count):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_People"), "People", count)
    for n, (initials, name, role, role_glyph, mood, doing, wants, likes, avoids) in enumerate(rows):
        pad = 6
        tx = bx + pad + FACE + 8
        tw_ = bw - (tx - bx) - pad
        ties = bool(likes or avoids)
        h = 6 + 22 + (16 if doing else 0) + (22 if wants else 0) + (TIE + 4 if ties else 0) + 6
        h = max(FACE + 12, h)
        rbox(bx, y, bw, h, RAISED, EDGE, 8)
        b = {"Content": 0, "Fine": 1, "Uneasy": 2, "Unhappy": 3}[mood]
        face(bx + pad, y + pad, FACE, initials, TONE[b], n)
        cy = y + 5
        rx = bx + bw - pad
        rx -= pill_w(mood)
        pill(rx, cy + 1, mood, TONE[b])
        text(tx, cy + 1, name, SMALL, INK)
        if role:
            pill(tx + tw(name, SMALL) + 8, cy + 1, role, INFO, role_glyph)
        cy += 22
        if doing:
            text(tx, cy, doing, TINY, FAINT, tw_)
            cy += 16
        if wants:
            cx = tx
            cy += 2
            for label, met in wants:
                cx += pill(cx, cy, label, GOOD if met else INFO, check=met) + 4
            cy += 20
        if ties:
            cy += 4
            fx = tx
            for group, glyph_name, c in ((likes, "Heart", GOOD), (avoids, "Vendetta", BAD)):
                if not group:
                    continue
                glyph(glyph_name, fx, cy + 2, TIE - 4, c)
                fx += TIE
                for k, ini in enumerate(group):
                    face(fx, cy, TIE, ini, c, n + k + 2)
                    fx += TIE + 3
                fx += 10
        y += h + 4
    return y - y0 + 8


def night(x, bx, y, w, bw, beds, fire):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_Night"), "WxMoon")
    row = 26
    for key, who, bed, fee, paid in beds:
        thing(key, bx, y + 1, 24)
        rx = bx + bw
        if fee:
            label = K("CC_GroupPage_Paid" if paid else "CC_GroupPage_ToPay")
            text(rx - 70, y + 6, label, TINY, GOOD if paid else FAINT, 70, right=True)
            rx -= 74
            fw = tw(str(fee), SMALL) + 2
            text(rx - fw, y + 4, str(fee), SMALL, INK)
            rx -= fw + 2
            thing("silver", rx - 18, y + 4, 18)
            words = K("CC_GroupPage_BedRented", WHO=who, BED=bed)
        else:
            words = K("CC_GroupPage_BedOwn", WHO=who, BED=bed)
        text(bx + 30, y + 4, words, SMALL, INK)
        y += row
    if fire:
        thing("campfire", bx, y + 1, 24)
        face(bx + 30, y + 3, 20, fire[0], INFO, 1)
        text(bx + 56, y + 4, K("CC_GroupPage_FireWatch", NAME=fire[1]), SMALL, INK)
        y += row
    return y - y0 + 8


def goods(x, bx, y, w, bw, key, items):
    y0 = y
    y += heading(x, y, w, K(key), "Trader")
    h = 26
    cx, cy = bx, y
    for icon_key, label, n in items:
        count = "\u00d7" + str(n)
        count_w = tw(count, TINY) + 4
        cw = GOODS_ICON + 12 + min(120, tw(label, TINY) + 2) + count_w
        if cx > bx and cx + cw > bx + bw:
            cx = bx
            cy += h + 4
        rbox(cx, cy, cw, h, RAISED, EDGE, 8)
        thing(icon_key, cx + 4, cy + 3, GOODS_ICON)
        text(cx + GOODS_ICON + 8, cy + 6, label, TINY, INK)
        text(cx + cw - count_w - 3, cy + 6, count, TINY, FAINT)
        cx += cw + 4
    more = K("CC_GroupPage_MoreGoods")
    if cx + pill_w(more, dot=False) > bx + bw:
        cx = bx
        cy += h + 4
    rbox(cx, cy + 4, pill_w(more, dot=False), 18, RAISED, EDGE, 8)
    text(cx + 6, cy + 6, more, TINY, FAINT)
    y = cy + h + 2
    return y - y0 + 8


def mark(x, bx, y, w, bw, rows):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_Mark"), "LensLand")
    for key, label, level, fill, b in rows:
        thing(key, bx, y + 4, ICON, tint=INK)
        tx = bx + ICON + 8
        text(tx, y, label, SMALL, INK)
        text(bx + bw - 170, y + 3, level, TINY, TONE[b], 170, right=True)
        bar(tx, y + 22, bw - (tx - bx), 8, fill, TONE[b])
        y += STOCK_ROW + 4
    return y - y0 + 8


BADGE = {"good": ("Heart", GOOD), "bad": ("Warning", BAD), "asked": ("Inbox", GOLD), "plain": ("Journal", FAINT)}


def moments(x, bx, y, w, bw, rows, arrival_glyph):
    y0 = y
    y += heading(x, y, w, K("CC_GroupPage_Moments"), "History")
    badge, when_w = 18, 112
    tx = bx + badge + 8
    twid = bw - badge - 8 - when_w - 6
    for i, (tone, words, when) in enumerate(rows):
        arrival = tone == "arrival"
        lines = wrap(words, SMALL, twid)
        h = max(badge + 2, len(lines) * LINE[SMALL]) + 6
        if i < len(rows) - 1:
            d.line([L(bx + badge / 2), L(y + badge), L(bx + badge / 2), L(y + h + 1)], fill=EDGE, width=max(1, L(1)))
        g, c = (arrival_glyph, INFO) if arrival else BADGE[tone]
        disc(bx + badge / 2, y + badge / 2, badge / 2, RAISED)
        ring(bx + badge / 2, y + badge / 2, badge / 2 - 0.5, alpha(c, 0.85), 1.5)
        glyph(g, bx + 4.5, y + 4.5, badge - 9, c)
        for k, ln in enumerate(lines):
            text(tx, y + k * LINE[SMALL], ln, SMALL, FAINT if arrival else INK)
        text(bx + bw - when_w, y + 2, when, TINY, FAINT, when_w, right=True)
        y += h
    return y - y0 + 8


SECTIONS = {"stocks": stocks, "needs": needs, "people": people, "night": night, "goods": goods, "mark": mark, "moments": moments}


# ---------------------------------------------------------------- the samples

def when(day, part):
    days = {0: K("CC_GroupPage_Today"), 1: K("CC_GroupPage_Yesterday")}
    return K("CC_GroupPage_When", DAY=days.get(day, K("CC_GroupPage_DaysAgo", DAYS=day)), PART=K("CC_GroupPage_Part_" + part))


def wants(*pairs):
    return [(K("CC_GroupPage_Want_" + w), met) for w, met in pairs]


camp = {
    "title": "Hunting party",
    "faction": ("Ironwood Tribe", TRIBE, "gentle tribe"),
    "count": K("CC_GroupPage_CountOneChild", N=5),
    "warmth": (K("CC_GroupPage_Warmth_Warm"), 0),
    "mood": (K("CC_GroupPage_GroupMood_Fine"), 1),
    "since": K("CC_GroupPage_Since_FewDays"),
    "until": K("CC_GroupPage_Until_FewDays"),
    "stay": 0.45,
    "sections": [
        ("stocks", ([("simple meal", K("CC_GroupPage_Food"), K("CC_GroupPage_Stock_Short"), 0.38, 2, None),
                     ("wood", K("CC_GroupPage_Wood"), K("CC_GroupPage_Stock_Little"), 0.72, 1, None),
                     ("small shelf", K("CC_GroupPage_Room"), K("CC_GroupPage_Room_Some"), 0.6, 1, None)],)),
        ("needs", ([("simple meal", K("CC_GroupPage_Need_Food"), False, "The camp has food for 2 days", K("CC_GroupPage_Do_Food", NAMES="Tawa and Kesi")),
                    ("wood", K("CC_GroupPage_Need_Wood"), False, "The camp is running short of firewood", K("CC_GroupPage_Do_WoodDeadwood"))],)),
        ("people", ([("AS", "Ashkii", K("CC_GroupPage_Role_Leader"), "Council", "Content", "At their camp: cooking a simple meal.",
                      wants(("Temple", True), ("Games", False)), ["ED", "MA"], []),
                     ("NA", "Nayeli", K("CC_GroupPage_Role_Trader"), "Trader", "Fine", "At their camp: standing at their stall.",
                      wants(("Market", False)), ["IV"], []),
                     ("TA", "Tawa", None, None, "Fine", "At their camp: hunting a deer (the camp has food for 2 days).",
                      wants(("Pets", False)), [], ["RO"]),
                     ("KE", "Kesi", K("CC_GroupPage_Role_Watch"), "Defenses", "Uneasy", "At their camp: keeping watch by the fire.",
                      wants(("Music", False), ("OldFriend", False)), [], ["TO"]),
                     ("SA", "Sani", None, None, "Content", "At their camp: playing.", wants(("Children", True)), ["ED"], [])],
                    K("CC_GroupPage_CountOneChild", N=5))),
        ("goods", ("CC_GroupPage_GoodsCamp", [("pemmican", "Pemmican", 140), ("leather", "Muffalo leather", 85), ("herbal medicine", "Herbal medicine", 12),
                                              ("short bow", "Short bow", 2), ("tribalwear", "Tribalwear", 3), ("berries", "Berries", 60), ("beer", "Beer", 18)])),
        ("mark", ([("chop wood", K("CC_GroupPage_Trees"), K("CC_GroupPage_Thin_Little"), 0.3, 1),
                   ("hunt", K("CC_GroupPage_Game"), K("CC_GroupPage_Thin_Thinned"), 0.55, 2)],)),
        ("moments", ([("good", "Ashkii of the Ironwood Tribe enjoyed Edda's company and left her a small gift: a carved bowl.", when(0, "Morning")),
                      ("plain", "Hale of the Ashford Traders called at the fire of the hunting party and talked a while with Kesi.", when(1, "Evening")),
                      ("asked", "Firewood for the hunting party", when(1, "Afternoon")),
                      ("bad", "Kesi of the Ironwood Tribe, unhappy with their stay, insulted Tawa, one of their own, and the two are now fighting.", when(2, "Evening")),
                      ("arrival", K("CC_GroupPage_CameCamp"), when(3, "Morning"))], "Base")),
    ],
}

caravan = {
    "title": K("CC_GroupPage_Kind_Caravan"),
    "faction": ("Ashford Traders", TRADERS, "outlanders"),
    "count": K("CC_GroupPage_Count", N=4),
    "warmth": (K("CC_GroupPage_Warmth_Fair"), 1),
    "mood": (K("CC_GroupPage_GroupMood_Content"), 0),
    "since": K("CC_GroupPage_Since_Yesterday"),
    "until": K("CC_GroupPage_Until_WithinDay"),
    "stay": 0.7,
    "sections": [
        ("people", ([("CO", "Corbin", K("CC_GroupPage_Role_Trader"), "Trader", "Content", "Trading with the colony: standing by the trade goods.",
                      wants(("Books", True)), ["IV"], []),
                     ("HA", "Hale", K("CC_GroupPage_Role_GuardOnWatch"), "Defenses", "Fine",
                      "Trading with the colony: keeping watch (it is their turn on watch over the caravan).", wants(("Games", False)), ["MA"], []),
                     ("WR", "Wren", K("CC_GroupPage_Role_Guard"), "Defenses", "Content",
                      "Trading with the colony: playing horseshoes (they wanted a game at the colony's tables).", wants(("Games", True)), [], []),
                     ("IN", "Ines", None, None, "Uneasy", "Trading with the colony: wandering.", wants(("Stars", False), ("Art", False)), [], ["RO"])],
                    K("CC_GroupPage_Count", N=4))),
        ("night", ([("bed", "Corbin", "bed", 25, True), ("bedroll", K("CC_GroupPage_BedTwo", A="Ines", B="Wren"), "double bedroll", 0, False),
                    ("bedroll", "Hale", "bedroll", 0, False)], ("HA", "Hale"))),
        ("goods", ("CC_GroupPage_Goods", [("steel", "Steel", 420), ("components", "Component", 14), ("medicine", "Medicine", 9), ("cloth", "Cloth", 230),
                                          ("revolver", "Revolver", 1), ("duster", "Duster", 2), ("survival meal", "Packaged survival meal", 20), ("chemfuel", "Chemfuel", 75)])),
        ("moments", ([("good", "The visitors from the Ashford Traders are enjoying their stay and will stay a little longer than planned.", when(0, "Morning")),
                      ("plain", "Hale of the Ashford Traders called at the fire of the hunting party and talked a while with Kesi.", when(1, "Evening")),
                      ("plain", "Corbin of the Ashford Traders rented one of the colony's guest beds for the night and paid 25 silver.", when(1, "Evening")),
                      ("good", "Trader caravan arrived", when(1, "Afternoon")),
                      ("arrival", K("CC_GroupPage_Came"), when(1, "Afternoon"))], "Trader")),
    ],
}

# Laid out once to learn each page's height, then drawn on an image that fits them.
top = GAP + L(26)
h1 = page(GAP, top, 4000, K("CC_Tab_Camp"), camp) - top / S + 12
h2 = page(GAP * 2 + PAGE_W, top, 4000, K("CC_Tab_Group"), caravan) - top / S + 12
height = max(h1, h2)
img = Image.new("RGB", (PAGE_W * 2 + GAP * 3, top + L(height) + L(40) + GAP), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")
for i, (label, tab, g, h) in enumerate(((K("CC_Tab_Camp") + ": a hunting party camped on the colony's land", K("CC_Tab_Camp"), camp, h1),
                                        (K("CC_Tab_Group") + ": a trade caravan staying the night", K("CC_Tab_Group"), caravan, h2))):
    px = GAP + i * (PAGE_W + GAP)
    text(px / S, GAP / S, label, SMALL, FAINT)
    page(px, top, h, tab, g)
    # The inspect pane's tabs under the page, the group's own chosen.
    tx = px / S
    ty = top / S + h + 4
    for t in (tab, "Story", "Mood", "Social", "Health", "Gear"):
        tw_ = tw(t, SMALL) + 22
        rbox(tx, ty, tw_, 26, RAISED if t == tab else PANEL, GOLD if t == tab else EDGE, 4)
        text(tx + 11, ty + 4, t, SMALL, INK if t == tab else FAINT)
        tx += tw_ + 4

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
