using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// What groups on the colony's land do together, NPC mind 6 (Source/ColonyCouncil/Camps/NpcTogetherMath.cs,
/// NpcMeetHunt.cs, NpcMeetFair.cs, NpcTogetherJobs.cs, NpcMeetJobs.cs, NpcMeet.Evening): a hunt two groups go on
/// together and how the kill is shared, a fair day among several groups, an evening that becomes a feast, and the share
/// of a guest's day spent walking about (point 3: "it should just not be a large majority of the day"); and the code's
/// seams.
/// </summary>
public static class NpcTogetherTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "NPC mind 6: " + what);
        }

        MeetFacts F() => new MeetFacts { goodwill = 20, mood = 0.6f, hostFire = true, hostCamp = true, hostGoods = true, trade = true, animals = true };
        MeetFacts Hunt(Func<MeetFacts, MeetFacts> set = null)
        {
            var f = F();
            f.hunt = true;
            return set != null ? set(f) : f;
        }
        float Wt(MeetKind k, MeetFacts f, float good = 1f, float bad = 1f) => NpcMeetMath.Weight(k, f, good, bad);

        // ---------------- A hunt together ----------------
        C(NpcMeetMath.PeaceKinds.Contains(MeetKind.Hunt) && !NpcMeetMath.PeaceKinds.Contains(MeetKind.Fair) && NpcMeetMath.Good(MeetKind.Hunt),
            "a hunt together is one of the good things two groups share; a fair is the day's own, not a pair's");
        C(Wt(MeetKind.Hunt, F()) == 0f && Wt(MeetKind.Hunt, Hunt()) > 0f, "a hunt only with hunters on both sides and game about");
        C(Wt(MeetKind.Hunt, Hunt(f => { f.goodwill = -10; return f; })) == 0f && Wt(MeetKind.Hunt, Hunt(f => { f.mood = 0.2f; return f; })) == 0f,
            "never between peoples ill disposed to each other, or by a group in a sour mood");
        C(Wt(MeetKind.Hunt, Hunt(f => { f.night = true; return f; })) == 0f && Wt(MeetKind.Hunt, Hunt(f => { f.atWar = true; return f; })) == 0f, "never at night, never between peoples at war");
        C(Wt(MeetKind.Hunt, Hunt(), 0f) == 0f && Wt(MeetKind.Hunt, Hunt(), 2f) > Wt(MeetKind.Hunt, Hunt(), 1f), "by the good events setting");
        C(Wt(MeetKind.Hunt, Hunt()) < Wt(MeetKind.Call, Hunt()), "rarer than a call");
        C(NpcTogetherMath.HuntHour(7) && NpcTogetherMath.HuntHour(14) && !NpcTogetherMath.HuntHour(6) && !NpcTogetherMath.HuntHour(15), "planned from seven to three, so it ends in daylight");
        C(NpcTogetherMath.PreyFits(true, false, 1f, true, false, false, 0f), "a deer that lives here is fair game");
        C(!NpcTogetherMath.PreyFits(true, true, 1f, true, false, false, 0f) && !NpcTogetherMath.PreyFits(false, false, 1f, true, false, false, 0f)
          && !NpcTogetherMath.PreyFits(true, false, 1f, false, false, false, 0f), "never a predator, someone's animal, or a beast passing through");
        C(!NpcTogetherMath.PreyFits(true, false, 1f, true, true, false, 0f) && !NpcTogetherMath.PreyFits(true, false, 1f, true, false, true, 0f),
            "never one the colony marked for its hunters or tamers, or one tame once");
        C(!NpcTogetherMath.PreyFits(true, false, 0.3f, true, false, false, 0f) && !NpcTogetherMath.PreyFits(true, false, 4f, true, false, false, 0f),
            "bigger game than a hare, never a thrumbo");
        C(NpcTogetherMath.PreyFits(true, false, 2f, true, false, false, 0.2f) && !NpcTogetherMath.PreyFits(true, false, 2f, true, false, false, 0.6f),
            "a beast that may turn on them at the game's own small chance, never one that often does");
        C(NpcTogetherMath.PreyWeight(2.4f, 20f) > NpcTogetherMath.PreyWeight(1f, 20f) && NpcTogetherMath.PreyWeight(1.5f, 10f) > NpcTogetherMath.PreyWeight(1.5f, 60f),
            "bigger game first, nearer before farther");
        C(NpcTogetherMath.MostHunters >= 1 && NpcTogetherMath.MostHunters <= 3 && NpcTogetherMath.MostColonists >= 1 && NpcTogetherMath.MostColonists <= 3, "a few hunters a side");
        C(NpcTogetherMath.GatherTicks >= 1000 && NpcTogetherMath.HuntHours >= 2 && NpcTogetherMath.ChaseTicks <= NpcTogetherMath.HuntHours * 2500, "they gather a while, and a hunt ends");

        // The kill shared out.
        C(NpcTogetherMath.Shares(new[] { 2, 2, 2 }, 30).SequenceEqual(new[] { 10, 10, 10 }), "shared by how many hunters each sent");
        C(NpcTogetherMath.Shares(new[] { 2, 2, 0 }, 31).SequenceEqual(new[] { 16, 15, 0 }), "the odd one to the group that brought it down, none to a group that sent nobody");
        C(NpcTogetherMath.Shares(new[] { 1, 2 }, 10).SequenceEqual(new[] { 4, 6 }), "more hunters, a bigger share");
        var rnd = new Random(7);
        bool sums = true;
        for (int i = 0; i < 200; i++)
        {
            var h = new[] { rnd.Next(0, 3), rnd.Next(0, 3), rnd.Next(0, 3) };
            int total = rnd.Next(0, 300);
            var s = NpcTogetherMath.Shares(h, total);
            if (h.Sum() > 0 && s.Sum() != total || h.Sum() == 0 && s.Sum() != 0 || s.Where((x, j) => h[j] == 0 && x != 0).Any()) sums = false;
        }
        C(sums, "every piece of the kill goes to someone who hunted");
        C(NpcTogetherMath.Shares(new int[0], 10).Length == 0 && NpcTogetherMath.Shares(new[] { 1, 1 }, 0).Sum() == 0, "nothing to share, nothing shared");
        C(NpcMeetMath.Relation(MeetKind.Hunt) > NpcMeetMath.Relation(MeetKind.Call) && NpcTogetherMath.TogetherGoodwill > 0 && NpcTogetherMath.HuntWarmth > 0,
            "a hunt together warms the two peoples more than a call, and the colony with each when it hunted with them");

        // ---------------- A feast ----------------
        C(NpcTogetherMath.FeastChance(10, false, true, 1f) == 0f && NpcTogetherMath.FeastChance(40, false, true, 1f) > 0f, "a feast only between peoples warm to each other");
        C(NpcTogetherMath.FeastChance(0, true, true, 1f) > 0f, "two groups of one people always may");
        C(NpcTogetherMath.FeastChance(80, false, false, 1f) == 0f, "only at a camp's fire, where there is a cook and a pot");
        C(NpcTogetherMath.FeastChance(60, false, true, 0f) == 0f && NpcTogetherMath.FeastChance(60, false, true, 2f) > NpcTogetherMath.FeastChance(60, false, true, 1f),
            "by the good events setting");
        C(NpcTogetherMath.FeastChance(100, true, true, 5f) <= 0.9f && NpcTogetherMath.FeastChance(90, false, true, 1f) > NpcTogetherMath.FeastChance(30, false, true, 1f),
            "warmer peoples feast more often, never surely");
        C(NpcTogetherMath.FeastRelation > NpcMeetMath.Relation(MeetKind.Evening), "a feast warms the two peoples more than a plain evening");
        C(NpcTogetherMath.FeastWay(2) == "feastSong" && NpcTogetherMath.FeastWay(1) == "feastSong" && NpcTogetherMath.FeastWay(3) == "feastToast"
          && NpcTogetherMath.FeastWay(4) == "feastSpeech" && NpcTogetherMath.FeastWay(6) == "feastSpeech" && NpcTogetherMath.FeastWay(0) == "feastToast",
            "the hosts' words by their ways: a tribal song, a medieval toast, a speech in later ages");

        // ---------------- A fair day ----------------
        C(NpcTogetherMath.FairCan(3, 1) && NpcTogetherMath.FairCan(2, 2) && !NpcTogetherMath.FairCan(2, 1) && !NpcTogetherMath.FairCan(6, 0) && !NpcTogetherMath.FairCan(1, 2),
            "three groups with a trader among them, or two that both have one");
        C(NpcTogetherMath.FairMorning(8) && NpcTogetherMath.FairMorning(10) && !NpcTogetherMath.FairMorning(7) && !NpcTogetherMath.FairMorning(11), "set up in the morning");
        C(NpcTogetherMath.FairTicksLeft(8, 0) == 9 * 2500 && NpcTogetherMath.FairTicksLeft(17, 0) == 0 && NpcTogetherMath.FairTicksLeft(20, 100) == 0
          && NpcTogetherMath.FairTicksLeft(16, 500) == 2000, "it closes at five");
        C(NpcTogetherMath.FairChance(3, 0f) == 0f && NpcTogetherMath.FairChance(1, 1f) == 0f, "none with good events off, or alone");
        C(NpcTogetherMath.FairChance(5, 1f) > NpcTogetherMath.FairChance(3, 1f) && NpcTogetherMath.FairChance(9, 2f) <= 0.5f, "more groups, likelier; never sure");
        double morning = 1 - Math.Pow(1 - NpcTogetherMath.FairChance(3, 1f), 3);
        C(morning > 0.15 && morning < 0.5 && NpcTogetherMath.FairGapDays >= 5, $"rare: about {morning:0.00} of the mornings with enough groups about, a week apart at least");
        C(NpcMeetMath.Relation(MeetKind.Fair) > 0 && NpcTogetherMath.FairGoodwill > 0 && NpcTogetherMath.FairGoers >= 1 && NpcTogetherMath.FairGoers <= 3,
            "a fair warms the peoples; a few of each group come at a time");
        C(NpcTogetherMath.VisitMin < NpcTogetherMath.VisitMax && NpcTogetherMath.GameMin < NpcTogetherMath.GameMax && NpcTogetherMath.VisitMax <= 2500, "a look round or a game lasts under an hour");

        // ---------------- The hours of a guest's day (point 3) ----------------
        float[] Means()
        {
            var m = new float[IdleHoursMath.All.Length];
            foreach (var d in IdleHoursMath.All)
            {
                var (lo, hi) = IdleHoursMath.Stint(d);
                m[(int)d] = (lo + hi) / 2f;
            }
            return m;
        }
        var means = Means();
        var (missLo, missHi) = IdleHoursMath.NextLook(false);
        float miss = (missLo + missHi) / 2f;
        float late = IdleHoursMath.WalkLatelyHours * 2500f;
        IdleFacts Guest(int hour, bool bare)
        {
            var f = new IdleFacts { group = IdleGroup.GameVisit, hour = hour, temperature = 20f, companion = true, walk = true, weaponKind = 1 };
            if (!bare)
            {
                f.colonist = f.fire = f.seat = f.game = f.art = f.pet = f.book = f.table = f.worn = f.animal = true;
                f.trainTarget = true;
            }
            return f;
        }
        float Day(bool bare, float lateFactor, IdleGroup g = IdleGroup.GameVisit)
        {
            float sum = 0f;
            int hours = 0;
            for (int h = 8; h < 20; h++)
            {
                var f = Guest(h, bare);
                f.group = g;
                sum += NpcTogetherMath.WalkShare(IdleHoursMath.Weights(f), means, (int)IdleDoing.Walk, IdleHoursMath.FillChance(g, h), miss, lateFactor, late);
                hours++;
            }
            return sum / hours;
        }
        float typical = Day(false, IdleHoursMath.WalkLatelyFactor), bareDay = Day(true, IdleHoursMath.WalkLatelyFactor);
        float typicalBefore = Day(false, 1f), bareBefore = Day(true, 1f);
        C(typical <= NpcTogetherMath.MostWalkShare, $"a guest in a colony with things to do walks about {typical:P0} of their idle day (before: {typicalBefore:P0})");
        C(bareDay <= NpcTogetherMath.MostWalkShareBare, $"in a bare colony, with little but talk and their own things, {bareDay:P0} (before: {bareBefore:P0})");
        C(bareDay < bareBefore && typical <= typicalBefore, "a walk now and then: after one, another weighs less for a few hours");
        float waiting = Day(true, IdleHoursMath.WalkLatelyFactor, IdleGroup.Waiting);
        C(waiting <= NpcTogetherMath.MostWalkShareBare, $"a party waiting at the gate, which stands and waits part of the time: {waiting:P0} walking about");
        C(NpcTogetherMath.WalkShare(new[] { 0f, 1f }, new[] { 0f, 1000f }, 0, 1f, 500f, 0.3f, 10000f) == 0f, "no walk and nothing missed: no walking about");
        C(Math.Abs(NpcTogetherMath.WalkShare(new[] { 1f, 0f }, new[] { 1000f, 0f }, 0, 1f, 500f, 1f, 0f) - 1f) < 1e-4f, "nothing but walks: all walking");
        C(Math.Abs(NpcTogetherMath.PerLook(new[] { 0f, 1f }, new[] { 0f, 1000f }, 0, 0.5f, 1000f, 1f) - 0.5f) < 1e-4f, "half the looks missed, as long as a stint: half wandering");

        // A camp's people: their walks are a small part of the day too (the camp's own rhythm, nothing missed).
        float campShare = 0f;
        int parts = 0;
        foreach (var part in new[] { CampHour.Morning, CampHour.Work, CampHour.Noon, CampHour.Evening })
        {
            var cf = new CamperFacts
            {
                part = part, living = true, food = 0.8f, rest = 0.8f, temperature = 20f, fire = true, companions = true, games = true, weapon = true, worn = true, labourOpen = true,
                choresWaiting = true, canHaul = true, aptBuild = 1f, aptCook = 1f, aptCraft = 1f, aptAnimals = 1f, aptFight = 1f, aptTalk = 1f, aptLabour = 1f,
                others = new int[NpcRhythmMath.Count]
            };
            var w = NpcRhythmMath.Chosen.Select(d => NpcRhythmMath.Weight(d, cf)).ToArray();
            var hold = NpcRhythmMath.Chosen.Select(d =>
            {
                var (lo, hi) = NpcRhythmMath.HoldHours(d);
                return (lo + hi) / 2f * 2500f;
            }).ToArray();
            int walk = Array.IndexOf(NpcRhythmMath.Chosen, CampDoing.Walk);
            campShare += NpcTogetherMath.PerLook(w, hold, walk, 1f, 0f, 1f);
            parts++;
        }
        campShare /= parts;
        C(campShare <= NpcTogetherMath.MostWalkShare, $"a camp's people walk about {campShare:P0} of their waking day");

        // ---------------- The code's seams ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string R(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string hunt = R("Camps/NpcMeetHunt.cs"), fair = R("Camps/NpcMeetFair.cs"), jobs = R("Camps/NpcTogetherJobs.cs"), meet = R("Camps/NpcMeet.cs") + R("Camps/NpcMeetJobs.cs");
        string all = hunt + fair + jobs;
        C(!Regex.IsMatch(all, @"Sched\.Rare\w+") && meet.Contains("NpcMeetHunt.Watch(book, m, now)") && meet.Contains("NpcMeetFair.Watch(book, m, sides, now)")
          && meet.Contains("NpcMeetFair.Consider(book, map, sides, now)"), "the hunt and the fair are followed in NpcMind's hour: no slot of their own");
        C(!Regex.IsMatch(all, @"TakeDamage|\.Kill\(|\.TakeDamage"), "no harm dealt by hand: the hunt is the game's own shooting, a hurt beast turns at the game's own chance");
        C(jobs.Contains("Toils_Combat.CastVerb(TargetIndex.A, false)") && jobs.Contains("Toils_Combat.GotoCastPosition"), "the game's own way of shooting at game, never at others on the line of fire");
        C(hunt.Contains("GamePrey.CanHunt(") && hunt.Contains("Visitors.ClearOfColony(") && fair.Contains("Visitors.ClearOfColony("), "armed hunters only; the hunt and the fair off the colony's ground");
        C(R("Visitors/VisitorHunt.cs").Contains("WorkGiver_HunterHunt.HasHuntingWeapon(pawn)"), "hunters only with a weapon the game's own hunters would take: no grenades, rockets or EMP");
        C(Regex.Matches(jobs, @"this\.FailOn\(\(\) => leaving\.Now\(pawn\)\)").Count == 2 && R("Camps/NpcMeetJobs.cs").Contains("this.FailOn(() => leaving.Now(pawn))")
          && jobs.Contains("p.Faction.IsPlayer"), "a group that sets off takes its own along: a hunter, a guest, a stall keeper (never the colony's own)");
        C(NpcTogetherMath.ShareHours >= 1 && NpcTogetherMath.ShareHours <= 6 && hunt.Contains("LeaveFor(book, m, left)") && hunt.Contains("case 3:")
          && Regex.Matches(hunt, @"t\.SetForbidden\(false, false\)").Count >= 3 && hunt.Contains("JobDefOf.TakeInventory, t"),
            "a visiting group's share left at the kill: one of their hunters walks over and packs it, else it is no longer forbidden");
        C(hunt.Contains("m.kind == MeetKind.Hunt && m.step < 3"), "a share waiting to be fetched does not hold up the next hunt");
        C(jobs.Contains("NpcMeetFair.StallLeft(pawn)") && fair.Contains("PackUp(m, p)") && fair.Contains("PackUp(m, owner)"),
            "a stall keeper who goes with their group packs the wares they set out");
        C(hunt.Contains("ColonyCouncil.Tell.CanAsk") && fair.Contains("ColonyCouncil.Tell.CanAsk"), "the colony asked by letter only when it can be asked");
        C(hunt.Contains("ButcherProducts(") && hunt.Contains("NpcTogetherMath.Shares(") && hunt.Contains("CampWork.HaulToStash(") && hunt.Contains("SetForbidden(false"),
            "the kill dressed on the map and shared: a camp's share to its stash, the colony's left for it");
        C(hunt.Contains("GoodwillWhy.Together") && fair.Contains("GoodwillWhy.Together") && hunt.Contains("AddChronicle(") && fair.Contains("AddChronicle(") && meet.Contains("CC_NpcMeet_FeastBook"),
            "what follows: the colony's goodwill for joining in, and the colony's book");
        C(fair.Contains("EventSigns.Good") && meet.Contains("NpcTogetherMath.FeastChance(") && meet.Contains("EventSigns.Good"), "the fair and the feast by the good events setting");
        C(meet.Contains("Glows.Raise(") && meet.Contains("GetNamedSilentFail(\"Music\")"), "a feast's toast with Quiet Wonders' glint (the game's glow without it), a song with the game's notes");
        C(meet.Contains("host.camp.CookJob(cook)") && meet.Contains("bringing.Add("), "a feast: the hosts cook and the guests bring food");
        C(jobs.Contains("JoyUtility.JoyTickCheckEnd(") && jobs.Contains("TimeAssignmentDefOf.Joy"), "the colony's people go in their free time, and it counts as their recreation");
        C(jobs.Contains("p.jobs.jobQueue.EnqueueFirst(job)") && jobs.Contains("InToil"), "a next part started from inside a job's own step is queued, not forced");

        // The saved fields have their models.
        string est = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(new[] { "colony", "keys", "wares", "wareOwners" }.All(k => est.Contains("\"Camps/NpcMeet.cs:" + k + "\"")), "each new saved list has its model in the save-size estimate");
        C(meet.Contains("Scribe_Values.Look(ref hunted") && meet.Contains("Scribe_Values.Look(ref feasted") && meet.Contains("Scribe_Values.Look(ref lastFair"), "once a stay, and the last fair, are saved");

        // The defs and the words.
        var defs = XDocument.Load(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_NpcMeet.xml"));
        var jobDefs = defs.Descendants("JobDef").Where(e => e.Element("defName") != null).ToDictionary(e => e.Element("defName").Value, e => e);
        var defOf = Regex.Matches(jobs, @"public static JobDef (\w+);").Select(m => m.Groups[1].Value).ToList();
        C(defOf.Count == 8 && defOf.All(jobDefs.ContainsKey), "every job of the hunt and the fair is a def");
        C(defOf.All(d => (jobDefs[d].Element("reportString")?.Value ?? "").EndsWith(".")), "each job's report reads as the game's do");
        C(new[] { "Rimfolk_NpcFairVisit", "Rimfolk_NpcFairGame", "Rimfolk_NpcJoinIn" }.All(d => jobDefs[d].Element("joyKind")?.Value == "Social"), "a look round the fair, a game there and a feast are recreation");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_NpcMeet.xml")).Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all + meet, @"""(CC_Npc(?:Meet|Hunt|Fair)_\w+)""").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = used.Where(k => !keyed.ContainsKey(k)).ToList();
        C(missing.Count == 0, "every line the code uses is written" + (missing.Count > 0 ? ": missing " + string.Join(", ", missing) : ""));
        C(keyed.Where(kv => kv.Key.StartsWith("CC_NpcHunt_") || kv.Key.StartsWith("CC_NpcFair_") || kv.Key.StartsWith("CC_NpcMeet_Feast")).All(kv => !kv.Value.Contains("—") && !kv.Value.Contains("!")),
            "plain words: no dashes or exclamation marks");
        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Pool_NpcMeet.xml")).Descendants("li").Select(e => e.Value).ToList();
        var moments = (all + meet).Split('\n').Where(l => l.Contains("Say(") || l.Contains("SayTo("))
            .Select(l => Regex.Match(l, @"""(\w+)""\);")).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToList();
        moments.AddRange(new[] { NpcTogetherMath.FeastWay(2), NpcTogetherMath.FeastWay(3), NpcTogetherMath.FeastWay(5) });
        var missingMoments = moments.Distinct().Where(mo => !pool.Any(l => Regex.IsMatch(l, @"^\[" + mo + @"[\],]"))).ToList();
        C(missingMoments.Count == 0, $"every moment the hunt, the fair and the feast speak has its lines" + (missingMoments.Count > 0 ? ": missing " + string.Join(", ", missingMoments) : ""));
        C(pool.Where(l => Regex.IsMatch(l, @"^\[(hunt|fair|feast)")).All(l => Regex.Matches(Regex.Replace(l, @"^\[[^\]]*\]\s*", ""), @"[.?]").Count == 1),
            "each spoken line is one sentence");
        return n;
    }
}
