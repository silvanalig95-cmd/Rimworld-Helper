#!/usr/bin/env python3
"""
A design preview of moving a group of things together (Source/ColonyCouncil/Building/Designator_MoveTogether.cs,
GroupMove.cs, GroupMovePatches.cs), drawn with Pillow: on the left a dining room on the map, its table, eight chairs and
the two pots on the table where they stand (selected, with the game's selection brackets), and the same group held at the
mouse, turned a quarter, as ghosts: green where each piece fits and red where a wall juts in, the old places outlined
faintly, a line from the old middle to the new, the rotate buttons with the game's Q and E, and the note by the mouse in
Rimfolk's own look (the reinstall icon and "Move together", what is held, the pills for what fits, what doesn't and the
turn, the reason with the piece's own picture, the keys). Under the map the command bar of the selection with the game's
Reinstall and "Move together" with how many are selected in its corner. On the right the note in the game's look, the
message after the click, and what each part does.

The layout follows GroupMoveMath's rules (Building/GroupMoveMath.cs: the turn about the group's middle), the palette is
read from UI/SkinMath.cs and the words from the English language files, so the preview follows them. It is not the game's
own rendering: the game's pictures (the furniture, the Reinstall icon UI/Commands/Install, the rotate buttons, the
selection brackets) are drawn as plain stand-ins, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): a 2x4 table with four chairs down each side and two flower pots on it, picked
up with a box (nine picked, the two pots coming along), turned 90 degrees and held where a granite wall juts into the room
under two of the chairs.

    python3 Tools/group_move_preview.py       # writes docs/group-move-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "group-move-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Foe", "Cool")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"])
PANEL, RAISED, EDGE = rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
# UiKit's tokens in Rimfolk's own look: Warm is the ally's blue, Sour the foe's orange, Cool the grey-blue.
WARM, SOUR, COOL = rgb(P["Ally"]), rgb(P["Foe"]), rgb(P["Cool"])
# The game's look (UiKit's game_* colours over the game's window).
G_WINDOW, G_EDGE = (30, 30, 30, 255), (97, 97, 97, 255)
G_INK, G_FAINT = (255, 255, 255, 255), (178, 178, 178, 255)
G_WARM, G_SOUR, G_COOL = (133, 217, 128, 255), (237, 115, 97, 255), (157, 182, 214, 255)
G_CARD, G_CARD_EDGE = (255, 255, 255, 9), (255, 255, 255, 23)
# The game's placing colours (Designator_Place.CanPlaceColor and CannotPlaceColor).
CAN, CANNOT = (128, 255, 153), (255, 0, 0)

WORDS = {}
for f in os.listdir(os.path.join(ROOT, "Languages", "English", "Keyed")):
    if f.endswith(".xml"):
        for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
            WORDS.setdefault(e.tag, e.text or "")


def K(key, *args):
    s = WORDS[key]
    for i, v in enumerate(args):
        s = s.replace("{" + str(i) + "}", str(v))
    return s


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BOLD = font(11), font(14), font(18), font(14, True)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

GAP = 24
CELL = 34
COLS, ROWS = 25, 17
MAP_W, MAP_H = COLS * CELL, ROWS * CELL
W_RIGHT = 380
BAR_H = 118
W, H = GAP + MAP_W + GAP + W_RIGHT + GAP, GAP + MAP_H + BAR_H + GAP
img = Image.new("RGB", (W, H), (12, 13, 14))
d = ImageDraw.Draw(img, "RGBA")
MX, MY = GAP, GAP


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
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


def cell_rect(c, r, w=1, h=1, inset=0):
    return [MX + c * CELL + inset, MY + r * CELL + inset, MX + (c + w) * CELL - 1 - inset, MY + (r + h) * CELL - 1 - inset]


def centre(c, r):
    return MX + c * CELL + CELL / 2, MY + r * CELL + CELL / 2


# ---------------------------------------------------------------- the map --------------------------------------------

# Soil around, a wooden floor inside the room, granite walls, a door; a wall stub juts into the room from the north.
d.rectangle([MX, MY, MX + MAP_W - 1, MY + MAP_H - 1], fill=(74, 64, 48))
for c in range(COLS):
    for r in range(ROWS):
        if (c * 7 + r * 13) % 5 == 0:
            x0, y0 = MX + c * CELL + (c * 11) % 20, MY + r * CELL + (r * 17) % 22
            d.ellipse([x0, y0, x0 + 3, y0 + 3], fill=(96, 84, 60))
WALL = set()
for c in range(2, 23):
    WALL.add((c, 1))
    WALL.add((c, 15))
for r in range(1, 16):
    WALL.add((2, r))
    WALL.add((22, r))
for c, r in ((5, 2), (6, 2), (5, 3), (6, 3)):
    WALL.add((c, r))
DOOR = (12, 15)
WALL.discard(DOOR)
for c in range(3, 22):
    for r in range(2, 15):
        if (c, r) in WALL:
            continue
        x0, y0, x1, y1 = cell_rect(c, r)
        d.rectangle([x0, y0, x1, y1], fill=(120, 86, 52))
        d.line([x0, y0 + CELL // 2, x1, y0 + CELL // 2], fill=(104, 74, 44))
        d.line([x0, y1, x1, y1], fill=(98, 70, 42))
for (c, r) in WALL:
    x0, y0, x1, y1 = cell_rect(c, r)
    d.rectangle([x0, y0, x1, y1], fill=(118, 116, 112))
    d.rectangle([x0 + 2, y0 + 2, x1 - 2, y1 - 2], outline=(140, 138, 133))
x0, y0, x1, y1 = cell_rect(*DOOR)
d.rectangle([x0, y0, x1, y1], fill=(92, 62, 36))
d.line([x0 + 4, (y0 + y1) / 2, x1 - 4, (y0 + y1) / 2], fill=(60, 40, 22), width=3)

FACING = {0: (0, -1), 1: (1, 0), 2: (0, 1), 3: (-1, 0)}  # on the screen: north is up


def draw_table(c, r, w, h, fill=(150, 104, 62), edge=(84, 56, 30), a=255):
    d.rectangle(cell_rect(c, r, w, h, 3), fill=fill[:3] + (a,), outline=edge[:3] + (min(255, a + 40),), width=2)
    if a == 255:
        x0, y0, x1, y1 = cell_rect(c, r, w, h, 3)
        for k in range(1, (w if w > h else h)):
            if w > h:
                d.line([x0 + k * CELL, y0 + 3, x0 + k * CELL, y1 - 3], fill=(132, 90, 52))
            else:
                d.line([x0 + 3, y0 + k * CELL, x1 - 3, y0 + k * CELL], fill=(132, 90, 52))


def draw_chair(c, r, facing, fill=(108, 74, 44), edge=(60, 40, 22), a=255):
    x0, y0, x1, y1 = cell_rect(c, r, inset=7)
    d.rectangle([x0, y0, x1, y1], fill=fill[:3] + (a,), outline=edge[:3] + (min(255, a + 40),), width=2)
    fx, fy = FACING[facing]
    # The backrest on the side away from where it faces.
    if fx == 0:
        yb = y1 - 3 if fy < 0 else y0 + 3
        d.line([x0, yb, x1, yb], fill=edge[:3] + (min(255, a + 60),), width=5)
    else:
        xb = x0 + 3 if fx > 0 else x1 - 3
        d.line([xb, y0, xb, y1], fill=edge[:3] + (min(255, a + 60),), width=5)


def draw_pot(c, r, a=255, tint=None):
    cx, cy = centre(c, r)
    pot = (150, 82, 56) if tint is None else tint
    leaf = (92, 150, 70) if tint is None else tint
    d.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], fill=pot[:3] + (a,), outline=(80, 44, 30, a), width=2)
    for ox, oy in ((-4, -3), (4, -2), (0, 4)):
        d.ellipse([cx + ox - 4, cy + oy - 4, cx + ox + 4, cy + oy + 4], fill=leaf[:3] + (a,))


def brackets(c, r, w=1, h=1):
    """The game's selection brackets at a selected thing's corners (drawn plainly)."""
    x0, y0, x1, y1 = cell_rect(c, r, w, h, 1)
    L = 7
    for (x, y, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        d.line([x, y, x + sx * L, y], fill=(255, 255, 255, 230), width=2)
        d.line([x, y, x, y + sy * L], fill=(255, 255, 255, 230), width=2)


# Where the group stands: a 2x4 table, four chairs down each side facing it, two pots on the table.
OLD_TABLE = (17, 6, 2, 4)
OLD_CHAIRS = [(16, r, 1) for r in range(6, 10)] + [(19, r, 3) for r in range(6, 10)]
OLD_POTS = [(17, 6), (18, 9)]
draw_table(*OLD_TABLE)
for c, r, f in OLD_CHAIRS:
    draw_chair(c, r, f)
for c, r in OLD_POTS:
    draw_pot(c, r)
brackets(*OLD_TABLE)
for c, r, f in OLD_CHAIRS:
    brackets(c, r)

# The old places outlined faintly (GenDraw.DrawFieldEdges over the cells the group covers).
old_cells = {(c, r) for c in range(17, 19) for r in range(6, 10)} | {(c, r) for c, r, _ in OLD_CHAIRS}
for (c, r) in old_cells:
    x0, y0, x1, y1 = cell_rect(c, r)
    for (dc, dr, seg) in ((0, -1, [x0, y0, x1, y0]), (0, 1, [x0, y1, x1, y1]), (-1, 0, [x0, y0, x0, y1]), (1, 0, [x1, y0, x1, y1])):
        if (c + dc, r + dr) not in old_cells:
            d.line(seg, fill=(255, 255, 255, 90), width=2)


# The held group, turned a quarter clockwise about its middle (GroupMoveMath.Place), its middle under the mouse.
def turn(c, r, mid, at):
    """A cell turned a quarter clockwise on the screen about the middle cell, put down at another cell."""
    dc, dr = c - mid[0], r - mid[1]
    return at[0] - dr, at[1] + dc


MID = (17, 7)  # the middle cell of what the group covers (16..19 by 6..9, rounded down)
AT = (5, 4)    # where the mouse is
new_table_cells = [turn(c, r, MID, AT) for c in range(17, 19) for r in range(6, 10)]
tc = min(c for c, _ in new_table_cells)
tr = min(r for _, r in new_table_cells)
new_table = (tc, tr, 4, 2)
new_chairs = [(*turn(c, r, MID, AT), (f + 1) % 4) for c, r, f in OLD_CHAIRS]
new_pots = [turn(c, r, MID, AT) for c, r in OLD_POTS]


def fits(cells):
    return all(c not in WALL for c in cells)


draw_table(*new_table, fill=CAN, edge=CAN, a=95)
stays = 0
for c, r, f in new_chairs:
    ok = fits([(c, r)])
    if not ok:
        stays += 1
    col = CAN if ok else CANNOT
    draw_chair(c, r, f, fill=col, edge=col, a=95 if ok else 110)
for c, r in new_pots:
    draw_pot(c, r, a=110, tint=CAN)

# A line from the old middle to the new.
d.line([centre(*MID), centre(*AT)], fill=(255, 255, 255, 120), width=2)

# The mouse.
mx, my = centre(*AT)
mx, my = mx - 4, my - 6
d.polygon([(mx, my), (mx, my + 19), (mx + 5, my + 14), (mx + 9, my + 22), (mx + 12, my + 21), (mx + 8, my + 13), (mx + 14, my + 13)], fill=(255, 255, 255), outline=(0, 0, 0))

picked = 1 + len(OLD_CHAIRS)
along = len(OLD_POTS)
total = picked + along
fit = total - stays
wall_label = "granite wall"
reason = K("CC_GroupMove_Why_InTheWay", "a " + wall_label)


def install_glyph(x, y, s, col):
    """A stand-in for the game's Reinstall icon (UI/Commands/Install): a crate with an arrow into it."""
    d.rectangle([x + s * 0.18, y + s * 0.45, x + s * 0.82, y + s * 0.9], outline=col, width=max(1, int(s / 12)))
    d.line([x + s * 0.18, y + s * 0.62, x + s * 0.82, y + s * 0.62], fill=col, width=max(1, int(s / 16)))
    d.line([x + s * 0.5, y + s * 0.08, x + s * 0.5, y + s * 0.5], fill=col, width=max(2, int(s / 9)))
    d.polygon([(x + s * 0.32, y + s * 0.34), (x + s * 0.68, y + s * 0.34), (x + s * 0.5, y + s * 0.54)], fill=col)


