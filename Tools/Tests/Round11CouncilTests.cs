using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 11, the council's questions and the events on the map (docs/content-round-11-council.md; the player,
/// 2 December 2026: "do another large content expansion &amp; review &amp; improvement"): ten council questions and eight events,
/// in the frames there are, no decree, no god. Each a trade-off the game keeps (goods, silver, work, skills, goodwill, the
/// land, a building or a zone, a risk), never a mood alone. The rules of when the colony and its land are in the state each
/// speaks of (R11CMath); each item's defs, its frame's wiring, an effect the game keeps on every answer but the plain refusal,
/// every age's form and the lands that fit, plain words where the rule asks for them, no countdown, no god named, the words
/// the code says, nobody held sent anywhere, Quiet Wonders first where something shows.
/// </summary>
public static class Round11CouncilTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 11, the council and the events: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string Bare(string line) => Regex.Replace(line, @"^\[[^\]]*\]\s*", "");
        string keyedFile = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round11_Council.xml"));
        var mine = Regex.Matches(keyedFile, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        string council = Src("Dilemmas/DilemmaWorkers_Round11Council.cs"), events = Src("Happenings/Round11Events.cs"), math = Src("Happenings/Round11CouncilMath.cs");

        // ================= The rules (R11CMath) =================

        C(R11CMath.HourIn(22, 21, 4) && R11CMath.HourIn(3, 21, 4) && !R11CMath.HourIn(12, 21, 4) && R11CMath.HourIn(12, 9, 14) && !R11CMath.HourIn(15, 9, 14) && R11CMath.HourIn(5, -1, -1),
            "an event's hours, a window past midnight too, and any hour unset");
        C(R11CMath.Richer(1.4f, 1f) && !R11CMath.Richer(1.2f, 1f) && !R11CMath.Richer(1.4f, 1.3f) && R11CMath.Richer(1.4f, float.NaN) && !R11CMath.Richer(float.NaN, 1f),
            "rich ground: the game's rich soil over plain soil, never ground no richer than the fields already stand on");
        C(R11CMath.RichGround(false, 1, R11CMath.RichFrom) && !R11CMath.RichGround(true, 1, 40) && !R11CMath.RichGround(false, 0, 40) && !R11CMath.RichGround(false, 1, R11CMath.RichFrom - 1),
            "the rich ground: out of winter, a colony that farms, a piece big enough for a field");
        C(R11CMath.FarField > R11CMath.NearField && R11CMath.FarField <= 30 && R11CMath.RichReach <= 75f, "a far field bigger than the near one, a day's sowing, within a long walk");
        C(R11CMath.WoodenKitchen(4, 40) && !R11CMath.WoodenKitchen(3, 99) && !R11CMath.WoodenKitchen(9, 39), "wood or stone: wooden walls round the fire, and the blocks to redo them");
        C(R11CMath.GrowersIdle(true, 1, 0, 6) && !R11CMath.GrowersIdle(false, 1, 0, 6) && !R11CMath.GrowersIdle(true, 0, 0, 6) && !R11CMath.GrowersIdle(true, 1, 9, 6)
          && !R11CMath.GrowersIdle(true, 1, 0, 2), "the growers' winter: winter, a colony that farms, bare fields, a real grower");
        C(R11CMath.Cool(0, false) && R11CMath.Cool(-40, false) && R11CMath.Cool(20, false) && !R11CMath.Cool(21, false) && !R11CMath.Cool(-41, false) && !R11CMath.Cool(0, true),
            "a gift for cool neighbours: a people at peace, cool to the colony, never one at war");
        C(R11CMath.PieceGoodwill(100f) == 8 && R11CMath.PieceGoodwill(300f) == 12 && R11CMath.PieceGoodwill(5000f) == 18 && R11CMath.PieceGoodwill(0f) == 0 && R11CMath.CartFoodFrom >= 2 * R11CMath.CartFood,
            "a gift's goodwill by its worth, between its bounds; a cart of food only from stores twice its size");
        C(R11CMath.Muddy(3, 0) && R11CMath.Muddy(0, 2) && !R11CMath.Muddy(2, 1) && R11CMath.PathWanted(10, 4, 0, 30, 0) && !R11CMath.PathWanted(7, 4, 2, 99, 99)
          && !R11CMath.PathWanted(10, 0, 0, 99, 99) && !R11CMath.PathWanted(10, 4, 0, 5, 5), "the path: a way long enough, gone soft, and the stuff for it");
        C(R11CMath.RoughRooms(12) && !R11CMath.RoughRooms(11) && R11CMath.SmoothFloorsMax <= 40 && R11CMath.SmoothWallsMax <= 24, "the rough stone: enough of it in the rooms, a season's smoothing at most");
        C(R11CMath.ButcherInKitchen(true, true) && !R11CMath.ButcherInKitchen(false, true) && !R11CMath.ButcherInKitchen(true, false), "the butcher's block: in the cooking room, indoors");
        C(R11CMath.SpareArms(4) && !R11CMath.SpareArms(3) && R11CMath.ArmsGoodwill(100f) == 5 && R11CMath.ArmsGoodwill(9999f) == 15 && R11CMath.SpareGiftMax <= 6, "the spare arms: four or more; their goodwill by their worth");
        C(R11CMath.HerdInCrops(1, 10) && !R11CMath.HerdInCrops(0, 99) && !R11CMath.HerdInCrops(3, 9), "the herd in the crops: the colony's own grazers in a field with crops growing");
        C(R11CMath.SendNeeds.All(x => R11CMath.SendCount(x) > 0) && R11CMath.Short(R11CMath.NeedMedicine, 2, true, float.NaN) && !R11CMath.Short(R11CMath.NeedMedicine, 2, false, float.NaN)
          && !R11CMath.Short(R11CMath.NeedMedicine, 3, true, float.NaN) && R11CMath.Short(R11CMath.NeedFood, 99, false, 1.5f) && !R11CMath.Short(R11CMath.NeedFood, 0, true, 3f)
          && R11CMath.Short(R11CMath.NeedSteel, 20, true, float.NaN) && !R11CMath.Short(R11CMath.NeedSteel, 20, false, float.NaN) && R11CMath.RunnerPrice(100f) == 130 && R11CMath.FavourFrom > 0,
            "sent for it: short of what is needed now; their runner's price above its worth; a favour only from a warm people");

        C(R11CMath.Needs.Length == 8 && R11CMath.Needs.All(R11CMath.IsNeed) && R11CMath.Needs.Distinct().Count() == 8 && !R11CMath.IsNeed("") && !R11CMath.IsNeed("lean"), "the events' needs are a fixed list, their own");
        C(R11CMath.CarcassNear(true, 1f, true, false, 30f) && R11CMath.CarcassNear(true, 1.5f, false, false, 30f) && !R11CMath.CarcassNear(true, 0.5f, false, false, 30f)
          && !R11CMath.CarcassNear(false, 2f, true, false, 10f) && !R11CMath.CarcassNear(true, 2f, true, true, 10f) && !R11CMath.CarcassNear(true, 2f, true, false, 50f) && !R11CMath.CarcassNear(true, 0.3f, true, false, 5f),
            "the carcass: a wild animal's, big enough, fresh or a big one starting to rot, never dried out, near the colony");
        C(R11CMath.BargainNow(true, true, false) && !R11CMath.BargainNow(false, true, false) && !R11CMath.BargainNow(true, false, false) && !R11CMath.BargainNow(true, true, true)
          && R11CMath.LieChance > 0f && R11CMath.LieChance < 0.5f && R11CMath.HunchShare < 1f && R11CMath.CacheMax > R11CMath.CacheMin, "the prisoner's bargain: a prisoner of a people at war, awake, not about to join; a lie now and then");
        C(R11CMath.WildHerbs(2) && !R11CMath.WildHerbs(1) && R11CMath.BedCells == 4, "wild herbs: two ripe or more; a small bed at home");
        C(R11CMath.TimberRot(5, 20f, 3) && !R11CMath.TimberRot(4, 20f, 9) && !R11CMath.TimberRot(8, 10f, 9) && !R11CMath.TimberRot(8, 25f, 2), "rot in the timbers: a warm wet spell and wooden walls open to it");
        C(R11CMath.RotLoss(300, 300, 0.2f) == 60 && R11CMath.RotLoss(160, 300, 0.2f) == 10 && R11CMath.RotLoss(150, 300, 0.2f) == 0 && R11CMath.RotLoss(0, 300, 0.2f) == 0 && R11CMath.RotLoss(300, 0, 0.2f) == 0,
            "the rot takes a share of a wall's strength, never below half of it");
        C(R11CMath.MildWinterDay(true, 3f, 2, 11) && !R11CMath.MildWinterDay(false, 5f, 3, 11) && !R11CMath.MildWinterDay(true, 1f, 3, 11) && !R11CMath.MildWinterDay(true, 5f, 1, 11)
          && !R11CMath.MildWinterDay(true, 5f, 3, 18) && R11CMath.FrostBelow < 0f && R11CMath.MildFrom > 0f, "a mild day in winter: the snow melting after frosty nights, late morning to mid afternoon");
        C(R11CMath.HensSitting(3) && !R11CMath.HensSitting(2) && R11CMath.EggPremium > 1f, "the hens are sitting: three fertile eggs or more where they could hatch");
        C(R11CMath.StoresFull(0.9f, 10) && !R11CMath.StoresFull(0.8f, 30) && !R11CMath.StoresFull(0.95f, 9), "the stores are full: nearly every cell taken, things lying about");
        C(R11CMath.WornWeapon(0.4f) && R11CMath.WornWeapon(0.5f) && !R11CMath.WornWeapon(0.6f) && !R11CMath.WornWeapon(0f) && R11CMath.SpareSoundFrom > R11CMath.WornAtMost,
            "a weapon worn thin: half its strength or less; a spare far sounder");

        // ================= The council's questions (R11C-C1 to R11C-C10) =================

        var councilDoc = Defs("DilemmaDefs/Rimfolk_Round11_Council.xml");
        var questions = councilDoc.Elements("ColonyCouncil.DilemmaDef").ToList();
        C(questions.Count == 10 && questions.All(d => ((string)d.Element("workerClass")).StartsWith("ColonyCouncil.DilemmaWorker_R11C")), "ten council questions, each with its own worker");
        C(questions.Select(d => (string)d.Element("workerClass")).Distinct().Count() == 10 && questions.All(d => council.Contains("class " + ((string)d.Element("workerClass")).Replace("ColonyCouncil.", "") + " ")),
            "every worker named is written");
        var thoughts = new HashSet<string>(councilDoc.Elements("ThoughtDef").Select(Name));
        var moodOnly = new[] { "DilemmaEffect_Thought", "DilemmaEffect_Trust" };
        foreach (var d in questions)
        {
            var options = d.Element("options").Elements("li").ToList();
            var texts = d.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(options.Count == 3 && (string)d.Element("defaultOption") == "2", Name(d) + ": three answers, the third the default");
            C(options.Take(2).All(o => o.Element("effects").Elements("li").Any(x => !moodOnly.Contains(Cls(x)))), Name(d) + ": both other answers do something beyond a mood");
            C(options[2].Element("effects") == null || options[2].Element("effects").Elements("li").All(x => moodOnly.Contains(Cls(x))), Name(d) + ": the third is the plain refusal");
            C(d.Descendants("thought").All(t => thoughts.Contains(t.Value)), Name(d) + ": its memories are its own and defined");
            C(new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")),
                Name(d) + ": the tribal, medieval, industrial and spacer forms, and one for any colony");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")), Name(d) + ": no em dash or exclamation mark");
            C(!Regex.IsMatch(d.ToString(), @"\b(days left|hours left|in \d+ days|by nightfall)\b"), Name(d) + ": no countdown");
            C(!Regex.IsMatch(d.ToString(), @"\{GOD\}|\b(Helios|Murmur|Tamiu|Mog|Hollin|Smoulder|Bellwether|Morel|Ennu|Pip|Cirrus|Hush|Undertow|Selene|Ducat|Revel)\b"), Name(d) + ": no god named");
            C(!Regex.IsMatch(d.ToString(), @"\b(family|bloodline|house of|dynasty|heir)\b", RegexOptions.IgnoreCase), Name(d) + ": the colony is the family, no house or line");
        }
        // Moods come with answers but are never their point: small and short.
        var moods = councilDoc.Elements("ThoughtDef").ToList();
        C(moods.All(t => Math.Abs((int)t.Descendants("baseMoodEffect").First()) <= 2 && (float)t.Element("durationDays") <= 3f), "every memory of the round is small and short (2 at most, 3 days at most)");
        C(moods.Count(t => (int)t.Descendants("baseMoodEffect").First() > 0) <= 4, "few good moods (the balance pass keeps Rimfolk's good moods to their targets)");
        var landTags = questions.SelectMany(d => d.Element("texts").Elements("li")).Select(l => l.Value).Where(l => l.StartsWith("[land:")).Select(l => Regex.Match(l, @"^\[land:(\w+)").Groups[1].Value).Distinct().ToList();
        C(new[] { "jungle", "swamp", "river", "desert", "tundra", "boreal", "mountains", "hills", "forest", "grassland" }.All(landTags.Contains),
            "openings for the lands the council had least of: the jungle, the marsh, the river, the desert, the tundra, the northern forest, the hills and mountains, the forest, the grassland");

        // The answers' effects, on the map, through the game's own work.
        C(council.Contains("new Zone_Growing(map.zoneManager)") && council.Contains("SetPlantDefToGrow(crop)"), "a new field is the game's own growing zone, sown by the growers");
        C(council.Contains("GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall") && council.Contains("GenConstruct.CanPlaceBlueprintAt(ThingDefOf.Wall"), "stone walls are the game's replacing blueprint over the wooden ones");
        C(council.Contains("DesignationDefOf.SmoothFloor") && council.Contains("DesignationDefOf.SmoothWall") && council.Contains("PlaceBlueprintForReinstall"), "smoothing and moving the butcher's table are the game's own designations and reinstalling");
        C(council.Contains("Couriers.CollectThings(") && council.Contains("Couriers.Hand(") && council.Contains("WorldSituationWorker.Goodwill("), "gifts and what is sent for go by their people's couriers, with goodwill the usual way");
        C(council.Contains("R11CMath.FavourFrom") && council.Contains("FavourCost"), "a favour costs regard and is asked only of a warm people");
        C(Regex.Matches(council, @"CouncilLog\.ErrorOnce\(").Count >= 10 && Regex.Matches(events, @"CouncilLog\.ErrorOnce\(").Count >= 14, "every effect fails softly, said once");

        // ================= The events (R11C-E1 to R11C-E8) =================

        var evts = Defs("IncidentDefs/Rimfolk_Round11_Events.xml").Elements("IncidentDef").ToList();
        C(evts.Count == 8 && evts.All(e => (string)e.Element("workerClass") == "ColonyCouncil.HappeningWorker_R11C"), "eight events, each told from data with the colony's state");
        var needs = new List<string>();
        foreach (var e in evts)
        {
            var ext = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "HappeningExtension");
            var r11 = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "R11CSetting");
            needs.Add((string)r11.Element("need"));
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            var options = ext.Element("options").Elements("li").ToList();
            C(options.Count == 3 && (string)ext.Element("defaultOption") == "2" && options[2].Element("effects") == null, Name(e) + ": three answers, the plain refusal the default");
            C(options.Take(2).All(o => o.Element("effects")?.Elements("li").Any(x => !moodOnly.Contains(Cls(x))) == true), Name(e) + ": both other answers do something on the map");
            C(new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")), Name(e) + ": every age's form, and one for any colony");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Concat(options.Select(o => (string)o.Element("riskOutcome") ?? "")).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")),
                Name(e) + ": no em dash or exclamation mark");
            C(!Regex.IsMatch(e.ToString(), @"\b(days left|hours left|in \d+ days|by nightfall)\b"), Name(e) + ": no countdown");
            C(!Regex.IsMatch(e.ToString(), @"\{GOD\}|\b(Helios|Murmur|Tamiu|Mog|Hollin|Smoulder|Bellwether|Morel|Ennu|Pip|Cirrus|Hush|Undertow|Selene|Ducat|Revel)\b"), Name(e) + ": no god named");
            C(ext.Element("titles").Elements("li").Count() >= 2, Name(e) + ": two titles");
        }
        C(needs.Distinct().Count() == 8 && needs.All(R11CMath.IsNeed), "each reads its own state");
        C(evts.Any(e => e.Descendants("seasons").Any(s => s.Elements("li").Any(l => l.Value == "Winter"))), "one of the winter, the thinnest season");
        var bargain = evts.First(e => Name(e) == "Rimfolk_Evt_R11C_Bargain").Descendants("options").First().Elements("li").ToList();
        C(bargain.Take(2).All(o => (float)o.Element("riskChance") > 0f && (string)o.Element("riskReplaces") == "true" && o.Element("riskEffects") != null),
            "the bargain is a gamble: what they say may be a lie, a hunch may come to nothing, told in the letter");
        C(evts.First(e => Name(e) == "Rimfolk_Evt_R11C_MildDay").ToString().Contains("DilemmaEffect_HuntParty"), "a mild day's hunt is the game's own hunting, a hunted animal turning as in any hunt (named under the answer)");

        // The code: nobody held, Quiet Wonders first, the rot shown, the round's needs read where they are.
        C(events.Contains("OwnHappenings.Held(p)") && events.Contains("OwnHappenings.Job(p, job)") && events.Contains("OwnHappenings.GoTo(p,") && !Regex.IsMatch(events + council, @"TryTakeOrderedJob|jobs\.StartJob"),
            "every walk and carry goes through the frame's one door, never to one drafted, in a break, down or on the player's order");
        C(events.Contains("QuietWondersFx.ScatterAny(") && events.Contains("QuietWondersFx.Scatter(") && events.Contains("\"QW_WallCrumbs\"") && events.Contains("\"QW_Pollen\"") && events.Contains("\"QW_Drip\""),
            "what an event found is shown with Quiet Wonders' effects, the game's own after");
        C(Regex.Matches(events + council, @"FleckMaker\.").Count == Regex.Matches(events + council, @"== 0\)\s*FleckMaker\.").Count, "every one of the game's effects comes only when Quiet Wonders' showed nothing");
        C(events.Contains("R11CMath.RotLoss(") && events.Contains("MapMeshDirty"), "the rot takes a share of the walls' strength by the rule, shown on the map");
        C(events.Contains("GenGuest.PrisonerRelease(x)") && events.Contains("Loot.Make("), "the prisoner let go the game's way, their band's goods of the colony's age");
        C(events.Contains("\"ButcherCorpseFlesh\"") && events.Contains("\"BurnApparel\"") && events.Contains("ingredientFilter.AllowedHitPointsPercents") && events.Contains("JobDefOf.Equip"),
            "the butchering, the clear-out and the new weapon are the game's own bills, the spare the game's own equipping");
        C(events.Contains("IsMedicine == true") && events.Contains("\"Plant_Healroot\""), "any mod's wild healing herb, the game's healroot first for the bed at home");

        // ================= The words =================

        var used = Regex.Matches(council + events, "\"(CC_R11C_[A-Za-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        var prefixed = Regex.Matches(council + events, "\"(CC_R11C_[A-Za-z0-9_]+_)\" \\+").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.All(mine.ContainsKey), "every word the code says is written" + (used.All(mine.ContainsKey) ? "" : " (missing: " + string.Join(", ", used.Where(k => !mine.ContainsKey(k)).Take(6)) + ")"));
        C(prefixed.All(p => mine.Keys.Any(k => k.StartsWith(p))), "every word picked by its kind is written for each kind");
        foreach (var k in new[] { "CC_R11C_Impact_Field_rich", "CC_R11C_Impact_Field_near", "CC_R11C_NoPath_stone", "CC_R11C_NoPath_wood", "CC_R11C_Impact_Smooth_floors", "CC_R11C_Impact_Smooth_walls",
                     "CC_R11C_SentFor_paid", "CC_R11C_SentFor_favour", "CC_R11C_Impact_NewStore_room", "CC_R11C_Impact_NewStore_open" })
            C(mine.ContainsKey(k), k + ": written");
        C(mine.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dash or exclamation mark in the round's words");

        // ================= Wired in, small =================

        C(!Regex.IsMatch(council + events, @"Scribe_Collections"), "nothing of the round saves a collection");
        C(!Regex.IsMatch(math, @"using (Verse|RimWorld|UnityEngine)"), "the rules are pure, read by the tests");
        C(!Regex.IsMatch(council + events, @"Sched\."), "no clock of its own: the council's schedule and the storyteller bring them");
        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "R11CField", "R11CStoneWalls", "R11CPath", "R11CSmooth", "R11CButcher", "R11CDragOut", "R11CCache", "R11CNewStore" }.All(x => playout.Contains("\"DilemmaEffect_" + x + "\"")),
            "the play-out audit knows the round's effects");
        return n;
    }
}
