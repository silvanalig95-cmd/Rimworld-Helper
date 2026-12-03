#!/usr/bin/env python3
"""
A design preview of the looks review of Rimfolk's dialogs (docs/ui-review/dialogs.md; Source/ColonyCouncil/UI/UiKitDialogs.cs
and the windows it draws in), in the house style of Tools/ui_review_planning_preview.py: before and after strips where they
make the change clear, the rest as it looks now. Left: a camp's talk (who is there by their faces, the silver at hand and
each act's price as silver chips), a feast (the guests by their faces and their people's chips, the prize by its picture
and worth, the meals as a meter and by their own icons) and a gift to an outsider (giver and receiver by their faces, the
fit as a pill, the worth as a silver chip) and the market (its price columns' heads with the silver's icon). Middle: a new colony (the wishes as pills, the party by their faces and its
best in each skill as bars, the newcomers' passage as a chip), handing a colony over (the head by their face, what stays
as chips by the game's own pictures, the checks as the game's tick boxes), landing elsewhere (each side by its faces, the
kit as chips) and the newcomers' passage. Right: a trade (the purse with the silver's own icon, the deal's goods as chips),
the sales table (silver chips), a journey's route as steps, a role's clothes with pills, the news and the search by their
pictures, and a journal with its writer's face and a timeline.

The palette is read from UI/SkinMath.cs, the words from the English language files, Rimfolk's glyphs from
Textures/ColonyCouncil/Icons, the peoples' icons from Textures/ColonyCouncil/Peoples and the game's icons through
Tools/preview_icons.py (a simple stand-in where one can't be had). It is not the game's own rendering: fonts and wrapping
are close, not exact; a portrait is a disc with initials. The sample colony is invented.

    python3 Tools/ui_review_dialogs_preview.py      # writes docs/ui-review-dialogs-preview.png

Needs Pillow.
"""
import os
import re
import xml.etree.ElementTree as ET

from PIL import Image, ImageDraw, ImageFont

from preview_icons import icon, paste

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
PEOPLES = os.path.join(ROOT, "Textures", "ColonyCouncil", "Peoples")
KEYED = os.path.join(ROOT, "Languages", "English", "Keyed")
OUT = os.path.join(ROOT, "docs", "ui-review-dialogs-preview.png")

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
PORTRAIT_BACK = rgb("#1e2124")

# The sample's peoples: Rimfolk's own, with their icons and a colour of their spectrum (Defs/PeopleDefs).
PEOPLE = {
    "the Kiln Guild": ("KilnGuild", (189, 138, 31, 255)),
    "the river folk": ("RiverFolk", (15, 92, 153, 255)),
    "the herding folk": ("Herders", (168, 92, 51, 255)),
    "the Mossborn": ("Mossborn", (61, 92, 36, 255)),
}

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
        s = re.sub(r"\{" + k + r"(_\w+)?\}", str(v), s)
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

