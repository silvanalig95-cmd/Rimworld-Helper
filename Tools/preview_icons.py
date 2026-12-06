#!/usr/bin/env python3
"""
The game's own icons for Rimfolk's design previews (Tools/*_preview.py). The player, 3 December 2026: "in your mockup, for
example the wood symbol, is this then taken from the game symbol or do you create your own one? ideally always use existing
game images when possible". In the game Rimfolk's windows draw each thing by its own icon (ThingDef.uiIcon, the game's
designators and commands); a preview made here has no game, so this fetches the same pictures from the RimWorld wiki once
and keeps them in Tools/.preview-cache (not committed). Without the network, or with PREVIEW_ICONS=0, every call returns
None and the preview draws its simple stand-in instead.

    from preview_icons import icon
    im = icon("wood", 18)          # an RGBA image 18 px square, or None

A key is one of NAMES below, or a wiki file name itself ("Wood log.png"). A stack's icon is the game's biggest pile (the
wiki's "c" picture), as the game shows it in a list.
"""
import io
import os
import urllib.parse
import urllib.request

try:
    from PIL import Image
except ImportError:  # the previews need Pillow anyway
    Image = None

CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".preview-cache")
WIKI = "https://rimworldwiki.com/wiki/Special:FilePath/"

# Rimfolk's names for the things its previews show, each with the wiki's pictures to try in order.
NAMES = {
    "silver": ["Silver c.png", "Silver.png"],
    "gold": ["Gold c.png", "Gold.png"],
    "wood": ["Wood log c.png", "Wood log.png"],
    "steel": ["Steel c.png", "Steel.png"],
    "plasteel": ["Plasteel c.png", "Plasteel.png"],
    "blocks": ["Granite blocks c.png", "Granite blocks.png"],
    "marble": ["Marble blocks c.png", "Marble blocks.png"],
    "components": ["Component.png"],
    "advanced components": ["Advanced component.png"],
    "uranium": ["Uranium c.png", "Uranium.png"],
    "jade": ["Jade c.png", "Jade.png"],
    "cloth": ["Cloth c.png", "Cloth b.png"],
    "leather": ["Muffalo leather c.png", "Muffalo leather.png"],
    "wool": ["Wool c.png", "Wool.png"],
    "hyperweave": ["Hyperweave c.png", "Hyperweave.png"],
    "medicine": ["Medicine industrial c.png", "Medicine industrial a.png"],
    "herbal medicine": ["Herbal medicine c.png", "Herbal medicine.png"],
    "glitterworld medicine": ["Glitterworld medicine c.png", "Glitterworld medicine.png"],
    "simple meal": ["Simple meal c.png", "Simple meal a.png"],
    "fine meal": ["Fine meal c.png", "Fine meal a.png"],
    "lavish meal": ["Lavish meal c.png", "Lavish meal a.png"],
    "survival meal": ["Packaged survival meal c.png", "Packaged survival meal a.png"],
    "pemmican": ["Pemmican c.png", "Pemmican.png"],
    "corn": ["Corn c.png", "Corn.png"],
    "rice": ["Rice c.png", "Rice.png"],
    "potatoes": ["Potatoes c.png", "Potatoes.png"],
    "berries": ["Berries c.png", "Berries.png"],
    "milk": ["Milk c.png", "Milk.png"],
    "beer": ["Beer c.png", "Beer.png"],
    "hops": ["Hops c.png", "Hops.png"],
    "smokeleaf": ["Smokeleaf joint c.png", "Smokeleaf joint.png"],
    "psychite tea": ["Psychite tea.png"],
    "chemfuel": ["Chemfuel c.png", "Chemfuel.png"],
    "kibble": ["Kibble c.png", "Kibble.png"],
    "textbook": ["Textbook.png"],
    "wall": ["Wall.png"],
    "campfire": ["Campfire.png"],
    "bed": ["Bed.png"],
    "longsword": ["Longsword.png"],
    "spear": ["Spear.png"],
    "mace": ["Mace.png"],
    "club": ["Club.png"],
    "knife": ["Knife.png"],
    "gladius": ["Gladius.png"],
    "revolver": ["Revolver.png"],
    "bolt-action rifle": ["Bolt-action rifle.png"],
    "assault rifle": ["Assault rifle.png"],
    "parka": ["Parka.png"],
    "duster": ["Duster.png"],
    "tribalwear": ["Tribalwear.png"],
    "flak vest": ["Flak vest.png"],
    "cowboy hat": ["Cowboy hat.png"],
    "tuque": ["Tuque.png"],
    "husky": ["Husky.png"],
    "elephant": ["Elephant.png"],
    "thrumbo": ["Thrumbo.png"],
    "muffalo": ["Muffalo east.png"],
    "healroot": ["Healroot.png"],
    "short bow": ["ShortBow.png", "Short bow.png"],  # the texture first: the wiki's "Short bow.png" is a screenshot
    "great bow": ["GreatBow.png", "Great bow.png"],
    "small sculpture": ["Small sculpture.png"],
    "large sculpture": ["Large sculpture.png"],
    # Buildings, furniture and floors (the planning window and the building windows' preview).
    "passive cooler": ["Passive cooler.png"],
    "dining chair": ["Dining chair south.png"],
    "hospital bed": ["Hospital bed.png"],
    "shelf": ["Shelf south.png"],
    "stool": ["Stool.png"],
    "door": ["Door.png"],
    "standing lamp": ["Standing lamp.png"],
    "torch lamp": ["Torch lamp.png"],
    "heater": ["Heater.png"],
    "armchair": ["Armchair.png"],
    "end table": ["End table.png"],
    "plant pot": ["Plant pot.png"],
    "bedroll": ["Bedroll.png"],
    "double bed": ["Double bed.png"],
    "electric smelter": ["Electric smelter.png"],
    "fueled smithy": ["Fueled smithy.png"],
    "drug lab": ["Drug lab.png"],
    "flagstone": ["Flagstone.png"],
    "steel tile": ["Steel tile.png"],
    # The game's designators, as the Colony Manager's jobs are drawn.
    "hunt": ["Hunt.png"],
    "mine": ["Mine.png"],
    "tame": ["Tame.png"],
    "cut plants": ["CutPlants.png"],
    "harvest": ["HarvestPlants.png"],
    "chop wood": ["ChopWood.png"],
    # Defences and threats (the Defense window's preview): the base game's own, as the Defenses page falls back to them.
    "sandbags": ["Sandbags_MenuIcon.png", "Sandbags.png"],
    "barricade": ["Barricade.png"],
    "granite wall": ["Wall_granite.png", "Wall.png"],
    "mini-turret": ["Turret_mini.png"],
    "autocannon": ["Turret_autocannon.png"],
    "mortar": ["Turret_mortar.png"],
    "spike trap": ["Trap_spike_armed.png"],
    "transport pod": ["TransportPod.png"],
    "wastepack": ["Wastepack c.png"],
    "recurve bow": ["RecurveBow.png"],
    # The mechanoids' own sign (their faction's cog), the insects' hive, the pirates' skull (their faction's icon).
    "mechanoids": ["Mechanoid hive.png"],
    "insects": ["Hive.png"],
    "pirates": ["Pirate.png"],
    # The expansions' own icons (ExpansionDef.iconPath), as the main menu and the Almanac's parts about them show them.
    "royalty": ["RoyaltyIcon.png"],
    "ideology": ["IdeologyIcon.png"],
    "biotech": ["BiotechIcon.png"],
    "anomaly": ["AnomalyIcon.png"],
    "odyssey": ["OdysseyIcon.png"],
    "grave": ["Grave full south.png", "GraveEmpty.png"],
    "horseshoes pin": ["Horseshoes pin.png"],
    "simple research bench": ["Research bench simple south.png"],
    "cooler": ["Cooler south.png"],
    "growing zone": ["ZoneCreate Growing.png"],
    "form caravan": ["Form Caravan.png"],
    # The dialogs' review (docs/ui-review/dialogs.md): the growing zone's designator for a colony's fields, an animal, and
    # the clothes a role asks for.
    "alpaca": ["Alpaca east.png"],
    "cat": ["Cat east.png"],
    "robe": ["Robe.png"],
    "crown": ["Crown.png"],
    "coronet": ["Coronet.png"],
    "cape": ["Cape.png"],
    "hood": ["Hood.png"],
    # The on-screen panels, the inspect tabs and the settings (docs/ui-review/hud-tabs.md): the colonist bar's own marks
    # (UI/Icons/ColonistBar), the draft command, the haul designator and the Health tab's drop of blood.
    "colonist bar idle": ["Colonist bar idle.png"],
    "colonist bar break": ["Colonist bar non aggro mental state.png"],
    "colonist bar break aggro": ["Colonist bar aggro mental state.png"],
    "colonist bar medical rest": ["Colonist bar medical rest.png"],
    "draft": ["Button - Draft.png"],
    "haul": ["Haul.png"],
    "bleeding": ["Bleeding icon.png"],
    # Old camps' sites (docs/camp-sites-preview.png): the workshops and pieces a site grows, as the game draws them (white
    # where the game tints them by their stuff), and two peoples' faction icons (white, tinted by the people's colour).
    "brewery": ["Table brewery south.png"],
    "butcher table": ["Table butcher south.png", "TableButcher.png"],
    "fueled smithy south": ["Table smithing fueled south.png", "Fueled smithy.png"],
    "hand tailor bench": ["Table tailor hand south.png", "TableTailor.png"],
    "stonecutter table": ["Table stonecutter south.png", "StonecuttersTable.png"],
    "art bench": ["Table sculpting south.png", "TableSculpting.png"],
    "fueled stove": ["Table stove fueled south.png"],
    "small shelf": ["ShelfSmall south.png"],
    "small altar": ["Small altar.png"],
    "fence": ["Fence.png"],
    "column": ["Column.png"],
    "gentle tribe": ["GentleTribe.png"],
    "outlanders": ["Civil outlander.png"],
}

