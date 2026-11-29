using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The content round's eighth part, its camps and world events (docs/content-round-8-camps-world.md, R8C-C1 to R8C-W6;
/// Camps/CampRound8.cs, World/Variety/WorldRound8.cs, Defs/CampDefs/Rimfolk_Round8_Camps.xml,
/// Defs/WorldSituationDefs/Rimfolk_Round8_World.xml): the pure rules (R8CMath), and the defs, words and seams of each.
/// </summary>
public static class Round8CampsWorldTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 8 camps and world events: " + what);
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var defs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f)).ToList();
        XElement Def(string type, string name) =>
            defs.SelectMany(d => d.Root.Elements()).FirstOrDefault(e => (e.Name.LocalName == type || e.Name.LocalName == "ColonyCouncil." + type) && (string)e.Element("defName") == name);
        List<string> Tags(string line)
        {
            var m = Regex.Match(line ?? "", @"^\[([^\]]*)\]");
            return m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Trim()).ToList() : new List<string>();
        }
        List<string> Lines(XElement e, string list) => e?.Element(list)?.Elements("li").Select(li => li.Value).ToList() ?? new List<string>();
        string camps = Code("Camps/CampRound8.cs"), world = Code("World/Variety/WorldRound8.cs");
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round8_CampsWorld.xml"));
        string campDefs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_Round8_Camps.xml"));
        string worldDefs = File.ReadAllText(Path.Combine(root, "Defs", "WorldSituationDefs", "Rimfolk_Round8_World.xml"));
        var ages = new[] { "tribal", "medieval", "industrial", "spacer" };

        // ================= The pure rules =================

        C(R8CMath.WorkHour(8) && R8CMath.WorkHour(17) && !R8CMath.WorkHour(7) && !R8CMath.WorkHour(18), "the camps' work for the colony is done in the working hours");
        // R8C-C1.
        C(R8CMath.MahoutsFit(true, true, false) && R8CMath.MahoutsFit(true, false, true) && !R8CMath.MahoutsFit(false, true, true) && !R8CMath.MahoutsFit(true, false, false),
            "R8C-C1: the mahouts only where their elephant can live, on jungle land or where elephants live wild");
        C(R8CMath.TimberLogs == 60 && campDefs.Contains("<li Class=\"ColonyCouncil.DilemmaEffect_Felled\"><count>60</count><near>Camp</near>"), "R8C-C1: the timber is the frame's own felling near their camp, the logs the words name");
        // R8C-C2.
        C(R8CMath.WellFits(true, false, false, false, false) && R8CMath.WellFits(false, true, false, false, false) && R8CMath.WellFits(false, false, true, false, false)
          && R8CMath.WellFits(false, false, false, true, false) && !R8CMath.WellFits(true, true, true, true, true) && !R8CMath.WellFits(false, false, false, false, false),
            "R8C-C2: the well-diggers on the desert, in a dry season or a drought year of the land's climate, or in the region's drought; never in the rain");
        C(R8CMath.DigTurns >= 4 && R8CMath.HoleCells == 2 && R8CMath.DigWaitDays > 0f, "R8C-C2: the well takes spells of digging; a water hole is two cells");
        // R8C-C3.
        C(R8CMath.SnowFits(0.4f, -5f, false) && !R8CMath.SnowFits(0.25f, -5f, false) && R8CMath.SnowFits(0.25f, -5f, true) && !R8CMath.SnowFits(1f, 2f, true),
            "R8C-C3: deep snow and frost bring the snow crew, less snow in a snowy or hard cold season, never above freezing");
        C(R8CMath.ClearMost == 150 && R8CMath.Shovellers == 3 && R8CMath.ClearFrom > 0f, "R8C-C3: the colony's paths: up to a hundred and fifty cells, three shovels at most");
        // R8C-C4.
        C(Enumerable.Range(0, 11).Select(i => R8CMath.Catch(i / 10f)).All(c => c >= 12 && c <= 24) && R8CMath.Catch(0f) == 12 && R8CMath.Catch(1f) == 24,
            "R8C-C4: an evening's haul is twelve to twenty-four fish");
        C(R8CMath.HelpedHaul == 1.5f && R8CMath.Share(30) == 15 && R8CMath.Share(1) == 1, "R8C-C4: with the colony's help half again as big, half of it the colony's");
        C(R8CMath.HaulHour(17) && R8CMath.HaulHour(19) && !R8CMath.HaulHour(20) && !R8CMath.HaulHour(16) && R8CMath.NetHour(10) && !R8CMath.NetHour(17),
            "R8C-C4: the net waded out by day, hauled in the evening");
        // R8C-C5.
        C(R8CMath.Steps(10) == 2 && R8CMath.Steps(9) == 1 && R8CMath.Steps(0) == 1 && R8CMath.SchoolHours > 1f, "R8C-C5: a step of training, two from a breaker good with animals");
        // The world events.
        C(R8CMath.WhaleShare(true, false) == "Pemmican" && R8CMath.WhaleShare(false, true) == "Pemmican" && R8CMath.WhaleShare(false, false) == "Chemfuel"
          && R8CMath.WhaleShareCount("Chemfuel") == 40 && R8CMath.WhaleShareCount("Pemmican") == 60, "R8C-W1: salted meat in the old ages, rendered oil where both are past them");
        C(R8CMath.WhalePrice(100f) == 70 && R8CMath.WhalePrice(0f) == 10 && R8CMath.WhalePrice(1234f) % 10 == 0, "R8C-W1: the share at about two thirds of its worth, in tens");
        C(!R8CMath.StockSpare(2) && R8CMath.StockSpare(3) && R8CMath.StockPrice(100f, 2) == 240, "R8C-W4: a pair sold only when one is kept; a fifth over their worth");
        C(Enumerable.Range(0, 11).Select(i => R8CMath.ForestBeasts(i / 10f)).All(b => b >= 4 && b <= 7), "R8C-W6: four to seven of the forest's animals");
        C(R8CMath.Tens(14f) == 10 && R8CMath.Tens(15f) == 20 && R8CMath.Tens(0f) == 10, "silver in tens, ten at least");

        // ================= The camps =================

        var kinds = new Dictionary<string, string>
        {
            ["Rimfolk_Camp_Mahouts"] = "CampWorker_R8CMahouts", ["Rimfolk_Camp_WellDiggers"] = "CampWorker_R8CWellDiggers", ["Rimfolk_Camp_SnowCrew"] = "CampWorker_R8CSnowCrew",
            ["Rimfolk_Camp_Seiners"] = "CampWorker_R8CSeiners", ["Rimfolk_Camp_Breakers"] = "CampWorker_R8CBreakers"
        };
        string facts = Code("Text/Facts/FactsMath.cs");
        foreach (var (k, worker) in kinds)
        {
            var d = Def("CampKindDef", k);
            C(d != null && (string)d.Element("workerClass") == "ColonyCouncil." + worker && camps.Contains("class " + worker + " : CampWorker"), $"{k} is a camp kind with ways of its own ({worker})");
            if (d == null) continue;
            C(Lines(d, "texts").Count >= 5 && Lines(d, "lines").Count >= 5 && Lines(d, "farewell").Count >= 3 && Lines(d, "settled").Count >= 1 && Lines(d, "joinTexts").Count >= 1,
                $"{k} has its words");
            foreach (var age in ages)
            {
                C(Lines(d, "texts").Any(l => Tags(l).Contains("their:" + age)), $"{k} comes in the {age} age's form");
                C(Lines(d, "titles").Any(l => Tags(l).Contains("their:" + age)), $"{k} has a title in the {age} age's form");
            }
            foreach (var l in Lines(d, "lines").Concat(Lines(d, "momentLines")))
                C(Regex.Matches(Regex.Replace(l, @"^\[[^\]]*\]\s*", ""), @"[.?!]\s+\S").Count == 0, $"{k}'s bubble is one sentence: {l}");
            C(!Lines(d, "texts").Concat(Lines(d, "titles")).Any(l => Regex.IsMatch(l, @"\{(SILVER|KIND|WHO|WHY|FISH|ANIMAL)\}")), $"{k}'s arrival letter uses only the camps' common words");
            C(camps.Contains("\"" + k + "\""), $"{k} can be brought from the dev action (R8CCamps.Kinds)");
            C(facts.Contains("\"them:camp:" + k.Replace("Rimfolk_Camp_", "") + "\""), $"{k} has its facts tag");
            // Every ask does something on the map or for the colony: none is words alone.
            foreach (var a in d.Element("asks")?.Elements("li") ?? Enumerable.Empty<XElement>())
                C(a.Element("effects")?.Elements("li").Any() == true, $"{k}'s ask {(string)a.Element("key")} has effects");
        }
        C(!Regex.IsMatch(camps, @"Scribe_Collections") && !Regex.IsMatch(world, @"Scribe_Collections"), "nothing new kept in a saved collection: each camp's state is a few values, each world event's its flags");
        C(camps.Contains("[DebugAction(\"Rimfolk\", \"Round 8:") && world.Contains("[DebugAction(\"Rimfolk\", \"Round 8:"), "the dev actions bring each camp and start each world event");
        // R8C-C1.
        var mahouts = Def("CampKindDef", "Rimfolk_Camp_Mahouts");
        C(mahouts?.Descendants("li").Any(li => li.Value == "AEXP_IndianElephant" && (string)li.Attribute("MayRequire") == "vanillaexpanded.vanillaanimalsexpanded") == true
          && mahouts.Descendants("li").Any(li => li.Value == "Elephant" && li.Attribute("MayRequire") == null), "R8C-C1: their elephant from the player's mods first, softly, the game's after");
        C(camps.Contains("Lands.Of(map).Contains(\"jungle\")") && camps.Contains("BiomeAnimals.Of(map.Biome)"), "R8C-C1: on jungle land or where the land's own animals include an elephant");
        C(camps.Contains("\"Rimfolk_R8C_CampBatheBeast\"") && camps.Contains("\"Rimfolk_R8C_CampWorkBeast\"") && campDefs.Contains("<holdTarget>true</holdTarget>"),
            "R8C-C1: their elephant worked by the picket or bathed at the water, standing for it");
        // R8C-C2.
        var wells = Def("CampKindDef", "Rimfolk_Camp_WellDiggers");
        C(Lines(wells, "situationKinds").Contains("drought") && camps.Contains("LandClimate.SeasonNow(map).kind == SeasonKind.Dry") && camps.Contains("YearKind.Drought")
          && camps.Contains("Lands.Of(map).Contains(\"desert\")"), "R8C-C2: the desert, the land's dry season and drought year, the region's drought");
        C(camps.Contains("\"PrimitiveWell\"") && camps.Contains("IsResearchFinished") && camps.Contains("GenConstruct.CanPlaceBlueprintAt(well") && camps.Contains("TerrainDefOf.WaterShallow"),
            "R8C-C2: Dubs Bad Hygiene's well only where the colony could build it, else a water hole");
        C(camps.Contains("\"CC_R8C_Well_Refund\"") && camps.Contains("public override void Leaving(Camp c)"), "R8C-C2: the fee back if they never start");
        C(camps.Contains("!t.natural || t.IsWater") && camps.Contains("home[c]) return false"), "R8C-C2: dug only on natural ground out of the colony's home ground");
        // R8C-C3.
        var snow = Def("CampKindDef", "Rimfolk_Camp_SnowCrew");
        C((string)snow?.Element("winter") == "true" && (string)snow.Element("wearSet") == "Rimfolk_CampWear_Winter" && Lines(snow, "situationKinds").Contains("weather"),
            "R8C-C3: winter folk in their winter clothes, more often in the region's hard winter");
        C(camps.Contains("GetNamedSilentFail(\"ClearSnow\")") && camps.Contains("ch.kind == SeasonKind.Snowy") && camps.Contains("Zone_Growing") && camps.Contains("x.Roofed(map)"),
            "R8C-C3: the game's own snow clearing, never a field or under a roof; the land's snowy season");
        // R8C-C4.
        var seine = Def("CampKindDef", "Rimfolk_Camp_Seiners");
        C(camps.Contains("Lands.Of(map).Contains(\"coast\")") && camps.Contains("\"Ocean\"") && camps.Contains("FishingUtility.GetCatchesFor") && camps.Contains("Notify_Fished"),
            "R8C-C4: on the coast, the sea's own fish, its stock going down by the haul");
        C(camps.Contains("QWPCamps.SplashBurst(") && camps.Contains("FleckMaker.WaterSplash"), "R8C-C4: Quiet Wonders' splashes at the haul (Integrations/QWPCamps.cs), the game's own after");
        C(seine?.Element("asks")?.Elements("li").Any(a => (string)a.Element("key") == "haul" && (string)a.Element("needs") == "evening"
                                                       && a.Descendants("li").Any(li => (string)li.Attribute("Class") == "ColonyCouncil.DilemmaEffect_Gathering")) == true,
            "R8C-C4: the colony's people go over in the evening to haul with them");
        // R8C-C5.
        C(camps.Contains("AnimalPenUtility.NeedsToBeManagedByRope(a)") && camps.Contains("a.training.Train(td, trainer)") && camps.Contains("CanAssignToTrain(td, out bool visible)"),
            "R8C-C5: one of the colony's animals that walks free, taught the game's own next lesson");
        C(camps.Contains("\"CC_R8C_School_Refund\""), "R8C-C5: the fee back if it is never brought");

        // ================= The world events =================

        var events = new Dictionary<string, string>
        {
            ["Rimfolk_WS_Whale"] = "SituationWorker_R8CWhale", ["Rimfolk_WS_DustRoad"] = "SituationWorker_R8CDustRoad", ["Rimfolk_WS_SeedCorn"] = "SituationWorker_R8CSeedCorn",
            ["Rimfolk_WS_WinterKill"] = "SituationWorker_R8CWinterKill", ["Rimfolk_WS_ColdHearths"] = "SituationWorker_R8CHearths", ["Rimfolk_WS_Fruiting"] = "SituationWorker_R8CFruiting"
        };
        var kindsSeen = new HashSet<string>(defs.SelectMany(d => d.Root.Elements("ColonyCouncil.WorldSituationDef")).Where(e => !events.ContainsKey((string)e.Element("defName")))
            .Select(e => (string)e.Element("kind")).Where(k => k != null));
        foreach (var (e, worker) in events)
        {
            var d = Def("WorldSituationDef", e);
            C(d != null && (string)d.Element("workerClass") == "ColonyCouncil." + worker && world.Contains("class " + worker + " : SituationWorker_Variety"),
                $"{e} is a world event of its people's age ({worker})");
            if (d == null) continue;
            C(Lines(d, "texts").Count >= 4 && Lines(d, "titles").Count >= 2 && Lines(d, "summaries").Count >= 1 && d.Element("endings")?.Elements("li").Count() >= 2,
                $"{e} has its letters, titles, what it means and its endings");
            C(kindsSeen.Add((string)d.Element("kind")), $"{e} has a kind of its own, not one of the region's others");
            foreach (var t in VarietyMath.TheirAgeTags)
            {
                C(Lines(d, "names").Any(l => Tags(l).Contains(t)), $"{e} has a name in the {t} age's form");
                C(Lines(d, "texts").Any(l => Tags(l).Contains(t)), $"{e} has a letter in the {t} age's form");
            }
            foreach (var l in Lines(d, "theirs").Concat(Lines(d, "theirEnds")))
                C(WorldHomeMath.ForAPeople(Tags(l)), $"{e}'s own paragraph names a people: {l.Substring(0, Math.Min(40, l.Length))}");
            C(world.Contains("\"" + e + "\""), $"{e} can be started from the dev action");
            // No countdown in the words, and no god named.
            foreach (var l in d.Descendants("li").Where(x => !x.HasElements).Select(x => x.Value))
                C(!Regex.IsMatch(l, @"\bin (\d+|two|three|four|five|six|seven) days\b") && !Regex.IsMatch(l, @"\{GOD\}"), $"{e}: no countdown or god in '{l.Substring(0, Math.Min(40, l.Length))}'");
            // Every beat's question has an answer with a real effect besides the refusal.
            foreach (var b in d.Element("beats")?.Elements("li") ?? Enumerable.Empty<XElement>())
            {
                var opts = b.Element("options")?.Elements("li").ToList();
                if (opts == null) continue;
                C(opts.Count >= 3 && opts.Take(opts.Count - 1).All(o => o.Element("effects")?.Elements("li").Any() == true), $"{e}/{(string)b.Element("key")}: every answer but the refusal does something");
            }
        }
        // The lands and the times the round fills.
        C(world.Contains("protected override bool CanHappen(Map map) => Lands.Of(map).Contains(\"coast\");"), "R8C-W1: only on the coast");
        C(world.Contains("protected override bool CanHappen(Map map) => Lands.Of(map).Contains(\"desert\");"), "R8C-W2: only on desert land");
        C(Lines(Def("WorldSituationDef", "Rimfolk_WS_SeedCorn"), "after").SequenceEqual(new[] { "Council_WS_Drought" }), "R8C-W3: after the region's drought (the land's drought year starts it)");
        var kill = Def("WorldSituationDef", "Rimfolk_WS_WinterKill");
        C(Lines(kill, "after").SequenceEqual(new[] { "Council_WS_HardWinter" }) && Lines(kill, "seasons").Contains("Spring"), "R8C-W4: in the spring after the region's hard winter");
        C(Code("Weather/LandClimate.cs").Contains("def = \"Council_WS_Drought\"") && Code("Weather/LandClimate.cs").Contains("def = \"Council_WS_HardWinter\""),
            "the land's own climate starts the drought and the hard winter these follow");
        C(worldDefs.Contains("<showIf><li>stock</li></showIf>") && world.Contains("s.Set(\"stock\")") && world.Contains("PawnRelationDefOf.Bond") && world.Contains("CanReachMapEdge"),
            "R8C-W4: a pair offered only when the colony can spare one that walks free, never a bonded beast");
        C(world.Contains("lord.CanAddPawn(a)") && world.Contains("new LordJob_ExitMapBest(") && world.Contains("Lords.Leave(a)"),
            "R8C-W4: the pair sold go home with the herders' group, or off the land on their own; never left on the colony's land as theirs");
        var hearths = Def("WorldSituationDef", "Rimfolk_WS_ColdHearths");
        C(Lines(hearths, "seasons").Contains("Winter") && world.Contains("map.mapTemperature.OutdoorTemp < 0f"), "R8C-W5: in winter, with the colony's own land below freezing");
        C(world.Contains("Lands.Of(map).Contains(\"jungle\")") && world.Contains("!k.race.race.predator") && world.Contains("\"Macaw\"") && world.Contains("\"AEXP_Tapir\""),
            "R8C-W6: on jungle land; the forest's animals, never a hunter of them");
        // Harm: none of these hurts anyone.
        C(!camps.Contains("Harm.") && !world.Contains("Harm."), "nothing in the round hurts anyone");
        // The words the code asks for are there.
        foreach (Match m in Regex.Matches(camps + world, "\"(CC_R8C_[A-Za-z_]+)\""))
            C(keyed.Contains("<" + m.Groups[1].Value + ">"), $"the words for {m.Groups[1].Value}");
        // The Almanac's pages tell of them.
        C(File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Camps.xml")).Contains("Mahouts, well-diggers"), "the camps' Almanac page tells of the round's camps");
        C(File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_WorldSituations.xml")).Contains("A whale on the shore, the dust road"), "the world events' Almanac page tells of the round's world events");
        return n;
    }
}