W_COL = (600, 570, 560)
GAP, H = 24, 1530
img = Image.new("RGB", (sum(W_COL) + GAP * 4, H), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def tinted(path, size, color):
    key = (path, int(size), color)
    if key not in icon_cache:
        im = None
        if os.path.exists(path):
            src = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS)
            im = Image.new("RGBA", src.size, color[:3] + (255,))
            im.putalpha(Image.eval(src.split()[3], lambda v: v * color[3] // 255))
        icon_cache[key] = im
    return icon_cache[key]


def glyph(name, x, y, size, color):
    """One of Rimfolk's own glyphs, tinted."""
    im = tinted(os.path.join(ICONS, name + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def people_icon(name, x, y, size, town=False):
    """A people's icon (or its town's world icon) in its colour, as the game draws FactionIcon and ExpandingIcon."""
    tex, color = PEOPLE[name]
    im = tinted(os.path.join(PEOPLES, tex + ("Town" if town else "") + ".png"), size, color)
    if im is not None:
        img.paste(im, (int(x), int(y)), im)


def game(key, x, y, s):
    """The game's own icon for a thing (through preview_icons), or a plain stand-in square."""
    if not paste(img, key, x, y, s):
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


def ring(cx, cy, r, c, width=1):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=width)


def pill(x, y, label, color):
    """UiKit.Pill: a frame, a dot in the colour (none for the inks), the word in ink."""
    dot = color not in (INK, FAINT, DIM)
    w = tw(label, TINY) + 12 + (10 if dot else 0)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if dot:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 2, label, TINY, INK if dot else color)
    return w


def pill_w(label, color):
    return tw(label, TINY) + 12 + (10 if color not in (INK, FAINT, DIM) else 0)


def chip_w(key, main, per=None):
    return (21 if key else 4) + 4 + tw(main, SMALL) + (4 + tw(per, TINY) if per else 0) + 6


def chip(x, y, key, main, per=None, short=False, draw_pic=None):
    """PlanningUi.DrawChip, as DialogsUi draws a thing in it: the thing's own picture, the main words, what follows faint;
    a red foot when short."""
    w = chip_w(key or draw_pic, main, per)
    rbox(x, y, w, 22, RAISED, EDGE, 4)
    tx = x + 4
    if draw_pic:
        draw_pic(tx - 1, y + 2, 18)
        tx += 21
    elif key:
        game(key, tx - 1, y + 2, 18)
        tx += 21
    text(tx, y + 2, main, SMALL, INK)
    tx += tw(main, SMALL) + 4
    if per:
        text(tx, y + 6, per, TINY, FAINT)
    if short:
        d.rectangle([x + 1, y + 20, x + w - 2, y + 21], fill=DANGER)
    return w


def silver(x, y, amount, per=None, short=False):
    return chip(x, y, "silver", amount, per, short)


def chips(x, y, width, items):
    """DialogsUi.Items: chips in rows, wrapping; "and N more" after them."""
    cx, cy = x, y
    for it in items:
        if isinstance(it, str):
            w = tw(it, TINY) + 6
            if cx > x and cx + w > x + width:
                cx, cy = x, cy + 26
            text(cx, cy + 5, it, TINY, FAINT)
            continue
        key, main, per = it[0], it[1], it[2] if len(it) > 2 else None
        w = chip_w(key, main, per)
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + 26
        cx += chip(cx, cy, key, main, per) + 4
    return cy - y + 22


def face(x, y, s, initials, ring_=None, skin_=None, animal=None):
    """DialogsUi.Face: a person as their portrait (a stand-in: initials on a disc, in their ring); an animal by the game's
    picture of it on a dark disc."""
    if animal:
        disc(x + s / 2, y + s / 2, s / 2, PORTRAIT_BACK)
        game(animal, x + s * 0.12, y + s * 0.12, int(s * 0.76))
        ring(x + s / 2, y + s / 2, s / 2, ring_ or EDGE)
        return
    disc(x + s / 2, y + s / 2, s / 2, ring_ or EDGE)
    disc(x + s / 2, y + s / 2, s / 2 - 2, skin_ or rgb("#6d7480"))
    f = TINY if s < 30 else SMALL
    text(x + s / 2 - tw(initials, f) / 2, y + s / 2 - (8 if f is TINY else 9), initials, f, (236, 232, 223, 255))


SKINS = [rgb("#8a6a52"), rgb("#6d7480"), rgb("#a07c5e"), rgb("#5f4a3c"), rgb("#93806b"), rgb("#7b6656")]


def faces(x, y, people, s=26, ring_=None):
    for i, p in enumerate(people):
        if p in ("alpaca", "cat", "husky", "muffalo"):
            face(x + i * (s + 4), y, s, "", ring_, animal=p)
        else:
            face(x + i * (s + 4), y, s, p, ring_, SKINS[i % len(SKINS)])
    return s


def meter(x, y, w, fill, color, label, value):
    """UiKit.Meter: the label and value over a bar."""
    text(x, y, label, TINY, FAINT)
    text(x + w, y, value, TINY, INK, right=True)
    rbox(x, y + 16, w, 8, alpha(INK, 0.08), EDGE, 3)
    if fill > 0:
        rbox(x + 1, y + 17, max(6, (w - 2) * min(1, fill)), 6, alpha(color, 0.9), None, 3)
    return 28


def bar(x, y, w, h, fill, color):
    rbox(x, y, w, h, alpha(INK, 0.08), EDGE, 3)
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * min(1, fill)), h - 2, alpha(color, 0.9), None, 3)


def button(x, y, w, label, h=26, active=True):
    rbox(x, y, w, h, alpha(GOLD, 0.16 if active else 0.06), alpha(GOLD, 0.6 if active else 0.25), 6)
    text(x + w / 2 - min(tw(label, SMALL), w - 10) / 2, y + (h - 18) / 2, label, SMALL, INK if active else DIM, w - 10)


def tick(x, y, ok):
    """The game's own tick box: a green tick when met, a red cross when not yet (Widgets.CheckboxOnTex / OffTex)."""
    d.rectangle([x, y, x + 15, y + 15], fill=rgb("#2b2e31"), outline=rgb("#5b5e61"))
    if ok:
        d.line([x + 3, y + 8, x + 6, y + 12, x + 13, y + 3], fill=rgb("#57c84d"), width=3)
    else:
        d.line([x + 4, y + 4, x + 11, y + 11], fill=rgb("#d04a3a"), width=3)
        d.line([x + 11, y + 4, x + 4, y + 11], fill=rgb("#d04a3a"), width=3)


