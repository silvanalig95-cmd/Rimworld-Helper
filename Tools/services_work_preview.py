#!/usr/bin/env python3
"""
A design preview of hired work and skills (Source/ColonyCouncil/Services/HiredBoard.cs, HandsBoard.cs, HandsUi.cs,
HandsWindow.cs), drawn with Pillow in Rimfolk's own look: on the left the Defense window's Hired help view with the six
tiles of work and skills and three contracts under way (a building crew with the work built as a bar and the materials
short as chips, a master teaching with each student's bar, carriers on the road with their trip as steps), on the right the
request window for a building crew. The palette is read from UI/SkinMath.cs, the words from the English language files and
Rimfolk's glyphs from Textures/ColonyCouncil/Icons, so the preview follows them. It is not the game's own rendering: the
game's icons (a wall, the harvest and tame designators, medicine, a textbook, a short bow, silver, wood, stone blocks,
steel, corn, a campfire, a bed) come from the RimWorld wiki where it has them (Tools/preview_icons.py) and are drawn as
simple stand-ins without it; the form-caravan command (the wiki has no plain copy), the peoples' icons and the portraits
are stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): three masons of the Kiln Guild building 14 blueprints, short of stone blocks; a
master of shooting of the Ashen Banner with two students; carriers of the road league selling 200 corn in Ashford; a
request for a crew for the marked blueprints, posted to anyone.

    python3 Tools/services_work_preview.py       # writes docs/services-work-preview.png

Needs Pillow.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from preview_icons import paste as game_paste  # the game's own icons from the RimWorld wiki, or None offline

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "services-work-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
knobs = read("Services/ServiceMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def array(name):
    m = re.search(name + r"\s*=\s*\{([^}]*)\}", knobs)
    return [float(v.strip().rstrip("f")) for v in m.group(1).split(",")]


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe", "Soon", "Danger", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, WARM = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"])
KILN = rgb("#b07a4a")    # sample: the Kiln Guild's colour
BANNER = rgb("#9a8f86")  # sample: the Ashen Banner's colour
LEAGUE = rgb("#5a86b0")  # sample: the road league's colour
SILVER = rgb("#c9ccd1")

WORDS = {}
for f in ("Rimfolk_Hired.xml", "Rimfolk_Services.xml", "Rimfolk_HiredWork.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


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


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

W_BOARD, W_WIN, GAP, H = 900, 600, 24, 1270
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


def wall(x, y, s=16):
    for row in range(3):
        for col in range(2):
            off = 3 if row % 2 else 0
            d.rectangle([x + col * 7 + off - 1, y + 2 + row * 5, x + col * 7 + off + 5, y + 6 + row * 5], fill=rgb("#a08a74"), outline=rgb("#6b5a4a"))


def grain(x, y, s=16):
    d.line([x + s / 2, y + s - 1, x + s / 2, y + 4], fill=rgb("#c9a94a"), width=2)
    for k in range(3):
        d.ellipse([x + s / 2 - 5, y + 2 + k * 4, x + s / 2 - 1, y + 6 + k * 4], fill=rgb("#e0c060"))
        d.ellipse([x + s / 2 + 1, y + 2 + k * 4, x + s / 2 + 5, y + 6 + k * 4], fill=rgb("#e0c060"))


def cart(x, y, s=16):
    rbox(x + 1, y + 4, s - 4, s - 9, rgb("#8a6a4a"), None, 2)
    disc(x + 5, y + s - 3, 2.5, rgb("#3a3a3a"))
    disc(x + s - 6, y + s - 3, 2.5, rgb("#3a3a3a"))


def medkit(x, y, s=16):
    rbox(x + 1, y + 3, s - 2, s - 5, rgb("#e8e4dc"), rgb("#9a9a9a"), 2)
    d.rectangle([x + s / 2 - 1.5, y + 5, x + s / 2 + 1.5, y + s - 4], fill=rgb("#c03a3a"))
    d.rectangle([x + 4, y + s / 2 - 1, x + s - 5, y + s / 2 + 2], fill=rgb("#c03a3a"))


def book(x, y, s=16):
    rbox(x + 2, y + 2, s - 4, s - 4, rgb("#5a3d7a"), rgb("#2d1f3d"), 2)
    d.line([x + 5, y + 3, x + 5, y + s - 3], fill=rgb("#d8c8a8"), width=2)


def paw(x, y, s=16):
    disc(x + s / 2, y + s / 2 + 3, 4, rgb("#b08a5a"))
    for dx, dy in ((-5, -2), (-2, -5), (2, -5), (5, -2)):
        disc(x + s / 2 + dx, y + s / 2 + dy, 2, rgb("#b08a5a"))


def gun(x, y, s=16):
    d.polygon([(x + 1, y + s / 2 - 2), (x + s - 1, y + s / 2 - 2), (x + s - 1, y + s / 2 + 1), (x + 7, y + s / 2 + 1), (x + 5, y + s - 3), (x + 2, y + s - 3)],
              fill=rgb("#6a6a70"))


def wood(x, y, s=16):
    for k in range(3):
        rbox(x + 1, y + 3 + k * 4, s - 2, 4, rgb("#8b5a2b"), rgb("#5a3a1b"), 2)


def blocks(x, y, s=16):
    rbox(x + 1, y + 5, 6, 5, rgb("#9a9a9a"), rgb("#5a5a5a"), 1)
    rbox(x + 8, y + 5, 6, 5, rgb("#9a9a9a"), rgb("#5a5a5a"), 1)
    rbox(x + 4, y + 10, 6, 5, rgb("#9a9a9a"), rgb("#5a5a5a"), 1)


def steel(x, y, s=16):
    d.polygon([(x + 2, y + 6), (x + s - 2, y + 6), (x + s - 5, y + 12), (x + 5, y + 12)], fill=rgb("#7a8ea0"), outline=rgb("#4a5a6a"))


def corn(x, y, s=16):
    d.ellipse([x + 5, y + 2, x + 11, y + s - 2], fill=rgb("#e8c84a"), outline=rgb("#a88a2a"))


def flame(x, y, s=16):
    d.polygon([(x + s / 2, y + 1), (x + s - 2, y + s - 4), (x + 2, y + s - 4)], fill=rgb("#e08a3a"))
    d.polygon([(x + s / 2, y + 6), (x + s - 5, y + s - 4), (x + 5, y + s - 4)], fill=rgb("#f2c15a"))


def bed(x, y, s=16):
    rbox(x + 1, y + 4, s - 2, s - 6, rgb("#8a6a4a"), None, 2)
    rbox(x + 2, y + 5, 5, 5, rgb("#e0ddd5"), None, 2)


def game_first(key, stand_in):
    """The game's own icon for a thing where the wiki has it (Tools/preview_icons.py), else the drawn stand-in."""
    def draw(x, y, s=16):
        if not game_paste(img, key, x, y, int(s)):
            stand_in(x, y, s)
    return draw


