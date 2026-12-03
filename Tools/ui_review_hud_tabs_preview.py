#!/usr/bin/env python3
"""
A design preview of the on-screen panels, the inspect tabs and the settings reviewed for looks (docs/ui-review/hud-tabs.md;
Source/ColonyCouncil/UI/UiKitHudTabs.cs and the panels it changed), drawn with Pillow in Rimfolk's own look as before and
after strips, one pair for each change: the vitals' food and medicine by the meal and the medicine the colony holds most of;
the work panel's marks led by the colonist bar's own idle, break and medical rest marks and the game's draft command; the
Following panel's lines by a person's face, a people's icon in its colour and a town's world icon; the mood board's and the
hover card's break by the colonist bar's mark and bleeding by the Health tab's drop of blood; each panel by its own icon on
the edit bar and in its options; the settings' section headings with their pictures; the Mood tab headed by the face.

The palette is read from UI/SkinMath.cs, the sizes from UI/UiKitHudTabsMath.cs, the words from the English language files,
Rimfolk's glyphs from Textures/ColonyCouncil/Icons and the peoples' icons and towns from Textures/ColonyCouncil/Peoples
(tinted in their colours as the game tints them), and the game's own icons (a simple meal, herbal medicine, the colonist
bar's marks, the draft command (its crossed swords), the drop of blood, a duster, a component, silver, a wall, a shelf, the haul
and form-caravan commands, a muffalo) come through Tools/preview_icons.py. It is not the game's own rendering: the panels
are drawn at 1.4 times their size so they can be read here, the portraits, the colonist bar button, the factions tab's
icon and the letter are simple stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): a colony with Mara, Ivo, Edda, Tomas and Rowan, trading with the road league
and following its town of Ashford.

    python3 Tools/ui_review_hud_tabs_preview.py       # writes docs/ui-review-hud-tabs-preview.png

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
OUT = os.path.join(ROOT, "docs", "ui-review-hud-tabs-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
kit_math = read("UI/UiKitHudTabsMath.cs")
kit = read("UI/UiKit.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def fconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", text_)
    return float(m.group(1))


FACE_SCALE, MARK_SHARE, MARK_GAP = fconst(kit_math, "FaceScale"), fconst(kit_math, "MarkIconShare"), fconst(kit_math, "MarkIconGap")
SECTION_BOX = fconst(kit_math, "SectionPictureBox")
ICON_DENSE = fconst(kit, "IconDense")

P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool",
                                    "Foe", "Soon", "Danger", "Link", "World")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def frac(r, g, b):
    return (int(r * 255), int(g * 255), int(b * 255), 255)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, BAD, WORLD = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"]), rgb(P["World"])
MAP = (58, 54, 44, 255)  # a stand-in for the map under the panels

# The sample's people: Rimfolk's own, with its icon and the first colour of its spectrum (Defs/PeopleDefs).
PEOPLE = {"road league": ("League", frac(0.16, 0.50, 0.54))}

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


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
SMALL_B = font(14, True)
# The panels at 1.4 times their size: the game's small font (13) and tiny font (10) at that scale.
S = 1.4
H_MAIN, H_TINY = font(18), font(14)

GAP = 24
COL = 560
W = GAP * 3 + COL * 2
H = 3200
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


_command_cache = {}


def command_icon(key, size):
    """
    The game's command picture alone (UI/Commands/Draft): the wiki shows it on its button, with the button's ground, its
    hotkey, its label and the red cross of a command that can't be given now, which the game draws itself around the picture.
    This keeps only the picture: the button's bluish ground and the red keyed out, then the largest piece left.
    """
    if (key, size) in _command_cache:
        return _command_cache[(key, size)]
    out = None
    base = game_icon(key, 128)
    if base is not None:
        im = base.copy()
        px = im.load()
        w, h = im.size
        box = base.getbbox() or (0, 0, w, h)
        bw, bh = box[2] - box[0], box[3] - box[1]
        for yy in range(h):
            for xx in range(w):
                r, g, b, a = px[xx, yy]
                rx, ry = (xx - box[0]) / max(1, bw), (yy - box[1]) / max(1, bh)
                frame = rx < 0.06 or rx > 0.94 or ry < 0.05 or ry > 0.8 or (rx < 0.18 and ry < 0.22)
                ground = (b > r + 6 and b > 30) or r > g + 25 or (r < 70 and g < 70 and b < 70 and abs(r - b) < 12 and not (r < 25 and g < 25 and b < 25))
                if frame or ground:
                    px[xx, yy] = (0, 0, 0, 0)
        # The largest piece: the picture itself, without what is left of the hotkey and the cross.
        seen, best = set(), []
        for yy in range(h):
            for xx in range(w):
                if px[xx, yy][3] and (xx, yy) not in seen:
                    piece, stack = [], [(xx, yy)]
                    seen.add((xx, yy))
                    while stack:
                        cx, cy = stack.pop()
                        piece.append((cx, cy))
                        for nx in (cx - 1, cx, cx + 1):
                            for ny in (cy - 1, cy, cy + 1):
                                if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in seen and px[nx, ny][3]:
                                    seen.add((nx, ny))
                                    stack.append((nx, ny))
                    if len(piece) > len(best):
                        best = piece
        keep = set(best)
        for yy in range(h):
            for xx in range(w):
                if (xx, yy) not in keep:
                    px[xx, yy] = (0, 0, 0, 0)
        bb = im.getbbox()
        if bb:
            im = im.crop(bb)
            im.thumbnail((int(size), int(size)), Image.LANCZOS)
            out = Image.new("RGBA", (int(size), int(size)), (0, 0, 0, 0))
            out.paste(im, ((int(size) - im.width) // 2, (int(size) - im.height) // 2), im)
    _command_cache[(key, size)] = out
    return out


def thing(key, x, y, size):
    """The game's own icon of a thing, a command or a mark (Tools/preview_icons.py); a grey square where it can't be had."""
    im = command_icon(key, int(size)) if key == "draft" else game_icon(key, int(size))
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


def mid(x, y, h, s, f, c=INK, w=None):
    """Text centred on a row of height h, as TextAnchor.MiddleLeft puts it."""
    box = d.textbbox((0, 0), "Ag", font=f)
    text(x, y + (h - (box[3] - box[1])) / 2 - box[1], s, f, c, w)


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


SKINS = [(196, 160, 128, 255), (150, 110, 80, 255), (226, 196, 170, 255), (120, 84, 60, 255), (205, 170, 140, 255)]
HAIRS = [(70, 52, 40, 255), (30, 26, 24, 255), (170, 120, 60, 255), (90, 90, 90, 255), (120, 40, 30, 255)]


def face(x, y, s, ring_c, who=0, back=(52, 58, 64, 255)):
    """A stand-in for a portrait (UiKit.Portrait): a disc of the ground, a head and shoulders, ringed in its colour."""
    cx, cy, r = x + s / 2, y + s / 2, s / 2
    skin_, hair, coat = SKINS[who % 5], HAIRS[who % 5], (90, 110, 140, 255)
    disc(cx, cy, r, alpha(ring_c, 0.9))
    disc(cx, cy, r - 1.5, back)
    hr = s * 0.2
    d.pieslice([cx - s * 0.34, cy + s * 0.12, cx + s * 0.34, cy + s * 0.75], 180, 360, fill=coat)
    disc(cx, cy - s * 0.06, hr, skin_)
    d.pieslice([cx - hr - 1, cy - s * 0.06 - hr - 1, cx + hr + 1, cy - s * 0.06 + hr * 0.6], 180, 360, fill=hair)


def letter_icon(x, y, s, color):
    """A stand-in for the game's letter (LetterDef.Icon, the envelope of the letter stack)."""
    d.rounded_rectangle([x + 1, y + s * 0.2, x + s - 1, y + s * 0.82], radius=2, fill=color)
    d.line([x + 2, y + s * 0.24, x + s / 2, y + s * 0.56, x + s - 2, y + s * 0.24], fill=alpha((40, 30, 20, 255), 0.7), width=1)


