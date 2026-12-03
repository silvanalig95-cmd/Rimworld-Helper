#!/usr/bin/env python3
"""
A design preview of Hired help in the council window and the settings gear (Source/ColonyCouncil/UI/MainTabWindow_Council.cs,
PagesMath.cs, DefensePanel.cs HiredCard, UiKitViews.cs SettingsButton), drawn with Pillow: on the left the council window in
Rimfolk's own look at 1010 wide with its five tabs, Hired help lit, its header with the gear beside the "?", and the five
tabs again at the window's least width (680) in both looks; on the right the Defenses page's left column with the new card
"Guards, escorts and bounties" (with guards and a bounty under way, and with none), and the gear in a view's header in both
looks, at rest and under the mouse with its tooltip. The tabs are laid out as WindowTabs does (SkinMath.TabWidth, the game's
TabDrawer widths), the palette is read from UI/SkinMath.cs, the words from the English language files and Rimfolk's glyphs
from Textures/ColonyCouncil/Icons, so the preview follows them. It is not the game's own rendering: the game's gear
(UI/Buttons/OpenInspectSettings, which the wiki has no copy of) is drawn as Rimfolk's own Settings glyph, the game's tabs
are drawn plainly, and the fonts and wrapping are close, not exact.

The sample (invented, to show the parts): two guards' contracts and a bounty under way at the home, one request out; a
band of the Red Tide on the land for two days.

    python3 Tools/hired_move_preview.py       # writes docs/hired-move-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "hired-move-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
frame = read("UI/WindowFrameMath.cs")
layout = read("UI/WindowLayoutMath.cs")


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


def floatconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*([0-9.]+)f", text_)
    return float(m.group(1))


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "RaisedHover", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Foe", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, HOVER, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["RaisedHover"]), rgb(P["Edge"])
GOOD, FOE = rgb(P["Ally"]), rgb(P["Foe"])
RED_TIDE = rgb("#b04a4a")  # sample: the raiders' colour
# The game's look (UiKit's game_* colours over the game's window).
G_WINDOW, G_EDGE = (30, 30, 30, 255), (97, 97, 97, 255)
G_INK, G_FAINT, G_GOLD = (255, 255, 255, 255), (178, 178, 178, 255), (255, 212, 120, 255)
G_CARD, G_CARD_HOVER, G_CARD_EDGE = (255, 255, 255, 9), (255, 255, 255, 18), (255, 255, 255, 23)

WORDS = {}
for f in ("Rimfolk_Views.xml", "Rimfolk_Hired.xml", "Rimfolk_HiredMove.xml", "Rimfolk_Services.xml", "Rimfolk_Settings.xml", "Rimfolk_Windows.xml"):
    path = os.path.join(ROOT, "Languages", "English", "Keyed", f)
    if os.path.exists(path):
        for e in ET.parse(path).getroot():
            WORDS[e.tag] = e.text or ""
for f in os.listdir(os.path.join(ROOT, "Languages", "English", "Keyed")):
    if f.endswith(".xml"):
        for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", f)).getroot():
            WORDS.setdefault(e.tag, e.text or "")


def K(key, **args):
    s = WORDS[key]
    for k, v in args.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

GAP = 24
W_LEFT, W_RIGHT = 1010, 380
W, H = GAP + W_LEFT + GAP + W_RIGHT + GAP, 740
img = Image.new("RGB", (W, H), (12, 13, 14))
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def icon(name, x, y, size, color):
    key = (name, int(size))
    if key not in icon_cache:
        path = os.path.join(ICONS, name + ".png")
        icon_cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = icon_cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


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


def round_top(x, y, w, h, fill, edge, r=8):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge, corners=(True, True, False, False))


def caption(x, y, s):
    text(x, y, s, TINY, FAINT)


def card(x, y, w, h):
    rbox(x, y, w, h, RAISED, EDGE, 8)


def button(x, y, w, label, h=24):
    rbox(x, y, w, h, RAISED, EDGE, 6)
    text(x + w / 2 - tw(label, SMALL) / 2, y + h / 2 - 9, label, SMALL, INK)


def heading(x, y, w, label, count=None):
    """UiKit.SectionHeading: the caret, the name, its count, a line under it."""
    d.polygon([(x + 2, y + 8), (x + 10, y + 8), (x + 6, y + 13)], fill=FAINT)
    text(x + 16, y + 2, label, SMALL, HEAD)
    if count is not None:
        text(x + 22 + tw(label, SMALL), y + 4, str(count), TINY, FAINT)
    d.line([x, y + 24, x + w, y + 24], fill=EDGE)
    return 32


def tab_width(label, has_icon):
    """SkinMath.TabWidth."""
    return max(64.0, min(240.0, tw(label, SMALL) + 28 + (24 if has_icon else 0)))


# The council's five views: their tabs' words (with sample counts) and icons, as MainTabWindow_Council gives them.
VIEWS = [(K("CC_Tab_WeekCount").replace("{0}", "3"), "Week"), (K("CC_View_People"), "People"), (K("CC_View_Council") + " (2)", "Council"),
         (K("CC_View_Colony"), "Colony"), (K("CC_Tab_Hired"), "Promise")]
LIT = 4
INSET = floatconst(frame, "BodyInsetOwn")
TITLE_H = floatconst(frame, "TitleH")


def own_window_top(x, y, w, h):
    """The council window's frame in Rimfolk's look: the title bar with the corner, the row of tabs, the panel. Returns the panel's rect."""
    rbox(x, y, w, h, GROUND, EDGE, 10)
    icon("Council", x + 12, y + 9, 18, HEAD)
    text(x + 38, y + 8, "Council", MEDIUM, HEAD)
    # The corner in the title bar: back, forward, search, This week, following, the Almanac, then the four windows.
    cx = x + w - 12 - 2 * 30
    for i, name in enumerate(["Plan", "Defenses", "World", "Council"]):
        cx -= 26
        if name == "Council":
            rbox(cx - 3, y + 6, 24, 24, alpha(GOLD, 0.16), alpha(GOLD, 0.5), 6)
        icon(name, cx, y + 9, 18, GOLD if name == "Council" else FAINT)
    cx -= 10
    for name in ["Almanac", "Pin", "Inbox", "Search", "Forward", "Back"]:
        cx -= 26
        icon(name, cx, y + 9, 18, FAINT)
    for i, mark in enumerate(("□", "×")):
        bx = x + w - 12 - (2 - i) * 30 + 6
        rbox(bx, y + 6, 24, 24, RAISED, EDGE, 6)
        text(bx + 12 - tw(mark, SMALL) / 2, y + 8, mark, SMALL, FAINT)
    # The body: the tabs along its top, the panel under them (WindowTabs.DrawOwn).
    bx, by, bw = x + INSET, y + TITLE_H, w - 2 * INSET
    panel_y = by + 34
    rbox(bx, panel_y, bw, y + h - INSET - panel_y, PANEL, EDGE, 8)
    room = bw - 16
    natural = [tab_width(l, True) for l, _ in VIEWS]
    words = [tab_width(l, False) for l, _ in VIEWS]
    gaps = 4 * (len(VIEWS) - 1)
    words_only = sum(natural) + gaps > room and sum(words) + gaps <= room
    widths = words if words_only else natural
    if sum(widths) + gaps > room:
        k = (room - gaps) / sum(widths)
        widths = [max(44.0, v * k) for v in widths]
    tx = bx + 8
    for i, (label, ic) in enumerate(VIEWS):
        tw_ = widths[i]
        r = (tx, by + 2, tw_, 32)
        lit = i == LIT
        if lit:
            round_top(r[0], r[1], r[2], r[3] + 2, PANEL, EDGE, 8)
            d.rectangle([r[0] + 1, r[1] + r[3] - 1, r[0] + r[2] - 2, r[1] + r[3] + 2], fill=PANEL)
            rbox(r[0] + 8, r[1] + 1, r[2] - 16, 3, GOLD, None, 2)
        label_w = tw(label, SMALL)
        total = (0 if words_only else 22) + label_w
        lx = r[0] + r[2] / 2 - total / 2
        if not words_only:
            icon(ic, lx, r[1] + r[3] / 2 - 7, 16, GOLD if lit else FAINT)
            lx += 22
        text(lx, r[1] + r[3] / 2 - 9, label, SMALL, INK if lit else FAINT)
        tx += tw_ + 4
    return bx, panel_y, bw, y + h - INSET - panel_y


