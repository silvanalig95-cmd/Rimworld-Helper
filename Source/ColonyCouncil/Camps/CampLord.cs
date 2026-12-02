using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// A camp's people as a group: they walk to their spot, live there (building, cooking, sleeping, working the land
    /// around it) until told to go, and leave. Hurt by the colony on purpose while still at peace with it, they flee (a
    /// beast, an insect or a stray shot is no reason to: CampHarmMath); at war with
    /// it (the game's own goodwill decides) before they've packed up, they hold their camp for a while and then fight
    /// their way out.
    /// </summary>
    public class LordJob_Camp : LordJob
    {
        public IntVec3 center;
        /// <summary>A war party: a threat on the map sends them to hunt it down rather than to flight (WarCamp.cs).</summary>
        public bool fights;

        public const string MemoLeave = "CampLeave";
        public const string MemoFlee = "CampFlee";
        public const string MemoFight = "CampFight";
        /// <summary>A band comes against the camp (CampRaid.cs): they stand guard by their fire; at ease again once it is over.</summary>
        public const string MemoGuard = "CampGuard";
        public const string MemoAtEase = "CampAtEase";

        public LordJob_Camp()
        {
        }

        public LordJob_Camp(IntVec3 center, bool fights = false)
        {
            this.center = center;
            this.fights = fights;
        }

        public override bool AddFleeToil => false;

        // The group ends when its people are gone, whatever is left standing at the camp.
        public override bool KeepExistingWhileHasAnyBuilding => false;

        public override bool ShouldExistWithoutPawns => false;

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var travel = new LordToil_TravelOnErrand(center);
            graph.StartingToil = travel;
            var camp = new LordToil_Camp(center);
            graph.AddToil(camp);
            var leave = new LordToil_ExitMap(Pace.Errand, false, true);
            graph.AddToil(leave);
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);
            var defend = new LordToil_DefendPoint(center, 14f, 8f);
            graph.AddToil(defend);
            var breakOut = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(breakOut);
            // A fight: out after the enemy, and back to the fire when none is left. Only a war party, or a camp asked to
            // stand guard, ever gets the memo (CampLife.Ends); every camp has the toil, so the asking needs no new group.
            var hunt = new LordToil_HuntEnemies(center);
            graph.AddToil(hunt);
            var toFight = new Transition(camp, hunt);
            toFight.AddTrigger(new Trigger_Memo(MemoFight));
            // Each takes up arms in their own moment, within seconds of the call (CampRhythm.cs), not all on one tick.
            toFight.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.FightSpread, true));
            graph.AddTransition(toFight);
            var back = new Transition(hunt, camp);
            back.AddTrigger(new Trigger_TickCondition(() => lord?.Map != null && !CampHarm.RealThreatOn(lord.Map, lord.faction)));
            back.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 12));
            graph.AddTransition(back);
            // A band come against their camp (CampRaid.cs): they stand guard by their fire, and are at ease again once it
            // is over (or after half a day and more). Added last, so a group saved before keeps its toils' places.
            var guard = new LordToil_CampGuard(center);
            graph.AddToil(guard);
            var toGuard = new Transition(camp, guard);
            toGuard.AddTrigger(new Trigger_Memo(MemoGuard));
            // Word goes round the camp: each is woken and comes to the fire in their own few minutes (CampRhythm.cs).
            toGuard.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.GuardSpread, true));
            graph.AddTransition(toGuard);
            var atEase = new Transition(guard, camp);
            atEase.AddTrigger(new Trigger_Memo(MemoAtEase));
            atEase.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 14));
            // Back to their own doings one by one, over half an hour or so.
            atEase.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.EaseSpread));
            graph.AddTransition(atEase);

            // At the spot (or near enough, after a long walk).
            var arrived = new Transition(travel, camp);
            arrived.AddTrigger(new Trigger_Memo("TravelArrived"));
            arrived.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 8));
            graph.AddTransition(arrived);

            // Time to go, in their own time.
            var goes = new Transition(travel, leave);
            goes.AddSource(camp);
            goes.AddSource(guard);
            goes.AddTrigger(new Trigger_Memo(MemoLeave));
            graph.AddTransition(goes);

            // A raid, or the colony hurt one of them while still at peace: they leave at once, defending themselves. Only the
            // colony meaning it scatters them (CampHarmMath.Scatters): never a beast, an insect, a stray shot or a fit.
            var scatter = new Transition(travel, flee);
            scatter.AddSources(camp, leave);
            scatter.AddSource(hunt);
            scatter.AddSource(guard);
            scatter.AddTrigger(new Trigger_Memo(MemoFlee));
            scatter.AddTrigger(new Trigger_CampHarmed());
            scatter.AddTrigger(new Trigger_ChanceOnPlayerHarmNPCBuilding(1f));
            // Their animals are taken out of the group first and walked off on their own, so they never fight anyone (CampLook.cs).
            scatter.AddPreAction(new TransitionAction_Custom(() => CampBeasts.LeadOff(lord)));
            scatter.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(scatter);

            // At war with the colony now: they hold the camp. A group already packed and walking off keeps going (and
            // defends itself if the colony comes after it, as above).
            var war = new Transition(travel, defend);
            war.AddSources(camp);
            war.AddSource(hunt);
            war.AddSource(guard);
            war.AddTrigger(new Trigger_BecamePlayerEnemy());
            war.AddPreAction(new TransitionAction_Custom(() => CampBeasts.LeadOff(lord)));
            war.AddPostAction(new TransitionAction_WakeAll());
            war.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(war, true);

            // ...for a while, or until half of them are down, then they fight their way out.
            var retreat = new Transition(defend, breakOut);
            retreat.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 10));
            retreat.AddTrigger(new Trigger_FractionPawnsLost(0.5f));
            retreat.AddTrigger(new Trigger_BecameNonHostileToPlayer());
            graph.AddTransition(retreat);
            return graph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref center, "center");
            Scribe_Values.Look(ref fights, "fights");
        }
    }

    /// <summary>
    /// Life at the camp: every one of them on the camp duty (see <see cref="JobGiver_CampLife"/>), their animals on their
    /// own (see <see cref="JobGiver_CampBeasts"/>).
    /// </summary>
    public class LordToil_Camp : LordToil
    {
        private readonly IntVec3 center;

        public LordToil_Camp(IntVec3 center)
        {
            this.center = center;
        }

        public override IntVec3 FlagLoc => center;

        public override bool AllowSatisfyLongNeeds => true;

        public override bool AllowRestingInBed => true;

        public override void UpdateAllDuties()
        {
            foreach (var p in lord.ownedPawns)
                p.mindState.duty = p.RaceProps.Humanlike
                    ? new PawnDuty(CampDefOf.Council_CampLife, center, CampSite.CoreRadius)
                    : new PawnDuty(CampDefOf.Council_CampBeasts, center, CampSite.CoreRadius + 6f);
        }

        public override void LordToilTick()
        {
            // A hunt is over once the animal falls: the game's own hunt would carry the body off to the colony's
            // stores, so it ends here, and the camp fetches the body itself.
            if (lord.ticksInToil % 30 == 0)
                foreach (var p in lord.ownedPawns)
                    if (p.CurJobDef == JobDefOf.Hunt && (p.CurJob.targetA.Thing is Corpse || (p.CurJob.targetA.Thing is Pawn v && v.Dead)))
                        p.jobs.EndCurrentJob(JobCondition.Succeeded);
            // Rimfolk's record of this camp is gone (the mod's part was removed, or something broke): they just go.
            if (lord.ticksInToil % 2500 == 1250 && (CampTracker.Instance == null || !CampTracker.Instance.All.Any(c => c.lord == lord))) lord.ReceiveMemo(LordJob_Camp.MemoLeave);
        }
    }
}
