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
        public static JobDef Rimfolk_NpcThank;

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
        [Unsaved] private readonly NpcLeaving leaving = new NpcLeaving();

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
            // Their group has set off: they go with it (a thing the colony judged handed back first).
            if (job.def != NpcMeetDefOf.Rimfolk_NpcHandBack) this.FailOn(() => leaving.Now(pawn));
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
    /// (send its best talker out between them, or stay out: NpcMeetWar.SendCalmer), to send its hunters along on a hunt
    /// together (NpcMeetHunt.Join, or not this time), or to let its people go to a fair day in their free time
    /// (NpcMeetFair.LetGo, or keep to the colony's work). Only while it can still be answered.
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
                // A hunt while its hunters gather, a fair while it's open (NpcMeetHunt, NpcMeetFair).
                if (kind == MeetKind.Hunt || kind == MeetKind.Fair) return m.step == 0;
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
                if (kind == MeetKind.Hunt || kind == MeetKind.Fair)
                {
                    foreach (var o in TogetherChoices(m)) yield return o;
                    yield return Option_Postpone;
                    yield break;
                }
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
            if (kind == MeetKind.Hunt || kind == MeetKind.Fair)
            {
                DescribeTogether(facts);
                return;
            }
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

        /// <summary>Two groups' hunters gather to go after bigger game: the colony asked whether to send its own.</summary>
        internal static void AskHunt(NpcMeeting m, string a, string b, Pawn prey)
        {
            var def = NpcMeetDefOf.Rimfolk_NpcMeetLetter;
            if (def == null || m == null || prey == null) return;
            var mine = NpcMeetHunt.ColonyHunters(m.map);
            string text = W("CC_NpcHunt_Ask", a.Named("A"), b.Named("B"), NpcMeetHunt.WithArticle(prey.KindLabel).Named("GAME")).CapitalizeFirst();
            if (mine.Count > 0) text += "\n\n" + W("CC_NpcHunt_AskWho", mine.Select(c => c.LabelShort).ToCommaList(true).Named("PAWNS"));
            text += "\n\n" + W("CC_NpcHunt_AskRisk");
            var look = m.sideA.Concat(m.sideB).Where(p => p != null && p.Spawned).Cast<Thing>().Append(prey).ToList();
            var letter = (ChoiceLetter_NpcMeet)LetterMaker.MakeLetter(W("CC_NpcHunt_Label"), text, def, new LookTargets(look), m.fa);
            letter.meeting = m.id;
            letter.kind = MeetKind.Hunt;
            letter.who = m.sideA.FirstOrDefault();
            letter.other = m.sideB.FirstOrDefault();
            letter.host = a;
            letter.StartTimeout(NpcTogetherMath.GatherTicks);
            Tell.Ask(letter, m.map);
        }

        /// <summary>The groups hold a fair: the colony asked whether its people may go in their free time.</summary>
        internal static void AskFair(NpcMeeting m, string groups, List<Pawn> keepers)
        {
            var def = NpcMeetDefOf.Rimfolk_NpcMeetLetter;
            if (def == null || m == null) return;
            string text = W("CC_NpcFair_Ask", groups.Named("GROUPS")).CapitalizeFirst();
            var letter = (ChoiceLetter_NpcMeet)LetterMaker.MakeLetter(W("CC_NpcFair_Label"), text, def, new LookTargets(keepers.Where(p => p != null && p.Spawned)), m.fa);
            letter.meeting = m.id;
            letter.kind = MeetKind.Fair;
            letter.who = keepers.FirstOrDefault();
            letter.other = keepers.Skip(1).FirstOrDefault();
            letter.host = groups;
            letter.StartTimeout(Math.Max(GenDate.TicksPerHour, m.next - Find.TickManager.TicksGame));
            Tell.Ask(letter, m.map);
        }

        private IEnumerable<DiaOption> TogetherChoices(NpcMeeting m)
        {
            if (kind == MeetKind.Hunt)
            {
                var mine = NpcMeetHunt.ColonyHunters(m.map);
                if (mine.Count > 0)
                {
                    // Each answer is written in the history's answers' log.
                    yield return Answers.Recorded(new DiaOption(W("CC_NpcHunt_Send", mine.Select(c => c.LabelShort).ToCommaList(true).Named("PAWNS")))
                    {
                        action = () =>
                        {
                            Find.LetterStack.RemoveLetter(this);
                            if (!Valid || !NpcMeetHunt.Join(M, mine)) Messages.Message(W("CC_NpcHunt_Cannot"), MessageTypeDefOf.RejectInput, false);
                        },
                        resolveTree = true
                    }, this, "npcMeet", m.fa, mine[0], () => m.map);
                }
                else
                {
                    var none = new DiaOption(W("CC_NpcHunt_SendLabel"));
                    none.Disable(W("CC_NpcHunt_NoneFree"));
                    yield return none;
                }
                yield return Answers.Recorded(new DiaOption(W("CC_NpcHunt_NotThisTime"))
                {
                    action = () => Find.LetterStack.RemoveLetter(this),
                    resolveTree = true
                }, this, "npcMeet", m.fa, who, () => m.map);
                yield break;
            }
            yield return Answers.Recorded(new DiaOption(W("CC_NpcFair_Go"))
            {
                action = () =>
                {
                    Find.LetterStack.RemoveLetter(this);
                    if (Valid) NpcMeetFair.LetGo(M);
                },
                resolveTree = true
            }, this, "npcMeet", m.fa, who, () => m.map);
            yield return Answers.Recorded(new DiaOption(W("CC_NpcFair_Stay"))
            {
                action = () => Find.LetterStack.RemoveLetter(this),
                resolveTree = true
            }, this, "npcMeet", m.fa, who, () => m.map);
        }

        /// <summary>
        /// The event card: a hunt's two first hunters, the beast by its own picture, and the colony's share of the meat as a
        /// pill with the meat's own icon; a fair's stall keepers, with the number of groups and stalls beside the silver icon.
        /// </summary>
        private void DescribeTogether(EventCardFacts facts)
        {
            var m = M;
            facts.Person(who);
            facts.Person(other);
            facts.faction ??= m?.fa;
            if (m == null) return;
            if (kind == MeetKind.Hunt)
            {
                if (m.thing is Pawn prey && !prey.Destroyed)
                {
                    facts.thing = prey;
                    var meat = prey.RaceProps?.meatDef;
                    int mine = Math.Max(1, NpcMeetHunt.ColonyHunters(m.map).Count);
                    int amount = Mathf.RoundToInt(prey.GetStatValue(StatDefOf.MeatAmount));
                    int share = NpcTogetherMath.Shares(new[] { m.sideA.Count + m.sideB.Count, mine }, amount)[1];
                    if (meat != null && share > 0)
                    {
                        facts.status = W("CC_NpcHunt_Status", share.Named("COUNT"), meat.label.Named("THING"));
                        facts.statusTip = W("CC_NpcHunt_StatusTip");
                        facts.statusIcon = meat.uiIcon;
                        facts.statusColour = UiKit.Good;
                    }
                }
                return;
            }
            foreach (var p in m.sideA.Skip(2)) facts.Person(p);
            facts.thingDef = ThingDefOf.Silver;
            facts.status = W("CC_NpcFair_Status", m.keys.Count.Named("COUNT"), m.sideA.Count.Named("STALLS"));
            facts.statusTip = W("CC_NpcFair_StatusTip");
            facts.statusIcon = ThingDefOf.Silver.uiIcon;
            facts.statusColour = UiKit.Good;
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