coin = game_first("silver", coin)
wall = game_first("wall", wall)
grain = game_first("harvest", grain)
medkit = game_first("medicine", medkit)
book = game_first("textbook", book)
paw = game_first("tame", paw)
gun = game_first("short bow", gun)
wood = game_first("wood", wood)
blocks = game_first("blocks", blocks)
steel = game_first("steel", steel)
corn = game_first("corn", corn)
flame = game_first("campfire", flame)
bed = game_first("bed", bed)


def chip(x, y, draw_icon, main, per=None, short=False):
    """An icon chip (HiredUi.Chip): the thing's own icon, the amount in ink, what it is for in faint ink; a red foot when short."""
    w = 22 + 6 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 8
    rbox(x, y, w, 22, PANEL, EDGE, 4)
    draw_icon(x + 4, y + 3, 16)
    text(x + 25, y + 2, main, SMALL, INK)
    if per:
        text(x + 25 + tw(main, SMALL) + 4, y + 6, per, TINY, FAINT)
    if short:
        d.rectangle([x, y + 20, x + w, y + 21], fill=DANGER)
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


# ---------------------------------------------------------------- the board (left)

med = 1  # the cheapest people at peace: medieval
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
# The defence tiles, folded small here: the preview is about the work.
y += heading(x0, y, inner, K("CC_Hire_Board_Defence"), None, lambda a, b, c: icon("Defenses", a, b, c, HEAD))
for i, (ic, title) in enumerate((("Defenses", K("CC_Hire_Ask_Guards")), ("Away", K("CC_Hire_Ask_Escort")), ("Raid", K("CC_Hire_Ask_Bounty")))):
    tile_w = (inner - 20) / 3
    card(x0 + i * (tile_w + 10), y, tile_w, 40)
    icon(ic, x0 + i * (tile_w + 10) + 10, y + 8, 22, HEAD)
    text(x0 + i * (tile_w + 10) + 40, y + 11, title, SMALL, FAINT)
