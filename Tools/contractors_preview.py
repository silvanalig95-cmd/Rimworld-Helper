#!/usr/bin/env python3
"""
A design preview of the colony's own people for hire (Source/ColonyCouncil/Services/LendBoard.cs, LendWindow.cs; docs/
hired-work.md, "The colony's people for hire"), drawn with Pillow in Rimfolk's own look, three parts side by side at 1.2
times their size so they can be read here:

- the request board's section: the two tiles (offer the colony's people, with the day's wage from by the silver's icon;
  what the peoples say of its work, each people by its icon and colour with its word), a people's ask as a card (the work,
  the danger, the pay in silver or goods by their icons, the trip as a bar), the colony's people away (their faces, the
  trip's steps and its bar with how far along they are, "Call them home"), and what ended lately;
- the picker for an ask ("Who goes"): the ask on top, then each grown colonist with their portrait, their skill as a
  chip and the word on how they would do, those who can't go greyed with why; the hands that stay home;
- the window that offers the colony's people: the work as cards with the colony's best at each, who is offered, the
  days, what to ask (three cards, each its price in silver), who would hear of it (their road, how likely they answer,
  what they say of the work), and how the word goes out.

The palette is read from UI/SkinMath.cs and the words from the English language file (Rimfolk_LendOut.xml, with the
services' own from Rimfolk_Services.xml), so the preview follows them. It is not the game's own rendering: the game's icons
(silver, the cloth, the medicine, the wall, the harvest, the peoples' icons) come from the RimWorld wiki through
Tools/preview_icons.py and are plain swatches without it; the portraits are face discs with initials; the fonts and the
wrapping are close, not exact.

The sample (invented, to show the parts): the Kingdom of Velmar asks for a physician at Highmere; two of the colony's
people are away bringing in the Ironwood Tribe's harvest at Oakmere; the colony's Mara, Edda, Ivo, Rowan and Tomas.

    python3 Tools/contractors_preview.py     # writes docs/contractors-preview.png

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
OUT = os.path.join(ROOT, "docs", "contractors-preview.png")

S = 1.2  # the preview's scale

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(name):
    h = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin).group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE, LINK = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Link"))
GOOD, COOL, SOON, DANGER = (hexconst(n) for n in ("Ally", "Cool", "Soon", "Foe"))
TRIBE = (111, 163, 90, 255)     # sample: the Ironwood Tribe's colour
KINGDOM = (96, 140, 206, 255)   # sample: the Kingdom of Velmar's colour

WORDS = {}
for f in ("Rimfolk_LendOut.xml", "Rimfolk_Services.xml", "Rimfolk_Hired.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s.replace("\\n", "\n")


def cap(s):
    return s[:1].upper() + s[1:]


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

COLS = (680, 600, 640)
GAP = 28
img = Image.new("RGB", (int(sum(COLS) * S) + GAP * 4, 2400), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")
lowest = [0]


def L(v):
    return int(round(v * S))


def tw(s, f):
    return d.textlength(s, font=f) / S


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((L(x), L(y)), s, font=f, fill=c)
    lowest[0] = max(lowest[0], y + LINE[f])


def wrap(s, f, width):
    lines = []
    for part in s.split("\n"):
        cur = ""
        for word in part.split(" "):
            t = (cur + " " + word).strip()
            if cur and tw(t, f) > width:
                lines.append(cur)
                cur = word
            else:
                cur = t
        lines.append(cur)
    return lines


def para(x, y, w, s, f=TINY, c=FAINT):
    lines = wrap(s, f, w)
    for i, ln in enumerate(lines):
        text(x, y + i * LINE[f], ln, f, c)
    return len(lines) * LINE[f]


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([L(x), L(y), L(x + w) - 1, L(y + h) - 1], radius=L(r), fill=fill, outline=edge, width=width)
    lowest[0] = max(lowest[0], y + h)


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
        disc(x + s / 2, y + s / 2, s / 3, color)
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (L(x), L(y)), tint)


def thing(key, x, y, s, swatch=(150, 140, 120, 255), tint=None, fade=1.0):
    """The game's icon for a thing or an order, else a plain swatch."""
    im = game_icon(key, L(s))
    if im is None:
        rbox(x + 2, y + 2, s - 4, s - 4, alpha(swatch, fade), None, 3)
        return
    if tint is not None:
        t = Image.new("RGBA", im.size, tint[:3] + (255,))
        t.putalpha(im.split()[3])
        im = t
    if fade < 1.0:
        im = im.copy()
        im.putalpha(Image.eval(im.split()[3], lambda v: int(v * fade)))
    img.paste(im, (L(x), L(y)), im)


