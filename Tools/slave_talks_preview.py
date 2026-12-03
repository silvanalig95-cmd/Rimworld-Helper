#!/usr/bin/env python3
"""
A design preview of the talks that win a slave over (Source/ColonyCouncil/Slaves/SlaveTalks*.cs), drawn with Pillow:
the slave tab with the game's own options and Rimfolk's "win over" among them, the line under them with how the talks
stand as a pill and its tooltip in words; the slave's inspect line; a talk said in turn over the two's heads; and the
two cards at the end of the talks, in Rimfolk's own look: won over (the slave asks to stay free) and failed (the slave
asks to go home), each with the slave's and the warden's faces, the people they were taken from by its icon in its
colour with its stance, and how the talks ended as a pill beside the card's kind; and the going home greyed out with
why when their people are at war with the colony.

The palette is read from UI/SkinMath.cs, the words from Languages/English/Keyed (Rimfolk_SlaveTalks.xml and the game's
words Rimfolk keeps), Rimfolk's glyphs from Textures/ColonyCouncil/Icons and the people's icon from
Textures/ColonyCouncil/Peoples, tinted in its colour as the game tints it. The game's own slave tab is drawn in the
game's plain look, its labels as the game's Ideology defs name them. It is not the game's own rendering: the portraits
are simple stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): Ilse, a slave taken from the Redgrass Herders (a herding folk), and the
colony's warden Mara.

    python3 Tools/slave_talks_preview.py       # writes docs/slave-talks-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
PEOPLES = os.path.join(ROOT, "Textures", "ColonyCouncil", "Peoples")
OUT = os.path.join(ROOT, "docs", "slave-talks-preview.png")

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    h = m.group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


def frac(r, g, b, a=1.0):
    return (int(r * 255), int(g * 255), int(b * 255), int(a * 255))


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge"))
GOOD, COOL, BAD = hexconst("Ally"), hexconst("Cool"), hexconst("Foe")
# The game's own look (the slave tab): its window grey, its text and the suppression bar's colour.
G_BACK, G_EDGE, G_INK, G_GREY, G_BAR = (21, 25, 29, 255), (70, 74, 80, 255), (230, 230, 230, 255), (150, 150, 150, 255), (138, 112, 62, 255)
# The letter's colour (Defs/Misc/Rimfolk_SlaveTalks.xml) and the sample's people (Defs/PeopleDefs, the herding folk).
LETTER = (160, 185, 200, 255)
HERDERS = ("Herders", frac(0.66, 0.36, 0.20))

WORDS = {}
for f in os.listdir(os.path.join(ROOT, "Languages", "English", "Keyed")):
    if f.endswith(".xml"):
        try:
            for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
                WORDS[e.tag] = e.text or ""
        except ET.ParseError:
            pass


def K(key, **args):
    s = WORDS[key]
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


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(21)
SMALL_B = font(14, True)

GAP = 24
LEFT, RIGHT = 520, 640
W = GAP * 3 + LEFT + RIGHT
img = Image.new("RGB", (W, 1500), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
_cache = {}


def tinted(path, size, color):
    key = (path, int(size), color)
    if key not in _cache:
        if not os.path.exists(path):
            _cache[key] = None
        else:
            im = Image.open(path).convert("RGBA")
            im.thumbnail((int(size), int(size)), Image.LANCZOS)
            sq = Image.new("RGBA", (int(size), int(size)), (0, 0, 0, 0))
            sq.paste(im, ((int(size) - im.width) // 2, (int(size) - im.height) // 2), im)
            t = Image.new("RGBA", sq.size, color[:3] + (255,))
            t.putalpha(Image.eval(sq.split()[3], lambda v: v * color[3] // 255))
            _cache[key] = t
    return _cache[key]


def paste(im, x, y):
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def glyph(name, x, y, size, color):
    paste(tinted(os.path.join(ICONS, name + ".png"), size, color), x, y)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c)


def wrap(s, f, w):
    out = []
    for para in s.split("\n"):
        words, cur = para.split(), ""
        for word in words:
            t = (cur + " " + word).strip()
            if tw(t, f) <= w:
                cur = t
            else:
                out.append(cur)
                cur = word
        out.append(cur)
    return out


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


def ring(cx, cy, r, c, width=2):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=width)


def pill(x, y, label, color, glyph_name=None):
    """UiKit.Pill: a small frame, its glyph in its colour, its words in ink."""
    w = tw(label, TINY) + (26 if glyph_name else 22)
    rbox(x, y, w, 18, RAISED, EDGE, 6)
    if glyph_name:
        glyph(glyph_name, x + 5, y + 3, 12, color)
        text(x + 20, y + 3, label, TINY, INK)
    else:
        disc(x + 9, y + 9, 3, color)
        text(x + 16, y + 3, label, TINY, INK)
    return w


def state_chip(x, y, label, color):
    """UiKit.StateChip: a frame, the dot of its colour, its word in ink."""
    w = tw(label, TINY) + 22
    rbox(x, y, w, 20, RAISED, EDGE, 6)
    disc(x + 9.5, y + 10, 3.5, color)
    text(x + 17, y + 3, label, TINY, INK)
    return w


def faction_chip(x, y, name):
    """UiKit.FactionChip: the people's icon in its colour, its name."""
    tex, color = HERDERS
    w = 22 + 10 + tw(name, TINY)
    rbox(x, y, w, 22, RAISED, EDGE, 6)
    paste(tinted(os.path.join(PEOPLES, tex + ".png"), 18, color), x + 3, y + 2)
    text(x + 26, y + 4, name, TINY, INK)
    return w


