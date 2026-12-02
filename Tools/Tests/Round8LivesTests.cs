using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 8, the colonists' own lives and life between the colony's people (docs/content-round-8-lives.md; the
/// player's word of 28 November 2026, "content round then please"). The rules without game types (Arcs/Round8LivesMath.cs),
/// and the defs and code: four personal stories, five wishes, three life goals, three ambitions, four moments between people,
/// three shared memories with their talk, three quirks with their dreams and words over the head, and six dreams that change
/// something. Each on a frame and a worker that exist, playing out on the map where the words say so, with a real effect;
/// every age's form; plain words where the plain rule holds and the flavour style where it doesn't; no countdowns and no
/// god; nothing read by kin; the sparring bout's one hurt through the shared budget; the game's defs read by name from the
/// player's active mods; nothing saved of its own.
/// </summary>
public static class Round8LivesTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 8 lives: " + what);
        }

        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        List<string> Lis(XElement e, string name) => e?.Element(name)?.Elements("li").Select(x => x.Value).ToList() ?? new List<string>();
        string[] Tones = { "plain", "warm", "blunt", "cheerful", "gloomy", "cold" };
        IEnumerable<(string tone, string line)> Lines(XElement e) =>
            e == null ? Enumerable.Empty<(string, string)>() : e.Elements().Where(t => Tones.Contains(t.Name.LocalName)).SelectMany(t => t.Elements("li").Select(l => (t.Name.LocalName, l.Value)));
        bool Countdown(string s) => Regex.IsMatch(s, @"\bin (\d+|a|two|three|four|five|six) (days?|hours?)\b") || Regex.IsMatch(s, @"\b\d+ (days?|hours?)\b");
        string Strip(string s, out string[] tags)
        {
            var m = Regex.Match(s, @"^\[([^\]]*)\]\s*");
            tags = m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Trim()).ToArray() : new string[0];
            return m.Success ? s.Substring(m.Length) : s;
        }
        // Said aloud: the first whole sentence is all that shows (SpeechMath.Shorten, from the 13th character).
        bool OneSentence(string shown)
        {
            for (int i = 12; i < shown.Length - 1; i++)
                if (".!?".IndexOf(shown[i]) >= 0 && ".!?\"'".IndexOf(shown[i + 1]) < 0)
                    return false;
            return true;
        }
        var godNames = new[] { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Tamiu", "Helios", "Selene", "Murmur", "Revel", "Hush", "Ducat", "Undertow" };
        bool NoGod(string s) => !godNames.Any(g => Regex.IsMatch(s, @"\b" + g + @"\b")) && !Regex.IsMatch(s, @"\bgods?\b", RegexOptions.IgnoreCase);
        // The flavour style (stories, wishes, life goals, ambitions): no em dash, no countdown, no god.
        bool Flavour(string s) => !s.Contains('—') && !Countdown(s) && NoGod(s);
        // The plain rule (moments, memories, quirks, dreams, words over the head, messages): no exclamation either.
        bool Plain(string s) => Flavour(s) && !s.Contains('!');
        var eraTags = new HashSet<string> { "tribal", "medieval", "industrial", "spacer", "lowtech", "!lowtech" };
        var allDefs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f).Root!).ToList();
        var defNames = allDefs.SelectMany(d => d.Elements()).Select(Name).Where(x => x != "").ToHashSet();
        var thoughtNames = allDefs.SelectMany(d => d.Elements("ThoughtDef")).Select(Name).ToHashSet();
        string code = Code("Arcs/Round8Lives.cs");
        string math = Code("Arcs/Round8LivesMath.cs");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round8_Lives.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);

        // ================= The rules =================

        C(R8LMath.HuntPair(0, 10) && R8LMath.HuntPair(8, 12) && !R8LMath.HuntPair(8, 11) && !R8LMath.HuntPair(9, 15) && !R8LMath.HuntPair(2, 9),
            "the first hunt: a learner (8 or less) and a hunter of 10 or more, four levels better");
        C(R8LMath.GameEnough(3) && !R8LMath.GameEnough(2), "game on the land: three head or more");
        C(R8LMath.SeamOut(0, 6) && R8LMath.SeamOut(3, 6) && !R8LMath.SeamOut(4, 6) && !R8LMath.SeamOut(0, 0) && !R8LMath.SeamOut(-1, 4),
            "a seam is dug out when half its blocks or more are gone");
        C(R8LMath.ReadSeamKey(R8LMath.SeamKey("MineableGold", "1,2;3,4"), out string sd, out string sc) && sd == "MineableGold" && sc == "1,2;3,4"
          && !R8LMath.ReadSeamKey("", out _, out _) && !R8LMath.ReadSeamKey("NoCells|", out _, out _) && !R8LMath.ReadSeamKey("|1,2", out _, out _),
            "the seam's key keeps the ore and its cells");
        C(R8LMath.SeamMinCells >= 2 && R8LMath.SeamMaxCells <= 16 && R8LMath.SeamReach <= 60f, "a seam is a few blocks of one ore, near them");
        C(R8LMath.DishCook(4, 20f) && !R8LMath.DishCook(3, 50f) && !R8LMath.DishCook(10, 19f), "a dish from home: a cook (4 or more) here twenty days or more");
        C(R8LMath.SparPair(5, 8, 0, 0, false) && !R8LMath.SparPair(5, 7, 10, 10, false) && !R8LMath.SparPair(2, 5, 10, 10, false) && !R8LMath.SparPair(13, 20, 10, 10, false)
          && !R8LMath.SparPair(5, 10, -1, 10, false) && !R8LMath.SparPair(5, 10, 10, 10, true),
            "sparring: not yet a master (12 or less), a partner of 6 or more and three levels better, no dislike either way, never rivals");
        R8LMath.ReadSparKey(R8LMath.SparKey(1, 30017), out int kb, out int kd);
        R8LMath.ReadSparKey("", out int eb, out int ed);
        R8LMath.ReadSparKey("x|y", out int xb, out int xd);
        C(kb == 1 && kd == 30017 && eb == 0 && ed == -1 && xb == 0 && xd == -1, "the sparring key keeps the bouts had and the day of the last");
        C(R8LMath.BoutDue(0, -1, 5) && R8LMath.BoutDue(1, 4, 5) && !R8LMath.BoutDue(1, 5, 5) && !R8LMath.BoutDue(R8LMath.SparBouts, 4, 5) && R8LMath.SparBouts == 2,
            "one bout a day at most, two in all");
        C(R8LMath.SparXpLearner > R8LMath.SparXpPartner && R8LMath.SparXpLearner <= 400f, "a finished bout teaches the one who asked more than the partner, and only a little");
        C(R8LMath.WaterDay(true, false, 22f) && R8LMath.WaterDay(false, true, 35f) && !R8LMath.WaterDay(true, false, 21f) && !R8LMath.WaterDay(false, false, 30f) && !R8LMath.WaterDay(true, true, 45f),
            "a day at the water: summer or a hot day, warm, and not dangerously hot");
        C(R8LMath.Keeps(false, 0f) && R8LMath.Keeps(true, 25f) && !R8LMath.Keeps(true, 24f), "food that keeps: never rots, or a month nearly");
        C(R8LMath.PreserveWorth(true, true, 60) && !R8LMath.PreserveWorth(true, true, 59) && !R8LMath.PreserveWorth(false, true, 200) && !R8LMath.PreserveWorth(true, false, 200),
            "meat put up: autumn, a real winter coming, sixty raw meat in store");
        C(R8LMath.PreserveDone(40, 8, 32) && !R8LMath.PreserveDone(39, 8, 32) && !R8LMath.PreserveDone(5, 0, 0), "made: that many more than when it was asked");
        C(R8LMath.Damaged(79, 100) && !R8LMath.Damaged(80, 100) && !R8LMath.Damaged(10, 0), "damaged: below four fifths of its hit points");
        C(R8LMath.MendWorth(true, true, 5) && !R8LMath.MendWorth(true, true, 4) && !R8LMath.MendWorth(false, true, 9) && !R8LMath.MendWorth(true, false, 9),
            "mended before the cold: autumn, a real winter coming, five damaged or more");
        C(R8LMath.Mended(3, 9) && !R8LMath.Mended(4, 9) && R8LMath.Mended(0, 5) && !R8LMath.Mended(0, 0), "mended: two in three whole again");
        C(R8LMath.HerbsWorth(4) && !R8LMath.HerbsWorth(3) && R8LMath.HerbsIn(3, 10) && !R8LMath.HerbsIn(4, 10) && !R8LMath.HerbsIn(0, 0), "wild herbs: four or more, seven in ten brought in");
        C(R8LMath.FreshKill(0f) && R8LMath.FreshKill(R8LMath.FreshKillHours) && !R8LMath.FreshKill(R8LMath.FreshKillHours + 0.1f) && !R8LMath.FreshKill(-1f), "a fresh kill: a few hours dead");

        // ================= The code =================

        foreach (Match m in Regex.Matches(code + "\n" + math, @"\b(?:public|internal|private)\s+(?:static\s+|abstract\s+|sealed\s+)*class\s+(\w+)"))
            C(m.Groups[1].Value.StartsWith("R8L"), $"the class {m.Groups[1].Value} carries the round's prefix");
        C(!Regex.IsMatch(code + math, @"Scribe_|Sched\.|:\s*GameComponent\b|MapComponent|HarmonyPatch"), "nothing saved of its own, no schedule and no patch of its own");
        C(!Regex.IsMatch(code, @"Harm\.(Injure|Ail|Roll)|TakeDamage\(|HediffMaker|StartSocialFight|\bMentalState\b"), "nobody is hurt by the round's own code");
        C(code.Contains("DrillBouts.Begin(map, a, b, ra, rb, false, false, false, \"spar\", HarmKinds.Drills, HarmSixMath.SparBlowChance)"),
            "the one hurt: the sparring bout's real blow, one in twenty-five, through the shared budget (the colony's own bouts, shown by word and mark)");
        C(code.Contains("Harm.SystemOn(HarmKinds.Drills.system)") && code.Contains("PlayOuts.On") && code.Contains("JoyUtility.EnjoyableOutsideNow(map)") && code.Contains("HarmMath.DrillHour("),
            "the bout only with play-outs on, in the evening, in weather fit to be out");
        C(code.Contains("!OwnHappenings.Held(p)") && code.Contains("PlayOuts.Interruptible(p)"), "nobody is called to a bout who is held or busy with something that matters more");
        C(!Regex.IsMatch(code, @"ArcUtil\.(Kin|Closest|Closeness)\(|Family\.") && code.Contains("ArcUtil.Opinion(o, p) + ArcUtil.Opinion(p, o)"),
            "the colony is the family: whom a story leans on is chosen by how they feel about each other, never by kin");
        C(code.Contains("Round4Lives.Free(p)") && Regex.Matches(code, @"Round4Lives\.WalkTo\(|R8LLives\.WalkToCell\(").Count >= 2,
            "a wish's walk with answers not played out takes only someone free to go");
        C(Code("Immersion/HabitBubbles.cs").Contains("R8LLives.Bubbles(Add);"), "the quirks' words go on the habits' list");
        C(code.Contains("d.building.isResourceRock") && code.Contains("DesignationDefOf.Mine") && !Regex.IsMatch(code, "\"Mineable[A-Z]"),
            "the seam: any resource rock of the game or a mod, marked for the game's own mining");
        C(code.Contains("harvestedThingDef.IsMedicine") && code.Contains("DesignationDefOf.HarvestPlant") && code.Contains("Zone_Growing"),
            "the herbs: any wild plant the game harvests as medicine, out of the fields, marked for the game's own harvest");
        C(code.Contains("CompProperties_Rottable") && code.Contains("d.IsMeat") && !Regex.IsMatch(code, "\"Pemmican\""),
            "meat put up: any recipe of any bench whose food keeps and is made of meat, never a fixed def");
        C(code.Contains("WorkTask.Repair, WorkTask.Roof") && code.Contains("listerBuildingsRepairable"), "mended before the cold: a work party of the game's own repairs and roof patching");
        C(code.Contains("PlaySpot.Water") && code.Contains("PlaySpots.WaterCell("), "the water: the play-outs' own water place");
        C(code.Contains("NewcomerBook.Of(map)") && code.Contains("NewcomerState.Gone") && code.Contains("!a.RaceProps.predator"),
            "the newcomers: the living land's own newcomer animals, never a hunter of others");
        foreach (Match m in Regex.Matches(code, "\"(CC_R8L_[A-Za-z_]+)\""))
            C(keyed.ContainsKey(m.Groups[1].Value), $"the key {m.Groups[1].Value} has its words");
        foreach (var k in keyed.Keys)
        {
            // A life goal's spark in words is looked up by the memory's name (SaveWordsTests): one of the round's goals' sparks.
            if (k.StartsWith("CC_Asp_Spark_thought_"))
                C(allDefs.Any(d => d.Descendants("li").Any(li => li.Value == "thought:" + k.Substring("CC_Asp_Spark_thought_".Length))), $"the key {k} names a memory that sparks a life goal");
            else C(Regex.IsMatch(code, "\"" + k + "\"") || allDefs.Any(d => d.ToString().Contains(k)), $"the key {k} is used");
            C(Plain(keyed[k]), $"{k}: plain words");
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
                     ("WorkTypeDef", "Hunting"), ("WorkTypeDef", "Mining"), ("WorkTypeDef", "Cooking"), ("WorkTypeDef", "Construction"), ("WorkTypeDef", "Doctor"),
                     ("WorkTypeDef", "Crafting"), ("WorkTypeDef", "Smithing"), ("WorkTypeDef", "Tailoring"), ("WorkTypeDef", "Art"), ("RecordDef", "KillsAnimals"),
                     ("RecordDef", "CellsMined"), ("RecordDef", "MealsCooked"), ("RecordDef", "PlantsHarvested"), ("JobDef", "Mine"), ("JobDef", "Goto"),
                     ("DesignationDef", "Mine"), ("DesignationDef", "HarvestPlant"), ("DesignationDef", "CutPlant"), ("JobDef", "Rimfolk_DrillBout")
                 })
            C(active.Contains(type + "|" + name), $"{type} {name} is in the player's active mods");

        // ================= Personal stories =================

        var arcs = Defs("ArcDefs/Rimfolk_Round8_Lives_Arcs.xml").Elements("ColonyCouncil.ArcDef").ToList();
        C(arcs.Count == 4, $"four personal stories ({arcs.Count})");
        var talks = Defs("ArcDefs/Rimfolk_Round8_Lives_Arcs.xml").Elements("InteractionDef").Select(Name).ToHashSet();
        var skillOf = new Dictionary<string, string>
        {
            { "Rimfolk_R8L_Arc_FirstHunt", "SkillDefOf.Shooting" }, { "Rimfolk_R8L_Arc_Seam", "SkillDefOf.Mining" },
            { "Rimfolk_R8L_Arc_DishFromHome", "SkillDefOf.Cooking" }, { "Rimfolk_R8L_Arc_Sparring", "SkillDefOf.Melee" }
        };
        var arcTags = new HashSet<string>(eraTags) { "winter", "summer", "snow", "otherdead", "otherleft", "timeout", "fight", "gone", "blow" };
        var keeps = new HashSet<string> { "DilemmaEffect_Feast", "DilemmaEffect_Learn", "ArcEffect_Passion", "ArcEffect_Tie", "ArcEffect_Mentorship" };
        foreach (var a in arcs)
        {
            string name = Name(a);
            C(skillOf.ContainsKey(name), $"{name}: one of the round's four");
            string worker = ((string)a.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            var body = Regex.Match(code, @"class " + worker + @"\b[\s\S]*?(?=\n    /// <summary>|\n    // ====|$)").Value;
            C(worker.StartsWith("R8LArcWorker_") && body.Length > 0, $"{name}: its worker {worker} is the round's");
            if (skillOf.TryGetValue(name, out var sk)) C(body.Contains("skill = " + sk), $"{name}: about {sk.Replace("SkillDefOf.", "")}, a skill the stories had least of");
            var stages = a.Element("stages")!.Elements("li").ToList();
            C(stages.Count >= 3 && stages.Count <= 5, $"{name}: three to five stages");
            foreach (var g in a.Descendants("gate").Concat(a.Descendants("or").SelectMany(o => o.Elements("li"))))
            {
                var gateTalk = (string)g.Element("talk");
                if (gateTalk != null) C(talks.Contains(gateTalk), $"{name}: its talk {gateTalk} is the round's own");
            }
            var end = stages.Last().Element("effects")?.Elements("li").Select(Cls).ToList() ?? new List<string>();
            C(end.Any(keeps.Contains), $"{name}: ends in something the game keeps (a supper, practice, a passion, a friendship)");
            foreach (var th in a.Descendants("thought")) C(thoughtNames.Contains(th.Value), $"{name}: its mood {th.Value} exists");
            var all = a.Descendants("li").Where(li => li.Parent != null && (Tones.Contains(li.Parent.Name.LocalName) || li.Parent.Name.LocalName == "chronicle" || li.Parent.Name.LocalName == "fizzleChronicle")).Select(li => li.Value).ToList();
            var eras = new HashSet<string>();
            foreach (var line in all)
            {
                string body2 = Strip(line, out var ts);
                C(ts.All(arcTags.Contains), $"{name}: only known tags in \"{line}\"");
                foreach (var t in ts) if (eraTags.Contains(t)) eras.Add(t);
                C(Flavour(body2), $"{name}: no em dash, countdown or god in \"{body2}\"");
                foreach (Match m in Regex.Matches(body2, @"\{([A-Za-z_]+)\}"))
                    C(Regex.IsMatch(m.Groups[1].Value, "^(PAWN|OTHER)_(nameDef|pronoun|possessive|objective)$|^(SKILL|NAME)$"), $"{name}: {{{m.Groups[1].Value}}} is filled in \"{body2}\"");
            }
            C(eras.Count >= 2, $"{name}: lines in the forms of the ages ({string.Join(", ", eras)})");
            C(Lines(a.Element("fizzle")).Any(), $"{name}: a way to come to nothing");
        }
        foreach (var name in new[] { "Rimfolk_R8L_Arc_Seam", "Rimfolk_R8L_Arc_DishFromHome" })
        {
            var a = arcs.First(x => Name(x) == name);
            C((string)a.Element("needsOther") == "false", $"{name}: only leans on someone, so goes on without them");
            var lines = a.Element("stages")!.Descendants("li").Select(li => li.Value).Where(v => !v.Contains("Class")).ToList();
            C(!lines.Any(l => l.Contains("{OTHER")), $"{name}: no line names the other, who may be nobody");
        }
        var seam = arcs.First(x => Name(x) == "Rimfolk_R8L_Arc_Seam");
        C(seam.Descendants("kind").Any(k => k.Value == "Custom") && code.Contains("public override void Settle(Arc arc)"), "the seam: marked for mining when its days at the rock face are done, then dug out");
        var spar = arcs.First(x => Name(x) == "Rimfolk_R8L_Arc_Sparring");
        C(spar.Descendants("or").Any(o => o.Descendants("kind").Any(k => k.Value == "Practice")), "sparring: with answers not played out, practice by the game's own means moves it on");
        C(spar.Descendants("li").Any(li => li.Value.StartsWith("[blow]")) && code.Contains("arc.tag = \"blow\""), "sparring: a bout cut short by a real blow is told as such");
        var hunt = arcs.First(x => Name(x) == "Rimfolk_R8L_Arc_FirstHunt");
        C(hunt.Descendants("record").Any(r => r.Value == "KillsAnimals") && hunt.Descendants("li").Any(li => Cls(li) == "ArcEffect_Mentorship"), "the first hunt: a real mentorship, and the game's own record of a kill");

        // ================= Wishes =================

        var wishes = Defs("WishDefs/Rimfolk_Round8_Lives_Wishes.xml").Elements("ColonyCouncil.WishDef").ToList();
        C(wishes.Count == 5, $"five wishes ({wishes.Count})");
        foreach (var w in wishes)
        {
            string name = Name(w);
            string worker = ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(worker.StartsWith("R8LWishWorker_") && code.Contains("class " + worker + " "), $"{name}: its worker {worker} is the round's");
            C(thoughtNames.Contains((string)w.Element("grantedThought") ?? ""), $"{name}: its mood exists");
            C((string)w.Element("lasting") != "true", $"{name}: a one-off, not watched");
            var req = Lines(w.Element("request")).ToList();
            C(req.Select(x => x.tone).Distinct().Count() == 6, $"{name}: asked in every voice");
            C(req.Count(x => Strip(x.line, out var ts) != null && ts.Any(eraTags.Contains)) >= 2, $"{name}: asked in the forms of the ages");
            foreach (var (tone, line) in req.Concat(Lines(w.Element("thanks"))).Concat(Lines(w.Element("expired"))))
            {
                string body = Strip(line, out var ts);
                C(ts.All(eraTags.Contains), $"{name}: only the ages' tags in \"{line}\"");
                C(Flavour(body), $"{name}: no em dash, countdown or god in \"{body}\"");
                foreach (Match m in Regex.Matches(body, @"\{([A-Za-z_]+)\}"))
                    C(Regex.IsMatch(m.Groups[1].Value, "^(FOR|OTHER)_(nameDef|pronoun|possessive|objective)$|^(SUBJECT|THINGBARE|TARGET)$"), $"{name}: {{{m.Groups[1].Value}}} is filled in \"{body}\"");
                C(!Regex.IsMatch(body, @"\{THING\}"), $"{name}: the thing by its bare name, never with an article added twice: \"{body}\"");
            }
            C(Plain((string)w.Element("fulfilledWhen") ?? "") && Plain((string)w.Element("description") ?? ""), $"{name}: plain words for what it takes");
        }
        foreach (var (key, what) in new[] { ("CC_R8L_Promise_Water", "an afternoon at the water"), ("CC_R8L_Promise_Newcomers", "a walk out to the new animals"), ("CC_R8L_Promise_Preserve", "a bill at the bench"),
                     ("CC_R8L_Promise_Mend", "a work party of repairs"), ("CC_R8L_Promise_Herbs", "the herbs marked for harvest") })
            C(code.Contains("\"" + key + "\""), $"a promise sets something going on the map: {what}");

        // ================= Life goals =================

        var goals = Defs("AspirationDefs/Rimfolk_Round8_Lives_Aspirations.xml").Elements("ColonyCouncil.AspirationDef").ToList();
        C(goals.Count == 3, $"three life goals ({goals.Count})");
        C(goals.Select(g => (string)g.Element("skill")).OrderBy(x => x).SequenceEqual(new[] { "Cooking", "Melee", "Mining" }), "about mining, cooking and fighting up close, the skills the goals had least of");
        foreach (var g in goals)
        {
            string name = Name(g);
            C((string)g.Element("workerClass") == "ColonyCouncil.AspirationWorker_Skill", $"{name}: the skill worker, so reaching it marks the skill");
            foreach (var s in Lis(g, "sparks").Where(x => x.StartsWith("thought:"))) C(thoughtNames.Contains(s.Substring(8)), $"{name}: sparked by {s}, which exists");
            foreach (var (tone, line) in Lines(g.Element("chosen")).Concat(Lines(g.Element("achieved"))))
            {
                string body = Strip(line, out var ts);
                C(Flavour(body), $"{name}: no em dash, countdown or god in \"{body}\"");
                C(ts.All(t => eraTags.Contains(t) || t == "sparked" || t.StartsWith("spark:")), $"{name}: only the ages' and the sparks' tags in \"{line}\"");
            }
        }
        var young = goals.First(g => Name(g) == "Rimfolk_R8L_Asp_HoldMyOwn");
        C(young.Element("who")?.Element("maxAge")?.Value == "19" && Lis(young, "forbiddenBy").Contains("NoViolence"), "able to hold my own: a young one's, never for one whose faith forbids fighting");

        // ================= Ambitions =================

        var ambitions = Defs("AmbitionDefs/Rimfolk_Round8_Lives_Ambitions.xml").Elements("ColonyCouncil.AmbitionDef").ToList();
        C(ambitions.Count == 3, $"three ambitions ({ambitions.Count})");
        foreach (var a in ambitions)
        {
            string name = Name(a);
            C(a.Element("achievedEffects")?.Elements("li").Any(li => Cls(li).StartsWith("DilemmaEffect_")) ?? false, $"{name}: reached, something set going on the map");
            C(Lis(a, "proposerSkills").Any(), $"{name}: pitched by those who love its work");
            C(Lines(a.Element("pitch")).Count(x => Strip(x.line, out var ts) != null && ts.Any(eraTags.Contains)) >= 2, $"{name}: pitched in the forms of the ages");
            foreach (var (tone, line) in Lines(a.Element("pitch")).Concat(Lines(a.Element("achieved"))))
                C(Flavour(Strip(line, out _)), $"{name}: no em dash, countdown or god in \"{line}\"");
            foreach (var li in a.Element("goals")!.Elements("li"))
            {
                string cls = Cls(li);
                C(cls == "Goal_Record" || cls == "Goal_SkillDepth" || (cls.StartsWith("R8LGoal_") && code.Contains("class " + cls + " ")), $"{name}: its goal {cls} exists");
                string rec = (string)li.Element("record");
                if (rec != null) C(active.Contains("RecordDef|" + rec), $"{name}: the record {rec} is the game's");
            }
        }
        C(code.Contains("SpawnedColonyAnimals.Count >= animals"), "hands for the herd: pitched only with a herd to handle");

        // ================= Moments between people =================

        var events = Defs("SocialEventDefs/Rimfolk_Round8_Together_SocialEvents.xml").Elements("ColonyCouncil.SocialEventDef").ToList();
        C(events.Count == 4, $"four moments between people ({events.Count})");
        var allowed = new HashSet<string> { "DilemmaEffect_Thought", "DilemmaEffect_Learn", "R5TMemoryEffect" };
        var memoryGivers = new Dictionary<string, string>();
        foreach (var e in events)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_R8L_Soc_"), $"{name}: the round's name");
            var texts = Lis(e, "texts");
            C(texts.Count >= 5 && texts.Count(t => !t.StartsWith("[")) >= 3, $"{name}: five ways to tell it or more, three in any age");
            C(texts.Where(t => t.StartsWith("[")).SelectMany(t => { Strip(t, out var ts); return ts; }).Distinct().Count() >= 3, $"{name}: told in the forms of the ages");
            bool work = e.Element("sameWork") != null;
            foreach (var t in texts)
            {
                string body = Strip(t, out var ts);
                C(ts.All(eraTags.Contains), $"{name}: only the ages' tags in \"{t}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
                foreach (Match m in Regex.Matches(body, @"\{([A-Za-z_]+)\}"))
                    C(Regex.IsMatch(m.Groups[1].Value, "^(A|B)_(nameDef|pronoun|possessive|objective)$") || (m.Groups[1].Value == "WORK" && work), $"{name}: {{{m.Groups[1].Value}}} is filled in \"{body}\"");
                C(!Regex.IsMatch(body, @"^\{[AB]_(pronoun|possessive|objective)\}"), $"{name}: the text doesn't open with a pronoun (the game leaves a text's first letter as it is) in \"{body}\"");
            }
            foreach (var li in e.Element("effects")!.Elements("li"))
            {
                C(allowed.Contains(Cls(li)), $"{name}: {Cls(li)} is a moment's effect (a memory, a mood, a little learned), nothing staged and no hurt");
                foreach (var th in li.Elements("thought")) C(thoughtNames.Contains(th.Value), $"{name}: its mood {th.Value} exists");
                if (Cls(li) == "R5TMemoryEffect")
                {
                    memoryGivers[(string)li.Element("memory")] = name;
                    C(Regex.Matches((string)li.Element("label") ?? "", @"\{([A-Za-z_]+)\}").All(m => m.Groups[1].Value == "YEAR" || m.Groups[1].Value == "SEASON"), $"{name}: the memory's label says when it was");
                }
            }
            foreach (var w in Lis(e, "sameWork")) C(active.Contains("WorkTypeDef|" + w), $"{name}: the work {w} is in the player's active mods");
            foreach (var role in e.Elements().Where(x => x.Name.LocalName is "roleA" or "roleB"))
            {
                string t = (string)role.Element("tags");
                if (t != null) C(TogetherFourMath.NeedsMoment(t), $"{name}: \"{t}\" is read from the moment");
            }
            C(e.Element("note") != null && Plain((string)e.Element("note")), $"{name}: a plain note for the tie's history");
        }
        var tagsAll = string.Join(",", events.SelectMany(e => e.Descendants("tags")).Select(x => x.Value));
        C(tagsAll.Contains("work:Hunting") && tagsAll.Contains("storm") && events.Any(e => Lis(e, "sameWork").Contains("Mining")) && events.Any(e => Lis(e, "sameWork").Contains("Smithing")),
            "the hunt, the storm, the rock face and the benches");

        // ================= Shared memories and their talk =================

        var memories = Defs("SharedMemoryDefs/Rimfolk_Round8_Together_Memories.xml").Elements("ColonyCouncil.SharedMemoryDef").ToList();
        var talk = allDefs.SelectMany(d => d.Elements("ColonyCouncil.TalkLinesDef")).ToList();
        var talkTags = new HashSet<string> { "byme", "byother", "first", "fresh", "told", "worn", "spring", "summer", "fall", "winter", "evening", "rain", "lowtech", "!lowtech" };
        C(memories.Count == 3, $"three shared memories ({memories.Count})");
        foreach (var m in memories)
        {
            string name = Name(m);
            C(name.StartsWith("Rimfolk_R8L_Mem_"), $"{name}: the round's name");
            C(((string)m.Element("text") ?? "").Contains("{LABEL}") && Plain((string)m.Element("text")), $"{name}: its text says what it was, plainly");
            C(memoryGivers.ContainsKey(name), $"{name}: given by one of the round's moments");
            var own = talk.Where(l => (string)l.Element("memory") == name).ToList();
            foreach (var turn in new[] { "Open", "Reply", "Close" })
                C(own.Any(l => (string)l.Element("turn") == turn && l.Element("outcomes")!.Elements("li").Any(o => o.Value == "Reminisce")), $"{name}: lines to {turn.ToLowerInvariant()} with");
            var lines = own.SelectMany(l => l.Descendants("li").Where(li => li.Parent?.Parent?.Name.LocalName == "lines")).Select(li => li.Value).ToList();
            C(lines.Count >= 30, $"{name}: thirty lines or more of its own ({lines.Count})");
            C(own.All(l => Tones.All(t => l.Element("lines")!.Element(t) != null) || (string)l.Element("turn") == "Close"), $"{name}: the opening and the reply in every voice");
            foreach (var line in lines)
            {
                string body = Strip(line, out var ts);
                C(ts.All(talkTags.Contains), $"{name}: only the talk's own tags in \"{line}\"");
                string shown = body.Replace("{OTHER}", "Margaret").Replace("{LABEL}", "the fight with Iron Hand");
                C(OneSentence(shown) && shown.Length <= 90, $"{name}: one short sentence said aloud: \"{body}\"");
                C(Regex.Matches(body, @"\{([A-Za-z_]+)\}").All(x => x.Groups[1].Value == "LABEL" || x.Groups[1].Value == "OTHER"), $"{name}: only {{LABEL}} and {{OTHER}} in \"{body}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
            }
        }

        // ================= Quirks =================

        var quirks = Defs("QuirkDefs/Rimfolk_Round8_Together_Quirks.xml").Elements("ColonyCouncil.QuirkDef").ToList();
        C(quirks.Count == 3, $"three quirks ({quirks.Count})");
        var bubblePools = Defs("FlavorPoolDefs/Rimfolk_Round8_Together_Bubbles.xml").Elements("ColonyCouncil.FlavorPoolDef").ToDictionary(Name, p => p);
        var dreams = Defs("DreamDefs/Rimfolk_Round8_Lives_Dreams.xml").Elements("ColonyCouncil.DreamDef").ToList();
        var roundThoughts = Defs("ThoughtDefs/Rimfolk_Round8_Lives_Thoughts.xml").Elements("ThoughtDef").Select(Name).ToHashSet();
        foreach (var q in quirks)
        {
            string name = Name(q);
            C(name.StartsWith("Rimfolk_R8L_Quirk_"), $"{name}: the round's name");
            var after = Lis(q, "afterThoughts");
            C(after.Count > 0 && after.All(thoughtNames.Contains) && after.Any(roundThoughts.Contains), $"{name}: picked up after one of the round's memories");
            C(q.Element("byNature") == null && q.Element("afterBattle") == null && q.Element("condition") == null && q.Element("hediff") == null, $"{name}: only from what happened, no mood or knack of its own");
            float chance = float.Parse((string)q.Element("chance") ?? "0.1", CultureInfo.InvariantCulture);
            float days = float.Parse((string)q.Element("days") ?? "0", CultureInfo.InvariantCulture);
            C(chance > 0f && chance <= 0.08f && days > 0f && days <= 300f, $"{name}: comes seldom and fades in its time");
            C(Lines(q.Element("gained")).Select(x => x.tone).Distinct().Count() == 6 && Lines(q.Element("faded")).Any(), $"{name}: gained in six voices, and a word when it fades");
            foreach (var (tone, line) in Lines(q.Element("gained")).Concat(Lines(q.Element("faded"))))
            {
                string body = Strip(line, out var ts);
                C(ts.All(t => t == "child" || eraTags.Contains(t)), $"{name}: only the ages' tags and [child] in \"{line}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
            }
            var m = Regex.Match(code, "add\\(\"" + name + "\", \"([A-Za-z0-9_]+)\"");
            C(m.Success && bubblePools.ContainsKey(m.Groups[1].Value), $"{name}: shows over a head now and then, from a pool that exists");
            C(dreams.Any(d => ((string)d.Element("dreamer")?.Element("tags") ?? "").Split('|').Contains("quirk:" + name)), $"{name}: dreams of its own");
        }
        foreach (var (pool, p) in bubblePools)
        {
            var lines = p.Descendants("li").Select(li => li.Value).ToList();
            C(lines.Count >= 6, $"{pool}: six lines or more ({lines.Count})");
            foreach (var line in lines)
            {
                string body = Strip(line, out _);
                C(OneSentence(body) && body.Length <= 90 && !body.StartsWith("\"") && !Regex.IsMatch(body, @"\{"), $"{pool}: one short sentence said over a head: \"{body}\"");
                C(Plain(body), $"{pool}: plain words in \"{body}\"");
            }
        }

        // ================= Dreams =================

        var quirkDreams = dreams.Where(d => ((string)d.Element("dreamer")?.Element("tags") ?? "").StartsWith("quirk:")).ToList();
        var changing = dreams.Except(quirkDreams).ToList();
        C(changing.Count == 6, $"six dreams that change something ({changing.Count})");
        C(quirkDreams.Count >= 3 && quirkDreams.Any(d => (string)d.Element("kind") == "Nightmare"), "dreams for the quirks, not every one a sweet one");
        var wishNames = allDefs.SelectMany(d => d.Elements("ColonyCouncil.WishDef")).Select(Name).ToHashSet();
        foreach (var d in dreams)
        {
            string name = Name(d);
            C(name.StartsWith("Rimfolk_R8L_Dream_"), $"{name}: the round's name");
            var effects = d.Element("effects")?.Elements("li").Select(Cls).ToList() ?? new List<string>();
            string wish = (string)d.Element("wish");
            bool matters = effects.Any(c => c != "DilemmaEffect_Thought") || wish != null || (string)d.Element("notable") == "true";
            if (changing.Contains(d)) C(matters && (effects.Any(c => c != "DilemmaEffect_Thought") || wish != null), $"{name}: changes something the game keeps (practice, research, a wish)");
            if (wish != null) C(wishNames.Contains(wish), $"{name}: its wish {wish} exists");
            C(d.Element("lines")?.Elements().Count(t => t.Elements("li").Any()) == 6, $"{name}: in every voice");
            var dtags = ((string)d.Element("dreamer")?.Element("tags") ?? "").Split('|');
            foreach (var (tone, line) in Lines(d.Element("lines")))
            {
                string body = Strip(line, out var ts);
                C(ts.All(t => eraTags.Contains(t) || dtags.Contains(t)), $"{name}: only the ages' tags or its own quirk's in \"{line}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
            }
        }
        var seasonsOf = changing.SelectMany(d => Lis(d, "seasons")).ToHashSet();
        C(seasonsOf.Contains("Spring") && seasonsOf.Contains("Summer") && seasonsOf.Contains("Fall"), "the spring, the summer and the autumn, which the dreams that matter had least of");
        C(changing.Any(d => d.Descendants("li").Any(li => Cls(li) == "DilemmaEffect_Research")) && changing.Any(d => d.Descendants("skill").Any(s => s.Value == "Construction")),
            "study and building, which no dream that matters touched");

        // ================= Their moods =================

        foreach (var th in Defs("ThoughtDefs/Rimfolk_Round8_Lives_Thoughts.xml").Elements("ThoughtDef"))
        {
            string name = Name(th);
            C(name.StartsWith("Rimfolk_R8L_"), $"{name}: the round's name");
            float mood = float.Parse(th.Descendants("baseMoodEffect").First().Value, CultureInfo.InvariantCulture);
            bool instead = th.Descendants("li").Any(x => (string)x.Attribute("Class") == "ColonyCouncil.RewardInstead");
            C(mood >= 0f && mood <= 5f, $"{name}: modest, as every story's, wish's and moment's are");
            C(!instead || mood == 0f, $"{name}: something instead of mood gives no mood");
            if ((string)th.Element("thoughtClass") == "ColonyCouncil.Thought_CouncilSocial") C((string)th.Element("stackLimitForSameOtherPawn") == "1", $"{name}: about the other one, once each");
            C(Plain(th.Descendants("description").First().Value) && Plain(th.Descendants("label").First().Value), $"{name}: plain words");
            C(allDefs.Any(d => d.Descendants().Any(x => x.Value == name && x.Name.LocalName != "defName")), $"{name}: given by one of the round's pieces");
        }

        C(Regex.Matches(File.ReadAllText(Path.Combine(root, "docs", "content-round-8-lives.md")), "[Nn]ot a duplicate of").Count >= 30, "the list says what each piece is not a duplicate of");
        return n;
    }
}