# ---------------------------------------------------------------- the kit's pieces

def chip(x, y, icon_key, main, per=None, swatch=(190, 190, 200, 255), maxw=260, tint=None):
    """An icon chip (HiredUi.Chip): a frame, the icon, the main words in ink, what follows in faint ink."""
    w = min(maxw, 22 + 6 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 8)
    rbox(x, y, w, 22, RAISED, EDGE, 5)
    thing(icon_key, x + 4, y + 2, 18, swatch, tint)
    tx = x + 25
    text(tx, y + 2, main, SMALL, INK)
    tx += tw(main, SMALL) + 4
    if per:
        text(tx, y + 5, per, TINY, FAINT, x + w - tx - 2)
    return w


def silver(x, y, n, per=None, maxw=260):
    return chip(x, y, "silver", str(n), per, (200, 200, 205, 255), maxw)


def people(x, y, name, color, key):
    """A people by its icon in its colour and its name, a link (UiKit.FactionChip)."""
    w = 22 + 10 + tw(name, SMALL)
    rbox(x, y, w, 22, alpha(color, 0.1), alpha(color, 0.35), 6)
    thing(key, x + 3, y + 2, 18, color, tint=color)
    text(x + 26, y + 2, name, SMALL, LINK)
    return w


def pill(x, y, label, color, tip_dot=True):
    """A state chip (UiKit.Pill): a frame, a dot in its colour, the word in ink."""
    w = tw(label, TINY) + 22
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    disc(x + 9, y + 9, 3, color)
    text(x + 16, y + 2, label, TINY, INK)
    return w


SKIN = [(198, 160, 128, 255), (141, 98, 72, 255), (226, 190, 160, 255), (110, 76, 56, 255), (180, 140, 110, 255)]


def face(x, y, s, initials, ring_color, n=0, fade=1.0):
    """A portrait in a ring (UiKit.Portrait), here a face disc with initials."""
    disc(x + s / 2, y + s / 2, s / 2, RAISED)
    disc(x + s / 2, y + s / 2, s / 2 - s * 0.09, alpha(SKIN[n % len(SKIN)], fade))
    f = TINY if s < 30 else SMALL
    if s >= 24:
        text(x + s / 2 - tw(initials, f) / 2, y + s / 2 - (7 if f == TINY else 9), initials, f, (40, 30, 24, int(255 * fade)))
    ring(x + s / 2, y + s / 2, s / 2 - 0.5, ring_color, 2 if s >= 30 else 1.5)


def skill_chip(x, y, skill, level, swatch, fade=1.0):
    """A skill as a chip (HandsUi.SkillChip): its icon, its name and the level, a small bar of the level under it."""
    label = "%s %d" % (skill, level)
    w = 22 + 6 + tw(label, SMALL) + 8
    rbox(x, y, w, 22, RAISED, EDGE, 5)
    rbox(x + 4, y + 3, 16, 16, alpha(swatch, fade), None, 4)
    text(x + 25, y + 2, label, SMALL, INK if fade >= 1 else DIM)
    d.rectangle([L(x + 25), L(y + 19), L(x + 25 + (w - 33) * level / 20.0), L(y + 20)], fill=alpha(GOLD, 0.7 * fade))
    return w


def heading(x, y, w, label):
    text(x, y, label, SMALL, HEAD)
    d.line([L(x), L(y + 23), L(x + w), L(y + 23)], fill=EDGE, width=1)
    return 28


def fold(x, y, w, label, count):
    """A section's heading that folds (UiKit.SectionHeading): the caret, its name and count, the line."""
    d.polygon([(L(x + 2), L(y + 8)), (L(x + 10), L(y + 8)), (L(x + 6), L(y + 14))], fill=DIM)
    text(x + 16, y + 2, label, SMALL, HEAD)
    text(x + 22 + tw(label, SMALL), y + 5, str(count), TINY, FAINT)
    d.line([L(x), L(y + 22), L(x + w), L(y + 22)], fill=EDGE, width=1)
    return 26


