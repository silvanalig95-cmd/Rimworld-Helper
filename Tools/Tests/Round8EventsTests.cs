using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 8, its events on the map, visitors, missions and encounters (docs/content-round-8-events.md; the player's go of
/// 28 November 2026, "add more content in the categories you listed ... except maybe decrees", and "content round then
/// please"): eight events on the map, three callers at the gate, two small troubles of visitors, three encounters and two
/// missions, in the frames there are. The rules of when the land is in the state an event speaks of (R8EMath); each item's
/// defs, its frame's rules, an effect the game keeps on every answer but the plain refusal, two answers that play out on the
/// map, every age's form, plain words with no countdown and no god, the game's and the player's mods' defs by name from the
/// catalogue's active rows, the words the code says, nothing saved.
/// </summary>
public static class Round8EventsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 8, events and visitors: " + what);
        }

        // ================= The rules (R8EMath) =================

        C(R8EMath.HotSummer(28f, 1200f, false) && R8EMath.HotSummer(21f, 400f, false) && !R8EMath.HotSummer(21f, 900f, false), "a hot summer: a hot land, or a dry warm one");
        C(R8EMath.HotSummer(15f, 1200f, true) && !R8EMath.HotSummer(12f, 1200f, true) && !R8EMath.HotSummer(18f, 1200f, false), "a temperate land is hot only in a summer the climate made warm");
        C(R8EMath.PondDrawnBack(6, 4) && !R8EMath.PondDrawnBack(5, 9) && !R8EMath.PondDrawnBack(20, 3), "the pond drawn back: six cells of mud or more, while the dry spell still runs");
        C(R8EMath.Booming(WildClass.SmallGame, 1.6f, 3) && R8EMath.Booming(WildClass.Grazer, 2.2f, 5), "a boom: small game or grazers at well over the land's usual, and seen");
        C(!R8EMath.Booming(WildClass.Hunter, 2.5f, 6) && !R8EMath.Booming(WildClass.Apex, 2.5f, 6), "a boom of hunters is no year of plenty");
        C(!R8EMath.Booming(WildClass.SmallGame, 1.5f, 9) && !R8EMath.Booming(WildClass.SmallGame, 2.5f, 2), "a little over the usual, or too few seen, is no boom");
        C(R8EMath.SnowlessWinter(4, SeasonKind.Snowless, true) && !R8EMath.SnowlessWinter(4, SeasonKind.Snowless, false) && !R8EMath.SnowlessWinter(1, SeasonKind.Snowless, true)
          && !R8EMath.SnowlessWinter(4, SeasonKind.Ordinary, true), "a winter without snow: a winter where snow usually lies, and the climate's snowless season");
        C(R8EMath.EarlySpring(1, SeasonKind.Warm) && !R8EMath.EarlySpring(1, SeasonKind.Wet) && !R8EMath.EarlySpring(2, SeasonKind.Warm), "an early spring: the climate's warm spring");
        C(R8EMath.CutBack(false, 1f, false, false) && R8EMath.CutBack(true, 0.3f, false, false), "cutting back takes bushes, grass and young trees");
        C(!R8EMath.CutBack(true, 0.8f, false, false) && !R8EMath.CutBack(false, 1f, true, false) && !R8EMath.CutBack(false, 1f, false, true), "never a grown tree, anything sown or anything set apart");
        C(R8EMath.Starving(0.2f) && !R8EMath.Starving(0.5f), "a grazer is starving below a third of its food");
        C(R8EMath.Near(64f, 8f) && !R8EMath.Near(65f, 8f), "near: within the cells given");
        C(R8EMath.GuestsNear < R8EMath.CampNear && R8EMath.GuestsNear <= 10f, "guests keep someone awake a few steps from the bed, a camp's fire from a short walk");
        C(R8EMath.FellTrees <= 10 && R8EMath.CutBackMax <= 40 && R8EMath.OreMax <= 20, "what an answer marks for the game's work is a day's work, no more");
        C(R8EMath.Needs.Length == 10 && R8EMath.Needs.All(R8EMath.IsNeed) && !R8EMath.IsNeed("") && !R8EMath.IsNeed("rain"), "the needs are a fixed list");

        // ================= The defs =================

        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        List<string> Lis(XElement e, string name) => e?.Element(name)?.Elements("li").Select(x => x.Value).ToList() ?? new List<string>();
        float F(string s, float d = 0f) => s == null ? d : float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        string Strip(string s, out string[] tags)
        {
            var m = Regex.Match(s ?? "", @"^\[([^\]]*)\]\s*");
            tags = m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Trim()).ToArray() : new string[0];
            return m.Success ? s!.Substring(m.Length) : s ?? "";
        }
        bool Countdown(string s) => Regex.IsMatch(s, @"\b(in|within) (\d+|a|two|three|four|five|six) (days?|hours?)\b") || Regex.IsMatch(s, @"\{DAYS\}|\bdays? (left|more)\b");
        var godNames = new[] { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Tamiu", "Helios", "Selene", "Murmur", "Revel", "Hush", "Ducat", "Undertow" };
        bool NoGod(string s) => !godNames.Any(g => Regex.IsMatch(s, @"\b" + g + @"\b")) && !Regex.IsMatch(s, @"\bgods?\b|\bspirits?\b", RegexOptions.IgnoreCase);
        bool Plain(string s) => !s.Contains('—') && !s.Contains('!') && !Countdown(s) && NoGod(s);
        bool Placeholders(string s, bool b, bool x)
        {
            foreach (Match m in Regex.Matches(s, @"\{([A-Za-z_]+)\}"))
            {
                string p = m.Groups[1].Value;
                if (Regex.IsMatch(p, @"^A_(nameDef|pronoun|possessive|objective|labelShort)$")) continue;
                if (b && Regex.IsMatch(p, @"^B_(nameDef|pronoun|possessive|objective|labelShort)$")) continue;
                if (x && Regex.IsMatch(p, @"^X_(nameDef|pronoun|possessive|objective|labelShort)$")) continue;
                if (p == "FACTION" || p == "PLACE" || p == "COUNT" || p == "TALE" || p == "BEAST") continue;
                return false;
            }
            return true;
        }

        var allDefs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f).Root!).ToList();
        var thoughtNames = allDefs.SelectMany(d => d.Elements("ThoughtDef")).Select(Name).ToHashSet();
        var active = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()!) != null)
            {
                var cols = line.Split('\t');
                if (cols.Length >= 4 && cols[3] == "yes") active.Add(cols[0] + "/" + cols[1]);
            }
        }
        string code = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Happenings", "Round8Events.cs"));
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round8_Events.xml"));

        // What an answer does that the game keeps (Tools/impact_audit.py's game kinds), what plays out on the map, what hurts.
        var game = new HashSet<string>
        {
            "DilemmaEffect_Consume", "DilemmaEffect_Spawn", "DilemmaEffect_SpawnAnimal", "DilemmaEffect_Learn", "DilemmaEffect_Lesson", "DilemmaEffect_CarryOut",
            "DilemmaEffect_Hunt", "DilemmaEffect_EventGoodwill", "DilemmaEffect_Joy", "DilemmaEffect_WorkParty", "DilemmaEffect_Forage",
            "DilemmaEffect_R8EFind", "DilemmaEffect_R8EHuntKind", "DilemmaEffect_R8EMarkTrees", "DilemmaEffect_R8ECutBack", "DilemmaEffect_R8EMarkOre"
        };
        var playOut = new HashSet<string>
        {
            "DilemmaEffect_Lesson", "DilemmaEffect_CarryOut", "DilemmaEffect_Visit", "DilemmaEffect_Spawn", "DilemmaEffect_SpawnAnimal", "DilemmaEffect_Hunt",
            "DilemmaEffect_WorkParty", "DilemmaEffect_Gathering", "DilemmaEffect_R8EFind", "DilemmaEffect_R8EHuntKind"
        };
        var hurts = new[] { "DilemmaEffect_Hediff", "DilemmaEffect_Fight", "DilemmaEffect_HarmRisk", "DilemmaEffect_TooClose", "DilemmaEffect_MentalState" };
        var ages = new[] { "tribal", "medieval", "industrial", "spacer" };
        foreach (var cls in new[] { "DilemmaEffect_R8EFind", "DilemmaEffect_R8EHuntKind", "DilemmaEffect_R8EMarkTrees", "DilemmaEffect_R8ECutBack", "DilemmaEffect_R8EMarkOre" })
            C(code.Contains("class " + cls + " "), $"{cls} is the round's effect");
        string playAudit = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "DilemmaEffect_R8EFind", "DilemmaEffect_R8EHuntKind", "DilemmaEffect_R8EMarkTrees", "DilemmaEffect_R8ECutBack", "DilemmaEffect_R8EMarkOre" }.All(c => playAudit.Contains("\"" + c + "\"")),
            "the play-out audit knows the round's effects as play-outs");

        void Answers(XElement e, XElement ext, string name, bool visitor)
        {
            var options = ext.Element("options")!.Elements("li").ToList();
            int def = int.Parse((string)ext.Element("defaultOption") ?? "0");
            C(options.Count >= 3 && def == options.Count - 1, $"{name}: a real choice, the last answer the default");
            var defEffects = options[def].Element("effects")?.Elements("li").ToList() ?? new List<XElement>();
            C(visitor ? defEffects.All(x => Cls(x) == "DilemmaEffect_SendAway") && defEffects.Count == 1 : defEffects.Count == 0,
                visitor ? $"{name}: silence sends them on, and sets nothing going" : $"{name}: the default leaves things as they are");
            C(options.Count(o => o.Element("effects")?.Elements("li").Any(x => playOut.Contains(Cls(x))) == true) >= 2, $"{name}: two answers play out on the map");
            C(options.Where((o, i) => i != def).All(o => o.Element("effects")?.Elements("li").Any(x => game.Contains(Cls(x))) == true), $"{name}: every answer but the default does something the game keeps");
            C(!e.Descendants("li").Any(x => hurts.Contains(Cls(x))), $"{name}: nobody hurt by the event's own doing");
            C(options.All(o => !string.IsNullOrEmpty((string)o.Element("outcome"))), $"{name}: every answer says what happened");
            foreach (var o in options)
                foreach (var x in o.Element("effects")?.Elements("li") ?? Enumerable.Empty<XElement>())
                    if (Cls(x) == "DilemmaEffect_Thought") C(thoughtNames.Contains((string)x.Element("thought")), $"{name}: its mood {(string)x.Element("thought")} is a def");
            var texts = Lis(ext, "texts");
            foreach (var age in ages)
                C(texts.Any(t => Strip(t, out var tg) != null && tg.Contains(age)), $"{name}: an opening in the {age} age's form");
            C(texts.Any(t => !t.StartsWith("[")), $"{name}: an opening for any colony");
            C(Lis(ext, "titles").Count >= 2, $"{name}: titles");
            bool hasB = ext.Element("second") != null;
            var words = texts.Concat(Lis(ext, "titles")).Concat(options.Select(o => (string)o.Element("label") ?? "")).Concat(options.Select(o => (string)o.Element("outcome") ?? ""))
                .Concat(options.SelectMany(o => Lis(o, "outcomes"))).ToList();
            C(words.All(w => Plain(Strip(w, out _))), $"{name}: plain prose, no countdown, no god");
            C(words.All(w => Placeholders(w, hasB, visitor)), $"{name}: only the words the frame fills (B only with a second colonist, X only with a visitor)");
            C(F((string)e.Element("baseChance")) <= 0.8f && int.Parse((string)e.Element("minRefireDays")) >= 40, $"{name}: an ordinary share of the pool, not soon again");
            foreach (var t in e.Descendants("things").SelectMany(x => x.Elements("li")).Select(x => x.Value))
                C(active.Contains("ThingDef/" + t), $"{name}: {t} is a thing of the game's or an active mod's");
            foreach (var t in e.Descendants("kinds").SelectMany(x => x.Elements("li")).Select(x => x.Value))
                C(active.Contains("PawnKindDef/" + t), $"{name}: {t} is an animal of the game's or an active mod's");
            foreach (var x in e.Descendants("li").Where(x => Cls(x) == "DilemmaEffect_CarryOut" || Cls(x) == "DilemmaEffect_Consume"))
            {
                string what = (string)x.Element("what") ?? "";
                if (what != "silver" && what != "meals" && what != "rawfood" && what != "medicine" && what != "wood")
                    C(active.Contains("ThingDef/" + what), $"{name}: {what} is a thing of the game's");
            }
        }

        // ================= The events on the map (R8E-E1 to R8E-E8) =================

        var events = Defs("IncidentDefs/Rimfolk_Round8_Events.xml").Elements("IncidentDef").ToList();
        C(events.Count == 8, $"eight events on the map ({events.Count})");
        var needsSeen = new List<string>();
        var seasonsSeen = new HashSet<string>();
        foreach (var e in events)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_Evt_R8E_"), $"{name}: the round's name");
            C(((string)e.Element("workerClass") ?? "").EndsWith("HappeningWorker_R8E"), $"{name}: told from data, with the land's state read");
            var ext = e.Descendants("li").First(x => Cls(x) == "HappeningExtension");
            C((string)ext.Element("group") == "Nature" && ext.Element("battle") == null, $"{name}: of the land, never a fight");
            var r8 = e.Descendants("li").FirstOrDefault(x => Cls(x) == "R8ESetting");
            string need = (string)r8?.Element("need") ?? "";
            C(R8EMath.IsNeed(need), $"{name}: what it needs on the map is one of the round's ({need})");
            needsSeen.Add(need);
            foreach (var s in Lis(ext, "seasons")) seasonsSeen.Add(s);
            C(ext.Element("seasons") != null || ext.Element("weather") != null, $"{name}: of a season or a weather, not any day");
            foreach (var w in Lis(ext, "weather"))
                C(Regex.IsMatch(w, @"^((rain|snow|frost):\d+/\d+|(dry|storm):\d+)$"), $"{name}: asks the weather record for the days it speaks of ({w})");
            Answers(e, ext, name, false);
        }
        C(needsSeen.Distinct().Count() == 8, "each event reads something of its own");
        C(new[] { "Spring", "Summer", "Fall", "Winter" }.All(seasonsSeen.Contains), "spring, summer, autumn and winter each have one");
        C(needsSeen.Count(x => x == R8EMath.Pond || x == R8EMath.Boom || x == R8EMath.Snowless || x == R8EMath.Early) == 4,
            "four read the living land's record: the still water, the wild numbers, the climate's seasons");
        string Ev(string n) => events.First(e => Name(e) == n).ToString();
        C(Ev("Rimfolk_Evt_R8E_NightHarvest").Contains("<hours>19~23</hours>") && Ev("Rimfolk_Evt_R8E_NightHarvest").Contains("<li>Harvest</li>"), "the harvest by night is brought in after sundown");
        C(Ev("Rimfolk_Evt_R8E_NightHarvest").Contains("[desert]"), "the harvest by night has a line for the desert");
        C(Ev("Rimfolk_Evt_R8E_Eggs").Contains("[coast]") && Ev("Rimfolk_Evt_R8E_Eggs").Contains("<to>Water</to>"), "the eggs are gathered along the water, the shore's own line too");
        C(Ev("Rimfolk_Evt_R8E_Overgrown").Contains("<land>jungle</land>") && Ev("Rimfolk_Evt_R8E_Overgrown").Contains("DilemmaEffect_R8ECutBack"), "the jungle at the walls: only in the jungle, the growth really marked");
        C(Ev("Rimfolk_Evt_R8E_HungryInSnow").Contains("<li>snow:3/5</li>") && Ev("Rimfolk_Evt_R8E_HungryInSnow").Contains("<what>Hay</what>")
          && Ev("Rimfolk_Evt_R8E_HungryInSnow").Contains("<to>Stranger</to>"), "the hungry in the snow: after snow, the hay set down in front of them");
        C(Ev("Rimfolk_Evt_R8E_SnowlessWinter").Contains("DilemmaEffect_R8EMarkTrees") && Ev("Rimfolk_Evt_R8E_SnowlessWinter").Contains("<li>Cut</li>"),
            "the winter felling: trees marked, then cut by a work party");
        C(code.Contains("Beliefs.Forbids(p, Belief.NoTreeCutting)") && code.Contains("CC_Impact_TreesFaith"), "a faith that holds felling wrong is named under the felling, and keeps the young trees out of the cutting back");
        C(code.Contains("p.Position.GetZone(map) == null") && code.Contains("home[p.Position]"), "the cutting back takes only wild growth inside the home area, out of every zone");
        C(code.Contains("!k.RaceProps.predator") && code.Contains("EggOf(k) != null"), "the eggs are of the land's own layers, never a hunter's");
        C(code.Contains("b.Water.Count(w => w != null && w.dried)") && code.Contains("b.dryRun"), "the pond drawn back is read from the land's record of its still water");
        C(code.Contains("WildBook.NumbersOn") && code.Contains("k.number"), "the boom is read from the wild's own numbers");
        C(code.Contains("LandClimate.SeasonNow(map)") && code.Contains("LandClimate.Works(map)"), "the seasons are read from the land's climate, only while it works");
        C(code.Contains("p.needs.food.CurLevelPercentage") && code.Contains("WildLife.Free(p)"), "the hungry are really hungry, and in nobody's story");

        // ================= Callers at the gate (R8E-C1 to R8E-C3) =================

        var callers = Defs("IncidentDefs/Rimfolk_Round8_Visitors_Callers.xml").Elements("IncidentDef").ToList();
        C(callers.Count == 3, $"three callers ({callers.Count})");
        foreach (var e in callers)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_Evt_R8E_"), $"{name}: the round's name");
            C(((string)e.Element("workerClass") ?? "").EndsWith("HappeningWorker_Setting") || ((string)e.Element("workerClass") ?? "").EndsWith("HappeningWorker_R8E"), $"{name}: told from data");
            var ext = e.Descendants("li").First(x => Cls(x) == "HappeningExtension");
            var setting = e.Descendants("li").First(x => Cls(x) == "HappeningSetting");
            C((string)setting.Element("visitor") == "true" && (string)setting.Element("people") == "own", $"{name}: someone of a people of about the colony's age, at the gate");
            C((string)ext.Element("group") == "Visitors" && ext.Element("battle") == null, $"{name}: a visitor, never a fight");
            C(!e.Descendants("li").Any(x => Cls(x) == "DilemmaEffect_Gathering" || Cls(x) == "DilemmaEffect_Feast"), $"{name}: nothing that gathers the colony");
            C(setting.Element("coast") != null || setting.Element("hills") != null || setting.Element("maxTileTemp") != null, $"{name}: of a land the callers hardly reach");
            Answers(e, ext, name, true);
        }
        string Ca(string n) => callers.First(e => Name(e) == n).ToString();
        C(Ca("Rimfolk_Evt_R8E_Musher").Contains("<li>Winter</li>") && Ca("Rimfolk_Evt_R8E_Musher").Contains("<li>Husky</li>"), "the musher comes in a cold land's winter, with a young husky to sell");
        C(Ca("Rimfolk_Evt_R8E_SeaFisher").Contains("<coast>true</coast>") && Ca("Rimfolk_Evt_R8E_SeaFisher").Contains("<need>seafish</need>"), "the fisher comes by the sea, with the sea's fish of the player's mods");
        C(Ca("Rimfolk_Evt_R8E_Prospector").Contains("<hills>true</hills>") && Ca("Rimfolk_Evt_R8E_Prospector").Contains("DilemmaEffect_R8EMarkOre")
          && Ca("Rimfolk_Evt_R8E_Prospector").Contains("<to>Place</to>"), "the prospector's seam is marked for the miners, and walked out to");
        C(code.Contains("isResourceRock") && code.Contains("c.Fogged(map)") && code.Contains("DesignationDefOf.MineVein"), "the seam is ore the colony can see and hasn't marked");

        // ================= Small troubles of visitors (R8E-N1, R8E-N2) =================

        var troubles = Defs("EncounterDefs/Rimfolk_Round8_Visitors_Troubles.xml").Elements("ColonyCouncil.NuisanceDef").ToList();
        C(troubles.Count == 2, $"two small troubles of visitors ({troubles.Count})");
        foreach (var t in troubles)
        {
            string name = Name(t);
            string check2 = ((string)t.Element("checkClass") ?? "").Replace("ColonyCouncil.", "");
            C(code.Contains("class " + check2 + " : NuisanceCheckWorker"), $"{name}: its check reads the map ({check2})");
            C(thoughtNames.Contains((string)t.Element("thought")), $"{name}: its mood is a def");
            float rest = F((string)t.Element("rest"));
            C(rest > 0f && rest <= 0.1f, $"{name}: the bad night costs a little rest, as its lines tell");
            C((string)t.Element("who") == "morning", $"{name}: told in the morning, after the night");
            var texts = Lis(t, "texts");
            C(texts.Count >= 4 && texts.Any(x => !x.StartsWith("[")), $"{name}: lines, some for any morning");
            C(texts.All(x => Plain(Strip(x, out _))), $"{name}: plain words");
        }
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council.xml"));
        C(almanac.Contains("guests up late talking a few steps from someone's bed") && almanac.Contains("a camp of strangers keeping its fire going late"),
            "the Almanac's page of the home's nuisances names the visitors' two");

        // ================= Encounters (R8E-X1 to R8E-X3) =================

        var encounters = Defs("EncounterDefs/Rimfolk_Round8_Away_Encounters.xml").Elements("ColonyCouncil.EncounterDef").ToList();
        C(encounters.Count == 3, $"three encounters ({encounters.Count})");
        foreach (var x in encounters)
        {
            string name = Name(x);
            C(name.StartsWith("Rimfolk_R8E_Enc_"), $"{name}: the round's name");
            C((string)x.Element("stranger")?.Element("kind") == "Visitor", $"{name}: a visitor's");
            var effects = x.Element("effects")!.Elements("li").ToList();
            C(effects.Any(f => Cls(f) == "DilemmaEffect_Learn" && F((string)f.Element("xp")) <= 300f), $"{name}: a skill learned, a moment's worth");
            C(effects.Where(f => Cls(f) == "DilemmaEffect_Thought").All(f => thoughtNames.Contains((string)f.Element("thought"))), $"{name}: its moods are defs");
            C(!effects.Any(f => hurts.Contains(Cls(f))), $"{name}: nobody hurt");
            C(x.Element("moment") != null, $"{name}: of an hour of the day the encounters reach least");
            var texts = Lis(x, "texts");
            C(texts.Any(t => t.StartsWith("[theirLowtech]")) && texts.Any(t => t.StartsWith("[theirHightech]")) && texts.Any(t => !t.StartsWith("[")),
                $"{name}: lines for a low-tech and a high-tech people, and for any");
            C(texts.All(t => Plain(Strip(t, out _)) && Placeholders(Strip(t, out _), false, true)), $"{name}: plain words, only the words the frame fills");
        }
        C(encounters.Any(x => Lis(x, "lands").Contains("desert")) && encounters.Any(x => Lis(x, "lands").Contains("jungle")) && encounters.Any(x => ((string)x.Element("moment") ?? "").Contains("night")),
            "the desert, the jungle and the night each have one");

        // ================= Missions (R8E-M1, R8E-M2) =================

        var missions = Defs("MissionDefs/Rimfolk_Round8_Away_Missions.xml").Elements("IncidentDef").ToList();
        C(missions.Count == 2, $"two missions ({missions.Count})");
        foreach (var e in missions)
        {
            string name = Name(e);
            C(name.StartsWith("Rimfolk_R8E_Mission_"), $"{name}: the round's name");
            var ext = e.Descendants("li").First(x => Cls(x) == "HappeningExtension");
            C(Lis(ext, "seasons").Contains("Winter"), $"{name}: of the cold months, which the missions hardly reach");
            var texts = Lis(ext, "texts");
            foreach (var age in ages.Concat(new[] { "empire" }))
                C(texts.Any(t => Strip(t, out var tg) != null && tg.Contains("their:" + age)), $"{name}: asked in the {age} people's own form");
            var text = e.Descendants("li").First(x => Cls(x) == "MissionText");
            C(Lis(text, "done").Any(t => t.Contains("[partial]")) && Lis(text, "fail").Any(t => t.Contains("[missed]")) && Lis(text, "cancelled").Count > 0,
                $"{name}: an ending for every way it can end");
            var words = texts.Concat(Lis(ext, "titles")).Concat(text.Elements().SelectMany(x => x.Elements("li")).Select(x => x.Value)).ToList();
            C(words.All(w => Plain(Strip(w, out _))), $"{name}: plain words, no countdown, no god");
        }
        var hands = missions.First(e => Name(e) == "Rimfolk_R8E_Mission_IceHarvest").Descendants("li").First(x => Cls(x) == "MissionHands");
        C((string)hands.Element("skill") == "Construction" && (string)hands.Element("work") == "Construction" && int.Parse((string)hands.Element("hands")) == 2
          && thoughtNames.Contains((string)hands.Element("thought")), "the ice harvest asks for two builders, who learn by it");
        C(missions.First(e => Name(e) == "Rimfolk_R8E_Mission_IceHarvest").ToString().Contains("<maxTemp>-2</maxTemp>"), "the ice harvest only while it freezes");
        var delivery = missions.First(e => Name(e) == "Rimfolk_R8E_Mission_WinterFuel").Descendants("li").First(x => Cls(x) == "MissionDelivery");
        var variants = delivery.Element("variants")!.Elements("li").ToList();
        C(ages.All(a => variants.Any(v => (string)v.Element("era") == a)), "the fuel follows the colony's own means in every age");
        C((string)delivery.Element("kind") is string kind && variants.All(v => (string)v.Element("tag") != kind), "the delivery's kind is never one of its forms' tags");
        foreach (var g in variants.SelectMany(v => v.Element("goals")!.Elements("li")))
            C(active.Contains("ThingDef/" + (string)g.Element("what")), $"the fuel's goods are the game's: {(string)g.Element("what")}");

        // ================= Words and the code =================

        foreach (Match m in Regex.Matches(code, "\"(CC_R8E_[A-Za-z_]+)\""))
            C(keyed.Contains("<" + m.Groups[1].Value + ">"), $"the words {m.Groups[1].Value} are written");
        C(XDocument.Parse(keyed).Root!.Elements().All(k => !Regex.IsMatch(k.Value, "[—!]")), "the round's words are plain");
        C(!code.Contains("Scribe_") && !code.Contains("Sched."), "nothing saved and no clock of its own: the letter keeps what an event found");
        C(!code.Contains("Harm."), "no hurt of the round's own");
        return n;
    }
}
