#!/usr/bin/env python3
"""
A design preview of the cards' review for looks (docs/ui-review/cards.md; Source/ColonyCouncil/UI/UiKitCards2.cs and the
windows it changed), drawn with Pillow in Rimfolk's own look as before and after strips, one pair for each change: an event
card's answers with the game's picture of what each line names (silver, the goods, the people) or the face of the one person
it is about, and its "See also" links by the picture of what they open; a card's head chips by the picture of what they lead
to; the letters read again with the one they are with at the head and each sheet by its writer's face; the letter window
with their people by its icon, the help by the game's pictures, the writer and the rider by their faces; the item and weapon
cards' colonist by their face; the Almanac's expansion parts by the game's own icons; a portrait's rules as pills and its
distance as bars.

The palette is read from UI/SkinMath.cs, the words from the English language files, Rimfolk's glyphs from
Textures/ColonyCouncil/Icons and the peoples' icons from Textures/ColonyCouncil/Peoples (tinted in their colours as the game
tints them), and the game's own icons (silver, herbal medicine, pemmican, the expansions' icons) come through
Tools/preview_icons.py. It is not the game's own rendering: the portraits and the game's info mark are drawn as simple
stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): the Kiln Guild's reeve of Ashford, Edda Marsh, writing with the colony's Mara; a
toll on the road to Ashford; a longsword's card for Mara; the Almanac open at Ideology; a painted picture for Tam.

    python3 Tools/ui_review_cards_preview.py       # writes docs/ui-review-cards-preview.png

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
OUT = os.path.join(ROOT, "docs", "ui-review-cards-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
kit_math = read("UI/UiKitCards2Math.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def fconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", kit_math)
    return float(m.group(1))


ROW_DOT, ROW_PIC, ROW_GAP = fconst("RowDot"), fconst("RowPictureSide"), fconst("RowGap")
HEADING_FACE, SHEET_FACE, LETTER_HEAD_FACE = fconst("HeadingFace"), fconst("SheetFace"), fconst("LetterHeadFace")
INDENT_PICTURED = ROW_DOT + ROW_GAP + ROW_PIC + ROW_GAP + 2
INDENT_PLAIN = ROW_DOT + ROW_GAP + 2

P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe", "Soon", "Danger", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def frac(r, g, b, a=1.0):
    return (int(r * 255), int(g * 255), int(b * 255), int(a * 255))


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, BAD = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"])
# The letters' paper (Letters/LetterReadWindow.cs, LetterPaper).
PAPER, PAPER_EDGE, PAPER_INK = frac(0.93, 0.89, 0.80), frac(0.62, 0.55, 0.43), frac(0.17, 0.14, 0.11)

# The sample's peoples: Rimfolk's own, with their icons and the first colour of their spectrum (Defs/PeopleDefs).
PEOPLE = {
    "Kiln Guild": ("KilnGuild", frac(0.74, 0.54, 0.12)),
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


def verb(key, form=0):
    """One form of a hint's verb ("rises|rise"): the impact words keep a verb's forms side by side."""
    return WORDS[key].split("|")[form]


def cap(s):
    return s[:1].upper() + s[1:]


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


def serif(size, italic=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Caladea-%s.ttf" % ("Italic" if italic else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSerif%s.ttf" % ("-Italic" if italic else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return font(size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
SMALL_B = font(14, True)
LETTER = serif(13)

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


def people_icon(name, x, y, size, town=False):
    """A people's icon (or its town's world icon) in its colour, as the game draws FactionIcon and ExpandingIcon."""
    tex, color = PEOPLE[name]
    im = tinted(os.path.join(PEOPLES, tex + ("Town" if town else "") + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c)


def thing(key, x, y, size, faded=1.0):
    """The game's own icon of a thing (Tools/preview_icons.py); a grey square where it can't be had."""
    im = game_icon(key, int(size))
    if im is None:
        rbox(x + 2, y + 2, size - 4, size - 4, alpha(FAINT, 0.4 * faded), None, 3)
        return
    if faded < 1.0:
        im = im.copy()
        im.putalpha(Image.eval(im.split()[3], lambda v: int(v * faded)))
    img.paste(im, (int(x), int(y)), im)


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


def ring(cx, cy, r, c, width=2):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=width)


PILL_H = 18


def pill_w(label):
    return tw(label, TINY) + 22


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


def state_chip(x, y, label, color, h=20):
    """UiKit.StateChip: a frame with the dot of its colour and its words in that colour."""
    w = tw(label, TINY) + 24
    rbox(x, y, w, h, RAISED, EDGE, 6)
    disc(x + 10, y + h / 2, 3.5, color)
    text(x + 18, y + (h - 13) / 2, label, TINY, color)
    return w


def faction_chip(x, y, name, h=20):
    """UiKit.FactionChip: the people's icon in its colour, its name."""
    w = h + 10 + tw(name, TINY)
    rbox(x, y, w, h, RAISED, EDGE, 6)
    people_icon(name, x + 3, y + 2, h - 4)
    text(x + h + 4, y + (h - 13) / 2, name, TINY, INK)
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