def checkbox(x, y, on):
    d.rectangle([x, y, x + 19, y + 19], fill=rgb("#2b2e31"), outline=EDGE)
    if on:
        d.line([x + 4, y + 10, x + 8, y + 15, x + 16, y + 4], fill=GOOD, width=3)


def heading(x, y, w, label, glyph_name=None, count=None):
    hx = x
    if glyph_name:
        glyph(glyph_name, x, y + 2, 16, HEAD)
        hx += 22
    text(hx, y + 1, label, SMALL, HEAD)
    if count is not None:
        text(hx + 6 + tw(label, SMALL), y + 3, str(count), TINY, FAINT)
    d.line([x, y + 23, x + w, y + 23], fill=EDGE)
    return 30


def tag(x, y, label, after, note=None):
    c = GOLD if after else FAINT
    w = tw(label, TINY) + 14
    rbox(x, y, w, 16, alpha(c, 0.14), alpha(c, 0.7), 4)
    text(x + 7, y + 2, label, TINY, c)
    if note:
        text(x + w + 8, y + 2, note, TINY, FAINT)
    return 22


def panel(x, y, w, h, title, glyph_name):
    rbox(x, y, w, h, PANEL, EDGE, 10)
    glyph(glyph_name, x + 14, y + 12, 22, HEAD)
    text(x + 44, y + 12, title, MEDIUM, INK)
    return y + 46


def steps(x, y, width, words, at):
    """UiKit.Steps: dots on a line in even cells, the word under each; the one it is at lit."""
    n = len(words)
    cell = width / n
    ly = y + 6
    d.line([x + cell / 2, ly, x + cell / 2 + cell * (n - 1), ly], fill=EDGE, width=1)
    for i, w_ in enumerate(words):
        cx = x + cell * i + cell / 2
        if i <= at:
            disc(cx, ly, 5, GOLD if i == at else FAINT)
        else:
            d.ellipse([cx - 5, ly - 5, cx + 5, ly + 5], fill=PANEL, outline=DIM)
        s = w_
        while s and tw(s, TINY) > cell - 2:
            s = s[:-2] + "…"
        text(cx - tw(s, TINY) / 2, ly + 7, s, TINY, INK if i == at else DIM)
    return 32


# ================================================================ left: a camp, a feast, a gift

x0, y0 = GAP, GAP
W = W_COL[0]
ph = 452
y = panel(x0, y0, W, ph, "Herders' camp", "Visitor")
x, inner = x0 + 16, W - 32
y += para(x, y, "Six herders keep their fire by the old well, three days now. They want water for the flock and a place out of the wind.", SMALL, INK, inner) + 6
y += tag(x, y, "AFTER", True, "who is there, by their faces")
y += faces(x, y, ["Bo", "Ul", "Te", "Ri", "alpaca", "alpaca"], 24, COOL) + 8
y += meter(x, y, 360, 0.32, GOLD, K("CC_Camp_TensionLabel"), "wary") + 10
y += heading(x, y, inner, K("CC_Camp_Dlg_Goodwill"), "Heart")
y += tag(x, y, "BEFORE", False)
button(x, y, 360, K("CC_Camp_Opt_Gift", COUNT=60))
y += 34
y += tag(x, y, "AFTER", True, "the silver at hand, and each act's price beside it")
silver(x, y, "214", K("CC_UiDlg_AtHand"))
y += 28
button(x, y, 360, K("CC_Camp_Opt_Gift", COUNT=60))
silver(x + 368, y + 2, "60")
y += 34
face(x, y, 28, "Ula", COOL, SKINS[1])
button(x + 34, y + 1, 326, K("CC_Camp_Dlg_Hire", X="Ula", COUNT=240), active=False)
silver(x + 368, y + 3, "240", short=True)
y += 36
button(x, y, 360, K("CC_Camp_Opt_AskGift", COUNT=60))
silver(x + 368, y + 2, "60")

