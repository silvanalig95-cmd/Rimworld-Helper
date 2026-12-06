using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Hired hands in the colony's beds as a group (Services/Hands.cs): they walk in to the colony, keep about it while they
    /// work (each choosing for themselves in the think tree, Rimfolk_HiredHandPost: the game's own fight against what comes
    /// right at them, then their own choice, JobGiver_HiredGuard), and leave when it ends; hurt by the colony on purpose or at
    /// war with it, they fight their way out. Unlike guards they never go out after raiders.
    /// </summary>
    public class LordJob_HiredHands : LordJob
    {
        public IntVec3 post;
        public int contract = -1;

        public LordJob_HiredHands()
        {
        }

        public LordJob_HiredHands(IntVec3 post, int contract)
        {
            this.post = post;
            this.contract = contract;
        }

        public override bool AddFleeToil => false;

        public override bool ShouldExistWithoutPawns => false;

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var travel = new LordToil_TravelOnErrand(post);
            graph.StartingToil = travel;
            var keep = new LordToil_HiredHands(post);
            graph.AddToil(keep);
            var leave = new LordToil_ExitMap(Pace.Errand, false, true);
            graph.AddToil(leave);
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);

            var arrived = new Transition(travel, keep);
            arrived.AddTrigger(new Trigger_Memo("TravelArrived"));
            arrived.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 6));
            graph.AddTransition(arrived);
            var goes = new Transition(travel, leave);
            goes.AddSource(keep);
            goes.AddTrigger(new Trigger_Memo(LordJob_HiredGuards.MemoLeave));
            goes.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(goes);
            // Only the colony meaning it (CampHarmMath.Scatters): never a stray shot of a fight they keep out of.
            var scatter = new Transition(travel, flee);
            scatter.AddSources(keep, leave);
            scatter.AddTrigger(new Trigger_BecamePlayerEnemy());
            scatter.AddTrigger(new Trigger_CampHarmed());
            scatter.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(scatter);
            return graph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref post, "post");
            Scribe_Values.Look(ref contract, "contract", -1);
        }
    }

    /// <summary>At work: each chooses for themselves in the think tree (Rimfolk_HiredHandPost, JobGiver_HiredGuard); their meals and beds are their own choice's.</summary>
    public class LordToil_HiredHands : LordToil
    {
        private readonly IntVec3 post;

        public LordToil_HiredHands(IntVec3 post)
        {
            this.post = post;
        }

        public override bool AllowSatisfyLongNeeds => false;

        public override void UpdateAllDuties()
        {
            if (HandsDefOf.Rimfolk_HiredHandPost == null) return;
            var at = Open(post, lord.Map);
            foreach (var p in lord.ownedPawns) p.mindState.duty = new PawnDuty(HandsDefOf.Rimfolk_HiredHandPost, at, 16f);
        }

        /// <summary>The post, or open ground near it when it is a wall or in rock (the middle of the colony's buildings can be one).</summary>
        private static IntVec3 Open(IntVec3 c, Map map)
        {
            if (map == null || !c.InBounds(map) || c.Standable(map)) return c;
            return CellFinder.TryFindRandomCellNear(c, map, 8, x => x.Standable(map) && !x.Fogged(map), out var near) ? near : c;
        }
    }

    /// <summary>
    /// Hired hands in a camp of their own (Rimfolk_Camp_HandsOnContract; Services/Hands.cs): the camps' frame gives them their
    /// fire, their huts, food off the land and the day and night of a camp; this adds the work they were hired for by day,
    /// a comrade down tended by their own at night, and their stay kept open while the contract runs (only it strikes the camp).
    /// </summary>
    public class CampWorker_HiredHands : CampWorker
    {
        private static int Now => Find.TickManager.TicksGame;

        public override void Hourly(Camp c, int hour)
        {
            var contract = Hands.ContractOfCamp(c);
            if (contract == null)
            {
                c.Leave("time");
                return;
            }
            if (c.untilTick != int.MaxValue && c.untilTick < Now + 3 * GenDate.TicksPerDay) c.untilTick = Now + 3 * GenDate.TicksPerDay;
            c.tension = 0f;
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            var contract = Hands.ContractOfCamp(c);
            if (contract == null || p.Downed) return null;
            var tend = JobGiver_HiredGuard.TendComrade(contract, p);
            if (tend != null) return tend;
            var job = HandsWork.WorkJob(contract, p);
            if (job != null && Rand.Chance(0.05f)) c.SayMoment(p, "work", 1f);
            return job;
        }

        public override Job NightJob(Camp c, Pawn p, int hour)
        {
            var contract = Hands.ContractOfCamp(c);
            if (contract == null || p.Downed) return null;
            var tend = JobGiver_HiredGuard.TendComrade(contract, p);
            if (tend != null) return tend;
            // A doctor gets up for the colony's urgent cases at night too.
            return contract.kind == HiredWork.Doctor ? HandsWork.WorkJob(contract, p) : null;
        }
    }

    /// <summary>The blueprint's (and its frame's) button: keep it for the hired builders (Services/HandsWork.cs), shown while builders for marked blueprints are hired or asked for, or it is marked.</summary>
    [HarmonyPatch(typeof(Blueprint_Build), nameof(Blueprint_Build.GetGizmos))]
    public static class Patch_HiredBuildBlueprint
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Blueprint_Build __instance) => HiredBuildMark.Add(__result, __instance);
    }

    [HarmonyPatch(typeof(Frame), nameof(Frame.GetGizmos))]
    public static class Patch_HiredBuildFrame
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Frame __instance) => HiredBuildMark.Add(__result, __instance);
    }

    public static class HiredBuildMark
    {
        public static IEnumerable<Gizmo> Add(IEnumerable<Gizmo> result, Thing t)
        {
            if (result != null)
                foreach (var g in result)
                    yield return g;
            if (!RimfolkPatches.On || t == null) yield break;
            Gizmo more = null;
            try
            {
                more = Gizmo(t);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands: the blueprint's button", e);
            }
            if (more != null) yield return more;
        }

        private static Gizmo Gizmo(Thing t)
        {
            var book = ServiceBook.Instance;
            if (book == null || t.Faction != Faction.OfPlayer || !t.Spawned) return null;
            var map = t.Map;
            bool marked = HandsWork.Marked(t);
            bool wanted = marked
                          || book.contracts.Any(c => c != null && c.Live && c.kind == HiredWork.Builders && c.home == map && c.work?.scope == BuildScope.Marked)
                          || book.requests.Any(r => r != null && r.Live && r.kind == HiredWork.Builders && r.home == map && r.work?.scope == BuildScope.Marked)
                          || Dialog_HireHands.MarkingFor(map);
            if (!wanted) return null;
            return new Command_Toggle
            {
                defaultLabel = Hands.W("CC_Work_Mark_Label"), defaultDesc = Hands.W("CC_Work_Mark_Desc"), icon = HandsUi.BuildersIcon,
                isActive = () => HandsWork.Marked(t), toggleAction = () => HandsWork.Mark(t, !HandsWork.Marked(t))
            };
        }
    }
}
