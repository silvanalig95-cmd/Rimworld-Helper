using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// C2, migrations by season and weather (docs/design/living-land-life.md), beside the great herds Rimfolk already has
    /// (Beasts/GreatHerds.cs: in spring and fall a herd crosses the land, its kind now picked by the wild's numbers too).
    /// <list type="bullet">
    /// <item>Birds leave for a cold winter: as the winter begins where its days run 4 °C or colder, the wild birds on the land
    /// gather and leave by the nearest edge, and the game's spawner brings hardly any back until spring; in spring a flock of
    /// the land's own birds comes back, and with it may come the colony's event of the birds coming back, which names them
    /// (Council_Evt_BirdsReturn: only in the days after such a flock, docs/content-B3-proposals.md R2).</item>
    /// <item>Animals flee a fire toward the colony's water: a big fire on the map sends the wild animals near it running for
    /// the water by the colony (or away from it where there is none), once a day.</item>
    /// <item>In a drought (a brown land) a few wild animals come down to drink at the water by the colony every few days.</item>
    /// </list>
    /// </summary>
    public static class WildMigrations
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        // ---------------- Birds ----------------

        /// <summary>A cold winter begins: the wild birds on the land leave together, kind by kind, and are kept away till spring.</summary>
        internal static string BirdsLeave(Map map, WildBook b, List<Pawn> on)
        {
            if (!ColdWinter(map)) return "this winter isn't cold enough to send the birds away";
            b.birdsAway = b.SeasonKeyNow;
            b.Refresh();
            var flocks = on.Where(p => WildLife.Free(p) && WildLife.Bird(p.kindDef)).GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).Take(3).ToList();
            if (flocks.Count == 0) return "the birds are away for the winter (none on the land now)";
            foreach (var g in flocks)
            {
                var birds = g.ToList();
                try
                {
                    LordMaker.MakeNewLord(null, new LordJob_ExitMapBest(LocomotionUrgency.Walk), map, birds);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the wild: the birds leaving", e);
                }
                // A flock rising from among them and flying off toward the edge (Quiet Wonders', where it is on).
                QWLand.BirdsLeave(map, WildLife.Middle(birds), birds.Count);
            }
            var most = flocks[0];
            Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_Wild_BirdsLeave".Translate(WildLife.Many(most.Key).Named("KIND")).Resolve(), new LookTargets(most.Cast<Thing>()),
                MessageTypeDefOf.NeutralEvent);
            // apart: someone who sees them go, to nobody in particular.
            WildLife.Say(WildLife.Seer(map, most.First().Position), "birds:leave", WildLife.Many(most.Key));
            return flocks.Sum(g => g.Count()) + " birds leave";
        }

        /// <summary>The winter now runs cold: its days 4 °C or colder on average here, or its snow season.</summary>
        private static bool ColdWinter(Map map)
        {
            var c = LandClimate.SeasonNow(map);
            if (c.snowSeason) return true;
            return GenTemperature.AverageTemperatureAtTileForTwelfth(map.Tile, GenLocalDate.Twelfth(map)) + LandClimate.TempNow(map) <= WildMath.BirdsLeaveBelow;
        }

        /// <summary>Spring after the birds left: a flock of the land's own birds that suits the spring comes back in at an edge.</summary>
        internal static string BirdsBack(Map map, WildBook b, int winterKey)
        {
            if (b.birdsAway < 0) return "the birds weren't away";
            b.birdsAway = -1;
            b.Refresh();
            var kinds = WildLife.LandKinds(map, WildLife.Bird);
            if (kinds.Count == 0 || !WildLife.Edge(map, IntVec3.Invalid, out var edge)) return "no bird of this land suits the spring";
            var kind = kinds.RandomElementByWeight(x => x.weight).kind;
            var flock = WildLife.Arrive(map, kind, Rand.RangeInclusive(3, WildMath.FlockMax), edge);
            if (flock.Count == 0) return "none came";
            // A flock flying in from the edge and coming down where they arrived (Quiet Wonders', where it is on).
            QWLand.BirdsArrive(map, edge, WildLife.Middle(flock), flock.Count);
            // The flock the colony's event of the birds coming back speaks of, for the days after (Happenings/Workers_Setting.cs, BirdsBackKind).
            b.birdsBackTick = Now;
            b.birdsBackKind = kind.defName;
            if (BirdsEvent(map)) return flock.Count + " " + kind.defName + " back, with the event";
            Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_Wild_BirdsBack".Translate(WildLife.Many(kind).Named("KIND")).Resolve(), new LookTargets(flock.Cast<Thing>()),
                MessageTypeDefOf.PositiveEvent);
            return flock.Count + " " + kind.defName + " back";
        }

        /// <summary>The colony's event of the birds coming back.</summary>
        internal const string BirdsEventDef = "Council_Evt_BirdsReturn";

        /// <summary>
        /// As the flock comes back: at the good events' setting, half the time, the colony's event of the birds coming back comes
        /// with it (when it can come now: world events on, nothing waiting for an answer, its wait since last time), through the
        /// storyteller as the seasonal events do. Otherwise it may still be drawn in the days after (LandRolesMath.BirdsBackDays).
        /// </summary>
        private static bool BirdsEvent(Map map)
        {
            var d = DefDatabase<IncidentDef>.GetNamedSilentFail(BirdsEventDef);
            if (d == null || MapFacts.ThreatOn(map) || HappeningTracker.WaitingAt(map)) return false;
            if (!Rand.Chance(LandRolesMath.BirdsOnArrival * Mathf.Clamp01(EventSigns.Weight(d)))) return false;
            try
            {
                var parms = StorytellerUtility.DefaultParmsNow(d.category, map);
                return d.TargetAllowed(map) && d.Worker.CanFireNow(parms) && Find.Storyteller.TryFire(new FiringIncident(d, null, parms), false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: the birds' event", e);
                return false;
            }
        }

        // ---------------- Fire ----------------

        /// <summary>
        /// A big fire on the map (the game's own reading of its danger): the wild animals near it, eight at most, run for the
        /// water by the colony, or away from the fire where there is none; once a day.
        /// </summary>
        internal static string Fire(Map map, WildBook b, int now)
        {
            if (map.fireWatcher == null || !map.fireWatcher.LargeFireDangerPresent) return "no big fire here";
            int today = b.Today;
            if (b.lastFire == today) return "the animals already ran from a fire today";
            var fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
            var outdoors = new List<IntVec3>();
            for (int i = 0; i < fires.Count && outdoors.Count < 300; i++)
                if (fires[i] != null && fires[i].Spawned && !fires[i].Position.Roofed(map)) outdoors.Add(fires[i].Position);
            if (outdoors.Count < 10) return "the fire is indoors or small";
            var mid = new IntVec3((int)outdoors.Average(c => c.x), 0, (int)outdoors.Average(c => c.z));
            var runners = WildLife.On(map).Where(p => WildLife.Free(p) && p.Position.InHorDistOf(mid, WildMath.FireReach)).OrderBy(p => p.Position.DistanceToSquared(mid))
                .Take(WildMath.FireRunners).ToList();
            if (runners.Count == 0) return "no wild animal near the fire";
            b.lastFire = today;
            var water = WildLife.Water(map, today);
            bool toWater = water.IsValid && water.DistanceToSquared(mid) > 15 * 15;
            foreach (var p in runners)
            {
                IntVec3 to;
                if (toWater) to = CellFinder.RandomClosewalkCellNear(water, map, 5);
                else
                {
                    var away = (p.Position - mid).ToVector3();
                    if (away.sqrMagnitude < 1f) away = new Vector3(1f, 0f, 0f);
                    var far = p.Position + (away.normalized * 30f).ToIntVec3();
                    to = CellFinder.RandomClosewalkCellNear(new IntVec3(Mathf.Clamp(far.x, 1, map.Size.x - 2), 0, Mathf.Clamp(far.z, 1, map.Size.z - 2)), map, 5);
                }
                var job = JobMaker.MakeJob(JobDefOf.Goto, to);
                job.locomotionUrgency = LocomotionUrgency.Sprint;
                p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                // Dust kicked up as it breaks into a run (Quiet Wonders', where it is on; nothing without it, as before).
                QWLand.Running(map, p);
            }
            Tell.Message(NewsKind.Land, Importance.Notable, map, (toWater ? "CC_Wild_FireWater" : "CC_Wild_FireAway").Translate().Resolve(), new LookTargets(runners.Cast<Thing>()),
                MessageTypeDefOf.NeutralEvent);
            return runners.Count + " ran" + (toWater ? " for the water" : " away");
        }

        // ---------------- The drink in a drought ----------------

        /// <summary>A brown land: every few days a few wild animals (no hunters) come down to drink at the water by the colony.</summary>
        internal static string Drink(Map map, WildBook b, int today, int now)
        {
            if (today - b.lastDrink < WildMath.DrinkGapDays) return "they came to drink lately";
            var water = WildLife.Water(map, today);
            if (!water.IsValid) return "no water near the colony";
            var come = WildLife.On(map).Where(p => WildLife.Free(p) && WildMath.Prey(WildLife.ClassOf(p.kindDef)) && !WildLife.Bird(p.kindDef)
                                                   && !p.Position.InHorDistOf(water, 20f) && p.CanReach(water, PathEndMode.OnCell, Danger.Some))
                .GroupBy(p => p.kindDef).OrderByDescending(g => g.Count()).FirstOrDefault()?.OrderBy(p => p.Position.DistanceToSquared(water)).Take(Rand.RangeInclusive(2, WildMath.DrinkMax)).ToList();
            if (come == null || come.Count == 0) return "no wild animal to come";
            b.lastDrink = today;
            foreach (var p in come)
                p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, CellFinder.RandomClosewalkCellNear(water, map, 3)), JobCondition.InterruptForced, null, false, true);
            var kind = come[0].kindDef;
            Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_Wild_Drink".Translate((come.Count == 1 ? kind.label : WildLife.Many(kind)).Named("KIND")).Resolve(),
                new LookTargets(come.Cast<Thing>()), MessageTypeDefOf.NeutralEvent);
            return come.Count + " " + kind.defName + " to drink";
        }

        // ---------------- The great herds ----------------

        /// <summary>The great herd's choice of kind (Beasts/GreatHerds.cs): a kind booming on the land crosses it more often, a crashed one less.</summary>
        public static float HerdWeight(Map map, PawnKindDef kind) => WildBook.MigrationsOn ? WildMath.Clamp(WildNumbers.NumberOf(map, kind), 0.3f, 2f) : 1f;
    }
}