MARA = dict(skin=(214, 178, 146, 255), hair=(120, 62, 36, 255))
EDDA = dict(skin=(190, 150, 118, 255), hair=(150, 150, 146, 255))
TAM = dict(skin=(150, 110, 80, 255), hair=(30, 26, 24, 255))


def info_mark(x, y, s, c):
    """A stand-in for the game's info mark (TexButton.Info): an "i" in a ring."""
    ring(x + s / 2, y + s / 2, s / 2 - 1, c, 2)
    disc(x + s / 2, y + s * 0.3, 1.3, c)
    d.line([x + s / 2, y + s * 0.45, x + s / 2, y + s * 0.75], fill=c, width=2)


def button(x, y, w, h, label, primary=False, enabled=True):
    rbox(x, y, w, h, alpha(GOLD, 0.9) if primary else RAISED, EDGE, 6)
    c = GROUND if primary else (INK if enabled else DIM)
    text(x + (w - tw(label, SMALL)) / 2, y + (h - 17) / 2, label, SMALL, c, w - 10)


def radio(x, y, label, on):
    ring(x + 9, y + 12, 7, INK if on else FAINT, 2)
    if on:
        disc(x + 9, y + 12, 3.5, GOLD)
    text(x + 22, y + 4, label, SMALL, INK)


def section_title(x, y, w, title):
    """UiKit.SectionTitle: the heading's words, a line under them (22 px down)."""
    text(x, y + 2, title, SMALL_B, HEAD)
    d.line([x, y + 22, x + w, y + 22], fill=alpha(EDGE, 1.0), width=1)


def thing_chip(x, y, label, draw_pic=None):
    """UiKit.ThingChip: its picture (or the empty room for one), its name as a link."""
    w = 20 + 2 + tw(label, TINY) + 8
    rbox(x, y, w, 20, RAISED, EDGE, 6)
    if draw_pic:
        draw_pic(x + 2, y + 2, 16)
    text(x + 22, y + 3, label, TINY, LINK)
    d.line([x + 22, y + 16, x + 22 + tw(label, TINY) - 2, y + 16], fill=alpha(LINK, 0.5), width=1)
    return w


def wrap(s, f, w):
    words, lines, cur = s.split(), [], ""
    for word in words:
        t = (cur + " " + word).strip()
        if tw(t, f) <= w:
            cur = t
        else:
            lines.append(cur)
            cur = word
    if cur:
        lines.append(cur)
    return lines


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
text(GAP, y, "The cards, reviewed for looks", BIG, HEAD)
y += 30
text(GAP, y, "The game's own pictures beside what they name: silver, goods, peoples, towns, expansions and faces. Each pair: the window before the review, then after it.", SMALL, DIM)
y += 34

# ================================================================ 1. The event card's answers

