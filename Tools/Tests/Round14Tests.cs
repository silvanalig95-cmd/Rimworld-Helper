using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 14, faith, drink and the neighbours (docs/content-round-14-faith-drink-neighbours.md): twelve events on the map
/// for the subjects the coverage tool counted fewest events for. Faith as the colonists' own beliefs (never the gods): a place for
/// the rites, an hour for prayer, a guest of another faith, a role of the faith left empty, a quarrel over faith. Drink: the
/// morning after a drunken night, a brew for the feast, going to bed drunk. The neighbours: hands for their harvest, seed lent,
/// a hunt with them, their woodcutters. Each a trade-off the game keeps, never a mood; the rules of when each comes (R14Math);
/// a plain form without Ideology for the faith events that have one; every age's form and the lands' lines; plain words; no
/// countdown, no god named, nothing by kin; nobody hurt by the round's own code; Quiet Wonders first; nothing saved but what the
/// couriers and the season away already keep; the shared tools know the round.
/// </summary>
public static class Round14Tests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 14, faith, drink and the neighbours: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string Bare(string line) => Regex.Replace(line ?? "", @"^\[[^\]]*\]\s*", "");
        List<string> Tags(string line)
        {
            var m = Regex.Match(line ?? "", @"^\[([^\]]*)\]");
            return m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Trim()).ToList() : new List<string>();
        }

        string keyedFile = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round14_FaithDrinkNeighbours.xml"));
        var mine = Regex.Matches(keyedFile, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        string code = Src("Happenings/Round14Events.cs"), math = Src("Happenings/Round14Math.cs");
        string defsText = File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round14_Events.xml"));
        var forbiddenGod = new Regex(@"\{GOD\}|\bgods?\b|\b(Helios|Murmur|Tamiu|Mog|Hollin|Smoulder|Bellwether|Morel|Ennu|Pip|Cirrus|Hush|Undertow|Selene|Ducat|Revel)\b");
        var countdown = new Regex(@"\b(days left|hours left|in \d+ days|by nightfall|\{COUNT\} days)\b");
        var kin = new Regex(@"\b(family|bloodline|house of|dynasty|heir)\b", RegexOptions.IgnoreCase);
        var gendered = new Regex(@"\b(he|she|him|his|her|hers|himself|herself)\b", RegexOptions.IgnoreCase);
        var oldWords = new Regex(@"\b(hath|doth|thee|thou|thy|ye|unto|verily|nay|aye|forsooth|wherefore)\b", RegexOptions.IgnoreCase);
        var highOnly = new Regex(@"\b(guns?|rifles?|electric\w*|batter(y|ies)|radios?|computers?|trucks?|engines?|drones?)\b", RegexOptions.IgnoreCase);
        var ages = new[] { "tribal", "medieval", "industrial", "spacer" };
        var moodOnly = new[] { "DilemmaEffect_Thought", "DilemmaEffect_Trust" };

        // ================= The rules (R14Math) =================

        C(R14Math.Needs.Length == 12 && R14Math.Needs.Distinct().Count() == 12 && R14Math.Needs.All(R14Math.IsNeed) && !R14Math.IsNeed("") && !R14Math.IsNeed("drunk"),
            "the events' needs are a fixed list of twelve, their own");
        C(R14Math.FaithNeeds.Length == 5 && R14Math.FaithNeeds.All(R14Math.Needs.Contains) && R14Math.IdeologyOnly.All(R14Math.FaithNeeds.Contains) && R14Math.IdeologyOnly.Length == 2,
            "five about faith, two of them only with Ideology's faiths (the role, two faiths side by side)");
        C(R14Math.NoRitePlace(true, false, true, R14Math.GrownFrom) && !R14Math.NoRitePlace(true, true, false, 9) && !R14Math.NoRitePlace(true, false, false, R14Math.GrownFrom - 1)
          && R14Math.NoRitePlace(false, false, false, 5) && !R14Math.NoRitePlace(false, false, true, 5),
            "a place for the rites: with the faiths, no ritual spot or altar; without them, no gathering spot or altar either; a few grown at home");
        C(R14Math.PrayerHours.All(h => h >= 17 && h <= 19) && R14Math.WantsPrayerHour(1, true) && !R14Math.WantsPrayerHour(0, true) && !R14Math.WantsPrayerHour(3, false)
          && R14Math.HoursLost(4) == 4 && R14Math.HoursLost(-1) == 0, "an hour for prayer: an evening hour someone works through, a place to pray, an hour of work a day for each");
        C(R14Math.OtherFaith(false, true) && R14Math.OtherFaith(true, false) && !R14Math.OtherFaith(true, true) && R14Math.GuestSway > 0f && R14Math.GuestSway < R14Math.QuarrelSway,
            "a guest of another faith: never the colony's own; the guest's prayers sway less than a talk");
        C(R14Math.RoleOpen(true, 2) && !R14Math.RoleOpen(false, 5) && !R14Math.RoleOpen(true, 1), "a role left empty, with two who could take it");
        C(R14Math.FaithQuarrelNow(true, true, true, false) && !R14Math.FaithQuarrelNow(false, true, true, false) && !R14Math.FaithQuarrelNow(true, false, true, false)
          && !R14Math.FaithQuarrelNow(true, true, false, false) && !R14Math.FaithQuarrelNow(true, true, true, true),
            "a quarrel over faith: two faiths, a quarrel, never while a palmer's blessing holds");
        C(R14Math.HangoverOnWorkday(true, false, true) && !R14Math.HangoverOnWorkday(true, true, true) && !R14Math.HangoverOnWorkday(false, false, true) && !R14Math.HangoverOnWorkday(true, false, false)
          && R14Math.MorningFrom == 7 && R14Math.MorningTo == 12 && R14Math.HangoverHandDays <= 1f, "the morning after: hung over and no longer drunk, in working hours, the work handed over for the day");
        C(R14Math.FeastAhead(R14Math.FeastFrom) && R14Math.FeastAhead(R14Math.FeastTo) && !R14Math.FeastAhead(0) && !R14Math.FeastAhead(R14Math.FeastTo + 1)
          && R14Math.ShortOfDrink(3, 5) && !R14Math.ShortOfDrink(5, 5) && !R14Math.ShortOfDrink(0, 0), "a brew for the feast: a feast a few days ahead, less than a cup each");
        C(R14Math.Cask(1) == R14Math.CaskMin && R14Math.Cask(100) == R14Math.CaskMax && R14Math.Cask(5) == 10 && R14Math.CaskPrice(10f, 10) == 115 && R14Math.CaskPrice(0f, 10) == 0
          && R14Math.BrewFor(5, 2) == 3 && R14Math.BrewFor(5, 9) == 1 && R14Math.BrewFor(40, 0) == R14Math.BrewMax, "the cask, its price a share above its worth, and the drink made at home");
        C(R14Math.NightlyCup(0.3f, false, true, 5) && !R14Math.NightlyCup(0.1f, false, true, 5) && !R14Math.NightlyCup(0.5f, true, true, 5) && !R14Math.NightlyCup(0.5f, false, false, 5)
          && !R14Math.NightlyCup(0.5f, false, true, 0) && !R14Math.NightlyCup(float.NaN, false, true, 5), "going to bed drunk: the game's tolerance built up, not addicted, drinking for pleasure, drink in store");
        C(R14Math.CanSpareHands(4, 2) && !R14Math.CanSpareHands(3, 2) && R14Math.CanSpareHands(3, 1) && !R14Math.CanSpareHands(9, 0), "hands for the neighbours: never the colony's last hands");
        C(R14Math.CanLend(R14Math.LoanFrom) && !R14Math.CanLend(R14Math.LoanFrom - 1) && R14Math.LoanBack(60) == 80 && R14Math.LoanBack(0) == 0 && R14Math.Gift < R14Math.Loan && R14Math.LoanDays >= 7f,
            "seed lent: enough in store, a third more back some days on, the gift smaller than the loan");
        C(R14Math.HunterFit(R14Math.HunterFrom, true, true) && !R14Math.HunterFit(R14Math.HunterFrom - 1, true, true) && !R14Math.HunterFit(9, false, true) && !R14Math.HunterFit(9, true, false),
            "a hunt with the neighbours: a hunter good with a gun, who hunts, armed");
        C(R14Math.TreesToSpare(R14Math.TreesFrom, false) && !R14Math.TreesToSpare(R14Math.TreesFrom - 1, false) && !R14Math.TreesToSpare(99, true) && R14Math.LogPrice(2f, 75) == 150,
            "the woodcutters: trees enough near the colony, never where felling is held wrong");
        C(R14Math.HourIn(9, R14Math.MorningFrom, R14Math.MorningTo) && !R14Math.HourIn(14, R14Math.MorningFrom, R14Math.MorningTo) && R14Math.HourIn(3, -1, -1), "an event's hours");

        // ================= The events (R14-E1 to R14-E12) =================

        var evts = Defs("IncidentDefs/Rimfolk_Round14_Events.xml").Elements("IncidentDef").ToList();
        C(evts.Count == 12 && evts.All(e => (string)e.Element("workerClass") == "ColonyCouncil.HappeningWorker_R14"), "twelve events, each told from data with the colony's state");
        var needs = new List<string>();
        var landCount = new Dictionary<string, int>();
        foreach (var e in evts)
        {
            var ext = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "HappeningExtension");
            var r14 = e.Element("modExtensions").Elements("li").First(l => Cls(l) == "R14Setting");
            string need = (string)r14.Element("need");
            needs.Add(need);
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            foreach (var land in texts.SelectMany(Tags).Where(t => t.StartsWith("land:")).Select(t => t.Substring(5)).Distinct())
                landCount[land] = landCount.TryGetValue(land, out int k) ? k + 1 : 1;
            var options = ext.Element("options").Elements("li").ToList();
            var refusal = options.Count == 3 ? options[2].Element("effects")?.Elements("li").Select(Cls).ToList() ?? new List<string>() : null;
            C(options.Count == 3 && (string)ext.Element("defaultOption") == "2" && refusal != null && refusal.All(x => x == "DilemmaEffect_SendAway"),
                Name(e) + ": three answers, the plain refusal the default");
            C(options.Take(2).All(o => o.Element("effects")?.Elements("li").Any(x => !moodOnly.Contains(Cls(x)) && Cls(x) != "DilemmaEffect_EventGoodwill" && Cls(x) != "DilemmaEffect_SendAway") == true),
                Name(e) + ": both other answers do something on the map");
            C(ages.All(a => texts.Any(x => Tags(x).Contains(a))) && texts.Any(x => !Tags(x).Any(ages.Contains)), Name(e) + ": every age's form, and one for any colony");
            C(texts.Count(x => Tags(x).Any(t => t.StartsWith("land:"))) >= 3, Name(e) + ": lines for three lands or more");
            var words = texts.Concat(options.Select(o => (string)o.Element("outcome"))).Concat(options.Select(o => (string)o.Element("label"))).Select(Bare).ToList();
            C(words.All(x => !x.Contains("—") && !x.Contains("!")), Name(e) + ": no em dash or exclamation mark");
            C(words.All(x => !gendered.IsMatch(x)), Name(e) + ": no he or she for a person named by a placeholder");
            C(!countdown.IsMatch(e.ToString()), Name(e) + ": no countdown");
            C(!forbiddenGod.IsMatch(e.ToString()), Name(e) + ": no god named");
            C(!kin.IsMatch(e.ToString()), Name(e) + ": nothing by kin");
            C(ext.Element("titles").Elements("li").Count() >= 2, Name(e) + ": two titles");
            C(texts.Where(x => Tags(x).Contains("industrial") || Tags(x).Contains("spacer")).All(x => !oldWords.IsMatch(x))
              && texts.Where(x => Tags(x).Contains("tribal") || Tags(x).Contains("medieval")).All(x => !highOnly.IsMatch(x)), Name(e) + ": each age in its own means");
            C(texts.All(x => !Regex.IsMatch(Bare(x), @"^\{(TALE|THING|PLACE|BEAST|FACTION|[ABX]_(pronoun|possessive|objective))\}")), Name(e) + ": no line opens with a word the game fills in lower case");
            C(!e.Descendants("seasons").Any(s => s.Elements("li").Any(l => l.Value == "Winter")), Name(e) + ": not one more for the crowded winter");
            C(e.Descendants("seasons").All(s => !s.Elements("li").Any(l => l.Value == "Summer") || s.Elements("li").Any(l => l.Value == "PermanentSummer")),
                Name(e) + ": a summer piece comes where summer never ends too");
            bool ideologyOnly = R14Math.IdeologyOnly.Contains(need);
            bool mods = ext.Element("mods")?.Elements("li").Any(l => l.Value == "ludeon.rimworld.ideology") == true;
            C(ideologyOnly == mods, Name(e) + (ideologyOnly ? ": only with Ideology, whose faiths it reads" : ": comes without Ideology too"));
            if (R14Math.FaithNeeds.Contains(need) && !ideologyOnly)
            {
                C(texts.Any(x => Tags(x).Contains("faith")) && texts.Any(x => Tags(x).Contains("plain")), Name(e) + ": a line naming the faith with Ideology, and a plain one without it");
                C(texts.Where(x => x.Contains("{BEAST}") || x.Contains("{TALE}")).All(x => Tags(x).Contains("faith")), Name(e) + ": a faith is named only in the lines for Ideology's faiths");
            }
        }
        C(needs.Distinct().Count() == 12 && needs.All(R14Math.IsNeed) && R14Math.Needs.All(needs.Contains), "each reads its own state");
        foreach (var land in new[] { "grassland", "lake", "caves", "cliffs", "crater" })
            C(landCount.TryGetValue(land, out int c) && c >= 2, "the thinly written " + land + " has lines in two events or more");
        C(!Regex.IsMatch(defsText, @"<thought>|ThoughtDef|DilemmaEffect_Thought"), "no mood in any event of the round");
        var byName = evts.ToDictionary(Name);
        C(defsText.Contains("<cooldownGroup>faith_clash</cooldownGroup>") && File.ReadAllText(Path.Combine(root, "Defs", "DilemmaDefs", "Rimfolk_Dilemmas_Faith.xml")).Contains("<cooldownGroup>faith_clash</cooldownGroup>"),
            "the quarrel over faith shares its wait with the council's question when faiths clash");
        C(defsText.Contains("<cooldownGroup>drink_day</cooldownGroup>") && File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round12_EventsGaps.xml")).Contains("<cooldownGroup>drink_day</cooldownGroup>"),
            "the morning after shares its wait with round 12's rule on drink");
        C(byName["Rimfolk_Evt_R14_HarvestHands"].Descendants("seasons").Single().Elements("li").Select(l => l.Value).OrderBy(x => x).SequenceEqual(new[] { "Fall", "PermanentSummer", "Summer" })
          && byName["Rimfolk_Evt_R14_SeedLoan"].Descendants("seasons").Single().Elements("li").Select(l => l.Value).OrderBy(x => x).SequenceEqual(new[] { "PermanentSummer", "Spring", "Summer" }),
            "the harvest in summer and autumn, the seed in spring and summer, and both where summer never ends");
        foreach (var v in new[] { "Rimfolk_Evt_R14_FaithGuest", "Rimfolk_Evt_R14_HarvestHands", "Rimfolk_Evt_R14_SeedLoan", "Rimfolk_Evt_R14_SharedHunt", "Rimfolk_Evt_R14_Woodcutters" })
            C(byName[v].Element("modExtensions").Elements("li").Any(l => Cls(l) == "HappeningSetting" && (string)l.Element("visitor") == "true"), v + ": the visitor at the gate, through the visitor frame");

        // ================= What the answers do: the game's own =================

        C(code.Contains("\"RitualSpot\"") && code.Contains("\"PartySpot\"") && code.Contains("\"Altar_Small\"") && code.Contains("d.isAltar") && code.Contains("GenConstruct.PlaceBlueprintForBuild(def, at"),
            "the place for the rites is the game's ritual spot (a gathering spot without Ideology) or the smallest altar of any mod, a blueprint for the builders");
        C(code.Contains("r.IsPrisonCell") && code.Contains("RoomUtil.IsCommonRoom(r)") && code.Contains("\"ThroneRoom\"") && code.Contains("!r.ContainedBeds.Any()")
          && code.Contains("r.Temperature > 0f") && code.Contains("foreach (var hall in Halls(map))"),
            "the place goes only into a hall (a room the colony eats or relaxes in by what is in it, or its throne room; never a cell, a room with a bed or a freezer), each searched before the next, else open ground");
        C(code.Contains("p.def.plant.IsTree"), "the place in the open never where a tree grows");
        C(code.Contains("timetable.SetAssignment(hour, TimeAssignmentDefOf.Joy)") && code.Contains("TimeAssignmentDefOf.Work") && code.Contains("TimeAssignmentDefOf.Anything"),
            "the hour for prayer is the game's own timetable, only for those who work through it");
        C(code.Contains("FaithPeople.Sway(") && code.Contains("Faiths.Wavering(p)"), "faith moves by the game's own certainty and conversion (Faiths.Sway), a guest's only for the wavering");
        C(code.Contains("role.Assign(p, true)") && code.Contains("YearFour.CanGuide(role, p)") && code.Contains("r.DisabledWorkTypes") && code.Contains("IdeoRole_Leader") && code.Contains("IdeoRole_Moralist"),
            "a role given by the game's own roles, to one who meets its requirements, the work it rules out shown; never the leader or the moral guide (their own frames)");
        C(code.Contains("FaithClash.Quarrel(map)") && code.Contains("TwoFaiths.Settled"), "the quarrel is the game's own memory of a quarrel between two faiths");
        C(code.Contains("\"Hangover\"") && code.Contains("AnswerShifts.Instance.HandOver(ctx.map, ctx.a, ctx.b, work, R14Math.HangoverHandDays"), "the morning after: the game's own hangover, the work handed over and put back");
        C(code.Contains("ColonyCalendar.For(map)") && code.Contains("ToastDrinks.IsToastDrink") && code.Contains("Couriers.Exchange(map, \"silver\"") && code.Contains("teetotalerCanConsume == true"),
            "the feast is the colony's calendar's; the drink bought by courier, or a soft drink of any mod made at the colony's bench");
        C(code.Contains("\"AlcoholTolerance\"") && code.Contains("\"AlcoholAddiction\"") && code.Contains("a.drugs.CurrentPolicy = policy") && code.Contains("MakeNewDrugPolicy()"),
            "going to bed drunk: the game's tolerance read, a drug policy of the game's own set");
        C(code.Contains("SeasonAway.Send(R14Away.AwayKey") && Src("Peoples/Events2/SeasonAway.cs").Contains("[R14Away.AwayKey] = new R14Away()") && code.Contains("PeopleEvents2.MayLeave(p, map)"),
            "hands and hunters really go: a caravan of one on the game's own roads and home again, never the colony's last hands");
        C(code.Contains("Couriers.DeliverTrip(") && code.Contains("trip.due = ") && code.Contains("Couriers.TellWhenThere(") && code.Contains("Couriers.TakeFor(ctx, null, def, R14Math.Loan)"),
            "the seed lent goes out to the visitor now and comes back by their courier, the letter when they set it down");
        C(code.Contains("class DilemmaEffect_R14Fell : DilemmaEffect_Felled") && code.Contains("Belief.NoTreeCutting"), "the woodcutters fell trees by the felling frame, never where felling is held wrong");
        C(code.Contains("GameMeat(") && code.Contains("StartsWith(\"PW_\"") && code.Contains("BiomeAnimals.Of(biome)"), "the hunt's share is the land's own game (read as Rimfolk reads a land's animals), never a Pokémon");

        // ================= Quiet Wonders first, nobody hurt, nothing saved =================

        C(Regex.Matches(code, @"QuietWondersFx\.Scatter\(").Count >= 4 && Regex.Matches(code, @"FleckMaker\.").Count == Regex.Matches(code, @"== 0\)\s*FleckMaker\.").Count,
            "what the round shows is Quiet Wonders' first, the game's own only when it showed nothing");
        C(new[] { "\"QW_BuildDust\"", "\"QW_Glint\"", "\"QW_Seed\"", "\"QW_Dust\"" }.All(code.Contains), "Quiet Wonders' build dust, glints, seed and dust");
        C(!Regex.IsMatch(code, @"TryTakeOrderedJob|jobs\.StartJob|\.Kill\(|TakeDamage|AddHediff|Harm\.(Ail|Injure|Fight|Roll)\("), "nobody is hurt or ordered about by the round's own code");
        C(!Regex.IsMatch(code, @"Scribe_Collections|Scribe_Values|Scribe_References"), "nothing of the round is saved of its own");
        C(!Regex.IsMatch(math, @"using (Verse|RimWorld|UnityEngine)"), "the rules are pure, read by the tests");
        C(!Regex.IsMatch(code, @"Sched\."), "no clock of its own: the storyteller brings them");
        C(Regex.Matches(code, @"CouncilLog\.ErrorOnce\(").Count >= 12, "every effect fails softly, said once");
        C(!Regex.IsMatch(code, @"\bGods?\.|PawnGods|Worship\."), "the gods stay out of the round");

        // ================= The words =================

        var used = Regex.Matches(code, "\"(CC_R14_[A-Za-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        C(used.All(mine.ContainsKey), "every word the code says is written" + (used.All(mine.ContainsKey) ? "" : " (missing: " + string.Join(", ", used.Where(k => !mine.ContainsKey(k)).Take(6)) + ")"));
        foreach (var k in new[] { "CC_R14_AwayThere_harvest", "CC_R14_AwayThere_hunt", "CC_R14_AwayHome_harvest", "CC_R14_AwayHome_hunt" })
            C(mine.ContainsKey(k), k + ": written");
        C(mine.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dash or exclamation mark in the round's words");
        C(mine.Values.All(v => !forbiddenGod.IsMatch(v) && !countdown.IsMatch(v)), "no god and no countdown in the round's words");

        // ================= Wired in =================

        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "R14RitePlace", "R14PrayerHour", "R14Prayers", "R14NameRole", "R14HandWork", "R14BuyDrink", "R14SoftDrink", "R14Away", "R14Loan", "R14Fell", "R14SellLogs" }
            .All(x => playout.Contains("\"DilemmaEffect_" + x + "\"")), "the play-out audit knows the round's effects");
        string skips = File.ReadAllText(Path.Combine(root, "Tools", "playout_skips.txt"));
        C(skips.Contains("Rimfolk_Evt_R14_NightCup [option 0]") && skips.Contains("Rimfolk_Evt_R14_Hangover [option 2]"), "the answers with nothing to walk out to are read and skipped by name");
        return n;
    }
}
