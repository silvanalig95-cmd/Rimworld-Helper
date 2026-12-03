#!/usr/bin/env python3
"""
Draws Rimfolk's interface icons: white glyphs on transparent, 64x64 RGBA, tinted in game like vanilla icons.

Each glyph is drawn as a mask at 4x (256x256) and scaled down, which gives clean antialiased edges. Shapes are
bold, with cutouts at least ~20 units wide at 4x, so they stay readable at 16 to 24 px.

Usage (from the repository root):
    python3 Tools/make_icons.py            # writes Textures/ColonyCouncil/Icons/*.png and Tools/icons_preview.png
    python3 Tools/make_icons.py --preview  # only the contact sheet

Needs Pillow (pip install pillow).
"""
import math
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

S = 256  # drawing size (4x)
OUT = 64  # texture size
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICON_DIR = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
PREVIEW = os.path.join(ROOT, "Tools", "icons_preview.png")
ON, OFF = 255, 0


# ---------------------------------------------------------------- primitives

def new():
    return Image.new("L", (S, S), 0)


def circle(m, cx, cy, r, fill=ON):
    ImageDraw.Draw(m).ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)


def ring(m, cx, cy, r, w, fill=ON):
    ImageDraw.Draw(m).ellipse([cx - r, cy - r, cx + r, cy + r], outline=fill, width=w)


def ellipse(m, x0, y0, x1, y1, fill=ON):
    ImageDraw.Draw(m).ellipse([x0, y0, x1, y1], fill=fill)


def rect(m, x0, y0, x1, y1, r=0, fill=ON):
    d = ImageDraw.Draw(m)
    if r > 0:
        d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=fill)
    else:
        d.rectangle([x0, y0, x1, y1], fill=fill)


def poly(m, pts, fill=ON):
    ImageDraw.Draw(m).polygon([(float(x), float(y)) for x, y in pts], fill=fill)


def line(m, pts, w, fill=ON, caps=True):
    d = ImageDraw.Draw(m)
    d.line([(float(x), float(y)) for x, y in pts], fill=fill, width=int(w), joint="curve")
    if caps:
        for x, y in (pts[0], pts[-1]):
            circle(m, x, y, w / 2.0, fill)


def arc(m, cx, cy, r, start, end, w, fill=ON):
    """Angles in degrees, 0 at three o'clock, clockwise (screen y points down)."""
    ImageDraw.Draw(m).arc([cx - r, cy - r, cx + r, cy + r], start, end, fill=fill, width=int(w))


def rotate(pts, cx, cy, deg):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]


def bezier(p0, p1, p2, p3, n=24):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
                    u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1]))
    return out


def star(cx, cy, ro, ri, points=5, rot=-90):
    pts = []
    for i in range(points * 2):
        r = ro if i % 2 == 0 else ri
        a = math.radians(rot + i * 180.0 / points)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def union(*ms):
    out = ms[0]
    for m in ms[1:]:
        out = ImageChops.lighter(out, m)
    return out


def minus(a, b):
    return ImageChops.subtract(a, b)


def grow(m, px):
    """Dilate a mask by about px units (for the gap where one shape passes over another)."""
    size = int(px) * 2 + 1
    return m.filter(ImageFilter.MaxFilter(size if size % 2 == 1 else size + 1))


def over(top, below, gap=12):
    """`top` drawn over `below`, with a transparent gap between them."""
    return union(minus(below, grow(top, gap)), top)


def clip_below(m, y):
    rect(m, 0, y, S, S, fill=OFF)


# ---------------------------------------------------------------- shared pieces

def bubble(m):
    rect(m, 20, 28, 236, 182, r=44)
    poly(m, [(60, 168), (118, 168), (50, 236)])


def bust(m, cx, cy, head, body_w, body_h, fill=ON):
    """Head and shoulders, cut flat at the bottom by the caller."""
    circle(m, cx, cy, head, fill)
    top = cy + head + 10
    ellipse(m, cx - body_w / 2, top, cx + body_w / 2, top + body_h * 2, fill)


def shield(m, fill=ON, x0=36, y0=20, x1=220, y1=240):
    cx = (x0 + x1) / 2
    right = bezier((x1, y0 + 34), (x1, y0 + 140), (cx + 40, y1 - 30), (cx, y1))
    left = bezier((cx, y1), (cx - 40, y1 - 30), (x0, y0 + 140), (x0, y0 + 34))
    pts = [(cx, y0), (x1, y0 + 34)] + right[1:] + left[1:] + [(x0, y0 + 34)]
    poly(m, pts, fill)


def leaf(p_start, p_end, width, bend=0.0):
    """A pointed leaf from p_start to p_end, `width` across at the widest."""
    (x0, y0), (x1, y1) = p_start, p_end
    dx, dy = x1 - x0, y1 - y0
    length = math.hypot(dx, dy)
    nx, ny = -dy / length, dx / length
    mx, my = x0 + dx * 0.5 + nx * bend, y0 + dy * 0.5 + ny * bend
    a = bezier((x0, y0), (x0 + dx * 0.15 + nx * width * 0.75, y0 + dy * 0.15 + ny * width * 0.75),
               (mx + dx * 0.3 + nx * width * 0.55, my + dy * 0.3 + ny * width * 0.55), (x1, y1))
    b = bezier((x1, y1), (mx + dx * 0.3 - nx * width * 0.55, my + dy * 0.3 - ny * width * 0.55),
               (x0 + dx * 0.15 - nx * width * 0.75, y0 + dy * 0.15 - ny * width * 0.75), (x0, y0))
    return a + b[1:]


def rrect_pts(cx, cy, w, h, deg):
    pts = [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)]
    return rotate(pts, cx, cy, deg)


def check(m, pts, w, fill):
    line(m, pts, w, fill)


def sword(deg):
    """A sword pointing up-right along the diagonal, rotated by deg."""
    m = new()
    c = (128, 128)
    poly(m, [(114, 22), (128, -2), (142, 22), (142, 168), (114, 168)])
    rect(m, 76, 166, 180, 190, r=10)
    rect(m, 115, 188, 141, 230)
    circle(m, 128, 238, 18)
    return m.rotate(-deg, resample=Image.BICUBIC, center=c)


# ---------------------------------------------------------------- the glyphs

def g_colony():
    m = new()
    rect(m, 170, 40, 198, 110)  # chimney
    poly(m, [(128, 22), (240, 118), (210, 118), (210, 234), (46, 234), (46, 118), (16, 118)])
    rect(m, 106, 156, 150, 234, r=6, fill=OFF)  # door
    return m


def g_people():
    back = new()
    bust(back, 172, 76, 38, 128, 70)
    clip_below(back, 196)
    front = new()
    bust(front, 98, 100, 44, 150, 84)
    clip_below(front, 236)
    return over(front, back, 12)


def g_council():
    m = new()
    poly(m, [(18, 92), (128, 22), (238, 92)])
    rect(m, 34, 100, 222, 122)
    for x in (52, 113, 174):
        rect(m, x, 132, x + 30, 202)
    rect(m, 24, 210, 232, 236, r=4)
    circle(m, 128, 72, 14, OFF)
    return m


def g_history():
    m = new()
    rect(m, 46, 18, 210, 46, r=10)
    rect(m, 46, 210, 210, 238, r=10)
    glass = [(70, 46), (186, 46), (186, 70), (142, 126), (142, 130), (186, 186), (186, 210), (70, 210), (70, 186),
             (114, 130), (114, 126), (70, 70)]
    poly(m, glass)
    # The top bulb is mostly empty; the sand has run to the bottom.
    poly(m, [(92, 66), (164, 66), (164, 70), (132, 108), (124, 108), (92, 70)], OFF)
    poly(m, [(92, 190), (164, 190), (164, 186), (140, 158), (116, 158), (92, 186)], OFF)
    poly(m, [(100, 190), (156, 190), (128, 160)])
    return m


def g_almanac():
    m = new()
    rect(m, 40, 20, 216, 228, r=16)
    rect(m, 72, 20, 86, 228, fill=OFF)  # spine
    rect(m, 106, 62, 192, 98, r=6, fill=OFF)  # title plate
    poly(m, [(156, 180), (196, 180), (196, 248), (176, 230), (156, 248)], OFF)  # room for the ribbon
    poly(m, [(166, 170), (186, 170), (186, 240), (176, 228), (166, 240)])  # ribbon
    return m