def help_box(x, y, own, over=False):
    """The "?" (UiKit.HelpButton): 22 by 22, lit under the mouse."""
    if own:
        rbox(x, y, 22, 22, HOVER if over else RAISED, alpha(GOLD, 0.7) if over else EDGE, 8)
    else:
        rbox(x, y, 22, 22, G_CARD_HOVER if over else G_CARD, alpha(G_GOLD, 0.7) if over else G_CARD_EDGE, 0)
    c = (GOLD if own else G_GOLD) if over else (FAINT if own else G_FAINT)
    text(x + 11 - tw("?", SMALL) / 2, y + 2, "?", SMALL, c)


def gear_box(x, y, own, over=False):
    """The gear (UiKit.SettingsButton): as large as the "?" and lit the same, its picture 14 inside it."""
    if own:
        rbox(x, y, 22, 22, HOVER if over else RAISED, alpha(GOLD, 0.7) if over else EDGE, 8)
    else:
        rbox(x, y, 22, 22, G_CARD_HOVER if over else G_CARD, alpha(G_GOLD, 0.7) if over else G_CARD_EDGE, 0)
    icon("Settings", x + 4, y + 4, 14, (GOLD if own else G_GOLD) if over else (FAINT if own else G_FAINT))


def tooltip(x, y, s, width=250):
    lines = wrap(s, TINY, width - 16)
    h = len(lines) * LINE[TINY] + 12
    rbox(x + 3, y + 3, width, h, (0, 0, 0, 110), None, 4)
    rbox(x, y, width, h, (20, 20, 20, 245), (90, 90, 90, 255), 4)
    for i, ln in enumerate(lines):
        text(x + 8, y + 6 + i * LINE[TINY], ln, TINY, (230, 230, 230, 255))
    return h


