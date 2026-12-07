#!/usr/bin/env python3
"""
A design preview of a god's place's window (Source/ColonyCouncil/Gods/Worship/GodPlaceWindow.cs, Dialog_GodPlace; the
player, 6 December 2026), drawn with Pillow in Rimfolk's own look: on the left a stone altar not yet given (the gods the
colony knows, those it may be given first, the rest greyed with why not; for the god chosen its keeper by portrait, the
founding gift by its own icon and its worth as a silver chip, its rite's hour and what is done, what the place does near
it and whether the spot suits it; "Give it" at the foot), on the right a god's place long kept (its god in its colours,
pills for how it is kept and holy, its story, its keeper, the way to take it from its god, and the other gods below).
Both are laid out whole, as if scrolled through, at 1.2 times their size so they can be read here.

The palette is read from UI/SkinMath.cs, the gods' colours from Defs/GodDefs/Rimfolk_Gods.xml, the words from the English
language files (Rimfolk_GodPlaces.xml, Rimfolk_Worship.xml) and Rimfolk's glyphs from Textures/ColonyCouncil/Icons, so the
preview follows them. It is not the game's own rendering: the game's icons (steel, silver) come from the RimWorld wiki
through Tools/preview_icons.py and are plain swatches without it; the portraits are face discs with initials, and the
fonts and wrapping are close, not exact.

The sample (invented, to show the parts): the colony's Mara, Edda, Ivo and Tomas; a stone altar by the smithy, and the
colony's place of Hollin under the old oak, kept two seasons, where a prayer was answered.

    python3 Tools/godplace_preview.py       # writes docs/godplace-preview.png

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
OUT = os.path.join(ROOT, "docs", "godplace-preview.png")

S = 1.2  # the preview's scale

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(name):
    h = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin).group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE, ACCENT_INK = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge", "AccentInk"))
COOL, SOON, DONE, DANGER = (hexconst(n) for n in ("Cool", "Soon", "Done", "Danger"))

gods_xml = open(os.path.join(ROOT, "Defs", "GodDefs", "Rimfolk_Gods.xml"), encoding="utf-8").read()


def god_colours(key):
    """A god's two colours from its def (GodDef.color, color2)."""
    block = gods_xml[gods_xml.index("<key>" + key + "</key>"):]
    out = []
    for tag in ("color", "color2"):
        r, g, b = (float(v) for v in re.search(r"<" + tag + r">\(([^)]*)\)</" + tag + ">", block).group(1).split(","))
        out.append((int(r * 255), int(g * 255), int(b * 255), 255))
    return out


WORDS = {}
for f in ("Rimfolk_GodPlaces.xml", "Rimfolk_Worship.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = (e.text or "").replace("\\n", "\n")


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def cap(s):
    return s[:1].upper() + s[1:]


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def mix(c, w, t):
    return tuple(int(c[i] + (w[i] - c[i]) * t) for i in range(3)) + (255,)


def font(px, bold=False):
    px = int(round(px * S))
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, px)
    return ImageFont.load_default(size=px)


TINY, SMALL, MEDIUM, BOLD = font(11), font(14), font(19), font(14, True)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 24, BOLD: 18}

WIN_W, WIN_H, GAP, BAR = 560, 880, 28, 30
img = Image.new("RGB", (int((WIN_W * 2 + GAP * 3) * S), int((WIN_H + GAP * 2) * S)), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")


def L(v):
    return int(round(v * S))


def tw(s, f):
    return d.textlength(s, font=f) / S


def text(x, y, s, f=SMALL, c=INK, w=None, right=False, center=False):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    if right and w is not None:
        x = x + w - tw(s, f)
    if center and w is not None:
        x = x + (w - tw(s, f)) / 2
    d.text((L(x), L(y)), s, font=f, fill=c)


def wrap(s, f, width):
    lines = []
    for para in s.split("\n"):
        cur = ""
        for word in para.split(" "):
            t = (cur + " " + word).strip()
            if cur and tw(t, f) > width:
                lines.append(cur)
                cur = word
            else:
                cur = t
        lines.append(cur)
    return lines


def para(x, y, w, s, c=INK, f=TINY):
    """UiKit.Paragraph: wrapped words; returns the height used."""
    lines = wrap(s, f, w)
    for i, ln in enumerate(lines):
        text(x, y + i * LINE[f], ln, f, c)
    return len(lines) * LINE[f]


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


def thing(key, x, y, s, swatch=(150, 150, 160, 255)):
    """The game's icon for a thing (Widgets.DefIcon), else a plain swatch."""
    im = game_icon(key, L(s))
    if im is None:
        rbox(x + 2, y + 2, s - 4, s - 4, swatch, None, 3)
        return
    img.paste(im, (L(x), L(y)), im)


def pill(x, y, label, color, glyph_name=None):
    """A state chip (UiKit.Pill): a frame, its icon or a dot in its colour, the word in ink. Returns its width."""
    w = tw(label, TINY) + 12 + (14 if glyph_name else 10)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if glyph_name:
        glyph(glyph_name, tx - 1, y + 3, 12, color)
        tx += 14
    else:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 2, label, TINY, INK)
    return w