def pill(x, y, label, col, own=True):
    """UiKit.Pill: a small frame, a dot in the colour, the word in ink."""
    w = tw(label, TINY) + 22
    if own:
        rbox(x, y, w, 18, RAISED, EDGE, 8)
        ink = INK
    else:
        d.rectangle([x, y, x + w - 1, y + 17], fill=G_CARD, outline=G_CARD_EDGE)
        ink = G_INK
    d.ellipse([x + 7, y + 6, x + 13, y + 12], fill=col)
    text(x + 17, y + 2, label, TINY, ink)
    return w


def note(x, y, own=True):
    """GroupMoveNote.Draw: the card by the mouse."""
    w = 300
    keys = K("CC_GroupMove_Note_Keys", "Q", "E")
    keys_lines = wrap(keys, TINY, w - 16)
    h = 8 + 24 + 20 + 4 + 18 + 4 + 20 + 4 + len(keys_lines) * LINE[TINY] + 8
    if own:
        rbox(x, y, w, h, PANEL, EDGE, 8)
        ink, faint = INK, FAINT
        warm, sour, cool = WARM, SOUR, COOL
    else:
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=G_WINDOW, outline=G_EDGE)
        ink, faint = G_INK, G_FAINT
        warm, sour, cool = G_WARM, G_SOUR, G_COOL
    xx, yy = x + 8, y + 8
    install_glyph(xx, yy + 1, 22, (235, 235, 235, 255))
    text(xx + 28, yy + 2, K("CC_GroupMove_Label"), SMALL, ink)
    yy += 24
    text(xx, yy + 2, K("CC_GroupMove_Note_PickedAlong", picked, along), TINY, faint)
    yy += 24
    px = xx
    px += pill(px, yy, K("CC_GroupMove_Note_Fit", fit), warm, own) + 4
    px += pill(px, yy, K("CC_GroupMove_Note_WontFit", stays), sour, own) + 4
    pill(px, yy, K("CC_GroupMove_Note_Turned", 90), cool, own)
    yy += 22
    # The reason, with the chair's own picture.
    ix, iy = xx, yy + 1
    d.rectangle([ix + 3, iy + 3, ix + 15, iy + 15], fill=(108, 74, 44), outline=(60, 40, 22))
    d.line([ix + 3, iy + 13, ix + 15, iy + 13], fill=(60, 40, 22), width=3)
    text(xx + 24, yy + 2, K("CC_GroupMove_Note_Reason_Many", stays, reason), TINY, ink)
    yy += 24
    for ln in keys_lines:
        text(xx, yy, ln, TINY, faint)
        yy += LINE[TINY]
    return h


