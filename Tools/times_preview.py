#!/usr/bin/env python3
"""
A design preview of how the times show (docs/the-times-proposals.md, C; Source/ColonyCouncil/Story/Times/TimesShow.cs and
UI/Region/TimesStrip.cs), drawn with Pillow from a sample in Rimfolk's own look: the World events strip with the time now
as a pill and its tooltip; the History page's strip, its "The times" section with the track of the times kept and a card
for each; and the Chronicle's seasons opened with their times. The layout, sizes and colours follow the code (the palette
is read from UI/SkinMath.cs and UI/WeatherChartMath.cs, the words from Languages/English/Keyed/Rimfolk_Times.xml, the
glyphs from Textures/ColonyCouncil), and the stretches and bars are laid out by the same rules as TimesShowMath (Bars,
Segments, StageWithin), written again here. It is not the game's own rendering: the game's own pictures (the medicine,
the people's icon, the animal, silver) are drawn as simple stand-ins, since their textures are the game's and not in this
repository, and the fonts and wrapping are close, not exact.

The sample is invented: a hard year of weather (a cold snap, a flashstorm), a quiet time, a war with the Ashfall Clans,
dangerous animals (wargs), and now a sickness going round, from day 140 to day 260.

    python3 Tools/times_preview.py            # writes docs/the-times-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
TEX = os.path.join(ROOT, "Textures", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "the-times-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


# ---------------------------------------------------------------- the palette and the words, from the mod

skin, wx = read("UI/SkinMath.cs"), read("UI/Region/WeatherChartMath.cs") if os.path.exists(os.path.join(SRC, "UI/Region/WeatherChartMath.cs")) else ""
if not wx:
    for dirpath, _, files in os.walk(SRC):
        if "WeatherChartMath.cs" in files:
            wx = open(os.path.join(dirpath, "WeatherChartMath.cs"), encoding="utf-8").read()
            break


def hexconst(text, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text)
    return "#" + m.group(1)


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


P = {n: rgb(hexconst(skin, n)) for n in ("WindowGround", "Panel", "Raised", "Edge", "EdgeStrong", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool",
                                         "Foe", "Soon", "Danger", "Done", "World", "Link")}
INK, FAINT, DIM, HEAD, GOLD = P["Ink"], P["Faint"], P["Dim"], P["Heading"], P["Accent"]
GROUND, PANEL, RAISED, EDGE = P["WindowGround"], P["Panel"], P["Raised"], P["Edge"]
COOL, SOUR, SOON, DANGER, DONE, WORLD = P["Cool"], P["Foe"], P["Soon"], P["Danger"], P["Done"], P["World"]
SNOW = rgb(hexconst(wx, "SnowRgb")) if wx else rgb("#d9e4ee")
CLANS = rgb("#b5523b")  # sample: the Ashfall Clans' colour

WORDS = {}
for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", "Rimfolk_Times.xml")).getroot():
    WORDS[e.tag] = e.text or ""
for f in ("Rimfolk_WorldSituations.xml", "Rimfolk_Windows.xml"):
    path = os.path.join(ROOT, "Languages", "English", "Keyed", f)
    if os.path.exists(path):
        for e in ET.parse(path).getroot():
            WORDS.setdefault(e.tag, e.text or "")


def K(key, **named):
    s = WORDS.get(key, key)
    for k, v in named.items():
        s = s.replace("{" + k + "}", str(v))
    return s


STAGES = ["early", "heart", "after"]


def stage_tone(c, stage):
    """TimesShow.StageTone: early on its way, the heart in full, the after faded."""
    return lerp(c, FAINT, 0.4) if stage == 0 else lerp(c, FAINT, 0.7) if stage == 2 else lerp(c, FAINT, 0.25) if stage < 0 else c


# ---------------------------------------------------------------- fonts and drawing


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(19), font(24)
WIDTH, HEIGHT = 1010, 1320
img = Image.new("RGB", (WIDTH, HEIGHT), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
cache = {}


def glyph(name, x, y, size, color, folder="Icons"):
    key = (folder, name, int(size))
    if key not in cache:
        path = os.path.join(TEX, folder, name + ".png")
        cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None, anchor="la"):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


def box(x, y, w, h, c):
    if w > 0 and h > 0:
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)


def rbox(x, y, w, h, fill, edge=None, r=6):
    d.rounded_rectangle([x, y, x + max(w, 2) - 1, y + h - 1], radius=min(r, max(1, int(h // 2))), fill=fill, outline=edge)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


# ---------------------------------------------------------------- the game's own pictures, as stand-ins


def pic_medicine(x, y, s):
    """A stand-in for the game's industrial medicine: a white case with a red cross."""
    rbox(x + 1, y + 3, s - 2, s - 5, (236, 236, 228, 255), (150, 150, 140, 255), 2)
    box(x + s / 2 - 1.5, y + 5, 3, s - 9, (205, 60, 50, 255))
    box(x + 4, y + s / 2 - 0.5, s - 8, 3, (205, 60, 50, 255))