def colonist_bar_icon(x, y, s):
    """A stand-in for the game's show-the-colonist-bar button (TexButton.ShowColonistBar): three small framed heads in a row."""
    w = s / 3
    for i in range(3):
        bx = x + i * w
        d.rectangle([bx + 0.5, y + s * 0.25, bx + w - 1, y + s * 0.8], outline=INK, width=1)
        disc(bx + w / 2, y + s * 0.47, w * 0.22, INK)


def factions_icon(x, y, s):
    """A stand-in for the factions tab's icon (MainButtonDefOf.Factions.Icon): a banner on its pole."""
    d.line([x + s * 0.2, y + s * 0.1, x + s * 0.2, y + s * 0.95], fill=INK, width=2)
    d.polygon([(x + s * 0.24, y + s * 0.12), (x + s * 0.9, y + s * 0.25), (x + s * 0.24, y + s * 0.55)], fill=INK)


def checkbox(x, y, s, on):
    """The game's checkbox."""
    rbox(x, y, s, s, (30, 32, 34, 255), alpha(INK, 0.5), 2)
    if on:
        d.line([x + s * 0.2, y + s * 0.52, x + s * 0.42, y + s * 0.74, x + s * 0.82, y + s * 0.26], fill=(120, 200, 110, 255), width=3)


