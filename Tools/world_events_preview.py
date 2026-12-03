#!/usr/bin/env python3
"""
A design preview of the region window's World events tab (Source/ColonyCouncil/UI/Region/WorldEventsView.cs and
WorldEventCards.cs), drawn with Pillow from a sample in Rimfolk's own look: the window's frame and its seven tabs, the
strip at the top, a running world event's card and the ended ones' rows, with the same layout, sizes and colours as the
code (the palette is read from UI/SkinMath.cs, the words from the English language file and the glyphs from
Textures/ColonyCouncil/Icons, so the preview follows them). It is not the game's own rendering: the fonts, the icons'
tinting and the text's wrapping are close, not exact.

The sample: the running world event is the player's own (their save, 3 December 2026): the timber rafts of Itla Lodge of
the Ergokainor Lanterns, begun on day 25, the colony buying a hundred logs for 40 silver on day 26. The foreman's name and
the two ended world events below it (market days at Kettleford, a sickness in the herds) are invented sample data, to show
the rows; so is the people's colour.

    python3 Tools/world_events_preview.py            # writes docs/world-events-preview.png

Needs Pillow.
"""
import math
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "world-events-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


# ---------------------------------------------------------------- the palette and the words, from the mod

skin = read("UI/SkinMath.cs")


def hexconst(text, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text)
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
GOOD, BAD, COOL, SOON, DANGER, DONE, WORLD = rgb(P["Ally"]), rgb(P["Foe"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Done"]), rgb(P["World"])
PEOPLE = rgb("#c9a15c")  # sample: the Ergokainor Lanterns' colour
PEOPLE2 = rgb("#8fb0c8")  # sample: the Ashfall Clans' colour

WORDS = {}
for f in ("Rimfolk_WorldSituations.xml", "Rimfolk_Windows.xml", "Rimfolk_Cards.xml", "Rimfolk_RegionMap.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, *args):
    s = WORDS[key]
    for i, a in enumerate(args):
        s = s.replace("{%d}" % i, str(a))
    return s


# ---------------------------------------------------------------- fonts and drawing helpers


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(19), font(24)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 24}

WIDTH = 1010
img = Image.new("RGB", (WIDTH, 3200), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def icon(name, x, y, size, color, rotate=0):
    key = (name, int(size), rotate)
    if key not in icon_cache:
        path = os.path.join(ICONS, name + ".png")
        im = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
        if im is not None and rotate:
            im = im.rotate(-rotate, resample=Image.BICUBIC)
        icon_cache[key] = im
    im = icon_cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, anchor="la", w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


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


def para_h(s, f, width):
    return len(wrap(s, f, width)) * LINE[f] if s else 0


def para(x, y, s, f=SMALL, c=INK, width=400, links=()):
    """Wrapped words; the names in `links` in link ink with a dotted line under them."""
    yy = y
    for ln in wrap(s, f, width):
        d.text((x, yy), ln, font=f, fill=c)
        for name in links:
            i = ln.find(name)
            if i >= 0:
                lx = x + tw(ln[:i], f)
                d.text((lx, yy), name, font=f, fill=LINK)
                for k in range(int(tw(name, f)) // 3):
                    box(lx + k * 3, yy + LINE[f] - 3, 1, 1, alpha(LINK, 0.7))
        yy += LINE[f]
    return yy - y


def box(x, y, w, h, c):
    if w > 0 and h > 0:
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)


def rbox(x, y, w, h, fill, edge=None, r=6):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge)


def disc(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c)


def ringc(cx, cy, r, c, w=2):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=w)


PILL_H = 18


def pill_w(label, icon_name=None, dot=False):
    return tw(label, TINY) + 12 + (14 if icon_name else 10 if dot else 0)


def pill(x, y, label, color, icon_name=None, dot=None):
    """A state chip: its icon or dot in its colour, its words in ink (UiKit.Pill)."""
    dot = color not in (INK, FAINT, DIM) if dot is None else dot
    w = pill_w(label, icon_name, dot and not icon_name)
    rbox(x, y, w, PILL_H, RAISED, EDGE, 8)
    tx = x + 6
    if icon_name:
        icon(icon_name, tx - 1, y + 3, 12, color)
        tx += 14
    elif dot:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 3, label, TINY, INK)
    return w


