#!/usr/bin/env python3
"""
A preview of a camp's working day (Source/ColonyCouncil/Camps/CampWorkdayMath.cs, CampWorkday.cs, CampMake.cs), drawn
with Pillow: an ordinary camp's second day, before and after, one row for each of its people in quarter hours from six in
the morning, coloured by what they are at (the camp's work, chores and keeping the camp, cooking, their beasts, mending,
leisure, meals, sleep and the night's watch, children's play), with each grown-up's share of their working hours at real
work beside the row; under it the hours of work the camp has on each day of its stay, before and after, and what a day of
the stay gives (meals, things made, wood, milk, the garden's harvest).

The numbers are the tests' own (Tools/Tests/CampWorkdayTests.cs): the ordinary camp's stay worked through by the game's
rules, and its days simulated with each camper deciding for themselves (NpcRhythmTests.Camp). Run the tests with
RIMFOLK_WORKDAY_SAMPLE=1 and paste the sample's lines into SAMPLE below when the rules change. The palette is read from
UI/SkinMath.cs. It is not the game's own rendering: what the game would show by its icons is drawn as plain swatches.

    python3 Tools/camp_workday_preview.py       # writes docs/camp-workday-preview.png

Needs Pillow.
"""
import os
import re

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "camp-workday-preview.png")