def zebra(x, y, w, h, i):
    if i % 2 == 1:
        d.rectangle([x, y, x + w, y + h - 1], fill=alpha(INK, 0.03))


# ---------------------------------------------------------------- the panels in Rimfolk's own look (Hud/Look)

def card(x, y, w, h, title, title_glyph):
    """A panel's card: the map under it, the rounded card in the look's panel colour, its icon and name in the title row."""
    rbox(x, y, w, h, alpha(PANEL, 0.94), alpha(EDGE, 0.9), 8)
    glyph(title_glyph, x + 10, y + 9, 16 * S * 0.8, HEAD)
    text(x + 12 + 16 * S * 0.8 + 6, y + 8, title, SMALL_B, HEAD)
    d.line([x + 8, y + 34, x + w - 8, y + 34], fill=alpha(EDGE, 0.8), width=1)
    return y + 40


def stripe(x, y, h, c, w):
    """HudLook.Stripe: the row's level as a stripe at its left and a faint wash across the row."""
    d.rectangle([x, y + 2, x + 2, y + h - 3], fill=c)
    d.rectangle([x + 3, y + 1, x + w - 1, y + h - 2], fill=alpha(c, 0.08))


def map_ground(x, y, w, h):
    """The map behind the panels: a dull ground, so the cards read as floating over the game."""
    rbox(x, y, w, h, MAP, None, 8)
    for i in range(0, int(w), 46):
        d.line([x + i, y, x + i + 24, y + h], fill=alpha((0, 0, 0, 255), 0.05), width=10)


# ---------------------------------------------------------------- the frame of each pair

BADGE = 26  # the room at the top of each panel for its Before or After


def section(y, title, note):
    text(GAP, y, title, MEDIUM, HEAD)
    text(GAP + tw(title, MEDIUM) + 12, y + 5, note, SMALL, DIM)
    return y + 30 + BADGE


def panels(y, h):
    """The pair's two panels, each with its Before or After at its top left; what they hold starts at y."""
    for i, label in enumerate(("Before", "After")):
        x = GAP + i * (COL + GAP)
        rbox(x, y - BADGE, COL, h + BADGE, PANEL, EDGE, 8)
        bw = tw(label, TINY) + 20
        rbox(x + 14, y - BADGE + 8, bw, 18, alpha(GOLD if i else FAINT, 0.15), alpha(GOLD if i else FAINT, 0.5), 9)
        text(x + 14 + 10, y - BADGE + 10, label, TINY, GOLD if i else FAINT)
    return GAP + 14, GAP * 2 + COL + 14


def note(x, y, s, w=COL - 28):
    """The grey note under an after panel, wrapped."""
    words, line = s.split(" "), ""
    for wd in words:
        if tw(line + " " + wd, TINY) > w and line:
            text(x, y, line, TINY, DIM)
            y += 15
            line = wd
        else:
            line = (line + " " + wd).strip()
    text(x, y, line, TINY, DIM)
    return y + 15


