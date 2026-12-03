#!/usr/bin/env python3
"""
A design preview of the review of the council window's People pages and This week (docs/ui-review/council-people.md),
drawn with Pillow in Rimfolk's own look, each part as it was (Before) above as it is now (After): the People table's trust,
strain, wish and story cells; This week's How people are rows; the Moods page's sources; the Bonds page's vendettas and
nemeses; the Faiths page's shares and a faith's card; the Renown page's people. The palette is read from UI/SkinMath.cs,
the words from the English language files and Rimfolk's glyphs from Textures/ColonyCouncil/Icons, so the preview follows
them. The game's own pictures (the pirates' icon, a warg, the memes Ritualist, Nature primacy and Loyalist) come from
preview_icons (the RimWorld wiki, cached in Tools/.preview-cache); without them, and for what the wiki has no picture of
(an ideoligion's icon, the portraits), simple stand-ins are drawn. It is not the game's own rendering: the fonts and
wrapping are close, not exact.

The sample (invented, to show the parts): Aldric, trusting and worn down, with a promised wish and a personal story at its
second stage; Mirela, doubtful and steady; a vendetta against the Bloodfang Raiders with one of three paid; a raider and a
warg as nemeses; three ideoligions among ten people; two named in the colony's renown and three not yet.

    python3 Tools/ui_review_council_people_preview.py     # writes docs/ui-review-council-people-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

from preview_icons import icon as game_icon, paste

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "ui-review-council-people-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
looks = read("UI/CouncilPeopleLooksMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def array(name):
    m = re.search(name + r"\s*=\s*\{([^}]*)\}", looks)
    return [float(v.strip().rstrip("f")) for v in m.group(1).split(",")]


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe",
                                    "Soon", "Danger", "Link", "Done")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
# UiKit's names for them: Warm (good) is Ally, Sour (bad) is Foe, Soon, Danger, Done, Cool (info).
WARM, SOUR, SOON, DANGER, DONE, COOL = rgb(P["Ally"]), rgb(P["Foe"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Done"]), rgb(P["Cool"])
STRAIN_TICKS = [t / 100.0 for t in array("StrainTicks")]
WEEK_BAR = float(re.search(r"WeekMoodBar\s*=\s*([0-9.]+)f", looks).group(1))
RAIDERS = rgb("#b8463c")   # sample: the Bloodfang Raiders' colour
KNIVES = rgb("#8a8fa0")    # sample: the Grey Knives' colour
HEARTH = rgb("#d09a4a")    # sample: the three faiths' colours
GROVE = rgb("#6fa86a")
STARS = rgb("#7f86c8")

WORDS = {}
_keyed = os.path.join(ROOT, "Languages", "English", "Keyed")
for f in sorted(os.listdir(_keyed)):
    if f.endswith(".xml"):
        try:
            for e in ET.parse(os.path.join(_keyed, f)).getroot():
                WORDS.setdefault(e.tag, e.text or "")
        except ET.ParseError:
            pass


def K(key, *pos, **named):
    s = WORDS[key]
    for i, v in enumerate(pos):
        s = s.replace("{%d}" % i, str(v))
    for k, v in named.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def cap(s):
    return s[:1].upper() + s[1:]


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(12), font(14), font(18), font(22)
LINE = {TINY: 15, SMALL: 18, MEDIUM: 23}

W, M = 1480, 24
img = Image.new("RGB", (W, 2400), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
glyph_cache = {}


def glyph(name, x, y, size, color):
    """One of Rimfolk's own glyphs (white pictures), tinted as UiKit.Icon tints them."""
    key = (name, int(size))
    if key not in glyph_cache:
        path = os.path.join(ICONS, name + ".png")
        glyph_cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = glyph_cache[key]
    if im is None:
        return False
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)
    return True


def game(key, x, y, size, tint=None, fade=1.0):
    """The game's own picture from the wiki: as it is (a meme, a beast), or a white faction icon tinted by its people's colour."""
    im = game_icon(key, int(size))
    if im is None:
        return False
    im = im.copy()
    if tint is not None:
        grey = im.convert("L")
        r, g, b = (Image.eval(grey, lambda v, c=c: v * c // 255) for c in tint[:3])
        im = Image.merge("RGBA", (r, g, b, im.split()[3]))
    if fade < 1.0:
        im.putalpha(Image.eval(im.split()[3], lambda v: int(v * fade)))
    img.paste(im, (int(x), int(y)), im)
    return True


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None, right=False):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    if right:
        x -= tw(s, f)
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


def ring(cx, cy, r, c):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=1)


