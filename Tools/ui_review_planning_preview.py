#!/usr/bin/env python3
"""
A design preview of the looks review of the planning window and the building windows (docs/ui-review/planning.md;
Source/ColonyCouncil/UI/UiKitPlanning.cs and the pages it draws on), in the house style of Tools/services_work_preview.py:
before and after strips where they make the change clear, the rest as it looks now. Left: building ahead (each kind of
room by the game's own furniture, the count against the need as a bar, the state as a pill; a room being built as steps
with its materials as chips), planning ahead (each stock by its own icon, a bar against what to keep, a pill; the steps
done as pills), Colony Manager's jobs by the game's designators, and the Making page (a batch's parts as chips, a chain
link's stock as a bar, the benches without bills as chips, an automation's on as a pill). Middle: the plan's step with its
picture clear of the words, the rooms list's furniture as chips, the ground plan's rooms as plates with their order and
their reasons as pills, a rearranged room's walking now and after. Right: the room planner in the game's look (each
material row by its own picture in the material, the cost as chips, a built room's stats as meters), the floor picker
before and after (the chosen floor was not shown in Rimfolk's own look), a shelf's slots as cells.

The palette is read from UI/SkinMath.cs, the words from the English language files, Rimfolk's glyphs from
Textures/ColonyCouncil/Icons and the game's icons through Tools/preview_icons.py (a simple stand-in where one can't be
had). It is not the game's own rendering: fonts and wrapping are close, not exact. The sample colony is invented.

    python3 Tools/ui_review_planning_preview.py      # writes docs/ui-review-planning-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

from preview_icons import paste

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
KEYED = os.path.join(ROOT, "Languages", "English", "Keyed")
OUT = os.path.join(ROOT, "docs", "ui-review-planning-preview.png")

skin = open(os.path.join(SRC, "UI", "SkinMath.cs"), encoding="utf-8").read()


def hexconst(text_, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text_)
    return "#" + m.group(1)


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool", "Foe", "Soon", "Danger", "Link")}


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


INK, FAINT, DIM, HEAD, GOLD, LINK = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"]), rgb(P["Link"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
GOOD, COOL, SOON, DANGER, SOUR = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"]), rgb(P["Foe"])
# The game's own look (the room planner stays in it): its window and button greys.
G_WIN, G_BTN, G_BTN_EDGE, G_INK, G_FAINT = rgb("#15181c"), rgb("#3a3d40"), rgb("#5b5e61"), rgb("#ffffff"), rgb("#b3b3b3")
PLAN_COLORS = [rgb("#6fb0e0"), rgb("#e0a96f"), rgb("#9ad07a")]

WORDS = {}
for f in sorted(os.listdir(KEYED)):
    if f.endswith(".xml"):
        for e in ET.parse(os.path.join(KEYED, f)).getroot():
            WORDS.setdefault(e.tag, e.text or "")


def K(key, *pos, **args):
    s = WORDS.get(key, key)
    for i, v in enumerate(pos):
        s = s.replace("{%d}" % i, str(v))
    for k, v in args.items():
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


TINY, SMALL, MEDIUM, BIG = font(11), font(14), font(18), font(22)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 23}

W_COL = (620, 560, 470)
GAP, H = 24, 1200
img = Image.new("RGB", (sum(W_COL) + GAP * 4, H), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def glyph(name, x, y, size, color):
    """One of Rimfolk's own glyphs, tinted."""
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


def game(key, x, y, s, faded=False):
    """The game's own icon for a thing (through preview_icons), or a plain stand-in square."""
    if faded:
        tmp = Image.new("RGB", (int(s), int(s)), (0, 0, 0))
        tmp.paste(img.crop((int(x), int(y), int(x) + int(s), int(y) + int(s))))
        if paste(img, key, x, y, s):
            img.paste(Image.blend(img.crop((int(x), int(y), int(x) + int(s), int(y) + int(s))), tmp, 0.55), (int(x), int(y)))
            return
    elif paste(img, key, x, y, s):
        return
    rbox(x + 2, y + 2, s - 4, s - 4, alpha(FAINT, 0.35), alpha(FAINT, 0.6), 3)


def tw(s, f):
    return d.textlength(s, font=f)


def text(x, y, s, f=SMALL, c=INK, w=None, right=False):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    if right:
        x = x - tw(s, f)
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


def card(x, y, w, h, accent=None, lit=False):
    rbox(x, y, w, h, RAISED, GOLD if lit else EDGE, 8, 2 if lit else 1)
    if accent:
        rbox(x, y, 4, h, accent, None, 2)


