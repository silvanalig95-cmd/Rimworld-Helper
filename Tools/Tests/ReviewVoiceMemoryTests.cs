using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the colony's voice and memory (docs/review-voice-memory.md): the bugs found, each kept fixed, the words made
/// true and the modest improvements. Nobody speaks over their head asleep or knocked out but the sleep talker in their sleep;
/// a couple of habit lines an hour at most; a god's name dream names the god; a memory's own words give way to the happening's
/// line (one happening, one line); the keeper writes one entry as one, at a table named plainly; no journal line puts what
/// happened after a colon; an animal never thanks anyone for an errand; an old save's chronicle line with its town left open
/// shows the town; the surgeon's line says what went wrong, the Pokémon line says it is the Pokémon; the passion dreams that
/// say they taught something give a little practice; the first fire's line fits every age; a habit never passes by blood
/// alone; the thinnest habit and weather
/// pools have more lines; Quiet Wonders' bees at the telling and its snowflake in the first snow.
/// </summary>
public static class ReviewVoiceMemoryTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the colony's voice and memory: " + what);
        }

        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        bool Before(string text, string first, string second)
        {
            int a = text.IndexOf(first, StringComparison.Ordinal), b = text.IndexOf(second, StringComparison.Ordinal);
            return a >= 0 && b > a;
        }
        XElement Xml(string rel) => XDocument.Load(Path.Combine(root, rel)).Root;
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(f).Root.Elements())
                keyed[e.Name.LocalName] = e.Value;
        // Every pool's lines (its own and those its extensions add), by pool.
        var pools = new Dictionary<string, List<string>>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XElement r;
            try
            {
                r = XDocument.Load(f).Root;
            }
            catch
            {
                continue;
            }
            foreach (var d in r.Elements().Where(x => x.Name.LocalName == "ColonyCouncil.FlavorPoolDef" || x.Name.LocalName == "ColonyCouncil.FlavorExtensionDef"))
            {
                string name = d.Name.LocalName.EndsWith("ExtensionDef") ? (string)d.Element("pool") : (string)d.Element("defName");
                if (name == null || d.Element("lines") == null) continue;
                if (!pools.TryGetValue(name, out var list)) pools[name] = list = new List<string>();
                list.AddRange(d.Element("lines").Elements().SelectMany(t => t.Elements("li")).Select(li => li.Value.Trim()).Where(s => s.Length > 0));
            }
        }
        int Lines(string pool) => pools.TryGetValue(pool, out var l) ? l.Count : 0;

        var speech = Code("Immersion/Speech.cs");
        var bubbles = Code("Immersion/HabitBubbles.cs");
        var journal = Code("Journal.cs");
        var instead = Code("Moods/RewardInstead.cs");

        // ================= Bugs =================

        // ---- Nobody speaks asleep or knocked out, but the sleep talker in their sleep ----
        // Before: Speech.Say asked only that the speaker was on the map; over a hundred callers said a line without asking
        // whether they were awake, so someone asleep in bed could greet a guest or remark on the weather.
        var say = Between(speech, "public static bool Say(Pawn p, string line", "// ---------------- A moment between two");
        C(say.Contains("bool asleepToo = false") && say.Contains("if (!VoiceMath.MaySpeak(p.Awake(), asleepToo)) return false;")
          && Before(say, "VoiceMath.MaySpeak(p.Awake(), asleepToo)", "Bubble(p, other, text)") && Before(say, "VoiceMath.MaySpeak(p.Awake(), asleepToo)", "Float(p, text"),
            "a line comes from someone awake, asked before anything shows");
        C(VoiceMath.MaySpeak(true, false) && VoiceMath.MaySpeak(false, true) && !VoiceMath.MaySpeak(false, false) && VoiceMath.MaySpeak(true, true),
            "awake, or asleep only where the line is said in sleep");
        C(bubbles.Contains("private const string SleepTalker = \"Council_Quirk_SleepTalker\";")
          && bubbles.Contains("Add(SleepTalker, \"Council_Pool_BubbleSleepTalk\", (p, hour) => !p.Awake() && Asleep(p) && (hour >= 22 || hour < 6));")
          && bubbles.Contains("p.health.capacities.CanBeAwake")
          && bubbles.Contains("Speech.Say(p, line.Formatted(p.Named(\"PAWN\")).Resolve(), null, SpeechColor, b.quirk.defName == SleepTalker)"),
            "the sleep talker alone speaks asleep, and only asleep, never knocked out");
        // The other habit bubbles all ask that they're awake (or are near a fire, which asks it).
        var added = Regex.Matches(bubbles, @"Add\(""[^""]+"", ""[^""]+"", \(p, hour\) => ([^;]+)\);").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        C(added.Count >= 25 && added.All(f => f.StartsWith("p.Awake()") || f.StartsWith("QuirkEvents.NearOpenFire(p)")),
            $"every other habit bubble is said awake ({added.Count})");
        C(Code("Quirks/QuirkEvents.cs").Contains("if (p == null || !p.Spawned || !p.Awake() || p.Map == null) return false;"), "near an open fire asks that they're awake");

        // ---- A couple of habit lines an hour at most ----
        // Before: every colonist with a habit in view could speak in the same hour's look, a dozen bubbles at once in a big colony.
        var hourly = Between(bubbles, "public static void Hourly()", "/// <summary>One of the colony's own, in view");
        C(VoiceMath.HabitBubblesPerHour == 2 && hourly.Contains("for (int i = 0; i < count && saidNow < VoiceMath.HabitBubblesPerHour; i++)")
          && Before(hourly, "Said(p, now);", "saidNow++;"), "at most two habit lines an hour on the map");

        // ---- A god's name dream names the god ----
        // Before: the colony learned the name after the dream's words were made, so {GOD} was "a god": the player's save had
        // "A god I had never heard of called a god came to me and said its own name three times."
        var dreams = Code("Gods/Worship/GodDreams.cs");
        var nameDream = Between(dreams, "case GodDreamKind.Name:", "default:");
        C(Before(nameDream, "Gods.Learn(other, \"dream\");", "return Have(comp, p, other, \"name\", null, null);") && !nameDream.Contains("if (had)"),
            "the name is learned before the dream's words, which name the god");
        C(Code("Gods/Worship/Worship.cs").Contains("if (!Gods.Known(g)) return \"CC_Wsh_UnknownGod\".Translate().ToString();"), "(an unknown god is only ever \"a god\")");

        // ---- One happening, one line: a memory's own words give way to the happening's ----
        // Before: a memory written in the journal in place of a mood was written beside the happening's own line, in the same
        // moment (the save: "They've given me a name. I'm not sure it's a compliment." and "I've been Jailbird since breakfast.").
        var give = Between(instead, "private void Give(Thought_Memory t)", "/// <summary>The skill this practice goes to");
        C(give.Contains("comp.journals.WriteStandIn(p, line);") && !give.Contains("comp.journals.WriteText(p, line)"), "a memory's words go in as a stand-in");
        var standIn = Between(journal, "public void WriteStandIn(Pawn p, string line)", "private static string DateNow");
        C(standIn.Contains("if (p == null || WroteWithin(p)) return;") && standIn.Contains("Add(p, line, true);"), "not written beside the happening's line");
        C(standIn.Contains("VoiceMath.StandInGivesWay(held.tick, now, j.entries[j.entries.Count - 1] == held, SameHappeningTicks)")
          && standIn.Contains("j.entries.RemoveAt(j.entries.Count - 1);") && standIn.Contains("if (!standIn &&")
          && Before(standIn, "j.entries.RemoveAt(j.entries.Count - 1);", "j.entries.Add(entry);"), "and it gives way to the happening's line that comes after it");
        C(journal.Contains("public void WriteText(Pawn p, string line) => Add(p, line, false);"), "every other line is the happening's own");
        C(VoiceMath.StandInGivesWay(100, 150, true, 120) && VoiceMath.StandInGivesWay(100, 220, true, 120) && !VoiceMath.StandInGivesWay(100, 221, true, 120)
          && !VoiceMath.StandInGivesWay(100, 150, false, 120) && !VoiceMath.StandInGivesWay(200, 150, true, 120), "the same moment, and still the last line");

        // ---- The keeper writes one entry as one, at a table named plainly ----
        // Before: "Wrote up 1 new entries in the colony's book of the gods at the wooden table (2x2) (<color=#00FF00>good</color>)."
        var keeper = Code("Gods/Among/KeeperAtWork.cs");
        C(keeper.Contains("VoiceMath.PlainThing(table?.LabelNoCount)") && keeper.Contains("fresh == 1 ? \"CC_GA_Keeper_Journal_One\" : \"CC_GA_Keeper_Journal\""),
            "the keeper's line by the count, the table by name");
        C(keyed.TryGetValue("CC_GA_Keeper_Journal_One", out var one) && !one.Contains("{COUNT}") && one.Contains("{TABLE}") && keyed.ContainsKey("CC_GA_Keeper_TableWord"),
            "one entry written as one");
        C(VoiceMath.PlainThing("wooden table (2x2) (<color=#00FF00>good</color>)") == "wooden table" && VoiceMath.PlainThing("table (2x2)") == "table"
          && VoiceMath.PlainThing("<b>stool</b>") == "stool" && VoiceMath.PlainThing("") == "" && VoiceMath.PlainThing(null) == ""
          && VoiceMath.PlainThing("long table (1x3) (normal) (worn)") == "long table", "a thing named as a person writes it");

        // ---- No journal line puts what happened after a colon ----
        // Before: "{OTHER} looked out for me today: {WHAT}." came out "Cait looked out for me today: The newcomer's welcome."
        // (the game's grammar capitalises a name after a colon), and "Today: {WHAT}. I'm proud of it." the same.
        var between = keyed.Where(kv => kv.Key.StartsWith("CC_GodB_Journal_")).ToList();
        C(between.Count >= 9 && between.All(kv => !Regex.IsMatch(kv.Value, @":\s*\{WHAT\}")), "a between-moment's journal line never has {WHAT} after a colon");

        // ---- An animal never thanks anyone for an errand ----
        // Before: "Handed it to Fiji myself, and got a look of surprise, then thanks." Fiji was the terror bird the colony had named.
        var words = Code("PlayOut/PlayWords.cs");
        C(words.Contains("if (p.other != null && p.other != speaker && (p.other.RaceProps?.Humanlike ?? false)) tags.Add(\"person\");"), "an errand for a person is tagged so");
        C(pools.TryGetValue("Council_Journal_PlayCarry", out var carry) && carry.Where(l => l.Contains("thanks")).All(l => l.StartsWith("[other,person]") || !l.Contains("{OTHER")),
            "the thanks line only for a person");

        // ---- An old save's chronicle shows the town a world event's line left open ----
        // Before: a world event begun before 0.344.1 kept "the timber rafts of {PLACE}", and the history kept its line so.
        var chron = Code("Chronicle.cs");
        C(chron.Contains("string text = PlaceFilled(History.Text(e), e);") && Between(chron, "private static string PlaceFilled", "/// <summary>An answer's line").Contains("e.place.kind != RefKind.Town")
          && chron.Contains("Texts.Fill(text, (\"PLACE\", town))"), "the chronicle fills a town left open, from the line's own town");
        C(Texts.Fill("The timber rafts of {PLACE}: they send their timber down the river.", ("PLACE", "Itla Lodge")) == "The timber rafts of Itla Lodge: they send their timber down the river.",
            "(filled as the texts fill a place)");

        // ---- Lines that said too little ----
        C(pools.TryGetValue("Council_Journal_Setback_Surgery", out var surgery) && surgery.Any(l => l.Contains("after the operation went wrong")) && !surgery.Any(l => l.EndsWith("after. I didn't know what to say.")),
            "the surgeon says what they went to see the patient after");
        var pokemon = Xml("Defs/AspirationDefs/Rimfolk_Aspirations_Mods_PokeWorld.xml").Descendants("li").Select(x => x.Value).ToList();
        C(pokemon.Any(l => l.StartsWith("[sparked] My Pokémon took a hit for me")) && !pokemon.Any(l => l.StartsWith("[sparked] It took a hit")), "the Pokémon goal's line says it is the Pokémon");

        // ================= The words made true =================

        // ---- The dreams of their own work give a little practice ----
        // Before: a dream of the fields, the stove, the rock, a roof, the answer or a shape ("Had an idea in my sleep. Writing it
        // down.", "I'll try closer planting on the south side.") gave nothing but the mood.
        var ownDays = Xml("Defs/DreamDefs/Rimfolk_Dreams_OwnDays.xml").Elements("ColonyCouncil.DreamDef").ToList();
        var passions = new[] { "Council_DreamO_Rows", "Council_DreamO_Kitchen", "Council_DreamO_Rock", "Council_DreamO_Raising", "Council_DreamO_Answer", "Council_DreamO_Shaping" };
        foreach (var name in passions)
        {
            var d = ownDays.FirstOrDefault(x => (string)x.Element("defName") == name);
            string passion = (string)d?.Element("dreamer")?.Element("passion");
            var learn = d?.Element("effects")?.Elements("li").FirstOrDefault(e => (string)e.Attribute("Class") == "ColonyCouncil.DilemmaEffect_Learn");
            C(passion != null && learn != null && (string)learn.Element("skill") == passion && (string)learn.Element("xp") == "150",
                $"{name}: a little practice in its own work ({passion})");
        }

        // ================= The rules =================

        // ---- Every age ----
        var firstFire = Xml("Defs/QuirkDefs/Rimfolk_Quirks_People4.xml").Elements("ColonyCouncil.QuirkDef").FirstOrDefault(q => (string)q.Element("defName") == "Rimfolk_Quirk_FirstFire");
        C(firstFire != null && !firstFire.Descendants("li").Any(l => Regex.IsMatch(l.Value, @"\bmatch(es)?\b")), "the first fire's ember is let go without a match, in any age");

        // ---- The colony is the family: a habit never passes by blood alone ----
        // Before: a relative by blood was a bond of its own for passing a habit on (half again a friend's chance, with no
        // opinion asked), so a cousin they couldn't stand passed on habits a friend had to be close to pass.
        var bondOf = Between(Code("Quirks/QuirkPassing.cs"), "public static QuirkPassMath.Bond BondOf(", "return opinion >= QuirkPassMath.MinOpinion(bond)");
        C(bondOf.Length > 0 && !bondOf.Contains("FamilyByBlood") && !bondOf.Contains("Bond.Family")
          && bondOf.Contains("comp?.social?.Get(learner, teacher, TieKind.Friends) != null || opinion >= 60"), "a relative passes a habit only as close as a friend");

        // ================= Improvements =================

        // ---- The thinnest pools have more lines ----
        foreach (var pool in new[] { "Rimfolk_Pool_BubbleTapsRoof", "Rimfolk_Pool_BubbleBoots", "Rimfolk_Pool_BubbleBoils", "Rimfolk_Pool_BubbleFirstFire",
                     "Rimfolk_Pool_BubbleLooksBack", "Rimfolk_Pool_BubbleRoadSong", "Rimfolk_Pool_BubbleDusk" })
            C(Lines(pool) >= 9, $"{pool}: at least nine lines ({Lines(pool)})");
        foreach (var pool in new[] { "Council_Journal_HeatWave", "Council_Journal_ColdSnap", "Council_Journal_Storm" })
            C(Lines(pool) >= 10, $"{pool}: at least ten lines ({Lines(pool)})");

        // ---- Quiet Wonders' bees at the telling, and its snowflake in the first snow ----
        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in VoiceMath.QwAll) C(flecks.Contains(name), name + " is one of Quiet Wonders' effects, active in the player's mods");
        var bees = Code("Immersion/TellingBees.cs");
        var stir = Between(bees, "private static void Stir(Thing hive)", "/// <summary>The round done");
        C(Between(bees, "internal static void AtHive(Pawn p, Thing hive, bool first)", "private static void Stir").Contains("Stir(hive);")
          && stir.Contains("!QuietWondersFx.On") && stir.Contains("hive.Map != Find.CurrentMap") && stir.Contains("QuietWondersFx.Show(hive.Map, VoiceMath.QwBee,")
          && stir.Contains("i < VoiceMath.BeesAtTelling") && VoiceMath.BeesAtTelling > 0 && VoiceMath.BeesAtTelling <= 4,
            "a few of its bees stir round the hive at the telling, only with Quiet Wonders on and in view");
        var flakes = Between(Code("Immersion/EventTouches.cs"), "private static void Flakes(Map map, CellRect view)", "// ---------------- A dream told at breakfast");
        C(Before(flakes, "QuietWondersFx.Show(map, VoiceMath.QwFlake, at, FlakeColor", "FleckMaker.GetDataStatic(at, map, snowBits ?? FleckDefOf.AirPuff"),
            "its lit snowflake in the first snow, the game's own after");

        // ================= Kept as they were (read and found right) =================

        C(Regex.IsMatch(journal, @"public const int MaxEntries = 60;") && Code("Lean/Caps.cs").Contains("public const int DepartedJournals = 30;"),
            "a journal keeps its last sixty lines, and thirty of those gone are kept");
        C(Code("Annals.cs").Contains("Caps.TrimOldest(written, Caps.AnnalsYears);") && Code("History.cs").Contains("while (history.Count > HistoryDays) history.RemoveAt(0);"),
            "the annals and the day samples are capped");
        C(Code("Dreams/Dreams.cs").Contains("while (recent.Count > 80) recent.RemoveAt(0);") && dreams.Contains("while (comp.dreams.recent.Count > 80) comp.dreams.recent.RemoveAt(0);"),
            "the dream book keeps its last eighty");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