def g_overview():
    m = new()
    rect(m, 24, 24, 118, 118, r=18)
    rect(m, 138, 24, 232, 118, r=18)
    rect(m, 24, 138, 118, 232, r=18)
    rect(m, 138, 138, 232, 232, r=18)
    return m


def g_priorities():
    m = new()
    rect(m, 40, 36, 216, 238, r=18)  # board
    rect(m, 88, 16, 168, 54, r=10, fill=OFF)
    rect(m, 96, 22, 160, 48, r=8)  # clip
    for y in (102, 168):
        check(m, [(66, 0 + y), (82, 16 + y), (108, -10 + y)], 16, OFF)
        rect(m, 122, y - 6, 190, y + 8, r=6, fill=OFF)
    return m


def g_moods():
    m = new()
    circle(m, 128, 128, 108)
    ellipse(m, 78, 74, 106, 118, OFF)
    ellipse(m, 150, 74, 178, 118, OFF)
    arc(m, 128, 128, 66, 25, 155, 22, OFF)
    return m


def g_world():
    m = new()
    circle(m, 128, 128, 108)
    ImageDraw.Draw(m).ellipse([82, 20, 174, 236], outline=OFF, width=16)
    rect(m, 20, 120, 236, 136, fill=OFF)
    rect(m, 120, 20, 136, 236, fill=OFF)
    return m


def g_rooms():
    m = new()
    ImageDraw.Draw(m).rectangle([22, 22, 234, 234], outline=ON, width=26)
    rect(m, 106, 22, 132, 136)  # wall from the top
    rect(m, 106, 110, 234, 136)  # wall to the right
    rect(m, 22, 156, 48, 204, fill=OFF)  # front door
    rect(m, 156, 208, 200, 234, fill=OFF)  # back door
    return m


def g_roster():
    m = new()
    for y in (52, 128, 204):
        circle(m, 52, y, 26)
        rect(m, 96, y - 16, 232, y + 16, r=16)
    return m


def g_bonds():
    m = new()
    nodes = [(62, 66), (198, 84), (108, 198)]
    for i in range(3):
        a, b = nodes[i], nodes[(i + 1) % 3]
        line(m, [a, b], 22)
    for x, y in nodes:
        circle(m, x, y, 52, OFF)
        circle(m, x, y, 40)
    return m


def g_wishes():
    m = new()
    bubble(m)
    poly(m, star(128, 108, 54, 22), OFF)
    return m


def g_decrees():
    m = new()
    rect(m, 60, 40, 196, 206)  # sheet
    rect(m, 30, 20, 226, 56, r=18)  # top roll
    rect(m, 30, 196, 226, 232, r=18)  # bottom roll
    rect(m, 46, 30, 62, 46, r=8, fill=OFF)
    for y in (82, 118, 154):
        rect(m, 86, y, 170, y + 14, r=6, fill=OFF)
    return m


def g_ambition():
    m = new()
    poly(m, [(12, 232), (104, 100), (136, 146), (166, 112), (244, 232)])
    poly(m, [(104, 100), (124, 128), (112, 124), (104, 136), (96, 124), (84, 128)], OFF)  # snow line
    rect(m, 96, 18, 110, 104)  # pole
    poly(m, [(110, 20), (176, 42), (110, 66)])  # flag
    return m


def g_ways():
    m = new()
    ring(m, 128, 128, 112, 24)
    needle = [(128, 40), (154, 128), (128, 216), (102, 128)]
    poly(m, rotate(needle, 128, 128, 40))
    circle(m, 128, 128, 14, OFF)
    return m


def g_chronicle():
    m = new()
    poly(m, [(14, 58), (116, 74), (116, 222), (14, 206)])
    poly(m, [(140, 74), (242, 58), (242, 206), (140, 222)])
    for i, y in enumerate((106, 144)):
        line(m, [(40, y - 4 + i * 2), (94, y + 4 + i * 2)], 12, OFF)
        line(m, [(162, y + 4 + i * 2), (216, y - 4 + i * 2)], 12, OFF)
    return m


def g_dreams():
    m = new()
    circle(m, 112, 140, 96)
    circle(m, 160, 104, 84, OFF)
    poly(m, star(190, 56, 34, 9, 4, -90))
    poly(m, star(216, 146, 22, 6, 4, -90))
    return m


def g_calendar():
    """A wall calendar: two rings on top, a header band, a grid of days with one marked."""
    m = new()
    rect(m, 22, 46, 234, 234, r=24)
    rect(m, 40, 98, 216, 108, fill=OFF)  # under the header band
    cell, gap = 28, 12
    for row in range(3):
        for col in range(4):
            x = 52 + col * (cell + gap)
            y = 122 + row * (cell + gap)
            if (row, col) != (1, 2):
                rect(m, x, y, x + cell, y + cell, r=6, fill=OFF)
    rings = new()
    for cx in (82, 174):
        rect(rings, cx - 13, 14, cx + 13, 76, r=13)
    return over(rings, m, 10)


def g_week():
    """This week: a page with a header band and a bold check: what needs doing."""
    m = new()
    rect(m, 22, 30, 234, 230, r=24)
    rect(m, 42, 84, 214, 210, r=10, fill=OFF)  # the page under the header band
    check(m, [(78, 148), (114, 182), (180, 112)], 28, ON)
    return m


def g_table():
    """Everyone: a table with a header row and a grid of cells."""
    m = new()
    rect(m, 20, 34, 236, 222, r=18)
    for x0, x1 in ((36, 92), (106, 162), (176, 220)):
        for y0, y1 in ((94, 142), (156, 206)):
            rect(m, x0, y0, x1, y1, r=6, fill=OFF)
    return m


def g_dilemmas():
    """Dilemmas: a signpost, one arm each way."""
    m = new()
    rect(m, 116, 30, 140, 238, r=8)  # the post
    rect(m, 84, 222, 172, 240, r=8)  # its foot
    poly(m, [(30, 82), (62, 50), (150, 50), (150, 114), (62, 114)])  # pointing left
    poly(m, [(106, 128), (194, 128), (226, 160), (194, 192), (106, 192)])  # pointing right
    return m


def g_pin():
    """The pin: a push pin, head up."""
    m = new()
    rect(m, 80, 18, 176, 54, r=14)  # the cap
    poly(m, [(100, 50), (156, 50), (168, 132), (88, 132)])  # the body
    rect(m, 62, 128, 194, 158, r=12)  # the collar
    line(m, [(128, 158), (128, 240)], 16)  # the needle
    return m


def g_back():
    """Back (the corner's way back through Rimfolk's windows): a bold arrow pointing left."""
    m = new()
    poly(m, [(28, 128), (120, 40), (120, 96), (228, 96), (228, 160), (120, 160), (120, 216)])
    return m


def g_forward():
    """Forward: the back arrow turned to point right."""
    return g_back().transpose(Image.FLIP_LEFT_RIGHT)


def g_inbox():
    """The inbox (This week, what waits on you): a tray with a dip in its rim, seen from the front."""
    m = new()
    poly(m, [(18, 140), (56, 40), (200, 40), (238, 140), (238, 222), (18, 222)])
    poly(m, [(54, 132), (82, 64), (174, 64), (202, 132)], fill=OFF)  # the tray's inside, above the rim
    poly(m, [(44, 152), (98, 152), (114, 178), (142, 178), (158, 152), (212, 152), (212, 198), (44, 198)], fill=OFF)  # its front, with the dip
    return m


def g_search():
    """Search: a magnifying glass, its handle down to the right."""
    m = new()
    ring(m, 104, 104, 70, 26)
    line(m, [(156, 156), (226, 226)], 34)
    return m


def g_settings():
    """Rimfolk's settings (the gear beside each view's "?" where the game has no gear of its own): eight teeth round a ring."""
    m = new()
    circle(m, 128, 128, 82)
    tooth = rrect_pts(128, 36, 46, 56, 0)  # one tooth at the top, its foot inside the ring
    for k in range(8):
        poly(m, rotate(tooth, 128, 128, k * 45))
    circle(m, 128, 128, 36, OFF)
    return m


