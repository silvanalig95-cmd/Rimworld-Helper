using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// How fast Rimfolk's people go about the map (the player's report, 8 November 2026: "some of the npcs you create,
    /// including the earlier couriers, seem to walk only quite slowly on the map, never as fast as my colonists"). The
    /// game's "walk" urgency is half the ordinary pace and "amble" a third; the colony's own people go about their work at
    /// the ordinary pace ("jog"). Errands and trips (couriers, riders, envoys and parties, visitors and camps coming and
    /// going, someone sent somewhere) go at <see cref="Errand"/>; a stroll, a wander about a camp, browsing a stall, a herd
    /// or a pet on its own business, a procession or a group keeping together keep their slower pace on purpose.
    /// </summary>
    public static class Pace
    {
        public const LocomotionUrgency Errand = LocomotionUrgency.Jog;
    }

    /// <summary>
    /// The game's travel to a spot, at an errand's pace (its own duty walks at half speed), to a spot they can reach. The
    /// game's travel duty (TravelOrLeave) walks anyone who can't reach their spot off the map at a random edge, so a spot
    /// on a wall, in rock or shut in behind walls is moved to a spot near it that the group can stand on and reach, as they
    /// set off and whenever it can't be reached any more; with none anywhere near, they keep where they are rather than
    /// leave. (The player's report of 6 December 2026: a master hired to teach cooking walked off the map within hours of
    /// coming, sent to the middle of the colony's buildings, which was a wall.)
    /// </summary>
    public class LordToil_TravelOnErrand : LordToil_Travel
    {
        /// <summary>How far from the spot a reachable one is looked for, nearest first.</summary>
        private static readonly int[] Near = { 4, 8, 16, 32, 64 };

        public LordToil_TravelOnErrand(IntVec3 dest) : base(dest)
        {
        }

        public override void UpdateAllDuties()
        {
            Reachable();
            base.UpdateAllDuties();
            foreach (var p in lord.ownedPawns)
                if (p?.mindState?.duty != null)
                    p.mindState.duty.locomotion = Pace.Errand;
        }

        public override void LordToilTick()
        {
            base.LordToilTick();
            // A door locked, a wall built or the spot built over on the way: a new spot, before the duty sends them off the map.
            if (Find.TickManager.TicksGame % 600 != 97) return;
            var p = Walker;
            if (p != null && !Reaches(p, FlagLoc)) UpdateAllDuties();
        }

        /// <summary>The one the way is judged by: the first of them up and about on the map.</summary>
        private Pawn Walker => lord?.ownedPawns?.FirstOrDefault(p => p != null && p.Spawned && !p.Dead && !p.Downed);

        private Danger MaxDanger(Pawn p) => PawnUtility.ResolveMaxDanger(p, maxDanger);

        private bool Reaches(Pawn p, IntVec3 c) =>
            c.IsValid && c.InBounds(p.Map) && c.Standable(p.Map) && p.CanReach(c, PathEndMode.OnCell, MaxDanger(p));

        /// <summary>Their spot, or one near it they can reach (the nearest ring first), or where they stand.</summary>
        private void Reachable()
        {
            var p = Walker;
            if (p == null) return;
            var dest = FlagLoc;
            if (Reaches(p, dest)) return;
            var map = p.Map;
            var from = dest.IsValid && dest.InBounds(map) ? dest : p.Position;
            foreach (int r in Near)
                if (CellFinder.TryFindRandomCellNear(from, map, r, c => !c.Fogged(map) && Reaches(p, c), out var near, 60))
                {
                    SetDestination(near);
                    return;
                }
            SetDestination(p.Position);
        }
    }
}