def god_disc(x, y, size, colours, a=1.0):
    """Dialog_GodPlace.Disc: the god's colours as a disc in a ring."""
    c1, c2 = colours
    disc(x + size / 2, y + size / 2, size / 2, alpha(EDGE, a))
    disc(x + size / 2, y + size / 2, size / 2 - 3, alpha(c1, a))
    disc(x + size / 2, y + size / 2, size * 0.14, alpha(c2, a * 0.9))


def face(x, y, size, name, ring_c, a=1.0):
    """A portrait (UiKit.Portrait) as a face disc with an initial, its ring in the given colour."""
    tones = {"M": (196, 150, 120), "E": (226, 190, 160), "I": (150, 110, 84), "T": (208, 170, 140), "R": (180, 136, 104)}
    t = tones.get(name[0], (190, 150, 120))
    disc(x + size / 2, y + size / 2, size / 2, alpha((60, 66, 72, 255), a))
    disc(x + size / 2, y + size / 2 + 2, size / 2 - 5, alpha(t + (255,), a))
    ring(x + size / 2, y + size / 2, size / 2 - 1, alpha(ring_c, a), 2)
    text(x, y + size / 2 - 9, name[0], BOLD, alpha((40, 34, 30, 255), a), w=size, center=True)


def heading(x, y, w, s):
    text(x, y, s, SMALL, HEAD)
    d.rectangle([L(x), L(y + 23), L(x + w), L(y + 24) - 1], fill=EDGE)
    return y + 28


def label(x, y, s):
    text(x, y, s, TINY, FAINT)
    return y + 20


def button(x, y, w, h, s, accent=False, grey=False):
    rbox(x, y, w, h, GOLD if accent and not grey else RAISED, None if accent and not grey else EDGE, 5)
    text(x, y + (h - 18) / 2, s, SMALL, ACCENT_INK if accent and not grey else (DIM if grey else INK), w=w, center=True)


def frame(x0, y0, title):
    """Rimfolk's window frame: the title bar with the place's icon and the close cross, the body under it."""
    rbox(x0, y0, WIN_W, WIN_H, GROUND, EDGE, 8)
    rbox(x0 + 1, y0 + 1, WIN_W - 2, BAR, PANEL, None, 8)
    d.rectangle([L(x0 + 1), L(y0 + BAR - 6), L(x0 + WIN_W - 1), L(y0 + BAR)], fill=PANEL)
    d.rectangle([L(x0), L(y0 + BAR), L(x0 + WIN_W), L(y0 + BAR + 1) - 1], fill=EDGE)
    rbox(x0 + 10, y0 + 7, 16, 16, (150, 146, 140, 255), None, 3)  # the altar's own icon (its def's uiIcon), a stand-in
    text(x0 + 32, y0 + 6, title, SMALL, HEAD)
    d.line([L(x0 + WIN_W - 22), L(y0 + 10), L(x0 + WIN_W - 12), L(y0 + 20)], fill=FAINT, width=L(1.5))
    d.line([L(x0 + WIN_W - 22), L(y0 + 20), L(x0 + WIN_W - 12), L(y0 + 10)], fill=FAINT, width=L(1.5))


