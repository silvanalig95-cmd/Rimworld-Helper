#!/usr/bin/env python3
"""
A design preview of the council window's Council and Colony views reviewed for looks (docs/ui-review/council-colony.md;
Source/ColonyCouncil/UI/UiKitCouncilColony.cs and the pages it changed), drawn with Pillow in Rimfolk's own look as before
and after strips, one pair for each change: the calendar's days by what each is about (a face, the enemy's icon, the crop,
a grave's face greyed, a wall, the game's caravan command) and how each is kept by the game's picture on its pill; naming a
day with each way's picture beside its choice; the chronicle's lines with who or what they are about; the dilemmas' letter
by its own look, who by their face and how it went as a status chip; the overview's wealth by its silver and its lines with
their pictures; an ambition's goals by the thing they are about and a meeting's faces; an office holder's competence as a
bar and the appoint menu with each candidate's picture.

The palette is read from UI/SkinMath.cs, the words from the English language files, Rimfolk's glyphs from
Textures/ColonyCouncil/Icons and the peoples' icons from Textures/ColonyCouncil/Peoples (tinted in their colours as the game
tints them), and the game's own icons (silver, a fine and a simple meal, a grave, the campfire, a wall, rice, a bed, the
research bench, the hunt and form-caravan commands) come through Tools/preview_icons.py. It is not the game's own
rendering: the portraits and the game's letter are drawn as simple stand-ins, and the fonts and wrapping are close, not
exact.

The sample (invented, to show the parts): a colony of the year 5503 with Mara, Ivo, Edda and Tomas (dead), raided by the
lantern wardens, trading with the road league.

    python3 Tools/ui_review_council_colony_preview.py       # writes docs/ui-review-council-colony-preview.png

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
OUT = os.path.join(ROOT, "docs", "ui-review-council-colony-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
kit_math = read("UI/UiKitCouncilColonyMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def fconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", kit_math)
    return float(m.group(1))


DAY_MARK, LINE_MARK, LINE_GAP, COLUMN_MARK, MEETING_FACE = fconst("DayMark"), fconst("LineMark"), fconst("LineMarkGap"), fconst("ColumnMark"), fconst("MeetingFace")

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
LETTER = (215, 170, 90, 255)  # Council_DilemmaLetter's colour (Defs/Misc/Council_Misc.xml)

# The sample's peoples: Rimfolk's own, with their icons and the first colour of their spectrum (Defs/PeopleDefs).
PEOPLE = {
    "lantern wardens": ("Wardens", frac(0.58, 0.13, 0.09)),
    "road league": ("League", frac(0.16, 0.50, 0.54)),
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
H = 2600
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


def people_icon(name, x, y, size):
    """A people's icon in its colour, as the game draws FactionIcon."""
    tex, color = PEOPLE[name]
    im = tinted(os.path.join(PEOPLES, tex + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def thing(key, x, y, size, fade=1.0):
    """The game's own icon of a thing or command (Tools/preview_icons.py); a grey square where it can't be had."""
    im = game_icon(key, int(size))
    if im is None:
        rbox(x + 2, y + 2, size - 4, size - 4, alpha(FAINT, 0.4), None, 3)
        return
    if fade < 1.0:
        im = im.copy()
        im.putalpha(Image.eval(im.split()[3], lambda v: int(v * fade)))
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


PILL_H = 18


def pill(x, y, label, color, glyph_name=None):
    """UiKit.Pill: a small frame, its glyph in its colour (or a dot), its words in ink."""
    w = tw(label, TINY) + (26 if glyph_name else 22)
    rbox(x, y, w, PILL_H, RAISED, EDGE, 6)
    if glyph_name:
        glyph(glyph_name, x + 5, y + 3, 12, color)
        text(x + 20, y + 3, label, TINY, INK)
    else:
        disc(x + 9, y + 9, 3, color)
        text(x + 16, y + 3, label, TINY, INK)
    return w


def picture_pill(x, y, label, color, draw_pic):
    """UiKitRegion.PicturePill: the dot of its colour, the game's picture, its words in ink."""
    if draw_pic is None:
        return pill(x, y, label, color)
    side = PILL_H - 4
    w = tw(label, TINY) + 12 + 9 + side + 3
    rbox(x, y, w, PILL_H, RAISED, EDGE, 6)
    disc(x + 9, y + 9, 3, color)
    draw_pic(x + 15, y + 2, side)
    text(x + 15 + side + 3, y + 3, label, TINY, INK)
    return w


def state_chip(x, y, word, color, max_w=None):
    """UiKit.StateChip: a dot in its colour and a word."""
    w = tw(word, TINY) + 22
    if max_w:
        w = min(w, max_w)
    rbox(x, y, w, 20, RAISED, EDGE, 6)
    disc(x + 9.5, y + 10, 3.5, color)
    text(x + 17, y + 4, word, TINY, INK, w - 19)
    return w


SKINS = [(196, 160, 128, 255), (150, 110, 80, 255), (226, 196, 170, 255), (120, 84, 60, 255)]
HAIRS = [(70, 52, 40, 255), (30, 26, 24, 255), (170, 120, 60, 255), (90, 90, 90, 255)]


def face(x, y, s, ring_c, who=0, dead=False, back=(52, 58, 64, 255)):
    """A stand-in for a portrait (UiKit.Portrait): a disc of the ground, a head and shoulders, ringed in its colour; grey for the dead."""
    cx, cy, r = x + s / 2, y + s / 2, s / 2
    skin_, hair, coat = SKINS[who % 4], HAIRS[who % 4], (90, 110, 140, 255)
    if dead:
        grey = lambda c: (sum(c[:3]) // 3,) * 3 + (255,)
        skin_, hair, coat = grey(skin_), grey(hair), grey(coat)
    disc(cx, cy, r, alpha(ring_c, 0.9))
    disc(cx, cy, r - 1.5, back)
    hr = s * 0.2
    d.pieslice([cx - s * 0.34, cy + s * 0.12, cx + s * 0.34, cy + s * 0.75], 180, 360, fill=coat)
    disc(cx, cy - s * 0.06, hr, skin_)
    d.pieslice([cx - hr - 1, cy - s * 0.06 - hr - 1, cx + hr + 1, cy - s * 0.06 + hr * 0.6], 180, 360, fill=hair)


def body(x, y, s, who=0):
    """A stand-in for the game's own picture of a colonist in a menu (Widgets.ThingIcon): head and body, no disc."""
    cx = x + s / 2
    skin_, hair = SKINS[who % 4], HAIRS[who % 4]
    d.rounded_rectangle([cx - s * 0.26, y + s * 0.46, cx + s * 0.26, y + s * 0.98], radius=int(s * 0.12), fill=(90, 110, 140, 255))
    disc(cx, y + s * 0.3, s * 0.2, skin_)
    d.pieslice([cx - s * 0.21, y + s * 0.09, cx + s * 0.21, y + s * 0.4], 180, 360, fill=hair)


def letter_icon(x, y, s, color):
    """A stand-in for the game's letter (LetterDef.Icon, the envelope it shows in the letter stack), in the letter's colour."""
    d.rounded_rectangle([x + 1, y + s * 0.2, x + s - 1, y + s * 0.82], radius=2, fill=color)
    d.line([x + 2, y + s * 0.24, x + s / 2, y + s * 0.56, x + s - 2, y + s * 0.24], fill=alpha((40, 30, 20, 255), 0.7), width=1)


def checkbox(x, y, s, on):
    rbox(x, y, s, s, RAISED, EDGE, 4)
    if on:
        d.line([x + s * 0.22, y + s * 0.52, x + s * 0.42, y + s * 0.72, x + s * 0.8, y + s * 0.28], fill=GOOD, width=2)


def bar(x, y, w, h, fill, color):
    """UiKit.Bar in Rimfolk's own look: a rounded track and a rounded fill."""
    rbox(x, y, w, h, alpha(INK, 0.08), alpha(INK, 0.18), int(h / 2))
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * fill), h - 2, alpha(color, 0.9), None, int(h / 2))


def button(x, y, w, label):
    rbox(x, y, w, 22, RAISED, EDGE, 6)
    text(x + w / 2 - tw(label, TINY) / 2, y + 5, label, TINY, INK)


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
text(GAP, y, "The council window's Council and Colony views, reviewed for looks", BIG, HEAD)
y += 30
text(GAP, y, "The game's own pictures beside what they name: people by their faces, peoples by their icons, things, commands and silver by theirs. Each pair: before the review, then after it.",
     SMALL, DIM)
y += 34

# ================================================================ 1. The calendar's days

y = section(y, "Calendar", K("CC_Cal_Days") + ": each day by what it is about, how it is kept by its picture")
days = [
    # (date, when, soon, name, origin, before glyph, after mark, way, way colour, way picture, extra pill)
    ("Aprimay 5", K("CC_Cal_Tomorrow"), True, K("CC_Cal_Name_Birthday", "Mara"), K("CC_Cal_Origin_Birthday", "Mara"), "Birth",
     lambda x, yy, s, ring: face(x, yy, s, ring, 0), K("CC_Cal_Way_Personal"), GOLD, None, None),
    ("Aprimay 9", K("CC_Cal_InDays", 5), True, cap(K("CC_Cal_Name_Battle", "the lantern wardens")), K("CC_Cal_Origin_Battle", "The lantern wardens", 5502, 6), "Raid",
     lambda x, yy, s, ring: people_icon("lantern wardens", x, yy, s), K("CC_Cal_Way_Feast"), GOLD, lambda x, yy, s: thing("fine meal", x, yy, s),
     (K("CC_Cal_Pill_Kept", 2), GOOD)),
    ("Jugust 2", K("CC_Cal_InDays", 18), False, cap(K("CC_Cal_Name_NewCrop", "rice")), K("CC_Cal_Origin_NewCrop", "rice", 5502), "CatFood",
     lambda x, yy, s, ring: thing("rice", x, yy, s), K("CC_Cal_Way_Feast"), GOLD, lambda x, yy, s: thing("fine meal", x, yy, s), None),
    ("Jugust 11", K("CC_Cal_InDays", 27), False, cap(K("CC_Cal_Name_Death", "Tomas")), K("CC_Cal_Origin_Death", "Tomas", 5503), "Death",
     lambda x, yy, s, ring: face(x, yy, s, ring, 3, dead=True), K("CC_Cal_Way_Remembrance"), FAINT, lambda x, yy, s: thing("grave", x, yy, s), None),
    ("Septober 3", K("CC_Cal_InDays", 49), False, cap(K("CC_Cal_Name_Walls")), K("CC_Cal_Origin_Walls", 5502), "CatDefense",
     lambda x, yy, s, ring: thing("wall", x, yy, s), K("CC_Cal_Way_Bonfire"), GOLD, lambda x, yy, s: thing("campfire", x, yy, s), None),
    ("Decembary 1", K("CC_Cal_InDays", 61), False, cap(K("CC_Cal_Name_Homecoming")), K("CC_Cal_Origin_Homecoming", "Ivo", 5503, 12), "WorldEvent",
     lambda x, yy, s, ring: thing("form caravan", x, yy, s), K("CC_Cal_Way_Feast"), GOLD, lambda x, yy, s: thing("fine meal", x, yy, s), None),
]
ROW = 48
H1 = 14 + ROW * len(days) + 30
bx, ax = panels(y, H1)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rw = COL - 28
    for i, (date, when, soon, name, origin, g, mark, way, wc, wpic, extra) in enumerate(days):
        zebra(x0 - 4, yy, rw + 8, ROW, i)
        tone = GOLD if soon else FAINT
        if after:
            mark(x0 + 5, yy + 5, DAY_MARK, tone)
        else:
            glyph(g, x0 + 6, yy + 6, 20, tone)
        text(x0 + 32, yy + 5, date, SMALL, tone)
        text(x0 + 32, yy + 26, when, TINY, DIM)
        nx = x0 + 32 + 130 + 8
        text(nx, yy + 4, name, SMALL, INK)
        px = nx + tw(name, SMALL) + 10
        px += (picture_pill(px, yy + 6, way, wc, wpic) if after else pill(px, yy + 6, way, wc)) + 4
        if extra:
            px += pill(px, yy + 6, extra[0], extra[1], "Ways") + 4
        text(nx, yy + 28, origin, TINY, FAINT, x0 + rw - 34 - nx)
        rbox(x0 + rw - 26, yy + 9, 24, 24, RAISED, EDGE, 6)
        glyph("More", x0 + rw - 22, yy + 13, 16, INK)
        yy += ROW
    if after:
        text(x0 + 4, yy + 8, "A face ringed gold when the day is near (grey for the dead); Rimfolk's glyph where the game has no picture.", TINY, DIM)
y += H1 + 26

# ================================================================ 2. Naming a day

y = section(y, "Naming a day", K("CC_Cal_Dialog_Way") + " each way with its picture")
ways = [("Feast", lambda x, yy, s: thing("fine meal", x, yy, s)), ("Remembrance", lambda x, yy, s: thing("grave", x, yy, s)), ("Rest", None),
        ("Games", lambda x, yy, s: thing("horseshoes pin", x, yy, s)), ("Bonfire", lambda x, yy, s: thing("campfire", x, yy, s)), ("Gifts", None),
        ("Hunt", lambda x, yy, s: thing("hunt", x, yy, s))]
H2 = 14 + 28 * len(ways) + 8
bx, ax = panels(y, H2)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    for i, (wy, pic) in enumerate(ways):
        lx = x0
        if after:
            if pic:
                pic(x0, yy + 3, 20)
            lx += 26
        label = cap(K("CC_Cal_Way_" + wy)) + ": " + K("CC_Cal_Way_" + wy + "_Desc")
        text(lx, yy + 5, label, SMALL, INK, x0 + COL - 60 - lx)
        cx = x0 + COL - 44
        d.ellipse([cx, yy + 5, cx + 16, yy + 21], outline=INK, width=2)
        if i == 0:
            disc(cx + 8, yy + 13, 4, INK)
        yy += 28
y += H2 + 26

# ================================================================ 3. The chronicle

y = section(y, "Chronicle", "each line with who or what it is about")
lines = [
    ("Day 61", "Raid", BAD, ("people", "lantern wardens"), "The lantern wardens raided the colony; Ivo held the gate."),
    ("Day 58", "Wedding", GOLD, ("face", 0), "Mara and Ivo were married by the fire."),
    ("Day 44", "Death", FAINT, ("dead", 3), "Tomas died of the flu, aged 61."),
    ("Day 40", "Trader", INK, ("people", "road league"), "A caravan of the road league came to trade."),
    ("Day 30", "History", INK, None, "Summer of 5503: a good harvest, one raid, a wedding."),
]
H3 = 14 + 30 * len(lines) + 30
bx, ax = panels(y, H3)
DATE_W = 74
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rail = x0 + DATE_W + 12
    d.line([rail, yy, rail, yy + 30 * len(lines)], fill=alpha(INK, 0.12), width=2)
    for i, (date, g, color, mk, words) in enumerate(lines):
        text(x0 + 4, yy + 7, date, TINY, FAINT)
        rbox(rail - 10, yy + 3, 20, 20, RAISED, alpha(color, 0.7), 10)
        glyph(g, rail - 7, yy + 6, 14, color)
        tx = x0 + DATE_W + 32
        if after and mk:
            kind, who = mk
            ring = alpha(color, 0.8)
            if kind == "people":
                people_icon(who, tx, yy + 4, LINE_MARK)
            else:
                face(tx, yy + 4, LINE_MARK, ring, who, dead=(kind == "dead"))
            tx += LINE_MARK + LINE_GAP
        text(tx, yy + 4, words, SMALL, FAINT if color == FAINT else INK)
        yy += 30
    if after:
        text(x0 + 4, yy + 6, "A colonist by their face (grey for the dead), a people by its icon; a season's summary keeps its words alone.", TINY, DIM)
y += H3 + 26

# ================================================================ 4. The dilemmas

y = section(y, "Dilemmas", K("CC_Dil_Waiting") + " and " + K("CC_Dil_History").lower())
H4 = 14 + 30 + 14 + 24 + 40 * 3 + 30
bx, ax = panels(y, H4)
rows = [
    ("Day 60", "Share the stores with the wardens' wounded?", "Feed them", None, ("Ivo", 1), K("CC_Dil_Went_WentWrong"), BAD, "They ate well and left at night."),
    ("Day 52", "Let Edda keep the stray dog?", "Keep it", None, ("Edda", 2), K("CC_Dil_Went_TookPlace"), GOOD, "Edda named it Ash."),
    ("Day 47", "Hold a feast for the harvest?", "Wait", K("CC_Dil_NoAnswer"), ("Mara", 0), K("CC_Dil_Went_AsAnswered"), FAINT, None),
]
cols = [(0, 60), (64, 220), (288, 120), (412, 100), (516, 150)]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rw = COL - 28
    if after:
        letter_icon(x0 + 6, yy + 6, 18, LETTER)
    else:
        glyph("Decree", x0 + 6, yy + 6, 18, GOLD)
    text(x0 + 32, yy + 7, "A stranger asks to winter with the colony", SMALL, INK)
    until = K("CC_Inbox_Until", DATE="tomorrow")
    text(x0 + rw - tw(until, TINY) - 6, yy + 9, until, TINY, FAINT)
    yy += 30 + 14
    d.rectangle([x0 - 4, yy, x0 + rw + 4, yy + 22], fill=alpha(INK, 0.04))
    heads = [K("CC_Dil_Col_Day"), K("CC_Dil_Col_Question"), K("CC_Dil_Col_Answer"), K("CC_Dil_Col_Who"), K("CC_Dil_Col_Went")]
    for (cx, cw), hd in zip(cols, heads):
        text(x0 + cx + 4, yy + 5, hd, TINY, FAINT)
    yy += 24
    for i, (day, q, a, asub, (who, wi), went, wcol, wsub) in enumerate(rows):
        zebra(x0 - 4, yy, rw + 8, 40, i)
        d.rectangle([x0 - 4, yy + 4, x0 - 3, yy + 36], fill=alpha(wcol, 0.8))
        text(x0 + cols[0][0] + 4, yy + 13, day, TINY, FAINT)
        text(x0 + cols[1][0] + 4, yy + 11, q, SMALL, INK, cols[1][1] - 6)
        if asub:
            text(x0 + cols[2][0] + 4, yy + 3, a, SMALL, rgb("#c9b89a"))
            text(x0 + cols[2][0] + 4, yy + 22, asub, TINY, FAINT, cols[2][1] - 6)
        else:
            text(x0 + cols[2][0] + 4, yy + 11, a, SMALL, rgb("#c9b89a"))
        wx = x0 + cols[3][0] + 4
        if after:
            face(wx, yy + 11, LINE_MARK, FAINT, wi)
            wx += LINE_MARK + LINE_GAP
        text(wx, yy + 13, who, TINY, LINK)
        gx = x0 + cols[4][0] + 4
        if after:
            state_chip(gx, yy + (2 if wsub else 10), went, wcol, cols[4][1] - 6)
            if wsub:
                text(gx, yy + 24, wsub, TINY, FAINT, cols[4][1] - 6)
        else:
            if wsub:
                text(gx, yy + 3, went, SMALL, wcol)
                text(gx, yy + 22, wsub, TINY, FAINT, cols[4][1] - 6)
            else:
                text(gx, yy + 11, went, SMALL, wcol)
        yy += 40
    if after:
        text(x0 + 4, yy + 6, "The question's letter as it waits in the letter stack; who by their face; how it went as a status chip, what came of it beneath.", TINY, DIM)
y += H4 + 26

# ================================================================ 5. The overview

y = section(y, "Overview", "the wealth by its silver; each line by what it is about")
H5 = 14 + 150 + 30
bx, ax = panels(y, H5)
coming = [(("people", "lantern wardens"), K("CC_Overview_Fight", "The lantern wardens", "4 days")),
          (("thing", "thrumbo"), "Old Grey, the thrumbo the colony watches: wary, named 12 days ago.")]
lately = [(("face", 1), "Day 61: The lantern wardens raided the colony; Ivo held the gate."),
          (("face", 0), "Day 58: Mara and Ivo were married by the fire.")]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    # The wealth tile.
    rbox(x0, yy, 200, 80, RAISED, EDGE, 8)
    if after:
        thing("silver", x0 + 10, yy + 12, 22)
    else:
        glyph("Trader", x0 + 10, yy + 12, 22, FAINT)
    text(x0 + 40, yy + 8, "48,210", MEDIUM, INK)
    text(x0 + 10, yy + 38, K("CC_Overview_TileWealth"), TINY, FAINT)
    pts = [30, 34, 33, 38, 41, 40, 46, 48]
    lx, lw = x0 + 10, 64
    poly = [(lx + i * lw / 7, yy + 74 - (v - 28) / 22 * 14) for i, v in enumerate(pts)]
    d.line(poly, fill=GOOD, width=2)
    text(lx + lw + 6, yy + 58, K("CC_Overview_Trend", "+2,150"), TINY, GOOD)
    # Two columns of lines.
    for ci, (head, g, hc, items) in enumerate(((K("CC_Overview_Coming"), "World", BAD, coming), (K("CC_Overview_Lately"), "Chronicle", FAINT, lately))):
        cx = x0 + 214 + ci * 236
        cw = 228
        ch = 150
        rbox(cx, yy, cw, ch, RAISED, EDGE, 8)
        glyph(g, cx + 8, yy + 8, 14, hc)
        text(cx + 26, yy + 6, head, SMALL_B, hc if hc != FAINT else HEAD)
        ly = yy + 32
        dot = DIM if hc == FAINT else hc
        for (kind, who), words in items:
            lead = (8 + COLUMN_MARK + 4) if after else 16
            if after:
                if kind == "people":
                    people_icon(who, cx + 8, ly + 1, COLUMN_MARK)
                elif kind == "thing":
                    thing(who, cx + 8, ly + 1, COLUMN_MARK)
                else:
                    face(cx + 8, ly + 1, COLUMN_MARK, dot, who)
            else:
                disc(cx + 10, ly + 7, 2, dot)
            # Wrap the words into the card.
            words_left, line = words.split(" "), ""
            for wd in words_left:
                if tw(line + " " + wd, TINY) > cw - lead - 8 and line:
                    text(cx + lead, ly, line, TINY, INK)
                    ly += 15
                    line = wd
                else:
                    line = (line + " " + wd).strip()
            text(cx + lead, ly, line, TINY, INK)
            ly += 20
    if after:
        text(x0 + 4, yy + 160, "The wealth is counted in silver; a fight by its people, the watched beast as itself, the chronicle's lines by who they are about.", TINY, DIM)
y += H5 + 26

# ================================================================ 6. The ambition and its meeting

y = section(y, "Ambition", "each goal by the thing it is about; a meeting's faces")
goals = [
    (True, K("CC_Goal_BedsForAll", 7, 7), "bed", 1.0),
    (False, K("CC_Goal_FoodDays", 30, 18), "simple meal", 0.6),
    (False, K("CC_Goal_SafeWalls", "80%", "62%"), "wall", 0.62),
    (False, K("CC_Goal_CalmDays", 15, 4), None, 0.27),
]
H6 = 14 + 30 * len(goals) + 14 + 128 + 30
bx, ax = panels(y, H6)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rw = COL - 28
    for i, (done, words, pic, p) in enumerate(goals):
        zebra(x0 - 4, yy, rw + 8, 30, i)
        checkbox(x0 + 6, yy + 4, 22, done)
        tx = x0 + 36
        if after and pic:
            thing(pic, tx, yy + 4, DAY_MARK)
        if after:
            tx += DAY_MARK + 6
        text(tx, yy + 7, words, SMALL, GOOD if done else INK, x0 + rw - 130 - tx)
        bar(x0 + rw - 120, yy + 11, 114, 8, p, GOOD if done else GOLD)
        yy += 30
    yy += 14
    # The meeting's card.
    ch = 128 if after else 128 - MEETING_FACE - 8
    rbox(x0, yy, rw, ch, RAISED, EDGE, 8)
    glyph("Council", x0 + rw / 2 - 18, yy + 10, 36, DIM)
    line = "The council is meeting in the hall right now (2 so far). On the table: a stone wall."
    text(x0 + rw / 2 - tw(line, SMALL) / 2, yy + 52, line, SMALL, INK)
    by = yy + 76
    if after:
        people = [(0, GOOD), (1, GOOD), (2, FAINT), (3, FAINT)]
        fw = len(people) * (MEETING_FACE + 4)
        fx = x0 + rw / 2 - fw / 2
        for who, rc in people:
            face(fx, by, MEETING_FACE, rc, who)
            fx += MEETING_FACE + 4
        by += MEETING_FACE + 8
    bar(x0 + 20, by + 4, rw - 40, 10, 0.4, GOLD)
    if after:
        text(x0 + 4, yy + ch + 6, "Taming by the game's tame mark; a goal about no one thing (a mood, a skill) keeps its words. Who came ringed as done, who is coming faint.", TINY, DIM)
y += H6 + 26

# ================================================================ 7. The offices

y = section(y, K("CC_Offices_Header"), "competence as a bar; the appoint menu with each candidate's picture")
H7 = 14 + 30 * 2 + 12 + 26 * 3 + 30
bx, ax = panels(y, H7)
offices = [("Steward", ("Mara", 0), 14), ("Marshal", ("Ivo", 1), 7)]
cands = [("Edda", 2, 11), ("Mara", 0, 14), ("Ivo", 1, 7)]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    rw = COL - 28
    for i, (office, (who, wi), comp) in enumerate(offices):
        zebra(x0 - 4, yy, rw + 8, 30, i)
        glyph("Office", x0 + 6, yy + 6, 18, GOLD)
        text(x0 + 30, yy + 7, office, SMALL, INK)
        rbox(x0 + 186, yy + 3, 100, 24, RAISED, EDGE, 12)
        face(x0 + 188, yy + 3, 24, GOLD, wi)
        text(x0 + 216, yy + 7, who, SMALL, LINK)
        cx = x0 + 372 - 186 + 120
        label = K("CC_Office_Competence", comp)
        if after:
            bar(cx, yy + 12, 40, 6, min(1.0, comp / 20.0), GOLD)
            cx += 46
        text(cx, yy + 9, label, TINY, FAINT)
        button(x0 + rw - 230, yy + 4, 120, K("CC_Office_Appoint"))
        button(x0 + rw - 105, yy + 4, 100, K("CC_Office_Dismiss"))
        yy += 30
    yy += 12
    # The appoint menu, as the game draws a float menu.
    mw = 220
    mx = x0 + rw - 230
    rbox(mx, yy, mw, 26 * len(cands) + 4, (32, 34, 37, 255), alpha(INK, 0.25), 2)
    for k, (name, wi, comp) in enumerate(cands):
        ly = yy + 2 + k * 26
        lx = mx + 8
        if after:
            body(lx, ly + 2, 22, wi)
            lx += 28
        text(lx, ly + 5, name + " (" + K("CC_Office_Competence", comp) + ")", SMALL, INK)
    if after:
        text(x0 + 4, yy + 26 * len(cands) + 10, "Each candidate by the game's own picture of them, as the game's menus of people show them.", TINY, DIM)
y += H7 + 26

text(GAP, y, "Sample data, drawn from the code's layout and words; the portraits and the game's letter are stand-ins here, the other pictures the game's and Rimfolk's own.", TINY, DIM)
y += 24

img = img.crop((0, 0, W, y))
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT), img.size)