y += 52
# Work and skills: six tiles, each by the game's own icon.
y += heading(x0, y, inner, K("CC_Work_Board_Title"), None, wall)
tile_w, th = (inner - 20) / 3, 138
rate = array("BuildRateByAge")[med]
hand = array("HandDayWageByAge")[med]
doc = array("DoctorDayWageByAge")[med]
master = array("MasterDayWageByAge")[med]
train = array("TrainFeeByAge")[med]
tiles = ((wall, "Builders", "%.1f" % rate, K("CC_Work_Per_ThousandWork")),
         (grain, "Harvest", "%d" % hand, K("CC_Work_Per_DayEach")),
         (cart, "Haulers", K("CC_Work_InHundred", COUNT=15), K("CC_Work_Per_Sale")),
         (medkit, "Doctor", "%d" % round(doc * 0.9), K("CC_Hire_Per_Day")),
         (book, "Teacher", "%d" % master, K("CC_Hire_Per_Day")),
         (paw, "Tamer", "%d" % train, K("CC_Work_Per_Trained")))
for i, (draw, kind, amount, per) in enumerate(tiles):
    tx, ty = x0 + i % 3 * (tile_w + 10), y + i // 3 * (th + 10)
    card(tx, ty, tile_w, th)
    rbox(tx + 10, ty + 10, 28, 28, PANEL, None, 4)
    draw(tx + 12, ty + 12, 24)
    text(tx + 46, ty + 8, K("CC_Work_Ask_" + kind), SMALL, INK, tile_w - 54)
    para(tx + 46, ty + 28, K("CC_Work_Ask_" + kind + "_Line"), TINY, FAINT, tile_w - 56)
    text(tx + 10, ty + th - 58, K("CC_Hire_Ask_From"), TINY, FAINT)
    chip(tx + 46, ty + th - 62, coin, amount, per)
    button(tx + 10, ty + th - 34, tile_w - 20, K("CC_Work_Ask_" + kind + "_Act"))
y += 2 * (th + 10) + 8

# Under way.
y += heading(x0, y, inner, K("CC_Hire_Board_UnderWay"), 3)
mx, mw = x0 + inner * 0.58, inner * 0.42 - 24
# A building crew: the work built as a bar, the materials short as chips.
h = 150
card(x0, y, inner, h, KILN)
wall(x0 + 12, y + 12, 20)
cx = x0 + 38 + people(x0 + 38, y + 10, "the Kiln Guild", KILN, "KG") + 8
pill(cx, y + 12, K("CC_Work_Status_WaitMaterials"), SOON)
text(x0 + 12, y + 38, cap(K("CC_Work_About_Builders", COUNT=3, PIECES=14)), SMALL, INK)
for i, (ini, ring) in enumerate((("HO", GOOD), ("BE", GOOD), ("MA", SOON))):
    face(x0 + 12 + i * 29, y + 62, 26, ini, ring, rgb("#8a6a58"))