def pill(x, y, label, color, maxw=None):
    """UiKit.Pill: a frame, a dot in the colour (none for the inks), the word in ink."""
    dot = color not in (INK, FAINT, DIM)
    w = tw(label, TINY) + 12 + (10 if dot else 0)
    if maxw:
        w = min(w, maxw)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if dot:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 3, label, TINY, INK if dot else color, w - (tx - x) - 4)
    return w


def bar(x, y, w, h, fill, color):
    rbox(x, y, w, h, alpha(INK, 0.08), EDGE, 3)
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * min(1, fill)), h - 2, alpha(color, 0.9), None, 3)


def stockbar(x, y, w, built, planned, need, soon, color):
    """PlanningUi.StockBar: built solid, planned fainter, the need's line dark, the need soon's fainter."""
    whole = max(1, need, soon, built + planned)
    rbox(x, y, w, 7, alpha(INK, 0.08), EDGE, 3)
    inner = w - 2
    if built:
        d.rectangle([x + 1, y + 1, x + 1 + inner * built / whole, y + 5], fill=alpha(color, 0.9))
    if planned:
        d.rectangle([x + 1 + inner * built / whole, y + 1, x + 1 + inner * (built + planned) / whole, y + 5], fill=alpha(color, 0.38))
    if soon > need:
        sx = x + 1 + inner * soon / whole - 1
        d.rectangle([sx, y - 2, sx, y + 8], fill=alpha(INK, 0.35))
    if need:
        nx = x + 1 + inner * need / whole - 1
        d.rectangle([nx, y - 3, nx + 1, y + 9], fill=alpha(INK, 0.75))


def chip(x, y, key, main, per=None, short=False, foot=None, lit=False, dim=False, maxw=None, game_look=False):
    """PlanningUi.DrawChip: the thing's own icon, the main words, what follows in faint ink; gold-edged when chosen,
    greyed while not to be had, a red foot when short (an amber one when only just)."""
    w = (21 if key else 4) + 4 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 6
    if maxw:
        w = min(w, maxw)
    if game_look:
        d.rectangle([x, y, x + w - 1, y + 21], fill=rgb("#26292c"), outline=GOLD if lit else rgb("#4a4d50"))
    else:
        rbox(x, y, w, 22, rgb("#33373c") if lit else RAISED, GOLD if lit else EDGE, 4)
    tx = x + 4
    if key:
        game(key, tx - 1, y + 2, 18, faded=dim)
        tx += 21
    ink = DIM if dim else GOLD if lit else (G_INK if game_look else INK)
    text(tx, y + 2, main, SMALL, ink)
    tx += tw(main, SMALL) + 4
    if per:
        text(tx, y + 6, per, TINY, DIM if dim else (G_FAINT if game_look else FAINT), x + w - tx - 2)
    f = DANGER if short else foot
    if f:
        d.rectangle([x + 1, y + 20, x + w - 2, y + 21], fill=f)
    return w


def chips(x, y, width, items, **kw):
    cx, cy = x, y
    for it in items:
        it = dict(it)
        w = (21 if it.get("key") else 4) + 4 + tw(it["main"], SMALL) + (4 + tw(it["per"], TINY) if it.get("per") else 0) + 6
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + 26
        args = dict(kw)
        args.update({k: v for k, v in it.items() if k not in ("key", "main")})
        cx += chip(cx, cy, it.get("key"), it["main"], **args) + 4
    return cy - y + 22


def plate(x, y, s, key, edge=EDGE, glyph_name=None):
    rbox(x, y, s, s, rgb("#202326"), edge, 4, 2 if edge != EDGE else 1)
    if key:
        game(key, x + 4, y + 4, s - 8)
    elif glyph_name:
        glyph(glyph_name, x + 5, y + 5, s - 10, INK)


def badge(x, y, n):
    s = str(n)
    w = max(14, tw(s, TINY) + 6)
    rbox(x - w + 5, y - 4, w, 14, GOLD, None, 6)
    text(x - w + 5 + (w - tw(s, TINY)) / 2, y - 4, s, TINY, GROUND)


def steps(x, y, words, at):
    sx = x
    for i, s in enumerate(words):
        disc(sx + 6, y + 7, 6, GOLD if i <= at else alpha(FAINT, 0.4))
        text(sx + 16, y, s, TINY, INK if i == at else FAINT)
        sx += tw(s, TINY) + 26
        if i < len(words) - 1:
            d.line([sx - 12, y + 7, sx - 3, y + 7], fill=EDGE, width=2)


