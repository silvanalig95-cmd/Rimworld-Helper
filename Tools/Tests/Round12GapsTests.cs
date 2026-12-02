using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 12, the gaps (docs/content-round-12-gaps.md; the player, 2 December 2026: "do another large content expansion
/// &amp; review &amp; improvement"): ten council questions and eight events on the map for what the second review of the council's
/// questions and the events found thinnest (the neighbours, drink, prisoners and children for the council; faith, the council's
/// rules, prisoners and drink for the events; winter for both; Geological Landforms' lands, and the forest, grassland, hills and
/// river in the council's lines), in the frames there are, no decree, no god. Each a trade-off the game keeps, never a mood
/// alone; the rules of when each comes (R12GMath); every age's form and the lands; plain words where the rule asks for them; no
/// countdown, no god named, nothing by kin; prisoners only by the game's own orders, children only lessons and an allowed area;
/// the words the code says; nobody held sent; Quiet Wonders first where something shows; nothing saved.
/// </summary>
public static class Round12GapsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 12, the gaps: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string Bare(string line) => Regex.Replace(line, @"^\[[^\]]*\]\s*", "");
        string keyedFile = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round12_Gaps.xml"));
        var mine = Regex.Matches(keyedFile, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        string council = Src("Dilemmas/DilemmaWorkers_Round12Gaps.cs"), events = Src("Happenings/Round12GapsEvents.cs"), math = Src("Happenings/Round12GapsMath.cs");
        var forbiddenGod = new Regex(@"\{GOD\}|\b(Helios|Murmur|Tamiu|Mog|Hollin|Smoulder|Bellwether|Morel|Ennu|Pip|Cirrus|Hush|Undertow|Selene|Ducat|Revel)\b");
        var countdown = new Regex(@"\b(days left|hours left|in \d+ days|by nightfall)\b");
        var kin = new Regex(@"\b(family|bloodline|house of|dynasty|heir)\b", RegexOptions.IgnoreCase);

        // ================= The rules (R12GMath) =================

        C(Math.Abs(R12GMath.FoodDays(48f, 10) - 3f) < 0.001f && float.IsPositiveInfinity(R12GMath.FoodDays(10f, 0)) && R12GMath.FoodDays(-5f, 2) == 0f,
            "days of food: the stores over every mouth's daily share, never below none");
        C(R12GMath.ExtraMouth(true, 1, 20f) && !R12GMath.ExtraMouth(false, 1, 5f) && !R12GMath.ExtraMouth(true, 0, 5f) && !R12GMath.ExtraMouth(true, 2, R12GMath.MouthDays),
            "an extra mouth: winter, a prisoner, and the stores short enough that it counts");
        C(R12GMath.BrewCrop(50, 25) && !R12GMath.BrewCrop(49, 25) && !R12GMath.BrewCrop(29, 5) && R12GMath.BrewCrop(30, 5) && !R12GMath.BrewCrop(99, 0)
          && R12GMath.Batches(100, 25) == R12GMath.BatchesMax && R12GMath.Batches(60, 25) == 2 && R12GMath.Batches(10, 0) == 0 && R12GMath.SalePrice(100f) == 115 && R12GMath.SalePrice(0f) == 0,
            "the brewer's crop: two batches at least, a few batches at most, their price above its worth");
        C(R12GMath.WinterLessons(true, 1, R12GMath.TeacherFrom) && !R12GMath.WinterLessons(false, 1, 9) && !R12GMath.WinterLessons(true, 0, 9) && !R12GMath.WinterLessons(true, 2, R12GMath.TeacherFrom - 1),
            "the children's winter lessons: winter, a child, a teacher who knows the letters");
        C(R12GMath.NeighboursWood(true, true, R12GMath.WoodFrom) && !R12GMath.NeighboursWood(false, true, 999) && !R12GMath.NeighboursWood(true, false, 999) && !R12GMath.NeighboursWood(true, true, R12GMath.WoodFrom - 1)
          && R12GMath.WoodFrom >= 2 * R12GMath.WoodLoad && R12GMath.GrainFor(180f, 1.2f) == 150 && R12GMath.GrainFor(0f, 1f) == 0 && R12GMath.GrainFor(1f, 50f) == 1,
            "firewood for the neighbours: winter, a people at peace, a woodpile twice the load; their grain worth the wood");
        C(R12GMath.LongNights(true, R12GMath.DrinkFrom) && !R12GMath.LongNights(false, 99) && !R12GMath.LongNights(true, R12GMath.DrinkFrom - 1) && R12GMath.CaskSize < R12GMath.DrinkFrom
          && R12GMath.CaskGoodwill(30f) == 3 && R12GMath.CaskGoodwill(9999f) == 10 && R12GMath.CaskGoodwill(0f) == 0, "drink for the long nights: winter, drink in the stores, a cask's goodwill by its worth");
        C(R12GMath.PrisonerFever(true, 1) && R12GMath.PrisonerFever(true, R12GMath.MedicineScarce) && !R12GMath.PrisonerFever(true, 0) && !R12GMath.PrisonerFever(true, R12GMath.MedicineScarce + 1)
          && !R12GMath.PrisonerFever(false, 5), "a sick prisoner: ill, and the colony's medicine scarce but not gone");
        C(R12GMath.ChildrenRoam(false, 1, R12GMath.RoamFrom, true) && !R12GMath.ChildrenRoam(true, 1, 99f, true) && !R12GMath.ChildrenRoam(false, 0, 99f, true) && !R12GMath.ChildrenRoam(false, 1, R12GMath.RoamFrom - 1f, true)
          && !R12GMath.ChildrenRoam(false, 1, 99f, false), "the children out in the wild: out of winter, a child seen far out past the home ground");
        C(R12GMath.FirstHunt(15f, 3, 9, 4) && !R12GMath.FirstHunt(12.9f, 3, 9, 4) && !R12GMath.FirstHunt(18f, 3, 9, 4) && !R12GMath.FirstHunt(15f, 6, 12, 4) && !R12GMath.FirstHunt(15f, 3, 6, 4)
          && !R12GMath.FirstHunt(15f, 3, 9, 0), "the youngest's first hunt: grown but under eighteen, a poor shot, a hunter well ahead, game on the land");
        C(R12GMath.HerdPair(false, true, R12GMath.HerdFrom) && !R12GMath.HerdPair(true, true, 99) && !R12GMath.HerdPair(false, false, 99) && !R12GMath.HerdPair(false, true, R12GMath.HerdFrom - 1)
          && R12GMath.PairGoodwill(50f) == 4 && R12GMath.PairGoodwill(5000f) == 12 && R12GMath.Pair == 2, "a pair for the neighbours: out of winter, six of a kind, a people at peace; goodwill by their worth");
        C(R12GMath.HopsOrGrain(false, true, 0, R12GMath.FieldFrom) && !R12GMath.HopsOrGrain(true, true, 0, 20) && !R12GMath.HopsOrGrain(false, false, 0, 20) && !R12GMath.HopsOrGrain(false, true, 1, 20)
          && !R12GMath.HopsOrGrain(false, true, 0, R12GMath.FieldFrom - 1) && R12GMath.FieldMax <= 20, "beer or bread: out of winter, a colony that brews but grows none of its crop, ground for a field");

        C(R12GMath.Needs.Length == 8 && R12GMath.Needs.All(R12GMath.IsNeed) && R12GMath.Needs.Distinct().Count() == 8 && !R12GMath.IsNeed("") && !R12GMath.IsNeed("carcass"), "the events' needs are a fixed list, their own");
        C(R12GMath.HourIn(18, 16, 21) && !R12GMath.HourIn(22, 16, 21) && R12GMath.HourIn(23, 22, 3) && R12GMath.HourIn(5, -1, -1), "an event's hours");
        C(R12GMath.DrunkNow(R12GMath.DrunkFrom, false) && R12GMath.DrunkNow(0f, true) && !R12GMath.DrunkNow(0.1f, false) && !R12GMath.DrunkNow(float.NaN, false),
            "a rule on drink: someone drunk, or the worse for it the morning after");
        C(R12GMath.BarrelCold(2f, 25, false, false) && !R12GMath.BarrelCold(10f, 25, false, false) && !R12GMath.BarrelCold(2f, 0, false, false) && !R12GMath.BarrelCold(2f, 25, true, false)
          && !R12GMath.BarrelCold(2f, 25, false, true) && R12GMath.ColdBelow < R12GMath.WarmFrom && R12GMath.SpoilsBelow < R12GMath.ColdBelow, "beer in the cold: wort working, not done or spoiled, and the barrel cold");
        C(R12GMath.PrisonerOtherFaith(true, false, true, 5f) && !R12GMath.PrisonerOtherFaith(false, false, true, 5f) && !R12GMath.PrisonerOtherFaith(true, true, true, 5f)
          && !R12GMath.PrisonerOtherFaith(true, false, false, 5f) && !R12GMath.PrisonerOtherFaith(true, false, true, 0f), "prayers behind the bars: Ideology, a prisoner of another faith who could still be won");
        C(R12GMath.WinterMeals(true, 10f, 1) && !R12GMath.WinterMeals(false, 10f, 1) && !R12GMath.WinterMeals(true, R12GMath.LeanDays, 1) && !R12GMath.WinterMeals(true, 10f, 0),
            "the council's winter rule: winter, the stores lean, fine meals still ordered");
        C(R12GMath.PrisonerReady(true, 0.5f, false) && !R12GMath.PrisonerReady(false, 0f, false) && !R12GMath.PrisonerReady(true, 2f, false) && !R12GMath.PrisonerReady(true, 0f, true),
            "the warden's word: a prisoner who could join, their resistance gone, not already being asked");
        C(R12GMath.DarkDoors(true, 1) && !R12GMath.DarkDoors(false, 3) && !R12GMath.DarkDoors(true, 0) && R12GMath.LampsMax <= 3, "a dark door: winter, an outer door with no light near it; a few lamps at most");
        C(R12GMath.DrinkForbidden(true, R12GMath.DrinkInStores) && !R12GMath.DrinkForbidden(false, 99) && !R12GMath.DrinkForbidden(true, R12GMath.DrinkInStores - 1) && R12GMath.ShelfCells <= 8,
            "beer and drugs in the stores: a faith that forbids them, and enough in the stores");

        // ================= The council's questions (R12G-C1 to R12G-C10) =================

        var councilDoc = Defs("DilemmaDefs/Rimfolk_Round12_CouncilGaps.xml");
        var questions = councilDoc.Elements("ColonyCouncil.DilemmaDef").ToList();
        C(questions.Count == 10 && questions.All(d => ((string)d.Element("workerClass")).StartsWith("ColonyCouncil.DilemmaWorker_R12G")), "ten council questions, each with its own worker");
        C(questions.Select(d => (string)d.Element("workerClass")).Distinct().Count() == 10 && questions.All(d => council.Contains("class " + ((string)d.Element("workerClass")).Replace("ColonyCouncil.", "") + " ")),
            "every worker named is written");
        var thoughts = new HashSet<string>(councilDoc.Elements("ThoughtDef").Select(Name));
        var moodOnly = new[] { "DilemmaEffect_Thought", "DilemmaEffect_Trust" };
        var landTags = new HashSet<string>();
        foreach (var d in questions)
        {
            var options = d.Element("options").Elements("li").ToList();
            var texts = d.Element("texts").Elements("li").Select(l => l.Value).ToList();
            foreach (var t in texts)
            {
                var m = Regex.Match(t, @"^\[land:(\w+)\]");
                if (m.Success) landTags.Add(m.Groups[1].Value);
            }
            C(options.Count == 3 && (string)d.Element("defaultOption") == "2", Name(d) + ": three answers, the third the default");
            C(options.Take(2).All(o => o.Element("effects").Elements("li").Any(x => !moodOnly.Contains(Cls(x)))), Name(d) + ": both other answers do something beyond a mood");
            C(options[2].Element("effects") == null || options[2].Element("effects").Elements("li").All(x => moodOnly.Contains(Cls(x))), Name(d) + ": the third is the plain refusal");
            C(d.Descendants("thought").All(t => thoughts.Contains(t.Value)), Name(d) + ": its memories are its own and defined");
            C(new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")),
                Name(d) + ": the tribal, medieval, industrial and spacer forms, and one for any colony");
            C(texts.Count(x => x.StartsWith("[land:")) >= 3, Name(d) + ": lines for three lands or more");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")), Name(d) + ": no em dash or exclamation mark");
            C(!countdown.IsMatch(d.ToString()), Name(d) + ": no countdown");
            C(!forbiddenGod.IsMatch(d.ToString()), Name(d) + ": no god named");
            C(!kin.IsMatch(d.ToString()), Name(d) + ": the colony is the family, no house or line");
        }
        var moods = councilDoc.Elements("ThoughtDef").ToList();
        C(moods.All(t => Math.Abs((int)t.Descendants("baseMoodEffect").First()) <= 2 && (float)t.Element("durationDays") <= 3f), "every memory of the round is small and short (2 at most, 3 days at most)");
        C(moods.Count(t => (int)t.Descendants("baseMoodEffect").First() > 0) <= 4, "few good moods (the balance pass keeps Rimfolk's good moods to their targets)");
        C(new[] { "forest", "grassland", "hills", "river" }.All(landTags.Contains), "openings for the lands the council had fewest lines for: the forest, the grassland, the hills, the river");
        C(new[] { "lake", "oasis", "valley", "canyon", "island", "caves", "cliffs", "crater" }.All(landTags.Contains),
            "openings for Geological Landforms' lands in the player's list: the lake, the oasis, the valley, the canyon, the island, the caves, the cliffs, the crater");
        var winter = questions.Where(d => d.Element("seasons")?.Elements("li").Any(l => l.Value == "Winter") == true).Select(Name).ToList();
        C(winter.Count >= 4 && questions.Where(d => d.Element("seasons")?.Elements("li").Any(l => l.Value == "Winter") == true)
                                     .All(d => d.Element("seasons").Elements("li").Any(l => l.Value == "PermanentWinter")), "four or more of the winter, the thinnest season, and in the lands where winter never ends too");
        C(questions.Where(d => d.Element("seasons") != null && d.Element("seasons").Elements("li").Any(l => l.Value == "Summer"))
                .All(d => d.Element("seasons").Elements("li").Any(l => l.Value == "PermanentSummer")), "a summer question also where summer never ends");
        var children = questions.Where(d => (string)d.Element("roleA")?.Element("child") == "true").Select(Name).ToList();
        C(children.Contains("Rimfolk_DlmR12G_WinterLessons") && children.Contains("Rimfolk_DlmR12G_ChildrenRoaming"), "the children's questions ask a child as A");
        C(questions.Where(d => children.Contains(Name(d))).SelectMany(d => d.Descendants("li").Where(l => l.Attribute("Class") != null).Select(Cls))
                .All(c => c == "DilemmaEffect_Lesson" || c == "DilemmaEffect_Thought" || c == "DilemmaEffect_Learn" || c == "DilemmaEffect_R12GSchoolDesk" || c == "DilemmaEffect_R12GHomeGround"),
            "children only learn, get a desk of their own or are kept to the home ground: no work asked of them");

        // The answers' effects, on the map, through the game's own work.
        C(council.Contains("MakeNewBill()") && council.Contains("VarietyThree.First(b, bill)"), "the brewing is the game's own bill at the colony's bench, first in line");
        C(council.Contains("Couriers.Sell(") && council.Contains("Couriers.TakeFromStores(") && council.Contains("Couriers.Exchange(") && council.Contains("Couriers.Fetch("),
            "goods and animals go by their people's couriers: sold, given, traded for grain, led away");
        C(council.Contains("WorldSituationWorker.Goodwill(") && council.Contains("GoodwillWhy.ForEffects"), "goodwill the usual way");
        C(council.Contains("\"SchoolDesk\"") && council.Contains("GenConstruct.PlaceBlueprintForBuild(desk"), "the school desk is Biotech's own, a blueprint for the builders");
        C(council.Contains("AreaRestrictionInPawnCurrentMap = home") && council.Contains("map.areaManager.Home"), "the children kept to the home ground by the game's own allowed area");
        C(council.Contains("playerSettings.medCare = care") && council.Contains("MedicalCareCategory.HerbalOrWorse") && council.Contains("MedicalCareCategory.NoMeds"),
            "the sick prisoner's care is the game's own setting");
        C(council.Contains("new Zone_Growing(map.zoneManager)") && council.Contains("SetPlantDefToGrow(p)"), "a new field is the game's own growing zone, sown by the growers");
        C(council.Contains("IsPokemon(a)") && council.Contains("HeldSacred(a)") && council.Contains("PawnRelationDefOf.Bond"), "never a Pokémon, a sacred animal or a bonded one for the neighbours");
        C(council.Contains("IsDrug") && council.Contains("\"Alcohol\"") && council.Contains("\"Wort\"") && council.Contains("\"Must\""), "any mod's brewing and drink, by what it is");
        C(Regex.Matches(council, @"CouncilLog\.ErrorOnce\(").Count >= 8 && Regex.Matches(events, @"CouncilLog\.ErrorOnce\(").Count >= 9, "every effect fails softly, said once");

        // ================= The events (R12G-E1 to R12G-E8) =================

        var evts = Defs("IncidentDefs/Rimfolk_Round12_EventsGaps.xml").Elements("IncidentDef").ToList();
        C(evts.Count == 8 && evts.All(e => (string)e.Element("workerClass") == "ColonyCouncil.HappeningWorker_R12G"), "eight events, each told from data with the colony's state");
        var needs = new List<string>();
        var eventLands = new HashSet<string>();
        foreach (var e in evts)
        {
            var ext = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "HappeningExtension");
            var r12 = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "R12GSetting");
            needs.Add((string)r12.Element("need"));
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            foreach (var t in texts)
            {
                var m = Regex.Match(t, @"^\[land:(\w+)\]");
                if (m.Success) eventLands.Add(m.Groups[1].Value);
            }
            var options = ext.Element("options").Elements("li").ToList();
            C(options.Count == 3 && (string)ext.Element("defaultOption") == "2" && (options[2].Element("effects") == null || options[2].Element("effects").Elements("li").All(x => Cls(x) == "DilemmaEffect_SendAway")),
                Name(e) + ": three answers, the plain refusal the default (a visitor sent on)");
            C(options.Take(2).All(o => o.Element("effects")?.Elements("li").Any(x => !moodOnly.Contains(Cls(x))) == true), Name(e) + ": both other answers do something on the map");
            C(new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")), Name(e) + ": every age's form, and one for any colony");
            C(texts.Count(x => x.StartsWith("[land:")) >= 2, Name(e) + ": lines for two lands or more");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Select(Bare).All(x => !x.Contains("—") && !x.Contains("!")), Name(e) + ": no em dash or exclamation mark");
            C(!countdown.IsMatch(e.ToString()), Name(e) + ": no countdown");
            C(!forbiddenGod.IsMatch(e.ToString()), Name(e) + ": no god named");
            C(!kin.IsMatch(e.ToString()), Name(e) + ": nothing by kin");
            C(ext.Element("titles").Elements("li").Count() >= 2, Name(e) + ": two titles");
        }
        C(needs.Distinct().Count() == 8 && needs.All(R12GMath.IsNeed), "each reads its own state");
        C(evts.Count(e => e.Descendants("seasons").Any(s => s.Elements("li").Any(l => l.Value == "Winter"))) >= 4, "four or more of the winter, the thinnest season");
        C(new[] { "lake", "oasis", "valley", "canyon", "island", "caves", "cliffs", "crater" }.All(eventLands.Contains), "lines for every one of Geological Landforms' lands in the player's list");
        C(evts.First(e => Name(e) == "Rimfolk_Evt_R12G_WinterRule").ToString().Contains("DilemmaEffect_HuntParty"), "the winter hunt is the game's own hunting, a hunted animal turning as in any hunt (named under the answer)");

        // The code: prisoners by the game's own orders, the rule in the game's own policies, Quiet Wonders first.
        C(events.Contains("x.guest.ideoForConversion = ideo") && events.Contains("PrisonerInteractionModeDefOf.Convert") && events.Contains("ModsConfig.IdeologyActive"),
            "a prisoner brought to the colony's faith by Ideology's own conversion, only with Ideology");
        C(events.Contains("e.allowedForJoy = false") && !events.Contains("allowedForAddiction =") && !events.Contains("allowScheduled ="),
            "the drink rule is the colony's own drug policies: no drink for pleasure, a habit still fed, a schedule left as it is");
        C(events.Contains("GenConstruct.PlaceBlueprintForReinstall(b, to, map") && events.Contains("Building_FermentingBarrel"), "the barrels moved by the game's own reinstalling, the beer in them kept");
        C(events.Contains("b.suspended = true") && events.Contains("FoodPreferability.MealFine"), "plain meals: the fine meals' orders paused, the player can resume them");
        C(events.Contains("\"TorchLamp\"") && events.Contains("\"StandingLamp\"") && events.Contains("CompGlower"), "lamps of the colony's age by a door with no light near it");
        C(events.Contains("SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading)") && events.Contains("ThingCategoryDefOf.Drugs") && !Regex.IsMatch(council + events, @"SetDisallowAll\(\)"),
            "the drugs' shelf takes only drugs, its filter's special settings left as they were");
        C(events.Contains("\"DrugUse_Prohibited\"") && events.Contains("\"DrugUse_MedicalOnly\""), "the faith that forbids drink is read from its own precepts");
        C(events.Contains("QuietWondersFx.Scatter(") && council.Contains("QuietWondersFx.Scatter(") && events.Contains("\"QW_SnowPuff\"") && council.Contains("\"QW_Seed\""),
            "what an event found is shown with Quiet Wonders' effects, the game's own after");
        C(Regex.Matches(events + council, @"FleckMaker\.").Count == Regex.Matches(events + council, @"== 0\)\s*FleckMaker\.").Count, "every one of the game's effects comes only when Quiet Wonders' showed nothing");
        C(!Regex.IsMatch(events + council, @"TryTakeOrderedJob|jobs\.StartJob|\.Kill\(|TakeDamage|AddHediff|Harm\."), "nobody is hurt or ordered about by the round's own code: every walk is a play-out of the frame");
        C(!Regex.IsMatch(events + council, @"PrisonerInteractionModeDefOf\.(Execution|Enslave|HemogenFarm|Bloodfeed)\)"), "no execution, enslaving or harvesting set by the round");

        // ================= The words =================

        var used = Regex.Matches(council + events, "\"(CC_R12G_[A-Za-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        var prefixed = Regex.Matches(council + events, "\"(CC_R12G_[A-Za-z0-9_]+_)\" \\+").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.All(mine.ContainsKey), "every word the code says is written" + (used.All(mine.ContainsKey) ? "" : " (missing: " + string.Join(", ", used.Where(k => !mine.ContainsKey(k)).Take(6)) + ")"));
        C(prefixed.All(p => mine.Keys.Any(k => k.StartsWith(p))), "every word picked by its kind is written for each kind");
        foreach (var k in new[] { "CC_R12G_StoresGo_sold", "CC_R12G_StoresGo_given", "CC_R12G_PairGoes_sold", "CC_R12G_PairGoes_given", "CC_R12G_Impact_Spare_HerbalOrWorse",
                     "CC_R12G_Impact_Spare_NoMeds", "CC_R12G_Spared_HerbalOrWorse", "CC_R12G_Spared_NoMeds", "CC_R12G_Impact_Shelf_room", "CC_R12G_Impact_Shelf_open" })
            C(mine.ContainsKey(k), k + ": written");
        C(mine.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dash or exclamation mark in the round's words");

        // ================= Wired in, small =================

        C(!Regex.IsMatch(council + events, @"Scribe_Collections"), "nothing of the round saves a collection");
        C(!Regex.IsMatch(math, @"using (Verse|RimWorld|UnityEngine)"), "the rules are pure, read by the tests");
        C(!Regex.IsMatch(council + events, @"Sched\."), "no clock of its own: the council's schedule and the storyteller bring them");
        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "R12GBrew", "R12GStores", "R12GSchoolDesk", "R12GHandPair", "R12GField", "R12GMoveBarrels", "R12GWarmBarrels", "R12GLamps", "R12GShelf" }.All(x => playout.Contains("\"DilemmaEffect_" + x + "\"")),
            "the play-out audit knows the round's effects");
        string coverage = File.ReadAllText(Path.Combine(root, "Tools", "event_coverage.py"));
        C(new[] { "lake", "oasis", "valley", "canyon", "island", "caves", "cliffs", "crater" }.All(l => coverage.Contains("\"" + l + "\"")), "the coverage tool counts the lands the round writes for");
        return n;
    }
}