# ---------------------------------------------------------------- the kit's forms, as UiKit and UiKitCouncilPeople draw them

def bar(x, y, w, h, fill, color):
    """UiKit.Bar in Rimfolk's own look: a rounded track, a rounded fill."""
    rbox(x, y, w, h, alpha(INK, 0.08), EDGE, 3)
    fill = max(0.0, min(1.0, fill))
    if fill > 0:
        rbox(x + 1, y + 1, max(min(h - 2, w - 2), (w - 2) * fill), max(1, h - 2), alpha(color, 0.9), None, 2)


def tick(x, y, h, color):
    d.rectangle([x, y - 2, x, y + h + 1], fill=color)


def centred_bar(x, y, w, h, frm, to, color):
    bar(x, y, w, h, 0, color)
    a, b = min(frm, to), max(frm, to)
    inner = w - 2
    if b - a > 0:
        d.rectangle([x + 1 + inner * a, y + 1, x + 1 + inner * a + max(1, inner * (b - a)) - 1, y + h - 2], fill=alpha(color, 0.9))
    tick(x + w / 2, y, h, alpha(INK, 0.45))


def ticked_bar(x, y, w, h, fill, color, ticks):
    bar(x, y, w, h, fill, color)
    for t in ticks:
        tick(x + w * t, y, h, alpha(INK, 0.35))


def mood_bar(x, y, w, h, mood, minor, major, color):
    bar(x, y, w, h, mood, color)
    for at, c in ((major, SOUR), (minor, SOON)):
        # UiKitCouncilPeople.BreakLine: a dark edge either side, so the line shows over a fill of its own colour.
        d.rectangle([x + w * at - 1, y - 2, x + w * at + 1, y + h + 1], fill=alpha(GROUND, 0.85))
        tick(x + w * at, y, h, alpha(c, 0.95))


def marks(x, cy, count, lit, color, size=7, step=11):
    for i in range(count):
        cx = x + i * step + size / 2
        if i < lit:
            disc(cx, cy, size / 2, color)
        else:
            ring(cx, cy, size / 2, alpha(DIM, 0.8))
    return (count - 1) * step + size


def stage_marks(x, cy, count, at, size=7, step=11):
    if count > 1:
        d.line([x + size / 2, cy, x + size / 2 + (count - 1) * step, cy], fill=EDGE, width=1)
    for i in range(count):
        c = DONE if i < at else GOLD if i == at else DIM
        cx = x + i * step + size / 2
        if i <= at:
            disc(cx, cy, size / 2, c)
        else:
            d.ellipse([cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2], fill=PANEL, outline=c)
    return (count - 1) * step + size


def face(x, y, s, initials, ring_, skin_=None, fade=1.0):
    """A portrait stand-in: the colonist's initials on a disc, in the ring of their trust (UiKit.Portrait)."""
    disc(x + s / 2, y + s / 2, s / 2, alpha(ring_, fade))
    disc(x + s / 2, y + s / 2, s / 2 - 2, alpha(skin_ or rgb("#6d7480"), fade))
    f = TINY if s < 30 else SMALL
    text(x + s / 2 - tw(initials, f) / 2, y + s / 2 - (8 if f is TINY else 9), initials, f, alpha((236, 232, 223, 255), fade))


def pill(x, y, label, color=None, draw_icon=None):
    """UiKit.Pills' chip: a dot in its colour, or its own icon."""
    w = tw(label, TINY) + 12 + (14 if draw_icon or color else 0)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if draw_icon:
        draw_icon(tx - 1, y + 3, 12)
        tx += 14
    elif color:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 1, label, TINY, INK)
    return w


def faction_chip(x, y, name, color, h=20):
    """UiKit.FactionChip: the people's own icon in its colour, its name as a link."""
    w = h + 10 + tw(name, SMALL)
    rbox(x, y, w, h, alpha(color, 0.1), alpha(color, 0.35), 5)
    if not game("Pirate.png", x + 3, y + 2, h - 4, tint=color):
        disc(x + h / 2, y + h / 2, h / 2 - 3, color)
    text(x + h + 4, y + 1, name, SMALL, LINK)
    d.line([x + h + 4, y + h - 3, x + h + tw(name, SMALL), y + h - 3], fill=alpha(LINK, 0.5))
    return w