SAMPLE = """
Ordinary camp, real work share median before 0.43 after 0.60; labour before 0.13 after 0.33
Hours a day (stay days 0-6), before: 7.6 6.3 7.6 5.1 2.8 1.5 2.8; after: 19.3 21.5 21.6 17.9 16.1 12.9 10.8
  day 0: trees 1 (share 5), plants 3 (share 3), made 5, meals 16, milk 12, harvest 0, wood 71, cloth 350
  day 1: trees 4 (share 5), plants 2 (share 2), made 5, meals 16, milk 0, harvest 0, wood 67, cloth 200
  day 2: trees 4 (share 5), plants 2 (share 2), made 5, meals 16, milk 12, harvest 0, wood 63, cloth 50
  day 3: trees 4 (share 6), plants 2 (share 2), made 3, meals 16, milk 0, harvest 0, wood 59, cloth 0
  day 4: trees 4 (share 6), plants 2 (share 2), made 2, meals 16, milk 12, harvest 0, wood 55, cloth 0
  day 5: trees 4 (share 7), plants 2 (share 2), made 1, meals 16, milk 0, harvest 0, wood 96, cloth 0
  day 6: trees 3 (share 9), plants 2 (share 2), made 0, meals 16, milk 12, harvest 72, wood 157, cloth 0
before Aldo (cook): 11,11,11,11,11,11,1,6,6,6,6,7,7,7,7,7,7,7,19,19,19,19,6,6,6,6,6,6,6,20,20,20,12,12,12,12,12,12,17,17,17,17,17,6,6,6,6,1,14,14,14,14,8,8,13,13,13,13,13,13,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,3,3,3,3,3,3,3,3,3,3
before Bea (industrious hunter): 11,11,1,1,1,7,7,7,7,7,7,7,7,7,7,9,9,9,9,9,9,9,9,9,9,6,6,6,6,6,6,6,6,6,9,9,9,9,9,9,6,6,6,1,1,1,11,11,11,11,11,11,11,11,11,11,11,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,3,3,3,3,1,1,1,3,3,3,3,3
before Cato (lazy): 2,2,2,2,2,2,2,2,1,1,9,9,9,6,6,6,6,14,14,14,14,14,14,14,4,4,4,4,4,4,4,9,9,9,9,9,9,9,9,9,9,13,13,13,13,19,19,19,19,1,1,12,12,12,12,14,14,14,19,19,19,3,3,3,3,3,3,3,3,3,3,3,3,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,2,2
before Dara (night owl): 2,2,2,2,2,2,2,2,2,2,2,2,19,19,19,19,19,2,2,2,2,1,1,1,17,17,17,17,6,6,6,6,6,6,6,17,17,17,17,17,19,19,19,19,6,6,1,1,19,19,19,19,19,18,18,18,18,18,18,18,14,14,14,3,3,3,3,3,3,3,3,3,3,3,3,9,9,9,9,9,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2
before Edda (kind): 2,2,2,2,2,2,2,7,7,7,7,7,7,7,7,7,12,12,12,12,1,1,6,6,6,6,6,6,17,17,17,17,17,6,6,6,6,6,6,6,6,17,17,17,17,1,1,12,12,12,12,12,12,12,18,18,18,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,3,3,3,3,3,3,3,3,3,3,3,3,2,2,2,2,2,2,2,2,2,2,2,2
before Finn (recluse): 2,2,2,2,1,1,11,11,11,11,7,7,7,7,7,7,6,6,6,6,6,6,6,6,6,1,11,11,11,11,11,11,11,11,11,6,6,6,6,6,6,6,4,4,4,4,4,4,19,19,19,19,19,6,6,6,6,6,6,6,11,11,11,11,11,11,2,2,2,2,2,2,2,3,3,3,3,1,3,3,3,3,3,3,3,3,2,2,2,2,2,2,2,2,2,2
before Gil (child): 2,2,2,2,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,15,15,15,15,15,15,15,9,9,9,1,1,1,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,11,11,11,11,11,11,11,15,15,11,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,1,2,2,2,2,11,11,11,11,11,11
before Hana (child): 1,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,15,15,15,15,21,21,21,1,1,1,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,11,11,11,11,21,21,21,21,21,21,11,11,11,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,1,2,2,2,2,11,11,11,11,1
after Aldo (cook): 11,11,11,11,1,1,6,6,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,18,18,18,18,18,18,18,4,4,4,4,4,4,4,1,1,8,8,8,11,11,11,11,11,11,18,18,18,18,18,18,18,18,18,4,4,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,3,3,3,3,3,3,3,3,3,3
after Bea (industrious hunter): 11,1,1,20,20,20,20,6,6,6,6,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,9,9,9,9,9,9,6,6,6,6,6,6,6,6,6,6,6,1,1,1,14,14,14,14,14,14,14,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,19,19,19,19,2,3,3,3,3,1,1,1,3,3,3,3,3
after Cato (lazy): 2,2,2,2,2,2,2,2,2,2,9,9,9,9,1,1,7,7,7,7,7,7,7,7,7,7,7,7,7,7,1,1,17,17,17,17,17,17,17,18,18,18,18,18,18,9,9,9,9,6,6,6,6,6,6,6,20,20,20,20,20,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,2,2,2,2,11,11,11,11
after Dara (night owl): 2,2,2,2,2,2,2,2,2,2,2,2,1,1,11,11,11,11,2,2,2,2,7,7,7,7,7,7,7,7,7,7,6,6,6,6,9,9,9,9,9,11,11,11,11,1,1,17,17,17,17,17,17,9,9,9,9,11,11,11,11,11,11,3,3,3,3,3,3,3,3,3,3,3,3,4,4,4,4,4,4,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2
after Edda (kind): 2,2,2,2,2,12,12,12,12,7,7,7,7,7,7,7,7,7,7,7,7,1,1,9,9,9,9,17,17,17,17,17,17,14,14,14,14,14,14,18,18,18,18,18,18,1,1,6,6,6,6,6,6,6,12,12,12,12,2,2,2,2,2,2,2,2,2,2,2,2,2,2,3,3,3,3,3,3,3,3,3,3,3,3,2,2,2,2,2,2,2,2,2,2,2,2
after Finn (recluse): 2,2,2,2,2,2,2,2,1,1,7,7,7,7,7,7,9,9,9,9,9,7,7,7,7,7,7,7,1,6,6,6,6,6,6,6,9,9,9,9,6,6,6,6,6,11,11,11,11,11,11,11,19,19,19,19,19,19,11,11,2,2,2,2,2,2,2,2,2,2,2,2,3,3,3,3,3,3,3,3,1,1,3,3,3,3,2,2,2,2,2,2,2,2,2,2
after Gil (child): 1,2,2,2,2,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,21,1,1,11,11,11,11,11,11,11,15,15,15,21,21,21,21,21,21,21,21,21,11,11,11,15,15,15,21,21,21,21,21,21,21,21,21,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,2,2,2,2,11,11,11,11,11,11,11,11,2
after Hana (child): 1,9,9,9,21,21,21,21,21,21,21,9,9,9,9,21,21,21,21,21,21,21,21,21,21,1,1,9,9,9,9,9,9,21,21,21,21,21,21,21,21,21,21,21,21,21,21,4,4,4,15,15,15,15,15,15,21,21,21,21,21,21,21,11,11,11,11,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,2,1,1,2,2,2,2,1,1
"""