note_x, note_y = centre(*AT)[0] + 26, centre(*AT)[1] + 10
note(note_x, note_y, own=True)

# The game's rotate buttons above the command bar, with the rotate keys' labels (RotateControls.Draw).
rot_y = MY + MAP_H - 84
for i, (key, arrow) in enumerate((("Q", "left"), ("E", "right"))):
    bx = MX + 18 + i * 70
    rbox(bx, rot_y, 64, 64, (40, 40, 40, 220), (110, 110, 110, 255), 4)
    cx, cy = bx + 32, rot_y + 30
    d.arc([cx - 16, cy - 16, cx + 16, cy + 16], 200 if arrow == "left" else -20, 340 if arrow == "left" else 160, fill=(230, 230, 230), width=4)
    if arrow == "left":
        d.polygon([(cx - 22, cy - 2), (cx - 10, cy - 2), (cx - 16, cy + 8)], fill=(230, 230, 230))
    else:
        d.polygon([(cx + 22, cy - 2), (cx + 10, cy - 2), (cx + 16, cy + 8)], fill=(230, 230, 230))
    text(bx + 32 - tw(key, MEDIUM) / 2, rot_y + 40, key, MEDIUM, (255, 255, 255, 255))

# ---------------------------------------------------------------- the command bar -------------------------------------