# --- A feast
y = y0 + ph + 16
ph2 = 520
y = panel(x0, y, W, ph2, K("CC_Feast_Dlg_Title", FEAST="A harvest feast"), "Wedding")
y += heading(x, y, inner, K("CC_Feast_Dlg_Guests"), "People")
y += tag(x, y, "AFTER", True, "each guest by their face (else their people's icon), their people as a chip")
for i, (name, people, regard, ring_c, note, on, know) in enumerate((
        ("Edda Marsh", "the Kiln Guild", "well", GOOD, K("CC_Feast_Dlg_GuestNote", REGARD="well", DAYS="1.5", HOPE="good food"), True, "EM"),
        ("Tamsin Reed", "the river folk", "fairly", GOLD, K("CC_Feast_Dlg_GuestNote", REGARD="fairly", DAYS="3", HOPE="music"), False, "TR"),
        ("Old Harl", "the herding folk", "little", FAINT, K("CC_Feast_Dlg_GuestNote", REGARD="little", DAYS="2", HOPE="a contest"), False, None))):
    if i % 2:
        d.rectangle([x - 6, y, x + inner + 6, y + 43], fill=alpha(INK, 0.03))
    checkbox(x + 4, y + 12, on)
    if know:
        face(x + 34, y + 6, 32, know, ring_c, SKINS[i])
    else:
        disc(x + 50, y + 22, 16, PORTRAIT_BACK)
        people_icon(people, x + 40, y + 12, 20)
    tname, tcol = PEOPLE[people]
    cw = 20 + 10 + tw(cap(people[4:]), SMALL)
    cx_ = x + inner - cw - 4
    rbox(cx_, y + 3, cw, 20, alpha(tcol, 0.12), alpha(tcol, 0.45), 5)
    people_icon(people, cx_ + 3, y + 5, 16)
    text(cx_ + 24, y + 4, cap(people[4:]), SMALL, INK)
    text(x + 72, y + 2, name, SMALL, INK)
    text(x + 72, y + 22, note, TINY, ring_c if ring_c != FAINT else FAINT, inner - 80)
    y += 44
y += 6
y += heading(x, y, inner, K("CC_Feast_Dlg_Prize"), "Promise")
y += tag(x, y, "AFTER", True, "the prize by its own picture, its worth as a silver chip")
rbox(x, y - 2, 32, 32, PORTRAIT_BACK, EDGE, 4)
game("jade", x + 3, y + 1, 26)
button(x + 38, y, 300, "Jade x25")
silver(x + 346, y + 3, "1,250", K("CC_UiDlg_Worth"))
y += 38
y += tag(x, y, "AFTER", True, "the meals against those wanted, each kind by its own icon")
y += meter(x, y, 420, 50 / 64, SOON, K("CC_UiDlg_MealsLabel"), K("CC_UiDlg_OfWanted", HAVE=50, WANTED=64)) + 4
y += chips(x, y, inner, [("simple meal", "30", "simple meal"), ("fine meal", "14", "fine meal"), ("pemmican", "6", "pemmican")]) + 6
y += para(x, y, K("CC_Feast_Dlg_MealsShort") if "CC_Feast_Dlg_MealsShort" in WORDS else "", TINY, SOON, inner) + 6
face(x, y - 1, 30, "Ma", None, SKINS[3])
button(x + 36, y, 384, K("CC_Feast_Dlg_Writer", PAWN="Maren"))

# --- A gift to an outsider
y = y0 + ph + 16 + ph2 + 16
gift_top = y
ph3 = 214
y = panel(x0, y, W, ph3, K("CC_Out_GiftTitle", OTHER="Tamsin"), "Promise")
y += tag(x, y, "AFTER", True, "who gives and who is given to by their faces; the fit as a pill, the worth as a chip")


def pawn_chip(x_, y_, initials, name, ring_c, skin_):
    w = 28 + 6 + tw(name, SMALL) + 10
    rbox(x_, y_, w, 28, RAISED, EDGE, 14)
    face(x_, y_, 28, initials, ring_c, skin_)
    text(x_ + 34, y_ + 5, name, SMALL, INK)
    return w


gx = x + pawn_chip(x, y, "Ma", "Maren", GOOD, SKINS[3]) + 8
text(gx + 4, y + 5, "→", SMALL, FAINT)
pawn_chip(gx + 26, y, "TR", "Tamsin", COOL, SKINS[1])
y += 36
for i, (key, label, fit, tone, worth) in enumerate((("cape", "Cape (good)", "would suit them well", GOOD, "180"),
                                                    ("herbal medicine", "Herbal medicine x6", "", None, "60"),
                                                    ("smokeleaf", "Smokeleaf joint x5", "against their beliefs", SOUR, "55"))):
    if i % 2:
        d.rectangle([x - 6, y, x + inner + 6, y + 29], fill=alpha(INK, 0.03))
    game(key, x + 2, y + 2, 26)
    text(x + 34, y + 5, label, SMALL, INK if tone != SOUR else FAINT)
    sw = chip_w("silver", worth)
    silver(x + inner - sw - 2, y + 4, worth)
    if fit:
        pill(x + inner * 0.5, y + 6, cap(fit), tone)
    y += 30