y = section(y, "Event card", K("CC_EventCard_Answers") + " and " + K("CC_EventCard_SeeAlso") + ": what each answer costs or risks")
H1 = 266
bx, ax = panels(y, H1)
silver = lambda x, yy, s, f=1.0: thing("silver", x, yy, s, f)
herbs = lambda x, yy, s, f=1.0: thing("herbal medicine", x, yy, s, f)
guild = lambda x, yy, s, f=1.0: people_icon("Kiln Guild", x, yy, s)
mara = lambda x, yy, s, f=1.0: face(x, yy, s, BAD, alpha_=f, **MARA)
answers = [
    ("Pay the toll and go on", "Costs silver and some of the stores.", True, [
        (-1, False, cap(K("CC_ImpactHint_CostsSilver", "120").split("|")[0]), silver),
        (-1, False, cap(K("CC_ImpactHint_Uses", "4", "herbal medicine").split("|")[0]), herbs),
        (-1, False, cap(K("CC_ImpactHint_Relations", "the Kiln Guild")) + " " + verb("CC_ImpactHint_Worsen", 0).replace(" {0}", "").replace("{0}", "") + " a little", guild),
    ]),
    ("Send Mara to talk them down", "Nothing paid; it may not work.", True, [
        (0, True, K("CC_ImpactHint_RiskHead_1"), None),
        (-1, True, "Mara " + verb("CC_ImpactHint_StrainUp", 0).replace("{0}", "some"), mara),
        (-1, True, "Everyone (6) gets a little less rest", None),
    ]),
]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    section_title(x0, yy, COL - 28, K("CC_EventCard_Answers"))
    yy += 32
    aw = (COL - 28 - 8) / 2
    for i, (label, line, can, rows) in enumerate(answers):
        cx = x0 + i * (aw + 8)
        rbox(cx, yy, aw, 132, RAISED, EDGE, 8)
        tx, ty = cx + 12, yy + 10
        text(tx, ty, label, SMALL, INK)
        ty += 20
        text(tx, ty + 2, line, TINY, FAINT)
        ty += 22
        indent = INDENT_PICTURED if after and any(r[3] for r in rows) else INDENT_PLAIN
        for sign, risk, words, pic in rows:
            c = SOON if risk and sign == 0 else GOOD if sign > 0 else BAD if sign < 0 else FAINT
            disc(tx + 1 + ROW_DOT / 2, ty + 5 + ROW_DOT / 2, ROW_DOT / 2, c)
            if after and pic:
                pic(tx + 1 + ROW_DOT + ROW_GAP, ty, ROW_PIC)
            text(tx + indent, ty + 1, words, TINY, SOON if risk and sign == 0 else INK, aw - 24 - indent)
            ty += ROW_PIC + 1 if after and pic else 15
    yy += 132 + 12
    section_title(x0, yy, COL - 28, K("CC_EventCard_SeeAlso"))
    yy += 32
    lx = x0
    for label, pic in (("Kiln Guild", guild), ("Herbal medicine", herbs), ("Ashford", lambda x, yy_, s, f=1.0: people_icon("Kiln Guild", x, yy_, s, town=True))):
        bw = 32 + tw(label, SMALL) + 14
        rbox(lx, yy, bw, 28, RAISED, EDGE, 6)
        if after:
            pic(lx + 8, yy + 5, 18)
        else:
            info_mark(lx + 8, yy + 5, 18, FAINT)
        text(lx + 32, yy + 5, label, SMALL, LINK)
        lx += bw + 6
y += H1 + 26
text(GAP, y - 18, "A line about several people, or what has no picture of the game's, keeps its dot alone; the words of a card's lines start together. Two of the same name show no face.", TINY, DIM)
y += 8

# ================================================================ 2. A card's head chips

y = section(y, "A card's head", "the chips that lead to a town, a people or a person")
H2 = 96
bx, ax = panels(y, H2)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    face(x0, yy, 60, GOOD, **EDDA)
    hx = x0 + 72
    text(hx, yy + 2, "Edda Marsh", MEDIUM, INK)
    text(hx, yy + 26, "Reeve of Ashford, of the Kiln Guild", TINY, FAINT)
    cx, cy = hx, yy + 46
    town = (lambda x, yy_, s: people_icon("Kiln Guild", x, yy_, s, town=True)) if after else None
    tam = (lambda x, yy_, s: face(x, yy_, s, (110, 116, 122, 255), **TAM)) if after else None
    cx += thing_chip(cx, cy, "Ashford", town) + 4
    cx += thing_chip(cx, cy, "Kiln Guild", lambda x, yy_, s: people_icon("Kiln Guild", x, yy_, s)) + 4
    cx += thing_chip(cx, cy, "Tam Reed", tam) + 4
    cx += state_chip(cx, cy, cap(K("CC_Notable_Regard_1")), GOOD) + 4
