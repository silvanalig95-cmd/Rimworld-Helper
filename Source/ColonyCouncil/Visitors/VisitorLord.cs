using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    [DefOf]
    public static class VisitorDefOf
    {
        public static DutyDef Rimfolk_VisitWait;
        public static DutyDef Rimfolk_VisitIndoors;
        public static DutyDef Rimfolk_VisitBeasts;
        public static DutyDef Rimfolk_VisitWork;
        public static JobDef Rimfolk_VisitProspect;
        public static JobDef Rimfolk_VisitGlean;
        public static JobDef Rimfolk_VisitSing;
        public static JobDef Rimfolk_VisitHunt;
        public static JobDef Rimfolk_VisitFire;
        public static JobDef Rimfolk_VisitSit;

        static VisitorDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(VisitorDefOf));
        }
    }

    /// <summary>
    /// A visit's people (and animals) as a group: they walk in to their spot, stay close to it (eating, sleeping on the
    /// ground, the animals grazing) until the visit says they're done, then walk off: back to the nearest edge, or on to
    /// the far side of the map (<see cref="exit"/>). Hurt by the colony, or their people turned hostile, they leave at
    /// once, defending themselves. Should Rimfolk's record of them be gone, they go; and after three and a half days at
    /// the spot, whatever happens, they go.
    /// </summary>
    public class LordJob_RimfolkVisit : LordJob
    {
        public int tripId = -1;
        public IntVec3 spot;
        public IntVec3 exit = IntVec3.Invalid;
        public float radius = 5f;
        /// <summary>Guests shown a corner inside for the night: they keep to it.</summary>
        public bool indoors;

        public const string MemoLeave = "VisitLeave";
        public const string MemoHurry = "VisitHurry";
        /// <summary>One of them was taken (arrested, enslaved): the rest leave at once, defending themselves.</summary>
        public const string MemoFlee = "VisitFlee";
        /// <summary>A brave one among them stands with the colony against raiders (VisitorBrave): the armed take up arms.</summary>
        public const string MemoStand = "VisitStand";
        /// <summary>The raid they stood against is over: back to their spot.</summary>
        public const string MemoStandDown = "VisitStandDown";

        public LordJob_RimfolkVisit()
        {
        }

        public LordJob_RimfolkVisit(int tripId, IntVec3 spot, IntVec3 exit, float radius, bool indoors = false)
        {
            this.tripId = tripId;
            this.spot = spot;
            this.exit = exit;
            this.radius = radius;
            this.indoors = indoors;
        }

        public override bool AddFleeToil => false;

        public override bool ShouldExistWithoutPawns => false;

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var travel = new LordToil_TravelOnErrand(spot);
            graph.StartingToil = travel;
            var here = new LordToil_VisitHere(spot, radius, tripId, indoors);
            graph.AddToil(here);
            LordToil_Travel onward = exit.IsValid ? new LordToil_TravelOnErrand(exit) : null;
            if (onward != null) graph.AddToil(onward);
            var leave = new LordToil_ExitMap(Pace.Errand, false, true);
            graph.AddToil(leave);
            var hurry = new LordToil_ExitMap(LocomotionUrgency.Jog, false, true);
            graph.AddToil(hurry);
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);
            LordToil away = onward ?? (LordToil)leave;
            int id = tripId;
            // Turning for the edge ends what they were doing (and puts down what they carried): their dead and their kill
            // are taken up again to go with them (VisitorActs).
            TransitionAction Exiting(bool hurry) => new TransitionAction_Custom(() => VisitorTracker.Instance?.Notify_Exiting(id, hurry));

            // At the spot (or near enough, after a long walk).
            var arrived = new Transition(travel, here);
            arrived.AddTrigger(new Trigger_Memo("TravelArrived"));
            arrived.AddTrigger(new Trigger_TicksPassed(VisitorMath.TicksPerHour * 6));
            graph.AddTransition(arrived);

            // Done here (the visit says so), or, should nobody ever say, three and a half days on.
            var goes = new Transition(travel, away);
            goes.AddSource(here);
            goes.AddTrigger(new Trigger_Memo(MemoLeave));
            if (onward == null) goes.AddPostAction(Exiting(false));
            graph.AddTransition(goes);
            var late = new Transition(here, away);
            late.AddTrigger(new Trigger_TicksPassed(VisitorMath.TicksPerDay * 7 / 2));
            if (onward == null) late.AddPostAction(Exiting(false));
            graph.AddTransition(late);

            // On the far side: off the map from there.
            if (onward != null)
            {
                var off = new Transition(onward, leave);
                off.AddTrigger(new Trigger_Memo("TravelArrived"));
                off.AddTrigger(new Trigger_TicksPassed(VisitorMath.TicksPerHour * 5));
                off.AddPostAction(Exiting(false));
                graph.AddTransition(off);
            }

            // Danger or bitter weather: off by the nearest way, at a jog.
            var quick = new Transition(travel, hurry);
            quick.AddSource(here);
            if (onward != null) quick.AddSource(onward);
            quick.AddSource(leave);
            quick.AddTrigger(new Trigger_Memo(MemoHurry));
            quick.AddPostAction(Exiting(true));
            graph.AddTransition(quick);

            // Hurt by the colony: they leave at once, defending themselves.
            var hurt = new Transition(travel, flee);
            hurt.AddSource(here);
            if (onward != null) hurt.AddSource(onward);
            hurt.AddSources(leave, hurry);
            hurt.AddTrigger(new Trigger_PawnHarmed(1f, true, Faction.OfPlayer, null, null));
            // An arrest carries no blow the game counts as harm.
            hurt.AddTrigger(new Trigger_Memo(MemoFlee));
            hurt.AddPostAction(new TransitionAction_Custom(() => VisitorTracker.Instance?.Notify_Harmed(id)));
            hurt.AddPostAction(new TransitionAction_WakeAll());
            hurt.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(hurt);

            // Their people turned on the colony meanwhile.
            var war = new Transition(travel, flee);
            war.AddSource(here);
            if (onward != null) war.AddSource(onward);
            war.AddSources(leave, hurry);
            war.AddTrigger(new Trigger_BecamePlayerEnemy());
            war.AddPostAction(new TransitionAction_WakeAll());
            war.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(war);

            // A raid, and a brave one among them stands with the colony rather than leave (VisitorBrave): those who carry
            // arms go after the raiders, the rest keep to their spot; back to it when the raid is over (or after half a day).
            // Added last, so a group saved before keeps its toils' places.
            var stand = new LordToil_VisitStand(spot, radius);
            graph.AddToil(stand);
            var toStand = new Transition(here, stand);
            toStand.AddTrigger(new Trigger_Memo(MemoStand));
            toStand.AddPostAction(new TransitionAction_WakeAll());
            toStand.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(toStand);
            var standDown = new Transition(stand, here);
            standDown.AddTrigger(new Trigger_Memo(MemoStandDown));
            // As a camp's stand: back once no raider is left about (the game keeps the danger high while they hunt).
            standDown.AddTrigger(new Trigger_TickCondition(() => lord?.Map != null && !CampHarm.RealThreatOn(lord.Map, lord.faction), 60));
            standDown.AddTrigger(new Trigger_TicksPassed(VisitorMath.TicksPerHour * 12));
            graph.AddTransition(standDown);
            // From the stand as from their spot: done here, the weather, their people at war with the colony. A stray shot
            // in the fight does not send them off; only the colony taking one of them does (MemoFlee).
            goes.AddSource(stand);
            quick.AddSource(stand);
            war.AddSource(stand);
            var taken = new Transition(stand, flee);
            taken.AddTrigger(new Trigger_Memo(MemoFlee));
            taken.AddPostAction(new TransitionAction_Custom(() => VisitorTracker.Instance?.Notify_Harmed(id)));
            taken.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(taken);
            return graph;
        }

        public override void Notify_PawnLost(Pawn p, PawnLostCondition condition)
        {
            base.Notify_PawnLost(p, condition);
            VisitorTracker.Instance?.Notify_Lost(tripId, p, condition);
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref tripId, "tripId", -1);
            Scribe_Values.Look(ref spot, "spot");
            Scribe_Values.Look(ref exit, "exit", IntVec3.Invalid);
            Scribe_Values.Look(ref radius, "radius", 5f);
            Scribe_Values.Look(ref indoors, "indoors");
        }
    }

    /// <summary>
    /// Standing with the colony against raiders (VisitorBrave): the grown among them who carry arms and will fight go after
    /// the raiders (the game's own hunting of enemies, as a camp's stand); the rest, and their animals, keep to their spot.
    /// </summary>
    public class LordToil_VisitStand : LordToil_HuntEnemies
    {
        private readonly IntVec3 spot;
        private readonly float radius;

        public LordToil_VisitStand(IntVec3 spot, float radius) : base(spot)
        {
            this.spot = spot;
            this.radius = radius;
        }

        public override IntVec3 FlagLoc => spot;

        public static bool Fights(Pawn p) =>
            p != null && p.RaceProps.Humanlike && !p.DevelopmentalStage.Juvenile() && p.equipment?.Primary != null && !p.WorkTagIsDisabled(WorkTags.Violent);

        public override void UpdateAllDuties()
        {
            base.UpdateAllDuties();
            foreach (var p in lord.ownedPawns)
                if (!Fights(p))
                    p.mindState.duty = p.RaceProps.Humanlike ? new PawnDuty(VisitorDefOf.Rimfolk_VisitWait, spot, radius) : new PawnDuty(VisitorDefOf.Rimfolk_VisitBeasts, spot, radius + 4f);
        }
    }

    /// <summary>
    /// At their spot: the people keep close to it, eating what they brought, doing the work they came for (the visit's
    /// work, VisitorWork) and sleeping on the ground when they're tired or night comes; the animals graze and rest
    /// around it.
    /// </summary>
    public class LordToil_VisitHere : LordToil
    {
        private readonly IntVec3 spot;
        private readonly float radius;
        private readonly int tripId;
        private readonly bool indoors;

        public LordToil_VisitHere(IntVec3 spot, float radius, int tripId, bool indoors)
        {
            this.spot = spot;
            this.radius = radius;
            this.tripId = tripId;
            this.indoors = indoors;
        }

        public override IntVec3 FlagLoc => spot;

        public override bool AllowSatisfyLongNeeds => true;

        public override bool AllowRestingInBed => false;

        public override void UpdateAllDuties()
        {
            bool works = !indoors && !(VisitorTracker.Instance?.Get(tripId)?.work).NullOrEmpty();
            foreach (var p in lord.ownedPawns)
                p.mindState.duty = p.RaceProps.Humanlike
                    ? new PawnDuty(indoors ? VisitorDefOf.Rimfolk_VisitIndoors : works ? VisitorDefOf.Rimfolk_VisitWork : VisitorDefOf.Rimfolk_VisitWait, spot, radius)
                    : new PawnDuty(VisitorDefOf.Rimfolk_VisitBeasts, spot, radius + 4f);
        }

        public override void LordToilTick()
        {
            // A hunter's beast has fallen: the hunt ends there, before the game's own hunt carries the body off to the
            // colony's stores, and the body is theirs to dress (VisitorHunt).
            if (lord.ticksInToil % 30 == 0) VisitorHunt.EndKills(lord, tripId);
            // Rimfolk's record of this visit is gone (the mod's part removed, or something broke): they just go.
            if (lord.ticksInToil % 2500 == 1700 && VisitorTracker.Instance?.Get(tripId)?.lord != lord) lord.ReceiveMemo(LordJob_RimfolkVisit.MemoLeave);
        }
    }
}