y = 20
text(GAP, y, "The on-screen panels, the inspect tabs and the settings, reviewed for looks", BIG, HEAD)
y += 30
text(GAP, y, "The game's own pictures beside what they name: food and medicine by what the colony holds, marks by the colonist bar's, people by their faces,",
     SMALL, DIM)
y += 18
text(GAP, y, "peoples and towns by their icons, settings by what they are about. Each pair: before the review, then after it. The panels are drawn at 1.4 times their size.",
     SMALL, DIM)
y += 34

PW = int(260 * S)  # a panel's width
ROW = int(22 * S)
ICON = int(16 * S)

# ================================================================ 1. Colony vitals

y = section(y, K("CC_Pnl_Name_vitals"), "food and medicine by the meal and the medicine the colony holds most of")
vitals = [
    # (before glyph, after picture, words, value, level colour or None)
    ("CatFood", lambda x, yy, s: thing("simple meal", x, yy, s), K("CC_Pnl_Food"), K("CC_Pnl_DaysValue", 12), None),
    ("CatHealth", lambda x, yy, s: thing("herbal medicine", x, yy, s), K("CC_Pnl_Medicine"), "3", SOON),
    ("Power", None, K("CC_Pnl_Power"), "+420 W", None),
    ("Temperature", None, K("CC_Pnl_Outside"), "14 °C", None),
    ("Raid", None, K("CC_Pnl_Raid"), K("CC_Pnl_DaysValue", 23), None),
]
H1 = 14 + 40 + ROW * len(vitals) + 14 + 46
bx, ax = panels(y, H1)
for x0, after in ((bx, False), (ax, True)):
    map_ground(x0, y + 10, COL - 28, 40 + ROW * len(vitals) + 22)
    cx, cy = x0 + 14, y + 20
    yy = card(cx, cy, PW, 40 + ROW * len(vitals) + 4, K("CC_Pnl_Name_vitals"), "Vitals")
    for i, (g, pic, words, value, lc) in enumerate(vitals):
        if lc:
            stripe(cx + 4, yy, ROW, lc, PW - 8)
        ix = cx + 12
        iy = yy + (ROW - ICON) / 2
        if after and pic:
            pic(ix, iy, ICON)
        else:
            glyph(g, ix, iy, ICON, lc or FAINT)
        mid(ix + ICON + 8, yy, ROW, words, H_MAIN, INK)
        vw = tw(value, H_MAIN)
        mid(cx + PW - 14 - vw, yy, ROW, value, H_MAIN, lc or INK)
        yy += ROW
    if after:
        note(x0 + 4, y + H1 - 40, "The meal and the medicine the colony holds most of, in their own colours, looked at again every ten seconds; "
                                  "power, the weather and the last raid keep Rimfolk's glyphs, as the game has no picture for them as such.")
y += H1 + 26

# ================================================================ 2. Work and idle

