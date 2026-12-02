using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // The content round 9's eight council questions, the land and the world's half (docs/content-round-9-world.md, R9W-C1 to
    // R9W-C8; Defs/DilemmaDefs/Rimfolk_Round9_Council_World.xml), in the flavour style of the council's questions: the long dark
    // of a northern winter, which trees for the winter's wood, a cellar dug into the hill, the beachcomber at first light, the
    // ground the colony felled, the herd up on the hills as the cold comes, the children and the river, more fruit than anyone
    // can eat. Each answer plays out on the map with what exists; the few effects here are thin pieces over the game's own ways:
    // rock marked for the miners, young trees planted one each by those who go, the scrub on a felled patch marked for cutting, a
    // fence marked along the water's edge. No saved collection: one context with a word and a patch's corners. The pure rules
    // are Happenings/Round9WorldMath.cs (R9WMath).

    /// <summary>A council question of the ninth round: a word of its own ({WORD}, {TREE}) and a patch of ground (its corners).</summary>
    public class R9WContext : DilemmaContextMore
    {
        public string word;
        public ThingDef tree;
        public int x0 = -1, z0 = -1, x1 = -1, z1 = -1;

        public bool HasPatch => x0 >= 0 && x1 >= x0 && z1 >= z0;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((word ?? "").Named("WORD"));
            args.Add((tree?.label ?? "").Named("TREE"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref word, "word");
            Scribe_Defs.Look(ref tree, "tree");
            Scribe_Values.Look(ref x0, "x0", -1);
            Scribe_Values.Look(ref z0, "z0", -1);
            Scribe_Values.Look(ref x1, "x1", -1);
            Scribe_Values.Look(ref z1, "z1", -1);
        }
    }

    /// <summary>Shared look-ups of the ninth round's council questions of the land.</summary>
    public static class R9WCouncil
    {
        public static bool HighGround(Map map)
        {
            var l = Lands.Of(map);
            return l.Contains("hills") || l.Contains("mountains");
        }

        public static bool Winter(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Winter || s == Season.PermanentWinter;
        }

        public static bool Summer(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Summer || s == Season.PermanentSummer;
        }

        // ---------------- C3: a cellar in the hill ----------------

        /// <summary>The colony's stored food that spoils, in rooms warmer than a cold store (its count).</summary>
        public static int SpoilingWarm(Map map)
        {
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
            {
                if (!t.Spawned || !t.IsInAnyStorage() || t.TryGetComp<CompRottable>() == null) continue;
                var room = t.GetRoom();
                float temp = room != null && !room.PsychologicallyOutdoors ? room.Temperature : map.mapTemperature.OutdoorTemp;
                if (temp > R9WMath.WarmStore) n += t.stackCount;
            }
            return n;
        }

        private static bool Rock(Map map, IntVec3 c)
        {
            var e = c.GetEdifice(map);
            return e?.def?.building != null && e.def.building.isNaturalRock && !e.def.building.isResourceRock && e.def.mineable && !c.Fogged(map);
        }

        /// <summary>
        /// The rock here stands between two places: open ground on two sides of it that are not one room (a room and the
        /// outside, two rooms, a room and a door). Dug out, it would open one into the other (the cold or the heat in, a way
        /// for raiders through a mountain home's wall), so a cellar or a seam never takes it.
        /// </summary>
        public static bool Divides(Map map, IntVec3 c) => OpensOnto(map, c, null, out _);

        /// <summary>
        /// The room this rock borders (<paramref name="side"/>, the first one found), and whether it also borders open ground of
        /// another (with <paramref name="only"/> given: any room but that one). A hollow dug from one room never reaches
        /// another: each of its cells borders the room it is dug from and no other, so two layers of a wall are never taken
        /// either, the one by the room and the one by the outside.
        /// </summary>
        public static bool OpensOnto(Map map, IntVec3 c, Room only, out Room side)
        {
            side = only;
            if (map == null || !c.InBounds(map)) return false;
            foreach (var d in GenAdj.CardinalDirections)
            {
                var n = c + d;
                if (!n.InBounds(map) || !n.Standable(map)) continue;
                var room = n.GetRoom(map);
                if (room == null) continue;
                if (side == null) side = room;
                else if (room != side) return true;
            }
            return false;
        }

        /// <summary>
        /// The rock cells a cold room (or a niche) would be dug out of: natural rock (no ore) beside open ground nearest the
        /// colony's stores, and the rock behind it, cell by cell into the hill; none marked already, and never rock that stands
        /// between two places (<see cref="Divides"/>: a wall of a mountain home). At most <paramref name="max"/>.
        /// </summary>
        public static List<IntVec3> CellarCells(Map map, int max)
        {
            var cells = new List<IntVec3>();
            if (map == null) return cells;
            var mid = TemplatePlanner.ColonyCenter(map);
            var dm = map.designationManager;
            IntVec3 face = IntVec3.Invalid;
            Room from = null;
            foreach (var c in GenRadial.RadialCellsAround(mid, R9WMath.RockReach, true))
            {
                if (!c.InBounds(map) || !Rock(map, c) || dm.DesignationAt(c, DesignationDefOf.Mine) != null || OpensOnto(map, c, null, out from) || from == null) continue;
                if (!GenAdj.CardinalDirections.Any(d => (c + d).InBounds(map) && (c + d).Standable(map) && !(c + d).Fogged(map))) continue;
                face = c;
                break;
            }
            if (!face.IsValid) return cells;
            var open = new Queue<IntVec3>();
            var seen = new HashSet<IntVec3> { face };
            open.Enqueue(face);
            while (open.Count > 0 && cells.Count < max)
            {
                var c = open.Dequeue();
                // Into the hill from the one side only: never rock that also borders another room or the outside.
                if (!Rock(map, c) || dm.DesignationAt(c, DesignationDefOf.Mine) != null || OpensOnto(map, c, from, out _)) continue;
                cells.Add(c);
                foreach (var d in GenAdj.CardinalDirections.OrderBy(d => (c + d).DistanceToSquared(face)))
                {
                    var n = c + d;
                    if (n.InBounds(map) && seen.Add(n) && n.InHorDistOf(face, 2.9f)) open.Enqueue(n);
                }
            }
            return cells;
        }

        // ---------------- C5: the felled ground ----------------

        /// <summary>A patch of ground the colony felled, still coming back (the living land's record), near the colony; null with none.</summary>
        public static LandPatch Felled(Map map)
        {
            var b = LandBook.Of(map);
            if (b == null || !LandRegrowth.On) return null;
            var mid = TemplatePlanner.ColonyCenter(map);
            return b.Patches.Where(p => p != null && p.cause == LandCause.Felled && p.stage < LandStage.Saplings
                                         && new IntVec3((p.x0 + p.x1) / 2, 0, (p.z0 + p.z1) / 2).InHorDistOf(mid, R9WMath.FelledReach))
                .OrderByDescending(p => p.lost).FirstOrDefault();
        }

        public static IEnumerable<IntVec3> PatchCells(Map map, int x0, int z0, int x1, int z1)
        {
            for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                var c = new IntVec3(x, 0, z);
                if (c.InBounds(map)) yield return c;
            }
        }

        /// <summary>Open ground on the patch a young tree can go in (nothing built, no tree, no zone), a few apart.</summary>
        public static List<IntVec3> PlantCells(Map map, R9WContext ctx, ThingDef tree, int max)
        {
            var list = new List<IntVec3>();
            if (map == null || ctx == null || !ctx.HasPatch || tree == null) return list;
            foreach (var c in PatchCells(map, ctx.x0, ctx.z0, ctx.x1, ctx.z1).InRandomOrder())
            {
                if (list.Count >= max) break;
                if (c.Fogged(map) || c.Roofed(map) || map.zoneManager.ZoneAt(c) != null || c.GetEdifice(map) != null || c.GetFirstItem(map) != null) continue;
                if (c.GetPlant(map) is Plant p && (p.def.plant.IsTree || p.sown)) continue;
                if (!tree.CanEverPlantAt(c, map) || list.Any(x => x.InHorDistOf(c, 2.9f))) continue;
                list.Add(c);
            }
            return list;
        }

        /// <summary>The scrub on the patch (grass, bushes, young trees, never one the colony planted), unmarked, at most <paramref name="max"/>.</summary>
        public static List<Plant> Scrub(Map map, R9WContext ctx, int max)
        {
            var list = new List<Plant>();
            if (map == null || ctx == null || !ctx.HasPatch) return list;
            var dm = map.designationManager;
            foreach (var c in PatchCells(map, ctx.x0, ctx.z0, ctx.x1, ctx.z1))
            {
                if (list.Count >= max) break;
                if (!(c.GetPlant(map) is Plant p) || p.sown || dm.DesignationOn(p) != null || c.Fogged(map)) continue;
                if (p.def.plant.IsTree && p.Growth >= 0.5f) continue;
                list.Add(p);
            }
            return list;
        }

        /// <summary>The kind of tree that stood on the patch, else the land's commonest wild tree for wood.</summary>
        public static ThingDef TreeFor(Map map, LandPatch p)
        {
            var d = p?.tree.NullOrEmpty() == false ? DefDatabase<ThingDef>.GetNamedSilentFail(p.tree) : null;
            if (d?.plant != null && d.plant.IsTree) return d;
            return map.Biome?.AllWildPlants.Where(x => x.plant != null && x.plant.IsTree && x.plant.harvestedThingDef == ThingDefOf.WoodLog)
                .OrderByDescending(x => map.Biome.CommonalityOfPlant(x)).FirstOrDefault();
        }

        // ---------------- C6: the herd up on the hills ----------------

        /// <summary>The colony's livestock out past its home ground (not penned in a pen of its own), the farthest first.</summary>
        public static List<Pawn> HerdOut(Map map)
        {
            var mid = TemplatePlanner.ColonyCenter(map);
            return AnimalFacts.Herd(map).Where(a => a != null && !a.Dead && !a.Downed && a.Spawned && !map.areaManager.Home[a.Position]
                                                    && !a.Position.InHorDistOf(mid, R9WMath.HerdOutFar) && (a.roping == null || !a.roping.IsRoped))
                .OrderByDescending(a => a.Position.DistanceToSquared(mid)).ToList();
        }

        // ---------------- C7: the children and the water ----------------

        /// <summary>The water's edge near the colony: land cells beside water that can be walked on, nearest the middle (a fence's line), at most <paramref name="max"/>.</summary>
        public static List<IntVec3> Bank(Map map, int max)
        {
            var list = new List<IntVec3>();
            if (map == null) return list;
            var mid = TemplatePlanner.ColonyCenter(map);
            var fence = Fence;
            foreach (var c in GenRadial.RadialCellsAround(mid, 30f, true))
            {
                if (list.Count >= max) break;
                if (!c.InBounds(map) || c.Fogged(map) || !c.Standable(map) || c.GetTerrain(map)?.IsWater == true) continue;
                if (!GenAdj.CardinalDirections.Any(d => (c + d).InBounds(map) && (c + d).GetTerrain(map)?.IsWater == true)) continue;
                if (map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null || c.GetEdifice(map) != null || c.GetFirstItem(map) != null) continue;
                if (fence != null && !GenConstruct.CanPlaceBlueprintAt(fence, c, Rot4.North, map, false, null, null, FenceStuff(map)).Accepted) continue;
                list.Add(c);
            }
            return list;
        }

        public static ThingDef Fence => DefDatabase<ThingDef>.GetNamedSilentFail("Fence");

        /// <summary>The fence's stuff: the colony's wood, else whatever the fence takes first.</summary>
        public static ThingDef FenceStuff(Map map)
        {
            var f = Fence;
            if (f == null || !f.MadeFromStuff) return null;
            return ThingDefOf.WoodLog.stuffProps != null && f.stuffCategories.Any(c => ThingDefOf.WoodLog.stuffProps.categories.Contains(c))
                ? ThingDefOf.WoodLog
                : GenStuff.DefaultStuffFor(f);
        }

        // ---------------- C8: more fruit than anyone can eat ----------------

        /// <summary>The raw fruit and vegetables in the colony's stores that will spoil within R9WMath.GlutDays (their count).</summary>
        public static int SpoilingSoon(Map map)
        {
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
            {
                if (!t.Spawned || !t.IsInAnyStorage() || t.def.ingestible == null || (t.def.ingestible.foodType & FoodTypeFlags.VegetableOrFruit) == 0 || t.def.ingestible.IsMeal) continue;
                var rot = t.TryGetComp<CompRottable>();
                if (rot == null) continue;
                if (rot.TicksUntilRotAtCurrentTemp < R9WMath.GlutDays * GenDate.TicksPerDay) n += t.stackCount;
            }
            return n;
        }
    }

    // ===================================================================================================
    // R9W-C1. The long dark
    // ===================================================================================================

    /// <summary>
    /// A winter evening on cold land (a cold tile, the tundra, the northern forest), the dark come early. A is the one of the
    /// colony lowest in mood, who feels the dark most; B the one in the best spirits, who says people get used to it.
    /// </summary>
    public class DilemmaWorker_R9WLongDark : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var l = Lands.Of(map);
            bool cold = (map.TileInfo?.temperature ?? 99f) <= R9WMath.ColdTile || l.Contains("tundra") || l.Contains("boreal");
            if (!R9WMath.LongDark(R9WCouncil.Winter(map), cold, GenLocalDate.HourOfDay(map))) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null) && p.needs?.mood != null).OrderBy(p => p.needs.mood.CurLevelPercentage).FirstOrDefault();
            var b = grown.Where(p => p != a && p.needs?.mood != null).OrderByDescending(p => p.needs.mood.CurLevelPercentage).FirstOrDefault();
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b };
            return true;
        }
    }

    // ===================================================================================================
    // R9W-C2. Which trees for the winter
    // ===================================================================================================

    /// <summary>
    /// Fall, the woodpile short of what the winter wants, wild trees out on the land and trees standing by the colony's walls.
    /// A is the best woodcutter, who would cut the near ones; B one who would keep them (whose faith holds felling wrong, else
    /// the eldest).
    /// </summary>
    public class DilemmaWorker_R9WWhichTrees : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || GenLocalDate.Season(map) != Season.Fall || !YearFour.WoodShort(map)) return false;
            if (YearFour.TreesByWalls(map).Count < R9WMath.WallTreesFrom || YearFour.TreesForWood(map, R9WMath.WildTreesFrom).Count < R9WMath.WildTreesFrom) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.PlantCutting);
            if (a == null) return false;
            var b = grown.Where(p => p != a && Beliefs.Forbids(p, Belief.NoTreeCutting)).FirstOrDefault() ?? grown.Where(p => p != a).OrderByDescending(Flavor.HumanAge).FirstOrDefault();
            if (b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b, word = map.resourceCounter.GetCount(ThingDefOf.WoodLog).ToString() };
            return true;
        }

        /// <summary>"sacred" when B's faith holds felling wrong, for the lines.</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            if (ctx?.b != null && Beliefs.Forbids(ctx.b, Belief.NoTreeCutting)) tags.Add("sacred");
        }
    }

    // ===================================================================================================
    // R9W-C3. A cellar in the hill
    // ===================================================================================================

    /// <summary>
    /// On high ground, in a warm season, the colony's food spoiling in warm stores, and a face of bare rock near the colony to
    /// dig into. A is the cook; B the best miner.
    /// </summary>
    public class DilemmaWorker_R9WCellar : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || !R9WCouncil.HighGround(map)) return false;
            if (!R9WCouncil.Summer(map) && map.mapTemperature.OutdoorTemp < 25f) return false;
            if (R9WCouncil.SpoilingWarm(map) < R9WMath.SpoilingFrom || R9WCouncil.CellarCells(map, R9WMath.NicheCells).Count < R9WMath.NicheCells) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Mining, WorkTypeDefOf.Mining, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Mining);
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b };
            return true;
        }
    }

    /// <summary>
    /// The rock beside the colony marked for the game's own mining: a cold room dug into the hill (<see cref="cells"/> 9, three
    /// by three as the rock allows), or a niche (4). Can't be chosen when no bare rock is left near.
    /// </summary>
    public class DilemmaEffect_R9WDig : DilemmaEffect
    {
        public int cells = R9WMath.CellarCells;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R9WCouncil.CellarCells(ctx.map, cells).Count == 0 ? "CC_R9W_NoRock".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            int n = R9WCouncil.CellarCells(ctx.map, cells).Count;
            if (n > 0) sheet.Play("CC_R9W_Impact_Dig".Translate(n.Named("N")).Resolve(), "CC_R9W_Impact_DigBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var list = R9WCouncil.CellarCells(map, cells);
                foreach (var c in list) map.designationManager.AddDesignation(new Designation(c, DesignationDefOf.Mine));
                if (list.Count > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R9W_DigMarked".Translate(list.Count.Named("N")).Resolve(), new LookTargets(new TargetInfo(list[0], map)),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 council: the cellar marked", e);
            }
        }
    }

    // ===================================================================================================
    // R9W-C4. The beachcomber
    // ===================================================================================================

    /// <summary>
    /// On the coast, in the open seasons, at first light: A, the youngest of the grown-ups, wants to walk the shore for what
    /// the tide left before the day's work; B is the one fondest of A.
    /// </summary>
    public class DilemmaWorker_R9WBeachcomb : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || !Lands.Of(map).Contains("coast") || R9WCouncil.Winter(map)) return false;
            if (!R9WMath.HourIn(GenLocalDate.HourOfDay(map), R9WMath.ShoreFrom, R9WMath.ShoreTo) || !R9WEvents.Shore(map).IsValid) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null)).OrderBy(Flavor.HumanAge).FirstOrDefault();
            var b = a == null ? null : grown.Where(p => p != a).OrderByDescending(p => p.relations?.OpinionOf(a) ?? 0).FirstOrDefault();
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b };
            return true;
        }
    }

    // ===================================================================================================
    // R9W-C5. The felled ground
    // ===================================================================================================

    /// <summary>
    /// The living land keeps a patch the colony felled near it, still coming back (grass or brush), with open ground on it. A
    /// is the best grower, who would plant young trees on it; B the best woodcutter, who would clear the scrub for grazing.
    /// {TREE} is the kind that stood there.
    /// </summary>
    public class DilemmaWorker_R9WFelledGround : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map) || GenLocalDate.Season(map) == Season.Winter || GenLocalDate.Season(map) == Season.PermanentWinter) return false;
            var patch = R9WCouncil.Felled(map);
            var tree = R9WCouncil.TreeFor(map, patch);
            if (patch == null || tree == null) return false;
            var probe = new R9WContext { map = map, x0 = patch.x0, z0 = patch.z0, x1 = patch.x1, z1 = patch.z1 };
            if (!R9WMath.FelledComingBack(true, patch.stage >= LandStage.Saplings, R9WCouncil.PlantCells(map, probe, tree, R9WMath.OpenCellsFrom).Count)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.Growing);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.PlantCutting, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Plants);
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b, tree = tree, x0 = patch.x0, z0 = patch.z0, x1 = patch.x1, z1 = patch.z1 };
            return true;
        }
    }

    /// <summary>
    /// Young trees of the kind that stood there planted on the felled ground, one each by A, B and a few more of the colony who
    /// are free (OnMapTimed's planting: each walks out and plants their own, with their hands). Can't be chosen once the ground
    /// has nowhere left for a tree.
    /// </summary>
    public class DilemmaEffect_R9WPlantFelled : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<Pawn> Planters(DilemmaContext ctx, int n)
        {
            var map = ctx.map;
            bool Can(Pawn x) => x != null && !x.Dead && x.Spawned && x.Map == map && !x.Downed && !OwnHappenings.Held(x) && PlayOuts.OurPerson(x)
                                && !x.DevelopmentalStage.Baby() && x.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
            var list = new List<Pawn>();
            foreach (var p in new[] { ctx.a, ctx.b }.Concat(VarietyThree.Grown(map).OrderByDescending(p => VarietyThree.Level(p, SkillDefOf.Plants))))
            {
                if (list.Count >= n) break;
                if (Can(p) && !list.Contains(p)) list.Add(p);
            }
            return list;
        }

        private static List<IntVec3> Cells(DilemmaContext ctx) =>
            R9WCouncil.PlantCells(ctx?.map, ctx as R9WContext, (ctx as R9WContext)?.tree, R9WMath.SaplingsOnFelled);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx).Count == 0 ? "CC_R9W_NoGround".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var tree = (ctx as R9WContext)?.tree;
            if (ctx?.map == null || tree == null) return;
            int n = Math.Min(Cells(ctx).Count, Planters(ctx, R9WMath.SaplingsOnFelled).Count);
            if (n > 0) sheet.Play("CC_R9W_Impact_Plant".Translate(n.Named("N"), tree.label.Named("TREE")).Resolve(), "CC_R9W_Impact_PlantBrief".Translate(tree.label.Named("TREE")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var tree = (ctx as R9WContext)?.tree;
            if (map == null || tree == null) return;
            try
            {
                var cells = Cells(ctx);
                var planters = Planters(ctx, cells.Count);
                if (cells.Count == 0 || planters.Count == 0) return;
                if (PlayOuts.On && OnMapTimed.Instance != null)
                {
                    OnMapTimed.Instance.AddPlanting(map, tree, cells, planters, false);
                    return;
                }
                foreach (var c in cells.Take(planters.Count)) DilemmaEffect_Plant.Sapling(tree, c, map, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 council: young trees on the felled ground", e);
            }
        }
    }

    /// <summary>The scrub on the felled ground (grass, bushes, young wild trees) marked for the game's own cutting, at most R9WMath.ScrubMax.</summary>
    public class DilemmaEffect_R9WScrub : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R9WCouncil.Scrub(ctx.map, ctx as R9WContext, 1).Count == 0 ? "CC_R9W_NoScrub".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            int n = R9WCouncil.Scrub(ctx.map, ctx as R9WContext, R9WMath.ScrubMax).Count;
            if (n > 0) sheet.Play("CC_R9W_Impact_Scrub".Translate(n.Named("N")).Resolve(), "CC_R9W_Impact_ScrubBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var plants = R9WCouncil.Scrub(map, ctx as R9WContext, R9WMath.ScrubMax);
                foreach (var p in plants) FieldBlight.Mark(map, p, DesignationDefOf.CutPlant);
                if (plants.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R9W_ScrubMarked".Translate(plants.Count.Named("N")).Resolve(), new LookTargets(plants.Cast<Thing>()),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 council: the scrub marked", e);
            }
        }
    }

    // ===================================================================================================
    // R9W-C6. The herd on the hills
    // ===================================================================================================

    /// <summary>
    /// Fall on high ground, the colony's herd grazing out past its home ground, the cold coming. A is the best with animals; B
    /// another grown-up; X the farthest of the herd (where hay would be carried).
    /// </summary>
    public class DilemmaWorker_R9WHerdHigh : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var herd = R9WCouncil.HerdOut(map);
            if (!R9WMath.HerdUpHigh(GenLocalDate.Season(map) == Season.Fall, R9WCouncil.HighGround(map), herd.Count, map.mapTemperature.OutdoorTemp)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, WorkTypeDefOf.Handling);
            var b = a == null ? null : VarietyThree.Other(grown, a, SkillDefOf.Animals);
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b, stranger = herd[0], count = herd.Count, word = herd[0].KindLabel };
            return true;
        }
    }

    // ===================================================================================================
    // R9W-C7. The children and the water
    // ===================================================================================================

    /// <summary>
    /// A hot summer day, water near the colony and children in it (Biotech). A is the grown-up fondest of the children, who would
    /// teach them to swim; B the eldest, who would keep them back from the water.
    /// </summary>
    public class DilemmaWorker_R9WSwim : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var kids = map.mapPawns.FreeColonistsSpawned.Where(p => p.DevelopmentalStage.Child()).ToList();
            bool water = WildLife.Water(map, GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map)).IsValid;
            if (!R9WMath.SwimWeather(R9WCouncil.Summer(map), map.mapTemperature.OutdoorTemp, water, kids.Count)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null)).OrderByDescending(p => kids.Sum(k => p.relations?.OpinionOf(k) ?? 0)).FirstOrDefault();
            var b = a == null ? null : grown.Where(p => p != a).OrderByDescending(Flavor.HumanAge).FirstOrDefault();
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b, count = kids.Count };
            return true;
        }
    }

    /// <summary>
    /// A fence marked along the water's edge nearest the colony (the game's own fence, of wood where it can be), up to
    /// <see cref="max"/> cells, for the builders. Can't be chosen when there is no fence to build or no bank to put it on.
    /// </summary>
    public class DilemmaEffect_R9WFenceBank : DilemmaEffect
    {
        public int max = 12;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (R9WCouncil.Fence == null || !Avail.CanBuild(R9WCouncil.Fence, ctx.map)) return "CC_R9W_NoFence".Translate().Resolve();
            return R9WCouncil.Bank(ctx.map, 1).Count == 0 ? "CC_R9W_NoBank".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null || R9WCouncil.Fence == null) return;
            int n = R9WCouncil.Bank(ctx.map, max).Count;
            if (n > 0) sheet.Play("CC_R9W_Impact_Fence".Translate(n.Named("N")).Resolve(), "CC_R9W_Impact_FenceBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var fence = R9WCouncil.Fence;
            if (map == null || fence == null) return;
            try
            {
                var cells = R9WCouncil.Bank(map, max);
                var stuff = R9WCouncil.FenceStuff(map);
                int n = 0;
                foreach (var c in cells)
                    if (GenConstruct.PlaceBlueprintForBuild(fence, c, map, Rot4.North, Faction.OfPlayer, stuff) != null)
                        n++;
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R9W_FenceMarked".Translate(n.Named("N")).Resolve(), new LookTargets(new TargetInfo(cells[0], map)),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 council: the fence by the water", e);
            }
        }
    }

    // ===================================================================================================
    // R9W-C8. More fruit than anyone can eat
    // ===================================================================================================

    /// <summary>
    /// Summer or fall, the stores full of fruit and vegetables that will spoil within days. A is the cook, who would put it by;
    /// B the one of the colony with the biggest appetite for a good meal (a gourmand, else the hungriest).
    /// </summary>
    public class DilemmaWorker_R9WGlut : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            var s = GenLocalDate.Season(map);
            if (!CanHappenNow(map) || !R9WMath.Glut(R9WCouncil.SpoilingSoon(map), s == Season.Summer || s == Season.Fall || s == Season.PermanentSummer)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            var gourmand = DefDatabase<TraitDef>.GetNamedSilentFail("Gourmand");
            var b = a == null ? null : grown.Where(p => p != a).OrderByDescending(p => gourmand != null && p.story?.traits?.HasTrait(gourmand) == true ? 1 : 0)
                .ThenBy(p => p.needs?.food?.CurLevelPercentage ?? 1f).FirstOrDefault();
            if (a == null || b == null) return false;
            ctx = new R9WContext { def = def, map = map, a = a, b = b, count = R9WCouncil.SpoilingSoon(map) };
            return true;
        }
    }
}
