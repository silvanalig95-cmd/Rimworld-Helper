using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using LudeonTK;

namespace ColonyCouncil
{
    [DefOf]
    public static class NpcMeetDefOf
    {
        public static JobDef Rimfolk_NpcCall;
        public static JobDef Rimfolk_NpcHost;
        public static JobDef Rimfolk_NpcEvening;
        public static JobDef Rimfolk_NpcBuy;
        public static JobDef Rimfolk_NpcQuarrel;
        public static JobDef Rimfolk_NpcComplain;
        public static JobDef Rimfolk_NpcAccuse;
        public static JobDef Rimfolk_NpcHandBack;
        public static JobDef Rimfolk_NpcStand;
        public static JobDef Rimfolk_NpcCalm;

        /// <summary>The colony asked to judge a theft or to step into a standoff between two groups.</summary>
        public static LetterDef Rimfolk_NpcMeetLetter;

        static NpcMeetDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(NpcMeetDefOf));
    }

    /// <summary>
    /// One part of groups meeting each other (NpcMeet): walk to the cell (job target B), then stand there facing whom it
    /// is about (target A) for the job's count of ticks, talking with them now and then where it is a friendly meeting
    /// (the game's own chit-chat), and what follows once the time is up. Ends at a danger on the map for the colony, when
    /// whom it is with is gone, and like any job at a need that can't wait. A fighter's line and a colonist's talk at a
    /// standoff go on whoever falls.
    /// </summary>
    public class JobDriver_NpcMeet : JobDriver
    {
        private bool arrived;

        private Pawn Other => job.targetA.Thing as Pawn;

        /// <summary>A friendly meeting: they talk while they stand together.</summary>
        private bool Friendly =>
            job.def == NpcMeetDefOf.Rimfolk_NpcCall || job.def == NpcMeetDefOf.Rimfolk_NpcHost || job.def == NpcMeetDefOf.Rimfolk_NpcEvening || job.def == NpcMeetDefOf.Rimfolk_NpcBuy;

        /// <summary>It is about one person, and ends when they are gone.</summary>
        private bool WithOne => job.def != NpcMeetDefOf.Rimfolk_NpcStand && job.def != NpcMeetDefOf.Rimfolk_NpcCalm && job.def != NpcMeetDefOf.Rimfolk_NpcHandBack;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (pawn.Map == null) return false;
            if (job.targetB.IsValid && !job.targetB.HasThing) pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, job.targetB.Cell);
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            bool fight = job.def == NpcMeetDefOf.Rimfolk_NpcStand || job.def == NpcMeetDefOf.Rimfolk_NpcCalm;
            this.FailOn(() => pawn.Map == null || !fight && MapFacts.DangerOf(pawn.Map) != StoryDanger.None);
            if (WithOne) this.FailOn(() => Other == null || Other.Dead || !Other.Spawned || Other.Map != pawn.Map || Other.Downed);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            var stay = ToilMaker.MakeToil("NpcMeet");
            stay.initAction = () =>
            {
                arrived = true;
                NpcMeet.Arrived(pawn, job);
            };
            stay.tickIntervalAction = Stay;
            stay.defaultCompleteMode = ToilCompleteMode.Delay;
            stay.defaultDuration = Mathf.Max(60, job.count);
            stay.handlingFacing = true;
            yield return stay;
            yield return Toils_General.Do(() => NpcMeet.Done(pawn, job));
        }

        private void Stay(int delta)
        {
            if (job.targetA.IsValid && (!job.targetA.HasThing || job.targetA.Thing.Spawned)) pawn.rotationTracker.FaceTarget(job.targetA);
            if (!Friendly || !pawn.IsHashIntervalTick(450, delta)) return;
            var o = Other;
            if (o?.interactions != null && pawn.interactions != null && Together.Can(pawn, o) && pawn.interactions.CanInteractNowWith(o, InteractionDefOf.Chitchat))
                pawn.interactions.TryInteractWith(o, InteractionDefOf.Chitchat);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref arrived, "arrived");
        }
    }

    /// <summary>
    /// The colony asked about two groups on its land (NpcMeet): to judge a theft one group lays on another (side with the
    /// camp, side with the accused, stay out: NpcMeetTheft.Judge), or to step into a standoff between two peoples at war
    /// (send its best talker out between them, or stay out: NpcMeetWar.SendCalmer). Only while it can still be answered.
    /// </summary>
    public class ChoiceLetter_NpcMeet : RimfolkLetter
    {
        public int meeting = -1;
        public MeetKind kind;
        public Pawn who, other, calmer;
        public string host;

        private NpcMeeting M => NpcMeetBook.Instance?.Meeting(meeting);

        private bool Valid
        {
            get
            {
                var m = M;
                if (m == null) return false;
                return kind == MeetKind.Theft ? m.step == 3 : m.stage == StandStage.Facing;
            }
        }

        private static string W(string key, params NamedArgument[] args) => NpcMeet.W(key, args);

        /// <summary>The camp's accuser has said it to the suspect's face: the colony asked to judge.</summary>
        internal static void AskTheft(NpcMeeting m, Pawn accuser, Pawn suspect, string host, string thing)
        {
            var def = NpcMeetDefOf.Rimfolk_NpcMeetLetter;
            if (def == null || m == null || accuser == null || suspect == null) return;
            string text = W("CC_NpcMeet_TheftAsk", accuser.Named("PAWN"), suspect.Named("OTHER"), host.Named("HOST"), (m.fa?.Name ?? "?").Named("FACTION"), thing.Named("THING"))
                .CapitalizeFirst();
            var letter = (ChoiceLetter_NpcMeet)LetterMaker.MakeLetter(W("CC_NpcMeet_TheftLabel"), text, def, new LookTargets(new[] { accuser, suspect }), m.fb);
            letter.meeting = m.id;
            letter.kind = MeetKind.Theft;
            letter.who = suspect;
            letter.other = accuser;
            letter.host = host;
            letter.StartTimeout(GenDate.TicksPerDay);
            Tell.Ask(letter, m.map);
        }

        /// <summary>Two lines face each other between their fires: the colony asked whether to send someone out to talk them down.</summary>
        internal static void AskStandoff(NpcMeeting m, string a, string b, Pawn calmer)
        {
            var def = NpcMeetDefOf.Rimfolk_NpcMeetLetter;
            if (def == null || m == null) return;
            string text = W("CC_NpcMeet_StandoffAsk", a.Named("A"), b.Named("B")).CapitalizeFirst();
            if (calmer != null) text += "\n\n" + W("CC_NpcMeet_StandoffCalmer", calmer.Named("PAWN"));
            var look = m.sideA.Concat(m.sideB).Where(p => p != null && p.Spawned).ToList();
            var letter = (ChoiceLetter_NpcMeet)LetterMaker.MakeLetter(W("CC_NpcMeet_StandoffLabel"), text, def, new LookTargets(look), m.fa);
            letter.meeting = m.id;
            letter.kind = MeetKind.Standoff;
            letter.who = m.sideA.FirstOrDefault();
            letter.other = m.sideB.FirstOrDefault();
            letter.calmer = calmer;
            letter.StartTimeout(GenDate.TicksPerHour * 6);
            Tell.Ask(letter, m.map);
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly || !Valid)
                {
                    yield return Option_Close;
                    yield break;
                }
                var m = M;
                if (kind == MeetKind.Theft)
                {
                    yield return Judge(W("CC_NpcMeet_Judge_Accuser", host.Named("HOST")), TheftJudgement.Accuser, m);
                    yield return Judge(W("CC_NpcMeet_Judge_Accused", who.Named("OTHER")), TheftJudgement.Accused, m);
                    yield return Judge(W("CC_NpcMeet_StayOut"), TheftJudgement.Out, m);
                }
                else
                {
                    var c = calmer != null && !calmer.Dead && calmer.Spawned && !calmer.Downed && calmer.Map == m.map ? calmer : NpcMeetWar.Calmer(m.map);
                    if (c != null)
                    {
                        // Each answer is written in the history's answers' log.
                        yield return Answers.Recorded(new DiaOption(W("CC_NpcMeet_Calm_Send", c.Named("PAWN")))
                        {
                            action = () =>
                            {
                                Find.LetterStack.RemoveLetter(this);
                                if (!Valid || !NpcMeetWar.SendCalmer(M, c))
                                    Messages.Message(W("CC_NpcMeet_Calm_Cannot", c.Named("PAWN")), new LookTargets(c), MessageTypeDefOf.RejectInput, false);
                            },
                            resolveTree = true
                        }, this, "npcMeet", m.fa, c, () => m.map);
                    }
                    yield return Answers.Recorded(new DiaOption(W("CC_NpcMeet_StayOut"))
                    {
                        action = () => Find.LetterStack.RemoveLetter(this),
                        resolveTree = true
                    }, this, "npcMeet", m.fa, who, () => m.map);
                }
                yield return Option_Postpone;
            }
        }

        private DiaOption Judge(string label, TheftJudgement j, NpcMeeting m) =>
            Answers.Recorded(new DiaOption(label)
            {
                action = () =>
                {
                    Find.LetterStack.RemoveLetter(this);
                    var book = NpcMeetBook.Instance;
                    if (book != null && Valid) NpcMeetTheft.Judge(book, M, j);
                },
                resolveTree = true
            }, this, "npcMeet", m.fb, who, () => m.map);

        /// <summary>The event card: who is accused and who accuses, or the first of each line, and the people asking.</summary>
        public override void Describe(EventCardFacts facts)
        {
            facts.Person(who);
            facts.Person(other);
            if (kind == MeetKind.Standoff) facts.Person(calmer);
            var m = M;
            if (kind == MeetKind.Theft && m?.thing != null) facts.thing = m.thing;
            facts.faction ??= kind == MeetKind.Theft ? m?.fb : m?.fa;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref meeting, "meeting", -1);
            Scribe_Values.Look(ref kind, "kind");
            Scribe_References.Look(ref who, "who");
            Scribe_References.Look(ref other, "other");
            Scribe_References.Look(ref calmer, "calmer");
            Scribe_Values.Look(ref host, "host");
        }
    }

    /// <summary>
    /// Dev mode (Debug actions, "Rimfolk"): groups meeting each other now, past the hour's chance and the gaps: the first
    /// two groups settled on the map that can do it. What follows plays by the rules.
    /// </summary>
    public static class NpcMeetDebug
    {
        private static void Say(string text) => Messages.Message("Groups meeting: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "Groups meeting: something between two groups now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugMeet()
        {
            var options = new List<FloatMenuOption>();
            foreach (var k in NpcMeetMath.PeaceKinds.Concat(new[] { MeetKind.Standoff }))
            {
                var kind = k;
                options.Add(new FloatMenuOption(kind.ToString(), () => Force(kind)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void Force(MeetKind kind)
        {
            var map = Find.CurrentMap;
            var book = NpcMeetBook.Instance;
            if (map == null || book == null || !NpcMeet.On)
            {
                Say("off (visitors' idle hours setting).");
                return;
            }
            int now = Find.TickManager.TicksGame;
            var sides = NpcMeet.Gather(map, now);
            if (sides.Count < 2)
            {
                Say("fewer than two groups at their stay here (" + sides.Count + ").");
                return;
            }
            foreach (var g in sides)
            foreach (var h in sides)
            {
                if (g == h || h.passing) continue;
                bool atWar = g.faction != h.faction && g.faction.HostileTo(h.faction);
                if (kind == MeetKind.Standoff != atWar) continue;
                if (NpcMeet.DebugStart(book, kind, g, h, now))
                {
                    Say(kind + ": " + NpcMeet.Words(g) + " and " + NpcMeet.Words(h) + ".");
                    return;
                }
            }
            Say(kind + ": no two groups here could (" + string.Join("; ", sides.Select(s => NpcMeet.Words(s))) + ").");
        }
    }
}