y = section(y, K("CC_Pnl_Name_work"), "each mark led by the colonist bar's own mark or the draft command")
work = [
    # (name, who, doing, mark, colour, picture key, food, rest, recreation)
    ("Mara", 0, "Standing around", K("CC_Pnl_W_IdleFor", 2), SOON, "colonist bar idle", 0.7, 0.5, 0.3),
    ("Ivo", 1, "Waiting for orders", K("CC_Pnl_W_Drafted"), GOLD, "draft", 0.6, 0.8, 0.6),
    ("Edda", 2, "Wandering, sad", K("CC_Pnl_W_Break"), DANGER, "colonist bar break", 0.5, 0.4, 0.1),
    ("Tomas", 3, "Lying in a hospital bed", K("CC_Pnl_W_Down"), SOON, "colonist bar medical rest", 0.4, 0.3, 0.5),
    ("Rowan", 4, "Resting", K("CC_Pnl_Look_DayOff"), COOL, None, 0.8, 0.6, 0.9),
]
H2 = 14 + 40 + ROW * len(work) + 14 + 46
bx, ax = panels(y, H2)
for x0, after in ((bx, False), (ax, True)):
    map_ground(x0, y + 10, COL - 28, 40 + ROW * len(work) + 22)
    cx, cy = x0 + 14, y + 20
    yy = card(cx, cy, PW, 40 + ROW * len(work) + 4, K("CC_Pnl_Name_work"), "Priorities")
    for i, (name, who, doing, mark, mc, pic, fo, re_, jo) in enumerate(work):
        if mc in (DANGER,):
            stripe(cx + 4, yy, ROW, mc, PW - 8)
        x = cx + 12
        # The three needs, one over the other, at the right.
        nx = cx + PW - 12 - 22
        for k, v in enumerate((fo, re_, jo)):
            by = yy + 6 + k * 6
            d.rectangle([nx, by, nx + 22, by + 3], fill=alpha(INK, 0.12))
            d.rectangle([nx, by, nx + 22 * v, by + 3], fill=DANGER if v < 0.2 else alpha(INK, 0.6))
        right = nx - 6
        # The mark as a chip in its colour, its word in ink; after, the game's picture at its start.
        ch = min(ROW - 4, 15 * S)
        ic = round(ch * MARK_SHARE) if (after and pic) else 0
        lead = ic + MARK_GAP * S if ic else 0
        mw = tw(mark, H_TINY) + 8 * S + lead
        chip_x = right - mw
        chip_y = yy + (ROW - ch) / 2
        rbox(chip_x, chip_y, mw, ch, alpha(mc, 0.24), None, 4)
        if ic:
            thing(pic, chip_x + 3 * S, chip_y + (ch - ic) / 2, ic)
        mid(chip_x + lead + (mw - lead - tw(mark, H_TINY)) / 2, chip_y, ch, mark, H_TINY, INK)
        right = chip_x - 4 * S
        mid(x, yy, ROW, name, H_MAIN, LINK)
        nwid = min(66 * S, tw(name, H_MAIN) + 4)
        mid(x + nwid + 4 * S, yy, ROW, doing, H_TINY, SOON if mc == SOON and i == 0 else FAINT, right - (x + nwid + 4 * S) - 2)
        yy += ROW
    if after:
        note(x0 + 4, y + H2 - 40, "Idle, a break and a hospital bed by the colonist bar's own marks, drafted by the draft command, all in their own "
                                  "colours; down outside a medical bed and a day off keep the word alone.")
y += H2 + 26

# ================================================================ 3. Following

y = section(y, K("CC_Pnl_Name_following"), "each line by what it follows: a face, a people's icon, a town's world icon")
follow = [
    # (before glyph, before colour, after kind, words)
    ("Pin", HEAD, ("face", 2), K("CC_Pnl_FollowLine", NAME="Edda", NEWS="wants a bedroom of her own")),
    ("Pin", HEAD, ("face", 4), K("CC_Pnl_FollowLine", NAME="Bram the trader", NEWS="thinks well of the colony")),
    ("People", HEAD, ("people", "road league"), K("CC_Pnl_FollowLine", NAME="The road league", NEWS="sent a caravan")),
    ("World", HEAD, ("town", "road league"), K("CC_Pnl_FollowLine", NAME="Ashford", NEWS="doing well")),
    ("Promise", HEAD, None, K("CC_Pnl_FollowLine", NAME="Promise to Ivo", NEWS="kept so far")),
    ("Wishes", GOLD, None, "Edda: a meal with friends"),
]
H3 = 14 + 40 + ROW * len(follow) + 14 + 46
bx, ax = panels(y, H3)
for x0, after in ((bx, False), (ax, True)):
    map_ground(x0, y + 10, COL - 28, 40 + ROW * len(follow) + 22)
    cx, cy = x0 + 14, y + 20
    yy = card(cx, cy, PW, 40 + ROW * len(follow) + 4, K("CC_Pnl_Name_following"), "Pin")
    for i, (g, gc, kind, words) in enumerate(follow):
        ix = cx + 12
        iy = yy + (ROW - ICON) / 2
        if after and kind:
            k, who = kind
            if k == "face":
                fs = min(ROW - 2, ICON * FACE_SCALE)
                face(ix + (ICON - fs) / 2, yy + (ROW - fs) / 2, fs, alpha(INK, 0.3), who)
            elif k == "people":
                people_icon(who, ix, iy, ICON)
            else:
                people_icon(who, ix, iy, ICON, town=True)
        else:
            glyph(g, ix, iy, ICON, gc)
        mid(ix + ICON + 8, yy, ROW, words, H_MAIN, GOLD if g == "Wishes" else INK, PW - ICON - 34)
        yy += ROW
    if after:
        note(x0 + 4, y + H3 - 40, "A colonist or a person the game still has by their face, a people by its icon in its colour, a town by its icon "
                                  "on the world map; a promise and a pinned wish keep Rimfolk's glyphs.")