# The region window's views, its map's lenses and modes (Source/ColonyCouncil/UI/Region/)

def g_away():
    """Here and away: an arrow to a post, someone on the way."""
    m = new()
    rect(m, 196, 28, 228, 228, r=10)  # the post
    rect(m, 24, 106, 132, 150, r=8)  # the arrow's shaft
    poly(m, [(116, 54), (184, 128), (116, 202)])  # its head
    return m


def g_lens_land():
    """The Land lens: a mountain and its foothill."""
    m = new()
    poly(m, [(14, 214), (96, 62), (150, 158), (178, 118), (242, 214)])
    poly(m, [(96, 104), (128, 164), (64, 164)], fill=OFF)  # the snow line's notch, so it reads as a peak
    return m


def g_lens_stance():
    """Stance and ties: two rings linked."""
    m = new()
    ring(m, 92, 128, 70, 26)
    ring(m, 164, 128, 70, 26)
    return m


def g_lens_fortunes():
    """Fortunes: three bars rising and an arrow up."""
    m = new()
    rect(m, 26, 162, 70, 234, r=6)
    rect(m, 106, 116, 150, 234, r=6)
    rect(m, 186, 70, 230, 234, r=6)
    poly(m, [(208, 14), (250, 60), (166, 60)])
    return m


def g_lens_threats():
    """Threats: two blades crossed."""
    m = new()
    line(m, [(46, 46), (210, 210)], 30)
    line(m, [(210, 46), (46, 210)], 30)
    line(m, [(26, 170), (86, 230)], 26)  # the guards
    line(m, [(230, 170), (170, 230)], 26)
    return m


def g_lens_trade():
    """Trade: a pair of scales."""
    m = new()
    rect(m, 116, 30, 140, 216)  # the post
    rect(m, 64, 208, 192, 232, r=8)  # its foot
    rect(m, 28, 58, 228, 80, r=8)  # the beam
    poly(m, [(52, 80), (10, 160), (94, 160)])  # the pans
    poly(m, [(204, 80), (162, 160), (246, 160)])
    return m


def g_lens_ours():
    """Ours: a flag on its pole."""
    m = new()
    rect(m, 50, 24, 76, 238, r=8)
    poly(m, [(76, 32), (226, 32), (186, 86), (226, 140), (76, 140)])
    return m


def g_mode_map():
    """Map (a mode): a folded map."""
    m = new()
    poly(m, [(18, 58), (90, 28), (166, 58), (238, 28), (238, 200), (166, 230), (90, 200), (18, 230)])
    rect(m, 80, 40, 100, 210, fill=OFF)  # the folds
    rect(m, 156, 46, 176, 218, fill=OFF)
    return m


def g_mode_list():
    """List (a mode): three rows, each with its dot."""
    m = new()
    for y in (60, 128, 196):
        circle(m, 40, y, 20)
        rect(m, 86, y - 16, 236, y + 16, r=10)
    return m


def g_more():
    """More (the bottom bar's button for the buttons put away): three bold dots in a row."""
    m = new()
    for cx in (52, 128, 204):
        circle(m, cx, 128, 30)
    return m


def g_plan():
    """Next steps: three lines of a list, the first two ticked, the third still open."""
    m = new()
    for i, (y, done) in enumerate(((56, True), (128, True), (200, False))):
        if done:
            check(m, [(30, y + 4), (54, y + 28), (92, y - 24)], 18, ON)
        else:
            ring(m, 58, y, 22, 12)
        rect(m, 118, y - 12, 232, y + 12, r=10)
    return m


def g_base():
    """The base looked over: a ground plan of three rooms, a magnifying glass over the corner."""
    m = new()
    ImageDraw.Draw(m).rectangle([22, 40, 200, 234], outline=ON, width=22)
    rect(m, 100, 40, 122, 150)  # wall down the middle
    rect(m, 22, 128, 200, 150)  # wall across
    rect(m, 22, 72, 44, 108, fill=OFF)  # the door in
    rect(m, 100, 92, 122, 118, fill=OFF)  # a door through
    ring(m, 184, 70, 46, 18)
    line(m, [(216, 102), (246, 132)], 22)
    return m


def g_making():
    """What you could make: a chain of three links, raw to made, with an arrowhead at the end."""
    m = new()
    for cx in (52, 128, 204):
        ring(m, cx, 128, 34, 16)
    rect(m, 86, 118, 94, 138)
    rect(m, 162, 118, 170, 138)
    poly(m, [(196, 60), (248, 128), (196, 196), (196, 170), (222, 128), (196, 86)])
    return m


def g_rearrange():
    """Rearrange a room: a room's outline with two pieces inside, and an arrow moving one across."""
    m = new()
    ImageDraw.Draw(m).rectangle([22, 40, 234, 234], outline=ON, width=22)
    rect(m, 54, 150, 110, 206, r=6)
    rect(m, 146, 68, 202, 124, r=6, fill=OFF)
    ImageDraw.Draw(m).rectangle([146, 68, 202, 124], outline=ON, width=12)
    line(m, [(82, 128), (82, 96), (130, 96)], 14)
    poly(m, [(124, 76), (150, 96), (124, 116)])
    return m


def g_journals():
    m = new()
    rect(m, 52, 20, 214, 236, r=16)
    for y in (58, 104, 150, 196):
        rect(m, 30, y - 9, 70, y + 9, r=9, fill=OFF)
        rect(m, 34, y - 6, 66, y + 6, r=6)
    for y in (78, 118, 158):
        rect(m, 98, y, 188, y + 14, r=6, fill=OFF)
    return m


# Markers

def g_trust():
    m = new()
    shield(m)
    check(m, [(78, 128), (114, 164), (180, 94)], 26, OFF)
    return m


def g_office():
    m = new()
    poly(m, [(62, 14), (110, 14), (150, 108), (112, 122)])
    poly(m, [(194, 14), (146, 14), (106, 108), (144, 122)])
    circle(m, 128, 168, 76, OFF)
    circle(m, 128, 168, 64)
    poly(m, star(128, 172, 38, 16), OFF)
    return m


def g_lifegoal():
    m = new()
    circle(m, 128, 128, 110)
    circle(m, 128, 128, 84, OFF)
    circle(m, 128, 128, 60)
    circle(m, 128, 128, 36, OFF)
    circle(m, 128, 128, 16)
    return m


def g_secret():
    m = new()
    arc(m, 128, 104, 62, 180, 360, 26)
    rect(m, 66, 100, 92, 124)
    rect(m, 164, 100, 190, 124)
    rect(m, 40, 114, 216, 238, r=22)
    circle(m, 128, 162, 20, OFF)
    poly(m, [(118, 168), (138, 168), (144, 206), (112, 206)], OFF)
    return m


def g_vendetta():
    dagger = new()
    circle(dagger, 128, 22, 20)
    rect(dagger, 114, 34, 142, 86, r=4)
    rect(dagger, 70, 84, 186, 112, r=12)
    poly(dagger, [(104, 112), (152, 112), (152, 190), (128, 246), (104, 190)])
    dagger = dagger.rotate(-30, resample=Image.BICUBIC, center=(128, 128))
    drop = new()
    circle(drop, 58, 196, 32)
    poly(drop, [(28, 190), (58, 120), (88, 190)])
    return over(dagger, drop, 12)


def g_nemesis():
    m = new()
    circle(m, 128, 108, 94)
    rect(m, 78, 150, 178, 230, r=18)
    ellipse(m, 64, 92, 116, 146, OFF)
    ellipse(m, 140, 92, 192, 146, OFF)
    poly(m, [(128, 150), (112, 180), (144, 180)], OFF)
    for x in (104, 128, 152):
        rect(m, x - 6, 196, x + 6, 232, fill=OFF)
    return m


def g_dream():
    m = new()
    circle(m, 120, 134, 104)
    circle(m, 172, 96, 92, OFF)
    return m