def heading(x, y, w, label, count=None, glyph_name=None):
    hx = x
    if glyph_name:
        glyph(glyph_name, x, y + 2, 16, HEAD)
        hx += 22
    text(hx, y + 1, label, SMALL, HEAD)
    if count is not None:
        text(hx + 6 + tw(label, SMALL), y + 3, str(count), TINY, FAINT)
    d.line([x, y + 23, x + w, y + 23], fill=EDGE)
    return 30


def button(x, y, w, label, h=24):
    rbox(x, y, w, h, alpha(GOLD, 0.16), alpha(GOLD, 0.6), 6)
    text(x + w / 2 - tw(label, SMALL) / 2, y + (h - 18) / 2, label, SMALL, INK)


def gbutton(x, y, w, label, h=24, color=G_INK):
    """The game's own button (the room planner stays in the game's look)."""
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=G_BTN, outline=G_BTN_EDGE)
    text(x + w / 2 - min(tw(label, SMALL), w - 8) / 2, y + (h - 18) / 2, label, SMALL, color, w - 8)


def tag(x, y, label, after):
    """A strip's tag: BEFORE in faint ink, AFTER in gold."""
    c = GOLD if after else FAINT
    w = tw(label, TINY) + 14
    rbox(x, y, w, 16, alpha(c, 0.14), alpha(c, 0.7), 4)
    text(x + 7, y + 2, label, TINY, c)
    return w


def zebra(x, y, w, h, i):
    if i % 2:
        d.rectangle([x, y, x + w, y + h - 1], fill=alpha(INK, 0.03))


def panel(x, y, w, h, title, glyph_name):
    rbox(x, y, w, h, PANEL, EDGE, 10)
    glyph(glyph_name, x + 14, y + 12, 22, HEAD)
    text(x + 44, y + 12, title, MEDIUM, INK)
    return y + 46


# ================================================================ left: the planning window

x0, y0 = GAP, GAP
W = W_COL[0]
y = panel(x0, y0, W, H - 2 * GAP, "Planning: Build and Making", "Plan")
x, inner = x0 + 16, W - 32

# --- Building ahead, before and after
y += heading(x, y, inner, K("CC_Build_AheadTitle") if "CC_Build_AheadTitle" in WORDS else "Building ahead", None, "Rooms")
rows = [("beds", "bed", 6, 7, 4, 1, K("CC_Build_State_ShortNow", 1), SOON),
        ("cold", "passive cooler", 4, 4, 4, 0, K("CC_Build_State_Enough"), GOOD),
        ("dining", "dining chair", 6, 8, 6, 0, K("CC_Build_State_ShortSoon", 2), COOL),
        ("hospital", "hospital bed", 2, 2, 0, 1, K("CC_Build_State_ShortNow", 1), SOON)]
cols = [K("CC_Build_Col_Room"), K("CC_Build_Col_Need"), K("CC_Build_Col_Built"), K("CC_Build_Col_Planned"), K("CC_Build_Col_State")]

tag(x, y, "BEFORE", False)
y += 22
share = [0.36, 0.14, 0.12, 0.12, 0.26]
cx = [x + sum(share[:i]) * inner for i in range(len(share))]
for i, c in enumerate(cols):
    text(cx[i] + (share[i] * inner - 10 if 1 <= i <= 3 else 0), y, c, TINY, FAINT, right=1 <= i <= 3)
y += 18
for i, (k, ic, need, soon, built, planned, state, col) in enumerate(rows):
    zebra(x - 6, y, inner + 12, 22, i)
    text(cx[0], y + 2, K("CC_Build_Row_" + k), SMALL, INK)
    text(cx[1] + share[1] * inner - 10, y + 4, "%d, %d" % (need, soon) if soon != need else str(need), TINY, INK, right=True)
    text(cx[2] + share[2] * inner - 10, y + 4, str(built), TINY, INK, right=True)
    text(cx[3] + share[3] * inner - 10, y + 4, str(planned), TINY, FAINT, right=True)
    text(cx[4], y + 4, state, TINY, col)
    y += 22
y += 10

tag(x, y, "AFTER", True)
y += 22
share = [0.25, 0.17, 0.1, 0.09, 0.09, 0.3]
cx = [x + sum(share[:i]) * inner for i in range(len(share))]
for i, c in enumerate([cols[0], None, cols[1], cols[2], cols[3], cols[4]]):
    if c:
        text(cx[i] + (share[i] * inner - 10 if 2 <= i <= 4 else 0), y, c, TINY, FAINT, right=2 <= i <= 4)
