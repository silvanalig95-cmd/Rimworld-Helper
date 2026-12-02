using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 9, the land and the world (docs/content-round-9-world.md; the player, 2 December 2026: "do another large
/// content expansion &amp; review &amp; improvement"): eight events on the map, eight council questions, six happenings of the
/// gods, five world events and four camps, in the frames there are, no decree. The rules of when the land is in the state
/// each speaks of (R9WMath) and the gods' pace and reasons (OwnHappeningsMath's ninth round); each item's defs, its frame's
/// wiring, an effect the game keeps on every answer but the plain refusal, every age's form, plain words where the rule asks
/// for them, no countdown, no god named in a card's words, the player's mods' defs by name from the catalogue's active rows,
/// the words the code says.
/// </summary>
public static class Round9WorldTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 9, the land and the world: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string keyedFile = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round9_World.xml"));
        var mine = Regex.Matches(keyedFile, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var T = GodPaceMath.Trigger.None;
        var O = GodPaceMath.Trigger.Ordinary;
        var S = GodPaceMath.Trigger.Strong;

        // ================= The rules (R9WMath) =================

        C(R9WMath.Needs.Length == 8 && R9WMath.Needs.All(R9WMath.IsNeed) && !R9WMath.IsNeed("") && !R9WMath.IsNeed("ripe"), "the events' needs are a fixed list, their own");
        C(R9WMath.HourIn(22, 21, 4) && R9WMath.HourIn(3, 21, 4) && !R9WMath.HourIn(12, 21, 4) && R9WMath.HourIn(17, 15, 19) && !R9WMath.HourIn(20, 15, 19) && R9WMath.HourIn(9, -1, -1),
            "an event's hours, a window past midnight too, and any hour unset");
        C(R9WMath.NewcomerPlant(false, NewcomerState.Arrived, 3) && !R9WMath.NewcomerPlant(true, NewcomerState.Arrived, 9) && !R9WMath.NewcomerPlant(false, NewcomerState.Settled, 9)
          && !R9WMath.NewcomerPlant(false, NewcomerState.Arrived, 2), "a plant from another land: a newcomer plant still new, a few of it seen");
        C(R9WMath.BirdsWillGo(2f, false) && R9WMath.BirdsWillGo(10f, true) && !R9WMath.BirdsWillGo(9f, false) && R9WMath.LateFall(10) && !R9WMath.LateFall(3),
            "the birds gather late in a fall with a cold or snowy winter ahead, as the living land sends them away");
        C(R9WMath.FogEvening(true, true, 17) && !R9WMath.FogEvening(true, false, 17) && !R9WMath.FogEvening(false, true, 17) && !R9WMath.FogEvening(true, true, 11),
            "fog down the hills: fog, high ground, toward evening");
        C(R9WMath.EarlyColdNow(3, SeasonKind.Cold, YearKind.Ordinary) && R9WMath.EarlyColdNow(3, SeasonKind.Ordinary, YearKind.NoSummer) && !R9WMath.EarlyColdNow(4, SeasonKind.Cold, YearKind.Ordinary)
          && !R9WMath.EarlyColdNow(3, SeasonKind.Wet, YearKind.Ordinary), "the cold came early: the climate's cold fall, or the fall of a year without a summer");
        C(R9WMath.DriftedIn(1, true) && !R9WMath.DriftedIn(0, true) && !R9WMath.DriftedIn(3, false), "drifted in: a door drifted shut, in winter");
        C(R9WMath.InTheCrops(1, 23) && R9WMath.InTheCrops(2, 2) && !R9WMath.InTheCrops(0, 23) && !R9WMath.InTheCrops(3, 14), "grazers in the crops: one or more, at night");
        C(R9WMath.LeanWinter(true, true, false, true) && R9WMath.LeanWinter(true, false, true, true) && !R9WMath.LeanWinter(false, true, true, true)
          && !R9WMath.LeanWinter(true, true, true, false) && !R9WMath.LeanWinter(true, false, false, true), "the lean winter: a lean year or a hard winter, a hunter of the land near");
        C(R9WMath.LongDark(true, true, 16) && !R9WMath.LongDark(true, false, 16) && !R9WMath.LongDark(false, true, 16) && !R9WMath.LongDark(true, true, 10), "the long dark: a winter evening on cold land");
        C(R9WMath.WallTreesFrom < R9WMath.WildTreesFrom && R9WMath.CellarCells > R9WMath.NicheCells && R9WMath.SaplingsOnFelled <= 6 && R9WMath.ScrubMax <= 30 && R9WMath.MarkMax <= 30,
            "what an answer marks, digs or plants is a day's work, no more");
        C(R9WMath.FelledComingBack(true, false, 6) && !R9WMath.FelledComingBack(false, false, 9) && !R9WMath.FelledComingBack(true, true, 9) && !R9WMath.FelledComingBack(true, false, 5),
            "the felled ground: felled, still coming back, with room for young trees");
        C(R9WMath.HerdUpHigh(true, true, 3, 4f) && !R9WMath.HerdUpHigh(false, true, 3, 4f) && !R9WMath.HerdUpHigh(true, false, 3, 4f) && !R9WMath.HerdUpHigh(true, true, 2, 4f)
          && !R9WMath.HerdUpHigh(true, true, 3, 9f), "the herd on the hills: fall, high ground, three or more out, the cold coming");
        C(R9WMath.SwimWeather(true, 25f, true, 1) && !R9WMath.SwimWeather(true, 18f, true, 1) && !R9WMath.SwimWeather(true, 25f, false, 1) && !R9WMath.SwimWeather(true, 25f, true, 0),
            "the children and the water: summer, warm, water near, children");
        C(R9WMath.Glut(80, true) && !R9WMath.Glut(79, true) && !R9WMath.Glut(200, false), "more fruit than anyone can eat: a glut in the harvest seasons");
        C(R9WMath.ShepherdsFit(true, true) && !R9WMath.ShepherdsFit(false, true) && R9WMath.TrappersFit(true, false, true, 10f) && !R9WMath.TrappersFit(true, false, true, 0f)
          && !R9WMath.TrappersFit(false, false, true, 10f) && R9WMath.SwineherdsFit(true, true, 20) && !R9WMath.SwineherdsFit(false, true, 30)
          && R9WMath.NaturalistsFit(1, false) && R9WMath.NaturalistsFit(0, true) && !R9WMath.NaturalistsFit(0, false), "the camps' lands and times");
        C(R9WMath.PassFits(true, true) && !R9WMath.PassFits(false, true) && R9WMath.GameYear(1.6f) && !R9WMath.GameYear(1.5f) && R9WMath.PressingFits(15f, true) && !R9WMath.PressingFits(30f, true)
          && !R9WMath.PressingFits(15f, false) && R9WMath.BogRoadFits(true, false, true) && R9WMath.BogRoadFits(false, true, false) && !R9WMath.BogRoadFits(false, true, true)
          && R9WMath.FrostFairFits(true, true, 2f) && !R9WMath.FrostFairFits(true, false, 2f) && !R9WMath.FrostFairFits(true, true, 15f), "the world events' lands and times");

        // ================= The gods' six: in the shared list, their pace, their reasons =================

        var all = OwnHappeningsMath.All;
        var land = OwnHappeningsMath.Round9Land;
        var between = OwnHappeningsMath.Round9Between;
        var six = land.Concat(between).ToList();
        C(six.Count == 6 && six.Distinct().Count() == 6 && six.Select(h => (int)h).OrderBy(i => i).SequenceEqual(Enumerable.Range(all.Length - 6, 6)),
            "six, the last in the shared list, so a save's list of when each last came keeps its order");
        C((int)OwnHappeningsMath.FirstRound9 == (int)OwnHappening.MogMouser + 1 && six.All(OwnHappeningsMath.IsRound9) && !six.Any(OwnHappeningsMath.IsRound8) && !six.Any(OwnHappeningsMath.IsLand3),
            "added straight after the content round 8's, none taken for an older round's");
        C(land.All(OwnHappeningsMath.IsRound9Land) && !land.Any(OwnHappeningsMath.IsBetween) && between.All(OwnHappeningsMath.IsBetween), "three on the land, three between two of the colony's people");
        C(six.Select(OwnHappeningsMath.GodOf).SequenceEqual(new[] { "Helios", "Murmur", "Mog", "Cirrus", "Bellwether", "Smoulder" }) && !six.Any(OwnHappeningsMath.OfAnyGod),
            "each its own god's: the sun, the rain toad, the great cat, the sky, the Old Horn, the deep fire");
        foreach (var g in new[] { "Helios", "Murmur", "Mog" })
            C(OwnHappeningsMath.Of(g).Count(h => !OwnHappeningsMath.IsBetween(h)) <= 5, g + ": five on the land at most, the gods' happenings spread over the gods with room");
        C(all.Select(OwnHappeningsMath.Name).Distinct().Count() == all.Length, "each its own name among all the gods' happenings");
        foreach (var h in six)
        {
            var p = OwnHappeningsMath.PaceOf(h);
            C(p == OwnHappeningsMath.Round9PaceOf(h) && p.gap >= 15f && p.mean > 0f && p.ramp > 0f, h + ": its own pace, far apart (a gap of " + p.gap + " days)");
            if (OwnHappeningsMath.IsBetween(h)) C(OwnHappeningsMath.BetweenPaceOf(h) == p, h + ": the frame of the gods between them reads the same pace");
            C(OwnHappeningsMath.DayChance(h, 999f, T, 1f) == 0f, h + ": nothing at all without a reason of its god's, however long since and however near");
            C(OwnHappeningsMath.DayChance(h, p.gap - 0.5f, S, 1f) == 0f, h + ": never within its gap");
            C(OwnHappeningsMath.DayChance(h, p.gap + p.ramp, O, 0f) < 0.3f, h + ": a low chance even at its most, for an ordinary reason");
        }
        // Each comes only for its god's own reason, and only where someone of the colony holds it.
        C(OwnHappeningsMath.SaplingsTrigger(true, 3, 1, false, false) == O && OwnHappeningsMath.SaplingsTrigger(true, 3, 1, true, false) == S && OwnHappeningsMath.SaplingsTrigger(true, 3, 2, false, false) == S
          && OwnHappeningsMath.SaplingsTrigger(true, 9, 0, true, true) == T && OwnHappeningsMath.SaplingsTrigger(false, 9, 3, true, true) == T && OwnHappeningsMath.SaplingsTrigger(true, 2, 3, true, true) == T,
            "the saplings taken: young trees the colony planted, a clear sunrise in the growing season, someone holding the sun; strongly on felled ground, by two or his place");
        C(Math.Abs(OwnHappeningsMath.SaplingGrown(0.1f) - 0.25f) < 1e-4f && OwnHappeningsMath.SaplingGrown(0.55f) == OwnHappeningsMath.SaplingYoung && OwnHappeningsMath.SaplingGrown(0.7f) == 0.7f,
            "a young tree grows a season's worth, never past a young tree, and nothing is taken from one already grown");
        C(OwnHappeningsMath.SpringTrigger(8, 1, true, false, false) == O && OwnHappeningsMath.SpringTrigger(8, 1, true, true, false) == S && OwnHappeningsMath.SpringTrigger(7, 3, true, true, true) == T
          && OwnHappeningsMath.SpringTrigger(12, 0, true, true, true) == T && OwnHappeningsMath.SpringTrigger(12, 2, false, true, true) == T, "the spring: a dry spell, a holder of Murmur, ground for it; strongly on high ground");
        C(OwnHappeningsMath.StrayCatTrigger(-6f, true, 0, 1, false) == O && OwnHappeningsMath.StrayCatTrigger(-16f, true, 0, 1, false) == S && OwnHappeningsMath.StrayCatTrigger(-6f, true, 2, 2, false) == S
          && OwnHappeningsMath.StrayCatTrigger(-4f, true, 0, 3, true) == T && OwnHappeningsMath.StrayCatTrigger(-20f, false, 0, 3, true) == T
          && OwnHappeningsMath.StrayCatTrigger(-20f, true, 3, 3, true) == T && OwnHappeningsMath.StrayCatTrigger(-20f, true, 0, 0, true) == T,
            "the stray cat: a hard cold dawn, a door, few cats kept, a holder of the great cat; strongly in bitter cold");
        C(OwnHappeningsMath.FireRainTrigger(3, true, false, 1, false) == O && OwnHappeningsMath.FireRainTrigger(3, true, false, 1, true) == S && OwnHappeningsMath.FireRainTrigger(9, true, true, 3, true) == T
          && OwnHappeningsMath.FireRainTrigger(2, true, false, 3, true) == T && OwnHappeningsMath.FireRainTrigger(9, false, false, 3, true) == T && OwnHappeningsMath.FireRainTrigger(9, true, false, 0, true) == T,
            "the rain on the fire: two of the colony beating out a fire at its edge, no rain, a holder of the sky");
        C(OwnHappeningsMath.NamingTrigger(true, true, 1, false) == O && OwnHappeningsMath.NamingTrigger(true, true, 1, true) == S && OwnHappeningsMath.NamingTrigger(false, true, 3, true) == T
          && OwnHappeningsMath.NamingTrigger(true, false, 3, true) == T && OwnHappeningsMath.NamingTrigger(true, true, 0, true) == T, "the newborn named: a birth in the herd, two to name it, a holder of the Old Horn");
        C(OwnHappeningsMath.ForgeTrigger(true, true, true, 1, false) == O && OwnHappeningsMath.ForgeTrigger(true, true, true, 1, true) == S && OwnHappeningsMath.ForgeTrigger(true, false, true, 3, true) == T
          && OwnHappeningsMath.ForgeTrigger(false, true, true, 3, true) == T && OwnHappeningsMath.ForgeTrigger(true, true, true, 0, true) == T
          && OwnHappeningsMath.ForgeHour(22) && OwnHappeningsMath.ForgeHour(0) && !OwnHappeningsMath.ForgeHour(14), "the forge at night: work at the forge in the night, a watcher, a holder of Smoulder");

        // The code: one door for the chance, the frame's hour and list, a dev action each, nobody held, the god's own looks.
        string land9 = Src("Gods/OnMap/OwnRound9.cs"), between9 = Src("Gods/OnMap/Between/BetweenRound9.cs");
        C(Regex.Matches(land9 + between9, @"R9GGods\.Calls\(").Count == 6 && !Regex.IsMatch(land9 + between9, @"(?<!R9GGods\.)\bOwnHappenings\.Calls\(b, (OwnHappening|H)"),
            "every one of the six asks the one door for its chance (R9GGods.Calls), so a god's will can be put in at one call");
        C(Src("Gods/OnMap/OwnSeven.cs").Contains("R9GLand.Hourly(b, map, now)") && Src("Gods/OnMap/Between/Between.cs").Contains("new CirrusFireRain(), new BellwetherNaming(), new SmoulderForgeNight()"),
            "in the frame's hour and the list of the gods between them");
        string dbg = Src("Gods/OwnRound9Debug.cs") + Src("Gods/OwnBetweenDebug.cs");
        foreach (var h in six) C(dbg.Contains("OwnHappening." + h), h + ": a dev action brings it now");
        C(Src("Gods/Touch/GodTouchMath.cs").Contains("\"CC_GodR9_Saw_\""), "the six on the land bring their own effect, so the touch's random one doesn't come on top");
        C(land9.Contains("QWGodFx.") && between9.Contains("QWGodFx.") && land9.Contains("OwnHappenings.Glow("), "shown with Quiet Wonders' effects through the gods' own, the game's own after");
        C(between9.Contains("OwnBetween.Send(") && !Regex.IsMatch(between9, @"jobs\.StartJob|TryTakeOrderedJob"), "between them, every walk through the frame's one door (OwnHappenings.Held)");
        foreach (var k in new[] { "Saplings", "Spring", "StrayCat" })
        {
            C(mine.ContainsKey("CC_GodR9_" + k + "_Title") && mine.ContainsKey("CC_GodR9_" + k + "_TitleNamed") && mine["CC_GodR9_" + k + "_TitleNamed"].Contains("{GOD}")
              && mine.ContainsKey("CC_GodR9_" + k + "_Text_2") && mine.ContainsKey("CC_GodR9_" + k + "_Text_3") && mine.ContainsKey("CC_GodR9_Saw_" + k), k + ": a card in three wordings, a named title, the book's line");
            foreach (var t in new[] { "_Text", "_Text_2", "_Text_3" })
                C(!mine["CC_GodR9_" + k + t].Contains("{GOD}") && !Regex.IsMatch(mine["CC_GodR9_" + k + t], @"\b(Helios|Murmur|Tamiu|Mog)\b"), k + t + ": the card's words never name the god");
        }
        foreach (var h in between)
        {
            var ph = new[] { "_Text", "_Text_2", "_Text_3" }.Select(t => string.Join(",", Regex.Matches(mine.TryGetValue("CC_GodB_" + h + t, out var v) ? v : "", @"\{[A-Z_]+\}").Cast<Match>().Select(m => m.Value).Where(x => x != "{HOME}").Distinct().OrderBy(x => x))).Distinct().Count();
            C(ph == 1, h + ": its three wordings have the same placeholders");
            C(mine.ContainsKey("CC_GodB_" + h + "_Text") && mine.ContainsKey("CC_GodB_" + h + "_Text_2") && mine.ContainsKey("CC_GodB_" + h + "_What") && mine.ContainsKey("CC_GodB_Saw_" + h),
                h + ": the frame's card, what it was and the book's line");
        }
        var godLines = Defs("GodDefs/Rimfolk_Round9_Gods.xml").Descendants("li").Select(l => l.Value).ToList();
        foreach (var tag in new[] { "r9saplings", "r9spring", "r9straycat", "cirrusfirerain_rain", "cirrusfirerain_answer", "bellwethernaming_name", "bellwethernaming_agree", "smoulderforgenight_watch", "smoulderforgenight_show" })
            C(godLines.Count(l => Regex.IsMatch(l, @"^\[" + tag + @"[\],]")) >= 3, tag + ": three lines or more said aloud");
        C(godLines.All(l => Regex.Replace(l, @"^\[[^\]]*\]\s*", "").Count(ch => ch == '.' || ch == '?') <= 1), "every line said aloud is one sentence");
        C(godLines.Where(l => !l.Contains(",named]")).All(l => !l.Contains("{GOD}")) && godLines.Where(l => l.StartsWith("[r9")).All(l => !l.Contains("named")), "a god named only in the lines the colony is sure of, never of the land");

        // ================= The events (R9W-E1 to R9W-E8) =================

        var events = Defs("IncidentDefs/Rimfolk_Round9_Events_World.xml").Elements("IncidentDef").ToList();
        C(events.Count == 8 && events.All(e => (string)e.Element("workerClass") == "ColonyCouncil.HappeningWorker_R9W"), "eight events, each told from data with the land's state");
        var needs = new List<string>();
        foreach (var e in events)
        {
            var ext = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "HappeningExtension");
            var r9 = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "R9WSetting");
            needs.Add((string)r9.Element("need"));
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            var options = ext.Element("options").Elements("li").ToList();
            C(options.Count == 3 && (string)ext.Element("defaultOption") == "2" && options[2].Element("effects") == null, Name(e) + ": three answers, the plain refusal the default");
            C(options.Take(2).All(o => o.Element("effects")?.Elements("li").Any() == true), Name(e) + ": both other answers do something on the map");
            C(new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => texts.Any(x => x.StartsWith(t))) && texts.Any(x => !x.StartsWith("[")), Name(e) + ": every age's form, and one for any colony");
            C(texts.Concat(options.Select(o => (string)o.Element("outcome"))).Select(x => Regex.Replace(x, @"^\[[^\]]*\]\s*", "")).All(x => !x.Contains("—") && !x.Contains("!")),
                Name(e) + ": no em dash or exclamation mark");
            C(!Regex.IsMatch(e.ToString(), @"\b(days left|hours left|in \d+ days)\b"), Name(e) + ": no countdown");
        }
        C(needs.Distinct().Count() == 8 && needs.All(R9WMath.IsNeed), "each reads its own state of the land");
        string events9 = Src("Happenings/Round9World.cs");
        C(events9.Contains("NewcomerBook.Of(") && events9.Contains("LandClimate.SeasonNow(") && events9.Contains("WildHunt.Lean(") && events9.Contains("LandClimate.SeasonAt("),
            "five read the living land's record: its newcomers, the climate's season, its migrations, the wild's numbers");
        C(events9.Contains("QuietWondersFx.Scatter(") && events9.Contains("FleckMaker."), "what an event found is shown with Quiet Wonders' effects, the game's own after");
        C(events9.Contains("OwnHappenings.GoTo(p, to") && events9.Contains("!OwnHappenings.Held(p)"), "calling the colony in leaves alone anyone drafted, in a break, down or on the player's order");

        // ================= The council's questions (R9W-C1 to R9W-C8) =================

        var council = Defs("DilemmaDefs/Rimfolk_Round9_Council_World.xml").Elements("ColonyCouncil.DilemmaDef").ToList();
        C(council.Count == 8 && council.All(d => ((string)d.Element("workerClass")).StartsWith("ColonyCouncil.DilemmaWorker_R9W")), "eight council questions, each with its own worker");
        var thoughts = new HashSet<string>(Defs("DilemmaDefs/Rimfolk_Round9_Council_World.xml").Elements("ThoughtDef").Select(Name));
        foreach (var d in council)
        {
            var options = d.Element("options").Elements("li").ToList();
            C(options.Count == 3 && (string)d.Element("defaultOption") == "2", Name(d) + ": three answers, the third the default");
            C(options.Take(2).All(o => o.Element("effects").Elements("li").Any(x => !new[] { "DilemmaEffect_Thought", "DilemmaEffect_Trust" }.Contains(Cls(x)))),
                Name(d) + ": both other answers do something beyond a mood");
            C(d.Descendants("thought").All(t => thoughts.Contains(t.Value)), Name(d) + ": its memories are its own and defined");
            C(d.Element("texts").Elements("li").Count() >= 3 && d.Element("texts").Elements("li").Select(l => Regex.Replace(l.Value, @"^\[[^\]]*\]\s*", "")).All(l => !l.Contains("—") && !l.Contains("!")),
                Name(d) + ": three openings or more, no em dash or exclamation");
        }
        var landTags = council.SelectMany(d => d.Element("texts").Elements("li")).Select(l => l.Value).Where(l => l.StartsWith("[land:")).Select(l => Regex.Match(l, @"^\[land:(\w+)").Groups[1].Value).Distinct().ToList();
        C(new[] { "tundra", "boreal", "mountains", "coast", "river" }.All(landTags.Contains), "openings for the lands the council had least of: the tundra, the northern forest, the mountains, the coast, the river");

        // ================= The world events (R9W-W1 to R9W-W5) =================

        var world = Defs("WorldSituationDefs/Rimfolk_Round9_World.xml").Elements("ColonyCouncil.WorldSituationDef").ToList();
        C(world.Count == 5 && world.Select(w => (string)w.Element("kind")).Distinct().Count() == 5, "five world events, five new kinds");
        foreach (var w in world)
        {
            var texts = w.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(new[] { "[theirTribal]", "[theirMedieval]", "[theirIndustrial]", "[theirSpacer]" }.All(t => texts.Any(x => x.StartsWith(t))), Name(w) + ": every age of its people");
            C(w.Element("beats").Elements("li").Where(b => b.Element("options") != null).All(b => b.Element("options").Elements("li").Count() >= 2
                && b.Element("options").Elements("li").Take(1).All(o => o.Element("effects") != null)), Name(w) + ": every beat with answers has a real one first");
            C(w.Element("endings").Elements("li").Count() == 2, Name(w) + ": two endings");
        }
        string world9 = Src("World/Variety/WorldRound9.cs");
        C(world9.Contains("VFEM2_Wine") && world9.Contains("VBE_Cider") && world9.Contains("\"Beer\""), "the pressing's drink: the mods' wine and cider by name, the game's beer after");
        C(File.ReadAllText(Path.Combine(root, "Tools", "world_impact_audit.py")).Contains("\"WorldEffect_R9WGoods\""), "the world audit reads the round's goods as goods");

        // ================= The camps (R9W-K1 to R9W-K4) =================

        var camps = Defs("CampDefs/Rimfolk_Round9_Camps_World.xml").Elements("ColonyCouncil.CampKindDef").ToList();
        C(camps.Count == 4 && camps.Select(Name).SequenceEqual(R9WCampsKinds()), "four camps, their kinds as the code names them");
        foreach (var c in camps)
        {
            var titles = c.Element("titles").Elements("li").Select(l => l.Value).ToList();
            C(new[] { "[their:tribal]", "[their:medieval]", "[their:industrial]", "[their:spacer]" }.All(t => titles.Any(x => x.StartsWith(t))), Name(c) + ": every age's title");
            C(c.Element("asks").Elements("li").Count() >= 2 && c.Element("asks").Elements("li").All(a => a.Element("effects").Elements("li").Any()), Name(c) + ": two asks or more, each doing something");
            C(c.Element("lines").Elements("li").Concat(c.Element("momentLines").Elements("li")).All(l => Regex.Replace(l.Value, @"^\[[^\]]*\]\s*", "").Count(ch => ch == '.' || ch == '?') <= 1),
                Name(c) + ": every line said aloud is one sentence");
        }
        string facts = Src("Text/Facts/FactsMath.cs");
        C(new[] { "Shepherds", "EelTrappers", "Swineherds", "Naturalists" }.All(k => facts.Contains("\"them:camp:" + k + "\"")), "each camp's people known to the facts");

        // ================= The mods, by name, from the catalogue's active rows =================

        var active = new HashSet<string>(File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "items.tsv")).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length > 2 && p[2] == "yes").Select(p => p[0]));
        foreach (var name in new[] { "VCEF_RawEel", "Fish_Catfish", "Fish_Tilapia", "VFEM2_Wine", "VBE_Cider", "Beer", "Chocolate", "Pemmican", "WoolSheep" })
            C(active.Contains(name), name + ": in the player's active mods (or the game's own)");

        // ================= Wired in, small =================

        C(!Regex.IsMatch(land9 + between9 + events9 + world9 + Src("Camps/CampRound9World.cs") + Src("Dilemmas/DilemmaWorkers_Round9World.cs"), @"Scribe_Collections"), "nothing of the round saves a collection");
        C(!Regex.IsMatch(Src("Happenings/Round9WorldMath.cs"), @"using (Verse|RimWorld)"), "the rules are pure, read by the tests");
        return n;
    }

    private static IEnumerable<string> R9WCampsKinds() => new[] { "Rimfolk_Camp_Shepherds", "Rimfolk_Camp_EelTrappers", "Rimfolk_Camp_Swineherds", "Rimfolk_Camp_Naturalists" };
}
