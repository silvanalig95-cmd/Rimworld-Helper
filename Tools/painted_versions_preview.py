#!/usr/bin/env python3
"""
A design preview of the two settings that choose which painted versions a portrait uses (Options, Rimfolk, Portraits:
"Painted expressions used" and "Painted conditions used"; UI/SettingsWindow.cs draws them as a row of words), drawn with
Pillow in the game's own look, which the mod settings window keeps: the label with how many words are on at its right, a
chip for each word with the game's check box in it, lit gold while on, wrapping to the next line, and below them, apart
so it hides nothing, the tooltip of one word as it shows under the mouse. Both rows at their defaults (blink, frown and
pain on, smile off; no condition on), each indented under its switch; the rows between them on the page are left out. The
colours are UiKit's tokens in the game's look (read from UI/UiKit.cs), the words the English language files', the words'
order PortraitLifeMath's. It is not the game's own rendering: the fonts are close, not exact, and the game's check boxes
are drawn as simple stand-ins, since their textures are the game's and not in this repository.

    python3 Tools/painted_versions_preview.py            # writes docs/painted-versions-preview.png

Needs Pillow.
"""
import glob
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "painted-versions-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


# ---------------------------------------------------------------- the tokens (the game's look), the words

kit = read("UI/UiKit.cs")


def token(name):
    m = re.search(r"game_" + name + r"\s*=\s*new Color\(([\d.]+)f,\s*([\d.]+)f,\s*([\d.]+)f(?:,\s*([\d.]+)f)?\)", kit)
    r, g, b = (int(round(float(m.group(i)) * 255)) for i in (1, 2, 3))
    a = int(round(float(m.group(4)) * 255)) if m.group(4) else 255
    return (r, g, b, a)


INK = (255, 255, 255, 255)
FAINT, DIM, HEAD, GOLD = token("Faint"), token("Dim"), token("Heading"), token("Gold")
CARD, HOVER, SELECTED, CARD_EDGE, DIVIDER = token("CardFill"), token("CardHover"), token("CardSelected"), token("CardBorder"), token("DividerColor")
GROUND = (21, 25, 29, 255)  # the game's window ground behind the settings page (the game's own, not a token of Rimfolk's)
TIP_BACK = (30, 33, 38, 255)  # the game's tooltip box (the game's own)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


WORDS = {}
for f in glob.glob(os.path.join(ROOT, "Languages", "English", "Keyed", "*.xml")):
    for e in ET.parse(f).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, *args):
    s = WORDS[key]
    for i, v in enumerate(args):
        s = s.replace("{%d}" % i, str(v))
    return s


life = read("UI/Faces/PortraitLifeMath.cs")


def words(name):
    body = re.search(r"string\[\] " + name + r"\s*=\s*\{([^}]*)\}", life).group(1)
    return re.findall(r'"([a-z]+)"', body)


def default(name):
    return [w.strip() for w in re.search(r'const string ' + name + r'\s*=\s*"([^"]*)"', life).group(1).split(",") if w.strip()]


FACES, CONDITIONS = words("Faces"), words("Conditions")
FACES_OFF, CONDITIONS_ON = default("FacesOffByDefault"), default("ConditionsOnByDefault")


# ---------------------------------------------------------------- fonts and drawing