def pic_people(x, y, s, c):
    """A stand-in for a people's icon in its colour: a shield."""
    d.polygon([(x + 2, y + 2), (x + s - 2, y + 2), (x + s - 2, y + s * 0.55), (x + s / 2, y + s - 1), (x + 2, y + s * 0.55)], fill=c)
    box(x + s / 2 - 1, y + 4, 2, s - 8, alpha(GROUND, 0.6))


def pic_warg(x, y, s):
    """A stand-in for the game's warg: a grey animal's head with ears."""
    c = (120, 116, 110, 255)
    d.polygon([(x + 3, y + 2), (x + 6, y + 7), (x + s - 6, y + 7), (x + s - 3, y + 2), (x + s - 3, y + s * 0.7), (x + s / 2, y + s - 1), (x + 3, y + s * 0.7)], fill=c)
    disc(x + s * 0.36, y + s * 0.5, 1.2, (230, 200, 90, 255))
    disc(x + s * 0.64, y + s * 0.5, 1.2, (230, 200, 90, 255))


PICS = {
    "weather": lambda x, y, s: glyph("WxCold", x, y, s, SNOW),
    "quiet": lambda x, y, s: glyph("DayOff", x, y, s, DONE),
    "war": lambda x, y, s: pic_people(x, y, s, CLANS),
    "beasts": pic_warg,
    "sickness": pic_medicine,
}
TONES = {"weather": SNOW, "quiet": DONE, "war": DANGER, "beasts": DANGER, "sickness": SOUR}

# ---------------------------------------------------------------- the sample

DAY = 1
NOW = 260
TIMES = [  # key, people, start, end, marks [(stage, day)], came [(day, stage, label)], running
    ("weather", None, 140, 171, [(0, 140), (1, 144), (2, 165)], [(146, 1, "Cold snap"), (155, 1, "Flashstorm"), (168, 2, "Trader caravan")], False),
    ("quiet", None, 173, 181, [(1, 173)], [], False),
    ("war", "the Ashfall Clans", 184, 216, [(0, 184), (1, 189), (2, 209)], [(186, 0, "Ambush"), (192, 1, "Raid"), (203, 1, "Siege"), (212, 2, "Peace talks")], False),
    ("beasts", None, 219, 241, [(0, 219), (1, 222), (2, 236)], [(224, 1, "Manhunter pack"), (229, 1, "Mad animal")], False),
    ("sickness", None, 244, NOW, [(0, 244), (1, 250)], [(251, 1, "Flu"), (256, 1, "Plague")], True),
]


def stretches(marks, start, end):
    out = []
    for i, (st, t) in enumerate(marks):
        to = marks[i + 1][1] if i + 1 < len(marks) else end
        if to > t:
            out.append((st, t, to))
    return out


def stage_now(t):
    return t[4][-1][0] if t[4] else -1


def name_of(t):
    return K("CC_Times_Name_" + t[0], PEOPLE=t[1] or "")


def pill_of(t, stage):
    return K("CC_Times_Pill_%s_%s" % (t[0], STAGES[stage] if t[0] != "quiet" else "heart"), PEOPLE=t[1] or "")


def days_word(n):
    return K("CC_Times_OneDay") if n == 1 else K("CC_Times_Days", DAYS=n)


def stages_line(t):
    parts = []
    for st in (0, 1, 2):
        n = sum(b - a for s, a, b in stretches(t[4], t[2], t[3]) if s == st)
        if n > 0:
            parts.append(K("CC_Times_StageDays", STAGE=K("CC_Times_Stage_" + STAGES[st]), DAYS=days_word(n)))
    return " · ".join(parts)


# ---------------------------------------------------------------- the shapes Rimfolk draws

PILL_H = 18