def ideo_icon(x, y, s, color):
    """An ideoligion's icon (stand-in: the game draws the ideoligion's own picture in its colour)."""
    cx, cy = x + s / 2, y + s / 2
    d.ellipse([cx - s / 2 + 1, cy - s / 2 + 1, cx + s / 2 - 1, cy + s / 2 - 1], outline=color, width=2)
    d.polygon([(cx, y + 3), (x + s - 4, cy), (cx, y + s - 3), (x + 4, cy)], fill=color)


# ---------------------------------------------------------------- the page's frame

def heading(x, y, w, label, glyph_name):
    gx = x
    if glyph(glyph_name, x, y + 2, 18, HEAD):
        gx += 24
    text(gx, y + 1, label, MEDIUM, HEAD)
    d.line([x, y + 28, x + w, y + 28], fill=EDGE)
    return 36


def tag(x, y, after, note=None, width=600):
    label = "After" if after else "Before"
    c = GOLD if after else DIM
    w = tw(label, TINY) + 16
    rbox(x, y, w, 18, alpha(c, 0.16), alpha(c, 0.6), 8)
    text(x + 8, y + 1, label, TINY, c)
    if note:
        text(x + w + 8, y + 1, note, TINY, FAINT, width - w - 8)
    return 24


def panel(x, y, w, h):
    rbox(x, y, w, h, PANEL, EDGE, 8)


def zebra(x, y, w, h, i):
    if i % 2 == 1:
        d.rectangle([x, y, x + w, y + h - 1], fill=alpha(INK, 0.03))


# ---------------------------------------------------------------- People → Table

def trust_color(t):
    return lerp(FAINT, WARM, t / 100.0) if t >= 0 else lerp(FAINT, SOUR, -t / 100.0)


PEOPLE = [
    dict(name="Aldric", init="Al", skin=rgb("#8a6a52"), mood=0.64, moodc=WARM, trust=48, trend=6, strain=62, band="Worn", feel="misses home",
         wish="A fine meal", left=K("CC_Week_Left", "2 days"), patience=0.3, promised=True, story="The lost brother", stage=1, stages=4, stagename="Searching"),
    dict(name="Mirela", init="Mi", skin=rgb("#a07c64"), mood=0.38, moodc=GOLD, trust=-32, trend=-4, strain=18, band="Steady", feel=None,
         wish="Time outdoors", left=K("CC_Week_Left", "5 days"), patience=0.8, promised=False, story=None),
]
BAND = {"Steady": (K("CC_Heart_Band_Steady"), WARM), "Strained": (K("CC_Heart_Band_Strained"), SOON), "Worn": (K("CC_Heart_Band_Worn"), SOUR),
        "Breaking": (K("CC_Heart_Band_Breaking"), DANGER)}


def trust_word(t):
    level = "Bitter" if t < -45 else "Doubtful" if t < -15 else "Neutral" if t < 25 else "Trusting" if t < 60 else "Devoted"
    return cap(K("CC_Trust_" + level))


def urgency(frac):
    return WARM if frac > 0.5 else SOON if frac > 0.25 else SOUR


COLS = [("Name", 230), ("Mood", 160), ("Trust", 200), ("Strain", 220), ("Wish", 270), ("Story", 300)]


def table(x, y, w, after):
    h = 28 + 40 * len(PEOPLE) + 6
    panel(x, y, w, h)
    cx = x + 10
    for col, cw in COLS:
        text(cx + 4, y + 7, K("CC_Table_Col_" + col), TINY, FAINT)
        cx += cw
    d.line([x + 8, y + 27, x + w - 8, y + 27], fill=EDGE)
    for i, p in enumerate(PEOPLE):
        ry = y + 28 + i * 40
        zebra(x + 1, ry, w - 2, 40, i)
        cx = x + 10
        for col, cw in COLS:
            cell(col, cx, ry, cw, p, after)
            cx += cw
    return h


def lines(x, y, w, main, color, sub=None, subc=FAINT):
    text(x + 4, y + 3, main, SMALL, color, w - 10)
    if sub:
        text(x + 4, y + 21, sub, TINY, subc, w - 10)