def face(x, y, s, ring_c, skin_c, hair_c, shirt=(90, 110, 140, 255)):
    """A stand-in for a portrait: a disc of the ground, a head and shoulders, ringed in its colour."""
    cx, cy = x + s / 2, y + s / 2
    disc(cx, cy, s / 2, alpha(ring_c, 0.9))
    disc(cx, cy, s / 2 - 1.5, (52, 58, 64, 255))
    hr = s * 0.2
    d.pieslice([cx - s * 0.34, cy + s * 0.12, cx + s * 0.34, cy + s * 0.75], 180, 360, fill=shirt)
    disc(cx, cy - s * 0.06, hr, skin_c)
    d.pieslice([cx - hr - 1, cy - s * 0.06 - hr - 1, cx + hr + 1, cy - s * 0.06 + hr * 0.6], 180, 360, fill=hair_c)


ILSE = dict(skin_c=(204, 170, 138, 255), hair_c=(196, 160, 90, 255), shirt=(120, 100, 80, 255))
MARA = dict(skin_c=(214, 178, 146, 255), hair_c=(120, 62, 36, 255))


def section(x, y, title, note=None):
    text(x, y, title, MEDIUM, HEAD)
    if note:
        text(x + tw(title, MEDIUM) + 10, y + 4, note, SMALL, DIM)
    return y + 30


def tooltip(x, y, w, lines_):
    lines_ = [l for s in lines_ for l in wrap(s, TINY, w - 16)]
    h = 10 + 15 * len(lines_)
    d.rectangle([x, y, x + w, y + h], fill=(38, 42, 46, 245), outline=(90, 94, 100, 255))
    for i, l in enumerate(lines_):
        text(x + 8, y + 5 + 15 * i, l, TINY, G_INK)
    return y + h


SLAVE, WARDEN, PEOPLE = "Ilse", "Mara", "Redgrass Herders"
STATE_COLOUR = {"ComingRound": GOOD, "AsksToStay": GOOD, "AsksToGoHome": BAD, "Listening": COOL, "GoingBadly": BAD}

# ================================================================ the left column: the game's own slave tab

x0, y = GAP, 18
text(x0, y, "Talks that win a slave over", BIG, INK)
text(x0 + tw("Talks that win a slave over", BIG) + 14, y + 6, "(Ideology; Rimfolk's option in the game's slave tab)", SMALL, DIM)
y += 44
y = section(x0, y, "The slave tab", "the game's own look")
tab_y = y
TAB_H = 318
d.rectangle([x0, y, x0 + LEFT, y + TAB_H], fill=G_BACK, outline=G_EDGE)
ty = y + 12
text(x0 + 12, ty, "Suppression", SMALL, G_INK)
d.rectangle([x0 + 12, ty + 22, x0 + LEFT - 12, ty + 44], fill=(40, 40, 40, 255), outline=G_EDGE)
d.rectangle([x0 + 13, ty + 23, x0 + 13 + (LEFT - 26) * 0.62, ty + 43], fill=G_BAR)
text(x0 + LEFT / 2 - 14, ty + 25, "62%", SMALL, G_INK)
ty += 58
text(x0 + 12, ty, "Interaction mode", SMALL, G_INK)
ty += 22
# The game's options by their listOrder (Data/Ideology/Defs/SlaveInteractionModeDefs), Rimfolk's at 15.
modes = [("no interaction", False), ("suppress", False), ("win over", True), ("imprison", False), ("emancipate", False), ("execute", False)]
for label, on in modes:
    ring(x0 + 22, ty + 10, 7, G_INK if on else G_GREY, 2)
    if on:
        disc(x0 + 22, ty + 10, 3.5, G_INK)
    text(x0 + 36, ty + 2, cap(label), SMALL, G_INK)
    if label == "win over":
        text(x0 + 36 + tw("Win over", SMALL) + 10, ty + 3, "Rimfolk", TINY, alpha(GOLD, 0.9))
    ty += 26
