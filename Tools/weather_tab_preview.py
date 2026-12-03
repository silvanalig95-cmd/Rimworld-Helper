#!/usr/bin/env python3
"""
A design preview of the region window's Weather tab (Source/ColonyCouncil/UI/WeatherPage.cs), drawn with Pillow from a
sample weather record in Rimfolk's own look: the window's frame and its seven tabs, then the page as it scrolls, section
by section, with the same layout, sizes and colours as the code (the palette is read from UI/SkinMath.cs and the weather's
colours and temperature scale from Weather/WeatherChartMath.cs, so the preview follows them). It is not the game's own
rendering: the fonts, the icons' tinting and the text are close, not exact.

    python3 Tools/weather_tab_preview.py            # writes docs/weather-tab-preview.png

Needs Pillow.
"""
import math
import os
import random
import re

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
ICONS = os.path.join(ROOT, "Textures", "ColonyCouncil", "Icons")
OUT = os.path.join(ROOT, "docs", "weather-tab-preview.png")


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


# ---------------------------------------------------------------- the palette, from the code

skin, chart = read("UI/SkinMath.cs"), read("Weather/WeatherChartMath.cs")


def hexconst(text, name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", text)
    return "#" + m.group(1)


P = {n: hexconst(skin, n) for n in ("WindowGround", "Panel", "Raised", "Edge", "EdgeStrong", "Ink", "Faint", "Dim", "Heading", "Accent", "Ally", "Cool",
                                    "Foe", "Soon", "Danger", "Done", "World")}
W = {n: hexconst(chart, n) for n in ("RainRgb", "SnowRgb", "StormRgb", "FogRgb", "GrowRgb", "SunRgb")}
STOPS = [float(x.strip().rstrip("f")) for x in re.search(r"TempStops = \{([^}]*)\}", chart).group(1).split(",")]
STOP_RGB = ["#" + x.strip()[2:] for x in re.search(r"TempStopRgb = \{([^}]*)\}", chart).group(1).split(",")]
MILD = float(re.search(r"const float Mild = ([\d.]+)f", chart).group(1))


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mix(a, b, f):
    return tuple(int(round(a[i] + (b[i] - a[i]) * f)) for i in range(4))


def alpha(c, a):
    return (c[0], c[1], c[2], int(255 * a))


def temp_color(t):
    if t <= STOPS[0]:
        return rgb(STOP_RGB[0])
    for i in range(len(STOPS) - 1):
        if t < STOPS[i + 1]:
            return mix(rgb(STOP_RGB[i]), rgb(STOP_RGB[i + 1]), (t - STOPS[i]) / (STOPS[i + 1] - STOPS[i]))
    return rgb(STOP_RGB[-1])


INK, FAINT, DIM, HEAD, GOLD = rgb(P["Ink"]), rgb(P["Faint"]), rgb(P["Dim"]), rgb(P["Heading"]), rgb(P["Accent"])
GROUND, PANEL, RAISED, EDGE = rgb(P["WindowGround"]), rgb(P["Panel"]), rgb(P["Raised"]), rgb(P["Edge"])
WARM, COOL, SOON, DANGER = rgb(P["Ally"]), rgb(P["Cool"]), rgb(P["Soon"]), rgb(P["Danger"])
RAIN, SNOW, STORM, FOG, GROW, SUN = (rgb(W[k]) for k in ("RainRgb", "SnowRgb", "StormRgb", "FogRgb", "GrowRgb", "SunRgb"))
COLD_ARM, WARM_ARM = rgb(STOP_RGB[1]), rgb(STOP_RGB[5])
METER_BACK = GROUND

# ---------------------------------------------------------------- fonts and drawing helpers


def font(size, bold=False):
    for path in ("/usr/share/fonts/truetype/crosextra/Carlito-%s.ttf" % ("Bold" if bold else "Regular"),
                 "/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf" % ("-Bold" if bold else "")):
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default(size=size)


TINY, SMALL, MEDIUM, BIG, HUGE = font(11), font(14), font(19), font(24), font(32)

WIDTH = 1010
# Drawn on an RGB picture, so the RGBA fills blend over what is under them (PIL replaces pixels on an RGBA one).
img = Image.new("RGB", (WIDTH, 2600), GROUND[:3])
d = ImageDraw.Draw(img, "RGBA")
icon_cache = {}


def icon(name, x, y, size, color):
    key = (name, size)
    if key not in icon_cache:
        path = os.path.join(ICONS, name + ".png")
        icon_cache[key] = Image.open(path).convert("RGBA").resize((int(size), int(size)), Image.LANCZOS) if os.path.exists(path) else None
    im = icon_cache[key]
    if im is None:
        return
    tint = Image.new("RGBA", im.size, color[:3] + (255,))
    tint.putalpha(Image.eval(im.split()[3], lambda v: v * color[3] // 255))
    img.paste(tint, (int(x), int(y)), tint)


def text(x, y, s, f=SMALL, c=INK, anchor="la", w=None):
    if w is not None:
        while s and d.textlength(s, font=f) > w:
            s = s[:-2] + "…" if len(s) > 2 else ""
    d.text((x, y), s, font=f, fill=c, anchor=anchor)


def box(x, y, w, h, c):
    if w > 0 and h > 0:
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)


def rbox(x, y, w, h, fill, edge=None, r=6):
    d.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=r, fill=fill, outline=edge)


def card(x, y, w, h):
    rbox(x, y, w, h, alpha(RAISED, 0.55), EDGE, 8)


def pill(x, y, label, color, icon_name=None, maxw=9999):
    w = min(d.textlength(label, font=TINY) + 12 + (14 if icon_name else 0), maxw)
    rbox(x, y, w, 18, RAISED, EDGE, 8)
    tx = x + 6
    if icon_name:
        icon(icon_name, tx - 1, y + 3, 12, color)
        tx += 14
    text(tx, y + 3, label, TINY, INK, w=w - (tx - x) - 2)
    return w


def pills(x, y, width, items):
    cx, cy = x, y
    for label, color, ic in items:
        w = d.textlength(label, font=TINY) + 12 + (14 if ic else 0)
        if cx > x and cx + w > x + width:
            cx, cy = x, cy + 22
        pill(cx, cy, label, color, ic)
        cx += w + 4
    return cy - y + 18


def fold_title(x, y, w, label, icon_name):
    d.polygon([(x + 2, y + 8), (x + 10, y + 8), (x + 6, y + 14)], fill=FAINT)
    icon(icon_name, x + 16, y + 3, 16, HEAD)
    text(x + 38, y + 3, label, SMALL, HEAD)
    box(x, y + 24, w, 1, alpha(EDGE, 0.8))
    return 32


def temp_bar_v(x, y0, y1, w, lo, hi):
    """A bar up from lo (at y1) to hi (at y0), its colour running with the temperature."""
    h = int(y1 - y0)
    for i in range(max(1, h)):
        t = lo + (hi - lo) * (1 - i / max(1, h - 1))
        box(x, y0 + i, w, 1, temp_color(t))


def temp_bar_h(x0, x1, y, h, lo, hi):
    n = int(x1 - x0)
    for i in range(max(1, n)):
        box(x0 + i, y, 1, h, temp_color(lo + (hi - lo) * i / max(1, n - 1)))


def T(t):
    return "%d °C" % round(t)


def signed(t):
    r = round(t)
    return ("+" if r > 0 else "-" if r < 0 else "") + "%d °C" % abs(r)


QUADS = ["Aprimay", "Jugust", "Septober", "Decembary"]
SEASONS = ["spring", "summer", "fall", "winter"]

# ---------------------------------------------------------------- the sample record

random.seed(5)
USUAL = [6, 10, 14, 18, 21, 22, 20, 16, 11, 5, 0, 2]  # the twelfths' usual (a temperate land)
SWING = (-6.5, 6.5)


def usual_on(doy):
    t = (doy - 2.5) / 5
    a = math.floor(t)
    f = t - a
    i, j = a % 12, (a + 1) % 12
    return USUAL[i] + (USUAL[j] - USUAL[i]) * f


YEAR, TODAY = 5503, 38
strips = {}
for year in (5500, 5501, 5502, 5503):
    days = []
    shift = {5500: 0.3, 5501: -1.6, 5502: 0.8, 5503: 1.4}[year]
    for doy in range(60):
        if year == 5500 and doy < 22 or year == 5503 and doy > TODAY:
            days.append(None)
            continue
        u = usual_on(doy) + shift + random.gauss(0, 2.2)
        lo, hi = u - 6 + random.gauss(0, 1), u + 6 + random.gauss(0, 1)
        r = random.random()
        word = "storm" if r < 0.06 else "rain" if r < 0.26 else "fog" if r < 0.31 else "some" if r < 0.42 else "dry"
        if u < 1 and word in ("rain", "storm", "some"):
            word = "snow"
        days.append((lo, hi, word))
    strips[year] = days
month = []
for doy in range(TODAY - 30, TODAY + 1):
    lo, hi, word = strips[YEAR][doy]
    rain = {"rain": 7, "storm": 9, "some": 2}.get(word, 0)
    snow = 6 if word == "snow" else 0
    storm = 3 if word == "storm" else 0
    fog = 5 if word == "fog" else 0
    month.append(dict(doy=doy, lo=lo, hi=hi, word=word, rain=rain, snow=snow, storm=storm, fog=fog, usual=usual_on(doy)))
month[-1]["hi"] = month[-1]["lo"] + 5
NOW_T, NOW_WORD = 17.0, "rain"

# ---------------------------------------------------------------- the window

d.rectangle([0, 0, WIDTH - 1, 2599], fill=GROUND, outline=EDGE)
# The title bar: the region window's icon and title, its tools and the corner.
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
# The seven tabs, Weather lit.
tabs = [("Map", "World"), ("Weather", "Weather"), ("Peoples", "Trust"), ("Here and away", "Away"), ("World events", "WorldEvent"), ("Gods' book", "Journal"),
        ("History", "History")]
bx, by = 10, 36
body_w = WIDTH - 20
rbox(bx, by + 34, body_w, 2600 - by - 34 - 10, PANEL, EDGE, 8)
tx = bx + 8
for label, ic in tabs:
    w = max(64, min(240, d.textlength(label, font=SMALL) + 28 + 24))
    lit = label == "Weather"
    if lit:
        d.rounded_rectangle([tx, by + 2, tx + w, by + 40], radius=8, fill=PANEL, outline=EDGE)
        box(tx + 1, by + 34, w - 1, 6, PANEL)
        rbox(tx + 8, by + 3, w - 16, 2, GOLD, None, 2)
    tw = d.textlength(label, font=SMALL)
    x0 = tx + w / 2 - (16 + 6 + tw) / 2
    icon(ic, x0, by + 11, 16, GOLD if lit else FAINT)
    text(x0 + 22, by + 10, label, SMALL, INK if lit else FAINT)
    tx += w + 4

# ---------------------------------------------------------------- the view's header

X0 = bx + 12
Y = by + 34 + 12
CW = body_w - 24 - 16  # the scroll view's width
icon("Weather", X0 + 1, Y + 6, 32, GOLD)
text(X0 + 42, Y + 4, "The weather", BIG, INK)
text(X0 + 42, Y + 32, "What the colony has recorded of the weather since it came, and what the weather means now.", SMALL, FAINT)
text(X0 + CW + 16 - 40, Y + 6, T(NOW_T), MEDIUM, GOLD, "ra")
rbox(X0 + CW + 16 - 30, Y + 6, 24, 24, RAISED, EDGE, 8)
text(X0 + CW + 16 - 18, Y + 18, "?", SMALL, FAINT, "mm")
box(X0, Y + 55, CW + 16, 1, alpha(EDGE, 0.8))
rbox(X0, Y + 54, 34, 3, GOLD, None, 2)
Y += 62
# The scrollbar, at the top.
rbox(X0 + CW + 6, Y, 6, 380, alpha(EDGE, 0.9), None, 3)

# ---------------------------------------------------------------- Now

y = Y
y += fold_title(X0, y, CW, "Now", "WxDaylight")
inner = CW - 20
hero_w, gauge_h = 250, 28
runs = ["Rain on each of the last 3 days."]
hero_h = 50 + 26 + 18 + 4 + 16 * len(runs)
top_h = max(hero_h, 4 * gauge_h)
chips = [("Too cold outdoors for 1", DANGER, "WxCold"), ("Crops grow slowly", COOL, "WxSprout"), ("Soaking wet outdoors", SOON, "WxDrop"),
         ("Harder to shoot", COOL, "WxAim"), ("Rain puts out fires", WARM, "WxFireOut"), ("Solar panels dimmed", COOL, "WxSolar"),
         ("Wind turbines turn slowly", COOL, "WxTurbine")]
said = [("WxRain", RAIN, "Hector expects rain."), ("Chronicle", FAINT, "Hector expected a wet summer when it began.")]
chips_h = 22 * 2 + 10
card_h = 10 + top_h + 8 + chips_h + 20 * len(said) + 10
card(X0, y, CW, card_h)
x, top = X0 + 10, y + 10
icon("WxRain", x, top + 2, 44, RAIN)
text(x + 54, top - 2, T(NOW_T), HUGE, INK)
text(x, top + 52, "Rain for the last 5 hours.", SMALL, INK)
pill(x, top + 76, signed(2) + " warmer than usual", WARM_ARM, "TrendUp")
for i, r in enumerate(runs):
    text(x, top + 98 + 16 * i, r, TINY, FAINT)
gx, gw = x + hero_w + 16, inner - hero_w - 16
label_w, value_w = 78, min(150, gw * 0.3)


def gauge_row(gy, label, value, icon_name, icon_color):
    icon(icon_name, gx, gy + 6, 16, icon_color)
    text(gx + 20, gy + 8, label, TINY, FAINT)
    text(gx + gw - value_w, gy + 8, value, TINY, INK)
    return gx + label_w, gy + gauge_h / 2 - 5, gw - label_w - value_w - 8


# Today: today's low to high over a usual day's range, freezing and now marked.
bx0, byy, bw = gauge_row(top, "Today", "%s to %s" % (T(11), T(18)), "Temperature", temp_color(NOW_T))
lo_g, hi_g = 5, 25


def gx_of(t):
    return bx0 + bw * (t - lo_g) / (hi_g - lo_g)


rbox(bx0, byy, bw, 10, METER_BACK, EDGE, 4)
box(gx_of(15 + SWING[0]), byy - 3, gx_of(15 + SWING[1]) - gx_of(15 + SWING[0]), 16, alpha(INK, 0.12))
temp_bar_h(gx_of(11), gx_of(18), byy + 1, 8, 11, 18)
box(gx_of(NOW_T) - 1, byy - 5, 2, 20, INK)
text(bx0, byy + 12, T(lo_g), TINY, DIM)
text(bx0 + bw, byy + 12, T(hi_g), TINY, DIM, "ra")
# Daylight.
bx0, byy, bw = gauge_row(top + gauge_h, "Daylight", "13 hours of daylight", "WxDaylight", SUN)
for i in range(48):
    h = i / 2
    glow = max(0.0, min(1.0, math.sin((h - 5.5) / 13 * math.pi) * 1.4)) if 5.5 <= h <= 18.5 else 0
    box(bx0 + i * bw / 48, byy, bw / 48 + 1, 10, mix(rgb("#141618"), SUN, glow * 0.85))
box(bx0 + bw * 14.2 / 24 - 1, byy - 5, 2, 20, GOLD)
# Wind and snow.
bx0, byy, bw = gauge_row(top + 2 * gauge_h, "Wind", "a light wind", "WxWind", FAINT)
rbox(bx0, byy, bw, 10, METER_BACK, EDGE, 4)
rbox(bx0 + 1, byy + 1, bw * 0.28, 8, alpha(FAINT, 0.9), None, 4)
bx0, byy, bw = gauge_row(top + 3 * gauge_h, "Snow", "none on the ground", "WxSnow", SNOW)
rbox(bx0, byy, bw, 10, METER_BACK, EDGE, 4)
cy = top + top_h + 8
cy += pills(x, cy, inner, chips) + 10
for ic, col, line in said:
    icon(ic, x, cy + 2, 16, col)
    text(x + 22, cy + 3, line, SMALL, FAINT)
    cy += 20
y += card_h + 16

# ---------------------------------------------------------------- The last month

y += fold_title(X0, y, CW, "The last month", "Temperature")
text(X0 + CW, y - 29, "since 8 Jugust", TINY, FAINT, "ra")
counts = [("Rain: 7 days", RAIN, "WxDrop"), ("Snow: 0", SNOW, "WxSnow"), ("Storm: 2", STORM, "WxStorm"), ("Fog: 1", FOG, "WxFog"), ("Dry: 15", SUN, "WxSun")]
y += pills(X0, y, CW, counts) + 8
PLOT_H, STRIP_H, GLYPH_H, AXIS_W = 170, 30, 20, 46
ch = 20 + PLOT_H + 6 + STRIP_H + 4 + GLYPH_H + 16
card(X0, y, CW, ch)
ix, iy = X0 + 10, y + 10
px, pw = ix + AXIS_W, CW - 20 - AXIS_W
lo_m, hi_m = 0, 35


def Y_of(t):
    return iy + PLOT_H - PLOT_H * (t - lo_m) / (hi_m - lo_m)


# Zones: frost for crops below the plot, people too hot above it (none in range here); the axis.
for t in range(0, 36, 10):
    yy = Y_of(t)
    box(px, yy, pw, 1, alpha(INK, 0.05))
    text(px - 6, yy - 7, T(t), TINY, FAINT, "ra")
n = len(month)
step = pw / n
bwm = max(3, min(12, step * 0.55))
for i, m in enumerate(month):
    c = px + step * (i + 0.5)
    box(c - step / 2 + 1, Y_of(m["usual"] + SWING[1]), step - 2, Y_of(m["usual"] + SWING[0]) - Y_of(m["usual"] + SWING[1]), alpha(INK, 0.06))
pts = [(px + step * (i + 0.5), Y_of(m["usual"])) for i, m in enumerate(month)]
d.line(pts, fill=alpha(INK, 0.45), width=2)
for i, m in enumerate(month):
    c = px + step * (i + 0.5)
    temp_bar_v(c - bwm / 2, Y_of(m["hi"]), Y_of(m["lo"]), bwm, m["lo"], m["hi"])
box(px + step * (n - 0.5) - bwm / 2 - 2, Y_of(month[-1]["lo"]) + 3, bwm + 4, 2, GOLD)
cold = min(range(n), key=lambda i: month[i]["lo"])
warm = max(range(n), key=lambda i: month[i]["hi"])
text(px + step * (cold + 0.5), Y_of(month[cold]["lo"]) + 3, T(month[cold]["lo"]), TINY, INK, "ma")
text(px + step * (warm + 0.5), Y_of(month[warm]["hi"]) - 3, T(month[warm]["hi"]), TINY, INK, "md")
# The strip of hours.
sy = iy + PLOT_H + 6
box(px, sy, pw, STRIP_H, alpha(INK, 0.03))
box(px, sy, pw, 1, alpha(INK, 0.08))
text(px - 6, sy - 2, "24 h", TINY, DIM, "ra")
text(px - 6, sy + STRIP_H - 12, "0 h", TINY, DIM, "ra")
for i, m in enumerate(month):
    c = px + step * (i + 0.5)
    yy = sy + STRIP_H
    per = STRIP_H / 24
    for hrs, col in ((m["storm"], STORM), (m["rain"] - m["storm"] if m["word"] == "storm" else m["rain"], RAIN), (m["snow"], SNOW)):
        if hrs > 0:
            box(c - bwm / 2, yy - hrs * per, bwm, hrs * per, col)
            yy -= hrs * per
    if m["fog"]:
        fh = m["fog"] * per
        for k in range(int(fh)):
            for xx in range(int(bwm)):
                if (xx + k) % 6 < 2:
                    box(c - bwm / 2 + xx, yy - fh + k, 1, 1, FOG)
# A wet spell's bracket.
spell = [i for i, m in enumerate(month) if m["word"] in ("rain", "storm")]
box(px + step * (n - 3) + 2, sy + STRIP_H + 1, step * 3 - 4, 3, RAIN)
gyy = sy + STRIP_H + 4
glyph = {"rain": ("WxRain", RAIN), "snow": ("WxSnow", SNOW), "storm": ("WxStorm", STORM), "fog": ("WxFog", FOG), "some": ("WxCloud", mix(RAIN, FAINT, 0.5)),
         "dry": ("WxSun", mix(SUN, FAINT, 0.35))}
for i, m in enumerate(month):
    g, col = glyph[m["word"]]
    s = min(16, step - 2)
    icon(g, px + step * (i + 0.5) - s / 2, gyy + (GLYPH_H - s) / 2, s, col)
for i in range(0, n - 3, 7):
    doy = month[i]["doy"]
    text(px + step * (i + 0.5), gyy + GLYPH_H, "%d %s" % (doy % 15 + 1, QUADS[doy // 15]), TINY, FAINT, "ma")
text(px + pw, gyy + GLYPH_H, "Today, so far", TINY, GOLD, "ra")
y += ch + 6
# The legend.
lw = min(CW * 0.5, 300)
text(X0, y, "cold", TINY, FAINT)
temp_bar_h(X0 + 30, X0 + lw - 26, y + 3, 8, -30, 45)
text(X0 + lw - 22, y, "hot", TINY, FAINT)
for t in (-20, 0, 20, 40):
    xx = X0 + 30 + (lw - 56) * (t + 30) / 75
    box(xx, y + 11, 1, 3, alpha(INK, 0.8 if t == 0 else 0.35))
    text(xx, y + 14, T(t), TINY, FAINT, "ma")
lx = X0 + lw + 16
for word, col in (("the usual for the time of year", alpha(INK, 0.6)), ("a usual day's range", alpha(INK, 0.15)), ("Rain", RAIN), ("Snow", SNOW), ("Storm", STORM),
                  ("Fog", FOG), ("wet and dry spells", RAIN)):
    ww = d.textlength(word, font=TINY) + 30
    if lx + ww > X0 + CW:
        lx, y = X0 + lw + 16, y + 18
    if word.startswith("the usual"):
        box(lx, y + 7, 13, 2, col)
    elif word.startswith("wet and dry"):
        box(lx, y + 6, 6, 3, RAIN)
        box(lx + 7, y + 6, 6, 3, mix(SUN, FAINT, 0.2))
    else:
        box(lx + 1, y + 4, 11, 8, col)
    text(lx + 16, y + 1, word, TINY, FAINT)
    lx += ww
y += 36

# ---------------------------------------------------------------- The year

y += fold_title(X0, y, CW, "The year", "Calendar")
mw = d.textlength("Temperature", font=SMALL) + d.textlength("Rain and snow", font=SMALL) + 36
rbox(X0 + CW - mw, y - 2, mw, 26, GROUND, EDGE, 6)
w1 = d.textlength("Temperature", font=SMALL) + 18
rbox(X0 + CW - mw + 2, y, w1 - 4, 22, RAISED, rgb(P["EdgeStrong"]), 4)
text(X0 + CW - mw + 9, y + 4, "Temperature", SMALL, INK)
text(X0 + CW - mw + w1 + 9, y + 4, "Rain and snow", SMALL, FAINT)
text(X0, y + 6, "A row for each year, a column for each day. The last 10 years are kept.", TINY, FAINT)
y += 34
LABEL_W = 46
cell = min(16, (CW - LABEL_W) / (60 + 0.9))
row_h = max(8, min(14, cell))


def col_x(doy):
    return X0 + LABEL_W + doy * cell + (doy // 15) * cell * 0.3


for q in range(4):
    text(col_x(q * 15), y, "%s, %s" % (QUADS[q], SEASONS[q]), TINY, FAINT)
y += 18
for r, year in enumerate(sorted(strips, reverse=True)):
    ry = y + r * (row_h + 4)
    text(X0 + LABEL_W - 6, ry + row_h / 2, str(year), TINY, HEAD if year == YEAR else FAINT, "rm")
    for doy, day in enumerate(strips[year]):
        cxx = col_x(doy)
        if day is None:
            box(cxx, ry, cell - 1, row_h, alpha(INK, 0.035))
            continue
        mean = (day[0] + day[1]) / 2
        box(cxx, ry, cell - 1, row_h, temp_color(mean))
        if mean >= 6:
            box(cxx, ry + row_h + 1, cell - 1, 2, alpha(GROW, 0.85))
    if year == YEAR:
        cxx = col_x(TODAY)
        d.rectangle([cxx - 1, ry - 1, cxx + cell - 1, ry + row_h], outline=GOLD)
        box(cxx - 1, ry - 4, cell + 1, 2, GOLD)
y += len(strips) * (row_h + 4) + 4
text(X0, y, "cold", TINY, FAINT)
temp_bar_h(X0 + 30, X0 + 300, y + 3, 8, -30, 45)
text(X0 + 304, y, "hot", TINY, FAINT)
for t in (-20, 0, 20, 40):
    xx = X0 + 30 + 270 * (t + 30) / 75
    box(xx, y + 11, 1, 3, alpha(INK, 0.8 if t == 0 else 0.35))
    text(xx, y + 14, T(t), TINY, FAINT, "ma")
y += 34
box(X0 + 1, y + 7, 14, 2, GROW)
text(X0 + 20, y + 1, "warm enough for crops", TINY, FAINT)
tx2 = X0 + 30 + d.textlength("warm enough for crops", font=TINY) + 6
box(tx2, y + 1, 12, 2, GOLD)
d.rectangle([tx2, y + 4, tx2 + 11, y + 13], outline=GOLD)
text(tx2 + 18, y + 1, "today", TINY, FAINT)
y += 26
# The land's usual year, on the same days.
text(X0, y, "The land's usual year", TINY, HEAD)
y += 18
text(X0, y, "The land here is temperate forest, with about 1,240 mm of rain a year. Its seasons usually run from about 2 °C to 21 °C.", TINY, FAINT)
y += 18
CLIM_H = 110
card(X0, y, LABEL_W + 60 * cell + 0.9 * cell, CLIM_H)
plo, phi = -10, 35


def cy_of(t):
    return y + 6 + (CLIM_H - 12) * (1 - (t - plo) / (phi - plo))


for t in (0, 10, 20, 30):
    box(X0 + LABEL_W, cy_of(t), 60 * cell + 0.9 * cell, 1, alpha(INK, 0.05))
    text(X0 + LABEL_W - 6, cy_of(t) - 7, T(t), TINY, FAINT, "ra")
box(X0 + LABEL_W, cy_of(0), 60 * cell + 0.9 * cell, 1, alpha(rgb(STOP_RGB[2]), 0.55))
for doy in range(60):
    u = usual_on(doy + 0.5)
    box(col_x(doy), cy_of(u + SWING[1]), cell, cy_of(u + SWING[0]) - cy_of(u + SWING[1]), alpha(INK, 0.05))
    if u >= 6:
        box(col_x(doy), y + CLIM_H - 10, cell, 4, alpha(GROW, 0.5))
line = [(col_x(int(dd / 2)) + (dd / 2 % 1) * cell, cy_of(usual_on(dd / 2))) for dd in range(0, 120)]
d.line(line, fill=alpha(INK, 0.6), width=2)
for year, days in sorted(strips.items()):
    for t in range(12):
        seen = [((a[0] + a[1]) / 2) for a in days[t * 5:t * 5 + 5] if a]
        if len(seen) < 2:
            continue
        mean = sum(seen) / len(seen)
        xx, yy = col_x(t * 5 + 2) + cell / 2, cy_of(mean)
        if year == YEAR:
            d.ellipse([xx - 6, yy - 6, xx + 6, yy + 6], fill=rgb("#141618"))
            d.ellipse([xx - 4.5, yy - 4.5, xx + 4.5, yy + 4.5], fill=GOLD)
        else:
            d.ellipse([xx - 4, yy - 4, xx + 4, yy + 4], fill=alpha(FAINT, 0.75))
box(col_x(TODAY) + cell / 2, y + 6, 1, CLIM_H - 12, alpha(GOLD, 0.6))
y += CLIM_H + 4
lx = X0
for word, col, kind in (("the usual for the time of year", alpha(INK, 0.6), "line"), ("this year, every five days", GOLD, "dot"), ("the years before", alpha(FAINT, 0.8), "dot"),
                        ("the usual growing season", alpha(GROW, 0.5), "box")):
    if kind == "line":
        box(lx, y + 7, 14, 2, col)
    elif kind == "dot":
        d.ellipse([lx + 3, y + 4, lx + 11, y + 12], fill=col)
    else:
        box(lx + 1, y + 5, 12, 6, col)
    text(lx + 18, y + 1, word, TINY, FAINT)
    lx += d.textlength(word, font=TINY) + 30
y += 36

# ---------------------------------------------------------------- The seasons

y += fold_title(X0, y, CW, "The seasons", "Chronicle")
seasons = {
    5503: [("Spring", 13.1, 2.1, 1.0, 6, 0, 12, None, "so far, 15 days"), ("Summer", 21.6, 1.2, 0.9, 7, 0, 9, None, "so far, 9 days")],
    5502: [("Spring", 10.4, 0.6, 1.2, 4, 0, 6, None, "15 days recorded"), ("Summer", 22.4, 1.1, -0.3, 3, 0, 10, None, "15 days recorded"),
           ("Fall", 13.8, 1.0, 3.8, 5, 0, 4, None, "15 days recorded"), ("Winter", -0.2, 2.6, 6.1, 1, 6, 0, None, "15 days recorded")],
}
cols = 4
cw = (CW - 3 * 8) / cols
for year, items in seasons.items():
    text(X0, y + 2, "Year %d" % year, SMALL, HEAD)
    if year == 5502:
        pill(X0 + 70, y + 2, "first snow on 3 Decembary", SNOW, "WxSnow")
    y += 26
    for i, (name, mean, vs_u, vs_b, wet, snw, storm, named, right) in enumerate(items):
        rx = X0 + (i % cols) * (cw + 8)
        now = year == YEAR and i == len(items) - 1
        card(rx, y, cw, 112)
        if now:
            rbox(rx + 3, y + 6, 3, 100, GOLD, None, 2)
        xx = rx + 10
        text(xx, y + 8, name, SMALL, HEAD)
        pill(xx + d.textlength(name, font=SMALL) + 8, y + 7, right, FAINT)
        box(xx, y + 33, 12, 12, temp_color(mean))
        text(xx + 18, y + 33, "%s on average" % T(mean), TINY, INK)
        text(rx + cw - 10, y + 33, "%s to %s" % (T(mean - 9), T(mean + 9)), TINY, FAINT, "ra")
        lw2, vw = min(110, (cw - 20) * 0.42), 44
        barw = cw - 20 - lw2 - vw - 8
        for k, (lab, v) in enumerate((("against the usual", vs_u), ("against last year", vs_b))):
            by2 = y + 52 + k * 18
            text(xx, by2, lab, TINY, FAINT)
            b0 = xx + lw2
            box(b0, by2 + 4, barw, 8, METER_BACK)
            midx = b0 + barw / 2
            f = max(-1, min(1, v / 6)) * barw / 2
            if f > 0:
                box(midx, by2 + 5, f, 6, WARM_ARM)
            else:
                box(midx + f, by2 + 5, -f, 6, COLD_ARM)
            box(midx, by2 + 2, 1, 12, alpha(INK, 0.5))
            text(rx + cw - 10, by2, signed(v), TINY, INK, "ra")
        fx = xx
        for ic, col, s in (("WxDrop", RAIN, str(wet)), ("WxSnow", SNOW, str(snw)), ("WxStorm", STORM, "%d h" % storm)):
            icon(ic, fx, y + 91, 14, col)
            text(fx + 17, y + 91, s, TINY, INK)
            fx += 17 + d.textlength(s, font=TINY) + 12
    y += 112 + 12

# ---------------------------------------------------------------- Records

y += fold_title(X0, y, CW, "Records", "TrendUp")
tiles = [("WxCold", temp_color(-21), T(-21), "the coldest it has been", "on 9 Decembary 5501"), ("WxHot", temp_color(34), T(34), "the hottest it has been", "on 4 Jugust 5502"),
         ("WxDrop", RAIN, "6 days", "the longest rain", "on 12 Septober 5502"), ("WxNoRain", SUN, "14 days", "the longest dry spell", "set before its day was kept")]
tw = (CW - 3 * 8) / 4
for i, (ic, col, val, lab, when) in enumerate(tiles):
    rx = X0 + i * (tw + 8)
    card(rx, y, tw, 76)
    icon(ic, rx + 10, y + 12, 30, col)
    text(rx + 48, y + 6, val, BIG, INK)
    text(rx + 48, y + 38, lab, TINY, FAINT)
    text(rx + 48, y + 54, when, TINY, DIM)
y += 84
text(X0, y + 2, "Kept since 23 Aprimay 5500.", TINY, FAINT)
y += 34

# ---------------------------------------------------------------- Disasters

y += fold_title(X0, y, CW, "Disasters", "Warning")
marks = {5501: [("WxHail", 41)], 5502: [("WxQuake", 12), ("WxFlash", 33)], 5503: [("WxQuake", 30)]}
for q in range(4):
    text(col_x(q * 15), y, "%s, %s" % (QUADS[q], SEASONS[q]), TINY, FAINT)
y += 16
for year in (5501, 5502, 5503):
    text(X0 + LABEL_W - 6, y + 12, str(year), TINY, FAINT, "rm")
    box(X0 + LABEL_W, y + 12, 60 * cell + 0.9 * cell, 1, alpha(INK, 0.15))
    for q in range(1, 4):
        box(col_x(q * 15) - cell * 0.15, y + 6, 1, 12, alpha(INK, 0.2))
    for ic, doy in marks[year]:
        cxx = col_x(doy) + cell / 2
        box(cxx - 8, y + 4, 16, 16, PANEL)
        icon(ic, cxx - 9, y + 3, 18, SOON)
    if year == 5501:
        pill(X0 + LABEL_W + 60 * cell + 0.9 * cell - 30, y + 3, "+1", FAINT)
    y += 26
y += 6
for ic, head, total, after, parties in (
        ("WxQuake", "Earthquakes", "2 in the last 3 years",
         "Afterwards the builders go round the roofs and walls: they mend and rebuild what was damaged, patch the roofs, clean up and carry things back.",
         "A work party set to it 2 times in these years. The last was led by Hector, on 30 Aprimay 5503."),
        ("WxFlash", "Flashstorms", "1 in the last 3 years",
         "Once its fires are out, the growers mark the burnt trees in and near the home area for cutting, clear them and the ash, and sow the fields again where the season allows.",
         "A work party set to it once in these years.")):
    card(X0, y, CW, 62)
    icon(ic, X0 + 10, y + 5, 20, SOON)
    text(X0 + 38, y + 5, head, SMALL, HEAD)
    pill(X0 + 38 + d.textlength(head, font=SMALL) + 10, y + 5, total, FAINT)
    text(X0 + 38, y + 27, after, TINY, INK, w=CW - 60)
    text(X0 + 38, y + 43, parties, TINY, FAINT, w=CW - 60)
    y += 66
y += 12

# ---------------------------------------------------------------- The climate over the years

y += fold_title(X0, y, CW, "The climate over the years", "LensLand")
for line_ in ("The last 3 winters were colder than the land's usual, by about 2 °C on average.",
              "The land's record has 3 years so far. It takes four to tell whether the climate is changing."):
    d.ellipse([X0 + 2, y + 7, X0 + 6, y + 11], fill=DIM)
    text(X0 + 12, y + 1, line_, SMALL, INK)
    y += 20
y += 6
years_c = [(5500, -0.8, 0.6, 0.62), (5501, -3.1, -0.4, 0.55), (5502, -1.9, 1.2, 0.66)]
sw = (CW - 24) / 3
for k, title in enumerate(("Winters against the land's usual", "Summers against the land's usual", "Days warm enough for crops")):
    rx = X0 + k * (sw + 12)
    text(rx, y, title, TINY, HEAD)
    py_ = y + 18
    box(rx, py_, sw, 64, alpha(INK, 0.03))
    zero = py_ + 64 if k == 2 else py_ + 32
    box(rx, zero, sw, 1, alpha(INK, 0.4))
    stp = sw / len(years_c)
    bw2 = max(2, min(14, stp - 2))
    for i, (yr, wi, su, gr) in enumerate(years_c):
        cxx = rx + stp * (i + 0.5)
        if k == 2:
            h = gr * 64
            box(cxx - bw2 / 2, py_ + 64 - h, bw2, h, GROW)
        else:
            v = wi if k == 0 else su
            h = max(-1, min(1, v / 4)) * 32
            if h > 0:
                box(cxx - bw2 / 2, zero - h, bw2, h, WARM_ARM)
            else:
                box(cxx - bw2 / 2, zero, bw2, -h, COLD_ARM)
    if k < 2:
        text(rx + sw - 2, py_ - 1, "+4 °C", TINY, DIM, "ra")
        text(rx + sw - 2, py_ + 64, "-4 °C", TINY, DIM, "rd")
    text(rx, py_ + 66, "5500", TINY, FAINT)
    text(rx + sw, py_ + 66, "5502", TINY, FAINT, "ra")
y += 110

# ---------------------------------------------------------------- Day by day (folded at first)

d.polygon([(X0 + 3, y + 7), (X0 + 9, y + 11), (X0 + 3, y + 15)], fill=FAINT)
icon("Chronicle", X0 + 16, y + 3, 16, HEAD)
text(X0 + 38, y + 3, "Day by day", SMALL, HEAD)
box(X0, y + 24, CW, 1, alpha(EDGE, 0.8))
y += 40

final = img.crop((0, 0, WIDTH, int(y) + 12))
ImageDraw.Draw(final).rectangle([0, 0, WIDTH - 1, int(y) + 11], outline=EDGE)
final.save(OUT, optimize=True)
print("wrote %s (%d by %d): a design preview of the Weather tab, not the game's own rendering" % (os.path.relpath(OUT, ROOT), WIDTH, int(y) + 12))
