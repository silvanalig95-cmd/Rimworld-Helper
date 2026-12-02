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
    /// A courier's next job at the mailbag (or the gate): first set down what they carry for the colony (and unload the
    /// pack animal), from their place beside it, onto the cells beside the bag; then, if they came for goods, fetch the next
    /// stack from the stores, on foot (a rider gets off at the bag first, and their beast waits there); otherwise nothing
    /// (the duty's wait keeps them in their place). Never anything but the trip's own goods.
    /// </summary>
    public class JobGiver_CourierWork : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            try
            {
                return Next(pawn);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier job", e);
                return null;
            }
        }

        private static Job Next(Pawn pawn)
        {
            if (pawn == null || pawn.Downed || !pawn.RaceProps.Humanlike) return null;
            var t = CourierTracker.Instance?.TripOf(pawn);
            if (t == null || t.state != CourierState.Working || t.settled) return null;
            var map = pawn.Map;
            // Someone to take away first (they pay once they have them): the first of them goes for them.
            if (t.FetchPending)
            {
                var x = t.fetch;
                // Not while they're down or out of their mind: they wait (and in the end it's done the old way).
                if (t.Bearers.FirstOrDefault() != pawn || !CourierTracker.FetchOk(t) || x.Downed || x.InMentalState
                    || !pawn.CanReach(x, PathEndMode.Touch, Danger.Deadly)) return null;
                OnFoot(pawn, t, false, true);
                var fetch = JobMaker.MakeJob(CourierDefOf.Council_CourierFetch, x);
                fetch.locomotionUrgency = Pace.Errand;
                return fetch;
            }
            // Unloading from their place at the drop spot (onto the cells beside a mailbag), by any way in there is, however
            // cold or hot. With none at all (the player, 15 November 2026: "porters placed the material just before my killbox
            // instead of walking to the mailbag"; a wall with no door, a door they can't open), they set it down as near to
            // it as they can get, and the message says why (CourierTracker.Unload).
            bool reach = t.spot.IsValid && pawn.CanReach(t.spot, PathEndMode.ClosestTouch, Danger.Deadly);
            if (t.toUnload.Contains(pawn))
            {
                if (reach) return Drop(new LocalTargetInfo(CarrierJobs.PlaceOf(pawn, t.spot)), t.spot);
                if (t.spot.IsValid) t.shutOut = true;
                var near = t.spot.IsValid ? CarrierJobs.NearestOf(pawn, t.spot) : pawn.Position;
                return Drop(new LocalTargetInfo(near.IsValid ? near : pawn.Position), IntVec3.Invalid);
            }
            // The pack animal's load: the first of them still about unloads it, wherever it stands (by the bag, beside it).
            var beast = t.animal;
            if (beast != null && t.toUnload.Contains(beast) && beast.Spawned && !beast.Dead && beast.Map == map && t.Bearers.FirstOrDefault() == pawn
                && pawn.CanReach(beast, PathEndMode.Touch, Danger.Deadly))
                return Drop(new LocalTargetInfo(beast), reach && t.atBag ? t.spot : IntVec3.Invalid);
            if (t.Takes && !t.StillCarrying)
            {
                int left = t.LeftToTake - InHand(t, pawn);
                if (left <= 0) return null;
                var stack = Stack(t, pawn);
                if (stack == null) return null;
                OnFoot(pawn, t, true, false);
                int n = t.things.Contains(stack) ? stack.stackCount : Mathf.Min(left, stack.stackCount);
                var job = JobMaker.MakeJob(CourierDefOf.Council_CourierLoad, stack);
                job.count = n;
                job.locomotionUrgency = Pace.Errand;
                return job;
            }
            return null;
        }

        /// <summary>Set down: walk to <paramref name="at"/> (their place, or the pack animal), and set the goods down at <paramref name="down"/> (the spot) when given, else there.</summary>
        private static Job Drop(LocalTargetInfo at, IntVec3 down)
        {
            var job = JobMaker.MakeJob(CourierDefOf.Council_CourierDrop, at, down.IsValid ? new LocalTargetInfo(down) : LocalTargetInfo.Invalid);
            job.locomotionUrgency = Pace.Errand;
            return job;
        }

        /// <summary>Into the stores or to fetch someone, a rider gets off where they stand (at the bag) and goes on foot; their beast waits there (CarrierMath.OnFoot).</summary>
        private static void OnFoot(Pawn pawn, CourierTrip t, bool intoStores, bool fetching)
        {
            if (!CarrierMath.OnFoot(intoStores, fetching)) return;
            var mount = t.MountOf(pawn);
            if (mount != null) GiddyUpMounts.GetOff(pawn, mount);
        }

        /// <summary>What the others of the trip are on their way to take.</summary>
        private static int InHand(CourierTrip t, Pawn except)
        {
            int n = 0;
            foreach (var p in t.Bearers)
                if (p != except && p.CurJobDef == CourierDefOf.Council_CourierLoad && p.CurJob != null)
                    n += p.CurJob.count;
            return n;
        }

        /// <summary>
        /// The next stack to take: the trip's particular things, else the goods the trip names from the stores (stored
        /// stacks before loose ones, then what turns soonest at the heat it lies in, then the nearest to the gate); only what
        /// they may reserve and reach, and nothing the colony has forbidden.
        /// </summary>
        public static Thing Stack(CourierTrip t, Pawn pawn)
        {
            var map = pawn.Map;
            if (map == null) return null;
            bool particular = CourierStock.Particular(t);
            var cands = particular ? CourierStock.Of(t, map) : CourierStock.Of(t, map).Where(x => x != null && x.Spawned && !x.IsForbidden(Faction.OfPlayer));
            var spot = t.spot;
            // The meat about to turn goes before the meat in the freezer (the review of the open ends: the courier for the meat
            // turning in the heat took the nearest, frozen or not).
            foreach (var x in cands.OrderByDescending(x => x.IsInAnyStorage()).ThenBy(SpoilRank).ThenBy(x => x.Position.DistanceToSquared(spot)).Take(40))
            {
                if (!pawn.CanReserve(x, 1, -1, null, false)) continue;
                if (!pawn.CanReach(x, PathEndMode.ClosestTouch, Danger.Deadly)) continue;
                return x;
            }
            return null;
        }

        /// <summary>0 for a stack that is fresh and turns within days at the heat it lies in (R13LMath.Turning), else 1.</summary>
        private static int SpoilRank(Thing x)
        {
            var rot = x?.TryGetComp<CompRottable>();
            return ReviewOpenEndsMath.SpoilRank(rot != null && R13LMath.Turning(rot.Stage == RotStage.Fresh, rot.TicksUntilRotAtCurrentTemp / (float)GenDate.TicksPerDay));
        }
    }

    /// <summary>
    /// A courier walks to their place by the mailbag or the gate (or to their pack animal: target A) and sets down what is
    /// carried for the colony: on the cells beside the mailbag (target B, the spot) when there is one, else where they stand.
    /// </summary>
    public class JobDriver_CourierDrop : JobDriver
    {
        private CourierTrip Trip => CourierTracker.Instance?.TripOf(pawn);

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() =>
            job.targetA.Thing is Pawn ? "CC_Courier_Report_Unload".Translate().Resolve() : "CC_Courier_Report_Drop".Translate().Resolve();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => Trip == null || Trip.settled);
            if (job.targetA.HasThing)
            {
                this.FailOnDespawnedOrNull(TargetIndex.A);
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            }
            else yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var wait = Toils_General.Wait(90, TargetIndex.None);
            wait.handlingFacing = true;
            wait.tickIntervalAction = _ =>
            {
                if (job.targetA.HasThing) pawn.rotationTracker.FaceTarget(job.targetA);
                else if (job.targetB.IsValid) pawn.rotationTracker.FaceCell(job.targetB.Cell);
            };
            yield return wait;
            var drop = ToilMaker.MakeToil("CourierSetDown");
            drop.initAction = () =>
            {
                try
                {
                    var t = Trip;
                    var tracker = CourierTracker.Instance;
                    if (t == null || tracker == null) return;
                    var from = job.targetA.Thing as Pawn ?? pawn;
                    var at = job.targetB.IsValid ? job.targetB.Cell : job.targetA.HasThing ? from.Position : job.targetA.Cell;
                    if (!at.IsValid) at = pawn.Position;
                    tracker.Unload(t, pawn, from, at);
                    // Their own pack and the animal's, when it waits beside them.
                    if (from == pawn && t.animal != null && t.toUnload.Contains(t.animal) && t.animal.Spawned && t.animal.Map == pawn.Map
                        && t.animal.Position.InHorDistOf(pawn.Position, 8f))
                        tracker.Unload(t, null, t.animal, at);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("courier set down", e);
                }
            };
            drop.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return drop;
        }
    }

    /// <summary>A courier walks to the one they came for (a prisoner sold to them, an animal given back) and takes them along.</summary>
    public class JobDriver_CourierFetch : JobDriver
    {
        private CourierTrip Trip => CourierTracker.Instance?.TripOf(pawn);

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport()
        {
            var x = job.targetA.Thing as Pawn;
            return x != null ? "CC_Courier_Report_Fetch".Translate(x.LabelShort).Resolve() : base.GetReport();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => Trip == null || Trip.settled || !Trip.FetchPending);
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var wait = Toils_General.Wait(120, TargetIndex.A);
            yield return wait;
            var take = ToilMaker.MakeToil("CourierFetch");
            take.initAction = () =>
            {
                try
                {
                    CourierTracker.Instance?.Fetched(Trip, pawn);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("courier fetch job", e);
                }
            };
            take.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return take;
        }
    }

    /// <summary>A courier walks to a stack in the colony's stores and takes some into their pack (job.count).</summary>
    public class JobDriver_CourierLoad : JobDriver
    {
        private CourierTrip Trip => CourierTracker.Instance?.TripOf(pawn);

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, job.count, null, errorOnFailed);

        public override string GetReport()
        {
            var thing = job.targetA.Thing;
            return thing != null ? "CC_Courier_Report_Load".Translate(thing.LabelNoCount).Resolve() : base.GetReport();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => Trip == null || Trip.settled || Trip.state != CourierState.Working);
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(TargetIndex.A);
            yield return Toils_General.Wait(45, TargetIndex.A);
            var take = ToilMaker.MakeToil("CourierTake");
            take.initAction = () =>
            {
                try
                {
                    var t = Trip;
                    var thing = job.targetA.Thing;
                    if (t == null || thing == null || !thing.Spawned || pawn.inventory == null) return;
                    bool particular = t.things.Contains(thing);
                    int n = particular ? thing.stackCount : Mathf.Min(job.count, thing.stackCount, t.LeftToTake);
                    if (n <= 0) return;
                    var part = thing.SplitOff(n);
                    if (!pawn.inventory.innerContainer.TryAdd(part, true))
                    {
                        GenPlace.TryPlaceThing(part, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                        return;
                    }
                    if (particular) t.things.Remove(thing);
                    CourierTracker.Instance?.Notify_Loaded(t, pawn, n);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("courier take", e);
                }
            };
            take.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return take;
        }
    }
}