y += H2 + 26
text(GAP, y - 18, "Before, a chip to a town, a person known only by name or a place had an empty square where its picture goes; the people's chip already had its icon.", TINY, DIM)
y += 8

# ================================================================ 3. Letters read again

y = section(y, "Letters read again", K("CC_LetterRead_Title", NAME="Edda Marsh", TOWN="Ashford"))
H3 = 318
bx, ax = panels(y, H3)
sheets = [
    (True, K("CC_LetterRead_Ours", PAWN="Mara", DATE="3 Aprimay 5501"),
     "Most dear Edda, the winter hath been long with us and we would know how Ashford fareth. We have herbs to spare, should the guild have need of them."),
    (False, K("CC_LetterRead_Theirs", PAWN="Edda Marsh", DATE="12 Aprimay 5501"),
     "Good Mara, thy letter found us well enough. The kilns are cold till the thaw, and herbs would be most welcome."),
]
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    text(x0, yy, K("CC_LetterRead_Title", NAME="Edda Marsh", TOWN="Ashford"), MEDIUM, HEAD)
    yy += 32
    if after:
        s = LETTER_HEAD_FACE
        face(x0, yy + 2, s, GOOD, **EDDA)
        hx = x0 + s + 10
        text(hx, yy + 4, "Edda Marsh, reeve of Ashford", SMALL, INK)
        cx = hx + faction_chip(hx, yy + 26, "Kiln Guild") + 6
        state_chip(cx, yy + 26, cap(K("CC_Notable_Regard_1")), GOOD)
        yy += s + 10
        d.line([x0, yy - 4, x0 + COL - 28, yy - 4], fill=EDGE, width=1)
    for ours, head, body in sheets:
        inset = 0 if ours else 10
        hx = x0 + inset
        if after:
            fs = SHEET_FACE
            if ours:
                face(hx, yy, fs, GOOD, **MARA)
            else:
                face(hx, yy, fs, GOOD, **EDDA)
            hx += fs + 6
        text(hx, yy + (4 if after else 3), head, TINY, FAINT)
        yy += 24 if after else 20
        pw = COL - 28 - inset - (0 if ours else 0)
        lines = wrap(body, LETTER, pw - 28)
        ph = 16 + 17 * len(lines)
        rbox(x0 + inset, yy, pw, ph, PAPER, PAPER_EDGE, 3)
        for k, ln in enumerate(lines):
            text(x0 + inset + 14, yy + 8 + 17 * k, ln, LETTER, PAPER_INK)
        yy += ph + 10
    if not after:
        yy += LETTER_HEAD_FACE + 10
    button(x0 + COL - 28 - 120, y + H3 - 40, 120, 28, K("CC_LetterRead_WriteBack"))
y += H3 + 26
text(GAP, y - 18, "The one the letters are with at the head (a preview on hover, their card on a click), ringed by their regard; each sheet by its writer's face, set in as the sheet is.", TINY, DIM)
y += 8

# ================================================================ 4. The letter window

y = section(y, "The letter window", K("CC_LetterDlg_Title"))
H4 = 214
bx, ax = panels(y, H4)
writer = K("CC_LetterDlg_Writer", PAWN="Mara", SOCIAL="9", REGARD=K("CC_Notable_RegardOf_2"))
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    face(x0, yy, 44, GOOD, **EDDA)
    wx = x0 + 52
    button(wx, yy, 240, 24, "Edda Marsh, reeve of Ashford")
    rx = wx
    if after:
        rx += faction_chip(rx, yy + 24 + 2, "Kiln Guild") + 8
    text(rx, yy + 28, cap(K("CC_Notable_Regard_1")), TINY, GOOD)
    yy += 56
    text(x0, yy + 4, K("CC_LetterDlg_Ask"), SMALL, INK)
    hx = 22 if after else 0
    if after:
        thing("herbal medicine", x0 + 124, yy + 3, 18)
        thing("pemmican", x0 + 300, yy + 3, 18)
    radio(x0 + 124 + hx, yy, cap(K("CC_Letter_Help_Medicine")), True)
    radio(x0 + 300 + hx, yy, cap(K("CC_Letter_Help_Food")), False)
    yy += 34
    text(x0, yy + 5, K("CC_LetterDlg_Who"), SMALL, INK)
    bxx = x0 + 124
    if after:
        face(bxx, yy + 1, 24, GOOD, **MARA)
        bxx += 30
    button(bxx, yy, 260, 26, writer)
    yy += 34
    text(x0, yy + 4, K("CC_LetterDlg_How"), SMALL, INK)
    radio(x0 + 124, yy, K("CC_LetterDlg_ByHand"), False)
    radio(x0 + 340, yy, K("CC_LetterDlg_ByRider"), True)
    yy += 28
    rdx = x0 + 340
    if after:
        face(rdx, yy, 24, GOOD, **TAM)
        rdx += 28
    button(rdx, yy, x0 + 540 - rdx, 24, "Tam")