def pills(x, y, width, items):
    cx, cy = x, y
    for label, color, ic in items:
        w = pill_w(label, ic, not ic)
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + PILL_H + 4
        pill(cx, cy, label, color, ic)
        cx += w + 4
    return cy - y + PILL_H


def pills_h(width, items):
    cx, rows = 0, 1
    for label, color, ic in items:
        w = pill_w(label, ic, not ic)
        if cx > 0 and cx + w > width:
            cx, rows = 0, rows + 1
        cx += w + 4
    return rows * (PILL_H + 4) - 4


def heading(x, y, label):
    text(x, y + 3, label, TINY, HEAD)
    return 18


def fold_title(x, y, w, label, icon_name, count=None, icon_color=None):
    d.polygon([(x + 2, y + 8), (x + 10, y + 8), (x + 6, y + 14)], fill=DIM)
    icon(icon_name, x + 16, y + 3, 16, icon_color or HEAD)
    text(x + 38, y + 3, label, SMALL, HEAD)
    if count is not None:
        lw = tw(label, SMALL)
        rbox(x + 38 + lw + 6, y + 5, tw(count, TINY) + 12, 15, rgb("#33383d"), None, 7)
        text(x + 38 + lw + 12, y + 6, count, TINY, FAINT)
    box(x, y + 24, w, 1, alpha(EDGE, 0.8))
    return 32


def button(x, y, label, primary=False):
    w = tw(label, SMALL) + 28
    if primary:
        rbox(x, y, w, 26, GOLD, None, 6)
        text(x + w / 2, y + 13, label, SMALL, GROUND, "mm")
    else:
        rbox(x, y, w, 26, RAISED, EDGE, 6)
        text(x + w / 2, y + 13, label, SMALL, INK, "mm")
    return w


def people_chip(x, y, name, color):
    w = 22 + 10 + tw(name, SMALL)
    rbox(x, y, w, 22, alpha(color, 0.1), alpha(color, 0.35), 6)
    disc(x + 11, y + 11, 7, color)
    d.text((x + 26, y + 2), name, font=SMALL, fill=LINK)
    return w


def steps_line(x, y, words, at):
    """How far along (UiKit.StepsLine): a dot and a word each, the ones passed in done's colour, the one it is at lit."""
    for i, wd in enumerate(words):
        c = DONE if i < at else GOLD if i == at else DIM
        if i <= at:
            disc(x + 3, y + 9, 3, c)
        else:
            ringc(x + 3, y + 9, 3, c, 1)
        x += 9
        text(x, y + 3, wd, TINY, INK if i == at else FAINT if i < at else DIM)
        x += tw(wd, TINY) + 10


# ---------------------------------------------------------------- the sample (the player's running event; the rest invented)

FOREMAN = "Odric"  # sample: the foreman's name
PEOPLE_NAME = "Ergokainor Lanterns"
PLACE = "Itla Lodge"
NAME = "the timber rafts of Itla Lodge"
ABOUT = ("The Ergokainor Lanterns send their timber down the river to Itla Lodge every year on great rafts, with a hut on the biggest "
         "for the raftsmen to sleep in. This year's rafts are on the water now, and the river past the colony is their road.")
FOR_COLONY = ("The raftsmen of the Ergokainor Lanterns may tie up below the colony and camp a night at its water. Their foreman may offer "
              "the colony timber.")
