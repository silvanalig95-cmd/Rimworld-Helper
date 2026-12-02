using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    // Content round 13, the lands: the council's question for the lands it had fewest lines for (docs/content-round-13-lands.md,
    // R13L-C1; Defs/DilemmaDefs/Rimfolk_Round13_Lands_Council.xml): the caves, the canyon, the cliffs, the crater, the lake, the
    // island and the oasis, with the hills and the mountains. One way out of the colony: a second door cut in the far wall (the
    // game's own door, a blueprint over the wall for the builders), or a lantern and a watch kept at the one door. No saved
    // collection: round 12's context. The pure rules are Happenings/Round13LandsMath.cs (R13LMath).

    /// <summary>Shared look-ups of the round's council question.</summary>
    public static class R13LCouncil
    {
        /// <summary>The colony's doors between its rooms and the open, in its home ground (round 12's reading).</summary>
        public static List<Building_Door> OuterDoors(Map map) =>
            map == null ? new List<Building_Door>() : map.listerBuildings.allBuildingsColonist.OfType<Building_Door>().Where(d => R12GEvents.OuterDoor(d, map)).ToList();

        /// <summary>The colony's rooms (walled and roofed, in its home ground).</summary>
        public static int Rooms(Map map) =>
            map == null ? 0 : map.regionGrid.AllRooms.Count(r => r != null && !r.PsychologicallyOutdoors && !r.IsHuge && r.ProperRoom && r.CellCount > 0 && map.areaManager.Home[r.Cells.First()]);

        private static bool Outdoors(IntVec3 c, Map map) => c.InBounds(map) && c.Standable(map) && c.GetRoom(map) is Room r && r.PsychologicallyOutdoors;

        private static bool Indoors(IntVec3 c, Map map) => c.InBounds(map) && c.GetRoom(map) is Room r && !r.PsychologicallyOutdoors && r.ProperRoom;

        /// <summary>
        /// Where a second door goes: a wall of the colony's in its home ground between one of its rooms and the open (inside on one
        /// side, outside on the other), well away from the one door, the farthest such; of the wall's own stuff where a door takes it.
        /// </summary>
        public static bool SecondDoor(Map map, Building_Door first, out IntVec3 cell, out ThingDef stuff)
        {
            cell = IntVec3.Invalid;
            stuff = null;
            var door = ThingDefOf.Door;
            if (map == null || first == null || door == null || !Avail.CanBuild(door, map)) return false;
            float best = -1f;
            foreach (var w in map.listerBuildings.allBuildingsColonist)
            {
                if (w == null || !w.Spawned || !TemplatePlanner.IsWallLike(w.def) || w.def.IsDoor || !map.areaManager.Home[w.Position]) continue;
                var c = w.Position;
                float dist = c.DistanceTo(first.Position);
                if (dist < R13LMath.SecondDoorFrom || dist <= best) continue;
                // A room inside on one side, the open on the other.
                Room inside = null;
                foreach (var d in GenAdj.CardinalDirections)
                    if (Indoors(c + d, map) && Outdoors(c - d, map))
                    {
                        inside = (c + d).GetRoom(map);
                        break;
                    }
                if (inside == null || GenAdj.CellsAdjacent8Way(w).Any(n => n.InBounds(map) && n.GetEdifice(map) is Building_Door)) continue;
                // Never into a prison cell or a freezer (review of rounds 12 and 13: the farthest wall could be either).
                if (!RR12Math.DoorRoom(inside.IsPrisonCell, RoomUtil.RoomContains(inside, Avail.IsCooler), inside.Temperature)) continue;
                var s = w.Stuff != null && GenStuff.AllowedStuffsFor(door).Contains(w.Stuff) ? w.Stuff : Round3Map.Stuff(map, door);
                if (!GenConstruct.CanPlaceBlueprintAt(door, c, Rot4.North, map, false, null, null, s).Accepted) continue;
                best = dist;
                cell = c;
                stuff = s;
            }
            return cell.IsValid;
        }
    }

    // ===================================================================================================
    // R13L-C1. One way out
    // ===================================================================================================

    /// <summary>
    /// The colony's rooms have one door to the open between them, and a wall where a second could go. A is the colony's best shot
    /// (who thinks of raids), B its best builder (who would cut the door). The one door is the question's place.
    /// </summary>
    public class DilemmaWorker_R13LOneWayOut : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = VarietyThree.Grown(map);
            var doors = R13LCouncil.OuterDoors(map);
            if (!R13LMath.OneWayOut(doors.Count, R13LCouncil.Rooms(map), grown.Count) || grown.Count < def.minColonists) return false;
            if (!R13LCouncil.SecondDoor(map, doors[0], out _, out _)) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null) && R12LLives.CanFight(p)), SkillDefOf.Shooting);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Construction, WorkTypeDefOf.Construction, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Construction);
            if (a == null || b == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, place = doors[0], count = R13LCouncil.Rooms(map) };
            return true;
        }
    }

    /// <summary>
    /// A second door marked in the colony's far wall (the game's own door, over the wall, for the builders), of the wall's stuff where
    /// a door takes it. Can't be chosen once the colony has another door to the open, or nowhere to cut one.
    /// </summary>
    public class DilemmaEffect_R13LDoor : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Plan(DilemmaContext ctx, out IntVec3 cell, out ThingDef stuff)
        {
            cell = IntVec3.Invalid;
            stuff = null;
            var map = ctx?.map;
            if (map == null) return false;
            var doors = R13LCouncil.OuterDoors(map);
            return doors.Count == 1 && R13LCouncil.SecondDoor(map, doors[0], out cell, out stuff);
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && !Plan(ctx, out _, out _) ? "CC_R13L_NoSecondDoor".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Plan(ctx, out var cell, out var stuff)) return;
            string room = GenAdj.CellsAdjacentCardinal(cell, Rot4.North, IntVec2.One).Select(c => c.GetRoom(ctx.map)).FirstOrDefault(r => r != null && !r.PsychologicallyOutdoors)?.GetRoomRoleLabel() ?? "";
            sheet.Play("CC_R13L_Impact_Door".Translate((stuff?.label ?? "").Named("STUFF"), room.Named("ROOM")).Resolve(), "CC_R13L_Impact_DoorBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (!Plan(ctx, out var cell, out var stuff)) return;
            try
            {
                if (GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Door, cell, map, Rot4.North, Faction.OfPlayer, stuff) == null) return;
                if (QuietWondersFx.Scatter(map, "QW_BuildDust", cell.ToVector3Shifted(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(cell, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R13L_DoorMarked".Translate().Resolve(), new LookTargets(new TargetInfo(cell, map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 13 lands: a second door", e);
            }
        }
    }
}
