#!/usr/bin/env python3
"""
A design preview of the pace settings (Options, Rimfolk, How much happens: UI/SettingsWindow.cs draws the rows,
UI/PaceSettingsLook.cs the icons and the usual year under them), drawn with Pillow in the game's own look, which the mod
settings window keeps: the four pace sliders with the game's icon for each kind, the usual year as two bars (these
settings and the game's own) with a chip for each kind, and the two quest sliders. The colours are UiKit's tokens in the
game's look (read from UI/UiKit.cs), the words the English language files', the numbers the same rules as the game
(Story/EventPaceMath.cs, re-done here at the defaults: everyday events 135%, threats 100%, good and bad 100%, quests out on
the world map 15%, the base game's shares of good and bad and the player's share of quests out on the world map). It is
not the game's own rendering: the fonts are close, not exact, and the game's icons (the letters, the Quests tab's, Odyssey's
grav engine) are drawn as simple stand-ins, since their textures are the game's and not in this repository.

    python3 Tools/pace_settings_preview.py            # writes docs/pace-settings-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "pace-settings-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


# ---------------------------------------------------------------- the tokens (the game's look), the words, the numbers

kit = read("UI/UiKit.cs")


def token(name):
    m = re.search(r"game_" + name + r"\s*=\s*new Color\(([\d.]+)f,\s*([\d.]+)f,\s*([\d.]+)f(?:,\s*([\d.]+)f)?\)", kit)
    r, g, b = (int(round(float(m.group(i)) * 255)) for i in (1, 2, 3))
    a = int(round(float(m.group(4)) * 255)) if m.group(4) else 255
    return (r, g, b, a)


INK = (255, 255, 255, 255)
FAINT, DIM, HEAD = token("Faint"), token("Dim"), token("Heading")
GOOD, BAD_T, SOON, DANGER, WORLD, COOL = token("Warm"), token("Sour"), token("Soon"), token("Danger"), token("World"), token("Cool")
CARD, CARD_EDGE, METER, METER_EDGE, DIVIDER = token("CardFill"), token("CardBorder"), token("MeterBack"), token("MeterEdge"), token("DividerColor")
GROUND = (21, 25, 29, 255)  # the game's window ground behind the settings page (the game's own, not a token of Rimfolk's)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


WORDS = {}
for f in ("ColonyCouncil.xml", "Rimfolk_Settings.xml", "Rimfolk_Settings_Pages.xml", "Rimfolk_EventRecord.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


math_src = read("Story/EventPaceMath.cs")
pace_src = read("Story/StoryPaceMath.cs")
quest_src = read("Story/QuestPlaceMath.cs")


def const(text, name):
    return float(re.search(r"\b" + name + r"\s*=\s*([\d.]+)f", text).group(1))


EV = const(pace_src, "EventsDefault")
G0, B0 = const(math_src, "GameGoodShare"), const(math_src, "GameBadShare")
MISC, VISITS, CYCLE, BIG, SMALL, ACCEPT, QUESTS = (const(math_src, n) for n in ("MiscMtbDays", "VisitsAYear", "CycleDays", "BigPerCycle", "SmallPerCycle",
                                                                                 "SmallAccepted", "QuestsAYear"))
AWAY, GRAV = const(quest_src, "DefaultAwayShare"), const(quest_src, "DefaultGravshipShare")
BEFORE = 46.0 / 77.0  # QuestPlaceMath.AwayBeforePlayer


def year(ev, th, good, bad, away):
    drawn = 60.0 / (MISC / ev)
    g, b = G0 * good, B0 * bad
    n = 1 - G0 - B0
    all_ = n + g + b
    y = {"everyday": drawn + VISITS * ev, "good": drawn * g / all_, "bad": drawn * b / all_, "threats": 60.0 / CYCLE * (BIG + SMALL * ACCEPT) * th,
         "quests": QUESTS * ev}
    w = BEFORE * away + (1 - BEFORE)
    y["away"] = y["quests"] * BEFORE * away / w
    y["neither"] = y["everyday"] - y["good"] - y["bad"]
    y["total"] = y["everyday"] + y["threats"]
    return y


NOW, GAME = year(EV, 1.0, 1.0, 1.0, AWAY), year(1.0, 1.0, 1.0, 1.0, 1.0)


def shown(v):
    return int(v + 0.5)


# ---------------------------------------------------------------- fonts and drawing

def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM = font(11), font(14), font(17, True)
WIDTH, PAD = 700, 18
img = Image.new("RGB", (WIDTH, 760), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")


def text(x, y, s, f=SMALL, c=INK, anchor="la"):
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


def tw(s, f):
    return d.textlength(s, font=f)


def envelope(x, y, s, c):
    """The game's letter, as a stand-in: an envelope in the kind's colour."""
    d.rectangle([x, y + s * 0.18, x + s, y + s * 0.82], fill=alpha(c, 0.9))
    d.line([(x, y + s * 0.18), (x + s / 2, y + s * 0.52), (x + s, y + s * 0.18)], fill=GROUND, width=2)


def quests_icon(x, y, s, c):
    """The Quests tab's icon, as a stand-in: a flag on a pole."""
    d.line([(x + s * 0.25, y + s * 0.1), (x + s * 0.25, y + s * 0.95)], fill=c, width=2)
    d.polygon([(x + s * 0.27, y + s * 0.12), (x + s * 0.9, y + s * 0.3), (x + s * 0.27, y + s * 0.5)], fill=c)