def cell(col, x, y, w, p, after):
    if col == "Name":
        face(x + 4, y + 5, 30, p["init"], trust_color(p["trust"]), p["skin"])
        text(x + 42, y + 11, p["name"], SMALL, LINK)
    elif col == "Mood":
        bar(x + 4, y + 8, w - 12, 8, p["mood"], p["moodc"])
        tick(x + 4 + (w - 12) * 0.35, y + 8, 8, alpha(SOON, 0.9))
        text(x + w - 8, y + 20, "%d%%" % round(p["mood"] * 100), TINY, p["moodc"], right=True)
    elif col == "Trust":
        tc = trust_color(p["trust"])
        moved = abs(p["trend"]) >= 1
        if not after:
            sub = K("CC_Week_TrustMoved", "%+d" % p["trend"]) if moved else str(p["trust"])
            subc = SOUR if p["trend"] <= -5 else WARM if p["trend"] >= 5 else FAINT
            lines(x, y, w, trust_word(p["trust"]), tc, sub, subc)
            return
        text(x + 4, y + 3, trust_word(p["trust"]), SMALL, tc)
        right = x + w - 6
        if moved:
            num = "%+d" % p["trend"]
            down = p["trend"] < 0
            c = SOUR if p["trend"] <= -5 else WARM if p["trend"] >= 5 else lerp(SOUR if down else WARM, FAINT, 0.45)
            text(right, y + 21, num, TINY, c, right=True)
            right -= tw(num, TINY) + 3
            glyph("TrendDown" if down else "TrendUp", right - 9, y + 25, 9, c)
            right -= 13
        t = max(-1.0, min(1.0, p["trust"] / 100.0)) * 0.5
        frm, to = (0.5, 0.5 + t) if t >= 0 else (0.5 + t, 0.5)
        centred_bar(x + 4, y + 27, right - x - 4, 6, frm, to, tc)
    elif col == "Strain":
        word, bc = BAND[p["band"]]
        if not after:
            lines(x, y, w, cap(word) + " (%d)" % p["strain"], bc, p["feel"])
            return
        fillc = bc if p["band"] != "Steady" else alpha(SOON, 0.55)
        ticked_bar(x + 4, y + 8, w - 12, 8, p["strain"] / 100.0, fillc, STRAIN_TICKS)
        text(x + 4, y + 20, cap(word), TINY, bc)
        if p["feel"]:
            text(x + 8 + tw(cap(word), TINY), y + 20, p["feel"], TINY, FAINT)
    elif col == "Wish":
        wc = GOLD if p["promised"] else INK
        if not after:
            sub = p["left"] + (" · " + K("CC_PromisedTag") if p["promised"] else "")
            lines(x, y, w, p["wish"], wc, sub, urgency(p["patience"]))
            return
        text(x + 4, y + 3, p["wish"], SMALL, wc)
        bx = x + 4
        if p["promised"]:
            glyph("Promise", bx, y + 23, 12, GOLD)
            bx += 16
        bar(bx, y + 27, x + w - 6 - bx, 5, p["patience"], urgency(p["patience"]))
    elif col == "Story":
        if not p["story"]:
            text(x + 4, y + 4, "-", TINY, DIM)
            return
        if not after:
            lines(x, y, w, p["story"], INK, K("CC_Table_Stage", p["stagename"], p["stage"] + 1, p["stages"]))
            return
        text(x + 4, y + 3, p["story"], SMALL, INK)
        used = stage_marks(x + 6, y + 29, p["stages"], p["stage"])
        text(x + 12 + used, y + 21, p["stagename"], TINY, FAINT)


# ---------------------------------------------------------------- This week → How people are

WEEK = [
    dict(name="Mirela", init="Mi", skin=rgb("#a07c64"), parts=[K("CC_Week_BelowMinor"), K("CC_Heart_Band_Worn"), "misses home"], mood=0.31, minor=0.35,
         major=0.2, color=SOON),
    dict(name="Aldric", init="Al", skin=rgb("#8a6a52"), parts=[K("CC_Week_NearMinor"), K("CC_Heart_Band_Strained")], mood=0.38, minor=0.35, major=0.2,
         color=GOLD),
]