# CampDoing (Camps/NpcRhythmMath.cs), in its order.
DOINGS = ["None", "Eat", "Sleep", "Watch", "Rest", "Build", "Chores", "Labour", "Cook", "Animals", "Market", "Fire", "Talk",
          "Game", "Stories", "Listen", "Pray", "Practise", "Mend", "Pastime", "Walk", "Play"]
REAL = {"Labour", "Chores", "Cook", "Build", "Market", "Animals", "Mend"}


def read(rel):
    return open(os.path.join(SRC, rel), encoding="utf-8").read()


skin = read("UI/SkinMath.cs")


def hexconst(name):
    m = re.search(r"\b" + name + r"\s*=\s*0x([0-9a-fA-F]{6})", skin)
    h = m.group(1)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


INK, FAINT, DIM, HEAD, GOLD = (hexconst(n) for n in ("Ink", "Faint", "Dim", "Heading", "Accent"))
GROUND, PANEL, RAISED, EDGE = (hexconst(n) for n in ("WindowGround", "Panel", "Raised", "Edge"))
ALLY, FOE, COOL, DONE, WORLD, SOON, DANGER = (hexconst(n) for n in ("Ally", "Foe", "Cool", "Done", "World", "Soon", "Danger"))

# What they are at, grouped as the preview colours it.
GROUPS = [
    ("At the camp's work", GOLD, {"Labour"}),
    ("Chores, building", (176, 128, 84, 255), {"Chores", "Build", "Market"}),
    ("Cooking", DANGER, {"Cook"}),
    ("Their beasts", DONE, {"Animals"}),
    ("Mending their gear", (96, 178, 170, 255), {"Mend"}),
    ("Leisure", ALLY, {"Fire", "Talk", "Game", "Stories", "Listen", "Pray", "Practise", "Pastime", "Walk", "Rest", "None"}),
    ("Meals", COOL, {"Eat"}),
    ("Sleep, the night's watch", (70, 76, 92, 255), {"Sleep", "Watch"}),
    ("Children's play", WORLD, {"Play"}),
]


def colour(doing):
    for _, c, s in GROUPS:
        if doing in s:
            return c
    return DIM


def font(size, bold=False):
    for name in (("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf"), "/usr/share/fonts/truetype/dejavu/" + ("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf")):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


F_TITLE, F_HEAD, F_TEXT, F_SMALL, F_BIG = font(26, True), font(17, True), font(14), font(12), font(22, True)


def parse():
    rows = {"before": [], "after": []}
    hours = {}
    days = []
    shares = {}
    for line in SAMPLE.strip().splitlines():
        line = line.rstrip()
        m = re.match(r"(before|after) (.+?): ([\d,]+)$", line)
        if m:
            rows[m.group(1)].append((m.group(2), [DOINGS[int(x)] for x in m.group(3).split(",")]))
            continue
        m = re.match(r"Hours a day \(stay days 0-6\), before: ([\d. ]+); after: ([\d. ]+)$", line)
        if m:
            hours["before"] = [float(x) for x in m.group(1).split()]
            hours["after"] = [float(x) for x in m.group(2).split()]
            continue
        m = re.match(r"Ordinary camp, real work share median before ([\d.]+) after ([\d.]+); labour before ([\d.]+) after ([\d.]+)", line)
        if m:
            shares = {"before": float(m.group(1)), "after": float(m.group(2)), "labour_before": float(m.group(3)), "labour_after": float(m.group(4))}
            continue
        m = re.match(r"\s*day (\d+): trees (\d+) \(share (\d+)\), plants (\d+) \(share (\d+)\), made (\d+), meals (\d+), milk (\d+), harvest (\d+), wood (-?\d+), cloth (\d+)", line)
        if m:
            days.append({k: int(v) for k, v in zip(("day", "trees", "treeShare", "plants", "plantShare", "made", "meals", "milk", "harvest", "wood", "cloth"), m.groups())})
    return rows, hours, days, shares


