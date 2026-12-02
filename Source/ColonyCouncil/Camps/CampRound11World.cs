using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 11's camps (docs/content-round-11-world.md, R11W-K1 to R11W-K5; Defs/CampDefs/Rimfolk_Round11_Camps_World.xml):
    // hay-mowers on open grassland in summer, boatmen tied up on the colony's river, lake or shore, honey-hunters in warm woods,
    // berry-pickers on the cooler lands in late summer, and charcoal-burners in the woods in the cool months. Each is a camp kind
    // with ways of its own (Camps/CampWorker.cs): where it fits (R11WMath), and what its people do by day, a word said as they do
    // it (the camp's moments) and Quiet Wonders' look where it shows, the game's own after. What the colony buys of them, sells
    // them, learns from them or is given by them is the frame's own (goods carried to the gate or to their fire, a lesson, goods
    // set out at the camp's edge), with one small piece of their own: what a camp pays for goods the colony carries to its fire.
    // Nothing of their own is saved.

    /// <summary>What the round's camps share: the land's wild grass, berry bushes and trees near the colony, and the honey of the mods.</summary>
    public static class R11WCamps
    {
        public const string Mowers = "Rimfolk_Camp_R11W_Mowers", Boatmen = "Rimfolk_Camp_R11W_Boatmen", HoneyHunters = "Rimfolk_Camp_R11W_HoneyHunters",
            BerryPickers = "Rimfolk_Camp_R11W_BerryPickers", Charcoal = "Rimfolk_Camp_R11W_Charcoal";

        public static readonly string[] Kinds = { Mowers, Boatmen, HoneyHunters, BerryPickers, Charcoal };

        /// <summary>The mods' honey, the first that is in the game (Medieval 2's raw honey, then RimBees'); none without them.</summary>
        public static readonly string[] Honeys = { "VFEM2_Honey", "RB_BaseHoney" };

        public static ThingDef Honey => R9WWorld.First(Honeys);

        /// <summary>
        /// A wild grass: a plant that is no tree, yields nothing to harvest and is eaten by grazers, sown by nobody; never one the
        /// game itself won't cut (the anima grass round its tree, the moss of a Gauranlen tree: review of round 11).
        /// </summary>
        public static bool WildGrass(Plant p) =>
            p != null && !p.sown && p.def.plant != null && !p.def.plant.IsTree && p.def.plant.harvestedThingDef == null && p.def.ingestible != null
            && !p.def.plant.Sowable && p.def.plant.allowAutoCut;

        /// <summary>A wild berry bush: a plant sown by nobody whose harvest is berries (the game's, a mod's).</summary>
        public static bool BerryBush(Plant p)
        {
            var h = p?.def?.plant?.harvestedThingDef;
            return h != null && !p.sown && !p.def.plant.IsTree && h.IsNutritionGivingIngestible
                   && (h.defName.IndexOf("berr", StringComparison.OrdinalIgnoreCase) >= 0 || p.def.defName.IndexOf("berry", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>How many plants of a kind stand on the map outside any zone of the colony's (counted up to <paramref name="most"/>).</summary>
        public static int Count(Map map, Func<Plant, bool> which, int most)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
            {
                if (!(t is Plant p) || !which(p) || map.zoneManager.ZoneAt(p.Position) != null) continue;
                if (++n >= most) break;
            }
            return n;
        }

        /// <summary>On a map with water near the colony: a bank within the wild's reach of its middle (WildLife.Water), today's look.</summary>
        public static bool Water(Map map) => map != null && WildLife.Water(map, GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map)).IsValid;

        /// <summary>A grown wild tree near their fire and clear of the colony (nobody's, not marked for anything), or null.</summary>
        public static Plant TreeNear(Camp c, float radius)
        {
            var map = c?.map;
            if (map == null) return null;
            return GenRadial.RadialDistinctThingsAround(c.FireCell, map, radius, true).OfType<Plant>()
                .Where(t => !t.sown && t.def.plant != null && t.def.plant.IsTree && t.def.plant.harvestedThingDef == ThingDefOf.WoodLog && t.Growth >= CampLandMath.TreeGrown
                            && map.designationManager.DesignationOn(t) == null && c.ClearOfColony(t.Position))
                .RandomElementWithFallback();
        }

        /// <summary>
        /// Where a camp that lives by something on the land pitches (review of round 11): open ground clear of the colony near the
        /// nearest of <paramref name="cells"/> out past the colony's ground and seen, else where camps usually go.
        /// </summary>
        public static IntVec3 SiteBy(Map map, IntVec3 usual, bool shade, IEnumerable<IntVec3> cells, float min, float max)
        {
            if (map == null || cells == null) return usual;
            var mid = CampSite.ColonyCenter(map);
            if (!mid.IsValid) mid = map.Center;
            var home = map.areaManager.Home;
            var best = IntVec3.Invalid;
            int bestD = int.MaxValue;
            foreach (var c in cells)
            {
                if (!c.InBounds(map) || c.Fogged(map) || home != null && home[c] || c.InHorDistOf(mid, CampSite.MinFromColony - 3)) continue;
                int d = c.DistanceToSquared(mid);
                if (d >= bestD) continue;
                bestD = d;
                best = c;
            }
            if (!best.IsValid) return usual;
            var site = CampLand.TryFindNear(map, best, min, max, shade);
            return site.IsValid ? site : usual;
        }

        /// <summary>Water with dry standing ground beside it, a bank a boat is drawn up on: every other cell of the map looked at.</summary>
        public static IEnumerable<IntVec3> Banks(Map map)
        {
            for (int x = 2; x < map.Size.x - 2; x += 2)
                for (int z = 2; z < map.Size.z - 2; z += 2)
                {
                    var c = new IntVec3(x, 0, z);
                    if (!(c.GetTerrain(map) is TerrainDef t) || !t.IsWater) continue;
                    if (GenAdj.CardinalDirections.Any(d => (c + d).InBounds(map) && (c + d).Standable(map) && (c + d).GetTerrain(map)?.IsWater != true)) yield return c;
                }
        }

        /// <summary>Where the land's wild berry bushes stand, outside any of the colony's zones.</summary>
        public static IEnumerable<IntVec3> Bushes(Map map) =>
            map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>().Where(p => BerryBush(p) && map.zoneManager.ZoneAt(p.Position) == null).Select(p => p.Position);

        /// <summary>One of theirs at work on their own job's spot (standing on its cell, the job begun).</summary>
        public static bool AtWork(Pawn p, string job) =>
            p != null && p.Spawned && p.CurJobDef?.defName == job && p.CurJob.targetA.IsValid && p.Position == p.CurJob.targetA.Cell;
    }

    /// <summary>
    /// What the camp pays for goods the colony carries to its fire (the charcoal-burners' logs, the boatmen's mending wood):
    /// <see cref="count"/> of <see cref="what"/> at their plain worth times <see cref="factor"/>, in tens, set out at the camp's
    /// edge from their purse and their own (Camp.GiveGoods). Goes beside the carrying itself (DilemmaEffect_CarryOut, to Camp).
    /// </summary>
    public class DilemmaEffect_R11WCampPays : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public string what = "wood";
        public int count;
        public float factor = 1f;

        public int Amount => R11WMath.Price(Missions.UnitValue(what == "wood" ? ThingDefOf.WoodLog.defName : what), count, factor);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (CampOnMap.For(ctx) == null || count <= 0) return;
            sheet.Silver(Amount);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOnMap.For(ctx);
            if (c == null || count <= 0) return;
            try
            {
                c.GiveGoods("silver", Amount, null);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 camps: the camp pays", e);
            }
        }
    }

    /// <summary>The boatmen's cargo, bought at the gate: the goods of their people's age (the low water's own, World/Variety/WorldRound11.cs).</summary>
    public class DilemmaEffect_R11WCargo : DilemmaEffect_CampBringsAny
    {
        protected override ThingDef Thing(DilemmaContext ctx) => SituationWorker_R11WLowWater.Cargo(CampOnMap.For(ctx)?.faction);
    }

    /// <summary>The honey-hunters' share for the trees on the colony's land: the honey of the player's mods that is in the game, set out at the camp's edge.</summary>
    public class DilemmaEffect_R11WHoneyShare : DilemmaEffect_CampGives
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var d = R11WCamps.Honey;
            if (d == null) return;
            what = d.defName;
            base.Describe(ctx, sheet);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var d = R11WCamps.Honey;
            if (d == null) return;
            what = d.defName;
            base.Apply(ctx);
        }
    }

    // ===================== R11W-K1. Hay-mowers =====================

    /// <summary>
    /// Hay-mowers (R11W-K1): in summer, on open grassland or open land fit for hay with wild grass enough near the colony, a
    /// gang of mowers takes the wild grass round their camp. By day one of them mows: they stand at the grass and cut, a few
    /// plants an hour round where they stand, earth and a leaf where the scythe goes (Quiet Wonders'), else the game's dust.
    /// The colony may buy their hay, take a share of it for the grass, or learn the scythe.
    /// </summary>
    public class CampWorker_R11WMowers : CampWorker
    {
        public const string Job = "Rimfolk_R11W_CampMow";

        public override bool FitsMap(Map map) =>
            map != null && R11WMath.MowersFit(Lands.Of(map).Contains("grassland"), R11WWorld.Wooded(map), R11WWorld.Temp(map), R11WWorld.Rain(map),
                R11WCamps.Count(map, R11WCamps.WildGrass, R11WMath.MowersGrass));

        public override Job DayJob(Camp c, Pawn p)
        {
            var map = c.map;
            if (map == null || p == c.trader || !Rand.Chance(0.4f)) return null;
            if (CampRound3.Up(c).Count(x => x.CurJobDef?.defName == Job) >= 2) return null;
            var grass = GenRadial.RadialDistinctThingsAround(c.FireCell, map, 18f, true).OfType<Plant>()
                .Where(g => R11WCamps.WildGrass(g) && c.ClearOfColony(g.Position) && map.zoneManager.ZoneAt(g.Position) == null && g.Position.Standable(map)
                            && p.CanReach(g.Position, PathEndMode.OnCell, Danger.Some))
                .RandomElementWithFallback();
            if (grass == null) return null;
            c.SayMoment(p, "mow", 0.25f);
            return CampRound2.Work(Job, grass.Position, new LocalTargetInfo(grass.Position));
        }

        /// <summary>Each hour, those at the grass cut a few plants round where they stand.</summary>
        public override void Hourly(Camp c, int hour)
        {
            var map = c.map;
            if (map == null) return;
            foreach (var p in CampRound3.Up(c).Where(x => R11WCamps.AtWork(x, Job)))
            {
                int cut = 0;
                foreach (var cell in GenRadial.RadialCellsAround(p.Position, 1.5f, true))
                {
                    if (cut >= R11WMath.MowPerHour || !cell.InBounds(map) || !c.ClearOfColony(cell) || map.zoneManager.ZoneAt(cell) != null) continue;
                    if (!(cell.GetPlant(map) is Plant g) || !R11WCamps.WildGrass(g)) continue;
                    try
                    {
                        g.Destroy();
                        cut++;
                        if (!QWSweep.Uprooted(map, cell)) FleckMaker.ThrowDustPuff(cell, map, 0.5f);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("round 11 camps: the mowing", e);
                        return;
                    }
                }
            }
        }
    }

    // ===================== R11W-K2. Boatmen =====================

    /// <summary>
    /// Boatmen (R11W-K2): from spring to fall, on a river, a lake or the coast, above freezing, boatmen tie up at the colony's
    /// water and camp by it. By day one of them mends the boat at the water's edge, a splash as they go (Quiet Wonders', else
    /// the game's). The colony may buy their cargo (by their people's age), sell them wood for the mending, or learn how they
    /// caulk a hull.
    /// </summary>
    public class CampWorker_R11WBoatmen : CampWorker
    {
        public const string Job = "Rimfolk_R11W_CampMendBoat";

        public override bool FitsMap(Map map)
        {
            if (map == null) return false;
            var l = Lands.Of(map);
            return R11WMath.BoatmenFit(l.Contains("river") || l.Contains("lake") || l.Contains("coast"), R11WCamps.Water(map), map.mapTemperature.OutdoorTemp);
        }

        /// <summary>
        /// By the water: their boat is drawn up on the bank (review of round 11: pitched where camps usually go, on the player's
        /// river map six sites in ten lay beyond the reach their mending looks for water in, and the boat was never seen to).
        /// </summary>
        public override IntVec3 SiteFor(Map map, IntVec3 usual, bool shade) => R11WCamps.SiteBy(map, usual, shade, R11WCamps.Banks(map), 5f, 18f);

        public override Job DayJob(Camp c, Pawn p)
        {
            var map = c.map;
            if (map == null || p == c.trader || !Rand.Chance(0.35f)) return null;
            if (CampRound3.Up(c).Count(x => x.CurJobDef?.defName == Job) >= 1) return null;
            var water = R9WCamps.WaterNear(c, p, 26f);
            if (!water.IsValid) return null;
            var at = CampRound2.Near(c, p, water, 2);
            if (!at.IsValid || at.GetTerrain(map)?.IsWater == true) return null;
            R8CCamps.Splash(map, water);
            c.SayMoment(p, "boat", 0.25f);
            return CampRound2.Work(Job, at, new LocalTargetInfo(water));
        }
    }

    // ===================== R11W-K3. Honey-hunters =====================

    /// <summary>
    /// Honey-hunters (R11W-K3): from spring to fall, in warm woods (R11WMath.HoneyFit), a few honey-hunters smoke the bees out of
    /// the hollow trees near their camp. By day one of them goes to a grown wild tree clear of the colony and smokes it, smoke
    /// going up the trunk (Quiet Wonders', else the game's). Only where the player's mods have honey. The colony may buy honey,
    /// take a share for the trees on its land, or have one of its own go up with them.
    /// </summary>
    public class CampWorker_R11WHoneyHunters : CampWorker
    {
        public const string Job = "Rimfolk_R11W_CampSmokeBees";

        public override bool FitsMap(Map map) =>
            map != null && R11WMath.HoneyFit(R11WCamps.Honey != null, R11WWorld.Temp(map), R11WWorld.Wooded(map), CampWorker_R4KWoodcarvers.WildTrees(map, R11WMath.HoneyTrees));

        public override Job DayJob(Camp c, Pawn p)
        {
            var map = c.map;
            if (map == null || p == c.trader || !Rand.Chance(0.35f)) return null;
            var tree = R11WCamps.TreeNear(c, 28f);
            if (tree == null) return null;
            var at = CampRound2.Near(c, p, tree.Position, 1);
            if (!at.IsValid) return null;
            Smoke(map, tree);
            c.SayMoment(p, "smoke", 0.25f);
            return CampRound2.Work(Job, at, new LocalTargetInfo(tree.Position));
        }

        /// <summary>Each hour, smoke goes up the trunk of the tree each of them is at.</summary>
        public override void Hourly(Camp c, int hour)
        {
            var map = c.map;
            if (map == null) return;
            foreach (var p in CampRound3.Up(c).Where(x => R11WCamps.AtWork(x, Job)))
                if (p.CurJob.targetB.IsValid && p.CurJob.targetB.Cell.GetPlant(map) is Plant tree) Smoke(map, tree);
        }

        private static void Smoke(Map map, Plant tree)
        {
            try
            {
                var at = tree.DrawPos + new Vector3(0f, 0f, 0.5f);
                if (!QWSweep.Smoke(map, at, 0.9f)) FleckMaker.ThrowSmoke(at, map, 0.9f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 camps: the bees smoked", e);
            }
        }
    }

    // ===================== R11W-K4. Berry-pickers =====================

    /// <summary>
    /// Berry-pickers (R11W-K4): in late summer and fall, on the cooler lands (R11WMath.BerryFit) with wild berry bushes enough
    /// near the colony, a family of pickers gathers the land's wild berries (their kind's gathering, the game's own harvest:
    /// CampKindDef.gathers, the bushes of the game and the player's mods first). Now and then, as one of them picks, a word and
    /// a few leaves shaken from the bush (Quiet Wonders' only; nothing showed there before). The colony may buy berries, take a
    /// share for its bushes, or learn where the best grow.
    /// </summary>
    public class CampWorker_R11WBerryPickers : CampWorker
    {
        public override bool FitsMap(Map map) =>
            map != null && R11WMath.BerryFit(R11WWorld.Temp(map), R11WCamps.Count(map, R11WCamps.BerryBush, R11WMath.BerryBushes));

        /// <summary>By the wild bushes they come for, so their day's gathering reaches them (review of round 11).</summary>
        public override IntVec3 SiteFor(Map map, IntVec3 usual, bool shade) => R11WCamps.SiteBy(map, usual, shade, R11WCamps.Bushes(map), 4f, 16f);

        public override void Hourly(Camp c, int hour)
        {
            var map = c.map;
            if (map == null) return;
            foreach (var p in CampRound3.Up(c))
            {
                if (!(p.CurJob?.targetA.Thing is Plant bush) || !R11WCamps.BerryBush(bush) || !p.Position.AdjacentTo8WayOrInside(bush.Position)) continue;
                c.SayMoment(p, "pick", 0.3f);
                QWSweep.Shaken(map, bush);
            }
        }
    }

    // ===================== R11W-K5. Charcoal-burners =====================

    /// <summary>
    /// Charcoal-burners (R11W-K5): in the cool months, in woods (R11WMath.CharcoalFit), a crew builds a clamp of logs by their
    /// fire and burns it slowly down to charcoal for the smiths of their people. They fell a little of the land's wood for it
    /// (the kind's own felling, CampKindDef.chopsPerDay). By day one of them tends the clamp, smoke and embers rising from it
    /// (Quiet Wonders', else the game's smoke). The colony may sell them logs, take their fee for the wood, or learn the burning.
    /// </summary>
    public class CampWorker_R11WCharcoal : CampWorker
    {
        public const string Job = "Rimfolk_R11W_CampClamp";

        public override bool FitsMap(Map map) =>
            map != null && R11WMath.CharcoalFit(R11WWorld.Wooded(map), CampWorker_R4KWoodcarvers.WildTrees(map, R11WMath.CharcoalTrees), R11WWorld.Temp(map));

        public override Job DayJob(Camp c, Pawn p)
        {
            var map = c.map;
            if (map == null || p == c.trader || !Rand.Chance(0.45f)) return null;
            if (CampRound3.Up(c).Count(x => x.CurJobDef?.defName == Job) >= 1) return null;
            var at = CampRound3.ByFire(c, p, 4);
            if (!at.IsValid) return null;
            Clamp(map, at);
            c.SayMoment(p, "clamp", 0.25f);
            return CampRound2.Work(Job, at, new LocalTargetInfo(c.FireCell));
        }

        /// <summary>The ask that carries the colony's logs to their fire (its key in the def; asked once a stay, so its mark has no day).</summary>
        public const string LogsAsk = "logs";

        /// <summary>The day the logs were carried, kept among the camp's own marks the first hour after ("logsSold@123").</summary>
        public const string LogsSold = "logsSold";

        /// <summary>
        /// Each hour, smoke and an ember or two from the clamp being tended; and with the colony's logs at their fire, none of the
        /// land's trees felled for the clamp that day or the next, as the ask says (review of round 11: they felled as before).
        /// </summary>
        public override void Hourly(Camp c, int hour)
        {
            var map = c.map;
            if (map == null) return;
            var marks = c.asksMade;
            if (marks != null)
            {
                int today = GenDate.DaysPassed;
                if (marks.Contains(LogsAsk) && RR11Math.LastAsked(marks, LogsSold) < 0) marks.Add(LogsSold + "@" + today);
                int sold = Math.Max(RR11Math.LastAsked(marks, LogsAsk), RR11Math.LastAsked(marks, LogsSold));
                if (RR11Math.FellingSpared(sold, today)) c.chopsToday = Mathf.Min(c.chopsToday, c.dayChops);
            }
            foreach (var p in CampRound3.Up(c).Where(x => R11WCamps.AtWork(x, Job))) Clamp(map, p.Position);
        }

        private static void Clamp(Map map, IntVec3 at)
        {
            try
            {
                var v = at.ToVector3Shifted();
                if (!QWSweep.Burn(map, v, 1f, 2)) FleckMaker.ThrowSmoke(v, map, 1f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 camps: the clamp", e);
            }
        }
    }
}