CAMP = "The raftsmen of the Ergokainor Lanterns have tied up their rafts below the colony and come up to camp the night at its water."
SELL_TITLE = "Timber from the rafts"
SELL = ("%s, who poles the biggest raft, has come up to the gate with bark still on his hands. A hundred logs for 40 silver, he says, "
        "and the raftsmen will carry them up from the water." % FOREMAN)
ANSWER = "Buy a hundred logs (40 silver)"
OUTCOME = "%s is paid at the gate, and the logs are set down there." % FOREMAN
GOODWILL = "+1 goodwill with Ergokainor Lanterns"
ENDING = "The timber rafts of Itla Lodge reaches Itla Lodge"


def lead(t, mx=240):
    """WorldEventsMath.Lead: the first paragraph when it fits, else the sentences that fit."""
    if len(t) <= mx:
        return None
    if "\n\n" in t and t.index("\n\n") <= mx:
        return t[: t.index("\n\n")]
    cut = -1
    for i in range(min(len(t) - 1, mx)):
        if t[i] in ".?!" and t[i + 1] in " \n":
            cut = i
    return t[: cut + 1] if cut > 0 else t[: t.rfind(" ", 0, mx)] + "..."


# ---------------------------------------------------------------- the window

d.rectangle([0, 0, WIDTH - 1, 3199], fill=GROUND, outline=EDGE)
icon("World", 12, 8, 20, GOLD)
text(40, 10, "Region", SMALL, INK)
cx = WIDTH - 12
for name in ("Plan", "Defenses", "World", "Council"):
    cx -= 24
    icon(name, cx, 6, 22, GOLD if name == "World" else FAINT)
    cx -= 6
cx -= 14
for name in ("Almanac", "Pin", "Inbox", "Search", "Forward", "Back"):
    cx -= 24
    icon(name, cx + 2, 8, 18, FAINT)
    cx -= 6
tabs = [("Map", "World"), ("Weather", "Weather"), ("Peoples", "Trust"), ("Here and away", "Away"), (K("CC_Tab_Events"), "WorldEvent"), ("Gods' book", "Journal"),
        ("History", "History")]
bx, by = 10, 36
body_w = WIDTH - 20
rbox(bx, by + 34, body_w, 3200 - by - 34 - 10, PANEL, EDGE, 8)
tx = bx + 8
for label, ic in tabs:
    w = max(64, min(240, tw(label, SMALL) + 28 + 24))
    lit = label == K("CC_Tab_Events")
    if lit:
        d.rounded_rectangle([tx, by + 2, tx + w, by + 40], radius=8, fill=PANEL, outline=EDGE)
        box(tx + 1, by + 34, w - 1, 6, PANEL)
        rbox(tx + 8, by + 3, w - 16, 2, GOLD, None, 2)
    x0 = tx + w / 2 - (16 + 6 + tw(label, SMALL)) / 2
    icon(ic, x0, by + 11, 16, GOLD if lit else FAINT)
    text(x0 + 22, by + 10, label, SMALL, INK if lit else FAINT)
    tx += w + 4

# ---------------------------------------------------------------- the view's header and the strip

X0 = bx + 12
Y = by + 34 + 12
CW = body_w - 24 - 16  # the scroll view's width
icon("WorldEvent", X0 + 1, Y + 6, 32, GOLD)
text(X0 + 42, Y + 4, K("CC_Tab_Events"), BIG, INK)
text(X0 + 42, Y + 32, K("CC_WEv_Line"), SMALL, FAINT)
text(X0 + CW + 16 - 40, Y + 6, K("CC_WEv_Stat", 1), MEDIUM, GOLD, "ra")
rbox(X0 + CW + 16 - 30, Y + 6, 24, 24, RAISED, EDGE, 8)
text(X0 + CW + 16 - 18, Y + 18, "?", SMALL, FAINT, "mm")
box(X0, Y + 55, CW + 16, 1, alpha(EDGE, 0.8))
rbox(X0, Y + 54, 34, 3, GOLD, None, 2)
Y += 62