def working(q):
    hour = (6 + q // 4) % 24
    return 7 <= hour < 17 and hour != 12


def pill(d, x, y, text, fill, ink=INK, f=None):
    f = f or F_SMALL
    w = d.textlength(text, font=f) + 16
    d.rounded_rectangle((x, y, x + w, y + 20), radius=10, fill=fill)
    d.text((x + 8, y + 3), text, font=f, fill=ink)
    return x + w


def timeline(d, x, y, title, rows, share, labour):
    cell, rowh = 9, 26
    d.text((x, y), title, font=F_HEAD, fill=HEAD)
    pill(d, x + d.textlength(title, font=F_HEAD) + 14, y, f"{share:.0%} of working hours at real work", RAISED, GOLD)
    y += 30
    left = x + 190
    # The hours along the top, the working hours shaded.
    for q in range(96):
        if working(q):
            d.rectangle((left + q * cell, y + 18, left + q * cell + cell - 1, y + 18 + rowh * len(rows) + 2), fill=(255, 255, 255, 10))
    for h in range(0, 25, 2):
        hx = left + h * 4 * cell
        d.line((hx, y + 14, hx, y + 18), fill=DIM)
        d.text((hx - 8, y), f"{(6 + h) % 24:02d}", font=F_SMALL, fill=FAINT)
    y += 20
    for name, qs in rows:
        child = "child" in name
        d.text((x, y + 5), name, font=F_TEXT, fill=FAINT if child else INK)
        for q, doing in enumerate(qs[:96]):
            d.rectangle((left + q * cell, y + 2, left + q * cell + cell - 1, y + rowh - 6), fill=colour(doing))
        if not child:
            work = [q for q in range(96) if working(q)]
            s = sum(1 for q in work if qs[q] in REAL) / len(work)
            bx = left + 96 * cell + 14
            d.rounded_rectangle((bx, y + 6, bx + 120, y + 16), radius=5, fill=RAISED)
            d.rounded_rectangle((bx, y + 6, bx + max(10, int(120 * s)), y + 16), radius=5, fill=GOLD if s >= 0.5 else COOL)
            d.text((bx + 128, y + 3), f"{s:.0%}", font=F_SMALL, fill=INK)
        y += rowh
    return y


def main():
    rows, hours, days, shares = parse()
    if not rows["after"]:
        raise SystemExit("SAMPLE is empty: run the tests with RIMFOLK_WORKDAY_SAMPLE=1 and paste its lines")
    W, H = 1560, 1180
    img = Image.new("RGB", (W, H), GROUND[:3])
    d = ImageDraw.Draw(img, "RGBA")
    d.text((32, 24), "A camp's working day", font=F_TITLE, fill=HEAD)
    d.text((32, 60), "An ordinary camp: six grown-ups and two children of a gathering people, staying seven days at a wood's edge. Their second day, each quarter hour from 6 in the morning.",
           font=F_TEXT, fill=FAINT)
    # The legend.
    lx, ly = 32, 90
    for label, c, _ in GROUPS:
        d.rounded_rectangle((lx, ly + 3, lx + 14, ly + 17), radius=3, fill=c)
        d.text((lx + 20, ly + 2), label, font=F_SMALL, fill=INK)
        lx += 40 + d.textlength(label, font=F_SMALL)
    d.rectangle((32, 118, W - 32, 119), fill=EDGE)
    y = timeline(d, 32, 132, "Before", rows["before"], shares["before"], shares["labour_before"])
    y = timeline(d, 32, y + 22, "After", rows["after"], shares["after"], shares["labour_after"])
    d.text((32 + 190, y + 4), "shaded: their working hours (7 to 5, noon off)", font=F_SMALL, fill=DIM)
    y += 34
    d.rectangle((32, y, W - 32, y + 1), fill=EDGE)
    y += 14

    # The hours of work the camp has, day by day.
    d.text((32, y), "Hours of work the camp has each day", font=F_HEAD, fill=HEAD)
    cy = y + 34
    ch = 170
    base = cy + ch
    # Up to the six grown-ups' working hours, nine each.
    scale = ch / 54.0
    for i in range(len(hours["after"])):
        gx = 60 + i * 96
        b, a = hours["before"][i], hours["after"][i]
        d.rectangle((gx, base - b * scale, gx + 30, base), fill=COOL)
        d.rectangle((gx + 36, base - a * scale, gx + 66, base), fill=GOLD)
        d.text((gx, base - b * scale - 16), f"{b:.0f}", font=F_SMALL, fill=FAINT)
        d.text((gx + 36, base - a * scale - 16), f"{a:.0f}", font=F_SMALL, fill=INK)
        d.text((gx + 10, base + 6), f"day {i + 1}", font=F_SMALL, fill=FAINT)
    d.line((52, base, 60 + 7 * 96, base), fill=DIM)
    full = 6 * 9 * scale
    d.line((52, base - full, 60 + 7 * 96, base - full), fill=(255, 255, 255, 60), width=1)
    d.text((60, base - full - 16), "six grown-ups' working hours: 54", font=F_SMALL, fill=DIM)
    pill(d, 60, base + 28, "before", COOL, (23, 25, 27, 255))
    pill(d, 130, base + 28, "after", GOLD, (23, 25, 27, 255))
    d.text((210, base + 24), "Before: a few pieces of work for the whole camp.", font=F_SMALL, fill=FAINT)
    d.text((210, base + 40), "After: the land's share, the bench, the beasts, the garden, keeping the camp.", font=F_SMALL, fill=FAINT)

    # What a day gives.
    gx0 = 60 + 7 * 96 + 60
    d.text((gx0, y), "What their stay gives", font=F_HEAD, fill=HEAD)
    tot = lambda k: sum(x[k] for x in days)
    items = [
        ("Meals cooked", f"{days[0]['meals']} a day", "two for each, from their raw food or provisions", DANGER),
        ("Things made", f"{tot('made')} in the stay", "at their crafting spot, by the game's recipes", GOLD),
        ("Trees felled", f"{tot('trees')} of 150", "a fifth at most, about 25 logs each", DONE),
        ("Wild plants", f"{tot('plants')} of 30", "half at most, the same share each day", DONE),
        ("Milk", f"{days[0]['milk']} every other day", "from their own beast in milk", COOL),
        ("Garden", f"{max(x['harvest'] for x in days)} rice", "a dozen cells, sown day 1, harvested day 7", (96, 178, 170, 255)),
    ]
    iy = y + 34
    for label, big, small, c in items:
        d.rounded_rectangle((gx0, iy, W - 32, iy + 52), radius=8, fill=PANEL, outline=EDGE)
        d.rounded_rectangle((gx0 + 10, iy + 12, gx0 + 38, iy + 40), radius=6, fill=c)
        d.text((gx0 + 50, iy + 7), label, font=F_TEXT, fill=FAINT)
        d.text((gx0 + 50, iy + 26), small, font=F_SMALL, fill=DIM)
        d.text((W - 48 - d.textlength(big, font=F_HEAD), iy + 16), big, font=F_HEAD, fill=INK)
        iy += 60

    img = img.crop((0, 0, W, max(iy, base + 60) + 20))
    img.convert("RGB").save(OUT)
    print("wrote", os.path.relpath(OUT, ROOT))


if __name__ == "__main__":
    main()