_memo = {}


def _enabled():
    return Image is not None and os.environ.get("PREVIEW_ICONS", "1") != "0"


def _fetch(file_name):
    """The wiki's picture by its file name, from the cache or fetched once; None when it can't be had."""
    safe = file_name.replace("/", "_").replace(" ", "_")
    path = os.path.join(CACHE, safe)
    miss = path + ".missing"
    if os.path.exists(path):
        return path
    if os.path.exists(miss):
        return None
    try:
        os.makedirs(CACHE, exist_ok=True)
        url = WIKI + urllib.parse.quote(file_name.replace(" ", "_"))
        req = urllib.request.Request(url, headers={"User-Agent": "rimfolk-preview-icons/1.0"})
        with urllib.request.urlopen(req, timeout=20) as r:
            data = r.read()
        Image.open(io.BytesIO(data)).verify()
        with open(path, "wb") as f:
            f.write(data)
        return path
    except Exception as e:  # a missing picture is remembered; a network fault is not, so the next run tries again
        if "404" in str(e):
            try:
                open(miss, "w").close()
            except OSError:
                pass
        return None


def icon(key, size=16):
    """The game's icon for a key, fitted into a square of the given size (kept in proportion), or None."""
    if not _enabled():
        return None
    memo = (key, size)
    if memo in _memo:
        return _memo[memo]
    names = NAMES.get(key.lower(), [key])
    out = None
    for name in names:
        path = _fetch(name)
        if path is None:
            continue
        try:
            im = Image.open(path).convert("RGBA")
            bbox = im.getbbox()
            if bbox:
                im = im.crop(bbox)
            im.thumbnail((size, size), Image.LANCZOS)
            sq = Image.new("RGBA", (size, size), (0, 0, 0, 0))
            sq.paste(im, ((size - im.width) // 2, (size - im.height) // 2), im)
            out = sq
            break
        except Exception:
            continue
    _memo[memo] = out
    return out


def paste(img, key, x, y, size=16):
    """Pastes the game's icon for a key onto a Pillow image at (x, y); True when it did, False to draw a stand-in."""
    im = icon(key, size)
    if im is None:
        return False
    img.alpha_composite(im, (int(x), int(y))) if img.mode == "RGBA" else img.paste(im, (int(x), int(y)), im)
    return True


if __name__ == "__main__":
    got = [k for k in NAMES if icon(k, 32) is not None]
    print("%d of %d icons: %s" % (len(got), len(NAMES), ", ".join(sorted(set(NAMES) - set(got))) or "all there"))
