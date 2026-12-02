using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 11, the people (docs/content-round-11-people.md; the player's word of 2 December 2026, "do another large
    // content expansion & review & improvement"). Four personal stories' workers, four wishes' workers, and the few effects the
    // round's callers and ambitions need that no answer had (the land's own stone blocks, a new field laid out, a student taken
    // on, a piece of art set on the bench). Each pays off in the game itself (a bed of the kitchen's own, an animal that goes
    // with its hunter, a seat outside, a prisoner who joins, a path laid, a friend made, food brought in, a carving given),
    // with a small, short mood at most. What a story or a wish needs to remember it keeps in the fields they already save (a
    // story's key, tag, name and other; a wish's subjectKey, subjectLabel, baseline and targetValue). Nobody is hurt; nothing
    // reads kin. The rules without game types are in Round11PeopleMath.cs.

    /// <summary>Helpers the round's stories, wishes and effects share.</summary>
    public static class R11PLives
    {
        private static WorkTypeDef warden, hunting;

        public static WorkTypeDef Warden => warden ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Warden");

        public static WorkTypeDef Hunting => hunting ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Hunting");

        public static bool EndlessSummer(Map map) => map != null && GenLocalDate.Season(map) == Season.PermanentSummer;

        public static bool SpringNow(Map map) => map != null && GenLocalDate.Season(map) == Season.Spring;

        public static bool SummerNow(Map map) => map != null && GenLocalDate.Season(map) == Season.Summer;

        /// <summary>Things grow outside now: warm enough and not too hot (the game's own growing temperatures, near enough).</summary>
        public static bool GrowingNow(Map map)
        {
            if (map == null) return false;
            float t = map.mapTemperature.OutdoorTemp;
            return t >= 8f && t <= 40f;
        }

        /// <summary>Quiet Wonders' dust where ground is turned or something is set down; the game's own puff when it shows nothing.</summary>
        public static void Dust(Map map, IntVec3 c)
        {
            try
            {
                if (map == null || !c.IsValid || !c.InBounds(map) || map != Find.CurrentMap) return;
                int shown = QuietWondersFx.Scatter(map, QWPMath.BuildDust, c.ToVector3Shifted(), QWPMath.StoneDust, 0.8f);
                if (shown == 0) FleckMaker.ThrowDustPuffThick(c.ToVector3Shifted(), map, 1.1f, new Color(0.62f, 0.5f, 0.38f));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: dust", e);
            }
        }

        // ---------------- Fields and crops ----------------

        public static Zone_Growing ZoneById(Map map, int id) => map?.zoneManager?.AllZones.OfType<Zone_Growing>().FirstOrDefault(z => z.ID == id);

        private static bool Researched(ThingDef d) => d.plant?.sowResearchPrerequisites == null || d.plant.sowResearchPrerequisites.All(r => r == null || r.IsFinished);

        private static bool Sown(ThingDef d) => d?.plant != null && d.plant.sowTags != null && d.plant.sowTags.Contains("Ground") && d.plant.harvestedThingDef != null;

        private static bool Vegetable(ThingDef h) => h?.ingestible != null && (h.ingestible.foodType & FoodTypeFlags.VegetableOrFruit) != 0;

        /// <summary>
        /// The game's own rule for what a growing zone here may be set to (Command_SetPlantToGrow.IsPlantAvailable: its research,
        /// a crop sown only where it grows wild, one only for the dark), and none that needs poisoned ground, dies in the light
        /// or grows only in caves: a bed or a field of one of those would never be sown (the second review of the lives).
        /// </summary>
        private static bool Sowable(ThingDef d, Map map)
        {
            try
            {
                return R11PMath.CropAllowed(Command_SetPlantToGrow.IsPlantAvailable(d, map), d.plant.RequiresPollution, d.plant.diesToLight, d.plant.cavePlant);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// The crop for a new bed or field: a food crop sown in the ground that the colony may sow now (its research done, the
        /// grower skilled enough), of the game's or any mod's, by R11PMath.GardenCropScore (a vegetable first, one not grown
        /// yet first, the quicker the better), when <paramref name="kitchen"/>; else the food crop the colony grows most.
        /// </summary>
        public static ThingDef Crop(Map map, Pawn grower, bool kitchen)
        {
            if (map == null) return null;
            var grown = map.zoneManager.AllZones.OfType<Zone_Growing>().Select(z => z.GetPlantDefToGrow()).Where(d => d != null).ToList();
            int skill = ArcUtil.Level(grower, SkillDefOf.Plants);
            ThingDef best = null;
            float bestScore = -1f;
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!Sown(d) || !Researched(d) || d.plant.sowMinSkill > Math.Max(skill, 0) && grower != null || !Sowable(d, map)) continue;
                var h = d.plant.harvestedThingDef;
                bool food = h.IsNutritionGivingIngestible && h.ingestible != null && h.ingestible.HumanEdible;
                float score = kitchen
                    ? R11PMath.GardenCropScore(food, h.IsDrug || h.IsMedicine, d.plant.IsTree, Vegetable(h), grown.Contains(d), d.plant.growDays)
                    : (food && !h.IsDrug && !d.plant.IsTree ? grown.Count(g => g == d) * 10f + 5f - d.plant.growDays * 0.1f : -1f);
                if (score <= bestScore) continue;
                bestScore = score;
                best = d;
            }
            return best;
        }

        private static bool GoodGround(Map map, ThingDef plant, IntVec3 c)
        {
            if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || map.zoneManager.ZoneAt(c) != null) return false;
            var terrain = c.GetTerrain(map);
            if (terrain == null || terrain.fertility < R11PMath.GardenFertility || !terrain.natural) return false;
            foreach (var t in c.GetThingList(map))
                if (t.def.category == ThingCategory.Building || t is Blueprint || t is Frame) return false;
            try
            {
                if (!plant.CanEverPlantAt(c, map)) return false;
            }
            catch
            {
                return false;
            }
            return map.reachability.CanReachColony(c);
        }

        /// <summary>So many cells of good ground for the plant, growing out from <paramref name="seed"/> over open ground, within reach of it.</summary>
        public static List<IntVec3> Bed(Map map, ThingDef plant, IntVec3 seed, int count, float reach)
        {
            var picked = new List<IntVec3>();
            if (map == null || plant == null || !seed.IsValid || !seed.InBounds(map)) return picked;
            var seen = new HashSet<IntVec3> { seed };
            var queue = new Queue<IntVec3>();
            queue.Enqueue(seed);
            if (GoodGround(map, plant, seed)) picked.Add(seed);
            int looked = 0;
            while (queue.Count > 0 && picked.Count < count && looked++ < 3000)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = c + GenAdj.CardinalDirections[i];
                    if (!seen.Add(n) || !n.InBounds(map) || n.DistanceTo(seed) > reach) continue;
                    if (GoodGround(map, plant, n))
                    {
                        picked.Add(n);
                        if (picked.Count >= count) break;
                    }
                    if (n.Walkable(map) && n.GetEdifice(map) == null) queue.Enqueue(n);
                }
            }
            return picked;
        }

        /// <summary>
        /// Where the kitchen is: the colony's cooking bench (a stove, a campfire, a mod's), the one nearest the middle; the cell
        /// outside its room's door, or beside it when it stands in the open.
        /// </summary>
        public static IntVec3 KitchenDoor(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            var center = TemplatePlanner.ColonyCenter(map);
            var stove = map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>()
                .Where(b => b.Spawned && Avail.IsWorkstationFor(b.def, SkillDefOf.Cooking)).OrderBy(b => b.Position.DistanceToSquared(center)).FirstOrDefault();
            if (stove == null) return IntVec3.Invalid;
            var room = stove.GetRoom();
            if (room == null || room.PsychologicallyOutdoors) return stove.InteractionCell.IsValid ? stove.InteractionCell : stove.Position;
            // The kitchen's own door to the outside first; a kitchen deep in the house: the colony's door to the outside nearest it.
            var doors = room.ContainedAndAdjacentThings.OfType<Building_Door>().OrderBy(d => d.Position.DistanceToSquared(stove.Position))
                .Concat(map.listerBuildings.allBuildingsColonist.OfType<Building_Door>().Where(d => d.Spawned).OrderBy(d => d.Position.DistanceToSquared(stove.Position)).Take(12));
            foreach (var door in doors)
                foreach (var n in GenAdj.CellsAdjacentCardinal(door))
                {
                    if (!n.InBounds(map) || n.Roofed(map) || !n.Walkable(map)) continue;
                    var r = n.GetRoom(map);
                    if (r != null && r != room && r.PsychologicallyOutdoors) return n;
                }
            return IntVec3.Invalid;
        }

        /// <summary>A new growing zone of these cells sowing the plant (Building/Chains.cs, the planning helper's own), the dust where it's laid out.</summary>
        public static Zone_Growing LayOut(Map map, ThingDef plant, List<IntVec3> cells)
        {
            var zone = Sowing.MakeZone(map, plant, cells);
            if (zone != null && zone.Cells.Count > 0) Dust(map, zone.Cells[zone.Cells.Count / 2]);
            return zone;
        }

        // ---------------- Seats ----------------

        private static bool Sittable(ThingDef d) => d?.building != null && d.building.isSittable && d.category == ThingCategory.Building && d.designationCategory != null;

        /// <summary>The seat for outside: something to sit on the colony can build now, a bench first (R11PMath.SeatScore).</summary>
        public static ThingDef Seat(Map map)
        {
            ThingDef best = null;
            float bestScore = -1f;
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!Sittable(d) || R11PMath.OddSeat(d.defName, d.label)) continue;
                float s = R11PMath.SeatScore(true, Avail.CanBuild(d, map), d.size.x, d.size.z, R11PMath.BenchName(d.defName, d.label), d.BaseMarketValue);
                if (s <= bestScore) continue;
                bestScore = s;
                best = d;
            }
            return best;
        }

        /// <summary>Something to sit on out in the open near the middle of the colony (built or being built).</summary>
        public static bool SeatOutside(Map map)
        {
            if (map == null) return false;
            var center = TemplatePlanner.ColonyCenter(map);
            // One built, one planned, or one going up (a frame): a second builder doesn't start another meanwhile.
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
                         .Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame)))
            {
                var d = t is Blueprint || t is Frame ? t.def.entityDefToBuild as ThingDef : t.def;
                if (!Sittable(d) || !t.Position.InHorDistOf(center, R11PMath.SeatNear)) continue;
                var room = t.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) return true;
            }
            return false;
        }

        /// <summary>A cell for the seat in the open near where people stand about outside, where the game would let it stand.</summary>
        public static IntVec3 SeatCell(Map map, Pawn near, ThingDef seat, ThingDef stuff)
        {
            if (map == null || seat == null) return IntVec3.Invalid;
            var open = PlaySpots.OpenCell(map, near);
            if (!open.IsValid) return IntVec3.Invalid;
            foreach (var c in GenRadial.RadialCellsAround(open, 6f, true))
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.Roofed(map) || c.GetZone(map) != null || c.GetEdifice(map) != null || c.Fogged(map)) continue;
                var room = c.GetRoom(map);
                if (room != null && !room.PsychologicallyOutdoors) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(seat, c, Rot4.South, map, false, null, null, stuff).Accepted) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        // ---------------- Stone ----------------

        /// <summary>The blocks of the land's own stone: its first rock with blocks made from its chunks (a mod's rocks too), else granite's.</summary>
        public static ThingDef LandBlocks(Map map)
        {
            try
            {
                if (map != null)
                    foreach (var rock in Find.World.NaturalRockTypesIn(map.Tile))
                    {
                        var chunk = rock?.building?.mineableThing;
                        var made = chunk?.butcherProducts?.FirstOrDefault(p => p?.thingDef != null && p.thingDef.IsStuff && p.thingDef.stuffProps?.categories != null
                                                                                  && p.thingDef.stuffProps.categories.Contains(StuffCategoryDefOf.Stony))?.thingDef;
                        made ??= DefDatabase<ThingDef>.GetNamedSilentFail(R11PMath.BlocksName(rock?.defName));
                        if (made != null) return made;
                    }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: the land's stone", e);
            }
            return DefDatabase<ThingDef>.GetNamedSilentFail("BlocksGranite");
        }

        // ---------------- Animals ----------------

        public static TrainableDef Release => YearFour.Trainable("Release");

        public static TrainableDef Obedience => YearFour.Trainable("Obedience");

        public static bool Knows(Pawn a, TrainableDef td) => a?.training != null && td != null && a.training.HasLearned(td);

        public static bool BondedToOther(Pawn a, Pawn p) =>
            a?.relations != null && a.relations.DirectRelations.Any(r => r.def == PawnRelationDefOf.Bond && r.otherPawn != null && r.otherPawn != p && !r.otherPawn.Dead);
    }

    // =====================================================================================================
    // Personal stories
    // =====================================================================================================

    /// <summary>
    /// The kitchen garden (Rimfolk_R11P_Arc_KitchenGarden): in spring (or any time on land where it is always summer), while
    /// things grow outside, a grower of the colony's and a cook they think well of. They talk over what the kitchen needs; a
    /// bed of a dozen cells is laid out just outside the kitchen's door (a growing zone of the colony's own, sowing a food
    /// crop the colony may sow, a vegetable it doesn't grow yet first); the colony's growers sow it; once it is ripe or brought
    /// in, the first of it goes to the cook. The bed stays. The key keeps the zone and the crop.
    /// </summary>
    public class R11PArcWorker_Garden : ArcWorker
    {
        private static Zone_Growing Zone(Arc arc, out ThingDef crop)
        {
            crop = null;
            if (!R11PMath.ReadGardenKey(arc?.key, out int id, out string plant)) return null;
            crop = DefDatabase<ThingDef>.GetNamedSilentFail(plant);
            return crop == null ? null : R11PLives.ZoneById(arc.pawn?.MapHeld, id);
        }

        private static void Count(Zone_Growing zone, ThingDef crop, out int plants, out int ripe, out float growth)
        {
            plants = ripe = 0;
            growth = 0f;
            var map = zone?.Map;
            if (map == null || crop == null) return;
            foreach (var c in zone.Cells)
            {
                if (!(c.GetPlant(map) is Plant p) || p.def != crop) continue;
                plants++;
                growth += p.Growth;
                if (p.HarvestableNow) ripe++;
            }
            if (plants > 0) growth /= plants;
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, WorkTypeDefOf.Growing)) return null;
            if (!R11PMath.GardenSeason(R11PLives.SpringNow(map), R11PLives.EndlessSummer(map), R11PLives.GrowingNow(map))) return null;
            var plants = ArcUtil.Skill(p, SkillDefOf.Plants);
            if (plants == null || plants.TotallyDisabled || !R11PMath.GardenGrower(plants.Level, People.Passionate(plants))) return null;
            var cook = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && R9PLives.Does(o, R9PLives.Cooking)
                                       && R11PMath.GardenPair(ArcUtil.Level(o, SkillDefOf.Cooking), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p)))
                .OrderByDescending(o => ArcUtil.Opinion(p, o)).FirstOrDefault();
            if (cook == null) return null;
            var door = R11PLives.KitchenDoor(map);
            var crop = R11PLives.Crop(map, p, true);
            if (!door.IsValid || crop == null || R11PLives.Bed(map, crop, door, R11PMath.GardenMinCells, R11PMath.GardenReach).Count < R11PMath.GardenMinCells) return null;
            return new ArcCandidate { other = cook, skill = SkillDefOf.Plants, weight = People.Passionate(plants) ? 1.3f : 1f };
        }

        /// <summary>After the talk: the bed laid out by the kitchen. After it's sown: nothing more to set.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 0) return;
            try
            {
                var map = arc.pawn?.MapHeld;
                var door = R11PLives.KitchenDoor(map);
                var crop = R11PLives.Crop(map, arc.pawn, true);
                var cells = R11PLives.Bed(map, crop, door, R11PMath.GardenCells, R11PMath.GardenReach);
                if (cells.Count < R11PMath.GardenMinCells) return;
                var zone = R11PLives.LayOut(map, crop, cells);
                if (zone == null) return;
                arc.key = R11PMath.GardenKey(zone.ID, crop.defName);
                arc.name = crop.plant.harvestedThingDef?.label ?? crop.label;
                // apart: news of the bed laid out by one for the other; the talk it followed was the game's own, face to face.
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11P_GardenLaidOut".Translate(arc.pawn.Named("PAWN"), arc.other.Named("OTHER"), arc.name.Named("CROP")).Resolve(),
                    new LookTargets(new TargetInfo(zone.Cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: the kitchen garden", e);
            }
        }

        /// <summary>Stage 1: half the bed sown. Stage 2: a third of it ripe, or brought in once nearly grown.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var zone = Zone(arc, out var crop);
            if (zone == null) return false;
            Count(zone, crop, out int plants, out int ripe, out float growth);
            int cells = zone.Cells.Count;
            if (arc.stage == 1) return R11PMath.GardenSown(plants, cells);
            if (arc.stage != 2) return false;
            if (growth >= R11PMath.GardenNearlyGrown) arc.tag = "nearly";
            if (R11PMath.GardenRipe(ripe, cells) || R11PMath.GardenBroughtIn(arc.tag == "nearly", plants, cells))
            {
                R11PLives.Dust(zone.Map, zone.Cells[cells / 2]);
                return true;
            }
            return false;
        }

        /// <summary>The bed gone (taken up, or never laid out for want of ground).</summary>
        public override string Broken(Arc arc) => arc.stage >= 1 && arc.stage < arc.def.LastStage && Zone(arc, out _) == null ? "gone" : null;
    }

    /// <summary>
    /// A hound for the hunt (Rimfolk_R11P_Arc_Hound): a hunter of the colony's and one of its animals that could learn to go
    /// when it is sent (the game's Release; a dog, a wolf, a mod's beast) and is no one else's. The hunter takes it as their
    /// own: its master, its training set for obedience and to go when sent, and to follow them out to the fields and the hunt
    /// (the game's own settings; the colony's handlers train it). It learns to come, then to go; two hunts with it at heel,
    /// and it is the hunter's for good, sometimes bonded.
    /// </summary>
    public class R11PArcWorker_Hound : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || p.WorkTagIsDisabled(WorkTags.Violent)) return null;
            if (!R11PMath.HoundHunter(ArcUtil.Level(p, SkillDefOf.Shooting), R9PLives.Does(p, R11PLives.Hunting ?? WorkTypeDefOf.Hunting))) return null;
            var release = R11PLives.Release;
            if (release == null) return null;
            var animal = map.mapPawns.SpawnedColonyAnimals
                .Where(a => a.RaceProps.Animal && !a.Dead && a.training != null && !PokeWorldLink.IsPokemon(a)
                            && R11PMath.HoundAnimal(a.Faction == Faction.OfPlayer, a.playerSettings?.Master != null && a.playerSettings.Master != p, R11PLives.BondedToOther(a, p),
                                YearFour.CanLearn(a, release), R11PLives.Knows(a, release))
                            // The game's own rule for a master (its handling skill at least the animal's, handling work not
                            // ruled out): a master the animal doesn't respect never has it follow them out.
                            && TrainableUtility.CanBeMaster(p, a))
                .OrderByDescending(a => a.playerSettings?.Master == p ? 2f : 0f).ThenByDescending(a => a.RaceProps.baseBodySize).FirstOrDefault();
            return animal == null ? null : new ArcCandidate { other = animal, skill = SkillDefOf.Animals, weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Shooting)) ? 1.2f : 1f };
        }

        /// <summary>Stage 0: it comes when called (obedience). Stage 1: it goes when sent (Release).</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var a = arc.other;
            if (a == null || a.Dead) return false;
            if (arc.stage == 0) return R11PLives.Knows(a, R11PLives.Obedience) || R11PLives.Knows(a, R11PLives.Release);
            return arc.stage == 1 && R11PLives.Knows(a, R11PLives.Release);
        }

        /// <summary>Someone else made its master meanwhile.</summary>
        public override string Broken(Arc arc) =>
            arc.stage < arc.def.LastStage && arc.other?.playerSettings?.Master != null && arc.other.playerSettings.Master != arc.pawn ? "gone" : null;
    }

    /// <summary>
    /// The hunter takes the animal as their own (A, the story's PET): its master when it has none, its training set for
    /// obedience and to go when sent (the game's own, its steps before it too), and to follow them on their work in the
    /// fields and the hunt. The colony's handlers do the training.
    /// </summary>
    public class R11PEffect_Hound : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var pet = ctx?.pet;
            if (pet == null || ctx.a == null || !YearFour.CanLearn(pet, R11PLives.Release)) return;
            sheet.Play("CC_R11P_Impact_Hound".Translate(ctx.a.LabelShort, pet.LabelShort).Resolve(), "CC_R11P_Impact_HoundBrief".Translate(pet.LabelShort).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var pet = ctx?.pet;
            var p = ctx?.a;
            if (pet?.training == null || pet.Dead || p == null) return;
            try
            {
                if (pet.playerSettings != null && pet.playerSettings.Master == null && p.Faction == pet.Faction && TrainableUtility.CanBeMaster(p, pet)) pet.playerSettings.Master = p;
                if (R11PLives.Obedience is TrainableDef ob && YearFour.CanLearn(pet, ob)) pet.training.SetWantedRecursive(ob, true);
                if (R11PLives.Release is TrainableDef rel && YearFour.CanLearn(pet, rel)) pet.training.SetWantedRecursive(rel, true);
                if (pet.playerSettings != null && pet.playerSettings.Master == p) pet.playerSettings.followFieldwork = true;
                Tell.Message(NewsKind.Land, Importance.Notable, ctx.map, "CC_R11P_HoundTaken".Translate(p.Named("PAWN"), pet.Named("PET")).Resolve(), new LookTargets(pet),
                    MessageTypeDefOf.NeutralEvent);
                R9PLives.Sparkle(pet, 3);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a hound taken in hand", e);
            }
        }
    }

    /// <summary>
    /// A seat outside (Rimfolk_R11P_Arc_Seat): in summer (or on land where it is always summer), a builder of the colony's,
    /// here a while, and someone they like, with nothing to sit on outside near the middle of the colony. They talk it over;
    /// a seat is marked out in the open where people stand about (something to sit on the colony can build now, a bench
    /// first: the game's, Alpha Props' park benches, Vanilla Furniture's), for the colony's own builders; once it stands,
    /// an evening sat out together. The seat stays. The key keeps the seat and its cell.
    /// </summary>
    public class R11PArcWorker_Seat : ArcWorker
    {
        private static bool Read(Arc arc, out ThingDef seat, out IntVec3 cell)
        {
            seat = null;
            cell = IntVec3.Invalid;
            var parts = (arc?.key ?? "").Split('|');
            if (parts.Length != 3 || !int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int z)) return false;
            seat = DefDatabase<ThingDef>.GetNamedSilentFail(parts[0]);
            cell = new IntVec3(x, 0, z);
            return seat != null;
        }

        private static Thing At(Arc arc, bool built)
        {
            var map = arc.pawn?.MapHeld;
            if (map == null || !Read(arc, out var seat, out var cell) || !cell.InBounds(map)) return null;
            foreach (var t in cell.GetThingList(map))
            {
                if (t.def == seat && t.Faction == Faction.OfPlayer) return t;
                if (!built && (t is Blueprint || t is Frame) && t.def.entityDefToBuild == seat) return t;
            }
            return null;
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, WorkTypeDefOf.Construction)) return null;
            if (!R11PMath.SeatSeason(R11PLives.SummerNow(map), R11PLives.EndlessSummer(map)) || !R11PMath.SeatBuilder(ArcUtil.Level(p, SkillDefOf.Construction), ArcUtil.DaysHere(p))) return null;
            if (R11PLives.SeatOutside(map)) return null;
            var seat = R11PLives.Seat(map);
            if (seat == null || !R11PLives.SeatCell(map, p, seat, Round3Map.Stuff(map, seat)).IsValid) return null;
            var other = R9PLives.FondestOf(p, home, 5);
            return other == null ? null : new ArcCandidate { other = other, skill = SkillDefOf.Construction, name = seat.label, weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Construction)) ? 1.2f : 0.9f };
        }

        /// <summary>After the talk: the seat marked out in the open, for the colony's own builders.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 0) return;
            try
            {
                var map = arc.pawn?.MapHeld;
                var seat = R11PLives.Seat(map);
                var stuff = Round3Map.Stuff(map, seat);
                var c = R11PLives.SeatCell(map, arc.pawn, seat, stuff);
                if (!c.IsValid) return;
                GenConstruct.PlaceBlueprintForBuild(seat, c, map, Rot4.South, Faction.OfPlayer, stuff);
                arc.key = seat.defName + "|" + c.x + "|" + c.z;
                arc.name = seat.label;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11P_SeatMarked".Translate(arc.pawn.Named("PAWN"), seat.label.Named("SEAT")).Resolve(),
                    new LookTargets(new TargetInfo(c, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a seat outside", e);
            }
        }

        /// <summary>Stage 1: the seat stands.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage != 1) return false;
            var t = At(arc, true);
            if (t == null) return false;
            R9PLives.SetDown(t);
            return true;
        }

        /// <summary>The plan for it taken away before it was built.</summary>
        public override string Broken(Arc arc) => arc.stage == 1 && At(arc, false) == null ? "gone" : null;
    }

    /// <summary>
    /// Talked round (Rimfolk_R11P_Arc_TalkedRound): a warden of the colony's who talks well, and a prisoner the colony means to
    /// win over (the game's own recruiting, or wearing down resistance, set for them). The first visits (the game's own warden's
    /// chats) find what to say to them, and take a share of their resistance off; once they join, the two are friends and the
    /// newcomer thinks well of the one who talked them round. The key keeps the prisoner (by number), the name their name; the
    /// story's other is the newcomer once they join.
    /// </summary>
    public class R11PArcWorker_TalkedRound : ArcWorker
    {
        private static PrisonerInteractionModeDef reduce;

        private static readonly AccessTools.FieldRef<PlayLogEntry_Interaction, InteractionDef> ChatDef = AccessTools.FieldRefAccess<PlayLogEntry_Interaction, InteractionDef>("intDef");

        private static int NewestLogId()
        {
            int max = -1;
            var entries = Find.PlayLog?.AllEntries;
            if (entries != null)
                foreach (var e in entries)
                    if (e != null && e.LogID > max) max = e.LogID;
            return max;
        }

        /// <summary>
        /// The warden's own visits to this prisoner since the story began: the game's warden's chats between the two in the play
        /// log, counted as they come (the record of chats is the warden's with anyone, so a second prisoner's visits counted for
        /// this one). A log with none of theirs falls back on that record grown by as many while this prisoner's last visitor was
        /// the warden. The tag keeps the count, the last entry read and the record when it began.
        /// </summary>
        private static bool Visited(Arc arc, Pawn x)
        {
            R11PMath.ReadChats(arc.tag, out int chats, out int seen, out float baseRecord);
            int now = Find.TickManager.TicksGame;
            int max = seen;
            var entries = Find.PlayLog?.AllEntries;
            if (entries != null)
                foreach (var e in entries)
                {
                    if (e == null || e.LogID <= seen) continue;
                    if (e.LogID > max) max = e.LogID;
                    if (now - e.Age < arc.startedTick || !(e is PlayLogEntry_Interaction pi) || !pi.Concerns(x) || !pi.Concerns(arc.pawn)) continue;
                    InteractionDef def;
                    try
                    {
                        def = ChatDef(pi);
                    }
                    catch
                    {
                        continue;
                    }
                    if (R11PMath.WardenChat(def?.defName)) chats++;
                }
            arc.tag = R11PMath.ChatsKey(chats, max, baseRecord);
            if (R11PMath.TalkedEnough(chats)) return true;
            float record = arc.pawn.records?.GetValue(RecordDefOf.PrisonersChatted) ?? 0f;
            string last = x.guest?.lastRecruiterName;
            return chats == 0 && !last.NullOrEmpty() && (last == arc.pawn.LabelShort || last == arc.pawn.Name?.ToStringShort) && R11PMath.TalkedEnough((int)(record - baseRecord));
        }

        private static PrisonerInteractionModeDef Reduce => reduce ??= DefDatabase<PrisonerInteractionModeDef>.GetNamedSilentFail("ReduceResistance");

        private static bool Winning(Pawn x) =>
            x?.guest != null && !x.Dead && x.IsPrisonerOfColony && x.RaceProps.Humanlike && x.guest.Recruitable
            && (x.guest.IsInteractionEnabled(PrisonerInteractionModeDefOf.AttemptRecruit) || (Reduce != null && x.guest.IsInteractionEnabled(Reduce)));

        /// <summary>One of the colony's own free people now: never a slave, who was not won over.</summary>
        private static bool Joined(Pawn x) => x != null && x.Faction == Faction.OfPlayer && !x.IsPrisoner && !x.IsSlave;

        private static Pawn Prisoner(Arc arc)
        {
            var map = arc?.pawn?.MapHeld;
            if (map == null || !int.TryParse(arc.key ?? "", out int id)) return null;
            return map.mapPawns.AllPawns.FirstOrDefault(x => x.thingIDNumber == id);
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || R11PLives.Warden == null) return null;
            var social = ArcUtil.Skill(p, SkillDefOf.Social);
            if (social == null || social.TotallyDisabled || !R11PMath.Talker(social.Level, People.Passionate(social), R9PLives.Does(p, R11PLives.Warden))) return null;
            var x = map.mapPawns.PrisonersOfColonySpawned.Where(Winning).OrderByDescending(o => o.guest.resistance).FirstOrDefault();
            if (x == null || x.guest.resistance <= 0f) return null;
            return new ArcCandidate
            {
                key = x.thingIDNumber.ToString(), name = x.LabelShort, skill = SkillDefOf.Social, weight = People.Passionate(social) ? 1.2f : 0.9f,
                tag = R11PMath.ChatsKey(0, NewestLogId(), p.records?.GetValue(RecordDefOf.PrisonersChatted) ?? 0f)
            };
        }

        /// <summary>After the first visits: a share of their resistance off. Once they've joined: the newcomer is the story's other.</summary>
        public override void Settle(Arc arc)
        {
            var x = Prisoner(arc);
            if (x == null) return;
            try
            {
                if (arc.stage == 0 && x.guest != null && x.IsPrisonerOfColony)
                {
                    x.guest.resistance = R11PMath.ResistanceAfter(x.guest.resistance);
                    Tell.Message(NewsKind.People, Importance.Notable, x.MapHeld, "CC_R11P_ResistanceDown".Translate(arc.pawn.Named("PAWN"), x.Named("PRISONER")).Resolve(),
                        x.Spawned ? new LookTargets(x) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
                }
                else if (arc.stage == 1 && Joined(x))
                {
                    arc.other = x;
                    arc.otherName = x.LabelShort;
                    R9PLives.Sparkle(x, 3);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: talked round", e);
            }
        }

        /// <summary>Stage 0: the warden's own two visits to them. Stage 1: they've joined the colony.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var x = Prisoner(arc);
            if (x == null || x.Dead) return false;
            if (arc.stage == 0) return x.IsPrisonerOfColony && Visited(arc, x);
            return arc.stage == 1 && Joined(x);
        }

        /// <summary>Dead, gone from the cells (released, escaped, sold) or no longer to be won over.</summary>
        public override string Broken(Arc arc)
        {
            if (arc.stage >= 2) return null;
            var x = Prisoner(arc);
            if (x == null) return "released";
            if (x.Dead) return "dead";
            if (Joined(x)) return null;
            if (x.IsSlave) return "gone";
            if (!x.IsPrisonerOfColony) return x.Spawned ? "released" : "escaped";
            return Winning(x) ? null : "gone";
        }
    }

    // =====================================================================================================
    // Wishes
    // =====================================================================================================

    /// <summary>
    /// A path to the fields (Rimfolk_R11P_Wish_Path): someone who works the fields walks out to them every day over bare
    /// ground, from the colony's nearest door to its biggest field, ten cells or more. Promised (or done by themselves), a floor
    /// is marked over the bare stretches of that way (one the colony can build now and pay for, stone first, the cheapest:
    /// the soft ground's own choice), for the colony's own builders. Met once four in five of those cells have a floor.
    /// subjectKey: the cells; subjectLabel: the floor; targetValue: how many.
    /// </summary>
    public class R11PWishWorker_Path : WishWorker
    {
        private static bool Bare(IntVec3 c, Map map)
        {
            if (!c.InBounds(map) || c.Fogged(map) || c.GetEdifice(map) != null || c.GetZone(map) != null) return false;
            var t = c.GetTerrain(map);
            return t != null && t.natural && !t.IsWater && !t.IsFloor;
        }

        private static bool Laid(IntVec3 c, Map map) => c.InBounds(map) && c.GetTerrain(map) is TerrainDef t && !t.natural && !t.IsWater;

        private static List<IntVec3> Cells(Wish w) => LifeNewMath.Decode(w.subjectKey).Select(c => new IntVec3(c.x, 0, c.z)).ToList();

        /// <summary>The way on foot from the door nearest the biggest field to the field's edge (four ways, over open ground), or null.</summary>
        /// <summary>
        /// The floor for the way: one the colony can build now and pay for over every cell of it, the one that lies on most of
        /// them by the ground's own footing (soft or wet ground takes no stone: wood there, or a mod's light floor), stone
        /// first, then the cheapest (R11PMath.PathFloorScore).
        /// </summary>
        public static TerrainDef PathFloor(Map map, List<IntVec3> cells)
        {
            if (map == null || cells == null || cells.Count == 0) return null;
            TerrainDef best = null;
            float bestScore = 0f;
            foreach (var t in DefDatabase<TerrainDef>.AllDefsListForReading)
            {
                if (!t.BuildableByPlayer || !t.IsFloor || t.IsWater || !t.IsResearchFinished || t.CostList.NullOrEmpty() || !Avail.CanBuild(t, map)) continue;
                if (!t.CostList.All(c => c?.thingDef != null && map.resourceCounter.GetCount(c.thingDef) >= c.count * cells.Count)) continue;
                var need = t.terrainAffordanceNeeded;
                int fits = need == null ? cells.Count : cells.Count(c => c.InBounds(map) && c.GetTerrain(map)?.affordances?.Contains(need) == true);
                bool stony = t.CostList.Any(c => c.thingDef.stuffProps?.categories?.Contains(StuffCategoryDefOf.Stony) == true);
                float score = R11PMath.PathFloorScore(fits, stony, t.CostList.Sum(c => c.thingDef.BaseMarketValue * c.count));
                if (score <= bestScore) continue;
                bestScore = score;
                best = t;
            }
            return best;
        }

        public static List<IntVec3> Way(Map map)
        {
            if (map == null) return null;
            var field = map.zoneManager.AllZones.OfType<Zone_Growing>().Where(z => z.Cells.Count > 0 && !z.Cells[0].Roofed(map)).OrderByDescending(z => z.Cells.Count).FirstOrDefault();
            if (field == null) return null;
            var target = new HashSet<IntVec3>(field.Cells);
            var door = map.listerBuildings.allBuildingsColonist.Where(b => b.Spawned && b.def.IsDoor).OrderBy(b => b.Position.DistanceToSquared(field.Cells[0])).FirstOrDefault();
            if (door == null) return null;
            var start = door.Position;
            var parent = new Dictionary<IntVec3, IntVec3> { [start] = start };
            var queue = new Queue<IntVec3>();
            queue.Enqueue(start);
            IntVec3 end = IntVec3.Invalid;
            int looked = 0;
            while (queue.Count > 0 && looked++ < 6000)
            {
                var c = queue.Dequeue();
                if (target.Contains(c))
                {
                    end = c;
                    break;
                }
                for (int i = 0; i < 4; i++)
                {
                    var n = c + GenAdj.CardinalDirections[i];
                    if (parent.ContainsKey(n) || !n.InBounds(map) || !n.Walkable(map) || n.DistanceTo(start) > R11PMath.PathMaxLength + 5) continue;
                    var e = n.GetEdifice(map);
                    if (e != null && !(e is Building_Door)) continue;
                    parent[n] = c;
                    queue.Enqueue(n);
                }
            }
            if (!end.IsValid) return null;
            var way = new List<IntVec3>();
            for (var c = parent[end]; c != start; c = parent[c]) way.Add(c);
            way.Reverse();
            return way;
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R9PLives.Does(pawn, WorkTypeDefOf.Growing)) yield break;
            var way = Way(map);
            if (way == null) yield break;
            var bare = way.Where(c => Bare(c, map)).ToList();
            if (!R11PMath.PathWorth(way.Count, bare.Count)) yield break;
            // Only the cells the floor will lie on (soft or wet ground takes no stone), and enough of them: the wish named
            // every bare cell, so a way half over mud could never be four fifths laid.
            var floor = PathFloor(map, bare);
            var layable = floor == null ? new List<IntVec3>() : bare.Where(c => GenConstruct.CanPlaceBlueprintAt(floor, c, Rot4.North, map).Accepted).ToList();
            if (!R11PMath.PathWorth(way.Count, layable.Count)) yield break;
            var c0 = Candidate(People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Plants)) ? 1.1f : 0.9f, "CC_R11P_Reason_Path".Translate(pawn.Named("PAWN"), way.Count.Named("COUNT")).Resolve());
            c0.subjectKey = LifeNewMath.Encode(layable.Select(c => (c.x, c.z)));
            c0.subjectLabel = floor.label;
            c0.targetValue = layable.Count;
            yield return c0;
        }

        private static int LaidCount(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map == null ? 0 : Cells(w).Count(c => Laid(c, map));
        }

        public override bool IsFulfilled(Wish w) => R11PMath.PathLaid(LaidCount(w), Cells(w).Count);

        public override bool StillValid(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map != null && Cells(w).Count > 0 && (w.promised || Cells(w).Count(c => Bare(c, map)) * 2 >= Cells(w).Count);
        }

        public override float Progress(Wish w) => Cells(w).Count == 0 ? -1f : LaidCount(w) / (float)Cells(w).Count;

        public override string ProgressText(Wish w) => "CC_R11P_Wish_Path_Progress".Translate(LaidCount(w), Cells(w).Count).Resolve();

        public override LookTargets LookAt(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var c = Cells(w).FirstOrDefault();
            return map != null && c.IsValid && c.InBounds(map) ? new LookTargets(new TargetInfo(c, map)) : base.LookAt(w);
        }

        public override string OnPromised(Wish w) => Lay(w) ? "CC_R11P_Promise_Path" : null;

        public override string TrySelfHelp(Wish w) => Lay(w) ? "CC_R11P_SelfHelp_Path" : null;

        /// <summary>A floor marked over each bare cell of the way still bare, for the colony's own builders.</summary>
        private static bool Lay(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) return false;
            try
            {
                var cells = Cells(w).Where(c => Bare(c, map)).ToList();
                var floor = PathFloor(map, cells);
                if (floor == null) return false;
                int marked = 0;
                foreach (var c in cells)
                {
                    if (!GenConstruct.CanPlaceBlueprintAt(floor, c, Rot4.North, map).Accepted) continue;
                    GenConstruct.PlaceBlueprintForBuild(floor, c, map, Rot4.North, Faction.OfPlayer, null);
                    marked++;
                }
                return marked > 0;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a path to the fields", e);
                return false;
            }
        }
    }

    /// <summary>
    /// Shown round (Rimfolk_R11P_Wish_ShowRound): someone here a month or more who talks well enough, and someone who came to
    /// the colony in the last few days. Promised, they go and find the newcomer in the daytime and spend an hour with them,
    /// telling them how things are done here (a visit of the play-out engine); with answers not played out, they talk at once.
    /// Met: the two friends in the social web, and the newcomer thinks well of them. other: the newcomer.
    /// </summary>
    public class R11PWishWorker_ShowRound : R4LWishWorker_Visit
    {
        /// <summary>
        /// The newcomer is already the one an open wish is about (another old hand's hour with them, any other): one at a
        /// time, so a newcomer isn't sent for by everyone in their first days.
        /// </summary>
        private static bool AskedAbout(Pawn o) => CouncilGameComponent.Instance?.OpenWishes.Any(w => w.other == o) ?? false;

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn)) yield break;
            var social = ArcUtil.Skill(pawn, SkillDefOf.Social);
            if (social == null || social.TotallyDisabled || !R11PMath.Guide(ArcUtil.DaysHere(pawn), social.Level, People.Passionate(social))) yield break;
            var newcomer = map.mapPawns.FreeColonistsSpawned
                .Where(o => o != pawn && !o.Dead && !o.IsQuestLodger() && !o.DevelopmentalStage.Baby() && R11PMath.Newcomer(ArcUtil.DaysHere(o)) && ArcUtil.Opinion(pawn, o) > -10
                            && !Round4Lives.Friends(pawn, o) && !AskedAbout(o))
                .OrderBy(ArcUtil.DaysHere).FirstOrDefault();
            if (newcomer == null) yield break;
            var c = Candidate(People.Passionate(social) ? 1.3f : 1f, "CC_R11P_Reason_ShowRound".Translate(pawn.Named("PAWN"), newcomer.Named("OTHER")).Resolve());
            c.other = newcomer;
            yield return c;
        }

        public override bool StillValid(Wish w) => w.other != null && !w.other.Dead && w.other.IsColonist && w.other.MapHeld == w.Beneficiary?.MapHeld;

        public override LookTargets LookAt(Wish w) => w.other != null && w.other.Spawned ? new LookTargets(w.other) : base.LookAt(w);

        protected override string PromiseKey => "CC_R11P_Promise_ShowRound";

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary, b = w.other, skill = SkillDefOf.Social };
            var e = new DilemmaEffect_Visit
            {
                label = "CC_R11P_Play_ShowRound".Translate(w.other.Named("OTHER")).Resolve(),
                who = PlayWho.A,
                to = PlaySpot.Person,
                whom = PlayWho.B,
                hours = new IntRange(9, 19),
                duration = new FloatRange(1f, 1.5f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            w.baseline = 1f;
            return "CC_R11P_Promise_ShowRoundOwn";
        }

        /// <summary>The two friends, and the newcomer's good opinion of the one who showed them round.</summary>
        public override void OnMet(Wish w)
        {
            var a = w.Beneficiary;
            var b = w.other;
            if (a == null || b == null || b.Dead) return;
            try
            {
                // together: met once the hour the visit brought the one to the other's side has taken place.
                CouncilGameComponent.Instance?.social?.Bump(a, b, TieKind.Friends, 8f, def.label);
                CouncilGameComponent.GiveThought(b, DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimfolk_R11P_ShownRound"), a);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: shown round", e);
            }
        }
    }

    /// <summary>
    /// Fruit from the wild (Rimfolk_R11P_Wish_WildFruit): in summer or autumn (or on land where it is always summer), six or
    /// more wild plants near the colony stand ripe with something people eat on them (berries, a desert's fruit, a mod's wild
    /// crops: any plant the game harvests for food that nobody sowed, never a tree for timber), and someone who grows or cooks
    /// for the colony. Promised (or done by themselves), each is marked for the game's own harvest. Met when two in three are in
    /// and the colony's hands brought in half as many harvests since; gone with nobody bringing them in (the deer, a blight), let
    /// go without blame. subjectKey: the plants' cells; thingDef: what they bear.
    /// </summary>
    public class R11PWishWorker_WildFruit : WishWorker
    {
        private static bool Food(Plant p)
        {
            var h = p?.def?.plant?.harvestedThingDef;
            return h != null && !p.Destroyed && !p.def.plant.IsTree && h.IsNutritionGivingIngestible && h.ingestible != null && h.ingestible.HumanEdible && !h.IsDrug && !h.IsMedicine
                   && p.HarvestableNow && p.LifeStage == PlantLifeStage.Mature;
        }

        private static bool Wild(Plant p, Map map) => p.Spawned && !p.sown && !(p.Position.GetZone(map) is Zone_Growing) && p.Position.GetEdifice(map) == null && !p.Position.Fogged(map);

        private static List<IntVec3> Cells(Wish w) => LifeNewMath.Decode(w.subjectKey).Select(c => new IntVec3(c.x, 0, c.z)).ToList();

        private static IEnumerable<Plant> StillRipe(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) yield break;
            foreach (var c in Cells(w))
                if (c.InBounds(map) && c.GetPlant(map) is Plant p && Food(p))
                    yield return p;
        }

        private static float Harvested(Map map) => map == null ? 0f : map.mapPawns.FreeColonists.Sum(p => p.records?.GetValue(RecordDefOf.PlantsHarvested) ?? 0f);

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn)) yield break;
            if (!R11PMath.FruitSeason(R11PLives.SummerNow(map), Round4Lives.Autumn(map), R11PLives.EndlessSummer(map))) yield break;
            if (!R9PLives.Does(pawn, WorkTypeDefOf.Growing) && !R9PLives.Does(pawn, R9PLives.Cooking) && !People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Plants))) yield break;
            var dm = map.designationManager;
            var center = TemplatePlanner.ColonyCenter(map);
            var fruit = map.listerThings.ThingsInGroup(ThingRequestGroup.HarvestablePlant).OfType<Plant>()
                .Where(p => Food(p) && Wild(p, map) && p.Position.InHorDistOf(center, R11PMath.FruitReach) && dm.DesignationOn(p, DesignationDefOf.HarvestPlant) == null
                            && dm.DesignationOn(p, DesignationDefOf.CutPlant) == null)
                .OrderBy(p => p.Position.DistanceToSquared(center)).Take(R11PMath.FruitMax).ToList();
            if (!R11PMath.FruitWorth(fruit.Count)) yield break;
            var c = Candidate(People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Plants)) ? 1.2f : 0.9f,
                "CC_R11P_Reason_WildFruit".Translate(pawn.Named("PAWN"), fruit[0].def.plant.harvestedThingDef.label.Named("PLANT"), fruit.Count.Named("COUNT")).Resolve());
            c.thingDef = fruit[0].def.plant.harvestedThingDef;
            c.subjectLabel = fruit[0].def.plant.harvestedThingDef.label;
            c.subjectKey = LifeNewMath.Encode(fruit.Select(p => (p.Position.x, p.Position.z)));
            c.targetValue = fruit.Count;
            c.baseline = Harvested(map);
            yield return c;
        }

        private static bool BroughtIn(Wish w) => Harvested(w.Beneficiary?.MapHeld) - w.baseline >= Cells(w).Count / 2f;

        public override bool IsFulfilled(Wish w) => R11PMath.FruitIn(StillRipe(w).Count(), Cells(w).Count) && BroughtIn(w);

        public override bool StillValid(Wish w) => Cells(w).Count > 0 && (!R11PMath.FruitIn(StillRipe(w).Count(), Cells(w).Count) || BroughtIn(w));

        public override float Progress(Wish w) => w.targetValue <= 0f ? -1f : 1f - StillRipe(w).Count() / w.targetValue;

        public override string ProgressText(Wish w) => "CC_R11P_Wish_WildFruit_Progress".Translate(StillRipe(w).Count()).Resolve();

        public override LookTargets LookAt(Wish w)
        {
            var p = StillRipe(w).FirstOrDefault();
            return p != null ? new LookTargets(p) : base.LookAt(w);
        }

        public override string OnPromised(Wish w) => Mark(w) ? "CC_R11P_Promise_WildFruit" : null;

        public override string TrySelfHelp(Wish w) => Mark(w) ? "CC_R11P_SelfHelp_WildFruit" : null;

        /// <summary>Each ripe plant still standing marked for the game's own harvest.</summary>
        private static bool Mark(Wish w)
        {
            int marked = 0;
            foreach (var p in StillRipe(w).ToList())
            {
                var dm = p.Map.designationManager;
                if (dm.DesignationOn(p, DesignationDefOf.HarvestPlant) == null)
                {
                    dm.RemoveAllDesignationsOn(p);
                    dm.AddDesignation(new Designation(p, DesignationDefOf.HarvestPlant));
                }
                marked++;
            }
            return marked > 0;
        }
    }

    /// <summary>
    /// Something made for a friend (Rimfolk_R11P_Wish_Gift): an artist of the colony's who works at art, a friend they think a
    /// lot of with a bedroom of their own and nothing of art in it, and a bench that makes art. Promised, they make a small piece
    /// at the bench (a carving of the colony's age, of the game's or a mod's, its quality from their hand) and carry it over to
    /// the friend (the play-out engine's making and giving). Met once a piece signed by them, made since, is in the colony.
    /// other: the friend; baseline: the newest thing's number when it was asked.
    /// </summary>
    public class R11PWishWorker_Gift : WishWorker
    {
        private const string Things = "@Carving|@SmallArt|SculptureSmall";

        private static int Newest(Map map) => map == null ? -1 : map.listerThings.AllThings.Select(t => t.thingIDNumber).DefaultIfEmpty(-1).Max();

        private static bool MadeBy(Thing t, Pawn p)
        {
            var art = (t is MinifiedThing m ? m.InnerThing : t)?.TryGetComp<CompArt>();
            if (art == null || !art.Active || p?.Name == null) return false;
            string author = ColoredText.StripTags(art.AuthorName.RawText ?? "");
            return !author.NullOrEmpty() && author.Contains(p.Name.ToStringShort);
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R9PLives.Does(pawn, R9PLives.Art)) yield break;
            var art = ArcUtil.Skill(pawn, SkillDefOf.Artistic);
            if (art == null || art.TotallyDisabled || !R11PMath.GiftArtist(art.Level, People.Passionate(art)) || !ArtBenches.Of(map).Any()) yield break;
            var friend = map.mapPawns.FreeColonistsSpawned
                .Where(o => o != pawn && Round4Lives.Grown(o) && ArcUtil.Opinion(pawn, o) >= R11PMath.GiftFondness && ArcUtil.Opinion(o, pawn) >= 0
                            && RoomUtil.PrivateRoom(o) is Room r && !r.PsychologicallyOutdoors && !R9PArcWorker_Hall.HasArt(r))
                .OrderByDescending(o => ArcUtil.Opinion(pawn, o)).FirstOrDefault();
            if (friend == null) yield break;
            var c = Candidate(People.Passionate(art) ? 1.2f : 0.9f, "CC_R11P_Reason_Gift".Translate(pawn.Named("PAWN"), friend.Named("OTHER")).Resolve());
            c.other = friend;
            c.baseline = Newest(map);
            yield return c;
        }

        public override bool StillValid(Wish w) => w.other != null && !w.other.Dead && w.other.IsColonist && ArtBenches.Of(w.Beneficiary?.MapHeld).Any();

        public override LookTargets LookAt(Wish w) => w.other != null && w.other.Spawned ? new LookTargets(w.other) : base.LookAt(w);

        /// <summary>A piece signed by them, made since it was asked, anywhere in the colony (set up, or packed to be).</summary>
        public override bool IsFulfilled(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || w.baseline < 0f) return false;
            int since = (int)w.baseline;
            return map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing))
                .Any(t => Piece(t, since, w.Beneficiary));
        }

        /// <summary>
        /// A piece of art signed by them, made since it was asked, set up or packed; a packed one only once it is out of the
        /// hand-over (the play-out keeps it forbidden until it lies at the friend's feet).
        /// </summary>
        private static bool Piece(Thing t, int since, Pawn by) =>
            t != null && (t.thingIDNumber > since || (t is MinifiedThing m && m.InnerThing != null && m.InnerThing.thingIDNumber > since))
            && (t is MinifiedThing mm ? mm.InnerThing?.def.IsArt ?? false : t.def.IsArt) && MadeBy(t, by) && !(t is MinifiedThing && t.IsForbidden(Faction.OfPlayer));

        /// <summary>
        /// Met: the piece, still packed where the hand-over left it (or where the haulers took it), is planned for the friend's
        /// own room, an install blueprint for the colony's own people, so the room the wish was about has its art. One set up
        /// already, or a friend with no room of their own or art in it now, is left as it is.
        /// </summary>
        public override void OnMet(Wish w)
        {
            var a = w.Beneficiary;
            var b = w.other;
            var map = a?.MapHeld;
            if (map == null || b == null || b.Dead || w.baseline < 0f) return;
            try
            {
                var room = RoomUtil.PrivateRoom(b);
                if (room == null || room.PsychologicallyOutdoors || room.Map != map || R9PArcWorker_Hall.HasArt(room)) return;
                int since = (int)w.baseline;
                var piece = map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing).OfType<MinifiedThing>()
                    .Where(m => m.Spawned && Piece(m, since, a) && InstallBlueprintUtility.ExistingBlueprintFor(m) == null).OrderByDescending(m => m.thingIDNumber).FirstOrDefault();
                var inner = piece?.InnerThing;
                if (inner == null || !PersonalTouchTracker.FindCell(room, map, inner.def, inner.Stuff, out var cell, out var rot)) return;
                GenConstruct.PlaceBlueprintForInstall(piece, cell, map, rot, Faction.OfPlayer);
                // apart: news of the piece planned for the friend's room; the hand-over before it played out on the map.
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11P_GiftToRoom".Translate(a.Named("PAWN"), b.Named("OTHER"), inner.LabelNoCount.Named("THING")).Resolve(),
                    new LookTargets(new TargetInfo(cell, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: the gift set in the friend's room", e);
            }
        }

        public override string OnPromised(Wish w) => Give(w) ? "CC_R11P_Promise_Gift" : null;

        /// <summary>Made at the bench and carried over by hand (the play-out engine); without play-outs, set down beside the friend.</summary>
        private static bool Give(Wish w)
        {
            var a = w.Beneficiary;
            var b = w.other;
            var map = a?.MapHeld;
            if (map == null || b == null || b.Dead) return false;
            try
            {
                var ctx = new DilemmaContext { map = map, a = a, b = b, skill = SkillDefOf.Artistic };
                var e = new DilemmaEffect_Made { things = Things, maker = PlayWho.A, forWhom = PlayWho.B, skill = SkillDefOf.Artistic, makeHours = 2f };
                if (DilemmaEffect_Made.Pick(Things, ctx, e) == null) return false;
                e.Apply(ctx);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: something made for a friend", e);
                return false;
            }
        }
    }

    // =====================================================================================================
    // Effects for the round's callers and ambitions
    // =====================================================================================================

    /// <summary>
    /// Blocks of the land's own stone (<see cref="count"/>; the first of the land's rocks whose chunks make blocks, a mod's rocks
    /// too, else granite's), brought to the gate by the visitor or set down where traders leave goods, as the game's goods are
    /// (the round's stonemason).
    /// </summary>
    public class R11PEffect_LandBlocks : DilemmaEffect
    {
        public int count = 60;
        public GoodsBy by = GoodsBy.Outsiders;

        public override bool ChanceEach => false;

        private DilemmaEffect_Spawn Spawn(DilemmaContext ctx)
        {
            var blocks = R11PLives.LandBlocks(ctx?.map);
            return blocks == null ? null : new DilemmaEffect_Spawn { thing = blocks, count = count, by = by };
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet) => Spawn(ctx)?.Describe(ctx, sheet);

        public override void Apply(DilemmaContext ctx)
        {
            try
            {
                Spawn(ctx)?.Apply(ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: the land's stone blocks", e);
            }
        }
    }

    /// <summary>
    /// A new field laid out beside the colony's fields (the round's growers' ambition): a growing zone of <see cref="cells"/>
    /// cells of the best ground nearest the fields, sowing the food crop the colony grows most (Building/Chains.cs, the planning
    /// helper's own ground), for the colony's own growers to sow. Nothing is laid where there is no ground for it.
    /// </summary>
    public class R11PEffect_NewField : DilemmaEffect
    {
        public int cells = 24;

        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var crop = R11PLives.Crop(ctx?.map, null, false);
            if (crop == null) return;
            sheet.Play("CC_R11P_Impact_NewField".Translate(cells, crop.label).Resolve(), "CC_R11P_Impact_NewFieldBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var crop = R11PLives.Crop(map, null, false);
                var ground = crop == null ? new List<IntVec3>() : Sowing.NewGround(map, crop, cells);
                if (ground.Count < cells / 3) return;
                var zone = R11PLives.LayOut(map, crop, ground);
                if (zone == null) return;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11P_NewField".Translate(ground.Count.Named("COUNT"), crop.label.Named("CROP")).Resolve(),
                    new LookTargets(new TargetInfo(zone.Cells[0], map)), MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a new field", e);
            }
        }
    }

    /// <summary>
    /// The colony's best at <see cref="skill"/> takes on a student (a mentorship in the social web: lessons when the two are
    /// together, until the student has come on), the one of the colony's grown people with most still to learn of it who can
    /// (a passion first), and gives the first lesson there and then at their side (a lesson of the play-out engine). The round's
    /// makers' ambition: the craft passed on.
    /// </summary>
    public class R11PEffect_TakeStudent : DilemmaEffect
    {
        public SkillDef skill;
        public int gap = 4;

        public override bool ChanceEach => false;

        private bool Pair(DilemmaContext ctx, out Pawn teacher, out Pawn student)
        {
            teacher = student = null;
            var map = ctx?.map;
            if (map == null || skill == null) return false;
            var grown = VarietyThree.Grown(map);
            teacher = grown.Where(p => ArcUtil.Skill(p, skill) is SkillRecord r && !r.TotallyDisabled).OrderByDescending(p => ArcUtil.Level(p, skill)).FirstOrDefault();
            if (teacher == null) return false;
            int top = ArcUtil.Level(teacher, skill);
            var t = teacher;
            student = grown.Where(p => p != t && ArcUtil.Skill(p, skill) is SkillRecord r && !r.TotallyDisabled && r.Level <= top - gap)
                .OrderByDescending(p => People.Passionate(ArcUtil.Skill(p, skill)) ? 1 : 0).ThenBy(p => ArcUtil.Level(p, skill)).FirstOrDefault();
            return student != null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Pair(ctx, out var t, out var s)) return;
            sheet.Add(ImpactKind.Skill, 1, "CC_Impact_Mentor".Translate(t.LabelShort, s.LabelShort, skill.label).Resolve(), "CC_Impact_MentorBrief".Translate(s.LabelShort).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (!Pair(ctx, out var t, out var s)) return;
            try
            {
                CouncilGameComponent.Instance?.social?.StartMentorship(t, s, skill);
                var lesson = new DilemmaContext { map = ctx.map, a = s, b = t, skill = skill };
                new DilemmaEffect_Lesson
                {
                    label = "CC_R11P_Play_FirstLesson".Translate(t.Named("OTHER"), skill.label.Named("SKILL")).Resolve(),
                    teacher = PlayWho.B, student = PlayWho.A, skill = skill, hours = new IntRange(9, 18), duration = new FloatRange(2f, 3f)
                }.Apply(lesson);
                Tell.Message(NewsKind.People, Importance.Notable, ctx.map, "CC_R11P_StudentTaken".Translate(t.Named("PAWN"), s.Named("OTHER"), skill.label.Named("SKILL")).Resolve(),
                    new LookTargets(new[] { t, s }), MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a student taken on", e);
            }
        }
    }

    /// <summary>
    /// A piece of art for the hall (the round's artists' ambition): a bill, first on the bench, for the biggest piece of art one
    /// of the colony's benches makes that it can pay for in one stuff it has in store, for the colony's best artist to make
    /// (the game's own work, the stuff its own). Nothing is set when no bench or stuff will do.
    /// </summary>
    public class R11PEffect_HallArt : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Choose(Map map, out Building_WorkTable bench, out RecipeDef recipe, out ThingDef stuff, out Pawn artist)
        {
            bench = null;
            recipe = null;
            stuff = null;
            artist = map == null ? null : VarietyThree.Best(VarietyThree.Grown(map).Where(p => !(ArcUtil.Skill(p, SkillDefOf.Artistic)?.TotallyDisabled ?? true)), SkillDefOf.Artistic, R9PLives.Art);
            if (artist == null) return false;
            var counted = map.resourceCounter.AllCountedAmounts;
            foreach (var b in ArtBenches.Of(map))
                foreach (var r in b.def.AllRecipes.Where(ArtBenches.IsArt).OrderByDescending(ArtBenches.Cost))
                {
                    int cost = ArtBenches.Cost(r);
                    if (cost <= 0 || !r.PawnSatisfiesSkillRequirements(artist)) continue;
                    var have = counted.Where(kv => kv.Value >= cost && ArtBenches.Takes(r, kv.Key)).OrderBy(kv => kv.Key.BaseMarketValue).Select(kv => kv.Key).FirstOrDefault();
                    if (have == null) continue;
                    bench = b;
                    recipe = r;
                    stuff = have;
                    return true;
                }
            return false;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Choose(ctx?.map, out _, out var r, out var st, out var artist)) return;
            sheet.Play("CC_R11P_Impact_HallArt".Translate(artist.LabelShort, r.ProducedThingDef.label, st.label).Resolve(), "CC_R11P_Impact_HallArtBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!Choose(map, out var bench, out var recipe, out var stuff, out var artist)) return;
            try
            {
                if (!(recipe.MakeNewBill() is Bill_Production bill)) return;
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = 1;
                bill.SetPawnRestriction(artist);
                bill.ingredientFilter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading); // the recipe's own fresh and rotten settings kept
                bill.ingredientFilter.SetAllow(stuff, true);
                VarietyThree.First(bench, bill);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11P_HallArt".Translate(artist.Named("PAWN"), recipe.ProducedThingDef.label.Named("THING"), stuff.label.Named("STUFF")).Resolve(),
                    new LookTargets(bench), MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11: a piece for the hall", e);
            }
        }
    }
}
