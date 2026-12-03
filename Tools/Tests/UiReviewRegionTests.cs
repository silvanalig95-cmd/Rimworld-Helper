using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The region window's review for looks (the player's rule since 3 December 2026, "Looks matter": the game's own pictures
/// beside what they name; docs/ui-review/region.md, UI/UiKitRegion.cs, its pure rules UI/UiKitRegionMath.cs): a world
/// event's changes as chips with the game's picture of what they name and their signed amount; Here and away's people by
/// their faces and each caravan by the game's caravan icon with its people as a band of faces, the town it heads for by its
/// chip; the web of who stands with whom by each people's icon in its colour; World history's lines with the people they
/// are about; the weather's chips with the colony's crop, panels and turbines; the Towns tab's head by their face and its
/// lines made once a second; the Map's Stance list with the faces of a town's people known by name. Each with the kit's
/// own look where the game has no picture, nothing new saved, no address or Almanac keyword moved, the Gods' book as it was.
/// </summary>
public static class UiReviewRegionTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the region window's looks: " + what);
        }

        // ================= A change's words cut into its amount and what it is =================

        C(UiKitRegionMath.SplitChange("+100 wood", out var a, out var r) && a == "+100" && r == "wood", "\"+100 wood\" is +100 and wood");
        C(UiKitRegionMath.SplitChange("-40 silver", out a, out r) && a == "-40" && r == "silver", "\"-40 silver\" is -40 and silver");
        C(UiKitRegionMath.SplitChange("−4 goodwill with the Lanterns", out a, out r) && a == "−4" && r == "goodwill with the Lanterns",
            "a minus sign as the game writes it, and the people's name kept whole");
        C(UiKitRegionMath.SplitChange("+1,200 silver", out a, out r) && a == "+1,200" && r == "silver"
          && UiKitRegionMath.SplitChange("+2.5 fortune at Ashford", out a, out r) && a == "+2.5" && r == "fortune at Ashford",
            "an amount with a thousands comma or a decimal point");
        C(UiKitRegionMath.SplitChange("  +3 herbal medicine ", out a, out r) && a == "+3" && r == "herbal medicine", "spaces round the words left out, a name of two words kept");
        C(!UiKitRegionMath.SplitChange("wood", out a, out r) && a == null && r == null, "words with no amount are no change (the kit's pill draws them)");
        C(!UiKitRegionMath.SplitChange("+100", out _, out _) && !UiKitRegionMath.SplitChange("+100 ", out _, out _), "an amount with nothing after it is no change");
        C(!UiKitRegionMath.SplitChange("+ 100 wood", out _, out _) && !UiKitRegionMath.SplitChange("100 wood", out _, out _), "no sign, or a sign apart from its number, is no change");
        C(!UiKitRegionMath.SplitChange("+100wood", out _, out _) && !UiKitRegionMath.SplitChange("+5. wood", out _, out _), "a number run into a word, or a point with no digit after it, is no change");
        C(!UiKitRegionMath.SplitChange(null, out _, out _) && !UiKitRegionMath.SplitChange("", out _, out _), "no words, no change");

        // ================= The people or town a change names =================

        var peoples = new List<string> { "Iron", "the Iron League", "Ash" };
        C(UiKitRegionMath.LongestNamed("+1 goodwill with the Iron League", peoples) == 1, "the longest name that stands in the words (the Iron League, not Iron)");
        C(UiKitRegionMath.LongestNamed("+6 prosperity at Ashford", peoples) == -1, "a name inside a longer word is not named (Ash in Ashford)");
        C(UiKitRegionMath.LongestNamed("-2 goodwill with Ash", peoples) == 2 && UiKitRegionMath.LongestNamed("Ash, then Iron", peoples) == 0,
            "a name at the end of the words, or before a comma, is named; the longer of two");
        C(UiKitRegionMath.LongestNamed("+1 goodwill with iron", peoples) == -1, "names compared as they are written");
        C(UiKitRegionMath.LongestNamed("", peoples) == -1 && UiKitRegionMath.LongestNamed("Iron", null) == -1
          && UiKitRegionMath.LongestNamed("Iron", new List<string> { null, "" }) == -1, "no words or no names, none named");
        C(UiKitRegionMath.LongestNamed("Ironwood and Iron", peoples) == 0, "a name found whole after the same letters inside a word");

        // ================= A band of faces =================

        C(UiKitRegionMath.BandFits(3, 100f, 22f, 3f, 20f, out int more) == 3 && more == 0, "three faces in room for four: all of them, none more");
        C(UiKitRegionMath.BandFits(4, 97f, 22f, 3f, 20f, out more) == 4 && more == 0, "four faces in exactly their room, with no room for a count needed");
        C(UiKitRegionMath.BandFits(10, 100f, 22f, 3f, 20f, out more) == 3 && more == 7, "ten faces in room for four: three and \"+7\"");
        C(UiKitRegionMath.BandFits(10, 20f, 22f, 3f, 20f, out more) == 0 && more == 0, "no room for one face: none, and no count");
        C(UiKitRegionMath.BandFits(5, 30f, 22f, 3f, 20f, out more) == 0 && more == 5, "room for one face but not for it and the count: the count alone");
        C(UiKitRegionMath.BandFits(0, 300f, 22f, 3f, 20f, out more) == 0 && more == 0 && UiKitRegionMath.BandFits(3, 300f, 0f, 3f, 20f, out more) == 0,
            "nobody, or no size, no faces");
        bool bandOk = true;
        for (int count = 1; count <= 40; count++)
            for (float w = 0f; w <= 400f; w += 7f)
            {
                int fit = UiKitRegionMath.BandFits(count, w, 22f, 3f, 24f, out int m);
                float used = fit * 22f + Math.Max(0, fit - 1) * 3f + (m > 0 ? 24f + 3f : 0f);
                if (fit < 0 || fit > count || (fit > 0 && fit + m != count) || (fit > 0 && used > w + 3.01f)) bandOk = false;
            }
        C(bandOk, "a band never wider than its room, never more faces than people, the faces and the count always the whole band");
        C(UiKitRegionMath.BandFace >= 20f && UiKitRegionMath.BandGap > 0f && UiKitRegionMath.WebIconChosen > UiKitRegionMath.WebIcon
          && UiKitRegionMath.WebIcon >= 12f && UiKitRegionMath.CacheMost >= 64, "the faces large enough to tell, the chosen people's mark larger, the pictures kept for many labels");

        // ================= A history line's people =================

        const int Pp = 2, Tn = 3, OnePerson = 0, AMap = 1;
        C(UiKitRegionMath.LeadParty(new List<int> { Tn, OnePerson, Pp }, Pp, Tn) == 2, "a people among the parties before the town they are of");
        C(UiKitRegionMath.LeadParty(new List<int> { OnePerson, Tn, Tn }, Pp, Tn) == 1, "else the first town (its people's mark)");
        C(UiKitRegionMath.LeadParty(new List<int> { OnePerson, AMap, -1 }, Pp, Tn) == -1 && UiKitRegionMath.LeadParty(null, Pp, Tn) == -1
          && UiKitRegionMath.LeadParty(new List<int>(), Pp, Tn) == -1, "no people and no town, no mark");
        C(UiKitRegionMath.LeadParty(new List<int> { Pp, Pp }, Pp, Tn) == 0, "the first people where several took part");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string kit = Code("UI/UiKitRegion.cs"), kitMath = Code("UI/UiKitRegionMath.cs");
        string events = Code("UI/Region/WorldEventCards.cs"), hereAway = Code("UI/Region/HereAndAwayView.cs"), web = Code("UI/Region/PeoplesList.cs");
        string worldPages = Code("UI/WorldPages.cs"), weather = Code("UI/WeatherPage.cs"), people = Code("UI/Region/PeoplePage.cs");
        string mapView = Code("UI/Region/MapView.cs"), lens = Code("UI/Region/LensModel.cs"), gods = Code("Gods/GodLorePage.cs");

        // The kit: the game's own pictures, found once, drawn only when painted, with the kit's pill where none is known.
        C(kit.Contains("Widgets.CanDrawIconFor(def)") && kit.Contains("HiredUi.IconOf(def)") && kit.Contains("Widgets.DefIcon(r, p.def)"),
            "a thing by the game's own icon (any mod's thing alike), drawn by the game's own icon drawing");
        C(kit.Contains("f.def?.FactionIcon, f.Color") && kit.Contains("o.ExpandingIcon, o.ExpandingIconColor"),
            "a people by its icon in its colour, a town or a caravan by its world icon in its colour");
        C(kit.Contains("Event.current.type != EventType.Repaint") && kit.Contains("GUI.color = Color.white"), "pictures drawn only when painted, the colour put back");
        C(kit.Contains("ThingDefOf.Silver") && kit.Contains("d.IsCorpse") && kit.Contains("d.IsBlueprint") && kit.Contains("d.isUnfinishedThing")
          && kit.Contains("ThingCategory.Item") && kit.Contains("StringComparer.OrdinalIgnoreCase") && kit.Contains("if (byLabel == null)"),
            "things by their labels made once from every def, silver and the stores' things first, no corpse, blueprint or unfinished thing");
        C(kit.Contains("UiKitRegionMath.SplitChange(label") && kit.Contains("WorldEventsMath.SignOf(c.amount)") && kit.Contains("UiKitRegionMath.CacheMost")
          && kit.Contains("if (changes.TryGetValue(label, out var c)) return c;"), "a change's look found once for its words and kept, its colour by its sign");
        C(kit.Contains("Of(ThingByLabel(c.rest))") && kit.Contains("PeopleIn(c.rest)") && kit.Contains("TownIn(c.rest)")
          && kit.IndexOf("Of(ThingByLabel(c.rest))", StringComparison.Ordinal) < kit.IndexOf("PeopleIn(c.rest)", StringComparison.Ordinal)
          && kit.IndexOf("PeopleIn(c.rest)", StringComparison.Ordinal) < kit.IndexOf("TownIn(c.rest)", StringComparison.Ordinal),
            "the picture: the thing named, else the people, else the town");
        C(kit.Contains("if (c == null || !c.found) return UiKit.Pill(x, y, p.label, p.color, p.icon, p.tip, maxWidth);")
          && kit.Contains("if (!pic.Has) return UiKit.Pill(x, y, p.label, p.color, p.icon, p.tip, maxWidth);")
          && kit.Contains("return UiKit.PillWidth(p.label, p.icon, p.color);"), "a change or a pill with no picture known is the kit's own pill, measured as one");
        C(kit.Contains("UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusCard)") && kit.Contains("Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, UiKit.CardBorder, 1)")
          && kit.Contains("UiKit.DiscFill("), "the chips in the kit's own frame, the game's where the own look is off, a pill's meaning kept as its dot");
        C(kit.Contains("HiredUi.Band(x, y, pawns, size, fit)") && kit.Contains("UiKitRegionMath.BandFits(") && kit.Contains("mores[n] ??="),
            "a band as the hired work's band of faces, as many as fit, then how many more, its words made once");
        C(!kit.Contains("Translate(") && !kit.Contains("DefDatabase<ThingDef>.GetNamed") && !kit.Contains("ExposeData") && !kit.Contains("Scribe_"),
            "the kit has no words of its own and saves nothing");
        C(!kitMath.Contains("using Verse") && !kitMath.Contains("using UnityEngine") && !kitMath.Contains("using RimWorld"), "the rules are plain .NET");

        // World events: the changes with their pictures.
        C(events.Contains("UiKitRegion.ChangePills(0f, 0f, cw, m.chips, false)") && events.Contains("UiKitRegion.ChangePills(cx, my + 2f, cw, m.chips)"),
            "a step's or an ending's changes measured and drawn as the same chips");
        C(events.Contains("UiKitRegion.ChangeWidth(p)") && events.Contains("UiKitRegion.ChangePill(px,"), "the changes in a card's head as the same chips");
        C(events.Contains("UiKit.Pills(0f, 0f, main, c.whileLasts, false)") && events.Contains("UiKit.Pills(x, y + 16f, w, c.whileLasts)"),
            "what holds while it lasts kept as the kit's pills");
        C(!events.Contains(".Translate(") && !events.Contains("new List<"), "the cards still make no words and no lists while drawn");

        // Here and away: faces, caravans by the game's icon, a band, the town by its chip.
        C(hereAway.Contains("UiKit.Portrait(face, p, UiKit.WithAlpha(r.color, 0.9f), p.Dead ? 0.45f : 1f)") && hereAway.Contains("Previews.Hover(thing, face)")
          && hereAway.Contains("Cards.Open(thing)"), "a person here or away by their portrait ringed in their row's colour, a preview and their card");
        C(hereAway.Contains("FacesSection(y, w, DipWords.P(\"CC_Dip_Here_Title\"), here, DipWords.P(\"CC_Dip_Here_None\"), \"here\")")
          && hereAway.Contains("foreach (var r in awayOthers) y += FaceRow(8f, y, w - 8f, r);"), "who is here and who is away, each by their face");
        C(hereAway.Contains("pic = UiKitRegion.Of(c)") && hereAway.Contains("UiKit.Icon(pic, Icons.Trader, UiKit.Gold)"),
            "a caravan by the game's own caravan icon, the kit's glyph where it has none");
        C(hereAway.Contains("UiKitRegion.Band(x, r.y + 30f,") && hereAway.Contains("a.band.AddRange(") && hereAway.Contains("p.RaceProps.Humanlike"),
            "a caravan's people as a band of faces");
        C(hereAway.Contains("if (!(r?.link is Caravan c && shownCaravans.Any(a => a.c == c)))"), "a caravan's people not listed again one line each");
        C(hereAway.Contains("int count = away.Count;"), "the heading still counts the people away, each once (not the rows)");
        C(hereAway.Contains("UiKit.ThingChip(cx, r.y + 5f, a.toThing, a.toName, null, a.to.Faction, null,") && hereAway.Contains("Words.OnTheMove")
          && hereAway.Contains("Words.Resting"), "on the move or resting as a pill, the town it heads for as a chip with its people's icon");
        C(hereAway.Contains("Cards.ShowOnMap(a.c)") && hereAway.Contains("Drawer.Open(RimfolkWindow.World, a.thing, true)"), "\"Show\" on the region map, a click its card");
        C(hereAway.Contains("sortedView == ColonyView.Version") && hereAway.Contains("to ??= \"CC_UiRegion_HeadingTo\".Translate()")
          && hereAway.Contains("onTheMove ??= "), "sorted only when something changed, its words made once");

        // The web of who stands with whom.
        C(web.Contains("var pic = UiKitRegion.Of(order[i].f)") && web.Contains("if (n.pic.Has) UiKitRegion.Draw(dot, n.pic);"),
            "each people in the web by its icon in its colour, found when the web is laid out");
        C(web.Contains("UiKitRegionMath.WebIcon") && web.Contains("UiKitRegionMath.WebIconChosen"), "the chosen people's mark larger");

        // World history: the people a line is about.
        C(worldPages.Contains("row.people = UiKitRegion.Of(f)") && worldPages.Contains("UiKitRegion.Draw(pr, r.people)")
          && worldPages.Contains("UiKitRegionMath.LeadParty(partyKinds, (int)RefKind.People, (int)RefKind.Town)"), "a history line with its people's icon in its colour");
        C(worldPages.Contains("private static Faction PeopleOf(HistoryEntry e)") && worldPages.Contains("return f == null || f.IsPlayer || f.Hidden ? null : f;"), "never the colony's own people's mark, nor a hidden people's");

        // Weather: the chips that name the colony's things.
        C(weather.Contains("UiKitRegion.PicturePills(0f, 0f, inner, m.chips, m.chipPictures, false)") && weather.Contains("UiKitRegion.PicturePills(x, cy, inner, m.chips, m.chipPictures)"),
            "the weather's chips measured and drawn with their pictures");
        C(weather.Contains("m.chipPictures.Add(PictureOf(fx, crop, solarDef, windDef))") && weather.Contains("return UiKitRegion.Of(crop);")
          && weather.Contains("return UiKitRegion.Of(solarDef);") && weather.Contains("return UiKitRegion.Of(windDef);") && weather.Contains("return UiKitRegion.None;"),
            "the crop's, the panels' and the turbines' own pictures, none for the rest");
        C(weather.Contains("CompPowerPlantSolar") && weather.Contains("CompPowerPlantWind"), "the panels and turbines found by the game's own parts, any mod's alike");

        // The Towns tab: its head by their face, its lines made once a second.
        C(people.Contains("townLines.Clear();") && people.Contains("townLines[row.s.ID] = new TownLine") && people.Contains("PostWords.ReachLines(home, row.s)"),
            "a town's lines made once a second with its news");
        C(people.Contains("UiKit.Portrait(face, tl.head, tl.ring)") && people.Contains("NotableBook.RegardColor(NotableBook.Opinion(head))"),
            "its head by their face, ringed by how they regard the colony");
        C(people.Contains("LetterRoutes.SpeaksFor(t.s)") && !people.Contains("PostWords.ReachLines(home, t.s)"), "who speaks for it on hover, the reach no longer worked out each frame");

        // The Map's Stance list: a town's people known by name with their faces.
        C(lens.Contains("(r.faces ??= new List<Pawn>()).Add(n.pawn)") && lens.Contains("NotableBook.RegardColor(NotableBook.Opinion(n))"),
            "a town's people known by name kept with the row, ringed by how they regard the colony");
        C(mapView.Contains("UiKit.Portrait(new Rect(lx, r.y + 24f, FaceSize, FaceSize), row.faces[i], row.faceRings[i])") && mapView.Contains("x + tw * 0.4f"),
            "their faces before the line, never more than a share of it");

        // The Gods' book as it was: nothing of the kit's, nothing more shown.
        C(!gods.Contains("UiKitRegion") && !gods.Contains("Portrait("), "the Gods' book keeps its own look and shows nothing more");

        // ================= The words =================

        string keyed = Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Region.xml");
        bool hasFile = File.Exists(keyed);
        C(hasFile, "the review's words in their own file");
        if (hasFile)
        {
            var doc = XDocument.Load(keyed);
            var words = doc.Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
            C(words.TryGetValue("CC_UiRegion_HeadingTo", out var to) && to == "to", "a caravan heading \"to\" a town");
            C(words.Keys.All(k => k.StartsWith("CC_UiRegion_", StringComparison.Ordinal)), "every key of the file the review's own");
            C(words.Values.All(v => !v.Contains('—') && !v.Contains('!')), "no em dash, no exclamation mark");
            C(words.Keys.All(k => hereAway.Contains("\"" + k + "\"") || kit.Contains("\"" + k + "\"") || people.Contains("\"" + k + "\"") || weather.Contains("\"" + k + "\"")),
                "every word of the file used");
        }
        return n;
    }
}