def god_row(x, y, w, name, colours, line, open_, on=False, why=None):
    """Dialog_GodPlace.GodRow: a card with the god's disc, its name in its colour, a pill and a line."""
    lines = wrap(line, TINY, w - 160)
    h = max(46, 26 + len(lines) * LINE[TINY] + 6)
    rbox(x, y, w, h, RAISED if not on else mix(RAISED, GOLD, 0.08), GOLD if on else EDGE, 6)
    if on:
        d.rectangle([L(x + 1), L(y + 3), L(x + 3), L(y + h - 3)], fill=GOLD)
    god_disc(x + 10, y + 10, 26, colours, 1.0 if open_ else 0.5)
    name_c = mix(colours[0], (255, 255, 255), 0.25)
    text(x + 46, y + 5, name, SMALL, name_c if open_ else alpha(name_c, 0.6))
    for i, ln in enumerate(lines):
        text(x + 46, y + 25 + i * LINE[TINY], ln, TINY, FAINT if open_ else DIM)
    p = K("CC_GP_Win_Pill_Open" if open_ else "CC_GP_Win_Pill_Not")
    pw = tw(p, TINY) + 22
    pill(x + w - pw - 8, y + 6, p, DONE if open_ else SOON)
    return y + h + 6


def portraits(x, y, people, picked, god):
    for i, (n, why) in enumerate(people):
        px = x + i * 56
        on = n == picked
        a = 1.0 if why is None else 0.4
        face(px, y, 40, n, GOLD if on else (FAINT if why is None else DIM), a)
        text(px - 8, y + 41, n, TINY, GOLD if on else (INK if why is None else DIM), w=56, center=True)
    return y + 64


# ================================================================ left: a stone altar, not yet given

SMOULDER, MOREL, HOLLIN, CIRRUS, UNDERTOW = (god_colours(k) for k in ("Smoulder", "Morel", "Hollin", "Cirrus", "Undertow"))
x0, y0 = GAP, GAP
frame(x0, y0, K("CC_GP_Win_Title", PLACE="Stone altar"))
x, w = x0 + 16, WIN_W - 32 - 16
y = y0 + BAR + 10
y += para(x, y, w, K("CC_GP_Win_Intro", PLACE="stone altar"), FAINT) + 10
y = heading(x, y, w, K("CC_GP_Win_Gods"))
y += para(x, y, w, K("CC_GP_Win_GodsLine"), FAINT) + 6
y = god_row(x, y, w, "Smoulder", SMOULDER, K("CC_GP_Win_RowOpen", HOUR=K("CC_GP_WayHour_Tool")), True, on=True)
y = god_row(x, y, w, "Morel", MOREL, K("CC_GP_Win_RowOpen", HOUR=K("CC_GP_WayHour_Silence")), True)
y = god_row(x, y, w, "Hollin", HOLLIN, cap(K("CC_GP_Why_TempleOnly", GOD="Hollin")) + ".", False)
y = god_row(x, y, w, "Cirrus", CIRRUS, cap(K("CC_GP_Why_Unknown", GOD="Cirrus")) + ".", False)
y += 4
y = heading(x, y, w, K("CC_GP_Win_Chosen", GOD="Smoulder"))
y = label(x, y, K("CC_GP_Win_Keeper"))
y = portraits(x, y, [("Mara", None), ("Edda", None), ("Ivo", "keeps"), ("Tomas", "rival")], "Mara", "Smoulder")
# The tooltip on a greyed portrait, shown as it would be on hover.
tip = K("CC_GP_Keeper_Rival", PAWN="Tomas", OTHER="Undertow", GOD="Smoulder")
tip_w = tw(tip, TINY) + 14
rbox(x + 3 * 56 + 30, y - 44, tip_w, 22, (16, 17, 19, 245), EDGE, 4)
text(x + 3 * 56 + 37, y - 40, tip, TINY, INK)
y = label(x, y, K("CC_GP_Win_Gift"))
thing("steel", x, y, 28)
gift = "Steel x75"
text(x + 33, y + 4, gift, SMALL, INK)
sx = x + 33 + tw(gift, SMALL) + 14
rbox(sx, y + 2, 120, 24, RAISED, EDGE, 6)
thing("silver", sx + 4, y + 4, 20, (190, 190, 196, 255))
text(sx + 28, y + 5, "142", SMALL, INK)
text(sx + 28 + tw("142", SMALL) + 5, y + 7, K("CC_GP_Win_GiftWorth"), TINY, FAINT)
y += 32
y += para(x, y, w, K("CC_GP_Win_GiftLine", PAWN="Mara", GOD="Smoulder", KINDS="metal, something well made or a weapon"), FAINT) + 6
y = label(x, y, K("CC_GP_Win_Rite"))
hw = pill(x, y + 1, K("CC_GP_WayHour_Tool"), COOL, "Week")
y += para(x + hw + 8, y + 2, w - hw - 8, cap(K("CC_GP_WayDo_Tool")) + ".", INK) + 8
y = label(x, y, K("CC_GP_Win_Near"))
y += para(x, y, w, K("CC_GP_Card_Near_Craft", GOD="Smoulder"), INK) + 6
y = label(x, y, K("CC_GP_Win_Spot"))
y += para(x, y, w, K("CC_Wsh_Inspect_Fits", WHERE=K("CC_Wsh_Fit_Craft")), DONE) + 6
fy = y0 + WIN_H - 44
button(x0 + 16, fy, 140, 30, "Close")
button(x0 + WIN_W - 16 - 240, fy, 240, 30, K("CC_GP_Win_Give", GOD="Smoulder"), accent=True)