y += H3 + 26

# ================================================================ 4. The mood board and the hover card

y = section(y, K("CC_Pnl_Name_moods") + " and " + K("CC_Pnl_Name_hover").lower(), "a break by the colonist bar's mark, bleeding by the drop of blood")
H4 = 14 + 40 + 2 * 34 * 1.2 + 16 + 40 + 120 + 14 + 40
H4 = int(H4)
for_rows = [("Edda", 2, 0.18, False), ("Ivo", 1, 0.08, True)]
bx, ax = panels(y, H4)
for x0, after in ((bx, False), (ax, True)):
    map_ground(x0, y + 10, COL - 28, H4 - 60)
    # The mood board: two rows, each a face, the name, the mood bar and the marks at the end.
    cx, cy = x0 + 14, y + 20
    rh = int(34 * 1.2)
    yy = card(cx, cy, PW, 40 + rh * 2 + 6, K("CC_Pnl_Name_moods"), "Moods")
    for i, (name, who, mood, aggro) in enumerate(for_rows):
        stripe(cx + 4, yy, rh, DANGER, PW - 8)
        fs = rh - 8
        face(cx + 12, yy + 4, fs, DANGER, who)
        nx = cx + 12 + fs + 8
        text(nx, yy + 3, name, H_MAIN, LINK)
        bw = PW - (nx - cx) - 60
        d.rectangle([nx, yy + rh - 13, nx + bw, yy + rh - 6], fill=(40, 42, 44, 255))
        d.rectangle([nx, yy + rh - 13, nx + bw * mood, yy + rh - 6], fill=DANGER)
        for t in (0.35, 0.2, 0.05):
            d.line([nx + bw * t, yy + rh - 15, nx + bw * t, yy + rh - 4], fill=alpha(INK, 0.5), width=1)
        mx = cx + PW - 12 - 22
        if after:
            thing("colonist bar break aggro" if aggro else "colonist bar break", mx, yy + (rh - 22) / 2, 22)
        else:
            glyph("Warning", mx, yy + (rh - 22) / 2, 22, DANGER)
        yy += rh
    # The hover card: a face, the name, and what matters most, each with its icon.
    hy = cy + 40 + rh * 2 + 6 + 14
    hw = PW
    rbox(cx, hy, hw, 132, alpha(PANEL, 0.96), alpha(EDGE, 0.9), 8)
    face(cx + 10, hy + 8, 36, DANGER, 3)
    text(cx + 54, hy + 10, "Tomas", H_MAIN, LINK)
    text(cx + 54, hy + 32, "Mood 21%", H_TINY, DANGER)
    concerns = [("CatHealth", "bleeding", K("CC_Pnl_C_BleedingDeath", "6 hours")),
                ("Warning", "colonist bar break", K("CC_Pnl_C_InBreak", "sad wandering"))]
    cyy = hy + 58
    for g, pic, words in concerns:
        stripe(cx + 4, cyy, ROW + 4, DANGER, hw - 8)
        if after:
            thing(pic, cx + 12, cyy + (ROW + 4 - ICON) / 2, ICON)
        else:
            glyph(g, cx + 12, cyy + (ROW + 4 - ICON) / 2, ICON, DANGER)
        mid(cx + 12 + ICON + 8, cyy, ROW + 4, words, H_TINY, INK, hw - ICON - 34)
        cyy += ROW + 6
    if after:
        note(x0 + 4, y + H4 - 40, "A break by the colonist bar's own mark for it (the red one for a break that hurts), bleeding by the Health tab's drop "
                                  "of blood, both in their own colours; the rest keep Rimfolk's glyphs.")
