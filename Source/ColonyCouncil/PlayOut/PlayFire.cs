using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A bonfire with no fire to gather at (<see cref="PlayOut.buildFire"/>): before it starts, one of the colony carries
    /// wood out from the stores to the place in the open the colony's gatherings choose now (PlayYard.cs), lays a campfire there (the game's own)
    /// and lights it, and the gathering is held round it once it burns. When the gathering is over, the fire laid for it
    /// burns down to ash (LordJob_PlayOut.laidFire). With the wood already paid for by the answer, they lay it with what
    /// they find there. With no wood in the stores (or loose near the colony's middle), or nowhere in the open to lay it, there is no fire, and the answer's
    /// other places are tried, as before.
    /// </summary>
    public static class PlayFire
    {
        private static ThingDef Def => ThingDefOf.Campfire;

        /// <summary>The wood a campfire takes (its cost), carried out to it.</summary>
        public static int Cost => Def?.costList?.FirstOrDefault(c => c.thingDef == ThingDefOf.WoodLog)?.count ?? 20;

        /// <summary>
        /// The gathering waits for its fire: a fire is being laid, or one is set going now. False: there's a fire to
        /// gather at already (or it was laid), or none can be laid (the venue is found as before). With under
        /// <see cref="GiveUpHours"/> left before the plan would give up and the fire still not lit (the player's save:
        /// "still laying the fire"), the laying is let go and the gathering is held without it, in the open or indoors at
        /// the rec room or the table.
        /// </summary>
        public static bool Waits(PlayOut p, Pawn organizer, List<Pawn> able, int now)
        {
            var map = p.map;
            if (!p.buildFire || map == null || Def == null || p.spots == null || !p.spots.Contains(PlaySpot.Fire)) return false;
            if (p.fireLaid != null && p.fireLaid.Spawned) return false;
            if (PlaySpots.ColonyFire(map, organizer) != null) return false;
            if (p.deadline - now < GiveUpHours * PlayOutMath.TicksPerHour)
            {
                GiveUp(p);
                return false;
            }
            // Someone is out there laying it.
            if (Laying(p))
            {
                p.waitReason = "CC_Play_Why_LayingFire".Translate(p.fireBy.Named("PAWN")).Resolve();
                return true;
            }
            p.fireBy = null;
            if (!Def.IsResearchFinished || !Def.BuildableByPlayer) return false;
            var by = new[] { organizer }.Concat(able).FirstOrDefault(x => Can(x, map));
            if (by == null) return false;
            Thing wood = null;
            if (!p.firePaid)
            {
                wood = Wood(map, by);
                if (wood == null) return false;
            }
            var cell = Cell(map, by);
            if (!cell.IsValid) return false;
            var job = JobMaker.MakeJob(PlayOutDefOf.Council_PlayOutLayFire, cell, wood);
            job.count = wood != null ? Math.Min(Cost, wood.stackCount) : 1;
            // together: the fire is laid out in the open before the colony gathers round it.
            by.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            if (by.CurJob != job) return false;
            p.fireBy = by;
            p.fireCell = cell;
            Tell.Message(NewsKind.Colony, Importance.Notable, null, "CC_Play_Begin_LayFire".Translate(by.Named("PAWN")).Resolve(), new LookTargets(by), MessageTypeDefOf.NeutralEvent);
            p.waitReason = "CC_Play_Why_LayingFire".Translate(by.Named("PAWN")).Resolve();
            return true;
        }

        /// <summary>The hours before a plan would give up when a fire still not lit is let go for the colony's own fire or a room indoors.</summary>
        public const int GiveUpHours = 2;

        /// <summary>
        /// The fire is laid in the hour before the evening opens (PlayOutTracker), by whoever of those asked is free, so it
        /// burns when they come rather than being started when they should be sitting round it.
        /// </summary>
        public static void Ahead(PlayOut p)
        {
            var map = p?.map;
            if (map == null || !p.buildFire || p.fireLaid != null && p.fireLaid.Spawned || Laying(p) || PlayOuts.WhyNotNow(map, false) != null) return;
            var able = p.invited.Where(x => PlayOuts.CanTakePart(x, map) && PlayOuts.Interruptible(x)).ToList();
            if (able.Count == 0) return;
            var lead = p.organizer != null && able.Contains(p.organizer) ? p.organizer : able[0];
            try
            {
                Waits(p, lead, able, Find.TickManager.TicksGame);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("play out: a fire laid ahead", e);
            }
        }

        /// <summary>
        /// The evening running out with no fire lit: whoever was laying it stops (the wood they carried is set down), and
        /// the gathering is held without one, as a gathering (its words say no fire is lit): in the open where the colony
        /// gathers, or indoors at the rec room or the table.
        /// </summary>
        private static void GiveUp(PlayOut p)
        {
            p.buildFire = false;
            if (p.kind == PlayKind.Bonfire) p.kind = PlayKind.Gathering;
            if (Laying(p)) p.fireBy.jobs.EndCurrentJob(JobCondition.InterruptForced);
            p.fireBy = null;
            foreach (var s in new[] { PlaySpot.Rec, PlaySpot.Dining })
                if (!p.spots.Contains(s)) p.spots.Add(s);
        }

        /// <summary>The one laying the fire is still at it.</summary>
        private static bool Laying(PlayOut p) =>
            p.fireBy != null && !p.fireBy.Dead && p.fireBy.Spawned && p.fireBy.CurJobDef == PlayOutDefOf.Council_PlayOutLayFire && p.fireBy.CurJob.targetA.Cell == p.fireCell;

        /// <summary>The fire is laid and lit: the gathering it was for holds it, to let it burn down after.</summary>
        public static void Laid(Pawn by, IntVec3 cell, Thing fire)
        {
            var p = PlayOutTracker.Instance?.plays.FirstOrDefault(x => x.fireBy == by && x.fireCell == cell && x.state == PlayState.Pending);
            if (p != null) p.fireLaid = fire;
        }

        private static bool Can(Pawn x, Map map) =>
            x != null && x.Spawned && x.Map == map && !x.DevelopmentalStage.Juvenile() && x.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
            && !Beliefs.Forbids(x, Belief.Indoors);

        /// <summary>
        /// Wood from the colony's stores, the stack nearest the one who carries it, or null with too little anywhere. Wood
        /// lying loose near the colony's middle counts too: on a colony's first day (a founding, Colonies/Foundings.cs)
        /// what the caravan brought lies where it was set down, with no stockpile or home area yet.
        /// </summary>
        private static Thing Wood(Map map, Pawn by)
        {
            var def = ThingDefOf.WoodLog;
            if (def == null) return null;
            var center = TemplatePlanner.ColonyCenter(map);
            bool Ours(Thing t) => t.IsInAnyStorage() || map.areaManager.Home[t.Position] || center.IsValid && t.Position.InHorDistOf(center, LooseRadius);
            var stacks = map.listerThings.ThingsOfDef(def)
                .Where(t => t.Spawned && !t.IsForbidden(by) && Ours(t) && by.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)).ToList();
            if (stacks.Sum(t => t.stackCount) < Cost) return null;
            return stacks.OrderByDescending(t => t.stackCount >= Cost).ThenBy(t => t.Position.DistanceToSquared(by.Position)).FirstOrDefault();
        }

        /// <summary>How far from the colony's middle loose wood is still the colony's.</summary>
        private const float LooseRadius = 20f;

        /// <summary>
        /// Open ground where a campfire can go, with room to stand round it: at the place in the open the colony's
        /// gatherings choose now (PlayYard.cs, which varies from one gathering to the next), else near the colony's middle.
        /// </summary>
        public static IntVec3 Cell(Map map, Pawn by)
        {
            var yard = PlayYard.Best(map, by, true);
            if (yard.IsValid)
                foreach (var c in GenRadial.RadialCellsAround(yard, 4.9f, true))
                    if (Fits(c, map, by))
                        return c;
            var center = TemplatePlanner.ColonyCenter(map);
            foreach (var c in GenRadial.RadialCellsAround(center, 18f, true))
                if (Fits(c, map, by))
                    return c;
            return IntVec3.Invalid;
        }

        private static bool Fits(IntVec3 c, Map map, Pawn by)
        {
            if (!c.InBounds(map) || c.Roofed(map) || c.GetEdifice(map) != null || c.GetFirstItem(map) != null || c.GetZone(map) != null) return false;
            if (c.GetTerrain(map)?.IsWater ?? false) return false;
            if (!PlaySpots.Ok(c, map, by) || !GenConstruct.CanPlaceBlueprintAt(Def, c, Rot4.North, map).Accepted) return false;
            return GenAdj.CellsAdjacent8Way(new TargetInfo(c, map)).Count(x => x.InBounds(map) && x.Standable(map) && x.GetEdifice(map) == null) >= 6;
        }

        /// <summary>The campfire on its cell, burning: the wood carried out goes into it.</summary>
        public static Thing Light(Map map, IntVec3 cell, Pawn by)
        {
            if (map == null || Def == null || !cell.InBounds(map) || cell.GetEdifice(map) != null) return null;
            var fire = ThingMaker.MakeThing(Def);
            fire.SetFaction(Faction.OfPlayer);
            fire = GenSpawn.Spawn(fire, cell, map);
            var refuel = fire.TryGetComp<CompRefuelable>();
            refuel?.Refuel(refuel.Props.fuelCapacity);
            if (!QWSweep.Burn(map, cell.ToVector3Shifted(), 1.2f, QWSweepMath.EmbersLit)) FleckMaker.ThrowSmoke(cell.ToVector3Shifted(), map, 1.2f);
            Laid(by, cell, fire);
            return fire;
        }
    }

    /// <summary>
    /// Laying a fire for a gathering (PlayFire.cs): to the wood in the stores and up with it, out to the place, a while
    /// on their knees setting it and coaxing it alight, and the campfire is there, burning.
    /// </summary>
    public class JobDriver_PlayOutLayFire : JobDriver
    {
        private bool lit;

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            !job.GetTarget(TargetIndex.B).HasThing || pawn.Reserve(job.GetTarget(TargetIndex.B), job, 1, job.count, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) != StoryDanger.None);
            this.FailOn(() => !PlayOuts.CanJoin(pawn));
            AddFinishAction(cond =>
            {
                try
                {
                    if (!lit && pawn.carryTracker?.CarriedThing != null && pawn.Spawned)
                        pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("fire laying end", e);
                }
            });
            if (job.GetTarget(TargetIndex.B).HasThing)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
                yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, false, false, true);
            }
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            var lay = ToilMaker.MakeToil("PlayOutLayFire");
            lay.defaultCompleteMode = ToilCompleteMode.Delay;
            lay.defaultDuration = 500;
            lay.handlingFacing = true;
            lay.tickIntervalAction = delta =>
            {
                var cell = job.GetTarget(TargetIndex.A).Cell;
                pawn.rotationTracker.FaceCell(cell);
                if (Rand.Chance(0.04f * delta) && !QWSweep.Kindle(pawn.Map, cell.ToVector3Shifted())) FleckMaker.ThrowMicroSparks(cell.ToVector3Shifted(), pawn.Map);
            };
            lay.WithProgressBarToilDelay(TargetIndex.A);
            yield return lay;
            var done = ToilMaker.MakeToil("PlayOutFireLit");
            done.initAction = () =>
            {
                try
                {
                    var fire = PlayFire.Light(pawn.Map, job.GetTarget(TargetIndex.A).Cell, pawn);
                    lit = fire != null;
                    if (lit) AnswerHurts.Lit(pawn, AnswerWork.Fire, job.GetTarget(TargetIndex.A).Cell);
                    // The wood goes into the fire.
                    if (lit && pawn.carryTracker?.CarriedThing != null) pawn.carryTracker.DestroyCarriedThing();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("fire lit", e);
                }
            };
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lit, "lit");
        }
    }
}
