#!/usr/bin/env python3
"""
A design preview of old camps' sites that grow (Source/ColonyCouncil/Camps/CampSitesUI.cs, the camp's card in CampUI.cs),
drawn with Pillow from a sample in Rimfolk's own look: a camp's card at the old site it moved into (the site's stage pill
with its three steps and what stands there as chips), and the "Old camps' sites" part of Here and away with a card for
each site (its name, stage, how it stands now, what stands of it and who held it, as a small timeline). The layout,
sizes and colours follow the code (the palette is read from UI/SkinMath.cs, the words from the English language files
and the glyphs from Textures/ColonyCouncil/Icons); the buildings and the peoples' icons are the game's own from the
RimWorld wiki where it has them (Tools/preview_icons.py; white pictures tinted by their stuff or the people's colour, as
the game does), else a drawn stand-in (the drying rack, a mod's). It is not the game's own rendering: the fonts and the
text's wrapping are close, not exact.

The sample is invented: the peoples, their colours, the days, the trader's name and what each camp put up.

    python3 Tools/camp_sites_preview.py            # writes docs/camp-sites-preview.png

Needs Pillow.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from preview_icons import icon as game_icon  # the game's own pictures from the RimWorld wiki, or None offline

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "camp-sites-preview.png")

# ---------------------------------------------------------------- the palette and the words, from the mod

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    h = m.group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


GROUND, PANEL, RAISED, EDGE = hexconst("WindowGround"), hexconst("Panel"), hexconst("Raised"), hexconst("Edge")
INK, FAINT, DIM, HEAD, GOLD, LINK = hexconst("Ink"), hexconst("Faint"), hexconst("Dim"), hexconst("Heading"), hexconst("Accent"), hexconst("Link")
ALLY, COOL, DANGER, DONE = hexconst("Ally"), hexconst("Cool"), hexconst("Danger"), hexconst("Done")
# UiKit in Rimfolk's own look: Warm is the ally's colour, Gold the accent, the stranger's colour Cool.
WARM, STRANGER = ALLY, COOL
WOOD, CLOTH = (133, 97, 67, 255), (204, 196, 178, 255)  # the game's wood and cloth colours, for pictures tinted by their stuff


def stage_color(stage):
    """CampSitesPanel.StageColor."""
    return WARM if stage >= 3 else GOLD if stage == 2 else COOL if stage == 1 else DIM


WORDS = {}
for f in ("Rimfolk_CampCrowds.xml", "Rimfolk_Camps.xml"):
    for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
        WORDS[e.tag] = e.text or ""


def K(key, **named):
    s = WORDS[key]
    for k, v in named.items():
        s = s.replace("{%s}" % k, str(v))
    return s


def join_and(words):
    return words[0] if len(words) == 1 else ", ".join(words[:-1]) + " and " + words[-1]


def piece(role):
    return K("CC_CampGround_Piece_" + role)


def title(name, stage):
    """CampGrounds.Title: from a settled camp on, the name says how far it has grown."""
    t = K("CC_CampGround_GrownInto", NAME=name, STAGE=K("CC_CampGround_Stage_%d" % stage)) if stage >= 2 else name
    return t[0].upper() + t[1:]


# ---------------------------------------------------------------- fonts and drawing helpers


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM = font(11), font(14), font(19)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 24}
WIDTH = 760
img = Image.new("RGB", (WIDTH, 2400), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
_glyphs = {}


def lay(im, x, y):
    """A picture laid over the window by its own transparency."""
    img.paste(im, (int(x), int(y)), im)


def glyph(name, x, y, size, color):
    """One of Rimfolk's own icons, tinted (UiKit.Icon)."""
    key = (name, int(size))
    if key not in _glyphs:
        path = os.path.join(ICONS, name + ".png")
        _glyphs[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = _glyphs[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    lay(tint, x, y)


def tinted(im, color):
    """A white picture multiplied by a colour, as the game draws a thing of a stuff or a faction's icon in its colour."""
    r, g, b, a = im.split()
    r = r.point(lambda v: v * color[0] // 255)
    g = g.point(lambda v: v * color[1] // 255)
    b = b.point(lambda v: v * color[2] // 255)
    return Image.merge("RGBA", (r, g, b, a))


def thing_picture(key, x, y, size, stuff=None):
    """The game's picture of a building, tinted by its stuff where the game tints it; False for a stand-in."""
    im = game_icon(key, size)
    if im is None:
        return False
    lay(tinted(im, stuff) if stuff else im, x, y)
    return True


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, anchor="la", w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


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


def para_h(s, f, width):
    return len(wrap(s, f, width)) * LINE[f] if s else 0


def rbox(x, y, w, h, fill, edge=None, r=6):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge)


def disc(cx, cy, r, fill, edge=None):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill, outline=edge)


# ---------------------------------------------------------------- UiKit's pieces

PILL_H = 18  # UiKit.PillHeight
CHIP_H = 22  # PlanningUi.ChipH


def pill_w(label, has_icon=True):
    return tw(label, TINY) + 12 + (14 if has_icon else 10)


def pill(x, y, label, color, glyph_name=None):
    """UiKit.Pill: its icon (or a dot) in its colour, its words in ink."""
    w = pill_w(label, glyph_name is not None)
    rbox(x, y, w, PILL_H, RAISED, EDGE, 8)
    tx = x + 6
    if glyph_name:
        glyph(glyph_name, tx - 1, y + 3, 12, color)
        tx += 14
    else:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 3, label, TINY, INK)
    return w


def bar(x, y, w, h, fill, color):
    """UiKit.Bar in Rimfolk's own look: a rounded track and a rounded fill."""
    rbox(x, y, w, h, GROUND, EDGE, 3)
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * fill), h - 2, alpha(color, 0.9), None, 2)