def small_pill(x, y, label, tone, stage, key, maxw=9999):
    """UiKitRegion.PicturePill: the dot of its colour, the game's picture, its words."""
    w = min(tw(label, TINY) + 12 + 9 + 16 + 3, maxw)
    rbox(x, y, w, PILL_H, RAISED, EDGE, 8)
    disc(x + 9, y + PILL_H / 2, 3, stage_tone(tone, stage))
    PICS[key](x + 15, y + 1, 16)
    text(x + 34, y + 3, label, TINY, INK, w=w - 36)
    return w


def chip(x, y, h, label, icon, color, lit=False):
    """The World events strip's chip (WorldEventsView.StripChip)."""
    w = tw(label, SMALL) + 40
    rbox(x, y, w, h, RAISED, P["EdgeStrong"] if lit else EDGE, 8)
    glyph(icon, x + 9, y + h / 2 - 8, 16, color)
    text(x + 30, y + h / 2, label, SMALL, INK if lit else FAINT, anchor="lm")
    return w


def tooltip(x, y, w, lines):
    pad, h = 10, 0
    for f, c, s in lines:
        h += (LINE(f) if s else 6)
    h += pad * 2
    box(x + 3, y + 3, w, h, (0, 0, 0, 110))
    rbox(x, y, w, h, (32, 34, 36, 250), P["EdgeStrong"], 4)
    yy = y + pad
    for f, c, s in lines:
        if s:
            text(x + pad, yy, s, f, c)
            yy += LINE(f)
        else:
            yy += 6
    return h


def LINE(f):
    return 14 if f == TINY else 18 if f == SMALL else 24


def section_label(x, y, s):
    text(x, y, s.upper(), TINY, DIM)


# ---------------------------------------------------------------- 1. the World events strip

y = 18
text(24, y, "The times, as the player sees them", BIG, HEAD)
text(24, y + 32, "Preview of the World events strip, the History page and the Chronicle (sample data; the game's own pictures drawn as stand-ins).", SMALL, FAINT)
y += 70
section_label(24, y, "World events: the strip at the top")
y += 18
rbox(16, y, WIDTH - 32, 250, PANEL, EDGE, 10)
glyph("WorldEvent", 30, y + 14, 24, WORLD)
text(62, y + 12, "World events", MEDIUM, HEAD)
text(62, y + 38, "What is happening in the region, and what the colony did.", TINY, FAINT)
sy, x = y + 62, 30
x += chip(x, sy, 26, "2 running", "WorldEvent", WORLD, True) + 8
x += chip(x, sy, 26, "1 waits on the colony", "Inbox", SOON, True) + 8
x += chip(x, sy, 26, "5 over", "History", FAINT, True) + 8
# The time now (TimesStrip.StripPill): dot, picture, words; lit under the mouse.
t_now = TIMES[-1]
label = pill_of(t_now, 1)
w = tw(label, SMALL) + 50
rbox(x, sy, w, 26, (51, 56, 61, 255), P["EdgeStrong"], 8)
disc(x + 11, sy + 13, 3, SOUR)
pic_medicine(x + 18, sy + 5, 16)
text(x + 40, sy + 13, label, SMALL, INK, anchor="lm")
tip_x = x + 20
tooltip(tip_x, sy + 34, 390, [
    (SMALL, HEAD, name_of(t_now)),
    (TINY, FAINT, K("CC_Times_StripTip")),
    (TINY, INK, ""),
    (SMALL, INK, "People say a sickness is going round."),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_SpanNow", FROM="Day %d" % t_now[2])[:1].upper() + K("CC_Times_SpanNow", FROM="Day %d" % t_now[2])[1:]),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_Now_Sick", LIST="Harper and Bo")),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_Came_Plain", LIST="Flu and Plague")),
    (TINY, INK, ""),
    (TINY, FAINT, K("CC_Times_PillClick")),
])
# The message as a time turns to its height.
mx, my = 30, sy + 50
section_label(mx, my, "The message (behind \"%s\")" % K("CC_Settings_TimesSay"))
rbox(mx, my + 18, 350, 30, (24, 26, 28, 235), None, 4)
text(mx + 10, my + 33, K("CC_Times_Tell_sickness_heart"), SMALL, INK, anchor="lm")
text(mx, my + 56, "A click on it goes to someone sick.", TINY, FAINT)
section_label(mx, my + 82, "A colonist, in passing")
rbox(mx, my + 100, 300, 26, (240, 240, 232, 235), None, 12)
text(mx + 12, my + 113, "There's a sickness going round, so look after yourself.", TINY, (30, 30, 30, 255), anchor="lm")
y += 262

