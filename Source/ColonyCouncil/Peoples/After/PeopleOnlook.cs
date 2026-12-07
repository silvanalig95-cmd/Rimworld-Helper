using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// Onlookers at the peoples' work (docs/content-B1-proposals.md, proposal 10): when one of a people starts a piece of
    /// work on the colony's map worth looking at (<see cref="PeopleOnlookMath.Work"/>: a wreck stripped, a beast skinned, a
    /// mast raised, a drill, a mech tended, a road laid, a sickhouse round, something built, mended or planted), half the
    /// time up to two of the colony at leisure and one child walk over and stand watching it a while (recreation, a Doing
    /// line, one line said), a colonist who knows the trade learns a little, and the worker may say a word to one of them,
    /// which the outsiders' book keeps as a talk between the two. Standing close at a wreck or a skinning, one watch in
    /// thirty ends in a small burn or a bruise (HarmKinds.Onlook), shown with a message. The work drivers tell
    /// <see cref="Began"/> when they start; the queue is looked at on the answers' pass (PeopleSigns.Tick, every 250
    /// ticks). Nothing is kept with the game: a watch loaded halfway runs out by its own time.
    /// </summary>
    public static class PeopleOnlook
    {
        private static int Now => Find.TickManager.TicksGame;

        public const string JobName = "Rimfolk_After_Onlook", Pool = "Rimfolk_Pool_Onlook";

        private static JobDef job;

        public static JobDef Job => job ??= DefDatabase<JobDef>.GetNamedSilentFail(JobName);

        public static bool Is(Job j) => j?.def != null && j.def == Job;

        /// <summary>Work just started by one of a people, waiting for the next pass (unsaved).</summary>
        private static readonly List<(Pawn worker, Job work)> begun = new List<(Pawn, Job)>();

        /// <summary>When a people's work on a map last drew a look, by map and people (unsaved).</summary>
        private static readonly Dictionary<long, int> lastLook = new Dictionary<long, int>();

        /// <summary>One watching: whose work, what it is, when they got there, what has come of it (unsaved, by the watch job).</summary>
        private sealed class Watch
        {
            public Pawn worker;
            public Job work;
            public OnlookWork what;
            public bool child;
            public int arrived = -1;
            /// <summary>How long after arriving the worker may say their word: once the watcher's own line has been read.</summary>
            public int wordAfter = PeopleOnlookMath.WordAfterTicks;
            public bool rolled, worded;
        }

        private static readonly Dictionary<int, Watch> watches = new Dictionary<int, Watch>();

        /// <summary>The works a word was said at already (a word to one of those watching, not to each).</summary>
        private static readonly HashSet<int> spokenAt = new HashSet<int>();

        public static void Forget()
        {
            begun.Clear();
            lastLook.Clear();
            watches.Clear();
            spokenAt.Clear();
        }

        /// <summary>A people's work driver starting (its MakeNewToils): queued for the next pass when it is work to watch.</summary>
        public static void Began(Pawn worker, Job work)
        {
            try
            {
                if (Scribe.mode != LoadSaveMode.Inactive || worker == null || work?.def == null || begun.Count >= 12) return;
                if (PeopleOnlookMath.Of(work.def.defName) == null) return;
                if (worker.Faction == null || worker.Faction.IsPlayer || worker.RaceProps == null || !worker.RaceProps.Humanlike) return;
                begun.Add((worker, work));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("onlookers: a people's work begun", e);
            }
        }

        /// <summary>The answers' pass (every 250 ticks): each work begun since may draw a few of the colony to watch.</summary>
        public static void Tick(int now)
        {
            if (begun.Count == 0) return;
            var list = begun.ToList();
            begun.Clear();
            foreach (var (worker, work) in list)
            {
                try
                {
                    Crowd(worker, work, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("onlookers: a crowd", e);
                }
            }
        }

        private static void Crowd(Pawn worker, Job work, int now)
        {
            var def = Job;
            var what = PeopleOnlookMath.Of(work.def.defName);
            var map = worker.Map;
            if (def == null || what == null || map == null || !map.IsPlayerHome || !worker.Spawned || worker.Dead || worker.Downed || worker.CurJob != work) return;
            if (worker.Faction == null || worker.Faction.HostileTo(Faction.OfPlayer) || MapFacts.DangerOf(map) != StoryDanger.None) return;
            long key = (long)map.uniqueID * 1000003L + worker.Faction.loadID;
            if (lastLook.TryGetValue(key, out int last) && now - last < PeopleOnlookMath.GapHours * GenDate.TicksPerHour && now >= last) return;
            lastLook[key] = now;
            if (lastLook.Count > 60) lastLook.Clear();
            if (!Rand.Chance(PeopleOnlookMath.ComeChance)) return;
            var spot = work.targetA.IsValid && (!work.targetA.HasThing || work.targetA.Thing.Spawned) ? work.targetA.Cell : worker.Position;
            var near = map.mapPawns.FreeColonistsSpawned.Where(c => c != null && c != worker && c.Position.InHorDistOf(spot, PeopleOnlookMath.Range))
                .OrderBy(c => c.Position.DistanceToSquared(spot)).ToList();
            int grown = 0, children = 0;
            foreach (var c in near)
            {
                bool child = c.DevelopmentalStage.Juvenile();
                if (child ? children >= PeopleOnlookMath.MaxChildren : grown >= PeopleOnlookMath.MaxGrown) continue;
                if (!(child ? FreeChild(c) : NpcTogether.ColonistFree(c)) || KeepsAway(c, worker)) continue;
                if (!Send(c, worker, work, what, spot, child)) continue;
                if (child) children++;
                else grown++;
                if (grown >= PeopleOnlookMath.MaxGrown && children >= PeopleOnlookMath.MaxChildren) break;
            }
        }

        /// <summary>A child free to wander off: awake, up, not at lessons, in bed or anything the player set them to. Their hour must
        /// allow recreation, as the watch is recreation and the game ends it on the spot in a work hour (JoyTickCheckEnd).</summary>
        private static bool FreeChild(Pawn c) =>
            c.Spawned && !c.Downed && !c.Drafted && !c.InMentalState && c.Awake() && !c.InBed() && Together.FreeTime(c) && PlayOuts.Interruptible(c)
            && c.GetTimeAssignment().allowJoy
            && (c.needs?.food?.CurCategory ?? HungerCategory.Fed) < HungerCategory.Hungry;

        /// <summary>One who keeps away from strangers (shy, or thinking ill of this one) doesn't come.</summary>
        private static bool KeepsAway(Pawn c, Pawn x)
        {
            OutsiderTalk.CuriousChance(c, x, out bool shy);
            return VisitorGateMath.KeepsAway(shy, c.relations?.OpinionOf(x) ?? 0);
        }

        private static bool Send(Pawn c, Pawn worker, Job work, OnlookWork what, IntVec3 spot, bool child)
        {
            if (!c.CanReach(spot, PathEndMode.Touch, Danger.None)) return false;
            if (!AnimalTempers.CellNear(c, spot, PeopleOnlookMath.StandRadius, out var cell,
                    x => !x.InHorDistOf(spot, PeopleOnlookMath.StandMin) && !x.InHorDistOf(worker.Position, PeopleOnlookMath.StandMin))) return false;
            var j = JobMaker.MakeJob(Job, worker, cell);
            j.count = PeopleOnlookMath.WatchTicks(child, Rand.Value);
            j.expiryInterval = j.count + GenDate.TicksPerHour;
            j.checkOverrideOnExpire = true;
            j.locomotionUrgency = LocomotionUrgency.Walk;
            PeopleSigns.SetReport(j, ("CC_Onlook_Doing_" + what.topic).Translate(worker.LabelShort.Named("WORKER")).Resolve());
            watches[j.loadID] = new Watch { worker = worker, work = work, what = what, child = child };
            if (watches.Count > 30) watches.Clear();
            bool resume = c.CurJob != null && c.CurJob.def.suspendable;
            c.jobs.StartJob(j, JobCondition.InterruptForced, null, resume, true);
            if (c.CurJob == j) return true;
            watches.Remove(j.loadID);
            return false;
        }

        // ================= At the work (JobDriver_AfterWatch) =================

        /// <summary>Got there: one line from the watcher about the work, said aloud.</summary>
        public static void Arrived(Pawn p, Job j)
        {
            if (p == null || j == null || !watches.TryGetValue(j.loadID, out var w)) return;
            w.arrived = Now;
            try
            {
                if (!Speech.On) return;
                string line = Flavor.FromPool(Pool, p, null, null, w.child ? "child" : "watch", w.what.topic);
                // apart: said aloud on getting there, about the work, to nobody in particular.
                if (!line.NullOrEmpty() && Speech.Say(p, line)) w.wordAfter = Math.Max(PeopleOnlookMath.WordAfterTicks, OutsiderTalkMath.LineGap(line.Length));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("onlookers: a line on arriving", e);
            }
        }

        /// <summary>
        /// Each tick interval while they stand there: recreation, a little of the trade learned, the worker's word, the one
        /// roll for a spark or a rolled carcass. True when the watch is over (the work done and they have stood long enough).
        /// </summary>
        public static bool Watching(Pawn p, Job j, int delta)
        {
            if (p?.needs?.joy != null && j.def.joyKind != null) JoyUtility.JoyTickCheckEnd(p, delta, JoyTickFullJoyAction.None);
            // The game may have ended the watch just now (its hour no longer allows recreation): nothing more of it.
            if (p == null || p.CurJob != j) return false;
            if (!watches.TryGetValue(j.loadID, out var w) || w.arrived < 0) return false;
            int stood = Now - w.arrived;
            Learn(p, w, delta);
            if (!w.worded && stood >= w.wordAfter)
            {
                w.worded = true;
                Word(w.worker, p, w);
            }
            if (!w.rolled && stood >= PeopleOnlookMath.HurtAfterTicks)
            {
                w.rolled = true;
                Hurt(p, w);
            }
            var worker = w.worker;
            bool workGoing = worker != null && worker.Spawned && !worker.Dead && worker.CurJob == w.work;
            return !workGoing && stood >= PeopleOnlookMath.MinTicks;
        }

        public static void Ended(Job j)
        {
            if (j != null) watches.Remove(j.loadID);
        }

        private static void Learn(Pawn p, Watch w, int delta)
        {
            var def = DefDatabase<SkillDef>.GetNamedSilentFail(w.what.skill);
            var s = def != null ? p.skills?.GetSkill(def) : null;
            if (s == null || !PeopleOnlookMath.Learns(s.TotallyDisabled, s.Level, s.passion != Passion.None)) return;
            s.Learn(PeopleOnlookMath.XpPerTick * delta);
        }

        /// <summary>The worker says a word to one of those watching (one word a work), and the two are remembered as having talked.</summary>
        private static void Word(Pawn worker, Pawn p, Watch w)
        {
            try
            {
                if (worker == null || !worker.Spawned || w.work == null || spokenAt.Contains(w.work.loadID)) return;
                if (!Rand.Chance(PeopleOnlookMath.WorkerWordChance) || !Speech.On) return;
                spokenAt.Add(w.work.loadID);
                if (spokenAt.Count > 40) spokenAt.Clear();
                string line = Flavor.FromPool(Pool, worker, null, null, "worker", w.what.topic);
                // together: said to the one standing at the work (Speech.Say shows it only when the two are really together).
                if (line.NullOrEmpty() || !Speech.Say(worker, line, p)) return;
                if (!Outsiders.IsOutsider(worker)) return;
                Outsiders.Remember(p, worker, OutsiderAct.Chat, Outsiders.Note(OutsiderAct.Chat, p, ("CC_Onlook_Note_" + w.what.topic).Translate().Resolve()),
                    PeopleOnlookMath.TalkRegard, PeopleOnlookMath.TalkWarmth, setLast: false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("onlookers: the worker's word", e);
            }
        }

        /// <summary>The one roll for a small hurt standing close (a spark at a wreck, a carcass rolled at a skinning), shown with a message.</summary>
        private static void Hurt(Pawn p, Watch w)
        {
            try
            {
                string hurt = w.what.hurt;
                float chance = PeopleOnlookMath.HurtChance(hurt);
                if (chance <= 0f || !Harm.On || !Harm.SystemOn(HarmKinds.Onlook.system)) return;
                if (!Harm.Roll(p, HarmKinds.Onlook, chance)) return;
                bool burn = hurt == "burn";
                var where = burn ? Rand.Element(HurtWhere.Hand, HurtWhere.Arm) : Rand.Element(HurtWhere.Foot, HurtWhere.Leg);
                var wound = Harm.Injure(p, burn ? HurtKind.Burn : HurtKind.Bruise, where, PeopleOnlookMath.HurtLow, PeopleOnlookMath.HurtHigh, HarmKinds.Onlook);
                if (wound == null) return;
                if (burn && !QWSweep.Sparks(p.Map, p.DrawPos)) FleckMaker.ThrowMicroSparks(p.DrawPos, p.Map);
                if (!burn && !QWSweep.Dust(p.Map, p.Position, 0.6f)) FleckMaker.ThrowDustPuff(p.Position, p.Map, 0.6f);
                Notify.Message(("CC_Onlook_Hurt_" + hurt).Translate(p.Named("PAWN"), (w.worker?.LabelShort ?? "?").Named("WORKER"),
                        (wound.Part?.LabelShort ?? "").Named("PART")).Resolve().CapitalizeFirst(),
                    new LookTargets(p), MessageTypeDefOf.NegativeHealthEvent, Importance.Notable);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("onlookers: a small hurt", e);
            }
        }
    }
}