def g_journal():
    m = new()
    feather = leaf((220, 22), (70, 186), 74, bend=-6)
    poly(m, feather)
    line(m, [(206, 40), (66, 190)], 12, OFF, caps=False)
    for t in (0.38, 0.62):
        x, y = 206 + (66 - 206) * t, 40 + (190 - 40) * t
        line(m, [(x, y), (x + 34, y + 10)], 10, OFF, caps=False)
    line(m, [(78, 178), (30, 232)], 18)
    return m


def g_worldevent():
    planet = new()
    circle(planet, 128, 128, 70)
    ringm = new()
    ImageDraw.Draw(ringm).ellipse([10, 96, 246, 160], outline=ON, width=20)
    # The ring passes in front of the planet's lower half and behind its upper half.
    front = ringm.copy()
    rect(front, 0, 0, S, 128, fill=OFF)
    back = minus(ringm, front)
    front = front.rotate(22, resample=Image.BICUBIC, center=(128, 128))
    back = back.rotate(22, resample=Image.BICUBIC, center=(128, 128))
    return over(front, union(minus(back, grow(planet, 12)), planet), 12)


def g_raid():
    a = sword(45)
    b = sword(-45)
    return over(a, b, 12)


def g_trader():
    m = new()
    poly(m, [(78, 22), (178, 22), (156, 66), (100, 66)])  # top
    rect(m, 92, 72, 164, 96, r=10)  # tie
    ellipse(m, 30, 90, 226, 242)  # sack
    rect(m, 84, 70, 172, 98, r=12, fill=OFF)
    rect(m, 94, 76, 162, 92, r=8)
    ring(m, 128, 168, 40, 16, OFF)
    rect(m, 121, 146, 135, 190, fill=OFF)
    return m


def g_visitor():
    m = new()

    def foot(cx, cy, deg):
        f = new()
        ellipse(f, cx - 30, cy - 62, cx + 30, cy + 28)
        ellipse(f, cx - 24, cy + 40, cx + 24, cy + 84)
        return f.rotate(deg, resample=Image.BICUBIC, center=(cx, cy))

    return union(foot(84, 140, 12), foot(172, 86, -12))


def g_death():
    m = new()
    circle(m, 128, 96, 76)
    rect(m, 52, 96, 204, 214)
    rect(m, 28, 208, 228, 238, r=8)
    rect(m, 117, 70, 139, 178, fill=OFF)
    rect(m, 92, 96, 164, 116, fill=OFF)
    return m


def g_birth():
    m = new()
    stem = bezier((128, 236), (124, 196), (132, 160), (128, 116))
    line(m, stem, 20)
    poly(m, leaf((124, 150), (24, 92), 62, bend=-10))
    poly(m, leaf((132, 122), (232, 40), 70, bend=10))
    rect(m, 60, 226, 196, 244, r=9)
    return m


def g_wedding():
    a = new()
    ring(a, 90, 128, 72, 24)
    b = new()
    ring(b, 166, 128, 72, 24)
    # The left ring passes over the right one at the top crossing, under it at the bottom one.
    m = over(a, b, 10)
    region = new()
    rect(region, 0, 128, 256, 256)
    b_low = ImageChops.multiply(b, region)
    return over(b_low, m, 10)


def g_decree():
    m = new()
    poly(m, rrect_pts(150, 84, 136, 58, 45))  # head
    poly(m, rrect_pts(196, 130, 24, 80, 45))  # bands at both ends
    poly(m, rrect_pts(104, 38, 24, 80, 45))
    line(m, [(150, 84), (44, 190)], 24)  # handle
    rect(m, 128, 206, 238, 236, r=10)  # block
    return m


def g_promise():
    m = new()
    bubble(m)
    check(m, [(78, 104), (114, 138), (178, 72)], 26, OFF)
    return m


def g_warning():
    m = new()
    tri = [(128, 22), (236, 222), (20, 222)]
    poly(m, tri)
    line(m, tri + [tri[0]], 20, ON, caps=False)
    for x, y in tri:
        circle(m, x, y, 10)
    rect(m, 116, 82, 140, 160, r=8, fill=OFF)
    circle(m, 128, 190, 15, OFF)
    return m


def g_heart():
    m = new()
    circle(m, 80, 92, 60)
    circle(m, 176, 92, 60)
    poly(m, [(26, 116), (230, 116), (128, 230)])
    poly(m, [(30, 100), (128, 104), (226, 100), (128, 232)])
    return m


def g_strain():
    """Strain near breaking (the colonist bar's badge): the heart with a crack down it."""
    m = g_heart()
    line(m, [(128, 52), (104, 104), (150, 140), (116, 182), (130, 236)], 26, OFF, caps=False)
    return m


def g_leaving():
    """About to leave the colony (the colonist bar's badge): a doorway, and an arrow heading out of it."""
    m = new()
    rect(m, 24, 26, 136, 230, r=14)
    rect(m, 52, 54, S, 202, fill=OFF)  # hollow it, open on the right
    rect(m, 84, 110, 186, 146, r=8)  # the arrow's shaft
    poly(m, [(170, 66), (242, 128), (170, 190)])  # its head
    return m


def g_bar_dot():
    """A plain round dot: the badges' dark backing on the colonist bar, and the break dot."""
    m = new()
    circle(m, 128, 128, 122)
    return m