y += H4 + 26
text(GAP, y - 18, "Their people by its icon beside their regard; the help by the game's medicine and food of their age; the writer and the rider by their faces, and each menu of people by portraits.", TINY, DIM)
y += 8

# ================================================================ 5. The item and weapon cards' colonist

y = section(y, "Item and weapon cards", K("CC_Weapon_Sec_For", PAWN="Mara") + ": the colonist the card speaks for")
H5 = 96
bx, ax = panels(y, H5)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    w = COL - 28
    title = K("CC_Weapon_Sec_For", PAWN="Mara")
    if after:
        s = HEADING_FACE - 4
        face(x0, yy + 1, s, GOOD, **MARA)
        off = s + 6
        d.line([x0, yy + 22, x0 + off, yy + 22], fill=EDGE, width=1)
        section_title(x0 + off, yy, w - 150 - off, title)
    else:
        section_title(x0, yy, w - 150, title)
    button(x0 + w - 144, yy - 2, 144, 24, K("CC_Weapon_ChooseColonist"))
    yy += 32
    rbox(x0, yy, 52, 34, RAISED, EDGE, 6)
    text(x0 + 14, yy + 8, "7.4", SMALL_B, GOOD)
    text(x0 + 60, yy, K("CC_Weapon_ForLine", PAWN="Mara", RATING="7.4", REFERENCE="6.1"), SMALL, INK)
    text(x0 + 60, yy + 18, "A good hand with a blade; the sword is longer than her own.", TINY, FAINT)
y += H5 + 26
text(GAP, y - 18, "The colonist by their face, ringed as the kit rings colonists; the menu to choose another shows each by their portrait. The apparel card's heading is the same.", TINY, DIM)
y += 8

# ================================================================ 6. The Almanac's parts

y = section(y, "The Almanac", "its parts, and the expansions' own icons for the parts about them")
cats = [("All", "Almanac", None), ("Basics", "CatBasics", None), ("Health", "CatHealth", None), ("Royalty", "CatRoyalty", "royalty"),
        ("Ideology", "CatIdeology", "ideology"), ("Biotech", "CatBiotech", "biotech"), ("Anomaly", "CatAnomaly", "anomaly"),
        ("Odyssey", "CatOdyssey", "odyssey"), ("Mods", "CatMods", None)]
counts = [212, 14, 22, 18, 26, 31, 12, 9, 6]
H6 = 26 * len(cats) + 28
bx, ax = panels(y, H6)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 14
    lw = 280
    for i, (cat, gl, game) in enumerate(cats):
        active = cat == "Ideology"
        if active:
            rbox(x0 - 4, yy, lw + 8, 26, alpha(GOLD, 0.12), alpha(GOLD, 0.4), 4)
        label = K("CC_Almanac_All") if cat == "All" else K("CC_AlmanacCat_" + cat)
        if after and game:
            thing(game, x0 + 2, yy + 5, 16, 1.0 if active else 0.7)
        else:
            glyph(gl, x0 + 2, yy + 5, 16, GOLD if active else FAINT)
        text(x0 + 24, yy + 5, label, SMALL, INK if active else alpha(INK, 0.85))
        text(x0 + lw - tw(str(counts[i]), TINY), yy + 7, str(counts[i]), TINY, FAINT)
        yy += 26
    # The page's head: the part's icon before its name.
    px = x0 + lw + 30
    if after:
        thing("ideology", px, y + 16, 22)
    else:
        glyph("CatIdeology", px, y + 16, 22, GOLD)
    text(px + 30, y + 16, "Roles and rituals", MEDIUM, HEAD)
    text(px + 30, y + 40, K("CC_AlmanacCat_Ideology") + " · 4 min read", TINY, FAINT)
    if after:
        text(px, y + 70, "The game's own icon in its own colours,", TINY, DIM)
        text(px, y + 84, "quieter while its part isn't chosen;", TINY, DIM)
        text(px, y + 98, "Rimfolk's glyphs for Rimfolk's own parts.", TINY, DIM)