def engine_icon(x, y, s):
    """Odyssey's grav engine, as a stand-in: a ring with a core."""
    d.ellipse([x + 1, y + 1, x + s - 1, y + s - 1], outline=(176, 190, 205, 255), width=2)
    d.ellipse([x + s * 0.32, y + s * 0.32, x + s * 0.68, y + s * 0.68], fill=(120, 200, 230, 255))


LINE_H = 24


def slider_row(y, icon, label, value, lo, hi, note):
    """A slider row as SettingsWindow draws it at this width: the icon and the label on the left, the slider beside it."""
    s = LINE_H - 6
    icon(PAD, y + 3, s)
    text(PAD + LINE_H - 2, y + 4, label, SMALL, INK)
    label_w = round((WIDTH - 2 * PAD) * 0.55)
    sx, sw = PAD + label_w, WIDTH - 2 * PAD - label_w
    cy = y + LINE_H / 2
    d.rectangle([sx, cy - 1, sx + sw, cy + 1], fill=alpha(FAINT, 0.5))
    hx = sx + sw * (value - lo) / (hi - lo)
    d.rectangle([hx - 3, cy - 7, hx + 3, cy + 7], fill=(205, 205, 205, 255))
    text(PAD, y + LINE_H + 1, note, TINY, FAINT)
    return y + LINE_H + 16 + 8


def chip(x, y, label, icon, c):
    w = tw(label, TINY) + 12 + 14
    d.rectangle([x, y, x + w, y + 18], fill=CARD, outline=CARD_EDGE)
    icon(x + 5, y + 3, 12, c)
    text(x + 20, y + 3, label, TINY, INK)
    return w


