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
/// Content round 9, the people (docs/content-round-9-people.md; the player's word of 2 December 2026, "do another large content
/// expansion &amp; review &amp; improvement"). The rules without game types (Arcs/Round9PeopleMath.cs), and the defs and code: four
/// personal stories, five wishes, three life goals, three ambitions, four moments between people, three shared memories with
/// their talk, three quirks with their dreams and words over the head, five dreams that change something, three callers at the
/// gate, three encounters and two missions. Each on a frame and a worker that exist, playing out on the map where the words say
/// so, with a real effect; every age's form; plain words where the plain rule holds and the flavour style where it doesn't; no
/// countdowns and no god; nothing read by kin; the evening bout's one hurt through the shared budget; Quiet Wonders' effects
/// with the game's own as the fallback; the game's defs read by name from the player's active mods; nothing saved of its own.
/// </summary>
public static class Round9PeopleTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 9 people: " + what);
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
        bool NoGod(string s) => !godNames.Any(g => Regex.IsMatch(s, @"\b" + g + @"\b")) && !Regex.IsMatch(s, @"\b(gods?|church|temple|priest|monks?)\b", RegexOptions.IgnoreCase);
        // The flavour style (stories, wishes, life goals, ambitions): no em dash, no countdown, no god.
        bool Flavour(string s) => !s.Contains('—') && !Countdown(s) && NoGod(s);
        // The plain rule (moments, memories, quirks, dreams, words over the head, cards, messages): no exclamation either.
        bool Plain(string s) => Flavour(s) && !s.Contains('!');
        var eraTags = new HashSet<string> { "tribal", "medieval", "industrial", "spacer", "lowtech", "!lowtech" };
        var allDefs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f).Root!).ToList();
        var thoughtNames = allDefs.SelectMany(d => d.Elements("ThoughtDef")).Select(Name).ToHashSet();
        string code = Code("Arcs/Round9People.cs");
        string math = Code("Arcs/Round9PeopleMath.cs");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round9_People.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);

        // ================= The rules =================

        C(R9PMath.CoatTailor(5) && !R9PMath.CoatTailor(4), "a coat: a tailor of 5 or more");
        C(R9PMath.NeedsCoat(10f, false) && R9PMath.NeedsCoat(-4f, false) && !R9PMath.NeedsCoat(-5f, false) && !R9PMath.NeedsCoat(16f, true),
            "a coat: for someone not dressed for the cold, with nothing over their clothes");
        C(R9PMath.WarmEnough(10f) && !R9PMath.WarmEnough(9.9f), "a coat worth making keeps out the cold");
        C(R9PMath.ReadCoatKey(R9PMath.CoatKey("Make_Apparel_Parka", 4321), out string cr, out int cn) && cr == "Make_Apparel_Parka" && cn == 4321
          && R9PMath.ReadCoatKey(R9PMath.CoatKey("X", -1), out _, out int none) && none == -1 && !R9PMath.ReadCoatKey("", out _, out _) && !R9PMath.ReadCoatKey("|5", out _, out _)
          && !R9PMath.ReadCoatKey("X|y", out _, out _), "the coat's key keeps the recipe and the newest of its kind when the bill was set");
        C(R9PMath.NewerThan(10, 9) && !R9PMath.NewerThan(9, 9) && R9PMath.NewerThan(0, -1) && !R9PMath.NewerThan(5, -2), "the coat: anything made since the bill");
        C(R9PMath.NursePair(4, 5, -5) && R9PMath.NursePair(6, -9, 20) && !R9PMath.NursePair(3, 30, 30) && !R9PMath.NursePair(8, 4, 4) && !R9PMath.NursePair(8, 30, -10),
            "nursed through: a doctor of 4 or more and someone either of them likes, never two who dislike each other");
        C(R9PMath.NursedIllness(true, true, false) && !R9PMath.NursedIllness(false, true, false) && !R9PMath.NursedIllness(true, false, false) && !R9PMath.NursedIllness(true, true, true),
            "nursed through: an illness the body fights off, tended, not yet beaten");
        C(R9PMath.HallArtist(6, false, 30f) && R9PMath.HallArtist(3, true, 40f) && !R9PMath.HallArtist(5, false, 60f) && !R9PMath.HallArtist(2, true, 60f) && !R9PMath.HallArtist(12, true, 29f),
            "a piece for the hall: a good hand or a keen one, here a month");
        C(R9PMath.BookKeeper(5, false, 20f) && R9PMath.BookKeeper(3, true, 20f) && !R9PMath.BookKeeper(4, false, 50f) && !R9PMath.BookKeeper(9, true, 19f),
            "the year in a book: someone who likes to know things, here a while");
        C(R9PMath.SeasonKey(5503, 3) + 1 == R9PMath.SeasonKey(5504, 0) && R9PMath.SeasonKey(5503, 9) == R9PMath.SeasonKey(5503, 3)
          && R9PMath.SeasonTurned(R9PMath.SeasonKey(5503, 2), R9PMath.SeasonKey(5503, 3)) && !R9PMath.SeasonTurned(R9PMath.SeasonKey(5503, 2), R9PMath.SeasonKey(5503, 2))
          && !R9PMath.SeasonTurned(-1, 5), "the year in a book: a season turned since");
        C(R9PMath.SeasonTag("Wet") == "wetseason" && R9PMath.SeasonTag("Snowless") == "snowless" && R9PMath.SeasonTag("Ordinary") == null && R9PMath.SeasonTag(null) == null
          && R9PMath.SeasonTags.Length == 6 && R9PMath.SeasonTags.All(t => new[] { "Wet", "Dry", "Warm", "Cold", "Snowy", "Snowless" }.Any(k => R9PMath.SeasonTag(k) == t)),
            "the year in a book: every character of the season the living land has, as a tag for the lines");
        C(R9PMath.BookResearchShare <= 0.1f && R9PMath.BookResearchMax <= 600f, "the book helps the research in hand a little");
        C(R9PMath.BoutPair(5, 6, 0, 0, false) && R9PMath.BoutPair(9, 9, 10, 10, false) && !R9PMath.BoutPair(9, 8, 10, 10, false) && !R9PMath.BoutPair(2, 5, 10, 10, false)
          && !R9PMath.BoutPair(5, 9, -1, 10, false) && !R9PMath.BoutPair(5, 9, 10, 10, true), "an evening bout: a partner of 6 or more and as good, no dislike, never rivals");
        C(R9PMath.BoutXpAsker > R9PMath.BoutXpPartner && R9PMath.BoutXpAsker <= 400f && R9PMath.BoutCallDue(-1, 0) && R9PMath.BoutCallDue(4, 5) && !R9PMath.BoutCallDue(5, 5),
            "an evening bout: called once a day at most, and only a little learned");
        C(R9PMath.FirstAidPair(0, 6) && R9PMath.FirstAidPair(3, 6) && !R9PMath.FirstAidPair(4, 12) && !R9PMath.FirstAidPair(3, 5) && !R9PMath.FirstAidPair(1, 3),
            "shown how to tend a wound: someone who can hardly, and a doctor of 6 or more, three better");
        C(R9PMath.HerdInWorth(1, 2, true) && !R9PMath.HerdInWorth(0, 5, true) && !R9PMath.HerdInWorth(2, 1, true) && !R9PMath.HerdInWorth(2, 5, false),
            "the herd in: a hunter of the wild near, the herd out, a barn or a pen to go to");
        C(R9PMath.Dusk(17) && R9PMath.Dusk(2) && !R9PMath.Dusk(6) && !R9PMath.Dusk(16), "the herd belongs in of an evening and at night");
        C(R9PMath.HotMealWorth(true, 8, 3, 3) && !R9PMath.HotMealWorth(false, 20, 5, 9) && !R9PMath.HotMealWorth(true, 7, 5, 9) && !R9PMath.HotMealWorth(true, 20, 2, 9) && !R9PMath.HotMealWorth(true, 20, 5, 4),
            "a hot meal out: autumn, ripe crops, three hands or more at them, a meal for each");
        C(R9PMath.RuinName("AncientConcreteWall") && R9PMath.RuinName("RR_RuinedWall") && !R9PMath.RuinName("AncientCryptosleepCasket") && !R9PMath.RuinName("AncientMechDrop")
          && !R9PMath.RuinName("AncientSecurityTurret") && !R9PMath.RuinName("Wall") && !R9PMath.RuinName(null), "the old ruins: anything of the old days by its name, never a casket, a machine or a turret");
        C(R9PMath.Worn(49, 100) && !R9PMath.Worn(50, 100) && !R9PMath.Worn(10, 0), "worn: below half its hit points");
        C(R9PMath.FairPrice(100f, 100f) && !R9PMath.FairPrice(200f, 100f) && !R9PMath.FairPrice(50f, 100f) && !R9PMath.FairPrice(5f, 0f), "a caller's price is about the goods' own worth");

        // ================= The code =================

        foreach (Match m in Regex.Matches(code + "\n" + math, @"\b(?:public|internal|private)\s+(?:static\s+|abstract\s+|sealed\s+)*class\s+(\w+)"))
            C(m.Groups[1].Value.StartsWith("R9P"), $"the class {m.Groups[1].Value} carries the round's prefix");
        C(!Regex.IsMatch(code + math, @"Scribe_|Sched\.|:\s*GameComponent\b|MapComponent|HarmonyPatch"), "nothing saved of its own, no schedule and no patch of its own");
        C(!Regex.IsMatch(code, @"Harm\.(Injure|Ail|Roll)|TakeDamage\(|HediffMaker|StartSocialFight|\bMentalState\b"), "nobody is hurt by the round's own code");
        C(code.Contains("DrillBouts.Begin(map, a, b, ra, rb, false, false, false, \"spar\", HarmKinds.Drills, HarmSixMath.SparBlowChance)"),
            "the one hurt: the evening bout's real blow, one in twenty-five, through the shared budget (the colony's own bouts, shown by word and mark)");
        C(code.Contains("Harm.SystemOn(HarmKinds.Drills.system)") && code.Contains("JoyUtility.EnjoyableOutsideNow(map)") && code.Contains("HarmMath.DrillHour("),
            "the bout only with the drills' harm on, in the evening, in weather fit to be out");
        C(code.Contains("!OwnHappenings.Held(p)") && code.Contains("PlayOuts.Interruptible(p)") && code.Contains("Round4Lives.Free(o)"),
            "nobody is called to a bout or a coat who is held, drafted, in a break or busy with something that matters more");
        C(!Regex.IsMatch(code, @"ArcUtil\.(Kin|Closest|Closeness)\(|Family\.|familyByBlood") && code.Contains("ArcUtil.Opinion(o, p) + ArcUtil.Opinion(p, o)"),
            "the colony is the family: whom a story leans on is chosen by how they feel about each other, never by kin");
        C(code.Contains("Round4Lives.WalkTo(w.Beneficiary, t)"), "a wish's walk with answers not played out takes only someone free to go (Round4Lives.WalkTo)");
        C(Code("Immersion/HabitBubbles.cs").Contains("R9PLives.Bubbles(Add);"), "the quirks' words go on the habits' list");
        C(code.Contains("QuietWondersFx.Show(") && code.Contains("QuietWondersFx.Scatter(") && code.Contains("QWPMath.Sparkle") && code.Contains("QWPMath.BuildDust")
          && code.Contains("FleckMaker.ThrowMetaIcon(") && code.Contains("FleckMaker.ThrowDustPuffThick("),
            "what the round shows on the map is Quiet Wonders' (sparkles, dust), with the game's own as the fallback when it shows nothing");
        C(code.Contains("ApparelLayerDefOf.Shell") && code.Contains("StatDefOf.Insulation_Cold") && code.Contains("r.ProducedThingDef") && !Regex.IsMatch(code, "\"Apparel_"),
            "the coat: any recipe of any bench, the game's or a mod's, whose garment covers the body and keeps out the cold, never a fixed def");
        C(code.Contains("ThingCategoryDefOf.ApparelArmor") && code.Contains("StatDefOf.ArmorRating_Sharp") && R9PMath.CoatMaxArmour <= 0.3f,
            "the coat is clothes, never armour (the game's armour category, or a garment that stops a blade)");
        C(code.Contains("VarietyThree.First(bench, bill)") && code.Contains("bill.SetPawnRestriction(p)") && code.Contains("JobDefOf.Wear"),
            "the coat: a bill at the bench for the tailor, first in its list, and the other puts it on with the game's own job");
        C(code.Contains("HediffComp_Immunizable") && code.Contains("h.def.tendable") && !Regex.IsMatch(code, "\"(Flu|Plague|Malaria)\""),
            "nursed through: any illness the game tends and builds immunity to, a mod's too, never a fixed one");
        C(code.Contains("GenConstruct.PlaceBlueprintForInstall(") && code.Contains("Building_Door") && code.Contains("CanPlaceBlueprintAt"),
            "the piece for the hall: set up by the colony's own install, along a wall, never by a door");
        C(code.Contains("LandClimate.SeasonNow(map).kind") && code.Contains("LandClimate.Works(map)"), "the year in a book reads the living land's character of the season");
        C(code.Contains("WorkTask.Herd") && code.Contains("HerdHome.Out(map)") && code.Contains("RaceProps.predator"), "the herd in: the play-outs' own herding, when a hunter of the wild is near");
        C(code.Contains("outdoors = true") && code.Contains("serve = true") && code.Contains("if (!PlayOuts.On"), "a hot meal out: the rounds' meals to those working outside, only with answers on the map");
        C(code.Contains("DilemmaEffect_Lesson") && code.Contains("skill = SkillDefOf.Medicine"), "shown how to tend a wound: a lesson at the doctor's side, in doctoring");
        C(code.Contains("R9PMath.RuinName(") && code.Contains("b.Faction == null") && code.Contains("PlaySpot.Place"), "the old ruins: anything of no one's from the old days, visited where it stands");
        foreach (Match m in Regex.Matches(code, "\"(CC_R9P_[A-Za-z_]+)\""))
            C(keyed.ContainsKey(m.Groups[1].Value), $"the key {m.Groups[1].Value} has its words");
        foreach (var k in keyed.Keys)
        {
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
                     ("WorkTypeDef", "Tailoring"), ("WorkTypeDef", "Art"), ("WorkTypeDef", "Cooking"), ("WorkTypeDef", "Doctor"), ("WorkTypeDef", "Handling"),
                     ("WorkTypeDef", "Growing"), ("WorkTypeDef", "Crafting"), ("WorkTypeDef", "Construction"), ("RecordDef", "ThingsCrafted"), ("JobDef", "Wear"),
                     ("JobDef", "TendPatient"), ("JobDef", "FinishFrame"), ("JobDef", "Repair"), ("JobDef", "Rimfolk_DrillBout"), ("ThingDef", "MedicineHerbal"),
                     ("ThingDef", "Cloth"), ("PawnKindDef", "Dromedary"), ("PawnKindDef", "AEXP_Camel"), ("ApparelLayerDef", "Shell"), ("BodyPartGroupDef", "Torso")
                 })
            C(active.Contains(type + "|" + name), $"{type} {name} is in the player's active mods");

        // ================= Personal stories =================

        var arcs = Defs("ArcDefs/Rimfolk_Round9_Lives_Arcs.xml").Elements("ColonyCouncil.ArcDef").ToList();
        C(arcs.Count == 4, $"four personal stories ({arcs.Count})");
        var talks = Defs("ArcDefs/Rimfolk_Round9_Lives_Arcs.xml").Elements("InteractionDef").Select(Name).ToHashSet();
        var skillOf = new Dictionary<string, string>
        {
            { "Rimfolk_R9P_Arc_WinterCoat", "SkillDefOf.Crafting" }, { "Rimfolk_R9P_Arc_Nursed", "SkillDefOf.Medicine" },
            { "Rimfolk_R9P_Arc_HallPiece", "SkillDefOf.Artistic" }, { "Rimfolk_R9P_Arc_WeatherBook", "SkillDefOf.Intellectual" }
        };
        var arcTags = new HashSet<string>(eraTags) { "winter", "summer", "snow", "rain", "spring", "fall", "otherdead", "otherleft", "timeout", "gone", "made", "placed", "installed" };
        foreach (var t in R9PMath.SeasonTags) arcTags.Add(t);
        var keeps = new HashSet<string> { "DilemmaEffect_Feast", "DilemmaEffect_Gathering", "DilemmaEffect_Toast", "DilemmaEffect_Visit", "DilemmaEffect_Learn", "DilemmaEffect_Research", "ArcEffect_Passion", "ArcEffect_Tie", "R5TMemoryEffect" };
        var eraSeen = new HashSet<string>();
        foreach (var a in arcs)
        {
            string name = Name(a);
            C(skillOf.ContainsKey(name), $"{name}: one of the round's four");
            string worker = ((string)a.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            var body = Regex.Match(code, @"class " + worker + @"\b[\s\S]*?(?=\n    /// <summary>|\n    // ====|$)").Value;
            C(worker.StartsWith("R9PArcWorker_") && body.Length > 0, $"{name}: its worker {worker} is the round's");
            if (skillOf.TryGetValue(name, out var sk)) C(body.Contains("skill = " + sk), $"{name}: about {sk.Replace("SkillDefOf.", "")}, a skill the stories had least of");
            var stages = a.Element("stages")!.Elements("li").ToList();
            C(stages.Count >= 3 && stages.Count <= 5, $"{name}: three to five stages");
            foreach (var g in a.Descendants("gate"))
            {
                var gateTalk = (string)g.Element("talk");
                if (gateTalk != null) C(talks.Contains(gateTalk), $"{name}: its talk {gateTalk} is the round's own");
                if ((string)g.Element("kind") == "Custom") C(body.Contains("CustomGate("), $"{name}: its worker answers its own gates");
            }
            var end = stages.Last().Element("effects")?.Elements("li").Select(Cls).ToList() ?? new List<string>();
            C(end.Any(keeps.Contains), $"{name}: ends in something the game keeps (a gathering, research, practice, a passion, a friendship, a memory)");
            foreach (var th in a.Descendants("thought")) C(thoughtNames.Contains(th.Value), $"{name}: its mood {th.Value} exists");
            var all = a.Descendants("li").Where(li => li.Parent != null && (Tones.Contains(li.Parent.Name.LocalName) || li.Parent.Name.LocalName == "chronicle" || li.Parent.Name.LocalName == "fizzleChronicle")).Select(li => li.Value).ToList();
            var eras = new HashSet<string>();
            foreach (var line in all)
            {
                string body2 = Strip(line, out var ts);
                C(ts.All(t => arcTags.Contains(t.TrimStart('!'))), $"{name}: only known tags in \"{line}\"");
                foreach (var t in ts) if (eraTags.Contains(t)) eras.Add(t);
                C(Flavour(body2), $"{name}: no em dash, countdown or god in \"{body2}\"");
                foreach (Match m in Regex.Matches(body2, @"\{([A-Za-z_]+)\}"))
                    C(Regex.IsMatch(m.Groups[1].Value, "^(PAWN|OTHER)_(nameDef|pronoun|possessive|objective)$|^(SKILL|NAME)$"), $"{name}: {{{m.Groups[1].Value}}} is filled in \"{body2}\"");
                C(!Regex.IsMatch(body2, @"^\{[A-Z]+_(pronoun|possessive|objective)\}"), $"{name}: the text doesn't open with a pronoun (the game leaves a text's first letter as it is) in \"{body2}\"");
            }
            eraSeen.UnionWith(eras);
            C(eras.Count >= 3, $"{name}: lines in the forms of the ages ({string.Join(", ", eras)})");
            C(Lines(a.Element("fizzle")).Any(l => !l.line.StartsWith("[")), $"{name}: a way to come to nothing, and an untagged one to fall back on");
        }
        C(new[] { "tribal", "medieval", "industrial", "spacer" }.All(eraSeen.Contains), "the stories speak in every age");
        var coat = arcs.First(x => Name(x) == "Rimfolk_R9P_Arc_WinterCoat");
        C(coat.Descendants("li").Any(li => Cls(li) == "R5TMemoryEffect" && (string)li.Element("memory") == "Rimfolk_R9P_Mem_Coat") && code.Contains("Round4Lives.Autumn(map)") && code.Contains("Round4Lives.RealWinter(map)"),
            "a coat for the winter: in autumn on land with a real winter, and the coat remembered by the two");
        var book = arcs.First(x => Name(x) == "Rimfolk_R9P_Arc_WeatherBook");
        var bookTags = book.Descendants("li").Select(li => { Strip(li.Value, out var ts); return ts; }).SelectMany(t => t).ToHashSet();
        C(R9PMath.SeasonTags.Count(bookTags.Contains) >= 5 && code.Contains("public override IEnumerable<string> LineTags(Arc arc)"),
            "the year in a book: lines for the living land's own characters of the season");
        foreach (var name in new[] { "Rimfolk_R9P_Arc_HallPiece", "Rimfolk_R9P_Arc_WeatherBook" })
            C((string)arcs.First(x => Name(x) == name).Element("needsOther") == "false", $"{name}: only leans on someone, so goes on without them");
        var nursed = arcs.First(x => Name(x) == "Rimfolk_R9P_Arc_Nursed");
        C(nursed.Descendants("li").Any(li => Cls(li) == "DilemmaEffect_Visit") && nursed.Element("eulogy") != null, "nursed through: a sit together once they are up, and a word if the nurse dies");
        var hall = arcs.First(x => Name(x) == "Rimfolk_R9P_Arc_HallPiece");
        C(hall.Descendants("kind").Any(k => k.Value == "Made") && hall.Descendants("li").Any(li => li.Value.StartsWith("[installed")) && code.Contains("arc.tag = \"installed\""),
            "a piece for the hall: something good made, and its standing in the hall told only once it does");

        // ================= Wishes =================

        var wishes = Defs("WishDefs/Rimfolk_Round9_Lives_Wishes.xml").Elements("ColonyCouncil.WishDef").ToList();
        C(wishes.Count == 5, $"five wishes ({wishes.Count})");
        foreach (var w in wishes)
        {
            string name = Name(w);
            string worker = ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(worker.StartsWith("R9PWishWorker_") && code.Contains("class " + worker + " "), $"{name}: its worker {worker} is the round's");
            C(thoughtNames.Contains((string)w.Element("grantedThought") ?? ""), $"{name}: its mood exists");
            C((string)w.Element("lasting") != "true", $"{name}: a one-off, not watched");
            var req = Lines(w.Element("request")).ToList();
            C(req.Select(x => x.tone).Distinct().Count() == 6, $"{name}: asked in every voice");
            var reqEras = req.SelectMany(x => { Strip(x.line, out var ts); return ts; }).Where(eraTags.Contains).ToHashSet();
            C(reqEras.Contains("medieval") && reqEras.Contains("industrial") && reqEras.Contains("tribal") && reqEras.Contains("spacer"),
                $"{name}: asked in every age's form, the medieval and industrial ones the wishes had fewest of");
            foreach (var (tone, line) in req.Concat(Lines(w.Element("thanks"))).Concat(Lines(w.Element("expired"))))
            {
                string body = Strip(line, out var ts);
                C(ts.All(t => eraTags.Contains(t) || t == "fall" || t == "winter"), $"{name}: only the ages' and the season's tags in \"{line}\"");
                C(Flavour(body), $"{name}: no em dash, countdown or god in \"{body}\"");
                foreach (Match m in Regex.Matches(body, @"\{([A-Za-z_]+)\}"))
                    C(Regex.IsMatch(m.Groups[1].Value, "^(FOR|OTHER)_(nameDef|pronoun|possessive|objective)$|^(SUBJECT|THINGBARE|TARGET)$"), $"{name}: {{{m.Groups[1].Value}}} is filled in \"{body}\"");
            }
            C(Plain((string)w.Element("fulfilledWhen") ?? "") && Plain((string)w.Element("description") ?? ""), $"{name}: plain words for what it takes");
        }
        C(Lis(wishes.First(w => Name(w) == "Rimfolk_R9P_Wish_Bout"), "forbiddenBy").Contains("NoViolence"), "an evening bout: never asked by one whose faith forbids fighting");
        foreach (var (key, what) in new[] { ("CC_R9P_Promise_Bout", "a bout in the open of an evening"), ("CC_R9P_Promise_FirstAid", "a lesson at the doctor's side"),
                     ("CC_R9P_Promise_HerdIn", "the herd walked home"), ("CC_R9P_Promise_HotMeal", "meals carried out to the fields"), ("CC_R9P_Promise_Ruins", "a walk out to the ruins") })
            C(code.Contains("\"" + key + "\""), $"a promise sets something going on the map: {what}");

        // ================= Life goals =================

        var goals = Defs("AspirationDefs/Rimfolk_Round9_Lives_Aspirations.xml").Elements("ColonyCouncil.AspirationDef").ToList();
        C(goals.Count == 3, $"three life goals ({goals.Count})");
        C(goals.Select(g => (string)g.Element("skill")).OrderBy(x => x).SequenceEqual(new[] { "Artistic", "Construction", "Social" }), "about building, talk and art, the skills the goals had least of");
        foreach (var g in goals)
        {
            string name = Name(g);
            C((string)g.Element("workerClass") == "ColonyCouncil.AspirationWorker_Skill", $"{name}: the skill worker, so reaching it marks the skill");
            var sparks = Lis(g, "sparks").Where(x => x.StartsWith("thought:")).ToList();
            C(sparks.Count > 0, $"{name}: sparked by one of the round's pieces");
            foreach (var s in sparks)
            {
                C(thoughtNames.Contains(s.Substring(8)), $"{name}: sparked by {s}, which exists");
                C(keyed.ContainsKey("CC_Asp_Spark_thought_" + s.Substring(8)), $"{name}: the spark {s} is said in words");
            }
            foreach (var (tone, line) in Lines(g.Element("chosen")).Concat(Lines(g.Element("achieved"))))
            {
                string body = Strip(line, out var ts);
                C(Flavour(body), $"{name}: no em dash, countdown or god in \"{body}\"");
                C(ts.All(t => eraTags.Contains(t) || t.StartsWith("spark:")), $"{name}: only the ages' and the sparks' tags in \"{line}\"");
            }
        }

        // ================= Ambitions =================

        var ambitions = Defs("AmbitionDefs/Rimfolk_Round9_Lives_Ambitions.xml").Elements("ColonyCouncil.AmbitionDef").ToList();
        C(ambitions.Count == 3, $"three ambitions ({ambitions.Count})");
        foreach (var a in ambitions)
        {
            string name = Name(a);
            C(a.Element("achievedEffects")?.Elements("li").Any(li => Cls(li).StartsWith("DilemmaEffect_")) ?? false, $"{name}: reached, something set going on the map");
            C(Lis(a, "proposerSkills").Any(), $"{name}: pitched by those who love its work");
            var pitchEras = Lines(a.Element("pitch")).SelectMany(x => { Strip(x.line, out var ts); return ts; }).Where(eraTags.Contains).ToHashSet();
            C(pitchEras.Count >= 4, $"{name}: pitched in the forms of the ages");
            C(Lines(a.Element("achieved")).All(x => !x.line.StartsWith("[")), $"{name}: achieved lines carry no tags");
            foreach (var (tone, line) in Lines(a.Element("pitch")).Concat(Lines(a.Element("achieved"))))
                C(Flavour(Strip(line, out _)), $"{name}: no em dash, countdown or god in \"{line}\"");
            foreach (var li in a.Element("goals")!.Elements("li"))
            {
                string cls = Cls(li);
                C(cls == "Goal_Record" || cls == "Goal_SkillDepth", $"{name}: its goal {cls} exists");
                string rec = (string)li.Element("record");
                if (rec != null) C(active.Contains("RecordDef|" + rec), $"{name}: the record {rec} is the game's");
            }
        }
        C(Lis(ambitions.First(a => Name(a) == "Rimfolk_R9P_Amb_GoodEyes"), "forbiddenBy").Contains("NoViolence"), "good eyes: never pitched by one whose faith forbids fighting");

        // ================= Moments between people =================

        var events = Defs("SocialEventDefs/Rimfolk_Round9_Together_SocialEvents.xml").Elements("ColonyCouncil.SocialEventDef").ToList();
        C(events.Count == 4, $"four moments between people ({events.Count})");
        var allowed = new HashSet<string> { "DilemmaEffect_Thought", "DilemmaEffect_Learn", "R5TMemoryEffect" };
        var memoryGivers = new Dictionary<string, string>();
        var momentEras = new HashSet<string>(eraTags) { "summer", "fall" };
        foreach (var e in events)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_R9P_Soc_"), $"{name}: the round's name");
            var texts = Lis(e, "texts");
            C(texts.Count >= 5 && texts.Count(t => !t.StartsWith("[")) >= 3, $"{name}: five ways to tell it or more, three in any age");
            C(texts.Where(t => t.StartsWith("[")).SelectMany(t => { Strip(t, out var ts); return ts; }).Where(eraTags.Contains).Distinct().Count() >= 4, $"{name}: told in the forms of the ages");
            bool work = e.Element("sameWork") != null;
            foreach (var t in texts)
            {
                string body = Strip(t, out var ts);
                C(ts.All(momentEras.Contains), $"{name}: only the ages' and seasons' tags in \"{t}\"");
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
        C(tagsAll.Contains("work:Doctor") && tagsAll.Contains("inbed") && tagsAll.Contains("spring") && events.Any(e => Lis(e, "sameWork").Contains("Construction")),
            "building side by side, the bedside, the evening and the spring");
        foreach (var arc in arcs)
            foreach (var li in arc.Descendants("li").Where(x => Cls(x) == "R5TMemoryEffect"))
                memoryGivers[(string)li.Element("memory")] = Name(arc);

        // ================= Shared memories and their talk =================

        var memories = Defs("SharedMemoryDefs/Rimfolk_Round9_Together_Memories.xml").Elements("ColonyCouncil.SharedMemoryDef").ToList();
        var talk = allDefs.SelectMany(d => d.Elements("ColonyCouncil.TalkLinesDef")).ToList();
        var talkTags = new HashSet<string> { "byme", "byother", "first", "fresh", "told", "worn", "spring", "summer", "fall", "winter", "evening", "rain", "lowtech", "!lowtech" };
        C(memories.Count == 3, $"three shared memories ({memories.Count})");
        foreach (var m in memories)
        {
            string name = Name(m);
            C(name.StartsWith("Rimfolk_R9P_Mem_"), $"{name}: the round's name");
            C(((string)m.Element("text") ?? "").Contains("{LABEL}") && Plain((string)m.Element("text")), $"{name}: its text says what it was, plainly");
            C(memoryGivers.ContainsKey(name), $"{name}: given by one of the round's moments or stories");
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

        var quirks = Defs("QuirkDefs/Rimfolk_Round9_Together_Quirks.xml").Elements("ColonyCouncil.QuirkDef").ToList();
        C(quirks.Count == 3, $"three quirks ({quirks.Count})");
        var bubblePools = Defs("FlavorPoolDefs/Rimfolk_Round9_Together_Bubbles.xml").Elements("ColonyCouncil.FlavorPoolDef").ToDictionary(Name, p => p);
        var dreams = Defs("DreamDefs/Rimfolk_Round9_Lives_Dreams.xml").Elements("ColonyCouncil.DreamDef").ToList();
        var roundThoughts = Defs("ThoughtDefs/Rimfolk_Round9_Lives_Thoughts.xml").Elements("ThoughtDef").Select(Name).ToHashSet();
        foreach (var q in quirks)
        {
            string name = Name(q);
            C(name.StartsWith("Rimfolk_R9P_Quirk_"), $"{name}: the round's name");
            var after = Lis(q, "afterThoughts");
            C(after.Count > 0 && after.All(thoughtNames.Contains) && after.All(roundThoughts.Contains), $"{name}: picked up after one of the round's memories");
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
                string body = Strip(line, out var ts);
                C(ts.All(t => eraTags.Contains(t) || t == "winter"), $"{pool}: only the ages' and the season's tags in \"{line}\"");
                C(OneSentence(body) && body.Length <= 90 && !body.StartsWith("\"") && !Regex.IsMatch(body, @"\{"), $"{pool}: one short sentence said over a head: \"{body}\"");
                C(Plain(body), $"{pool}: plain words in \"{body}\"");
            }
        }

        // ================= Dreams =================

        var quirkDreams = dreams.Where(d => ((string)d.Element("dreamer")?.Element("tags") ?? "").StartsWith("quirk:")).ToList();
        var changing = dreams.Except(quirkDreams).ToList();
        C(changing.Count == 5, $"five dreams that change something ({changing.Count})");
        C(quirkDreams.Count == 3, "a dream for each quirk");
        var wishNames = allDefs.SelectMany(d => d.Elements("ColonyCouncil.WishDef")).Select(Name).ToHashSet();
        foreach (var d in dreams)
        {
            string name = Name(d);
            C(name.StartsWith("Rimfolk_R9P_Dream_"), $"{name}: the round's name");
            var effects = d.Element("effects")?.Elements("li").Select(Cls).ToList() ?? new List<string>();
            string wish = (string)d.Element("wish");
            C(effects.Any(c => c != "DilemmaEffect_Thought") || wish != null, $"{name}: changes something the game keeps (practice, a wish)");
            if (wish != null) C(wishNames.Contains(wish) && wish.StartsWith("Rimfolk_R9P_Wish_"), $"{name}: its wish {wish} is one of the round's");
            C(d.Element("lines")?.Elements().Count(t => t.Elements("li").Any()) == 6, $"{name}: in every voice");
            var dtags = ((string)d.Element("dreamer")?.Element("tags") ?? "").Split('|');
            foreach (var (tone, line) in Lines(d.Element("lines")))
            {
                string body = Strip(line, out var ts);
                C(ts.All(t => eraTags.Contains(t) || dtags.Contains(t)), $"{name}: only the ages' tags or its own quirk's in \"{line}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
            }
        }
        var learned = changing.SelectMany(d => d.Descendants("skill")).Select(s => s.Value).ToHashSet();
        C(learned.Contains("Medicine") && learned.Contains("Social") && learned.Contains("Artistic"), "practice dreamt at doctoring, talk and art, which no dream that matters touched");
        C(changing.Any(d => Lis(d, "seasons").Contains("Fall")) && changing.Any(d => ((string)d.Element("dreamer")?.Element("tags") ?? "") == "afterraid"),
            "an autumn dream, and a nightmare after a fight");

        // ================= Callers at the gate =================

        var callers = Defs("IncidentDefs/Rimfolk_Round9_Visitors_Callers.xml").Elements("IncidentDef").ToList();
        C(callers.Count == 3, $"three callers at the gate ({callers.Count})");
        foreach (var d in callers)
        {
            string name = Name(d);
            C(name.StartsWith("Rimfolk_Evt_R9P_") && (string)d.Element("workerClass") == "ColonyCouncil.HappeningWorker_Setting", $"{name}: told from data, the round's name");
            var ext = d.Element("modExtensions")!.Elements("li").First(x => Cls(x) == "HappeningExtension");
            var setting = d.Element("modExtensions")!.Elements("li").First(x => Cls(x) == "HappeningSetting");
            C((string)setting.Element("visitor") == "true" && (string)setting.Element("people") == "own", $"{name}: a visitor from a people of about the colony's age");
            C((string)ext.Element("group") == "Visitors" && float.Parse((string)d.Element("baseChance"), CultureInfo.InvariantCulture) <= 0.7f && int.Parse((string)d.Element("minRefireDays")) >= 40,
                $"{name}: an ordinary share of the visitors' draw, and not soon again");
            var texts = Lis(ext, "texts");
            var forms = texts.SelectMany(t => { Strip(t, out var ts); return ts; }).ToHashSet();
            C(new[] { "tribal", "medieval", "industrial", "spacer" }.All(forms.Contains) && texts.Any(t => !t.StartsWith("[")), $"{name}: opens in every age's form and one for any colony");
            var options = ext.Element("options")!.Elements("li").ToList();
            int onMap = options.Count(o => o.Descendants("li").Any(li => new[] { "DilemmaEffect_Spawn", "DilemmaEffect_SpawnAnimal", "DilemmaEffect_Lesson", "DilemmaEffect_CarryOut" }.Contains(Cls(li))));
            C(onMap >= 2, $"{name}: two answers or more play out on the map");
            C(options.Any(o => o.Descendants("li").Any(li => Cls(li) == "DilemmaEffect_SendAway")), $"{name}: saying nothing sends them on");
            foreach (var o in options)
                foreach (var li in o.Descendants("li").Where(x => Cls(x) == "DilemmaEffect_Lesson"))
                {
                    string sk = (string)li.Element("skill");
                    C(o.Descendants("li").Any(x => Cls(x) == "DilemmaEffect_Learn" && (string)x.Element("skill") == sk), $"{name}: a lesson at the visitor's side teaches its skill");
                }
            foreach (var t in texts.Concat(options.Select(o => (string)o.Element("outcome") ?? "")).Concat(options.Select(o => (string)o.Element("label") ?? "")))
                C(Plain(Strip(t, out _)), $"{name}: plain words in \"{t}\"");
            C(!d.Descendants().Any(x => x.Name.LocalName is "harm" or "hurt"), $"{name}: nobody is hurt");
        }
        var camel = callers.First(x => Name(x) == "Rimfolk_Evt_R9P_CamelDriver");
        C(Lis(camel.Descendants("li").First(li => Cls(li) == "DilemmaEffect_SpawnAnimal"), "kinds").SequenceEqual(new[] { "AEXP_Camel", "Dromedary" }),
            "the camel driver: Vanilla Animals Expanded's camel where it is loaded, else the game's dromedary");

        // ================= Encounters =================

        var encounters = Defs("EncounterDefs/Rimfolk_Round9_Away_Encounters.xml").Elements("ColonyCouncil.EncounterDef").ToList();
        C(encounters.Count == 3, $"three encounters ({encounters.Count})");
        foreach (var e in encounters)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_R9P_Enc_"), $"{name}: the round's name");
            C(e.Element("effects")!.Elements("li").Any(li => Cls(li) == "DilemmaEffect_Learn"), $"{name}: teaches what it shows");
            foreach (var th in e.Descendants("thought")) C(thoughtNames.Contains(th.Value), $"{name}: its mood {th.Value} exists");
            foreach (var t in Lis(e, "texts"))
            {
                string body = Strip(t, out var ts);
                C(ts.All(x => x == "theirLowtech" || x == "theirHightech"), $"{name}: only the visitor's age in \"{t}\"");
                C(Plain(body), $"{name}: plain words in \"{body}\"");
            }
        }
        C(encounters.Any(e => (string)e.Element("moment") == "hurt") && encounters.Any(e => Lis(e, "lands").Contains("tundra")) && encounters.Any(e => Lis(e, "lands").Contains("lake")),
            "a hurt colonist, the cold lands' winter, the lakes and rivers");

        // ================= Missions =================

        var missions = Defs("MissionDefs/Rimfolk_Round9_Away_Missions.xml").Elements("IncidentDef").ToList();
        C(missions.Count == 2, $"two missions ({missions.Count})");
        var hands = missions.First(m => Name(m) == "Rimfolk_R9P_Mission_Pruning");
        var handsExt = hands.Element("modExtensions")!.Elements("li").First(x => Cls(x) == "MissionHands");
        C((string)hands.Element("workerClass") == "ColonyCouncil.HappeningWorker_MissionHands" && (string)handsExt.Element("skill") == "Plants" && (string)handsExt.Element("work") == "Growing"
          && thoughtNames.Contains((string)handsExt.Element("thought")), "hands for the orchard: growers lent by caravan, the frame of hands there is");
        var cloth = missions.First(m => Name(m) == "Rimfolk_R9P_Mission_WinterCloth");
        var variants = cloth.Descendants("variants").Elements("li").ToList();
        C((string)cloth.Element("workerClass") == "ColonyCouncil.HappeningWorker_MissionDelivery" && variants.Count == 4
          && variants.All(v => v.Descendants("what").All(w => w.Value == "textiles")), "cloth for their winter: any cloth, leather or wool, by every age's means");
        foreach (var m in missions)
        {
            var kind = (string)m.Descendants("kind").First();
            var tags = m.Descendants("li").Select(li => { Strip(li.Value, out var ts); return ts; }).SelectMany(t => t).ToHashSet();
            C(!tags.Contains(kind), $"{Name(m)}: its kind {kind} is never one of its lines' tags");
            foreach (var li in m.Descendants("li").Where(x => x.Parent != null && x.Parent.Name.LocalName is "texts" or "done" or "fail" or "terms" or "accepted" or "ready" or "reminder" or "cancelled"))
                C(Plain(Strip(li.Value, out _)), $"{Name(m)}: plain words in \"{li.Value}\"");
        }

        // ================= Their moods =================

        foreach (var th in Defs("ThoughtDefs/Rimfolk_Round9_Lives_Thoughts.xml").Elements("ThoughtDef"))
        {
            string name = Name(th);
            C(name.StartsWith("Rimfolk_R9P_"), $"{name}: the round's name");
            float mood = float.Parse(th.Descendants("baseMoodEffect").First().Value, CultureInfo.InvariantCulture);
            bool instead = th.Descendants("li").Any(x => (string)x.Attribute("Class") == "ColonyCouncil.RewardInstead");
            C(mood >= 0f && mood <= 5f, $"{name}: modest, as every story's, wish's and moment's are");
            C(!instead || mood == 0f, $"{name}: something instead of mood gives no mood");
            if ((string)th.Element("thoughtClass") == "ColonyCouncil.Thought_CouncilSocial") C((string)th.Element("stackLimitForSameOtherPawn") == "1", $"{name}: about the other one, once each");
            C(Plain(th.Descendants("description").First().Value) && Plain(th.Descendants("label").First().Value), $"{name}: plain words");
            C(allDefs.Any(d => d.Descendants().Any(x => x.Value == name && x.Name.LocalName != "defName")), $"{name}: given by one of the round's pieces");
        }

        C(Regex.Matches(File.ReadAllText(Path.Combine(root, "docs", "content-round-9-people.md")), "[Nn]ot a duplicate of").Count >= 30, "the list says what each piece is not a duplicate of");
        return n;
    }
}