y += H4 + 26

# ================================================================ 5. The edit bar and a panel's options

y = section(y, "Arranging the panels", "each panel by the icon on its card, on the edit bar and in its options")
bar_panels = [("moods", "Moods", True), ("vitals", "Vitals", True), ("work", "Priorities", True), ("health", "CatHealth", False),
              ("inventory", "Stock", False), ("following", "Pin", True), ("council", "Council", False), ("trend", "Trend", False)]
H5 = 14 + 30 * 3 + 20 + 120 + 40
bx, ax = panels(y, H5)
for x0, after in ((bx, False), (ax, True)):
    # The edit bar: each panel's switch with its name and its box, the icon before them after the review.
    rw = COL - 28
    rbox(x0, y + 10, rw, 30 * 3 + 12, (30, 32, 34, 255), alpha(INK, 0.2), 4)
    x, yy = x0 + 8, y + 18
    for pid, g, on in bar_panels:
        label = K("CC_Pnl_Name_" + pid)
        iw = 20 if after else 0
        w = tw(label, SMALL) + 32 + iw
        if x > x0 + 8 and x + w > x0 + rw - 8:
            x = x0 + 8
            yy += 30
        if after:
            glyph(g, x, yy + 4, 16, GOLD if on else FAINT)
        text(x + iw, yy + 3, label, SMALL, INK)
        checkbox(x + w - 24, yy + 1, 22, on)
        x += w + 12
    # A panel's options, in Rimfolk's frame: the title bar with its icon.
    oy = y + 10 + 30 * 3 + 12 + 14
    rbox(x0, oy, 330, 110, RAISED, EDGE, 8)
    d.rounded_rectangle([x0, oy, x0 + 329, oy + 30], radius=8, fill=alpha(INK, 0.05))
    if after:
        glyph("Vitals", x0 + 10, oy + 7, 16, HEAD)
    else:
        glyph("Pin", x0 + 10, oy + 7, 16, HEAD)
    text(x0 + 32, oy + 6, K("CC_Pnl_OptionsTitle", K("CC_Pnl_Name_vitals")), SMALL_B, HEAD)
    for k, (part, on) in enumerate(((K("CC_Pnl_Food"), True), (K("CC_Pnl_Medicine"), True), (K("CC_Pnl_Power"), False))):
        checkbox(x0 + 12, oy + 40 + k * 22, 18, on)
        text(x0 + 38, oy + 40 + k * 22, part, SMALL, INK)
    if after:
        note(x0 + 344, oy + 4, "The edit bar's switches each by the panel's own icon, gold when it is on; the options window names its panel by the "
                               "same icon in its title bar.", rw - 344)
y += H5 + 26

# ================================================================ 6. The settings' section headings

