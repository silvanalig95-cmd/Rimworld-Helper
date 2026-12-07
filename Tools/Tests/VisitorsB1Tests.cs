using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round B1, the visitors' gaps (docs/content-B1-proposals.md, proposals 1 to 4): each people's own ways at the
/// colony (the seven callings without ways given them, the colony's things their ways touch, the kit, the colonist who takes
/// it kindly, talking shop); the colony's animals and strangers (the meetings by temperament, the bad-tempered, the nip in
/// the harm budget, the herd, the remembered); while they wait at the gate (only near their spot, who comes over and on
/// what topic, the child, who keeps away); and armed guests standing when raiders come (who counts as brave, who stands,
/// the chance, the cover, their people's memory). And the code's seams, the words and the saved lists.
/// </summary>
public static class VisitorsB1Tests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the visitors' gaps (B1): " + what);
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { root }.Concat(parts).ToArray()));

        // ---------- 1. Each people's own ways ----------
        var seven = new[] { "salvagers", "linesmen", "drillers", "citizens", "crew", "mechanitors", "vaultfolk" };
        foreach (var c in seven)
        {
            C(IdleHoursMath.All.Any(d => Math.Abs(IdleHoursMath.CallingFactor(d, c) - 1f) > 0.01f), $"{c}: ways of their own in their idle hours");
            C(IdleHoursMath.HasWays(c), $"{c}: their ways touch the colony's things");
        }
        foreach (var c in new[] { "healers", "sextons", "grovekeepers" }) C(IdleHoursMath.HasWays(c), $"{c}: one touch of the colony's things too");
        C(IdleHoursMath.WaysOf("crew", 22) == WaysKind.Sky && IdleHoursMath.WaysOf("crew", 12) == WaysKind.Ship, "the Hollow Fleet's watch the night sky and stand by a shuttle by day");
        C(IdleHoursMath.WaysOf("salvagers", 12) == WaysKind.Mending && IdleHoursMath.WaysOf("salvagers", 2) == WaysKind.None, "the Wheel's people look over worn things by day only");
        C(IdleHoursMath.WaysOf("healers", 12) == WaysKind.Sickbed && IdleHoursMath.WaysOf("sextons", 12) == WaysKind.Graves && IdleHoursMath.WaysOf("grovekeepers", 12) == WaysKind.Tree,
            "the hospitaller at a sickbed, the bell-keeper at the graves, the Mossborn by a big tree");
        C(IdleHoursMath.WaysOf("traders", 12) == WaysKind.None && !IdleHoursMath.HasWays(null), "a calling without such ways, or none, touches nothing");
        C(IdleHoursMath.WornForWays(60, 100) && !IdleHoursMath.WornForWays(80, 100) && !IdleHoursMath.WornForWays(5, 0), "worn means under 70 in 100");
        C(IdleHoursMath.TakenKindly(10, -20) && IdleHoursMath.TakenKindly(0, 30) && !IdleHoursMath.TakenKindly(0, 0) && !IdleHoursMath.TakenKindly(-5, 80),
            "taken kindly when they like the visitor or the visitor's people are on good terms, never when they dislike them");
        C(IdleHoursMath.TalksShop(8, false) && IdleHoursMath.TalksShop(4, true) && !IdleHoursMath.TalksShop(7, false) && !IdleHoursMath.TalksShop(3, true),
            "talking shop takes some years at the skill, or a passion for it");
        C(IdleHoursMath.ShopTalkChance > 0f && IdleHoursMath.ShopTalkChance <= 0.5f, "talking shop now and then, not every time");
        var grown = new IdleFacts { group = IdleGroup.RimfolkVisit, role = IdleRole.Plain, calling = "salvagers", hour = 12, ways = true };
        C(IdleHoursMath.NotFor(IdleDoing.Ways, grown) == null && IdleHoursMath.Weight(IdleDoing.Ways, grown) > 0f, "a grown visitor with the colony's thing near does their ways");
        var child = new IdleFacts { group = IdleGroup.RimfolkVisit, role = IdleRole.Plain, calling = "salvagers", hour = 12, ways = true, child = true };
        C(IdleHoursMath.NotFor(IdleDoing.Ways, child) != null && IdleHoursMath.NotFor(IdleDoing.Kit, child) != null, "not a child");
        var none = new IdleFacts { group = IdleGroup.RimfolkVisit, role = IdleRole.Plain, hour = 12 };
        C(IdleHoursMath.Weight(IdleDoing.Ways, none) == 0f && IdleHoursMath.NotFor(IdleDoing.Kit, none) != null, "no thing near, no ways; no calling, no kit");
        for (int form = 1; form < IdleHoursMath.WaysKinds; form++)
            C(IdleHoursMath.Moment(IdleDoing.Ways, false, false, form) == "ways" + ((WaysKind)form).ToString().ToLowerInvariant(), $"the ways' words by the thing ({(WaysKind)form})");
        string jobs = Read("Source", "ColonyCouncil", "Visitors", "IdleHoursJobs.cs");
        string keyed = Read("Languages", "English", "Keyed", "Rimfolk_VisitorIdle.xml");
        foreach (WaysKind k in Enum.GetValues(typeof(WaysKind)))
            if (k != WaysKind.None) C(keyed.Contains("<CC_Idle_Report_Ways_" + k + ">"), $"the Doing line for the ways at {k}");
        C(keyed.Contains("<CC_Idle_Report_Ways_RockDrill>"), "the Doing line at a drill");
        foreach (var c in PeoplesMath.Callings) C(keyed.Contains("<CC_Idle_Report_Kit_" + c + ">"), $"the kit's Doing line for {c}");
        string ways = Read("Source", "ColonyCouncil", "Visitors", "IdleHoursWays.cs");
        C(ways.Contains("VisitorWaysDefOf.Rimfolk_VisitorLookedIn") && ways.Contains("OutsiderTalk.ComeOver(c, x, \"work\")"), "the one in the sickbed takes it kindly; one of the calling's skill comes over to talk shop");
        C(!Regex.IsMatch(ways, @"HitPoints\s*[+-]?=|\.Destroy\(|TakeDamage"), "nothing is done to the colony's things");
        C(jobs.Contains("QuietWondersFx.Show(map, \"QW_Dust\"") && jobs.Contains("FleckMaker.ThrowDustPuff"), "the rock's dust by Quiet Wonders, the game's own as the fallback");
        var thoughts = XDocument.Load(Path.Combine(root, "Defs", "ThoughtDefs", "Rimfolk_Thoughts_VisitorWays.xml")).Root!.Elements("ThoughtDef").ToList();
        C(thoughts.Count == 2 && thoughts.All(t => float.Parse(t.Descendants("baseMoodEffect").First().Value, System.Globalization.CultureInfo.InvariantCulture) is > 0f and <= 3f
                                                && t.Element("durationDays")?.Value == "1"), "a short good thought, small");

        // ---------- 2. The colony's animals and strangers ----------
        int Count(Temper? t, AnimalMeeting m) => Enumerable.Range(0, 1000).Count(i => StrangerAnimalsMath.MeetingOf(t, false, false, i / 1000f) == m);
        C(Count(Temper.Brave, AnimalMeeting.Growl) > Count(Temper.Gentle, AnimalMeeting.Growl) && Count(Temper.Curious, AnimalMeeting.Play) > Count(Temper.Lazy, AnimalMeeting.Play),
            "the brave growl more, the curious play more");
        C(Count(Temper.Timid, AnimalMeeting.Sniff) > 800 && Count(null, AnimalMeeting.Sniff) > 500, "the timid and those of no temperament mostly sniff");
        C(Enumerable.Range(0, 100).Count(i => StrangerAnimalsMath.MeetingOf(null, true, true, i / 100f) == AnimalMeeting.Play)
          > Enumerable.Range(0, 100).Count(i => StrangerAnimalsMath.MeetingOf(null, false, false, i / 100f) == AnimalMeeting.Play), "two of a family, or a young one, play more");
        C(StrangerAnimalsMath.BadTempered(Temper.Brave, false) && StrangerAnimalsMath.BadTempered(Temper.Proud, false) && StrangerAnimalsMath.BadTempered(Temper.Gentle, true)
          && !StrangerAnimalsMath.BadTempered(Temper.Gentle, false) && !StrangerAnimalsMath.BadTempered(null, false), "only the brave, the proud and the hunters are bad-tempered");
        C(StrangerAnimalsMath.ScuffleChance < 0.15f && StrangerAnimalsMath.NipBase <= 0.1f, "a scuffle and a nip stay rare");
        C(StrangerAnimalsMath.PetsHerd("herders") && StrangerAnimalsMath.PetsHerd("tamers") && !StrangerAnimalsMath.PetsHerd("traders"), "herders and tamers pet the herd");
        C(StrangerAnimalsMath.Remembers(0, 10 * 60000, 60000) && !StrangerAnimalsMath.Remembers(0, 121 * 60000, 60000) && StrangerAnimalsMath.Remembers(500, 100, 60000),
            "a visitor remembered for 120 days");
        C(HarmKinds.StrangerNip.system == "strangerAnimals" && !HarmKinds.StrangerNip.founding && HarmKinds.StrangerNip.weight < 0.02f, "the nip is a kind of the shared harm budget");
        string harm = Read("Source", "ColonyCouncil", "Harm", "Harm.cs");
        C(harm.Contains("case \"strangerAnimals\": return StrangerAnimals.On;"), "the nip's system is on with the animals' temperaments");
        string sa = Read("Source", "ColonyCouncil", "Animals", "StrangerAnimals.cs");
        C(sa.Contains("Harm.Roll(x, HarmKinds.StrangerNip, StrangerAnimalsMath.NipBase)") && sa.Contains("Harm.Injure(x, HurtKind.Bite"), "a nip only by the harm budget's roll, the game's own wound");
        C(sa.Contains("Notify.Message(\"CC_Stranger_Nip\"") && sa.Contains("FactionMemory.Note(x.Faction, \"nipped\""), "a nip shown with a message, their people note it");
        C(Regex.IsMatch(sa, @"if \(CallOff\(a, at, person\)\) return true;\s*if \(person\) Nip\(a, at\);"), "a nip only when nobody called it off");
        C(sa.Contains("Notify.Message(\"CC_Stranger_Scuffle\"") && sa.Contains("Rand.Chance(StrangerAnimalsMath.ScuffleChance)"), "a scuffle is rare and shown");
        C(Read("Source", "ColonyCouncil", "Animals", "AnimalLife.cs").Contains("Safe(\"animals: strangers\", StrangerAnimals.Hourly);"), "once an hour, with the animals' life");
        C(Read("Source", "ColonyCouncil", "Visitors", "IdleHoursJobs.cs").Contains("StrangerAnimals.Petted(Other, pawn)"), "a petted animal remembers the visitor");
        string memory = Read("Source", "ColonyCouncil", "World", "FactionMemory.cs");
        string stranger = Read("Languages", "English", "Keyed", "Rimfolk_StrangerAnimals.xml");
        C(memory.Contains("[\"nipped\"] = K(DeedSide.Wrong, 2,") && stranger.Contains("<CC_Memory_Deed_nipped>") && stranger.Contains("<CC_Memory_Deed_nipped_Name>")
          && stranger.Contains("<CC_Memory_Deed_nipped_Many>"), "\"nipped\": a small wrong, with its words");
        foreach (Match m in Regex.Matches(sa, "\"(CC_Stranger_\\w+)\""))
            C(stranger.Contains("<" + m.Groups[1].Value + ">"), $"{m.Groups[1].Value}: the words are there");

        // ---------- 3. While they wait at the gate ----------
        C(IdleHoursMath.Reach(IdleGroup.Answer, IdleRole.Plain) == IdleHoursMath.AnswerReach && IdleHoursMath.AnswerReach <= 8f, "held for the answer: within about 8 cells of their spot");
        C(IdleHoursMath.ForAnswer(IdleDoing.Kit) && IdleHoursMath.ForAnswer(IdleDoing.Ways) && !IdleHoursMath.ForAnswer(IdleDoing.Walk) && !IdleHoursMath.ForAnswer(IdleDoing.Fish),
            "something of their calling near their spot, never off round the colony");
        var answer = new IdleFacts { group = IdleGroup.Answer, role = IdleRole.Plain, calling = "scholars", hour = 12 };
        C(IdleHoursMath.NotFor(IdleDoing.Walk, answer) != null && IdleHoursMath.NotFor(IdleDoing.Kit, answer) == null, "the rule holds in what they may do");
        C(VisitorGateMath.TopicOf(new[] { "gods" }) == "faith" && VisitorGateMath.TopicOf(new[] { "hunger" }) == "food" && VisitorGateMath.TopicOf(new[] { "beasts" }) == "hardship"
          && VisitorGateMath.TopicOf(new[] { "strange", "war" }) == "war" && VisitorGateMath.TopicOf(null) == "lately", "the topic by the event's subjects, else what has been going on");
        var topics = Directory.GetFiles(Path.Combine(root, "Defs", "OutsiderTalkDefs"), "*.xml").SelectMany(f => XDocument.Load(f).Descendants("topic").Select(t => t.Value.Trim())).ToHashSet();
        foreach (var t in VisitorGateMath.Topics) C(topics.Contains(t), $"the outsiders' talk has pieces on {t}");
        C(VisitorGateMath.KeepsAway(true, 10) && VisitorGateMath.KeepsAway(false, -1) && !VisitorGateMath.KeepsAway(false, 0), "the shy and those who dislike them keep away");
        C(VisitorGateMath.Waited(-1, 100, 2500) && !VisitorGateMath.Waited(1000, 1000 + 2500 * 3, 2500) && VisitorGateMath.Waited(1000, 1000 + 2500 * 4, 2500)
          && VisitorGateMath.Waited(5000, 100, 2500), "one comes over at most once in four hours");
        string gate = Read("Source", "ColonyCouncil", "Visitors", "VisitorGate.cs");
        string trade = Read("Source", "ColonyCouncil", "Visitors", "VisitorTradeGuests.cs");
        C(trade.Contains("internal static bool HeldOnlyByLetter(Pawn p, out DilemmaContext ctx)") && gate.Contains("VisitorTrade.HeldOnlyByLetter(x, out var ctx)"),
            "only a visitor held by nothing but the colony's open letter");
        C(gate.Contains("OutsiderTalk.ComeOver(pick.c, x, topic)") && gate.Contains("IdleHours.Say(x, \"answerchild\", child)"), "a grown-up comes to talk on the topic; a child watches and is spoken to");
        C(Read("Source", "ColonyCouncil", "Camps", "NpcMind.cs").Contains("VisitorGate.Hour(now);") && Read("Source", "ColonyCouncil", "PaceVisit.cs").Contains("VisitorGate.Report(pawn) ?? base.GetReport(pawn)"),
            "once an hour; the Doing line says they wait for the colony's answer");

        // ---------- 4. Armed guests stand ----------
        C(GuestStandMath.FightingCalling("mercenaries") && GuestStandMath.FightingCalling("crew") && !GuestStandMath.FightingCalling("scholars") && !GuestStandMath.FightingCalling(null),
            "the peoples who live by fighting");
        C(GuestStandMath.Brave(true, false, false) && GuestStandMath.Brave(false, true, false) && GuestStandMath.Brave(false, false, true) && !GuestStandMath.Brave(false, false, false),
            "brave by nature, by their people's way of life, or a caravan's guard");
        C(GuestStandMath.Stands(true, true, false, false, false) && !GuestStandMath.Stands(true, false, false, false, false) && !GuestStandMath.Stands(true, true, true, false, false)
          && !GuestStandMath.Stands(false, true, false, false, false) && !GuestStandMath.Stands(true, true, false, true, false) && GuestStandMath.Stands(true, true, false, true, true),
            "the grown and armed who are no cowards stand; in a caravan only its guards");
        C(GuestStandMath.KeptStanding(true, false, false) && GuestStandMath.KeptStanding(false, true, true) && !GuestStandMath.KeptStanding(false, true, false)
          && !GuestStandMath.KeptStanding(false, false, true), "a downed stander, out of their group by the game's rule, is still followed; one up and gone is not");
        C(GuestStandMath.Fallen(true, false) && GuestStandMath.Fallen(false, true) && !GuestStandMath.Fallen(false, false), "the dead and the downed count as fallen when it is over");
        C(Math.Abs(NpcGiveTakeMath.BraveChance(3, 0, 3, 4, 0f, 0) - 0.7f) < 0.001f && Math.Abs(NpcGiveTakeMath.BraveChance(1, 0, 1, 3, 0f, 0) - 0.35f) < 0.001f
          && NpcGiveTakeMath.BraveChance(0, 0, 3, 3, 0f, 0) == 0f && NpcGiveTakeMath.BraveChance(2, 2, 2, 4, 0f, 0) == 0f && NpcGiveTakeMath.BraveChance(2, 0, 2, 4, 50f, 0) == 0f,
            "the camps' own rule: a caravan's armed guards 70%, one brave 35%, none, half cowards or a sour stay never");
        string stand = Read("Source", "ColonyCouncil", "Visitors", "GuestStand.cs");
        C(stand.Contains("bool loaded = Fresh();") && stand.Contains("if (loaded) Resume(map);") && stand.Contains("private static void Resume(Map map)"),
            "after a load, those who stood are taken up again even if the raid ended meanwhile, so they stand down");
        C(stand.Contains("t == typeof(LordJob_VisitColony) || t == typeof(LordJob_VisitOnErrand)") && stand.Contains("t == typeof(LordJob_TradeWithColony)"),
            "the game's visitors, the peoples' event visitors and trade caravans; never Hospitality's guests or Rimfolk's own visits");
        C(stand.Contains("p.Faction.HostileTo(f)") && stand.Contains("CampHarm.RealThreatOn(map, lord.faction)"), "only against raiders who are their enemies too");
        C(!Regex.IsMatch(stand, @"lord\.RemovePawn|AddPawn|MakeNewLord"), "they stay in their own group: the caravan leaves with its goods, the visit goes on");
        C(stand.Contains("FactionMemory.Note(s.faction, \"aid\"") && stand.Contains("FactionMemory.Note(x.faction, \"mourned\"") && stand.Contains("Outsiders.Remember(c, x,"),
            "their people note the aid; a colonist who fought beside them a pair in the book; a fallen guest buried is mourned");
        C(Read("Source", "ColonyCouncil", "Social", "Talk", "TalkTracker.cs").Contains("GuestStand.Look();"), "every 250 ticks of a fight at home");
        C(stand.Contains("NpcGiveTake.Say(hero, \"brave\", 1f)") && stand.Contains("Notify.Message(\"CC_GuestStand_Stand\""), "one spoken line and a message naming who stood");

        // ---------- The words, the jobs, the saved lists ----------
        var pools = new[] { Path.Combine("Defs", "FlavorPoolDefs", "Rimfolk_Pool_StrangerAnimals.xml"), Path.Combine("Defs", "FlavorPoolDefs", "Rimfolk_Pool_VisitorIdle.xml") };
        foreach (var p in pools)
            foreach (var li in XDocument.Load(Path.Combine(root, p)).Descendants("li").Select(x => x.Value))
            {
                string text = Regex.Replace(li, @"^\[[^\]]*\]\s*", "");
                C(!text.Contains("!") && !text.Contains("—") && Regex.Matches(text.TrimEnd('.', '?'), @"[.?]\s").Count == 0, $"one plain sentence: \"{text}\"");
            }
        foreach (var m in new[] { "calloff", "calloffbeast", "barked", "nipped", "knowsyou" })
            C(Regex.Matches(Read(pools[0]), @"<li>\[" + m + @"[\],]").Count >= 2, $"words for {m}");
        C(Regex.Matches(Read(pools[1]), @"<li>\[answerchild[\],]").Count >= 2, "words for a child come to watch");
        var jobDefs = Directory.GetFiles(Path.Combine(root, "Defs", "Misc"), "*.xml").SelectMany(f => XDocument.Load(f).Descendants("JobDef")).Select(j => j.Element("defName")?.Value).ToHashSet();
        foreach (var j in new[] { "Rimfolk_IdleWays", "Rimfolk_IdleKit", "Rimfolk_ChildWatchVisitor", "Rimfolk_GuestCover", "Rimfolk_AnimalBark", "Rimfolk_AnimalGrowl", "Rimfolk_AnimalSniff" })
            C(jobDefs.Contains(j), $"{j} exists");
        string save = Read("Tools", "save_estimate.py");
        C(save.Contains("\"Animals/AnimalBook.cs:visitorFriends\"") && save.Contains("\"Visitors/VisitorTracker.cs:fallen\""), "the two new saved lists are modelled");
        C(StrangerAnimalsMath.MaxFriends <= 60 && GuestStandMath.MaxFallen <= 6, "both kept small");
        return n;
    }
}