def view_header(x, y, w, ic, title, sub, stat, own=True, gear_over=False, help_over=False):
    """UiKit.ViewHeader: the icon, the title with the stat, the gear and the "?" on the right of its first line, one line under it."""
    ink, faint, gold = (INK, FAINT, GOLD) if own else (G_INK, G_FAINT, G_GOLD)
    icon(ic, x, y + 4, 28, HEAD if own else gold)
    text(x + 42, y + 2, title, MEDIUM, ink)
    text(x + 42, y + 28, sub, TINY, faint, w - 50)
    help_x = x + w - 22
    gear_x = help_x - 4 - 22
    help_box(help_x, y + 6, own, help_over)
    gear_box(gear_x, y + 6, own, gear_over)
    if stat:
        text(gear_x - 8 - tw(stat, SMALL), y + 7, stat, SMALL, gold)
    d.line([x, y + 50, x + w, y + 50], fill=EDGE if own else G_EDGE)
    return gear_x, help_x


# ================================================================ left: the council window

lx, y = GAP, GAP
caption(lx, y, "The council window in Rimfolk's look, 1010 wide: Hired help is its fifth view, after Colony.")
y += 18
px, py, pw, ph = own_window_top(lx, y, W_LEFT, 380)
cx, cy, cw = px + 12, py + 12, pw - 24
gx, hx = view_header(cx, cy, cw, "Promise", K("CC_Hire_Board_Title"), K("CC_Hire_Board_Sub"), K("CC_Hire_Board_Stat", LIVE=3, OPEN=1), gear_over=True)
tip = K("CC_Gear_TipTop")
tip_w = tw(tip, TINY) + 18
tooltip(hx + 22 - tip_w, cy + 32, tip, tip_w)
cy += 62
cy += heading(cx, cy, cw, K("CC_Hire_Board_Defence"))
tile_w = (cw - 20) / 3
for i, (ic, key) in enumerate((("Defenses", "Guards"), ("Away", "Escort"), ("Raid", "Bounty"))):
    tx = cx + i * (tile_w + 10)
    card(tx, cy, tile_w, 92)
    rbox(tx + 10, cy + 10, 28, 28, PANEL, None, 4)
    icon(ic, tx + 13, cy + 13, 22, HEAD)
    text(tx + 46, cy + 8, K("CC_Hire_Ask_" + key), SMALL, INK, tile_w - 54)
    para(tx + 46, cy + 28, K("CC_Hire_Ask_" + key + ("_None" if key == "Bounty" else "_Line")), TINY, FAINT, tile_w - 56)
cy += 104
cy += heading(cx, cy, cw, K("CC_Hire_Board_UnderWay") if "CC_Hire_Board_UnderWay" in WORDS else "Under way", 3)
text(cx + 4, cy, "…the contracts as cards, as before (docs/services-preview.png)", TINY, DIM)

y += 380 + 22
caption(lx, y, "At its least width, 680, in Rimfolk's look: the five tabs keep their icons and names.")
y += 18
own_window_top(lx, y, 680, 92)
y += 92 + 22