def week(x, y, w, after):
    h = 28 + 30 * len(WEEK) + 6
    panel(x, y, w, h)
    glyph("Heart", x + 10, y + 7, 14, HEAD)
    text(x + 30, y + 5, K("CC_Inbox_People"), SMALL, HEAD)
    text(x + 36 + tw(K("CC_Inbox_People"), SMALL), y + 8, str(len(WEEK)), TINY, FAINT)
    for i, r in enumerate(WEEK):
        ry = y + 28 + i * 30
        zebra(x + 1, ry, w - 2, 30, i)
        face(x + 10, ry + 4, 22, r["init"], WARM, r["skin"])
        right = x + w - 12
        note = K("CC_Week_MoodNote", "%d%%" % round(r["mood"] * 100))
        text(right, ry + 7, note, TINY, r["color"], right=True)
        right -= tw(note, TINY) + 10
        if after:
            mood_bar(right - WEEK_BAR, ry + 12, WEEK_BAR, 6, r["mood"], r["minor"], r["major"], r["color"])
            right -= WEEK_BAR + 8
        text(x + 40, ry + 6, r["name"] + ": " + ", ".join(r["parts"]), SMALL, INK, right - x - 44)
    return h


# ---------------------------------------------------------------- People → Moods: where the moods come from

SOURCES = [(K("CC_Mood_Source_Game"), -6.4), ("Dubs Bad Hygiene", -1.2), ("Vanilla Expanded Framework", 0.8), ("Rimfolk", 2.3)]


def num(v):
    return ("+%g" % round(v, 1)) if v >= 0 else ("%g" % round(v, 1))


def moods(x, y, w, after):
    pad = 12
    inner = w - pad * 2
    if not after:
        s = K("CC_Mood_Sources", ",  ".join(n + " " + num(v) for n, v in SOURCES)) + " " + K("CC_Moods_PerColonist")
        h = para(x + pad, y + 10, s, TINY, FAINT, inner) + 20
        panel(x, y, w, h)
        para(x + pad, y + 10, s, TINY, FAINT, inner)
        return h
    head = K("CC_UiRevCP_MoodSources")
    hw = tw(head, TINY) + 8
    widest = max(abs(v) for _, v in SOURCES)
    # Measure first, to size the panel.
    cxs, cy = [], 0
    cx = hw
    for n, v in SOURCES:
        cw = tw(n, TINY) + 40 + tw(num(v), TINY) + 26
        if cx > hw and cx + cw > inner:
            cx, cy = hw, cy + 22
        cxs.append((cx, cy, cw))
        cx += cw + 4
    h = cy + 18 + 20
    panel(x, y, w, h)
    text(x + pad, y + 11, head, TINY, FAINT)
    for (n, v), (cx, cy, cw) in zip(SOURCES, cxs):
        c = WARM if v >= 0 else SOUR
        bx, by = x + pad + cx, y + 10 + cy
        rbox(bx, by, cw, 18, RAISED, EDGE, 8)
        text(bx + 6, by + 1, n, TINY, INK)
        tx = bx + 6 + tw(n, TINY) + 6
        half = abs(v) / widest * 0.5
        centred_bar(tx, by + 6, 40, 6, 0.5 - half if v < 0 else 0.5, 0.5 if v < 0 else 0.5 + half, c)
        text(tx + 45, by + 1, num(v), TINY, c)
    return h


# ---------------------------------------------------------------- People → Bonds: vendettas and nemeses