def button(x, y, w, label, why=False, h=28):
    rbox(x, y, w, h, RAISED if not why else PANEL, GOLD if not why else EDGE, 5)
    text(x + w / 2 - tw(label, SMALL) / 2, y + h / 2 - 9, label, SMALL, INK if not why else DIM)


def card(x, y, w, h, accent=None, selected=False, dim=False):
    rbox(x, y, w, h, PANEL if not dim else alpha(PANEL, 0.6), GOLD if selected else EDGE, 6)
    if accent is not None:
        rbox(x, y + 4, 3, h - 8, accent, None, 1)


def steps(x, y, w, words, at):
    """Something under way in steps (UiKit.Steps): dots on a line, those passed filled, the one it is at ringed, the words under."""
    n = len(words)
    gap = w / max(1, n - 1) if n > 1 else 0
    d.line([L(x + 6), L(y + 7), L(x + w - 6), L(y + 7)], fill=EDGE, width=2)
    d.line([L(x + 6), L(y + 7), L(x + 6 + (w - 12) * at / max(1, n - 1)), L(y + 7)], fill=GOLD, width=2)
    for i, word in enumerate(words):
        cx = x + 6 + (w - 12) * i / max(1, n - 1)
        if i < at:
            disc(cx, y + 7, 5, GOLD)
        elif i == at:
            disc(cx, y + 7, 6, GROUND)
            ring(cx, y + 7, 6, GOLD, 2)
            disc(cx, y + 7, 3, GOLD)
        else:
            disc(cx, y + 7, 5, RAISED)
            ring(cx, y + 7, 5, EDGE, 1)
        tx = cx - tw(word, TINY) / 2
        tx = max(x, min(tx, x + w - tw(word, TINY)))
        text(tx, y + 16, word, TINY, INK if i == at else FAINT)
    return 34


def days_bar(x, y, w, road, days, done=-1.0):
    """The trip as a bar (LendUi.DaysBar): the road there and back faint, the days at the work in their colour with a notch a
    day, how far along they are as a lighter fill and a gold mark; the words under it."""
    total = road * 2 + days
    rbox(x, y, w, 12, GROUND, EDGE, 3)
    iw = w - 2
    rw, dw = iw * road / total, iw * days / total
    d.rectangle([L(x + 1), L(y + 1), L(x + 1 + rw), L(y + 11) - 1], fill=alpha(FAINT, 0.45))
    d.rectangle([L(x + 1 + rw), L(y + 1), L(x + 1 + rw + dw), L(y + 11) - 1], fill=alpha(COOL, 0.85))
    d.rectangle([L(x + 1 + rw + dw), L(y + 1), L(x + w - 1), L(y + 11) - 1], fill=alpha(FAINT, 0.45))
    for i in range(1, days):
        nx = x + 1 + rw + dw * i / days
        d.line([L(nx), L(y + 2), L(nx), L(y + 10)], fill=alpha(GROUND, 0.5), width=1)
    if done >= 0:
        mx = x + 1 + iw * done
        d.rectangle([L(x + 1), L(y + 1), L(mx), L(y + 11) - 1], fill=alpha(GOLD, 0.3))
        d.rectangle([L(mx - 1), L(y - 2), L(mx + 1), L(y + 14)], fill=GOLD)
    road_s = ("%.1f" % road).rstrip("0").rstrip(".")
    text(x, y + 13, K("CC_Lend_DaysBar_Words", ROAD=road_s, DAYS=days), TINY, FAINT, w)
    return 32


def dots(x, y, lit):
    """How likely an answer is as three dots (HiredUi.Likely)."""
    color = GOOD if lit == 3 else SOON if lit == 2 else FAINT
    for i in range(3):
        d.rectangle([L(x + i * 11), L(y + 5), L(x + i * 11 + 8), L(y + 13)], fill=color if i < lit else alpha(FAINT, 0.3))
    return 33


def frame(x, y, w, h, title, icon):
    """Rimfolk's window frame: the ground, the edge, the title with its icon, the close cross."""
    rbox(x, y, w, h, GROUND, EDGE, 8)
    glyph(icon, x + 14, y + 12, 20, HEAD)
    text(x + 42, y + 10, title, MEDIUM, HEAD)
    d.line([L(x + w - 26), L(y + 14), L(x + w - 14), L(y + 26)], fill=FAINT, width=2)
    d.line([L(x + w - 14), L(y + 14), L(x + w - 26), L(y + 26)], fill=FAINT, width=2)
    d.line([L(x + 12), L(y + 44), L(x + w - 12), L(y + 44)], fill=EDGE, width=1)
    return y + 54