# ---------------------------------------------------------------- 2. the History page

section_label(24, y, "History: the strip, then the times")
y += 18
top = y
cards_h = sum(24 + 18 + len(t[5]) * 17 + 8 + 6 for t in TIMES)  # TimesStrip.CardHeight and CardGap
hist_h = 62 + 38 + 32 + 58 + cards_h + 6
rbox(16, y, WIDTH - 32, hist_h, PANEL, EDGE, 10)
glyph("History", 30, y + 14, 24, HEAD)
text(62, y + 12, "History", MEDIUM, HEAD)
text(62, y + 38, "What happened in the region and the world, newest first.", TINY, FAINT)
sy = y + 62
glyph("WorldEvent", 30, sy + 4, 16, WORLD)
x = 52
x += small_pill(x, sy + 3, pill_of(t_now, 1), TONES["sickness"], 1, "sickness") + 8
for lbl in ("The timber rafts of Itla Lodge", "Market days at Kettleford"):
    w = tw(lbl, TINY) + 30
    rbox(x, sy + 1, w, 22, RAISED, alpha(WORLD, 0.45), 8)
    disc(x + 10, sy + 12, 3.5, WORLD)
    text(x + 18, sy + 5, lbl, TINY, WORLD)
    x += w + 6
w = tw("All world events", TINY) + 26
rbox(WIDTH - 32 - w, sy + 1, w, 22, RAISED, EDGE, 8)
text(WIDTH - 32 - w + 10, sy + 5, "All world events", TINY, FAINT)

# The fold title (UiKit.FoldTitle).
fy = sy + 38
d.polygon([(32, fy + 8), (40, fy + 8), (36, fy + 14)], fill=DIM)
glyph("Calendar", 46, fy + 3, 16, HEAD)
text(68, fy + 3, K("CC_Times_Title"), SMALL, HEAD)
text(WIDTH - 40, fy + 4, str(len(TIMES)), TINY, FAINT, anchor="ra")
box(30, fy + 23, WIDTH - 60, 1, alpha(HEAD, 0.2))

# The track (TimesStrip.Track): bars by the clock, stages, pictures above, the years' turns, now.
ty = fy + 32
left, width = 34.0, WIDTH - 60 - 40.0
frm = max(NOW - 120, TIMES[0][2])


def at(t):
    return max(0.0, min(1.0, (t - frm) / float(NOW - frm))) * width


def bars(spans):
    """TimesShowMath.Bars, written again: by the clock, least width 14, a gap of 3, never over the next."""
    xs, ws = [], []
    for a, b in spans:
        xs.append(at(a))
        ws.append(max(14.0, at(b) - at(a)))
    for i in range(1, len(xs)):
        xs[i] = max(xs[i], xs[i - 1] + ws[i - 1] + 3)
    if xs[-1] + ws[-1] > width:
        xs[-1] = width - ws[-1]
        for i in range(len(xs) - 2, -1, -1):
            xs[i] = min(xs[i], xs[i + 1] - 3 - ws[i])
    return list(zip(xs, ws))


def segments(st, x, w):
    total = sum(b - a for _, a, b in st)
    n = len(st)
    mn = min(4.0, w / n)
    ws = [max(mn, w * (b - a) / float(total)) for _, a, b in st]
    over = sum(ws) - w
    if over > 0.01:
        room = sum(max(0, v - mn) for v in ws)
        ws = [v - over * max(0, v - mn) / room for v in ws]
    out, cx = [], x
    for (s, _, _), v in zip(st, ws):
        out.append((s, cx, v))
        cx += v
    return out