def bonds(x, y, w, after):
    row = 28
    h = 26 + row * 2 + 30 + row * 2 + 8
    panel(x, y, w, h)
    cy = y + 6
    glyph("Vendetta", x + 10, cy + 2, 14, HEAD)
    text(x + 30, cy, K("CC_Social_Vendettas"), SMALL, HEAD)
    cy += 22
    vend = [("Aldric", "Al", rgb("#8a6a52"), "the Bloodfang Raiders", "Tomas", 1, False, RAIDERS),
            ("Mirela", "Mi", rgb("#a07c64"), "the Grey Knives", "Ewan", 3, True, KNIVES)]
    for i, (who, init, sk, people, victim, kills, settled, pc) in enumerate(vend):
        zebra(x + 1, cy, w - 2, row, i)
        face(x + 8, cy + 3, 22, init, FAINT if settled else SOUR, sk)
        if settled:
            line = K("CC_Social_VendettaSettled", who, people, victim)
        elif after:
            line = K("CC_UiRevCP_Vendetta", who, people, victim)
        else:
            line = K("CC_Social_Vendetta", who, people, victim, kills, 3)
        right = x + w - 8
        if after:
            right -= 20
            if not game("Pirate.png", right, cy + 4, 20, tint=alpha(pc, 0.45) if settled else pc, fade=0.45 if settled else 1.0):
                disc(right + 10, cy + 14, 8, alpha(pc, 0.45 if settled else 1.0))
            right -= 6
            if not settled:
                mw = marks(right - 2 * 11 - 7 - 3, cy + row / 2, 3, kills, SOUR)
                right -= mw + 10
        text(x + 38, cy + 6, line, SMALL, FAINT if settled else INK, right - x - 42)
        cy += row
    cy += 8
    glyph("Nemesis", x + 10, cy + 2, 14, HEAD)
    text(x + 30, cy, K("CC_Social_Nemeses"), SMALL, HEAD)
    cy += 22
    nem = [("Brakk", "Br", "killed Tomas", "a raider of the Bloodfang Raiders", False, "person"),
           ("Old Grey", None, "mauled Corin", "a warg", False, "beast")]
    for i, (name, init, deed, what, ended, kind) in enumerate(nem):
        zebra(x + 1, cy, w - 2, row, i)
        ring_c = FAINT if ended else SOUR
        if not after:
            glyph("Nemesis", x + 10, cy + 6, 16, ring_c)
        elif kind == "person":
            face(x + 8, cy + 3, 22, init, ring_c, rgb("#7a6a5a"))
        else:
            disc(x + 19, cy + 14, 11, ring_c)
            disc(x + 19, cy + 14, 10, RAISED)
            if not game("Warg.png", x + 11, cy + 6, 16):
                glyph("Nemesis", x + 11, cy + 6, 16, ring_c)
        text(x + 38, cy + 6, K("CC_Nemesis_Line", name, deed, what), SMALL, INK, w - 50)
        cy += row
    return h


# ---------------------------------------------------------------- People → Faiths

FAITHS = [("The Way of the Hearth", HEARTH, 6), ("The Green Covenant", GROVE, 3), ("Children of the Stars", STARS, 1)]
MEMES = [("Ritualist", "Ritualist.png"), ("Nature primacy", "Nature primacy.png"), ("Loyalist", "Loyalist.png")]


def faith_card(x, y, w, after):
    name, color, count = FAITHS[0]
    h = 12 + 32 + 26 + 28 + 80 + 36
    if after:
        rbox(x, y, w, h, RAISED, EDGE, 8)
        rbox(x + 3, y + 6, 3, h - 12, color, None, 2)
    ix, cy = x + 16, y + 12
    ideo_icon(ix, cy, 24, color)
    text(ix + 30, cy, name, MEDIUM, INK)
    text(ix + 38 + tw(name, MEDIUM), cy + 6, K("CC_FaithPg_Count", N=count, PCT="72%"), TINY, FAINT)
    cy += 32
    px = ix
    for label, wiki in MEMES:
        if after and game_icon(wiki, 12) is not None:
            px += pill(px, cy, label, draw_icon=lambda xx, yy, s, wk=wiki: game(wk, xx, yy, s)) + 4
        else:
            px += pill(px, cy, label, COOL) + 4
    cy += 26
    half = (w - 32 - 10) / 2
    for k, (role, who, ok) in enumerate(((K("CC_FaithPg_Leader"), "Aldric", True), (K("CC_FaithPg_Guide"), K("CC_FaithPg_RoleEmpty"), False))):
        rx = ix + k * (half + 10)
        text(rx, cy + 2, role + ":", TINY, FAINT)
        text(rx + tw(role + ":", TINY) + 6, cy, who, SMALL, LINK if ok else SOUR)
    cy += 28
    believers = [("Aldric", "Al", rgb("#8a6a52"), 0.88), ("Ysolde", "Ys", rgb("#c49a7a"), 0.74), ("Corin", "Co", rgb("#6d5a48"), 0.66),
                 ("Bren", "Br", rgb("#9a7a62"), 0.41)]
    for k, (nm, init, sk, cert) in enumerate(believers):
        # FaithsPanel.DrawBeliever: the portrait in the colour of how firmly they hold it, the name, the bar and its word.
        state = "devout" if cert >= 0.85 else "wavering" if cert < 0.6 else "steady"
        bc = WARM if state == "devout" else SOON if state == "wavering" else COOL
        bx = ix + k * 96
        face(bx + 31, cy, 34, init, bc, sk)
        text(bx + 45 - tw(nm, TINY) / 2, cy + 35, nm, TINY, LINK)
        bar(bx + 8, cy + 52, 74, 6, cert, bc)
        word = K("CC_FaithP_State_" + state) + " %d%%" % round(cert * 100)
        text(bx + 45 - tw(word, TINY) / 2, cy + 59, word, TINY, bc)
    cy += 80
    text(ix, cy, K("CC_FaithPg_Asks"), SMALL, HEAD)
    d.line([ix, cy + 22, x + w - 16, cy + 22], fill=EDGE)
    if not after:
        # The card's box drawn last, over what it holds (Rimfolk's own look draws it filled).
        rbox(x, y, w, h, RAISED, EDGE, 8)
        note = "(the card's box covers what it holds)"
        text(x + w / 2 - tw(note, TINY) / 2, y + h / 2 - 8, note, TINY, DIM)
    return h


