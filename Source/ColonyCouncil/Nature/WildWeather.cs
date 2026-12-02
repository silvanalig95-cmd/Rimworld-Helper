using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A5, weather that touches wild life (docs/design/living-land-life.md). Once a day the land is read: how wet the season
    /// has been (Nature/LandWet.cs, the weather record and any drought), whether it is a growing day, how deep the snow lies.
    /// <list type="bullet">
    /// <item>A wet spell in the growing season greens the land: the land's own wild plants grow a quarter faster and the game's
    /// wild plant spawner keeps a fifth more of them (Nature/WildPatches.cs), told once a season.</item>
    /// <item>A drought or a long dry spell browns it: they grow a quarter slower, the spawner keeps fewer, a few wild plants
    /// a day wither (grass and brush die back, trees stand bare), some wild grazers move off the land, and the land carries
    /// fewer wild animals; the hungry hunters grow bolder (Nature/WildHunt.cs).</item>
    /// <item>Deep snow drives grazers down to the colony's fields (or close to the colony where it has none) to feed.</item>
    /// <item>After a mild winter, more small game comes onto the land in spring (the numbers already rose with it).</item>
    /// </list>
    /// </summary>
    public static class WildWeather
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>The day: the land's look worked out and kept, the season's tallies, and what each look brings.</summary>
        internal static void Day(Map map, WildBook b, int now)
        {
            int today = b.Today;
            float snow = Snow(map);
            bool drought = Drought(map);
            var land = WildMath.LandOf(b.land, LandWet.SeasonWet(map), drought, LandBook.GrowingToday(map), snow);
            if (land != b.land)
            {
                b.land = land;
                b.landSince = today;
                b.Refresh();
            }
            if (drought) b.droughtDays++;
            switch (land)
            {
                case WildLand.Green:
                    b.greenDays++;
                    // Told only where the spawner and the growth hear it (the deeper hooks), so the words are what happens.
                    if (WildBook.WeatherOn && RimfolkPatches.On) Green(map, b);
                    break;
                case WildLand.Brown:
                    b.brownDays++;
                    if (WildBook.WeatherOn) Brown(map, b, now);
                    if (WildBook.MigrationsOn) WildMigrations.Drink(map, b, today, now);
                    break;
                case WildLand.DeepSnow:
                    b.snowDays++;
                    if (WildBook.WeatherOn && today - b.lastDeer >= WildMath.DeerGapDays && Rand.Chance(WildMath.DeerChance)) Deer(map, b, today);
                    break;
            }
        }

        /// <summary>A drought going on: the game's, Vanilla Events Expanded's, the region's, or the land's own dry year or season told.</summary>
        public static bool Drought(Map map)
        {
            if (LandWet.Drought(map)) return true;
            var x = LandClimate.ExtremeNow(map);
            return x != null && (x.yearKind == YearKind.Drought || x.scope == ExtremeScope.Season && x.seasonKind == SeasonKind.Dry);
        }

        /// <summary>How deep the snow lies over the open land: the mean of a few dozen open cells.</summary>
        public static float Snow(Map map)
        {
            if (map.snowGrid == null) return 0f;
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < WildMath.SnowCells * 2 && n < WildMath.SnowCells; i++)
            {
                var c = CellFinder.RandomCell(map);
                if (c.Roofed(map) || c.GetTerrain(map)?.IsWater == true) continue;
                sum += map.snowGrid.GetDepth(c);
                n++;
            }
            return n == 0 ? 0f : sum / n;
        }

        // ---------------- Green ----------------

        private static void Green(Map map, WildBook b)
        {
            if (b.toldGreen == b.seasonKey) return;
            b.toldGreen = b.seasonKey;
            var plant = WildPlant(map, p => LandPlants.Berry(p.def)) ?? WildPlant(map, p => true);
            Tell.Minor(NewsKind.Land, Importance.Notable, map, "CC_Wild_Green".Translate().Resolve(), plant != null ? new LookTargets(plant) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            // apart: someone out on the land on the green, to nobody in particular.
            if (plant != null) WildLife.Say(WildLife.Seer(map, plant.Position), "green", null);
        }

        /// <summary>One of the land's own wild plants out past the home area, of a few dozen looked at, or null.</summary>
        private static Plant WildPlant(Map map, Func<Plant, bool> test)
        {
            for (int i = 0; i < 40; i++)
            {
                var p = CellFinder.RandomCell(map).GetPlant(map);
                if (p == null || p.sown || p.Blighted || map.areaManager.Home[p.Position] || p.Position.Fogged(map) || !LandPlants.Wildling(p.def) || !test(p)) continue;
                return p;
            }
            return null;
        }

        // ---------------- Brown ----------------

        /// <summary>A brown day: a few wild plants wither; as it begins, some wild grazers move off and it is told.</summary>
        private static void Brown(Map map, WildBook b, int now)
        {
            var withered = DieBack(map);
            if (b.toldBrown == b.seasonKey) return;
            b.toldBrown = b.seasonKey;
            var leaving = WildLife.On(map).Where(p => WildLife.Free(p) && WildLife.Grazer(p.kindDef)).InRandomOrder().Take(WildMath.GrazersLeave).ToList();
            foreach (var p in leaving) p.mindState.exitMapAfterTick = now + Rand.Range(WildMath.HourTicks, 12 * WildMath.HourTicks);
            var look = leaving.Count > 0 ? new LookTargets(leaving.Cast<Thing>()) : withered != null ? new LookTargets(withered) : LookTargets.Invalid;
            Tell.Minor(NewsKind.Land, Importance.Notable, map, (leaving.Count > 0 ? "CC_Wild_Brown" : "CC_Wild_BrownNoGrazers").Translate().Resolve(), look, MessageTypeDefOf.NegativeEvent);
            // apart: someone out on the land on the dry grass, to nobody in particular.
            if (withered != null) WildLife.Say(WildLife.Seer(map, withered.Position), "brown", null);
        }

        /// <summary>
        /// The land browns: of a few dozen cells looked at past the home area, the wild plants wither, a dozen or so at most:
        /// grass and brush die back (the game's own leafless state, which a grass doesn't live through), a tree stands bare.
        /// Returns one that withered, or null.
        /// </summary>
        internal static Plant DieBack(Map map)
        {
            Plant one = null;
            int n = 0;
            for (int i = 0; i < WildMath.DieBackCells && n < WildMath.DieBackMax; i++)
            {
                var c = CellFinder.RandomCell(map);
                if (map.areaManager.Home[c] || c.GetZone(map) != null || c.Roofed(map)) continue;
                var p = c.GetPlant(map);
                if (p == null || p.sown || p.Blighted || p.LeaflessNow || !LandPlants.Wildling(p.def)) continue;
                int cls = LandPlants.ClassOf(p.def);
                if (cls == LandPlants.Tree && Rand.Value < 0.66f) continue;
                if (cls < 0 && !LandPlants.Berry(p.def)) continue;
                one ??= p;
                // Dry leaves off a tree going bare, straw-coloured dust off grass and brush (Quiet Wonders', where it is on; the
                // plant's own bare look as before otherwise). Shown first: a grass made leafless doesn't live through it.
                QWLand.Withering(map, p, QWLandMath.WitherDry);
                p.MakeLeafless(Plant.LeaflessCause.Poison, false);
                n++;
            }
            return one != null && !one.Destroyed ? one : null;
        }

        // ---------------- Deep snow ----------------

        /// <summary>
        /// Deep snow drives grazers down to the colony's fields: up to four of the commonest grazer on the land walk to the
        /// biggest outdoor field and eat there; with none on the land, a few come in from the edge nearest the fields. Where the
        /// colony has no field outdoors, they come close to the colony.
        /// </summary>
        internal static string Deer(Map map, WildBook b, int today)
        {
            var field = map.zoneManager.AllZones.OfType<Zone_Growing>().Where(z => z.Cells.Count > 0 && !z.Cells[0].Roofed(map)).OrderByDescending(z => z.Cells.Count).FirstOrDefault();
            var colony = WildLife.Colony(map);
            IntVec3 target;
            if (field != null) target = field.Cells.RandomElement();
            else if (!CellFinder.TryFindRandomCellNear(colony, map, 16, c => c.Standable(map) && !c.Roofed(map) && !map.areaManager.Home[c], out target)) return "nowhere near the colony to come to";
            var grazers = WildLife.On(map).Where(p => WildLife.Free(p) && WildLife.Grazer(p.kindDef) && p.CanReach(target, PathEndMode.Touch, Danger.Some)).ToList();
            List<Pawn> come;
            PawnKindDef kind;
            if (grazers.Count > 0)
            {
                kind = grazers.GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).First().Key;
                come = grazers.Where(p => p.kindDef == kind).OrderBy(p => p.Position.DistanceToSquared(target)).Take(WildMath.DeerMax).ToList();
            }
            else
            {
                var pick = WildLife.LandKinds(map, WildLife.Grazer).RandomElementByWeightWithFallback(x => x.weight);
                kind = pick.kind;
                if (kind == null || !WildLife.Edge(map, target, out var edge)) return "no grazer of this land suits the cold";
                come = WildLife.Arrive(map, kind, Rand.RangeInclusive(2, WildMath.DeerMax), edge);
            }
            if (come.Count == 0) return "none came";
            b.lastDeer = today;
            foreach (var p in come)
            {
                var cell = field != null ? field.Cells.RandomElement() : CellFinder.RandomClosewalkCellNear(target, map, 4);
                p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, cell), JobCondition.InterruptForced, null, false, true);
                // Snow kicked up as it sets off through the drifts (Quiet Wonders', where it is on; nothing without it, as before).
                QWLand.Running(map, p);
                var crop = field?.Cells.InRandomOrder().Take(12).Select(c => c.GetPlant(map)).FirstOrDefault(x => x != null && x.IngestibleNow && p.RaceProps.CanEverEat(x));
                if (crop != null)
                {
                    var eat = JobMaker.MakeJob(JobDefOf.Ingest, crop);
                    eat.count = 1;
                    p.jobs.jobQueue.EnqueueLast(eat);
                }
            }
            string key = field != null ? "CC_Wild_DeerFields" : "CC_Wild_DeerColony";
            Tell.Message(NewsKind.Land, Importance.Notable, map, key.Translate(come.Count.Named("COUNT"), (come.Count == 1 ? kind.label : WildLife.Many(kind)).Named("KIND")).Resolve(),
                new LookTargets(come.Cast<Thing>()), MessageTypeDefOf.NegativeEvent);
            // apart: someone who sees them come, to nobody in particular.
            WildLife.Say(WildLife.Seer(map, come[0].Position), "deer", WildLife.Many(kind));
            return come.Count + " " + kind.defName + (field != null ? " to the field" : " close to the colony");
        }

        // ---------------- A mild winter's spring ----------------

        /// <summary>
        /// Spring after a mild winter: a group of the land's small game (two after a very mild winter) comes onto the land from
        /// beyond it, by the kinds' numbers (already up for the winter they came through). An arrival, never a birth.
        /// </summary>
        internal static void Spring(Map map, WildBook b, SeasonKind winter, bool extreme)
        {
            int groups = WildMath.SpringGroups(winter, extreme);
            if (groups <= 0) return;
            var kinds = WildLife.LandKinds(map, k => WildLife.ClassOf(k) == WildClass.SmallGame && !WildLife.Bird(k));
            if (kinds.Count == 0) return;
            var came = new List<Pawn>();
            PawnKindDef first = null;
            for (int i = 0; i < groups; i++)
            {
                var kind = kinds.RandomElementByWeight(x => x.weight).kind;
                if (!WildLife.Edge(map, IntVec3.Invalid, out var edge)) break;
                int n = Math.Max(2, Math.Min(WildMath.SpringGroupMax, kind.wildGroupSize.RandomInRange + 1));
                came.AddRange(WildLife.Arrive(map, kind, n, edge));
                first ??= kind;
            }
            if (came.Count == 0 || first == null) return;
            // Dust where they come onto the land (Quiet Wonders', where it is on; nothing without it, as before).
            foreach (var p in came)
                QWLand.Running(map, p);
            Tell.Minor(NewsKind.Land, Importance.Notable, map, "CC_Wild_SpringSmall".Translate(WildLife.Many(first).Named("KIND")).Resolve(), new LookTargets(came.Cast<Thing>()),
                MessageTypeDefOf.PositiveEvent);
        }
    }
}