bar_y = MY + MAP_H + 12
d.rectangle([MX, bar_y - 6, MX + MAP_W - 1, bar_y + 100], fill=(22, 23, 24))
text(MX + 8, bar_y, "The selection's commands (the game's buttons, drawn plainly):", TINY, FAINT)
gx = MX + 8
gy = bar_y + 18


def command(x, label, glyph, count=None, lit=False):
    s = 75
    d.rectangle([x, gy, x + s - 1, gy + s - 1], fill=(52, 54, 56) if not lit else (70, 66, 54), outline=(120, 120, 120) if not lit else GOLD[:3])
    glyph(x + 14, gy + 8, 46)
    for i, ln in enumerate(wrap(label, TINY, s - 6)[:2]):
        text(x + s / 2 - tw(ln, TINY) / 2, gy + s - 30 + i * 13, ln, TINY, (255, 255, 255, 255))
    if count:
        # UiKit-free: the game's own top-right label on a command (Command.TopRightLabel).
        text(x + s - 6 - tw(str(count), SMALL), gy + 3, str(count), SMALL, (255, 255, 255, 255))
    return s + 6


def glyph_deconstruct(x, y, s):
    d.line([x + 8, y + 8, x + s - 8, y + s - 14], fill=(230, 230, 230), width=4)
    d.line([x + s - 8, y + 8, x + 8, y + s - 14], fill=(230, 230, 230), width=4)


