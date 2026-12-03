#!/usr/bin/env python3
"""
A design preview of the colony's hired work (Source/ColonyCouncil/Services/HiredBoard.cs, HiredUi.cs, BountyWindow.cs),
drawn with Pillow in Rimfolk's own look: on the left the Defense window's Hired help view (the request board: what can be
asked for, a band of guards under way, an escort waiting at the gate, a request out), on the right the bounty's post window
as redone for looks. The palette is read from UI/SkinMath.cs, the words from the English language files and Rimfolk's
glyphs from Textures/ColonyCouncil/Icons, so the preview follows them. It is not the game's own rendering: the game's
silver, campfire and bed icons come from the RimWorld wiki where it has them (Tools/preview_icons.py) and are drawn as
simple stand-ins without it (a coin, a flame, a bed); the peoples' icons and the portraits are stand-ins (a coloured badge,
a face disc with initials), and the fonts and wrapping are close, not exact. The escort at the gate shows its steps
(docs/ui-review/defense.md).

The sample (invented, to show the parts): three men-at-arms of the Ashen Banner on watch for a season, in the colony's beds;
three escorts of the Ironwood Tribe waiting at the gate; guards asked of anyone; a bounty on three wasp drones (the player's
own case, 3 December 2026) offered to anyone at the fair price.

    python3 Tools/services_preview.py            # writes docs/services-preview.png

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
OUT = os.path.join(ROOT, "docs", "services-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "EdgeStrong", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool",
                                    "Foe", "Soon", "Danger", "Done", "World", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, BAD, COOL, SOON, DANGER, DONE = rgb(P["Ally"]), rgb(P["Foe"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Done"])
BANNER = rgb("#9a8f86")  # sample: the Ashen Banner's colour
TRIBE = rgb("#6fa35a")   # sample: the Ironwood Tribe's colour
PIRATE = rgb("#b5523e")  # sample: a mercenary people's colour
SILVER = rgb("#c9ccd1")

WORDS = {}
for f in ("Rimfolk_Hired.xml", "Rimfolk_Services.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

W_BOARD, W_WIN, GAP = 900, 560, 24
img = Image.new("RGB", (W_BOARD + W_WIN + GAP * 3, 1060), GROUND[:3])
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


def card(x, y, w, h, accent=None):
    rbox(x, y, w, h, RAISED, EDGE, 8)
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
flame = game_first("campfire", flame)
bed = game_first("bed", bed)


def chip(x, y, draw_icon, main, per=None):
    """An icon chip (HiredUi.Chip): the thing's own icon, the amount in ink, what it is for in faint ink."""
    w = 22 + 6 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 8
    rbox(x, y, w, 22, PANEL, EDGE, 4)
    draw_icon(x + 4, y + 3, 16)
    text(x + 25, y + 2, main, SMALL, INK)
    if per:
        text(x + 25 + tw(main, SMALL) + 4, y + 6, per, TINY, FAINT)
    return w


def people(x, y, name, color, glyph):
    """A people by its icon in its colour, and its name (UiKit.FactionChip)."""
    w = 22 + 10 + tw(name, SMALL)
    rbox(x, y, w, 22, alpha(color, 0.12), alpha(color, 0.45), 6)
    disc(x + 11, y + 11, 8, color)
    text(x + 7 if len(glyph) == 1 else x + 4, y + 4, glyph, TINY, (255, 255, 255, 255))
    text(x + 26, y + 2, name, SMALL, LINK)
    return w


def face(x, y, s, initials, ring, skin_=None, dead=False):
    """A portrait in a ring (UiKit.Portrait), here a face disc with initials."""
    disc(x + s / 2, y + s / 2, s / 2, ring)
    disc(x + s / 2, y + s / 2, s / 2 - 2, skin_ or (rgb("#4b4f57") if dead else rgb("#6d7480")))
    text(x + s / 2 - tw(initials, TINY) / 2, y + s / 2 - 7, initials, TINY, (230, 230, 230, 255) if not dead else DIM)


def meter(x, y, w, fill, color, label, value):
    text(x, y, label, TINY, FAINT)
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