y += H6 + 26

# ================================================================ 7. A portrait's About window

y = section(y, "About this picture", K("CC_PortraitAbout_Rules") + "; " + K("CC_PortraitAbout_Costs"))
rules = [("CC_PortraitAbout_RuleKind", "Baseliner human", True), ("CC_PortraitAbout_RuleSex", "male", True),
         ("CC_PortraitAbout_RuleAge", "adult", True), ("CC_PortraitAbout_RuleSkin", "dark", False)]
costs = [("CC_PortraitAbout_CostSkin", 0.80), ("CC_PortraitAbout_CostHairColour", 0.0), ("CC_PortraitAbout_CostHair", 0.35),
         ("CC_PortraitAbout_CostBeard", 0.0), ("CC_PortraitAbout_CostBuild", 0.10), ("CC_PortraitAbout_CostEra", 0.25),
         ("CC_PortraitAbout_CostDress", 0.40), ("CC_PortraitAbout_CostFeatures", 0.0), ("CC_PortraitAbout_CostMarks", 0.15),
         ("CC_PortraitAbout_CostLooks", 0.20)]
most = max(c for _, c in costs)
H7 = 32 + 22 * len(rules) + 12 + 32 + 22 * (len(costs) + 1) + 18
bx, ax = panels(y, H7)
for x0, after in ((bx, False), (ax, True)):
    yy = y + 12
    w = COL - 28
    section_title(x0, yy, w, K("CC_PortraitAbout_Rules"))
    yy += 32
    for key, theirs, met in rules:
        text(x0, yy + 3, K(key), SMALL, FAINT, 226)
        text(x0 + 234, yy + 3, K("CC_PortraitAbout_Theirs", VALUE=theirs), SMALL, INK)
        word = K("CC_PortraitAbout_Met" if met else "CC_PortraitAbout_NotMet")
        if after:
            pw = min(80, pill_w(word))
            pill(x0 + w - pw, yy + 2, word, GOOD if met else BAD)
        else:
            text(x0 + w - tw(word, SMALL), yy + 3, word, SMALL, GOOD if met else BAD)
        yy += 22
    yy += 12
    section_title(x0, yy, w, K("CC_PortraitAbout_Costs"))
    yy += 32
    cw = min(w, 560 if after else 360)
    for key, cost in costs:
        lw = min(170 + 110, cw * 0.5) if after else cw - 70
        text(x0, yy + 3, K(key), SMALL, FAINT, lw)
        if after:
            bw = max(10, cw - 70 - lw - 12)
            bxx = x0 + lw + 6
            rbox(bxx, yy + 8, bw, 6, alpha(EDGE, 1.0), None, 3)
            share = 0 if most <= 0 or cost <= 0 else min(1.0, cost / most)
            if share > 0:
                rbox(bxx, yy + 8, max(6, bw * share), 6, COOL if cost > 0 else DIM, None, 3)
        n = "%.2f" % cost
        text(x0 + cw - tw(n, SMALL), yy + 3, n, SMALL, INK if cost > 0 else FAINT)
        yy += 22
    d.line([x0, yy + 1, x0 + cw, yy + 1], fill=EDGE, width=1)
    total = "%.2f" % sum(c for _, c in costs)
    text(x0, yy + 6, K("CC_PortraitAbout_CostTotal"), SMALL, INK)
    text(x0 + cw - tw(total, SMALL), yy + 6, total, SMALL, INK)
y += H7 + 26

text(GAP, y, "Sample data, drawn from the code's layout and words; the portraits and the game's info mark are stand-ins here, the other pictures the game's and Rimfolk's own.", TINY, DIM)
y += 24

img = img.crop((0, 0, W, y))
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT), img.size)