chip(x0 + 12 + 3 * 29 + 10, y + 64, bed, K("CC_Hire_Living_Beds"), "construction 12")
px, py = x0 + 12, y + 96
px += chip(px, py, coin, "%.1f" % (rate * 1.1), K("CC_Work_Per_ThousandWork")) + 8
px += chip(px, py, coin, "18", K("CC_Hire_PaidSoFar")) + 8
chip(px, py, coin, "9", K("CC_Hire_Owing"))
meter(mx, y + 10, mw, 6 / 14, GOOD, K("CC_Work_Card_Built"), K("CC_Work_Card_BuiltWords", COUNT=6, LEFT=8), wall)
cx = mx
cx += chip(cx, y + 42, blocks, "40 / 160", "granite blocks", True) + 6
chip(cx, y + 42, wood, "210 / 120", "wood")
meter(mx, y + 72, mw, 0.66, COOL, K("CC_Hire_Morale_Label"), K("CC_Hire_Morale_content"))
acts(x0 + inner - 12, y + h - 34, (K("CC_Hire_Act_End"), K("CC_Hire_Act_Doctor")), (K("CC_Hire_Act_Doctor"),))
y += h + 10
# A master teaching: the students' bars.
h = 150 + 2 * 28 + 8
card(x0, y, inner, h, BANNER)
book(x0 + 12, y + 12, 20)
cx = x0 + 38 + people(x0 + 38, y + 10, "the Ashen Banner", BANNER, "AB") + 8
pill(cx, y + 12, K("CC_Work_Status_Teaching"), GOOD)
text(x0 + 12, y + 38, cap(K("CC_Work_About_Teacher", SKILL="shooting", DAYS=5)), SMALL, INK)
face(x0 + 12, y + 62, 26, "OS", GOOD, rgb("#7d6656"))
chip(x0 + 12 + 29 + 10, y + 64, flame, K("CC_Hire_Living_Camp"), "shooting 16")
chip(x0 + 12, y + 96, coin, "18", K("CC_Hire_Per_Day"))
meter(mx, y + 10, mw, 0.4, COOL, K("CC_Hire_Term_Label"), K("CC_Hire_Term_half"))
chip(mx, y + 42, gun, "Shooting", "16")
meter(mx, y + 72, mw, 0.75, GOOD, K("CC_Hire_Morale_Label"), K("CC_Hire_Morale_good"))
ry = y + 124
for ini, name, level, learnt, prog in (("LI", "Lina", 4, 690, 0.35), ("TO", "Tomas", 9, 410, 0.62)):
    face(x0 + 12, ry, 24, ini, COOL, rgb("#8a7060"))
    meter(x0 + 42, ry + 1, inner - 54, prog, GOOD, K("CC_Work_Student_Line", PAWN=name, LEVEL=level, XP=learnt), "")
    ry += 28
acts(x0 + inner - 12, y + h - 34, (K("CC_Hire_Act_End"), K("CC_Hire_Act_Doctor")), (K("CC_Hire_Act_Doctor"),))
y += h + 10
# Carriers on the road: the trip as steps, the load and the sale as chips.
h = 150
card(x0, y, inner, h, LEAGUE)
cart(x0 + 12, y + 12, 20)
cx = x0 + 38 + people(x0 + 38, y + 10, "the road league", LEAGUE, "RL") + 8
pill(cx, y + 12, K("CC_Work_Status_Haul_There"), WARM)
text(x0 + 12, y + 38, cap(K("CC_Work_About_Haul_Sell", LOAD="200 corn", TOWN="Ashford")), SMALL, INK)
cx = x0 + 12
cx += chip(cx, y + 64, corn, "200", "corn") + 8
chip(cx, y + 64, cart, "Ashford", K("CC_Work_Card_Town", DAYS="4.3"))
chip(x0 + 12, y + 96, coin, K("CC_Work_InHundred", COUNT=15), K("CC_Work_Per_Sale"))
steps(mx, y + 12, (WORDS["CC_Svc_Step_Taken"], K("CC_Work_Step_Gate"), K("CC_Work_Step_There"), K("CC_Work_Step_Town"), K("CC_Work_Step_Back")), 2)
meter(mx, y + 42, mw, 0.3, WARM, K("CC_Work_Card_Away"), K("CC_Work_Card_AwayDays", DAYS=1), cart)
acts(x0 + inner - 12, y + h - 34, (K("CC_Work_Act_CallOff"),), (K("CC_Work_Act_CallOff"),))
y += h + 10
text(bx + 18, by + H - 2 * GAP - 22, "Sample data, drawn from the code's layout and words; the game's icons from the RimWorld wiki, the portraits stand-ins.", TINY, DIM)