def stage_pill(x, y, stage):
    """CampSitesPanel.StagePill: the stage's pill and its three steps. Returns the width used."""
    color = stage_color(stage)
    w = pill(x, y, K("CC_CampGround_StageLabel_%d" % stage), color, "Making")
    sx, sy = x + w + 6, y + PILL_H / 2 - 3
    for i in range(1, 4):
        bar(sx, sy, 12, 6, 1 if i <= stage else 0, color)
        sx += 15
    return sx - x


def drying_rack(x, y, s):
    """A stand-in for the drying rack (a mod's, not on the wiki): two posts, a bar and strips hung on it."""
    d.line([x + 3, y + 3, x + 3, y + s - 2], fill=WOOD, width=2)
    d.line([x + s - 4, y + 3, x + s - 4, y + s - 2], fill=WOOD, width=2)
    d.line([x + 2, y + 4, x + s - 3, y + 4], fill=WOOD, width=2)
    for i in range(3):
        cx = x + 6 + i * (s - 12) / 2
        d.rectangle([cx - 1, y + 6, cx + 1, y + s - 6], fill=(150, 72, 60, 255))


# Each piece's picture: the wiki's key and the stuff the game tints it with (None: drawn in its own colours).
PICTURE = {
    "hut": ("wall", WOOD), "tentwall": ("wall", CLOTH), "fire": ("campfire", None), "wall": ("wall", WOOD), "windbreak": ("wall", WOOD),
    "stash": ("shelf", WOOD), "store": ("shelf", WOOD), "fireseat": ("stool", WOOD), "fence": ("fence", WOOD), "palisade": ("fence", WOOD),
    "forge": ("fueled smithy south", None), "brewery": ("brewery", None), "butchery": ("butcher table", WOOD), "hearth": ("campfire", None),
    "shrine": ("small altar", WOOD), "tailoring": ("hand tailor bench", WOOD), "stonework": ("stonecutter table", None),
    "crafting": ("art bench", WOOD), "ailments": ("small shelf", WOOD), "post": ("column", WOOD),
}


def chip_w(label):
    """PlanningUi.ChipWidth with a picture."""
    return min(200, 4 + CHIP_H - 1 + tw(label, SMALL) + 8)