# ---------------------------------------------------------------- the board's section

def board(x0, y0):
    w = COLS[0]
    x, w = x0 + 12, w - 24
    y = y0 + 12
    glyph("People", x, y + 1, 18, HEAD)
    text(x + 24, y, K("CC_Lend_Board_Title"), MEDIUM, HEAD)
    d.line([L(x), L(y + 28), L(x + w), L(y + 28)], fill=EDGE, width=1)
    y += 38
    # The two tiles.
    tw_ = (w - 10) / 2
    card(x, y, tw_, 140)
    glyph("People", x + 10, y + 10, 28, HEAD)
    text(x + 46, y + 8, K("CC_Lend_Tile_Offer"), SMALL, INK)
    para(x + 46, y + 30, tw_ - 54, K("CC_Lend_Tile_Offer_Line"))
    text(x + 10, y + 82, WORDS.get("CC_Hire_Ask_From", "from"), TINY, FAINT)
    silver(x + 46, y + 78, 6, K("CC_Lend_Per_DayEach"))
    button(x + 10, y + 104, tw_ - 20, K("CC_Lend_Tile_Offer_Act"))
    sx = x + tw_ + 10
    card(sx, y, tw_, 140)
    glyph("Trader", sx + 10, y + 10, 28, HEAD)
    text(sx + 46, y + 8, K("CC_Lend_Tile_Name"), SMALL, INK)
    sy = y + 38
    for name, color, key, word, wc, kinds in (("Ironwood Tribe", TRIBE, "gentle tribe", K("CC_Lend_NameWord_Good"), GOOD, K("CC_Lend_Kinds_Harvest")),
                                              ("Kingdom of Velmar", KINGDOM, "outlanders", K("CC_Lend_NameWord_Uneven"), SOON, K("CC_Lend_Kinds_Builder")),
                                              ("Ashford Traders", (196, 160, 92, 255), "outlanders", K("CC_Lend_NameWord_Fine"), GOLD, K("CC_Lend_Kinds_Doctor"))):
        fx = sx + 12
        fx += people(fx, sy, name, color, key) + 6
        fx += pill(fx, sy + 2, word, wc) + 4
        text(fx, sy + 4, kinds, TINY, FAINT)
        sy += 30
    y += 152
    # A people's ask.
    y += fold(x, y, w, K("CC_Lend_Board_Asks"), 1)
    card(x, y, w, 128, KINGDOM)
    lx, ly = x + 12, y + 10
    thing("medicine", lx, ly + 2, 20, (230, 230, 240, 255))
    fx = lx + 26
    fx += people(fx, ly, "Kingdom of Velmar", KINGDOM, "outlanders") + 8
    fx += pill(fx, ly + 2, K("CC_Lend_Status_Asking"), SOON) + 8
    text(fx, ly + 4, K("CC_Lend_Pick_AtTown", TOWN="Highmere"), TINY, FAINT)
    cx = lx
    cx += chip(cx, ly + 28, "medicine", K("CC_Lend_Title_Doctor"), K("CC_Lend_Who_Doctor_medieval")) + 8
    cx += pill(cx, ly + 30, K("CC_Lend_Danger_Some"), SOON) + 8
    cx += silver(cx, ly + 28, 40, K("CC_Lend_Per_Home")) + 6
    chip(cx, ly + 28, "cloth", "30 cloth", K("CC_Lend_Per_Or"), (220, 220, 220, 255))
    days_bar(lx, ly + 58, 400, 1.6, 5)
    bx = x + w - 12
    for label in (K("CC_Lend_Ask_Decline"), K("CC_Lend_Ask_Choose")):
        bw = tw(label, SMALL) + 28
        button(bx - bw, y + 94, bw, label, h=26)
        bx -= bw + 8
    y += 138
    # The colony's people away.
    y += fold(x, y, w, K("CC_Lend_Board_Away"), 1)
    card(x, y, w, 128, TRIBE)
    lx, ly = x + 12, y + 10
    thing("harvest", lx, ly + 2, 20, (200, 180, 90, 255))
    fx = lx + 26
    fx += people(fx, ly, "Ironwood Tribe", TRIBE, "gentle tribe") + 8
    fx += pill(fx, ly + 2, K("CC_Lend_Status_There"), GOOD) + 8
    pill(fx, ly + 2, K("CC_Lend_Danger_Little"), GOOD)
    text(lx, ly + 28, cap(K("CC_Lend_About", WHO=K("CC_Lend_Whos_Harvest", COUNT=2), DAYS=5, TOWN="Oakmere")), SMALL, INK)
    face(lx, ly + 52, 26, "ED", GOOD, 1)
    face(lx + 29, ly + 52, 26, "RO", GOOD, 3)
    silver(lx, ly + 86, 55, K("CC_Lend_Per_Home"))
    mx, mw = x + w * 0.58, w * 0.42 - 12
    steps(mx, ly + 2, mw, [K("CC_Lend_Step_SetOut"), K("CC_Lend_Step_Road"), K("CC_Lend_Step_There"), K("CC_Lend_Step_Home")], 2)
    days_bar(mx, ly + 40, mw, 1.2, 5, 0.55)
    label = K("CC_Lend_Act_CallHome")
    bw = tw(label, SMALL) + 28
    button(x + w - 12 - bw, y + 94, bw, label, h=26)
    y += 138
    # Lately.
    y += fold(x, y, w, K("CC_Lend_Board_Lately"), 1)
    rbox(x, y, w, 28, alpha(RAISED, 0.5), None, 0)
    thing("wall", x + 6, y + 5, 18, (150, 150, 160, 255), fade=0.6)
    cx = x + 30
    cx += people(cx, y + 3, "Ashford Traders", (196, 160, 92, 255), "outlanders") + 8
    cx += pill(cx, y + 5, K("CC_Lend_Outcome_Good"), GOOD) + 8
    cx += silver(cx, y + 3, 95, WORDS.get("CC_Hire_PaidInAll", "paid in all")) + 8
    face(cx, y + 2, 24, "MA", GOOD, 0)
    cx += 32
    text(cx, y + 7, K("CC_Lend_About", WHO=K("CC_Lend_Who_Builder"), DAYS=7, TOWN="Ashford"), TINY, FAINT, x + w - cx - 6)
    return y + 40


