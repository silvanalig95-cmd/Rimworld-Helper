#!/usr/bin/env python3
"""
A design preview of the window "Effects showing now" (Source/ColonyCouncil/UI/Faces/PortraitFxNow.cs, PortraitFxNowMath.cs;
docs/HANDOFF.md, "see which portrait effects are on, and the sick tint", proposal 1), drawn with Pillow in Rimfolk's own look:
on the left for Yun, asleep with malaria in a bedroom lit by a standing lamp at night, on the right for Mara, out in the rain
at dusk with lightning on the map, hurt and bleeding. The colony has switched off the darker corners and the fireflies.
Each row: a swatch in the effect's own colour with its glyph (the lamp's own icon from the game), its name and version, its
strength as a bar with a mark where it is heading, a pill (on, coming in, going, just ended, off), its switch, and why.
Drawn at 1.2 times its size so it can be read here.

The palette is read from UI/SkinMath.cs, each effect's colour and glyph from UI/Faces/PortraitFxNowMath.cs, the words from
the English language file (Languages/English/Keyed/Rimfolk_PortraitFxNow.xml) and Rimfolk's glyphs from
Textures/ColonyCouncil/Icons, so the preview follows them. It is not the game's own rendering: the standing lamp's icon
comes from the RimWorld wiki through Tools/preview_icons.py (a plain swatch without it), the portraits are face discs with
initials, and the fonts and wrapping are close, not exact.

    python3 Tools/portrait_effects_now_preview.py       # writes docs/portrait-effects-now-preview.png

Needs Pillow.
"""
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
OUT = os.path.join(ROOT, "docs", "portrait-effects-now-preview.png")

S = 1.2  # the preview's scale


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")
fxnow = read("UI/Faces/PortraitFxNowMath.cs")


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    h = m.group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE, EDGE2 = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge", "EdgeStrong"))
WARM, COOL, SOUR, SOON = (hexconst(n) for n in ("Ally", "Cool", "Foe", "Soon"))
ACCENT, ACCENT_INK = hexconst("Accent"), hexconst("AccentInk")

# The effects' words for the lamp, the dark, the corners and the haze (PortraitFxNowMath's constants).
CONSTS = {k: v for k, v in re.findall(r'(Lamp|Shade|Corners|Haze) = "(\w+)"', fxnow)}


def method(name):
    """The body of one of PortraitFxNowMath's methods, as text."""
    i = fxnow.index(name + "(string key")
    j = fxnow.index("\n        }\n", i)
    return fxnow[i:j]


def label(token):
    token = token.strip()
    return token.strip('"') if token.startswith('"') else CONSTS.get(token, token)


SWATCH = {}
for case, rgb in re.findall(r'case ([\w"]+): return 0x([0-9A-Fa-f]{6})', method("private static uint SwatchRgb")):
    SWATCH[label(case)] = (int(rgb[0:2], 16), int(rgb[2:4], 16), int(rgb[4:6], 16))
GLYPH = {}
pending = []
for line in method("public static string Glyph").splitlines():
    for case in re.findall(r'case ([\w"]+):', line):
        pending.append(label(case))
    m = re.search(r'return "(\w+)";', line)
    if m and "default" not in line:
        for k in pending:
            GLYPH[k] = m.group(1)
        pending = []

WORDS = {}
for e in ET.parse(os.path.join(ROOT, "Languages", "English", "Keyed", "Rimfolk_PortraitFxNow.xml")).getroot():
    WORDS[e.tag] = e.text or ""


def K(key, *args, **named):
    s = WORDS[key]
    for i, v in enumerate(args):
        s = s.replace("{" + str(i) + "}", str(v))
    for k, v in named.items():
        s = s.replace("{" + k + "}", str(v))
    return s


def why(*parts):
    """Reasons joined as the window joins them: each part's words, with semicolons between."""
    out = []
    for p in parts:
        if isinstance(p, tuple):
            key, a = p[0], p[1:]
            out.append(K("CC_FxNow_Why_" + key, A=a[0] if a else "", B=a[1] if len(a) > 1 else ""))
        else:
            out.append(K("CC_FxNow_Why_" + p))
    return "; ".join(out)


def lightness(c):
    return (0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]) / 255


def readable(c, least=0.45):
    """PortraitFxNowMath.Readable: a colour too dark for the window's ground lightened toward white."""
    l = lightness(c)
    k = 0 if l >= least else min(1, (least - l) / max(0.01, 1 - l))
    return tuple(int(round(v + (255 - v) * k)) for v in c) + (255,)


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def font(px, bold=False):
    px = int(round(px * S))
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, px)
    return ImageFont.load_default(size=px)