# --- The market: the price columns' heads with the silver's icon
y = gift_top + ph3 + 16
y = panel(x0, y, W, H - GAP - y, K("CC_Trade_Market_Title"), "Trend")
y += tag(x, y, "AFTER", True, "the price columns' heads with the silver's own icon")
cols = (("CC_Trade_Market_Col_Good", 150, False), ("CC_Trade_Market_Col_Week", 60, False), ("CC_Trade_Market_Col_Line", 100, False),
        ("CC_Trade_Market_Col_LastSold", 104, True), ("CC_Trade_Market_Col_BestBought", 120, True))
cx = x
for key, cw, money in cols:
    label = K(key)
    if key.endswith("_Good"):
        text(cx + 30, y + 6, label, TINY, FAINT)
    elif money:
        lw = tw(label, TINY)
        ix = cx + cw / 2 - (lw + 16) / 2
        game("silver", ix, y + 5, 14)
        text(ix + 16, y + 6, label, TINY, GOLD if key.endswith("LastSold") else FAINT)
    else:
        text(cx + cw / 2 - tw(label, TINY) / 2, y + 6, label, TINY, FAINT)
    cx += cw + 6
d.line([x, y + 25, x + inner, y + 25], fill=EDGE)
y += 28
for i, (key, name, week, pts, last, best) in enumerate((("steel", "Steel", "+4%", (5, 6, 6, 7, 9), "$1.90", "$2.10"),
                                                       ("leather", "Muffalo leather", "-6%", (8, 8, 7, 6, 5), "$2.20", "-"),
                                                       ("beer", "Beer", "", (5, 5, 5, 5, 5), "$11", "$12"))):
    if i % 2:
        d.rectangle([x - 6, y, x + inner + 6, y + 27], fill=alpha(INK, 0.03))
    game(key, x + 2, y + 2, 24)
    text(x + 30, y + 5, name, SMALL, INK, 120)
    cx = x + 156
    text(cx + 30 - tw(week or "-", SMALL) / 2, y + 5, week or "-", SMALL, GOOD if week.startswith("+") else SOUR if week else DIM)
    cx += 66
    lo, hi = min(pts), max(pts) or 1
    line_c = GOOD if pts[-1] > pts[0] else SOUR if pts[-1] < pts[0] else FAINT
    xy = [(cx + 6 + j * 22, y + 20 - (p - lo) / max(1, hi - lo) * 12) for j, p in enumerate(pts)]
    d.line(xy, fill=line_c, width=2)
    cx += 106
    text(cx + 52 - tw(last, SMALL) / 2, y + 5, last, SMALL, INK)
    cx += 110
    text(cx + 60 - tw(best, SMALL) / 2, y + 5, best, SMALL, INK if best != "-" else DIM)
    y += 28

# ================================================================ middle: a new colony, a hand-over, landing, newcomers

x0 = GAP * 2 + W_COL[0]
W = W_COL[1]
x, inner = x0 + 16, W - 32
ph = 650
y = panel(x0, y0, W, ph, K("CC_Found_Title", PLACE="Greywater"), "Colony")
y += tag(x, y, "BEFORE", False)
for i, (ini, name, wish, against) in enumerate((("Ad", "Ada", "Go", False), ("Bj", "Bjorn", "Stay", True))):
    face(x + 30, y + 4, 32, ini, GOLD if i == 0 else EDGE, SKINS[i])
    text(x + 68, y + 4, name, SMALL, INK)
    text(x + 68, y + 22, "the fields; a friend going", TINY, FAINT)
    c = SOON if against else (GOOD if wish == "Go" else SOON)
    text(x + inner - 4, y + 12, K("CC_Found_Against") if against else K("CC_Found_Wish_" + wish), TINY, c, right=True)
    y += 42
y += tag(x, y, "AFTER", True, "the wish as a pill in its colour")
for i, (ini, name, wish, against) in enumerate((("Ad", "Ada", "Go", False), ("Bj", "Bjorn", "Stay", True), ("Cy", "Cyra", "Torn", False))):
    if i % 2:
        d.rectangle([x - 6, y, x + inner + 6, y + 41], fill=alpha(INK, 0.03))
    checkbox(x + 4, y + 10, i != 2)
    face(x + 30, y + 4, 32, ini, GOLD if i != 2 else EDGE, SKINS[i])
    text(x + 68, y + 4, name, SMALL, INK)
    text(x + 68, y + 22, "the fields; a friend going" if i == 0 else "her bed, the chapel" if i == 1 else "both", TINY, FAINT)
    word = cap(K("CC_Found_Against")) if against else cap(K("CC_Found_Wish_" + wish))
    color = SOON if against else GOOD if wish == "Go" else COOL if wish == "Stay" else FAINT
    pill(x + inner - 4 - pill_w(word, color), y + 11, word, color)
    y += 42
