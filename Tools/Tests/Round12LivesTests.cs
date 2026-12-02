using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 12, the colonists' own lives (docs/content-round-12-lives.md; the player's word of 2 December 2026, "do another
/// large content expansion &amp; review &amp; improvement"): the gaps the second review of the lives counted (fighting up close,
/// the hunt, mining, cooking, art's shared memory, the lands, the seasons, the old and the teens). The rules without game types
/// (Arcs/Round12LivesMath.cs), and the defs and code: five personal stories, six wishes, three life goals, three ambitions, three
/// moments with two shared memories, two quirks. A reward in the game, not a mood; triggers that come; the teens and the old by
/// the game's own stages; every age's form; the flavour style where it holds and plain words where it doesn't; no countdowns
/// and no god; nothing read by kin; the one hurt through the shared harm budget, never to a child; Quiet Wonders' effects with
/// the game's own as the fallback; the full mod pool; bills keeping their special filters; nothing saved of its own.
/// </summary>
public static class Round12LivesTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 12 lives: " + what);
        }

        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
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
        string code = Code("Arcs/Round12Lives.cs");
        string math = Code("Arcs/Round12LivesMath.cs");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round12_Lives.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        string Between(string s, string from, string to)
        {
            int a = s.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = s.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? s.Substring(a) : s.Substring(a, b - a);
        }

        // ================= The old and the young =================

        C(R12LMath.Old(50f) && R12LMath.Old(71f) && !R12LMath.Old(49.9f), "old from fifty in human years, as the lives' measure counts the old");
        C(R12LMath.Teen(true, true, true, 15f) && R12LMath.Teen(true, false, false, 16f) && !R12LMath.Teen(true, false, true, 16f) && !R12LMath.Teen(false, false, false, 10f)
          && !R12LMath.Teen(true, false, false, 18f) && !R12LMath.Teen(false, true, true, 15f),
            "a teen by the game's own stages: its teenage stage, under eighteen only for a race without one, never a child");
        C(R12LMath.PupilOrder(true, 17f, 5) > R12LMath.PupilOrder(false, 19f, 0) && R12LMath.PupilOrder(false, 20f, 2) > R12LMath.PupilOrder(false, 30f, 2)
          && R12LMath.PupilOrder(false, 25f, 1) > R12LMath.PupilOrder(false, 25f, 3), "the one asked first to learn: a teen, then the younger, then the one with less of it");

        // ================= The stories' rules =================

        C(R12LMath.RockTeacher(55f, 6, false, 10f) && R12LMath.RockTeacher(60f, 4, true, 30f) && !R12LMath.RockTeacher(45f, 12, true, 90f) && !R12LMath.RockTeacher(55f, 5, false, 60f)
          && !R12LMath.RockTeacher(55f, 10, true, 9f), "the rock face: an old miner who knows the rock (or loves it), here a while");
        C(R12LMath.RockPupil(10, 4, 60f, 30f, 5, 0, false) && !R12LMath.RockPupil(10, 8, 60f, 30f, 20, 20, false) && !R12LMath.RockPupil(10, 2, 60f, 50f, 20, 20, false)
          && !R12LMath.RockPupil(10, 2, 60f, 20f, 4, 20, false) && !R12LMath.RockPupil(10, 2, 60f, 20f, 20, -1, false) && !R12LMath.RockPupil(10, 2, 60f, 20f, 20, 20, true),
            "the rock face's pupil: a generation younger, knowing less, liked and not ill-disposed, never a rival");
        C(R12LMath.FaceMined(8, 12) && !R12LMath.FaceMined(7, 12) && !R12LMath.FaceMined(0, 0), "the face dug out: two in three of its cells");
        C(R12LMath.FaceScore(true, 40f) > R12LMath.FaceScore(false, 2f) && R12LMath.FaceScore(false, 5f) > R12LMath.FaceScore(false, 20f), "the face: ore first, then the nearest rock");
        C(R12LMath.LeanSeason(true, false) && R12LMath.LeanSeason(false, true) && !R12LMath.LeanSeason(false, false), "meat for the lean months: autumn, or any time on land with no seasons");
        C(R12LMath.LeanHunter(5, false) && R12LMath.LeanHunter(3, true) && !R12LMath.LeanHunter(4, false) && !R12LMath.LeanHunter(2, true), "a hunter who can hit something");
        C(R12LMath.LeanPair(4, 5, 0) && R12LMath.LeanPair(6, 0, 8) && !R12LMath.LeanPair(3, 20, 20) && !R12LMath.LeanPair(8, 20, -1) && !R12LMath.LeanPair(8, 2, 2),
            "and a cook they get on with");
        C(R12LMath.Game(false, 1f, 0.05f, 30f) && !R12LMath.Game(true, 1f, 0f, 30f) && !R12LMath.Game(false, 0.4f, 0f, 30f) && !R12LMath.Game(false, 1f, 0.5f, 30f)
          && !R12LMath.Game(false, 1f, 0f, 90f), "game worth the hunt: never a predator, big enough, seldom turning, near the colony");
        C(R12LMath.KeepsScore(true, false, true, 70f, 2f) > R12LMath.KeepsScore(true, false, true, 30f, 2f) && R12LMath.KeepsScore(true, false, true, 9999f, 30f) > 0f
          && R12LMath.KeepsScore(false, false, true, 70f, 1f) < 0f && R12LMath.KeepsScore(true, true, true, 70f, 1f) < 0f && R12LMath.KeepsScore(true, false, false, 70f, 1f) < 0f
          && R12LMath.KeepsScore(true, false, true, 6f, 1f) < 0f, "food that keeps: eaten by people, no drug, made with meat, keeping long (or never spoiling); the longest first");
        C(R12LMath.LeanStored(18, 10, 16) && !R12LMath.LeanStored(17, 10, 16) && R12LMath.LeanStored(1, 0, 1), "a batch put up: half a batch more in store");
        C(R12LMath.BladeSeason(true, false) && R12LMath.BladeSeason(false, true) && !R12LMath.BladeSeason(false, false), "a blade of their own: summer, or any time on land with no seasons");
        C(R12LMath.BladeTeacher(8, false) && R12LMath.BladeTeacher(6, true) && !R12LMath.BladeTeacher(7, false), "a teacher good up close");
        C(R12LMath.BladePupil(2, true, 5, 5, false) && !R12LMath.BladePupil(2, false, 20, 20, false) && !R12LMath.BladePupil(5, true, 20, 20, false)
          && !R12LMath.BladePupil(2, true, 4, 20, false) && !R12LMath.BladePupil(2, true, 20, 20, true), "a pupil with nothing in hand and little skill, the two fond of each other");
        C(R12LMath.BladeScore(true, true, 60f) > R12LMath.BladeScore(true, true, 20f) && R12LMath.BladeScore(false, true, 99f) < 0f && R12LMath.BladeScore(true, false, 99f) < 0f,
            "the blade: one they may take up (the game's own rule), spare, the better the better");
        C(R12LMath.SupperMeals(2) == 4 && R12LMath.SupperMeals(6) == 6 && R12LMath.SupperMeals(20) == 8, "the supper: one meal for each of the colony, four to eight");
        C(R12LMath.KitchenOld(52f, 6) && !R12LMath.KitchenOld(40f, 12) && !R12LMath.KitchenOld(60f, 5), "handing over the kitchen: an old cook");
        C(R12LMath.KitchenPupil(8, 4, 5, 0, false) && !R12LMath.KitchenPupil(8, 6, 20, 20, false) && !R12LMath.KitchenPupil(6, 4, 20, 20, false) && !R12LMath.KitchenPupil(8, 2, 2, 2, false)
          && !R12LMath.KitchenPupil(8, 2, 20, 20, true), "and a younger cook who knows less, liked");
        C(R12LMath.SupperCooked(14f, 10f, 8) && !R12LMath.SupperCooked(13f, 10f, 8) && R12LMath.SupperCooked(12f, 10f, 2), "the supper cooked: half of it at least by their own record");
        C(R12LMath.CarvingSeason(true, false) && R12LMath.CarvingSeason(false, true) && !R12LMath.CarvingSeason(false, false), "the winter carving: winter, or any time on land with no seasons");
        C(R12LMath.Carver(6, false) && R12LMath.Carver(4, true) && !R12LMath.Carver(5, false), "an artist");
        C(R12LMath.CarvingPupil(8, 3, 5, 0, false) && !R12LMath.CarvingPupil(8, 4, 20, 20, false) && !R12LMath.CarvingPupil(6, 3, 20, 20, false) && !R12LMath.CarvingPupil(8, 1, 2, 2, false),
            "and a pupil with little art");

        // ================= The wishes' and ambitions' rules =================

        C(R12LMath.TaughtPair(1, 6, 0, 0, false) && !R12LMath.TaughtPair(4, 6, 20, 20, false) && !R12LMath.TaughtPair(0, 5, 20, 20, false) && !R12LMath.TaughtPair(0, 9, -1, 20, false)
          && !R12LMath.TaughtPair(0, 9, 20, 20, true), "taught to fight: by the colony's best up close, well ahead of the teen, no ill between them");
        C(R12LMath.HuntAlongPair(0, 6, 0, 0) && !R12LMath.HuntAlongPair(4, 6, 20, 20) && !R12LMath.HuntAlongPair(0, 5, 20, 20) && !R12LMath.HuntAlongPair(0, 9, -1, 0),
            "out on the hunt: with a hunter well ahead of the teen");
        C(R12LMath.FineStuff(true, true, 1.35f) && !R12LMath.FineStuff(true, true, 1f) && !R12LMath.FineStuff(true, false, 2f) && !R12LMath.FineStuff(false, true, 2f),
            "stone worth carving: a stuff of stone or metal that makes a finer piece than plain rock");
        C(R12LMath.FineArtist(4, false) && R12LMath.FineArtist(2, true) && !R12LMath.FineArtist(3, false), "an artist asks for it");
        C(R12LMath.FineDug(4, 6) && !R12LMath.FineDug(3, 6) && !R12LMath.FineDug(0, 0), "dug out: two in three");
        C(R12LMath.OnceMore(55f, 6, 0f, false) && R12LMath.OnceMore(60f, 2, 12f, false) && !R12LMath.OnceMore(55f, 9, 30f, true) && !R12LMath.OnceMore(45f, 9, 30f, false)
          && !R12LMath.OnceMore(55f, 5, 9f, false), "out after game once more: an old one who could shoot or hunted much, and doesn't hunt now");
        C(R12LMath.BladesOld(50f, 6) && !R12LMath.BladesOld(49f, 10) && !R12LMath.BladesOld(70f, 5), "practice blades: an old fighter");
        C(R12LMath.BladesWanted(3, 0) == 2 && R12LMath.BladesWanted(1, 0) == 1 && R12LMath.BladesWanted(3, 3) == 0 && R12LMath.BladesWanted(2, 5) == 0,
            "blades for those with nothing in hand, less the spare ones in store, two at most");
        C(R12LMath.FloorPossible(3, 1) && !R12LMath.FloorPossible(2, 2) && !R12LMath.FloorPossible(5, 0), "everyone able to hold their own: three who can fight at least, someone below");

        // ================= Keys =================

        C(R12LMath.ReadFaceKey(R12LMath.FaceKey("Granite", "3,4;5,6"), out string rock, out string cells) && rock == "Granite" && cells == "3,4;5,6"
          && !R12LMath.ReadFaceKey("", out _, out _) && !R12LMath.ReadFaceKey("Granite|", out _, out _) && !R12LMath.ReadFaceKey("|3,4", out _, out _),
            "the rock face's key keeps the rock and its cells");
        C(R12LMath.ReadPair(R12LMath.Pair(4021, 37), out int pa, out int pb) && pa == 4021 && pb == 37 && !R12LMath.ReadPair("Meat_Elk", out _, out _) && !R12LMath.ReadPair(null, out _, out _)
          && R12LMath.ReadPair(R12LMath.Pair(7, -1), out _, out int neg) && neg == -1, "a number and a count kept together read back");

        // ================= The code =================

        foreach (Match m in Regex.Matches(code + "\n" + math, @"\b(?:public|internal|private)\s+(?:static\s+|abstract\s+|sealed\s+)*class\s+(\w+)"))
            C(m.Groups[1].Value.StartsWith("R12L"), $"the class {m.Groups[1].Value} carries the round's prefix");
        C(!Regex.IsMatch(code + math, @"Scribe_|Sched\.|:\s*GameComponent\b|MapComponent|HarmonyPatch"), "nothing saved of its own, no schedule and no patch of its own");
        C(!Regex.IsMatch(code, @"TakeDamage\(|HediffMaker|StartSocialFight|\bMentalState\b|Harm\.(Roll|Injure)"), "nobody hurt by the round's own code");
        C(Regex.Matches(code, @"DrillBouts\.Begin\(").Count == 1 && code.Contains("DrillBouts.Begin(map, a, b, ra, rb, false, false, false, \"spar\", HarmKinds.Drills, HarmSixMath.SparBlowChance)")
          && code.Contains("!p.DevelopmentalStage.Juvenile()"), "the one hurt is the bout's real blow, through the shared harm budget, and never to a child");
        C(code.Contains("new DilemmaEffect_HuntParty") && !code.Contains("RaceProps.predator &&") && code.Contains("PlayHunt.Safe(a, map)"),
            "the hunts are the play-outs' own: safe game, a head that can turn only through the shared budget");
        C(!Regex.IsMatch(code, @"ArcUtil\.(Kin|Closest|Closeness)\(|Family\.|familyByBlood|Partners\("), "the colony is the family: nobody chosen by kin, only by work, skill, age and opinion");
        C(!Regex.IsMatch(code, @"TryTakeOrderedJob|StartJob\(|jobs\."), "no job forced on anyone: the game's own work, the play-outs', the bouts' and the frames' own plans do it");
        string takeUp = Between(code, "private static void TakeUp(", "public override string Broken(");
        C(takeUp.Contains("pupil.Drafted || pupil.Downed || pupil.InMentalState") && takeUp.Contains("EquipmentUtility.CanEquip(blade, pupil)") && takeUp.Contains("pupil.equipment.Primary != null"),
            "the blade taken up only by someone with nothing in hand, not drafted, in a break or downed, and one the game lets them hold");
        C(code.Contains("R11PLives.Dust(") && code.Contains("R9PLives.Sparkle(") && code.Contains("R9PLives.SetDown("),
            "what the round shows on the map is Quiet Wonders' (dust, sparkles, the building dust), with the game's own as the fallback");
        C(code.Contains("bill.ingredientFilter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading)"), "a bill limited to one stuff keeps the recipe's fresh and rotten settings");
        C(code.Contains("BiomeAnimals.Of(") && !code.Contains("AllWildAnimals") && code.Contains("PokeWorldLink.IsPokemon(a)"), "the land's own game read safely, never a Pokémon");
        C(code.Contains("CurLifeStage") && code.Contains("lifeStageAges") && code.Contains("DevelopmentalStage.Adult()"), "a teen by the game's own life stages");
        C(code.Contains("Lands.Of(map)") && Regex.Matches(code, @"public override IEnumerable<string> LineTags\(Arc arc\) => R12LLives\.LandTags").Count == 2,
            "the rock face's and the larder's lines told by the land");
        C(code.Contains("Hilliness.LargeHills"), "the rock face likelier in the hills");
        C(code.Contains("WallOfARoom") && code.Contains("room.PsychologicallyOutdoors"), "never a wall of a room of the colony's dug into");
        C(Regex.Matches(code, @"!R12LLives\.AskedAbout\(o\)").Count >= 2, "the one a wish asks of is asked once at a time");
        C(code.Contains("r.AvailableNow") && code.Contains("PawnSatisfiesSkillRequirements") && !Regex.IsMatch(code, "\"(Make_Pemmican|Pemmican|MeleeWeapon_|SculptureSmall|Mineable|Granite)"),
            "recipes, weapons, art, rock and game read from the colony's own benches and land: the game's or any mod's, never a fixed def");
        C(code.Contains("isNaturalRock") && code.Contains("isResourceRock") && code.Contains("DesignationDefOf.Mine"), "the rock dug out by the game's own mining");

        // ================= The defs =================

        var arcs = Defs("ArcDefs/Rimfolk_Round12_Lives_Arcs.xml").Elements("ColonyCouncil.ArcDef").ToList();
        var wishes = Defs("WishDefs/Rimfolk_Round12_Lives_Wishes.xml").Elements("ColonyCouncil.WishDef").ToList();
        var goals = Defs("AspirationDefs/Rimfolk_Round12_Lives_Aspirations.xml").Elements("ColonyCouncil.AspirationDef").ToList();
        var ambitions = Defs("AmbitionDefs/Rimfolk_Round12_Lives_Ambitions.xml").Elements("ColonyCouncil.AmbitionDef").ToList();
        var moments = Defs("SocialEventDefs/Rimfolk_Round12_Lives_SocialEvents.xml").Elements("ColonyCouncil.SocialEventDef").ToList();
        var memories = Defs("SharedMemoryDefs/Rimfolk_Round12_Lives_Memories.xml").Elements("ColonyCouncil.SharedMemoryDef").ToList();
        var quirks = Defs("QuirkDefs/Rimfolk_Round12_Lives_Quirks.xml").Elements("ColonyCouncil.QuirkDef").ToList();
        var ours = Defs("ThoughtDefs/Rimfolk_Round12_Lives_Thoughts.xml").Elements("ThoughtDef").ToList();
        C(arcs.Count == 5 && wishes.Count == 6 && goals.Count == 3 && ambitions.Count == 3 && moments.Count == 3 && memories.Count == 2 && quirks.Count == 2,
            $"five stories, six wishes, three life goals, three ambitions, three moments, two memories, two quirks ({arcs.Count}, {wishes.Count}, {goals.Count}, {ambitions.Count}, {moments.Count}, {memories.Count}, {quirks.Count})");
        foreach (var d in arcs.Concat(wishes).Concat(goals).Concat(ambitions).Concat(moments).Concat(memories).Concat(quirks))
            C(Name(d).StartsWith("Rimfolk_R12L_"), $"{Name(d)}: the round's prefix");

        foreach (var a in arcs)
        {
            string worker = ((string)a.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(code.Contains("public class " + worker + " : ArcWorker"), $"{Name(a)}: its worker {worker} is the round's");
            var lines = a.Descendants("li").Where(l => !l.HasElements).Select(l => l.Value).Where(l => !l.StartsWith("r_logentry") && !Regex.IsMatch(l, @"^\w+->")).ToList();
            C(HasEras(a.Element("stages")!.Elements("li").SelectMany(s => Lines(s.Element("journal")))), $"{Name(a)}: its journal in every age");
            foreach (var l in lines.Concat(new[] { (string)a.Element("summary") ?? "" }))
                C(Flavour(l), $"{Name(a)}: flavour style, no em dash, no countdown, no god: {l}");
            var last = a.Element("stages")!.Elements("li").Last();
            var effects = last.Element("effects")!.Elements("li").ToList();
            C(effects.Any(e => ((string)e.Attribute("Class") ?? "").Contains("ArcEffect_Mentorship") || ((string)e.Element("thought") ?? "").Contains("Lean")),
                $"{Name(a)}: it ends with something the game keeps (a mentorship, food in store)");
            foreach (var t in effects.Select(e => (string)e.Element("thought")).Where(t => t != null))
                C(thoughts.ContainsKey(t), $"{Name(a)}: its memory {t} exists");
            foreach (var g in a.Descendants("gate"))
                if ((string)g.Element("kind") == "Talk")
                    C(allDefs.Any(d => d.Elements("InteractionDef").Any(i => Name(i) == (string)g.Element("talk") && (string)i.Attribute("ParentName") == "Council_ArcTalkBase")),
                        $"{Name(a)}: its talk {(string)g.Element("talk")} is a story's talk");
            bool landLines = a.Descendants("li").Any(l => l.Value.Contains("[land:"));
            C(!landLines || Name(a) == "Rimfolk_R12L_Arc_RockFace" || Name(a) == "Rimfolk_R12L_Arc_LeanMonths", $"{Name(a)}: lines told by the land only where its worker reads the land");
        }
        C(arcs.Count(a => a.Descendants("li").Any(l => l.Value.Contains("[land:jungle]"))) >= 1, "the player's own land, the jungle, has lines of its own");

        foreach (var w in wishes)
        {
            string worker = ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(code.Contains("public class " + worker + " :"), $"{Name(w)}: its worker {worker} is the round's");
            var request = Lines(w.Element("request")).ToList();
            C(HasEras(request), $"{Name(w)}: its request in every age");
            C(!w.Descendants("li").Any(l => l.Value.Contains("[land:")), $"{Name(w)}: no line told by the land (a wish's lines aren't)");
            foreach (var l in w.Descendants("li").Where(x => !x.HasElements).Select(x => x.Value).Concat(new[] { (string)w.Element("description"), (string)w.Element("fulfilledWhen") }))
                C(Flavour(l ?? ""), $"{Name(w)}: flavour style: {l}");
            string granted = (string)w.Element("grantedThought");
            C(granted != null && thoughts.ContainsKey(granted), $"{Name(w)}: its memory when granted exists");
        }
        string Body(XElement w) => Between(code, "public class " + ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "") + " ", "\n    public class ");
        C(wishes.Count(w => Body(w).Contains("R12LLives.Teen(pawn)")) == 2, "two wishes of the teens");
        C(wishes.Count(w => Body(w).Contains("R12LLives.Old(pawn)")) == 3, "three wishes of the old");

        foreach (var g in goals)
        {
            C(HasEras(Lines(g.Element("chosen"))), $"{Name(g)}: chosen in every age");
            C(g.Element("skill") != null || g.Element("record") != null, $"{Name(g)}: it marks a skill when reached");
            foreach (var s in g.Element("sparks")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>())
            {
                C(s.StartsWith("thought:") && thoughts.ContainsKey(s.Substring(8)), $"{Name(g)}: sparked by {s}, a memory that exists");
                C(keyed.ContainsKey("CC_Asp_Spark_" + s.Replace(":", "_")), $"{Name(g)}: the spark {s} in words");
            }
            foreach (var l in g.Descendants("li").Where(x => !x.HasElements).Select(x => x.Value).Where(x => !x.StartsWith("thought:")))
                C(Flavour(l), $"{Name(g)}: flavour style: {l}");
        }
        C(goals.Any(g => (string)g.Element("minAge") == "50") && goals.Count(g => (string)g.Element("who")?.Element("maxAge") == "19") == 2, "one life goal of the old, two of the teens");

        foreach (var a in ambitions)
        {
            C(HasEras(Lines(a.Element("pitch"))), $"{Name(a)}: pitched in every age");
            var goal = a.Element("goals")!.Elements("li").First();
            string cls = ((string)goal.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
            C(code.Contains("public class " + cls + " : AmbitionGoal"), $"{Name(a)}: its goal {cls} is the round's");
            C(a.Element("achievedEffects")!.Elements("li").Count() >= 2, $"{Name(a)}: something set going when reached, and the cup raised");
            foreach (var l in a.Descendants("li").Where(x => !x.HasElements).Select(x => x.Value).Concat(new[] { (string)a.Element("description") }))
                C(Flavour(l ?? ""), $"{Name(a)}: flavour style: {l}");
        }

        foreach (var m in moments)
        {
            var b = m.Element("roleB")!;
            C((string)b.Element("maxAge") == "19" && m.Element("roleA")!.Element("passion") != null, $"{Name(m)}: between a grown one keen on the work and a teen");
            C(m.Element("effects")!.Elements("li").Any(e => ((string)e.Attribute("Class") ?? "").Contains("DilemmaEffect_Learn") && (string)e.Element("target") == "B"),
                $"{Name(m)}: the teen learns from it");
            C(HasEras(m.Element("texts")!.Elements("li").Select(x => x.Value)), $"{Name(m)}: told in every age");
            foreach (var l in m.Element("texts")!.Elements("li").Select(x => x.Value))
                C(Plain(l), $"{Name(m)}: plain words: {l}");
            C(!m.Element("texts")!.Elements("li").Any(l => Regex.IsMatch(l.Value, @"^\[(spring|summer|fall|winter|land:)")), $"{Name(m)}: no line told by a season or a land (a moment's lines aren't)");
        }
        var memNames = memories.Select(Name).ToList();
        C(moments.Count(m => m.Descendants("memory").Any(x => memNames.Contains(x.Value))) == 2 && arcs.Count(a => a.Descendants("memory").Any(x => memNames.Contains(x.Value))) == 2,
            "the two memories come from two moments and two stories");
        foreach (var r in memories)
            C(((string)r.Element("text")).Contains("{LABEL}") && allDefs.Any(d => d.Elements("ColonyCouncil.TalkLinesDef").Count(t => (string)t.Element("memory") == Name(r)) == 3),
                $"{Name(r)}: its text says when, and it is talked over (open, reply, close)");

        foreach (var q in quirks)
        {
            string knack = (string)q.Element("hediff");
            C(knack != null && allDefs.Any(d => d.Elements("HediffDef").Any(h => Name(h) == knack && (string)h.Attribute("ParentName") == "Council_QuirkKnackBase")), $"{Name(q)}: a knack while it lasts");
            foreach (var t in q.Element("afterThoughts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>())
                C(thoughts.ContainsKey(t), $"{Name(q)}: picked up after {t}, which exists");
            C(HasEras(Lines(q.Element("gained"))), $"{Name(q)}: its words in every age, the medieval and the industrial too");
            foreach (var l in q.Descendants("li").Where(x => !x.HasElements).Select(x => x.Value).Where(x => !thoughts.ContainsKey(x) && x != "Hunting"))
                C(Plain(l), $"{Name(q)}: plain words: {l}");
        }
        C((string)quirks.First(q => Name(q) == "Rimfolk_R12L_Quirk_CleanShot").Element("who")!.Element("minAge") == "50", "the clean shot is the old's");

        // ================= The memories: a reward in the game, not a mood =================

        foreach (var t in ours)
        {
            float mood = t.Descendants("baseMoodEffect").Select(x => float.Parse(x.Value, System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(0f).Max();
            bool social = (string)t.Element("thoughtClass") == "ColonyCouncil.Thought_CouncilSocial";
            bool instead = t.Descendants("li").Any(x => (string)x.Attribute("Class") == "ColonyCouncil.RewardInstead");
            C(mood == 0f, $"{Name(t)}: no mood of its own");
            C(instead || social, $"{Name(t)}: practice, recreation, trust or an inspiration instead, or the opinion it keeps");
            foreach (var d in t.Descendants("description").Concat(t.Descendants("label")))
                C(Plain(d.Value), $"{Name(t)}: plain words: {d.Value}");
        }

        // ================= The words =================

        foreach (Match m in Regex.Matches(code, "\"(CC_R12L_\\w+)\""))
            C(keyed.ContainsKey(m.Groups[1].Value), $"the words {m.Groups[1].Value} are written");
        foreach (var k in keyed.Keys.Where(k => k.StartsWith("CC_R12L_")))
            C(code.Contains("\"" + k + "\"") || (k.StartsWith("CC_R12L_Water_") && code.Contains("\"CC_R12L_Water_\"")) || code.Contains("\"" + k),
                $"the words {k} are said somewhere");
        foreach (var kv in keyed)
            C(Plain(kv.Value), $"{kv.Key}: plain words, no countdown");
        return n;
    }
}