y += 18
for i, (k, ic, need, soon, built, planned, state, col) in enumerate(rows):
    zebra(x - 6, y, inner + 12, 22, i)
    game(ic, cx[0], y + 2, 18)
    text(cx[0] + 22, y + 2, K("CC_Build_Row_" + k), SMALL, INK, share[0] * inner - 26)
    stockbar(cx[1], y + 8, share[1] * inner - 12, built, planned, need, soon, col)
    text(cx[2] + share[2] * inner - 10, y + 4, "%d, %d" % (need, soon) if soon != need else str(need), TINY, INK, right=True)
    text(cx[3] + share[3] * inner - 10, y + 4, str(built), TINY, INK, right=True)
    text(cx[4] + share[4] * inner - 10, y + 4, str(planned), TINY, FAINT, right=True)
    pill(cx[5], y + 2, state, col, share[5] * inner - 4)
    y += 22
y += 8
# A room being built: its stages as steps, what's left, the stage's materials as chips.
game("bed", x, y + 2, 18)
text(x + 22, y + 2, "Bedroom (north)", SMALL, INK)
steps(x + 170, y + 3, [K("CC_UiPlan_Stage_" + s) for s in ("clear", "walls", "climate", "floors", "furniture")], 1)
y += 24
y += para(x + 22, y, K("CC_UiPlan_Project_Left", LEFT=38, HOURS=14), TINY, FAINT, inner - 22) + 2
y += chips(x + 22, y, inner - 22, [dict(key="blocks", main="96 / 120", per="granite blocks", short=True),
                                   dict(key="wood", main="210 / 45", per="wood"),
                                   dict(key="steel", main="40 / 12", per="steel")]) + 16

# --- Planning ahead, after
y += heading(x, y, inner, K("CC_Ahead_Section"), None, "Stock")
tag(x, y, "AFTER", True)
y += 22
share = [0.22, 0.12, 0.09, 0.09, 0.09, 0.09, 0.30]
cx = [x + sum(share[:i]) * inner for i in range(len(share))]
acols = [K("CC_Ahead_Col_Good"), None, K("CC_Ahead_Col_Have"), K("CC_Ahead_Col_ADay"), K("CC_Ahead_Col_Days"), K("CC_Ahead_Col_Keep"), K("CC_Ahead_Col_Status")]
for i, c in enumerate(acols):
    if c:
        text(cx[i] + (share[i] * inner - 10 if 2 <= i <= 5 else 0), y, c, TINY, FAINT, right=2 <= i <= 5)
y += 18
stock = [("simple meal", "Meals", 14, 9, 1.6, 27, K("CC_Ahead_Status_Low"), SOON),
         ("potatoes", "Raw food", 210, 18, 11.7, 160, K("CC_Ahead_Status_Enough"), GOOD),
         ("herbal medicine", "Medicine", 3, 0.4, 7.5, 10, K("CC_Ahead_Status_Short"), SOUR),
         ("steel", "Steel", 40, 0, 0, 120, K("CC_Ahead_Status_ShortBy", 80), SOUR)]
for i, (ic, name, have, day, days, keep, status, col) in enumerate(stock):
    zebra(x - 6, y, inner + 12, 22, i)
    game(ic, cx[0], y + 2, 18)
    text(cx[0] + 22, y + 2, name, SMALL, INK)
    bar(cx[1], y + 8, share[1] * inner - 12, 7, have / keep, col)
    text(cx[2] + share[2] * inner - 10, y + 4, str(have), TINY, INK, right=True)
    text(cx[3] + share[3] * inner - 10, y + 4, ("%g" % day) if day else "-", TINY, FAINT, right=True)
    text(cx[4] + share[4] * inner - 10, y + 4, ("%g" % days) if days else "-", TINY, FAINT, right=True)
    text(cx[5] + share[5] * inner - 10, y + 4, str(keep), TINY, FAINT, right=True)
    pill(cx[6], y + 2, status, col, share[6] * inner - 4)
    y += 22
y += 8
# The steps done: their state as a pill in a column of its own.
pw = max(tw(K("CC_UiPlan_Done_" + k), TINY) + 22 for k in ("Worked", "Failed", "NotYet", "Undone"))
for word, col, line in ((K("CC_UiPlan_Done_Worked"), GOOD, "Day 12: A bill for 10 simple meals at the fueled stove. The meals lasted the week."),
                        (K("CC_UiPlan_Done_NotYet"), COOL, "Day 13: Sow 40 cells of rice by the river. The first harvest is still growing."),
                        (K("CC_UiPlan_Done_Undone"), DIM, "Day 13: A bill for 2 parkas at the tailor's bench.")):
    pill(x, y + 2, word, col, pw)
    text(x + pw + 6, y + 4, line, TINY, DIM if col == DIM else FAINT, inner - pw - 90)
    rbox(x + inner - 70, y, 70, 22, RAISED, EDGE, 5)
    text(x + inner - 35 - tw("Undo", SMALL) / 2, y + 2, "Undo", SMALL, INK)
    y += 26
