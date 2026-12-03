using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Camps and other people staying on the map deciding for themselves (the player's request, 2 December 2026: "every pawn
/// should ultimately decide individually what to do when it's the right time to do it ... it shouldn't always be a group
/// decision by default"; Camps/NpcRhythmMath.cs, CampRhythm.cs): a rhythm of each one's own, a weighted choice held a
/// while, the spread of the chores, one cook and one teller at a time, the turns at the night's watch, the pace at which
/// each joins the group's moments; a simulation over a camp's days showing they don't all switch on the same hour and never
/// run out of things to do; and the game side wired to it (the camp's job giver, the group's change of plan in turn, the
/// rites joined in turn, Rimfolk's visitors by their own hour, feast guests and parties at the gate given things of their
/// own to do).
/// </summary>
public static class NpcRhythmTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "npc rhythm: " + what);
        }

        // ---------------- A rhythm of their own ----------------

        var plain = new RhythmTraits();
        var a = NpcRhythmMath.Of(101, plain);
        var b = NpcRhythmMath.Of(101, plain);
        C(a.wake == b.wake && a.bed == b.bed && a.meal == b.meal && a.pace == b.pace, "the same person always has the same rhythm (nothing saved)");
        var people = Enumerable.Range(1, 60).Select(i => NpcRhythmMath.Of(i * 7919, plain)).ToList();
        C(people.Max(r => r.wake) - people.Min(r => r.wake) >= 1.5f && people.All(r => r.wake >= 4.5f && r.wake <= 7.5f), "people get up over two hours or so in the early morning");
        C(people.Max(r => r.bed) - people.Min(r => r.bed) >= 2f && people.All(r => r.bed >= 20.5f && r.bed <= 24f), "and turn in over a couple of hours of the evening");
        C(people.Select(r => Math.Round(r.meal * 4)).Distinct().Count() >= 4, "their mealtimes a little earlier or later than one another's");
        C(people.All(r => r.pace >= 0.7f && r.pace <= 1.6f) && people.Max(r => r.pace) - people.Min(r => r.pace) > 0.4f, "quick and slow eaters");
        var owl = NpcRhythmMath.Of(101, new RhythmTraits { nightOwl = true });
        C(owl.wake >= 10f && owl.bed >= 25f && NpcRhythmMath.PartOf(1f, owl) != CampHour.Night && NpcRhythmMath.PartOf(8f, owl) == CampHour.Night,
            "a night owl up past midnight and asleep through the morning");
        float AvgWake(int industry) => Enumerable.Range(1, 60).Average(i => NpcRhythmMath.Of(i * 7919, new RhythmTraits { industry = industry }).wake);
        C(AvgWake(2) < AvgWake(0) && AvgWake(0) < AvgWake(-2), "the industrious up earlier than most, the lazy later");
        C(NpcRhythmMath.Of(5, new RhythmTraits { gourmand = true }).hunger > NpcRhythmMath.Of(5, plain).hunger
          && NpcRhythmMath.Of(5, new RhythmTraits { ascetic = true }).hunger < NpcRhythmMath.Of(5, plain).hunger, "a gourmand sits down to a meal sooner, an ascetic later");
        var quick = NpcRhythmMath.Of(5, new RhythmTraits { quickSleeper = true });
        C(quick.bed > NpcRhythmMath.Of(5, plain).bed && quick.wake < NpcRhythmMath.Of(5, plain).wake, "a quick sleeper up later and earlier");

        // Their own day.
        foreach (var r in people)
        {
            C(NpcRhythmMath.PartOf(2f, r) == CampHour.Night && NpcRhythmMath.PartOf(10f, r) == CampHour.Work && NpcRhythmMath.PartOf(r.wake + 0.5f, r) == CampHour.Morning,
                "night at two, work at ten, a bite in their first hour up");
            C(NpcRhythmMath.PartOf(12.5f + r.meal, r) == CampHour.Noon && NpcRhythmMath.PartOf(17.5f + r.meal, r) == CampHour.Supper && NpcRhythmMath.PartOf(r.bed - 0.25f, r) == CampHour.Evening,
                "noon and supper at their own mealtimes, the evening up to their bed");
        }
        var hoursOfFirstNight = people.Select(r => Enumerable.Range(0, 96).Select(q => 18f + q / 4f).First(h => NpcRhythmMath.PartOf(h, r) == CampHour.Night)).ToList();
        C(hoursOfFirstNight.Select(h => (int)h).Distinct().Count() >= 3, $"their nights begin over several hours ({string.Join(", ", hoursOfFirstNight.Select(h => (int)h).Distinct().OrderBy(x => x))})");
        var hoursAtSupper = people.Select(r => Enumerable.Range(0, 48).Select(q => 14f + q / 4f).First(h => NpcRhythmMath.PartOf(h, r) == CampHour.Supper)).ToList();
        C(hoursAtSupper.Distinct().Count() >= 4, "they stop for supper at different quarter hours");
        C(NpcRhythmMath.Within(23f, 22f, 6f) && NpcRhythmMath.Within(3f, 22f, 6f) && !NpcRhythmMath.Within(12f, 22f, 6f) && NpcRhythmMath.Within(2f, 26f, 11f) && !NpcRhythmMath.Within(1f, 26f, 11f),
            "the clock wraps round midnight");
        C(NpcRhythmMath.MealBelow(CampHour.Supper, a) == a.hunger && NpcRhythmMath.MealBelow(CampHour.Work, a) == NpcRhythmMath.Starving, "a meal at their mealtimes, at other hours only when starving");
        C(NpcRhythmMath.Sleeps(CampHour.Night, 0.8f) && !NpcRhythmMath.Sleeps(CampHour.Night, 0.97f) && NpcRhythmMath.Sleeps(CampHour.Work, 0.1f) && !NpcRhythmMath.Sleeps(CampHour.Evening, 0.6f),
            "to bed at their own night, or worn out at any hour");
        C(Math.Abs(NpcRhythmMath.OwnHour(8f, a) - (8f - a.lean)) < 0.001f && NpcRhythmMath.OwnHour(0.5f, owl) > 12f, "the clock as they live it");
        C(NpcRhythmMath.WorkStintChance(2) > NpcRhythmMath.WorkStintChance(0) && NpcRhythmMath.WorkStintChance(0) > NpcRhythmMath.WorkStintChance(-2) && NpcRhythmMath.WorkStintChance(-2) >= 0.45f,
            "a visitor's stint of work: the industrious more often, the lazy less, never never");
        C(NpcRhythmMath.FireChance(1) > NpcRhythmMath.FireChance(-1), "the kind sooner to the fire");

        // ---------------- The weights ----------------

        CamperFacts F(Action<CamperFacts> set = null, CampHour part = CampHour.Work)
        {
            var f = new CamperFacts
            {
                seed = 77, part = part, living = true, food = 0.8f, rest = 0.8f, temperature = 18f, aptBuild = 1f, aptCook = 1f, aptCraft = 1f, aptAnimals = 1f,
                aptFight = 1f, aptTalk = 1f, aptLabour = 1f, canHaul = true, labourOpen = true, fire = true, herd = true, companions = true, weapon = true,
                others = new int[NpcRhythmMath.Count]
            };
            set?.Invoke(f);
            return f;
        }
        CamperFacts With(CamperFacts f, Func<CamperFacts, CamperFacts> change) => change(f.Copy());
        float W(CampDoing d, CamperFacts f) => NpcRhythmMath.Weight(d, f);

        var day = F();
        C(W(CampDoing.Labour, With(day, f => { f.industry = 2; return f; })) > W(CampDoing.Labour, day) && W(CampDoing.Labour, day) > W(CampDoing.Labour, With(day, f => { f.industry = -2; return f; })),
            "the industrious work more, the lazy less");
        C(W(CampDoing.Rest, With(day, f => { f.industry = -2; return f; })) > W(CampDoing.Rest, day) && W(CampDoing.Rest, day) > W(CampDoing.Rest, With(day, f => { f.industry = 2; return f; })),
            "the lazy rest more");
        C(W(CampDoing.Labour, With(day, f => { f.aptLabour = 1.6f; return f; })) > W(CampDoing.Labour, With(day, f => { f.aptLabour = 0.7f; return f; })), "a good hand at the work, with a passion for it, takes to it more");
        C(W(CampDoing.Labour, With(day, f => { f.labourOpen = false; return f; })) == 0f && W(CampDoing.Labour, With(day, f => { f.labourOpen = false; f.ownWork = true; return f; })) > 0f,
            "no day's work once the day's work is done, unless their kind has work of its own");
        C(W(CampDoing.Labour, F(part: CampHour.Evening)) == 0f && W(CampDoing.Labour, F(part: CampHour.Night)) == 0f, "no work of an evening or at night");
        var supper = F(f => { f.cookDue = true; f.bestCook = true; }, CampHour.Supper);
        C(W(CampDoing.Cook, supper) >= 3f && W(CampDoing.Cook, supper) > W(CampDoing.Fire, supper) * 2f, "the best cook sets to supper at their supper hour");
        C(W(CampDoing.Cook, With(supper, f => { f.bestCook = false; return f; })) < 0.5f, "the others seldom, while it's early");
        C(W(CampDoing.Cook, With(supper, f => { f.others = Others(CampDoing.Cook, 1); return f; })) == 0f, "one cook at the fire at a time");
        C(W(CampDoing.Cook, F(f => f.toDress = true)) > 0f, "a kill to dress takes a hand by day");
        var arriving = F(f => { f.settingUp = true; f.living = false; f.buildWork = true; f.afterRoad = true; });
        var w0 = NpcRhythmMath.Weights(arriving);
        C(w0[(int)CampDoing.Build] / w0.Sum() > 0.5f, "putting the camp up: most build first");
        C(W(CampDoing.Rest, With(arriving, f => { f.rest = 0.4f; return f; })) > 1.5f
          && W(CampDoing.Rest, With(arriving, f => { f.rest = 0.4f; return f; })) > 2f * W(CampDoing.Rest, With(arriving, f => { f.rest = 0.9f; return f; })), "but the tired rest after the road");
        C(W(CampDoing.Animals, arriving) > 1f && W(CampDoing.Animals, With(arriving, f => { f.others = Others(CampDoing.Animals, 1); return f; })) < W(CampDoing.Animals, arriving) / 2f,
            "one sees to the animals after the road, not all");
        C(W(CampDoing.Play, With(arriving, f => { f.child = true; return f; })) > 1f && W(CampDoing.Build, With(arriving, f => { f.child = true; return f; })) == 0f,
            "the children play nearby while it goes up");
        var child = F(f => f.child = true);
        foreach (var d in new[] { CampDoing.Build, CampDoing.Chores, CampDoing.Labour, CampDoing.Cook, CampDoing.Market, CampDoing.Talk, CampDoing.Game, CampDoing.Stories, CampDoing.Practise, CampDoing.Pray })
            C(W(d, child) == 0f, $"a child doesn't take up {d}");
        C(W(CampDoing.Listen, child) == 0f && W(CampDoing.Listen, With(child, f => { f.others = Others(CampDoing.Stories, 1); return f; })) >= 3f
          && W(CampDoing.Listen, With(day, f => { f.others = Others(CampDoing.Stories, 1); return f; })) == 0f, "the children listen when a story is told");
        var evening = F(f => f.children = true, CampHour.Evening);
        C(W(CampDoing.Stories, evening) > 0.5f && W(CampDoing.Stories, With(evening, f => { f.others = Others(CampDoing.Stories, 1); return f; })) == 0f
          && W(CampDoing.Stories, With(evening, f => { f.children = false; return f; })) == 0f, "one tells the children a story of an evening");
        C(W(CampDoing.Chores, With(day, f => { f.others = Others(CampDoing.Chores, 2); return f; })) < W(CampDoing.Chores, day) / 2f, "chores spread out: not everyone at the same one");
        C(W(CampDoing.Fire, With(evening, f => { f.others = Others(CampDoing.Fire, 3); return f; })) > W(CampDoing.Fire, evening), "company at the fire draws people");
        C(W(CampDoing.Fire, F(f => f.temperature = -5f)) > W(CampDoing.Fire, day) && W(CampDoing.Rest, F(f => f.temperature = 36f)) > W(CampDoing.Rest, day),
            "by the fire in the cold, a rest in the heat of the day");
        C(W(CampDoing.Talk, With(evening, f => { f.social = 1; return f; })) > W(CampDoing.Talk, With(evening, f => { f.social = -1; return f; }))
          && W(CampDoing.Walk, With(evening, f => { f.social = -1; return f; })) > W(CampDoing.Walk, evening), "the kind seek company, a loner a walk");
        C(W(CampDoing.Talk, With(evening, f => { f.companions = false; return f; })) == 0f && W(CampDoing.Game, With(evening, f => { f.companions = false; return f; })) == 0f,
            "a talk or a game needs one of their own at leisure");
        C(W(CampDoing.Pray, F(f => f.devout = true, CampHour.Morning)) > W(CampDoing.Pray, F(part: CampHour.Morning)) && W(CampDoing.Pray, F(f => { f.devout = true; f.scoffer = true; }, CampHour.Morning)) == 0f,
            "the devout pray, a scoffer never");
        C(W(CampDoing.Practise, F(f => f.fights = true, CampHour.Morning)) > W(CampDoing.Practise, F(part: CampHour.Morning)), "a war party keeps its weapons in practice");
        C(W(CampDoing.Mend, F(f => f.worn = true, CampHour.Evening)) > W(CampDoing.Mend, F(part: CampHour.Evening)), "worn clothes get mended");
        foreach (var d in NpcRhythmMath.Chosen)
            C(W(d, F(part: CampHour.Night)) == 0f || d == CampDoing.Fire || d == CampDoing.Pastime, $"nothing but a quiet hour by the fire up in their own night ({d})");
        C(W(CampDoing.Fire, F(part: CampHour.Night)) > 0f && W(CampDoing.Fire, F(part: CampHour.Night)) < W(CampDoing.Fire, F(part: CampHour.Evening)), "up in the night, rested: sitting up by the fire");
        C(NpcRhythmMath.Taste(77, CampDoing.Fire) != NpcRhythmMath.Taste(78, CampDoing.Fire) && NpcRhythmMath.Taste(77, CampDoing.Fire) == NpcRhythmMath.Taste(77, CampDoing.Fire)
          && Enumerable.Range(1, 200).All(s => NpcRhythmMath.Taste(s, CampDoing.Walk) >= 0.7f && NpcRhythmMath.Taste(s, CampDoing.Walk) <= 1.4f), "tastes of their own, the same each time");
        C(NpcRhythmMath.Apt(-1, 2) == 0f && NpcRhythmMath.Apt(20, 2) > NpcRhythmMath.Apt(20, 0) && NpcRhythmMath.Apt(20, 0) > NpcRhythmMath.Apt(0, 0), "aptitude by skill and passion, none when they can't");

        // The pick, the hold, what breaks it.
        var w = new float[NpcRhythmMath.Count];
        C(NpcRhythmMath.Pick(w, 0.5) == CampDoing.None, "nothing drawing them: none");
        w[(int)CampDoing.Fire] = 1f;
        w[(int)CampDoing.Walk] = 3f;
        C(NpcRhythmMath.Pick(w, 0.1) == CampDoing.Fire && NpcRhythmMath.Pick(w, 0.9) == CampDoing.Walk && NpcRhythmMath.Pick(w, 0.9999) == CampDoing.Walk, "drawn by weight");
        foreach (var d in NpcRhythmMath.Chosen)
        {
            var (lo, hi) = NpcRhythmMath.HoldHours(d);
            C(lo >= 0.5f && hi <= 3f && lo <= hi, $"{d} holds half an hour to three hours");
        }
        C(NpcRhythmMath.HoldHours(CampDoing.Labour).lo >= 1f && NpcRhythmMath.HoldHours(CampDoing.Build).lo >= 1.5f, "a stretch of work holds an hour or two");
        var atFire = F(part: CampHour.Evening);
        C(NpcRhythmMath.Keeps(CampDoing.Fire, 5000, 1000, atFire) && !NpcRhythmMath.Keeps(CampDoing.Fire, 5000, 6000, atFire), "it holds for its while");
        C(!NpcRhythmMath.Keeps(CampDoing.Fire, 5000, 1000, F(f => { f.settingUp = true; f.buildWork = true; f.living = false; })), "the camp still to be put up breaks a seat by the fire");
        C(!NpcRhythmMath.Keeps(CampDoing.Fire, 5000, 1000, F(f => { f.cookDue = true; f.bestCook = true; }, CampHour.Supper)), "supper due breaks it for the best cook");
        C(!NpcRhythmMath.Keeps(CampDoing.Labour, 5000, 1000, F(part: CampHour.Evening)), "the day's work ends at their evening");
        C(NpcRhythmMath.Need(F(f => f.food = 0.4f, CampHour.Supper), a, true, false) == CampDoing.Eat && NpcRhythmMath.Need(F(f => f.food = 0.4f, CampHour.Supper), a, false, false) == CampDoing.None,
            "a meal when hungry at their mealtime, if they have one");
        C(NpcRhythmMath.Need(F(f => f.rest = 0.6f, CampHour.Night), a, true, true) == CampDoing.Watch && NpcRhythmMath.Need(F(f => f.rest = 0.2f, CampHour.Night), a, true, true) == CampDoing.Sleep,
            "their turn at the watch before their sleep, unless worn out");
        // Bedtime while setting up, their bed still a plan (the player, 3 December 2026): they finish it first, unless worn out.
        C(NpcRhythmMath.Need(F(f => { f.rest = 0.6f; f.settingUp = true; f.living = false; f.bedUnbuilt = true; }, CampHour.Night), a, true, false) == CampDoing.Build,
            "bedtime while setting up with their bed unbuilt: they build it first");
        C(NpcRhythmMath.Need(F(f => { f.rest = 0.05f; f.settingUp = true; f.living = false; f.bedUnbuilt = true; }, CampHour.Night), a, true, false) == CampDoing.Sleep,
            "worn out, they sleep where they are");
        C(NpcRhythmMath.Need(F(f => { f.rest = 0.6f; f.settingUp = true; f.living = false; f.bedUnbuilt = false; }, CampHour.Night), a, true, false) == CampDoing.Sleep
          && NpcRhythmMath.Need(F(f => { f.rest = 0.6f; f.bedUnbuilt = true; }, CampHour.Night), a, true, false) == CampDoing.Sleep,
            "their bed built, or the camp long put up, they sleep");
        C(NpcRhythmMath.Need(F(f => { f.rest = 0.6f; f.child = true; f.settingUp = true; f.living = false; f.bedUnbuilt = true; }, CampHour.Night), a, true, false) == CampDoing.Sleep,
            "a child sleeps");
        C(!NpcRhythmMath.BedFirst(true, true, false, NpcRhythmMath.BedFirstFloor - 0.01f) && NpcRhythmMath.BedFirst(true, true, false, NpcRhythmMath.BedFirstFloor)
          && NpcRhythmMath.BedFirstFloor < 0.2f, "the floor sits below the rest at which anyone lies down in the day");

        // ---------------- The watch in turns ----------------

        for (int adults = 1; adults <= 9; adults++)
        {
            var turns = new int[adults];
            for (int dayN = 0; dayN < adults * 2; dayN++)
                for (int hour = 0; hour < 24; hour++)
                {
                    int on = Enumerable.Range(0, adults).Count(i => NpcRhythmMath.OnWatch(i, adults, hour, dayN));
                    bool nightHour = hour >= 21 || hour < 6;
                    int want = adults < NpcRhythmMath.MinWatchAdults || !nightHour ? 0 : adults >= 6 ? 2 : 1;
                    C(on == want, $"{adults} grown-ups, hour {hour}: {want} on watch ({on})");
                    for (int i = 0; i < adults; i++)
                        if (NpcRhythmMath.OnWatch(i, adults, hour, dayN)) turns[i]++;
                }
            if (adults >= NpcRhythmMath.MinWatchAdults) C(turns.All(t => t > 0), $"{adults} grown-ups: everyone takes turns over the nights");
        }
        C(!NpcRhythmMath.OnWatch(-1, 5, 23, 0) && !NpcRhythmMath.OnWatch(5, 5, 23, 0), "only one of the grown-ups counted");

        // ---------------- Joining at their own pace ----------------

        var delays = Enumerable.Range(1, 12).Select(i => NpcRhythmMath.JoinDelay(i * 3301, 5, 1000)).ToList();
        C(delays.All(d => d >= 0 && d < 1000) && delays.Distinct().Count() >= 8 && delays.Max() - delays.Min() > 500, "each joins within the spread, not on one tick");
        C(NpcRhythmMath.JoinDelay(42, 5, 1000, true) == 0 && NpcRhythmMath.JoinDelay(42, 5, 0) == 0, "the leader at once");
        C(NpcRhythmMath.JoinDelay(42, 5, 1000) != NpcRhythmMath.JoinDelay(42, 6, 1000) || NpcRhythmMath.JoinDelay(42, 7, 1000) != NpcRhythmMath.JoinDelay(42, 5, 1000),
            "not always the same people first");
        C(NpcRhythmMath.PackSpread(4 * 2500) == 2500 && NpcRhythmMath.PackSpread(2 * 2500) == 1250 && NpcRhythmMath.PackSpread(-5) == 0, "packing joined over a quarter of their hours, an hour at most");
        C(NpcRhythmMath.MindsChildren(true, 3) && !NpcRhythmMath.MindsChildren(true, 2) && !NpcRhythmMath.MindsChildren(false, 5), "one keeps the children while the rest pack");
        C(NpcRhythmMath.FightSpread < NpcRhythmMath.GuardSpread && NpcRhythmMath.GuardSpread < NpcRhythmMath.EaseSpread && NpcRhythmMath.EaseSpread <= 2500
          && NpcRhythmMath.ArriveSpread > 250 && NpcRhythmMath.MomentSpread > 250, "a fight called in seconds, the guard in minutes, at ease again over half an hour");

        // ---------------- A camp's days ----------------

        n += Simulate((ok, what) => check(ok, "npc rhythm: " + what), Environment.GetEnvironmentVariable("RIMFOLK_RHYTHM_SAMPLE") == "1");

        // ---------------- The game side ----------------

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => Regex.Replace(File.ReadAllText(Path.Combine(src, rel)), @"//[^\n]*", "");
        string work = Code("Camps/CampWork.cs"), rhythm = Code("Camps/CampRhythm.cs"), life = Code("Camps/CampLife.cs"), lord = Code("Camps/CampLord.cs");
        C(Regex.IsMatch(work, @"public static Job JobFor[\s\S]*?NpcRhythmMath\.MealBelow\(part, rhythm\)[\s\S]*?camp\.OnWatchNow\(pawn, hour\)[\s\S]*?NpcRhythmMath\.Sleeps\(part, rest\.CurLevelPercentage\)[\s\S]*?camp\.JoinsPacking\(pawn\)[\s\S]*?camp\.ErrandJob\(pawn\)[\s\S]*?camp\.TakingItIn\(pawn\)[\s\S]*?camp\.Chosen\(pawn, own, part\)"),
            "the camp's job giver: meals, the watch and sleep by their own rhythm, their part in the packing, errands, then their own choice");
        C(!work.Contains("CampDayMath.HourOf(hour)") && !work.Contains("private static Job Day(") && !work.Contains("private static Job Evening("), "no longer one clock and one list for the whole camp");
        C(rhythm.Contains("NpcRhythmMath.Keeps(held.doing, held.until, now, f)") && rhythm.Contains("NpcRhythmMath.Weights(f)") && rhythm.Contains("NpcRhythmMath.Pick(w, Rand.Value)")
          && rhythm.Contains("Hold(p, d, now + NpcRhythmMath.HoldTicks(d, Rand.Value))"), "what they are about holds a while; else a weighted choice, held");
        C(Regex.IsMatch(rhythm, @"Nothing they'd choose[\s\S]*?CampWork\.FireJob\(this, p\)") || rhythm.Contains("var sit = CampWork.FireJob(this, p);"), "a seat by their fire before any wander");
        C(life.Contains("LookRound();") && life.Contains("Turns();"), "the camp's look at itself and the turns each 250 ticks, not per choice");
        C(!Regex.IsMatch(rhythm, @"Scribe_") && rhythm.Contains("[Unsaved] private Dictionary<int, Held> doings;"), "nothing new saved: after a load each chooses again");
        C(lord.Contains("toFight.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.FightSpread, true));")
          && lord.Contains("toGuard.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.GuardSpread, true));")
          && lord.Contains("atEase.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.EaseSpread));"), "the call to a fight, the guard and the ease reach each in turn");
        C(Regex.IsMatch(lord, @"scatter[\s\S]*?scatter\.AddPostAction\(new TransitionAction_EndAllJobs\(\)\)") && Regex.IsMatch(lord, @"war\.AddPostAction\(new TransitionAction_EndAllJobs\(\)\)"),
            "flight and war stay at once for all");
        C(Code("Camps/CampRound2.cs").Contains("c.JoinInTurn(p, JobMaker.MakeJob(pray, at, st.made), order++);") && Code("Camps/CampRound2.cs").Contains("c.JoinInTurn(p, JobMaker.MakeJob(pray, at, place), sent)")
          && Code("Camps/CampRound3.cs").Contains("c.JoinInTurn(p, job, sent);") && Code("Gods/World/GodCamps.cs").Contains("c.JoinInTurn(p, job, order);"),
            "the rites, the kneeling, the dance and the pilgrims' prayers joined in turn");
        string idle = Code("Visitors/IdleHours.cs");
        C(idle.Contains("if (camp != null) return camp.StintHolds(p, d);"), "the visitors' own stints borrowed by a camper hold by the camp's rules");
        C(idle.Contains("if (job is LordJob_FeastGuests) return IdleGroup.Feast;") && idle.Contains("job is LordJob_Messenger || job is LordJob_MatchEscort || job is LordJob_Parley || job is LordJob_WardParty || job is LordJob_FealtyOath"),
            "feast guests and the parties waiting at the gate fill their idle hours");
        C(IdleHoursMath.Reach(IdleGroup.Waiting, IdleRole.Plain) <= 6f && IdleHoursMath.Reach(IdleGroup.Feast, IdleRole.Plain) > IdleHoursMath.Reach(IdleGroup.Waiting, IdleRole.Plain),
            "a party at the gate keeps within a few steps of it");
        C(IdleHoursMath.ForWaiting(IdleDoing.Chat) && IdleHoursMath.ForWaiting(IdleDoing.Snack) && !IdleHoursMath.ForWaiting(IdleDoing.Walk) && !IdleHoursMath.ForWaiting(IdleDoing.Read)
          && !IdleHoursMath.ForWaiting(IdleDoing.Pray), "they wait at the gate: what can be done where they stand");
        var wf = new IdleFacts { group = IdleGroup.Waiting, role = IdleRole.Plain, age = 2, hour = 14, temperature = 20f, canTalk = true, canHandle = true, canSee = true };
        C(IdleHoursMath.NotFor(IdleDoing.Walk, wf) != null && IdleHoursMath.NotFor(IdleDoing.Chat, wf) == null && IdleHoursMath.NotFor(IdleDoing.Sleep, wf) == null,
            "a party waiting the night at the gate sleeps on the ground there");
        C(IdleHoursMath.FillChance(IdleGroup.Waiting, 12) < IdleHoursMath.FillChance(IdleGroup.GameVisit, 12) && IdleHoursMath.FillChance(IdleGroup.Feast, 12) > 0f, "a party at the gate stands and waits part of the time");
        string visit = Code("Visitors/VisitorWork.cs");
        C(visit.Contains("return NpcRhythms.PartOf(p) == CampHour.Night && level < 0.8f;") && visit.Contains("!Takes(p, work)") && visit.Contains("!VisitorWork.Takes(pawn, VisitorWork.Fire)"),
            "Rimfolk's visitors lie down, work and sit by their fire by their own hours, not all at once");
        C(Code("Missions/Hosting.cs").Contains("return NpcRhythms.PartOf(p) == CampHour.Night && level < 0.7f;"), "hosted guests (feasts, envoys, callers) go to bed at their own night");
        C(Regex.IsMatch(rhythm, @"private void WakeWatch\(Snapshot s\)[\s\S]*?NpcRhythmMath\.WakeForWatch[\s\S]*?OnWatchNow\(p, hour\)[\s\S]*?RestUtility\.WakeUp\(p\);"),
            "the next watcher is woken for their turn once rested enough");
        C(Regex.IsMatch(rhythm, @"internal void FireTended[\s\S]*?QWSweep\.Embers\([\s\S]*?FleckMaker\.ThrowSmoke"), "the fire built up shows Quiet Wonders' embers, the game's smoke without it");
        string defs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampRhythm.xml"));
        foreach (Match m in Regex.Matches(defs, @"<reportString>([^<]+)</reportString>"))
            C(m.Groups[1].Value.EndsWith(".") && !m.Groups[1].Value.Contains("—") && m.Groups[1].Value.Length < 40, $"a plain report: {m.Groups[1].Value}");
        foreach (var def in new[] { "Rimfolk_CampTalk", "Rimfolk_CampStories", "Rimfolk_CampListen", "Rimfolk_CampKeepWatch", "Rimfolk_CampWalkRound", "Rimfolk_CampTendFire" })
            C(defs.Contains("<defName>" + def + "</defName>") && rhythm.Contains("public static JobDef " + def + ";"), $"{def} is defined and read");
        string pool = File.ReadAllText(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_CampDay_Lines.xml"));
        foreach (var tag in new[] { "talk", "stories", "watch", "walk", "fire" })
            C(Regex.Matches(pool, @"<li>\[" + tag + @"\]").Count >= 3, $"lines for [{tag}]");
        C(!Regex.IsMatch(pool, @"\[(walk|watch|fire)\][^<]*\{OTHER"), "the lines said to nobody in particular name nobody");
        return n;
    }

    private static int[] Others(CampDoing d, int count)
    {
        var o = new int[NpcRhythmMath.Count];
        o[(int)d] = count;
        return o;
    }

    // ---------------- The simulation ----------------

    internal sealed class Sim
    {
        public string name;
        public int seed;
        public RhythmTraits traits;
        public NpcRhythm rhythm;
        public bool child, bestCook, worn;
        public float aptLabour, aptTalk, aptCook;
        public float food, rest;
        public CampDoing doing = CampDoing.None;
        public int until, jobEnds;
        public CampDoing[] byQuarter = new CampDoing[0];
    }

    /// <summary>
    /// Six grown-ups and two children at a camp that stands, over three days in steps of five minutes: each one's need
    /// for food and rest goes down awake and up asleep or at a meal; asleep they sleep on until rested (woken for their
    /// turn at the watch once rested enough); at the end of each of their jobs (half an hour to an hour) they decide as
    /// the game side does (their need and turn, what they are about if it holds, else a weighted choice). The day's work
    /// is what the game offers an ordinary camp (CampWorkdayTests.OrdinaryHours: the land's share, their bench, beasts,
    /// garden and the camp's keeping, by the hours each takes), used up by the hours they put in; supper is cooked once a
    /// day. Five camps, each with its own luck: what must always hold is checked in each, what shows over time (the cook,
    /// the industrious) over all of them.
    /// </summary>
    internal sealed class CampRun
    {
        public List<Sim> people;
        public int decisions, nones, fireFallbacks;
    }

    internal const int SimDays = 3, SimStartHour = 6;

    /// <summary>A camp's days as above; <paramref name="hoursFor"/>: the hours of work the camp has on each day (0, 1, 2), the ordinary camp's when null.</summary>
    internal static CampRun Camp(int luck, Func<int, double> hoursFor = null)
    {
        hoursFor ??= CampWorkdayTests.OrdinaryHours;
        var rng = new Random(luck);
        var people = new List<Sim>
        {
            new Sim { name = "Aldo (cook)", seed = 1101, bestCook = true, aptCook = 1.4f, aptLabour = 0.9f, aptTalk = 1f },
            new Sim { name = "Bea (industrious hunter)", seed = 1203, traits = new RhythmTraits { industry = 2 }, aptLabour = 1.5f, aptTalk = 0.8f },
            new Sim { name = "Cato (lazy)", seed = 1307, traits = new RhythmTraits { industry = -1 }, aptLabour = 0.8f, aptTalk = 1f, worn = true },
            new Sim { name = "Dara (night owl)", seed = 1409, traits = new RhythmTraits { nightOwl = true }, aptLabour = 1.1f, aptTalk = 1.1f },
            new Sim { name = "Edda (kind)", seed = 1511, traits = new RhythmTraits { social = 1 }, aptLabour = 1f, aptTalk = 1.4f },
            new Sim { name = "Finn (recluse)", seed = 1613, traits = new RhythmTraits { social = -1 }, aptLabour = 1.2f, aptTalk = 0.8f },
            new Sim { name = "Gil (child)", seed = 1717, child = true },
            new Sim { name = "Hana (child)", seed = 1819, child = true }
        };
        foreach (var p in people)
        {
            p.rhythm = NpcRhythmMath.Of(p.seed, p.traits);
            p.food = 0.6f + (float)rng.NextDouble() * 0.3f;
            p.rest = 0.7f;
            p.byQuarter = new CampDoing[SimDays * 24 * 4];
        }
        const int step = 5;
        int steps = SimDays * 24 * 60 / step;
        var run = new CampRun { people = people };
        double labourLeft = 0;
        int lastLabourDay = -1, cookedDay = -1;
        var adults = people.Where(p => !p.child).OrderBy(p => p.seed).ToList();
        var others = new int[NpcRhythmMath.Count];
        for (int s = 0; s < steps; s++)
        {
            int minute = SimStartHour * 60 + s * step;
            int dayN = minute / (24 * 60);
            float hour = minute % (24 * 60) / 60f;
            int tick = minute * NpcRhythmMath.TicksPerHour / 60;
            if (dayN != lastLabourDay)
            {
                lastLabourDay = dayN;
                labourLeft = hoursFor(dayN);
            }
            // Needs.
            foreach (var p in people)
            {
                float h = step / 60f;
                if (p.doing == CampDoing.Sleep) p.rest = Math.Min(1f, p.rest + 0.14f * h);
                else if (p.doing == CampDoing.Rest) p.rest = Math.Min(1f, p.rest + 0.06f * h);
                else p.rest = Math.Max(0f, p.rest - (p.doing == CampDoing.Labour || p.doing == CampDoing.Watch ? 0.07f : 0.05f) * h);
                p.food = Math.Max(0f, p.food - 0.055f * h);
            }
            foreach (var p in people)
            {
                bool turn = !p.child && NpcRhythmMath.OnWatch(adults.IndexOf(p), adults.Count, (int)hour, dayN);
                // Asleep, they sleep on until rested, as the game's own lying down does; woken for their turn at the watch
                // once rested enough (the camp's own waking of the next watcher).
                bool woken = turn && p.doing == CampDoing.Sleep && p.rest > NpcRhythmMath.WakeForWatch;
                if (!woken && (tick < p.jobEnds || (p.doing == CampDoing.Sleep && p.rest < 0.9f))) continue;
                Array.Clear(others, 0, others.Length);
                foreach (var o in people)
                    if (o != p && o.doing != CampDoing.None)
                        others[(int)o.doing]++;
                var part = NpcRhythmMath.PartOf(hour, p.rhythm);
                var f = new CamperFacts
                {
                    seed = p.seed, part = part, child = p.child, living = true, food = p.food, rest = p.rest, temperature = 16f,
                    industry = p.traits.industry, social = p.traits.social, aptBuild = 1f, aptCook = p.child ? 0f : p.aptCook > 0 ? p.aptCook : 0.8f,
                    aptCraft = 1f, aptAnimals = 1f, aptFight = 1f, aptTalk = p.child ? 0f : p.aptTalk, aptLabour = p.aptLabour, canHaul = !p.child,
                    bestCook = p.bestCook, cookDue = cookedDay != dayN && (int)hour >= 16, toDress = false, labourOpen = labourLeft > 0.01,
                    choresWaiting = rng.NextDouble() < 0.3, fire = true, herd = true, children = people.Any(o => o.child && o != p && o.doing != CampDoing.Sleep),
                    companions = !p.child && people.Any(o => o != p && !o.child && NpcRhythmMath.Leisure(o.doing) && o.doing != CampDoing.None),
                    worn = p.worn, weapon = true, others = (int[])others.Clone()
                };
                var need = NpcRhythmMath.Need(f, p.rhythm, true, turn);
                CampDoing next;
                int lengthMin;
                if (need != CampDoing.None)
                {
                    next = need;
                    lengthMin = need == CampDoing.Eat ? (int)(25 * p.rhythm.pace) : 60;
                    if (need == CampDoing.Eat) p.food = Math.Min(1f, p.food + 0.5f);
                    p.until = tick;
                }
                else
                {
                    run.decisions++;
                    if (p.doing != CampDoing.None && p.doing != CampDoing.Eat && p.doing != CampDoing.Sleep && p.doing != CampDoing.Watch && NpcRhythmMath.Keeps(p.doing, p.until, tick, f))
                        next = p.doing;
                    else
                    {
                        var w = NpcRhythmMath.Weights(f);
                        if (p.doing != CampDoing.None) w[(int)p.doing] *= NpcRhythmMath.Again(p.doing, f);
                        next = NpcRhythmMath.Pick(w, rng.NextDouble());
                        if (next == CampDoing.None && part != CampHour.Night)
                        {
                            next = CampDoing.Fire;
                            run.fireFallbacks++;
                        }
                        if (next == CampDoing.None) run.nones++;
                        p.until = tick + NpcRhythmMath.HoldTicks(next, rng.NextDouble());
                    }
                    lengthMin = 30 + rng.Next(31);
                    if (next == CampDoing.Labour) labourLeft -= lengthMin / 60.0;
                    if (next == CampDoing.Cook && f.cookDue) cookedDay = dayN;
                }
                p.doing = next;
                p.jobEnds = tick + lengthMin * NpcRhythmMath.TicksPerHour / 60;
            }
            if (minute % 15 == 0)
            {
                int q = (minute - SimStartHour * 60) / 15;
                if (q >= 0 && q < people[0].byQuarter.Length)
                    foreach (var p in people)
                        p.byQuarter[q] = p.doing;
            }
        }
        return run;
    }

    private static int Simulate(Action<bool, string> C, bool print)
    {
        int n = 0;
        void Check(bool ok, string what)
        {
            n++;
            C(ok, "a camp's days: " + what);
        }
        var runs = new[] { 20261202, 7, 99, 4242, 31337 }.Select(l => Camp(l)).ToList();

        // What they did, hour by hour, for the notes and the lead (RIMFOLK_RHYTHM_SAMPLE=1).
        if (print)
        {
            Console.WriteLine("A camp's second day (each hour from six in the morning):");
            for (int h = 0; h < 24; h++)
            {
                int q = (24 + h) * 4;
                Console.WriteLine($"  {(SimStartHour + h) % 24,2}:00  " + string.Join(", ", runs[0].people.Select(p => p.name.Split(' ')[0] + " " + p.byQuarter[q])));
            }
        }

        // Days two and three (the first is still settling into its rhythm).
        int from = 24 * 4, to = SimDays * 24 * 4;
        int HourOfQuarter(int q) => (SimStartHour + q / 4) % 24;
        int Count(Sim p, CampDoing d) => Enumerable.Range(from, to - from).Count(q => p.byQuarter[q] == d);
        int cookByCook = 0, cookByOthers = 0, labourBea = 0, labourCato = 0, watchedHours = 0, watchHours = 0;
        foreach (var run in runs)
        {
            var people = run.people;
            var adults = people.Where(p => !p.child).ToList();
            // They don't all switch on the same hour: the hour each first lies down for the night, and gets up.
            var bedHours = adults.Select(p => Enumerable.Range(from + 12 * 4, 24 * 4).FirstOrDefault(q => q < to && p.byQuarter[q] == CampDoing.Sleep))
                .Where(q => q > 0).Select(HourOfQuarter).ToList();
            Check(bedHours.Distinct().Count() >= 3, $"they lie down for the night over several hours ({string.Join(", ", bedHours)})");
            var upHours = adults.Select(p => Enumerable.Range(from, 24 * 4).FirstOrDefault(q => q > from && p.byQuarter[q - 1] == CampDoing.Sleep && p.byQuarter[q] != CampDoing.Sleep
                                                                                              && p.byQuarter[q] != CampDoing.Watch))
                .Where(q => q > 0).Select(HourOfQuarter).ToList();
            Check(upHours.Distinct().Count() >= 2, $"and get up over several hours ({string.Join(", ", upHours)})");
            int maxSwitch = 0;
            for (int q = from + 1; q < to; q++) maxSwitch = Math.Max(maxSwitch, adults.Count(p => p.byQuarter[q] != p.byQuarter[q - 1]));
            Check(maxSwitch < adults.Count, $"never all of them switching in the same quarter hour (at most {maxSwitch} of {adults.Count})");
            // Something to do the whole stay: almost never left to wander.
            Check(run.decisions > 300 && run.nones <= run.decisions / 50, $"they never run out of things to do ({run.nones} wanders in {run.decisions} choices)");
            Check(run.fireFallbacks <= run.decisions / 10, $"the fire as a last resort is seldom needed ({run.fireFallbacks} in {run.decisions})");
            // Variety: by day and of an evening, the grown-ups are at different things.
            double Variety(Func<int, bool> hours) =>
                Enumerable.Range(from, to - from).Where(q => hours(HourOfQuarter(q))).Average(q => adults.Select(p => p.byQuarter[q]).Distinct().Count());
            double dayVariety = Variety(h => h >= 9 && h < 16), eveVariety = Variety(h => h >= 19 && h < 21);
            Check(dayVariety >= 2.5, $"by day they're at different things ({dayVariety:0.0} at once on average)");
            Check(eveVariety >= 2.5, $"of an evening too ({eveVariety:0.0})");
            var kinds = adults.SelectMany(p => Enumerable.Range(from, to - from).Select(q => p.byQuarter[q])).Distinct().ToList();
            Check(kinds.Count >= 12, $"they do a dozen kinds of thing ({string.Join(", ", kinds)})");
            foreach (var c in people.Where(p => p.child))
                Check(c.byQuarter.All(d => d != CampDoing.Labour && d != CampDoing.Build && d != CampDoing.Watch && d != CampDoing.Cook && d != CampDoing.Chores),
                    $"{c.name} plays, listens, sits and rests, never works");
            Check(people.Where(p => p.child).Sum(p => Count(p, CampDoing.Play)) > 0, "the children play");
            foreach (var p in people)
                Check(Count(p, CampDoing.Sleep) >= 16 && p.byQuarter.Any(d => d == CampDoing.Eat), $"{p.name} sleeps and eats");
            Check(adults.Count(p => Count(p, CampDoing.Watch) > 0) >= 3, "the turns at the watch go round");
            var dara = people[3];
            Check(Enumerable.Range(from, to - from).Any(q => HourOfQuarter(q) == 1 && dara.byQuarter[q] != CampDoing.Sleep), "the night owl is up at one in the morning");
            cookByCook += Count(people[0], CampDoing.Cook);
            cookByOthers += adults.Skip(1).Sum(p => Count(p, CampDoing.Cook));
            labourBea += Count(people[1], CampDoing.Labour);
            labourCato += Count(people[2], CampDoing.Labour);
            foreach (int h in new[] { 22, 1, 4 })
                for (int dayStart = from; dayStart < to; dayStart += 24 * 4)
                {
                    watchHours++;
                    if (Enumerable.Range(dayStart, 24 * 4).Where(q => HourOfQuarter(q) == h).Any(q => adults.Any(p => p.byQuarter[q] == CampDoing.Watch))) watchedHours++;
                }
        }
        Check(cookByCook > 0 && cookByOthers < cookByCook, $"the best cook cooks the supper most days ({cookByCook} quarters against {cookByOthers} by the others)");
        Check(labourBea > labourCato, $"the industrious hunter works more than the lazy one ({labourBea} against {labourCato} quarters)");
        Check(watchedHours >= watchHours * 3 / 4, $"someone keeps watch at ten, one and four most nights ({watchedHours} of {watchHours})");
        return n;
    }
}