line_y = ty + 36
box(left, line_y, width, 1, EDGE)
for day in range(frm + 1, NOW):
    if day % 15 == 0:
        mx = left + at(day)
        year = day % 60 == 0
        box(mx, line_y - (4 if year else 2), 1, 9 if year else 5, alpha(FAINT, 0.8 if year else 0.45))
        if year:
            text(mx + 3, line_y + 3, str(5500 + day // 60), TINY, FAINT)
box(left + width, line_y - 5, 2, 11, GOLD)
text(left + width + 5, line_y - 7, K("CC_Times_NowMark"), TINY, GOLD)
pic_right = -1e9
for t, (bx, bw) in zip(TIMES, bars([(t[2], t[3]) for t in TIMES])):
    bx += left
    for s, sx, sw in segments(stretches(t[4], t[2], t[3]), bx, bw):
        rbox(sx, ty + 20, max(1, sw), 12, stage_tone(TONES[t[0]], s), alpha(INK, 0.08), 4)
    if t[6]:
        d.rectangle([bx - 1, ty + 19, bx + bw, ty + 32], outline=alpha(GOLD, 0.7))
    px = bx + max(0, (bw - 16) / 2)
    if px >= pic_right + 2:
        PICS[t[0]](px, ty, 16)
        pic_right = px + 16

# The cards (TimesStrip.Card), newest first.
cy = ty + 58
for t in reversed(TIMES):
    came = t[5]
    h = 24 + 18 + len(came) * 17 + 8
    rbox(30, cy, WIDTH - 60, h, RAISED, alpha(GOLD, 0.55) if t[6] else EDGE, 8)
    st_now = stage_now(t) if t[6] else 1
    small_pill(38, cy + 4, name_of(t), TONES[t[0]], st_now, t[0])
    span = (K("CC_Times_SpanNow", FROM="Day %d" % t[2]) if t[6] else K("CC_Times_Span", FROM="Day %d" % t[2], TO="Day %d" % t[3]))
    right = span + " · " + days_word(t[3] - t[2])
    text(WIDTH - 38, cy + 7, right, TINY, FAINT, anchor="ra")
    by = cy + 28
    for s, sx, sw in segments(stretches(t[4], t[2], t[3]), 38, 180):
        rbox(sx, by + 4, max(1, sw), 7, stage_tone(TONES[t[0]], s), alpha(INK, 0.08), 3)
    text(38 + 190, by + 1, stages_line(t), TINY, FAINT)
    ly = by + 18
    for day, s, lbl in came:
        disc(42 + 2.5, ly + 8.5, 2.5, stage_tone(TONES[t[0]], s))
        text(52, ly + 2, "Day %d: %s" % (day, lbl), TINY, INK)
        ly += 17
    cy += h + 6
y = top + hist_h + 12

# ---------------------------------------------------------------- 3. the Chronicle

section_label(24, y, "The Chronicle: each season opens with its times")
y += 18
rbox(16, y, WIDTH - 32, HEIGHT - y - 16, PANEL, EDGE, 10)
rail_x = 30 + 74 + 12
box(rail_x - 1, y + 10, 2, HEIGHT - y - 40, EDGE)
cy = y + 12
QUAD = ["Aprimay", "Jugust", "Septober", "Decembary"]


def season_head(cy, season, items):
    box(30, cy, WIDTH - 60, 26, PANEL)
    box(30, cy, WIDTH - 60, 1, alpha(HEAD, 0.25))
    label = "%s %d" % (QUAD[season % 4], 5500 + season // 4)
    text(34, cy + 13, label, SMALL, HEAD, anchor="lm")
    x = 34 + tw(label, SMALL) + 14
    for t, st in items:
        x += small_pill(x, cy + 5, pill_of(t, st), TONES[t[0]], st, t[0]) + 4
    return 26


def chron_line(cy, day, s, first, icon, color, zebra):
    if zebra:
        box(30, cy, WIDTH - 60, 26, (255, 255, 255, 6))
    if first:
        text(34, cy + 6, "Day %d" % day, TINY, FAINT)
    disc(rail_x, cy + 13, 10, RAISED)
    glyph(icon, rail_x - 7, cy + 6, 14, color)
    text(30 + 74 + 32, cy + 6, s, SMALL, INK)
    return 26


cy += season_head(cy, 17, [(TIMES[4], 1)])
cy += chron_line(cy, 258, "Bo fell ill with the plague; Harper sat with him through the night.", True, "CatHealth", SOUR, False)
cy += chron_line(cy, 256, "Traders from Kettleford said the sickness had reached their market.", True, "Visitor", COOL, True)
cy += season_head(cy, 16, [(TIMES[3], 2), (TIMES[4], 1)])
cy += chron_line(cy, 251, "Harper caught the flu.", True, "CatHealth", SOUR, False)
cy += chron_line(cy, 241, "The last of the wargs was driven off past the east fields.", True, "Raid", DANGER, True)
cy += chron_line(cy, 240, "Harper asked for a warm meal after the hunt.", True, "Wishes", FAINT, False)

img.save(OUT)
print("wrote " + os.path.relpath(OUT, ROOT))