def chip(x, y, role):
    """DialogsUi.Item: the building by its own picture, its name."""
    label = piece(role)
    w = chip_w(label)
    rbox(x, y, w, CHIP_H, RAISED, EDGE, 4)
    key, stuff = PICTURE.get(role, (None, None))
    if not (key and thing_picture(key, x + 3, y + 2, CHIP_H - 4, stuff)):
        if role == "drying":
            drying_rack(x + 3, y + 2, CHIP_H - 4)
        else:
            rbox(x + 4, y + 3, CHIP_H - 6, CHIP_H - 6, None, FAINT, 3)
    text(x + 4 + CHIP_H - 1, y + 3, label, SMALL, INK)
    return w


def chips(x, y, width, roles, draw=True):
    """DialogsUi.Items: chips in rows across a width. Returns the height used."""
    cx, cy = x, y
    for role in roles:
        w = chip_w(piece(role))
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + CHIP_H + 4
        if draw:
            chip(cx, cy, role)
        cx += w + 4
    return cy - y + CHIP_H if roles else 0


def section_title(x, y, w, label, glyph_name, color, count=None):
    """UiKit.SectionTitle: the icon in its colour, the name, a count on a small plate, a line under it."""
    glyph(glyph_name, x, y + 3, 16, color)
    text(x + 22, y + 3, label, SMALL, HEAD)
    if count is not None:
        lw = tw(label, SMALL)
        rbox(x + 22 + lw + 6, y + 5, tw(str(count), TINY) + 12, 15, RAISED, None, 7)
        text(x + 22 + lw + 12, y + 6, str(count), TINY, FAINT)
    d.rectangle([x, y + 24, x + w - 1, y + 24], fill=alpha(EDGE, 0.8))
    return 32


def card(x, y, w, h, accent):
    """UiKit.Card in Rimfolk's own look: a rounded raised card, the accent a short bar at its left."""
    rbox(x, y, w, h, RAISED, EDGE, 8)
    rbox(x + 3, y + 6, 3, h - 12, accent, None, 2)


def badge(x, y, s, picture_key, color):
    """UiKit.Badge: a dark disc ringed in the colour, the people's icon in it."""
    disc(x + s / 2, y + s / 2, s / 2, RAISED, alpha(color, 0.85))
    inner = int(s - 2 * round(s * 0.24))
    im = game_icon(picture_key, inner) if picture_key else None
    if im is not None:
        lay(tinted(im, color), x + (s - inner) / 2, y + (s - inner) / 2)
    else:
        glyph("Visitor", x + (s - inner) / 2, y + (s - inner) / 2, inner, color)


def faction_chip(right, y, name, picture_key, color):
    """UiKit.FactionChip: the people's icon in their colour and their name, on a plate of their colour."""
    w = 22 + 8 + tw(name, SMALL)
    x = right - w
    rbox(x, y, w, 22, alpha(color, 0.12), alpha(color, 0.4), 6)
    im = game_icon(picture_key, 16)
    if im is not None:
        lay(tinted(im, color), x + 4, y + 3)
    text(x + 24, y + 3, name, SMALL, LINK)
    return w


def face(x, y, s, shade):
    """A portrait's stand-in: a head and shoulders on the portrait's disc, ringed in the stranger's colour."""
    disc(x + s / 2, y + s / 2, s / 2, RAISED)
    disc(x + s / 2, y + s * 0.4, s * 0.18, shade)
    d.chord([x + s * 0.2, y + s * 0.62, x + s * 0.8, y + s * 1.1], 180, 360, fill=shade)
    d.ellipse([x, y, x + s, y + s], outline=alpha(STRANGER, 0.9), width=2)


def button(x, y, w, label):
    rbox(x, y, w, 28, RAISED, EDGE, 6)
    text(x + w / 2, y + 14, label, SMALL, INK, "mm")


# ---------------------------------------------------------------- the sample (invented)

LANTERNS = ("Ergokainor Lanterns", "gentle tribe", (201, 161, 92, 255))
UNION = ("Tollen Union", "outlanders", (176, 127, 192, 255))
CLANS = ("Ashfall Clans", "gentle tribe", (143, 176, 200, 255))
KESTRELS = ("Red Kestrels", "outlanders", (196, 106, 90, 255))

