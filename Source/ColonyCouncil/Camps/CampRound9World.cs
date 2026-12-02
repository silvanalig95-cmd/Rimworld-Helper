using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // The content round 9's camps, the land and the world's half (docs/content-round-9-world.md, R9W-K1 to R9W-K4; Defs/CampDefs/
    // Rimfolk_Round9_Camps_World.xml): shepherds on the high pasture (the hills and mountains), eel-trappers in the marsh,
    // swineherds at the pannage in the fall woods, and naturalists come to see what is new on the land (the living land's
    // newcomers, or its boom of game). Each is a camp kind with ways of its own (Camps/CampWorker.cs): where it fits, and what
    // its people do by day, a word said as they do it (the camp's moments). What the colony buys of them, learns from them or
    // is paid by them is the frame's own (goods carried to the gate, a lesson, silver set out at the camp's edge). Nothing of
    // their own is saved. The pure rules are Happenings/Round9WorldMath.cs (R9WMath).

    /// <summary>What the round's camps share.</summary>
    public static class R9WCamps
    {
        public const string Shepherds = "Rimfolk_Camp_Shepherds", EelTrappers = "Rimfolk_Camp_EelTrappers", Swineherds = "Rimfolk_Camp_Swineherds",
            Naturalists = "Rimfolk_Camp_Naturalists";

        public static readonly string[] Kinds = { Shepherds, EelTrappers, Swineherds, Naturalists };

        public static bool HighGround(Map map)
        {
            var l = Lands.Of(map);
            return l.Contains("hills") || l.Contains("mountains");
        }

        /// <summary>Their own animals at the camp, up and about.</summary>
        public static List<Pawn> Beasts(Camp c) => R8CCamps.Beasts(c);

        /// <summary>One of their beasts nobody of them is working with now, that this one can reach.</summary>
        public static Pawn FreeBeast(Camp c, Pawn p, string kindPart)
        {
            var busy = CampRound3.Up(c).Where(x => x != p && x.CurJob != null).Select(x => x.CurJob.targetA.Thing).ToList();
            return Beasts(c).Where(b => (kindPart == null || b.def.defName.IndexOf(kindPart, StringComparison.OrdinalIgnoreCase) >= 0) && !busy.Contains(b)
                                        && p.CanReach(b, PathEndMode.Touch, Danger.Some)).RandomElementWithFallback();
        }

        /// <summary>Water near their camp, clear of the colony, that one of them can walk to the edge of; Invalid with none.</summary>
        public static IntVec3 WaterNear(Camp c, Pawn p, float reach)
        {
            var map = c.map;
            foreach (var x in GenRadial.RadialCellsAround(c.FireCell, reach, true))
            {
                if (!x.InBounds(map) || x.Fogged(map) || !(x.GetTerrain(map) is TerrainDef t) || !t.IsWater || !c.ClearOfColony(x)) continue;
                var stand = CampRound2.Near(c, p, x, 2);
                if (stand.IsValid && stand.GetTerrain(map)?.IsWater != true) return x;
            }
            return IntVec3.Invalid;
        }
    }

    // ===================== R9W-K1. Shepherds on the high pasture =====================

    /// <summary>
    /// Shepherds on the high pasture (R9W-K1): on hills or mountains, in the warm half of the year, a family with their flock
    /// and a dog takes the summer grazing on the colony's high ground. By day one of them tends a sheep by their picket (the
    /// sheep standing for it) or spins wool by the fire. The colony may buy a fleece or learn how they keep a flock.
    /// </summary>
    public class CampWorker_R9WShepherds : CampWorker
    {
        public override bool FitsMap(Map map)
        {
            var s = GenLocalDate.Season(map);
            return map != null && R9WMath.ShepherdsFit(R9WCamps.HighGround(map), s == Season.Spring || s == Season.Summer || s == Season.Fall || s == Season.PermanentSummer);
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            if (c.map == null || p == c.trader || !Rand.Chance(0.4f)) return null;
            var sheep = R9WCamps.FreeBeast(c, p, "Sheep") ?? R9WCamps.FreeBeast(c, p, "Goat");
            if (sheep != null && Rand.Chance(0.6f))
            {
                var def = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_R9W_CampTendFlock");
                if (def == null) return null;
                c.SayMoment(p, "flock", 0.25f);
                return JobMaker.MakeJob(def, sheep);
            }
            var at = CampRound3.ByFire(c, p, 3);
            if (!at.IsValid) return null;
            c.SayMoment(p, "spin", 0.2f);
            return CampRound2.Work("Rimfolk_R9W_CampSpin", at, new LocalTargetInfo(c.FireCell));
        }
    }

    // ===================== R9W-K2. Eel-trappers in the marsh =====================

    /// <summary>
    /// Eel-trappers (R9W-K2): on marsh or wet land with water near, out of the frost, two or three trappers set their wicker
    /// traps along the water near their camp and take them up again, a splash as they go (Quiet Wonders' where it is on). The
    /// colony may buy their eels (Vanilla Fishing Expanded's, else Odyssey's fish of still water) or learn how they set a trap.
    /// </summary>
    public class CampWorker_R9WEelTrappers : CampWorker
    {
        public static readonly string[] Eels = { "VCEF_RawEel", "Fish_Catfish", "Fish_Tilapia" };

        public override bool FitsMap(Map map)
        {
            if (map == null || R9WWorld.First(Eels) == null) return false;
            var l = Lands.Of(map);
            bool water = WildLife.Water(map, GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map)).IsValid;
            return R9WMath.TrappersFit(l.Contains("swamp"), (map.TileInfo?.rainfall ?? 0f) > 1600f, water, map.mapTemperature.OutdoorTemp);
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            var map = c.map;
            if (map == null || p == c.trader || !Rand.Chance(0.4f)) return null;
            if (CampRound3.Up(c).Count(x => x.CurJobDef?.defName == "Rimfolk_R9W_CampSetTraps") >= 2) return null;
            var water = R9WCamps.WaterNear(c, p, 24f);
            if (!water.IsValid) return null;
            var at = CampRound2.Near(c, p, water, 2);
            if (!at.IsValid || at.GetTerrain(map)?.IsWater == true) return null;
            R8CCamps.Splash(map, water);
            c.SayMoment(p, "traps", 0.25f);
            return CampRound2.Work("Rimfolk_R9W_CampSetTraps", at, new LocalTargetInfo(water));
        }
    }

    // ===================== R9W-K3. Swineherds at the pannage =====================

    /// <summary>
    /// Swineherds at the pannage (R9W-K3): in the fall, on wooded land with grown trees enough near the colony, a few
    /// swineherds bring their pigs to root for the fallen mast under the trees. By day one of them minds a pig by their picket.
    /// The colony may buy a side of pork, take their fee for the pannage (silver set out at their camp), or learn how they keep
    /// pigs.
    /// </summary>
    public class CampWorker_R9WSwineherds : CampWorker
    {
        public override bool FitsMap(Map map) =>
            map != null && R9WMath.SwineherdsFit(GenLocalDate.Season(map) == Season.Fall, Lands.Of(map).Contains("forest") || Lands.Of(map).Contains("boreal") || Lands.Of(map).Contains("jungle"),
                CampWorker_R4KWoodcarvers.WildTrees(map, 20));

        public override Job DayJob(Camp c, Pawn p)
        {
            if (c.map == null || p == c.trader || !Rand.Chance(0.4f)) return null;
            var pig = R9WCamps.FreeBeast(c, p, "Pig") ?? R9WCamps.FreeBeast(c, p, "Boar");
            if (pig == null) return null;
            var def = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_R9W_CampMindPigs");
            if (def == null) return null;
            c.SayMoment(p, "pigs", 0.25f);
            return JobMaker.MakeJob(def, pig);
        }
    }

    // ===================== R9W-K4. Naturalists =====================

    /// <summary>
    /// Naturalists (R9W-K4): when the living land has something new on it (a plant or a beast come from another land, its
    /// newcomers' record) or a boom of game, two or three naturalists of a people camp near the colony to see it. By day one of
    /// them walks out to one of the newcomer plants (else a wild beast of the land) and sketches it. The colony may have one of
    /// its people guide them (a lesson by their side, and their fee set out at their camp) or learn from their notes.
    /// </summary>
    public class CampWorker_R9WNaturalists : CampWorker
    {
        /// <summary>The newcomer kinds on the land now (arrived or settled, not gone), from the living land's record.</summary>
        public static int Newcomers(Map map)
        {
            var b = NewcomerBook.Of(map);
            return b == null || !NewcomerBook.NewcomersOn ? 0 : b.Kinds.Count(k => k != null && k.state != NewcomerState.Gone);
        }

        public override bool FitsMap(Map map) => map != null && R9WMath.NaturalistsFit(Newcomers(map), R9WMath.GameYear(SituationWorker_R9WGameYear.Best(map)));

        /// <summary>Something to sketch: a plant of a newcomer kind, else a wild animal, near their camp and clear of the colony.</summary>
        private static Thing Subject(Camp c)
        {
            var map = c.map;
            var b = NewcomerBook.Of(map);
            if (b != null)
                foreach (var k in b.Kinds.Where(k => k != null && !k.animal && k.state != NewcomerState.Gone).InRandomOrder())
                {
                    var d = DefDatabase<ThingDef>.GetNamedSilentFail(k.def);
                    var t = d == null ? null : map.listerThings.ThingsOfDef(d).Where(x => x.Spawned && c.ClearOfColony(x.Position) && x.Position.InHorDistOf(c.FireCell, 40f))
                        .RandomElementWithFallback();
                    if (t != null) return t;
                }
            return WildLife.On(map).Where(x => WildLife.Free(x) && !x.RaceProps.predator && c.ClearOfColony(x.Position) && x.Position.InHorDistOf(c.FireCell, 35f)).RandomElementWithFallback();
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            if (c.map == null || p == c.trader || !Rand.Chance(0.35f)) return null;
            var t = Subject(c);
            if (t == null) return null;
            var at = CampRound2.Near(c, p, t.Position, 3);
            if (!at.IsValid) return null;
            c.SayMoment(p, "sketch", 0.25f);
            return CampRound2.Work("Rimfolk_R9W_CampSketch", at, new LocalTargetInfo(t.Position));
        }
    }
}
