using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 13, the lands: the colonists' own lives on the hot and the cold lands, and the old (docs/content-round-13-lands.md,
    // R13L-W1, W2, G1, G2, A1, A2). Two wishes that read the land (a bed brought in under a roof where the bites carry malaria; a food
    // store out in the frost where the cold keeps the meat), two life goals that read it (sowing a land with no winter the year round;
    // the hunt that feeds a cold land), and two ambitions for the colony's elders (a garden of flowers; their craft taught on). The
    // frames there are: no saved collection, no clock of its own. The rules without game types are in R13LMath.

    /// <summary>
    /// A bed under a roof (Rimfolk_R13L_Wish_DryBed): someone whose bed stands in the open on hot wet land where the bites carry
    /// malaria (the jungle, the swamp: the game's own malaria comes there), and a room indoors with space for it. A bed indoors
    /// halves the chance that their bites carry it (Harm/Untended.cs). Promised (or done by themselves), the bed is marked to be
    /// moved indoors by the game's own reinstalling. Met once it stands indoors. subjectKey: the bed's id; thingDef: the bed.
    /// </summary>
    public class R13LWishWorker_DryBed : WishWorker
    {
        /// <summary>Hot wet land with the game's malaria: the jungle, the swamp.</summary>
        public static bool BiteLand(Map map)
        {
            if (map == null || !R13LEvents.MalariaLand(map)) return false;
            var lands = Lands.Of(map);
            return lands.Contains("jungle") || lands.Contains("swamp");
        }

        private static bool Indoors(Thing t) => t != null && t.Spawned && t.GetRoom() is Room r && !r.PsychologicallyOutdoors;

        /// <summary>Their bed, standing in the open, that can be moved.</summary>
        public static Building_Bed OpenBed(Pawn p)
        {
            var bed = p?.ownership?.OwnedBed;
            return bed != null && bed.Spawned && bed.def.Minifiable && !Indoors(bed) ? bed : null;
        }

        /// <summary>
        /// Where the bed may go (RR12Math.BedRoomRank): a barracks, a bedroom whose bed nobody else has, else a storeroom, a workshop
        /// or a room of no other use. Never someone else's bedroom, a dining or rec room or a sickroom, which the bed would turn
        /// into a bedroom (review of rounds 12 and 13).
        /// </summary>
        private static int Rank(Room r, Building_Bed bed)
        {
            if (r == null || r.PsychologicallyOutdoors || r.IsHuge || r.IsPrisonCell || r.CellCount > 200) return -1;
            var mine = bed.OwnersForReading;
            bool ofAnother = r.ContainedBeds.Any(b => b != bed && b.OwnersForReading.Any(o => !mine.Contains(o)));
            return RR12Math.BedRoomRank(r.Role?.defName, ofAnother);
        }

        /// <summary>A place indoors for the bed: a cell in a room it may go to (<see cref="Rank"/>), the best first, where it fits.</summary>
        public static bool Place(Map map, Building_Bed bed, out IntVec3 cell, out Rot4 rot)
        {
            cell = IntVec3.Invalid;
            rot = Rot4.North;
            if (map == null || bed == null) return false;
            var mid = R13LEvents.Middle(map);
            var rooms = map.regionGrid.AllRooms.Select(r => (r, rank: Rank(r, bed))).Where(x => x.rank >= 0)
                .OrderBy(x => x.rank).ThenBy(x => x.r.Cells.First().DistanceToSquared(mid)).Select(x => x.r).Take(8);
            foreach (var room in rooms)
                foreach (var c in room.Cells)
                {
                    if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) continue;
                    foreach (var r in new[] { Rot4.South, Rot4.North, Rot4.East, Rot4.West })
                    {
                        if (GenAdj.OccupiedRect(c, r, bed.def.size).Any(o => !room.ContainsCell(o) || o.GetEdifice(map) != null)) continue;
                        if (!GenConstruct.CanPlaceBlueprintAt(bed.def, c, r, map, false, bed, bed, bed.Stuff).Accepted) continue;
                        cell = c;
                        rot = r;
                        return true;
                    }
                }
            return false;
        }

        private static Building_Bed Bed(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || !int.TryParse(w.subjectKey ?? "", out int id)) return null;
            return map.listerBuildings.allBuildingsColonist.OfType<Building_Bed>().FirstOrDefault(b => b.thingIDNumber == id);
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !BiteLand(map)) yield break;
            var bed = OpenBed(pawn);
            if (bed == null || !Place(map, bed, out _, out _)) yield break;
            var c = Candidate(1f, "CC_R13L_Reason_DryBed".Translate(pawn.Named("PAWN")).Resolve());
            c.thingDef = bed.def;
            c.subjectKey = bed.thingIDNumber.ToString();
            c.subjectLabel = bed.def.label;
            yield return c;
        }

        /// <summary>
        /// The bed on its way indoors: packed on the map or in someone's hands, or its reinstall still marked. The game takes the
        /// owner off a bed while it is packed and gives it back once it is set up again (review of rounds 12 and 13: the wish fell
        /// away while the bed was carried).
        /// </summary>
        private static bool Moving(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || !int.TryParse(w.subjectKey ?? "", out int id)) return false;
            bool Is(Thing t) => t != null && (t.thingIDNumber == id || (t as MinifiedThing)?.InnerThing?.thingIDNumber == id);
            if (map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).OfType<Blueprint_Install>().Any(b => Is(b.MiniToInstallOrBuildingToReinstall))) return true;
            if (map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing).Any(Is)) return true;
            return map.mapPawns.AllPawnsSpawned.Any(p => Is(p.carryTracker?.CarriedThing));
        }

        public override bool IsFulfilled(Wish w) => Indoors(Bed(w)) || Indoors(w.Beneficiary?.ownership?.OwnedBed);

        public override bool StillValid(Wish w)
        {
            bool stands = Bed(w) != null, owns = w.Beneficiary?.ownership?.OwnedBed != null;
            return RR12Math.BedWishHolds(w.Beneficiary?.MapHeld != null, stands, owns, !stands && !owns && Moving(w));
        }

        public override LookTargets LookAt(Wish w) => Bed(w) is Building_Bed b ? new LookTargets(b) : base.LookAt(w);

        private static bool Move(Wish w)
        {
            var bed = Bed(w);
            var map = w.Beneficiary?.MapHeld;
            if (bed == null || map == null || Indoors(bed)) return false;
            try
            {
                if (!Place(map, bed, out var cell, out var rot)) return false;
                InstallBlueprintUtility.CancelBlueprintsFor(bed);
                if (GenConstruct.PlaceBlueprintForReinstall(bed, cell, map, rot, Faction.OfPlayer) == null) return false;
                R11PLives.Dust(map, cell);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13: a bed under a roof", e);
                return false;
            }
        }

        public override string OnPromised(Wish w) => Move(w) ? "CC_R13L_Promise_DryBed" : null;

        public override string TrySelfHelp(Wish w) => Move(w) ? "CC_R13L_SelfHelp_DryBed" : null;
    }

    /// <summary>
    /// A store out in the frost (Rimfolk_R13L_Wish_FrostStore): a cook (or someone who cooks well) on a cold land (the tundra, the
    /// boreal forest) in the deep cold, with raw food in the stores that isn't frozen and no store of the colony's that freezes. The
    /// land's own cold keeps the meat: promised (or done by themselves), a small store out in the open near the kitchen takes the
    /// colony's raw meat and raw plant food first (the game's own stockpile; the player clears it in the thaw), with a roof marked
    /// over it where a wall nearby can carry one, so the weather doesn't wear what lies there. Met once a store for meat lies
    /// below freezing. subjectKey: the store's first cell.
    /// </summary>
    public class R13LWishWorker_FrostStore : WishWorker
    {
        /// <summary>A cold land: the tundra and the ice, the boreal forest.</summary>
        public static bool ColdLand(Map map)
        {
            if (map == null) return false;
            var lands = Lands.Of(map);
            return lands.Contains("tundra") || lands.Contains("boreal");
        }

        private static ThingDef SomeMeat => ThingDefOf.Meat_Human == null ? null : DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.IsMeat && d != ThingDefOf.Meat_Human);

        /// <summary>A store of the colony's that takes meat and lies below freezing now (a freezer, or one out in the frost).</summary>
        public static bool FrozenStore(Map map)
        {
            var meat = SomeMeat;
            if (map == null || meat == null) return false;
            foreach (var z in map.zoneManager.AllZones.OfType<Zone_Stockpile>())
                if (z.Cells.Count > 0 && z.settings.AllowedToAccept(meat) && z.Cells[0].GetTemperature(map) < 0f) return true;
            return map.listerBuildings.allBuildingsColonist.Any(b => Avail.IsFridge(b.def));
        }

        /// <summary>Raw food in the colony's stores that is not frozen.</summary>
        public static int ThawedRawFood(Map map)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
            {
                if (t == null || !t.Spawned || !t.IsInAnyStorage() || t.def.ingestible == null || t.def.ingestible.IsMeal || t.TryGetComp<CompRottable>() == null) continue;
                if (!(t.def.IsMeat || t.def.ingestible.foodType.HasFlag(FoodTypeFlags.VegetableOrFruit))) continue;
                if (t.AmbientTemperature >= 0f) n += t.stackCount;
            }
            return n;
        }

        /// <summary>Open ground out under the sky near the kitchen (else the colony's middle) for the store, side by side.</summary>
        public static List<IntVec3> Cells(Map map)
        {
            if (map == null) return new List<IntVec3>();
            var from = R12LLives.Stoves(map).Select(b => (IntVec3?)b.Position).FirstOrDefault() ?? R13LEvents.Middle(map);
            bool Ok(IntVec3 c)
            {
                if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || !c.Standable(map) || c.GetTerrain(map)?.IsWater == true) return false;
                if (!(c.GetRoom(map) is Room r) || !r.PsychologicallyOutdoors || map.zoneManager.ZoneAt(c) != null) return false;
                if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] != null) return false;
                return c.GetPlant(map) == null || !c.GetPlant(map).def.plant.IsTree;
            }
            // The nearest open ground first, a few tries at most.
            int tries = 0;
            foreach (var c in GenRadial.RadialCellsAround(from, 15f, true))
            {
                if (!c.InBounds(map) || !Ok(c)) continue;
                var patch = R13LEvents.Patch(map, c, R13LMath.FrostCells, Ok, 3f);
                if (patch.Count >= R13LMath.FrostCells) return patch;
                if (++tries >= 20) break;
            }
            return new List<IntVec3>();
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !ColdLand(map)) yield break;
            if (!R9PLives.Does(pawn, VarietyThree.Work("Cooking")) && ArcUtil.Level(pawn, SkillDefOf.Cooking) < 5) yield break;
            if (!R13LMath.WantsFrostStore(true, map.mapTemperature.OutdoorTemp, FrozenStore(map), ThawedRawFood(map))) yield break;
            if (Cells(map).Count < R13LMath.FrostCells) yield break;
            yield return Candidate(1f, "CC_R13L_Reason_FrostStore".Translate(pawn.Named("PAWN")).Resolve());
        }

        public override bool IsFulfilled(Wish w) => FrozenStore(w.Beneficiary?.MapHeld);

        public override bool StillValid(Wish w) => w.Beneficiary?.MapHeld != null && ColdLand(w.Beneficiary.MapHeld);

        private static bool Mark(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var cells = Cells(map);
            if (cells.Count < R13LMath.FrostCells) return false;
            try
            {
                var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.settings.filter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading);
                if (ThingCategoryDefOf.MeatRaw != null) zone.settings.filter.SetAllow(ThingCategoryDefOf.MeatRaw, true);
                if (ThingCategoryDefOf.PlantFoodRaw != null) zone.settings.filter.SetAllow(ThingCategoryDefOf.PlantFoodRaw, true);
                zone.settings.Priority = StoragePriority.Preferred;
                // A roof over it where a wall or a column nearby can carry one, as the stores in the rain are roofed (OpenStores):
                // open at the sides, it stays as cold as the land, and the weather no longer wears what lies there (the review
                // of the open ends: out under the sky, the frozen meat lost its strength by the thaw).
                foreach (var c in cells)
                    if (!map.areaManager.NoRoof[c] && RoofCollapseUtility.WithinRangeOfRoofHolder(c, map))
                        map.areaManager.BuildRoof[c] = true;
                w.subjectKey = cells[0].x + "|" + cells[0].z;
                if (QuietWondersFx.Scatter(map, "QW_SnowPuff", cells[0].ToVector3Shifted(), 3, 1f) == 0) FleckMaker.ThrowDustPuff(cells[0], map, 0.5f);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13: a store out in the frost", e);
                return false;
            }
        }

        public override string OnPromised(Wish w) => Mark(w) ? "CC_R13L_Promise_FrostStore" : null;

        public override string TrySelfHelp(Wish w) => Mark(w) ? "CC_R13L_SelfHelp_FrostStore" : null;
    }

    // =====================================================================================================
    // Life goals that read the land
    // =====================================================================================================

    /// <summary>
    /// Sow this land the year round (Rimfolk_R13L_Asp_SowAllYear): the record worker (seeds sown), only on hot land with no winter
    /// to stop the sowing (the jungle, the desert, the swamp, on a tile that stays warm), for a grower.
    /// </summary>
    public class R13LAspWorker_HotLand : AspirationWorker_Record
    {
        public static bool HotLand(Map map)
        {
            if (map?.TileInfo == null || map.TileInfo.temperature < 18f) return false;
            var lands = Lands.Of(map);
            return lands.Contains("jungle") || lands.Contains("desert") || lands.Contains("swamp");
        }

        public override bool CanHave(Pawn p) => base.CanHave(p) && HotLand(p?.MapHeld) && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing);
    }

    /// <summary>
    /// Feed the colony from the hunt (Rimfolk_R13L_Asp_ColdHunt): the record worker (animals killed), only on cold land where little
    /// grows (the tundra, the boreal forest), for someone who can hunt.
    /// </summary>
    public class R13LAspWorker_ColdLand : AspirationWorker_Record
    {
        public static bool ColdLand(Map map)
        {
            if (map == null) return false;
            var lands = Lands.Of(map);
            return lands.Contains("tundra") || lands.Contains("boreal");
        }

        public override bool CanHave(Pawn p) => base.CanHave(p) && ColdLand(p?.MapHeld) && !p.WorkTypeIsDisabled(WorkTypeDefOf.Hunting) && R12LLives.CanFight(p);
    }

    // =====================================================================================================
    // Ambitions for the old
    // =====================================================================================================

    /// <summary>The colony's elders at home (fifty or more in human years: R12LLives.Old).</summary>
    public static class R13LElders
    {
        public static List<Pawn> At(Map map) =>
            map?.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && !p.Dead && R12LLives.Old(p)).ToList() ?? new List<Pawn>();

        /// <summary>A flower the colony can sow now (the game's roses and daylilies, a mod's): a plant grown for its beauty.</summary>
        public static ThingDef Flower(Map map) =>
            DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.plant != null && d.plant.purpose == PlantPurpose.Beauty && !d.plant.IsTree && R13LEvents.Sowable(d))
                .OrderBy(d => d.plant.growDays).FirstOrDefault();

        /// <summary>Flowers the colony sowed growing in its home ground (fields and pots alike).</summary>
        public static int Flowers(Map map)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
                if (t is Plant p && p.Spawned && p.sown && p.def.plant.purpose == PlantPurpose.Beauty && map.areaManager.Home[p.Position]) n++;
            return n;
        }
    }

    /// <summary>
    /// A garden for the elders: <see cref="count"/> flowers the colony sowed growing in its home ground at once. Only with an elder at
    /// home and a flower the colony can sow.
    /// </summary>
    public class R13LGoal_ElderGarden : AmbitionGoal
    {
        public int count = R13LMath.GardenFlowers;

        public override bool Possible(Map map) => R13LMath.GardenPossible(R13LElders.At(map).Count, R13LElders.Flower(map) != null, R13LElders.Flowers(map));

        public override float Progress(Map map, float baseline) => Ratio(R13LElders.Flowers(map), count);

        public override string Describe(Map map, float baseline) => "CC_R13L_Goal_Garden".Translate(count, R13LElders.Flowers(map), R13LElders.Flower(map)?.label ?? "");
    }

    /// <summary>
    /// The elders' craft taught on: for each elder at home with a craft of note (their best skill at R13LMath.CraftFrom or more),
    /// someone younger at home has come on in it (R13LMath.TaughtFrom or more). Only with an elder whose craft nobody younger has yet.
    /// </summary>
    public class R13LGoal_CraftsTaught : AmbitionGoal
    {
        private static SkillRecord BestCraft(Pawn p) => p?.skills?.skills?.Where(s => !s.TotallyDisabled).OrderByDescending(s => s.Level).FirstOrDefault();

        private static int BestYounger(Map map, Pawn elder, SkillDef skill) =>
            map.mapPawns.FreeColonistsSpawned.Where(p => p != elder && !p.IsQuestLodger() && !p.DevelopmentalStage.Baby() && !R12LLives.Old(p))
                .Select(p => p.skills?.GetSkill(skill)).Where(r => r != null && !r.TotallyDisabled).Select(r => r.Level).DefaultIfEmpty(0).Max();

        /// <summary>The elders with a craft of note, and whether someone younger has it now.</summary>
        private static List<(Pawn elder, SkillDef skill, bool taught)> Crafts(Map map)
        {
            var list = new List<(Pawn, SkillDef, bool)>();
            foreach (var e in R13LElders.At(map))
            {
                var best = BestCraft(e);
                if (best == null || !R13LMath.CraftOfNote(best.Level)) continue;
                list.Add((e, best.def, R13LMath.CraftTaught(best.Level, BestYounger(map, e, best.def))));
            }
            return list;
        }

        public override bool Possible(Map map)
        {
            if (map == null) return false;
            var crafts = Crafts(map);
            return crafts.Count > 0 && crafts.Any(c => !c.taught);
        }

        public override float Progress(Map map, float baseline)
        {
            var crafts = Crafts(map);
            return crafts.Count == 0 ? 0f : Ratio(crafts.Count(c => c.taught), crafts.Count);
        }

        public override string Describe(Map map, float baseline)
        {
            var crafts = Crafts(map);
            string which = string.Join(", ", crafts.Select(c => c.elder.LabelShort + " (" + c.skill.label + ")"));
            return "CC_R13L_Goal_Crafts".Translate(R13LMath.TaughtFrom, crafts.Count(c => c.taught), crafts.Count, which);
        }
    }
}