CAMP_STAGE = 2
CAMP_SITE = "the old camp in the trees"
CAMP_PIECES = ["hut", "fire", "palisade", "butchery", "drying", "stash", "fireseat"]

SITES = [
    {
        "name": "the old camp by the water", "stage": 3, "empty": 212, "contested": False, "held": False,
        "pieces": ["hut", "fire", "palisade", "forge", "hearth", "store", "shrine", "fireseat", "fence"],
        "holds": [
            ("left", "traveling smith", LANTERNS, 205, 211, None, ["hearth", "shrine", "fireseat"]),
            ("left", "surveyors", UNION, 160, 168, None, ["forge", "palisade", "store"]),
            ("left", "drovers", CLANS, 121, 127, None, ["fence"]),
            ("left", "settlers", CLANS, 70, 76, None, ["hut", "fire"]),
        ],
        "before": 1,
    },
    {
        "name": CAMP_SITE, "stage": CAMP_STAGE, "empty": None, "contested": True, "held": True,
        "pieces": CAMP_PIECES,
        "holds": [
            ("driven", "hunting party", CLANS, 131, 139, KESTRELS[0], ["palisade", "butchery"]),
            ("left", "woodcutters", UNION, 88, 95, None, ["hut", "fire", "drying"]),
        ],
        "before": 0,
    },
    {
        "name": "the old camp of the berry-pickers", "stage": 0, "empty": 87, "contested": False, "held": False,
        "pieces": ["fire", "tentwall"],
        "holds": [("left", "berry-pickers", CLANS, 84, 86, None, ["fire", "tentwall"])],
        "before": 0,
    },
]


def hold_words(how, kind, people, frm, to, by):
    """CampGrounds.HoldWords."""
    key = "CC_CampGround_Hold_" + how + ("Day" if frm == to else "")
    s = K(key, KIND=kind, PEOPLE=people[0], FROM=frm, TO=to, BY=by or "?")
    return s[0].upper() + s[1:]


# ---------------------------------------------------------------- the window

PAD = 16
d.rectangle([0, 0, WIDTH - 1, 2399], fill=GROUND, outline=EDGE)
glyph("Away", 12, 8, 20, GOLD)
text(40, 10, "Region: Here and away", SMALL, INK)
text(WIDTH - 12, 12, "sample, invented peoples and days", TINY, DIM, "ra")
body_x, body_w = 10, WIDTH - 20
y0 = 40
x, w = body_x + PAD, body_w - 2 * PAD
y = y0 + 14

# ---- A camp's card, at the old site it moved into (CampUI.Card with CampSitesPanel.CampSite)

y += section_title(x, y, w, K("CC_Camp_Section"), "Visitor", STRANGER)
text_w = w - 20
lines = [
    "Camped to the north: trading at their stall. Here for 2 days, with about 2 days to go.",
    K("CC_CampGround_CardLine", GROUND=title(CAMP_SITE, CAMP_STAGE)[0].lower() + title(CAMP_SITE, CAMP_STAGE)[1:]),
    K("CC_Camp_TraderLine").replace("{X_nameDef}", "Bram"),
]
text_h = sum(para_h(s, SMALL, text_w) for s in lines)
faces_h = 26 + 6
site_h = PILL_H + 4 + chips(0, 0, text_w, CAMP_PIECES, False) + 4 + 2
meter_h = 32
h = 8 + 26 + faces_h + text_h + 6 + site_h + meter_h + 8 + 30 + 8
card(x, y, w, h, alpha(DONE, 0.7))
cy = y + 8
faction_chip(x + w - 10, cy, LANTERNS[0], LANTERNS[1], LANTERNS[2])
text(x + 10, cy + 2, "Traders", SMALL, STRANGER)
cy += 26
for i, shade in enumerate([(198, 160, 128, 255), (150, 112, 86, 255), (226, 190, 160, 255), (120, 88, 66, 255), (210, 172, 140, 255)]):
    face(x + 10 + i * 30, cy, 26, shade)
