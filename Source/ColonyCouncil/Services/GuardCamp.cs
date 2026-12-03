using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// Guards on contract in a camp of their own (Rimfolk_Camp_GuardsOnContract; Services/Guards.cs): the camps' frame gives
    /// them their fire, their huts, their food off the land, each one's own day and the night's watch over their camp in
    /// turns, and their call to arms when raiders come (a camp that fights). This adds what a hired guard does beyond it: by
    /// day one of them stands watch at the colony's gate by turns; a beast that threatens the colony is gone after first; a
    /// comrade down is tended by their own; their camp stays while the contract runs and only the contract sends them off.
    /// </summary>
    public class CampWorker_HiredGuards : CampWorker
    {
        private static int Now => Find.TickManager.TicksGame;

        /// <summary>Their hour: their stay kept open while the contract runs, and the camp struck should the contract have ended.</summary>
        public override void Hourly(Camp c, int hour)
        {
            var contract = Guards.ContractOfCamp(c);
            if (contract == null)
            {
                // A contract over (a load across its end): the camp goes in its own time.
                c.Leave("time");
                return;
            }
            // Their stay is the contract's: never over by the camp's own clock while it runs.
            if (c.untilTick != int.MaxValue && c.untilTick < Now + 3 * GenDate.TicksPerDay) c.untilTick = Now + 3 * GenDate.TicksPerDay;
            c.tension = 0f;
        }

        /// <summary>The early hook of their choice (CampWork.JobFor, after hunger): a beast threatening the colony, a comrade down.</summary>
        public override Job NightJob(Camp c, Pawn p, int hour)
        {
            var contract = Guards.ContractOfCamp(c);
            if (contract == null || p.Downed) return null;
            var beast = GuardBillets.BeastNear(p);
            if (beast != null) return JobGiver_BountyTargets.Attack(p, beast);
            return JobGiver_HiredGuard.TendComrade(contract, p);
        }

        /// <summary>By day, their turn on watch at the colony's gate (one at a time, the turn going round), else the camp's own day.</summary>
        public override Job DayJob(Camp c, Pawn p)
        {
            var contract = Guards.ContractOfCamp(c);
            if (contract == null || p.Downed || !GuardBillets.OnWatch(contract, p)) return null;
            if (contract.pawns.Any(o => o != p && o != null && o.CurJobDef == GuardsDefOf.Rimfolk_HiredWatch)) return null;
            var job = GuardBillets.WatchJob(p, c.map);
            if (job != null) c.SayMoment(p, "watch", 0.25f);
            return job;
        }
    }
}
