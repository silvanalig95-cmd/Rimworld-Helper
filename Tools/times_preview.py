#!/usr/bin/env python3
"""
A design preview of how the times show (docs/the-times-proposals.md, C; Source/ColonyCouncil/Story/Times/TimesShow.cs and
UI/Region/TimesStrip.cs), drawn with Pillow from a sample in Rimfolk's own look: the World events strip with the time now
as a pill and its tooltip; the messages of a time's story (its opening with the sign on the map, its turning point, its
ending); the History page's strip, its "The times" section with the track of the times kept (each turning point marked,
a time that came of the one before joined to it) and a card for each with its story's rows; and the Chronicle's seasons,
each opened with its heading and its times. The layout, sizes and colours follow the code (the palette is read from
UI/SkinMath.cs and UI/WeatherChartMath.cs, the words from Languages/English/Keyed/Rimfolk_Times.xml and
Rimfolk_Times_Stories.xml, the glyphs from Textures/ColonyCouncil), and the stretches and bars are laid out by the same
rules as TimesShowMath (Bars, Segments, StageWithin), written again here. It is not the game's own rendering: the game's own pictures (the medicine,
the people's icon, the animal, silver) are drawn as simple stand-ins, since their textures are the game's and not in this
repository, and the fonts and wrapping are close, not exact.

The sample is invented: a long winter, the starving winter's beasts that came of it (a dead muffalo at the edge of the
land as it began), a border war with the Ashfall Clans that ended in a feud, and now the sickness the refugees from
Kettleford carried, which came of that war and has turned, from day 140 to day 260.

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
for f in ("Rimfolk_Times_Stories.xml", "Rimfolk_WorldSituations.xml", "Rimfolk_Windows.xml"):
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
WIDTH, HEIGHT = 1010, 1890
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
TIMES = [  # key, people, start, end, marks [(stage, day)], came [(day, stage, label)], running, its story
    ("weather", None, 140, 171, [(0, 140), (1, 144), (2, 165)], [(143, 0, "First snow"), (147, 1, "Cold snap"), (156, 1, "Drifted in"), (167, 2, "The thaw")], False,
     dict(variant="winter", cause=None, turn=152, how="held", outcome="passed", followed=None)),
    ("beasts", None, 173, 197, [(0, 173), (1, 177), (2, 192)], [(174, 0, "Wild animals at the pens"), (179, 1, "Manhunter pack"), (194, 2, "Pelt buyer")], False,
     dict(variant="winter", cause="muffalo", turn=184, how="held", outcome="movedon", followed="weather")),
    ("war", "the Ashfall Clans", 199, 230, [(0, 199), (1, 204), (2, 224)], [(201, 0, "A dispute over land"), (206, 1, "Raid"), (214, 1, "War camp"), (226, 2, "Envoy")], False,
     dict(variant="border", cause=None, turn=214, how="hurt", outcome="feud", followed=None)),
    ("sickness", None, 232, NOW, [(0, 232), (1, 238)], [(234, 0, "Wounded stranger"), (240, 1, "Plague"), (251, 1, "Field sickhouse")], True,
     dict(variant="refugees", cause="Kettleford", turn=250, how="hurt", outcome=None, followed="war")),
]


def SW(t, key):
    """TimesShow.StoryWord: a story's word with the people and what its cause named."""
    cause = t[7]["cause"] or K("CC_Times_Cause_" + (CAUSE_KIND.get((t[0], t[7]["variant"])) or "none"))
    article = "an " if cause[:1].lower() in "aeiou" else "a "
    return K(key, PEOPLE=t[1] or "", CAUSE=cause, ACAUSE=article + cause)


CAUSE_KIND = {("sickness", "refugees"): "fallingTown", ("war", "border"): "people"}


def vkey(t, part):
    return "CC_Times_V_%s_%s_%s" % (t[0], t[7]["variant"], part)


def turn_words(t):
    """TimesShow.TurnWords: the cause's turn, and how it went."""
    return SW(t, vkey(t, "Turn")) + " " + SW(t, "CC_Times_TurnHow_%s_%s" % (t[0], t[7]["how"]))


def end_words(t):
    return SW(t, "CC_Times_End_%s_%s_Tell" % (t[0], t[7]["outcome"])) if t[7]["outcome"] else None


def came_of(t, i):
    f = t[7]["followed"]
    return SW(TIMES[i - 1], vkey(TIMES[i - 1], "Name")) if f and i > 0 and TIMES[i - 1][0] == f else None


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
    n = SW(t, vkey(t, "Name"))
    return n[:1].upper() + n[1:]