# ---------------------------------------------------------------- the request window for a building crew (right)

wx, wy = GAP * 2 + W_BOARD, GAP
rbox(wx, wy, W_WIN, H - 2 * GAP, PANEL, EDGE, 10)
wall(wx + 16, wy + 16, 22)
text(wx + 46, wy + 14, K("CC_Work_Win_Title_Builders"), MEDIUM, INK)
x1, y = wx + 18, wy + 56
iw = W_WIN - 36
y += para(x1, y, K("CC_Work_Win_Intro_Builders"), TINY, FAINT, iw) + 10


def wheading(y_, label):
    text(x1, y_, label, SMALL, HEAD)
    d.line([x1, y_ + 23, x1 + iw, y_ + 23], fill=EDGE)
    return y_ + 28


def choice(y_, draw_icon, title, line, on, act=None):
    lines = wrap(line, TINY, iw - 230)
    h_ = max(48, 28 + len(lines) * 14 + 6)
    card(x1, y_, iw, h_, None, on)
    if on:
        rbox(x1 + 1, y_ + 1, iw - 2, h_ - 2, alpha(GOLD, 0.06), None, 8)
    draw_icon(x1 + 10, y_ + 10, 26)
    text(x1 + 46, y_ + 6, title, SMALL, GOLD if on else INK)
    para(x1 + 46, y_ + 26, line, TINY, FAINT, iw - 230)
    if act:
        button(x1 + iw - 170, y_ + 10, 160, act)
    return y_ + h_ + 6


y = wheading(y, K("CC_Work_Win_Which"))
y = choice(y, wall, K("CC_Work_Win_All"), K("CC_Work_Win_All_Line", COUNT=31), False)
y = choice(y, lambda a, b, c: icon("LensLand", a, b, c, HEAD), K("CC_Work_Win_Area"), K("CC_Work_Win_Area_Line", AREA=K("CC_Work_Win_NoAreaChosen")), False,
           K("CC_Work_Win_ChooseArea"))
y = choice(y, lambda a, b, c: icon("Pin", a, b, c, HEAD), K("CC_Work_Win_Marked"), K("CC_Work_Win_Marked_Line", COUNT=14), True) + 6
y = wheading(y, K("CC_Work_Win_HowManyBuilders"))
for n in range(1, 5):
    on = n == 3
    card(x1 + (n - 1) * 46, y, 40, 32, None, on)
    text(x1 + (n - 1) * 46 + 15, y + 5, str(n), MEDIUM, GOLD if on else INK)