def strip_chip(x, y, icon_name, color, label, goes=True):
    w = tw(label, SMALL) + 40
    rbox(x, y, w, 26, RAISED, EDGE, 12)
    icon(icon_name, x + 9, y + 5, 16, color)
    text(x + 30, y + 5, label, SMALL, INK if goes else FAINT)
    return w + 8


sx = X0
sx += strip_chip(sx, Y, "WorldEvent", WORLD, K("CC_WEv_Stat", 1))
sx += strip_chip(sx, Y, "WevTookPart", DONE, K("CC_WEv_SumNoneWaiting"), False)
sx += strip_chip(sx, Y, "History", FAINT, K("CC_WEv_SumOverLately", 2, 2))
Y += 26 + 8
rbox(X0 + CW + 6, Y, 6, 420, alpha(EDGE, 0.9), None, 3)  # the scrollbar, at the top

# ---------------------------------------------------------------- a running world event's card (UI/Region/WorldEventCards.cs)

PAD, GLYPH, TITLE_X, HEADING_H, GAP, COL_GAP = 12, 36, 12 + 36 + 12, 18, 10, 20
DAY_W, LINE_X, MARK_X, SKETCH = 48, 58, 72, 84


def badge(x, y, size, name, color):
    disc(x + size / 2, y + size / 2, size / 2, rgb("#1e2124"))
    ringc(x + size / 2, y + size / 2, size / 2 - 1, alpha(color, 0.85), 2)
    s = size - 2 * round(size * 0.24)
    icon(name, x + (size - s) / 2, y + (size - s) / 2, s, color)


def card_head(x, y, w, status_word, status_icon, status_color, phase):
    badge(x + PAD, y + PAD, GLYPH, "WevTrade", WORLD)
    right = x + w - PAD
    chip_w = 22 + 10 + tw(PEOPLE_NAME, SMALL)
    people_chip(right - chip_w, y + PAD + 3, PEOPLE_NAME, PEOPLE)
    pw = pill_w(status_word, status_icon)
    px = right - chip_w - 8 - pw
    pill(px, y + PAD + 3 + 2, status_word, status_color, status_icon)
    text(x + TITLE_X, y + PAD - 1, NAME[0].upper() + NAME[1:], MEDIUM, HEAD, w=px - 10 - (x + TITLE_X))
    text(x + TITLE_X, y + PAD + 30, K("CC_WEv_SubKind", "The timber rafts", K("CC_WEv_Began", 25, 6)), TINY, FAINT)
    steps_line(x + TITLE_X, y + PAD + 46, [K("CC_WEv_Phase_" + p) for p in ("Began", "AWhile", "SomeDays", "NearEnd")], phase)
    return PAD + 28 + 18 + 18 + 6


def line_mark(x, y, cw, kind, day=None, title=None, body=None, answer=None, chips=(), under=False, open_q=False, quiet=False, ending=False, measure=False):
    """One mark on the line: its day, its dot, its title, an answer's pill, its words and its chips. Returns its height."""
    h = 0
    th = para_h(title, SMALL, cw) if title else 0
    ah = (PILL_H + 4) if answer else 0
    f = TINY if quiet else SMALL
    bh = para_h(body, f, cw) if body else 0
    chh = pills_h(cw, chips) + 4 if chips else 0
    h = max(20, th + ah + bh + chh) + (6 if under else 10)
    if measure:
        return h
    lx, cx = x + LINE_X, x + MARK_X
    if day:
        text(x + DAY_W, y + 3, day, TINY, FAINT, "ra")
    cy = y + 8
    ground = RAISED
    if kind == "began":
        disc(lx, cy, 9, ground)
        disc(lx, cy, 6, WORLD)
    elif kind == "message":
        disc(lx, cy, 4, ground)
        disc(lx, cy, 3, alpha(WORLD, 0.8))
    elif kind == "answer":
        disc(lx, cy, 7, ground)
        disc(lx, cy, 5, GOLD)
    elif kind in ("coming", "ending"):
        disc(lx, cy, 7, ground)
        ringc(lx, cy, 5, FAINT if ending else DIM, 1)
    else:
        disc(lx, cy, 7, ground)
        ringc(lx, cy, 5, SOON if open_q else WORLD, 2)
        if open_q:
            ringc(lx, cy, 8, alpha(SOON, 0.5), 1)
    yy = y
    if title:
        yy += para(cx, yy, title, SMALL, HEAD if kind == "began" else INK, cw)
    if answer:
        lead_w = tw(K("CC_WEv_AnswerLead"), TINY)
        text(cx, yy + 3, K("CC_WEv_AnswerLead"), TINY, FAINT)
        pill(cx + lead_w + 6, yy, answer, GOLD)
        yy += PILL_H + 4
    if body:
        yy += para(cx, yy, body, f, INK if ending else DIM if quiet else FAINT, cw)
    if chips:
        pills(cx, yy + 2, cw, chips)
    return h