TINY, SMALL, MEDIUM = font(11), font(14), font(17)
LINE = {TINY: 14, SMALL: 18, MEDIUM: 22}

WIN_W = 500
GAP = 28
img = Image.new("RGB", (int(WIN_W * S) * 2 + GAP * 3, 1800), (24, 26, 28))
d = ImageDraw.Draw(img, "RGBA")


def L(v):
    return int(round(v * S))


def tw(s, f):
    return d.textlength(s, font=f) / S


def text(x, y, s, f=SMALL, c=INK, w=None, right=False):
    if w is not None:
        while s and tw(s, f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    if right and w is not None:
        x = x + w - tw(s, f)
    d.text((L(x), L(y)), s, font=f, fill=c)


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


def rbox(x, y, w, h, fill, edge=None, r=6, width=1):
    d.rounded_rectangle([L(x), L(y), L(x + w) - 1, L(y + h) - 1], radius=L(r), fill=fill, outline=edge, width=width)


def disc(cx, cy, r, c):
    d.ellipse([L(cx - r), L(cy - r), L(cx + r), L(cy + r)], fill=c)


glyphs = {}


def glyph(name, x, y, s, color):
    """One of Rimfolk's icons, tinted (UiKit.Icon)."""
    key = (name, L(s))
    if key not in glyphs:
        path = os.path.join(ICONS, name + ".png")
        glyphs[key] = Image.open(path).convert("RGBA").resize((L(s), L(s)), Image.LANCZOS) if os.path.exists(path) else None
    im = glyphs[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (L(x), L(y)), tint)


def bar(x, y, w, h, fill, color):
    """UiKit.Bar in Rimfolk's own look: a rounded track and a rounded fill."""
    rbox(x, y, w, h, GROUND, EDGE, 4)
    if fill > 0:
        rbox(x + 1, y + 1, max(h - 2, (w - 2) * min(1.0, fill)), h - 2, alpha(color, 0.9), None, 3)


def pill_w(label, dot=True):
    return tw(label, TINY) + 12 + (10 if dot else 0)


def pill(x, y, label, color, dot=True):
    """A state chip (UiKit.Pill): a frame, a dot in its colour, the word in ink."""
    w = pill_w(label, dot)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if dot:
        disc(tx + 3, y + 9, 3, color)
        tx += 10
    text(tx, y + 2, label, TINY, INK if dot else color)
    return w


def switch(x, y, on):
    """UiKit.Toggle in Rimfolk's own look: a track with a knob, the accent when on."""
    rbox(x + 8, y + 3, 30, 16, ACCENT if on else EDGE, None, 8)
    disc(x + 8 + (30 - 8 if on else 8), y + 11, 6, ACCENT_INK if on else INK)


SKIN = [(198, 160, 128, 255), (141, 98, 72, 255)]


def face(x, y, s, initials, n=0):
    """A portrait in a ring (UiKit.Portrait), here a face disc with initials."""
    disc(x + s / 2, y + s / 2, s / 2, RAISED)
    disc(x + s / 2, y + s / 2, s / 2 - s * 0.09, SKIN[n % len(SKIN)])
    text(x + s / 2 - tw(initials, SMALL) / 2, y + s / 2 - 9, initials, SMALL, (40, 30, 24, 255))
    d.ellipse([L(x), L(y), L(x + s), L(y + s)], outline=EDGE, width=max(1, L(2)))


def section(x, y, w, title, count, glyph_name, right=None, tint=HEAD):
    """UiKit.SectionTitle with its count: the icon, the name, the count on a small plate, a note on the right, the line."""
    glyph(glyph_name, x, y + 4, 14, tint)
    text(x + 20, y + 2, title, SMALL, HEAD)
    cx = x + 20 + tw(title, SMALL) + 6
    rbox(cx, y + 4, tw(str(count), TINY) + 10, 16, RAISED, EDGE, 6)
    text(cx + 5, y + 4, str(count), TINY, FAINT)
    if right:
        text(x + w - tw(right, TINY), y + 6, right, TINY, FAINT)
    d.line([L(x), L(y + 24), L(x + w), L(y + 24)], fill=EDGE, width=1)
    return 32


def row(x, y, w, r):
    """One effect's row (Window_PortraitFxNow.Row)."""
    key, dim = r["key"], r.get("off") or r.get("gone")
    tile, pad = 28, 6
    text_x = x + tile + 10
    reason = r.get("why", "")
    lines = wrap(reason, TINY, w - (text_x - x) - 4) if reason else []
    h = max(tile + 2 * pad, 26 + len(lines) * LINE[TINY] + pad)
    colour = SWATCH.get(key, (184, 164, 126))
    barc = readable(colour)
    rbox(x + 2, y + pad, tile, tile, alpha(colour, 0.12 if dim else 0.22), alpha(barc, 0.35 if dim else 0.8), 4)
    if r.get("thing"):
        im = game_icon(r["thing"], L(tile - 6))
        if im is not None:
            img.paste(im, (L(x + 5), L(y + pad + 3)), im)
        else:
            rbox(x + 7, y + pad + 5, tile - 10, tile - 10, alpha(barc, 0.8), None, 3)
    elif key in GLYPH:
        glyph(GLYPH[key], x + 7, y + pad + 5, tile - 10, alpha(barc, 0.5 if dim else 1))
    else:
        disc(x + 2 + tile / 2, y + pad + tile / 2, tile / 2 - 8, alpha(barc, 0.5 if dim else 1))
    right = x + w
    switch(right - 40, y + pad, not r.get("off"))
    right -= 46
    word, colour_pill = r["pill"]
    pw = pill_w(word)
    pill(right - pw, y + pad + 2, word, colour_pill)
    right -= pw + 8
    bx = right - 84
    bar(bx, y + pad + 7, 84, 8, r["strength"], barc)
    heading = r.get("heading", r["strength"])
    if heading > 0.005 and abs(heading - r["strength"]) > 0.02:
        hx = bx + 1 + 82 * min(1, heading)
        d.rectangle([L(hx - 1), L(y + pad + 4), L(hx + 1), L(y + pad + 18)], fill=alpha(INK, 0.75))
    v = "%.1f" % r["strength"]
    text(bx + 84 - tw(v, TINY), y + pad + 15, v, TINY, DIM if dim else FAINT)
    right = bx - 8
    name = K("CC_FxNow_Name_" + key)
    text(text_x, y + pad + 1, name, SMALL, DIM if dim else INK, right - text_x)
    if r.get("version"):
        vx = text_x + tw(name, SMALL) + 6
        if right - vx > 40:
            lab = r["version"]
            pw = min(tw(lab, TINY) + 12, right - vx)
            rbox(vx, y + pad + 2, pw, 18, RAISED, EDGE, 8)
            text(vx + 6, y + pad + 4, lab, TINY, GOLD if r.get("wonder") else FAINT, pw - 10)
    ly = y + pad + 22
    for line in lines:
        text(text_x, ly, line, TINY, DIM if dim else FAINT)
        ly += LINE[TINY]
    return h


def note(x, y, w, key):
    lines = wrap(K(key), TINY, w - 30)
    h = len(lines) * LINE[TINY] + 8
    rbox(x, y, w, h, alpha(SOON, 0.08), alpha(SOON, 0.4), 4)
    glyph("Warning", x + 6, y + 5, 14, SOON)
    for i, line in enumerate(lines):
        text(x + 24, y + 4 + i * LINE[TINY], line, TINY, FAINT)
    return h + 6


PILL = {"On": WARM, "Coming": COOL, "Going": SOON, "Gone": DIM, "Off": SOUR}


def P(word):
    return (K("CC_FxNow_Pill_" + word), PILL[word])


def V(n, of, wonder=False):
    return K("CC_FxNow_VersionWonder" if wonder else "CC_FxNow_Version", n, of)


def window(px, py, who, initials, n, parts, off_rows, notes=()):
    """The window in Rimfolk's frame: the title bar, the header's line, who it is, the parts, what is switched off."""
    x0, y0 = px / S, py / S
    w = WIN_W
    # The frame's title bar.
    rbox(x0, y0, w, 34, PANEL, EDGE, 6)
    glyph("WxDaylight", x0 + 10, y0 + 9, 16, HEAD)
    text(x0 + 32, y0 + 7, K("CC_FxNow_Title"), SMALL, HEAD)
    d.line([L(x0 + w - 22), L(y0 + 11), L(x0 + w - 12), L(y0 + 21)], fill=FAINT, width=L(1.5))
    d.line([L(x0 + w - 22), L(y0 + 21), L(x0 + w - 12), L(y0 + 11)], fill=FAINT, width=L(1.5))
    body_top = y0 + 34
    x, iw = x0 + 14, w - 28 - 16
    y = body_top + 10
    for line in wrap(K("CC_FxNow_Intro"), SMALL, iw):
        text(x, y, line, SMALL, FAINT)
        y += LINE[SMALL]
    y += 6
    d.line([L(x), L(y), L(x + iw + 16), L(y)], fill=EDGE, width=1)
    y += 10
    # Who it is.
    face(x, y, 40, initials, n)
    showing = sum(1 for _, rows in parts for r in rows if not r.get("off") and not r.get("gone"))
    off = len(off_rows) + sum(1 for _, rows in parts for r in rows if r.get("off"))
    off_w = pill_w(K("CC_FxNow_CountOff", off))
    pill(x + iw - off_w, y + 11, K("CC_FxNow_CountOff", off), SOUR)
    show_w = pill_w(K("CC_FxNow_CountShowing", showing))
    pill(x + iw - off_w - 6 - show_w, y + 11, K("CC_FxNow_CountShowing", showing), WARM)
    text(x + 50, y + 2, who, SMALL, INK)
    text(x + 50, y + 22, K("CC_FxNow_Sub"), TINY, FAINT)
    y += 48
    for key in notes:
        y += note(x, y, iw, key)
    icons = {"Weather": "WxCloud", "Light": "WxFireOut", "OnPerson": "WxDrop", "Edges": "Vitals", "Painted": "ColonistCard"}
    for part, rows in parts:
        y += 6
        right = K("CC_FxNow_Right_Everywhere") if part == "Edges" else None
        y += section(x, y, iw, K("CC_FxNow_Group_" + part), len(rows), icons[part], right)
        for r in rows:
            y += row(x, y, iw, r)
    if off_rows:
        y += 6
        y += section(x, y, iw, K("CC_FxNow_Group_Off"), len(off_rows), "Warning", tint=SOUR)
        for r in off_rows:
            y += row(x, y, iw, r)
    # The scroll bar and the window's edge.
    height = y + 12 - y0
    rbox(x0 + w - 12, body_top + 8, 6, height - 50, alpha(EDGE, 0.6), None, 3)
    d.rounded_rectangle([L(x0), L(y0), L(x0 + w) - 1, L(y0 + height) - 1], radius=L(6), outline=EDGE2, width=1)
    return height


# ---------------------------------------------------------------- the two samples

def draw():
    left, top = GAP, GAP
    # Under the window's frame, its ground.
    d.rectangle([0, 0, img.width, img.height], fill=(24, 26, 28))

    yun_parts = [
        ("Light", [
            dict(key="lamp", strength=0.7, pill=P("On"), thing="standing lamp", why=why(("Lit", "standing lamp"), "InRoom")),
            dict(key="motes", strength=0.34, version=V(2, 5), pill=P("On"), why=why("InLamplight")),
            dict(key="shade", strength=0.5, heading=0.5, pill=P("On"), why=why(("LightAt", "0.4"), "InRoom")),
            dict(key="corners", strength=0.0, heading=0.18, off=True, pill=P("Off"), why=why("Always")),
        ]),
        ("OnPerson", [
            dict(key="sick", strength=0.4, version=V(4, 5), pill=P("On"), why=why(("NamedStage", "malaria", "minor"), "ShowsAs_3")),
            dict(key="asleep", strength=1.0, pill=P("On"), why=why("Asleep")),
        ]),
    ]
    yun_off = [dict(key="fireflies", strength=0.0, off=True, pill=P("Off"))]
    mara_parts = [
        ("Weather", [
            dict(key="rain", strength=0.8, version=V(3, 6), pill=P("On"), why=why(("Weather", "rain"), ("RainRate", "1.2"))),
            dict(key="lowsun", strength=0.22, heading=0.1, version=V(2, 6), pill=P("Going"), why=why("Dusk", ("Hour", "18:40"))),
            dict(key="lightning", strength=0.62, version=V(5, 6), pill=P("On"), why=why(("Weather", "rain"), "Flash")),
        ]),
        ("Light", [
            dict(key="corners", strength=0.0, heading=0.45, off=True, pill=P("Off"), why=why("Always")),
        ]),
        ("OnPerson", [
            dict(key="wet", strength=0.55, heading=1.0, version=V(1, 5), pill=P("Coming"), why=why("OutInRain")),
            dict(key="sunrim", strength=0.22, heading=0.1, version=V(2, 5), pill=P("Going"), why=why("Dusk", ("Hour", "18:40"))),
            dict(key="bleeding", strength=0.45, version=V(3, 5), pill=P("On"), why=why(("Bleeding", "40%"), ("NamedStage", "blood loss", "minor"))),
        ]),
        ("Edges", [
            dict(key="edgehurt", strength=0.4, pill=P("On"), why=why(("Pain", "32%"), ("Health", "71%"))),
        ]),
    ]
    mara_off = [dict(key="fireflies", strength=0.0, off=True, pill=P("Off"))]
    h1 = window(left, top, "Yun", "Y", 0, yun_parts, yun_off)
    h2 = window(left * 2 + L(WIN_W), top, "Mara", "M", 1, mara_parts, mara_off, notes=())
    return max(h1, h2)


if __name__ == "__main__":
    height = draw()
    out = img.crop((0, 0, img.width, L(height) + GAP * 2))
    out.save(OUT)
    print("wrote", os.path.relpath(OUT, ROOT), out.size)