# Rimfolk's line under the options: "Talks" and the pill.
ty += 4
label = K("CC_SlvT_Tab_Label")
text(x0 + 12, ty + 1, label, SMALL, G_GREY)
pw = pill(x0 + 18 + tw(label, SMALL), ty, K("CC_SlvT_State_ComingRound"), GOOD, "Trust")
tab_line_y = ty
ty += 30
text(x0 + 12, ty, "Slave price: 1,280", SMALL, G_GREY)
y = tab_y + TAB_H + 10
# Its tooltip, as the slave tab line shows it.
tip = [K("CC_SlvT_Tip_State", SLAVE=SLAVE, STATE=K("CC_SlvT_State_ComingRound")),
       K("CC_SlvT_Tip_Warden", WARDEN=WARDEN),
       K("CC_SlvT_Tip_Help", WHAT=K("CC_SlvT_Help_Warden")),
       K("CC_SlvT_Tip_Hold", WHAT=K("CC_SlvT_Hold_Kin")),
       K("CC_SlvT_Tip_Eased"),
       K("CC_SlvT_Tip_How")]
text(x0, y + 2, "The line's tooltip:", TINY, DIM)
y = tooltip(x0 + 110, y, LEFT - 110, tip) + 22

# The inspect pane.
y = section(x0, y, "The inspect pane", "one line added")
d.rectangle([x0, y, x0 + LEFT, y + 104], fill=G_BACK, outline=G_EDGE)
text(x0 + 12, y + 8, SLAVE + ", slave of the colony", SMALL_B, G_INK)
for i, line in enumerate(["Hauling", "Suppression: 62%", K("CC_SlvT_Inspect", STATE=K("CC_SlvT_State_ComingRound"))]):
    text(x0 + 12, y + 32 + 20 * i, line, SMALL, G_INK)
y += 104 + 24

# A talk over their heads, said in turn.
y = section(x0, y, "A talk, said in turn", "one sentence a bubble")
d.rectangle([x0, y, x0 + LEFT, y + 230], fill=(46, 58, 42, 255), outline=G_EDGE)
lines = [(True, K("CC_SlvT_Say_Open_2")), (False, K("CC_SlvT_Say_Answer_Good_3")), (True, K("CC_SlvT_Say_Reply_Good_2")), (False, K("CC_SlvT_Say_Help_Warden_1"))]
mx, ix = x0 + 60, x0 + LEFT - 60
face(mx - 22, y + 170, 44, GOLD, **MARA)
face(ix - 22, y + 170, 44, GOLD, **ILSE)
by = y + 10
for us, s in lines:
    bw = min(LEFT - 140, tw(s, TINY) + 16)
    bx = mx - 20 if us else ix + 20 - bw
    rbox(bx, by, bw, 34, (245, 245, 240, 235), (120, 120, 120, 255), 8)
    for j, l in enumerate(wrap(s, TINY, bw - 14)[:2]):
        text(bx + 8, by + 3 + 14 * j, l, TINY, (30, 30, 30, 255))
    by += 41
text(mx - tw(WARDEN, TINY) / 2, y + 214, WARDEN, TINY, G_INK)
text(ix - tw(SLAVE, TINY) / 2, y + 214, SLAVE, TINY, G_INK)
left_end = y + 230

# ================================================================ the right column: the cards