def pill_of(t, stage):
    """TimesShow.PillWord: the cause's pill, its ending's in its after."""
    if stage == 2 and t[7]["outcome"]:
        return SW(t, "CC_Times_End_%s_%s_Pill" % (t[0], t[7]["outcome"]))
    return SW(t, vkey(t, "Pill"))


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
rbox(16, y, WIDTH - 32, 330, PANEL, EDGE, 10)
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
tip_x = WIDTH - 32 - 560
tooltip(tip_x, sy + 34, 550, [
    (SMALL, HEAD, name_of(t_now)),
    (TINY, FAINT, K("CC_Times_StripTip")),
    (TINY, INK, ""),
    (SMALL, INK, SW(t_now, vkey(t_now, "Tell_heart"))),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_Why", WHY=SW(t_now, vkey(t_now, "Why")))),
    (SMALL, INK, K("CC_Times_CameOf", TIME=came_of(t_now, len(TIMES) - 1))),
    (SMALL, INK, K("CC_Times_TurnLine", TURN=SW(t_now, vkey(t_now, "Turn")))),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_SpanNow", FROM="Day %d" % t_now[2])[:1].upper() + K("CC_Times_SpanNow", FROM="Day %d" % t_now[2])[1:]),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_Now_Sick", LIST="Harper and Bo")),
    (TINY, INK, ""),
    (SMALL, INK, K("CC_Times_Came_Plain", LIST="Flu and Plague")),
    (TINY, INK, ""),
    (TINY, FAINT, K("CC_Times_PillClick")),
])
# A colonist, in passing: the story's own line first where one fits (Rimfolk_Pool_SayTimesStories).
mx, my = 30, sy + 50
section_label(mx, my, "A colonist, in passing")
bubble = "The people fleeing Kettleford are sick, and I can't blame them for coming here."
rbox(mx, my + 18, tw(bubble, TINY) + 24, 26, (240, 240, 232, 235), None, 12)
text(mx + 12, my + 31, bubble, TINY, (30, 30, 30, 255), anchor="lm")
section_label(mx, my + 62, "A trader at the gate")
talk = ["They: The roads are full of people fleeing Kettleford,", "and many of them are sick.", "Us: We've had some knock at our door."]
for i, line in enumerate(talk):
    text(mx, my + 80 + i * 16, line, TINY, INK if i < 2 else FAINT)
y += 342

# ---------------------------------------------------------------- 1b. the messages, one for each beat of a story

section_label(24, y, "The messages, one for each beat (behind \"%s\")" % K("CC_Settings_TimesSay"))
y += 18
beasts, war = TIMES[1], TIMES[2]
beats = [
    ("As it begins: the cause, and its sign on the map", SW(beasts, vkey(beasts, "Tell_early")), "A click goes to the dead muffalo at the edge of the colony's land."),
    ("Its turning point, read from what happened", turn_words(t_now), "A click goes to someone sick."),
    ("As it ends: how it ended", end_words(war), "The ending a war may have: peace, beaten, the raids stopped, or a feud."),
]
for label, msg, note in beats:
    text(30, y, label, TINY, DIM)
    rbox(30, y + 15, min(WIDTH - 60, tw(msg, SMALL) + 20), 28, (24, 26, 28, 235), None, 4)
    text(40, y + 29, msg, SMALL, INK, w=WIDTH - 80, anchor="lm")
    text(30, y + 47, note, TINY, FAINT)
    y += 68
y += 6

# ---------------------------------------------------------------- 2. the History page

section_label(24, y, "History: the strip, then the times")
y += 18
top = y
def story_rows(t, i):
    """TimesStrip.StoryRows: why it came, what it came of, its turning point, how it ended."""
    rows = [(K("CC_Times_Card_Why"), SW(t, vkey(t, "Why")), False)]
    if came_of(t, i):
        rows.append((K("CC_Times_Card_CameOf"), came_of(t, i), False))
    if t[7]["turn"]:
        rows.append((K("CC_Times_Card_Turn") + ", Day %d" % t[7]["turn"], turn_words(t), True))
    if end_words(t) and not t[6]:
        rows.append((K("CC_Times_Card_End"), end_words(t), False))
    return rows


cards_h = sum(24 + 18 + (len(story_rows(t, i)) + len(t[5])) * 17 + 8 + 6 for i, t in enumerate(TIMES))  # TimesStrip.CardHeight and CardGap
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
def turn_mark(cx, cy, tone):
    """TimesStrip.TurnMark: a small ring in ink with the time's colour inside."""
    disc(cx, cy, 4, INK)
    disc(cx, cy, 2.5, tone)