# ---------------------------------------------------------------- the picker

def picker(x0, y0):
    w = COLS[1]
    y = frame(x0, y0, w, 900, K("CC_Lend_Pick_Title", WORK=K("CC_Lend_Title_Doctor")), "People")
    x, w = x0 + 12, w - 24
    # The ask.
    card(x, y, w, 188, KINGDOM)
    cx, cy = x + 12, y + 10
    cx += people(cx, cy, "Kingdom of Velmar", KINGDOM, "outlanders") + 8
    text(cx, cy + 4, K("CC_Lend_Pick_AtTown", TOWN="Highmere"), TINY, FAINT)
    cy += 30
    px = x + 12
    px += chip(px, cy, "medicine", K("CC_Lend_Title_Doctor"), K("CC_Lend_Who_Doctor_medieval")) + 8
    pill(px, cy + 2, K("CC_Lend_Danger_Some"), SOON)
    cy += 30
    days_bar(x + 12, cy, w - 24, 1.6, 5)
    cy += 36
    text(x + 12, cy, K("CC_Lend_Pick_PayForOne"), TINY, FAINT)
    cy += 20
    for i, (key, main, sw) in enumerate((("silver", "40", (200, 200, 205, 255)), ("cloth", "30 cloth", (220, 220, 220, 255)))):
        on = i == 0
        if on:
            rbox(x + 12, cy, w - 24, 26, alpha(GOLD, 0.08), None, 4)
        ring(x + 24, cy + 13, 7, GOLD if on else DIM, 1.5)
        if on:
            disc(x + 24, cy + 13, 3.5, GOLD)
        chip(x + 42, cy + 2, key, main, K("CC_Lend_Per_Home"), sw)
        cy += 30
    y += 198
    # Who goes.
    y += heading(x, y, w, K("CC_Lend_Pick_Who"))
    y += para(x, y, w, K("CC_Lend_Pick_WhoHow", COUNT=1, SKILL="medicine", HOPED=6)) + 6
    rows = (("MA", "Mara", 11, None, 2, True, 0),
            ("IV", "Ivo", 6, None, 1, False, 2),
            ("TO", "Tomas", 3, K("CC_Lend_Why_Unskilled", PAWN_nameDef="Tomas", LEAST=4, SKILL="medicine"), 0, False, 4),
            ("RO", "Rowan", 7, K("CC_Lend_Why_Busy", PAWN_nameDef="Rowan"), 0, False, 3))
    for initials, name, level, why, likely, on, n in rows:
        card(x, y, w, 44, None, on, why is not None)
        # The checkbox.
        rbox(x + 8, y + 10, 24, 24, RAISED if why is None else PANEL, GOLD if on else EDGE, 4)
        if on:
            d.line([L(x + 13), L(y + 22), L(x + 18), L(y + 28), L(x + 27), L(y + 15)], fill=GOLD, width=max(2, L(2)))
        fade = 1.0 if why is None else 0.45
        face(x + 40, y + 4, 36, initials, FAINT, n, fade)
        text(x + 82, y + 4, name, SMALL, INK if why is None else DIM)
        ex = x + 82 + skill_chip(x + 82, y + 18, "Medicine", level, (196, 92, 92, 255), fade) + 4
        if why is None:
            word = K("CC_Lend_Likely_%d" % likely)
            pill(max(ex + 8, x + w * 0.55), y + 13, word, GOOD if likely == 2 else COOL if likely == 1 else SOON)
        else:
            para(max(ex + 8, x + w * 0.45), y + 8, x + w - max(ex + 8, x + w * 0.45) - 8, why, TINY, DIM)
        y += 48
    y += 4
    glyph("People", x, y + 2, 18, FAINT)
    y += para(x + 24, y + 2, w - 24, K("CC_Lend_Pick_Home", COUNT=4, LEAST=3)) + 8
    y += para(x, y, w, K("CC_Lend_Pick_After")) + 14
    button(x, y, 140, WORDS.get("CancelButton", "Cancel"), h=30)
    button(x + w - 220, y, 220, K("CC_Lend_Pick_Send", COUNT=1), h=30)
    y += 44
    # The frame's true height, redrawn over the long one.
    return y