def card(x, y, won, hostile=False):
    """The event card (UI/EventCards/EventCardWindow.cs) in Rimfolk's own look: the head, the letter's words, its answers."""
    w = RIGHT
    title = K("CC_SlvT_Letter_WonLabel" if won else "CC_SlvT_Letter_FailLabel", SLAVE=SLAVE)
    if won:
        body = K("CC_SlvT_Letter_Won", SLAVE=SLAVE, WARDEN=WARDEN) + "\n\n" + K("CC_SlvT_Letter_WonChoice", SLAVE=SLAVE)
    elif hostile:
        body = K("CC_SlvT_Letter_FailHostile", SLAVE=SLAVE, WARDEN=WARDEN, PEOPLE=PEOPLE) + "\n\n" + K("CC_SlvT_Letter_FailStuck", SLAVE=SLAVE)
    else:
        body = K("CC_SlvT_Letter_Fail", SLAVE=SLAVE, WARDEN=WARDEN, PEOPLE=PEOPLE) + "\n\n" + K("CC_SlvT_Letter_FailChoice", SLAVE=SLAVE)
    body_lines = wrap(body, SMALL, w - 32)
    if won:
        answers = [(K("CC_SlvT_Option_Stay", SLAVE=SLAVE), None), (K("CC_SlvT_Option_Keep", SLAVE=SLAVE), None)]
    elif hostile:
        answers = [(K("CC_SlvT_Option_GoHome", SLAVE=SLAVE), K("CC_DlmV_HomeHostile").replace("{0}", SLAVE).replace("{1}", PEOPLE)),
                   (K("CC_SlvT_Option_Stays", SLAVE=SLAVE), None)]
    else:
        answers = [(K("CC_SlvT_Option_GoHome", SLAVE=SLAVE), None), (K("CC_SlvT_Option_Refuse", SLAVE=SLAVE), None)]
    head_h = 112
    h = head_h + 16 + 18 * len(body_lines) + 14 + 46 * len(answers) + 52
    rbox(x, y, w, h, PANEL, EDGE, 8)
    # The head: the faces (the slave first, on top; the warden behind), the title, the kind and the pill, the people.
    rbox(x + 8, y + 8, w - 16, head_h - 8, RAISED, EDGE, 8)
    face(x + 70, y + 20, 80, LETTER, **MARA)
    face(x + 18, y + 20, 80, LETTER, **ILSE)
    tx = x + 170
    text(tx, y + 18, title, MEDIUM, INK, w - tx + x - 160)
    lw_ = tw(K("CC_EventCard_Look"), SMALL) + 28
    rbox(x + w - 20 - lw_, y + 16, lw_, 28, RAISED, EDGE, 6)
    text(x + w - 20 - lw_ + 14, y + 21, K("CC_EventCard_Look"), SMALL, INK)
    ky = y + 50
    kw = state_chip(tx, ky, K("CC_EventCard_Kind_Answer"), LETTER)
    state = "AsksToStay" if won else "AsksToGoHome"
    pill(tx + kw + 6, ky + 1, K("CC_SlvT_State_" + state), STATE_COLOUR[state], "Trust")
    fy = ky + 28
    fw = faction_chip(tx, fy, PEOPLE)
    stance = K("CC_Dip_Stance_Hostile") if hostile else K("CC_Dip_Stance_Peace")
    state_chip(tx + fw + 6, fy + 1, stance, BAD if hostile else COOL)
    # The letter's words.
    by = y + head_h + 14
    for l in body_lines:
        text(x + 16, by, l, SMALL, INK)
        by += 18
    by += 12
    # The answers, each a card of its own; one greyed with why.
    for label, why in answers:
        rbox(x + 16, by, w - 32, 38, RAISED if not why else alpha(RAISED, 0.5), EDGE, 6)
        d.rectangle([x + 16, by + 4, x + 18, by + 34], fill=alpha(GOLD, 0.25 if why else 0.9))
        text(x + 28, by + 4, label, SMALL_B, DIM if why else INK)
        if why:
            text(x + 28, by + 21, why, TINY, DIM, w - 60)
        by += 46
    # The leave buttons at the foot.
    rbox(x + w - 16 - 110, by + 6, 110, 30, RAISED, EDGE, 6)
    text(x + w - 16 - 110 + (110 - tw("Postpone", SMALL)) / 2, by + 12, "Postpone", SMALL, INK)
    return y + h


x1, y = GAP * 2 + LEFT, 62
y = section(x1, y, "Won over", "the slave asks to stay free")
y = card(x1, y, True) + 22
y = section(x1, y, "The talks failed", "the slave asks to go home")
y = card(x1, y, False) + 22
y = section(x1, y, "Their people at war with the colony", "going home greyed out, with why")
y = card(x1, y, False, hostile=True) + 18

H = int(max(left_end, y) + 16)
img = img.crop((0, 0, W, H))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT)
print("wrote " + os.path.relpath(OUT, ROOT))