y += 10

# --- Colony Manager's jobs
y += heading(x, y, inner, K("CC_AheadMore_ManagerTitle"), 2, "Stock")
share = [0.27, 0.25, 0.11, 0.12, 0.25]
cx = [x + sum(share[:i]) * inner for i in range(len(share))]
for i, (ic, job, goods, now, target, state, col) in enumerate((("hunt", K("CC_AheadMore_Job_hunting"), "meat", 120, 300, K("CC_AheadMore_State_Working"), COOL),
                                                               ("mine", K("CC_AheadMore_Job_mining"), "steel, components", 40, 100, K("CC_AheadMore_State_Wants", 200), SOON))):
    zebra(x - 6, y, inner + 12, 22, i)
    game(ic, cx[0], y + 3, 16)
    text(cx[0] + 20, y + 2, job, SMALL, INK)
    text(cx[1], y + 4, goods, TINY, FAINT)
    text(cx[2] + share[2] * inner - 10, y + 4, str(now), TINY, INK, right=True)
    text(cx[3] + share[3] * inner - 10, y + 4, str(target), TINY, FAINT, right=True)
    pill(cx[4], y + 2, state, col, share[4] * inner - 4)
    y += 22
y += 16

# --- Making: what could be made, the chains, the idle benches, the automations
y += heading(x, y, inner, K("CC_Making_Could"), 3, "Making")
game("electric smelter", x + 8, y + 5, 20)
text(x + 34, y + 4, "Electric smelter", SMALL, FAINT)
y += 28
h = 26 + 22 + 3 + 14 + 8
card(x, y, inner, h, GOOD)
game("components", x + 10, y + 6, 28)
text(x + 46, y + 4, "Steel " + K("CC_Making_Have", 40), SMALL, INK)
chips(x + 46, y + 26, inner - 220, [dict(key="components", main="1 / 1", per="component")])
text(x + 46, y + 26 + 25, "To keep 120 for the blueprints.", TINY, FAINT)
button(x + inner - 160, y + 8, 148, K("CC_Making_SetBill", 120), 26)
y += h + 8
# A chain link: what there is of what is wanted as a bar at the title's end.
card(x + 18, y, inner - 18, 44, GOLD)
game("cloth", x + 28, y + 6, 28)
title = "Cloth " + K("CC_Making_Have", 30) + " " + K("CC_Making_ShortLine", 50)
text(x + 64, y + 4, title, SMALL, GOLD)
bar(x + 64 + inner - 18 - 220 - 70, y + 12, 70, 7, 30 / 80, SOON)
text(x + 64, y + 24, "A batch of 1 takes 1.5 hours at the hand tailoring bench.", TINY, FAINT)
y += 56
y += heading(x, y, inner, K("CC_Making_Idle", 3), None, "Making")
y += chips(x, y, inner, [dict(key="fueled smithy", main="Fueled smithy"), dict(key="drug lab", main="Drug lab"),
                         dict(key="electric smelter", main="Electric smelter")]) + 4
y += para(x, y, K("CC_UiPlan_IdleNote"), TINY, FAINT, inner) + 12
y += heading(x, y, inner, K("CC_Auto_Section"), None, "Making")
w = pill(x, y + 2, cap(K("CC_Check_Auto_On")), GOOD, 90)
para(x + w + 6, y, K("CC_Settings_AutoBills") + ": a bill for 10 simple meals at the fueled stove.", SMALL, INK, inner - w - 6)

# ================================================================ middle: the plan, the rooms, the ground plan, rearranging

x0 = GAP * 2 + W_COL[0]
W = W_COL[1]
y = panel(x0, y0, W, H - 2 * GAP, "Planning: Plan, Rooms, Ground plan", "Rooms")
x, inner = x0 + 16, W - 32