def g_bar_ring():
    """The colonist bar's break ring: a soft band along a portrait's edge, strongest at the edge, clear in the middle."""
    outer = new()
    rect(outer, 0, 0, S - 1, S - 1, r=36)
    hard_inner = new()
    rect(hard_inner, 11, 11, S - 12, S - 12, r=28)
    soft_inner = new()
    rect(soft_inner, 20, 20, S - 21, S - 21, r=24)
    soft = minus(outer, soft_inner).filter(ImageFilter.GaussianBlur(8)).point(lambda v: v * 3 // 4)
    return ImageChops.multiply(union(minus(outer, hard_inner), soft), outer)


def g_trendup():
    m = new()
    poly(m, [(128, 40), (224, 176), (32, 176)])
    return m


def g_trenddown():
    m = new()
    poly(m, [(128, 216), (224, 80), (32, 80)])
    return m


# On-screen panels (Source/ColonyCouncil/Hud/)

def g_panels():
    """The panels' switch: a screen frame with a tall panel on the left and two small ones on the right."""
    m = new()
    rect(m, 14, 30, 242, 226, r=22)
    rect(m, 36, 52, 220, 204, r=10, fill=OFF)
    rect(m, 52, 68, 108, 188, r=8)
    rect(m, 150, 68, 204, 110, r=8)
    rect(m, 150, 128, 204, 170, r=8)
    return m


def g_power():
    """Power: a lightning bolt."""
    m = new()
    poly(m, [(150, 14), (52, 146), (118, 146), (96, 242), (204, 100), (136, 100), (172, 14)])
    return m


def g_temperature():
    """Temperature: a thermometer, its bulb filled."""
    m = new()
    rect(m, 98, 18, 158, 170, r=30)
    circle(m, 128, 192, 50)
    rect(m, 116, 40, 140, 160, r=12, fill=OFF)
    circle(m, 128, 192, 30, OFF)
    circle(m, 128, 192, 22)
    rect(m, 120, 96, 136, 190, r=6)
    for y in (64, 96, 128):
        rect(m, 168, y - 6, 206, y + 6, r=5)
    return m


def g_weather():
    """The weather page (the region window's Weather view), and rain on it: a cloud with three streaks of rain under it."""
    m = new()
    circle(m, 90, 108, 50)
    circle(m, 149, 83, 57)
    circle(m, 192, 120, 42)
    circle(m, 46, 132, 32)
    rect(m, 26, 100, 236, 164, r=32)
    for x in (86, 138, 190):
        line(m, [(x, 188), (x - 17, 228)], 18)
        circle(m, x, 188, 9)
        circle(m, x - 17, 228, 9)
    return m


# ---------------------------------------------------------------- the weather page's glyphs (the region window's Weather view)

def wx_cloud(m, dy=0, fill=ON):
    """The weather glyphs' cloud, its foot at y 164 + dy."""
    circle(m, 90, 108 + dy, 50, fill)
    circle(m, 149, 83 + dy, 57, fill)
    circle(m, 192, 120 + dy, 42, fill)
    circle(m, 46, 132 + dy, 32, fill)
    rect(m, 26, 100 + dy, 236, 164 + dy, r=32, fill=fill)


def wx_flake(m, cx, cy, r, w):
    """A snowflake: six arms from the middle, each with a small fork pointing out."""
    for k in range(6):
        a = math.radians(90 + k * 60)
        line(m, [(cx, cy), (cx + r * math.cos(a), cy - r * math.sin(a))], w)
        bx, by = cx + 0.56 * r * math.cos(a), cy - 0.56 * r * math.sin(a)
        for side in (42, -42):
            b = a + math.radians(side)
            line(m, [(bx, by), (bx + 0.34 * r * math.cos(b), by - 0.34 * r * math.sin(b))], w * 0.8)


def wx_drop(m, cx, cy, s, fill=ON):
    """A rain drop, its round foot at (cx, cy), s its radius."""
    circle(m, cx, cy, s, fill)
    poly(m, [(cx, cy - s * 2.3), (cx - s * 0.93, cy - s * 0.38), (cx + s * 0.93, cy - s * 0.38)], fill)


def wx_bolt(m, x, y, s=1.0, fill=ON):
    """A lightning bolt from its top at (x, y)."""
    pts = [(0, 0), (-38, 62), (-6, 62), (-24, 112), (34, 40), (4, 40), (22, 0)]
    poly(m, [(x + px * s, y + py * s) for px, py in pts], fill)


def wx_wave(m, y, x0, x1, amp, w, phase=0.0):
    pts = []
    n = 24
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        pts.append((x, y + amp * math.sin(phase + i / n * math.pi * 3)))
    line(m, pts, w)


def g_wx_sun():
    """Clear by day: the sun with eight rays."""
    m = new()
    circle(m, 128, 128, 50)
    for k in range(8):
        a = math.radians(k * 45)
        line(m, [(128 + 78 * math.cos(a), 128 + 78 * math.sin(a)), (128 + 108 * math.cos(a), 128 + 108 * math.sin(a))], 22)
    return m


def g_wx_moon():
    """Clear at night: a crescent moon."""
    m = new()
    circle(m, 124, 132, 96)
    circle(m, 176, 96, 86, OFF)
    return m


def g_wx_cloud():
    """Cloudy, or a little rain or snow: a cloud."""
    m = new()
    wx_cloud(m, 24)
    return m


def g_wx_rain():
    """Rain: a cloud with three streaks under it."""
    return g_weather()


def g_wx_storm():
    """A storm: a cloud with a lightning bolt out of it."""
    m = new()
    wx_cloud(m, -14)
    bolt = new()
    wx_bolt(bolt, 140, 128, 1.1)
    return over(bolt, m, 12)


def g_wx_snow():
    """Snow: a snowflake."""
    m = new()
    wx_flake(m, 128, 128, 108, 20)
    return m


def g_wx_fog():
    """Fog: three soft waves across."""
    m = new()
    wx_wave(m, 78, 30, 226, 10, 24, 0.0)
    wx_wave(m, 130, 18, 214, 10, 24, 1.2)
    wx_wave(m, 182, 42, 238, 10, 24, 0.4)
    return m


def g_wx_wind():
    """Wind: three gusts, two curling at their end."""
    m = new()
    line(m, [(22, 92)] + bezier((22, 92), (120, 92), (176, 92), (176, 60), 16) + bezier((176, 60), (176, 28), (130, 28), (134, 60), 12), 22)
    line(m, [(22, 140), (214, 140)], 22)
    line(m, [(22, 188)] + bezier((22, 188), (120, 188), (196, 188), (196, 214), 16) + bezier((196, 214), (196, 240), (150, 240), (152, 214), 12), 22)
    return m


def g_wx_drop():
    """A drop of rain (hours of rain, the longest rain)."""
    m = new()
    wx_drop(m, 128, 168, 62)
    return m


def g_wx_norain():
    """Nothing falling (the longest dry spell): a drop struck through."""
    m = new()
    wx_drop(m, 128, 164, 70)
    slash = new()
    line(slash, [(40, 226), (216, 30)], 20)
    return over(slash, m, 12)


def g_wx_thermo(level):
    m = new()
    rect(m, 98, 18, 158, 170, r=30)
    circle(m, 128, 192, 50)
    rect(m, 116, 40, 140, 160, r=12, fill=OFF)
    circle(m, 128, 192, 30, OFF)
    circle(m, 128, 192, 22)
    rect(m, 120, level, 136, 190, r=6)
    return m


def g_wx_cold():
    """The coldest it has been: a thermometer low, a snowflake beside it."""
    m = g_wx_thermo(150)
    flake = new()
    wx_flake(flake, 50, 70, 44, 14)
    return over(flake, m, 8)


def g_wx_hot():
    """The hottest it has been: a thermometer high, rays of the sun beside it."""
    m = g_wx_thermo(56)
    sun = new()
    circle(sun, 48, 70, 20)
    for k in range(8):
        a = math.radians(k * 45)
        line(sun, [(48 + 30 * math.cos(a), 70 + 30 * math.sin(a)), (48 + 44 * math.cos(a), 70 + 44 * math.sin(a))], 12)
    return over(sun, m, 8)


def wx_sprout(m, cx, foot, s=1.0):
    """A young plant: a stem and two leaves."""
    line(m, [(cx, foot), (cx, foot - 110 * s)], 20 * s)
    poly(m, bezier((cx, foot - 70 * s), (cx - 30 * s, foot - 140 * s), (cx - 90 * s, foot - 140 * s), (cx - 100 * s, foot - 120 * s))
         + bezier((cx - 100 * s, foot - 120 * s), (cx - 90 * s, foot - 80 * s), (cx - 40 * s, foot - 64 * s), (cx, foot - 70 * s)))
    poly(m, bezier((cx, foot - 104 * s), (cx + 30 * s, foot - 180 * s), (cx + 90 * s, foot - 180 * s), (cx + 104 * s, foot - 160 * s))
         + bezier((cx + 104 * s, foot - 160 * s), (cx + 90 * s, foot - 118 * s), (cx + 40 * s, foot - 98 * s), (cx, foot - 104 * s)))


def g_wx_sprout():
    """Crops growing: a young plant over a line of soil."""
    m = new()
    wx_sprout(m, 128, 214, 1.05)
    rect(m, 34, 208, 222, 232, r=10)
    return m


def g_wx_frost():
    """A frost that kills crops: a young plant, a snowflake over it."""
    m = new()
    wx_sprout(m, 98, 222, 0.92)
    rect(m, 20, 214, 180, 236, r=10)
    flake = new()
    wx_flake(flake, 190, 66, 54, 15)
    return over(flake, m, 10)


def g_wx_heat():
    """Heat: the sun over three shimmering lines."""
    m = new()
    circle(m, 128, 92, 44)
    for k in range(5):
        a = math.radians(180 + k * 45)
        line(m, [(128 + 64 * math.cos(a), 92 + 64 * math.sin(a)), (128 + 92 * math.cos(a), 92 + 92 * math.sin(a))], 18)
    wx_wave(m, 168, 40, 216, 8, 16, 0.0)
    wx_wave(m, 210, 40, 216, 8, 16, 1.4)
    return m


def g_wx_fireout():
    """Rain putting out fires: a flame with a drop over it."""
    m = new()
    poly(m, bezier((96, 232), (30, 210), (30, 140), (78, 96)) + bezier((78, 96), (84, 130), (100, 140), (110, 130))
         + bezier((110, 130), (100, 80), (120, 40), (150, 22)) + bezier((150, 22), (150, 70), (196, 110), (192, 170))
         + bezier((192, 170), (190, 214), (150, 236), (96, 232)))
    drop = new()
    wx_drop(drop, 176, 186, 44)
    return over(drop, m, 12)


def g_wx_steps():
    """Walking slower: two footprints in the snow."""
    m = new()
    for cx, cy, sgn in ((92, 150, 1), (166, 92, -1)):
        ellipse(m, cx - 30, cy - 50, cx + 30, cy + 40)
        ellipse(m, cx - 24, cy + 52, cx + 24, cy + 92)
        circle(m, cx - 20 * sgn, cy - 70, 12)
    return m


def g_wx_solar():
    """Solar panels: a panel in four squares under the sun."""
    m = new()
    circle(m, 70, 56, 34)
    poly(m, [(64, 120), (226, 120), (246, 226), (36, 226)])
    line(m, [(142, 114), (142, 232)], 12, OFF, False)
    line(m, [(50, 172), (234, 172)], 12, OFF, False)
    return m


def g_wx_turbine():
    """Wind turbines: three blades on a mast."""
    m = new()
    rect(m, 118, 104, 138, 242, r=6)
    circle(m, 128, 96, 18)
    for deg in (-90, 30, 150):
        a = math.radians(deg)
        tip = (128 + 104 * math.cos(a), 96 + 104 * math.sin(a))
        b1 = math.radians(deg + 12)
        poly(m, [(128 + 14 * math.cos(b1 - 1.2), 96 + 14 * math.sin(b1 - 1.2)), tip, (128 + 26 * math.cos(b1 + 0.4), 96 + 26 * math.sin(b1 + 0.4))])
    return m


def g_wx_aim():
    """Shooting harder: a ring with its sights."""
    m = new()
    ring(m, 128, 128, 80, 20)
    for a, b in (((128, 20), (128, 76)), ((128, 180), (128, 236)), ((20, 128), (76, 128)), ((180, 128), (236, 128))):
        line(m, [a, b], 18)
    circle(m, 128, 128, 14)
    return m


def g_wx_daylight():
    """The day's light: the sun half up over the land."""
    m = new()
    circle(m, 128, 170, 58)
    rect(m, 0, 170, S, S, fill=OFF)
    for k in range(5):
        a = math.radians(180 + k * 45)
        line(m, [(128 + 78 * math.cos(a), 170 + 78 * math.sin(a)), (128 + 108 * math.cos(a), 170 + 108 * math.sin(a))], 18)
    rect(m, 18, 186, 238, 206, r=10)
    return m


def g_wx_quake():
    """An earthquake: the ground split by a crack."""
    m = new()
    rect(m, 16, 120, 240, 236, r=14)
    line(m, [(116, 110), (140, 150), (104, 176), (138, 206), (118, 246)], 22, OFF)
    line(m, [(70, 40), (70, 96)], 16)
    line(m, [(186, 30), (186, 96)], 16)
    line(m, [(128, 20), (128, 80)], 16)
    return m


def g_wx_tornado():
    """A tornado: a funnel of gusts narrowing to the ground."""
    m = new()
    for y, x0, x1 in ((40, 22, 234), (82, 44, 214), (124, 70, 186), (166, 96, 164), (206, 112, 142)):
        rect(m, x0, y - 13, x1, y + 13, r=13)
    return m


def g_wx_hail():
    """Hail: a cloud with stones falling from it."""
    m = new()
    wx_cloud(m, -14)
    for cx, cy in ((80, 200), (132, 222), (184, 196)):
        circle(m, cx, cy, 20)
    return m


def g_wx_flood():
    """A flood: a roof over rising water."""
    m = new()
    poly(m, [(128, 24), (226, 104), (196, 104), (196, 130), (60, 130), (60, 104), (30, 104)])
    wx_wave(m, 168, 18, 238, 12, 24, 0.0)
    wx_wave(m, 216, 18, 238, 12, 24, 1.3)
    return m


def g_wx_flash():
    """A flashstorm: a bolt striking a fire."""
    m = new()
    wx_bolt(m, 120, 14, 1.15)
    flame = new()
    poly(flame, bezier((150, 240), (100, 230), (96, 184), (130, 150)) + bezier((130, 150), (134, 176), (150, 184), (156, 172))
         + bezier((156, 172), (152, 150), (170, 130), (190, 120)) + bezier((190, 120), (192, 160), (226, 186), (214, 214))
         + bezier((214, 214), (204, 236), (180, 242), (150, 240)))
    return over(flame, m, 10)


# ---------------------------------------------------------------- the world events page's glyphs


def spear(deg):
    """A spear pointing up, its leaf-shaped head at the top, rotated by deg about the middle."""
    m = new()
    rect(m, 119, 60, 137, 250, r=8)  # the shaft
    poly(m, [(128, 2), (154, 40), (144, 66), (112, 66), (102, 40)])  # the head
    rect(m, 108, 64, 148, 76, r=5)  # where the head meets the shaft
    return m.rotate(-deg, resample=Image.BICUBIC, center=(128, 128))


def g_wev_strife():
    """Strife and raids (a world event's kind): two spears crossed behind a small round shield."""
    spears = union(spear(40), spear(-40))
    shield = new()
    circle(shield, 128, 140, 50)
    ring(shield, 128, 140, 28, 11, OFF)
    return over(shield, spears, 12)


def g_wev_hardship():
    """Hardship (a world event's kind): an empty bowl, cracked."""
    m = new()
    ImageDraw.Draw(m).chord([22, 40, 234, 220], 0, 180, fill=ON)  # the bowl
    rect(m, 14, 118, 242, 146, r=12)  # its rim
    rect(m, 92, 216, 164, 236, r=8)  # its foot
    line(m, [(150, 118), (128, 154), (156, 176), (124, 214)], 14, OFF, caps=False)  # the crack
    rect(m, 138, 110, 160, 150, fill=OFF)
    return m


def g_wev_trade():
    """Trade and goods (a world event's kind): a crate, a coin before it."""
    m = new()
    rect(m, 18, 56, 186, 210, r=14)  # the crate
    rect(m, 40, 78, 164, 188, r=6, fill=OFF)
    rect(m, 40, 124, 164, 142)  # a plank across
    rect(m, 94, 78, 110, 188)  # and one down
    coin = new()
    circle(coin, 184, 180, 58)
    ring(coin, 184, 180, 34, 12, OFF)
    rect(coin, 177, 162, 191, 198, fill=OFF)
    return over(coin, m, 12)


def g_wev_roads():
    """Roads and travel (a world event's kind): a road running off into the distance, its edges and its middle marked."""
    m = new()
    line(m, [(22, 240), (108, 24)], 22)  # its edges
    line(m, [(234, 240), (148, 24)], 22)
    for y0, y1, w in ((28, 58, 6), (86, 128, 9), (160, 216, 12)):
        rect(m, 128 - w, y0, 128 + w, y1, r=4)
    return m


def g_wev_affairs():
    """The peoples' affairs (a world event's kind): a banner hanging from its crossbar, a round mark on it."""
    m = new()
    rect(m, 20, 20, 236, 44, r=10)  # the crossbar
    circle(m, 20, 32, 18)
    circle(m, 236, 32, 18)
    poly(m, [(52, 44), (204, 44), (204, 236), (128, 192), (52, 236)])  # the banner, swallow-tailed
    ring(m, 128, 112, 36, 14, OFF)
    return m


def g_wev_faith():
    """Faith and rites (a world event's kind): a candle burning on its dish."""
    m = new()
    rect(m, 92, 108, 164, 214, r=8)  # the candle
    flame = bezier((128, 88), (82, 88), (100, 44), (126, 6)) + bezier((126, 6), (150, 46), (174, 88), (128, 88))[1:]
    poly(m, flame)
    rect(m, 30, 210, 226, 236, r=12)  # the dish
    return m


def g_wev_land():
    """The land and the sky (a world event's kind): a hill, a bright star over it and a small one."""
    m = new()
    ImageDraw.Draw(m).chord([-30, 150, 286, 390], 180, 360, fill=ON)  # the hill
    poly(m, star(168, 74, 62, 16, points=4, rot=-90))
    poly(m, star(70, 70, 28, 8, points=4, rot=-90))
    return m


def g_wev_tookpart():
    """The colony took part (an ended world event's row): a tick in a ring."""
    m = new()
    ring(m, 128, 128, 104, 22)
    check(m, [(78, 132), (114, 168), (182, 96)], 26, ON)
    return m


def g_wev_keptout():
    """The colony kept out of it (an ended world event's row): a ring with a bar across it."""
    m = new()
    ring(m, 128, 128, 104, 22)
    rect(m, 70, 116, 186, 140, r=10)
    return m


def g_research():
    """Research: a flask with liquid in it."""
    m = new()
    rect(m, 100, 18, 156, 40, r=8)
    poly(m, [(108, 36), (148, 36), (148, 96), (226, 220), (30, 220), (108, 96)])
    line(m, [(30, 220), (226, 220)], 24, ON)
    poly(m, [(124, 52), (132, 52), (132, 104), (196, 202), (60, 202), (124, 104)], OFF)
    poly(m, [(100, 150), (156, 150), (190, 196), (66, 196)])
    return m


def g_trend():
    """The mood trend: a line rising and falling over a corner of axes, a dot at its newest point."""
    m = new()
    rect(m, 18, 22, 40, 236, r=8)
    rect(m, 18, 214, 238, 236, r=8)
    line(m, [(62, 178), (108, 118), (148, 152), (206, 74)], 24)
    circle(m, 206, 74, 22)
    return m


def g_vitals():
    """The colony's vitals: a pulse across a rounded frame."""
    m = new()
    rect(m, 16, 40, 240, 216, r=30)
    rect(m, 38, 62, 218, 194, r=16, fill=OFF)
    line(m, [(46, 134), (88, 134), (108, 92), (138, 176), (160, 112), (176, 134), (212, 134)], 20)
    return m


def g_stock():
    """The inventory: a crate with its lid, a hand-hold cut in it."""
    lid = new()
    rect(lid, 16, 36, 240, 92, r=16)
    body = new()
    rect(body, 32, 84, 224, 234, r=18)
    crate = over(lid, body, 10)
    rect(crate, 98, 126, 158, 148, r=10, fill=OFF)
    return crate


def g_day_off():
    """A day off, or a bad afternoon: the sun half over the horizon, its rays above."""
    m = new()
    circle(m, 128, 176, 62)
    circle(m, 128, 176, 40, OFF)
    clip_below(m, 168)
    for deg in (-150, -115, -65, -30):
        a = math.radians(deg)
        line(m, [(128 + 84 * math.cos(a), 176 + 84 * math.sin(a)), (128 + 118 * math.cos(a), 176 + 118 * math.sin(a))], 20)
    line(m, [(128, 92), (128, 46)], 20)
    rect(m, 14, 186, 242, 208, r=10)
    rect(m, 60, 222, 196, 240, r=9)
    return m


def g_kit_gap():
    """An empty weapon slot: a sword's outline, nothing inside it."""
    blade = sword(45)
    return minus(grow(blade, 9), blade)


def g_colonist_card():
    """A colonist's card: a card's frame with someone's head and shoulders on the left and three lines on the right."""
    m = new()
    rect(m, 10, 40, 246, 216, r=24)
    rect(m, 32, 62, 224, 194, r=10, fill=OFF)
    face = new()
    bust(face, 90, 100, 24, 78, 44)
    clip_below(face, 176)
    m = union(m, face)
    rect(m, 138, 92, 204, 110, r=8)
    rect(m, 138, 124, 204, 142, r=8)
    rect(m, 138, 156, 184, 174, r=8)
    return m


# Almanac categories

def g_cat_basics():
    m = new()
    circle(m, 128, 100, 82)
    poly(m, [(76, 150), (180, 150), (162, 184), (94, 184)])
    rect(m, 94, 190, 162, 206, r=6)
    rect(m, 102, 214, 154, 236, r=10)
    arc(m, 128, 100, 52, 200, 270, 16, OFF)
    return m


def g_cat_food():
    m = new()
    # A bowl with steam.
    ImageDraw.Draw(m).chord([22, 76, 234, 236], 0, 180, fill=ON)
    rect(m, 14, 148, 242, 166, r=8)
    rect(m, 90, 222, 166, 240, r=8)
    for x in (88, 128, 168):
        pts = [(x + 12 * math.sin(i / 10 * math.pi * 2), 120 - i * 9) for i in range(11)]
        line(m, pts, 14)
    return m


def g_cat_defense():
    m = new()
    shield(m)
    rect(m, 118, 20, 138, 240, fill=OFF)
    rect(m, 30, 100, 226, 120, fill=OFF)
    return m


def g_defenses():
    """Defenses: a stretch of castle wall with battlements and an arched gate."""
    m = new()
    rect(m, 24, 100, 232, 236, r=6)
    for x0 in (24, 106, 188):
        rect(m, x0, 52, x0 + 44, 108, r=4)
    rect(m, 100, 156, 156, 240, fill=OFF)
    circle(m, 128, 158, 28, OFF)
    return m


def g_cat_health():
    m = new()
    rect(m, 92, 24, 164, 232, r=16)
    rect(m, 24, 92, 232, 164, r=16)
    return m


def g_cat_management():
    m = new()
    for i in range(4):
        poly(m, rrect_pts(128, 128, 42, 236, i * 45))
    circle(m, 128, 128, 88)
    circle(m, 128, 128, 40, OFF)
    return m


def g_cat_lowtech():
    m = new()
    flame = bezier((128, 196), (40, 196), (80, 110), (120, 20)) + bezier((120, 20), (150, 90), (230, 150), (128, 196))[1:]
    poly(m, flame)
    inner = bezier((128, 184), (90, 184), (100, 140), (124, 104)) + bezier((124, 104), (136, 140), (170, 170), (128, 184))[1:]
    poly(m, inner, OFF)
    line(m, [(40, 238), (216, 206)], 22)
    line(m, [(40, 206), (216, 238)], 22)
    return m


def g_cat_roomdesign():
    m = new()
    poly(m, [(24, 24), (24, 232), (232, 232)])
    poly(m, [(56, 104), (56, 200), (152, 200)], OFF)
    for i, y in enumerate(range(60, 200, 28)):
        rect(m, 24, y, 44 if i % 2 else 52, y + 8, fill=OFF)
    return m


def g_cat_royalty():
    m = new()
    poly(m, [(30, 200), (20, 74), (82, 136), (128, 52), (174, 136), (236, 74), (226, 200)])
    for x, y in ((20, 70), (128, 46), (236, 70)):
        circle(m, x, y, 18)
    rect(m, 30, 210, 226, 236, r=8)
    circle(m, 128, 160, 16, OFF)
    return m


def g_cat_ideology():
    m = new()
    circle(m, 128, 128, 58)
    for i in range(8):
        poly(m, rotate([(118, 50), (138, 50), (128, 14)], 128, 128, i * 45))
        poly(m, rotate([(116, 58), (140, 58), (128, 48)], 128, 128, i * 45))
    circle(m, 128, 128, 30, OFF)
    return m


def g_cat_biotech():
    m = new()
    n = 40
    a = [(128 + 72 * math.sin(i / n * math.pi * 2.0), 18 + i * (220 / n)) for i in range(n + 1)]
    b = [(128 - 72 * math.sin(i / n * math.pi * 2.0), 18 + i * (220 / n)) for i in range(n + 1)]
    for i in (5, 15, 25, 35):
        line(m, [a[i], b[i]], 14, caps=False)
    line(m, a, 24)
    line(m, b, 24)
    return m


def g_cat_anomaly():
    m = new()
    top = bezier((14, 128), (70, 40), (186, 40), (242, 128))
    bottom = bezier((242, 128), (186, 216), (70, 216), (14, 128))
    poly(m, top + bottom[1:])
    circle(m, 128, 128, 58, OFF)
    circle(m, 128, 128, 40)
    ellipse(m, 120, 96, 136, 160, OFF)
    return m


def g_cat_odyssey():
    m = new()
    body = bezier((128, 14), (196, 60), (176, 160), (164, 196)) + [(92, 196)] + bezier((92, 196), (80, 160), (60, 60), (128, 14))[1:]
    poly(m, body)
    poly(m, [(84, 140), (40, 214), (96, 190)])
    poly(m, [(172, 140), (216, 214), (160, 190)])
    circle(m, 128, 96, 22, OFF)
    poly(m, [(104, 206), (152, 206), (128, 246)])
    return m


def g_cat_numbers():
    m = new()
    rect(m, 32, 138, 76, 222, r=6)
    rect(m, 106, 92, 150, 222, r=6)
    rect(m, 180, 34, 224, 222, r=6)
    rect(m, 18, 228, 238, 242, r=6)
    return m


def g_cat_mods():
    m = new()
    rect(m, 36, 64, 200, 228, r=14)
    circle(m, 118, 52, 28)  # tab on top
    circle(m, 212, 146, 28)  # tab on the right
    circle(m, 36, 146, 26, OFF)  # notch on the left
    circle(m, 118, 228, 26, OFF)  # notch at the bottom
    return m


GLYPHS = [
    # the corner's way back and forward
    ("Back", g_back), ("Forward", g_forward),
    # the corner's inbox and search; the views' gear to Rimfolk's settings where the game has none
    ("Inbox", g_inbox), ("Search", g_search), ("Settings", g_settings),
    # the region window's views, its map's lenses and modes
    ("Away", g_away), ("LensLand", g_lens_land), ("LensStance", g_lens_stance), ("LensFortunes", g_lens_fortunes),
    ("LensThreats", g_lens_threats), ("LensTrade", g_lens_trade), ("LensOurs", g_lens_ours), ("ModeMap", g_mode_map),
    ("ModeList", g_mode_list),
    # sections
    ("Colony", g_colony), ("People", g_people), ("Council", g_council), ("History", g_history), ("Almanac", g_almanac),
    # sub-tabs
    ("Overview", g_overview), ("Priorities", g_priorities), ("Moods", g_moods), ("World", g_world), ("Rooms", g_rooms),
    ("Roster", g_roster), ("Bonds", g_bonds), ("Wishes", g_wishes), ("Decrees", g_decrees), ("Ambition", g_ambition),
    ("Ways", g_ways), ("Chronicle", g_chronicle), ("Calendar", g_calendar), ("Dreams", g_dreams), ("Journals", g_journals),
    ("Week", g_week), ("Table", g_table), ("Dilemmas", g_dilemmas), ("Pin", g_pin), ("Defenses", g_defenses),
    ("More", g_more), ("Plan", g_plan), ("Base", g_base), ("Making", g_making), ("Rearrange", g_rearrange),
    # markers
    ("Trust", g_trust), ("Office", g_office), ("LifeGoal", g_lifegoal), ("Secret", g_secret), ("Vendetta", g_vendetta),
    ("Nemesis", g_nemesis), ("Dream", g_dream), ("Journal", g_journal), ("WorldEvent", g_worldevent), ("Raid", g_raid),
    ("Trader", g_trader), ("Visitor", g_visitor), ("Death", g_death), ("Birth", g_birth), ("Wedding", g_wedding),
    ("Decree", g_decree), ("Promise", g_promise), ("Warning", g_warning), ("Heart", g_heart),
    ("TrendUp", g_trendup), ("TrendDown", g_trenddown),
    # the colonist bar's badges (Source/ColonyCouncil/ColonistBar/BarBadges.cs)
    ("Strain", g_strain), ("Leaving", g_leaving), ("BarDot", g_bar_dot), ("BarRing", g_bar_ring),
    # on-screen panels
    ("Panels", g_panels), ("Power", g_power), ("Temperature", g_temperature), ("Research", g_research), ("Weather", g_weather),
    ("Trend", g_trend), ("Vitals", g_vitals), ("Stock", g_stock), ("DayOff", g_day_off), ("KitGap", g_kit_gap),
    # a colonist's card (Source/ColonyCouncil/UI/ColonistCard/)
    ("ColonistCard", g_colonist_card),
    # the weather page's glyphs (Source/ColonyCouncil/UI/WeatherPage.cs, the region window's Weather view): the weather,
    # what it means now, the records and the disasters
    ("WxSun", g_wx_sun), ("WxMoon", g_wx_moon), ("WxCloud", g_wx_cloud), ("WxRain", g_wx_rain), ("WxStorm", g_wx_storm),
    ("WxSnow", g_wx_snow), ("WxFog", g_wx_fog), ("WxWind", g_wx_wind), ("WxDrop", g_wx_drop), ("WxNoRain", g_wx_norain),
    ("WxCold", g_wx_cold), ("WxHot", g_wx_hot), ("WxSprout", g_wx_sprout), ("WxFrost", g_wx_frost), ("WxHeat", g_wx_heat),
    ("WxFireOut", g_wx_fireout), ("WxSteps", g_wx_steps), ("WxSolar", g_wx_solar), ("WxTurbine", g_wx_turbine), ("WxAim", g_wx_aim),
    ("WxDaylight", g_wx_daylight), ("WxQuake", g_wx_quake), ("WxTornado", g_wx_tornado), ("WxHail", g_wx_hail), ("WxFlood", g_wx_flood),
    ("WxFlash", g_wx_flash),
    # the world events page's glyphs (Source/ColonyCouncil/UI/Region/WorldEventCards.cs): a world event's kind, the colony's
    # part in one that is over
    ("WevStrife", g_wev_strife), ("WevHardship", g_wev_hardship), ("WevTrade", g_wev_trade), ("WevRoads", g_wev_roads),
    ("WevAffairs", g_wev_affairs), ("WevFaith", g_wev_faith), ("WevLand", g_wev_land), ("WevTookPart", g_wev_tookpart),
    ("WevKeptOut", g_wev_keptout),
    # almanac categories
    ("CatBasics", g_cat_basics), ("CatFood", g_cat_food), ("CatDefense", g_cat_defense), ("CatHealth", g_cat_health),
    ("CatManagement", g_cat_management), ("CatLowTech", g_cat_lowtech), ("CatRoomDesign", g_cat_roomdesign),
    ("CatRoyalty", g_cat_royalty), ("CatIdeology", g_cat_ideology), ("CatBiotech", g_cat_biotech),
    ("CatAnomaly", g_cat_anomaly), ("CatOdyssey", g_cat_odyssey), ("CatNumbers", g_cat_numbers), ("CatMods", g_cat_mods),
]


def to_texture(mask):
    small = mask.resize((OUT, OUT), Image.LANCZOS)
    white = Image.new("L", (OUT, OUT), 255)
    return Image.merge("RGBA", (white, white, white, small))


def contact_sheet(icons):
    cols = 7
    cell_w, cell_h = 150, 132
    rows = (len(icons) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell_w + 20, rows * cell_h + 56), (33, 36, 40, 255))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.load_default(size=13)
        title = ImageFont.load_default(size=16)
    except TypeError:
        font = title = ImageFont.load_default()
    d.text((12, 12), "Rimfolk interface icons (64 px, then 24 px and 16 px as tinted in game)", fill=(230, 230, 230), font=title)
    tints = [(255, 255, 255), (255, 217, 128), (140, 230, 140)]
    for i, (name, tex) in enumerate(icons):
        cx = 10 + (i % cols) * cell_w
        cy = 44 + (i // cols) * cell_h
        d.rounded_rectangle([cx + 2, cy + 2, cx + cell_w - 6, cy + cell_h - 6], radius=6, fill=(44, 48, 53, 255))
        sheet.alpha_composite(tex, (cx + 10, cy + 12))
        for j, (size, tint) in enumerate(((24, tints[1]), (16, tints[2]))):
            small = tex.resize((size, size), Image.LANCZOS)
            r, g, b, a = small.split()
            colored = Image.merge("RGBA", (r.point(lambda v: v * tint[0] // 255), g.point(lambda v: v * tint[1] // 255),
                                           b.point(lambda v: v * tint[2] // 255), a))
            sheet.alpha_composite(colored, (cx + 86 + j * 30, cy + 34 - size // 2 + 10))
        d.text((cx + 10, cy + 86), name, fill=(220, 220, 220), font=font)
    return sheet


def main():
    only_preview = "--preview" in sys.argv
    os.makedirs(ICON_DIR, exist_ok=True)
    icons = []
    for name, fn in GLYPHS:
        tex = to_texture(fn())
        icons.append((name, tex))
        if not only_preview:
            tex.save(os.path.join(ICON_DIR, name + ".png"), optimize=True)
    contact_sheet(icons).save(PREVIEW, optimize=True)
    print("%d icons%s; preview: %s" % (len(icons), "" if only_preview else " in " + ICON_DIR, PREVIEW))


if __name__ == "__main__":
    main()