def steps(x, y, w, words, at):
    """Something under way in steps (UiKit.Steps): a dot for each, those done in done's colour, the one it is at gold, each with its word."""
    n = len(words)
    cell = w / n
    ly = y + 6
    d.line([x + cell / 2, ly, x + cell * (n - 0.5), ly], fill=EDGE)
    for i, word in enumerate(words):
        cx_ = x + cell * i + cell / 2
        c = DONE if i < at else GOLD if i == at else DIM
        if i <= at:
            d.ellipse([cx_ - 5, ly - 5, cx_ + 5, ly + 5], fill=c)
        else:
            d.ellipse([cx_ - 5, ly - 5, cx_ + 5, ly + 5], outline=c, width=2)
        text(cx_ - tw(word, TINY) / 2, ly + 7, word, TINY, INK if i == at else FAINT if i < at else DIM)
    return 32


def heading(x, y, w, label, count=None):
    d.polygon([(x + 2, y + 7), (x + 10, y + 7), (x + 6, y + 13)], fill=DIM)
    text(x + 16, y + 1, label, SMALL, HEAD)
    if count is not None:
        text(x + 22 + tw(label, SMALL), y + 3, str(count), TINY, FAINT)
    d.line([x, y + 23, x + w, y + 23], fill=EDGE)
    return 30


# ---------------------------------------------------------------- the board (left)

bx, by = GAP, GAP
rbox(bx, by, W_BOARD, 1012, PANEL, EDGE, 10)
# The window's tabs.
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
stat = K("CC_Hire_Board_Stat", LIVE=2, OPEN=1)
text(bx + W_BOARD - 30 - tw(stat, SMALL), y + 4, stat, SMALL, GOLD)
y += 58
inner = W_BOARD - 36
# What can be asked for.
tile_w = (inner - 20) / 3
tiles = (("Defenses", K("CC_Hire_Ask_Guards"), K("CC_Hire_Ask_Guards_Line"), "22", K("CC_Hire_Per_Day"), K("CC_Hire_Ask_Guards_Act"), False),
         ("Away", K("CC_Hire_Ask_Escort"), K("CC_Hire_Ask_Escort_Line"), "26", K("CC_Hire_Per_DayAway"), K("CC_Hire_Ask_Escort_Act"), False),
         ("Raid", K("CC_Hire_Ask_Bounty"), K("CC_Hire_Ask_Bounty_Line", ABOUT="3 wasps"), "150", None, K("CC_Hire_Ask_Bounty_Act"), False))
for i, (ic, title, line, amount, per, act, dim) in enumerate(tiles):
    tx = x0 + i * (tile_w + 10)
    card(tx, y, tile_w, 150)
    icon(ic, tx + 10, y + 10, 28, HEAD)
    text(tx + 46, y + 8, title, SMALL, INK, tile_w - 54)
    para(tx + 46, y + 28, line, TINY, FAINT, tile_w - 56)
    text(tx + 10, y + 92, K("CC_Hire_Ask_From"), TINY, FAINT)
    chip(tx + 46, y + 88, coin, amount, per)
    button(tx + 10, y + 116, tile_w - 20, act, dim)
y += 150 + 18

# Under way.
y += heading(x0, y, inner, K("CC_Hire_Board_UnderWay"), 2)
# A band of guards on watch.
h = 136
card(x0, y, inner, h, BANNER)
icon("Defenses", x0 + 12, y + 12, 20, HEAD)
cx = x0 + 38 + people(x0 + 38, y + 10, "the Ashen Banner", BANNER, "AB") + 8
pill(cx, y + 12, K("CC_Hire_Status_Watch"), GOOD)
text(x0 + 12, y + 38, K("CC_Hire_About_Season", COUNT=3).capitalize(), SMALL, INK)
for i, (ini, ring) in enumerate((("BR", GOOD), ("TO", SOON), ("EL", GOOD))):
    face(x0 + 12 + i * 29, y + 62, 26, ini, ring)
chip(x0 + 12 + 3 * 29 + 10, y + 64, bed, K("CC_Hire_Living_Beds"), K("CC_Hire_Living_BedsNote", COUNT=3, NEED=3))
px = x0 + 12
py = y + 96
px += chip(px, py, coin, "45", K("CC_Hire_Per_Day")) + 8
px += chip(px, py, coin, "270", K("CC_Hire_PaidSoFar")) + 8
px += chip(px, py, coin, "90", K("CC_Hire_Owing")) + 8
mx, mw = x0 + inner * 0.58, inner * 0.42 - 24
meter(mx, y + 10, mw, 0.55, COOL, K("CC_Hire_Term_Label"), K("CC_Hire_Term_half"))
meter(mx, y + 44, mw, 0.62, COOL, K("CC_Hire_Morale_Label"), K("CC_Hire_Morale_content"))
ax = x0 + inner - 12
for label in (K("CC_Hire_Act_End"), K("CC_Hire_Act_Doctor"), K("CC_Hire_Act_Renew")):
    w = tw(label, SMALL) + 24
    ax -= w
    button(ax, py, w, label, label == K("CC_Hire_Act_Doctor"))
    ax -= 8