def sketch(x, y, px, py, half, beyond=True):
    """The small sketch of the region map's square: home in the middle, north up, the place or an arrow toward it."""
    rbox(x, y, SKETCH, SKETCH, GROUND, EDGE, 6)
    mid = (x + SKETCH / 2, y + SKETCH / 2)
    box(x + 8, mid[1], SKETCH - 16, 1, alpha(INK, 0.08))
    box(mid[0], y + 8, 1, SKETCH - 16, alpha(INK, 0.08))
    text(mid[0], y + 5, "N", TINY, DIM, "mm")
    # WorldEventsMath.SketchPoint: past the map, on its edge toward the place.
    r = SKETCH / 2 - 8
    dx, dy = px, -py
    t = min(r / abs(dx) if dx else 1e9, r / abs(dy) if dy else 1e9)
    ex, ey = mid[0] + dx * t, mid[1] + dy * t
    ln = math.hypot(ex - mid[0], ey - mid[1])
    ux, uy = (ex - mid[0]) / ln, (ey - mid[1]) / ln
    s = 8
    while s < ln - 10:
        box(mid[0] + ux * s - 1, mid[1] + uy * s - 1, 2, 2, alpha(WORLD, 0.7))
        s += 6
    disc(ex, ey, 9, GROUND)
    ringc(ex, ey, 9, WORLD, 2)
    icon("Forward", ex - 5, ey - 5, 10, WORLD, rotate=math.degrees(math.atan2(ey - mid[1], ex - mid[0])))
    disc(mid[0], mid[1], 6, GROUND)
    disc(mid[0], mid[1], 4, GOLD)