def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM = font(11), font(14), font(17, True)
WIDTH, PAD = 700, 18
LINE_H, CHIP_H, CHIP_GAP, CHIP_BOX, INDENT = 24, 24, 6, 14, 20
img = Image.new("RGB", (WIDTH, 640), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")


def text(x, y, s, f, c, anchor="lm"):
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


def wrap(s, f, width):
    lines, line = [], ""
    for word in s.split(" "):
        test = (line + " " + word).strip()
        if line and f.getlength(test) > width:
            lines.append(line)
            line = word
        else:
            line = test
    if line:
        lines.append(line)
    return lines


def check_box(x, y, on, enabled=True):
    """The game's check box, drawn as a stand-in: a green tick while on, a red cross while off."""
    d.rectangle([x, y, x + CHIP_BOX - 1, y + CHIP_BOX - 1], fill=(40, 44, 48, 255), outline=(120, 120, 120, 255))
    k = 1.0 if enabled else 0.5
    if on:
        d.line([(x + 3, y + 7), (x + 6, y + 10), (x + 11, y + 3)], fill=(int(110 * k), int(200 * k), int(90 * k), 255), width=2)
    else:
        c = (int(200 * k), int(70 * k), int(60 * k), 255)
        d.line([(x + 4, y + 4), (x + 10, y + 10)], fill=c, width=2)
        d.line([(x + 10, y + 4), (x + 4, y + 10)], fill=c, width=2)


def chip_width(label):
    return int(SMALL.getlength(label) + 0.999) + CHIP_BOX + 22


def chips(labels, x, y, width):
    at, cx, cy = [], 0, 0
    for label in labels:
        w = min(width, chip_width(label))
        if cx > 0 and cx + w > width:
            cx, cy = 0, cy + CHIP_H + CHIP_GAP
        at.append((x + cx, y + cy, w))
        cx += w + CHIP_GAP
    return at


def chip(x, y, w, label, on, over=False):
    d.rectangle([x, y, x + w - 1, y + CHIP_H - 1], fill=SELECTED if on else HOVER if over else CARD,
                outline=alpha(GOLD, 0.6) if on else CARD_EDGE)
    bx, by = x + 7, y + (CHIP_H - CHIP_BOX) // 2
    check_box(bx, by, on)
    text(bx + CHIP_BOX + 6, y + CHIP_H // 2, label, SMALL, GOLD if on else INK if over else FAINT)


def words_row(x, y, width, label, prefix, options, on_words, note, over=None):
    """One row of words as SettingsWindow.WordsRow draws it; returns where it ends and where the hovered chip is."""
    counted = K("CC_SetUI_WordsOn", sum(1 for o in options if o in on_words), len(options))
    text(x, y + LINE_H // 2, label, SMALL, INK)
    text(x + width, y + LINE_H // 2, counted, TINY, FAINT, "rm")
    labels = [K(prefix + o) for o in options]
    at = chips(labels, x, y + LINE_H + 2, width)
    hovered = None
    for (cx, cy, w), o, lab in zip(at, options, labels):
        chip(cx, cy, w, lab, o in on_words, o == over)
        if o == over:
            hovered = (cx, cy, w)
    end = at[-1][1] + CHIP_H + 2
    for i, line in enumerate(wrap(note, TINY, width)):
        text(x, end + 8 + i * 14, line, TINY, FAINT)
    end += 8 + 14 * len(wrap(note, TINY, width)) + 4
    d.line([(x - INDENT + 8, y + 3), (x - INDENT + 8, end - 4)], fill=DIVIDER, width=1)
    return end, hovered


# ---------------------------------------------------------------- the page

x0, width = PAD, WIDTH - 2 * PAD
d.rectangle([0, 0, WIDTH, 40], fill=(40, 44, 50, 255))
text(PAD, 14, "Design preview: which painted versions are used (Options, Rimfolk, Portraits), at the defaults", SMALL, HEAD)
text(PAD, 30, "Not the game's own rendering: the fonts are close, and the game's check boxes are drawn as stand-ins.", TINY, FAINT)
y = 52
text(x0, y + 10, K("CC_SetSec_Portraits"), MEDIUM, HEAD)
y += 24
d.line([(x0, y), (x0 + width, y)], fill=DIVIDER, width=1)
y += 12

# The parent switch: blinking and expressions.
text(x0, y + LINE_H // 2, K("CC_Settings_PortraitFaces"), SMALL, INK)
check_box(x0 + width - 24, y + (LINE_H - CHIP_BOX) // 2, True)
y += LINE_H
for i, line in enumerate(wrap(K("CC_SetNote_PortraitFaces"), TINY, width)):
    text(x0, y + 8 + i * 14, line, TINY, FAINT)
y += 8 + 14 * len(wrap(K("CC_SetNote_PortraitFaces"), TINY, width)) + 14

faces_on = [f for f in FACES if f not in FACES_OFF]
y, _ = words_row(x0 + INDENT, y, width - INDENT, K("CC_SetLabel_PortraitPaintedFaces"), "CC_PortraitAbout_Face_", FACES, faces_on,
                 K("CC_SetNote_PortraitPaintedFaces"))
y += 14

y, _ = words_row(x0 + INDENT, y, width - INDENT, K("CC_SetLabel_PortraitPaintedConditions"), "CC_PortraitAbout_Cond_", CONDITIONS,
                 CONDITIONS_ON, K("CC_SetNote_PortraitPaintedConditions"))
y += 6

# Below the page, apart so it hides nothing: the Smile chip under the mouse and its tooltip (what it is and when it shows).
d.line([(x0, y), (x0 + width, y)], fill=DIVIDER, width=1)
y += 16
hx, hw = x0 + INDENT, chip_width(K("CC_PortraitAbout_Face_smile"))
chip(hx, y, hw, K("CC_PortraitAbout_Face_smile"), False, True)
tip = [K("CC_PortraitAbout_FaceWhat_smile"), K("CC_PortraitAbout_FaceWhen_smile")]
tw = 340
tip_lines = []
for i, part in enumerate(tip):
    if i:
        tip_lines.append("")
    tip_lines += wrap(part, SMALL, tw - 16)
mx, my = hx + hw // 2 + 4, y + CHIP_H // 2 + 2
tx, ty = hx + hw + 14, y
th = 10 + 17 * len(tip_lines)
d.rectangle([tx, ty, tx + tw, ty + th], fill=TIP_BACK, outline=(90, 90, 90, 255))
for i, line in enumerate(tip_lines):
    text(tx + 8, ty + 13 + i * 17, line, SMALL, INK)
# The mouse.
d.polygon([(mx, my), (mx, my + 16), (mx + 4, my + 12), (mx + 8, my + 19), (mx + 10, my + 18), (mx + 6, my + 11), (mx + 11, my + 11)],
          fill=(240, 240, 240, 255), outline=(20, 20, 20, 255))

img = img.crop((0, 0, WIDTH, ty + th + PAD))
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
