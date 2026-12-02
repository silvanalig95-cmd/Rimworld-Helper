using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 13, the lands (docs/content-round-13-lands.md, R13L-E1 to R13L-E8; Defs/IncidentDefs/Rimfolk_Round13_Lands_Events.xml):
    // events on the map for what the land itself brings, the jungle first. Every event is told from data (HappeningWorker_Setting)
    // with one more thing the land and the colony must show, read from the map: meat turning in the heat, a felled wood growing back
    // near the colony, insect bites in a land where they can carry malaria, the way to the fields wading through water after the
    // rains, a workshop hot inside, a cold land with the woodpile low and few trees near, someone out in the deep cold without the
    // clothes for it, and wild trees ripe with fruit. The answers are trade-offs the game keeps: bills, couriers, growing zones and
    // the growers' cutting, bridges and coolers for the builders, a day's rest, work handed over for a few days, trees marked. Quiet
    // Wonders' effects where something shows, the game's own after. The rules without game types are in R13LMath. Nothing is saved
    // but what the letter keeps.

    /// <summary>What a round 13 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R13LMath.Needs"/>), and its hours.</summary>
    public class R13LSetting : DefModExtension
    {
        public string need;
        public int hourFrom = -1, hourTo = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!R13LMath.IsNeed(need)) yield return "unknown need " + need;
            if (hourFrom < -1 || hourFrom > 23 || hourTo < -1 || hourTo > 23) yield return "hours out of the day";
        }
    }

    /// <summary>What a round 13 event found on the map for its letter: who it is about (A), who else (B), and what.</summary>
    public sealed class R13LFound
    {
        public ThingDef thing;
        public string tale, note, placeName;
        public Thing place;
        public Pawn who, second;
        public Faction faction;
        public IntVec3 spot = IntVec3.Invalid;
        public int count;
    }

    /// <summary>A round 13 event: a <see cref="HappeningWorker_Setting"/> with the state its <see cref="R13LSetting"/> asks for.</summary>
    public class HappeningWorker_R13L : HappeningWorker_Setting
    {
        public R13LSetting R13 => def.GetModExtension<R13LSetting>() ?? NoR13;

        private static readonly R13LSetting NoR13 = new R13LSetting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var r = R13;
            if (map == null || !R13LMath.HourIn(GenLocalDate.HourOfDay(map), r.hourFrom, r.hourTo)) return false;
            if (!base.CanHappen(map, ext)) return false;
            return R13LEvents.Find(map, r.need, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R13;
            if (!R13LEvents.Find(ctx.map, r.need, out var found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found == null) return true;
            // The one it is about first (the cook, the bitten one, the one at the hot bench), the one who would take over as B.
            if (found.who != null && found.who != ctx.a)
            {
                if (ctx.b == found.who) ctx.b = ctx.a;
                ctx.a = found.who;
            }
            if (found.second != null && found.second != ctx.a) ctx.b = found.second;
            if (found.thing != null) ctx.thing = found.thing;
            if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
            if (!found.placeName.NullOrEmpty()) ctx.placeName = found.placeName;
            if (found.place != null) ctx.place = found.place;
            if (found.faction != null) ctx.faction = found.faction;
            if (found.spot.IsValid) ctx.spot = found.spot;
            if (!found.note.NullOrEmpty()) ctx.note = found.note;
            if (found.count > 0) ctx.count = found.count;
            return true;
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            if (!base.Begin(ctx, ext)) return false;
            R13LEvents.Begin(ctx, R13.need);
            return true;
        }

        /// <summary>The land as the lines read it (land:jungle and the rest) and what the event found.</summary>
        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (ctx?.map == null) return;
            Lands.AddTags(ctx.map, tags);
            if (!ctx.note.NullOrEmpty())
                foreach (var n in ctx.note.Split(','))
                    tags.Add(n);
        }
    }

    /// <summary>The round's readings of the land and the colony.</summary>
    public static class R13LEvents
    {
        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        public static List<Pawn> Grown(Map map) => VarietyThree.Grown(map);

        public static bool Find(Map map, string need, out R13LFound found)
        {
            found = null;
            if (map == null) return false;
            try
            {
                switch (need)
                {
                    case R13LMath.Spoiling: return SpoilingNow(map, out found);
                    case R13LMath.Clearing: return ClearingNow(map, out found);
                    case R13LMath.Bites: return BitesNow(map, out found);
                    case R13LMath.Ford: return FordNow(map, out found);
                    case R13LMath.HotShop: return HotShopNow(map, out found);
                    case R13LMath.Firewood: return FirewoodNow(map, out found);
                    case R13LMath.DeepCold: return DeepColdNow(map, out found);
                    case R13LMath.Fruit: return FruitNow(map, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands event's state " + need, e);
            }
            return false;
        }

        // ---------------- Shared ----------------

        /// <summary>Cells from <paramref name="start"/> that pass <paramref name="ok"/>, side by side, at most <paramref name="max"/>, within <paramref name="reach"/> of it.</summary>
        public static List<IntVec3> Patch(Map map, IntVec3 start, int max, Func<IntVec3, bool> ok, float reach = 8f)
        {
            var list = new List<IntVec3>();
            if (map == null || !start.IsValid || ok == null) return list;
            var open = new Queue<IntVec3>();
            var seen = new HashSet<IntVec3> { start };
            open.Enqueue(start);
            while (open.Count > 0 && list.Count < max)
            {
                var c = open.Dequeue();
                if (!c.InBounds(map) || !ok(c)) continue;
                list.Add(c);
                foreach (var d in GenAdj.CardinalDirections)
                {
                    var n = c + d;
                    if (n.InBounds(map) && seen.Add(n) && n.InHorDistOf(start, reach)) open.Enqueue(n);
                }
            }
            return list;
        }

        /// <summary>A plant the colony can sow now (the learning for it done), in the ground.</summary>
        public static bool Sowable(ThingDef d) =>
            d?.plant != null && d.plant.Sowable && d.plant.sowTags != null && d.plant.sowTags.Contains("Ground")
            && (d.plant.sowResearchPrerequisites == null || d.plant.sowResearchPrerequisites.All(r => r.IsFinished));

        /// <summary>A people at peace with the colony that has a town and can send someone, the warmest first.</summary>
        public static Faction PeacePeople(Map map) => R12GCouncil.PeacePeople(map);

        // ---------------- E1: it won't keep in this heat ----------------

        /// <summary>Fresh meat in the colony's stores that turns within days at the heat it lies in, by kind.</summary>
        public static List<Thing> TurningMeat(Map map)
        {
            var list = new List<Thing>();
            if (map == null) return list;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
            {
                if (t == null || !t.Spawned || !t.def.IsMeat || t.IsForbidden(Faction.OfPlayer) || !t.IsInAnyStorage()) continue;
                var rot = t.TryGetComp<CompRottable>();
                if (rot == null) continue;
                if (!R13LMath.Turning(rot.Stage == RotStage.Fresh, rot.TicksUntilRotAtCurrentTemp / (float)GenDate.TicksPerDay)) continue;
                list.Add(t);
            }
            return list;
        }

        private static bool SpoilingNow(Map map, out R13LFound found)
        {
            found = null;
            float outdoor = map.mapTemperature.OutdoorTemp;
            if (outdoor < R13LMath.HotFrom) return false;
            var meat = TurningMeat(map);
            var kind = meat.GroupBy(t => t.def).OrderByDescending(g => g.Sum(t => t.stackCount)).FirstOrDefault();
            if (kind == null) return false;
            int n = kind.Sum(t => t.stackCount);
            if (!R13LMath.Spoils(outdoor, n)) return false;
            var people = PeacePeople(map);
            // Their people are named in every line: a people at peace to send it to (the other answer greyed when the colony can make no food that keeps).
            if (people == null) return false;
            var cook = VarietyThree.Best(Grown(map), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            found = new R13LFound { thing = kind.Key, count = n, place = kind.OrderByDescending(t => t.stackCount).First(), faction = people, who = cook };
            return true;
        }

        // ---------------- E2: the cleared ground grows back ----------------

        /// <summary>
        /// A young tree on a new field's ground is cut for it only where nobody at home holds felling wrong (<paramref name="trees"/>:
        /// R8E.TreesAllowed), as the jungle cut back and the rich field leave theirs (review of rounds 12 and 13).
        /// </summary>
        public static bool FieldGround(Map map, IntVec3 c, bool trees) => RR12Math.FieldCell(c.GetPlant(map) is Plant p && p.def.plant.IsTree, trees);

        /// <summary>The open soil of a felled wood growing back: no zone, nothing built or lying there, soil good enough for a field.</summary>
        private static bool ClearingCell(Map map, IntVec3 c, bool trees) =>
            R11CCouncil.OpenGround(map, c) && map.fertilityGrid.FertilityAt(c) >= R13LMath.SoilFrom && FieldGround(map, c, trees);

        /// <summary>The felled wood growing back nearest the colony's middle (brush or young trees now), and its open soil, side by side.</summary>
        public static LandPatch ClearingPatch(Map map, out List<IntVec3> cells)
        {
            cells = new List<IntVec3>();
            var book = LandBook.Of(map);
            if (book == null) return null;
            var mid = Middle(map);
            bool trees = R8E.TreesAllowed(map);
            LandPatch best = null;
            foreach (var p in book.Patches.ToList())
            {
                if (p == null || p.cause != LandCause.Felled) continue;
                var center = new IntVec3(p.CenterX, 0, p.CenterZ);
                float dist = center.DistanceTo(mid);
                if (!R13LMath.GrowingBack((int)p.stage) || dist > R13LMath.ClearingReach) continue;
                var first = CellRect.FromLimits(p.x0, p.z0, p.x1, p.z1).Cells.Where(c => c.InBounds(map) && ClearingCell(map, c, trees)).OrderBy(c => c.DistanceToSquared(center))
                    .Select(c => (IntVec3?)c).FirstOrDefault();
                if (first == null) continue;
                var here = Patch(map, first.Value, R13LMath.ClearingMax, c => ClearingCell(map, c, trees) && c.x >= p.x0 - 1 && c.x <= p.x1 + 1 && c.z >= p.z0 - 1 && c.z <= p.z1 + 1, 12f);
                if (!R13LMath.Regrowing(true, (int)p.stage, dist, here.Count) || here.Count <= cells.Count) continue;
                best = p;
                cells = here;
            }
            return best;
        }

        private static bool ClearingNow(Map map, out R13LFound found)
        {
            found = null;
            var p = ClearingPatch(map, out var cells);
            if (p == null || cells.Count == 0) return false;
            var tree = p.tree.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(p.tree);
            found = new R13LFound { spot = cells[0], count = cells.Count, thing = tree, tale = tree?.label ?? "", note = p.stage == LandStage.Saplings ? "saplings" : "brush" };
            return true;
        }

        /// <summary>A tree the colony can sow that grows here, for a woodlot: the kind that stood there, else the land's own, else the quickest.</summary>
        public static ThingDef WoodlotTree(Map map, ThingDef was)
        {
            if (map == null) return null;
            if (was?.plant != null && was.plant.IsTree && Sowable(was) && was.plant.harvestedThingDef == ThingDefOf.WoodLog) return was;
            var wild = map.Biome?.AllWildPlants;
            var trees = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.plant != null && d.plant.IsTree && Sowable(d) && d.plant.harvestedThingDef == ThingDefOf.WoodLog).ToList();
            return trees.Where(d => wild != null && wild.Contains(d)).OrderBy(d => d.plant.growDays).FirstOrDefault() ?? trees.OrderBy(d => d.plant.growDays).FirstOrDefault();
        }

        // ---------------- E3: bitten in the wet season ----------------

        private static IncidentDef malaria;
        private static bool lookedMalaria;

        /// <summary>A land where the game's malaria comes (its biome lists it).</summary>
        public static bool MalariaLand(Map map)
        {
            if (!lookedMalaria)
            {
                lookedMalaria = true;
                malaria = DefDatabase<IncidentDef>.GetNamedSilentFail("Disease_Malaria");
            }
            if (map?.Biome == null || malaria == null) return false;
            try
            {
                return map.Biome.CommonalityOfDisease(malaria) > 0f;
            }
            catch
            {
                return false;
            }
        }

        public static HediffDef BitesDef => DefDatabase<HediffDef>.GetNamedSilentFail("Council_Ail_InsectBites");

        /// <summary>Their bites, still untended and under a day old, or null.</summary>
        public static Hediff FreshBites(Pawn p)
        {
            var def = BitesDef;
            var h = def == null ? null : p?.health?.hediffSet?.GetFirstHediffOfDef(def);
            return h != null && R13LMath.BitesAtRisk(true, h.IsTended(), h.ageTicks / (float)GenDate.TicksPerDay) ? h : null;
        }

        private static BodyPartGroupDef arms;

        /// <summary>Clothes over the arms (Harm/Untended.cs counts them: half the chance the bites carry it).</summary>
        public static bool Sleeves(Pawn p)
        {
            arms ??= DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("Arms");
            var worn = p?.apparel?.WornApparel;
            if (worn == null || arms == null) return false;
            return worn.Any(a => a?.def?.apparel != null && a.def.apparel.CoversBodyPartGroup(arms));
        }

        public static List<Pawn> WithoutSleeves(Map map) => Grown(map).Where(p => p.apparel != null && !Sleeves(p)).ToList();

        private static bool BitesNow(Map map, out R13LFound found)
        {
            found = null;
            if (!MalariaLand(map) || !AilmentTracker.On || !Harm.On || !Harm.SystemOn(HarmKinds.SmallThings.system)) return false;
            var a = Grown(map).Where(p => !p.Downed && FreshBites(p) != null).OrderByDescending(p => p.thingIDNumber).FirstOrDefault();
            if (a == null) return false;
            found = new R13LFound { who = a, count = WithoutSleeves(map).Count, note = Sleeves(a) ? "sleeves" : "bare" };
            return true;
        }

        // ---------------- E4: the ford in the rains ----------------

        public static TerrainDef Bridge => DefDatabase<TerrainDef>.GetNamedSilentFail("Bridge");

        /// <summary>
        /// The shallow water on the straight way from the colony's middle to its biggest field (else its fishing ground), where a
        /// bridge can go; <paramref name="deep"/> counts water the way can't wade at all.
        /// </summary>
        public static List<IntVec3> FordWay(Map map, out Zone field, out int deep)
        {
            var list = new List<IntVec3>();
            deep = 0;
            field = map == null ? null : HappeningWorker_R3MarshPath.Field(map);
            var bridge = Bridge;
            if (field == null || bridge == null || field.Cells.Count == 0) return list;
            var from = Middle(map);
            var to = field.Cells.OrderBy(c => c.DistanceToSquared(from)).First();
            foreach (var c in GenSight.PointsOnLineOfSight(from, to))
            {
                if (!c.InBounds(map) || c.Fogged(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || !t.IsWater) continue;
                if (!c.Walkable(map))
                {
                    deep++;
                    continue;
                }
                if (GenConstruct.CanPlaceBlueprintAt(bridge, c, Rot4.North, map).Accepted) list.Add(c);
            }
            return list;
        }

        private static bool FordNow(Map map, out R13LFound found)
        {
            found = null;
            var way = FordWay(map, out var field, out int deep);
            if (field == null || !R13LMath.IsFord(way.Count, deep)) return false;
            found = new R13LFound { spot = way[way.Count / 2], count = way.Count, tale = field.label, note = field is Zone_Growing ? "field" : "fishing" };
            return true;
        }

        /// <summary>Whether the straight way from the colony's middle to the cell crosses water.</summary>
        private static bool OverWater(Map map, IntVec3 from, IntVec3 c) =>
            GenSight.PointsOnLineOfSight(from, c).Any(x => x.InBounds(map) && x.GetTerrain(map)?.IsWater == true);

        /// <summary>Open soil this side of the water: near the colony's middle, with no water between, side by side, at most <paramref name="max"/>.</summary>
        public static List<IntVec3> NearCells(Map map, int max)
        {
            if (map == null) return new List<IntVec3>();
            var mid = Middle(map);
            bool trees = R8E.TreesAllowed(map);
            bool Ok(IntVec3 c) => R11CCouncil.OpenGround(map, c) && map.fertilityGrid.FertilityAt(c) >= R13LMath.SoilFrom && !map.areaManager.Home[c] && FieldGround(map, c, trees)
                                  && !OverWater(map, mid, c);
            // The nearest open soil first, a few tries at most: a patch big enough for a field, else none.
            int tries = 0;
            foreach (var c in GenRadial.RadialCellsAround(mid, R13LMath.NearReach, true))
            {
                if (!c.InBounds(map) || !Ok(c)) continue;
                var patch = Patch(map, c, max, Ok);
                if (patch.Count >= R13LMath.NearFieldFrom) return patch;
                if (++tries >= 20) break;
            }
            return new List<IntVec3>();
        }

        // ---------------- E5: the workshop in the heat ----------------

        /// <summary>The work a bench is for (the game's own work giver that uses it), or null.</summary>
        public static WorkTypeDef WorkOf(ThingDef bench) =>
            bench == null ? null : DefDatabase<WorkGiverDef>.AllDefsListForReading.FirstOrDefault(w => w.fixedBillGiverDefs != null && w.fixedBillGiverDefs.Contains(bench))?.workType;

        /// <summary>The skill a bench's work is (its recipes' own), or null.</summary>
        public static SkillDef SkillOf(ThingDef bench) => bench?.AllRecipes?.Select(r => r?.workSkill).FirstOrDefault(s => s != null);

        public static float HeatMax(Pawn p) => p == null ? float.NaN : p.GetStatValue(StatDefOf.ComfyTemperatureMax);

        public static float ColdMin(Pawn p) => p == null ? float.NaN : p.GetStatValue(StatDefOf.ComfyTemperatureMin);

        /// <summary>A cooler the colony can build for a room: the game's electric one set in its wall where the power reaches it, else a passive one inside.</summary>
        public static bool CoolerPlan(Map map, Room room, out ThingDef cooler, out IntVec3 at, out Rot4 rot)
        {
            cooler = null;
            at = IntVec3.Invalid;
            rot = Rot4.North;
            if (map == null || room == null || room.PsychologicallyOutdoors || room.IsHuge) return false;
            bool power = map.powerNetManager?.AllNetsListForReading?.Any(n => n.CurrentEnergyGainRate() > 0f) ?? false;
            var wallCooler = DefDatabase<ThingDef>.GetNamedSilentFail("Cooler");
            if (power && wallCooler != null && Avail.CanBuild(wallCooler, map))
                foreach (var c in room.BorderCells)
                {
                    if (!c.InBounds(map) || !(c.GetEdifice(map) is Building w) || !TemplatePlanner.IsWallLike(w.def) || w.Faction != Faction.OfPlayer) continue;
                    foreach (var r in new[] { Rot4.North, Rot4.East, Rot4.South, Rot4.West })
                    {
                        // The game's cooler cools the cell before it (south, turned) and blows its heat out behind (north, turned).
                        var cold = c + IntVec3.South.RotatedBy(r);
                        var hot = c + IntVec3.North.RotatedBy(r);
                        if (!cold.InBounds(map) || !hot.InBounds(map) || !room.ContainsCell(cold) || !(hot.GetRoom(map) is Room outside) || !outside.PsychologicallyOutdoors) continue;
                        if (!GenConstruct.CanPlaceBlueprintAt(wallCooler, c, r, map).Accepted) continue;
                        // Only where a conduit reaches it, as the game connects it; else the passive one inside (the review of the
                        // open ends: it was set in the wall wherever no conduit reached, and never ran).
                        if (!R12GEvents.PoweredAt(map, c)) break;
                        cooler = wallCooler;
                        at = c;
                        rot = r;
                        return true;
                    }
                }
            var passive = DefDatabase<ThingDef>.GetNamedSilentFail("PassiveCooler");
            if (passive == null || !Avail.CanBuild(passive, map)) return false;
            if (!PersonalTouchTracker.FindCell(room, map, passive, null, out at, out rot)) return false;
            cooler = passive;
            return true;
        }

        /// <summary>Who takes the work over: of those who can do it, the one who stands the heat best, well beyond <paramref name="a"/>.</summary>
        public static Pawn StandsHeatBest(Map map, Pawn a, WorkTypeDef work) =>
            work == null || a == null ? null
                : Grown(map).Where(p => p != a && !p.Downed && !p.WorkTypeIsDisabled(work) && R13LMath.StandsHeat(HeatMax(a), HeatMax(p))).OrderByDescending(HeatMax).FirstOrDefault();

        private static bool HotShopNow(Map map, out R13LFound found)
        {
            found = null;
            var benches = map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned && WorkOf(b.def) != null).ToList();
            foreach (var bench in benches.OrderByDescending(b => b.GetRoom()?.Temperature ?? -999f))
            {
                var room = bench.GetRoom();
                if (room == null || room.PsychologicallyOutdoors || room.IsHuge) continue;
                // The hottest first: one not hot enough ends it; one already cooled is passed over for the next (review of rounds
                // 12 and 13: a cooled workshop still hot hid every other).
                var step = RR12Math.HotShop(room.Temperature, RoomUtil.RoomContains(room, Avail.IsCooler));
                if (step == RR12Math.HotStep.Stop) break;
                if (step == RR12Math.HotStep.Skip) continue;
                var work = WorkOf(bench.def);
                var a = VarietyThree.Best(Grown(map).Where(p => !p.Downed && R9PLives.Does(p, work)), SkillOf(bench.def), work);
                if (a == null) continue;
                // The letter names who stands the heat better: there must be one (the cooler is greyed out where none fits).
                var b = StandsHeatBest(map, a, work);
                if (b == null) continue;
                bool cool = CoolerPlan(map, room, out var cooler, out _, out _);
                found = new R13LFound { who = a, second = b, place = bench, thing = cooler, tale = room.Temperature.ToStringTemperature("F0"), placeName = bench.def.label, note = cool ? "cooler" : "nocooler" };
                return true;
            }
            return false;
        }

        // ---------------- E6: little wood on the cold land ----------------

        /// <summary>A fire of the colony's that burns wood (a campfire, a stove, a brazier, a passive cooler, a mod's).</summary>
        public static bool BurnsWood(Map map) =>
            map.listerBuildings.allBuildingsColonist.Any(b => b.Spawned && b.TryGetComp<CompRefuelable>()?.Props?.fuelFilter?.Allows(ThingDefOf.WoodLog) == true);

        /// <summary>Grown wild trees within reach of the colony's middle, counted up to the event's bar.</summary>
        public static int TreesNear(Map map)
        {
            var mid = Middle(map);
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
            {
                if (!(t is Plant p) || !p.Spawned || p.def.plant == null || !p.def.plant.IsTree || p.sown || p.def.plant.harvestedThingDef != ThingDefOf.WoodLog || !p.HarvestableNow) continue;
                if (!p.Position.InHorDistOf(mid, R13LMath.TreeReach)) continue;
                if (++n >= R13LMath.TreesNear) break;
            }
            return n;
        }

        public static int WoodPrice() => R13LMath.WoodPrice(ThingDefOf.WoodLog.BaseMarketValue * R13LMath.WoodLoad);

        private static bool FirewoodNow(Map map, out R13LFound found)
        {
            found = null;
            float outdoor = map.mapTemperature.OutdoorTemp;
            if (outdoor > R13LMath.FireCold) return false;
            int wood = map.resourceCounter.GetCount(ThingDefOf.WoodLog);
            if (wood >= R13LMath.WoodLow || !BurnsWood(map)) return false;
            int near = TreesNear(map);
            if (!R13LMath.ShortOfWood(outdoor, true, wood, near)) return false;
            // Their people are named in every line: a people at peace who could bring wood (greyed out without the silver for it).
            var people = PeacePeople(map);
            if (people == null) return false;
            // Every line speaks of trees farther out: there must be some on the land to fell.
            if (YearFour.TreesForWood(map, 1).Count == 0) return false;
            var keeper = VarietyThree.Best(Grown(map).Where(p => !p.Downed), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            found = new R13LFound { who = keeper, count = wood, faction = people, note = near == 0 ? "notrees" : "fewtrees" };
            return true;
        }

        // ---------------- E7: out in the deep cold ----------------

        private static readonly string[] OutdoorWork = { "Hunting", "PlantCutting", "Mining", "Hauling" };

        /// <summary>The outdoor work someone does first: hunting, felling and the harvest, mining, hauling.</summary>
        public static WorkTypeDef OutdoorWorkOf(Pawn p) => OutdoorWork.Select(VarietyThree.Work).FirstOrDefault(w => w != null && R9PLives.Does(p, w));

        public static List<Pawn> UnderDressed(Map map)
        {
            float outdoor = map.mapTemperature.OutdoorTemp;
            return Grown(map).Where(p => !p.Downed && p.apparel != null && OutdoorWorkOf(p) != null && R13LMath.UnderDressed(outdoor, ColdMin(p))).OrderByDescending(ColdMin).ToList();
        }

        /// <summary>Who takes the work over: of those who can do it, the one who stands the cold best, well beyond <paramref name="a"/>.</summary>
        public static Pawn StandsColdBest(Map map, Pawn a, WorkTypeDef work) =>
            work == null || a == null ? null
                : Grown(map).Where(p => p != a && !p.Downed && !p.WorkTypeIsDisabled(work) && R13LMath.StandsCold(ColdMin(a), ColdMin(p))).OrderBy(ColdMin).FirstOrDefault();

        private static bool DeepColdNow(Map map, out R13LFound found)
        {
            found = null;
            if (map.mapTemperature.OutdoorTemp > R13LMath.DeepColdFrom) return false;
            var cold = UnderDressed(map);
            var a = cold.FirstOrDefault();
            if (a == null) return false;
            // The letter names who stands the cold better: there must be one (warm clothes are greyed out where the colony makes none).
            var b = StandsColdBest(map, a, OutdoorWorkOf(a));
            if (b == null) return false;
            found = new R13LFound { who = a, second = b, count = cold.Count, tale = map.mapTemperature.OutdoorTemp.ToStringTemperature("F0"), note = OutdoorWorkOf(a)?.defName?.ToLowerInvariant() };
            return true;
        }

        // ---------------- E3 and E7: clothes made ----------------

        /// <summary>
        /// Clothes at one of the colony's benches for grown people: "sleeves", the cheapest that covers the arms; "warm", the warmest
        /// against the cold (the game's own insulation, of the warmest stuff in store). Its stuff (enough for <see cref="R13LMath.SleevesMax"/>
        /// of them) and the bench; null for none the colony can make now.
        /// </summary>
        public static RecipeDef WearRecipe(Map map, string mode, out Building_WorkTable bench, out ThingDef stuff)
        {
            bench = null;
            stuff = null;
            if (map == null) return null;
            arms ??= DefDatabase<BodyPartGroupDef>.GetNamedSilentFail("Arms");
            bool warm = mode == "warm";
            RecipeDef best = null;
            float bestScore = float.MinValue;
            var counted = map.resourceCounter.AllCountedAmounts;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned && b.CurrentlyUsableForBills()))
                foreach (var r in b.def.AllRecipes)
                {
                    var d = r?.ProducedThingDef;
                    if (d?.apparel == null || !r.AvailableNow || !d.apparel.developmentalStageFilter.Has(DevelopmentalStage.Adult)) continue;
                    if (!warm && (arms == null || !d.apparel.CoversBodyPartGroup(arms))) continue;
                    ThingDef s = null;
                    int n = warm ? R13LMath.WarmMax : R13LMath.SleevesMax;
                    if (d.MadeFromStuff)
                    {
                        int need = Math.Max(1, d.costStuffCount);
                        var ok = counted.Where(kv => kv.Value >= need && kv.Key.IsStuff && r.fixedIngredientFilter != null && r.fixedIngredientFilter.Allows(kv.Key)).Select(kv => kv.Key).ToList();
                        s = warm ? ok.OrderByDescending(x => x.GetStatValueAbstract(StatDefOf.StuffPower_Insulation_Cold)).FirstOrDefault() : ok.OrderBy(x => x.BaseMarketValue).FirstOrDefault();
                        if (s == null) continue;
                    }
                    else if (d.CostList != null && !d.CostList.All(c => c?.thingDef != null && map.resourceCounter.GetCount(c.thingDef) >= c.count)) continue;
                    float score = warm ? d.GetStatValueAbstract(StatDefOf.Insulation_Cold, s) : -(d.BaseMarketValue + (s?.BaseMarketValue ?? 0f) * d.costStuffCount);
                    if (warm && score <= 0f || score <= bestScore) continue;
                    bestScore = score;
                    best = r;
                    bench = b;
                    stuff = s;
                }
            return best;
        }

        // ---------------- E8: fruit on the wild trees ----------------

        /// <summary>A tree whose harvest is food: the game's cocoa, a mod's banana or mango.</summary>
        public static bool FruitTree(ThingDef d) => d?.plant != null && d.plant.IsTree && d.plant.harvestedThingDef?.IsNutritionGivingIngestible == true;

        private static bool FruitNow(Map map, out R13LFound found)
        {
            found = null;
            var mid = Middle(map);
            var dm = map.designationManager;
            var ripe = map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>()
                .Where(p => p.Spawned && !p.sown && FruitTree(p.def) && p.HarvestableNow && !p.Position.Fogged(map) && dm.DesignationOn(p) == null && p.Position.InHorDistOf(mid, R13LMath.FruitReach))
                .GroupBy(p => p.def).OrderByDescending(g => g.Count()).FirstOrDefault();
            if (ripe == null || !R13LMath.FruitRipe(ripe.Count())) return false;
            var nearest = ripe.OrderBy(p => p.Position.DistanceToSquared(mid)).First();
            found = new R13LFound
            {
                thing = ripe.Key, count = ripe.Count(), place = nearest, tale = ripe.Key.plant.harvestedThingDef.label, placeName = Verse.Find.ActiveLanguageWorker.Pluralize(ripe.Key.label),
                note = Sowable(ripe.Key) ? "sowable" : "wildonly"
            };
            return true;
        }

        // ---------------- As the letter comes ----------------

        /// <summary>What the event found, shown where it is: flies over the meat, seeds over the clearing, flies round the bitten one...</summary>
        public static void Begin(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (need)
                {
                    case R13LMath.Spoiling:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_Fly", ctx.place.TrueCenter(), 4, 0.8f) == 0)
                            FleckMaker.ThrowAirPuffUp(ctx.place.TrueCenter(), map);
                        break;
                    case R13LMath.Clearing:
                        if (ctx.spot.IsValid && QuietWondersFx.Scatter(map, "QW_Seed", ctx.spot.ToVector3Shifted(), 4, 3f) == 0) FleckMaker.ThrowDustPuff(ctx.spot, map, 0.6f);
                        break;
                    case R13LMath.Bites:
                        if (ctx.a != null && ctx.a.Spawned && QuietWondersFx.Scatter(map, "QW_Fly", ctx.a.DrawPos, 3, 0.6f) == 0) FleckMaker.ThrowAirPuffUp(ctx.a.DrawPos, map);
                        break;
                    case R13LMath.Ford:
                        if (ctx.spot.IsValid && QuietWondersFx.Scatter(map, "QW_Ripple", ctx.spot.ToVector3Shifted(), 3, 1.5f) == 0) FleckMaker.ThrowDustPuff(ctx.spot, map, 0.5f);
                        break;
                    case R13LMath.HotShop:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_Vapor", ctx.place.TrueCenter(), 2, 1f) == 0)
                            FleckMaker.ThrowHeatGlow(ctx.place.Position, map, 1f);
                        break;
                    case R13LMath.Firewood:
                    case R13LMath.DeepCold:
                        if (ctx.a != null && ctx.a.Spawned && QuietWondersFx.Scatter(map, "QW_Breath", ctx.a.DrawPos, 2, 0.3f) == 0) FleckMaker.ThrowAirPuffUp(ctx.a.DrawPos, map);
                        break;
                    case R13LMath.Fruit:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_Leaf", ctx.place.TrueCenter(), 3, 1f) == 0) FleckMaker.ThrowDustPuff(ctx.place.Position, map, 0.5f);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands event begun " + need, e);
            }
        }
    }

    // ===================== The round's effects =====================

    /// <summary>The meat put up as food that keeps (round 12's bill for the colony's best cook, first on the cooking bench). Can't be chosen when the colony can make none.</summary>
    public class DilemmaEffect_R13LKeep : R12LEffect_KeepingBill
    {
        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R12LLives.KeepingRecipe(ctx.map, out _) == null ? "CC_R13L_NoKeeping".Translate().Resolve() : null;

        /// <summary>
        /// Only the meat turning in the heat goes in (the event's own kind, {THING}): any other raw meat is left out of the bill's
        /// ingredients, the rest as the recipe has them. The review of the open ends: the cook took whatever meat the recipe
        /// allows, the nearest first, and the meat about to turn could be left to spoil.
        /// </summary>
        protected override void Narrow(Bill_Production bill, DilemmaContext ctx)
        {
            var kind = ctx?.thing;
            if (bill?.ingredientFilter == null || kind == null || !kind.IsMeat || !bill.recipe.IsIngredient(kind)) return;
            foreach (var d in bill.ingredientFilter.AllowedThingDefs.Where(d => d != null && d.IsMeat && d != kind).ToList())
                bill.ingredientFilter.SetAllow(d, false);
        }
    }

    /// <summary>
    /// A new growing zone (the game's own zone and the growers' sowing; wild growth on it marked for the game's cutting):
    /// <see cref="where"/> "clearing", on the felled wood growing back ({SPOT}); "near", on the open soil this side of the water nearest
    /// the colony's middle; "grove", beside the colony's fields. <see cref="crop"/> "main", the colony's main crop; "tree", a tree the
    /// colony can sow that grows here (a woodlot); "thing", the event's own plant ({THING}). Can't be chosen once the ground is taken or
    /// with nothing to sow.
    /// </summary>
    public class DilemmaEffect_R13LField : DilemmaEffect
    {
        public string where = "clearing";
        public string crop = "main";

        public override bool ChanceEach => false;

        private int Max => where == "grove" ? R13LMath.GroveMax : where == "near" ? R13LMath.NearFieldMax : R13LMath.ClearingMax;

        private int From => where == "grove" ? R13LMath.GroveFrom : where == "near" ? R13LMath.NearFieldFrom : R13LMath.ClearingFrom;

        private ThingDef Plant(DilemmaContext ctx)
        {
            var map = ctx?.map;
            switch (crop)
            {
                case "tree": return R13LEvents.WoodlotTree(map, ctx?.thing);
                case "thing": return R13LEvents.Sowable(ctx?.thing) ? ctx.thing : null;
                default: return R11CCouncil.MainCrop(map);
            }
        }

        private List<IntVec3> Cells(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return new List<IntVec3>();
            switch (where)
            {
                case "near": return R13LEvents.NearCells(map, Max);
                case "grove":
                    bool trees = R8E.TreesAllowed(map);
                    var by = R11CCouncil.NearGround(map, Max).Where(c => R13LEvents.FieldGround(map, c, trees)).ToList();
                    return by.Count >= From ? by : R13LEvents.NearCells(map, Max);
                default:
                    R13LEvents.ClearingPatch(map, out var cells);
                    return cells;
            }
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            var p = Plant(ctx);
            if (p?.plant == null) return (crop == "main" ? "CC_R13L_NoCrop" : "CC_R13L_NoSow").Translate((ctx.thing?.label ?? "").Named("PLANT")).Resolve();
            return Cells(ctx).Count < From ? "CC_R11C_NoGround".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var p = Plant(ctx);
            int n = Cells(ctx).Count;
            if (p == null || n < From) return;
            sheet.Play(("CC_R13L_Impact_Field_" + where).Translate(n.Named("N"), p.label.Named("CROP")).Resolve(), "CC_R11C_Impact_FieldBrief".Translate(p.label.Named("CROP")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var p = Plant(ctx);
            if (map == null || p?.plant == null) return;
            try
            {
                var cells = Cells(ctx);
                if (cells.Count < From) return;
                var zone = new Zone_Growing(map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.SetPlantDefToGrow(p);
                // The wild growth on it marked for the game's own cutting, so the growers clear it before they sow.
                foreach (var c in cells)
                    if (c.GetPlant(map) is Plant w && w.def != p && !w.sown && w.def.plant.allowAutoCut) FieldBlight.Mark(map, w, DesignationDefOf.CutPlant);
                foreach (var c in cells.Take(5))
                    if (QuietWondersFx.Scatter(map, "QW_Seed", c.ToVector3Shifted(), 1, 0.4f) == 0) FleckMaker.ThrowDustPuff(c, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, ("CC_R13L_FieldMarked_" + where).Translate(cells.Count.Named("N"), p.label.Named("CROP")).Resolve(),
                    new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: a new field", e);
            }
        }
    }

    /// <summary>A bridge (the game's own, of planks) marked over the ford's water on the way to the field, for the builders. Can't be chosen once there is no ford.</summary>
    public class DilemmaEffect_R13LBridge : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<IntVec3> Cells(DilemmaContext ctx) => ctx?.map == null ? new List<IntVec3>() : R13LEvents.FordWay(ctx.map, out _, out _);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx).Count == 0 ? "CC_R13L_NoFord".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var cells = Cells(ctx);
            if (cells.Count == 0) return;
            var cost = R13LEvents.Bridge?.costList?.FirstOrDefault();
            if (cost != null) sheet.Goods(-1, cost.thingDef, cost.count * cells.Count);
            sheet.Play("CC_R13L_Impact_Bridge".Translate(cells.Count.Named("N")).Resolve(), "CC_R13L_Impact_BridgeBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var bridge = R13LEvents.Bridge;
            if (map == null || bridge == null) return;
            try
            {
                var cells = Cells(ctx);
                int n = cells.Count(c => GenConstruct.PlaceBlueprintForBuild(bridge, c, map, Rot4.North, Faction.OfPlayer, null) != null);
                if (n == 0) return;
                if (QuietWondersFx.Scatter(map, "QW_Splash", cells[0].ToVector3Shifted(), 2, 0.6f) == 0) FleckMaker.ThrowDustPuff(cells[0], map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R13L_BridgeMarked".Translate(n.Named("N")).Resolve(), new LookTargets(new TargetInfo(cells[0], map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: the bridge over the ford", e);
            }
        }
    }

    /// <summary>
    /// A cooler for the hot workshop (the event's bench's room): the game's electric one set in its outer wall where the colony has
    /// the learning and a conduit reaches it, else a passive one inside, for the builders. Can't be chosen once the room has one or none fits.
    /// </summary>
    public class DilemmaEffect_R13LCooler : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Room Room(DilemmaContext ctx) => (ctx as HappeningContext)?.place is Thing t && t.Spawned && t.Map == ctx.map ? t.GetRoom() : null;

        private static bool Plan(DilemmaContext ctx, out ThingDef cooler, out IntVec3 at, out Rot4 rot)
        {
            cooler = null;
            at = IntVec3.Invalid;
            rot = Rot4.North;
            var room = Room(ctx);
            if (room == null || RoomUtil.RoomContains(room, Avail.IsCooler)) return false;
            return R13LEvents.CoolerPlan(ctx.map, room, out cooler, out at, out rot);
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Plan(ctx, out _, out _, out _) ? "CC_R13L_NoCooler".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Plan(ctx, out var cooler, out _, out _)) return;
            string room = Room(ctx)?.GetRoomRoleLabel() ?? "";
            sheet.Play("CC_R13L_Impact_Cooler".Translate(cooler.label.Named("COOLER"), room.Named("ROOM")).Resolve(), "CC_R13L_Impact_CoolerBrief".Translate(cooler.label.Named("COOLER")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!Plan(ctx, out var cooler, out var at, out var rot)) return;
            try
            {
                if (GenConstruct.PlaceBlueprintForBuild(cooler, at, map, rot, Faction.OfPlayer, null) == null) return;
                if (QuietWondersFx.Scatter(map, "QW_BuildDust", at.ToVector3Shifted(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(at, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R13L_CoolerMarked".Translate(cooler.label.Named("COOLER")).Resolve(), new LookTargets(new TargetInfo(at, map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: a cooler for the workshop", e);
            }
        }
    }

    /// <summary>
    /// A's work handed to B for a few days (R13LMath.HandOverDays; the game's own work settings, both put back after: AnswerShifts):
    /// <see cref="mode"/> "heat", the work of the hot workshop's bench, to one who stands the heat well beyond A; "cold", A's outdoor
    /// work, to one who stands the cold well beyond A. Can't be chosen without such a one, or once A no longer does the work.
    /// </summary>
    public class DilemmaEffect_R13LHandOver : DilemmaEffect
    {
        public string mode = "heat";

        public override bool ChanceEach => false;

        private WorkTypeDef Work(DilemmaContext ctx) =>
            mode == "cold" ? R13LEvents.OutdoorWorkOf(ctx?.a) : R13LEvents.WorkOf(((ctx as HappeningContext)?.place)?.def);

        private bool Fits(DilemmaContext ctx, out WorkTypeDef work)
        {
            work = Work(ctx);
            var a = ctx?.a;
            var b = ctx?.b;
            if (work == null || a == null || b == null || a.Dead || b.Dead || b.WorkTypeIsDisabled(work) || a.workSettings == null || a.workSettings.GetPriority(work) <= 0) return false;
            return mode == "cold" ? R13LMath.StandsCold(R13LEvents.ColdMin(a), R13LEvents.ColdMin(b)) : R13LMath.StandsHeat(R13LEvents.HeatMax(a), R13LEvents.HeatMax(b));
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Fits(ctx, out _) ? ("CC_R13L_NoOneStands_" + mode).Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Fits(ctx, out var work)) return;
            sheet.Add(ImpactKind.People, 0, "CC_R13L_Impact_HandOver".Translate(ctx.a.LabelShort.Named("A"), ctx.b.LabelShort.Named("B"), work.labelShort.Named("WORK"),
                    R13LMath.HandOverDays.ToString("0").Named("DAYS")).Resolve(), "CC_R13L_Impact_HandOverBrief".Translate(ctx.b.LabelShort.Named("B"), work.labelShort.Named("WORK")).Resolve(), "handover");
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (!Fits(ctx, out var work) || AnswerShifts.Instance == null) return;
            try
            {
                string label = ("CC_R13L_HandOverLabel_" + mode).Translate(work.labelShort.Named("WORK")).Resolve();
                if (!AnswerShifts.Instance.HandOver(ctx.map, ctx.a, ctx.b, work, R13LMath.HandOverDays, label)) return;
                // apart: the council's word on who does which work for a few days, told as news; nobody meets for it.
                Tell.Message(NewsKind.People, Importance.Notable, ctx.map, "CC_R13L_HandedOver".Translate(ctx.a.Named("A"), ctx.b.Named("B"), work.labelShort.Named("WORK")).Resolve(),
                    new LookTargets(new[] { ctx.a, ctx.b }), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: work handed over", e);
            }
        }
    }

    /// <summary>
    /// Clothes ordered at the colony's bench, first in line (the recipe's own settings, one stuff): <see cref="mode"/> "sleeves", the
    /// cheapest that covers the arms, one for each of the grown without (Harm/Untended.cs: clothes over the arms halve the chance
    /// bites carry malaria); "warm", the warmest against the cold, one for each out in the deep cold without the clothes for it. A
    /// few at most. Can't be chosen with nothing the colony can make, or nobody wanting it.
    /// </summary>
    public class DilemmaEffect_R13LWear : DilemmaEffect
    {
        public string mode = "sleeves";

        public override bool ChanceEach => false;

        private int Count(Map map) =>
            map == null ? 0 : mode == "warm" ? Math.Min(R13LMath.WarmMax, R13LEvents.UnderDressed(map).Count) : R13LMath.SleevesWanted(R13LEvents.WithoutSleeves(map).Count);

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (Count(ctx.map) <= 0) return ("CC_R13L_NobodyWants_" + mode).Translate().Resolve();
            return R13LEvents.WearRecipe(ctx.map, mode, out _, out _) == null ? ("CC_R13L_NoClothes_" + mode).Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            int n = Count(ctx?.map);
            var r = R13LEvents.WearRecipe(ctx?.map, mode, out var bench, out var stuff);
            if (n <= 0 || r?.ProducedThingDef == null) return;
            string what = stuff != null ? "CC_R13L_OfStuff".Translate(r.ProducedThingDef.label.Named("WHAT"), stuff.label.Named("STUFF")).Resolve() : r.ProducedThingDef.label;
            sheet.Play(("CC_R13L_Impact_Wear_" + mode).Translate(n.Named("N"), what.Named("WHAT"), bench.LabelShort.Named("BENCH")).Resolve(), ("CC_R13L_Impact_WearBrief_" + mode).Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            int n = Count(map);
            var r = R13LEvents.WearRecipe(map, mode, out var bench, out var stuff);
            if (n <= 0 || r?.ProducedThingDef == null || bench == null) return;
            try
            {
                if (R12LLives.Bill(bench, r, n, null, stuff) == null) return;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, ("CC_R13L_WearOrdered_" + mode).Translate(n.Named("N"), r.ProducedThingDef.label.Named("WHAT"), bench.LabelShort.Named("BENCH")).Resolve(),
                    new LookTargets(bench), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: clothes ordered", e);
            }
        }
    }

    /// <summary>
    /// A load of wood bought from a people at peace (R13LMath.WoodLoad logs, paid at their worth and a share more in the colony's
    /// silver): their courier sets the wood down by the gate and takes the silver. Can't be chosen without such a people or the silver.
    /// </summary>
    public class DilemmaEffect_R13LBuyWood : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Faction People(DilemmaContext ctx) => R12GCouncil.Usable(ctx?.faction) ? ctx.faction : null;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (People(ctx) == null) return "CC_R12G_NoPeople".Translate().Resolve();
            return VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < R13LEvents.WoodPrice() ? "CC_R13L_NoSilver".Translate(R13LEvents.WoodPrice().Named("PRICE")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var f = People(ctx);
            if (f == null) return;
            sheet.Goods(1, ThingDefOf.WoodLog, R13LMath.WoodLoad);
            sheet.Silver(-R13LEvents.WoodPrice());
            sheet.Play("CC_R12G_Impact_Courier".Translate(f.Name.Named("PEOPLE")).Resolve(), "CC_R12G_Impact_CourierBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var f = People(ctx);
            int price = R13LEvents.WoodPrice();
            if (map == null || f == null || VarietyUtil.InStores(map, ThingDefOf.Silver) < price) return;
            try
            {
                if (!Couriers.Exchange(map, "silver", ThingDefOf.Silver, price, Couriers.Make(ThingDefOf.WoodLog, R13LMath.WoodLoad), f))
                {
                    if (!VarietyUtil.TakeFromStores(map, ThingDefOf.Silver, price)) return;
                    Couriers.Hand(ThingDefOf.WoodLog, R13LMath.WoodLoad, map, R11CCouncil.Middle(map), f);
                }
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R13L_WoodBought".Translate(R13LMath.WoodLoad.Named("N"), price.Named("PRICE"), f.Name.Named("PEOPLE")).Resolve(),
                    null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: wood bought", e);
            }
        }
    }
}
