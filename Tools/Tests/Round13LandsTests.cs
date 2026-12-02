using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 13, the lands (docs/content-round-13-lands.md): eight events on the map for what the land itself brings (the
/// jungle first, then the desert, the cold lands, the boreal forest, the swamp, the river, the coast and the hills), two wishes and
/// two life goals that read the hot and the cold lands, two ambitions for the elders, and a council question for the lands the
/// council had fewest lines for. Each a trade-off the game keeps, never a mood; the rules of when each comes (R13LMath); every age's
/// form and the lands' lines; plain words where the rule asks for them; no countdown, no god named, nothing by kin; nobody hurt by
/// the round's own code (the malaria the bites can carry is the existing rule of untended bites); Quiet Wonders first where
/// something shows; the words the code says; nothing saved; the coverage tools count what the round writes.
/// </summary>
public static class Round13LandsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 13, the lands: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string Bare(string line) => Regex.Replace(line, @"^\[[^\]]*\]\s*", "");
        string keyedFile = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round13_Lands.xml"));
        var mine = Regex.Matches(keyedFile, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        string events = Src("Happenings/Round13LandsEvents.cs"), math = Src("Happenings/Round13LandsMath.cs"), lives = Src("Arcs/Round13Lives.cs"),
            council = Src("Dilemmas/DilemmaWorkers_Round13Lands.cs");
        string all = events + lives + council;
        var forbiddenGod = new Regex(@"\{GOD\}|\b(Helios|Murmur|Tamiu|Mog|Hollin|Smoulder|Bellwether|Morel|Ennu|Pip|Cirrus|Hush|Undertow|Selene|Ducat|Revel)\b");
        var countdown = new Regex(@"\b(days left|hours left|in \d+ days|by nightfall)\b");
        var kin = new Regex(@"\b(family|bloodline|house of|dynasty|heir)\b", RegexOptions.IgnoreCase);
        var ages = new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" };
        var moodOnly = new[] { "DilemmaEffect_Thought", "DilemmaEffect_Trust" };

        // ================= The rules (R13LMath) =================

        C(R13LMath.Needs.Length == 8 && R13LMath.Needs.All(R13LMath.IsNeed) && R13LMath.Needs.Distinct().Count() == 8 && !R13LMath.IsNeed("") && !R13LMath.IsNeed("drunk"),
            "the events' needs are a fixed list, their own");
        C(R13LMath.Turning(true, 1f) && !R13LMath.Turning(false, 1f) && !R13LMath.Turning(true, R13LMath.TurnsWithinDays + 0.1f) && !R13LMath.Turning(true, float.NaN)
          && R13LMath.Spoils(R13LMath.HotFrom, R13LMath.MeatFrom) && !R13LMath.Spoils(R13LMath.HotFrom - 1f, 999) && !R13LMath.Spoils(40f, R13LMath.MeatFrom - 1),
            "meat turning in the heat: hot outdoors, fresh meat in the stores that turns within days, enough of it");
        C(R13LMath.GrowingBack(2) && R13LMath.GrowingBack(3) && !R13LMath.GrowingBack(1) && !R13LMath.GrowingBack(4)
          && R13LMath.Regrowing(true, 3, 20f, R13LMath.ClearingFrom) && !R13LMath.Regrowing(false, 3, 20f, 99) && !R13LMath.Regrowing(true, 3, R13LMath.ClearingReach + 1f, 99)
          && !R13LMath.Regrowing(true, 2, 10f, R13LMath.ClearingFrom - 1) && R13LMath.ClearingMax >= R13LMath.ClearingFrom,
            "the cleared ground: a felled wood near the colony at the brush or young trees, with soil enough for a field");
        C(R13LMath.BitesAtRisk(true, false, 0.5f) && !R13LMath.BitesAtRisk(false, false, 0.5f) && !R13LMath.BitesAtRisk(true, true, 0.5f) && !R13LMath.BitesAtRisk(true, false, 1f)
          && Math.Abs(R13LMath.BiteDays - HarmFiveMath.BiteDays) < 0.001f && R13LMath.SleevesWanted(9) == R13LMath.SleevesMax && R13LMath.SleevesWanted(-2) == 0 && R13LMath.SleevesWanted(2) == 2,
            "bites: on malaria land, untended and still under the day after which the existing rule lets them carry it; sleeves for a few");
        C(HarmFiveMath.BitesGrow(true, true, false) < HarmFiveMath.BitesGrow(true, false, false) && HarmFiveMath.BitesGrow(true, false, true) < HarmFiveMath.BitesGrow(true, false, false)
          && HarmFiveMath.BitesGrow(false, false, false) == 0f, "what the bites' answers and the bed under a roof promise is the existing rule: sleeves and a bed indoors each halve it");
        C(R13LMath.IsFord(R13LMath.FordFrom, 0) && !R13LMath.IsFord(R13LMath.FordFrom, 1) && !R13LMath.IsFord(R13LMath.FordFrom - 1, 0) && !R13LMath.IsFord(R13LMath.FordMax + 1, 0),
            "a ford: shallow water to wade on the way, never deep water");
        C(R13LMath.HotWorkshop(R13LMath.HotRoom, false) && !R13LMath.HotWorkshop(R13LMath.HotRoom, true) && !R13LMath.HotWorkshop(R13LMath.HotRoom - 1f, false)
          && R13LMath.StandsHeat(30f, 30f + R13LMath.StandsBetterBy) && !R13LMath.StandsHeat(30f, 33f) && R13LMath.StandsCold(0f, -R13LMath.StandsBetterBy) && !R13LMath.StandsCold(0f, -2f)
          && !R13LMath.StandsHeat(float.NaN, 50f), "the hot workshop: hot inside with nothing cooling it; the work handed only to one who stands it well beyond");
        C(R13LMath.ShortOfWood(-5f, true, 10, 0) && !R13LMath.ShortOfWood(5f, true, 10, 0) && !R13LMath.ShortOfWood(-5f, false, 10, 0) && !R13LMath.ShortOfWood(-5f, true, R13LMath.WoodLow, 0)
          && !R13LMath.ShortOfWood(-5f, true, 10, R13LMath.TreesNear) && R13LMath.WoodPrice(100f) == 115 && R13LMath.WoodPrice(0f) == 0,
            "little wood: freezing, fires that burn wood, the woodpile low and few trees near; the wood's price a share above its worth");
        C(R13LMath.UnderDressed(-20f, -5f) && !R13LMath.UnderDressed(-10f, 5f) && !R13LMath.UnderDressed(-20f, -15f) && !R13LMath.UnderDressed(float.NaN, 0f),
            "the deep cold: very cold outdoors, and someone out in it whose comfort ends well above it");
        C(R13LMath.FruitRipe(R13LMath.FruitFrom) && !R13LMath.FruitRipe(R13LMath.FruitFrom - 1) && R13LMath.GroveFrom <= R13LMath.GroveMax, "fruit: a few wild trees of one kind ripe near the colony");
        C(R13LMath.WantsFrostStore(true, -10f, false, 5) && !R13LMath.WantsFrostStore(false, -10f, false, 5) && !R13LMath.WantsFrostStore(true, 0f, false, 5)
          && !R13LMath.WantsFrostStore(true, -10f, true, 5) && !R13LMath.WantsFrostStore(true, -10f, false, 0), "a store in the frost: a cold land in the deep cold, raw food thawed, no store that freezes");
        C(R13LMath.GardenPossible(1, true, 0) && !R13LMath.GardenPossible(0, true, 0) && !R13LMath.GardenPossible(1, false, 0) && !R13LMath.GardenPossible(1, true, R13LMath.GardenFlowers),
            "the elders' garden: an elder at home, a flower to sow, fewer than the goal");
        C(R13LMath.CraftOfNote(R13LMath.CraftFrom) && !R13LMath.CraftOfNote(R13LMath.CraftFrom - 1) && R13LMath.CraftTaught(12, R13LMath.TaughtFrom) && !R13LMath.CraftTaught(12, R13LMath.TaughtFrom - 1)
          && R13LMath.CraftTaught(5, 0), "the elders' craft: a craft of note, taught when someone younger has come on in it");
        C(R13LMath.OneWayOut(1, R13LMath.RoomsFrom, R13LMath.GrownFrom) && !R13LMath.OneWayOut(2, 9, 9) && !R13LMath.OneWayOut(0, 9, 9) && !R13LMath.OneWayOut(1, R13LMath.RoomsFrom - 1, 9)
          && !R13LMath.OneWayOut(1, 9, R13LMath.GrownFrom - 1), "one way out: one door to the open, a colony of some rooms and people");
        C(R13LMath.HourIn(12, 11, 17) && !R13LMath.HourIn(18, 11, 17) && R13LMath.HourIn(3, -1, -1), "an event's hours");

        // ================= The events (R13L-E1 to R13L-E8) =================

        var evts = Defs("IncidentDefs/Rimfolk_Round13_Lands_Events.xml").Elements("IncidentDef").ToList();
        C(evts.Count == 8 && evts.All(e => (string)e.Element("workerClass") == "ColonyCouncil.HappeningWorker_R13L"), "eight events, each told from data with the land's state");
        var needs = new List<string>();
        var landCount = new Dictionary<string, int>();
        foreach (var e in evts)
        {
            var ext = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "HappeningExtension");
            var r13 = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "R13LSetting");
            needs.Add((string)r13.Element("need"));
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            foreach (var land in texts.Select(t => Regex.Match(t, @"^\[land:(\w+)\]")).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct())
                landCount[land] = landCount.TryGetValue(land, out int k) ? k + 1 : 1;
            var options = ext.Element("options").Elements("li").ToList();
            C(options.Count == 3 && (string)ext.Element("defaultOption") == "2" && options[2].Element("effects") == null, Name(e) + ": three answers, the plain refusal the default");
            C(options.Take(2).All(o => o.Element("effects")?.Elements("li").Any(x => !moodOnly.Contains(Cls(x))) == true), Name(e) + ": both other answers do something on the map");
            C(ages.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")), Name(e) + ": every age's form, and one for any colony");
            C(texts.Count(x => x.StartsWith("[land:")) >= 4, Name(e) + ": lines for four lands or more");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Concat(options.Select(o => (string)o.Element("label"))).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")),
                Name(e) + ": no em dash or exclamation mark");
            C(!countdown.IsMatch(e.ToString()), Name(e) + ": no countdown");
            C(!forbiddenGod.IsMatch(e.ToString()), Name(e) + ": no god named");
            C(!kin.IsMatch(e.ToString()), Name(e) + ": nothing by kin");
            C(ext.Element("titles").Elements("li").Count() >= 2, Name(e) + ": two titles");
            C(!e.Descendants("seasons").Any(s => s.Elements("li").Any(l => l.Value == "Winter")), Name(e) + ": not one more for the crowded winter");
            C(e.Descendants("seasons").All(s => !s.Elements("li").Any(l => l.Value == "Summer") || s.Elements("li").Any(l => l.Value == "PermanentSummer")), Name(e) + ": a summer piece comes where summer never ends too");
        }
        C(needs.Distinct().Count() == 8 && needs.All(R13LMath.IsNeed), "each reads its own state");
        C(landCount.TryGetValue("jungle", out int jungle) && jungle >= 3, "the jungle, the player's own land, has lines in three events or more (" + jungle + ")");
        foreach (var land in new[] { "desert", "tundra", "boreal", "swamp", "coast", "hills", "river" })
            C(landCount.TryGetValue(land, out int c) && c >= 2, "the " + land + " has lines in two events or more");
        C(Regex.Matches(File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round13_Lands_Events.xml")), @"<thought>|ThoughtDef").Count == 0, "no mood in any event of the round");

        // What the answers do: the game's own work.
        C(events.Contains("R12LLives.KeepingRecipe(") && events.Contains("class DilemmaEffect_R13LKeep : R12LEffect_KeepingBill"), "the meat put up by round 12's bill for food that keeps");
        C(events.Contains("LandBook.Of(map)") && events.Contains("LandCause.Felled") && events.Contains("new Zone_Growing(map.zoneManager)") && events.Contains("SetPlantDefToGrow(p)")
          && events.Contains("DesignationDefOf.CutPlant"), "the cleared ground is the land's own felled wood growing back; a field or a woodlot is the game's own growing zone, the wild growth marked for cutting");
        C(events.Contains("\"Disease_Malaria\"") && events.Contains("CommonalityOfDisease(") && events.Contains("\"Council_Ail_InsectBites\"") && events.Contains("HarmKinds.SmallThings.system"),
            "the bites come only where the game's malaria comes and the rule that untended bites carry it is on");
        C(events.Contains("\"Bridge\"") && events.Contains("GenConstruct.PlaceBlueprintForBuild(bridge"), "the bridge is the game's own, a blueprint for the builders");
        C(events.Contains("\"Cooler\"") && events.Contains("\"PassiveCooler\"") && events.Contains("IntVec3.South.RotatedBy(r)") && events.Contains("IntVec3.North.RotatedBy(r)"),
            "the cooler of the colony's age: the electric one set in the outer wall with its cold side in the room, else a passive one inside");
        C(events.Contains("AnswerShifts.Instance.HandOver(") && events.Contains("StatDefOf.ComfyTemperatureMax") && events.Contains("StatDefOf.ComfyTemperatureMin"),
            "work handed over by the game's own work settings, put back after, to one who stands the heat or the cold (genes and clothes alike)");
        C(events.Contains("Couriers.Exchange(map, \"silver\"") && events.Contains("Couriers.Make(ThingDefOf.WoodLog"), "the wood bought by their people's courier, the silver taken from the stores");
        C(events.Contains("StatDefOf.Insulation_Cold") && events.Contains("CoversBodyPartGroup(arms)") && events.Contains("developmentalStageFilter.Has(DevelopmentalStage.Adult)"),
            "clothes by what they are: the warmest of any mod's, sleeves over the arms, for the grown");
        C(events.Contains("R12LLives.Bill(bench, r, n, null, stuff)"), "clothes ordered as the game's own bill, first in line");
        C(events.Contains("harvestedThingDef?.IsNutritionGivingIngestible") && events.Contains("!p.sown"), "fruit on the wild trees by what they are: any tree whose harvest is food, the game's or a mod's");

        // ================= The council's question (R13L-C1) =================

        var q = Defs("DilemmaDefs/Rimfolk_Round13_Lands_Council.xml").Elements("ColonyCouncil.DilemmaDef").ToList();
        C(q.Count == 1 && (string)q[0].Element("workerClass") == "ColonyCouncil.DilemmaWorker_R13LOneWayOut" && council.Contains("class DilemmaWorker_R13LOneWayOut "), "one council question, its worker written");
        var qTexts = q[0].Element("texts").Elements("li").Select(l => l.Value).ToList();
        var qOptions = q[0].Element("options").Elements("li").ToList();
        var qLands = qTexts.Select(t => Regex.Match(t, @"^\[land:(\w+)\]")).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        C(qOptions.Count == 3 && (string)q[0].Element("defaultOption") == "2" && qOptions[2].Element("effects") == null, "the question: three answers, the plain refusal the default");
        C(qOptions.Take(2).All(o => o.Element("effects").Elements("li").Any(x => !moodOnly.Contains(Cls(x)))), "the question: both other answers do something on the map");
        C(ages.All(t => qTexts.Any(x => x.StartsWith(t))) && qTexts.Any(x => !x.StartsWith("[")), "the question: every age's form, and one for any colony");
        C(new[] { "caves", "lake", "oasis", "canyon", "island", "cliffs", "crater" }.All(qLands.Contains), "the question: lines for the lands the council had fewest for");
        C(qTexts.Concat(qOptions.Select(o => (string)o.Element("outcome"))).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")) && !countdown.IsMatch(q[0].ToString())
          && !forbiddenGod.IsMatch(q[0].ToString()) && !kin.IsMatch(q[0].ToString()), "the question: no em dash, exclamation mark, countdown, god or kin");
        C(council.Contains("GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Door") && council.Contains("R12GEvents.OuterDoor("), "the second door is the game's own, a blueprint over the far wall for the builders");

        // ================= The lives (R13L-W1, W2, G1, G2, A1, A2) =================

        var wishes = Defs("WishDefs/Rimfolk_Round13_Lands_Wishes.xml").Elements("ColonyCouncil.WishDef").ToList();
        var thoughts = Defs("ThoughtDefs/Rimfolk_Round13_Lands_Thoughts.xml").Elements("ThoughtDef").ToList();
        var goals = Defs("AspirationDefs/Rimfolk_Round13_Lands_Aspirations.xml").Elements("ColonyCouncil.AspirationDef").ToList();
        var ambitions = Defs("AmbitionDefs/Rimfolk_Round13_Lands_Ambitions.xml").Elements("ColonyCouncil.AmbitionDef").ToList();
        C(wishes.Count == 2 && wishes.All(w => lives.Contains("class " + ((string)w.Element("workerClass")).Replace("ColonyCouncil.", "") + " ")), "two wishes, their workers written");
        C(wishes.All(w => thoughts.Any(t => Name(t) == (string)w.Element("grantedThought"))), "each wish's granted memory is the round's own");
        C(thoughts.All(t => t.Descendants("baseMoodEffect").All(m => (int)m == 0) && t.Descendants("li").Any(l => Cls(l) == "RewardInstead")), "no mood: a reward in the game instead (rest, trust, practice)");
        C(goals.Count == 2 && goals.All(g => lives.Contains("class " + ((string)g.Element("workerClass")).Replace("ColonyCouncil.", "") + " : AspirationWorker_Record")),
            "two life goals that count the game's own records, their workers written");
        C(ambitions.Count == 2 && ambitions.All(a => a.Element("goals").Elements("li").All(g => lives.Contains("class " + Cls(g) + " : AmbitionGoal")) && a.Element("achievedEffects") != null),
            "two ambitions, their goals written, each ending with something set going on the map");
        C(ambitions.All(a => Regex.IsMatch((string)a.Element("description") ?? "", @"\belder\b|old age")), "the ambitions are the elders' (read so by the lives' coverage)");
        C(Regex.IsMatch(lives, "lands\\.Contains\\(\"jungle\"\\)") && Regex.IsMatch(lives, "lands\\.Contains\\(\"swamp\"\\)") && Regex.IsMatch(lives, "lands\\.Contains\\(\"desert\"\\)")
          && Regex.IsMatch(lives, "lands\\.Contains\\(\"tundra\"\\)") && Regex.IsMatch(lives, "lands\\.Contains\\(\"boreal\"\\)") && lives.Contains("Lands.Of(map)"),
            "the wishes and life goals read the hot and the cold lands by Rimfolk's own lands");
        C(lives.Contains("GenConstruct.PlaceBlueprintForReinstall(bed") && lives.Contains("R13LEvents.MalariaLand(map)"), "a bed under a roof: moved indoors by the game's own reinstalling, only where malaria comes");
        C(lives.Contains("new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile") && lives.Contains("ThingCategoryDefOf.MeatRaw") && lives.Contains("c.Roofed(map)"),
            "a store in the frost: the game's own stockpile out under the sky for raw meat and food");
        C(lives.Contains("PlantPurpose.Beauty") && lives.Contains("p.sown"), "the elders' garden counts flowers the colony sowed, any mod's");
        foreach (var w in wishes)
        {
            var lines = w.Descendants("li").Select(l => l.Value).ToList();
            C(ages.All(t => w.Element("request").Element("plain").Elements("li").Any(l => l.Value.StartsWith(t))), Name(w) + ": the request in every age's form");
            C(lines.Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")) && !countdown.IsMatch(w.ToString()) && !forbiddenGod.IsMatch(w.ToString()), Name(w) + ": no em dash, exclamation mark, countdown or god");
        }
        foreach (var g in goals)
            C(ages.All(t => g.Element("chosen").Element("plain").Elements("li").Any(l => l.Value.StartsWith(t))) && !forbiddenGod.IsMatch(g.ToString()), Name(g) + ": chosen in every age's form, no god");
        foreach (var a in ambitions)
            C(ages.All(t => a.Element("pitch").Element("plain").Elements("li").Any(l => l.Value.StartsWith(t))) && !forbiddenGod.IsMatch(a.ToString()) && !kin.IsMatch(a.ToString()),
                Name(a) + ": pitched in every age's form, no god, nothing by kin");

        // ================= Quiet Wonders first, nobody hurt, nothing saved =================

        C(Regex.Matches(all, @"QuietWondersFx\.Scatter\(").Count >= 10 && Regex.Matches(all, @"FleckMaker\.").Count == Regex.Matches(all, @"== 0\)\s*FleckMaker\.").Count,
            "what the round shows is Quiet Wonders' first, the game's own only when it showed nothing");
        C(new[] { "\"QW_Fly\"", "\"QW_Seed\"", "\"QW_Ripple\"", "\"QW_Vapor\"", "\"QW_Breath\"", "\"QW_Leaf\"", "\"QW_SnowPuff\"" }.All(all.Contains), "Quiet Wonders' flies, seeds, ripples, heat haze, breath, leaves and snow");
        C(!Regex.IsMatch(all, @"TryTakeOrderedJob|jobs\.StartJob|\.Kill\(|TakeDamage|AddHediff|Harm\.(Ail|Injure|Fight|Roll)\("), "nobody is hurt or ordered about by the round's own code");
        C(!Regex.IsMatch(all, @"Scribe_Collections|Scribe_Values"), "nothing of the round is saved");
        C(!Regex.IsMatch(math, @"using (Verse|RimWorld|UnityEngine)"), "the rules are pure, read by the tests");
        C(!Regex.IsMatch(all, @"Sched\."), "no clock of its own: the storyteller, the council's schedule and the wish roll bring them");
        C(Regex.Matches(all, @"CouncilLog\.ErrorOnce\(").Count >= 11, "every effect fails softly, said once");

        // ================= The words =================

        var used = Regex.Matches(all, "\"(CC_R13L_[A-Za-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        C(used.All(mine.ContainsKey), "every word the code says is written" + (used.All(mine.ContainsKey) ? "" : " (missing: " + string.Join(", ", used.Where(k => !mine.ContainsKey(k)).Take(6)) + ")"));
        foreach (var k in new[] { "CC_R13L_Impact_Field_clearing", "CC_R13L_Impact_Field_near", "CC_R13L_Impact_Field_grove", "CC_R13L_FieldMarked_clearing", "CC_R13L_FieldMarked_near",
                     "CC_R13L_FieldMarked_grove", "CC_R13L_NoOneStands_heat", "CC_R13L_NoOneStands_cold", "CC_R13L_HandOverLabel_heat", "CC_R13L_HandOverLabel_cold",
                     "CC_R13L_NobodyWants_sleeves", "CC_R13L_NobodyWants_warm", "CC_R13L_NoClothes_sleeves", "CC_R13L_NoClothes_warm", "CC_R13L_Impact_Wear_sleeves",
                     "CC_R13L_Impact_Wear_warm", "CC_R13L_Impact_WearBrief_sleeves", "CC_R13L_Impact_WearBrief_warm", "CC_R13L_WearOrdered_sleeves", "CC_R13L_WearOrdered_warm" })
            C(mine.ContainsKey(k), k + ": written");
        C(mine.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dash or exclamation mark in the round's words");

        // ================= Wired in =================

        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "R13LKeep", "R13LField", "R13LBridge", "R13LCooler", "R13LHandOver", "R13LWear", "R13LBuyWood", "R13LDoor" }.All(x => playout.Contains("\"DilemmaEffect_" + x + "\"")),
            "the play-out audit knows the round's effects");
        string coverage = File.ReadAllText(Path.Combine(root, "Tools", "event_coverage.py"));
        C(coverage.Contains("SUMMER_EXEMPT") && coverage.Contains("\"Council_Evt_WhiteNights\""), "the coverage tool knows the white nights rightly never come where summer never ends");
        string livesTool = File.ReadAllText(Path.Combine(root, "Tools", "lives_coverage.py"));
        C(livesTool.Contains("def worker_words(") && livesTool.Contains("worker_words(code, el)"), "the lives' coverage reads the land a worker names with its strings kept");
        return n;
    }
}
