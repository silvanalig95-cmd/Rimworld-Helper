using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Groups meeting each other on the colony's land, NPC mind 5 (Source/ColonyCouncil/Camps/NpcMeetMath.cs, NpcMeet.cs,
/// NpcMeetTheft.cs, NpcMeetWar.cs, NpcMeetJobs.cs): how often two groups do something together and what (the good kinds by
/// the "good events" setting, the bad by "bad events"), what a bargain costs, a theft and the colony's judgement, a
/// standoff between peoples at war (talked down, backing down, a fight), a warring people's camp let come now and then,
/// what it does to the peoples' goodwill, and the code's seams: the hour's pass, the saved book, the words, the jobs.
/// </summary>
public static class NpcMeetTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "NPC mind 5: " + what);
        }

        MeetFacts F() => new MeetFacts { goodwill = 20, mood = 0.6f, hostFire = true, hostCamp = true, hostGoods = true, trade = true, animals = true, evening = false };
        MeetFacts With(Func<MeetFacts, MeetFacts> set) => set(F());
        float Wt(MeetKind k, MeetFacts f, float good = 1f, float bad = 1f) => NpcMeetMath.Weight(k, f, good, bad);

        // ---------------- What two groups do together ----------------
        var plain = F();
        C(NpcMeetMath.PeaceKinds.All(k => k != MeetKind.Standoff && k != MeetKind.None), "peoples at peace share calls, bargains, evenings, words, grazing and thefts; never a standoff");
        C(Wt(MeetKind.Call, plain) > 0f && Wt(MeetKind.Trade, plain) > 0f && Wt(MeetKind.Quarrel, plain) > 0f && Wt(MeetKind.Grazing, plain) > 0f && Wt(MeetKind.Theft, plain) > 0f,
            "by day, each kind with what it needs can come");
        C(Wt(MeetKind.Evening, plain) == 0f && Wt(MeetKind.Evening, With(f => { f.evening = true; return f; })) > 0f, "an evening at another's fire only in the evening");
        C(Wt(MeetKind.Evening, With(f => { f.evening = true; f.hostFire = false; return f; })) == 0f, "and only at a fire");
        C(Wt(MeetKind.Evening, With(f => { f.evening = true; f.goodwill = -10; return f; })) == 0f, "never between peoples ill disposed to each other");
        C(Wt(MeetKind.Evening, With(f => { f.evening = true; f.mood = 0.2f; return f; })) == 0f, "never by a group in a sour mood");
        C(Wt(MeetKind.Trade, With(f => { f.trade = false; return f; })) == 0f, "a bargain only with a trader there and silver to buy with");
        C(Wt(MeetKind.Grazing, With(f => { f.animals = false; return f; })) == 0f, "a grazing quarrel only with animals that graze");
        C(Wt(MeetKind.Theft, With(f => { f.hostCamp = false; return f; })) == 0f && Wt(MeetKind.Theft, With(f => { f.hostGoods = false; return f; })) == 0f,
            "a theft only at a camp with its goods about");
        C(Wt(MeetKind.Theft, With(f => { f.theftDone = true; return f; })) == 0f, "one theft between two groups a stay");
        C(Wt(MeetKind.Theft, With(f => { f.samePeople = true; return f; })) == 0f, "no theft laid among one people's own groups");
        C(NpcMeetMath.PeaceKinds.All(k => Wt(k, With(f => { f.night = true; return f; })) == 0f), "nothing new at night");
        C(NpcMeetMath.PeaceKinds.All(k => Wt(k, With(f => { f.atWar = true; return f; })) == 0f), "peoples at war share nothing but their standoff");
        C(NpcMeetMath.Night(23) && NpcMeetMath.Night(3) && !NpcMeetMath.Night(6) && !NpcMeetMath.Night(21), "the night is from 22 to 6");
        C(NpcMeetMath.Evening(18) && !NpcMeetMath.Evening(16) && !NpcMeetMath.Evening(21), "the evening is from 17 to 21");

        // The settings: good kinds by "good events", bad by "bad events".
        C(NpcMeetMath.PeaceKinds.Where(NpcMeetMath.Good).All(k => Wt(k, F(), 2f, 1f) > Wt(k, F(), 1f, 1f) || Wt(k, F()) == 0f), "more good events: more calls, bargains and evenings");
        C(NpcMeetMath.PeaceKinds.Where(k => !NpcMeetMath.Good(k)).All(k => Wt(k, F(), 1f, 2f) > Wt(k, F(), 1f, 1f)), "more bad events: more words, grazing and thefts");
        C(NpcMeetMath.PeaceKinds.Where(k => !NpcMeetMath.Good(k)).All(k => Wt(k, F(), 1f, 0f) == 0f), "no bad events: none of the bad kinds");
        C(NpcMeetMath.PeaceKinds.Where(NpcMeetMath.Good).All(k => Wt(k, F(), 0f, 1f) == 0f), "no good events: none of the good kinds");
        C(Wt(MeetKind.Call, With(f => { f.goodwill = 80; return f; })) > Wt(MeetKind.Call, With(f => { f.goodwill = -40; return f; })), "warmer peoples call on each other more");
        C(Wt(MeetKind.Call, With(f => { f.samePeople = true; f.goodwill = -50; return f; })) == Wt(MeetKind.Call, With(f => { f.goodwill = 100; return f; })),
            "two groups of one people are as warm as it gets");
        C(Wt(MeetKind.Quarrel, With(f => { f.abrasive = 1f; return f; })) > Wt(MeetKind.Quarrel, plain), "the abrasive quarrel more");
        C(Wt(MeetKind.Quarrel, With(f => { f.mood = 0.2f; return f; })) > Wt(MeetKind.Quarrel, plain) && Wt(MeetKind.Quarrel, With(f => { f.goodwill = -20; return f; })) > Wt(MeetKind.Quarrel, plain),
            "a sour mood and bad blood make words likelier");
        C(Wt(MeetKind.Theft, With(f => { f.greedy = 1f; return f; })) > Wt(MeetKind.Theft, plain), "the greedy steal more");
        float total = NpcMeetMath.TotalWeight(plain, 1f, 1f);
        C(Math.Abs(total - NpcMeetMath.PeaceKinds.Sum(k => Wt(k, plain))) < 1e-4f, "the total is the kinds' weights");
        C(NpcMeetMath.HourChance(100f) <= NpcMeetMath.PairChance * NpcMeetMath.MaxWeight + 1e-5f && NpcMeetMath.HourChance(0f) == 0f, "the hour's chance is capped, none with nothing to weigh");
        var picked = new HashSet<MeetKind>();
        for (int i = 0; i < 200; i++) picked.Add(NpcMeetMath.Pick(plain, 1f, 1f, i / 200f));
        C(picked.SetEquals(new[] { MeetKind.Call, MeetKind.Trade, MeetKind.Quarrel, MeetKind.Grazing, MeetKind.Theft }), "each kind that can come is picked over the rolls");
        C(NpcMeetMath.Pick(With(f => { f.night = true; return f; }), 1f, 1f, 0.5f) == MeetKind.None, "nothing picked when nothing can come");
        // A day of two settled groups: about one or two moments, never one every hour.
        float perHour = NpcMeetMath.HourChance(total);
        C(perHour > 0.05f && perHour <= 0.151f, $"two settled groups do something together now and then ({perHour:0.00} an hour, then {NpcMeetMath.PairGapHours} hours apart)");
        C(NpcMeetMath.PairGapHours >= 4 && NpcMeetMath.MapGapHours >= 1 && NpcMeetMath.SettleHours >= 1, "gaps between moments, and the first hours their own");

        // ---------------- A bargain ----------------
        C(NpcMeetMath.CountFor(10f, 50, 100) == 10 && NpcMeetMath.CountFor(10f, 5, 100) == 5, "as many as the silver pays for, no more than there are");
        C(NpcMeetMath.CountFor(200f, 3, 100) == 0 && NpcMeetMath.CountFor(5f, 0, 100) == 0 && NpcMeetMath.CountFor(5f, 10, 0) == 0, "none when they can't afford one");
        C(NpcMeetMath.CountFor(1f, 1000, 1000) == NpcMeetMath.MostSpent, "never more than the most one bargain spends");
        C(NpcMeetMath.Price(2.5f, 3) == 8 && NpcMeetMath.Price(0.1f, 1) == 1, "the price is the worth, rounded up, at least one silver");

        // ---------------- A sickness, news ----------------
        C(NpcMeetMath.CatchChance(false) > NpcMeetMath.CatchChance(true) && NpcMeetMath.CatchChance(false) <= 0.3f, "an everyday sickness passes more often than a serious one, never often");
        C(NpcMeetMath.NewsFresh(0, 60000 * 2) && !NpcMeetMath.NewsFresh(0, 60000 * NpcMeetMath.NewsDays), "news is kept a few days");

        // ---------------- A theft ----------------
        int trueOnes = Enumerable.Range(0, 100).Count(NpcMeetMath.TheftTrue);
        C(trueOnes == 70, "seven times in ten the caller really took it");
        C(Enumerable.Range(0, 100).All(r => NpcMeetMath.NoticeHours(r) >= 2 && NpcMeetMath.NoticeHours(r) <= 5), "the camp misses it some hours later");
        var (acc1, accd1, bt1) = NpcMeetMath.Judged(TheftJudgement.Accuser, true);
        var (acc2, accd2, bt2) = NpcMeetMath.Judged(TheftJudgement.Accuser, false);
        var (acc3, accd3, bt3) = NpcMeetMath.Judged(TheftJudgement.Accused, true);
        var (acc4, accd4, bt4) = NpcMeetMath.Judged(TheftJudgement.Accused, false);
        var (acc5, accd5, bt5) = NpcMeetMath.Judged(TheftJudgement.Out, true);
        C(acc1 > 0 && accd4 > 0, "siding with whoever was right is thanked");
        C(accd2 < 0 && acc3 < 0, "siding wrongly is resented");
        C(accd2 < accd1 && acc3 < acc2, "the wrongly accused resent it more than a thief caught");
        C(bt5 < 0 && acc5 <= 0 && accd5 == 0, "staying out leaves the two sourer with each other");
        C(bt1 < 0 && bt3 < bt1, "a theft sours the two peoples, more when the thief gets away with it");
        C(NpcMeetMath.Judged(TheftJudgement.None, true) == (0, 0, 0), "no judgement, no change");
        C(NpcMeetMath.GoesBack(TheftJudgement.Accuser, true) && !NpcMeetMath.GoesBack(TheftJudgement.Accused, true) && !NpcMeetMath.GoesBack(TheftJudgement.Out, true),
            "the thief gives it back only when the colony sides with the camp");
        C(new[] { TheftJudgement.Accuser, TheftJudgement.Accused, TheftJudgement.Out }.All(j => NpcMeetMath.GoesBack(j, false)), "one of the camp's own who had it turns it up whatever was said");

        // ---------------- A standoff between peoples at war ----------------
        C(NpcMeetMath.StandoffChance(0f) == 0f && NpcMeetMath.StandoffChance(2f) > NpcMeetMath.StandoffChance(1f) && NpcMeetMath.StandoffChance(5f) <= 0.9f,
            "a standoff by the bad events setting, none with it off");
        C(Enumerable.Range(0, 30).All(r => NpcMeetMath.FaceHours(r) >= 2 && NpcMeetMath.FaceHours(r) <= 4), "it holds two to four hours before it breaks");
        C(NpcMeetMath.Strength(true, true, 10, 1f) > NpcMeetMath.Strength(true, false, 10, 1f) && NpcMeetMath.Strength(true, false, 10, 1f) > NpcMeetMath.Strength(false, false, 10, 1f),
            "a gun or bow counts more than a blade, a blade more than bare hands");
        C(NpcMeetMath.Strength(true, true, 20, 1f) > NpcMeetMath.Strength(true, true, 0, 1f) && NpcMeetMath.Strength(true, true, 10, 0.5f) < NpcMeetMath.Strength(true, true, 10, 1f),
            "skill and health count");
        C(NpcMeetMath.BackDownChance(1f, 3f, 0f) > NpcMeetMath.BackDownChance(1f, 1.1f, 0f), "the much weaker back down more often");
        C(NpcMeetMath.BackDownChance(1f, 3f, 1f) < NpcMeetMath.BackDownChance(1f, 3f, 0f), "the abrasive back down less");
        C(NpcMeetMath.BackDownChance(0f, 3f, 1f) == 1f && NpcMeetMath.BackDownChance(1f, 0f, 0f) == 0f, "with nobody able to fight they go; against nobody they stay");
        C(NpcMeetMath.BackDownChance(1f, 1f, 0f) > 0f && NpcMeetMath.BackDownChance(1f, 1f, 0f) < 0.5f, "evenly matched: a fight is likelier");
        C(NpcMeetMath.CalmChance(15, 50, 50, 0f) > NpcMeetMath.CalmChance(2, 50, 50, 0f), "a better talker calms them more often");
        C(NpcMeetMath.CalmChance(8, 60, 60, 0f) > NpcMeetMath.CalmChance(8, -60, -60, 0f), "peoples who like the colony listen more");
        C(NpcMeetMath.CalmChance(8, 0, 0, 1f) < NpcMeetMath.CalmChance(8, 0, 0, 0f), "the abrasive listen less");
        C(NpcMeetMath.CalmChance(20, 100, 100, 0f) <= 0.95f && NpcMeetMath.CalmChance(0, -100, -100, 1f) >= 0.05f, "never sure either way");
        C(NpcMeetMath.CalmChance(8, 20, 20, 0.2f) > 0.4f && NpcMeetMath.CalmChance(8, 20, 20, 0.2f) < 0.8f, "an ordinary talker with ordinary goodwill: a fair chance");
        C(NpcMeetMath.LeastApart >= 20 && NpcMeetMath.LineGap * 2 < NpcMeetMath.LeastApart, "the two lines stand apart, each short of the other's fire");
        C(NpcMeetMath.MostFighters >= 3 && NpcMeetMath.MostFighters <= 8 && NpcMeetMath.ClashHours >= 2, "a handful to a side, and a fight that ends");
        C(NpcMeetMath.FreshBlow(10000, 10500, -99999) && !NpcMeetMath.FreshBlow(7000, 10000, -99999), "a blow within the hour starts a fight of their own, an older one not");
        C(!NpcMeetMath.FreshBlow(9900, 10000, 10000) && !NpcMeetMath.FreshBlow(10000, 10000, 10000) && NpcMeetMath.FreshBlow(10100, 10500, 10000),
            "the blows of a fight just drawn or won never start the next one; a blow struck after it does");
        C(NpcMeetMath.FightersOut(3, 2) == 3 && NpcMeetMath.FightersOut(3, 0) == 2 && NpcMeetMath.FightersOut(1, 0) == 0 && NpcMeetMath.FightersOut(0, 0) == 0
          && NpcMeetMath.FightersOut(6, 1) == 6, "a group of fighters only keeps one at home: never left with nobody and ended under them");
        C(NpcMeetMath.CalmRelation > 0 && NpcMeetMath.ClashRelation < NpcMeetMath.BackDownRelation && NpcMeetMath.BackDownRelation < 0 && NpcMeetMath.CalmGoodwill > 0,
            "talked down they are less bitter and thankful to the colony; a fight more bitter than backing down");
        C(NpcMeetMath.Relation(MeetKind.Evening) > NpcMeetMath.Relation(MeetKind.Call) && NpcMeetMath.Relation(MeetKind.Call) > 0 && NpcMeetMath.Relation(MeetKind.Trade) > 0
          && NpcMeetMath.Relation(MeetKind.Quarrel) < 0 && NpcMeetMath.Relation(MeetKind.Grazing) < 0, "good times warm the two peoples, an evening most; words cool them");

        // ---------------- A warring people's camp beside another ----------------
        C(CampCrowdMath.MayCampBeside(false, 0.99f, 1f), "a people at peace with those camped here always may come");
        C(CampCrowdMath.MayCampBeside(true, 0.1f, 1f) && !CampCrowdMath.MayCampBeside(true, 0.5f, 1f), "a people at war only on a day's roll");
        C(!CampCrowdMath.MayCampBeside(true, 0f, 0f), "with bad events off, never");
        C(CampCrowdMath.MayCampBeside(true, 0.5f, 2f) && !CampCrowdMath.MayCampBeside(true, 0.7f, 2f), "more bad events, more often");
        C(!CampCrowdMath.MayShare(true, false), "every other arrival still keeps peoples at war apart");
        C(Math.Abs(NpcMeetMath.Roll01(5, 10, 3) - NpcMeetMath.Roll01(5, 10, 3)) < 1e-6f && NpcMeetMath.Roll01(5, 10, 3) >= 0f && NpcMeetMath.Roll01(5, 10, 3) < 1f,
            "the day's roll is the same all day");
        var rolls = Enumerable.Range(0, 400).Select(d => NpcMeetMath.Roll01(7, d, 1)).ToList();
        C(rolls.Count(r => r < CampCrowdMath.WarShareChance) > 60 && rolls.Count(r => r < CampCrowdMath.WarShareChance) < 180, "about three days in ten at the usual setting");

        // ---------------- A camp's going ----------------
        C(CampPackMath.Orderly("backedDown") && CampPackMath.PackHours("backedDown") == 1 && !CampPackMath.WaitsForMorning("backedDown"),
            "backing down from a standoff: an hour's packing, by night too");
        C(CampPackMath.HasteOf("clashLost", true, false) == CampHaste.Haste && CampPackMath.PackHours("clashLost", CampHaste.Haste) == 1, "beaten in a fight: an hour in haste, their goods with them");

        // ---------------- The code's seams ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string R(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string meet = R("Camps/NpcMeet.cs"), theft = R("Camps/NpcMeetTheft.cs"), war = R("Camps/NpcMeetWar.cs"), jobs = R("Camps/NpcMeetJobs.cs");
        string all = meet + theft + war + jobs;
        string mind = R("Camps/NpcMind.cs");
        C(mind.Contains("NpcMeet.Hour(now)") && !Regex.IsMatch(all, @"Sched\.Rare\w+"), "the hour is NpcMind's own: no slot of its own");
        C(Regex.Matches(R("Camps/CampTracker.cs"), @"CampCrowds\.MayCampBeside\(").Count == 2 && Regex.IsMatch(R("Camps/CampTracker.cs"), @"StartKind[\s\S]*CampCrowds\.AtPeaceHere\(map, f\)"),
            "only the camps' own choice of people lets a warring people come; a forced camp and every other arrival keep apart");
        C(R("Camps/CampCrowds.cs").Contains("EventSigns.Bad") && all.Contains("EventSigns.Good") && all.Contains("EventSigns.Bad"), "the good and bad events settings weigh in");
        C(!Regex.IsMatch(all, @"TakeDamage|\.Kill\("), "no harm dealt by hand: fights are the game's own");
        C(all.Contains("InteractionDefOf.Insult") && all.Contains("MentalStateDefOf.SocialFighting"), "words come to blows only at the game's own chance for an insult, and are told");
        C(all.Contains("new LordJob_NpcClash(") && war.Contains("LordToil_DefendPoint") && war.Contains("Trigger_FractionPawnsLost"), "a fight is the game's own defend duty, a side breaking at half down");
        C(war.Contains("Visitors.ClearOfColony(mid, map)"), "a standoff never on the colony's own ground");
        C(war.Contains("NpcMeetMath.FreshBlow(ms.lastAttackTargetTick, now, ended)") && Regex.Matches(war, @"book\.Pair\(m\.a, m\.b, true\)\.last = now;").Count == 2,
            "a fight's end is kept, and only blows after it start another");
        C(war.Contains("NpcMeetMath.FightersOut(ofHome.Count, staying)") && war.Contains("line.Remove(p)"), "someone stays with each group while its fighters are out");
        C(war.Contains("p.jobs.EndCurrentJob(JobCondition.InterruptForced)") && war.Contains("enemyTarget = null"), "back with their own, the fight's blow is not struck after it is over");
        C(theft.Contains("if (Taking(m)) return;"), "a theft is followed while the taker is still walking over to the thing");
        C(meet.Contains("WindDown(book);") && war.Contains("internal static void WindDown(NpcMeeting m)"), "switched off with a fight or a fair under way: let go quietly, never left standing");
        C(war.Contains("p != s.Trader") && war.Contains("s.camp.sick"), "never a trader or a camp's sick in the line");
        C(Regex.IsMatch(war, @"camp\.Leave\(reason") && war.Contains("\"backedDown\"") && war.Contains("\"clashLost\""), "a beaten or backing camp breaks camp its own way");
        C(all.Contains("Catching.CatchingOf(") && all.Contains("Harm.On"), "a sickness passes only as the game shows it, with harm on");
        C(all.Contains("OutsiderTalk.Heard("), "news told to a colonist goes into the town's \"Heard lately\" and the history");
        C(all.Contains("traderSilver = -1"), "a camp trader's silver moved by a bargain is not taken for a trade with the colony");
        C(all.Contains("a.TryAffectGoodwillWith(b, change, canSendMessage: false") && all.Contains("GoodwillWhy.PeoplesMet") && all.Contains("GoodwillWhy.PeoplesClashed")
          && all.Contains("GoodwillReasonMath.NeverIntoWar("), "the two peoples' goodwill moves, with its reason, never into war by a quarrel here");
        C(theft.Contains("GoodwillWhy.Judged") && war.Contains("GoodwillWhy.Calmed"), "the colony's judgement and calming have their reasons");
        C(Regex.IsMatch(all, @"QuietWondersFx\.Show\(map, QWPMath\.Ember") && all.Contains("FleckMaker.ThrowMicroSparks"), "the evening's embers: Quiet Wonders' own, else the game's");
        C(!Regex.IsMatch(all, @"Speech\.Say\(\w+, ""[^""]*""\)"), "spoken lines come from the pool");

        // The book: saved, bounded.
        C(Regex.IsMatch(meet, @"Scribe_Collections\.Look\(ref pairs") && Regex.IsMatch(meet, @"Scribe_Collections\.Look\(ref news") && Regex.IsMatch(meet, @"Scribe_Collections\.Look\(ref meetings"),
            "pairs, news and what is under way are saved");
        C(meet.Contains("NpcMeetMath.MaxPairs") && meet.Contains("NpcMeetMath.MaxNews") && meet.Contains("NpcMeetMath.MaxMeetings"), "each list has its cap");
        string est = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(new[] { "pairs", "news", "meetings", "sideA", "sideB" }.All(k => est.Contains("\"Camps/NpcMeet.cs:" + k + "\"")), "each saved list has its model in the save-size estimate");

        // The defs and the words.
        var defs = XDocument.Load(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_NpcMeet.xml"));
        var jobNames = defs.Descendants("JobDef").Select(e => e.Element("defName")?.Value).Where(x => x != null).ToList();
        var defOf = Regex.Matches(jobs, @"public static JobDef (\w+);").Select(m => m.Groups[1].Value).ToList();
        C(defOf.Count == 11 && defOf.All(jobNames.Contains), "every job the code names is a def");
        C(defs.Descendants("JobDef").Where(e => e.Element("defName") != null).All(e => (e.Element("reportString")?.Value ?? "").EndsWith(".")), "each job's report reads as the game's do");
        C(defs.Descendants("LetterDef").Any(e => e.Element("defName")?.Value == "Rimfolk_NpcMeetLetter" && e.Element("letterClass")?.Value == "ColonyCouncil.ChoiceLetter_NpcMeet"),
            "the question's letter is a def");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_NpcMeet.xml")).Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all, @"""(CC_NpcMeet_\w+)""").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = used.Where(k => !keyed.ContainsKey(k)).ToList();
        C(missing.Count == 0, "every line the code uses is written" + (missing.Count > 0 ? ": missing " + string.Join(", ", missing) : ""));
        C(keyed.ContainsKey("CC_Camp_End_backedDown") && keyed.ContainsKey("CC_Camp_End_clashLost"), "a camp's two new endings are written");
        C(keyed.Values.All(v => !v.Contains("—") && !v.Contains("!")), "plain words: no dashes or exclamation marks");
        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Pool_NpcMeet.xml")).Descendants("li").Select(e => e.Value).ToList();
        var moments = all.Split('\n').Where(l => (l.Contains("Say(") || l.Contains("SayTo(")) && !l.Contains("Speech.Say(") && !l.Contains("bool Say") && !l.Contains("void Say"))
            .Select(l => Regex.Match(l, @"""(\w+)""\);")).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToList();
        var missingMoments = moments.Where(mo => !pool.Any(l => Regex.IsMatch(l, @"^\[" + mo + @"[\],]"))).ToList();
        C(moments.Count >= 15 && missingMoments.Count == 0, $"every moment the code speaks has its lines ({moments.Count})" + (missingMoments.Count > 0 ? ": missing " + string.Join(", ", missingMoments) : ""));
        C(pool.Where(l => l.StartsWith("[calm,")).All(l => l.Contains("colonist")), "the colonist's words at a standoff are a colonist's");

        // The answers' log knows the question.
        C(AnswerMath.Sources.Any(s => s.source == "npcMeet" && s.letter == "ChoiceLetter_NpcMeet"), "the question's answers are written in the answers' log");
        C(GoodwillReasonMath.All.Contains(GoodwillReasonMath.PeoplesMet) && GoodwillReasonMath.All.Contains(GoodwillReasonMath.PeoplesClashed) && GoodwillReasonMath.All.Contains(GoodwillReasonMath.Calmed),
            "the three new reasons for goodwill are listed");
        return n;
    }
}