# ---------------------------------------------------------------- the offer window

def offer(x0, y0):
    w = COLS[2]
    y = frame(x0, y0, w, 1300, K("CC_Lend_Out_Title"), "People")
    x, w = x0 + 12, w - 24
    y += para(x, y, w, K("CC_Lend_Out_Intro", COUNT=3)) + 10
    y += heading(x, y, w, K("CC_Lend_Out_Work"))
    kinds = (("medicine", "Doctor", "medicine", 11, (230, 230, 240, 255)), ("wall", "Builder", "construction", 9, (150, 150, 160, 255)),
             ("fueled smithy", "Smith", "crafting", 2, (120, 110, 100, 255)), ("textbook", "Teacher", "intellectual", 8, (160, 120, 80, 255)),
             ("short bow", "Hunters", "shooting", 12, (150, 120, 80, 255)), ("revolver", "CaravanGuard", "shooting", 12, (140, 140, 150, 255)),
             ("harvest", "Harvest", "plants", 10, (200, 180, 90, 255)))
    cw, ch = (w - 16) / 3, 56
    for i, (key, kind, skill, best, sw) in enumerate(kinds):
        cx, cy = x + i % 3 * (cw + 8), y + i // 3 * (ch + 8)
        can, on = best >= 4, kind == "Builder"
        card(cx, cy, cw, ch, None, on, not can)
        thing(key, cx + 8, cy + 12, 30, sw, fade=1.0 if can else 0.4)
        text(cx + 44, cy + 6, K("CC_Lend_Title_" + kind), SMALL, GOLD if on else INK if can else DIM)
        text(cx + 44, cy + 30, K("CC_Lend_Out_Best", LEVEL=best, SKILL=skill) if can else K("CC_Lend_Out_NoneAble"), TINY, FAINT, cw - 50)
    y += 3 * (ch + 8) + 6
    y += heading(x, y, w, K("CC_Lend_Out_Who", COUNT=3))
    for initials, name, level, on, n in (("ED", "Edda", 9, True, 1), ("RO", "Rowan", 5, True, 3), ("IV", "Ivo", 4, False, 2)):
        card(x, y, w, 44, None, on)
        rbox(x + 8, y + 10, 24, 24, RAISED, GOLD if on else EDGE, 4)
        if on:
            d.line([L(x + 13), L(y + 22), L(x + 18), L(y + 28), L(x + 27), L(y + 15)], fill=GOLD, width=max(2, L(2)))
        face(x + 40, y + 4, 36, initials, FAINT, n)
        text(x + 82, y + 4, name, SMALL, INK)
        skill_chip(x + 82, y + 18, "Construction", level, (150, 150, 160, 255))
        y += 48
    y += 4
    y += heading(x, y, w, K("CC_Lend_Out_Days"))
    dx = x
    for n_ in (3, 5, 7):
        label = "%d days" % n_
        on = n_ == 5
        card(dx, y, 90, 30, None, on)
        text(dx + 45 - tw(label, SMALL) / 2, y + 6, label, SMALL, GOLD if on else INK)
        dx += 96
    y += 36
    y += heading(x, y, w, K("CC_Lend_Out_Asking"))
    aw = (w - 16) / 3
    for i, (a, price) in enumerate((("Less", 70), ("Fair", 90), ("Dear", 120))):
        ax = x + i * (aw + 8)
        on = a == "Fair"
        card(ax, y, aw, 76, None, on)
        text(ax + 10, y + 6, K("CC_Lend_Asking_" + a), SMALL, GOLD if on else INK)
        silver(ax + 10, y + 28, price, K("CC_Lend_Per_All"), aw - 20)
        text(ax + 10, y + 54, K("CC_Lend_Asking_%s_Line" % a), TINY, FAINT, aw - 20)
    y += 84
    y += heading(x, y, w, K("CC_Lend_Out_Hearers"))
    for name, color, key, road, lit, word, wc in (("Kingdom of Velmar", KINGDOM, "outlanders", "1.6", 2, K("CC_Lend_NameWord_Uneven"), SOON),
                                                  ("Ironwood Tribe", TRIBE, "gentle tribe", "1.2", 3, K("CC_Lend_NameWord_Good"), GOOD),
                                                  ("Ashford Traders", (196, 160, 92, 255), "outlanders", "3.4", 1, None, None)):
        hx = x
        hx += people(hx, y + 2, name, color, key) + 8
        hx = max(hx, x + 230)
        text(hx, y + 5, K("CC_Lend_Out_Road", DAYS=road), TINY, FAINT)
        hx += 114
        dots(hx, y + 4, lit)
        hx += 42
        if word:
            pill(hx, y + 4, word, wc)
        y += 28
    y += 4
    y += heading(x, y, w, WORDS.get("CC_Svc_Window_Word", "How the word goes out"))
    face(x, y, 24, "MA", GOOD, 0)
    y += 6 + max(28, para(x + 30, y + 2, w - 30, WORDS["CC_Svc_Word_Fire"].replace("{PAWN}", "Mara").replace("{COUNT}", "20").replace("{MEANS}", "a signal fire"), TINY, INK))
    y += para(x, y, w, K("CC_Lend_Out_After")) + 14
    button(x, y, 140, WORDS.get("CancelButton", "Cancel"), h=30)
    button(x + w - 220, y, 220, K("CC_Lend_Out_Post"), h=30)
    return y + 44


