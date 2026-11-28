using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The living land, the newcomers (docs/design/living-land-newcomers.md; Source/ColonyCouncil/Nature/Newcomer*.cs,
/// StrangeTree*.cs): B4 newcomers from other lands (which way a turn of the climate sends them, which lands are this one's
/// neighbours in warmth and rain, how many come, how they spread, when one has taken hold or is gone) and B2 a tree not of this
/// land (how often, which trees may come, when it is found, the council's answers); the record's short lines and caps; the defs,
/// words, settings, clock, Almanac and save model; and the seams (the climate read through LandClimate's API, the lands' lists
/// read at run time after every mod's patches, nothing set in the home area or a zone, no hurt given, the gods unseen).
/// </summary>
public static class LivingNewcomersTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "newcomers: " + what);
        }

        // ================= Which way a turn of the climate sends newcomers =================

        C(NewcomerMath.OfYear(YearKind.NoSummer) == NewcomerDir.Cold && NewcomerMath.OfYear(YearKind.Drought) == NewcomerDir.Dry && NewcomerMath.OfYear(YearKind.Floods) == NewcomerDir.Wet
          && NewcomerMath.OfYear(YearKind.Ordinary) == NewcomerDir.None, "a year without a summer sends colder lands' newcomers, a drought drier, floods wetter; an ordinary year none");
        C(NewcomerMath.OfRare(RareKind.Snow) == NewcomerDir.Cold && NewcomerMath.OfRare(RareKind.Frost) == NewcomerDir.Cold && NewcomerMath.OfRare(RareKind.Blizzard) == NewcomerDir.Cold
          && NewcomerMath.OfRare(RareKind.Heat) == NewcomerDir.Warm && NewcomerMath.OfRare(RareKind.Dust) == NewcomerDir.Dry && NewcomerMath.OfRare(RareKind.Deluge) == NewcomerDir.Wet
          && NewcomerMath.OfRare(RareKind.GreatStorm) == NewcomerDir.Wet && NewcomerMath.OfRare(RareKind.None) == NewcomerDir.None, "once in a lifetime: each kind its way");
        C(NewcomerMath.Steps(0.99f, 1f) == 0 && NewcomerMath.Steps(1f, 1f) == 1 && NewcomerMath.Steps(2.6f, 1f) == 2 && NewcomerMath.Steps(-3f, 1f) == 0 && NewcomerMath.Steps(0.3f, 0.1f) == 3,
            "the drift's whole steps");
        var told = NewcomerMath.StepsNow(1.4f, -0.05f);
        C(told.SequenceEqual(new[] { 1, 0, 0, 0 }), "a save that already has a drift begins from its steps (nothing sent for what came before)");
        C(NewcomerMath.DriftDue(told, 1.9f, 0f) == NewcomerDir.None, "nothing new until the drift goes a whole step further");
        C(NewcomerMath.DriftDue(told, 2.05f, 0f) == NewcomerDir.Warm && told[0] == 2 && NewcomerMath.DriftDue(told, 2.05f, 0f) == NewcomerDir.None, "a degree warmer: one wave of warmer lands' newcomers, once");
        C(NewcomerMath.DriftDue(told, 2.05f, 0.21f) == NewcomerDir.Wet && NewcomerMath.DriftDue(told, 2.05f, 0.21f) == NewcomerDir.Wet && NewcomerMath.DriftDue(told, 2.05f, 0.21f) == NewcomerDir.None,
            "two tenths wetter: two waves, one a day");
        var back = new int[4];
        C(NewcomerMath.DriftDue(back, -1.2f, -0.1f) == NewcomerDir.Cold && NewcomerMath.DriftDue(back, -1.2f, -0.1f) == NewcomerDir.Dry, "colder and drier the same way");
        C(NewcomerMath.DriftDue(null, 3f, 0f) == NewcomerDir.None, "no record, nothing");
        C(NewcomerMath.CanStart(-1, 0) && !NewcomerMath.CanStart(100, 100 + NewcomerMath.WaveGapDays - 1) && NewcomerMath.CanStart(100, 100 + NewcomerMath.WaveGapDays),
            $"a wave starts at least {NewcomerMath.WaveGapDays} days after the last began");
        // The drift at its usual strength (1 to 3 °C a decade, capped at 4; wetness 0.08 to 0.18 a decade, capped at 0.3): over a
        // long game a handful of waves, never a stream.
        int waves = 0;
        var t2 = new int[4];
        for (int year = 0; year <= 30; year++)
        {
            float temp = Math.Min(4f, 2f * year / 10f), wet = Math.Min(0.3f, 0.13f * year / 10f);
            for (int d = 0; d < 3; d++)
                if (NewcomerMath.DriftDue(t2, temp, wet) != NewcomerDir.None)
                    waves++;
        }
        C(waves >= 4 && waves <= 8, $"thirty years of a usual drift send a few waves ({waves})");

        // ================= How many =================

        int plants = 0, animals = 0, coldAnimals = 0, coldPlants = 0, waveCount = 0;
        var rng = new Random(11);
        for (int i = 0; i < 4000; i++)
        {
            var dir = (NewcomerDir)(1 + i % 4);
            var (p, a) = NewcomerMath.WaveKinds(dir, false, (float)rng.NextDouble(), (float)rng.NextDouble());
            if (p < 1 || p > 2 || a > 1) C(false, $"a wave's kinds out of range ({p}, {a})");
            plants += p;
            animals += a;
            waveCount++;
            if (dir == NewcomerDir.Cold)
            {
                coldAnimals += a;
                coldPlants += p;
            }
            var (sp, sa) = NewcomerMath.WaveKinds(dir, true, (float)rng.NextDouble(), (float)rng.NextDouble());
            if (sp + sa != 1) C(false, "once in a lifetime's wave brings one kind");
        }
        C(plants / (float)waveCount > 1.2f && plants / (float)waveCount < 1.6f, $"about 1.4 plant kinds a wave ({plants / (float)waveCount:0.00})");
        C(animals / (float)waveCount > 0.5f && animals / (float)waveCount < 0.75f, $"an animal as often as not ({animals / (float)waveCount:0.00})");
        C(coldAnimals / 1000f > 0.85f && coldPlants / 1000f < 1.15f, $"after a cold turn, northern animals nearly always, with one plant ({coldAnimals / 1000f:0.00}, {coldPlants / 1000f:0.00})");
        C(NewcomerMath.WaveKinds(NewcomerDir.None, false, 0f, 0f) == (0, 0), "no way, nothing");
        for (float r = 0f; r < 1f; r += 0.05f)
        {
            int tree = NewcomerMath.Clusters(true, r) * NewcomerMath.ClusterSize(true, r), plant = NewcomerMath.Clusters(false, r) * NewcomerMath.ClusterSize(false, r);
            C(tree >= 1 && tree <= 4 && plant >= 4 && plant <= 8, $"small numbers: one to four young trees, four to eight plants (r {r:0.00}: {tree}, {plant})");
            int herd = NewcomerMath.AnimalCount(true, r), other = NewcomerMath.AnimalCount(false, r);
            C(herd >= 2 && herd <= 3 && other >= 1 && other <= 2, $"two or three of a herd, one or two of another kind (r {r:0.00})");
        }
        C(NewcomerMath.TreeGrowthMax < 0.3f && NewcomerMath.PlantGrowthMin >= 0.25f && NewcomerMath.PlantGrowthMax <= 0.7f, "young trees come up small, plants part grown");

        // ================= Which lands are this one's neighbours =================

        // Lands by their mean temperature and rain, as the world's tiles give them (round numbers).
        var lands = new Dictionary<string, (float t, float r)>
        {
            ["IceSheet"] = (-30f, 150f), ["Tundra"] = (-12f, 400f), ["BorealForest"] = (-2f, 700f), ["ColdBog"] = (-3f, 1300f), ["TemperateForest"] = (12f, 1100f),
            ["TemperateSwamp"] = (14f, 1700f), ["AridShrubland"] = (20f, 450f), ["Desert"] = (28f, 180f), ["ExtremeDesert"] = (34f, 60f), ["TropicalRainforest"] = (26f, 2600f),
            ["TropicalSwamp"] = (26f, 2400f), ["Grasslands"] = (16f, 700f)
        };
        float Nb(NewcomerDir dir, string from, string to) => NewcomerMath.Neighbour(dir, lands[from].t, lands[from].r, lands[to].t, lands[to].r);
        C(Nb(NewcomerDir.Cold, "Desert", "IceSheet") == 0f && Nb(NewcomerDir.Cold, "Desert", "Tundra") == 0f && Nb(NewcomerDir.Cold, "ExtremeDesert", "BorealForest") == 0f,
            "a hot land's colder neighbours are never the frozen lands: no snow to a desert this way");
        C(Nb(NewcomerDir.Warm, "Tundra", "TropicalRainforest") == 0f && Nb(NewcomerDir.Warm, "IceSheet", "TemperateForest") == 0f, "nor jungle to the tundra");
        C(Nb(NewcomerDir.Cold, "TemperateForest", "BorealForest") > 0f && Nb(NewcomerDir.Warm, "BorealForest", "TemperateForest") > 0f && Nb(NewcomerDir.Warm, "TemperateForest", "Grasslands") > 0f,
            "a temperate land's colder neighbour is the boreal forest, and the boreal forest's warmer the temperate");
        C(Nb(NewcomerDir.Wet, "TemperateForest", "TemperateSwamp") > 0f && Nb(NewcomerDir.Dry, "TemperateForest", "Grasslands") > 0f && Nb(NewcomerDir.Dry, "TemperateSwamp", "TemperateForest") > 0f,
            "wetter and drier lands at about the same warmth");
        C(Nb(NewcomerDir.Wet, "TemperateForest", "TropicalRainforest") == 0f && Nb(NewcomerDir.Dry, "TemperateForest", "Desert") == 0f, "never a land far off in warmth for wet or dry");
        C(Nb(NewcomerDir.Warm, "TemperateForest", "TemperateForest") == 0f && Nb(NewcomerDir.None, "TemperateForest", "Grasslands") == 0f, "never the land itself, never without a way");
        var rand = new Random(5);
        for (int i = 0; i < 3000; i++)
        {
            float t0 = (float)(rand.NextDouble() * 70 - 35), r0 = (float)(rand.NextDouble() * 3000 + 30), t = (float)(rand.NextDouble() * 70 - 35), r = (float)(rand.NextDouble() * 3000 + 30);
            float warm = NewcomerMath.Neighbour(NewcomerDir.Warm, t0, r0, t, r), cold = NewcomerMath.Neighbour(NewcomerDir.Cold, t0, r0, t, r);
            float wet = NewcomerMath.Neighbour(NewcomerDir.Wet, t0, r0, t, r), dry = NewcomerMath.Neighbour(NewcomerDir.Dry, t0, r0, t, r);
            bool ok = warm >= 0f && warm <= 1f && cold >= 0f && cold <= 1f && wet >= 0f && wet <= 1f && dry >= 0f && dry <= 1f
                      && (warm == 0f || (t - t0 > 1.5f && t - t0 < 16f && r < r0 * 3.1f && r > r0 / 3.1f))
                      && (cold == 0f || (t0 - t > 1.5f && t0 - t < 16f && r < r0 * 3.1f && r > r0 / 3.1f))
                      && (wet == 0f || (r > r0 * 1.16f && r < r0 * 5f && Math.Abs(t - t0) < 8f))
                      && (dry == 0f || (r < r0 / 1.16f && r > r0 / 5f && Math.Abs(t - t0) < 8f));
            if (!ok) C(false, $"a neighbour within its bounds ({t0:0},{r0:0} to {t:0},{r:0}: {warm:0.00} {cold:0.00} {wet:0.00} {dry:0.00})");
        }
        C(true, "three thousand pairs of lands checked against the bounds");
        C(NewcomerMath.Tent(5f, 1.5f, 3f, 9f, 16f) == 1f && NewcomerMath.Tent(16f, 1.5f, 3f, 9f, 16f) == 0f && Math.Abs(NewcomerMath.Tent(12.5f, 1.5f, 3f, 9f, 16f) - 0.5f) < 0.01f, "the tent's shape");

        // The tree from far away: any land, the nearer the likelier.
        C(Math.Abs(NewcomerMath.TreeFrom(12f, 1100f, 12f, 1100f) - 1f) < 0.001f, "a tree from a land like this one, the most likely");
        C(NewcomerMath.TreeFrom(12f, 1100f, 26f, 2600f) < NewcomerMath.TreeFrom(12f, 1100f, 16f, 1300f) && NewcomerMath.TreeFrom(12f, 1100f, -30f, 150f) >= 0.15f
          && NewcomerMath.TreeFrom(12f, 1100f, -30f, 150f) <= 0.16f, "a land far off the least likely, never ruled out");
        C(NewcomerMath.TreeFromNowhere > 0.15f && NewcomerMath.TreeFromNowhere < 1f && NewcomerMath.TreeFromStrange < 1f, "an orchard's or landmark's tree as one part way off; the strange lands' seldom");

        // The strange lands, by name: none sends newcomers on a turn of the climate.
        C(NewcomerMath.Strange("AB_OcularForest") && NewcomerMath.Strange("AB_IdyllicMeadows") && NewcomerMath.Strange("Scarlands") && NewcomerMath.Strange("RG_AridWasteland")
          && NewcomerMath.Strange("Glowforest") && !NewcomerMath.Strange("TemperateForest") && !NewcomerMath.Strange("RG_AspenForest") && !NewcomerMath.Strange("ZBiome_CloudForest")
          && !NewcomerMath.Strange(null), "Alpha Biomes' lands, the wastelands, the scarlands and the glowforest are strange; the aspen forest and the cloud forest are not");

        // Which trees and plants may come: the player's 157 trees, but none of the eerie or great ones.
        foreach (var (name, label) in new[] { ("Plant_TreeOak", "oak tree"), ("VCE_AppleTree", "apple tree"), ("VEE_Plant_TreeOak_Auburn", "auburn oak tree"), ("RG_Plant_TreeAspenRed", "red aspen"),
                     ("Plant_TreeCocoa_Wild", "wild cocoa tree"), ("AB_Plant_TreeWillow", "weeping willow tree"), ("VCE_CoconutPalm", "coconut palm"), ("Plant_TreeTeak", "teak tree") })
            C(NewcomerMath.TreeNameAllowed(name, label), "may come from far away: " + name);
        foreach (var (name, label) in new[] { ("Plant_TreeAnima", "anima tree"), ("Plant_TreeGauranlen", "Gauranlen tree"), ("Plant_TreePolux", "polux tree"), ("Plant_TreeHarbinger", "harbinger tree"),
                     ("Plant_TreeArchean", "archean tree"), ("AB_FleshTree", "flesh tree"), ("AB_Tooth", "giant false tooth"), ("AA_AlienTree", "ocular tree"), ("AB_MechNode", "corrupted mech node"),
                     ("RB_Plant_Hive_Temperate", "oak tree with hive"), ("VEE_Plant_MyrloxTree", "myrlox tree"), ("Plant_TreeBonsai", "bonsai tree"), ("AB_ChocolateTree", "chocolate tree"),
                     ("VEE_Plant_LaurelTree_ChoppedStump", "chopped stump"), ("BurnedTree", "burned tree"), ("AB_TechnoTree", "techno tree"), ("AB_GoldenCubeTree", "golden cube tree") })
            C(!NewcomerMath.TreeNameAllowed(name, label), "never comes from far away: " + name);
        C(NewcomerMath.PlantFit(6f, 20f, false, -5f) == 1f && NewcomerMath.PlantFit(25f, 20f, false, 5f) == 0f && NewcomerMath.PlantFit(6f, 20f, true, -5f) < 1f
          && NewcomerMath.PlantFit(6f, 20f, true, 3f) == 1f, "a plant that can't grow in the warmest month never comes; one that dies leafless less often where winter freezes");
        C(NewcomerMath.AnimalFits(true, false, false, false, false, false, 2.4f, 100f) && !NewcomerMath.AnimalFits(true, false, false, false, false, false, 4.5f, 100f)
          && !NewcomerMath.AnimalFits(true, false, false, false, false, false, 3f, 500f) && !NewcomerMath.AnimalFits(true, false, true, false, false, false, 0.5f, 40f)
          && !NewcomerMath.AnimalFits(true, false, false, true, false, false, 0.5f, 40f) && !NewcomerMath.AnimalFits(true, false, false, false, true, false, 0.5f, 40f)
          && !NewcomerMath.AnimalFits(true, false, false, false, false, true, 0.5f, 40f) && !NewcomerMath.AnimalFits(false, true, false, false, false, false, 1f, 40f),
            "an animal of fair size and no great danger; no thrumbo, megafauna, insect, dryad, machine, entity or person");
        C(NewcomerMath.AnimalYearFits(-40f, 30f, -20f, 18f) && !NewcomerMath.AnimalYearFits(10f, 50f, -20f, 18f) && !NewcomerMath.AnimalYearFits(-60f, 0f, -10f, 30f),
            "an animal that could live through this land's year");

        // ================= Spreading and taking hold =================

        var k = new NewcomerKind { def = "Plant_Grass", day = 100, count = 6 };
        C(NewcomerMath.Judge(k, 101, 0) == NewcomerState.Arrived && NewcomerMath.Judge(k, 102, 0) == NewcomerState.Gone, "none left: gone (a day's grace for the count)");
        C(NewcomerMath.Judge(k, 100 + NewcomerMath.HoldAfterDays - 1, 40) == NewcomerState.Arrived && NewcomerMath.Judge(k, 100 + NewcomerMath.HoldAfterDays, NewcomerMath.HoldPlants) == NewcomerState.Settled
          && NewcomerMath.Judge(k, 100 + NewcomerMath.HoldAfterDays, NewcomerMath.HoldPlants - 1) == NewcomerState.Arrived, "a year on, ten plants have taken hold, nine haven't yet");
        var kt = new NewcomerKind { def = "Plant_TreeOak", tree = true, day = 0 };
        var ka = new NewcomerKind { def = "Caribou", animal = true, day = 0 };
        C(NewcomerMath.Judge(kt, 60, 3) == NewcomerState.Settled && NewcomerMath.Judge(kt, 60, 2) == NewcomerState.Arrived && NewcomerMath.Judge(ka, 60, 2) == NewcomerState.Settled
          && NewcomerMath.Judge(ka, 60, 1) == NewcomerState.Arrived, "three trees, two animals");
        ka.state = NewcomerState.Settled;
        C(NewcomerMath.Judge(ka, 400, 0) == NewcomerState.Gone && NewcomerMath.Judge(new NewcomerKind { state = NewcomerState.Gone }, 5, 9) == NewcomerState.Gone, "even one that took hold is gone with none left; gone stays gone");
        ka.state = NewcomerState.Settled;
        C(NewcomerMath.TopUp(ka, 1, 7) && !NewcomerMath.TopUp(ka, 2, 7) && !NewcomerMath.TopUp(kt, 0, 7) && !NewcomerMath.TopUp(new NewcomerKind { animal = true }, 0, 7), "only an animal that took hold, with fewer than two left, is joined by more");
        ka.topYear = 7;
        C(!NewcomerMath.TopUp(ka, 1, 7) && NewcomerMath.TopUp(ka, 1, 8), "once a year");
        C(NewcomerMath.Cap(false) == 60 && NewcomerMath.Cap(true) == 16 && NewcomerMath.Reach(true) > NewcomerMath.Reach(false) && NewcomerMath.SpreadChance(true) < NewcomerMath.SpreadChance(false),
            "a plant spreads to sixty, a tree to sixteen; a tree further and more slowly");
        // A plant newcomer's first year without losses (45 growing days): grown ones looked at each day, young ones grown in ten days.
        var srng = new Random(3);
        var ages = Enumerable.Repeat(-20, 6).ToList();
        for (int day = 0; day < 45; day++)
        {
            int made = 0;
            for (int look = 0; look < NewcomerMath.SpreadLooks && made < NewcomerMath.SpreadMadeMax; look++)
            {
                int age = ages[srng.Next(ages.Count)];
                if (day - age < 10 || srng.NextDouble() >= NewcomerMath.SpreadChance(false) || ages.Count >= NewcomerMath.Cap(false)) continue;
                ages.Add(day);
                made++;
            }
        }
        C(ages.Count >= NewcomerMath.HoldPlants && ages.Count <= NewcomerMath.Cap(false), $"left alone, six plants are enough to take hold in a year, under the cap ({ages.Count})");
        var tAges = Enumerable.Repeat(-200, 2).ToList();
        for (int day = 0; day < 90; day++)
            for (int look = 0; look < NewcomerMath.SpreadLooks; look++)
                if (srng.NextDouble() < NewcomerMath.SpreadChance(true) && day - tAges[srng.Next(tAges.Count)] >= 60)
                    tAges.Add(day);
        C(tAges.Count >= 3 && tAges.Count <= 14, $"two young trees grown set a few more over two years, not a forest ({tAges.Count})");

        // ================= The tree not of this land =================

        C(NewcomerMath.TreeChance(NewcomerMath.TreeFirstDays - 1, 99999, false) == 0f && NewcomerMath.TreeChance(500, NewcomerMath.TreeGapDays - 1, false) == 0f, "never in the colony's first year, nor within two years of the last");
        C(Math.Abs(NewcomerMath.TreeChance(500, 99999, false) - 1f / 300f) < 1e-6f && Math.Abs(NewcomerMath.TreeChance(500, 99999, true) - 3f / 300f) < 1e-6f, "a day's chance 1 in 300, three times after a turn");
        // Ten years of colonies (600 days), each tree felled a month after it took root.
        var trng = new Random(17);
        int colonies = 4000, seen = 0, total = 0, early = 0;
        for (int i = 0; i < colonies; i++)
        {
            int last = -99999, count = 0, standsUntil = -1;
            for (int day = 0; day < 600; day++)
            {
                if (day < standsUntil) continue;
                if (trng.NextDouble() < NewcomerMath.TreeChance(day, day - last, false))
                {
                    count++;
                    if (day < 180) early++;
                    standsUntil = day + 30;
                    last = day + 30;
                }
            }
            total += count;
            if (count > 0) seen++;
        }
        C(seen / (float)colonies > 0.6f && seen / (float)colonies < 0.95f, $"most colonies of ten years see one ({seen / (float)colonies:P0})");
        C(total / (float)colonies > 1f && total / (float)colonies < 2.2f, $"about one or two in ten years ({total / (float)colonies:0.00})");
        C(early / (float)colonies < 0.45f, $"seldom in the first three years ({early / (float)colonies:0.00})");
        C(NewcomerMath.FoundReach(0) == NewcomerMath.FoundNear && NewcomerMath.FoundReach(NewcomerMath.FoundFarDays) == NewcomerMath.FoundFar && NewcomerMath.FoundReach(NewcomerMath.FoundAnyDays) > 1000f,
            "found within sight first, further on after ten days, by whoever is out after a month");
        C(NewcomerMath.TreeFoundGrowthMin > NewcomerMath.SeedFrom && NewcomerMath.TreeMinDist >= 15f && NewcomerMath.TreeMaxDist <= 50f && NewcomerMath.SeedTrees == 3
          && NewcomerMath.SeedMinOut >= 4 && NewcomerMath.SeedMaxOut <= 12, "it bears seed when found; 15 to 50 cells out; three young trees 4 to 12 cells from the home area");

        // ================= The record, as short lines =================

        var w = new NewcomerWave { dir = NewcomerDir.Dry, cause = "Year:Drought", day = 330, next = 341, plants = 2, animals = 1, started = true };
        var wb = NewcomerMath.UnpackWave(NewcomerMath.Pack(w));
        C(wb != null && wb.dir == w.dir && wb.cause == w.cause && wb.day == 330 && wb.next == 341 && wb.plants == 2 && wb.animals == 1 && wb.started, "a wave kept and read back");
        C(NewcomerMath.UnpackWave("0|drift|1|2|1|0|s") == null && NewcomerMath.UnpackWave("1|drift|1|2|0|0|s") == null && NewcomerMath.UnpackWave("nonsense") == null
          && NewcomerMath.UnpackWave("1|drift|1|2|1|0|x") == null, "a damaged wave is dropped");
        var kk = new NewcomerKind { def = "Caribou", animal = true, dir = NewcomerDir.Cold, cause = "Rare:Snow", day = 44, year = 5503, count = 2, state = NewcomerState.Settled, settledYear = 5504, goneYear = -1, topYear = 5505 };
        var kb = NewcomerMath.UnpackKind(NewcomerMath.Pack(kk));
        C(kb != null && kb.def == "Caribou" && kb.animal && !kb.tree && kb.dir == NewcomerDir.Cold && kb.cause == "Rare:Snow" && kb.day == 44 && kb.year == 5503 && kb.count == 2 && kb.state == NewcomerState.Settled
          && kb.settledYear == 5504 && kb.goneYear == -1 && kb.topYear == 5505, "a kind kept and read back");
        var kt2 = NewcomerMath.UnpackKind(NewcomerMath.Pack(new NewcomerKind { def = "Plant_TreeOak", tree = true }));
        C(kt2 != null && kt2.tree && !kt2.animal && NewcomerMath.UnpackKind("|p|1|drift|1|1|1|0|-1|-1|-1") == null && NewcomerMath.UnpackKind("x|q|1|drift|1|1|1|0|-1|-1|-1") == null
          && NewcomerMath.UnpackKind("x|p|1|drift|1|1|1|7|-1|-1|-1") == null, "a tree kept as a tree; a damaged kind dropped");
        var note = new NewcomerNote { year = 5502, what = NewcomerNoteKind.TreeSeeded, def = "VCE_AppleTree", dir = NewcomerDir.Warm, animal = false };
        var nb = NewcomerMath.UnpackNote(NewcomerMath.Pack(note));
        C(nb != null && nb.year == 5502 && nb.what == NewcomerNoteKind.TreeSeeded && nb.def == "VCE_AppleTree" && nb.dir == NewcomerDir.Warm && !nb.animal
          && NewcomerMath.UnpackNote("5502|99|x|0|p") == null && NewcomerMath.UnpackNote("5502|1||0|p") == null, "a line of the record kept and read back; a damaged one dropped");
        var kinds = Enumerable.Range(0, NewcomerMath.MaxKinds).Select(i => new NewcomerKind { def = "k" + i, day = i, state = i == 3 ? NewcomerState.Gone : i == 5 ? NewcomerState.Settled : NewcomerState.Arrived }).ToList();
        C(NewcomerMath.MakeRoom(kinds) && kinds.Count == NewcomerMath.MaxKinds - 1 && kinds.All(x => x.def != "k3"), "room made: the gone one first");
        kinds.Add(new NewcomerKind { def = "new", day = 99 });
        C(NewcomerMath.MakeRoom(kinds) && kinds.All(x => x.def != "k5"), "then the oldest that took hold");
        kinds.Add(new NewcomerKind { def = "new2", day = 100 });
        C(!NewcomerMath.MakeRoom(kinds) && kinds.Count == NewcomerMath.MaxKinds, "one still arriving is never let go: no room, none added");
        var mixed = new List<NewcomerKind>
        {
            new NewcomerKind { def = "a", animal = true, day = 9 }, new NewcomerKind { def = "g", state = NewcomerState.Gone, day = 8 }
        };
        mixed.AddRange(Enumerable.Range(0, 8).Select(i => new NewcomerKind { def = "p" + i, day = i }));
        var spreading = NewcomerMath.Spreading(mixed);
        C(spreading.Count == NewcomerMath.MaxSpreading && spreading.All(x => !x.animal && x.state != NewcomerState.Gone) && spreading[0].def == "p7", "the newest six plants spread; animals and the gone don't");
        var trim = Enumerable.Range(0, 30).ToList();
        NewcomerMath.Trim(trim, 24);
        C(trim.Count == 24 && trim[0] == 6, "a list cut to its newest");

        // ================= The clock =================

        C(Sched.RareNewcomers == 79 && Sched.RareOffsets.Count(o => o == Sched.RareNewcomers) == 1 && Sched.HourlyOffsets.All(h => h % Sched.RareTicks != Sched.RareNewcomers)
          && Sched.HourlyOnCycle.All(h => h != Sched.RareNewcomers), "the newcomers' pass has a 250-tick slot of its own (79), clear of every hourly pass");
        C(PassTable.All.Any(x => x.pass == Pass.RareNewcomers && x.offset == Sched.RareNewcomers && x.period == Sched.RareTicks && !x.waiting), "and is timed on the clock");

        // ================= Defs, words, settings, the Almanac, the save =================

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        var code = Directory.GetFiles(Path.Combine(src, "Nature"), "*.cs").Where(f => Path.GetFileName(f).StartsWith("Newcomer") || Path.GetFileName(f).StartsWith("StrangeTree"))
            .ToDictionary(f => Path.GetFileName(f), File.ReadAllText);
        string all = string.Join("\n", code.Values);
        C(code.Count >= 7, $"the newcomers' files ({code.Count})");
        string keyedAll = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        var keyed = Regex.Matches(keyedAll, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>()
            .GroupBy(m => m.Groups[1].Value).ToDictionary(x => x.Key, x => x.First().Groups[2].Value);
        foreach (Match m in Regex.Matches(all, "\"(CC_(?:Newc|STree|Impact_STree|Clock_Pass_RareNewcomers)[A-Za-z0-9_]*)\""))
        {
            string key = m.Groups[1].Value;
            if (key.EndsWith("_")) continue;
            C(keyed.ContainsKey(key), "the words for " + key);
        }
        foreach (var d in Enum.GetNames(typeof(NewcomerDir))) C(keyed.ContainsKey("CC_Newc_Lands_" + d), "the lands' words: " + d);
        foreach (var d in new[] { "Warm", "Cold", "Wet", "Dry" }) C(keyed.ContainsKey("CC_STree_Way_" + d), "how the tree's land differs: " + d);
        foreach (var e in new[] { "North", "South", "East", "West" }) C(keyed.ContainsKey("CC_Newc_Edge_" + e), "an edge's word: " + e);
        foreach (var w2 in Enum.GetNames(typeof(NewcomerNoteKind)).Where(x => x.StartsWith("Tree"))) C(keyed.ContainsKey("CC_Newc_Annals_" + w2), "the annals' words: " + w2);
        foreach (var t in new[] { "plants", "animals", "tree" }) C(keyed.ContainsKey("CC_Newc_Belief_" + t), "a believer's word kept: " + t);
        foreach (var kv in keyed.Where(kv => kv.Key.StartsWith("CC_Newc_") || kv.Key.StartsWith("CC_STree_") || kv.Key.StartsWith("CC_Impact_STree") || kv.Key.Contains("LandNewcomers") || kv.Key.Contains("StrangeTrees")))
            C(!kv.Value.Contains("—") && !kv.Value.Contains("!"), "plain words, no em dash or exclamation: " + kv.Key);

        var defs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(f).StartsWith("Rimfolk_Newcomer_") || Path.GetFileName(f).StartsWith("Rimfolk_StrangeTree_")).ToList();
        C(defs.Count == 3, $"the newcomers' def files ({defs.Count})");
        var docs = defs.Select(f => XDocument.Load(f).Root!).ToList();
        var q = docs.SelectMany(d => d.Elements("ColonyCouncil.DilemmaDef")).FirstOrDefault(e => e.Element("defName")?.Value == "Rimfolk_StrangeTree_Council");
        C(q != null && q.Element("workerClass")?.Value == "ColonyCouncil.DilemmaWorker_StrangeTree" && q.Element("options")!.Elements("li").Count() == 3 && code["StrangeTree.cs"].Contains("\"Rimfolk_StrangeTree_Council\""),
            "the council's question, three answers, asked by name");
        var texts = q!.Element("texts")!.Elements("li").Select(e => e.Value).ToList();
        C(texts.Any(t => !t.StartsWith("[")), "a text for any tree");
        foreach (var tag in new[] { "warm", "cold", "wet", "dry", "nowhere", "fruit" })
            C(texts.Any(t => Regex.IsMatch(t, @"^\[[^\]]*\b" + tag + @"\b")), "the question has words for " + tag);
        C(texts.Where(t => t.Contains("{LAND}")).All(t => t.StartsWith("[!nowhere]") || Regex.IsMatch(t, @"^\[(warm|cold|wet|dry)")), "the land is named only where there is one");
        string opts = q.Element("options")!.ToString();
        C(opts.Contains("DilemmaEffect_StrangeTreeTend") && opts.Contains("DilemmaEffect_StrangeTreeSeeds") && opts.Contains("DilemmaEffect_StrangeTreeFell") && opts.Contains("DilemmaEffect_WorkParty")
          && opts.Contains("<li>Cut</li>"), "every answer plays out: the tree tended, its seed planted, or marked and felled by a work party");
        C(!q.ToString().Contains("—") && !texts.Select(t => Regex.Replace(t, @"^\[[^\]]*\]\s*", "")).Any(t => t.Contains("!")), "the question's words, without em dash or exclamation");
        C(docs.SelectMany(d => d.Elements("ThoughtDef")).Any(e => e.Element("defName")?.Value == "Rimfolk_StrangeTree_Felled") && opts.Contains("Rimfolk_StrangeTree_Felled"), "the grower's memory when it is felled");
        foreach (var (job, driver) in new[] { ("Rimfolk_StrangeTree_Tend", "JobDriver_StrangeTreeTend"), ("Rimfolk_StrangeTree_Seeds", "JobDriver_StrangeTreeSeeds") })
            C(docs.SelectMany(d => d.Elements("JobDef")).Any(e => e.Element("defName")?.Value == job && e.Element("driverClass")?.Value == "ColonyCouncil." + driver) && all.Contains("\"" + job + "\"")
              && all.Contains("class " + driver), "the job " + job);
        var pools = docs.SelectMany(d => d.Elements("ColonyCouncil.FlavorPoolDef")).ToList();
        C(pools.Select(e => e.Element("defName")?.Value).OrderBy(x => x).SequenceEqual(new[] { "Rimfolk_Newc_Pool_Gods", "Rimfolk_Newc_Pool_Said" }) && all.Contains("\"Rimfolk_Newc_Pool_Gods\"")
          && all.Contains("\"Rimfolk_Newc_Pool_Said\""), "the two pools, both used");
        foreach (var line in pools.SelectMany(e => e.Descendants("li")).Select(e => e.Value))
        {
            C(line.StartsWith("[") && line.Contains("]"), "every line is tagged: " + line);
            string said = Regex.Replace(line, @"^\[[^\]]*\]\s*", "");
            C(Regex.Matches(said, @"[.?](\s|$)").Count == 1 && !said.Contains("!") && (!said.StartsWith("{") || said.StartsWith("{GOD}")), "one plain sentence said aloud: " + said);
        }
        var saidTags = new List<string> { "tree:found", "somesay:tree", "tend", "seeds" };
        foreach (var d in new[] { "warm", "cold", "wet", "dry" }) saidTags.AddRange(new[] { "plants:" + d, "animals:" + d });
        foreach (var tag in saidTags)
            C(pools.Any(e => e.Element("defName")?.Value == "Rimfolk_Newc_Pool_Said" && e.Descendants("li").Any(l => l.Value.StartsWith("[" + tag + "]"))), "lines said for " + tag);
        foreach (var tag in new[] { "plants", "animals", "tree" })
            C(pools.Any(e => e.Element("defName")?.Value == "Rimfolk_Newc_Pool_Gods" && e.Descendants("li").Any(l => l.Value.StartsWith("[" + tag + "]") && l.Value.Contains("{GOD}"))),
                "a believer's lines for " + tag + ", by the god's name");
        C(pools.Where(e => e.Element("defName")?.Value == "Rimfolk_Newc_Pool_Said").SelectMany(e => e.Descendants("li")).All(l => !l.Value.Contains("{GOD}")), "the colony's own words name no god");

        string settings = File.ReadAllText(Path.Combine(src, "CouncilSettings.cs"));
        string catalog = File.ReadAllText(Path.Combine(src, "UI", "SettingsCatalog.cs"));
        foreach (var (id, key) in new[] { ("landNewcomers", "LandNewcomers"), ("strangeTrees", "StrangeTrees") })
        {
            C(settings.Contains("public bool " + id + " = true;") && settings.Contains("Scribe_Values.Look(ref " + id + ", \"" + id + "\", true);"), id + ": on by default, kept");
            C(catalog.Contains("Toggle(\"" + id + "\", \"CC_Settings_" + key + "\", \"CC_SetNote_" + key + "\""), id + ": on the settings page");
            C(keyed.ContainsKey("CC_Settings_" + key) && keyed.ContainsKey("CC_Settings_" + key + "_Tip") && keyed.ContainsKey("CC_SetNote_" + key), id + ": its words");
        }
        int landSec = catalog.IndexOf("Section(\"CC_SetSec_Land\")", StringComparison.Ordinal), weatherSec = catalog.IndexOf("Section(\"CC_SetSec_Weather\")", StringComparison.Ordinal);
        int newcomersAt = catalog.IndexOf("Toggle(\"landNewcomers\"", StringComparison.Ordinal), treesAt = catalog.IndexOf("Toggle(\"strangeTrees\"", StringComparison.Ordinal);
        C(landSec >= 0 && newcomersAt > landSec && treesAt > landSec && (weatherSec < landSec || (newcomersAt < weatherSec && treesAt < weatherSec)), "both under \"The land\"");
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council_Weather.xml"));
        C(almanac.Contains("<heading>Newcomers from other lands</heading>") && almanac.Contains("A tree not of this land"), "the Almanac's section");
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var f in new[] { "waves", "kinds", "notes" })
            C(estimate.Contains("\"Nature/NewcomerBook.cs:" + f + "\"") && code["NewcomerBook.cs"].Contains("Scribe_Collections.Look(ref " + f + ", \"" + f + "\""), "the save's model for " + f);
        C(File.Exists(Path.Combine(root, "docs", "design", "living-land-newcomers.md")), "the design note");
        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(playout.Contains("\"DilemmaEffect_StrangeTreeTend\"") && playout.Contains("\"DilemmaEffect_StrangeTreeSeeds\"") && playout.Contains("\"DilemmaEffect_StrangeTreeFell\""), "the answers counted as playing out");

        // ================= The seams =================

        C(all.Contains("LandClimate.DriftNow(map)") && all.Contains("LandClimate.ExtremeNow(map)") && all.Contains("LandClimate.Works(map)") && !Regex.IsMatch(all, @"ClimateMath\.(SeasonOf|YearKindOf)"),
            "the climate read through LandClimate's API, never worked out again here");
        C(code["NewcomerLands.cs"].Contains("b.AllWildPlants") && code["NewcomerLands.cs"].Contains("b.wildPlants") && code["NewcomerLands.cs"].Contains("BiomeAnimals.Of(b)")
          && code["NewcomerLands.cs"].Contains("DefDatabase<ThingDef>.AllDefsListForReading") && code["NewcomerLands.cs"].Contains("DefDatabase<BiomeDef>.AllDefsListForReading"),
            "every land's plants and animals read at run time, after every mod's patches (Wild Crops, Biome Compatibility Project), and every tree in the game");
        C(code["NewcomerLands.cs"].Contains("tile.temperature") && code["NewcomerLands.cs"].Contains("tile.rainfall") && code["NewcomerLands.cs"].Contains("GetScore("),
            "the lands' climates from the world's own tiles (and their worker's choice of tiles where this world has none)");
        C(code["NewcomerArrivals.cs"].Contains("map.areaManager.Home[c]") && code["NewcomerArrivals.cs"].Contains("c.GetZone(map) != null") && code["NewcomerArrivals.cs"].Contains("c.Roofed(map)")
          && code["NewcomerArrivals.cs"].Contains("FoundationAt(c)") && code["NewcomerArrivals.cs"].Contains("Fields(map)"), "never in the home area, a zone, under a roof, on a floor, nor a crop of the fields");
        C(code["NewcomerArrivals.cs"].Contains("TryFindRandomEdgeCellWith") && code["NewcomerArrivals.cs"].Contains("CanReachColony"), "animals come onto the land at its edge");
        C(code.Values.All(t => !Regex.IsMatch(t, @"\.TakeDamage\(|AddHediff\(|HediffMaker|ManhunterPermanent|MentalStateDefOf")), "the newcomers hurt nobody themselves");
        C(code["NewcomerGods.cs"].Contains("Worship.LineWith(Pool") && code["NewcomerGods.cs"].Contains("GodLore.Believes") && !all.Contains("favour") && !all.Contains("Favor("),
            "a believer's word, kept as belief, never a god's favour shown");
        C(code["StrangeTree.cs"].Contains("OwnHappenings.Job(who, j)") && code["StrangeTree.cs"].Contains("NewcomerArrivals.Able") && code["NewcomerArrivals.cs"].Contains("OwnHappenings.Held(p)")
          && code["StrangeTree.cs"].Contains("if (job == null)"), "the council's work never takes someone drafted, in a break, down or on the player's order; its job checked first");
        C(code["StrangeTree.cs"].Contains("DesignationDefOf.HarvestPlant"), "felled with the game's own chop mark, for its wood");
        C(all.Contains("Sched.RareNewcomers") && all.Contains("PassClock.Time(Pass.RareNewcomers)"), "the pass on its slot, timed");
        string landPlants = File.ReadAllText(Path.Combine(src, "Nature", "LandPlants.cs"));
        C(landPlants.Contains("NewcomerBook.Settled(map)"), "plants that took hold grow back with the land's own (the regrowth)");
        string annals = File.ReadAllText(Path.Combine(src, "Annals.cs"));
        C(annals.Contains("NewcomerBook.Of(map)?.AnnalsLine("), "the annals keep the newcomers beside the climate's record");
        // The daily part once a day on each map, the hourly part every tenth cycle.
        for (int id = 0; id < 5; id++)
        {
            int dayCycle = 40 + Sched.Mod(id * 13, 180), days = 0, hours = 0;
            for (int cycle = 0; cycle < Sched.DayTicks / Sched.RareTicks; cycle++)
            {
                if (Sched.Mod(cycle - dayCycle, 10) != 0) continue;
                hours++;
                if (cycle == dayCycle) days++;
            }
            C(days == 1 && hours == 24, $"map {id}: its day once a day, its hour 24 times ({days}, {hours})");
        }
        C(code["NewcomerBook.cs"].Contains("40 + Sched.Mod(map.uniqueID * 13, 180)") && code["NewcomerBook.cs"].Contains("Sched.Mod(cycle - day, 10) != 0"), "as the book runs it");

        // The strange lands are real lands of the player's game.
        var biomes = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var reader = new StreamReader(gz))
        {
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var f = line.Split('\t');
                if (f.Length >= 4 && f[0] == "BiomeDef" && OffForNow.Counts(root, f[3], f[2])) biomes.Add(f[1]);
            }
        }
        foreach (var name in NewcomerMath.StrangeLands) C(biomes.Contains(name), name + " is a land of the player's game");
        C(biomes.Count(b => b.StartsWith("AB_")) >= 10, "Alpha Biomes' lands are in the player's game");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