pic_right = -1e9
last = None
for i, (t, (bx, bw)) in enumerate(zip(TIMES, bars([(t[2], t[3]) for t in TIMES]))):
    bx += left
    for s, sx, sw in segments(stretches(t[4], t[2], t[3]), bx, bw):
        rbox(sx, ty + 20, max(1, sw), 12, stage_tone(TONES[t[0]], s), alpha(INK, 0.08), 4)
    if t[6]:
        d.rectangle([bx - 1, ty + 19, bx + bw, ty + 32], outline=alpha(GOLD, 0.7))
    if t[7]["turn"]:
        turn_mark(bx + bw * (t[7]["turn"] - t[2]) / float(t[3] - t[2]), ty + 26, TONES[t[0]])
    # TimesStrip.Link: down from the one before, across, up into the one that came of it.
    if last is not None and came_of(t, i):
        lx0, lx1, ly = max(last[0] + 2, last[0] + last[1] - 6), min(bx + bw - 2, bx + 6), ty + 32 + 2
        col = alpha(GOLD, 0.75)
        box(lx0, ty + 32, 1, 3, col)
        box(lx0, ly, lx1 - lx0 + 1, 1, col)
        box(lx1, ty + 32, 1, 3, col)
    last = (bx, bw)
    px = bx + max(0, (bw - 16) / 2)
    if px >= pic_right + 2:
        PICS[t[0]](px, ty, 16)
        pic_right = px + 16

# The cards (TimesStrip.Card), newest first.
cy = ty + 58
for i, t in reversed(list(enumerate(TIMES))):
    came = t[5]
    rows = story_rows(t, i)
    h = 24 + 18 + (len(rows) + len(came)) * 17 + 8
    rbox(30, cy, WIDTH - 60, h, RAISED, alpha(GOLD, 0.55) if t[6] else EDGE, 8)
    st_now = stage_now(t) if t[6] else 1
    small_pill(38, cy + 4, name_of(t), TONES[t[0]], st_now, t[0])
    span = (K("CC_Times_SpanNow", FROM="Day %d" % t[2]) if t[6] else K("CC_Times_Span", FROM="Day %d" % t[2], TO="Day %d" % t[3]))
    right = span + " · " + days_word(t[3] - t[2])
    text(WIDTH - 38, cy + 7, right, TINY, FAINT, anchor="ra")
    by = cy + 28
    for s, sx, sw in segments(stretches(t[4], t[2], t[3]), 38, 180):
        rbox(sx, by + 4, max(1, sw), 7, stage_tone(TONES[t[0]], s), alpha(INK, 0.08), 3)
    if t[7]["turn"]:
        turn_mark(38 + 180 * (t[7]["turn"] - t[2]) / float(t[3] - t[2]), by + 7.5, TONES[t[0]])
    text(38 + 190, by + 1, stages_line(t), TINY, FAINT)
    ly = by + 18
    # TimesStrip.StoryRow: its word in faint ink, the words beside it.
    for word, words, turn in rows:
        if turn:
            turn_mark(38 + 4.5, ly + 8.5, TONES[t[0]])
        else:
            disc(38 + 4.5, ly + 8.5, 1.5, FAINT)
        ww = tw(word, TINY) + 6
        text(52, ly + 2, word, TINY, FAINT)
        text(52 + ww + 4, ly + 2, words, TINY, INK, w=WIDTH - 60 - 30 - ww - 20)
        ly += 17
    for day, s, lbl in came:
        disc(42 + 2.5, ly + 8.5, 2.5, stage_tone(TONES[t[0]], s))
        first = "Day %d: %s " % (day, lbl)
        text(52, ly + 2, first, TINY, INK)
        text(52 + tw(first, TINY), ly + 2, "(" + SW(t, vkey(t, "Came_" + STAGES[s])) + ")", TINY, FAINT)
        ly += 17
    cy += h + 6
y = top + hist_h + 12

# ---------------------------------------------------------------- 3. the Chronicle

section_label(24, y, "The Chronicle: every season opens with its heading, its times as pills where it had any")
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


cy += season_head(cy, 17, [(TIMES[3], 1)])
cy += chron_line(cy, 258, "Bo fell ill with the plague; Harper sat with him through the night.", True, "CatHealth", SOUR, False)
cy += chron_line(cy, 250, turn_words(TIMES[3]), True, "WorldEvent", WORLD, True)
cy += season_head(cy, 15, [(TIMES[2], 2), (TIMES[3], 0)])
cy += chron_line(cy, 232, SW(TIMES[3], vkey(TIMES[3], "Tell_early")), True, "WorldEvent", WORLD, False)
cy += chron_line(cy, 230, end_words(TIMES[2]), True, "WorldEvent", WORLD, True)
text(rail_x + 20, cy + 4, "…", SMALL, FAINT)
cy += 26
cy += season_head(cy, 8, [])
cy += chron_line(cy, 133, "Harper asked for a warm meal after the hunt.", True, "Wishes", FAINT, False)

img.save(OUT)
print("wrote " + os.path.relpath(OUT, ROOT))