# The game's look at 680: the game's tabs share the body's width (WindowLayoutMath.TabWidth), the corner in the title bar.
caption(lx, y, "At 680 in the game's look: each tab its icon and its name, the count's tab too.")
y += 18
gw, gh = 680, 92
rbox(lx, y, gw, gh, G_WINDOW, G_EDGE, 0)
icon("Council", lx + 12, y + 9, 18, G_GOLD)
text(lx + 38, y + 8, "Council", MEDIUM, G_INK)
body_x, body_w = lx + 18, gw - 36
overlap, tab_max = floatconst(layout, "TabOverlap"), floatconst(layout, "TabMax")
tab_w = min(tab_max, (body_w + (len(VIEWS) - 1) * overlap) / len(VIEWS))
ty = y + TITLE_H + 6
d.rectangle([body_x, ty + 31, body_x + body_w, y + gh - 8], fill=(40, 40, 40, 255), outline=G_EDGE)
for i, (label, ic) in enumerate(VIEWS):
    tx = body_x + i * (tab_w - overlap)
    lit = i == LIT
    fill = (58, 58, 58, 255) if lit else (36, 36, 36, 255)
    d.polygon([(tx + 6, ty), (tx + tab_w - 6, ty), (tx + tab_w, ty + 31), (tx, ty + 31)], fill=fill, outline=(110, 110, 110, 255))
    total = 23 + tw(label, SMALL)
    ix = tx + tab_w / 2 - total / 2
    icon(ic, ix + 1, ty + 7, 18, G_GOLD if lit else alpha(G_INK, 0.75))
    text(ix + 23, ty + 6, label, SMALL, G_INK)

# ================================================================ right: the Defenses page and the gear

rx, y = GAP + W_LEFT + GAP, GAP
colw = 330
caption(rx, y, "The Defenses page's left column (330 wide): a card")
caption(rx, y + 14, "under the enemies on the land opens Hired help.")
y += 36
rbox(rx - 12, y - 8, colw + 24, 410, PANEL, EDGE, 8)
y += heading(rx, y, colw, K("CC_Svc_Def_Heading"), 1)
card(rx, y, colw, 46)
rbox(rx, y, 4, 46, RED_TIDE, None, 2)
icon("Raid", rx + 12, y + 12, 22, FOE)
text(rx + 42, y + 5, "Raiders of the Red Tide, 4", SMALL, LINK)
text(rx + 42, y + 25, "on the land 2 days", TINY, FAINT)
pb = K("CC_Hire_Ask_Bounty_Act")
button(rx + colw - 10 - (tw(pb, SMALL) + 24), y + 11, tw(pb, SMALL) + 24, pb)
y += 46 + 16


def hired_card(x, y, w, live):
    """DefensePanel.HiredCard: the board's icon and its name, the three kinds lit while one is under way, how many, the button."""
    card(x, y, w, 58)
    icon("Promise", x + 10, y + 8, 20, GOLD)
    text(x + 38, y + 8, K("CC_DefHired_Title"), SMALL, INK)
    label = K("CC_DefHired_Open")
    bw = max(72, tw(label, SMALL) + 24)
    button(x + w - bw - 8, y + 29, bw, label)
    kx = x + 38
    for ic, on in zip(("Defenses", "Away", "Raid"), live):
        icon(ic, kx, y + 33, 16, GOOD if on else alpha(FAINT, 0.6))
        kx += 21
    n = sum(live)
    word = K("CC_DefHired_Live", COUNT=n) if n else K("CC_DefHired_None")
    text(kx + 4, y + 33, word, TINY, GOOD if n else FAINT, x + w - bw - 18 - kx)
    return 58


y += hired_card(rx, y, colw, (2, 0, 1)) + 16
heading(rx, y, colw, K("CC_Def_Card_Fight"))
y += 32
for i in range(3):
    d.ellipse([rx + 22 + i * 30, y, rx + 46 + i * 30, y + 24], fill=rgb("#6d7480"), outline=GOOD)
text(rx + 120, y + 4, "…as before", TINY, DIM)
y += 44
caption(rx, y, "With nothing under way:")
y += 18
y += hired_card(rx, y, colw, (0, 0, 0)) + 24
caption(rx, y + 8, "The click opens the council window on Hired help, as a link to")
caption(rx, y + 22, "\"Hired\" always did; back and forward retrace it.")

# The gear in a header, in both looks.
y = 36 + 410 + 34
caption(rx, y, "The gear left of the \"?\" in every view's header, in both looks:")
caption(rx, y + 14, "it opens Rimfolk's settings at the part about the page.")
y += 36
rbox(rx - 12, y - 8, colw + 24, 112, PANEL, EDGE, 8)
gx, hx = view_header(rx, y, colw, "Weather", K("CC_Tab_Weather"), "Everything the home has recorded of the weather", "", own=True, gear_over=True)
part = K("CC_SetSec_Weather")
tooltip(hx + 22 - 290, y + 56, K("CC_Gear_Tip", PART=part), 290)
y += 120
rbox(rx - 12, y - 8, colw + 24, 70, G_WINDOW, G_EDGE, 0)
view_header(rx, y, colw, "Defenses", K("CC_Tab_Defenses"), K("CC_Def_Sub"), "", own=False)
caption(rx, y + 60, "The game's look: the game's own gear in play (drawn here as Rimfolk's).")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT, optimize=True)
print("wrote", os.path.relpath(OUT, ROOT))
