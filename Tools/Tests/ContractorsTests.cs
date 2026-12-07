using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The colony's own people for hire (Source/ColonyCouncil/Services/Lend*.cs; docs/hired-work.md, "The colony's people for
/// hire"): the pay by the asker's age, the skill and the danger; how the work turns out and the picker's word for it; what
/// follows (the share when called home early, the hurt's odds, the keepsake, goodwill and the town's fortune); how often a
/// people asks, by the sliders and the colony's name; who answers an offer; the name kept in words, fading; mending a camp's
/// gear; and the wiring: the defs, every word the code asks for, the spoken lines, the hooks into the services, the season
/// away, the board, the camp doctor and the people's page, and the save.
/// </summary>
public static class ContractorsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "contractors: " + what);
        }

        // ================= The kinds =================

        C(LendMath.All.Length == 9 && LendMath.All.Distinct().Count() == 9, "nine kinds of work");
        C(LendMath.All.Count(LendMath.Here) == 1 && LendMath.Here(LendWork.Mend), "only mending is done on the colony's own map");
        C((int)LendWork.Doctor == 0 && (int)LendWork.Fighters == 7 && (int)LendWork.Mend == 8, "the kinds are saved by number, new ones at the end");
        var skills = new HashSet<string> { "Medicine", "Construction", "Crafting", "Intellectual", "Plants", "Shooting", "Melee" };
        C(LendMath.All.All(k => skills.Contains(LendMath.Skill(k))), "each kind wants one of the game's own skills");
        C(LendMath.OrSkill(LendWork.CaravanGuard) == "Melee" && LendMath.OrSkill(LendWork.Fighters) == "Melee" && LendMath.OrSkill(LendWork.Doctor) == null,
            "guards and fighters may be good with a blade instead");
        C(LendMath.Danger(LendWork.Fighters) == LendDanger.Real && LendMath.Danger(LendWork.CaravanGuard) == LendDanger.Real && LendMath.Danger(LendWork.Doctor) == LendDanger.Some
          && LendMath.Danger(LendWork.Harvest) == LendDanger.Little && LendMath.Danger(LendWork.Mend) == LendDanger.Little, "the danger by the kind of work");
        bool wanted = true, days = true;
        foreach (var k in LendMath.All)
        foreach (float r in new[] { 0f, 0.3f, 0.7f, 0.999f, 1f, float.NaN })
        {
            int w = LendMath.Wanted(k, r), d = LendMath.AskDays(k, r);
            if (w < 1 || w > LendMath.MostSent) wanted = false;
            if (d < 1 || d > 8) days = false;
        }
        C(wanted && LendMath.Wanted(LendWork.Doctor, 0.9f) == 1 && LendMath.Wanted(LendWork.Mend, 0.9f) == 1, "one to three wanted, one doctor, teacher, smith or mender");
        C(days && LendMath.AskDays(LendWork.Mend, 0.5f) == 1 && LendMath.AskDays(LendWork.Builder, 0f) == 5 && LendMath.AskDays(LendWork.Builder, 0.999f) == 8,
            "a day's mending, a week's building, never more than eight days");
        C(LendMath.KeepsHands(6, 3) && !LendMath.KeepsHands(5, 3) && !LendMath.KeepsHands(10, 0), "three able grown hands stay at home, and someone must go");
        C(LendMath.PostDays.SequenceEqual(new[] { 3, 5, 7 }), "the colony offers its people for three, five or seven days");
        C(LendMath.Hoped(0) < LendMath.Hoped(1) && LendMath.Hoped(1) < LendMath.Hoped(3) && LendMath.Hoped(-4) == LendMath.Hoped(0) && LendMath.Hoped(9) == LendMath.Hoped(3),
            "a spacer town hopes for more skill than a tribe");
        C(LendMath.HopedFor(0, 3) == LendMath.Hoped(3) && LendMath.HopedFor(0, 0) == LendMath.Hoped(0) && LendMath.HopedFor(7, 3) == 7,
            "a posting is judged against what the answering people hope for, an ask against its own");

        // ================= The pay =================

        C(LendMath.DayWage(3, 10, LendDanger.Little) > LendMath.DayWage(0, 10, LendDanger.Little), "a richer age pays more");
        C(LendMath.DayWage(1, 15, LendDanger.Little) > LendMath.DayWage(1, 5, LendDanger.Little), "more skill is paid more");
        C(LendMath.DayWage(1, 10, LendDanger.Real) > LendMath.DayWage(1, 10, LendDanger.Some) && LendMath.DayWage(1, 10, LendDanger.Some) > LendMath.DayWage(1, 10, LendDanger.Little),
            "more danger is paid more");
        C(LendMath.DayWage(1, 10, LendDanger.Little) < 10f && LendMath.DayWage(3, 20, LendDanger.Real) < 60f, "a modest wage, never a fortune");
        int price = LendMath.Price(1, new[] { 8, 10 }, LendDanger.Some, 5);
        C(price >= 10 && price % 5 == 0, $"a price in fives, ten at least ({price})");
        C(LendMath.Price(1, new[] { 8, 10, 6 }, LendDanger.Some, 5) > price && LendMath.Price(1, new[] { 8, 10 }, LendDanger.Some, 7) > price, "more hands and more days cost more");
        C(LendMath.Price(1, new int[0], LendDanger.Some, 5) == 0 && LendMath.Price(1, null, LendDanger.Some, 5) == 0 && LendMath.Price(1, new[] { 8 }, LendDanger.Some, 0) == 0,
            "nobody or no days, no price");
        C(LendMath.AskingFactor(LendAsking.Less) < 1f && LendMath.AskingFactor(LendAsking.Fair) == 1f && LendMath.AskingFactor(LendAsking.Dear) > 1f, "less, fair and dear");
        C(LendMath.AskingChance(LendAsking.Less) > LendMath.AskingChance(LendAsking.Fair) && LendMath.AskingChance(LendAsking.Fair) > LendMath.AskingChance(LendAsking.Dear),
            "more answer for less, fewer when dear");
        bool offered = true;
        foreach (float r in new[] { 0f, 0.5f, 1f, float.NaN, -3f, 4f })
        {
            int o = LendMath.Offered(200, r);
            if (o < 175 || o > 225 || o % 5 != 0) offered = false;
        }
        C(offered, "an offer is the asking, a little under or over");
        C(LendMath.GoodsCount(100, 10f) == 11 && LendMath.GoodsCount(100, 0f) == 0 && LendMath.GoodsCount(1, 500f) == 1, "goods worth a little more than the silver");
        C(LendMath.PayFor(2) > 1f && LendMath.PayFor(1) == 1f && LendMath.PayFor(0) < 1f, "good work paid a little more, poor work a quarter less");
        C(LendMath.EarlyShare(0.5f, 5f) == 0f && LendMath.EarlyShare(float.NaN, 5f) == 0f && LendMath.EarlyShare(3f, 0f) == 0f, "called back before the first day, nothing");
        C(Math.Abs(LendMath.EarlyShare(5f, 5f) - 0.75f) < 1e-5f && LendMath.EarlyShare(2f, 5f) < LendMath.EarlyShare(4f, 5f), "called back early: the days served, less for the broken word");

        // ================= How it turns out =================

        int Good(int skill, int hoped)
        {
            int g = 0;
            for (int i = 0; i < 1000; i++)
                if (LendMath.Outcome(skill, hoped, i / 1000f) == 2)
                    g++;
            return g;
        }
        int Poor(int skill, int hoped)
        {
            int p = 0;
            for (int i = 0; i < 1000; i++)
                if (LendMath.Outcome(skill, hoped, i / 1000f) == 0)
                    p++;
            return p;
        }
        C(Good(12, 8) > 500 && Good(12, 8) > Good(8, 8) && Good(8, 8) > Good(4, 8), $"two levels over is good more often than not ({Good(12, 8)}, {Good(10, 8)})");
        C(Poor(4, 8) >= 400 && Poor(4, 8) > Poor(8, 8), $"four under is poor about one time in two ({Poor(4, 8)})");
        C(Good(20, 2) < 1000 && Poor(20, 2) > 0 && Good(0, 10) > 0, "never sure either way");
        bool likelyFits = true;
        for (int s = 0; s <= 20; s++)
        for (int h = 4; h <= 10; h++)
        {
            int l = LendMath.Likely(s, h);
            if (l == 2 && Good(s, h) < 500 || l == 0 && Poor(s, h) < 250) likelyFits = false;
        }
        C(likelyFits, "the picker's word matches the odds the outcome is rolled by");
        C(LendMath.Overall(new[] { 2, 2, 1 }) == 2 && LendMath.Overall(new[] { 2, 0 }) == 1 && LendMath.Overall(new[] { 0, 0, 1 }) == 0 && LendMath.Overall(new int[0]) == 1,
            "the work as a whole, fair when mixed");
        C(LendMath.Xp(5f) > LendMath.Xp(2f) && LendMath.Xp(-1f) == 0f && LendMath.Xp(float.NaN) == 0f, "the skill grows with the days worked");
        C(LendMath.HarmChance(LendDanger.Real, 5f) > LendMath.HarmChance(LendDanger.Some, 5f) && LendMath.HarmChance(LendDanger.Some, 5f) > LendMath.HarmChance(LendDanger.Little, 5f)
          && LendMath.HarmChance(LendDanger.Real, 7f) <= 0.45f && LendMath.HarmChance(LendDanger.Little, 3f) < 0.05f, "a hurt by the danger, at the game's odds, never likely for safe work");
        C(LendMath.KeepsakeChance(2, true) == 0f && LendMath.KeepsakeChance(2, false) > LendMath.KeepsakeChance(1, false) && LendMath.KeepsakeChance(0, false) == 0f,
            "a keepsake after good work, never after a broken word");
        C(LendMath.Goodwill(2, false) > LendMath.Goodwill(1, false) && LendMath.Goodwill(0, false) == 0 && LendMath.Goodwill(2, true) < 0, "goodwill by how it went, less for a broken word");
        C(LendMath.FortuneMove(2, false) > 0f && LendMath.FortuneMove(2, true) == 0f && LendMath.FortuneMove(0, false) == 0f, "good work helps the town");

        // ================= How often a people asks =================

        C(float.IsPositiveInfinity(LendMath.MtbDays(0f, 0f, 1f)) && float.IsPositiveInfinity(LendMath.MtbDays(0f, 1f, 0f)) && LendMath.DailyChance(LendMath.MtbDays(0f, 0f, 1f)) == 0f,
            "the event sliders at nothing: no asks");
        C(Math.Abs(LendMath.MtbDays(0f, 1f, 1f) - LendMath.AskMtbDays) < 1e-4f && LendMath.AskMtbDays >= 10f && LendMath.AskMtbDays <= 20f,
            "about as often as the game's own small quests");
        C(LendMath.MtbDays(10f, 1f, 1f) < LendMath.MtbDays(0f, 1f, 1f) && LendMath.MtbDays(-10f, 1f, 1f) > LendMath.MtbDays(0f, 1f, 1f) && LendMath.MtbDays(0f, 2f, 1f) < LendMath.MtbDays(0f, 1f, 1f),
            "sooner with a good name or more events, later with a poor one");
        float daily = LendMath.DailyChance(14f);
        C(daily > 0.06f && daily < 0.08f && LendMath.DailyChance(float.NaN) == 0f && LendMath.DailyChance(0f) == 0f, $"a day's chance from the days between ({daily:0.000})");
        C(LendMath.KindWeight(1f, LendMath.LeastSkill - 1, 0f) == 0f && LendMath.KindWeight(0f, 15, 0f) == 0f && LendMath.KindWeight(1f, 15, 4f) > LendMath.KindWeight(1f, 8, 0f),
            "asked only for what the colony has a hand for and the people needs; more for a good name");
        C(LendMath.FirstAskDay >= 5 && LendMath.AskGapDays >= 3f && LendMath.MaxRoadDays <= 8f, "not in the first days, not one after the other, not from too far");

        // ================= Who answers an offer =================

        C(LendMath.AnswerChance(-21, 5f, 0f, 1f, LendAsking.Fair) == 0f, "an unfriendly people doesn't answer");
        bool sure = true;
        foreach (int g in new[] { -20, 0, 50, 100 })
        foreach (float t in new[] { 0f, 10f, 40f, float.NaN })
        foreach (float nm in new[] { -6f, 0f, 8f, float.NaN })
        foreach (LendAsking a in Enum.GetValues(typeof(LendAsking)))
        {
            float c = LendMath.AnswerChance(g, t, nm, 2f, a);
            if (c < 0f || c > 0.9f || float.IsNaN(c)) sure = false;
        }
        C(sure, "an answer is never sure");
        C(LendMath.AnswerChance(50, 5f, 0f, 1f, LendAsking.Fair) > LendMath.AnswerChance(50, 35f, 0f, 1f, LendAsking.Fair)
          && LendMath.AnswerChance(50, 5f, 4f, 1f, LendAsking.Fair) > LendMath.AnswerChance(50, 5f, -4f, 1f, LendAsking.Fair)
          && LendMath.AnswerChance(80, 5f, 0f, 1f, LendAsking.Fair) > LendMath.AnswerChance(0, 5f, 0f, 1f, LendAsking.Fair), "nearer, better spoken of and friendlier answer more");

        // ================= The colony's name =================

        C(LendMath.NameAfter(0f, 2, false) > 0f && LendMath.NameAfter(0f, 0, false) < 0f && LendMath.NameAfter(0f, 2, true) < LendMath.NameAfter(0f, 0, false),
            "good work raises the name, poor work lowers it, a broken word more");
        C(LendMath.NameAfter(LendMath.NameHigh, 2, false) == LendMath.NameHigh && LendMath.NameAfter(LendMath.NameLow, 0, true) == LendMath.NameLow, "a name has its bounds");
        C(LendMath.Decay(5f, 30f) < 5f && LendMath.Decay(5f, 30f) >= 0f && LendMath.Decay(-5f, 30f) > -5f && LendMath.Decay(-5f, 30f) <= 0f && LendMath.Decay(0.5f, 60f) == 0f,
            "a name fades toward nothing and never past it");
        C(LendMath.Known(2f, 10f) > 2f && LendMath.Known(2f, 10f) < 6f && LendMath.Known(float.NaN, float.NaN) == 0f, "a people knows its own and a share of what others say");
        C(LendMath.Band(0f) == 0 && LendMath.Band(1f) == 1 && LendMath.Band(5f) == 2 && LendMath.Band(-1f) == -1 && LendMath.Band(-4f) == -2 && LendMath.Band(float.NaN) == 0,
            "four words and silence, never a number");
        C(LendMath.TendCounts > 0f && LendMath.TendCounts < 0.5f, "a camp's hurt tended counts a little toward the name for doctors");

        // ================= Mending =================

        C(LendMath.MendTicks(20) < LendMath.MendTicks(5) && LendMath.MendTicks(40) >= 500 && LendMath.MendTicks(-5) <= 1800, "a better hand mends faster");
        C(LendMath.MendTo(0) >= 0.75f && LendMath.MendTo(20) <= 1f && LendMath.MendTo(20) > LendMath.MendTo(5), "a better hand mends further");
        C(LendMath.MendFee(100f, 0.3f) == 12 && LendMath.MendFee(0f, 0.5f) == 1 && LendMath.MendFee(100f, 2f) == 40, "a fee by the piece's worth and how much was mended");
        C(LendMath.MendBelow > 0.3f && LendMath.MendBelow < 0.9f && LendMath.MendMost >= 3, "only worn pieces, a few at a time");

        // ================= The words =================

        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_LendOut.xml"));
        var words = XDocument.Parse(keyed).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        string src = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Source", "ColonyCouncil", "Services"), "Lend*.cs").Select(File.ReadAllText));
        var asked = Regex.Matches(src, "\"(CC_Lend_[A-Za-z0-9_]*[A-Za-z0-9])\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = asked.Where(k => !words.ContainsKey(k) && !k.EndsWith("_")).ToList();
        C(missing.Count == 0, "every word the code asks for is there: " + string.Join(", ", missing.Take(8)));
        var families = new List<string>();
        foreach (var k in LendMath.All)
        {
            families.Add("CC_Lend_Title_" + k);
            families.Add("CC_Lend_Kinds_" + k);
            families.Add("CC_Lend_Who_" + k);
            families.Add("CC_Lend_Whos_" + k);
            families.Add("CC_Lend_Why_" + k + "_Need");
            if (LendMath.Here(k)) continue;
            families.Add("CC_Lend_There_" + k);
            families.Add("CC_Lend_Cause_" + k);
        }
        foreach (var d in new[] { "Little", "Some", "Real" }) families.AddRange(new[] { "CC_Lend_Danger_" + d, "CC_Lend_Danger_Tip_" + d });
        foreach (var a in new[] { "Less", "Fair", "Dear" }) families.AddRange(new[] { "CC_Lend_Asking_" + a, "CC_Lend_Asking_" + a + "_Line" });
        foreach (var b in new[] { "Poor", "Uneven", "Good", "Fine" })
            families.AddRange(new[] { "CC_Lend_NameWord_" + b, "CC_Lend_Name_" + b, "CC_Lend_Name_Heard_" + b, "CC_Lend_Ask_Name_" + b, "CC_Lend_End_Name_" + b });
        foreach (var o in new[] { "Good", "Fair", "Poor" }) families.AddRange(new[] { "CC_Lend_Say_Home_" + o, "CC_Lend_End_" + o });
        foreach (var h in new[] { "Builder", "Smith", "Hunters", "Harvest", "CaravanGuard", "Fighters" }) families.Add("CC_Lend_Hurt_" + h);
        families.AddRange(new[] { "CC_Lend_Hurt_Ill_Doctor", "CC_Lend_Hurt_Ill_Teacher", "CC_Lend_Likely_0", "CC_Lend_Likely_1", "CC_Lend_Likely_2", "CC_Lend_Ask_Open_Away", "CC_Lend_Ask_Open_Mend" });
        // Sent like any request (Services.Key): the colony's offer of its people in its own words.
        foreach (var s in new[] { "Send_Comms", "Send_Fire", "WordOut", "Withdrawn", "NotSent", "LapsedNobody", "LapsedOffers", "Report_Call" }) families.Add("CC_Lend_" + s);
        var gaps = families.Where(k => !words.ContainsKey(k)).ToList();
        C(gaps.Count == 0, "every kind, danger, asking, word for the name and outcome has its words: " + string.Join(", ", gaps.Take(8)));
        C(new[] { "tribal", "medieval", "industrial", "spacer" }.All(a => words.ContainsKey("CC_Lend_Ask_Open_Away_" + a)), "the ask's letter in each age's own voice");
        C(words["CC_Lend_Ask_Open_Away_medieval"].Contains("bringeth") && words["CC_Lend_Ask_Open_Away_medieval"].Contains("Most dear"), "a medieval people writes in the old voice");
        foreach (var k in words.Keys.Where(k => k.StartsWith("CC_Lend_Say_")))
        {
            string line = words[k].Trim();
            int stop = -1;
            for (int i = 12; i < line.Length; i++)
                if (line[i] == '.' || line[i] == '!' || line[i] == '?')
                {
                    stop = i;
                    break;
                }
            C((stop < 0 || stop == line.Length - 1) && line.Length <= 90 && !line.StartsWith("\""), $"{k} is one short sentence said over a head");
        }
        C(!keyed.Contains("—") && !Regex.IsMatch(keyed, @"\b(colour|honour|favour|neighbour|armour)"), "plain dashes and US spelling");
        C(!Regex.IsMatch(keyed, @"\{[A-Z_]+\} (days|hours) (left|remain)"), "no countdowns in the words");

        // ================= The defs =================

        var defs = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_LendOut.xml")).Root!;
        string Field(string type, string name, string field) =>
            defs.Elements(type).FirstOrDefault(e => e.Element("defName")?.Value == name)?.Element(field)?.Value;
        C(Field("LetterDef", "Rimfolk_LendAskLetter", "letterClass") == "ColonyCouncil.ChoiceLetter_LendAsk", "the ask's letter is a choice letter of its own");
        C(Field("JobDef", "Rimfolk_LendMend", "driverClass") == "ColonyCouncil.JobDriver_LendMend" && Field("WorkGiverDef", "Rimfolk_LendMend", "workType") == "Crafting",
            "mending is the colony's own crafting work");
        C(Field("ThoughtDef", "Rimfolk_MissesLentOut", "workerClass") == "ColonyCouncil.ThoughtWorker_MissesLentOut"
          && defs.Elements("ThoughtDef").Any(e => e.Element("defName")?.Value == "Rimfolk_LendHome" && e.Element("stages")?.Elements("li").Count() == 3),
            "a partner or friend missed; the work remembered good, fair or poor");
        C(Field("RecordDef", "Rimfolk_HiredOutDays", "type") == "Int" && Field("RecordDef", "Rimfolk_CampersTended", "type") == "Int", "the days away and the camp's hurt tended in the records");
        C(src.Contains("\"Rimfolk_LendHome\"") && src.Contains("\"Rimfolk_HiredOutDays\"") && src.Contains("\"Rimfolk_CampersTended\""), "the code names the defs it gives");

        // ================= The wiring =================

        string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { root, "Source", "ColonyCouncil" }.Concat(parts).ToArray()));
        string services = Read("Services", "Services.cs"), book = Read("Services", "ServiceBook.cs");
        C(services.Contains("kind == HiredWork.Lend ? \"CC_Lend_\"") && services.Contains("Lend.Heard(r, o)") && services.Contains("Lend.Offers(r)"),
            "the colony's offer goes out, is answered and heard as any request");
        C(Read("Services", "Messengers.cs").Contains("Lend.Offers(r)"), "a hired messenger carries the colony's offer further");
        C(book.Contains("Scribe_Deep.Look(ref lend, \"lend\")") && book.Contains("\"names\"") && book.Contains("\"lastLendAsk\"") && book.Contains("Lend.Rare(this, now)"),
            "the terms, the names and the last ask are saved; the pass runs with the book");
        C(Read("Peoples", "Events2", "SeasonAway.cs").Contains("[LendAway.AwayKey] = new LendAway()"), "the trip away is the season away's");
        C(Read("Happenings", "Happenings.cs").Contains("v.incident == null && v.kind != SeasonAway.Kind"), "a season away with no incident of its own is kept on load");
        C(Read("Camps", "CampDoctor.cs").Contains("LendNames.Tended(doctor, patient.Faction, paid)"), "the camp doctor's tending counts toward the colony's name");
        C(Read("UI", "Region", "PeoplePage.cs").Contains("LendNames.Lines(f, 2)"), "a people's page says what they say of the colony's work");
        C(Read("Services", "HiredBoard.cs").Contains("LendBoard.Section(") && src.Contains("Inbox.Register(\"lend-needs\""), "the board has its section, This week its rows");
        C(Read("Dilemmas", "AnswerMath.cs").Contains("(\"lend\", ChronicleKind.World, \"ChoiceLetter_LendAsk\")") && src.Contains("Answers.Record(\"lend\""), "the answers are in the history's log");
        C(src.Contains("Tell.Ask(letter, r.home)") && !Regex.IsMatch(src, @"Find\.LetterStack\.ReceiveLetter"), "every letter and question goes through Tell");
        C(src.Contains("LendMath.MtbDays(") && src.Contains("StoryPace") && src.Contains("EventSigns"), "the asks follow the event sliders");
        C(src.Contains("Harm.Roll(") && src.Contains("LendMath.HarmChance("), "a hurt away goes through the harm budget");
        C(src.Contains("QuietWondersFx.Show(") && src.Contains("FleckMaker"), "a piece mended shows on the map, with Quiet Wonders when it is on");
        C(src.Contains("HiredUi.Silver(") && src.Contains("HiredUi.Coin(") && src.Contains("UiKit.Portrait(") && src.Contains("HandsUi.SkillChip(") && src.Contains("HiredUi.People(")
          && src.Contains("DaysBar("), "the looks: silver and goods by their icons, portraits, skill chips, the people's icon and the trip's bar");
        string lend = Read("Services", "Lend.cs");
        C(lend.Contains("t.hoped = LendMath.HopedFor(t.hoped, Peoples.AgeOf(o.people));"), "a posting taken sets the skill hoped for, so good work is not near certain");
        C(lend.Contains("if (Posted(p, except)) return W(\"CC_Lend_Why_Posted\"") && lend.Contains("r != except"),
            "one put forward in a posting can't be sent to an ask, and the posting itself doesn't bar them");
        C(Regex.IsMatch(lend, @"if \(Done\(t\)\) Finish\(c\);\r?\n\s*\}") && !lend.Contains("if (changed && Done(t)) Finish(c);"),
            "the hour closes a contract whose last homecoming broke off");
        string terms = Read("Services", "LendBook.cs");
        foreach (var f in new[] { "work", "danger", "days", "wanted", "hoped", "town", "townName", "tile", "enemy", "campId", "who", "asking", "asked", "went", "fates", "outcomes",
                     "lines", "calledBack", "calledAt", "there", "mended", "outcome", "people", "kind", "score", "jobs", "last" })
            C(terms.Contains("\"" + f + "\""), $"{f} is saved");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