# --- The plan: a step's picture used to sit over the end of its title
y += heading(x, y, inner, "The plan", None, "Plan")
for after in (False, True):
    tag(x, y, "AFTER" if after else "BEFORE", after)
    y += 22
    # A proposal: its level as a pill on the left, its words from the top (where the picture sat over them).
    acts_w = 180
    tx, twid = x + 94, inner - 44 - acts_w - 12 - 50
    title = "Build a hospital with two hospital beds"
    detail = "Two hurt in the last raid lay on the floor."
    if after:
        twid -= 38
    th = len(wrap(title, SMALL, twid)) * 18
    h = max(52, 8 + th + 16 + 10)
    card(x, y, inner, h, SOON)
    pill(x + 8, y + 8, K("CC_Level_High"), SOON, 84)
    para(tx, y + 8, title, SMALL, INK, twid)
    text(tx, y + 8 + th, detail, TINY, FAINT, twid)
    if after:
        plate(tx + twid + 6, y + 8, 32, "hospital bed")
    else:
        game("hospital bed", tx + twid - 30, y + 8, 26)
    button(x + inner - acts_w, y + 6, 84, K("CC_Plan_Take"))
    button(x + inner - acts_w + 90, y + 6, 84, K("CC_Ahead_NotThis"))
    y += h + 10
y += 8

# --- The rooms list: what a room holds as chips
y += heading(x, y, inner, K("CC_Build_Header"), 14, "Rooms")
tag(x, y, "AFTER", True)
y += 22
h = 118
card(x, y, inner, h)
rbox(x + 10, y + 6, 52, 52, alpha(rgb("#000000"), 0.25), None, 4)
game("double bed", x + 14, y + 10, 44)
tx, twid = x + 72, inner - 72 - 150
text(tx, y + 6, "Bedroom, couple  (5×6)", SMALL, INK)
y2 = y + 26 + para(tx, y + 26, "A room for two who share a bed.", SMALL, FAINT, twid)
chips(tx, y2 + 3, twid, [dict(key="double bed", main="Double bed"), dict(key="end table", main="End table", per="×2"),
                         dict(key="armchair", main="Armchair"), dict(key="standing lamp", main="Standing lamp"), dict(key="plant pot", main="Plant pot")])
button(x + inner - 144, y + 8, 64, K("CC_Build_Plan"))
button(x + inner - 74, y + 8, 64, "Spot")
y += h + 18

# --- The ground plan: each room a plate edged in its map colour, its order on the corner, why there as pills
y += heading(x, y, inner, K("CC_Ground_Title"), None, "Plan")
tag(x, y, "AFTER", True)
y += 22
for n, (key, name, reasons) in enumerate((("hospital bed", "Hospital", [(K("CC_Spot_Near", ROOM="kitchen"), True), (K("CC_Spot_SharesWalls", 6), True), (K("CC_Spot_Steps", 14), True)]),
                                          ("shelf", "Storeroom", [(K("CC_Spot_Near", ROOM="workshop"), True), (K("CC_Spot_FarGate"), False)]),
                                          ("bed", "Bedroom", [(K("CC_Spot_SharesWalls", 4), True), ("over 6 cells of a zone", False)])), 1):
    col = PLAN_COLORS[n - 1]
    tx, twid = x + 58, inner - 170 - 58
    # the pills' rows
    rows_, px = 1, tx
    for t, _ in reasons:
        pwid = tw(cap(t), TINY) + 22
        if px > tx and px + pwid > tx + twid:
            rows_ += 1
            px = tx
        px += pwid + 4
    h = max(56, 28 + rows_ * 22 + 8)
    card(x, y, inner, h, col)
    plate(x + 8, y + 8, 40, key, col)
    badge(x + 48, y + 8, n)
    text(tx, y + 4, name, SMALL, INK)
    px, py = tx, y + 28
    for t, good in reasons:
        pwid = tw(cap(t), TINY) + 22
        if px > tx and px + pwid > tx + twid:
            px, py = tx, py + 22
        px += pill(px, py, cap(t), GOOD if good else SOUR) + 4
    button(x + inner - 166, y + 6, 110, K("CC_Ground_PlanHere"))
    button(x + inner - 52, y + 6, 48, K("CC_Ground_Show"))
    y += h + 4
y += 16