def running_card(x, y, w):
    inner = w - 2 * PAD
    side = max(250, min(330, inner * 0.34))
    main = inner - side - COL_GAP
    cw = main - MARK_X
    about = lead(ABOUT) or ABOUT
    chips = [("-40 silver", BAD, "TrendDown"), ("+100 wood", GOOD, "TrendUp"), (GOODWILL, GOOD, "TrendUp")]
    marks = [
        dict(kind="began", day=K("CC_WEv_Day", 25), title=K("CC_WEv_ItBegan")),
        dict(kind="message", day=K("CC_WEv_Day", 26), body=CAMP),
        dict(kind="question", title=SELL_TITLE, body=SELL),
        dict(kind="answer", under=True, answer=ANSWER, body=OUTCOME, chips=chips),
    ]
    coming = [dict(kind="ending", body=ENDING, ending=True)]
    # Measure as the code does.
    head_h = PAD + 28 + 18 + 18 + 6
    about_h = HEADING_H + para_h(about, SMALL, main) + (20 if lead(ABOUT) else 0) + GAP
    for_h = HEADING_H + para_h(FOR_COLONY, SMALL, main) + GAP
    line_h = HEADING_H + sum(line_mark(0, 0, cw, measure=True, **m) for m in marks) + 18 + sum(line_mark(0, 0, cw, measure=True, **m) for m in coming) + GAP
    where_text = K("CC_WEv_AtTown", PLACE, K("CC_Card_Kind_Town").replace("{PEOPLE}", PEOPLE_NAME))
    far = K("CC_Region_Days", "5.4 days", 38) + " " + K("CC_WEv_Toward", WORDS["CC_WS_Dir_NE"])
    beyond = K("CC_WEv_Beyond", 20)
    stw = side - SKETCH - 10
    words_h = para_h(where_text, SMALL, stw) + para_h(far, TINY, stw) + 2 + para_h(beyond, TINY, stw) + 2
    where_h = HEADING_H + max(SKETCH, words_h) + 6 + 26 + GAP
    who = K("CC_WEv_Named", FOREMAN)
    who_h = HEADING_H + para_h(who, SMALL, side) + GAP
    part = K("CC_WS_ColonyPart", "bought timber from " + NAME) + "\n" + K("CC_WEv_Part_Once")
    part_h = HEADING_H + para_h(part, SMALL, side) + GAP
    main_h = about_h + for_h + line_h
    side_h = where_h + who_h + part_h
    h = head_h + 8 + max(main_h, side_h) + PAD - GAP + 4
    # The card.
    rbox(x, y, w, h, RAISED, EDGE, 8)
    rbox(x + 3, y + 6, 3, h - 12, alpha(WORLD, 0.85), None, 2)
    card_head(x, y, w, K("CC_WEv_Status_UnderWay"), "WorldEvent", WORLD, 2)
    yy = y + head_h
    box(x + PAD, yy, inner, 1, alpha(EDGE, 0.9))
    yy += 8
    mx, my = x + PAD, yy
    # What it is about, and what it means for the colony.
    my += heading(mx, my, K("CC_WEv_About"))
    my += para(mx, my, about, SMALL, INK, main)
    if lead(ABOUT):
        text(mx, my + 4, K("CC_WEv_ReadAll"), TINY, LINK)
        for k in range(int(tw(K("CC_WEv_ReadAll"), TINY)) // 3):
            box(mx + k * 3, my + 17, 1, 1, alpha(LINK, 0.7))
        my += 20
    my += GAP
    my += heading(mx, my, K("CC_WEv_ForColony"))
    my += para(mx, my, FOR_COLONY, SMALL, INK, main) + GAP
    # The facts' column.
    sx_ = x + PAD + main + COL_GAP
    box(sx_ - 10, yy - 4, side + 10, side_h, alpha(INK, 0.025))
    box(sx_ - 10, yy - 4, 1, side_h, alpha(EDGE, 0.9))
    sy_ = yy
    sy_ += heading(sx_, sy_, K("CC_WEv_Where"))
    sketch(sx_, sy_, 31, 27, 21)
    ty = sy_
    ty += para(sx_ + SKETCH + 10, ty, where_text, SMALL, INK, stw, links=(PLACE, PEOPLE_NAME))
    ty += para(sx_ + SKETCH + 10, ty + 2, far, TINY, FAINT, stw) + 2
    para(sx_ + SKETCH + 10, ty + 2, beyond, TINY, DIM, stw)
    button(sx_, yy + where_h - GAP - 26, K("CC_WEv_ShowOnMap"))
    sy_ = yy + where_h
    sy_ += heading(sx_, sy_, K("CC_WEv_Who"))
    sy_ += para(sx_, sy_, who, SMALL, INK, side, links=(FOREMAN,)) + GAP
    sy_ += heading(sx_, sy_, K("CC_WEv_Part"))
    para(sx_, sy_, part, SMALL, INK, side)
    # The line: what happened, solid; what may come, dashed.
    my += heading(mx, my, K("CC_WEv_Happened"))
    lx = mx + LINE_X
    first = my + 8
    tops = []
    t = my
    for m in marks:
        tops.append(t)
        t += line_mark(0, 0, cw, measure=True, **m)
    last = tops[-1] + 8
    box(lx - 1, first, 2, last - first, alpha(WORLD, 0.45))
    end = t + 18 + 8
    s = last + 6
    while s < end - 4:
        box(lx - 1, s, 2, min(4, end - s), alpha(WORLD, 0.35))
        s += 7
    for m, top in zip(marks, tops):
        line_mark(mx, top, cw, **m)
    text(mx + MARK_X, t + 3, K("CC_WEv_MayEnd"), TINY, HEAD)
    t += 18
    for m in coming:
        t += line_mark(mx, t, cw, **m)
    return h


Y += fold_title(X0, Y, CW, K("CC_WEv_Running"), "WorldEvent", "1", WORLD)
Y += 4
Y += running_card(X0, Y, CW) + 10 + 8

# ---------------------------------------------------------------- the ended ones (invented sample rows)

Y += fold_title(X0, Y, CW, K("CC_WEv_Over"), "History", "2")
Y += 2
text(X0 + 4, Y + 9, K("CC_WEv_SeasonHead", "Jugust", 5500), TINY, HEAD)
box(X0 + 4, Y + 22, CW - 8, 1, alpha(EDGE, 0.9))
Y += 26
ROW_H, LABEL_W = 32, 120


def ended_row(x, y, w, index, part_icon, part_color, kind_icon, title, days, chips, unfolded=None):
    rows_h = ROW_H
    if unfolded:
        tw_ = w - 54 - LABEL_W - 12
        parts = [(K("CC_WEv_Ended"), unfolded[0], INK), (K("CC_WEv_CameOf"), unfolded[1], INK), (K("CC_WEv_Where"), unfolded[2], FAINT)]
        hs = [max(18, para_h(p[1], SMALL, tw_)) for p in parts]
        rows_h += 4 + hs[0] + 6 + hs[1] + 6 + hs[2] + 6 + 26 + 10
        box(x, y, w, rows_h, alpha(INK, 0.03))
    if index % 2 == 1:
        box(x, y, w, ROW_H, alpha(INK, 0.025))
    icon(part_icon, x + 8, y + 8, 16, part_color)
    icon(kind_icon, x + 30, y + 8, 16, alpha(WORLD, 0.85))
    right = x + w - 6
    d.polygon([(right - 12, y + 13), (right - 2, y + 13), (right - 7, y + 19)] if unfolded else [(right - 10, y + 11), (right - 4, y + 16), (right - 10, y + 21)],
              fill=DIM)
    right -= 20
    text(right, y + 10, days, TINY, FAINT, "ra")
    right -= tw(days, TINY) + 4 + 10
    cx = right - sum(pill_w(label, ic) + 4 for label, color, ic in chips)
    px = cx
    for label, color, ic in chips:
        px += pill(px, y + 7, label, color, ic) + 4
    text(x + 54, y + 8, title, SMALL, INK, w=cx - 6 - x - 54)
    if unfolded:
        tw_ = w - 54 - LABEL_W - 12
        yy = y + ROW_H + 4
        for (label, body, color), hh in zip(parts, hs):
            text(x + 54, yy + 3, label, TINY, HEAD)
            para(x + 54 + LABEL_W, yy, body, SMALL, color, tw_, links=("Ashfall Clans", "Kettleford", "Vel Mora"))
            yy += hh + 6
        button(x + 54 + LABEL_W, yy, K("CC_WEv_ShowOnMap"))
    return rows_h


Y += ended_row(X0, Y, CW, 0, "Heart", GOLD, "WevHardship", "A sickness in the herds", K("CC_WEv_RanShort", 21, 28),
               [("-4 herbal medicine", BAD, "TrendDown"), ("+6 goodwill with Ashfall Clans", GOOD, "TrendUp")],
               ("The murrain has burned out: The herds of the Ashfall Clans are grazing again, fewer than before.",
                K("CC_WS_YourPart", "sent herbal medicine to Vel Mora") + "\n" + K("CC_WEv_Helped", "Ashfall Clans") + "\n"
                + K("CC_WEv_Changed", "+6 goodwill with Ashfall Clans"),
                K("CC_WEv_AtTown", "Vel Mora", "a town of the Ashfall Clans")))
Y += ended_row(X0, Y, CW, 1, "WevTookPart", GOLD, "WevTrade", "Market days at Kettleford", K("CC_WEv_RanShort", 20, 24),
               [("+2 goodwill with Ashfall Clans", GOOD, "TrendUp"), ("+6 prosperity at Kettleford", GOOD, "TrendUp")])
Y += 24

# ---------------------------------------------------------------- the same card while a question waits (day 26)

text(X0, Y, "The same card on day 26, while the foreman's question waited for the colony's answer:", SMALL, FAINT)
Y += 24
w = CW
inner = w - 2 * PAD
side = max(250, min(330, inner * 0.34))
main = inner - side - COL_GAP
cw = main - MARK_X
band_line = K("CC_WEv_Waiting", SELL_TITLE)
marks = [dict(kind="message", day=K("CC_WEv_Day", 26), body=CAMP), dict(kind="question", title=SELL_TITLE, body=SELL, open_q=True)]
line_h = HEADING_H + sum(line_mark(0, 0, cw, measure=True, **m) for m in marks)
h = (PAD + 28 + 18 + 18 + 6) + 8 + 40 + GAP + line_h + PAD
rbox(X0, Y, w, h, RAISED, EDGE, 8)
rbox(X0 + 3, Y + 6, 3, h - 12, alpha(WORLD, 0.85), None, 2)
head_h = card_head(X0, Y, w, K("CC_WEv_Status_Waiting"), "Inbox", SOON, 1)
yy = Y + head_h
box(X0 + PAD, yy, inner, 1, alpha(EDGE, 0.9))
yy += 8
rbox(X0 + PAD, yy, inner, 40, alpha(SOON, 0.09), alpha(SOON, 0.45), 6)
icon("Inbox", X0 + PAD + 10, yy + 11, 18, SOON)
text(X0 + PAD + 36, yy + 11, band_line, SMALL, INK)
bw = max(120, tw(K("CC_WEv_OpenLetter"), SMALL) + 28)
rbox(X0 + PAD + inner - bw - 8, yy + 7, bw, 26, GOLD, None, 6)
text(X0 + PAD + inner - bw / 2 - 8, yy + 20, K("CC_WEv_OpenLetter"), SMALL, GROUND, "mm")
yy += 40 + GAP
yy += heading(X0 + PAD, yy, K("CC_WEv_Happened"))
lx = X0 + PAD + LINE_X
t = yy
tops = []
for m in marks:
    tops.append(t)
    t += line_mark(0, 0, cw, measure=True, **m)
box(lx - 1, yy + 8, 2, tops[-1] - yy, alpha(WORLD, 0.45))
for m, top in zip(marks, tops):
    line_mark(X0 + PAD, top, cw, **m)
Y += h + 16

text(X0, Y, "A design preview from sample data, not the game's own rendering. The running world event is the player's own (the timber rafts "
     "of Itla Lodge);", TINY, DIM)
text(X0, Y + 14, "the foreman's name, the people's colour and the two ended world events are invented to show the rows.", TINY, DIM)
Y += 34

final = img.crop((0, 0, WIDTH, int(Y) + 12))
ImageDraw.Draw(final).rectangle([0, 0, WIDTH - 1, int(Y) + 11], outline=EDGE)
final.save(OUT, optimize=True)
print("wrote %s (%d by %d): a design preview of the World events tab, not the game's own rendering" % (os.path.relpath(OUT, ROOT), WIDTH, int(Y) + 12))