y += h + 10
# An escort waiting at the gate.
h = 132
card(x0, y, inner, h, TRIBE)
icon("Away", x0 + 12, y + 12, 20, HEAD)
cx = x0 + 38 + people(x0 + 38, y + 10, "the Ironwood Tribe", TRIBE, "IT") + 8
pill(cx, y + 12, K("CC_Hire_Status_Waiting"), COOL)
text(x0 + 12, y + 38, K("CC_Hire_About_Escort", COUNT=3).capitalize(), SMALL, INK)
for i, ini in enumerate(("KA", "WU", "NE")):
    face(x0 + 12 + i * 29, y + 62, 26, ini, GOOD, rgb("#7a6a58"))
chip(x0 + 12, y + 96, coin, "40", K("CC_Hire_Per_DayAway"))
# The escort's steps (taken, at the gate, away), the one they are at lit; the words under them.
steps(mx, y + 12, mw, (WORDS["CC_Svc_Step_Taken"], K("CC_Hire_Step_Gate"), K("CC_Hire_Step_Away")), 1)
para(mx, y + 46, K("CC_Hire_Escort_WaitingLine"), TINY, FAINT, mw)
label = K("CC_Hire_Act_End")
button(x0 + inner - 12 - tw(label, SMALL) - 24, y + 96, tw(label, SMALL) + 24, label)
y += h + 16

# Asked for.
y += heading(x0, y, inner, K("CC_Hire_Board_Asked"), 1)
h = 104
card(x0, y, inner, h)
icon("Defenses", x0 + 12, y + 12, 20, HEAD)
about = K("CC_Hire_About_Open", COUNT=4)
text(x0 + 38, y + 10, about[0].upper() + about[1:], SMALL, INK)
pill(x0 + 46 + tw(about, SMALL), y + 12, K("CC_Hire_Req_Offers", COUNT=2), GOOD)
steps = (K("CC_Svc_Step_Sending"), K("CC_Svc_Step_Out"), K("CC_Svc_Step_Offers"))
sx = x0 + 12
for i, s in enumerate(steps):
    disc(sx + 6, y + 47, 6, GOLD if i <= 2 else alpha(FAINT, 0.4))
    text(sx + 16, y + 40, s, TINY, INK if i == 2 else FAINT)
    sx += tw(s, TINY) + 40
    if i < 2:
        d.line([sx - 22, y + 47, sx - 8, y + 47], fill=EDGE, width=2)
cx = x0 + 12
cx += chip(cx, y + 68, lambda a, b, c: disc(a + 8, b + 8, 7, FAINT), WORDS["CC_Svc_Anyone"]) + 8
chip(cx, y + 68, coin, "64", K("CC_Hire_Per_Day"))
ax = x0 + inner - 12
for label in (K("CC_Hire_Act_TakeBack"), K("CC_Hire_Act_Offers")):
    w = tw(label, SMALL) + 24
    ax -= w
    button(ax, y + h - 34, w, label)
    ax -= 8
y += h + 16

# Lately.
y += heading(x0, y, inner, K("CC_Hire_Board_Lately"), 1)
d.rectangle([x0, y, x0 + inner, y + 28], fill=alpha(INK, 0.04))
icon("Raid", x0 + 6, y + 5, 18, FAINT)
cx = x0 + 30 + people(x0 + 30, y + 3, "the Rustwind Salvagers", PIRATE, "RS") + 8
cx += pill(cx, y + 5, K("CC_Hire_Closed_Kept"), GOOD) + 8
cx += chip(cx, y + 3, coin, "200", K("CC_Hire_PaidInAll")) + 8
text(cx, y + 7, "3 wasps", TINY, FAINT)
text(bx + 18, by + 1012 - 22, "Sample data, drawn from the code's layout and words; the game's icons from the RimWorld wiki, the portraits stand-ins.", TINY, DIM)

# ---------------------------------------------------------------- the bounty window (right)

