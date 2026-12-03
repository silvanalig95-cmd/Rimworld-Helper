#!/usr/bin/env python3
"""
A design preview of the line at the top of Rimfolk's settings window that says whose settings these are
(SettingsInSave.DrawLine, the settings kept in each save), drawn with Pillow in the game's own look, which the mod settings
window keeps: with a game loaded, the colony's chip (its icon and name in its colour) and "These settings are this
colony's own, kept in its save."; at the main menu, the "New games" pill with Rimfolk's colony glyph and "These settings
are the starting point for new games; a loaded save uses its own.". Under each, the search box and the page's line as the
window draws them, and the tooltip of the first. The colours are UiKit's tokens in the game's look (read from UI/UiKit.cs),
the words the English language files', the sizes SettingsInSaveMath's. It is not the game's own rendering: the fonts are
close, not exact, and the colony's faction icon is a simple stand-in (it is the game's or the scenario's, not in this
repository).

    python3 Tools/settings_in_save_preview.py            # writes docs/settings-in-save-preview.png

Needs Pillow.
"""
import os
import re
import textwrap
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "settings-in-save-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


kit = read("UI/UiKit.cs")


def token(name):
    m = re.search(r"game_" + name + r"\s*=\s*new Color\(([\d.]+)f,\s*([\d.]+)f,\s*([\d.]+)f(?:,\s*([\d.]+)f)?\)", kit)
    r, g, b = (int(round(float(m.group(i)) * 255)) for i in (1, 2, 3))
    a = int(round(float(m.group(4)) * 255)) if m.group(4) else 255
    return (r, g, b, a)


INK = (255, 255, 255, 255)
FAINT, GOLD = token("Faint"), token("Gold")
CARD, CARD_EDGE = token("CardFill"), token("CardBorder")
GROUND = (21, 25, 29, 255)  # the game's window ground behind the settings page
COLONY = (92, 160, 220, 255)  # a colony's colour, as the game gives the player's faction one

math_src = read("SettingsInSaveMath.cs")
LINE_H = float(re.search(r"LineHeight\s*=\s*([\d.]+)f", math_src).group(1))
LINE_GAP = float(re.search(r"LineGap\s*=\s*([\d.]+)f", math_src).group(1))

WORDS = {}
for f in ("Rimfolk_SettingsInSave.xml", "Rimfolk_Settings.xml", "Rimfolk_Settings_Pages.xml", "ColonyCouncil.xml"):
    path = os.path.join(ROOT, "Languages", "English", "Keyed", f)
    if os.path.exists(path):
        for e in ET.parse(path).getroot():
            WORDS[e.tag] = e.text or ""


def K(key):
    return WORDS.get(key, key)


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM = font(11), font(14), font(15, True)
WIDTH, PAD = 860, 18
img = Image.new("RGB", (WIDTH, 420), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")


def text(x, y, s, f=SMALL, c=INK, anchor="la"):
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


def tw(s, f):
    return d.textlength(s, font=f)


def tinted(path, size, colour):
    """One of Rimfolk's white glyphs at a size, in a colour (as UiKit.Icon draws it)."""
    im = Image.open(path).convert("RGBA").resize((size, size), Image.LANCZOS)
    alpha = im.split()[3]
    solid = Image.new("RGBA", im.size, colour)
    solid.putalpha(alpha)
    return solid


def card(y, accent):
    """UiKit.Card in the game's look: the faint fill, its edge, the accent's stripe down the left."""
    d.rectangle([PAD, y, WIDTH - PAD, y + LINE_H], fill=CARD, outline=CARD_EDGE)
    d.rectangle([PAD, y, PAD + 2, y + LINE_H], fill=accent)


def faction_chip(x, y, name, colour):
    """UiKit.FactionChip, 22 high: the faction's icon in its colour (a stand-in here) and its name, on a wash of the colour."""
    h = 22
    w = h + 10 + tw(name, SMALL)
    d.rounded_rectangle([x, y, x + w, y + h], radius=4, fill=(colour[0], colour[1], colour[2], 26), outline=(colour[0], colour[1], colour[2], 90))
    # The colony's faction icon, as a stand-in: a banner in the colony's colour.
    d.rectangle([x + 6, y + 4, x + 7, y + h - 3], fill=colour)
    d.polygon([(x + 8, y + 4), (x + 18, y + 7), (x + 8, y + 11)], fill=colour)
    text(x + h + 4, y + 3, name, SMALL, INK)
    return w


def pill(x, y, label, colour):
    """UiKit.Pill: a small frame, the glyph in its colour, the word in ink."""
    h = 18
    w = tw(label, TINY) + 12 + 14
    d.rectangle([x, y, x + w, y + h], fill=CARD, outline=CARD_EDGE)
    img.paste(tinted(os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons", "Colony.png"), 12, colour), (int(x + 5), int(y + 3)),
              tinted(os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons", "Colony.png"), 12, colour))
    text(x + 20, y + 3, label, TINY, INK)
    return w


def window_top(y, loaded, caption):
    text(PAD, y, caption, TINY, FAINT)
    y += 18
    card(y, COLONY if loaded else GOLD)
    x = PAD + 10
    if loaded:
        x += faction_chip(x, y + (LINE_H - 22) / 2, "Hearthwood", COLONY) + 10
    else:
        x += pill(x, y + (LINE_H - 18) / 2, K("CC_SetUI_InSave_NewGamesPill"), GOLD) + 10
    text(x, y + LINE_H / 2, K("CC_SetUI_InSave_Colony" if loaded else "CC_SetUI_InSave_NewGames"), SMALL, INK, "lm")
    y += LINE_H + LINE_GAP
    # The search box and the page's line under it, as the window goes on.
    d.rectangle([PAD, y + 4, PAD + 230, y + 28], fill=(30, 34, 38, 255), outline=(70, 74, 80, 255))
    text(PAD + 8, y + 9, "Search", SMALL, FAINT)
    text(PAD + 250, y + 9, textwrap.shorten(K("CC_SetPage_HowMuch_Desc"), 84, placeholder="..."), SMALL, FAINT)
    return y + 44


y = 14
text(PAD, y, "Rimfolk's settings window, the line at its top", MEDIUM, INK)
y += 30
y = window_top(y, True, "With a game loaded (the colony's chip in its colour):")
y = window_top(y, False, "At the main menu:")

# The tooltip over the line in a game.
tip = K("CC_SetUI_InSave_Colony_Tip") + "\n\n" + K("CC_SetUI_InSave_Local_Tip")
lines = []
for para in tip.split("\n"):
    lines.extend(textwrap.wrap(para, 104) or [""])
tx, ty = PAD + 220, y + 4
th = 10 + 15 * len(lines)
d.rectangle([tx, ty, WIDTH - PAD, ty + th], fill=(38, 42, 46, 245), outline=(90, 94, 100, 255))
for i, line in enumerate(lines):
    text(tx + 8, ty + 6 + 15 * i, line, TINY, INK)
text(PAD, ty + 4, "Its tooltip:", TINY, FAINT)

img = img.crop((0, 0, WIDTH, int(ty + th + 14)))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT)
print("wrote " + os.path.relpath(OUT, ROOT))