y = section(y, "Settings", "each section's heading with its picture: the game's own where it is about a game thing")
heads = [
    ("CC_SetSec_Weapons", ("thing", "draft")), ("CC_SetSec_Apparel", ("thing", "duster")), ("CC_SetSec_Items", ("thing", "components")),
    ("CC_SetSec_TradeScreen", ("thing", "silver")), ("CC_SetSec_BuildMenu", ("thing", "wall")), ("CC_SetSec_Stores", ("thing", "shelf")),
    ("CC_SetSec_Hauling", ("thing", "haul")), ("CC_SetSec_Journeys", ("thing", "form caravan")), ("CC_SetSec_Wild", ("thing", "muffalo")),
    ("CC_Settings_AilmentsHeader", ("thing", "herbal medicine")), ("CC_SetSec_Hurts", ("thing", "bleeding")), ("CC_SetSec_ColonistBar", ("bar", None)),
    ("CC_SetSec_Peoples", ("factions", None)), ("CC_SetSec_Neighbours", ("letter", None)),
    ("CC_SetSec_Pace", ("glyph", "Week")), ("CC_SetSec_Lives", ("glyph", "LifeGoal")), ("CC_SetSec_Moods", ("glyph", "Moods")),
    ("CC_SetSec_Gods", ("glyph", "Journal")), ("CC_SetSec_Weather", ("glyph", "Weather")), ("CC_SetSec_Gods", None),
]
heads = heads[:-1]
per_col = (len(heads) + 1) // 2
HR = 30
H6 = 14 + per_col * HR + 14 + 46
bx, ax = panels(y, H6)
for x0, after in ((bx, False), (ax, True)):
    cw = (COL - 28 - 20) / 2
    for i, (key, pic) in enumerate(heads):
        col, row = divmod(i, per_col)
        hx, hy = x0 + col * (cw + 20), y + 12 + row * HR
        tx = hx
        if after and pic:
            kind, name = pic
            # The game's own picture fills the room (UiKitHudTabsMath.SectionPictureBox); a glyph keeps the headings' size in its middle.
            s_ = SECTION_BOX if kind != "glyph" else ICON_DENSE
            o = (SECTION_BOX - s_) / 2
            iy = hy + 2 + o
            hx_ = hx + o
            if kind == "thing":
                thing(name, hx_, iy, s_)
            elif kind == "glyph":
                glyph(name, hx_, iy, s_, HEAD)
            elif kind == "bar":
                colonist_bar_icon(hx_, iy, s_)
            elif kind == "factions":
                factions_icon(hx_, iy, s_)
            else:
                letter_icon(hx_, iy, s_, INK)
            tx += SECTION_BOX + 6
        label = K(key).rstrip(": ")
        text(tx, hy + 3, label, SMALL, HEAD)
        d.line([hx, hy + 22, hx + cw, hy + 22], fill=alpha(INK, 0.15), width=1)
    if after:
        note(x0 + 4, y + H6 - 40, "Weapons to the neighbours' letters by the game's own pictures (the colonist bar button, the factions tab and the letter "
                                  "are stand-ins here); the colony's pace, lives, moods, the gods and the weather by Rimfolk's glyphs for its own ideas.")
y += H6 + 26

# ================================================================ 7. The Mood tab's head

y = section(y, "Mood tab", "headed by the face, ringed in the colour of the mood, as the Story and Culture tabs are")
H7 = 14 + 70 + 14 + 30
bx, ax = panels(y, H7)
for x0, after in ((bx, False), (ax, True)):
    rw = 480
    rbox(x0, y + 10, rw, 76, RAISED, EDGE, 6)
    hx, hy = x0 + 10, y + 20
    bad = DANGER
    if after:
        face(hx, hy + 1, 28, bad, 2)
        tx = hx + 28 + 6
    else:
        glyph("Moods", hx, hy + 4, 22, bad)
        tx = hx + 30
    text(tx, hy + 2, K("CC_Mood_Title", "Edda"), MEDIUM, INK)
    # The view switch at the right and the mood bar under the head.
    rbox(x0 + rw - 74, hy + 3, 60, 22, PANEL, EDGE, 6)
    glyph("ModeList", x0 + rw - 70, hy + 6, 16, INK)
    glyph("Table", x0 + rw - 44, hy + 6, 16, FAINT)
    by = hy + 34
    d.rectangle([hx, by, hx + rw - 20, by + 16], fill=(40, 42, 44, 255))
    d.rectangle([hx, by, hx + (rw - 20) * 0.18, by + 16], fill=bad)
    for t in (0.35, 0.2, 0.05):
        d.line([hx + (rw - 20) * t, by - 2, hx + (rw - 20) * t, by + 18], fill=alpha(INK, 0.55), width=1)
    if after:
        note(x0 + 4, y + H7 - 30, "Whose mood it is at a glance, the same way the Story and Culture tabs head their pages.")
y += H7 + 26

text(GAP, y, "Sample data, drawn from the code's layout and words; the portraits and three of the settings' pictures are stand-ins here, the other "
             "pictures the game's and Rimfolk's own.", TINY, DIM)
y += 24

img = img.crop((0, 0, W, y))
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT), img.size)