cy += faces_h
for s in lines:
    cy += para(x + 10, cy, s, SMALL, INK, text_w)
cy += 6
stage_pill(x + 10, cy, CAMP_STAGE)
cy += PILL_H + 4
cy += chips(x + 10, cy, text_w, CAMP_PIECES) + 4 + 2
# The meter between the colony and the camp (UiKit.Meter).
text(x + 10, cy, K("CC_Camp_TensionLabel"), TINY, FAINT)
text(x + 10 + 360, cy, K("CC_Camp_Tension_Low"), TINY, INK, "ra")
bar(x + 10, cy + 16, 360, 10, 0.18, DONE)
cy += meter_h + 8
button(x + 10, cy, 180, K("CC_Camp_Talk"))
button(x + 10 + 188, cy, 160, K("CC_Camp_Show"))
y += h + 22

# ---- The old camps' sites (CampSitesPanel.Sites)

y += section_title(x, y, w, K("CC_CampGround_SitesTitle"), "History", STRANGER, len(SITES))
NODE, inner = 20, w - 20
for site in SITES:
    tx_w = inner - NODE - 8
    rows = []
    for how, kind, people, frm, to, by, added in site["holds"]:
        line = hold_words(how, kind, people, frm, to, by)
        put = K("CC_CampGround_HoldAdded", THING=join_and([piece(r) for r in added])) if added and how != "held" else None
        rows.append((line, put, people, para_h(line, SMALL, tx_w), para_h(put, TINY, tx_w) if put else 0))
    hh = sum(max(NODE, a + b) + 6 for _, _, _, a, b in rows) + (18 if site["before"] else 0)
    pieces_h = chips(0, 0, inner, site["pieces"], False)
    h = 8 + 24 + PILL_H + 6 + (pieces_h or 20) + 8 + hh + 4
    card(x, y, w, h, alpha(stage_color(site["stage"]), 0.7))
    cx, cy = x + 10, y + 8
    text(cx, cy + 2, title(site["name"], site["stage"]), SMALL, HEAD, w=inner)
    cy += 24
    px = cx + stage_pill(cx, cy, site["stage"]) + 8
    if site["held"]:
        px += pill(px, cy, K("CC_CampGround_HeldNowPill"), COOL, "Visitor") + 4
    if site["contested"]:
        px += pill(px, cy, K("CC_CampGround_ContestedPill"), DANGER, "Warning") + 4
    if site["empty"] is not None:
        pill(px, cy, K("CC_CampGround_EmptySince", DAY=site["empty"]), FAINT)
    cy += PILL_H + 6
    chips(cx, cy, inner, site["pieces"])
    cy += (pieces_h or 20) + 8
    tx = cx + NODE + 8
    for i, (line, put, people, lh, ah) in enumerate(rows):
        row_h = max(NODE, lh + ah)
        if i < len(rows) - 1 or site["before"]:
            d.rectangle([cx + NODE / 2 - 1, cy + NODE, cx + NODE / 2, cy + row_h + 6 + 2], fill=EDGE)
        badge(cx, cy, NODE, people[1], people[2])
        para(tx, cy + 1, line, SMALL, INK, tx_w)
        if put:
            para(tx, cy + 1 + lh, put, TINY, FAINT, tx_w)
        cy += row_h + 6
    if site["before"]:
        text(tx, cy + 2, WORDS["CC_CampGround_MoreHolders"].replace("{0}", str(site["before"])), TINY, FAINT)
    y += h + 8

# ---- The stages, as the pill's tooltip says them

y += 8
text(x, y, "The four stages, as each site's pill shows them:", TINY, DIM)
y += 18
px = x
for s in range(4):
    px += stage_pill(px, y, s) + 18
y += PILL_H + PAD

img = img.crop((0, 0, WIDTH, int(y) + 4))
d = ImageDraw.Draw(img)
d.rectangle([0, 0, WIDTH - 1, img.height - 1], outline=EDGE)
img.save(OUT)
print("wrote %s (%d x %d)" % (os.path.relpath(OUT, ROOT), img.width, img.height))
