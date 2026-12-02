using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 11's ten council questions (docs/content-round-11-council.md, R11C-C1 to R11C-C10;
    // Defs/DilemmaDefs/Rimfolk_Round11_Council.xml), in the flavour style of the council's questions, each a trade-off the
    // game keeps: a field on the rich ground out past the fields or a nearer one, stone round the cooking fire or under it,
    // the growers' idle winter at the bench or the building, a gift to a cool people, a path to the fields, the rough stone
    // of the rooms smoothed, the butchering moved out of the kitchen, the spare arms given away or drilled with, the herd kept
    // out of the crops, and what the colony is short of sent for. Each answer plays out on the map with the game's own work:
    // zones, blueprints, designations, bills, the colony's people walking out, their couriers coming. No saved collection: one
    // context with a word and an anchor cell. The pure rules are Happenings/Round11CouncilMath.cs (R11CMath).

    /// <summary>A council question of the eleventh round: its word ({WORD}) and an anchor cell to find its ground again.</summary>
    public class R11CContext : DilemmaContextMore
    {
        public string word;
        public int x = -1, z = -1;

        public bool HasAnchor => x >= 0 && z >= 0;

        public IntVec3 Anchor => HasAnchor ? new IntVec3(x, 0, z) : IntVec3.Invalid;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((word ?? "").Named("WORD"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref word, "word");
            Scribe_Values.Look(ref x, "x", -1);
            Scribe_Values.Look(ref z, "z", -1);
        }
    }

    /// <summary>Shared look-ups of the eleventh round's council questions.</summary>
    public static class R11CCouncil
    {
        public static bool Winter(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Winter || s == Season.PermanentWinter;
        }

        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        public static List<Zone_Growing> Fields(Map map) =>
            map?.zoneManager == null ? new List<Zone_Growing>() : map.zoneManager.AllZones.OfType<Zone_Growing>().Where(z => z.Cells.Count > 0).ToList();

        /// <summary>The middle of the colony's biggest field, else the colony's middle.</summary>
        public static IntVec3 FieldsMiddle(Map map)
        {
            var z = Fields(map).OrderByDescending(f => f.Cells.Count).FirstOrDefault();
            return z == null ? Middle(map) : z.Cells[z.Cells.Count / 2];
        }

        /// <summary>The colony's main crop: the one most of its fields grow, else the quickest food the colony can sow.</summary>
        public static ThingDef MainCrop(Map map)
        {
            var grown = Fields(map).Select(z => z.GetPlantDefToGrow()).Where(d => d?.plant != null && !d.plant.IsTree && d.plant.Sowable)
                .GroupBy(d => d).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
            if (grown != null) return grown;
            return DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.plant != null && !d.plant.IsTree && d.plant.Sowable && d.plant.sowTags != null
                                                                          && d.plant.sowTags.Contains("Ground") && d.plant.harvestedThingDef?.IsNutritionGivingIngestible == true
                                                                          && (d.plant.sowResearchPrerequisites == null || d.plant.sowResearchPrerequisites.All(r => r.IsFinished)))
                .OrderBy(d => d.plant.growDays).FirstOrDefault();
        }

        // ---------------- C1: the rich ground ----------------

        /// <summary>The fertility the fields stand on now (their mean), NaN with none.</summary>
        public static float FieldsFertility(Map map)
        {
            var cells = Fields(map).SelectMany(z => z.Cells).ToList();
            return cells.Count == 0 ? float.NaN : cells.Average(c => map.fertilityGrid.FertilityAt(c));
        }

        /// <summary>
        /// Open ground a new field can go on: seen, under the sky, no zone, nothing built or lying there, never water, never a
        /// plant the game won't cut (an anima tree, a Gauranlen tree and their grass); a grown tree only with
        /// <paramref name="trees"/> (wild ground under trees, which the growers clear before they sow).
        /// </summary>
        public static bool OpenGround(Map map, IntVec3 c, bool trees = false)
        {
            if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || map.zoneManager.ZoneAt(c) != null) return false;
            var t = c.GetTerrain(map);
            if (t == null || t.IsWater || !c.Standable(map) || c.GetEdifice(map) != null || c.GetFirstItem(map) != null) return false;
            if (map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) return false;
            if (c.GetPlant(map) is Plant p && (!trees && p.def.plant.IsTree && p.Growth >= 0.5f || p.sown || !p.def.plant.allowAutoCut)) return false;
            return map.fertilityGrid.FertilityAt(c) > 0.5f;
        }

        /// <summary>
        /// The rich ground's trees may be cleared for the field: only while nobody at home holds felling wrong, as the
        /// firebreak and the jungle cut back leave theirs (review of round 11).
        /// </summary>
        private static bool Rich(Map map, IntVec3 c, float fields, bool trees) =>
            OpenGround(map, c, trees) && (trees || !(c.GetPlant(map) is Plant p && p.def.plant.IsTree)) && R11CMath.Richer(map.fertilityGrid.FertilityAt(c), fields);

        /// <summary>The rich ground nearest the fields: its first cell, and the piece of it in one (cell by cell from there, at most <paramref name="max"/>).</summary>
        public static List<IntVec3> RichPiece(Map map, IntVec3 from, int max)
        {
            if (map == null || !from.IsValid) return new List<IntVec3>();
            float fields = FieldsFertility(map);
            bool trees = R8E.TreesAllowed(map);
            return RichPiece(map, from, max, fields, trees);
        }

        /// <summary>The same with the fields' soil and the felling rule already read (RichStart asks it for up to forty cells).</summary>
        private static List<IntVec3> RichPiece(Map map, IntVec3 from, int max, float fields, bool trees)
        {
            var list = new List<IntVec3>();
            if (map == null || !from.IsValid) return list;
            var open = new Queue<IntVec3>();
            var seen = new HashSet<IntVec3> { from };
            open.Enqueue(from);
            while (open.Count > 0 && list.Count < max)
            {
                var c = open.Dequeue();
                if (!Rich(map, c, fields, trees)) continue;
                list.Add(c);
                foreach (var d in GenAdj.CardinalDirections)
                {
                    var n = c + d;
                    if (n.InBounds(map) && seen.Add(n) && n.InHorDistOf(from, 7f)) open.Enqueue(n);
                }
            }
            return list;
        }

        /// <summary>Where the rich ground begins: the nearest rich open cell to the fields whose piece is big enough, or Invalid.</summary>
        public static IntVec3 RichStart(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            float fields = FieldsFertility(map);
            bool trees = R8E.TreesAllowed(map);
            var mid = FieldsMiddle(map);
            var grid = map.fertilityGrid;
            int tries = 0;
            // The rich cells first (a cheap look at the soil), then the nearest of them: only the square within reach of the
            // fields is looked at (the whole map's cells were, a 250 by 250 map's 62,500 for the 19,881 that can be in reach),
            // in the map's own order, so the same cell is found.
            int reach = (int)Math.Ceiling(R11CMath.RichReach);
            var near = CellRect.CenteredOn(mid, reach).ClipInsideMap(map);
            foreach (var c in near.Cells.Where(c => R11CMath.Richer(grid.FertilityAt(c), fields) && c.InHorDistOf(mid, R11CMath.RichReach)).OrderBy(c => c.DistanceToSquared(mid)))
            {
                if (!Rich(map, c, fields, trees)) continue;
                if (RichPiece(map, c, R11CMath.RichFrom, fields, trees).Count >= R11CMath.RichFrom) return c;
                if (++tries > 40) break;
            }
            return IntVec3.Invalid;
        }

        /// <summary>Plain open ground right beside the colony's fields, for a smaller field by the walls (at most <paramref name="max"/>).</summary>
        public static List<IntVec3> NearGround(Map map, int max)
        {
            var list = new List<IntVec3>();
            var field = Fields(map).OrderByDescending(f => f.Cells.Count).FirstOrDefault();
            if (field == null) return list;
            var mid = field.Cells[field.Cells.Count / 2];
            var inField = new HashSet<IntVec3>(field.Cells);
            foreach (var c in GenRadial.RadialCellsAround(mid, 18f, true))
            {
                if (list.Count >= max) break;
                if (inField.Contains(c) || !OpenGround(map, c) || map.fertilityGrid.FertilityAt(c) < 0.7f) continue;
                if (!GenAdj.CardinalDirections.Any(d => inField.Contains(c + d) || list.Contains(c + d))) continue;
                list.Add(c);
            }
            return list;
        }

        // ---------------- C2: wood or stone ----------------

        /// <summary>A work table that cooks meals.</summary>
        public static bool Cooks(Building_WorkTable t) =>
            t?.def?.AllRecipes != null && t.def.AllRecipes.Any(r => r?.ProducedThingDef?.ingestible != null && r.ProducedThingDef.ingestible.IsMeal);

        /// <summary>A work table that butchers.</summary>
        public static bool Butchers(Building_WorkTable t) => t?.def?.AllRecipes != null && t.def.AllRecipes.Any(r => r != null && r.defName == "ButcherCorpseFlesh");

        /// <summary>The colony's cooking fire in a room of its own (not the open air), or null.</summary>
        public static Building_WorkTable Stove(Map map) =>
            map?.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(t => t.Spawned && Cooks(t)).FirstOrDefault(t =>
            {
                var r = t.GetRoom();
                return r != null && !r.PsychologicallyOutdoors && !r.IsHuge;
            });

        private static bool Woody(ThingDef stuff) => stuff?.stuffProps?.categories != null && stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Woody);

        /// <summary>A wall (the game's own, or any wall a mod adds that can be replaced as one), made of wood.</summary>
        public static bool WoodWall(Thing t) => t is Building b && b.def.building != null && b.def == ThingDefOf.Wall && Woody(b.Stuff);

        /// <summary>The wooden walls round a room, at most <paramref name="max"/>.</summary>
        public static List<Building> WoodWalls(Room room, Map map, int max)
        {
            var list = new List<Building>();
            if (room == null || map == null) return list;
            foreach (var c in room.BorderCells)
            {
                if (list.Count >= max) break;
                if (c.InBounds(map) && c.GetEdifice(map) is Building b && WoodWall(b) && !list.Contains(b)) list.Add(b);
            }
            return list;
        }

        /// <summary>The colony's most plentiful stone blocks in storage, and how many.</summary>
        public static ThingDef Blocks(Map map, out int count)
        {
            count = 0;
            ThingDef best = null;
            if (map == null) return null;
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (d.thingCategories == null || !d.thingCategories.Contains(ThingCategoryDefOf.StoneBlocks) || !d.IsStuff) continue;
                int n = map.resourceCounter.GetCount(d);
                if (n > count)
                {
                    count = n;
                    best = d;
                }
            }
            return best;
        }

        /// <summary>A stone floor the colony can lay of these blocks: the game's tiles first, then its flagstone.</summary>
        public static TerrainDef StoneFloor(ThingDef blocks, bool tile)
        {
            if (blocks == null) return null;
            var all = DefDatabase<TerrainDef>.AllDefsListForReading.Where(t => t.layerable && t.costList != null && t.costList.Count == 1 && t.costList[0].thingDef == blocks
                                                                               && t.BuildableByPlayer && t.IsResearchFinished).ToList();
            return all.FirstOrDefault(t => t.defName.StartsWith(tile ? "Tile" : "Flagstone")) ?? all.FirstOrDefault();
        }

        /// <summary>The floor cells of a room not yet laid with a floor of the colony's own, at most <paramref name="max"/>.</summary>
        public static List<IntVec3> BareFloor(Room room, Map map, TerrainDef floor, int max)
        {
            var list = new List<IntVec3>();
            if (room == null || map == null || floor == null) return list;
            foreach (var c in room.Cells)
            {
                if (list.Count >= max) break;
                var t = c.GetTerrain(map);
                if (t == null || t.layerable || t.IsWater) continue;
                if (map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(floor, c, Rot4.North, map, false, null, null, null).Accepted) continue;
                list.Add(c);
            }
            return list;
        }

        // ---------------- C3: the growers' winter ----------------

        /// <summary>The colony's crops growing in its fields now.</summary>
        public static int Growing(Map map)
        {
            int n = 0;
            foreach (var z in Fields(map))
            {
                var want = z.GetPlantDefToGrow();
                foreach (var c in z.Cells)
                    if (c.GetPlant(map) is Plant p && p.def == want && p.sown && p.LifeStage != PlantLifeStage.Mature)
                        n++;
            }
            return n;
        }

        // ---------------- C4: a gift for cool neighbours ----------------

        /// <summary>The people to send a gift to: at peace, not the colony's ally yet, cool to it, with a town; the coolest first.</summary>
        public static Faction CoolPeople(Map map) =>
            Find.FactionManager.AllFactionsVisible.Where(f => f != null && !f.IsPlayer && !f.defeated && !f.Hidden && !f.temporary && f.def.humanlikeFaction
                                                             && R11CMath.Cool(f.PlayerGoodwill, f.HostileTo(Faction.OfPlayer))
                                                             && Find.WorldObjects.Settlements.Any(s => s.Faction == f))
                .OrderBy(f => f.PlayerGoodwill).FirstOrDefault();

        /// <summary>A people at peace with the colony and with a town, the warmest first (for a gift or a runner), at least <paramref name="from"/> goodwill.</summary>
        public static Faction Friendly(int from) =>
            Find.FactionManager.AllFactionsVisible.Where(f => f != null && !f.IsPlayer && !f.defeated && !f.Hidden && !f.temporary && f.def.humanlikeFaction
                                                             && !f.HostileTo(Faction.OfPlayer) && f.PlayerGoodwill >= from
                                                             && Find.WorldObjects.Settlements.Any(s => s.Faction == f))
                .OrderByDescending(f => f.PlayerGoodwill).FirstOrDefault();

        /// <summary>
        /// The finest piece in the colony's stores fit for a gift: a work of art, or anything excellent or better, worth enough;
        /// never the faith's relic nor a weapon with a persona of its own (review of round 11).
        /// </summary>
        public static Thing FinestPiece(Map map)
        {
            if (map == null) return null;
            return map.listerThings.AllThings.Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer) && t.def.category == ThingCategory.Item
                                                         && (t.def.IsArt || t.TryGetComp<CompQuality>() is CompQuality q && q.Quality >= QualityCategory.Excellent)
                                                         && !(t is Corpse) && !(t is Pawn) && t.MarketValue * t.stackCount >= R11CMath.PieceWorthFrom
                                                         && !(t is Apparel ap && ap.WornByCorpse) && !t.IsRelic() && t.TryGetComp<CompBladelinkWeapon>() == null)
                .OrderByDescending(t => t.MarketValue * t.stackCount).FirstOrDefault();
        }

        // ---------------- C5: the paths ----------------

        /// <summary>The colony's door to the outside nearest its biggest field.</summary>
        public static Building_Door OuterDoor(Map map, IntVec3 toward)
        {
            if (map == null) return null;
            return map.listerBuildings.allBuildingsColonist.OfType<Building_Door>().Where(d => d.Spawned && GenAdj.CellsAdjacentCardinal(d).Any(c => c.InBounds(map) && !c.Roofed(map) && c.Standable(map)))
                .OrderBy(d => d.Position.DistanceToSquared(toward)).FirstOrDefault();
        }

        /// <summary>A soft cell underfoot: mud, marsh, soft sand (anything that slows walking more than plain soil and is not water).</summary>
        public static bool Soft(TerrainDef t) => t != null && !t.IsWater && !t.layerable && t.pathCost >= 14;

        /// <summary>
        /// The way from the colony's door to its fields: the open cells on the line between them, bare natural ground (no floor of
        /// the colony's), outdoors, nothing built there; at most <paramref name="max"/>, from the door outward.
        /// </summary>
        public static List<IntVec3> PathCells(Map map, int max, out int soft)
        {
            soft = 0;
            var list = new List<IntVec3>();
            var field = Fields(map).OrderByDescending(f => f.Cells.Count).FirstOrDefault();
            if (field == null) return list;
            var mid = field.Cells[field.Cells.Count / 2];
            var door = OuterDoor(map, mid);
            if (door == null) return list;
            var start = GenAdj.CellsAdjacentCardinal(door).Where(c => c.InBounds(map) && !c.Roofed(map) && c.Standable(map)).OrderBy(c => c.DistanceToSquared(mid)).FirstOrDefault();
            var end = field.Cells.OrderBy(c => c.DistanceToSquared(start)).First();
            var inField = new HashSet<IntVec3>(field.Cells);
            foreach (var c in GenSight.PointsOnLineOfSight(start, end).Prepend(start))
            {
                if (list.Count >= max) break;
                if (!c.InBounds(map) || inField.Contains(c) || c.Roofed(map) || c.Fogged(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || t.layerable || t.IsWater || c.GetEdifice(map) != null || !c.Standable(map)) continue;
                if (map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null || list.Contains(c)) continue;
                if (Soft(t)) soft++;
                list.Add(c);
            }
            return list;
        }

        /// <summary>Days of the last seven with rain, by the colony's weather record.</summary>
        public static int WetDays(Map map, int of)
        {
            var days = WeatherBook.Of(map)?.Days;
            if (days == null) return 0;
            return days.Skip(Math.Max(0, days.Count - of)).Count(d => d.Counted && d.Wet);
        }

        /// <summary>The plank floor the colony can lay (the game's own), or null.</summary>
        public static TerrainDef PlankFloor =>
            DefDatabase<TerrainDef>.GetNamedSilentFail("WoodPlankFloor") is TerrainDef t && t.BuildableByPlayer && t.IsResearchFinished ? t : null;

        // ---------------- C6: the rough stone ----------------

        /// <summary>The rooms the colony lives in: bedrooms, barracks, the dining room and the hall (by their role), never the open air.</summary>
        public static IEnumerable<Room> LivedIn(Map map)
        {
            var dining = DefDatabase<RoomRoleDef>.GetNamedSilentFail("DiningRoom");
            var rec = DefDatabase<RoomRoleDef>.GetNamedSilentFail("RecRoom");
            return map.regionGrid.AllRooms.Where(r => r != null && !r.PsychologicallyOutdoors && !r.IsHuge && !r.Fogged
                                                      && (r.Role == RoomRoleDefOf.Bedroom || r.Role == RoomRoleDefOf.Barracks || r.Role == dining || r.Role == rec));
        }

        /// <summary>Rough natural stone floor in the rooms the colony lives in that can be smoothed, unmarked (at most <paramref name="max"/>).</summary>
        public static List<IntVec3> RoughFloors(Map map, int max)
        {
            var list = new List<IntVec3>();
            if (map == null) return list;
            var dm = map.designationManager;
            foreach (var r in LivedIn(map))
                foreach (var c in r.Cells)
                {
                    if (list.Count >= max) return list;
                    var t = c.GetTerrain(map);
                    if (t?.smoothedTerrain == null || !t.natural || dm.DesignationAt(c, DesignationDefOf.SmoothFloor) != null) continue;
                    if (c.GetEdifice(map) != null) continue;
                    list.Add(c);
                }
            return list;
        }

        /// <summary>Rough natural rock walls round the dining room and the hall that can be smoothed, unmarked (at most <paramref name="max"/>).</summary>
        public static List<IntVec3> RoughWalls(Map map, int max)
        {
            var list = new List<IntVec3>();
            if (map == null) return list;
            var dm = map.designationManager;
            foreach (var r in LivedIn(map).OrderBy(r => r.Role == RoomRoleDefOf.Bedroom || r.Role == RoomRoleDefOf.Barracks ? 1 : 0))
                foreach (var c in r.BorderCells)
                {
                    if (list.Count >= max) return list;
                    if (!c.InBounds(map) || list.Contains(c) || dm.DesignationAt(c, DesignationDefOf.SmoothWall) != null) continue;
                    var e = c.GetEdifice(map);
                    if (e?.def?.building == null || !e.def.building.isNaturalRock || e.def.building.smoothedThing == null || e.def.building.isResourceRock) continue;
                    list.Add(c);
                }
            return list;
        }

        // ---------------- C7: the butcher's block ----------------

        /// <summary>The colony's butcher's table or spot that stands in the room the cooking is done in, or null.</summary>
        public static Building_WorkTable ButcherInKitchen(Map map)
        {
            if (map == null) return null;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>())
            {
                if (!b.Spawned || !Butchers(b) || Cooks(b)) continue;
                var room = b.GetRoom();
                if (room == null || !R11CMath.ButcherInKitchen(true, !room.PsychologicallyOutdoors && !room.IsHuge)) continue;
                if (room.ContainedAndAdjacentThings.OfType<Building_WorkTable>().Any(t => t != b && Cooks(t) && t.GetRoom() == room)) return b;
            }
            return null;
        }

        /// <summary>
        /// A place for the butchering out of the kitchen where the same table fits: another room the colony uses for work (a
        /// workshop, else any room with neither beds nor cooking), else the open ground just outside, near the kitchen; Invalid.
        /// </summary>
        public static IntVec3 ButcherPlace(Map map, Building_WorkTable b, out Rot4 rot)
        {
            rot = b?.Rotation ?? Rot4.North;
            if (map == null || b == null) return IntVec3.Invalid;
            var kitchen = b.GetRoom();
            var from = b.Position;
            var def = b.def;
            var stuff = b.Stuff;
            foreach (var c in GenRadial.RadialCellsAround(from, 24f, true))
            {
                if (!c.InBounds(map) || c.Fogged(map) || !map.areaManager.Home[c]) continue;
                var room = c.GetRoom(map);
                if (room == null || room == kitchen) continue;
                bool fit = room.PsychologicallyOutdoors
                    ? c.DistanceTo(from) >= 4f
                    : room.Role != RoomRoleDefOf.Bedroom && room.Role != RoomRoleDefOf.Barracks && room.Role != RoomRoleDefOf.Hospital
                      && !room.ContainedAndAdjacentThings.OfType<Building_WorkTable>().Any(Cooks);
                if (!fit) continue;
                foreach (var r in new[] { b.Rotation, b.Rotation.Rotated(RotationDirection.Clockwise) })
                {
                    if (!GenConstruct.CanPlaceBlueprintAt(def, c, r, map, false, null, null, stuff).Accepted) continue;
                    if (GenAdj.OccupiedRect(c, r, def.size).Cells.Any(x => x.GetRoom(map) != room)) continue;
                    rot = r;
                    return c;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>A work place the game marks at once when it is laid out: no work to build it and nothing it costs (a butcher spot).</summary>
        public static bool MarkedAtOnce(Building b) =>
            b?.def != null && !b.def.Minifiable && b.def.costList.NullOrEmpty() && b.def.costStuffCount <= 0 && b.def.GetStatValueAbstract(StatDefOf.WorkToBuild, b.Stuff) <= 0f;

        /// <summary>
        /// A spot marked anew at <paramref name="at"/> (the colony's, as the game spawns a spot laid out), its bills copied over
        /// as the game copies them, and the old one taken up; null when the new one could not be set down.
        /// </summary>
        public static Building_WorkTable MoveSpot(Building_WorkTable old, IntVec3 at, Rot4 rot)
        {
            var map = old?.Map;
            if (map == null || !at.IsValid) return null;
            var made = ThingMaker.MakeThing(old.def, old.Stuff);
            made.SetFactionDirect(Faction.OfPlayer);
            if (!(GenSpawn.Spawn(made, at, map, rot, WipeMode.VanishOrMoveAside) is Building_WorkTable spot)) return null;
            foreach (var bill in old.BillStack.Bills.ToList())
            {
                var copy = bill.Clone();
                copy.InitializeAfterClone();
                spot.BillStack.AddBill(copy);
            }
            old.Destroy(DestroyMode.Deconstruct);
            return spot;
        }

        // ---------------- C8: the spare arms ----------------

        /// <summary>
        /// Weapons in the colony's stores nobody carries (never one bound to its owner, nor the faith's relic: review of round 11),
        /// the least worth first, at most <paramref name="max"/>.
        /// </summary>
        public static List<Thing> SpareArms(Map map, int max)
        {
            if (map == null) return new List<Thing>();
            return map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon).Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer) && t.def.IsWeapon
                                                                                       && t.TryGetComp<CompBladelinkWeapon>() == null && !t.IsRelic() && !t.def.IsStuff
                                                                                       && (t.TryGetComp<CompBiocodable>() == null || !t.TryGetComp<CompBiocodable>().Biocoded))
                .OrderBy(t => t.MarketValue).Take(Math.Max(0, max)).ToList();
        }

        /// <summary>The fighting skill a fighter is better at.</summary>
        public static SkillDef CombatSkill(Pawn p) =>
            VarietyThree.Level(p, SkillDefOf.Melee) > VarietyThree.Level(p, SkillDefOf.Shooting) ? SkillDefOf.Melee : SkillDefOf.Shooting;

        // ---------------- C9: the herd in the crops ----------------

        /// <summary>A grazer of the colony's own (it eats what grows).</summary>
        public static bool Grazer(Pawn a) => a?.RaceProps != null && a.RaceProps.Animal && (a.RaceProps.foodType & (FoodTypeFlags.Plant | FoodTypeFlags.Tree)) != 0;

        /// <summary>The field the colony's own grazers are standing in now, with crops growing in it, and how many of the herd are in it.</summary>
        public static Zone_Growing HerdInField(Map map, out int grazers, out Pawn first)
        {
            grazers = 0;
            first = null;
            if (map == null) return null;
            Zone_Growing best = null;
            foreach (var a in map.mapPawns.SpawnedColonyAnimals)
            {
                if (a.Dead || a.Downed || !Grazer(a) || a.roping?.IsRoped == true) continue;
                if (!(map.zoneManager.ZoneAt(a.Position) is Zone_Growing z)) continue;
                if (best == null) best = z;
                if (z != best) continue;
                grazers++;
                first ??= a;
            }
            return best;
        }

        public static int CropsIn(Zone_Growing z, Map map)
        {
            if (z == null || map == null) return 0;
            var want = z.GetPlantDefToGrow();
            return z.Cells.Count(c => c.GetPlant(map) is Plant p && p.def == want && p.sown);
        }

        /// <summary>The ring of open ground round a field a fence can stand on (no gap on purpose: people step over the game's fences), at most <paramref name="max"/>.</summary>
        public static List<IntVec3> FenceRing(Zone_Growing z, Map map, int max)
        {
            var list = new List<IntVec3>();
            var fence = Fence;
            if (z == null || map == null || fence == null) return list;
            var inField = new HashSet<IntVec3>(z.Cells);
            var stuff = FenceStuff(map);
            foreach (var c in z.Cells.SelectMany(c => GenAdj.AdjacentCells.Select(d => c + d)).Distinct())
            {
                if (list.Count >= max) break;
                if (!c.InBounds(map) || inField.Contains(c) || c.Fogged(map) || c.GetEdifice(map) != null || !c.Standable(map)) continue;
                if (map.zoneManager.ZoneAt(c) is Zone_Growing || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(fence, c, Rot4.North, map, false, null, null, stuff).Accepted) continue;
                list.Add(c);
            }
            return list;
        }

        public static ThingDef Fence => DefDatabase<ThingDef>.GetNamedSilentFail("Fence");

        public static ThingDef FenceStuff(Map map) => R9WCouncil.FenceStuff(map);

        /// <summary>The game's fence gate, where the colony can build it.</summary>
        public static ThingDef Gate(Map map) => DefDatabase<ThingDef>.GetNamedSilentFail("FenceGate") is ThingDef g && map != null && Avail.CanBuild(g, map) ? g : null;

        /// <summary>The gate's stuff: the colony's wood where it takes wood, else what it takes first.</summary>
        public static ThingDef GateStuff(ThingDef gate) =>
            gate == null || !gate.MadeFromStuff ? null
            : ThingDefOf.WoodLog.stuffProps != null && gate.stuffCategories.Any(c => ThingDefOf.WoodLog.stuffProps.categories.Contains(c)) ? ThingDefOf.WoodLog : GenStuff.DefaultStuffFor(gate);

        /// <summary>
        /// A gate in the field's fence on the side toward the colony (beside the field, never a corner), where the game takes one;
        /// Invalid with none. The herd in the field when the ring closes is led out through it by the colony's handlers (review of
        /// round 11: a fence with no way through shut in the beasts it was raised against).
        /// </summary>
        public static IntVec3 GateCell(Zone_Growing z, Map map, List<IntVec3> ring)
        {
            var gate = Gate(map);
            if (gate == null || z == null || ring.NullOrEmpty()) return IntVec3.Invalid;
            var inField = new HashSet<IntVec3>(z.Cells);
            var mid = Middle(map);
            var stuff = GateStuff(gate);
            foreach (var c in ring.OrderBy(c => c.DistanceToSquared(mid)))
                if (GenAdj.CardinalDirections.Any(d => inField.Contains(c + d)) && GenConstruct.CanPlaceBlueprintAt(gate, c, Rot4.North, map, false, null, null, stuff).Accepted)
                    return c;
            return IntVec3.Invalid;
        }

        // ---------------- C10: sent for it ----------------

        /// <summary>What the colony is short of now, the most pressing first (medicine, food, steel, parts), with the thing a runner would bring.</summary>
        public static string Need(Map map, out ThingDef def)
        {
            def = null;
            if (map == null) return null;
            var colonists = map.mapPawns.FreeColonistsSpawned;
            bool hurt = colonists.Any(p => p.health?.HasHediffsNeedingTend() == true);
            int medicine = DilemmaEffect_Consume.Medicine(map).Sum(t => t.stackCount);
            if (R11CMath.Short(R11CMath.NeedMedicine, medicine, hurt, float.NaN))
            {
                def = Avail.IsPreIndustrial ? ThingDefOf.MedicineHerbal : ThingDefOf.MedicineIndustrial;
                return R11CMath.NeedMedicine;
            }
            float days = colonists.Count == 0 ? float.NaN : map.resourceCounter.TotalHumanEdibleNutrition / Math.Max(0.1f, colonists.Count * 1.6f);
            if (colonists.Count >= 2 && R11CMath.Short(R11CMath.NeedFood, 0, true, days))
            {
                def = Avail.IsPreIndustrial ? ThingDefOf.Pemmican : ThingDefOf.MealSurvivalPack;
                if (def == ThingDefOf.MealSurvivalPack) def = ThingDefOf.Pemmican;
                return R11CMath.NeedFood;
            }
            bool steelWanted = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
                .Any(b => b.Faction == Faction.OfPlayer && (b as IConstructible)?.ThingCountNeeded(ThingDefOf.Steel) > 0);
            if (R11CMath.Short(R11CMath.NeedSteel, map.resourceCounter.GetCount(ThingDefOf.Steel), steelWanted, float.NaN))
            {
                def = ThingDefOf.Steel;
                return R11CMath.NeedSteel;
            }
            bool partsWanted = !Avail.IsPreIndustrial && map.listerBuildings.allBuildingsColonist.Any(b => b.IsBrokenDown());
            if (R11CMath.Short(R11CMath.NeedComponents, map.resourceCounter.GetCount(ThingDefOf.ComponentIndustrial), partsWanted, float.NaN))
            {
                def = ThingDefOf.ComponentIndustrial;
                return R11CMath.NeedComponents;
            }
            return null;
        }
    }

    // ===================================================================================================
    // R11C-C1. The rich ground
    // ===================================================================================================

    /// <summary>
    /// Out of winter, the colony farms, and there is rich ground (well above the fields' own soil) out past the fields within a
    /// long walk, enough of it in one piece for a field. A is the best grower, who wants it; B the colony's best shot, who says a
    /// field that far out can't be watched.
    /// </summary>
    public class DilemmaWorker_R11CRichGround : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var fields = R11CCouncil.Fields(map);
            if (!R11CMath.RichGround(R11CCouncil.Winter(map), fields.Count, R11CMath.RichFrom) || R11CCouncil.MainCrop(map) == null) return false;
            var start = R11CCouncil.RichStart(map);
            if (!start.IsValid) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.Growing);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Shooting, null, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Shooting);
            if (a == null || b == null) return false;
            int far = (int)Math.Round(start.DistanceTo(R11CCouncil.FieldsMiddle(map)));
            ctx = new R11CContext { def = def, map = map, a = a, b = b, x = start.x, z = start.z, word = far.ToString(), thing = R11CCouncil.MainCrop(map) };
            return true;
        }
    }

    /// <summary>
    /// A new field marked as a growing zone for the colony's main crop (the game's own zone and sowing): <see cref="mode"/>
    /// "rich", on the rich ground out past the fields (at most R11CMath.FarField); "near", on the plain ground right beside the
    /// biggest field (at most R11CMath.NearField). Can't be chosen once the ground is taken.
    /// </summary>
    public class DilemmaEffect_R11CField : DilemmaEffect
    {
        public string mode = "rich";

        public override bool ChanceEach => false;

        private List<IntVec3> Cells(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return new List<IntVec3>();
            if (mode == "near") return R11CCouncil.NearGround(map, R11CMath.NearField);
            var anchor = (ctx as R11CContext)?.Anchor ?? IntVec3.Invalid;
            return anchor.IsValid ? R11CCouncil.RichPiece(map, anchor, R11CMath.FarField) : new List<IntVec3>();
        }

        private static ThingDef Crop(DilemmaContext ctx) => ctx?.thing?.plant != null ? ctx.thing : R11CCouncil.MainCrop(ctx?.map);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx).Count < 4 ? "CC_R11C_NoGround".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var crop = Crop(ctx);
            int n = Cells(ctx).Count;
            if (crop == null || n == 0) return;
            sheet.Play(("CC_R11C_Impact_Field_" + mode).Translate(n.Named("N"), crop.label.Named("CROP")).Resolve(), "CC_R11C_Impact_FieldBrief".Translate(crop.label.Named("CROP")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var crop = Crop(ctx);
            if (map == null || crop == null) return;
            try
            {
                var cells = Cells(ctx);
                if (cells.Count == 0) return;
                var zone = new Zone_Growing(map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.SetPlantDefToGrow(crop);
                foreach (var c in cells.Take(6))
                    if (QuietWondersFx.Scatter(map, "QW_Seed", c.ToVector3Shifted(), 1, 0.4f) == 0) FleckMaker.ThrowDustPuff(c, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, ("CC_R11C_FieldMarked_" + mode).Translate(cells.Count.Named("N"), crop.label.Named("CROP")).Resolve(),
                    new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: a new field", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C2. Wood or stone
    // ===================================================================================================

    /// <summary>
    /// The colony's cooking fire stands in a room with wooden walls, and the stores hold stone blocks enough to redo them. A is
    /// the best builder, who wants the walls round the fire in stone; B the cook, who would rather have a stone floor to keep clean.
    /// </summary>
    public class DilemmaWorker_R11CWoodOrStone : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var stove = R11CCouncil.Stove(map);
            var room = stove?.GetRoom();
            var blocks = R11CCouncil.Blocks(map, out int have);
            if (room == null || blocks == null || !R11CMath.WoodenKitchen(R11CCouncil.WoodWalls(room, map, 99).Count, have)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Construction, WorkTypeDefOf.Construction);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Cooking, VarietyThree.Work("Cooking"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Cooking);
            if (a == null || b == null) return false;
            ctx = new R11CContext { def = def, map = map, a = a, b = b, place = stove, other = blocks, word = blocks.label, count = have };
            return true;
        }
    }

    /// <summary>
    /// Stone walls in place of the wooden ones round a room (the game's own replacing: a blueprint of the colony's blocks over
    /// each wooden wall, for its builders), at most <see cref="max"/>: round the cooking fire's room (the council's question) or
    /// the walls the wet got into (the event's, <see cref="worn"/>: the most rotten first).
    /// </summary>
    public class DilemmaEffect_R11CStoneWalls : DilemmaEffect
    {
        public int max = R11CMath.WallsMax;
        public bool worn;

        public override bool ChanceEach => false;

        private static ThingDef BlocksFor(DilemmaContext ctx, out int have)
        {
            have = 0;
            var b = (ctx as DilemmaContextMore)?.other;
            if (b != null && ctx.map != null)
            {
                have = ctx.map.resourceCounter.GetCount(b);
                if (have > 0) return b;
            }
            return R11CCouncil.Blocks(ctx?.map, out have);
        }

        private List<Building> Walls(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return new List<Building>();
            List<Building> walls;
            if (worn) walls = R11CEvents.Rotten(map).Where(R11CCouncil.WoodWall).OfType<Building>().ToList();
            else walls = R11CCouncil.WoodWalls(((ctx as DilemmaContextMore)?.place ?? R11CCouncil.Stove(map))?.GetRoom(), map, 99);
            var blocks = BlocksFor(ctx, out int have);
            if (blocks == null) return new List<Building>();
            int can = Math.Min(max, have / Math.Max(1, ThingDefOf.Wall.costStuffCount));
            return walls.Where(w => w.Spawned && GenConstruct.CanPlaceBlueprintAt(ThingDefOf.Wall, w.Position, Rot4.North, map, false, null, null, blocks).Accepted)
                .Take(Math.Max(0, can)).ToList();
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Walls(ctx).Count == 0 ? "CC_R11C_NoStoneWalls".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            int n = Walls(ctx).Count;
            var blocks = BlocksFor(ctx, out _);
            if (n == 0 || blocks == null) return;
            sheet.Play("CC_R11C_Impact_StoneWalls".Translate(n.Named("N"), blocks.label.Named("BLOCKS"), (n * ThingDefOf.Wall.costStuffCount).Named("COST")).Resolve(),
                "CC_R11C_Impact_StoneWallsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var blocks = BlocksFor(ctx, out _);
                int n = 0;
                IntVec3 first = IntVec3.Invalid;
                foreach (var w in Walls(ctx))
                {
                    var at = w.Position;
                    if (GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, at, map, Rot4.North, Faction.OfPlayer, blocks) == null) continue;
                    n++;
                    if (!first.IsValid) first = at;
                }
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_StoneWallsMarked".Translate(n.Named("N"), blocks.label.Named("BLOCKS")).Resolve(),
                        new LookTargets(new TargetInfo(first, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: stone walls", e);
            }
        }
    }

    /// <summary>A stone floor (the game's tiles of the colony's blocks) marked over the bare floor of the cooking fire's room, at most R11CMath.FloorMax.</summary>
    public class DilemmaEffect_R11CStoneFloor : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static TerrainDef Floor(DilemmaContext ctx) => R11CCouncil.StoneFloor((ctx as DilemmaContextMore)?.other ?? R11CCouncil.Blocks(ctx?.map, out _), true);

        private static List<IntVec3> Cells(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var floor = Floor(ctx);
            if (map == null || floor == null) return new List<IntVec3>();
            var blocks = floor.costList[0].thingDef;
            int per = Math.Max(1, floor.costList[0].count);
            int can = Math.Min(R11CMath.FloorMax, map.resourceCounter.GetCount(blocks) / per);
            return R11CCouncil.BareFloor(((ctx as DilemmaContextMore)?.place ?? R11CCouncil.Stove(map))?.GetRoom(), map, floor, can);
        }

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && (Floor(ctx) == null || Cells(ctx).Count == 0) ? "CC_R11C_NoStoneFloor".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var floor = Floor(ctx);
            int n = Cells(ctx).Count;
            if (floor == null || n == 0) return;
            sheet.Play("CC_R11C_Impact_StoneFloor".Translate(n.Named("N"), floor.label.Named("FLOOR"), (n * floor.costList[0].count).Named("COST")).Resolve(),
                "CC_R11C_Impact_StoneFloorBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var floor = Floor(ctx);
            if (map == null || floor == null) return;
            try
            {
                var cells = Cells(ctx);
                int n = cells.Count(c => GenConstruct.PlaceBlueprintForBuild(floor, c, map, Rot4.North, Faction.OfPlayer, null) != null);
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_StoneFloorMarked".Translate(n.Named("N"), floor.label.Named("FLOOR")).Resolve(),
                        new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: a stone floor", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C3. The growers' winter
    // ===================================================================================================

    /// <summary>
    /// Winter, the colony's fields bare, its best grower idle. A is that grower; B the best crafter, who would teach A at the
    /// bench (the builders would rather have A's hands on the building).
    /// </summary>
    public class DilemmaWorker_R11CGrowersWinter : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.Growing);
            if (a == null || !R11CMath.GrowersIdle(GenLocalDate.Season(map) == Season.Winter, R11CCouncil.Fields(map).Count, R11CCouncil.Growing(map), VarietyThree.Level(a, SkillDefOf.Plants)))
                return false;
            var b = VarietyThree.Best(grown, SkillDefOf.Crafting, null, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Crafting);
            if (b == null) return false;
            ctx = new R11CContext { def = def, map = map, a = a, b = b };
            return true;
        }
    }

    // ===================================================================================================
    // R11C-C4. A gift for cool neighbours
    // ===================================================================================================

    /// <summary>
    /// A people at peace with the colony but cool to it (its goodwill between -40 and 20), with a town. A is the best talker, who
    /// would send them something; B the one who keeps the stores (the cook), who would rather keep it.
    /// </summary>
    public class DilemmaWorker_R11CCoolNeighbours : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var f = R11CCouncil.CoolPeople(map);
            if (f == null) return false;
            if (DilemmaEffect_Consume.RawFood(map) < R11CMath.CartFoodFrom && R11CCouncil.FinestPiece(map) == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Cooking, VarietyThree.Work("Cooking"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Cooking);
            if (a == null || b == null) return false;
            var piece = R11CCouncil.FinestPiece(map);
            ctx = new R11CContext { def = def, map = map, a = a, b = b, faction = f, place = piece, word = piece?.LabelNoCount ?? "" };
            return true;
        }

        /// <summary>The people's age for the lines ([theirTribal] and on), and [piece] when there is a fine piece to give.</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if ((ctx as DilemmaContextMore)?.place != null) tags.Add("piece");
        }
    }

    /// <summary>
    /// The finest piece in the colony's stores (a work of art, or anything excellent or better) given to the event's people:
    /// their courier comes for it (Couriers), and their regard rises by its worth. Can't be chosen once it is gone.
    /// </summary>
    public class DilemmaEffect_R11CGiftPiece : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Thing Piece(DilemmaContext ctx)
        {
            var t = (ctx as DilemmaContextMore)?.place;
            return t != null && t.Spawned && !t.Destroyed && t.Map == ctx.map ? t : R11CCouncil.FinestPiece(ctx?.map);
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Piece(ctx) == null ? "CC_R11C_NoPiece".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var t = Piece(ctx);
            if (t == null || ctx.faction == null) return;
            sheet.Goods(-1, t.def, t.stackCount);
            sheet.Goodwill(ctx.faction, R11CMath.PieceGoodwill(t.MarketValue * t.stackCount));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var t = Piece(ctx);
            if (map == null || t == null || ctx.faction == null) return;
            try
            {
                int gw = R11CMath.PieceGoodwill(t.MarketValue * t.stackCount);
                if (!Couriers.CollectThings(map, new List<Thing> { t }, ctx.faction, null)) t.Destroy();
                WorldSituationWorker.Goodwill(ctx.faction, gw, GoodwillWhy.ForEffects);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: the gift of a piece", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C5. The paths
    // ===================================================================================================

    /// <summary>
    /// The way from the colony's door to its fields is bare ground gone soft: rain on three of the last seven days, or mud, marsh
    /// or soft sand on it, and the colony has blocks or wood to lay a path. A is the best builder; B the best grower, who carries
    /// the harvest along it.
    /// </summary>
    public class DilemmaWorker_R11CPaths : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var cells = R11CCouncil.PathCells(map, R11CMath.PathMax, out int soft);
            R11CCouncil.Blocks(map, out int blocks);
            if (!R11CMath.PathWanted(cells.Count, R11CCouncil.WetDays(map, 7), soft, blocks, map.resourceCounter.GetCount(ThingDefOf.WoodLog))) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Construction, WorkTypeDefOf.Construction);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Plants);
            if (a == null || b == null) return false;
            ctx = new R11CContext { def = def, map = map, a = a, b = b, count = cells.Count, word = soft > 0 ? (cells.Select(c => c.GetTerrain(map)).FirstOrDefault(R11CCouncil.Soft)?.label ?? "") : "" };
            return true;
        }

        /// <summary>[soft] when the way crosses mud, marsh or soft sand.</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (!((ctx as R11CContext)?.word).NullOrEmpty()) tags.Add("soft");
        }
    }

    /// <summary>A path laid on the way from the colony's door to its fields: <see cref="stuff"/> "stone", the game's flagstone of the colony's blocks; "wood", its plank floor.</summary>
    public class DilemmaEffect_R11CPath : DilemmaEffect
    {
        public string stuff = "stone";

        public override bool ChanceEach => false;

        private TerrainDef Floor(Map map) => stuff == "wood" ? R11CCouncil.PlankFloor : R11CCouncil.StoneFloor(R11CCouncil.Blocks(map, out _), false);

        private List<IntVec3> Cells(Map map)
        {
            var floor = Floor(map);
            if (map == null || floor == null || floor.costList.NullOrEmpty()) return new List<IntVec3>();
            int per = Math.Max(1, floor.costList[0].count);
            int can = Math.Min(R11CMath.PathMax, map.resourceCounter.GetCount(floor.costList[0].thingDef) / per);
            return R11CCouncil.PathCells(map, can, out _).Where(c => GenConstruct.CanPlaceBlueprintAt(floor, c, Rot4.North, map, false, null, null, null).Accepted).ToList();
        }

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && Cells(ctx.map).Count < R11CMath.PathFrom / 2 ? ("CC_R11C_NoPath_" + stuff).Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var floor = Floor(ctx?.map);
            int n = ctx?.map == null ? 0 : Cells(ctx.map).Count;
            if (floor == null || n == 0) return;
            sheet.Play("CC_R11C_Impact_Path".Translate(n.Named("N"), floor.label.Named("FLOOR"), (n * floor.costList[0].count).Named("COST"), floor.costList[0].thingDef.label.Named("STUFF")).Resolve(),
                "CC_R11C_Impact_PathBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var floor = Floor(map);
            if (map == null || floor == null) return;
            try
            {
                var cells = Cells(map);
                int n = cells.Count(c => GenConstruct.PlaceBlueprintForBuild(floor, c, map, Rot4.North, Faction.OfPlayer, null) != null);
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_PathMarked".Translate(n.Named("N"), floor.label.Named("FLOOR")).Resolve(),
                        new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: a path", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C6. The rough stone
    // ===================================================================================================

    /// <summary>
    /// The rooms the colony lives in (bedrooms, the dining room, the hall) stand on rough natural stone, enough of it to speak
    /// of. A is the best builder, who would smooth it; B the best grower, who says the hands are wanted outside.
    /// </summary>
    public class DilemmaWorker_R11CRoughStone : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var floors = R11CCouncil.RoughFloors(map, R11CMath.SmoothFloorsMax);
            if (!R11CMath.RoughRooms(floors.Count)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Construction, WorkTypeDefOf.Construction);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Plants);
            if (a == null || b == null) return false;
            ctx = new R11CContext { def = def, map = map, a = a, b = b, count = floors.Count, word = floors[0].GetTerrain(map)?.label ?? "" };
            return true;
        }
    }

    /// <summary>The game's own smoothing marked: <see cref="what"/> "floors" (the rooms people live in), "walls" (rough rock round the dining room and the hall).</summary>
    public class DilemmaEffect_R11CSmooth : DilemmaEffect
    {
        public string what = "floors";

        public override bool ChanceEach => false;

        private List<IntVec3> Cells(Map map) =>
            what == "walls" ? R11CCouncil.RoughWalls(map, R11CMath.SmoothWallsMax) : R11CCouncil.RoughFloors(map, R11CMath.SmoothFloorsMax);

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Cells(ctx.map).Count == 0 ? ("CC_R11C_NoRough_" + what).Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            int n = ctx?.map == null ? 0 : Cells(ctx.map).Count;
            if (n > 0) sheet.Play(("CC_R11C_Impact_Smooth_" + what).Translate(n.Named("N")).Resolve(), "CC_R11C_Impact_SmoothBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var des = what == "walls" ? DesignationDefOf.SmoothWall : DesignationDefOf.SmoothFloor;
                var cells = Cells(map);
                foreach (var c in cells) map.designationManager.AddDesignation(new Designation(c, des));
                if (cells.Count > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, ("CC_R11C_SmoothMarked_" + what).Translate(cells.Count.Named("N")).Resolve(),
                        new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: smoothing", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C7. The butcher's block
    // ===================================================================================================

    /// <summary>
    /// The colony butchers in the room it cooks in (the game's food poisoning grows with a kitchen's dirt). A is the cook, who
    /// wants the butchering out; B the best hunter, who brings the carcasses in and says the table is where it is handy.
    /// </summary>
    public class DilemmaWorker_R11CButcherBlock : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var table = R11CCouncil.ButcherInKitchen(map);
            if (table == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Shooting, VarietyThree.Work("Hunting"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Shooting);
            if (a == null || b == null) return false;
            ctx = new R11CContext { def = def, map = map, a = a, b = b, place = table, word = table.LabelNoCount };
            return true;
        }
    }

    /// <summary>
    /// The butcher's table moved out of the kitchen with the game's own reinstalling (its bills go with it): to a work room
    /// without cooking, else the open ground just outside; a spot that can't be moved is marked to be taken down and a new one
    /// marked there instead. Can't be chosen with nowhere for it.
    /// </summary>
    public class DilemmaEffect_R11CButcherMove : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Building_WorkTable Table(DilemmaContext ctx)
        {
            var t = (ctx as DilemmaContextMore)?.place as Building_WorkTable;
            return t != null && t.Spawned && t.Map == ctx.map ? t : R11CCouncil.ButcherInKitchen(ctx?.map);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var t = Table(ctx);
            if (ctx?.map == null) return null;
            if (t == null) return "CC_R11C_ButcherMoved".Translate().Resolve();
            return R11CCouncil.ButcherPlace(ctx.map, t, out _).IsValid ? null : "CC_R11C_NoButcherPlace".Translate().Resolve();
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var t = Table(ctx);
            if (t == null || !R11CCouncil.ButcherPlace(ctx.map, t, out _).IsValid) return;
            sheet.Play((t.def.Minifiable || !R11CCouncil.MarkedAtOnce(t) ? "CC_R11C_Impact_ButcherMove" : "CC_R11C_Impact_ButcherSpot").Translate(t.LabelNoCount.Named("TABLE")).Resolve(),
                "CC_R11C_Impact_ButcherMoveBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var t = Table(ctx);
            if (map == null || t == null) return;
            try
            {
                var at = R11CCouncil.ButcherPlace(map, t, out var rot);
                if (!at.IsValid) return;
                if (t.def.Minifiable)
                {
                    // The game's own reinstalling, as its order does it: any earlier move of the table called off first; the table
                    // itself is carried, its orders with it.
                    InstallBlueprintUtility.CancelBlueprintsFor(t);
                    GenConstruct.PlaceBlueprintForReinstall(t, at, map, rot, Faction.OfPlayer);
                }
                else if (R11CCouncil.MarkedAtOnce(t))
                {
                    // A spot (no work to build, nothing it costs) is marked anew at once, as the game marks one, and the butcher's
                    // orders go with it; the old one is taken up (review of round 11: a new spot came without the orders).
                    var moved = R11CCouncil.MoveSpot(t, at, rot);
                    if (moved != null)
                        Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_ButcherSpotMoved".Translate(moved.LabelNoCount.Named("TABLE")).Resolve(),
                            new LookTargets(moved), MessageTypeDefOf.NeutralEvent);
                    return;
                }
                else if (GenConstruct.PlaceBlueprintForBuild(t.def, at, map, rot, Faction.OfPlayer, t.Stuff) != null && map.designationManager.DesignationOn(t, DesignationDefOf.Deconstruct) == null)
                    map.designationManager.AddDesignation(new Designation(t, DesignationDefOf.Deconstruct));
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_ButcherMoving".Translate(t.LabelNoCount.Named("TABLE")).Resolve(),
                    new LookTargets(new TargetInfo(at, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: the butcher's block moved", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C8. The spare arms
    // ===================================================================================================

    /// <summary>
    /// Weapons lie in the colony's stores that nobody carries (four or more). A is the colony's best fighter, who would drill the
    /// young with them; B the youngest grown-up. The neighbours (a people at peace, with a town) could use them.
    /// </summary>
    public class DilemmaWorker_R11CSpareArms : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var arms = R11CCouncil.SpareArms(map, 99);
            if (!R11CMath.SpareArms(arms.Count)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = grown.Where(p => def.roleA.Allows(p, null) && !p.WorkTagIsDisabled(WorkTags.Violent))
                .OrderByDescending(p => Math.Max(VarietyThree.Level(p, SkillDefOf.Shooting), VarietyThree.Level(p, SkillDefOf.Melee))).FirstOrDefault();
            var b = a == null ? null : grown.Where(p => p != a && !p.WorkTagIsDisabled(WorkTags.Violent)).OrderBy(Flavor.HumanAge).FirstOrDefault();
            if (a == null || b == null) return false;
            var f = R11CCouncil.Friendly(0);
            ctx = new R11CContext { def = def, map = map, a = a, b = b, faction = f, count = arms.Count, skill = R11CCouncil.CombatSkill(a) };
            return true;
        }
    }

    /// <summary>The spare arms (the least worth first, at most R11CMath.SpareGiftMax) given to the event's people: their courier comes for them, and their regard rises by their worth.</summary>
    public class DilemmaEffect_R11CArmsGift : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (ctx.faction == null || ctx.faction.HostileTo(Faction.OfPlayer)) return "CC_R11C_NoNeighbours".Translate().Resolve();
            return R11CCouncil.SpareArms(ctx.map, 1).Count == 0 ? "CC_R11C_NoArms".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null || ctx.faction == null) return;
            var arms = R11CCouncil.SpareArms(ctx.map, R11CMath.SpareGiftMax);
            if (arms.Count == 0) return;
            float worth = arms.Sum(t => t.MarketValue);
            sheet.Add(ImpactKind.Goods, -1, "CC_R11C_Impact_Arms".Translate(arms.Count.Named("N"), ((int)worth).Named("WORTH")).Resolve(), "CC_R11C_Impact_ArmsBrief".Translate().Resolve(), "arms");
            sheet.Goodwill(ctx.faction, R11CMath.ArmsGoodwill(worth));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || ctx.faction == null) return;
            try
            {
                var arms = R11CCouncil.SpareArms(map, R11CMath.SpareGiftMax);
                if (arms.Count == 0) return;
                float worth = arms.Sum(t => t.MarketValue);
                if (!Couriers.CollectThings(map, arms, ctx.faction, null))
                    foreach (var t in arms) t.Destroy();
                WorldSituationWorker.Goodwill(ctx.faction, R11CMath.ArmsGoodwill(worth), GoodwillWhy.ForEffects);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: the arms given", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C9. The herd in the crops
    // ===================================================================================================

    /// <summary>
    /// The colony's own grazers are in one of its fields with crops growing. A is the best grower; B the best with animals. X
    /// is the first of the herd seen in the field.
    /// </summary>
    public class DilemmaWorker_R11CHerdInCrops : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var field = R11CCouncil.HerdInField(map, out int grazers, out var first);
            if (field == null || !R11CMath.HerdInCrops(grazers, R11CCouncil.CropsIn(field, map))) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Plants, WorkTypeDefOf.Growing);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Animals, WorkTypeDefOf.Handling, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Animals);
            if (a == null || b == null) return false;
            var cell = field.Cells[field.Cells.Count / 2];
            ctx = new R11CContext { def = def, map = map, a = a, b = b, stranger = first, count = grazers, zone = field, x = cell.x, z = cell.z, thing = field.GetPlantDefToGrow() };
            return true;
        }
    }

    /// <summary>The game's fence marked round the field the herd got into (of wood where it can be), at most R11CMath.FenceMax: people step over it, the animals can't.</summary>
    public class DilemmaEffect_R11CFenceField : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Zone_Growing Field(DilemmaContext ctx)
        {
            var z = (ctx as DilemmaContextMore)?.zone as Zone_Growing;
            if (z != null && ctx.map?.zoneManager.AllZones.Contains(z) == true) return z;
            var anchor = (ctx as R11CContext)?.Anchor ?? IntVec3.Invalid;
            return anchor.IsValid && ctx?.map != null ? ctx.map.zoneManager.ZoneAt(anchor) as Zone_Growing : null;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (R11CCouncil.Fence == null || !Avail.CanBuild(R11CCouncil.Fence, ctx.map)) return "CC_R11C_NoFence".Translate().Resolve();
            return R11CCouncil.FenceRing(Field(ctx), ctx.map, 1).Count == 0 ? "CC_R11C_NoFenceRoom".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            var ring = R11CCouncil.FenceRing(Field(ctx), ctx.map, R11CMath.FenceMax);
            if (ring.Count == 0) return;
            bool gate = R11CCouncil.GateCell(Field(ctx), ctx.map, ring).IsValid;
            sheet.Play((gate ? "CC_R11C_Impact_FenceGate" : "CC_R11C_Impact_Fence").Translate(ring.Count.Named("N")).Resolve(), "CC_R11C_Impact_FenceBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var fence = R11CCouncil.Fence;
            if (map == null || fence == null) return;
            try
            {
                var field = Field(ctx);
                var cells = R11CCouncil.FenceRing(field, map, R11CMath.FenceMax);
                var stuff = R11CCouncil.FenceStuff(map);
                // A gate on the side toward the colony first, so the beasts in the field can be led out once the ring is closed.
                var gateAt = R11CCouncil.GateCell(field, map, cells);
                var gate = R11CCouncil.Gate(map);
                if (gateAt.IsValid && GenConstruct.PlaceBlueprintForBuild(gate, gateAt, map, Rot4.North, Faction.OfPlayer, R11CCouncil.GateStuff(gate)) != null) cells.Remove(gateAt);
                else gateAt = IntVec3.Invalid;
                int n = cells.Count(c => GenConstruct.PlaceBlueprintForBuild(fence, c, map, Rot4.North, Faction.OfPlayer, stuff) != null) + (gateAt.IsValid ? 1 : 0);
                if (n > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, (gateAt.IsValid ? "CC_R11C_FenceGateMarked" : "CC_R11C_FenceMarked").Translate(n.Named("N")).Resolve(),
                        new LookTargets(new TargetInfo(gateAt.IsValid ? gateAt : cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: the fence round the field", e);
            }
        }
    }

    // ===================================================================================================
    // R11C-C10. Sent for it
    // ===================================================================================================

    /// <summary>
    /// The colony is short of something it needs now (medicine with someone to tend, food for two days at most, steel or parts
    /// the building waits for), no trader is at the colony, and a people at peace has a town. A is the best talker, who would send
    /// a runner; B the one who needs it most (the doctor, the cook, the builder).
    /// </summary>
    public class DilemmaWorker_R11CSentFor : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            if (map.mapPawns.AllPawnsSpawned.Any(p => p.trader != null && p.Faction != null && !p.Faction.IsPlayer)) return false;
            string need = R11CCouncil.Need(map, out var thing);
            var f = R11CCouncil.Friendly(0);
            if (need == null || thing == null || f == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            var skill = need == R11CMath.NeedMedicine ? SkillDefOf.Medicine : need == R11CMath.NeedFood ? SkillDefOf.Cooking : SkillDefOf.Construction;
            var b = a == null ? null : VarietyThree.Best(grown, skill, null, a) ?? VarietyThree.Other(grown, a, skill);
            if (a == null || b == null) return false;
            int n = R11CMath.SendCount(need);
            ctx = new R11CContext { def = def, map = map, a = a, b = b, faction = f, thing = thing, count = n, word = need };
            return true;
        }

        /// <summary>The need for the lines: [need:medicine], [need:food], [need:steel], [need:components].</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            var w = (ctx as R11CContext)?.word;
            if (!w.NullOrEmpty()) tags.Add("need:" + w);
        }
    }

    /// <summary>
    /// What the colony is short of brought by a courier of the event's people (Couriers): <see cref="favour"/> false, paid for in
    /// silver at their runner's price (R11CMath.RunnerPrice), taken from the stores; true, asked as a favour, which costs their
    /// regard (R11CMath.FavourCost) and is only asked of a people who think well enough of the colony.
    /// </summary>
    public class DilemmaEffect_R11CSendFor : DilemmaEffect
    {
        public bool favour;

        public override bool ChanceEach => false;

        private static int Price(DilemmaContext ctx) => ctx?.thing == null ? 0 : R11CMath.RunnerPrice(ctx.thing.BaseMarketValue * Math.Max(1, ctx.count));

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null || ctx.thing == null) return null;
            if (ctx.faction == null || ctx.faction.HostileTo(Faction.OfPlayer)) return "CC_R11C_NoNeighbours".Translate().Resolve();
            if (favour) return ctx.faction.PlayerGoodwill < R11CMath.FavourFrom ? "CC_R11C_NoFavour".Translate(ctx.faction.Named("FACTION")).Resolve() : null;
            int price = Price(ctx);
            // The silver in the stores no answer given already promised, as the courier who takes it reads it (Couriers.TakeFromStoresFor;
            // the review of casting, second part).
            return VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < price ? "CC_Dilemma_NotEnough".Translate(price, ThingDefOf.Silver.label).ToString() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.thing == null || ctx.count <= 0) return;
            sheet.Goods(1, ctx.thing, ctx.count);
            if (favour) sheet.Goodwill(ctx.faction, -R11CMath.FavourCost);
            else sheet.Silver(-Price(ctx));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || ctx.thing == null || ctx.count <= 0 || ctx.faction == null) return;
            try
            {
                var near = R11CCouncil.Middle(map);
                if (favour) WorldSituationWorker.Goodwill(ctx.faction, -R11CMath.FavourCost, GoodwillWhy.ForEffects);
                else
                {
                    int price = Price(ctx);
                    if (!Couriers.TakeFromStoresFor(ctx, ThingDefOf.Silver, price) && !VarietyUtil.TakeFromStores(map, ThingDefOf.Silver, price)) return;
                }
                Couriers.Hand(ctx.thing, ctx.count, map, near, ctx.faction);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, ("CC_R11C_SentFor_" + (favour ? "favour" : "paid")).Translate(ctx.faction.Named("FACTION"),
                    Couriers.Counted(ctx.count, ctx.thing.label, ctx.thing).Named("WHAT")).Resolve(), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 council: sent for it", e);
            }
        }
    }
}