y += 40
y = wheading(y, K("CC_Work_Win_TheWork"))
meter(x1, y, iw, 1.0, COOL, K("CC_Work_Win_Pieces", COUNT=14), K("CC_Work_Win_WorkTotal", WORK="18,400"), wall)
y += 34
cx = x1
cx += chip(cx, y, blocks, "40 / 160", "granite blocks", True) + 6
cx += chip(cx, y, wood, "210 / 120", "wood") + 6
chip(cx, y, steel, "75 / 30", "steel")
y += 28
y += para(x1, y, K("CC_Work_Win_Materials"), TINY, FAINT, iw) + 8
y = wheading(y, K("CC_Hire_Win_Living"))
y = choice(y, flame, K("CC_Hire_Win_Camp"), K("CC_Work_Win_Camp_Line") + " " + K("CC_Hire_Win_SpotTheirs"), False)
y = choice(y, bed, K("CC_Hire_Win_Beds"), K("CC_Hire_Win_Beds_Line") + " " + K("CC_Hire_Win_BedsEnough", COUNT=4, NEED=3), True) + 4
y = wheading(y, WORDS["CC_Svc_Window_Offer"])
total = round(18400 * rate / 1000) + 25
cx = x1 + chip(x1, y, coin, str(total), K("CC_Work_Per_Whole")) + 8
text(cx, y + 5, K("CC_Work_Win_Rate", RATE="%.1f" % rate), TINY, FAINT)
text(x1, y + 26, K("CC_Work_Win_PriceBasis", PEOPLE="the Kiln Guild"), TINY, FAINT)
y += 46
parts = ((WORDS["CC_Work_Part_Work"], total - 25, COOL), (WORDS["CC_Work_Part_Road"], 25, FAINT))
rbox(x1, y, iw, 10, alpha(INK, 0.08), EDGE, 3)
bxp = x1 + 1
for _, amount, color in parts:
    pw = (iw - 2) * amount / total
    d.rectangle([bxp, y + 1, bxp + pw, y + 8], fill=alpha(color, 0.9))
    bxp += pw
lx = x1
for label, amount, color in parts:
    d.rectangle([lx, y + 18, lx + 8, y + 26], fill=color)
    s = "%s %d" % (label, amount)
    text(lx + 11, y + 15, s, TINY, FAINT)
    lx += tw(s, TINY) + 26
y += 38
for label, on in ((WORDS["CC_Svc_Offer_Generous"], False), (WORDS["CC_Hire_Win_Goods"], True)):
    rbox(x1, y + 3, 18, 18, RAISED, EDGE, 4)
    if on:
        d.line([x1 + 4, y + 12, x1 + 8, y + 17, x1 + 15, y + 6], fill=GOLD, width=2)
    text(x1 + 26, y + 3, label, SMALL, INK)
    y += 28
chip(x1, y, coin, "1240", K("CC_Hire_Win_Free"))
y += 34
y = wheading(y, WORDS["CC_Svc_Window_Who"])
d.ellipse([x1 + 4, y + 5, x1 + 20, y + 21], outline=GOLD, width=2)
disc(x1 + 12, y + 13, 4, GOLD)
text(x1 + 28, y + 4, WORDS["CC_Svc_To_Anyone"], SMALL, INK)
y += 30
for name, color, glyph, why, lit, lc, who in (("the Kiln Guild", KILN, "KG", K("CC_Work_Reason_Fits"), 3, GOOD, K("CC_Work_Who_Builders_medieval", COUNT=3)),
                                              ("the Deepwell Union", rgb("#6a7a5a"), "DU", K("CC_Work_Reason_Fits"), 2, SOON, K("CC_Work_Who_Builders_industrial", COUNT=3)),
                                              ("the Ironwood Tribe", rgb("#6fa35a"), "IT", WORDS["CC_Svc_Reason_Peace"], 1, FAINT, K("CC_Work_Who_Builders_tribal", COUNT=3))):
    d.ellipse([x1 + 4, y + 7, x1 + 20, y + 23], outline=DIM, width=2)
    cx = x1 + 28 + people(x1 + 28, y + 4, name, color, glyph) + 8
    text(cx, y + 8, why, TINY, GOOD if why == K("CC_Work_Reason_Fits") else FAINT)
    dots(cx + 150, y + 6, lit, lc)
    text(cx + 194, y + 8, who, TINY, FAINT)
    y += 32
y += 6
y = wheading(y, WORDS["CC_Svc_Window_Word"])
face(x1, y, 24, "MI", GOOD, rgb("#7d6656"))
y += para(x1 + 32, y + 3, K("CC_Svc_Word_Comms", PAWN="Mira", MEANS="a call by comms"), SMALL, INK, iw - 32) + 6
para(x1, y, K("CC_Work_Win_After"), TINY, FAINT, iw)
fy = wy + H - 2 * GAP - 48
button(x1, fy, 140, "Cancel")
button(x1 + iw - 200, fy, 200, K("CC_Work_Win_Post"))

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