y += 6
y += heading(x, y, inner, K("CC_UiDlg_Party"), "People", 2)
y += tag(x, y, "AFTER", True, "who goes by their faces, the party's best in each skill as bars")
y += faces(x + 4, y, ["Ad", "Bj", "husky"], 28, GOLD) + 6
SK = (("Shooting", 6), ("Melee", 9), ("Construction", 11), ("Mining", 4), ("Cooking", 7), ("Plants", 13),
      ("Animals", 8), ("Crafting", 5), ("Artistic", 0), ("Medical", 3), ("Social", 10), ("Intellectual", 2))
colw = (inner - 8 - 12) / 2
rows = 6
for i, (sk, lv) in enumerate(SK):
    cx = x + 4 + (i // rows) * (colw + 12)
    cy = y + (i % rows) * 20
    anyone = lv > 0
    tone = GOOD if lv >= 8 else SOON if lv >= 4 else SOUR
    lw = min(96, colw * 0.42)
    text(cx, cy + 3, sk, TINY, INK if anyone else DIM)
    bar(cx + lw + 4, cy + 7, colw - lw - 30, 6, lv / 20, tone if anyone else DIM)
    text(cx + colw, cy + 3, str(lv) if anyone else "-", TINY, tone if anyone else DIM, right=True)
y += rows * 20 + 10
y += heading(x, y, inner, "Newcomers", "Visitor")
y += tag(x, y, "AFTER", True, "their passage, at least so much silver each")
silver(x + 4, y, "150", K("CC_UiDlg_EachAtLeast"))
y += 26
para(x + 4, y, K("CC_Found_NewcomersPrice", SILVER=150, HOME="Oakhold"), TINY, FAINT, inner - 8)

# --- Handing a colony over
y = y0 + ph + 16
ph2 = 400
y = panel(x0, y, W, ph2, K("CC_HandOver_Title", HOME="Oakhold"), "Base")
lw = min(150, inner * 0.35)
text(x + 4, y + 4, K("CC_HandOver_TheHead", TITLE="reeve"), SMALL, INK, lw)
face(x + lw + 8, y, 26, "Ad", GOLD, SKINS[0])
button(x + lw + 40, y, inner - lw - 44, "Ada")
y += 28
text(x + 4, y + 4, K("CC_HandOver_TheSecond", TITLE="steward"), SMALL, INK, lw)
face(x + lw + 8, y, 26, "Cy", GOOD, SKINS[2])
button(x + lw + 40, y, inner - lw - 44, "Cyra")
y += 36
y += heading(x, y, inner, K("CC_HandOver_StaysHead"), "Base")
y += tag(x, y, "BEFORE", False)
y += para(x + 4, y, K("CC_HandOver_StaysLine", BUILDINGS=212, FIELDS=4, GOODS="18,420", ANIMALS=7), SMALL, INK, inner - 8) + 6
y += tag(x, y, "AFTER", True, "the game's own pictures with the counts; the sentence on their hover")
y += chips(x + 4, y, inner - 8, [("wall", "212", K("CC_UiDlg_Buildings")), ("growing zone", "4", K("CC_UiDlg_Fields")),
                                ("silver", "18,420", K("CC_UiDlg_InGoods")), ("muffalo", "7", K("CC_UiDlg_Animals"))]) + 10
y += heading(x, y, inner, "Checks", "Warning")
y += tag(x, y, "AFTER", True, "each check by the game's own tick box")
for ok, line in ((True, K("CC_HandOver_Check_Three", COUNT=3, NOW=5)), (True, K("CC_HandOver_Check_Elsewhere")),
                 (False, K("CC_HandOver_Check_Fight", HOME="Oakhold")), (True, K("CC_HandOver_Check_Banishment"))):
    tick(x + 4, y + 1, ok)
    y += para(x + 26, y + 1, cap(line), TINY, GOOD if ok else SOON, inner - 30) + 4

# --- Landing elsewhere and the newcomers' passage
y = y0 + ph + 16 + ph2 + 16
ph3 = H - GAP - y
y = panel(x0, y, W, ph3, K("CC_Landing_ComesHead"), "People")
y += tag(x, y, "AFTER", True, "each side by its faces, the kit as chips in its material")
for label, who in ((K("CC_UiDlg_Side_Colonist", COUNT=4), ["Ad", "Bj", "Cy", "Do"]), (K("CC_UiDlg_Side_Animal", COUNT=3), ["husky", "cat", "muffalo"])):
    text(x + 4, y + 5, label, SMALL, INK)
    faces(x + 124, y, who, 28)
    y += 34
y += para(x + 4, y, K("CC_UiDlg_KitHead"), SMALL, INK, inner - 8) + 2
y += chips(x + 4, y, inner - 8, [("steel", "450", "steel"), ("wood", "300", "wood"), ("simple meal", "40", "simple meal"),
                                ("medicine", "30", "medicine"), ("components", "12", "component")]) + 12
y += heading(x, y, inner, "Newcomers", "Visitor")
y += tag(x, y, "AFTER", True, "the passage as it is paid: the silver by its icon, the food by a meal's")
head = K("CC_UiDlg_Passage", HOME="Oakhold")
text(x + 4, y + 2, head, SMALL, FAINT)
px = x + 4 + tw(head, SMALL) + 10
px += silver(px, y, "340") + 6
chip(px, y, "simple meal", "120", K("CC_UiDlg_InFood"))
button(x + inner - 120, y - 2, 120, "Confirm")

# ================================================================ right: trade, stall, journey, clothes, news, search, journal

x0 = GAP * 3 + W_COL[0] + W_COL[1]
W = W_COL[2]
x, inner = x0 + 16, W - 32
ph = 412
y = panel(x0, y0, W, ph, "Trade with the Kiln Guild", "Trader")
for after in (False, True):
    y += tag(x, y, "AFTER" if after else "BEFORE", after, "the silver's own icon before the numbers" if after else None)
    rbox(x, y, 300, 86, RAISED, EDGE, 8)
    text(x + 10, y + 8, K("CC_TradeWin_WalletTitle"), TINY, FAINT)
    nx = x + 10
    if after:
        game("silver", nx, y + 28, 30)
        nx += 36
    text(nx, y + 26, "1,204", BIG, INK)
    aw = tw("1,204", BIG)
    text(nx + aw + 8, y + 26, "→", BIG, FAINT)
    text(nx + aw + 38, y + 26, "862", BIG, GOLD)
    text(x + 10, y + 62, "You can pay: 342 less after this trade.", TINY, GOOD)
    y += 94
y += tag(x, y, "AFTER", True, "the deal's goods as chips by their own pictures, the most worth first")
y += para(x, y, K("CC_TradeWin_Give", COUNT=36, VALUE="410", SILVER="246", SHARE="60%"), SMALL, INK, inner) + 2
y += chips(x, y, inner, [("leather", "30", "Muffalo leather"), ("beer", "6", "Beer")]) + 6
y += para(x, y, K("CC_TradeWin_Get", COUNT=4, VALUE="701", SILVER="588", SHARE="84%"), SMALL, INK, inner) + 2
y += chips(x, y, inner, [("revolver", "1", "Revolver"), ("components", "3", "Component"), ("glitterworld medicine", "1", "Glitterworld medicine"),
                         K("CC_UiDlg_AndMore", COUNT=2)]) + 6

# --- The sales table
y = y0 + ph + 16
ph2 = 196
y = panel(x0, y, W, ph2, K("CC_Stall_Title", "The stall"), "Stock")
y += tag(x, y, "AFTER", True, "a line's total, the price of one and the whole as silver chips")
rbox(x, y, inner, 74, RAISED, EDGE, 6)
game("parka", x + 8, y + 6, 30)
text(x + 46, y + 4, "Parka (normal) x4", SMALL, INK)
line2 = " · ".join([K("CC_Stall_Held", 2), K("CC_Stall_InColony", 5)])
text(x + 46, y + 26, line2, TINY, FAINT)
aw = chip_w("silver", "396", K("CC_UiDlg_ForAll"))
silver(x + inner - 10 - aw, y + 23, "396", K("CC_UiDlg_ForAll"))
bar(x + 46, y + 52, 150, 6, 0.6, GOLD)
text(x + 204, y + 46, "120%", SMALL, INK)
silver(x + 244, y + 45, "99", K("CC_UiDlg_Each"))
pill(x + inner - 10 - pill_w(K("CC_Stall_Demand2"), GOOD), y + 48, K("CC_Stall_Demand2"), GOOD)
y += 82
sw_ = silver(x, y, "1,240")
text(x + sw_ + 6, y + 2, K("CC_UiDlg_StallAll", COUNT=30, LINES=4), SMALL, INK)

# --- A journey's route
y = y0 + ph + 16 + ph2 + 16
ph3 = 112
y = panel(x0, y, W, ph3, K("CC_Journey_RoadTitle"), "Away")
y += tag(x, y, "AFTER", True, "the route as steps under the plan's dates")
steps(x + 4, y + 2, min(inner - 8, 520), [K("CC_UiDlg_Route_SetsOff"), K("CC_UiDlg_Route_There", PLACE="Greywater", DAYS="2.5"),
                                          K("CC_UiDlg_Route_Home", DAYS=5)], 0)

# --- A role's clothes
y = y0 + ph + 16 + ph2 + 16 + ph3 + 16
ph4 = 168
y = panel(x0, y, W, ph4, K("CC_RoleClothes_Title", ROLE="leader"), "Ways")
y += tag(x, y, "AFTER", True, "whether the colony has one, out of reach or the ideoligion's own, as pills")
for i, (key, label, has, hc, tg, tc, how) in enumerate((("crown", "Crown", K("CC_RoleClothes_HasCount", COUNT=1), GOOD, None, None, "made at a smithy"),
                                                        ("robe", "Robe", K("CC_RoleClothes_HasNone"), FAINT, K("CC_RoleClothes_Kept"), GOLD, "made at a tailor's bench"))):
    if i % 2:
        d.rectangle([x - 6, y, x + inner + 6, y + 47], fill=alpha(INK, 0.03))
    game(key, x + 4, y + 6, 34)
    pr = x + inner - 4
    if tg:
        w_ = pill_w(tg, tc)
        pill(pr - w_, y + 6, tg, tc)
        pr -= w_ + 4
    w_ = pill_w(has, hc)
    pill(pr - w_, y + 6, has, hc)
    text(x + 44, y + 4, label, SMALL, INK)
    text(x + 44, y + 26, cap(how), TINY, FAINT)
    y += 48

# --- The news and the search
y = y0 + ph + 16 + ph2 + 16 + ph3 + 16 + ph4 + 16
ph5 = 250
y = panel(x0, y, W, ph5, K("CC_News_Label"), "Inbox")
y += tag(x, y, "AFTER", True, "who or what each piece is about, by their picture")
for i, (kind, txt, col) in enumerate((("face", "Tamsin Reed was married at the river ford.", GOOD),
                                      ("town", "A fair is held at Kilnmouth, two days to the south.", GOLD),
                                      ("thing", "A trader's mule was found with its packs cut open.", SOON))):
    d.rectangle([x + 2, y + 6, x + 4, y + 28], fill=col)
    if kind == "face":
        face(x + 12, y + 4, 24, "TR", COOL, SKINS[1])
    elif kind == "town":
        disc(x + 24, y + 16, 12, PORTRAIT_BACK)
        people_icon("the Kiln Guild", x + 16, y + 8, 16, town=True)
    else:
        game("muffalo", x + 12, y + 4, 24)
    text(x + 42, y + 7, txt, SMALL, INK, inner - 140)
    button(x + inner - 88, y + 4, 86, K("CC_News_Go"), 24)
    y += 34
y += 6
text(x, y, K("CC_Search_Kind_Place"), TINY, HEAD)
y += 16
for town, name in (("the river folk", "Reedholm"), ("the Mossborn", "Mossgate")):
    disc(x + 13, y + 13, 13, PORTRAIT_BACK)
    people_icon(town, x + 5, y + 5, 16, town=True)
    text(x + 34, y + 4, name, SMALL, INK)
    y += 30

# --- A journal
y = y0 + ph + 16 + ph2 + 16 + ph3 + 16 + ph4 + 16 + ph5 + 16
ph6 = H - GAP - y
y = panel(x0, y, W, ph6, K("CC_Journal_Title", "Ada"), "Journal")
y += tag(x, y, "AFTER", True, "whose it is by their face, the days as a timeline")
face(x, y, 40, "Ad", GOLD, SKINS[0])
text(x + 48, y + 1, "Ada", SMALL, INK)
text(x + 48, y + 21, K("CC_UiDlg_JournalCount", COUNT=14), TINY, FAINT)
y += 48
entries = (("12th of Aprimay, 5502", "The herders left at dawn. Ula said she would come back for the shearing."),
           ("9th of Aprimay, 5502", "We finished the new barn wall before the rain."))
for i, (date, txt) in enumerate(entries):
    hh = 18 + len(wrap(txt, SMALL, inner - 30)) * 18
    if i < len(entries) - 1:
        d.line([x + 9, y + 12, x + 9, y + 12 + hh + 12], fill=EDGE, width=1)
    disc(x + 9, y + 9, 4, GOLD if i == 0 else FAINT)
    text(x + 24, y + 2, date, TINY, FAINT)
    para(x + 24, y + 18, txt, SMALL, INK, inner - 30)
    y += hh + 12

img.save(OUT)
print("wrote", os.path.relpath(OUT, ROOT))
