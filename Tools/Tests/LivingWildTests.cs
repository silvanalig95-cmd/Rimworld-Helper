using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The wild life of the land (docs/design/living-land-life.md; Source/ColonyCouncil/Nature/Wild*.cs; the player's picks A5,
/// C1, C2 and C3 of 28 November 2026): each wild kind's number by the seasons, its hunters and the colony's hunting, over a
/// century of the land's own seasons (Weather/ClimateMath.cs) in several lands; a boom with the hunters following a season
/// behind; a kind hunted scarce and coming back left alone; the land's look (green, brown, deep snow) and what it steers; the
/// birds, the fire, the drought; hunters on a herd's trail, scavengers, the hungry hunter within the shared harm budget; and
/// the mod's side: RimKeeper beside it with no births of its own, the game's spawners steered, the clock, the save, the
/// settings, the words, the Almanac, every name read softly in the player's active mods.
/// </summary>
public static class LivingWildTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "living wild: " + what);
        }

        // ================= The classes =================

        C(WildMath.ClassOf(FoodChain.Prey, 0.2f) == WildClass.SmallGame && WildMath.ClassOf(FoodChain.Prey, 0.45f) == WildClass.SmallGame
          && WildMath.ClassOf(FoodChain.Prey, 0.85f) == WildClass.Grazer && WildMath.ClassOf(FoodChain.Prey, 2.4f) == WildClass.Grazer, "prey: small game to 0.45, grazers above");
        C(WildMath.ClassOf(FoodChain.SmallHunter, 0.3f) == WildClass.SmallHunter && WildMath.ClassOf(FoodChain.Hunter, 0.85f) == WildClass.Hunter
          && WildMath.ClassOf(FoodChain.Apex, 2f) == WildClass.Apex, "the hunters by their step in the food chain (Animals/HuntMath.cs)");
        foreach (WildClass h in new[] { WildClass.SmallHunter, WildClass.Hunter, WildClass.Apex })
            C(Math.Abs(WildMath.PreyShare(h, WildClass.SmallGame) + WildMath.PreyShare(h, WildClass.Grazer) - 1f) < 1e-4f && WildMath.PreyShare(h, WildClass.Hunter) == 0f,
                $"{h} lives on prey, its shares adding to one");
        C(WildMath.HuntedBy(WildClass.SmallGame, WildClass.SmallHunter) && !WildMath.HuntedBy(WildClass.Grazer, WildClass.SmallHunter) && WildMath.HuntedBy(WildClass.Grazer, WildClass.Apex)
          && !WildMath.HuntedBy(WildClass.SmallGame, WildClass.Apex), "foxes on the small game, bears on the grazers, wolves on both");

        // ================= A season's good or harm =================

        float G(WildClass c, SeasonKind k, bool x = false, int role = 2, YearKind y = YearKind.Ordinary, bool d = false) => WildMath.Good(c, k, x, role, y, d);
        C(G(WildClass.SmallGame, SeasonKind.Wet) > 0.5f && G(WildClass.Grazer, SeasonKind.Wet) > 0.3f, "a wet season feeds the small game and the grazers");
        C(G(WildClass.SmallGame, SeasonKind.Dry) < 0f && G(WildClass.Grazer, SeasonKind.Dry, true) <= -0.9f, "a dry season starves them, a drought most");
        C(G(WildClass.SmallGame, SeasonKind.Warm, false, 4) >= 1f && G(WildClass.SmallGame, SeasonKind.Snowless, false, 4) > 0.5f, "a mild or snowless winter lets the small game through");
        C(G(WildClass.SmallGame, SeasonKind.Cold, false, 4) < -0.5f && G(WildClass.Grazer, SeasonKind.Snowy, true, 4) < -0.5f, "a hard or snowy winter kills them");
        C(G(WildClass.SmallGame, SeasonKind.Wet, true) < 0f, "floods drown the burrows");
        C(G(WildClass.SmallGame, SeasonKind.Wet, false, 2, YearKind.Ordinary, true) < 0f, "a drought seen on the map is a dry season whatever the character said");
        C(G(WildClass.Grazer, SeasonKind.Ordinary, false, 2, YearKind.Drought) == G(WildClass.Grazer, SeasonKind.Dry, true) && G(WildClass.SmallGame, SeasonKind.Ordinary, false, 4, YearKind.NoSummer) < 0f,
            "a season of a year's own extreme takes the year's character");
        C(G(WildClass.SmallGame, SeasonKind.Ordinary) == 0f && G(WildClass.Hunter, SeasonKind.Ordinary) == 0f, "an ordinary season moves nothing by itself");
        C(Math.Abs(G(WildClass.Hunter, SeasonKind.Wet)) < Math.Abs(G(WildClass.SmallGame, SeasonKind.Wet)) / 2f, "hunters feel the weather a little themselves, mostly through their prey");
        C(WildMath.MildWinter(SeasonKind.Warm, false) && WildMath.MildWinter(SeasonKind.Snowless, false) && !WildMath.MildWinter(SeasonKind.Cold, false), "a mild winter: warm or snowless");
        C(WildMath.HardWinter(SeasonKind.Cold, false, 4, YearKind.Ordinary) && WildMath.HardWinter(SeasonKind.Snowy, true, 4, YearKind.Ordinary)
          && !WildMath.HardWinter(SeasonKind.Snowy, false, 4, YearKind.Ordinary) && !WildMath.HardWinter(SeasonKind.Cold, false, 2, YearKind.Ordinary)
          && WildMath.HardWinter(SeasonKind.Ordinary, false, 2, YearKind.NoSummer), "a hard winter: cold, very snowy, or a year without a summer");

        // ================= The step =================

        float up = WildMath.Step(WildClass.SmallGame, 1f, 0.8f, 1f, 1f, 0f, out var why);
        float upGrazer = WildMath.Step(WildClass.Grazer, 1f, 0.6f, 1f, 1f, 0f, out _);
        C(up > upGrazer && upGrazer > 1f && why == WildWhy.GoodYear, $"a good season raises the small game more than the grazers ({up:0.00}, {upGrazer:0.00})");
        float follow = WildMath.Step(WildClass.SmallHunter, 1f, 0f, 1f, 2f, 0f, out why);
        C(follow > 1.3f && follow < 2f && why == WildWhy.PreyPlenty, $"hunters move toward their prey's number, part of the way a season ({follow:0.00})");
        C(WildMath.Step(WildClass.SmallGame, 1f, 0f, 1.6f, 1f, 0f, out why) < 0.85f && why == WildWhy.Hunters, "many hunters thin their prey");
        C(WildMath.Step(WildClass.SmallGame, 1f, 0f, 0.6f, 1f, 0f, out _) > 1.1f, "few hunters let it rise");
        float hunted = WildMath.Step(WildClass.Grazer, 1f, 0f, 1f, 1f, WildMath.Pressure(6, 10), out why);
        C(hunted <= 0.5f && why == WildWhy.Hunted, $"taking six of sixteen leaves the kind scarce ({hunted:0.00})");
        C(WildMath.Pressure(0, 10) == 0f && Math.Abs(WildMath.Pressure(3, 7) - 0.3f) < 1e-4f && Math.Abs(WildMath.Pressure(1, 0) - 1f / 3f) < 1e-4f,
            "the share taken: of what there was, three at least");
        C(WildMath.TooMany(3, 7) && !WildMath.TooMany(2, 2) && !WildMath.TooMany(3, 20), "too many: three in ten of a kind in a season, three at least");
        for (float x = 0f; x <= 3f; x += 0.25f)
            foreach (WildClass c in Enum.GetValues(typeof(WildClass)))
            {
                float s = WildMath.Step(c, x, -1.5f, 2f, 0.1f, 1f, out _), t = WildMath.Step(c, x, 1.5f, 0.1f, 3f, 0f, out _);
                C(s >= WildMath.MinNumber && s <= WildMath.MaxNumber(c) && t >= WildMath.MinNumber && t <= WildMath.MaxNumber(c), $"{c} stays within its range from {x:0.00}");
            }

        // Hunted hard, then left alone: scarce for a few seasons, back in a year or two.
        {
            var kinds = new List<WildKind> { new WildKind { def = "Deer", cls = WildClass.Grazer, taken = 6 }, new WildKind { def = "Hare", cls = WildClass.SmallGame, taken = 6 } };
            var deer = new List<float>();
            var hare = new List<float>();
            for (int t = 0; t < 10; t++)
            {
                WildMath.Season(kinds, SeasonKind.Ordinary, false, 2, YearKind.Ordinary, false, k => 10);
                deer.Add(kinds[0].number);
                hare.Add(kinds[1].number);
            }
            C(deer[0] <= 0.5f && WildMath.Level(deer[0]) == 0 && kinds[0].takenBefore == 0 && kinds[0].taken == 0, $"hunted hard: scarce ({deer[0]:0.00}), the season's count set going again");
            C(deer.Take(3).All(x => x < 0.8f) && deer[6] > 0.8f && hare[2] > 0.75f, $"deer stay short of the usual three seasons and are back in two years; hares sooner ({string.Join(" ", deer.Select(x => x.ToString("0.00")))})");
            C(deer.Zip(deer.Skip(1), (a, b) => b > a).All(x => x), "left alone it only comes back");
        }
        {
            var kinds = new List<WildKind> { new WildKind { def = "Deer", cls = WildClass.Grazer, taken = 6 } };
            WildMath.Season(kinds, SeasonKind.Ordinary, false, 2, YearKind.Ordinary, false, k => 10);
            WildMath.Season(kinds, SeasonKind.Ordinary, false, 2, YearKind.Ordinary, false, k => 10);
            C(kinds[0].why == WildWhy.Hunted, "hunted hard stays the reason while it comes back");
            C(WildMath.MateHold(kinds[0].number, kinds[0].why) == 0f, "a kind hunted scarce breeds back with RimKeeper as it always would");
        }
        C(WildMath.MateHold(0.5f, WildWhy.HardWinter) > 0.3f && WildMath.MateHold(0.5f, WildWhy.Drought) <= 0.8f && WildMath.MateHold(1.2f, WildWhy.HardYear) == 0f
          && WildMath.MateHold(0.9f, WildWhy.None) == 0f, "with RimKeeper, matings held back only for a kind down for a hard season");

        // The boom and the follow: a wet year with a mild winter, then ordinary seasons.
        {
            var kinds = new List<WildKind>
            {
                new WildKind { def = "Hare", cls = WildClass.SmallGame }, new WildKind { def = "Deer", cls = WildClass.Grazer },
                new WildKind { def = "Fox", cls = WildClass.SmallHunter }, new WildKind { def = "Wolf", cls = WildClass.Hunter }
            };
            var seq = new[] { (SeasonKind.Wet, 1), (SeasonKind.Wet, 2), (SeasonKind.Wet, 3), (SeasonKind.Warm, 4) }.Concat(Enumerable.Repeat((SeasonKind.Ordinary, 1), 12)).ToList();
            var hare = new List<float>();
            var fox = new List<float>();
            var wolf = new List<float>();
            foreach (var (k, role) in seq)
            {
                WildMath.Season(kinds, k, false, role, YearKind.Ordinary, false, x => 10);
                hare.Add(kinds[0].number);
                fox.Add(kinds[2].number);
                wolf.Add(kinds[3].number);
            }
            int hPeak = hare.IndexOf(hare.Max()), fPeak = fox.IndexOf(fox.Max()), wPeak = wolf.IndexOf(wolf.Max());
            C(hare.Max() >= 1.6f && WildMath.Level(hare.Max()) == 4, $"the hares boom after a mild, wet year ({hare.Max():0.00})");
            C(fPeak > hPeak && wPeak > hPeak && fox.Max() > 1.4f, $"foxes and wolves follow a season behind (hares at {hPeak}, foxes at {fPeak}, wolves at {wPeak})");
            C(hare.Last() > 0.85f && hare.Last() < 1.15f && fox.Last() > 0.85f && fox.Last() < 1.15f, "and everything settles back to the usual");
            C(kinds[0].why == WildWhy.None || kinds[0].why == WildWhy.Hunters || kinds[0].why == WildWhy.PreyPlenty, "the reason follows the season");
            C(hare.Skip(4).Take(4).Any(x => x < hare[3]), "the hunters bring the boom down");
        }

        // A century of the land's own seasons, in several lands.
        {
            var lands = new (string name, ClimateLand l)[]
            {
                ("temperate", Land(1200f, -8f, 24f, 0.2f, true)), ("boreal", Land(700f, -25f, 16f, 0.15f, true)), ("tundra", Land(300f, -35f, 8f, 0.1f, true)),
                ("desert", Land(200f, 10f, 40f, 0.05f, false)), ("tropical", Land(3500f, 22f, 32f, 0.4f, false))
            };
            foreach (var (name, l) in lands)
                foreach (int seed in new[] { 11, 4242, 90001 })
                {
                    var kinds = new List<WildKind>
                    {
                        new WildKind { def = "Hare", cls = WildClass.SmallGame }, new WildKind { def = "Deer", cls = WildClass.Grazer }, new WildKind { def = "Fox", cls = WildClass.SmallHunter },
                        new WildKind { def = "Wolf", cls = WildClass.Hunter }, new WildKind { def = "Bear", cls = WildClass.Apex }
                    };
                    var sum = new double[kinds.Count];
                    float lo = 9f, hi = 0f;
                    int seasons = 0, lean = 0, booms = 0, crashes = 0, hard = 0, winters = 0;
                    for (int year = 0; year < 100; year++)
                        for (int q = 0; q < 4; q++)
                        {
                            var c = ClimateMath.SeasonOf(seed, year, q, SeasonFor(q), SeasonFor((q + 1) % 4), l, ClimateStrength.Usual);
                            WildMath.Season(kinds, c.kind, c.extreme, c.role, c.yearKind, false, k => 10);
                            seasons++;
                            for (int i = 0; i < kinds.Count; i++) sum[i] += kinds[i].number;
                            lo = Math.Min(lo, kinds[0].number);
                            hi = Math.Max(hi, kinds[0].number);
                            if (WildMath.PreyMean(kinds) <= WildMath.LeanBelow) lean++;
                            if (kinds[0].number >= 1.6f && kinds[0].last < 1.6f) booms++;
                            if (kinds[0].number <= 0.6f && kinds[0].last > 0.6f) crashes++;
                            if (c.role == 4)
                            {
                                winters++;
                                if (WildMath.HardWinter(c.kind, c.extreme, c.role, c.yearKind)) hard++;
                            }
                        }
                    var means = sum.Select(x => x / seasons).ToList();
                    C(means.All(m => m > 0.85 && m < 1.15), $"{name} ({seed}): every class keeps near its usual over a century ({string.Join(", ", means.Select(m => m.ToString("0.00")))})");
                    C(hi >= 1.4f && lo <= 0.75f, $"{name} ({seed}): the hares rise and fall ({lo:0.00} to {hi:0.00})");
                    C(booms <= 20 && crashes <= 30, $"{name} ({seed}): booms and crashes a few times a decade at most ({booms}, {crashes})");
                    C(lean <= seasons / 4, $"{name} ({seed}): a lean season for the hunters one in four at most ({lean} of {seasons})");
                    C(hard <= winters * 2 / 5, $"{name} ({seed}): a hard winter two in five at most ({hard} of {winters})");
                }
        }

        // ================= What the numbers steer =================

        C(WildMath.Commonality(0.05f) == WildMath.MinNumber && WildMath.Commonality(5f) == 2.5f && WildMath.Commonality(1.3f) == 1.3f, "a kind's weight in the spawner: its number, within bounds");
        C(WildMath.Density(0.1f) == 0.6f && WildMath.Density(3f) == 1.6f, "how many the land carries, within bounds");
        C(WildMath.LandDensity(WildLand.Green) > 1f && WildMath.LandDensity(WildLand.Brown) < 1f && WildMath.LandDensity(WildLand.DeepSnow) < 1f && WildMath.LandDensity(WildLand.Usual) == 1f,
            "a green land carries more, a brown one and deep snow fewer");
        C(Math.Abs(WildMath.PlantGrowth(WildLand.Green) - 1.25f) < 1e-4f && Math.Abs(WildMath.PlantGrowth(WildLand.Brown) - 0.75f) < 1e-4f && WildMath.PlantGrowth(WildLand.DeepSnow) == 1f,
            "wild plants grow a quarter faster green, a quarter slower brown");
        C(WildMath.PlantDensity(WildLand.Green) > 1f && WildMath.PlantDensity(WildLand.Brown) < 1f, "more wild plants come up green, fewer brown");
        C(WildMath.BirdsAway > 0f && WildMath.BirdsAway <= 0.1f, "a bird away for the winter: next to nothing in the spawner");

        // ================= The land's look (A5) =================

        C(WildMath.LandOf(WildLand.Usual, 0.8f, false, true, 0f) == WildLand.Green && WildMath.LandOf(WildLand.Usual, 0.8f, false, false, 0f) == WildLand.Usual,
            "a wet spell greens the land in the growing season only");
        C(WildMath.LandOf(WildLand.Usual, 0.2f, false, true, 0f) == WildLand.Brown && WildMath.LandOf(WildLand.Usual, 0.5f, true, true, 0f) == WildLand.Brown,
            "a dry spell or a drought browns it");
        C(WildMath.LandOf(WildLand.Usual, 0.5f, false, false, 0.5f) == WildLand.DeepSnow && WildMath.LandOf(WildLand.Green, 0.9f, false, true, 0.6f) == WildLand.DeepSnow, "deep snow over it");
        C(WildMath.LandOf(WildLand.Green, 0.6f, false, true, 0f) == WildLand.Green && WildMath.LandOf(WildLand.Usual, 0.6f, false, true, 0f) == WildLand.Usual
          && WildMath.LandOf(WildLand.Brown, 0.35f, false, true, 0f) == WildLand.Brown && WildMath.LandOf(WildLand.Usual, 0.35f, false, true, 0f) == WildLand.Usual,
            "each look holds a little past its edge, so it doesn't flip from day to day");
        C(WildMath.SpringGroups(SeasonKind.Warm, false) == 1 && WildMath.SpringGroups(SeasonKind.Snowless, true) == 2 && WildMath.SpringGroups(SeasonKind.Cold, false) == 0,
            "small game after a mild winter: a group, two after a very mild one");
        C(WildMath.DieBackMax <= 20 && WildMath.DieBackCells <= 100 && WildMath.SnowCells <= 50 && WildMath.WaterSamples <= 400 && WildMath.DeerMax <= 4 && WildMath.GrazersLeave <= 4,
            "each day's look stays small: a few dozen cells, a few animals");

        // ================= Migrations, predators and prey (C2, C3) =================

        C(WildMath.FollowOdds(1f) == WildMath.FollowChance && WildMath.FollowOdds(3f) <= 0.6f && WildMath.FollowOdds(0.1f) > 0f, "a herd draws its hunters about one time in three, more with many hunters");
        C(WildMath.Followers(WildClass.Apex, 0.1f) == 1 && WildMath.Followers(WildClass.Hunter, 0.1f) == 2 && WildMath.Followers(WildClass.Hunter, 0.9f) == 3, "two or three of a pack, one bear");
        C(WildMath.BoldChance(true, false) == WildMath.BoldHardWinter && WildMath.BoldChance(false, true) == WildMath.BoldLean && WildMath.BoldChance(false, false) == 0f,
            "a hungry hunter comes close only in a hard winter or a lean year");
        // How often by the rules: a hard winter's fifteen days, a lean season's, six days apart at least.
        float hardVisits = Visits(WildMath.BoldHardWinter), leanVisits = Visits(WildMath.BoldLean);
        C(hardVisits > 0.8f && hardVisits <= 2.5f && leanVisits > 0.5f && leanVisits < hardVisits, $"a visit or two a hard winter ({hardVisits:0.00}), fewer a lean season ({leanVisits:0.00})");
        C(WildMath.BoldNight <= 0.25f && WildMath.BoldNightAnimal <= 0.4f, "at night it goes for someone out alone one time in four at most, before the budget");
        C(WildMath.Night(23) && WildMath.Night(3) && !WildMath.Night(12) && WildMath.DuskHour == 18, "it comes at dusk and may go for someone at night");
        C(WildMath.ScavengeChance <= 0.35f && WildMath.ScavengersMax <= 2 && WildMath.CarcassHours >= 6, "scavengers: one or two, three days in ten, to a carcass six hours out");
        C(WildMath.FireRunners <= 8 && WildMath.DrinkMax <= 5 && WildMath.FlockMax <= 8 && WildMath.BirdsLeaveBelow <= 5f, "the runs and flights stay small");

        // ================= Words =================

        C(WildMath.Level(2f) == 4 && WildMath.Level(1.3f) == 3 && WildMath.Level(1f) == 2 && WildMath.Level(0.7f) == 1 && WildMath.Level(0.3f) == 0, "the five words for a number");
        C(WildMath.RemarkTag(1.5f, WildWhy.GoodYear) == "many" && WildMath.RemarkTag(0.6f, WildWhy.HardYear) == "few" && WildMath.RemarkTag(0.6f, WildWhy.Hunted) == "hunted"
          && WildMath.RemarkTag(1f, WildWhy.None) == null, "the hunter's word: many, few, hunted, none for the usual");
        C(WildMath.Notable(1f, 1.25f) && WildMath.Notable(0.85f, 0.75f) && !WildMath.Notable(1f, 1.1f), "a change worth telling");
        C(WildMath.WeatherWhy(WildWhy.GoodYear, SeasonKind.Warm, false, 4, YearKind.Ordinary, false) == WildWhy.MildWinter
          && WildMath.WeatherWhy(WildWhy.HardYear, SeasonKind.Cold, false, 4, YearKind.Ordinary, false) == WildWhy.HardWinter
          && WildMath.WeatherWhy(WildWhy.HardYear, SeasonKind.Dry, true, 2, YearKind.Ordinary, false) == WildWhy.Drought
          && WildMath.WeatherWhy(WildWhy.Hunted, SeasonKind.Dry, true, 2, YearKind.Ordinary, false) == WildWhy.Hunted, "the reason said as the season was");

        // ================= The save's lines =================

        var wk = new WildKind { def = "Hare", cls = WildClass.SmallGame, number = 1.85f, last = 1.4f, taken = 3, takenBefore = 1, why = WildWhy.MildWinter, seen = true, warned = true };
        var back = WildMath.Unpack(WildMath.Pack(wk));
        C(back != null && back.def == "Hare" && back.cls == WildClass.SmallGame && Math.Abs(back.number - 1.85f) < 1e-3f && Math.Abs(back.last - 1.4f) < 1e-3f && back.taken == 3
          && back.takenBefore == 1 && back.why == WildWhy.MildWinter && back.seen && back.warned, "a kind's line round trip");
        C(WildMath.Unpack("") == null && WildMath.Unpack("x|9|1|1|0|0|0|0|0") == null && WildMath.Unpack("x|1|1") == null && WildMath.Unpack("|1|1|1|0|0|0|0|0") == null,
            "a broken line is let go");
        C(WildMath.Unpack("Bear|4|9|0.01|0|0|0|1|0")?.number == WildMath.MaxNumber(WildClass.Apex) && WildMath.Unpack("Bear|4|9|0.01|0|0|0|1|0")?.last == WildMath.MinNumber,
            "a number read back within its class's range");
        var pend = WildMath.UnpackPending(WildMath.Pack(new WildMath.Pending { hunter = "Wolf", herd = "Deer", tick = 123456, x = 3, z = 248 }));
        C(pend != null && pend.hunter == "Wolf" && pend.herd == "Deer" && pend.tick == 123456 && pend.x == 3 && pend.z == 248 && WildMath.UnpackPending("x") == null, "a waiting arrival's line round trip");
        var spare = new List<WildKind>
        {
            new WildKind { def = "A", number = 1.5f, seen = true }, new WildKind { def = "B", number = 1.02f }, new WildKind { def = "C", number = 0.6f, taken = 2 }
        };
        C(WildMath.Spare(spare) == 1 && WildMath.Spare(new List<WildKind>()) == -1, "room is made from the least telling kind");
        C(WildMath.MaxKinds <= 16 && WildMath.MaxPending <= 4, "the record is small and capped");

        Mod(C);
        return n;
    }

    /// <summary>Visits in a fifteen-day season at a day's chance, six days apart at least (simulated, a fixed seed).</summary>
    private static float Visits(float chance)
    {
        var r = new Random(7);
        int visits = 0, seasons = 4000;
        for (int s = 0; s < seasons; s++)
        {
            int last = -99;
            for (int d = 0; d < 15; d++)
                if (d - last >= WildMath.BoldGapDays && r.NextDouble() < chance)
                {
                    visits++;
                    last = d;
                }
        }
        return visits / (float)seasons;
    }

    private static int SeasonFor(int q) => q == 0 ? 4 : q;

    private static ClimateLand Land(float rainfall, float coldest, float warmest, float wetShare, bool hasSnow)
    {
        float mid = (coldest + warmest) / 2f, amp = (warmest - coldest) / 2f;
        return new ClimateLand
        {
            b = new BiomeWeather { rainfall = rainfall, coldest = coldest, warmest = warmest, wetShare = wetShare },
            q0 = mid - amp * 0.85f, q1 = mid + amp * 0.1f, q2 = mid + amp * 0.85f, q3 = mid - amp * 0.05f, hasSnow = hasSnow
        };
    }

    // ================= The mod's side =================

    private static void Mod(Action<bool, string> C)
    {
        string root = Root();
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var code = Directory.GetFiles(Path.Combine(src, "Nature"), "Wild*.cs").ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
        string all = string.Join("\n", code.Values);
        string NoComments(string t) => Regex.Replace(t, @"//[^\n]*", "");
        string allCode = NoComments(all);

        C(code.Keys.OrderBy(x => x).SequenceEqual(new[] { "WildBook.cs", "WildDebug.cs", "WildHunt.cs", "WildMath.cs", "WildMigrations.cs", "WildNumbers.cs", "WildPatches.cs", "WildWeather.cs" }),
            "the wild's files: " + string.Join(", ", code.Keys));

        // No births of its own, with RimKeeper or without; the spawners steered.
        C(!Regex.IsMatch(allCode, @"Hediff_Pregnant|PregnancyUtility|ApplyBirthOutcome|GiveBirth|HediffDefOf\.Pregnant|Lovin\b|JobDefOf\.Mate"), "the wild makes no births and no matings of its own");
        string patches = code["WildPatches.cs"];
        C(patches.Contains("[HarmonyPatch(typeof(WildAnimalSpawner), \"DesiredAnimalDensity\", MethodType.Getter)]")
          && patches.Contains("[HarmonyPatch(typeof(WildAnimalSpawner), \"CommonalityOfAnimalNow\")]")
          && patches.Contains("[HarmonyPatch(typeof(WildPlantSpawner), nameof(WildPlantSpawner.CurrentPlantDensityFactor), MethodType.Getter)]")
          && patches.Contains("[HarmonyPatch(typeof(Plant), nameof(Plant.GrowthRate), MethodType.Getter)]") && patches.Contains("[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]"),
            "the game's own spawners steered: how many animals, which kinds, how many plants, how fast the wild ones grow; the colony's kills counted");
        C(Regex.Matches(patches, @"RimfolkPatches\.On").Count >= 6, "every hook off with the deeper hooks");
        C(patches.Contains("__instance.sown") && patches.Contains("WildBook.AnyGrowth"), "a sown plant never grows faster or slower, and the growth hook goes quickly out");
        C(patches.Contains("\"Keepercraft.RimKeeperAnimals.ThinkNodes.AnimalMateWild_JobGiver\"") && patches.Contains("\"Keepercraft.RimKeeperAnimals.Models.RimKeeperAnimalsModSettings\"")
          && patches.Contains("AccessTools.TypeByName(MateType)") && patches.Contains("\"ActiveMateWild\"") && patches.Contains("public static bool Prepare() => WildRimKeeper.MateMethod() != null;")
          && patches.Contains("StandsDownWhy") && patches.Contains("WildNumbers.HoldMating(pawn)"), "RimKeeper read and steered softly by name, standing down without it");
        C(code["WildNumbers.cs"].Contains("WildMath.MateHold(k.number, k.why)"), "its matings held back by the season's rule");

        // The land's climate read through its API (docs/design/living-land.md).
        C(all.Contains("LandClimate.SeasonAt(") && all.Contains("LandClimate.SeasonNow(") && all.Contains("LandClimate.ExtremeNow(") && all.Contains("LandClimate.ExtremeBegan +=")
          && all.Contains("LandClimate.TempNow("), "the climate's API: a season's character, now and past, the extreme going on and as it begins, the push on the temperature");
        C(all.Contains("LandWet.SeasonWet(map)") && all.Contains("LandWet.Drought(map)") && all.Contains("LandBook.GrowingToday(map)"), "how wet the season has been and the growing days, from the land's one seam");
        C(!Regex.IsMatch(allCode, @"\.AllWildAnimals\b|\.CommonalityOfAnimal\(") && all.Contains("BiomeAnimals.Of(") && all.Contains("BiomeAnimals.Commonality("),
            "the land's animals read through BiomeAnimals");
        C(all.Contains("PokeWorldLink.IsPokemon(k)") && all.Contains("PokeWorldLink.Allows(k)") && all.Contains("PackAlphas.Storied(p)") && all.Contains("SacredAnimals.HeldSacred(p)"),
            "a Pokémon only as PokéWorld allows; nobody's story or sacred animal moved");
        C(all.Contains("PetHunts.Judge(") && all.Contains("HuntMath.PreyLimit("), "the food chain from the pets' hunting (Animals/HuntMath.cs)");
        C(Read("Beasts/GreatHerds.cs").Contains("* WildMigrations.HerdWeight(map, k)"), "the great herds' kind follows the numbers");

        // Harm: the shared budget, the game's own hunt, shown.
        C(HarmKinds.All.Contains(HarmKinds.Wild) && HarmKinds.Wild.system == "wild" && !HarmKinds.Wild.founding && HarmKinds.Wild.weight < 0.02f && HarmKinds.Of("wild") == HarmKinds.Wild,
            "a hungry hunter driven close: a kind of the shared harm budget");
        C(Read("Harm/Harm.cs").Contains("case \"wild\": return s.wildPredators;"), "its system's switch");
        string hunt = code["WildHunt.cs"];
        C(hunt.Contains("Harm.Roll(victim, HarmKinds.Wild,") && hunt.Contains("Harm.Roll(HarmKinds.Wild,") && hunt.Contains("NightWalks.Hunt(w, victim, HarmKinds.Wild)")
          && hunt.Contains("HarmBook.Instance?.Came(HarmKinds.Wild, now)") && hunt.Contains("Harm.SystemOn(HarmKinds.Wild.system)") && hunt.Contains("Harm.May(c, HurtClass.Injury)"),
            "it goes for someone only by the budget's roll and the shared cap, by the game's own hunt");
        C(hunt.Contains("Importance.Important") && hunt.Contains("\"CC_Wild_BoldGoes\"") && hunt.Contains("MessageTypeDefOf.ThreatBig"), "and is told at once, as harm always is");
        C(!Regex.IsMatch(allCode, @"\.TakeDamage\(|AddHediff\(|HediffMaker|Harm\.Injure\("), "the wild hurts nobody itself: the game's hunt does");
        C(hunt.Contains("job.killIncappedTarget = false;") || Read("Harm/NightWalks.cs").Contains("job.killIncappedTarget = false;"), "the hunt stops once they are down");
        C(hunt.Contains("\"AnimalTrait_Vicious\"") && hunt.Contains("\"AnimalTrait_Peaceful\""), "Animal Traits System's bold come first, its peaceful never");

        // The clock.
        C(Sched.RareWild == 73 && Sched.RareOffsets.Contains(Sched.RareWild) && Sched.RareOffsets.Count(o => o == Sched.RareWild) == 1
          && Sched.HourlyOffsets.All(h => h % Sched.RareTicks != Sched.RareWild), "its own 250-tick slot, 73, off every hourly pass");
        C(PassTable.All.Any(p => p.pass == Pass.RareWild && p.slot == nameof(Sched.RareWild) && p.period == Sched.RareTicks), "timed by Rimfolk's clock");
        string book = code["WildBook.cs"];
        C(book.Contains("Sched.Every(tick, Sched.RareTicks, Sched.RareWild)") && book.Contains("PassClock.Time(Pass.RareWild)") && book.Contains("Sched.Hourly(tick, Sched.RareWild)")
          && book.Contains("tick / Sched.RareTicks % 4 == 0"), "a fire looked for every fourth pass, the rest once an hour");
        C(book.Contains("if (!AnyOn)") && book.Contains("MapFacts.InVacuum(map)") && book.Contains("map.IsPlayerHome"), "nothing with its settings off, off a home or in a vacuum");

        // The save.
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var f in new[] { "kinds", "pending" })
            C(estimate.Contains("\"Nature/WildBook.cs:" + f + "\"") && book.Contains("Scribe_Collections.Look(ref " + f + ", \"" + f + "\""), "the save's model for " + f);
        C(book.Contains(".Take(WildMath.MaxKinds)") && book.Contains(".Take(WildMath.MaxPending)"), "capped as it is read back");
        C(File.Exists(Path.Combine(root, "docs", "design", "living-land-life.md")), "the design note");

        // The settings.
        string settings = Read("CouncilSettings.cs");
        string catalog = Read("UI/SettingsCatalog.cs");
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var el in XDocument.Load(f).Root!.Elements())
                keyed[el.Name.LocalName] = el.Value;
        foreach (var (id, key) in new[] { ("wildWeather", "WildWeather"), ("wildNumbers", "WildNumbers"), ("wildMigrations", "WildMigrations"), ("wildPredators", "WildPredators") })
        {
            C(settings.Contains("public bool " + id + " = true;") && settings.Contains("Scribe_Values.Look(ref " + id + ", \"" + id + "\", true);"), id + ": on by default, kept");
            C(catalog.Contains("Toggle(\"" + id + "\", \"CC_Settings_" + key + "\", \"CC_SetNote_" + key + "\""), id + ": on the settings page under the wild");
            C(keyed.ContainsKey("CC_Settings_" + key) && keyed.ContainsKey("CC_Settings_" + key + "_Tip") && keyed.ContainsKey("CC_SetNote_" + key), id + ": its words");
        }
        C(catalog.IndexOf("Section(\"CC_SetSec_Wild\")", StringComparison.Ordinal) > catalog.IndexOf("Section(\"CC_SetSec_Land\")", StringComparison.Ordinal)
          && catalog.IndexOf("Section(\"CC_SetSec_Wild\")", StringComparison.Ordinal) < catalog.IndexOf("Section(\"CC_SetSec_Weather\")", StringComparison.Ordinal)
          && keyed.ContainsKey("CC_SetSec_Wild"), "the wild's own section, next to the land's");

        // The words: every key in the words, plain, the spoken lines one sentence.
        foreach (var k in Regex.Matches(all, @"""(CC_[A-Za-z0-9_]+)""").Cast<Match>().Select(m => m.Groups[1].Value).Distinct())
            C(keyed.ContainsKey(k) || k.EndsWith("_"), $"{k} is in the words");
        foreach (var prefix in new[] { "CC_Wild_News_", "CC_Wild_Level_" })
            for (int i = 0; i <= 4; i++) C(keyed.ContainsKey(prefix + i), $"{prefix}{i} is in the words");
        foreach (WildWhy w in Enum.GetValues(typeof(WildWhy)))
            if (w != WildWhy.None) C(keyed.ContainsKey("CC_Wild_Why_" + w), $"the reason {w} in words");
        C(keyed.ContainsKey("CC_Wild_Why_FewHunters") && keyed.ContainsKey("CC_Clock_Pass_RareWild"), "prey with few hunting them; the clock's name");
        string wildKeyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Wild.xml"));
        var gods = new[] { "Hollin", "Morel", "Bellwether", "Cirrus", "Hush", "Helios", "Murmur", "Smoulder", "Selene" };
        foreach (var el in XDocument.Parse(wildKeyed).Root!.Elements())
        {
            C(!el.Value.Contains("—") && !el.Value.Contains("!"), $"{el.Name.LocalName}: plain, no em dash or exclamation mark");
            C(!gods.Any(g => el.Value.Contains(g)), $"{el.Name.LocalName}: no god named (the gods are unseen)");
        }
        foreach (var k in keyed.Keys.Where(k => k.StartsWith("CC_Wild_Bold_")))
            C(keyed[k].Contains("{KIND}") && keyed[k].Contains("close to the colony"), $"{k} says what came and where");

        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Wild_Pools.xml")).Root!.Elements("ColonyCouncil.FlavorPoolDef").ToList();
        C(pool.Count == 1 && pool[0].Element("defName")?.Value == "Rimfolk_Wild_Pool_Said" && all.Contains("Pool = \"Rimfolk_Wild_Pool_Said\"") && all.Contains("Flavor.FromPool(Pool, p,"), "the wild's spoken lines, used");
        var lines = pool.SelectMany(e => e.Descendants("li")).Select(e => e.Value).ToList();
        foreach (var line in lines)
        {
            C(line.StartsWith("[") && line.Contains("]"), "every line is tagged: " + line);
            string said = Regex.Replace(line, @"^\[[^\]]*\]\s*", "");
            C(Regex.Matches(said, @"[.?](\s|$)").Count == 1 && !said.Contains("!") && said.Length <= 90 && !gods.Any(g => said.Contains(g)), "one plain sentence said aloud: " + said);
        }
        var tagsUsed = Regex.Matches(all, @"WildLife\.Say\([^;]*?""([a-z:]+)""").Cast<Match>().Select(m => m.Groups[1].Value)
            .Concat(new[] { "many", "few", "hunted", "season:more", "season:fewer" }).Distinct().ToList();
        C(tagsUsed.Count >= 13, $"the tags said ({tagsUsed.Count})");
        foreach (var tag in tagsUsed) C(lines.Count(l => l.StartsWith("[" + tag + "]")) >= 2, $"two lines or more for [{tag}]");
        foreach (var line in lines.Where(l => Regex.IsMatch(l, @"^\[(season:more|season:fewer|many|few|hunted|toomany|deer|birds:leave|follow)\]")))
            C(line.Contains("{KIND}"), "names the kind: " + line);
        foreach (var line in lines.Where(l => Regex.IsMatch(l, @"^\[(green|brown|hardwinter|bold)\]")))
            C(!line.Contains("{KIND}"), "said with no kind to name: " + line);

        // The Almanac's beasts page: the static part and the live one.
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Beasts.xml"));
        C(almanac.Contains("<heading>The wild over the seasons</heading>") && almanac.Contains("RimKeeper") && almanac.Contains("<defName>Council_Alm_C_Beasts</defName>") && code["WildNumbers.cs"].Contains("AlmanacPage = \"Council_Alm_C_Beasts\""),
            "the beasts page explains the wild over the seasons");
        C(code["WildNumbers.cs"].Contains("page.sections[at] = section") && code["WildNumbers.cs"].Contains("CC_Wild_Level_") && code["WildNumbers.cs"].Contains("x.seen"),
            "and lists each kind the colony has seen, in words, made again each day");
        C(!Regex.IsMatch(code["WildNumbers.cs"], @"number\.ToString|k\.number\s*\+\s*""|\{k\.number"), "never a number on the page");

        // Every name read softly is in the player's active mods.
        var active = new Dictionary<string, bool>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            r.ReadLine();
            string row;
            while ((row = r.ReadLine()) != null)
            {
                var p = row.Split('\t');
                if (p.Length >= 4) active[p[1]] = active.TryGetValue(p[1], out bool a) && a || p[3] == "yes";
            }
        }
        foreach (Match m in Regex.Matches(hunt, @"""(AnimalTrait_\w+)"""))
            C(active.TryGetValue(m.Groups[1].Value, out bool on) && on, $"{m.Groups[1].Value} is in the player's active mods");
        string mods = File.ReadAllText(Path.Combine(root, "docs", "player-mods", "mods.tsv"));
        C(Regex.IsMatch(mods, @"keepercraft\.rimkeeperanimals\t[^\n]*\tyes\t") && Regex.IsMatch(mods, @"luved\.animaltraits\t[^\n]*\tyes\t"), "RimKeeper and Animal Traits System are active in the player's list");
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
