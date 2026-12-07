using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Answers waiting to play out, and those under way. Every few seconds of game time each waiting plan looks at the
    /// hour, at danger and at who is free, and starts if it can: a gathering (<see cref="LordJob_PlayOut"/>) or a visit
    /// (<see cref="JobDriver_PlayOutVisit"/>). The player's plans go first; the colony's own (<see cref="PlayOut.routine"/>)
    /// start only when the colony's pace has room (PlayOut/Stage.cs). A plan that can't start within its hours and the
    /// wait it allows falls through: nobody has its moods (it never happened), an answer's says why, and one of the colony's
    /// own is let go without a word; a gathering kept from its evening by another one takes the next evening once. Also keeps
    /// the colony's count of gatherings (<see cref="stage"/>). Cheap when nothing is waiting (one list check every 250 ticks).
    /// </summary>
    public class PlayOutTracker : GameComponent
    {
        public List<PlayOut> plays = new List<PlayOut>();
        private int nextId = 1;

        /// <summary>Each colony's count of gatherings, its seasonal custom and the toasts waiting (PlayOut/Stage.cs).</summary>
        public List<StageColony> stage = new List<StageColony>();

        /// <summary>More than this waiting at once and the oldest gives up (it falls through).</summary>
        public const int MaxWaiting = 10;

        private static PlayOutTracker cached;
        private static Game cachedGame;

        public static PlayOutTracker Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<PlayOutTracker>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public PlayOutTracker(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
        }

        public PlayOut Get(int id)
        {
            foreach (var p in plays)
                if (p.id == id)
                    return p;
            return null;
        }

        /// <summary>The visit or lesson this colonist is on now, if any.</summary>
        public PlayOut RunningFor(Pawn pawn)
        {
            if (pawn == null) return null;
            foreach (var p in plays)
                if (p.state == PlayState.Running && (p.kind == PlayKind.Visit || p.kind == PlayKind.Lesson) && p.visitor == pawn)
                    return p;
            return null;
        }

        /// <summary>The work party, walk, vigil, search, errand or hunt this colonist is on now, if any.</summary>
        public PlayOut GroupFor(Pawn pawn)
        {
            if (pawn == null) return null;
            foreach (var p in plays)
            {
                if (p.state != PlayState.Running || !p.IsGroup) continue;
                var h = p.Hand(pawn);
                if (h != null && !h.left) return p;
            }
            return null;
        }

        /// <summary>On some other plan of an answer's right now (a visit, a lesson, another group): not to be called to this one.</summary>
        public bool BusyWith(Pawn pawn, PlayOut except)
        {
            var v = RunningFor(pawn);
            if (v != null && v != except) return true;
            var g = GroupFor(pawn);
            return g != null && g != except;
        }

        /// <summary>Work parties, walks, vigils, searches, errands and hunts under way on a map.</summary>
        public int GroupsRunning(Map map)
        {
            int n = 0;
            foreach (var p in plays)
                if (p.state == PlayState.Running && p.IsGroup && p.map == map)
                    n++;
            return n;
        }

        // ---------------- How they went, for the dilemmas page ----------------

        /// <summary>The last few that are over: whether they took place, and a word on how.</summary>
        public List<PlayResult> results = new List<PlayResult>();

        public const int MaxResults = 30;

        public PlayResult ResultOf(int id)
        {
            for (int i = results.Count - 1; i >= 0; i--)
                if (results[i].id == id)
                    return results[i];
            return null;
        }

        internal void Remember(PlayOut p, bool took)
        {
            if (p == null || ResultOf(p.id) != null) return;
            results.Add(new PlayResult { id = p.id, took = took, note = p.note });
            if (results.Count > MaxResults) results.RemoveRange(0, results.Count - MaxResults);
        }

        public PlayOut Add(PlayOut p)
        {
            p.id = nextId++;
            p.state = PlayState.Pending;
            // One of the colony's own waits up to three days for room, evening after evening (StageMath.WaitDays).
            if (p.routine) p.deadline = Math.Max(p.deadline, StageMath.RoutineDeadline(p.created));
            plays.Add(p);
            var waiting = plays.Where(x => x.state == PlayState.Pending).ToList();
            if (waiting.Count > MaxWaiting) Fallback(waiting[0], null, true);
            return p;
        }

        // ---------------- The clock ----------------

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (!Sched.Every(now, Sched.RareTicks, Sched.RarePlayOut)) return;
            using var clock = PassClock.Time(Pass.RarePlayOut);
            // Strangers fed and staying the night bed down by the wall (PlayStrangers.cs).
            PlayStrangers.Tick(now);
            // A wished-for thing tried out, and lines said in turn at a gathering under way (ColonyLife/LifeBook.cs).
            LifeBook.Tick(now);
            // The giving day's walks to the stores and to the ones the gifts are for (LifeVariety/GivingDay.cs).
            LifeVariety.Tick(now);
            // The peoples' moments waiting for their visitor at the place, or for the dark (Peoples/After/PeopleSigns.cs).
            PeopleSigns.Tick(now);
            // The colony's count of gatherings, the toasts waiting, the floor (Stage.cs).
            try
            {
                Stage.Tick(this, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("play out: the colony's pace", e);
            }
            if (plays.Count == 0) return;
            // The player's plans take the evening first; the colony's own come after, if there's room.
            foreach (var p in plays.OrderBy(x => x.routine).ToList())
            {
                try
                {
                    Step(p, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("play out " + p.kind, e);
                    Fallback(p, null, true);
                }
            }
            plays.RemoveAll(p => p.state == PlayState.Done);
        }

        private void Step(PlayOut p, int now)
        {
            if (p.state == PlayState.Done) return;
            if (p.map == null || !Find.Maps.Contains(p.map))
            {
                Fallback(p, null, true);
                return;
            }
            if (p.state == PlayState.Pending)
            {
                // Switched off meanwhile: the answer's moods, as it always was.
                if (!PlayOuts.On)
                {
                    Fallback(p, null, true);
                    return;
                }
                if (now > p.deadline)
                {
                    // Kept from its evening by another gathering: the player's plan takes the next evening, once.
                    if (!p.routine && p.collided && !p.movedOn && p.IsGathering)
                    {
                        p.movedOn = true;
                        p.collided = false;
                        p.deadline += StageMath.TicksPerDay;
                        return;
                    }
                    Fallback(p, p.waitReason, p.routine);
                    return;
                }
                // A feast's cook puts the pot on in the hours before it, and the feast waits while it's on (PlayCook.cs).
                if (PlayCook.Waits(this, p, now)) return;
                // A thing an answer says someone made is made first, at the bench, then carried over (PlayMake.cs).
                if (PlayMake.Waits(this, p, now)) return;
                int hour = GenLocalDate.HourOfDay(p.map);
                // A fire for tonight is laid in the hour before the evening opens, so it burns when they come (PlayFire.cs).
                if (p.IsGathering && p.buildFire && PlayOutMath.HoursUntil(hour, p.hourFrom, p.hourTo) == 1 && (!p.routine || Stage.Room(p.map, now)))
                    PlayFire.Ahead(p);
                if (!PlayOutMath.InHours(hour, p.hourFrom, p.hourTo)) return;
                // The colony's own wait for room in its week, and never come within a day and a half of another gathering.
                // A seat's own work (Interplay/Interplay_Seats.cs) is no gathering and waits for none.
                if (p.routine && !Interplay.IsSeatWork(p) && !Stage.Room(p.map, now))
                {
                    p.waitReason = "CC_Stage_Why_Room".Translate();
                    return;
                }
                if (p.IsGathering) TryStartGathering(p, now);
                else if (p.IsGroup) PlayGroups.TryStart(this, p, now);
                else TryStartVisit(p, now);
                return;
            }
            // The answer's risk comes partway into it: the punch at the supper, the walk-out from the table.
            if (p.risks.Count > 0 && p.started >= 0 && now - p.started >= PlayOutMath.RiskAfter(p.durationTicks)) Risks(p);
            // A snowman the words say someone built while it lasted (PlaySnow.cs).
            if (p.snowman != null && !p.snowmanDone) PlaySnow.Step(p, now);
            // A work party, a walk, a vigil, a search, an errand or a hunt: its people are on jobs of their own.
            if (p.IsGroup)
            {
                PlayGroups.Step(this, p, now);
                return;
            }
            // Under way. A gathering ends through its lord; one whose lord has gone without a word is let go.
            if (p.IsGathering)
            {
                if (now - p.started > PlayOutMath.TicksPerHour / 2 && !LordAlive(p)) Fallback(p, null, true);
                else if (now - p.started > p.durationTicks + PlayOutMath.TicksPerHour * 6) Fallback(p, null, true);
                return;
            }
            PlayDepart.Keep(p);
            var v = p.visitor;
            if (v == null || v.Dead || !(v.CurJob?.def == PlayOutDefOf.Council_PlayOutVisit))
            {
                // The job ended without telling us (a load, a mod): judged by how long it's been.
                VisitOver(p, now - p.started);
            }
        }

        private bool LordAlive(PlayOut p)
        {
            var lords = p.map?.lordManager?.lords;
            if (lords == null) return false;
            foreach (var l in lords)
                if (l?.LordJob is LordJob_PlayOut j && j.playId == p.id)
                    return true;
            return false;
        }

        // ---------------- Starting ----------------

        private void TryStartGathering(PlayOut p, int now)
        {
            var map = p.map;
            string why = PlayOuts.WhyNotNow(map, true);
            if (why != null)
            {
                p.waitReason = why;
                // Another gathering has the evening: noted, so the player's plan can take the next one (Step).
                if (MeetingAttendance.Bar(map) == MeetingAttendance.GatherBar.Gathering) p.collided = true;
                return;
            }
            p.invited.RemoveAll(x => x == null || x.Dead || x.Faction != Faction.OfPlayer);
            var able = p.invited.Where(x => PlayOuts.CanTakePart(x, map)).ToList();
            if (p.invited.Count == 0)
            {
                Fallback(p, null, true);
                return;
            }
            if (!PlayOutMath.EnoughToGather(able.Count, p.invited.Count))
            {
                p.waitReason = "CC_Play_Why_Busy".Translate();
                return;
            }
            // Words need their speaker (an apology, a reading); anything else can be led by whoever is free.
            if (p.words && p.organizer != null && !able.Contains(p.organizer))
            {
                p.waitReason = "CC_Play_Why_NotFree".Translate(p.organizer.Named("PAWN")).Resolve();
                return;
            }
            var organizer = p.organizer != null && able.Contains(p.organizer) ? p.organizer
                : able.OrderByDescending(x => x.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).First();
            organizer = SafeLead(p, organizer, able, map);
            // A bonfire with no fire to gather at: one of the colony lays and lights it first (PlayFire.cs); one not laid with
            // the evening running out is held without a fire, in the open or indoors.
            if (PlayFire.Waits(p, organizer, able, now)) return;
            if (!PlaySpots.TryFind(p, organizer, out var spot, out var where))
            {
                p.waitReason = PlayOutMath.PlaceWhyKey(PlaySpots.KeptByWeather(p, null)).Translate();
                return;
            }
            // Those the place would hurt stay away (the sun on a skin that burns, the water a thalassophobe can't bear, a
            // roof over gas they breathe out: PlaySafety.cs). "Everyone" at it means everyone who could come.
            able.RemoveAll(x => x != organizer && !PlaySafety.Safe(x, spot, map));
            int could = p.invited.Count(x => x == organizer || PlaySafety.Safe(x, spot, map));
            if (!PlayOutMath.EnoughToGather(able.Count, could))
            {
                p.waitReason = "CC_Play_Why_Busy".Translate();
                return;
            }
            // Held round the fire laid for it, which burns down when it's over.
            Thing laid = p.fireLaid != null && p.fireLaid.Spawned && spot.InHorDistOf(p.fireLaid.Position, 6f) ? p.fireLaid : null;
            var gd = PlayOutDefOf.Council_PlayOutGathering;
            // Words nobody of ours was named to say (a visiting scholar's lesson) are said by the event's stranger.
            var x = p.other;
            bool strangerSpeaks = p.words && p.organizer == null && x != null && x.Spawned && x.Map == map && !x.Dead && x.RaceProps.Humanlike
                                  && x.Faction != Faction.OfPlayer;
            var job = new LordJob_PlayOut(spot, organizer, gd, p) { laidFire = laid, stranger = strangerSpeaks ? x : null };
            int meals = -1;
            if (p.kind == PlayKind.Feast)
            {
                meals = PlaySpots.CountMeals(map);
                job.serve = meals > 0;
            }
            // Guests from outside the colony the answer asked to it come up and take a place (PlayGuests.cs).
            job.guests = PlayGuests.Resolve(p, map);
            // The toasts of life goals reached lately are raised at it, and those they're for asked to it (Stage.cs).
            Stage.Started(p);
            // A feast with guests was counted as they came (Diplomacy/Feasts.cs): its feast is not counted again.
            Stage.Began(map, LordMaker.MakeNewLord(Faction.OfPlayer, job, map, new List<Pawn> { organizer }), p.guestsFrom == PlayGuests.Feast);
            p.state = PlayState.Running;
            p.started = now;
            p.organizer = organizer;
            string begin = BeginText(p, where, meals, able.Count, laid != null ? p.fireBy : null);
            if (job.guests.Count > 0) begin += " " + "CC_Play_GuestsCome".Translate(PlayGuests.Names(job.guests)).Resolve();
            string cups = Stage.CupsAt(p);
            if (!cups.NullOrEmpty()) begin += " " + cups;
            Tell.Message(NewsKind.Colony, Importance.Notable, map, begin, new LookTargets(new TargetInfo(spot, map)), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>
        /// Who leads a gathering to its place. Anyone free may lead it but the one whose words it is; when the place it would
        /// be held at would hurt the one asked to lead (PlaySafety.cs), someone it wouldn't leads instead and they stay away,
        /// so the swim still goes to the water. The speaker of words keeps it, and the place is chosen to fit them.
        /// </summary>
        private static Pawn SafeLead(PlayOut p, Pawn organizer, List<Pawn> able, Map map)
        {
            if (p.words || PlaySafety.Of(organizer) == PlaySafety.Harm.None) return organizer;
            IntVec3 first;
            using (PlaySafety.Ignore())
                if (!PlaySpots.TryFind(p, organizer, out first, out _)) return organizer;
            if (PlaySafety.Safe(organizer, first, map)) return organizer;
            return able.Where(x => x != organizer && PlaySafety.Safe(x, first, map))
                       .OrderByDescending(x => x.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault() ?? organizer;
        }

        private static string BeginText(PlayOut p, string where, int meals, int guests, Pawn laidBy)
        {
            string label = (p.label ?? "").CapitalizeFirst();
            string key;
            switch (p.kind)
            {
                case PlayKind.Feast:
                    key = meals > 0 ? "CC_Play_Begin_Feast" : "CC_Play_Begin_Gathering";
                    break;
                case PlayKind.Bonfire:
                    key = "CC_Play_Begin_Fire";
                    break;
                case PlayKind.Toast:
                    key = p.words ? "CC_Play_Begin_Words" : "CC_Play_Begin_Toast";
                    break;
                default:
                    key = p.music ? "CC_Play_Begin_Song" : "CC_Play_Begin_Gathering";
                    break;
            }
            // A group's gathering, called by its anchor (Social/Groups/GroupHabits.cs): its people gather, not the colony.
            string text = GroupHabits.BeginText(p, where) ?? key.Translate(label, where ?? "").Resolve();
            if (p.kind == PlayKind.Feast)
            {
                var plan = PlayOutMath.PlanFeast(meals, guests);
                if (p.cooked > 0 && p.cook != null) text += " " + "CC_Play_Feast_Cooked".Translate(p.cook.Named("PAWN"), p.cooked).Resolve();
                if (plan == FeastPlan.Partial) text += " " + "CC_Play_Feast_Partial".Translate(meals).Resolve();
                else if (plan == FeastPlan.Party) text += " " + "CC_Play_Feast_None".Translate().Resolve();
            }
            // A fire laid for it (PlayFire.cs): from the stores' wood, or with what the answer set aside.
            if (laidBy != null) text += " " + (p.firePaid ? "CC_Play_Fire_LaidPaid" : "CC_Play_Fire_Laid").Translate(laidBy.Named("PAWN")).Resolve();
            // What the group is, and what its gathering does for them.
            string does = GroupHabits.Does(p);
            if (!does.NullOrEmpty()) text += " " + does;
            return text;
        }

        private void TryStartVisit(PlayOut p, int now)
        {
            var map = p.map;
            string why = PlayOuts.WhyNotNow(map, false);
            if (why != null)
            {
                p.waitReason = why;
                return;
            }
            // A lesson for a student from outside (a builder at the gate, another people's apprentice) who hasn't joined: they
            // aren't the colony's to send, so their teacher goes to them and teaches them where they are. It fell through
            // here before, every time, the answer saying the colony's teacher would go out to them.
            if (p.kind == PlayKind.Lesson && p.mode != PlayOut.Teach && p.visitor != null && !p.visitor.Dead && p.other != null && !p.other.Dead
                && RAEMath.TeachWhereTheyAre(p.visitor.Faction == Faction.OfPlayer, PlayOuts.OurPerson(p.other)))
            {
                (p.visitor, p.other) = (p.other, p.visitor);
                p.mode = PlayOut.Teach;
            }
            var v = p.visitor;
            if (v == null || v.Dead || v.Faction != Faction.OfPlayer)
            {
                Fallback(p, null, true);
                return;
            }
            // One thing at a time: a second visit for the same colonist waits for the first.
            if (RunningFor(v) != null) return;
            // Never from a meal, a bed or a rescue, nor hungry or tired enough to need seeing to, nor from another plan.
            if (!PlayOuts.CanTakePart(v, map) || !PlayOuts.Interruptible(v) || PlayOuts.NeedsPress(v) || BusyWith(v, p))
            {
                p.waitReason = "CC_Play_Why_NotFree".Translate(v.Named("PAWN")).Resolve();
                return;
            }
            LocalTargetInfo target;
            LocalTargetInfo face = LocalTargetInfo.Invalid;
            string begin;
            switch (p.to)
            {
                case PlaySpot.Grave:
                {
                    var grave = PlaySpots.GraveFor(p);
                    if (grave == null)
                    {
                        // No grave to go to: the place the answer allows instead (the open air, a long walk out), if any.
                        if (!p.spots.NullOrEmpty())
                        {
                            if (InsteadOfGrave(p, v, out target, out begin)) break;
                            p.waitReason = "CC_Play_Why_Place".Translate();
                            return;
                        }
                        Fallback(p, "CC_Play_Why_NoGrave".Translate(), false);
                        return;
                    }
                    target = grave;
                    begin = "CC_Play_Begin_Grave".Translate(v.Named("PAWN"), PlaySpots.GraveWords(grave).Named("WHERE")).Resolve();
                    break;
                }
                case PlaySpot.Camp:
                {
                    var c = PlaySpots.CampCell(map, v, p.other);
                    if (!c.IsValid)
                    {
                        if (CampTracker.PlayCamp(map, p.other) == null) Fallback(p, "CC_Play_Why_NoCamp".Translate(), false);
                        else p.waitReason = "CC_Play_Why_Place".Translate();
                        return;
                    }
                    target = c;
                    face = (CampTracker.PlayCamp(map, p.other) ?? CampTracker.VisitingAt(map))?.FireCell ?? c;
                    begin = "CC_Play_Begin_Camp".Translate(v.Named("PAWN")).Resolve();
                    break;
                }
                case PlaySpot.Walk:
                {
                    var c = PlaySpots.WalkCell(map, v);
                    if (!c.IsValid)
                    {
                        p.waitReason = "CC_Play_Why_Weather".Translate();
                        return;
                    }
                    target = c;
                    begin = "CC_Play_Begin_Walk".Translate(v.Named("PAWN")).Resolve();
                    break;
                }
                case PlaySpot.Fields:
                case PlaySpot.Water:
                case PlaySpot.Gate:
                case PlaySpot.Outdoors:
                case PlaySpot.Fire:
                case PlaySpot.Place:
                case PlaySpot.Edge:
                {
                    // Somewhere on their own for a while: the field's edge, the water, the gate, a fire, the edge of the land. When that place
                    // can't be had (no water near the colony, no fields), the next the answer allows (its orTo).
                    var c = PlaySpots.FocusCell(p, p.to, v, out string where);
                    if (!c.IsValid && p.spots != null)
                        foreach (var alt in p.spots)
                        {
                            if (alt == p.to || !DilemmaEffect_Visit.OwnPlace(alt)) continue;
                            c = PlaySpots.FocusCell(p, alt, v, out where);
                            if (!c.IsValid) continue;
                            p.to = alt;
                            break;
                        }
                    if (!c.IsValid)
                    {
                        p.waitReason = PlayOutMath.PlaceWhyKey(PlaySpots.KeptByWeather(p, new[] { p.to }.Concat(p.spots ?? new List<PlaySpot>()))).Translate();
                        return;
                    }
                    target = c;
                    begin = "CC_Play_Begin_Spot".Translate(v.Named("PAWN"), (where ?? "").Named("WHERE")).Resolve();
                    break;
                }
                default:
                {
                    var o = p.other;
                    if (o == null || o.Dead || o.Destroyed)
                    {
                        Fallback(p, null, true);
                        return;
                    }
                    if (!o.Spawned || o.Map != map)
                    {
                        p.waitReason = "CC_Play_Why_Away".Translate(o.Named("OTHER")).Resolve();
                        return;
                    }
                    if (!v.CanReach(o, PathEndMode.Touch, Danger.Some))
                    {
                        p.waitReason = "CC_Play_Why_Place".Translate();
                        return;
                    }
                    // Sat down together (PlaySit.cs): when the one visited is up and free, at a table or by a fire. In bed
                    // (or a baby), they're kept company where they are; busy, the visit waits for them a while, then keeps them company.
                    if (p.sit && p.kind == PlayKind.Visit && !o.InBed() && !o.Downed && !o.DevelopmentalStage.Baby())
                    {
                        bool late = now > p.created + (p.deadline - p.created) * 2 / 3;
                        if (PlaySit.Free(this, p, o) && PlaySit.Seats(map, v, o, p.sitBy, out var seatV, out var seatO, out var focus, p.place))
                        {
                            if (TryStartSit(p, v, o, seatV, seatO, focus, now)) return;
                        }
                        else if (!late)
                        {
                            p.waitReason = "CC_Play_Why_NotFree".Translate(o.Named("PAWN")).Resolve();
                            return;
                        }
                    }
                    target = o;
                    begin = (p.kind == PlayKind.Lesson ? p.mode == PlayOut.Teach ? "CC_Play_Begin_Teach" : "CC_Play_Begin_Lesson" : "CC_Play_Begin_Visit")
                        .Translate(v.Named("PAWN"), o.Named("OTHER"), (p.skill?.label ?? "").Named("SKILL")).Resolve();
                    break;
                }
            }
            if (!target.IsValid || (!target.HasThing && !v.CanReach(target, PathEndMode.OnCell, Danger.Some)))
            {
                p.waitReason = "CC_Play_Why_Place".Translate();
                return;
            }
            // Never to a place that would hurt them (a grave under the noon sun for a skin that burns, the water for a
            // thalassophobe, a room for gas they breathe out: PlaySafety.cs); it waits for the place to fit, or falls through.
            if (!PlaySafety.Safe(v, target.HasThing ? target.Thing.PositionHeld : target.Cell, map))
            {
                p.waitReason = "CC_Play_Why_Place".Translate();
                return;
            }
            var job = JobMaker.MakeJob(PlayOutDefOf.Council_PlayOutVisit, target, face);
            job.count = p.durationTicks;
            // Running before the job starts, so the job finds its plan from its first tick.
            p.state = PlayState.Running;
            p.started = now;
            v.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            if (v.CurJob?.def != PlayOutDefOf.Council_PlayOutVisit)
            {
                // It didn't take (something more pressing came first): try again a little later.
                p.state = PlayState.Pending;
                p.started = -1;
                return;
            }
            // A seat's own visit (the warden's hour at the camp's fire) is told as a seat's work is, not as an answer's.
            Tell.Message(NewsKind.People, Interplay.IsSeatWork(p) ? Importance.Flavor : Importance.Notable, null, begin, new LookTargets(v), MessageTypeDefOf.NeutralEvent);
            // Someone sent away sets off now, with the visitor beside them; animals led along fall in behind (PlayDepart.cs).
            PlayDepart.Started(p);
        }

        /// <summary>The two sit down together: the visitor to one seat, the one visited to the other, facing across. False if it didn't take.</summary>
        private bool TryStartSit(PlayOut p, Pawn v, Pawn o, IntVec3 seatV, IntVec3 seatO, IntVec3 focus, int now)
        {
            var job = JobMaker.MakeJob(PlayOutDefOf.Council_PlayOutVisit, seatV, focus, o);
            job.count = p.durationTicks;
            p.state = PlayState.Running;
            p.started = now;
            v.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            if (v.CurJob?.def != PlayOutDefOf.Council_PlayOutVisit)
            {
                p.state = PlayState.Pending;
                p.started = -1;
                return false;
            }
            // together: the one visited sits down across from them, with a job of their own (JobDriver_PlayOutSitWith).
            var sit = JobMaker.MakeJob(PlayOutDefOf.Council_PlayOutSitWith, seatO, v);
            sit.count = p.durationTicks + PlayOutMath.TicksPerHour / 2;
            sit.expiryInterval = -1;
            o.jobs.StartJob(sit, JobCondition.InterruptForced, null, false, true);
            string where = (p.sitBy == PlaySpot.Fire ? "CC_Play_Where_FireSide" : "CC_Play_Where_Table").Translate();
            Tell.Message(NewsKind.People, Interplay.IsSeatWork(p) ? Importance.Flavor : Importance.Notable, null, "CC_Play_Begin_SitWith".Translate(v.Named("PAWN"), o.Named("OTHER"), where.Named("WHERE")).Resolve(),
                new LookTargets(new[] { v, o }), MessageTypeDefOf.NeutralEvent);
            return true;
        }

        /// <summary>A visit to a grave with no grave to go to: the first place the answer allows instead that can be had now.</summary>
        private static bool InsteadOfGrave(PlayOut p, Pawn v, out LocalTargetInfo target, out string begin)
        {
            target = LocalTargetInfo.Invalid;
            begin = null;
            foreach (var alt in p.spots)
            {
                if (!DilemmaEffect_Visit.Instead(PlaySpot.Grave, alt)) continue;
                string where = null;
                var c = alt == PlaySpot.Walk ? PlaySpots.WalkCell(p.map, v) : PlaySpots.FocusCell(p, alt, v, out where);
                if (!c.IsValid) continue;
                p.to = alt;
                target = c;
                begin = alt == PlaySpot.Walk ? "CC_Play_Begin_Walk".Translate(v.Named("PAWN")).Resolve()
                    : "CC_Play_Begin_Spot".Translate(v.Named("PAWN"), (where ?? "").Named("WHERE")).Resolve();
                return true;
            }
            return false;
        }

        // ---------------- Ending ----------------

        /// <summary>A visit or lesson's job is over: counted if they stayed long enough, else tried again while there's time.</summary>
        public void VisitEnded(Pawn pawn, int stayed)
        {
            var p = RunningFor(pawn);
            if (p != null) VisitOver(p, stayed);
        }

        private void VisitOver(PlayOut p, int stayed)
        {
            // Walking someone back to the road is done when they've gone off it together, however short the way.
            if (PlayOutMath.VisitCounts(stayed, p.durationTicks) || PlayDepart.WalkedOff(p, stayed))
            {
                Done(p, new List<Pawn> { p.visitor, p.other }, false);
                return;
            }
            if (Find.TickManager.TicksGame < p.deadline && PlayOuts.On)
            {
                p.state = PlayState.Pending;
                p.started = -1;
                p.waitReason = "CC_Play_Why_CutShort".Translate();
                return;
            }
            Fallback(p, "CC_Play_Why_CutShort".Translate(), false);
        }

        /// <summary>A gathering is over (called by its lord). Nobody there long enough: as if it never happened.</summary>
        public void GatheringEnded(int id, List<Pawn> attended, bool early, int ate, bool fire, string label)
        {
            var p = Get(id);
            if (p == null || p.state == PlayState.Done) return;
            if (attended.NullOrEmpty())
            {
                Fallback(p, early ? "CC_Play_Why_CutShort".Translate() : "CC_Play_Why_Busy".Translate(), false);
                return;
            }
            string learned = PlayWords.Learned(p, attended);
            Done(p, attended, true);
            string name = (label ?? p.label ?? "").CapitalizeFirst();
            string text = early ? "CC_Play_End_Early".Translate(name).Resolve()
                : ate >= 0 ? "CC_Play_End_Feast".Translate(name, ate).Resolve()
                : "CC_Play_End".Translate(name).Resolve();
            // The answer's own words for it, now that it has happened (a feast says how many meals in brackets).
            if (!early) text = PlayWords.EndWords(p, text, ate >= 0 ? "CC_Play_End_Ate".Translate(ate).Resolve() : null);
            if (fire) text += " " + "CC_Play_End_Fire".Translate().Resolve();
            if (!learned.NullOrEmpty()) text += " " + learned;
            News.Post(text, new LookTargets(attended.Where(x => x != null && x.Spawned)), NewsKind.Colony, MessageTypeDefOf.PositiveEvent, Importance.Flavor);
        }

        /// <summary>It happened: the moods go to those who took part.</summary>
        internal void Done(PlayOut p, List<Pawn> took, bool gathering)
        {
            if (p.state == PlayState.Done) return;
            p.state = PlayState.Done;
            PlayCook.Clean(p);
            Risks(p);
            PlayDepart.Over(p);
            Remember(p, true);
            Stage.PlayOver(p, true);
            // What follows it (a secret said out loud at the end of the gathering called to hear it).
            PlayAfter.Run(p, true, took);
            // What those who took part remember and are talked of for (Social/Talk/SharedTimes.cs).
            SharedTimes.PlayDone(p, took);
            // A reading at it closes with those who were there (ColonyLife/Readings.cs).
            LifeBook.PlayDone(p, took);
            // A visit, a lesson or a day of rest says the answer's outcome now it has happened; gatherings and groups
            // say it in their own end message.
            if (!gathering && !p.IsGroup && !p.outcome.NullOrEmpty())
            {
                var look = (took ?? new List<Pawn> { p.visitor, p.other }).Where(x => x != null && x.Spawned).ToList();
                string learned = took != null ? PlayWords.Learned(p, took) : null;
                Tell.Minor(NewsKind.Colony, Importance.Notable, p.map, learned.NullOrEmpty() ? p.outcome : p.outcome + " " + learned, look.Count > 0 ? new LookTargets(look) : LookTargets.Invalid,
                    MessageTypeDefOf.PositiveEvent);
            }
            if (took == null)
            {
                GiveAll(p);
                return;
            }
            foreach (var m in p.moods)
            {
                if (!took.Contains(m.pawn) && !m.anyone) continue;
                try
                {
                    m.Give();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("play out mood", e);
                }
            }
        }

        /// <summary>
        /// It never happened: nobody has its moods (they were for taking part, and nobody did: the player's save showed 9
        /// of 30 plans giving them all the same), and if it was waited for, a word on why it didn't; one of the colony's
        /// own (<see cref="PlayOut.routine"/>) is let go without a word. With the setting switched off meanwhile, the
        /// answer's moods and its outcome come as answers always gave them, with nothing on the map.
        /// </summary>
        public void Fallback(PlayOut p, string why, bool quiet)
        {
            if (p == null || p.state == PlayState.Done) return;
            p.state = PlayState.Done;
            if (p.note.NullOrEmpty() && !why.NullOrEmpty()) p.note = why;
            bool off = !PlayOuts.On;
            // The colony was told this was coming (the answer's outcome waited for it): a word on why it didn't, even when
            // it would otherwise pass quietly. With the setting switched off, the outcome is told as answers always were.
            bool told = !p.outcome.NullOrEmpty() && p.map != null && Find.Maps.Contains(p.map);
            if (told && off)
            {
                Tell.Minor(NewsKind.Colony, Importance.Notable, p.map, p.outcome, null, MessageTypeDefOf.NeutralEvent);
                told = false;
            }
            if (told) quiet = false;
            if (p.routine) quiet = true;
            PlayCook.Clean(p);
            // A risk the answer ran comes all the same, as it always did; so does a departure it held back.
            Risks(p);
            PlayDepart.Over(p);
            Remember(p, false);
            Stage.PlayOver(p, false);
            if (off) GiveAll(p);
            PlayAfter.Run(p, false);
            // A work party, a walk, a vigil, a search, an errand or a hunt lets go of anyone still on it; an errand
            // that never went takes its things from the stores all the same, as the answer always did.
            if (p.IsGroup)
            {
                try
                {
                    PlayGroups.FellThrough(this, p, why, quiet);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("play out fell through " + p.kind, e);
                }
                return;
            }
            // A gathering the colony was waiting for gets a word, and so does a visit or a lesson it was told of; another
            // visit or lesson that never came about passes quietly. The answer's outcome isn't told: it didn't happen.
            if (quiet || p.label.NullOrEmpty() || !(p.IsGathering || told)) return;
            string label = p.label.CapitalizeFirst();
            string text = !p.IsGathering
                ? (why.NullOrEmpty() ? "CC_Play_FellThroughPlain".Translate(label) : "CC_Play_FellThrough".Translate(label, why)).Resolve()
                : (why.NullOrEmpty() ? "CC_Play_FallbackPlain".Translate(label) : "CC_Play_Fallback".Translate(label, why)).Resolve();
            Tell.Minor(NewsKind.Colony, Importance.Notable, p.map, text, null, MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The risks it held, now.</summary>
        private static void Risks(PlayOut p)
        {
            if (p.risks.Count == 0) return;
            var held = p.risks.ToList();
            p.risks.Clear();
            foreach (var r in held)
            {
                try
                {
                    r.Fire();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("play out risk", e);
                }
            }
        }

        private static void GiveAll(PlayOut p)
        {
            foreach (var m in p.moods)
            {
                try
                {
                    m.Give();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("play out mood", e);
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref plays, "plays", LookMode.Deep);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            Scribe_Collections.Look(ref results, "results", LookMode.Deep);
            Scribe_Collections.Look(ref stage, "stage", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (plays == null) plays = new List<PlayOut>();
                plays.RemoveAll(p => p == null || p.state == PlayState.Done);
                if (results == null) results = new List<PlayResult>();
                results.RemoveAll(r => r == null);
                // An older save has no count yet: each home starts one from now (its first week lets the colony's own through).
                stage ??= new List<StageColony>();
                stage.RemoveAll(c => c == null);
            }
        }
    }

    /// <summary>How one plan ended (kept a while for the dilemmas page, which looks after the plan itself has gone).</summary>
    public class PlayResult : IExposable
    {
        public int id;
        public bool took;
        public string note;

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref took, "took");
            Scribe_Values.Look(ref note, "note");
        }
    }
}