wx, wy = GAP * 2 + W_BOARD, GAP
rbox(wx, wy, W_WIN, 1012, PANEL, EDGE, 10)
icon("Raid", wx + 16, wy + 14, 22, HEAD)
text(wx + 46, wy + 14, K("CC_Svc_Window_Title"), MEDIUM, INK)
x1, y = wx + 18, wy + 56
iw = W_WIN - 36
y += para(x1, y, K("CC_Svc_Window_Intro"), TINY, FAINT, iw) + 10


def wheading(y_, label):
    text(x1, y_, label, SMALL, HEAD)
    d.line([x1, y_ + 23, x1 + iw, y_ + 23], fill=EDGE)
    return y_ + 28


y = wheading(y, K("CC_Svc_Window_Whom"))
for i, (label, n) in enumerate(((K("CC_Svc_Scope_One", ABOUT="a wasp"), 1), (K("CC_Svc_Scope_Group", ABOUT="3 wasps"), 3))):
    if i == 1:
        d.rectangle([x1, y, x1 + iw, y + 34], fill=alpha(GOLD, 0.08))
    d.ellipse([x1 + 4, y + 9, x1 + 20, y + 25], outline=GOLD if i == 1 else DIM, width=2)
    if i == 1:
        disc(x1 + 12, y + 17, 4, GOLD)
    for k in range(n):
        disc(x1 + 43 + k * 28, y + 17, 13, DANGER)
        d.polygon([(x1 + 36 + k * 28, y + 12), (x1 + 50 + k * 28, y + 12), (x1 + 43 + k * 28, y + 24)], fill=rgb("#30333a"))
    text(x1 + 36 + n * 28 + 6, y + 8, label, SMALL, INK)
    y += 36
pill(x1, y, WORDS["CC_Svc_Reach_Pill_Open"], GOOD)
y += para(x1 + 140, y + 1, K("CC_Svc_Reach_All"), TINY, FAINT, iw - 140) + 12

y = wheading(y, K("CC_Svc_Window_Who"))
d.ellipse([x1 + 4, y + 5, x1 + 20, y + 21], outline=GOLD, width=2)
disc(x1 + 12, y + 13, 4, GOLD)
text(x1 + 28, y + 4, WORDS["CC_Svc_To_Anyone"], SMALL, INK)
y += 30
for name, color, glyph, why, lit, lc in (("the Rustwind Salvagers", PIRATE, "RS", WORDS["CC_Svc_Reason_Calling"], 3, GOOD),
                                         ("the Ashen Banner", BANNER, "AB", WORDS["CC_Svc_Reason_Mercenaries"], 2, SOON),
                                         ("the Ironwood Tribe", TRIBE, "IT", WORDS["CC_Svc_Reason_Peace"], 1, FAINT)):
    d.ellipse([x1 + 4, y + 7, x1 + 20, y + 23], outline=DIM, width=2)
    cx = x1 + 28 + people(x1 + 28, y + 4, name, color, glyph) + 8
    text(cx, y + 8, why, TINY, FAINT)
    dots(x1 + iw - 36, y + 6, lit, lc)
    y += 32
y += 6

y = wheading(y, K("CC_Svc_Window_Offer"))
chip(x1, y, coin, "200", K("CC_Svc_Offer_WhenDone"))
y += 30
parts = ((WORDS["CC_Svc_Part_Danger"], 50, DANGER), (WORDS["CC_Svc_Part_Road"], 150, COOL))
total = sum(p[1] for p in parts)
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
for label in (WORDS["CC_Svc_Offer_Generous"], WORDS["CC_Svc_Offer_Goods"]):
    rbox(x1, y + 3, 18, 18, RAISED, EDGE, 4)
    if label == WORDS["CC_Svc_Offer_Goods"]:
        d.line([x1 + 4, y + 12, x1 + 8, y + 17, x1 + 15, y + 6], fill=GOLD, width=2)
    text(x1 + 26, y + 3, label, SMALL, INK)
    y += 28
chip(x1, y, coin, "1240", WORDS["CC_Svc_Offer_FreeChip"])
y += 36

y = wheading(y, K("CC_Svc_Window_Word"))
face(x1, y, 24, "MI", GOOD, rgb("#7d6656"))
y += para(x1 + 32, y + 3, K("CC_Svc_Word_Comms", PAWN="Mira", MEANS="a call by comms"), SMALL, INK, iw - 32) + 6
y += para(x1, y, K("CC_Svc_Word_After"), TINY, FAINT, iw)
fy = wy + 1012 - 48
button(x1, fy, 140, "Cancel")
button(x1 + iw - 200, fy, 200, K("CC_Svc_Post"))

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
