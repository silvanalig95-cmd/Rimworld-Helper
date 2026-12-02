using System;
using System.Collections.Generic;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects where the couriers and the journeys show something on the map (the player's rule since 29
    /// November 2026: "the Quiet Wonders mod should really also provide you with a ton of visual effects for gods and all
    /// other rimfolk occurences"; CLAUDE.md): a little dust where a porter's load goes down by the mailbag. The dust behind
    /// porters walking in with a pack animal or on mounts is Quiet Wonders' road dust already (Integrations/QWPCamps.cs), and
    /// a journey's party seen off at the gate has its memory lights from QWPeople (Journeys/JourneyRun.cs). Nothing showed
    /// here before, so without Quiet Wonders, or with its setting off, nothing changes. Only where the camera can see it
    /// (QWSweep.InView), a few cells at a time.
    /// </summary>
    public static class QWCouriers
    {
        /// <summary>At most this many cells of one set-down raise dust.</summary>
        public const int MostCells = 3;

        /// <summary>The goods a porter (or an event's visitor) just set down: a puff of dust on the first few cells they lie on.</summary>
        public static void SetDown(List<Thing> placed)
        {
            if (placed == null || placed.Count == 0 || !QuietWondersFx.On) return;
            try
            {
                var done = new HashSet<IntVec3>();
                foreach (var thing in placed)
                {
                    if (done.Count >= MostCells) break;
                    if (thing == null || !thing.Spawned || thing.Map == null || !done.Add(thing.Position)) continue;
                    QWSweep.Dust(thing.Map, thing.Position, 0.6f);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders where a load is set down", e);
            }
        }
    }
}