# ================================================================ right: Hollin's place, long kept and holy

x0 = GAP * 2 + WIN_W
frame(x0, y0, K("CC_GP_Win_Title", PLACE="Oak shrine"))
x = x0 + 16
y = y0 + BAR + 10
y += para(x, y, w, K("CC_GP_Win_Intro", PLACE="oak shrine"), FAINT) + 10
y = heading(x, y, w, K("CC_GP_Win_Now"))
god_disc(x, y + 2, 24, HOLLIN)
text(x + 32, y + 1, "Hollin", MEDIUM, mix(HOLLIN[0], (255, 255, 255), 0.25))
px = x + w
for lbl, c in ((K("CC_GP_Care_LongKept"), GOLD), (K("CC_GP_Care_Holy"), GOLD)):
    pw = tw(lbl, TINY) + 22
    px -= pw + 4
    pill(px, y + 5, lbl, c)
y += 34
story = [
    K("CC_GP_Inspect_Given", PAWN="Edda", DATE="5th of Aprimay, 5501"),
    K("CC_GP_Inspect_Keeper", PAWN="Edda"),
    K("CC_GP_Inspect_LongKept", TIME="2 seasons", PIECES=K("CC_GP_Pieces_Flowers")),
    K("CC_GP_Inspect_Holy"),
    K("CC_GP_Inspect_Vows", COUNT=2),
    K("CC_GP_Inspect_Rite", WHAT=K("CC_GP_WayDo_Green"), HOUR=K("CC_GP_WayHour_Green")),
]
for s in story:
    y += para(x, y, w, s, INK) + 2
y += 4
y = label(x, y, K("CC_GP_Win_KeeperNow"))
y = portraits(x, y, [("Edda", None), ("Rowan", None), ("Mara", "keeps")], "Edda", "Hollin")
button(x + w - 220, y, 220, 28, K("CC_GP_Win_Undedicate", GOD="Hollin"))
y += 34 + 8
y = heading(x, y, w, K("CC_GP_Win_GodsOther"))
y += para(x, y, w, K("CC_GP_Win_GodsLine"), FAINT) + 6
y = god_row(x, y, w, "Smoulder", SMOULDER, cap(K("CC_GP_Why_Unsuited", GOD="Smoulder", WHERE=K("CC_Wsh_Fit_Craft"))) + ".", False)
y = god_row(x, y, w, "Undertow", UNDERTOW, cap(K("CC_GP_Why_TooSoon", DAYS=9)) + ".", False)
y = god_row(x, y, w, "Cirrus", CIRRUS, cap(K("CC_GP_Why_Unknown", GOD="Cirrus")) + ".", False)
y += 4
text(x, y + 2, K("CC_GP_Win_PickGod"), TINY, DIM)
fy = y0 + WIN_H - 44
button(x0 + 16, fy, 140, 30, "Close")
button(x0 + WIN_W - 16 - 240, fy, 240, 30, K("CC_GP_Win_GiveNone"), accent=True, grey=True)

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
