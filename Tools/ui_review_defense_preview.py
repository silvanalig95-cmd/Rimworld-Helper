#!/usr/bin/env python3
"""
A design preview of the Defense window's looks review (docs/ui-review/defense.md), drawn with Pillow in Rimfolk's own look,
each change as a before and after strip:

- the Defenses page's left column (UI/DefensePanel.cs): where they come from (each gap as a row with ten marks and its
  state as a pill), what you face (each threat by the game's own picture, the hostile peoples as chips), who fights (one bar
  of ranged, melee and no weapon, the fighters' faces ringed by how they fight, the best two by face, weapon and skill), what
  stands already (the colony's own buildings as chips with counts, walled in as a pill, the outer wall as a meter);
- a defense line's card (UI/DefenseLinesPanel.cs): its verdict as a pill, its aim by a picture, its strength as the parts
  it is made of with the raids as a mark, its fighters' faces and its turrets and traps as chips; a folded line's steps as
  marks;
- a defense plan's pieces as chips (UI/DefensePanel.cs) and the defense planner's cost as chips (Defense/Window_DefensePlanner.cs);
- hired help (Services/HiredBoard.cs): a bounty's card, as tall as its pay, with the hunt's steps and the hunted by their
  faces; a bounty asked for with the hunted; the work kinds' game icons in their own colours.

The palette is read from UI/SkinMath.cs, the words from the English language files and Rimfolk's glyphs from
Textures/ColonyCouncil/Icons, so the preview follows them. It is not the game's own rendering: the game's icons (walls, a
door, sandbags, a mini-turret, a spike trap, a mortar, a transport pod, a wastepack, the mine designator, the mechanoids'
cog, the insects' hive, the pirates' skull, bows, a revolver, a longsword, silver, materials) come from the RimWorld wiki
where it has them (Tools/preview_icons.py) and are drawn as simple stand-ins without it; the threat letter, a tribe's icon
and the portraits are stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): a colony of six fighters facing raids of about 1,840 points, three gaps (one held
by a line, one a gate, one open), two defense lines, a sandbag line's plan, a bounty on five raiders of the Red Fang.

    python3 Tools/ui_review_defense_preview.py       # writes docs/ui-review-defense-preview.png

Needs Pillow.
"""
import glob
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
OUT = os.path.join(ROOT, "docs", "ui-review-defense-preview.png")

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    return "#" + m.group(1)


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


P = {n: rgb(hexconst(n)) for n in ("WindowGround", "Panel", "Raised", "Edge", "EdgeStrong", "Ink", "Faint", "Dim", "Heading", "Accent", "Link",
                                   "Ally", "Cool", "Foe", "Soon", "Danger", "Done")}
INK, FAINT, DIM, HEAD, GOLD, LINK = P["Ink"], P["Faint"], P["Dim"], P["Heading"], P["Accent"], P["Link"]
GROUND, PANEL, RAISED, EDGE, EDGE2 = P["WindowGround"], P["Panel"], P["Raised"], P["Edge"], P["EdgeStrong"]
# UiKit's tokens in Rimfolk's own look (UI/UiKit.cs): warm and good are the ally's blue, sour and bad the foe's orange.
WARM = GOOD = P["Ally"]
SOUR = BAD = P["Foe"]
COOL, SOON, DANGER, DONE = P["Cool"], P["Soon"], P["Danger"], P["Done"]
FANG = rgb("#b5483c")    # sample: the Red Fang's colour
TRIBE = rgb("#6fa35a")   # sample: the Ironwood Tribe's colour
BANNER = rgb("#9a8f86")  # sample: the Ashen Banner's colour
SILVER = rgb("#c9ccd1")

WORDS = {}
for f in sorted(glob.glob(os.path.join(ROOT, "Languages", "English", "Keyed", "*.xml"))):
    try:
        for e in ET.parse(f).getroot():
            WORDS.setdefault(e.tag, e.text or "")
    except ET.ParseError:
        pass


def K(key, *pos, **named):
    s = WORDS[key]
    for i, v in enumerate(pos):
        s = s.replace("{%d}" % i, str(v))
    for k, v in named.items():
        s = s.replace("{" + k + "}", str(v)).replace("{" + k + "_nameDef}", str(v))
    return s


def cap(s):
    return s[:1].upper() + s[1:]


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

GAP = 24
W_COL = (376, 376, 652)
W = sum(W_COL) + GAP * 4
W_HALF = (W - GAP * 3) // 2
img = d = None
glyph_cache = {}


# ---------------------------------------------------------------- drawing basics

def tw(s, f):
    return d.textlength(s, font=f)


def fit(s, f, w):
    if tw(s, f) <= w:
        return s
    while s and tw(s + "…", f) > w:
        s = s[:-1]
    return s + "…"


def text(x, y, s, f=SMALL, c=INK, w=None, right=False):
    if w is not None:
        s = fit(s, f, w)
    if right:
        x -= tw(s, f)
    d.text((x, y), s, font=f, fill=c)
    return tw(s, f)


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


