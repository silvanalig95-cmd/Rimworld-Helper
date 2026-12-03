using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Camps that do real work through the day (the player's report, 3 December 2026: "camps are still just all chilling out
/// and doing nothing most of the time, they feel very hollow and could be taking many actual ingame actions instead";
/// Camps/CampWorkdayMath.cs, CampWorkday.cs, CampMake.cs): the land's share spread over the stay, a calling's work by the
/// hours, the bench's real recipes from their own materials, supper cooked as meals they eat, their beasts milked, shorn
/// and trained, a garden on a long stay, the camp kept (fires refuelled with their wood, the ground swept, worn pieces
/// mended), a game of their own in the evenings. A stay of an ordinary camp worked through by the game's rules, before
/// and after, and its days simulated with each camper deciding for themselves (NpcRhythmTests.Camp): a typical grown-up
/// now spends most of their working hours at real work, and the land's limits hold.
/// </summary>
public static class CampWorkdayTests
{
    // ---------------- The ordinary camp ----------------

    /// <summary>
    /// An ordinary camp: six grown-ups and two children of a gathering people (gathering is the commonest calling of the
    /// camp kinds, and like most they have no task of their own to fill their day), of the medieval age, staying seven days
    /// at a wood's edge with 150 trees and 30 wild plants ripe within their reach and no rock or water; a fire and two
    /// torches, a woodpile and a crafting spot; three pack beasts, one of them in milk; ordinary soil for a garden of rice
    /// (the game's quickest crop).
    /// </summary>
    internal sealed class Ordinary
    {
        public int hands = 6, people = 8;
        public float days = 7f;
        public int trees = 150, plants = 30;
        public int fuelBuildings = 3;
        public bool woodpile = true, bench = true;
        /// <summary>Logs a tree gives, the wood the fire and torches burn a day (a campfire 10, a torch 2).</summary>
        public int logsPerTree = 25, burn = 14;
        /// <summary>A wooden piece (a bow, a spear, a club) and a piece of cloth or leather (a shirt, a hat, tribal wear), as the game makes them: material and work.</summary>
        public int woodPiece = 45, clothPiece = 50;
        public float woodWork = 7000f, clothWork = 4000f;
        public int beasts = 3, inMilk = 1;
        public float fertility = 1f, cropDays = 3f;
        public int filth = 8;
    }

    /// <summary>What a day of the stay gives: the facts of the day's work, its hours and what came of it.</summary>
    internal sealed class StayDay
    {
        public int day;
        public WorkdayFacts facts;
        public float hours;
        public int chopShare, gatherShare, woodHave, cloth, made, meals, milk, harvest;
    }

    /// <summary>
    /// The ordinary camp's stay day by day, by the game's rules after the change (<paramref name="after"/>) or before it: the
    /// land's share, the felling for their wood, the bench at work while materials last, their beasts, the garden, the
    /// camp's keeping. Before: a few pieces of work a day for the whole camp, the land taken at the calling's rate with no
    /// share held to, a piece made every other day, nothing else.
    /// </summary>
    internal static List<StayDay> Stay(Ordinary o, bool after)
    {
        var list = new List<StayDay>();
        int felled = 0, gathered = 0, madeLying = 0;
        int wood = CampWorkdayMath.WoodStock(o.hands, o.days), cloth = after ? CampWorkdayMath.WorkStock(o.hands, o.days) : 0;
        int wanted = CampWorkdayMath.WoodWanted(o.fuelBuildings, o.woodpile, o.bench);
        bool garden = after && o.days >= CampWorkdayMath.GardenFrom && CampWorkdayMath.GardenFits(o.cropDays, o.fertility, o.days);
        int ripeDay = garden ? (int)Math.Ceiling(CampWorkdayMath.RipeIn(o.cropDays, o.fertility)) : -1;
        int cells = CampWorkdayMath.GardenCells(o.hands);
        for (int d = 0; d < (int)o.days; d++)
        {
            float left = o.days - d;
            var day = new StayDay { day = d };
            var f = new WorkdayFacts { hands = o.hands };
            if (after)
            {
                day.chopShare = CampWorkdayMath.LandShare(CampLabour.Chop, o.trees - felled, felled, d, left);
                f.chops = Math.Min(day.chopShare, CampWorkdayMath.DayCount(CampLabour.Chop, false, 0f, o.hands, -1, 0.5)
                                                 + CampWorkdayMath.WoodTrees(wood, wanted, o.logsPerTree));
                day.gatherShare = CampWorkdayMath.LandShare(CampLabour.Gather, o.plants - gathered, gathered, d, left);
                f.gathers = CampWorkdayMath.DayCount(CampLabour.Gather, true, 0f, o.hands, day.gatherShare, 0.5);
            }
            else
            {
                f.chops = CampDayMath.Roll(CampDayMath.PerDay(CampLabour.Chop, false, 0f, o.hands), 0.5);
                f.gathers = Math.Min(o.plants - gathered, CampDayMath.Roll(CampDayMath.PerDay(CampLabour.Gather, true, 0f, o.hands), 0.5));
            }
            felled += f.chops;
            gathered += f.gathers;
            wood += f.chops * o.logsPerTree - o.burn;
            if (after)
            {
                // The bench through the working day while there is something to make it of: a wooden piece from the wood they
                // keep beyond their fire's, a piece of cloth from what they brought; the last piece left unfinished for tomorrow.
                float hoursLeft = CampWorkdayMath.WorkHours, work = 0f;
                int makes = 0;
                bool woodTurn = true;
                while (hoursLeft > 0f && madeLying < CampWorkdayMath.MadeCap(o.hands))
                {
                    bool woodOk = wood - 12 * o.fuelBuildings >= o.woodPiece, clothOk = cloth >= o.clothPiece;
                    if (!woodOk && !clothOk) break;
                    bool useWood = woodOk && (woodTurn || !clothOk);
                    woodTurn = !woodTurn;
                    float w = useWood ? o.woodWork : o.clothWork;
                    if (useWood) wood -= o.woodPiece;
                    else cloth -= o.clothPiece;
                    makes++;
                    madeLying++;
                    work += w;
                    hoursLeft -= w / CampWorkdayMath.TicksPerHour;
                }
                f.makes = makes;
                f.makeWork = makes > 0 ? work / makes : 0f;
                day.made = makes;
                f.fullBeasts = d % 2 == 0 ? o.inMilk : 0;
                day.milk = f.fullBeasts * 12;
                f.toTrain = o.beasts;
                if (garden)
                {
                    if (d == 0) f.sow = cells;
                    if (d == ripeDay) f.reap = cells;
                    f.garden = d > 0 && d < ripeDay;
                    day.harvest = f.reap * 6;
                }
                f.refuels = d % 5 < 2 ? 2 : 1;
                f.worn = d % 3 == 0 ? 1 : 0;
                f.filth = o.filth;
                day.meals = CampWorkdayMath.MealsWanted(o.people, 0, 0);
            }
            else
            {
                f.makes = d % 2 == 0 ? 1 : 0;
                f.makeWork = 2500f;
                day.made = f.makes;
            }
            day.woodHave = wood;
            day.cloth = cloth;
            day.facts = f;
            day.hours = CampWorkdayMath.DayHours(f);
            list.Add(day);
        }
        return list;
    }

    /// <summary>The hours of work the ordinary camp has on the simulation's days (0, 1, 2: the stay's second to fourth day).</summary>
    internal static double OrdinaryHours(int simDay) => Stay(new Ordinary(), true)[Math.Min(6, simDay + 1)].hours;

    /// <summary>The same before the change.</summary>
    internal static double BeforeHours(int simDay) => Stay(new Ordinary(), false)[Math.Min(6, simDay + 1)].hours;

    /// <summary>Real work: at the camp's work, the chores, cooking, building, the market, the beasts, mending their gear.</summary>
    internal static bool Real(CampDoing d) => d == CampDoing.Labour || d == CampDoing.Chores || d == CampDoing.Cook || d == CampDoing.Build
                                              || d == CampDoing.Market || d == CampDoing.Animals || d == CampDoing.Mend;

    /// <summary>A grown-up's working hours (seven to noon, one to five) on the simulation's days two and three, by quarter.</summary>
    private static IEnumerable<int> WorkQuarters()
    {
        for (int q = 24 * 4; q < NpcRhythmTests.SimDays * 24 * 4; q++)
        {
            int hour = (NpcRhythmTests.SimStartHour + q / 4) % 24;
            if (hour >= 7 && hour < 17 && hour != 12) yield return q;
        }
    }

    internal sealed class DayShares
    {
        public List<double> real = new List<double>(), labour = new List<double>();
        public double Median(List<double> l) => l.OrderBy(x => x).ElementAt(l.Count / 2);
        public NpcRhythmTests.CampRun first;
    }

    internal static DayShares Shares(Func<int, double> hoursFor)
    {
        var s = new DayShares();
        foreach (int luck in new[] { 20261202, 7, 99, 4242, 31337 })
        {
            var run = NpcRhythmTests.Camp(luck, hoursFor);
            s.first ??= run;
            foreach (var p in run.people.Where(p => !p.child))
            {
                var qs = WorkQuarters().ToList();
                s.real.Add(qs.Count(q => Real(p.byQuarter[q])) / (double)qs.Count);
                s.labour.Add(qs.Count(q => p.byQuarter[q] == CampDoing.Labour) / (double)qs.Count);
            }
        }
        return s;
    }

    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "camp workday: " + what);
        }

        // ---------------- The land's share ----------------

        C(CampWorkdayMath.FromLand(CampLabour.Chop) && CampWorkdayMath.FromLand(CampLabour.Gather) && !CampWorkdayMath.FromLand(CampLabour.Craft)
          && !CampWorkdayMath.FromLand(CampLabour.Fish), "felling, hunting, mining and gathering take from the land; the bench and the catch don't");
        C(CampWorkdayMath.LandShare(CampLabour.Craft, 10, 0, 0f, 5f) == -1, "work that doesn't take from the land has no share");
        C(CampWorkdayMath.LandShare(CampLabour.Chop, 100, 0, 0f, 5f) == 4, "a fifth of a hundred trees over five days: four a day");
        C(CampWorkdayMath.LandShare(CampLabour.Chop, 80, 20, 5f, 5f) == 0, "the stay's share felled: no more trees");
        C(CampWorkdayMath.LandShare(CampLabour.Gather, 0, 3, 1f, 3f) == 0, "nothing ripe left: nothing to gather");
        C(CampWorkdayMath.LandShare(CampLabour.Gather, 3, 0, 0f, 1f) <= 3, "never more than stands");
        C(CampWorkdayMath.LandShare(CampLabour.Mine, 500, 0, 0f, 4f) == 12, "rock by the days: twelve cells a day");

        // ---------------- A calling by the hours ----------------

        C(CampWorkdayMath.DayCount(CampLabour.Chop, true, 0f, 6, -1, 0.5) == 30, "six woodcutters give their calling five hours each: thirty trees, the land allowing");
        C(CampWorkdayMath.DayCount(CampLabour.Chop, true, 0f, 6, 4, 0.5) == 4, "held to the land's share");
        C(CampWorkdayMath.DayCount(CampLabour.Gather, true, 0f, 6, -1, 0.5) >= 80, "gatherers by the hours: a plant takes a third of an hour");
        C(CampWorkdayMath.DayCount(CampLabour.Chop, false, 0f, 6, -1, 0.5) == CampDayMath.Roll(CampDayMath.PerDay(CampLabour.Chop, false, 0f, 6), 0.5),
          "work that isn't their calling at the camp's common rate");
        C(CampWorkdayMath.DayCount(CampLabour.Hunt, true, 0f, 0, -1, 0.5) == 0, "no hands, no work");
        C(CampWorkdayMath.WoodWanted(3, true, true) == 126 && CampWorkdayMath.WoodWanted(1, false, false) == 12, "wood kept by them: a day's burning for each fire, a woodpile's fill, some for the bench");
        C(CampWorkdayMath.WoodTrees(150, 126, 25) == 0 && CampWorkdayMath.WoodTrees(76, 126, 25) == 2 && CampWorkdayMath.WoodTrees(0, 126, 25) == 3,
          "trees felled for wood as it runs short, three at most on a day");

        // ---------------- Making ----------------

        C(CampWorkdayMath.OneStint(3000f, 1f) && !CampWorkdayMath.OneStint(10000f, 1f) && !CampWorkdayMath.OneStint(0f, 1f), "a short piece in one go, a long one left unfinished and taken up again");
        C(CampWorkdayMath.MadeCap(6) == 21 && CampWorkdayMath.MadeCap(0) == 6, "things made and lying unsold: a few and three for each grown-up");
        C(CampWorkdayMath.MakeOpen(true, true, 3, 6) && !CampWorkdayMath.MakeOpen(true, true, 21, 6) && !CampWorkdayMath.MakeOpen(false, true, 0, 6)
          && !CampWorkdayMath.MakeOpen(true, false, 0, 6), "the bench works while it stands, materials last and their stock isn't full");
        C(CampWorkdayMath.ValueCap(true) > CampWorkdayMath.ValueCap(false), "a workshop of their trade makes finer pieces to sell");
        C(CampWorkdayMath.OfTheirAge(2, 2) && CampWorkdayMath.OfTheirAge(3, 3) && !CampWorkdayMath.OfTheirAge(4, 3) && CampWorkdayMath.OfTheirAge(2, 0),
          "things of their own age or before");
        C(CampWorkdayMath.WorkStock(6, 7f) == 500 && CampWorkdayMath.WorkStock(1, 1f) == 40 && CampWorkdayMath.WorkStock(3, 4f) == 180, "the materials they bring by hands and days, a few stacks at most");
        C(CampWorkdayMath.WoodStock(6, 7f) == 150 && CampWorkdayMath.WoodStock(1, 1f) == 25, "and a bundle of wood");

        // ---------------- Supper, beasts, the garden, the camp ----------------

        C(CampWorkdayMath.MealsWanted(8, 0, 0) == 16 && CampWorkdayMath.MealsWanted(8, 6, 4) == 6 && CampWorkdayMath.MealsWanted(2, 9, 9) == 0, "two meals each, less what they carry and what lies cooked");
        float tame = CampWorkdayMath.TrainChance(0.3f, 0.1f, false), wild = CampWorkdayMath.TrainChance(0.3f, 0.9f, false), bonded = CampWorkdayMath.TrainChance(0.3f, 0.9f, true);
        C(tame > wild && bonded > wild && bonded <= 0.95f && CampWorkdayMath.TrainChance(0f, 1f, false) >= 0.05f, "training takes better with a tamer beast and one bonded to them");
        C(CampWorkdayMath.TrainDue(3, 4) && !CampWorkdayMath.TrainDue(4, 4), "a beast trained once a day");
        C(CampWorkdayMath.HerdOpen(1, 0) && CampWorkdayMath.HerdOpen(0, 2) && !CampWorkdayMath.HerdOpen(0, 0), "work with the beasts while one is full or has something to learn");
        C(Math.Abs(CampWorkdayMath.RipeIn(3f, 1f) - 5.56f) < 0.05f && CampWorkdayMath.RipeIn(3f, 1.4f) < CampWorkdayMath.RipeIn(3f, 1f), "rice ripens in five and a half days, sooner on rich soil (plants grow by day only)");
        C(CampWorkdayMath.GardenFits(3f, 1f, 7f) && !CampWorkdayMath.GardenFits(3f, 1f, 6f) && !CampWorkdayMath.GardenFits(5.8f, 1f, 9f) && !CampWorkdayMath.GardenFits(0f, 1f, 30f),
          "a garden only when the crop ripens before they go");
        C(CampWorkdayMath.GardenCells(1) == 4 && CampWorkdayMath.GardenCells(3) == 8 && CampWorkdayMath.GardenCells(10) == 12, "a few cells, two for each grown-up, a dozen at most");
        C(CampWorkdayMath.RefuelDue(0.3f, true) && !CampWorkdayMath.RefuelDue(0.3f, false) && !CampWorkdayMath.RefuelDue(0.7f, true), "a fire refuelled below half, with their own wood");
        C(CampWorkdayMath.BackstopBelow < CampWorkdayMath.RefuelBelow, "the fire keeps itself only far below the mark, so it is refuelled by hand first");
        var order = CampWorkdayMath.After(w => w == CampLabour.Garden ? 8 : w == CampLabour.Herd ? 2 : w == CampLabour.Craft ? 5 : 0);
        C(order.Take(3).SequenceEqual(new[] { CampLabour.Garden, CampLabour.Craft, CampLabour.Herd }) && order.Skip(3).SequenceEqual(new[] { CampLabour.Keep, CampLabour.Mend, CampLabour.Haul }),
          "after the land: the work they're best at among bench, beasts and garden, then keeping the camp, mending, hauling");
        C(!CampWorkdayMath.After(w => w == CampLabour.Herd ? -1 : 3).Contains(CampLabour.Herd), "never work they can't do");

        // ---------------- The hours of a day ----------------

        C(Math.Abs(CampWorkdayMath.DayHours(new WorkdayFacts { chops = 2 }) - 3f) < 0.01f, "a tree an hour, its logs carried in");
        C(CampWorkdayMath.DayHours(new WorkdayFacts { makes = 1, makeWork = 10000f }) > CampWorkdayMath.DayHours(new WorkdayFacts { makes = 1, makeWork = 2000f }), "the bench by the game's own work for each piece");
        C(CampWorkdayMath.DayHours(new WorkdayFacts { ownTask = 3f }) >= 3f && CampWorkdayMath.DayHours(new WorkdayFacts()) == 0f, "their own task's hours, nothing for nothing");

        // ---------------- A stay of an ordinary camp ----------------

        var o = new Ordinary();
        var stay = Stay(o, true);
        var before = Stay(o, false);
        int felled = stay.Sum(d => d.facts.chops), gathered = stay.Sum(d => d.facts.gathers);
        C(felled <= CampDayMath.StayCap(CampLabour.Chop, o.trees, o.days), $"the stay fells no more than the land's share ({felled} of {o.trees} trees, a fifth at most)");
        C(gathered <= CampDayMath.StayCap(CampLabour.Gather, o.plants, o.days), $"and gathers no more than its share ({gathered} of {o.plants} plants)");
        C(stay.All(d => d.facts.chops <= Math.Max(1, (int)Math.Ceiling(CampDayMath.StayCap(CampLabour.Chop, o.trees, o.days) / 1f))) && stay.Last().facts.gathers > 0,
          "spread over the stay: still something to gather on the last day");
        int beforeGathered = before.Sum(d => d.facts.gathers);
        C(beforeGathered > CampDayMath.StayCap(CampLabour.Gather, o.plants, o.days), $"before, the gathering took every plant within reach ({beforeGathered} of {o.plants})");
        C(stay.All(d => d.woodHave > 0), "their wood never runs out: felled for the fire and the bench");
        C(stay.Skip(1).All(d => d.hours >= 2.5f * before[d.day].hours || before[d.day].hours == 0f) || stay.Skip(1).Sum(d => d.hours) >= 2.5f * before.Skip(1).Sum(d => d.hours),
          $"far more work a day than before ({stay.Skip(1).Average(d => d.hours):0.0} hours against {before.Skip(1).Average(d => d.hours):0.0})");
        C(stay.Sum(d => d.made) >= 10 && stay.Sum(d => d.made) <= CampWorkdayMath.MadeCap(o.hands), $"pieces made at their bench over the stay ({stay.Sum(d => d.made)}), never more than they keep");
        C(stay.Any(d => d.facts.sow > 0) && stay.Any(d => d.facts.reap > 0) && stay.FindIndex(d => d.facts.reap > 0) <= (int)o.days - 1,
          "a garden sown on the first day and harvested before they go");
        C(stay.All(d => d.facts.toTrain > 0) && stay.Count(d => d.facts.fullBeasts > 0) >= 3 && stay.All(d => d.facts.refuels > 0), "their beasts and their fire seen to every day");

        // ---------------- Their days, each deciding for themselves ----------------

        var afterShares = Shares(OrdinaryHours);
        var beforeShares = Shares(BeforeHours);
        double realAfter = afterShares.Median(afterShares.real), realBefore = beforeShares.Median(beforeShares.real);
        double labourAfter = afterShares.Median(afterShares.labour), labourBefore = beforeShares.Median(beforeShares.labour);
        C(realAfter >= 0.5, $"a typical grown-up spends most of their working hours at real work ({realAfter:P0} of them)");
        C(realAfter >= realBefore + 0.08, $"more than before ({realBefore:P0} with the work the game offered then)");
        C(labourAfter > labourBefore, $"at the camp's work itself more than before ({labourAfter:P0} against {labourBefore:P0})");
        C(afterShares.real.Count(x => x >= 0.4) >= afterShares.real.Count * 3 / 4, "and hardly anyone idles through the day");
        foreach (var run in new[] { afterShares.first })
        {
            var evening = run.people.Where(p => !p.child).SelectMany(p => Enumerable.Range(24 * 4, 24 * 4).Where(q => (NpcRhythmTests.SimStartHour + q / 4) % 24 >= 19 && (NpcRhythmTests.SimStartHour + q / 4) % 24 < 22)
                .Select(q => p.byQuarter[q])).ToList();
            C(evening.Count(d => d == CampDoing.Labour) * 10 < evening.Count, "leisure keeps its place in the evening");
            var kids = run.people.Where(p => p.child).SelectMany(p => WorkQuarters().Select(q => p.byQuarter[q])).ToList();
            C(!kids.Contains(CampDoing.Labour), "children play and help, no hard labour");
        }

        if (Environment.GetEnvironmentVariable("RIMFOLK_WORKDAY_SAMPLE") == "1")
        {
            Console.WriteLine($"Ordinary camp, real work share median before {realBefore:0.00} after {realAfter:0.00}; labour before {labourBefore:0.00} after {labourAfter:0.00}");
            Console.WriteLine("Hours a day (stay days 0-6), before: " + string.Join(" ", before.Select(d => d.hours.ToString("0.0"))) + "; after: " + string.Join(" ", stay.Select(d => d.hours.ToString("0.0"))));
            foreach (var d in stay)
                Console.WriteLine($"  day {d.day}: trees {d.facts.chops} (share {d.chopShare}), plants {d.facts.gathers} (share {d.gatherShare}), made {d.made}, meals {d.meals}, milk {d.milk}, harvest {d.harvest}, wood {d.woodHave}, cloth {d.cloth}");
            foreach (var (name, s) in new[] { ("before", beforeShares), ("after", afterShares) })
                foreach (var p in s.first.people)
                    Console.WriteLine($"{name} {p.name}: " + string.Join(",", Enumerable.Range(24 * 4, 24 * 4).Select(q => (int)p.byQuarter[q])));
        }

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
        string day = Code("Camps/CampDay.cs"), work = Code("Camps/CampWork.cs"), rhythm = Code("Camps/CampRhythm.cs"), make = Code("Camps/CampMake.cs"),
               wd = Code("Camps/CampWorkday.cs"), life = Code("Camps/CampLife.cs"), pack = Code("Camps/CampPack.cs"), math = Code("Camps/NpcRhythmMath.cs");
        C(Regex.IsMatch(day, @"ShareToday\(CampLabour\.Chop\)") && day.Contains("CampWorkdayMath.DayCount(") && day.Contains("WoodTrees()"), "the day's work rolled by the hours and held to the land's share, with trees for their wood");
        C(Regex.IsMatch(rhythm, @"s\.labour\s*=.*moreWork", RegexOptions.Singleline) && wd.Contains("moreWork = packingFor == null"), "the work stays open while the bench, beasts, garden or camp have work (counted each hour)");
        C(work.Contains("CampWorkdayMath.After(") && Regex.IsMatch(work, @"foreach \(var w in CampWorkdayMath\.After"), "after the land's share, the rest of the day's work by what they're best at");
        C(make.Contains("GenRecipe.MakeRecipeProducts(") && make.Contains("class JobDriver_CampMake") && make.Contains("UnfinishedThing"), "the bench runs the game's own recipe, products made the game's way, long pieces left unfinished");
        C(make.Contains("trader.inventory.innerContainer.TryAdd(") && make.Contains("Own("), "what is made is theirs: to the trader's stock at a workshop, else to their store");
        C(Regex.IsMatch(make, @"provisions\s*-\s*d\.fromStores") && make.Contains("TookMeal") && work.Contains("TakeMealJob"), "supper cooked as meals from their food, taken and eaten");
        C(Regex.IsMatch(wd, @"class JobDriver_CampMilk\s*:\s*JobDriver_Milk") && Regex.IsMatch(wd, @"class JobDriver_CampShear\s*:\s*JobDriver_Shear"), "milked and shorn by the game's own jobs");
        C(wd.Contains("training.Train(") && wd.Contains("TrainChance("), "trained by the game's own training, a session a day");
        C(Regex.IsMatch(wd, @"JobDefOf\.Sow") && wd.Contains("plantDefToSow") && wd.Contains("JobDefOf.Harvest") && wd.Contains("MayWork("), "the garden sown and harvested by the game's own jobs, on ground they may work");
        C(wd.Contains("zoneManager.ZoneAt(c) != null") && wd.Contains("areaManager.Home"), "never on the colony's zones or home area");
        C(work.Contains("GardenReapJob") && pack.Contains("PutAwayUnfinished"), "the garden harvested and the bench cleared before they pack");
        C(Regex.IsMatch(wd, @"JobDefOf\.Refuel") && wd.Contains("playerForced = true") && life.Contains("CampWorkdayMath.BackstopBelow"), "fires refuelled with their wood by the game's job, kept by the upkeep only as a last resort");
        C(rhythm.Contains("Rimfolk_IdleGame") && rhythm.Contains("Standing(\"games\")"), "their own game played at the joy building in the camp");
        C(math.Contains("public static float Again(") && rhythm.Contains("NpcRhythmMath.Again("), "in working hours a grown-up goes on at the work while there is work");
        string kits = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampKits.xml"));
        C(Regex.Matches(kits, @"<role>games</role>").Count == 4 && kits.Contains("HorseshoesPin") && kits.Contains("GameOfUrBoard"), "a game of their age in every kit");
        string defs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampWorkday.xml"));
        foreach (var def in new[] { "Rimfolk_CampMilkBeast", "Rimfolk_CampShearBeast", "Rimfolk_CampTrainBeast", "Rimfolk_CampTendGarden", "Rimfolk_CampTakeMeal" })
            C(defs.Contains("<defName>" + def + "</defName>") && wd.Contains(def), $"{def} defined and used");
        string pool = File.ReadAllText(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_CampDay_Lines.xml"));
        foreach (var tag in new[] { "milk", "shear", "train", "sow", "reap", "refuel", "cook" })
        {
            var lines = Regex.Matches(pool, @"<li>\[" + tag + @"\] ([^<]*)</li>").Select(m => m.Groups[1].Value).ToList();
            C(lines.Count >= 3 && lines.All(l => Regex.Matches(l, @"[.!?](\s|$)").Count <= 1), $"lines for {tag}, one sentence each");
        }
        return n;
    }
}