# ---------------------------------------------------------------- laid out

top = 26 + 12
xs = [GAP / S, (GAP * 2) / S + COLS[0], (GAP * 3) / S + COLS[0] + COLS[1]]
captions = ("The request board's section: the colony's people for hire", "A people's ask: who goes", "Offering the colony's people")


def draw():
    lowest[0] = 0
    for cx, cap_ in zip(xs, captions):
        text(cx, 12, cap_, SMALL, FAINT)
    hb = board(xs[0], top)
    # The windows are drawn twice: once long to learn their height, then at it.
    hp = picker(xs[1], top)
    ho = offer(xs[2], top)
    return hb, hp, ho


hb, hp, ho = draw()
height = max(hb, hp, ho) + 16
img = Image.new("RGB", (int(sum(COLS) * S) + GAP * 4, L(height)), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")
# The board is a page of the council window: its own ground behind the section.
rbox(xs[0] - 6, top - 6, COLS[0] + 12, hb - top + 12, PANEL, EDGE, 8)


# The windows at their true heights, then everything on top.
_frame = frame


def frame(x, y, w, h, title, icon):  # noqa: F811 (the frame at the height the first pass measured)
    real = hp if x == xs[1] else ho
    return _frame(x, y, w, real - y, title, icon)


for cx, cap_ in zip(xs, captions):
    text(cx, 12, cap_, SMALL, FAINT)
board(xs[0], top)
picker(xs[1], top)
offer(xs[2], top)
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
