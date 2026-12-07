using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    [DefOf]
    public static class NpcTogetherDefOf
    {
        public static JobDef Rimfolk_NpcHuntGather;
        public static JobDef Rimfolk_NpcHunt;
        public static JobDef Rimfolk_NpcHuntDress;
        public static JobDef Rimfolk_NpcHuntWait;
        public static JobDef Rimfolk_NpcFairStall;
        public static JobDef Rimfolk_NpcFairVisit;
        public static JobDef Rimfolk_NpcFairGame;
        public static JobDef Rimfolk_NpcJoinIn;

        static NpcTogetherDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(NpcTogetherDefOf));
    }

    /// <summary>Starting the next part of a hunt or a fair for someone, safely from inside one of their own job's steps.</summary>
    internal static class NpcTogether
    {
        /// <summary>The one whose job step is running now (their job is ending): their next part is queued, not forced.</summary>
        internal static Pawn InToil;

        internal static void Start(Pawn p, Job job)
        {
            if (p?.jobs == null || job == null) return;
            if (p == InToil) p.jobs.jobQueue.EnqueueFirst(job);
            else p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
        }

        internal static void Stop(Pawn p, JobCondition c)
        {
            if (p?.jobs == null || p == InToil || p.CurJob == null) return;
            p.jobs.EndCurrentJob(c);
        }

        internal static void Step(Pawn p, Action act, string what)
        {
            var was = InToil;
            InToil = p;
            try
            {
                act();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups together: " + what, e);
            }
            finally
            {
                InToil = was;
            }
        }

        /// <summary>One of the colony's people at their leisure now: their recreation hours, awake and up, not called to anything.</summary>
        internal static bool ColonistFree(Pawn c) =>
            c != null && c.Spawned && c.IsColonist && !c.Downed && !c.Drafted && !c.InMentalState && c.Awake() && c.jobs != null
            && c.timetable?.CurrentAssignment == TimeAssignmentDefOf.Joy && !(c.CurJob?.playerForced ?? false)
            && (c.CurJob == null || c.CurJobDef.joyKind != null || c.CurJobDef == JobDefOf.Wait_Wander || c.CurJobDef == JobDefOf.GotoWander || c.CurJobDef == JobDefOf.Wait)
            && (c.needs?.food?.CurCategory ?? HungerCategory.Fed) < HungerCategory.Hungry;
    }

    /// <summary>
    /// One of a group whose group has set off (Outsiders.Leaving: its duty or its lord's step is the way out), looked at once a
    /// second rather than every tick: what they were at with another group ends, and they go with their own. Never the
    /// colony's own.
    /// </summary>
    internal sealed class NpcLeaving
    {
        private int at = -1;
        private bool leaving;

        public bool Now(Pawn p)
        {
            if (p == null || p.Faction == null || p.Faction.IsPlayer) return false;
            int now = Find.TickManager.TicksGame;
            if (at < 0 || now - at >= 60 || now < at)
            {
                at = now;
                leaving = Outsiders.Leaving(p);
            }
            return leaving;
        }
    }

    /// <summary>
    /// A part of a hunt together or a fair day that is walked to and stood at (NpcMeetHunt, NpcMeetFair): walk to the cell
    /// (target B), then stand there facing what it is about (target A: the game, the kill, the fair's middle, the other
    /// player) for the job's count of ticks, talking now and then with whoever of another group stands by (the game's own
    /// chit-chat), a colonist's recreation counting as it goes; and what follows once the time is up. Dressing a kill goes
    /// to it and works on it with the game's own butchering effect. Ends at a danger on the map, and like any job at a need
    /// that can't wait.
    /// </summary>
    public class JobDriver_NpcTogether : JobDriver
    {
        private static EffecterDef butcher, poker;
        private static bool looked;
        [Unsaved] private readonly NpcLeaving leaving = new NpcLeaving();

        private Pawn Other => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (pawn.Map == null) return false;
            if (job.targetB.IsValid && !job.targetB.HasThing) pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, job.targetB.Cell);
            return true;
        }

        private static void Look()
        {
            if (looked) return;
            looked = true;
            butcher = DefDatabase<EffecterDef>.GetNamedSilentFail("ButcherFlesh");
            poker = DefDatabase<EffecterDef>.GetNamedSilentFail("PlayPoker");
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Look();
            var d = job.def;
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None);
            // Their group has set off: they go with it.
            this.FailOn(() => leaving.Now(pawn));
            // A stall keeper called away by their group's leaving packs the wares they set out (the fair's close does it otherwise).
            if (d == NpcTogetherDefOf.Rimfolk_NpcFairStall) AddFinishAction(c => NpcTogether.Step(pawn, () => NpcMeetFair.StallLeft(pawn), "a stall left"));
            if (d == NpcTogetherDefOf.Rimfolk_NpcHuntDress)
            {
                this.FailOnDespawnedOrNull(TargetIndex.A);
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
                var work = ToilMaker.MakeToil("NpcHuntDress");
                work.defaultCompleteMode = ToilCompleteMode.Delay;
                work.defaultDuration = Mathf.Max(300, job.count);
                work.handlingFacing = true;
                work.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(job.targetA);
                if (butcher != null) work.WithEffect(butcher, TargetIndex.A);
                work.WithProgressBarToilDelay(TargetIndex.A);
                yield return work;
                yield return Toils_General.Do(() => NpcTogether.Step(pawn, () => NpcMeetHunt.Dressed(pawn, job), "a kill dressed"));
                yield break;
            }
            if (d == NpcTogetherDefOf.Rimfolk_NpcFairGame) this.FailOn(() => Other == null || Other.Dead || !Other.Spawned || Other.Downed || Other.Map != pawn.Map);
            if (d == NpcTogetherDefOf.Rimfolk_NpcHuntWait) this.FailOn(() => !job.targetA.HasThing || job.targetA.Thing.Destroyed || !job.targetA.Thing.Spawned);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            var stay = ToilMaker.MakeToil("NpcTogether");
            stay.initAction = () => NpcTogether.Step(pawn, () => Arrived(d), "arriving");
            stay.tickIntervalAction = Stay;
            stay.defaultCompleteMode = ToilCompleteMode.Delay;
            stay.defaultDuration = Mathf.Max(60, job.count);
            stay.handlingFacing = true;
            stay.socialMode = RandomSocialMode.SuperActive;
            if (d == NpcTogetherDefOf.Rimfolk_NpcFairGame && poker != null) stay.WithEffect(poker, TargetIndex.A);
            yield return stay;
            yield return Toils_General.Do(() => NpcTogether.Step(pawn, () => Done(d), "done"));
        }

        private void Arrived(JobDef d)
        {
            if (d == NpcTogetherDefOf.Rimfolk_NpcHuntGather)
            {
                if (Rand.Chance(0.4f)) NpcMeet.Say(pawn, "huntGather");
            }
            else if (d == NpcTogetherDefOf.Rimfolk_NpcFairStall) NpcMeetFair.StallArrived(pawn, job);
            else if (d == NpcTogetherDefOf.Rimfolk_NpcFairVisit) NpcMeetFair.VisitArrived(pawn, job);
            else if (d == NpcTogetherDefOf.Rimfolk_NpcFairGame)
            {
                if (Rand.Chance(0.5f)) NpcMeet.SayTo(pawn, Other, "fairGame");
            }
            else if (d == NpcTogetherDefOf.Rimfolk_NpcJoinIn) NpcMeet.Say(pawn, "feastJoin");
        }

        private void Done(JobDef d)
        {
            if (d == NpcTogetherDefOf.Rimfolk_NpcHuntGather) NpcMeetHunt.Gathered(pawn);
            else if (d == NpcTogetherDefOf.Rimfolk_NpcFairGame) NpcMeetFair.Played(pawn, Other);
        }

        private void Stay(int delta)
        {
            if (job.targetA.IsValid && (!job.targetA.HasThing || job.targetA.Thing.Spawned)) pawn.rotationTracker.FaceTarget(job.targetA);
            // A colonist's (or a visitor's) recreation counts while they are at it.
            if (job.def.joyKind != null && pawn.needs?.joy != null) JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);
            if (!pawn.IsHashIntervalTick(500, delta) || pawn.interactions == null) return;
            var o = Other ?? Beside();
            if (o?.interactions != null && Together.Can(pawn, o) && pawn.interactions.CanInteractNowWith(o, InteractionDefOf.Chitchat))
                pawn.interactions.TryInteractWith(o, InteractionDefOf.Chitchat);
        }

        /// <summary>Someone standing by: of another group first, else anyone awake close at hand.</summary>
        private Pawn Beside()
        {
            var map = pawn.Map;
            if (map == null) return null;
            var lord = pawn.GetLord();
            Pawn any = null;
            foreach (var c in GenRadial.RadialCellsAround(pawn.Position, 4f, false))
            {
                if (!c.InBounds(map)) continue;
                var o = c.GetFirstPawn(map);
                if (o == null || o == pawn || o.RaceProps?.Humanlike != true || o.Downed || !o.Awake() || o.HostileTo(pawn)) continue;
                if (o.GetLord() != lord || o.Faction != pawn.Faction) return o;
                any ??= o;
            }
            return any;
        }
    }

    /// <summary>
    /// One hunter's part in a hunt together (NpcMeetHunt): the game's own way to shoot at game (a cast position in range,
    /// the attack with their weapon, closer in once it is down, until it is dead), never at anyone else on the line of
    /// fire. Ends when the beast falls or is gone, after a long chase, or when it runs onto the colony's ground; what
    /// follows is the hunt's.
    /// </summary>
    public class JobDriver_NpcHunt : JobDriver
    {
        private int begun = -1;
        [Unsaved] private readonly NpcLeaving leaving = new NpcLeaving();

        private Pawn Prey => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            if (begun < 0) begun = Find.TickManager.TicksGame;
            this.FailOn(() => Find.TickManager.TicksGame - begun > NpcTogetherMath.ChaseTicks);
            // Their group has set off: they go with it.
            this.FailOn(() => leaving.Now(pawn));
            this.FailOn(() =>
            {
                var p = Prey;
                if (p == null || !p.Spawned) return false;
                var home = p.Map?.areaManager?.Home;
                return home != null && home[p.Position];
            });
            var done = Toils_General.Do(() => NpcTogether.Step(pawn, () => NpcMeetHunt.ChaseOver(pawn, job), "a hunt's chase over"));
            yield return Toils_Combat.TrySetJobToUseAttackVerb(TargetIndex.A);
            var gotoCast = Toils_Combat.GotoCastPosition(TargetIndex.A, TargetIndex.None, true, 0.95f).JumpIfDespawnedOrNull(TargetIndex.A, done);
            yield return gotoCast;
            var hittable = Toils_Jump.JumpIfTargetNotHittable(TargetIndex.A, gotoCast);
            yield return hittable;
            // Down but not dead: in close to finish it, as the game's own hunters do.
            yield return Toils_Jump.JumpIf(gotoCast, () => Prey != null && Prey.Spawned && Prey.Downed && !pawn.Position.InHorDistOf(Prey.Position, 2.5f));
            yield return Toils_Combat.CastVerb(TargetIndex.A, false).JumpIfDespawnedOrNull(TargetIndex.A, done);
            yield return Toils_Jump.JumpIfTargetDespawnedOrNull(TargetIndex.A, done);
            yield return Toils_Jump.Jump(hittable);
            yield return done;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref begun, "begun", -1);
        }
    }
}