# --- Rearranging: the walking now and after
y += heading(x, y, inner, K("CC_Rearr_Walk_Title"), None, "Rearrange")
tag(x, y, "BEFORE", False)
y += 22
y += para(x + 6, y, K("CC_Rearr_Walk_Ways", K("CC_Rearr_Walk_Change", 1, 2), K("CC_Rearr_Walk_Change", 3, 0)), SMALL, FAINT, inner - 12) + 2
y += para(x + 6, y, K("CC_Rearr_Walk_Floor", K("CC_Rearr_Walk_Change", 5, 1), "0", K("CC_Rearr_Walk_Change", 9, 16)), SMALL, FAINT, inner - 12) + 10
tag(x, y, "AFTER", True)
y += 22
right = x + inner - 22
text(right - 44 - 18 - 44 - 10 + 54, y, K("CC_UiPlan_Now"), TINY, FAINT, right=True)
text(right, y, K("CC_UiPlan_After"), TINY, FAINT, right=True)
y += 16
for i, (key, now, after, better) in enumerate((("Narrowest", 1, 2, 1), ("Squeezes", 3, 0, 1), ("DeadEnds", 5, 1, 1), ("Lost", 0, 0, 0), ("Open", 9, 16, 1), ("Steps", 240, 260, -1))):
    zebra(x, y, inner, 22, i)
    text(x + 6, y + 4, K("CC_UiPlan_Walk_" + key), TINY, INK)
    c = GOOD if better > 0 else DANGER if better < 0 else FAINT
    text(right - 44 - 18, y + 2, str(now), SMALL, FAINT, right=True)
    text(right - 44 - 9 - tw("→", SMALL) / 2, y + 2, "→", SMALL, FAINT)
    text(right, y + 2, str(after), SMALL, c, right=True)
    if better:
        disc(right + 7, y + 11, 3, c)
    y += 22

# ================================================================ right: the room planner, the floor picker, a shelf

x0 = GAP * 3 + W_COL[0] + W_COL[1]
W = W_COL[2]
y = y0
# --- The room planner, in the game's own look (as it stays)
h = 486
d.rectangle([x0, y, x0 + W - 1, y + h - 1], fill=G_WIN, outline=rgb("#3c3f42"))
x, inner = x0 + 12, W - 24
game("bed", x, y + 10, 28)
text(x + 34, y + 10, "Bedroom", MEDIUM, G_INK)
tag(x + inner - 50, y + 14, "AFTER", True)
y += 46
text(x, y, K("CC_Planner_Materials"), TINY, G_FAINT)
d.line([x, y - 2, x + inner, y - 2], fill=rgb("#4a4d50"))
y += 20
for cap_, key, thing, stuff, color in ((K("CC_Planner_Walls"), "wall", None, "Granite blocks 420 (+85)", GOOD),
                                      (K("CC_Planner_Door"), "door", "Door", "Wood 210", SOON),
                                      (K("CC_Planner_Floor"), "flagstone", "Granite flagstone", None, None)):
    game(key, x, y + 1, 24)
    text(x + 28, y + 4, cap_, SMALL, G_INK)
    bx, rest = x + 90, inner - 90
    if thing and stuff:
        a = rest * 0.5 - 2
        gbutton(bx, y, a, thing)
        gbutton(bx + a + 4, y, rest - a - 4, stuff, color=color)
    else:
        gbutton(bx, y, rest, stuff or thing, color=color or G_INK)
    y += 27
y += 8
text(x, y, K("CC_Planner_Cost"), TINY, G_FAINT)
d.line([x, y - 2, x + inner, y - 2], fill=rgb("#4a4d50"))
y += 20
tag(x, y, "BEFORE", False)
y += 20
for line, c in ((K("CC_Planner_CostLineLying", "Granite blocks", 96, 420, 85), GOOD), (K("CC_Planner_CostLine", "Wood", 190, 210), SOON), (K("CC_Planner_CostLine", "Steel", 30, 12), DANGER)):
    text(x, y, line, SMALL, c)
    y += 20
y += 6
tag(x, y, "AFTER", True)
y += 20
y += chips(x, y, inner, [dict(key="blocks", main="96", per=K("CC_UiPlan_CostPer", THING="granite blocks", HAVE=505)),
                         dict(key="wood", main="190", per=K("CC_UiPlan_CostPer", THING="wood", HAVE=210), foot=SOON),
                         dict(key="steel", main="30", per=K("CC_UiPlan_CostPer", THING="steel", HAVE=12), short=True)], game_look=True) + 12
