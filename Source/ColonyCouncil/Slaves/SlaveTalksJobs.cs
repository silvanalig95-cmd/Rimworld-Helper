using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // The warden's work of winning a slave over (Slaves/SlaveTalks.cs): the work giver, the walk over and the talk, the
    // slave stopping to listen, and the eased suppression the talks leave. Every one ends at danger.

    /// <summary>
    /// A warden's work for a slave set to be won over (the slave tab's "win over"): a talk about once a day, and the
    /// game's own suppression when it's due in between. Right after the game's own suppressing in the warden's list.
    /// </summary>
    public class WorkGiver_WinOverSlave : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!SlaveTalks.On || SlaveTalksDefOf.Rimfolk_SlaveTalk == null) return null;
            if (!ShouldTakeCareOfSlave(pawn, t, forced)) return null;
            var slave = t as Pawn;
            if (slave == null || pawn.IsSlave || !SlaveTalks.InTalks(slave) || !SlaveTalks.Free(slave)) return null;
            if (pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None) return null;
            bool talk = SlaveTalks.TalkDue(slave);
            if (!talk && !SlaveTalks.SuppressDue(slave)) return null;
            if (!pawn.CanReserve(slave, 1, -1, null, forced)) return null;
            var job = JobMaker.MakeJob(SlaveTalksDefOf.Rimfolk_SlaveTalk, slave);
            // 1: a talk (and suppression too when it's due); 0: only suppression.
            job.count = talk ? 1 : 0;
            return job;
        }
    }

    /// <summary>
    /// The warden walks over to the slave (A), who stops and faces them. A talk: four lines said in turn over their
    /// heads, worked out as it begins (SlaveTalks.Begin), then what comes of it (SlaveTalks.Talked). With only suppression
    /// due (the count 0), a short pause and the game's own suppression. Either way the slave is suppressed when it's due,
    /// and the two stand a moment for the last words to be read.
    /// </summary>
    public class JobDriver_SlaveTalk : JobDriver
    {
        private bool met, ending;
        private int talkUntil = -1;
        // The talk as it began: the step, the measure after it, and the end (a SlaveTalkEnd), applied when it ends.
        private float step, after;
        private int end;

        private Pawn Slave => job.targetA.Thing as Pawn;

        private bool Talk => job.count == 1;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport()
        {
            var x = Slave;
            if (x == null) return base.GetReport();
            string key = !Talk ? "CC_SlvT_Report_Suppress" : met ? "CC_SlvT_Report_Talking" : "CC_SlvT_Report_Going";
            return key.Translate(x.Named("SLAVE")).Resolve();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref met, "met");
            Scribe_Values.Look(ref ending, "ending");
            Scribe_Values.Look(ref talkUntil, "talkUntil", -1);
            Scribe_Values.Look(ref step, "step");
            Scribe_Values.Look(ref after, "after");
            Scribe_Values.Look(ref end, "end");
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOnMentalState(TargetIndex.A);
            this.FailOnNotAwake(TargetIndex.A);
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None);
            this.FailOn(() => !ending && !SlaveTalks.InTalks(Slave));
            this.FailOn(() => met && !ending && !SlaveTalks.Holding(Slave, pawn));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var meet = ToilMaker.MakeToil("SlaveTalkMeet");
            meet.initAction = () =>
            {
                var x = Slave;
                if (!SlaveTalks.Free(x) || !SlaveTalks.Hold(x, pawn, SlaveTalksMath.TalkTicksMax + 600))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                met = true;
                pawn.rotationTracker.FaceTarget(x);
                int ticks = SlaveTalksMath.SuppressPauseTicks;
                if (Talk)
                {
                    try
                    {
                        ticks = SlaveTalks.Begin(pawn, x, out step, out after, out var e);
                        end = (int)e;
                    }
                    catch (Exception ex)
                    {
                        CouncilLog.ErrorOnce("slave talk: its lines", ex);
                        EndJobWith(JobCondition.Errored);
                        return;
                    }
                }
                talkUntil = Find.TickManager.TicksGame + ticks;
            };
            meet.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return meet;
            var talk = ToilMaker.MakeToil("SlaveTalk");
            talk.defaultCompleteMode = ToilCompleteMode.Never;
            talk.handlingFacing = true;
            talk.socialMode = RandomSocialMode.Off;
            talk.activeSkill = () => SkillDefOf.Social;
            talk.tickIntervalAction = delta =>
            {
                var x = Slave;
                if (x != null) pawn.rotationTracker.FaceTarget(x);
                if (talkUntil < 0 || Find.TickManager.TicksGame >= talkUntil) ReadyForNextToil();
            };
            yield return talk;
            var done = ToilMaker.MakeToil("SlaveTalkEnd");
            done.initAction = () =>
            {
                ending = true;
                var x = Slave;
                try
                {
                    // together: the talk job brought the warden to the slave's side and held them there.
                    SlaveTalks.Suppress(pawn, x);
                    if (Talk) SlaveTalks.Talked(pawn, x, step, after, (SlaveTalkEnd)end);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("slave talk: its end", e);
                }
                // A little Social practice for a talk, as the game gives for its own talks with prisoners.
                if (Talk) pawn.skills?.Learn(SkillDefOf.Social, 120f);
            };
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
            var linger = ToilMaker.MakeToil("SlaveTalkLinger");
            linger.defaultCompleteMode = ToilCompleteMode.Delay;
            linger.defaultDuration = 150;
            linger.handlingFacing = true;
            linger.tickIntervalAction = delta =>
            {
                var x = Slave;
                if (x != null && x.Spawned) pawn.rotationTracker.FaceTarget(x);
            };
            yield return linger;
        }
    }

    /// <summary>The slave stops for the warden (A): stands where they are and faces them while they talk, until the warden's job with them ends.</summary>
    public class JobDriver_SlaveListen : JobDriver
    {
        private Pawn Other => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => Other != null ? "CC_SlvT_Report_Listen".Translate(Other.Named("WARDEN")).Resolve() : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !SlaveTalks.WithMe(Other, pawn));
            var stand = ToilMaker.MakeToil("SlaveListen");
            stand.defaultCompleteMode = ToilCompleteMode.Delay;
            stand.defaultDuration = Mathf.Max(300, job.count);
            stand.handlingFacing = true;
            stand.socialMode = RandomSocialMode.Off;
            stand.initAction = () => pawn.pather?.StopDead();
            stand.tickIntervalAction = delta =>
            {
                var c = Other;
                if (c != null && c.Spawned) pawn.rotationTracker.FaceTarget(c);
            };
            yield return stand;
        }
    }

    /// <summary>
    /// The talks going well (Rimfolk_SlaveTalksEasing): the slave's suppression falls more slowly, by its stage
    /// (SlaveTalksMath.EaseListening, EaseComingRound) on the game's own stat. It goes when the talks pause for long
    /// (<see cref="until"/>), when they are no longer a slave of the colony, or when the option is set to another.
    /// </summary>
    public class Hediff_SlaveTalks : HediffWithComps
    {
        /// <summary>When it goes, unless a talk keeps it.</summary>
        public int until = -1;

        public override bool ShouldRemove => base.ShouldRemove || Find.TickManager.TicksGame > until || !SlaveTalks.InTalks(pawn);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref until, "until", -1);
        }
    }
}