def faiths(x, y, w, after):
    h = 0
    if after:
        total = sum(c for _, _, c in FAITHS)
        text(x, y, K("CC_UiRevCP_FaithShares"), TINY, FAINT)
        bx, bw = x, w
        bar(bx, y + 19, bw, 20, 0, FAINT)
        sx = bx + 1
        inner = bw - 2
        widths = [max(10, inner * c / total) for _, _, c in FAITHS]
        scale = (inner - sum(v for v in widths if v <= 10)) / sum(v for v in widths if v > 10)
        widths = [v if v <= 10 else v * scale for v in widths]
        for k, ((nm, c, n), sw) in enumerate(zip(FAITHS, widths)):
            d.rectangle([sx, y + 20, sx + sw - 1, y + 37], fill=alpha(c, 0.55))
            d.rectangle([sx, y + 20, sx + sw - 1, y + 21], fill=alpha(c, 0.95))
            if k > 0:
                d.line([sx, y + 20, sx, y + 37], fill=alpha(GROUND, 0.8))
            if sw >= 22:
                ideo_icon(sx + sw / 2 - 7, y + 22, 14, lerp(c, (255, 255, 255), 0.55))
            sx += sw
        h += 51
    h += faith_card(x, y + h, w, after)
    return h


# ---------------------------------------------------------------- People → Renown

NAMED = [
    dict(name="Aldric", init="Al", skin=rgb("#8a6a52"), trust=48, reach=2, infamous=False, people="the Bloodfang Raiders", pc=RAIDERS,
         line=K("CC_Name_Own_Full", NAME="Aldric Ironhand", KNOWNAS=K("CC_Renown_KnownAs_parley", PEOPLE="the Bloodfang Raiders"),
                RENOWN=K("CC_Renown_Band_Region_Medieval")),
         details=K("CC_Name_Own_Also", NAMES="the Smith")),
    dict(name="Mirela", init="Mi", skin=rgb("#a07c64"), trust=-32, reach=2, infamous=True, people="the Grey Knives", pc=KNIVES,
         line=K("CC_Name_Own_HomeAndBad", NAME="Mirela the Quiet", KNOWNAS=K("CC_Renown_KnownAs_executed", PEOPLE="the Grey Knives"),
                RENOWN=K("CC_Renown_Band_Infamous_Medieval")),
         details=None),
]
UNNAMED = [("Bren", "Br", rgb("#9a7a62")), ("Corin", "Co", rgb("#6d5a48")), ("Ysolde", "Ys", rgb("#c49a7a"))]