text(x, y, K("CC_Upgrade_Room"), TINY, G_FAINT)
d.line([x, y - 2, x + inner, y - 2], fill=rgb("#4a4d50"))
y += 20
y += para(x, y, K("CC_Upgrade_Impressiveness", "Bedroom", 42, "decent"), SMALL, G_INK, inner) + 4
mw = (inner - 8) / 2
for i, (label, val, fill, col) in enumerate((("Impressiveness", "42", 0.44, SOON), ("Beauty", "1.2", 0.5, SOON), ("Space", "38", 0.71, GOOD), ("Cleanliness", "-0.4", 0.25, SOUR))):
    mx, my = x + (i % 2) * (mw + 8), y + (i // 2) * 30
    text(mx, my, label, TINY, G_FAINT)
    text(mx + mw, my, val, TINY, col, right=True)
    bar(mx, my + 17, mw, 8, fill, col)
y += 64

# --- The floor picker: the chosen design, short and locked ones (they showed nothing in Rimfolk's own look before)
y = y0 + h + 16
h2 = 430
rbox(x0, y, W, h2, PANEL, EDGE, 10)
glyph("CatRoomDesign", x0 + 14, y + 12, 22, HEAD)
text(x0 + 44, y + 12, K("CC_Floor_Title", "bedroom"), MEDIUM, INK)
x, inner = x0 + 14, W - 28
y += 46
tag(x, y, "BEFORE", False)
y += 22
bx = x
for label, lit in ((K("CC_Planner_NoFloor"), False), (K("CC_Floor_Suggested", "granite flagstone"), True)):
    w = tw(label, SMALL) + 20
    rbox(bx, y, w, 26, RAISED, EDGE, 6)
    text(bx + 10, y + 4, label, SMALL, INK)
    bx += w + 6
y += 32
game("flagstone", x + 2, y + 2, 36)
text(x + 46, y, "Flagstone", SMALL, INK)
text(x + 46, y + 20, "Beauty +1  ·  quick to lay", TINY, FAINT)
bx = x + 46
for label in ("Granite", "Marble", "Slate", "Jade"):
    w = tw(label, SMALL) + 14
    rbox(bx, y + 42, w, 24, RAISED, EDGE, 6)
    text(bx + 7, y + 45, label, SMALL, INK)
    bx += w + 4
y += 76
para(x, y, "In Rimfolk's own look the chosen design, a design short of material and one still to research all looked the same.", TINY, FAINT, inner)
y += 34
tag(x, y, "AFTER", True)
y += 22
bx = x
bx += chip(bx, y + 2, None, K("CC_Planner_NoFloor")) + 6
chip(bx, y + 2, "flagstone", K("CC_Floor_Suggested", "granite flagstone"), lit=True)
y += 32
rbox(x - 4, y - 4, inner + 8, 82, alpha(GOOD, 0.10), None, 6)
game("flagstone", x + 2, y + 2, 36)
text(x + 46, y, "Flagstone", SMALL, INK)
text(x + 46, y + 20, "Beauty +1  ·  quick to lay", TINY, FAINT)
chips(x + 46, y + 44, inner - 46, [dict(key="flagstone", main="Granite", lit=True), dict(key="flagstone", main="Marble", short=True),
                                   dict(key="flagstone", main="Jade", dim=True)])
y += 86
game("steel tile", x + 2, y + 2, 36)
text(x + 46, y, "Steel tile", SMALL, INK)
text(x + 46, y + 20, "Beauty +1  ·  slow to lay", TINY, FAINT)
pill(x + inner - 4 - (tw(K("CC_Floor_Locked"), TINY) + 22), y + 5, K("CC_Floor_Locked"), DIM)
y += 50
y += chips(x, y, inner, [dict(key="blocks", main="Granite", per=K("CC_UiPlan_Here", 505), lit=True), dict(key="marble", main="Marble", per=K("CC_UiPlan_Here", 40), short=True)])

# --- A shelf's slots as cells
y = y0 + h + 16 + h2 + 16
h3 = H - GAP - y
rbox(x0, y, W, h3, PANEL, EDGE, 10)
glyph("Pin", x0 + 14, y + 12, 22, HEAD)
text(x0 + 44, y + 12, K("CC_Shelf_Title"), MEDIUM, INK)
y += 46
tag(x, y, "AFTER", True)
y += 22
used = K("CC_Shelf_SlotsUsed", 3, 5)
text(x, y + 4, used, TINY, FAINT)
cxs = x + tw(used, TINY) + 14
for i in range(5):
    rbox(cxs + i * 20, y + 5, 18, 12, alpha(COOL, 0.85) if i < 3 else alpha(INK, 0.08), EDGE, 3)
y += 28
for i, (key, name, status, here) in enumerate((("simple meal", "Simple meal", "Here", True), ("herbal medicine", "Herbal medicine", "Coming", False))):
    zebra(x - 6, y, inner + 12, 30, i)
    game(key, x + 4, y + 3, 24)
    text(x + 34, y + 6, name, SMALL, INK)
    disc(x + inner * 0.45 + 3, y + 15, 3, GOOD if here else COOL)
    text(x + inner * 0.45 + 10, y + 8, K("CC_Shelf_" + status) if "CC_Shelf_" + status in WORDS else status, TINY, GOOD if here else FAINT)
    y += 32

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