def glyph_copy(x, y, s):
    d.rectangle([x + 6, y + 4, x + s - 16, y + s - 18], outline=(230, 230, 230), width=3)
    d.rectangle([x + 14, y + 12, x + s - 8, y + s - 10], outline=(230, 230, 230), width=3)


def glyph_install(x, y, s):
    install_glyph(x, y - 2, s - 6, (235, 235, 235, 255))


gx += command(gx, "Deconstruct", glyph_deconstruct)
gx += command(gx, "Copy", glyph_copy)
gx += command(gx, "Reinstall", glyph_install)
gx += command(gx, K("CC_GroupMove_Label"), glyph_install, count=picked, lit=True)
text(gx + 10, gy + 18, "\"" + K("CC_GroupMove_Label") + "\" shows once for the whole selection, beside the game's Reinstall,", TINY, FAINT)
text(gx + 10, gy + 32, "with how many are selected in its corner; its key is set under Options, Keyboard, Rimfolk.", TINY, FAINT)
text(gx + 10, gy + 50, "It shows for two or more things the colony can reinstall, or one with something on it.", TINY, DIM)

# ---------------------------------------------------------------- the right column ------------------------------------

rx = MX + MAP_W + GAP
y = MY
text(rx, y, K("CC_GroupMove_Label"), MEDIUM, HEAD)
y += 30


def caption(s, c=FAINT, f=TINY, width=W_RIGHT):
    global y
    y += para(rx, y, s, f, c, width) + 6


caption("Select with a box or Shift-clicks, then the button. The group follows the mouse as the game's ghosts: green where a "
        "piece fits and red where it doesn't, by the game's own placing check, with where it stands outlined faintly.")
caption("Q and E (the game's rotate keys), the rotate buttons or the mouse wheel turn the whole group about its middle; "
        "the chairs keep facing the table. While a group is held the wheel turns it and the camera doesn't zoom.")
caption("The two pots on the table weren't selected: what stands on a selected piece, or hangs on a selected wall, comes along.")
y += 6
text(rx, y, "The note by the mouse, in the game's look:", TINY, FAINT)
y += 18
y += note(rx, y, own=False) + 18

text(rx, y, "After the click, the game's message (and placing sound):", TINY, FAINT)
y += 18
msg = K("CC_GroupMove_DoneSome", K("CC_GroupMove_Count_Many", fit), K("CC_GroupMove_Stay_One") if stays == 1 else K("CC_GroupMove_Stay_Many", stays), reason)
for ln in wrap(msg, SMALL, W_RIGHT - 8):
    d.text((rx + 5, y + 1), ln, font=SMALL, fill=(0, 0, 0, 200))
    d.text((rx + 4, y), ln, font=SMALL, fill=(255, 255, 255, 255))
    y += LINE[SMALL]
y += 10
caption("The game's own reinstall orders are placed for the " + str(fit) + " that fit; the " + str(stays) + " chairs on the wall stay where they "
        "stand. Colonists uninstall, carry and reinstall each piece as with Reinstall. A piece in the way of another (a group "
        "set down one cell over) is uninstalled first, never taken apart. Right-click or Escape puts the group back.")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT, optimize=True)
print("wrote", os.path.relpath(OUT, ROOT))
