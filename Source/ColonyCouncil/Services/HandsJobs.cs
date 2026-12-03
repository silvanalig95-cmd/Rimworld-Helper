using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// One of a hired crew finishing a frame of the colony's that holds all its materials (target A): the game's own
    /// construction work (the builder's speed, the material's pace, the frame's effect, the skill learnt, the game's own
    /// finishing with its quality, the building the colony's), the work counted toward their pay. As the camps' own builders,
    /// without the checks the game makes of the colony's builders that a stranger can fall foul of (work settings, what the
    /// colony forbade, an ideoligion's say); the frame reserved, so the colony's builders leave it to them meanwhile.
    /// </summary>
    public class JobDriver_HiredBuild : JobDriver, IBuildableDriver
    {
        private Frame Frame => job.GetTarget(TargetIndex.A).Thing as Frame;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public bool TryGetBuildableRect(out CellRect rect)
        {
            var f = Frame;
            rect = f != null && f.Spawned ? f.OccupiedRect() : CellRect.Empty;
            return f != null && f.Spawned;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Hired.ContractOf(pawn) == null || Frame == null || Frame.Faction != Faction.OfPlayer || !Frame.IsCompleted() || MapFacts.ThreatOn(pawn.Map));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var build = ToilMaker.MakeToil("HiredBuild");
            build.initAction = () => GenClamor.DoClamor(pawn, 15f, ClamorDefOf.Construction);
            build.tickIntervalAction = delta =>
            {
                var frame = Frame;
                if (frame == null || frame.Destroyed) return;
                pawn.skills?.Learn(SkillDefOf.Construction, 0.25f * delta);
                pawn.rotationTracker.FaceTarget(frame);
                float work = pawn.GetStatValue(StatDefOf.ConstructionSpeed) * 1.7f * delta;
                if (frame.Stuff != null) work *= frame.Stuff.GetStatValueAbstract(StatDefOf.ConstructionSpeedFactor);
                float before = frame.workDone;
                frame.workDone = Mathf.Min(frame.WorkToBuild, frame.workDone + work);
                HandsWork.Worked(pawn, frame.workDone - before);
                if (frame.workDone < frame.WorkToBuild) return;
                HandsWork.Built(pawn, frame);
                frame.CompleteConstruction(pawn);
                ReadyForNextToil();
            };
            build.WithEffect(() => Frame?.ConstructionEffect ?? EffecterDefOf.ConstructMetal, TargetIndex.A);
            build.WithProgressBar(TargetIndex.A, () => Frame == null ? 1f : Frame.PercentComplete);
            build.defaultCompleteMode = ToilCompleteMode.Delay;
            build.defaultDuration = 5000;
            build.activeSkill = () => SkillDefOf.Construction;
            build.handlingFacing = true;
            yield return build;
        }
    }

    /// <summary>A harvest hand reaping one of the colony's ripe crops (A) as the game reaps one: the plant work at their pace, the game's effect, then the yield (HandsWork.Reaped).</summary>
    public class JobDriver_HiredReap : JobDriver
    {
        private Plant Plant => job.targetA.Thing as Plant;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Plant == null || !Plant.HarvestableNow || Hired.ContractOf(pawn) == null || MapFacts.ThreatOn(pawn.Map));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            float work = Plant?.def?.plant?.harvestWork ?? 200f;
            int ticks = Mathf.Clamp(Mathf.RoundToInt(work / Mathf.Max(0.3f, pawn.GetStatValue(StatDefOf.PlantWorkSpeed))), 60, 2500);
            var reap = ToilMaker.MakeToil("HiredReap");
            reap.defaultCompleteMode = ToilCompleteMode.Delay;
            reap.defaultDuration = ticks;
            reap.handlingFacing = true;
            reap.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                pawn.skills?.Learn(SkillDefOf.Plants, 0.085f * delta);
            };
            reap.WithEffect(() => EffecterDefOf.Harvest_Plant, TargetIndex.A);
            reap.WithProgressBarToilDelay(TargetIndex.A);
            reap.activeSkill = () => SkillDefOf.Plants;
            yield return reap;
            yield return Toils_General.Do(() => HandsWork.Reaped(pawn, Plant));
        }
    }

    /// <summary>
    /// A travelling doctor tending one of the colony's own (A): first the colony's medicine fetched from its shelf (B, when
    /// they use the colony's), then over to the patient, who keeps still for it, the game's own time to tend, and the game's
    /// own tend (HandsWork.Tended). What they fetched and didn't use goes back down.
    /// </summary>
    public class JobDriver_HiredTend : JobDriver
    {
        private List<Thing> taken = new List<Thing>();

        private Pawn Patient => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)) return false;
            return !job.targetB.HasThing || pawn.Reserve(job.targetB, job, 10, 1, null, errorOnFailed);
        }

        public override string GetReport() => Patient != null ? Hands.W("CC_Work_Report_Tend", Patient.Named("OTHER")) : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Patient == null || Patient.Dead || Hired.ContractOf(pawn) == null || Patient.health?.HasHediffsNeedingTend() != true);
            AddFinishAction(_ => HandsWork.DropTaken(pawn, taken));
            if (job.targetB.HasThing)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedOrNull(TargetIndex.B);
                yield return Toils_General.Do(() =>
                {
                    var t = HandsWork.Take(pawn, job.targetB.Thing, 1);
                    if (t != null) taken.Add(t);
                });
            }
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            int ticks = Mathf.Clamp(Mathf.RoundToInt(600f / Mathf.Max(0.2f, pawn.GetStatValue(StatDefOf.MedicalTendSpeed))), 200, 3000);
            var tend = ToilMaker.MakeToil("HiredTend");
            tend.initAction = () =>
            {
                var x = Patient;
                if (x == null || x.Downed || x.InBed() || !x.Awake()) return;
                // together: the doctor is at their side; the patient keeps still for it.
                if (x.RaceProps.Humanlike) PawnUtility.ForceWait(x, ticks + 60, pawn);
                else Callers.HoldStill(x, pawn, ticks + 60);
            };
            tend.defaultCompleteMode = ToilCompleteMode.Delay;
            tend.defaultDuration = ticks;
            tend.handlingFacing = true;
            tend.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(job.targetA);
            tend.WithProgressBarToilDelay(TargetIndex.A);
            tend.activeSkill = () => SkillDefOf.Medicine;
            yield return tend;
            yield return Toils_General.Do(() => HandsWork.Tended(pawn, Patient, taken));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref taken, "taken", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                taken ??= new List<Thing>();
                taken.RemoveAll(t => t == null);
            }
        }
    }

    /// <summary>
    /// A travelling doctor doing an operation the colony asked for on a patient in bed (A, the bill on the job): the
    /// ingredients fetched from the colony's stores one by one (B's queue) into their pack, over to the patient, the bill's
    /// work begun (the patient put under where the operation asks it), the recipe's work at their operating speed, then the
    /// game's own surgery with its own risks (HandsWork.Operated). What they fetched and didn't use goes back down.
    /// </summary>
    public class JobDriver_HiredSurgery : JobDriver
    {
        private List<Thing> taken = new List<Thing>();

        private Pawn Patient => job.targetA.Thing as Pawn;

        private Bill_Medical Bill => job.bill as Bill_Medical;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)) return false;
            if (job.targetQueueB != null)
                for (int i = 0; i < job.targetQueueB.Count; i++)
                {
                    var t = job.targetQueueB[i];
                    int n = job.countQueue != null && i < job.countQueue.Count ? job.countQueue[i] : 1;
                    if (t.HasThing && !pawn.Reserve(t, job, 10, n, null, errorOnFailed)) return false;
                }
            return true;
        }

        public override string GetReport() => Patient != null ? Hands.W("CC_Work_Report_Surgery", Patient.Named("OTHER")) : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Patient == null || Patient.Dead || Bill == null || Bill.DeletedOrDereferenced || Hired.ContractOf(pawn) == null || MapFacts.ThreatOn(pawn.Map));
            AddFinishAction(_ => HandsWork.DropTaken(pawn, taken));
            if (!job.targetQueueB.NullOrEmpty())
            {
                var extract = Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B);
                yield return extract;
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedOrNull(TargetIndex.B);
                yield return Toils_General.Do(() =>
                {
                    var t = HandsWork.Take(pawn, job.targetB.Thing, Mathf.Max(1, job.count));
                    if (t != null) taken.Add(t);
                });
                yield return Toils_Jump.JumpIfHaveTargetInQueue(TargetIndex.B, extract);
            }
            this.FailOn(() => !Patient.InBed());
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var recipe = Bill?.recipe;
            float speed = recipe?.workSpeedStat != null ? Mathf.Max(0.2f, pawn.GetStatValue(recipe.workSpeedStat)) : 1f;
            int ticks = Mathf.Clamp(Mathf.RoundToInt((recipe?.WorkAmountTotal(null) ?? 1500f) / speed), 300, 15000);
            var work = ToilMaker.MakeToil("HiredSurgery");
            work.initAction = () => Bill?.Notify_BillWorkStarted(pawn);
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = ticks;
            work.handlingFacing = true;
            work.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                pawn.skills?.Learn(SkillDefOf.Medicine, 0.1f * delta);
            };
            if (recipe?.effectWorking != null) work.WithEffect(() => recipe.effectWorking, TargetIndex.A);
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.activeSkill = () => SkillDefOf.Medicine;
            yield return work;
            yield return Toils_General.Do(() => HandsWork.Operated(pawn, Patient, Bill, taken));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref taken, "taken", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                taken ??= new List<Thing>();
                taken.RemoveAll(t => t == null);
            }
        }
    }

    /// <summary>A master at the lesson's place (A), the students about them: facing the nearest, a word with one now and then, for the lesson's time.</summary>
    public class JobDriver_HiredTeach : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => Hands.W("CC_Work_Report_Teach");

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None || Hired.ContractOf(pawn) == null);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var teach = ToilMaker.MakeToil("HiredTeach");
            teach.defaultCompleteMode = ToilCompleteMode.Delay;
            teach.defaultDuration = Mathf.Max(600, job.count);
            teach.handlingFacing = true;
            teach.socialMode = RandomSocialMode.Normal;
            teach.tickIntervalAction = delta =>
            {
                var s = HandsWork.StudentNear(pawn);
                if (s == null) return;
                pawn.rotationTracker.FaceTarget(s);
                // together: the student sits a few steps from the master.
                if (pawn.IsHashIntervalTick(900, delta)) pawn.interactions?.TryInteractWith(s, InteractionDefOf.Chitchat);
            };
            yield return teach;
        }
    }

    /// <summary>
    /// A student of the colony's at the master's side (A) for the lesson: over to them, then staying by them, learning the
    /// skill as they watch and are shown (HandsWork.Learn). Ends at danger, when hunger or tiredness press, or when the master goes.
    /// </summary>
    public class JobDriver_HiredLesson : JobDriver
    {
        private Pawn Master => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport()
        {
            var skill = Hired.ContractOf(Master)?.work?.skill;
            return Master != null ? Hands.W("CC_Work_Report_Lesson", Master.Named("OTHER"), (skill?.label ?? "").Named("SKILL")) : base.GetReport();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => Master == null || Master.Dead || !Master.Spawned || Master.Map != pawn.Map || Hired.ContractOf(Master) == null);
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None || PlayOuts.NeedsPress(pawn));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var sit = ToilMaker.MakeToil("HiredLesson");
            sit.defaultCompleteMode = ToilCompleteMode.Delay;
            sit.defaultDuration = Mathf.Max(600, job.count);
            sit.FacingWhileStill();
            sit.socialMode = RandomSocialMode.Normal;
            sit.tickIntervalAction = delta =>
            {
                var m = Master;
                if (m == null) return;
                if (!pawn.Position.InHorDistOf(m.Position, 4f))
                {
                    if (!pawn.pather.Moving) pawn.pather.StartPath(m, PathEndMode.Touch);
                    return;
                }
                if (!pawn.pather.Moving) pawn.rotationTracker.FaceTarget(m);
                PawnUtility.GainComfortFromCellIfPossible(pawn, delta);
                HandsWork.Learn(m, pawn, delta);
            };
            yield return sit;
        }
    }

    /// <summary>A tamer at work on a wild animal the colony named (A): over to it, the animal kept still while they work it, then one try at taming it (HandsWork.TameTry).</summary>
    public class JobDriver_HiredTame : JobDriver
    {
        private const int Session = 1500;

        private Pawn Animal => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport() => Animal != null ? Hands.W("CC_Work_Report_Tame", Animal.Named("OTHER")) : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Animal == null || Animal.Dead || Animal.Faction != null || Animal.InMentalState || Hired.ContractOf(pawn) == null || MapFacts.ThreatOn(pawn.Map));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var work = ToilMaker.MakeToil("HiredTame");
            work.initAction = () =>
            {
                var a = Animal;
                if (a == null) return;
                a.mindState.lastAssignedInteractTime = Find.TickManager.TicksGame;
                // together: the tamer is at its side, and it stands for them while it will.
                if (!a.Downed && a.Awake()) Callers.HoldStill(a, pawn, Session + 120);
            };
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = Session;
            work.handlingFacing = true;
            work.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                if (!Animal.Position.InHorDistOf(pawn.Position, 3f))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                // together: the tamer beside the animal, speaking to it now and then (a plain word to an animal, never the game's taming talk).
                if (pawn.IsHashIntervalTick(500, delta)) pawn.interactions?.TryInteractWith(Animal, InteractionDefOf.AnimalChat);
            };
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.activeSkill = () => SkillDefOf.Animals;
            yield return work;
            yield return Toils_General.Do(() => HandsWork.TameTry(pawn, Animal));
        }
    }

    /// <summary>A tamer working one of the colony's animals (A): over to it, the animal standing for the session, the game's own training words, one step of training at the end (HandsWork.TrainTry).</summary>
    public class JobDriver_HiredTrain : JobDriver
    {
        private const int Session = 1500;

        private Pawn Animal => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport() => Animal != null ? Hands.W("CC_Work_Report_Train", Animal.Named("OTHER")) : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Animal == null || Animal.Dead || Animal.Faction != Faction.OfPlayer || Animal.Downed || Hired.ContractOf(pawn) == null || MapFacts.ThreatOn(pawn.Map));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var work = ToilMaker.MakeToil("HiredTrain");
            work.initAction = () =>
            {
                var a = Animal;
                if (a == null) return;
                a.mindState.lastAssignedInteractTime = Find.TickManager.TicksGame;
                // together: the tamer is at its side, and it stands for the session.
                Callers.HoldStill(a, pawn, Session + 120);
            };
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = Session;
            work.handlingFacing = true;
            work.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(job.targetA);
                if (!Animal.Position.InHorDistOf(pawn.Position, 2.5f))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                // together: the tamer beside the animal, giving it the game's own training words now and then.
                if (pawn.IsHashIntervalTick(500, delta)) pawn.interactions?.TryInteractWith(Animal, InteractionDefOf.TrainAttempt);
            };
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.activeSkill = () => SkillDefOf.Animals;
            yield return work;
            yield return Toils_General.Do(() => HandsWork.TrainTry(pawn, Animal));
        }
    }
}