def year_panel(y):
    """The usual year under the sliders (PaceSettingsLook.DrawYear): the title, two bars of one scale, the chips."""
    x, width = PAD, WIDTH - 2 * PAD
    y += 4
    text(x, y + 1, K("CC_SetYear_Title"), TINY, FAINT)
    y += 16
    longest = max(NOW["total"], GAME["total"])
    for name, yr in ((K("CC_SetYear_Now"), NOW), (K("CC_SetYear_Game"), GAME)):
        text(x, y - 2, name, TINY, INK)
        tx, tw_ = x + 104, width - 104 - 34 - 6
        d.rectangle([tx, y, tx + tw_, y + 10], fill=METER, outline=METER_EDGE)
        bx = tx + 1
        for part, c in ((yr["good"], GOOD), (yr["neither"], alpha(FAINT, 0.6)), (yr["bad"], SOON), (yr["threats"], DANGER)):
            w = round((tw_ - 2) * part / longest)
            if w >= 1:
                d.rectangle([bx, y + 1, bx + w - 1, y + 9], fill=c)
                bx += w
        text(tx + tw_ + 6, y - 2, str(shown(yr["total"])), TINY, INK)
        y += 14
    y += 2
    cx = x
    for label, icon, c in (
            (K("CC_SetYear_Good", COUNT=shown(NOW["good"]), GAME=shown(GAME["good"])), envelope, GOOD),
            (K("CC_SetYear_Neither", COUNT=shown(NOW["neither"]), GAME=shown(GAME["neither"])), envelope, FAINT),
            (K("CC_SetYear_Bad", COUNT=shown(NOW["bad"]), GAME=shown(GAME["bad"])), envelope, SOON),
            (K("CC_SetYear_Threats", COUNT=shown(NOW["threats"]), GAME=shown(GAME["threats"])), envelope, DANGER),
            (K("CC_SetYear_Away", COUNT=shown(NOW["away"]), QUESTS=shown(NOW["quests"]), GAME=shown(GAME["away"]), GAMEQUESTS=shown(GAME["quests"])), quests_icon,
             WORLD)):
        w = tw(label, TINY) + 26
        if cx > x and cx + w > x + width:
            cx = x
            y += 22
        cx += chip(cx, y, label, icon, c) + 4
    return y + 22 + 8


def pct(v):
    return "%d%%" % round(v * 100)


# ---------------------------------------------------------------- the page

y = 10
d.rectangle([0, 0, WIDTH, 40], fill=(40, 44, 50, 255))
text(PAD, 8, "Design preview: the pace settings (Options, Rimfolk, How much happens), at the defaults", SMALL, HEAD)
text(PAD, 24, "Not the game's own rendering: the fonts are close, and the game's letter, Quests and grav engine icons are drawn as stand-ins.", TINY, FAINT)
y = 56
text(PAD, y, K("CC_SetSec_WorldPace"), MEDIUM, HEAD)
y += 24
d.rectangle([PAD, y, WIDTH - PAD, y], fill=DIVIDER)
y += 8
y = slider_row(y, lambda x, yy, s: envelope(x, yy, s, INK), K("CC_Settings_EventDensity").replace("{0}", pct(EV)), EV, 0.5, 2.0, K("CC_SetNote_EventDensity"))
y = slider_row(y, lambda x, yy, s: envelope(x, yy, s, DANGER), K("CC_Settings_ThreatDensity").replace("{0}", "100%"), 1.0, 0.5, 2.0, K("CC_SetNote_ThreatDensity"))
y = slider_row(y, lambda x, yy, s: envelope(x, yy, s, GOOD), K("CC_Settings_GoodEvents").replace("{0}", "100%"), 1.0, 0.0, 2.0, K("CC_SetNote_GoodEvents"))
y = slider_row(y, lambda x, yy, s: envelope(x, yy, s, SOON), K("CC_Settings_BadEvents").replace("{0}", "100%"), 1.0, 0.0, 2.0, K("CC_SetNote_BadEvents"))
y -= 8
y = year_panel(y)
text(PAD, y, "...", SMALL, DIM)
y += 26
y = slider_row(y, lambda x, yy, s: quests_icon(x, yy, s, WORLD), K("CC_Settings_AwayQuests").replace("{0}", pct(AWAY)), AWAY, 0.05, 1.0, K("CC_SetNote_AwayQuests"))
y = slider_row(y, lambda x, yy, s: engine_icon(x, yy, s), K("CC_Settings_AwayQuestsGravship").replace("{0}", pct(GRAV)), GRAV, 0.05, 1.0,
               K("CC_SetNote_AwayQuestsGravship") + " (shown only with Odyssey)")
img = img.crop((0, 0, WIDTH, int(y) + 6))
img.save(OUT)
print("wrote " + os.path.relpath(OUT, ROOT))