def renown(x, y, w, after):
    cy = y
    text_x = x + (8 + 34 + 10 if after else 8)
    tw_ = w - (text_x - x) - 8
    for i, n in enumerate(NAMED):
        lh = len(wrap(n["line"], TINY, tw_)) * LINE[TINY]
        dh = len(wrap(n["details"], TINY, tw_)) * LINE[TINY] if n["details"] else 0
        rh = max(44 if after else 0, 26 + max(20, lh) + dh + 4)
        rbox(x, cy, w, rh, PANEL if i % 2 == 0 else alpha(INK, 0.04), None, 4)
        if after:
            face(x + 8, cy + 5, 34, n["init"], SOUR if n["infamous"] else trust_color(n["trust"]), n["skin"])
            text(text_x, cy + 4, n["name"], SMALL, LINK)
            mx = text_x + tw(n["name"], SMALL) + 10
            mx += marks(mx, cy + 14, 3, n["reach"], SOUR if n["infamous"] else GOLD) + 10
            faction_chip(mx, cy + 3, n["people"], n["pc"])
        else:
            text(text_x, cy + 4, n["name"], SMALL, HEAD)
        yy = cy + 26
        yy += para(text_x, yy, n["line"], TINY, INK, tw_)
        if n["details"]:
            para(text_x, yy, n["details"], TINY, FAINT, tw_)
        cy += rh
    cy += 8
    if not after:
        names = ", ".join(n for n, _, _ in UNNAMED[:-1]) + " and " + UNNAMED[-1][0]
        cy += para(x + 8, cy, K("CC_RenownPage_Unnamed", NAMES=names), TINY, FAINT, w - 16)
    else:
        text(x + 8, cy, K("CC_UiRevCP_RenownUnnamed"), TINY, FAINT)
        cy += 22
        fx = x + 8
        for nm, init, sk in UNNAMED:
            face(fx, cy, 22, init, WARM, sk)
            text(fx + 27, cy + 2, nm, SMALL, LINK)
            fx += 22 + 5 + tw(nm, SMALL) + 8
        cy += 22
    return cy - y + 4


# ---------------------------------------------------------------- the sheet

text(M, 18, "The People pages and This week: before and after", BIG, HEAD)
text(M, 48, "The review of their looks (docs/ui-review/council-people.md), in Rimfolk's own look; each part as it was above as it is now. "
     "The numbers that left the cells stay in their tooltips.", SMALL, FAINT)

y = 84
full = W - 2 * M
y += heading(M, y, full, K("CC_Table_Title"), "Table")
y += tag(M, y, False, "words and numbers: the trust number or its week, strain in brackets, days left, a stage as (2 of 4)", full)
y += table(M, y, full, False) + 10
y += tag(M, y, True, "trust as a bar from the middle with its week as an arrow, strain to a hundred with its bands' starts, the wish's patience "
         "as a bar with the promise's mark, the story's stages as marks", full)
y += table(M, y, full, True) + 22

colw = (W - 3 * M) // 2
lx, rx = M, M * 2 + colw
ly = ry = y

ly += heading(lx, ly, colw, K("CC_Week_Header") + " · " + K("CC_Inbox_People"), "Week")
ly += tag(lx, ly, False, "the mood as a number", colw)
ly += week(lx, ly, colw, False) + 10
ly += tag(lx, ly, True, "the mood as a small bar with the minor and major break lines", colw)
ly += week(lx, ly, colw, True) + 22

ly += heading(lx, ly, colw, K("CC_Moods_Header"), "Moods")
ly += tag(lx, ly, False, "one sentence", colw)
ly += moods(lx, ly, colw, False) + 10
ly += tag(lx, ly, True, "each source a chip with a bar against the largest; the sentence on hover", colw)
ly += moods(lx, ly, colw, True) + 22

ly += heading(lx, ly, colw, K("CC_Tab_Bonds"), "Bonds")
ly += tag(lx, ly, False, "the debt in words, a nemesis as one mark", colw)
ly += bonds(lx, ly, colw, False) + 10
ly += tag(lx, ly, True, "the people by their icon in their colour, the debt as marks, a nemesis by face or kind", colw)
ly += bonds(lx, ly, colw, True) + 22

ry += heading(rx, ry, colw, K("CC_Tab_Faiths"), "CatIdeology")
ry += tag(rx, ry, False, "memes as plain pills; the box drawn over the card", colw)
ry += faiths(rx, ry, colw, False) + 10
ry += tag(rx, ry, True, "the colony's shares as one bar, the card in its colour, memes by their own icons", colw)
ry += faiths(rx, ry, colw, True) + 22

ry += heading(rx, ry, colw, K("CC_Name_PeopleTitle"), "People")
ry += tag(rx, ry, False, "names and lines", colw)
ry += renown(rx, ry, colw, False) + 10
ry += tag(rx, ry, True, "portraits, how far the name carries as marks, the people of the deed by its icon", colw)
ry += renown(rx, ry, colw, True) + 22

H = int(max(ly, ry)) + 4
img = img.crop((0, 0, W, H))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT, optimize=True)
print("wrote %s (%dx%d)" % (os.path.relpath(OUT, ROOT), W, H))
