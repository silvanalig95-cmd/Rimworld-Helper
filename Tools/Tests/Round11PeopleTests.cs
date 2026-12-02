using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 11, the people (docs/content-round-11-people.md; the player's word of 2 December 2026, "do another large content
/// expansion &amp; review &amp; improvement"). The rules without game types (Arcs/Round11PeopleMath.cs), and the defs and code:
/// four personal stories, four wishes, three life goals, three ambitions, three callers at the gate and two dreams that change
/// something. The round's own rule: a reward in the game, not a mood (a bed and its crop, an animal trained, a seat, a prisoner
/// won over, a floor laid, a friend made, food brought in, a carving given, a skill marked, a field, a student, a piece of art,
/// goods and goodwill), with a mood small and short at most. Each on a frame and a worker that exist, playing out on the map
/// where the words say so; every age's form; plain words where the plain rule holds and the flavour style where it doesn't;
/// no countdowns and no god; nothing read by kin; nobody hurt; Quiet Wonders' effects with the game's own as the fallback; the
/// game's defs read by name from the player's active mods; nothing saved of its own.
/// </summary>
public static class Round11PeopleTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 11 people: " + what);
        }

        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string[] Tones = { "plain", "warm", "blunt", "cheerful", "gloomy", "cold" };
        IEnumerable<string> Lines(XElement e) =>
            e == null ? Enumerable.Empty<string>() : e.Elements().Where(t => Tones.Contains(t.Name.LocalName)).SelectMany(t => t.Elements("li").Select(l => l.Value));
        bool Countdown(string s) => Regex.IsMatch(s, @"\bin (\d+|a|two|three|four|five|six) (days?|hours?)\b") || Regex.IsMatch(s, @"\b\d+ (days?|hours?)\b");
        var godNames = new[] { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Tamiu", "Helios", "Selene", "Murmur", "Revel", "Hush", "Ducat", "Undertow" };
        bool NoGod(string s) => !godNames.Any(g => Regex.IsMatch(s, @"\b" + g + @"\b")) && !Regex.IsMatch(s, @"\b(gods?|church|temple|priest|monks?|pray\w*)\b", RegexOptions.IgnoreCase);
        bool Flavour(string s) => !s.Contains('—') && !Countdown(s) && NoGod(s) && s.Count(ch => ch == '!') <= 1;
        bool Plain(string s) => Flavour(s) && !s.Contains('!');
        string[] Eras = { "tribal", "medieval", "industrial", "spacer" };
        bool HasEras(IEnumerable<string> lines) => Eras.All(e => lines.Any(l => Regex.IsMatch(l, @"^\[[^\]]*\b" + e + @"\b")));
        var allDefs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f).Root!).ToList();
        var thoughts = allDefs.SelectMany(d => d.Elements("ThoughtDef")).GroupBy(Name).ToDictionary(g => g.Key, g => g.First());
        string code = Code("Arcs/Round11People.cs");
        string math = Code("Arcs/Round11PeopleMath.cs");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round11_People.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);

        // ================= The rules =================

        C(R11PMath.GardenGrower(4, false) && R11PMath.GardenGrower(2, true) && !R11PMath.GardenGrower(3, false) && !R11PMath.GardenGrower(1, true),
            "the kitchen garden: a grower of 4 or more, or keen and learning");
        C(R11PMath.GardenPair(3, 5, -4) && !R11PMath.GardenPair(2, 30, 30) && !R11PMath.GardenPair(8, 4, 30) && !R11PMath.GardenPair(8, 30, -5),
            "the kitchen garden: a cook of 3 or more the grower likes, who doesn't dislike the grower");
        C(R11PMath.GardenSeason(true, false, true) && R11PMath.GardenSeason(false, true, true) && !R11PMath.GardenSeason(true, false, false) && !R11PMath.GardenSeason(false, false, true),
            "the kitchen garden: in spring, or where it is always summer, while things grow outside");
        C(R11PMath.GardenSown(6, 12) && !R11PMath.GardenSown(5, 12) && !R11PMath.GardenSown(0, 0), "the kitchen garden: sown once half the bed has its crop");
        C(R11PMath.GardenRipe(4, 12) && !R11PMath.GardenRipe(3, 12) && R11PMath.GardenRipe(2, 6) && !R11PMath.GardenRipe(1, 3) && !R11PMath.GardenRipe(5, 0),
            "the kitchen garden: ready when a third of the bed stands ripe, two at least");
        C(R11PMath.GardenBroughtIn(true, 4, 12) && !R11PMath.GardenBroughtIn(true, 5, 12) && !R11PMath.GardenBroughtIn(false, 0, 12),
            "the kitchen garden: brought in once nearly grown and two in three gone, never a bed that died young");
        C(R11PMath.ReadGardenKey(R11PMath.GardenKey(17, "Plant_Potato"), out int zid, out string zp) && zid == 17 && zp == "Plant_Potato"
          && !R11PMath.ReadGardenKey("", out _, out _) && !R11PMath.ReadGardenKey("x|Plant_Rice", out _, out _) && !R11PMath.ReadGardenKey("3|", out _, out _)
          && !R11PMath.ReadGardenKey("-2|Plant_Rice", out _, out _), "the kitchen garden's key keeps the bed's zone and its crop");
        C(R11PMath.GardenCropScore(true, false, false, true, false, 5f) > R11PMath.GardenCropScore(true, false, false, false, false, 5f)
          && R11PMath.GardenCropScore(true, false, false, true, false, 5f) > R11PMath.GardenCropScore(true, false, false, true, true, 5f)
          && R11PMath.GardenCropScore(true, false, false, true, false, 4f) > R11PMath.GardenCropScore(true, false, false, true, false, 10f)
          && R11PMath.GardenCropScore(false, false, false, true, false, 5f) < 0f && R11PMath.GardenCropScore(true, true, false, true, false, 5f) < 0f
          && R11PMath.GardenCropScore(true, false, true, true, false, 5f) < 0f && R11PMath.GardenCropScore(true, false, false, true, false, 25f) < 0f,
            "the kitchen bed's crop: food, never a drug or a tree or a slow crop; a vegetable, a new one and a quick one first");
        C(R11PMath.HoundHunter(4, true) && !R11PMath.HoundHunter(3, true) && !R11PMath.HoundHunter(12, false), "a hound for the hunt: a hunter who can hit something");
        C(R11PMath.HoundAnimal(true, false, false, true, false) && !R11PMath.HoundAnimal(false, false, false, true, false) && !R11PMath.HoundAnimal(true, true, false, true, false)
          && !R11PMath.HoundAnimal(true, false, true, true, false) && !R11PMath.HoundAnimal(true, false, false, false, false) && !R11PMath.HoundAnimal(true, false, false, true, true),
            "a hound: the colony's own, no one else's (master or bond), able to learn to go when sent and not knowing it yet");
        C(R11PMath.SeatBuilder(5, 10f) && !R11PMath.SeatBuilder(4, 40f) && !R11PMath.SeatBuilder(9, 9f), "a seat outside: a builder of 5 or more, here ten days");
        C(R11PMath.SeatSeason(true, false) && R11PMath.SeatSeason(false, true) && !R11PMath.SeatSeason(false, false), "a seat outside: in summer, or where it is always summer");
        C(R11PMath.SeatScore(true, true, 2, 1, true, 60f) > R11PMath.SeatScore(true, true, 1, 1, false, 20f) && R11PMath.SeatScore(true, true, 1, 1, false, 20f) > R11PMath.SeatScore(true, true, 1, 1, false, 200f)
          && R11PMath.SeatScore(false, true, 1, 1, true, 10f) < 0f && R11PMath.SeatScore(true, false, 1, 1, true, 10f) < 0f && R11PMath.SeatScore(true, true, 2, 2, true, 10f) < 0f,
            "the seat: something to sit on the colony can build, small, a bench first, the cheaper the better");
        C(R11PMath.BenchName("VFE_ParkBench", null) && R11PMath.BenchName("Something", "park bench") && !R11PMath.BenchName("Stool", "stool") && !R11PMath.BenchName(null, null),
            "a bench known by its name, the game's or a mod's");
        C(R11PMath.OddSeat("Throne", null) && R11PMath.OddSeat("DBHSaunaSeating", "Sauna seating") && R11PMath.OddSeat("Pew", "pew") && R11PMath.OddSeat("KneelPillow", null)
          && !R11PMath.OddSeat("VFEPD_AP_ParkBench_Functional", "park bench, functional") && !R11PMath.OddSeat("Stool", "stool") && !R11PMath.OddSeat(null, null),
            "never a throne, a kneeling cushion, a sauna's bench, a pew or a toilet for an evening outside");
        C(R11PMath.Talker(5, false, true) && R11PMath.Talker(3, true, true) && !R11PMath.Talker(9, true, false) && !R11PMath.Talker(4, false, true),
            "talked round: a warden who talks well, or keenly");
        C(Math.Abs(R11PMath.ResistanceAfter(20f) - 14f) < 0.01f && Math.Abs(R11PMath.ResistanceAfter(5f) - 3f) < 0.01f && R11PMath.ResistanceAfter(1f) == 0f
          && R11PMath.ResistanceAfter(0f) == 0f && R11PMath.ResistanceAfter(float.NaN) == 0f, "talked round: the first visits take a share of the resistance off, never below nothing");
        C(R11PMath.PathWorth(10, 8) && R11PMath.PathWorth(50, 30) && !R11PMath.PathWorth(9, 9) && !R11PMath.PathWorth(51, 40) && !R11PMath.PathWorth(20, 7),
            "a path to the fields: a long enough way with enough bare ground, never one too long to lay");
        C(R11PMath.PathLaid(8, 10) && !R11PMath.PathLaid(7, 10) && !R11PMath.PathLaid(0, 0), "a path laid: four in five of its cells");
        C(R11PMath.Guide(30f, 4, false) && R11PMath.Guide(40f, 0, true) && !R11PMath.Guide(29f, 15, true) && !R11PMath.Guide(60f, 3, false), "shown round: an old hand who talks well enough");
        C(R11PMath.Newcomer(0f) && R11PMath.Newcomer(6f) && !R11PMath.Newcomer(6.5f) && !R11PMath.Newcomer(-1f), "shown round: someone who came in the last few days");
        C(R11PMath.FruitWorth(6) && !R11PMath.FruitWorth(5) && R11PMath.FruitIn(2, 6) && !R11PMath.FruitIn(3, 6) && !R11PMath.FruitIn(0, 0), "fruit from the wild: six ripe or more, in when two in three are picked");
        C(R11PMath.FruitSeason(true, false, false) && R11PMath.FruitSeason(false, true, false) && R11PMath.FruitSeason(false, false, true) && !R11PMath.FruitSeason(false, false, false),
            "fruit from the wild: summer and autumn, or where it is always summer");
        C(R11PMath.GiftArtist(4, false) && R11PMath.GiftArtist(2, true) && !R11PMath.GiftArtist(3, false) && R11PMath.GiftFondness >= 15, "something made for a friend: an artist, and a friend they think a lot of");
        C(R11PMath.BlocksName("Granite") == "BlocksGranite" && R11PMath.BlocksName(null) == null, "the land's own stone: its blocks by the game's name when its chunk doesn't say");

        // ================= The code =================

        foreach (Match m in Regex.Matches(code + "\n" + math, @"\b(?:public|internal|private)\s+(?:static\s+|abstract\s+|sealed\s+)*class\s+(\w+)"))
            C(m.Groups[1].Value.StartsWith("R11P"), $"the class {m.Groups[1].Value} carries the round's prefix");
        C(!Regex.IsMatch(code + math, @"Scribe_|Sched\.|:\s*GameComponent\b|MapComponent|HarmonyPatch"), "nothing saved of its own, no schedule and no patch of its own");
        C(!Regex.IsMatch(code, @"Harm\.|TakeDamage\(|HediffMaker|StartSocialFight|\bMentalState\b|DrillBouts"), "nobody is hurt by the round's own code");
        C(!Regex.IsMatch(code, @"ArcUtil\.(Kin|Closest|Closeness)\(|Family\.|familyByBlood|Partners\("), "the colony is the family: nobody chosen by kin, only by work, skill and opinion");
        C(!Regex.IsMatch(code, @"TryTakeOrderedJob|StartJob\(|jobs\.") , "no job forced on anyone: the game's own work, the play-outs' and the frames' own plans do it");
        C(code.Contains("QuietWondersFx.Scatter(map, QWPMath.BuildDust") && code.Contains("if (shown == 0) FleckMaker.ThrowDustPuffThick(") && code.Contains("R9PLives.Sparkle(") && code.Contains("R9PLives.SetDown("),
            "what the round shows on the map is Quiet Wonders' (dust, sparkles), with the game's own as the fallback when it shows nothing");
        C(code.Contains("Sowing.MakeZone(map, plant, cells)") && code.Contains("Sowing.NewGround(map, crop, cells)") && code.Contains("Avail.IsWorkstationFor(b.def, SkillDefOf.Cooking)"),
            "the kitchen bed and the new field: the planning helper's own zones, by the colony's own cooking bench (a stove, a campfire, a mod's)");
        C(code.Contains("sowResearchPrerequisites") && code.Contains("sowMinSkill") && code.Contains("DefDatabase<ThingDef>.AllDefsListForReading") && !Regex.IsMatch(code, "\"Plant_"),
            "the crop: any food crop of the game's or a mod's the colony may sow now, never a fixed def");
        C(code.Contains("SetWantedRecursive(") && code.Contains("followFieldwork = true") && code.Contains("playerSettings.Master == null") && code.Contains("YearFour.CanLearn("),
            "the hound: the game's own training wanted, its master only when it has none, and it follows its master out to work");
        C(code.Contains("isSittable") && code.Contains("Avail.CanBuild(d, map)") && code.Contains("GenConstruct.PlaceBlueprintForBuild(seat, c, map, Rot4.South, Faction.OfPlayer, stuff)") && !Regex.IsMatch(code, "\"(Stool|DiningChair|Bench)\""),
            "the seat: something to sit on of the game's or a mod's the colony can build, marked out for its own builders");
        C(code.Contains("PrisonerInteractionModeDefOf.AttemptRecruit") && code.Contains("guest.Recruitable") && code.Contains("R11PMath.ResistanceAfter("),
            "talked round: only a prisoner the colony means to win over, a share of the resistance off after the first visits");
        C(code.Contains("PathFloor(map, bare)") && code.Contains("GenConstruct.PlaceBlueprintForBuild(floor, c, map, Rot4.North, Faction.OfPlayer, null)"),
            "the path: a floor the colony can build and pay for that lies on the way, stone first, marked out for its own builders (the second review of the lives)");
        C(code.Contains("DesignationDefOf.HarvestPlant") && code.Contains("!p.sown") && code.Contains("h.ingestible.HumanEdible") && code.Contains("!p.def.plant.IsTree"),
            "fruit from the wild: any wild plant the game harvests for food, never a tree, marked for the game's own harvest");
        C(code.Contains("\"@Carving|@SmallArt|SculptureSmall\"") && code.Contains("maker = PlayWho.A") && code.Contains("forWhom = PlayWho.B"),
            "something made for a friend: a carving of the colony's age, made by the one who asked and carried over by hand");
        C(code.Contains("Find.World.NaturalRockTypesIn(map.Tile)") && code.Contains("mineableThing") && code.Contains("butcherProducts"),
            "the stonemason's blocks: the land's own rock, whatever it is, a mod's too");
        C(code.Contains("StartMentorship(t, s, skill)") && code.Contains("new DilemmaEffect_Lesson") && code.Contains("ArtBenches.Of(map)") && code.Contains("bill.SetPawnRestriction(artist)"),
            "the ambitions: a real mentorship with its first lesson on the map; a bill at the art bench for the best artist");
        foreach (Match m in Regex.Matches(code, "\"(CC_R11P_[A-Za-z_]+)\""))
            C(keyed.ContainsKey(m.Groups[1].Value), $"the key {m.Groups[1].Value} has its words");
        foreach (var k in keyed.Keys)
        {
            if (k.StartsWith("CC_Asp_Spark_thought_"))
                C(allDefs.Any(d => d.Descendants("li").Any(li => li.Value == "thought:" + k.Substring("CC_Asp_Spark_thought_".Length))), $"the key {k} names a memory that sparks a life goal");
            else C(Regex.IsMatch(code, "\"" + k + "\"") || allDefs.Any(d => d.ToString().Contains(k)), $"the key {k} is used");
            C(Plain(keyed[k]) && !Countdown(keyed[k]), $"{k}: plain words");
        }

        // ================= The defs read by name, from the player's active mods =================

        var active = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var cols = line.Split('\t');
                if (cols.Length >= 4 && cols[3] == "yes") active.Add(cols[0] + "|" + cols[1]);
            }
        }
        foreach (var (type, name) in new[]
                 {
                     ("WorkTypeDef", "Warden"), ("WorkTypeDef", "Hunting"), ("WorkTypeDef", "Growing"), ("WorkTypeDef", "Construction"), ("WorkTypeDef", "Art"),
                     ("WorkTypeDef", "Cooking"), ("RecordDef", "KillsAnimals"), ("RecordDef", "PrisonersChatted"), ("RecordDef", "PlantsHarvested"),
                     ("TrainableDef", "Release"), ("TrainableDef", "Obedience"), ("ThingDef", "BlocksGranite"), ("ThingDef", "WoodLog"), ("ThingDef", "SculptureSmall"),
                     ("PrisonerInteractionModeDef", "ReduceResistance"), ("PrisonerInteractionModeDef", "AttemptRecruit")
                 })
            C(active.Contains(type + "|" + name), $"{type} {name} is in the player's active mods");

        // ================= Personal stories =================

        var arcFile = Defs("ArcDefs/Rimfolk_Round11_Lives_Arcs.xml");
        var arcs = arcFile.Elements("ColonyCouncil.ArcDef").ToList();
        C(arcs.Count == 4, $"four personal stories ({arcs.Count})");
        var talks = arcFile.Elements("InteractionDef").Select(Name).ToHashSet();
        var skillOf = new Dictionary<string, string>
        {
            { "Rimfolk_R11P_Arc_KitchenGarden", "SkillDefOf.Plants" }, { "Rimfolk_R11P_Arc_Hound", "SkillDefOf.Animals" },
            { "Rimfolk_R11P_Arc_Seat", "SkillDefOf.Construction" }, { "Rimfolk_R11P_Arc_TalkedRound", "SkillDefOf.Social" }
        };
        // What stays when a story ends: the game's own things, practice, ties, the frame's scenes.
        var keeps = new HashSet<string> { "DilemmaEffect_Gathering", "ArcEffect_Tie", "ArcEffect_Passion", "ArcEffect_AnimalBond" };
        foreach (var a in arcs)
        {
            string name = Name(a);
            C(skillOf.ContainsKey(name), $"{name}: one of the round's four");
            string worker = ((string)a.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            var body = Regex.Match(code, @"class " + worker + @"\b[\s\S]*?(?=\n    /// <summary>|\n    // ====|$)").Value;
            C(worker.StartsWith("R11PArcWorker_") && body.Length > 0, $"{name}: its worker {worker} is the round's");
            if (skillOf.TryGetValue(name, out var sk)) C(body.Contains("skill = " + sk), $"{name}: about {sk.Replace("SkillDefOf.", "")}");
            var stages = a.Element("stages")!.Elements("li").ToList();
            C(stages.Count >= 3 && stages.Count <= 5, $"{name}: three to five stages");
            foreach (var g in stages.Select(s => s.Element("gate")).Where(g => g != null))
            {
                string kind = (string)g!.Element("kind") ?? "Time";
                if (kind == "Talk") C(talks.Contains((string)g.Element("talk") ?? ""), $"{name}: its talk is the round's");
                if (kind == "Custom") C(body.Contains("override bool CustomGate"), $"{name}: its custom gate is answered by its worker");
                if (kind == "Record") C(new[] { "KillsAnimals", "PrisonersChatted" }.Contains((string)g.Element("record")), $"{name}: a record of the game's own");
            }
            var all = a.Descendants("li").Where(l => !l.HasElements).Select(l => l.Value).ToList();
            C(all.All(Flavour), $"{name}: the flavour style, no em dash, no countdown, no god");
            C(HasEras(stages.SelectMany(s => Lines(s.Element("journal")))), $"{name}: lines in every age's form");
            var end = stages.Last().Element("effects")?.Elements("li").ToList() ?? new List<XElement>();
            bool real = end.Any(e => keeps.Contains(Cls(e))) || end.Any(e => Cls(e) == "DilemmaEffect_Thought" && thoughts.TryGetValue((string)e.Element("thought"), out var t)
                                                                                 && t.Descendants().Any(x => x.Name.LocalName == "li" && ((string)x.Attribute("Class") ?? "").EndsWith("RewardInstead")));
            C(real, $"{name}: ends in something the game keeps (practice, a tie, a scene), not only a mood");
            foreach (var e in end.Where(e => Cls(e) == "DilemmaEffect_Thought"))
                C(thoughts.ContainsKey((string)e.Element("thought") ?? ""), $"{name}: its memory {(string)e.Element("thought")} exists");
        }
        C(arcs.Any(a => a.Descendants("li").Any(l => Cls(l) == "R11PEffect_Hound")), "the hound is taken in hand as the story begins (its first stage's effect)");

        // ================= Wishes =================

        var wishes = Defs("WishDefs/Rimfolk_Round11_Lives_Wishes.xml").Elements("ColonyCouncil.WishDef").ToList();
        C(wishes.Count == 4, $"four wishes ({wishes.Count})");
        foreach (var w in wishes)
        {
            string name = Name(w);
            string worker = ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(worker.StartsWith("R11PWishWorker_") && code.Contains("class " + worker + " "), $"{name}: its worker {worker} is the round's");
            C(thoughts.ContainsKey((string)w.Element("grantedThought") ?? ""), $"{name}: its memory when granted exists");
            var lines = Lines(w.Element("request")).Concat(Lines(w.Element("thanks"))).Concat(Lines(w.Element("expired"))).ToList();
            C(lines.Count >= 12 && lines.All(Flavour), $"{name}: the flavour style, no em dash, no countdown, no god");
            C(HasEras(Lines(w.Element("request"))), $"{name}: asked in every age's form");
            C(!string.IsNullOrEmpty((string)w.Element("fulfilledWhen")) && !Countdown((string)w.Element("fulfilledWhen")), $"{name}: says when it comes true, without a countdown");
        }

        // ================= The memories: a reward in the game, a mood small and short at most =================

        foreach (var t in Defs("ThoughtDefs/Rimfolk_Round11_Lives_Thoughts.xml").Elements("ThoughtDef"))
        {
            string name = Name(t);
            float mood = t.Descendants("baseMoodEffect").Select(x => float.Parse(x.Value, System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(0f).Max();
            float days = float.Parse((string)t.Element("durationDays") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            bool instead = t.Descendants("li").Any(x => ((string)x.Attribute("Class") ?? "").EndsWith("RewardInstead"));
            bool opinion = t.Descendants("baseOpinionOffset").Any();
            C(mood <= 2f && (mood == 0f || days <= 4f), $"{name}: a mood small and short at most ({mood} for {days} days)");
            C(mood == 0f || !instead, $"{name}: either practice or a small mood, never both");
            C(instead || opinion || mood > 0f, $"{name}: gives something (practice, an opinion, or a small mood)");
            foreach (var d in t.Descendants("description")) C(Plain(d.Value), $"{name}: plain words");
        }

        // ================= Life goals =================

        var goals = Defs("AspirationDefs/Rimfolk_Round11_Lives_Aspirations.xml").Elements("ColonyCouncil.AspirationDef").ToList();
        C(goals.Count == 3 && goals.All(g => (string)g.Element("workerClass") == "ColonyCouncil.AspirationWorker_Skill"), "three life goals on the skill worker, so each marks its skill");
        C(goals.Select(g => (string)g.Element("skill")).OrderBy(s => s).SequenceEqual(new[] { "Animals", "Crafting", "Plants" }), "the life goals: growing, crafting and animals, which had no skill goal");
        foreach (var g in goals)
        {
            string name = Name(g);
            C((string)g.Element("who")?.Element("passion") == (string)g.Element("skill"), $"{name}: for one with a passion for it");
            foreach (var s in g.Element("sparks")?.Elements("li") ?? Enumerable.Empty<XElement>())
            {
                string th = s.Value.Replace("thought:", "");
                C(thoughts.ContainsKey(th) && keyed.ContainsKey("CC_Asp_Spark_thought_" + th), $"{name}: its spark {th} exists and has its words");
            }
            var lines = Lines(g.Element("chosen")).Concat(Lines(g.Element("achieved"))).ToList();
            C(lines.All(Flavour) && HasEras(Lines(g.Element("chosen"))), $"{name}: the flavour style, in every age's form");
        }

        // ================= Ambitions =================

        var ambitions = Defs("AmbitionDefs/Rimfolk_Round11_Lives_Ambitions.xml").Elements("ColonyCouncil.AmbitionDef").ToList();
        C(ambitions.Count == 3, $"three ambitions ({ambitions.Count})");
        C(ambitions.Select(a => (string)a.Descendants("skill").FirstOrDefault()).OrderBy(s => s).SequenceEqual(new[] { "Artistic", "Crafting", "Plants" }),
            "the ambitions count the colony's depth in growing, crafting and art, which no ambition did");
        foreach (var a in ambitions)
        {
            string name = Name(a);
            var effects = a.Element("achievedEffects")?.Elements("li").Select(Cls).ToList() ?? new List<string>();
            C(effects.Any(e => e.StartsWith("R11PEffect_")) && effects.Any(e => e.StartsWith("R11PEffect_") && code.Contains("class " + e + " : DilemmaEffect")),
                $"{name}: ends with something the colony keeps (the round's own effect)");
            C(effects.Contains("DilemmaEffect_Toast") && !string.IsNullOrEmpty((string)a.Element("dayLabel")), $"{name}: its scene on the map and its day on the calendar");
            var lines = Lines(a.Element("pitch")).Concat(Lines(a.Element("achieved"))).ToList();
            C(lines.All(Flavour) && HasEras(Lines(a.Element("pitch"))), $"{name}: the flavour style, pitched in every age's form");
            C(Lines(a.Element("achieved")).All(l => !l.StartsWith("[")), $"{name}: achieved lines carry no tags");
        }

        // ================= Dreams =================

        var dreams = Defs("DreamDefs/Rimfolk_Round11_Dreams.xml").Elements("ColonyCouncil.DreamDef").ToList();
        var wishNames = wishes.Select(Name).ToHashSet();
        C(dreams.Count == 2 && dreams.All(d => wishNames.Contains((string)d.Element("wish") ?? "")), "two dreams, each leaving a wish of the round the council can grant");
        foreach (var d in dreams)
        {
            var lines = Lines(d.Element("lines")).ToList();
            C(lines.Count >= 8 && lines.All(l => Plain(Regex.Replace(l, @"^\[[^\]]*\]\s*", ""))) && lines.Any(l => l.StartsWith("[lowtech]")) && lines.Any(l => l.StartsWith("[!lowtech]")),
                $"{Name(d)}: plain first-person lines in every voice and both ages' forms");
        }

        // ================= Callers at the gate =================

        var callers = Defs("IncidentDefs/Rimfolk_Round11_Visitors_Callers.xml").Elements("IncidentDef").ToList();
        C(callers.Count == 3, $"three callers at the gate ({callers.Count})");
        foreach (var c in callers)
        {
            string name = Name(c);
            C((string)c.Element("workerClass") == "ColonyCouncil.HappeningWorker_Setting", $"{name}: told from data");
            var ext = c.Descendants("li").First(l => Cls(l) == "HappeningExtension");
            var setting = c.Descendants("li").First(l => Cls(l) == "HappeningSetting");
            C((string)setting.Element("visitor") == "true" && (string)setting.Element("people") == "own", $"{name}: a visitor of a people of about the colony's own age");
            var texts = ext.Element("texts")!.Elements("li").Select(x => x.Value).ToList();
            C(HasEras(texts) && texts.Any(t => !t.StartsWith("[")) && texts.All(Plain), $"{name}: opens in every age's form, plain words");
            var options = ext.Element("options")!.Elements("li").ToList();
            int def = int.Parse((string)ext.Element("defaultOption") ?? "-1");
            C(def >= 0 && def < options.Count && options[def].Descendants("li").Any(l => Cls(l) == "DilemmaEffect_SendAway"), $"{name}: silence sends them on");
            int real = options.Count(o => o.Element("effects")!.Elements("li").Any(e => Cls(e) is "DilemmaEffect_Learn" or "DilemmaEffect_Made" or "R11PEffect_LandBlocks" or "DilemmaEffect_EventGoodwill"));
            C(real >= 2, $"{name}: two answers or more leave something the game keeps ({real})");
            foreach (var o in options)
                C(Plain((string)o.Element("label") ?? "") && Plain((string)o.Element("outcome") ?? ""), $"{name}: its answers in plain words");
        }

        // ================= Shared files =================

        C(File.ReadAllText(Path.Combine(root, "Tools", "Tests", "Tests.csproj")).Contains("Round11PeopleMath.cs"), "the round's rules are linked in the tests");
        C(File.ReadAllText(Path.Combine(root, "Tools", "Tests", "Program.cs")).Contains("Round11PeopleTests.Run(Check)"), "the round's test runs");
        C(File.Exists(Path.Combine(root, "docs", "content-round-11-people.md")), "the round's notes are written");
        return n;
    }
}