def ring(cx, cy, r, c, width=1):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=width)


def glyph(name, x, y, size, color):
    """One of Rimfolk's own glyphs (Textures/ColonyCouncil/Icons), tinted."""
    key = (name, int(size))
    if key not in glyph_cache:
        path = os.path.join(ICONS, name + ".png")
        glyph_cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = glyph_cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


def game(key, x, y, s, stand_in=None, fade=1.0, tint=None):
    """The game's own icon for a thing (Tools/preview_icons.py), faded or tinted as the window draws it; else the stand-in."""
    im = game_icon(key, int(s))
    if im is None:
        if stand_in:
            stand_in(x, y, s)
        return
    if tint is not None:
        im = im.copy()
        r, g, b, a = im.split()
        mul = lambda band, k: band.point(lambda v: v * k // 255)
        im = Image.merge("RGBA", (mul(r, tint[0]), mul(g, tint[1]), mul(b, tint[2]), a))
    if fade < 1.0:
        im = im.copy()
        im.putalpha(Image.eval(im.split()[3], lambda v: int(v * fade)))
    img.paste(im, (int(x), int(y)), im)


def solid(key, x, y, s, color):
    """The game's icon as a solid shape in one colour (a faction's icon in its colour)."""
    im = game_icon(key, int(s))
    if im is None:
        disc(x + s / 2, y + s / 2, s / 2 - 1, color)
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(im.split()[3])
    img.paste(tint, (int(x), int(y)), tint)


# ---------------------------------------------------------------- stand-ins for the game's pictures it has no copy of

def letter(x, y, s=16):
    """The game's big threat letter (its envelope, in the threat's red)."""
    rbox(x + 1, y + 3, s - 2, s - 6, rgb("#c85a5a"), rgb("#7a2a2a"), 2)
    d.line([x + 2, y + 4, x + s / 2, y + s / 2, x + s - 3, y + 4], fill=rgb("#7a2a2a"), width=1)


def tribe(x, y, s=16):
    d.polygon([(x + s / 2, y + 1), (x + s - 2, y + s - 2), (x + 2, y + s - 2)], fill=TRIBE)


def entity(x, y, s=16):
    ring(x + s / 2, y + s / 2, s / 2 - 2, rgb("#b0484a"), 2)
    disc(x + s / 2, y + s / 2, 2, rgb("#b0484a"))


# ---------------------------------------------------------------- Rimfolk's forms (UiKit, PlanningUi, HiredUi, DefenseUi)

def panel(x, y, w, h, title, glyph_name, tag_label=None, after=False):
    rbox(x, y, w, h, PANEL, EDGE, 10)
    glyph(glyph_name, x + 14, y + 12, 22, HEAD)
    text(x + 44, y + 12, title, MEDIUM, INK)
    if tag_label:
        tag(x + w - 16 - tw(tag_label, TINY) - 14, y + 16, tag_label, after)
    return y + 48


def tag(x, y, label, after):
    """A strip's tag: BEFORE in faint ink, AFTER in gold."""
    c = GOLD if after else FAINT
    w = tw(label, TINY) + 14
    rbox(x, y, w, 16, alpha(c, 0.14), alpha(c, 0.7), 4)
    text(x + 7, y + 2, label, TINY, c)
    return w


def section(x, y, w, label, count=None):
    """UiKit.SectionHeading: the fold mark, the name, a count, the rule under it."""
    d.polygon([(x + 1, y + 7), (x + 9, y + 7), (x + 5, y + 12)], fill=FAINT)
    text(x + 15, y + 2, label, SMALL, HEAD)
    if count is not None:
        text(x + 21 + tw(label, SMALL), y + 5, str(count), TINY, FAINT)
    d.line([x, y + 24, x + w, y + 24], fill=EDGE)
    return 30


def card(x, y, w, h, accent=None):
    rbox(x, y, w, h, RAISED, EDGE, 8)
    if accent:
        rbox(x, y, 4, h, accent, None, 2)


def pill(x, y, label, color, h=18):
    """UiKit.Pill: the frame, a dot in the colour, the word in ink."""
    w = tw(label, TINY) + 24
    rbox(x, y, w, h, RAISED, EDGE, 6)
    disc(x + 9, y + h / 2, 3, color)
    text(x + 16, y + h / 2 - 7, label, TINY, INK)
    return w


def button(x, y, w, label, h=24):
    rbox(x, y, w, h, alpha(GOLD, 0.16), alpha(GOLD, 0.6), 6)
    text(x + w / 2 - tw(label, SMALL) / 2, y + h / 2 - 9, label, SMALL, INK)


def chip(x, y, draw_icon, main, per=None, foot=None, dim=False, maxw=None):
    """PlanningUi.DrawChip and HiredUi.Chip: the thing's own icon, the amount in ink, what it is in faint ink, a foot in a colour."""
    w = 22 + tw(main, SMALL) + 4 + (tw(per, TINY) + 6 if per else 4)
    if maxw:
        w = min(w, maxw)
    rbox(x, y, w, 22, RAISED, EDGE, 4)
    if draw_icon:
        draw_icon(x + 3, y + 2, 18, 0.45 if dim else 1.0)
    text(x + 24, y + 1, main, SMALL, DIM if dim else INK)
    if per:
        text(x + 24 + tw(main, SMALL) + 4, y + 5, per, TINY, DIM if dim else FAINT, w=max(0, x + w - (x + 24 + tw(main, SMALL) + 6)))
    if foot:
        d.rectangle([x + 1, y + 20, x + w - 2, y + 21], fill=foot)
    return w


def chips(x, y, width, items):
    """PlanningUi.Chips: chips in a row, wrapping. Returns the height used."""
    cx, cy = x, y
    for it in items:
        main, per = it[1], it[2]
        w = 22 + tw(main, SMALL) + 4 + (tw(per, TINY) + 6 if per else 4)
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + 26
        cx += chip(cx, cy, *it) + 4
    return cy + 22 - y


def g(key, stand_in=None):
    """A chip's icon: the game's own picture by its key."""
    return lambda x, y, s, fade=1.0: game(key, x, y, s, stand_in, fade)


def face(x, y, s, initials, ring_c, skin_=None, fade=1.0):
    """A portrait (a stand-in): the ring in its colour, a face, the initials."""
    disc(x + s / 2, y + s / 2, s / 2, alpha(ring_c, fade))
    disc(x + s / 2, y + s / 2, s / 2 - 2, alpha(skin_ or rgb("#6d7480"), fade))
    text(x + s / 2 - tw(initials, TINY) / 2, y + s / 2 - 7, initials, TINY, (230, 230, 230, int(255 * fade)))


def faction(x, y, name, color, key=None, stand_in=None, h=22):
    """UiKit.FactionChip: the people's icon in its colour, its name as a link."""
    w = 26 + tw(name, SMALL) + 8
    rbox(x, y, w, h, alpha(color, 0.12), alpha(color, 0.45), 6)
    if key:
        solid(key, x + 4, y + 3, 16, color)
    elif stand_in:
        stand_in(x + 4, y + 3, 16)
    text(x + 24, y + 2, name, SMALL, LINK)
    return w


def marks(x, cy, count, lit, color, size=7, step=10):
    """UiKitCouncilPeople.Marks: the lit ones filled, the rest as rings."""
    for i in range(count):
        mx = x + i * step + size / 2
        if i < lit:
            disc(mx, cy, size / 2, color)
        else:
            ring(mx, cy, size / 2, alpha(DIM, 0.8))
    return (count - 1) * step + size


def bar_track(x, y, w, h):
    rbox(x, y, w, h, GROUND, EDGE, 3)


def meter(x, y, w, share, color, label, value):
    """UiKit.Meter: the label and value over a bar."""
    text(x, y, label, TINY, FAINT)
    text(x + w, y, value, TINY, color, right=True)
    bar_track(x, y + 17, w, 8)
    if share > 0:
        d.rectangle([x + 1, y + 18, x + 1 + (w - 2) * min(1, share), y + 23], fill=alpha(color, 0.9))
    return 28


def steps(x, y, width, words, at):
    """UiKit.Steps: a dot and a word for each, those passed in done's colour, the one at now in gold."""
    n = len(words)
    cell = width / n
    d.line([x + cell / 2, y + 6, x + cell * (n - 0.5), y + 6], fill=EDGE)
    for i, word in enumerate(words):
        cx = x + cell * i + cell / 2
        c = DONE if i < at else GOLD if i == at else DIM
        if i <= at:
            disc(cx, y + 6, 5, c)
        else:
            disc(cx, y + 6, 5, PANEL)
            ring(cx, y + 6, 5, c)
        s = fit(word, TINY, cell - 2)
        text(cx - tw(s, TINY) / 2, y + 13, s, TINY, INK if i == at else FAINT if i < at else DIM)
    return 32


def zebra(x, y, w, h):
    d.rectangle([x, y, x + w, y + h - 1], fill=(255, 255, 255, 6))


def dotlines(x, y, w, lines):
    """The page's facts as they were: a small dot before each line."""
    for s in lines:
        d.rectangle([x + 3, y + 6, x + 5, y + 8], fill=HEAD)
        y += para(x + 12, y, s, TINY, INK, w - 12) + 3
    return y


def factlines(x, y, w, facts):
    """The page's facts now: the game's picture of what each is about before it, a dot where none."""
    pics = any(p for _, p in facts)
    indent = 22 if pics else 12
    for s, pic in facts:
        h = para(x + indent, y, s, TINY, INK, w - indent)
        if pic:
            pic(x, y, 16)
        else:
            d.rectangle([x + (6 if pics else 3), y + 6, x + (8 if pics else 5), y + 8], fill=HEAD)
        y += max(h, 16 if pic else 0) + 3
    return y


# ---------------------------------------------------------------- the sample

POINTS = 1840
GAPS = (("east", K("CC_Def_Gap_RockRock"), K("CC_Def_Cells", 7), 6, "line", "the east gate"),
        ("north", K("CC_Def_Gap_WallRock"), K("CC_Def_Cells", 4), 3, "gate", None),
        ("south", K("CC_Def_Gap_Bridge"), K("CC_Def_Cells", 3), 1, "open", None))
FIGHTERS = (("MI", "ranged"), ("OS", "ranged"), ("HA", "ranged"), ("TO", "melee"), ("BE", "melee"), ("LI", "none"))
FIGHT_COLOR = {"ranged": COOL, "melee": WARM, "none": SOON}  # DefenseUi.FightColor
SKINS = (rgb("#8a6a58"), rgb("#7d6656"), rgb("#6d5a4e"), rgb("#9a7a66"), rgb("#866a5a"), rgb("#7a6a5e"))


def from_before(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_From"))
    lines = [K("CC_Def_From_Many", "north, east and south"), K("CC_Def_From_Mostly", "east"), K("CC_Def_Openings", 2)]
    for where, what, wide, n, state, line in GAPS:
        s = K("CC_Def_GapSummary", where, what, wide, n)
        if line:
            s += " " + K("CC_Def_GapCovered", line)
        lines.append(s)
    return dotlines(x, y, w, lines)


def from_after(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_From"))
    y = factlines(x, y, w, [(K("CC_Def_From_Many", "north, east and south"), None), (K("CC_Def_From_Mostly", "east"), None), (K("CC_Def_Openings", 2), None)])
    for where, what, wide, n, state, line in GAPS:
        y += 1
        zebra(x, y, w, 40)
        word = K("CC_UiDef_Gap_" + {"line": "Line", "gate": "Gate", "open": "Open"}[state])
        color = GOOD if state == "line" else COOL if state == "gate" else SOON  # DefenseUi.GapColor: a held line, a gate, open
        pw = tw(word, TINY) + 24
        pill(x + w - pw - 6, y + 4, word, color)
        text(x + 8, y + 4, K("CC_UiDef_Gap_Head", WHERE=where, WHAT=what, WIDE=wide), TINY, INK, w=w - pw - 20)
        mw = marks(x + 9, y + 29, 10, n, DANGER)
        text(x + 9 + mw + 8, y + 22, K("CC_UiDef_Gap_Raids", COUNT=n), TINY, FAINT)
        y += 40 + 5
    return y


THREATS = (("pods", K("CC_Def_Face_Pods"), g("transport pod")), ("siege", K("CC_Def_Face_Siege"), g("mortar")),
           ("breach", K("CC_Def_Face_Breach"), g("mine")), ("mechs", K("CC_Def_Face_Mechs"), lambda x, y, s: solid("mechanoids", x, y, s, rgb("#b0b8c0"))),
           ("insects", K("CC_Def_Face_Insects", 120), lambda x, y, s: solid("insects", x, y, s, rgb("#c0a070"))),
           ("waste", K("CC_Def_Face_Waste", 3), g("wastepack")))


def face_before(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Face"))
    lines = [K("CC_Def_Face_Points", "1,840"), K("CC_Def_Face_Hostile", "the Red Fang and the Ironwood Tribe")]
    lines += [s for _, s, _ in THREATS]
    return dotlines(x, y, w, lines)


def face_after(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Face"))
    y = factlines(x, y, w, [(K("CC_Def_Face_Points", "1,840"), letter)])
    text(x + 22, y, K("CC_UiDef_Hostile"), TINY, FAINT)
    y += 18
    cx = x + 22
    cx += faction(cx, y, "the Red Fang", FANG, "pirates") + 6
    faction(cx, y, "the Ironwood Tribe", TRIBE, None, tribe)
    y += 28
    return factlines(x, y, w, [(s, pic) for _, s, pic in THREATS])


def fight_before(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Fight"))
    return dotlines(x, y, w, [K("CC_Def_Fight_Count", 6, 3, 2) + " " + K("CC_Def_Fight_Unarmed", 1),
                              K("CC_Def_Fight_Shooter", "", 12, "recurve bow", PAWN="Mira"),
                              K("CC_Def_Fight_Melee", "", 9, "longsword", PAWN="Tomas"),
                              K("CC_Def_Fight_Reach", 26)])


def fight_after(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Fight"))
    y = factlines(x, y, w, [(K("CC_Def_Fight_Count", 6, 3, 2) + " " + K("CC_Def_Fight_Unarmed", 1), None)])
    # One bar: ranged, melee, no weapon, each part in its colour with the skill's icon (UiKitCouncilPeople.ShareBar).
    bar_track(x, y + 2, w, 18)
    bx = x + 1
    for n, color, key in ((3, COOL, "short bow"), (2, WARM, "longsword"), (1, SOON, None)):
        pw = (w - 2) * n / 6
        d.rectangle([bx, y + 3, bx + pw - 1, y + 18], fill=alpha(color, 0.55))
        d.rectangle([bx, y + 3, bx + pw - 1, y + 4], fill=alpha(color, 0.95))
        if bx > x + 1:
            d.line([bx, y + 3, bx, y + 18], fill=alpha(GROUND, 0.8))
        if key:  # the skill's icon, tinted toward white in the part's colour (ShareBar)
            game(key, bx + pw / 2 - 7, y + 4, 14, tint=tuple(int(c + (255 - c) * 0.55) for c in color[:3]))
        bx += pw
    y += 26
    # Their faces, ringed by how they fight.
    for i, (ini, kind) in enumerate(FIGHTERS):
        face(x + i * 25, y, 22, ini, FIGHT_COLOR[kind], SKINS[i])
    y += 22 + 8
    # The best two: the caption, their face and name, their weapon by its own icon, their skill.
    for caption, ini, name, ring_c, weapon, skill, sk in ((K("CC_UiDef_BestShot"), "MI", "Mira", COOL, "recurve bow", "shooting 12", SKINS[0]),
                                                         (K("CC_UiDef_BestClose"), "TO", "Tomas", WARM, "longsword", "melee 9", SKINS[3])):
        text(x, y + 5, caption, TINY, FAINT)
        cx = x + 80
        cw = 22 + 8 + tw(name, SMALL) + 8
        rbox(cx, y, cw, 22, RAISED, EDGE, 6)
        face(cx + 1, y + 1, 20, ini, ring_c, sk)
        text(cx + 26, y + 2, name, SMALL, LINK)
        cx += cw + 6
        game(weapon, cx, y + 1, 22)
        cx += 26
        text(cx, y + 5, skill, TINY, FAINT)
        y += 28
    return factlines(x, y, w, [(K("CC_Def_Fight_Reach", 26), None)])


STAND = (("granite wall", "86", K("CC_UiDef_Stand_wall"), False), ("door", "3", K("CC_UiDef_Stand_door"), False),
         ("mini-turret", "2", K("CC_UiDef_Stand_turret"), False), ("sandbags", "14", K("CC_UiDef_Stand_cover"), False),
         ("spike trap", "0", K("CC_UiDef_Stand_trap"), True))


def stand_before(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Stand"))
    return dotlines(x, y, w, [K("CC_Def_Stand_Walls", 86, 3) + " " + K("CC_Def_Stand_Open"), K("CC_Def_Stand_Turrets", 2),
                              K("CC_Def_Stand_Cover", 14, 0), K("CC_Def_Stand_Double", 40)])


def stand_after(x, y, w):
    y += section(x, y, w, K("CC_Def_Card_Stand"))
    y += chips(x, y, w, [(g(key), n, per, None, dim) for key, n, per, dim in STAND]) + 6
    pill(x, y, K("CC_UiDef_NotWalled"), SOON)
    y += 18 + 6
    y += meter(x, y, w, 0.4, SOON, K("CC_UiDef_Double"), "40%") + 2
    return y


# ---------------------------------------------------------------- a defense line's card

def ladder(x, y, w, done, at, count=8):
    """The line's steps as discs (unchanged): those done filled, the one at now ringed in gold."""
    for i in range(count):
        cx = x + 9 + i * 24
        if i < done:
            disc(cx, y + 9, 9, DONE)
            d.line([cx - 4, y + 9, cx - 1, y + 12, cx + 4, y + 5], fill=GROUND, width=2)
        elif i == at:
            disc(cx, y + 9, 9, alpha(GOLD, 0.2))
            ring(cx, y + 9, 9, GOLD, 2)
            text(cx - tw(str(i + 1), TINY) / 2, y + 2, str(i + 1), TINY, GOLD)
        else:
            ring(cx, y + 9, 9, DIM)
            text(cx - tw(str(i + 1), TINY) / 2, y + 2, str(i + 1), TINY, DIM)
        if i < count - 1:
            d.line([cx + 10, y + 9, cx + 13, y + 9], fill=EDGE)
    text(x + count * 24 + 6, y + 2, K("CC_DefLine_StepsDone", done, count), TINY, FAINT)
    return 24


def line_card(x, y, w, after):
    name, aim = "The east gate", K("CC_DefLine_Aim_gate")
    strength, verdict_word, vcolor = 2300, K("CC_UiDef_Verdict_Holds"), DONE
    h = 180 if after else 146
    card(x, y, w, h, vcolor)
    ix, iw, yy = x + 14, w - 26, y + 10
    d.polygon([(ix, yy + 8), (ix + 10, yy + 8), (ix + 5, yy + 14)], fill=FAINT)
    nw = text(ix + 22, yy + 3, name, SMALL, GOLD)
    if after:
        pill(ix + 22 + nw + 10, yy + 3, verdict_word, vcolor)
        game("door", ix + iw - 170, yy + 1, 22)
        button(ix + iw - 144, yy, 144, aim)
    else:
        button(ix + iw - 170, yy, 170, aim)
    yy += 30
    yy += para(ix, yy, K("CC_DefLine_Where", "east", K("CC_Def_Gap_RockRock"), K("CC_Def_Cells", 7), "east"), TINY, FAINT, iw) + 6
    yy += ladder(ix, yy, iw, 3, 3) + 4
    text(ix, yy, K("CC_DefLine_StepNow", 4, 8, "cover behind the gate"), SMALL, INK)
    yy += 26
    say = K("CC_DefLine_Strength_Holds", "2,300", "1,840")
    if not after:
        bar_track(ix, yy, iw, 6)
        d.rectangle([ix + 1, yy + 1, ix + 1 + (iw - 2) * min(1, strength / (POINTS * 2)), yy + 4], fill=alpha(DONE, 0.9))
        d.rectangle([ix + iw / 2 - 1, yy - 2, ix + iw / 2, yy + 7], fill=INK)
        yy += 8
    else:
        # DefenseUi.PartsBar: people, turrets, traps side by side as shares of the bar, the raids as a mark across it.
        people, turrets, traps = 1400, 600, 300
        whole = max(people + turrets + traps, POINTS * 2)
        bar_track(ix, yy, iw, 8)
        bx = ix + 1
        for v, color in ((people, COOL), (turrets, GOLD), (traps, WARM)):
            pw = (iw - 2) * v / whole
            d.rectangle([bx, yy + 1, bx + pw - 1, yy + 6], fill=alpha(color, 0.85))
            if bx > ix + 1:
                d.line([bx, yy + 1, bx, yy + 6], fill=alpha(GROUND, 0.8))
            bx += pw
        mx = ix + 1 + (iw - 2) * POINTS / whole
        d.rectangle([mx - 1.5, yy - 3, mx + 1.5, yy + 10], fill=alpha(GROUND, 0.85))
        d.line([mx, yy - 3, mx, yy + 10], fill=INK)
        yy += 14
        # Who and what hold it: the fighters' faces over the people's colour, the turrets and traps as chips.
        for i, ini in enumerate(("MI", "OS", "HA", "TO")):
            face(ix + i * 23, yy, 20, ini, GOOD, SKINS[i])
        d.rectangle([ix, yy + 22, ix + 4 * 23 - 3, yy + 23], fill=COOL)
        cx = ix + 4 * 23 + 10
        cx += chip(cx, yy, g("mini-turret"), "2", K("CC_UiDef_Stand_turret"), GOLD) + 6
        chip(cx, yy, g("spike trap"), "4", K("CC_UiDef_Stand_trap"), WARM)
        yy += 28
    para(ix, yy, say, TINY, vcolor, iw)
    return h


def folded_card(x, y, w, after):
    name, aim = "The north wall", K("CC_DefLine_Aim_turrets")
    h = 58
    card(x, y, w, h, BAD)
    ix, iw, yy = x + 14, w - 26, y + 10
    d.polygon([(ix + 2, yy + 6), (ix + 8, yy + 11), (ix + 2, yy + 16)], fill=FAINT)
    nw = text(ix + 22, yy + 3, name, SMALL, GOLD)
    if after:
        pill(ix + 22 + nw + 10, yy + 3, K("CC_UiDef_Verdict_Weak"), BAD)
        game("mini-turret", ix + iw - 170, yy + 1, 22)
        button(ix + iw - 144, yy, 144, aim)
    else:
        button(ix + iw - 170, yy, 170, aim)
    yy += 26
    if after:
        mw = marks(ix + 23, yy + 9, 8, 2, DONE)
        text(ix + 23 + mw + 8, yy + 2, K("CC_UiDef_FoldedNext", STEP="close the gap", POINTS="900"), TINY, FAINT)
    else:
        text(ix + 22, yy + 2, K("CC_DefLine_FoldedRow", 2, 8, "close the gap", "900"), TINY, FAINT)
    return h


def plan_card(x, y, w, after):
    title = "Sandbag line  (11×5)"
    purpose = "Whoever comes through the gate has open ground to cross toward people already behind cover."
    bw = 150
    tx, twd = x + 62, w - 62 - bw - 14
    h = 106 if after else 96
    card(x, y, w, h)
    rbox(x + 8, y + 6, 44, 44, alpha(GROUND, 0.5), None, 4)
    game("sandbags", x + 12, y + 10, 36)
    text(tx, y + 6, title, SMALL, INK)
    yy = y + 26 + para(tx, y + 26, purpose, TINY, FAINT, twd)
    if after:
        chips(tx, yy + 4, twd, [(g("sandbags"), "Sandbags", "×10"), (g("granite wall"), "Wall", "×2")])
    else:
        para(tx, yy + 2, K("CC_Build_Contains", "10× sandbags, 2× wall"), TINY, FAINT, twd)
    button(x + w - bw - 6, y + 6, bw, K("CC_Build_Plan"))
    button(x + w - bw - 6, y + 34, bw, K("CC_Def_AtSpot"))
    return h


COSTS = (("granite blocks", "blocks", 160, 70, 0), ("steel", "steel", 75, 80, 1), ("wood", "wood", 120, 340, 2))
COVER = {0: DANGER, 1: SOON, 2: GOOD}  # PlanningUi.CoverColor


def planner(x, y, w, after):
    text(x, y, K("CC_Planner_Cost"), TINY, FAINT)
    d.line([x, y + 16, x + w, y + 16], fill=EDGE)
    y += 22
    if after:
        items = []
        for label, key, need, have, cover in COSTS:
            items.append((g(key), str(need), K("CC_UiPlan_CostPer", THING=label, HAVE=have), DANGER if cover == 0 else SOON if cover == 1 else None))
        return chips(x, y, w, items) + 22
    for label, key, need, have, cover in COSTS:
        text(x, y, K("CC_Planner_CostLine", cap(label), need, have), SMALL, COVER[cover])
        y += 20
    return 3 * 20 + 22


# ---------------------------------------------------------------- hired help

HUNTED = (("RF", True), ("KO", True), ("VA", False), ("DR", False), ("SE", False))


def hunted(x, y, w, size=26):
    """DefenseUi.Hunted: each enemy by its face, those dealt with faded and ticked, how many are left."""
    cx = x
    for ini, gone in HUNTED:
        face(cx, y, size, ini, DIM if gone else DANGER, rgb("#7a6050"), 0.4 if gone else 1.0)
        if gone:
            disc(cx + size - 6, y + size - 6, 6, DONE)
            d.line([cx + size - 9, y + size - 6, cx + size - 7, y + size - 4, cx + size - 3, y + size - 9], fill=INK, width=2)
        cx += size + 2
    cx += 4
    left = sum(1 for _, gone in HUNTED if not gone)
    text(cx, y + size / 2 - 7, K("CC_UiDef_Hunted_Left", LEFT=left, ALL=len(HUNTED)), TINY, FAINT)


def coin(x, y, s=16, fade=1.0):
    game("silver", x, y, s, lambda a, b, c: [d.ellipse([a + 1, b + c - 6 - i * 4, a + c - 1, b + c - i * 4], fill=SILVER) for i in range(3)], fade)


def bounty_card(x, y, w, after):
    h = 132 if after else 96
    card(x, y, w, h, BANNER)
    lx, ly = x + 12, y + 10
    glyph("Raid", lx, ly + 2, 20, HEAD)
    fx = lx + 26 + faction(lx + 26, ly, "the Ashen Banner", BANNER, None, lambda a, b, c: disc(a + c / 2, b + c / 2, c / 2 - 1, BANNER)) + 8
    pill(fx, ly + 2, K("CC_Hire_Status_Hunting"), GOOD)
    text(lx, ly + 28, "Five raiders of the Red Fang", SMALL, INK)
    by = ly + 52
    for i, ini in enumerate(("AS", "BR", "CO")):
        face(lx + i * 29, by, 26, ini, GOOD, rgb("#857060"))
    py = by + 34
    chip(lx, py, coin, "600", K("CC_Hire_WhenDone"))
    if after:
        mx, mw = x + w * 0.58, w * 0.42 - 24
        steps(mx, ly + 2, mw, (K("CC_Svc_Step_Taken"), K("CC_Svc_Step_Road"), K("CC_Svc_Step_Hunting")), 2)
        hunted(mx, ly + 2 + 36, mw)
    return max(h, py + 22 - y)


def request_card(x, y, w, after):
    h = 104
    card(x, y, w, h)
    lx, ly = x + 12, y + 10
    glyph("Raid", lx, ly + 2, 20, HEAD)
    text(lx + 26, ly + 3, K("CC_Hire_Req_Bounty", ABOUT="the Red Fang's raiders"), SMALL, INK)
    steps_w = min(360, w * 0.5)
    steps(lx, ly + 30, steps_w, (K("CC_Svc_Step_Sending"), K("CC_Svc_Step_Out"), K("CC_Svc_Step_Offers")), 1)
    if after:
        hunted(lx + steps_w + 16, ly + 28, x + w - 12 - (lx + steps_w + 16))
    cy, cx = ly + 58, lx
    cw = 26 + tw(K("CC_Svc_Anyone"), SMALL) + 8
    rbox(cx, cy, cw, 22, RAISED, EDGE, 4)
    glyph("Visitor", cx + 4, cy + 3, 16, FAINT)
    text(cx + 24, cy + 2, K("CC_Svc_Anyone"), SMALL, INK)
    cx += cw + 8
    chip(cx, cy, coin, "600", K("CC_Hire_WhenDone"))
    ax = x + w - 12
    for label in (K("CC_Hire_Act_TakeBack"), K("CC_Hire_Act_Offers")):
        bw = tw(label, SMALL) + 24
        ax -= bw
        button(ax, y + h - 34, bw, label)
        ax -= 8
    return h


def closed_row(x, y, w, key, people, pcolor, about, after):
    """A contract of lately: the kind's icon (the game's own for work and skills), the people, kept, what it was."""
    zebra(x, y, w, 28)
    if after:
        game(key, x + 6, y + 5, 18, fade=0.6)
    else:
        game(key, x + 6, y + 5, 18, tint=FAINT, fade=1.0)
    cx = x + 30 + faction(x + 30, y + 3, people, pcolor, None, lambda a, b, c: disc(a + c / 2, b + c / 2, c / 2 - 1, pcolor)) + 8
    cx += pill(cx, y + 5, K("CC_Hire_Closed_Kept"), GOOD) + 8
    text(cx, y + 7, about, TINY, FAINT)
    return 28


# ---------------------------------------------------------------- the image

def render(heights):
    global img, d
    H = heights["H"] if heights else 3000
    img = Image.new("RGB", (W, H), GROUND[:3])
    d = ImageDraw.Draw(img, "RGBA")
    out = {}
    top = GAP

    # Columns one and two: the Defenses page's left column, before and after.
    for col, after in ((0, False), (1, True)):
        x0 = GAP + col * (W_COL[0] + GAP)
        ph = heights["left"] if heights else 2000
        y = panel(x0, top, W_COL[col], ph, K("CC_Def_Header"), "Defenses", "AFTER" if after else "BEFORE", after)
        x, w = x0 + 23, W_COL[col] - 46
        y = (from_after if after else from_before)(x, y, w) + 16
        y = (face_after if after else face_before)(x, y, w) + 16
        y = (fight_after if after else fight_before)(x, y, w) + 16
        y = (stand_after if after else stand_before)(x, y, w) + 12
        out["left%d" % col] = y - top

    # Column three: defense lines, a plan, the planner's cost.
    x0 = GAP * 3 + W_COL[0] + W_COL[1]
    ph = heights["right"] if heights else 2000
    y = panel(x0, top, W_COL[2], ph, K("CC_Def_Header") + ": " + K("CC_DefLine_Section").lower() + ", plans and the planner", "Plan")
    x, w = x0 + 18, W_COL[2] - 36
    y += section(x, y, w, K("CC_DefLine_Section"), K("CC_DefLine_SectionCount", 2))
    for after in (False, True):
        tag(x, y, "AFTER" if after else "BEFORE", after)
        y += 22
        y += line_card(x, y, w, after) + 6
        y += folded_card(x, y, w, after) + 12
    y += 4
    y += section(x, y, w, K("CC_Def_Plans"), 6)
    for after in (False, True):
        tag(x, y, "AFTER" if after else "BEFORE", after)
        y += 22
        y += plan_card(x, y, w, after) + 12
    y += 4
    y += section(x, y, w, "The defense planner: " + K("CC_Planner_Cost").split(" (")[0].lower())
    half = (w - 20) / 2
    tag(x, y, "BEFORE", False)
    tag(x + half + 20, y, "AFTER", True)
    y += 22
    hb = planner(x, y, half, False)
    ha = planner(x + half + 20, y, half, True)
    y += max(hb, ha) + 12
    out["right"] = y - top

    # The bottom: hired help, before and after.
    top2 = top + (max(heights["left"], heights["right"]) if heights else max(out["left0"], out["left1"], out["right"])) + GAP
    for col, after in ((0, False), (1, True)):
        x0 = GAP + col * (W_HALF + GAP)
        ph = heights["hired"] if heights else 900
        y = panel(x0, top2, W_HALF, ph, K("CC_Hire_Board_Title") if "CC_Hire_Board_Title" in WORDS else "Hired help", "Promise", "AFTER" if after else "BEFORE", after)
        x, w = x0 + 16, W_HALF - 32
        y += section(x, y, w, K("CC_Hire_Board_UnderWay"), 1)
        y += bounty_card(x, y, w, after) + 16
        y += section(x, y, w, K("CC_Hire_Board_Asked"), 1)
        y += request_card(x, y, w, after) + 16
        y += section(x, y, w, K("CC_Hire_Board_Lately"), 2)
        y += closed_row(x, y, w, "wall", "the Kiln Guild", rgb("#b07a4a"), "3 builders, 14 blueprints built", after) + 2
        y += closed_row(x, y, w, "harvest", "the Ironwood Tribe", TRIBE, "4 hands for the harvest", after) + 12
        out["hired%d" % col] = y - top2
    out["top2"] = top2
    return out


m = render(None)
left = max(m["left0"], m["left1"])
right = m["right"]
hired = max(m["hired0"], m["hired1"])
both = max(left, right)
heights = {"left": both, "right": both, "hired": hired + 6, "H": GAP + both + GAP + hired + 6 + GAP + 26}
render(heights)
text(GAP, heights["H"] - GAP - 8, "Sample data, drawn from the code's layout and words; the game's icons from the RimWorld wiki, the portraits, the threat letter "
     "and a tribe's icon stand-ins.", TINY, DIM)
img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
