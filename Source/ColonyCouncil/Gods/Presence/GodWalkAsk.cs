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
    /// Going to a walking god (docs/gods-walking.md, point 3): right-click a shown god with a colonist selected to kneel before
    /// it, bring it an offering of its liking from the stores (Offerings.Pick, the full mod pool by kind), ask it to heal
    /// someone hurt or sick, or ask it a question. The colonist walks out to it, it stands still for them, and it answers as
    /// the map shows: its blessing, something of its own left beside them, an inspiration of its kind, the one asked for
    /// eased, its words, or it does not look at them, turns its back, or (scorned, in a black temper) rears up so they run.
    /// The answer is a mood, a line in the news and the colony's book (GodsOnMapWords.Saw); an offering it takes goes in the
    /// book's gifts (GodLore.Gave). It answers three a day; each colonist may ask once a day.
    /// </summary>
    public static class GodWalkAsk
    {
        public const string KneelJob = "Rimfolk_KneelBeforeGod";
        public const string OfferJob = "Rimfolk_OfferToGod";
        public const string HealJob = "Rimfolk_AskGodHeal";
        public const string QuestionJob = "Rimfolk_AskGodQuestion";
        public const string AnsweredThought = "Rimfolk_Thought_GodAnswered";
        public const string AskPool = "Rimfolk_Pool_GodWalk_Ask";
        public const string AnswerPool = "Rimfolk_Pool_GodWalk_Answer";

        /// <summary>When each colonist last asked a god (not saved: a reload lets them ask again that day).</summary>
        private static readonly Dictionary<int, int> asked = new Dictionary<int, int>();
        private static Game askedGame;

        private static int Now => Find.TickManager.TicksGame;

        internal static WalkAsk AskOf(JobDef d)
        {
            switch (d?.defName)
            {
                case OfferJob: return WalkAsk.Offer;
                case HealJob: return WalkAsk.Heal;
                case QuestionJob: return WalkAsk.Question;
                default: return WalkAsk.Kneel;
            }
        }

        private static string JobOf(WalkAsk a) => a == WalkAsk.Offer ? OfferJob : a == WalkAsk.Heal ? HealJob : a == WalkAsk.Question ? QuestionJob : KneelJob;

        /// <summary>Why this colonist can't go to it now, or null.</summary>
        internal static string Why(Pawn c, Pawn god)
        {
            var g = GodAvatar.Of(god);
            if (g?.walk == null) return "";
            if (god.Downed || god.InMentalState) return "CC_GodW_Menu_NotNow".Translate().Resolve();
            if (askedGame != Current.Game)
            {
                asked.Clear();
                askedGame = Current.Game;
            }
            if (asked.TryGetValue(c.thingIDNumber, out int t) && Now - t < GenDate.TicksPerDay) return "CC_GodW_Menu_Asked".Translate().Resolve();
            int day = Now / GenDate.TicksPerDay;
            if (g.walk.answerDay == day && g.walk.answersToday >= GodWalkMath.AnswersADay) return "CC_GodW_Menu_Answered".Translate().Resolve();
            if (!c.CanReach(god, PathEndMode.Touch, Danger.Some)) return "NoPath".Translate().Resolve();
            return null;
        }

        /// <summary>Who may be asked for: the colony's own on this map who are hurt or sick (the most hurt first, a few).</summary>
        internal static List<Pawn> Patients(Map map) =>
            map.mapPawns.FreeColonistsSpawned.Concat(map.mapPawns.PrisonersOfColonySpawned).Where(x => !x.Dead && (x.health.HasHediffsNeedingTend() || Ill(x) != null || Wounds(x).Any()))
                .OrderByDescending(x => x.health.summaryHealth.SummaryHealthPercent < 0.8f ? 1 : 0).ThenBy(x => x.health.summaryHealth.SummaryHealthPercent).Take(3).ToList();

        private static Hediff Ill(Pawn x) =>
            x.health.hediffSet.hediffs.Where(h => h != null && h.Visible && !(h is Hediff_Injury) && h.def.lethalSeverity > 0f && h.def.makesSickThought).OrderByDescending(h => h.Severity)
                .FirstOrDefault();

        private static IEnumerable<Hediff_Injury> Wounds(Pawn x) => x.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(i => !i.IsPermanent());

        /// <summary>Starts the walk out to it.</summary>
        internal static void Send(Pawn c, Pawn god, WalkAsk ask, LocalTargetInfo b, int count)
        {
            var def = DefDatabase<JobDef>.GetNamedSilentFail(JobOf(ask));
            if (def == null) return;
            var job = JobMaker.MakeJob(def, god, b);
            job.count = Math.Max(1, count);
            c.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }

        /// <summary>It stands still for them while they are before it, unless it is held by something else (led, keeping a place, leaving).</summary>
        internal static void Hold(Pawn god, Pawn asker, int ticks)
        {
            var d = god.CurJobDef;
            if (god.Downed || god.InMentalState || d != null && d != JobDefOf.GotoWander && d != JobDefOf.Wait_Wander && d != JobDefOf.Wait_MaintainPosture
                && d.defName != GodWalk.PlaceJob) return;
            try
            {
                if (d?.defName != GodWalk.PlaceJob)
                {
                    var stay = JobMaker.MakeJob(JobDefOf.Wait, god.Position);
                    stay.expiryInterval = ticks + 200;
                    god.jobs.StartJob(stay, JobCondition.InterruptForced);
                }
                god.rotationTracker.FaceTarget(asker);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a god standing for someone", e);
            }
        }

        /// <summary>What the asker says as they come before it (one sentence).</summary>
        internal static void Speak(Pawn p, WalkAsk ask)
        {
            // apart: said aloud before the god, to no one of the colony.
            string line = Flavor.FromPool(AskPool, p, null, null, ask.ToString().ToLowerInvariant());
            if (!line.NullOrEmpty()) Speech.Say(p, line);
        }

        /// <summary>
        /// Its answer, as the map shows it, the news says it and the book keeps it; the asker's mood; its temper this stay.
        /// <paramref name="gift"/> is the offering set down before it, <paramref name="patient"/> the one asked for.
        /// </summary>
        internal static void Answer(Pawn p, Pawn godPawn, WalkAsk ask, Pawn patient, Thing gift, float fit)
        {
            var c = GodAvatar.Of(godPawn);
            if (c?.walk == null || p?.Map == null || c.disguised) return;
            var map = p.Map;
            var s = c.walk;
            var god = GodWalk.GodOf(c);
            int now = Now;
            if (askedGame != Current.Game)
            {
                asked.Clear();
                askedGame = Current.Game;
            }
            asked[p.thingIDNumber] = now;
            int day = now / GenDate.TicksPerDay;
            if (s.answerDay != day)
            {
                s.answerDay = day;
                s.answersToday = 0;
            }
            string domain = c.look.Domain;
            var stance = GodTouch.StanceOf(p, god);
            int temper = GodWalk.Temper(c, god, map);
            var inspiration = p.mindState?.inspirationHandler == null || p.Inspired ? null
                : GodTouchEffects.Inspirations(god).FirstOrDefault(d => d.Worker != null && d.Worker.InspirationCanOccur(p));
            var a = GodWalkMath.Answer(ask, stance, temper, domain == "Healing", fit, s.answersToday, inspiration != null, Rand.Value);
            // A fright is a harm: only where the harm settings let it be, else it turns away.
            if (a == WalkAnswer.Frightens && !(Harm.On && Harm.May(p, HurtClass.Mild))) a = WalkAnswer.TurnedAway;
            if (a == WalkAnswer.Healed && (patient == null || patient.Dead)) a = WalkAnswer.Ignored;
            if (a != WalkAnswer.TurnedAway && a != WalkAnswer.Frightens) s.answersToday++;
            string name = GodWalk.NameOf(c);
            string thing = gift?.LabelShort ?? "";
            string extra = Do(c, god, p, godPawn, ask, ref a, patient, gift, inspiration, map);
            s.temper = GodWalkMath.TemperAfter(s.temper, ask, a, stance);
            float f = GodWalkMath.FavourOf(ask, a);
            if (god != null && f != 0f) Gods.AddFavour(god, map, f, null);
            if (a != WalkAnswer.TurnedAway && a != WalkAnswer.Frightens && (ask == WalkAsk.Kneel || ask == WalkAsk.Offer && (a == WalkAnswer.Blessing || a == WalkAnswer.Gift)))
                GodWalk.Honoured(c);
            var mood = DefDatabase<ThoughtDef>.GetNamedSilentFail(AnsweredThought);
            if (mood != null && p.needs?.mood != null) CouncilGameComponent.GiveThought(p, mood, stage: GodWalkMath.AnswerMood(a));
            Tell(c, god, p, godPawn, ask, a, patient, thing, extra, name, map);
        }

        /// <summary>What it does: its blessing, a find, an inspiration, a healing, its words, a turn of its back, a rearing up. Extra words for the news, or null.</summary>
        private static string Do(HediffComp_GodAvatar c, God god, Pawn p, Pawn godPawn, WalkAsk ask, ref WalkAnswer a, Pawn patient, Thing gift, InspirationDef inspiration, Map map)
        {
            try
            {
                bool takes = ask == WalkAsk.Offer && (a == WalkAnswer.Blessing || a == WalkAnswer.Gift);
                if (takes && gift != null && gift.Spawned)
                {
                    GodWalk.Fx(c, god, map, gift.Position, false);
                    string label = gift.LabelShort, plain = gift.def.label;
                    gift.Destroy();
                    if (god != null)
                    {
                        GodLore.Gave(god, map, label, plain, p.LabelShort, "Given", p.LabelShort, false);
                        if (!Worship.Scoffer(p)) PawnGods.SawTaken(p, god);
                    }
                }
                switch (a)
                {
                    case WalkAnswer.Gift:
                    {
                        string find = god == null ? null : GodGifts.LeaveFind(god, map, p.Position);
                        if (find != null) return find;
                        a = WalkAnswer.Blessing;
                        goto case WalkAnswer.Blessing;
                    }
                    case WalkAnswer.Blessing:
                    {
                        GodWalk.Fx(c, god, map, p.Position, false);
                        if (GodTouchEffects.Give(new[] { p }, GodTouchEffects.BlessDef(god), 1).Count == 0)
                            CouncilGameComponent.GiveThought(p, GodTouchDefOf.Rimfolk_GodTouch_Blessed, stage: 0);
                        return null;
                    }
                    case WalkAnswer.Inspiration:
                    {
                        string why = "CC_GodW_InspiredWhy".Translate(GodWalk.NameOf(c).Named("GOD")).Resolve();
                        if (inspiration != null && p.mindState.inspirationHandler.TryStartInspiration(inspiration, why))
                        {
                            GodWalk.Fx(c, god, map, p.Position, false);
                            return inspiration.LabelCap;
                        }
                        a = WalkAnswer.Words;
                        goto case WalkAnswer.Words;
                    }
                    case WalkAnswer.Healed:
                        return Heal(c, god, patient, map);
                    case WalkAnswer.Words:
                    {
                        // together: the god's own words, in its old voice, to the one the job brought to stand before it.
                        string line = Flavor.FromPool(AnswerPool, p, null, null, c.look.Domain.ToLowerInvariant());
                        if (line.NullOrEmpty()) return null;
                        Speech.Say(godPawn, line, null, c.ColorA);
                        return line;
                    }
                    case WalkAnswer.TurnedAway:
                        Away(godPawn, p);
                        return null;
                    case WalkAnswer.Frightens:
                    {
                        GodWalk.Fx(c, god, map, godPawn.Position, true);
                        var flee = FleeUtility.FleeJob(p, godPawn, 16);
                        if (flee != null) p.jobs.StartJob(flee, JobCondition.InterruptForced);
                        return null;
                    }
                    default:
                        // It does not look at them: it faces away.
                        godPawn.rotationTracker.FaceCell(godPawn.Position + (godPawn.Position - p.Position));
                        return null;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a walking god's answer", e);
                return null;
            }
        }

        /// <summary>The one asked for: their worst sickness eased by much, their open wounds closed most of the way.</summary>
        private static string Heal(HediffComp_GodAvatar c, God god, Pawn x, Map map)
        {
            var ill = Ill(x);
            string what;
            if (ill != null)
            {
                ill.Severity = Mathf.Max(0.01f, ill.Severity * 0.4f);
                what = ill.LabelBase;
            }
            else
            {
                var wounds = Wounds(x).OrderByDescending(i => i.Severity).Take(4).ToList();
                if (wounds.Count == 0) return null;
                what = wounds[0].Label;
                foreach (var w in wounds) w.Heal(w.Severity * 0.7f);
            }
            if (x.Spawned) GodWalk.Fx(c, god, x.Map, x.Position, false);
            return what;
        }

        /// <summary>It turns its back and walks a few steps off.</summary>
        private static void Away(Pawn god, Pawn from)
        {
            var d = god.CurJobDef;
            if (god.Downed || d != null && d != JobDefOf.Wait && d != JobDefOf.GotoWander && d != JobDefOf.Wait_Wander) return;
            var dir = (god.Position - from.Position).ToVector3();
            var to = god.Position + (dir.normalized * 6f).ToIntVec3();
            if (!to.InBounds(god.Map) || !to.Standable(god.Map)) to = CellFinder.StandableCellNear(to.ClampInsideMap(god.Map), god.Map, 4f);
            if (!to.IsValid) return;
            var job = JobMaker.MakeJob(JobDefOf.Goto, to);
            job.locomotionUrgency = LocomotionUrgency.Walk;
            god.jobs.StartJob(job, JobCondition.InterruptForced);
        }

        /// <summary>The news and the colony's book.</summary>
        private static void Tell(HediffComp_GodAvatar c, God god, Pawn p, Pawn godPawn, WalkAsk ask, WalkAnswer a, Pawn patient, string thing, string extra, string name, Map map)
        {
            // apart: the one asked for is named, wherever they lie; the asker stands before the god.
            string patientName = patient?.LabelShort ?? "";
            string asked = ("CC_GodW_Asked_" + ask).Translate(p.LabelShort.Named("PAWN"), name.Named("GOD"), thing.Named("THING"), patientName.Named("PATIENT")).Resolve();
            string answerKey = ask == WalkAsk.Offer && (a == WalkAnswer.Ignored || a == WalkAnswer.TurnedAway) ? "CC_GodW_Answer_OfferLeft" : "CC_GodW_Answer_" + a;
            string answer = answerKey.Translate(p.LabelShort.Named("PAWN"), name.Named("GOD"), (extra ?? "").Named("WHAT"), patientName.Named("PATIENT")).Resolve();
            string text = (asked + " " + answer).CapitalizeFirst();
            var type = a == WalkAnswer.Frightens || a == WalkAnswer.TurnedAway ? MessageTypeDefOf.NegativeEvent
                : a == WalkAnswer.Ignored || a == WalkAnswer.Words ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.PositiveEvent;
            bool notable = a != WalkAnswer.Ignored && a != WalkAnswer.Words;
            if (notable) ColonyCouncil.Tell.FromGod(NewsKind.Land, map, text, new LookTargets(p), type);
            else ColonyCouncil.Tell.Message(NewsKind.Land, Importance.Notable, map, text, new LookTargets(p), type);
            if (god == null) return;
            var kind = a == WalkAnswer.Frightens ? GodActKind.Wrath
                : a == WalkAnswer.Blessing || a == WalkAnswer.Gift || a == WalkAnswer.Healed || a == WalkAnswer.Inspiration ? GodActKind.Blessing : GodActKind.Act;
            string doing = ("CC_GodW_Did_" + ask).Translate(name.Named("GOD"), thing.Named("THING"), patientName.Named("PATIENT")).Resolve();
            GodsOnMapWords.Saw(god, map, godPawn.Position, kind, p, "CC_GodW_Saw_Answer_" + a, doing.Named("ASKED"), name.Named("GOD"), (extra ?? "").Named("WHAT"),
                patientName.Named("PATIENT"));
        }
    }

    /// <summary>
    /// Right-clicking a walking god with a colonist selected: kneel before it, bring it an offering, ask it to heal someone,
    /// ask it a question (GodWalkAsk).
    /// </summary>
    public class FloatMenuOptionProvider_WalkingGod : FloatMenuOptionProvider
    {
        protected override bool Drafted => false;

        protected override bool Undrafted => true;

        protected override bool Multiselect => false;

        protected override bool RequiresManipulation => false;

        protected override bool AppliesInt(FloatMenuContext context) => GodAvatar.Any && Gods.On;

        public override bool TargetPawnValid(Pawn pawn, FloatMenuContext context) =>
            base.TargetPawnValid(pawn, context) && GodAvatar.Shown(pawn) && pawn.Map != null && Homes.IsHome(pawn.Map) && !pawn.Dead;

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            var c = context.FirstSelectedPawn;
            if (c == null || c == clickedPawn || !c.IsColonistPlayerControlled || c.DevelopmentalStage.Baby() || !People.HasInnerLife(c)) yield break;
            var god = clickedPawn;
            var a = GodAvatar.Of(god);
            if (a == null) yield break;
            string name = GodWalk.NameOf(a);
            string why = GodWalkAsk.Why(c, god);
            // Each with its own picture beside it: the god, the offering, the one asked for.
            FloatMenuOption Opt(string label, Action act, Thing icon) =>
                why != null ? new FloatMenuOption(label + (why.NullOrEmpty() ? "" : " (" + why + ")"), null, icon, Color.white) : new FloatMenuOption(label, act, icon, Color.white);

            yield return Opt("CC_GodW_Menu_Kneel".Translate(name.Named("GOD")).Resolve(), () => GodWalkAsk.Send(c, god, WalkAsk.Kneel, LocalTargetInfo.Invalid, 1), god);

            if (!c.DevelopmentalStage.Child())
            {
                var g = GodWalk.GodOf(a);
                Thing offering = null;
                int count = 0;
                if (g != null && why == null) offering = Offerings.Pick(c.Map, g, c, null, out count, out _);
                string offer = "CC_GodW_Menu_Offer".Translate(name.Named("GOD"), (offering?.LabelNoCount ?? "CC_GodW_Menu_Something".Translate().Resolve()).Named("THING")).Resolve();
                if (why == null && offering == null) yield return new FloatMenuOption(offer + " (" + "CC_GodW_Menu_NoOffering".Translate().Resolve() + ")", null, god, Color.white);
                else yield return Opt(offer, () => GodWalkAsk.Send(c, god, WalkAsk.Offer, offering, count), offering ?? (Thing)god);
            }

            var sick = GodWalkAsk.Patients(god.Map);
            if (sick.Count == 0)
                yield return new FloatMenuOption("CC_GodW_Menu_HealSomeone".Translate(name.Named("GOD")).Resolve() + " (" + "CC_GodW_Menu_NoneHurt".Translate().Resolve() + ")", null, god,
                    Color.white);
            foreach (var x in sick)
            {
                var patient = x;
                yield return Opt("CC_GodW_Menu_Heal".Translate(name.Named("GOD"), (patient == c ? "CC_GodW_Menu_Me".Translate().Resolve() : patient.LabelShort).Named("PAWN")).Resolve(),
                    () => GodWalkAsk.Send(c, god, WalkAsk.Heal, patient, 1), patient);
            }

            yield return Opt("CC_GodW_Menu_Question".Translate(name.Named("GOD")).Resolve(), () => GodWalkAsk.Send(c, god, WalkAsk.Question, LocalTargetInfo.Invalid, 1), god);
        }
    }

    /// <summary>
    /// Going to a walking god: (for an offering) taking it from the stores, walking out to the god, which stands still for
    /// them; kneeling, laying the offering down, or asking, a short while before it; then its answer (GodWalkAsk.Answer).
    /// </summary>
    public class JobDriver_GodAudience : JobDriver
    {
        private Thing laid;

        private Pawn God => job.targetA.Thing as Pawn;

        private WalkAsk Ask => GodWalkAsk.AskOf(job.def);

        private int Duration => Ask == WalkAsk.Kneel ? pawn.DevelopmentalStage.Child() ? 300 : 600 : Ask == WalkAsk.Offer ? 300 : 450;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref laid, "laid");
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            Ask != WalkAsk.Offer || pawn.Reserve(job.targetB, job, 1, job.count, null, errorOnFailed);

        public override string GetReport()
        {
            string name = GodWalk.NameOf(GodAvatar.Of(God)) ?? "";
            return ("CC_GodW_Job_" + Ask).Translate(name.Named("GOD"), (job.targetB.Thing?.LabelShort ?? "").Named("THING")).Resolve();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => God == null || !God.Spawned || God.Dead || !GodAvatar.Shown(God));
            if (Ask == WalkAsk.Offer)
            {
                this.FailOnDestroyedNullOrForbidden(TargetIndex.B);
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
                yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            }
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var before = ToilMaker.MakeToil("BeforeGod");
            before.initAction = () =>
            {
                var god = God;
                if (god == null) return;
                GodWalkAsk.Hold(god, pawn, Duration);
                pawn.rotationTracker.FaceTarget(god);
                if (Ask == WalkAsk.Offer && pawn.carryTracker.CarriedThing != null)
                {
                    var at = CellFinder.StandableCellNear(god.Position, god.Map, 1.5f);
                    if (!at.IsValid) at = pawn.Position;
                    if (pawn.carryTracker.TryDropCarriedThing(at, ThingPlaceMode.Near, out var dropped)) laid = dropped;
                }
                GodWalkAsk.Speak(pawn, Ask);
            };
            before.tickIntervalAction = delta =>
            {
                var god = God;
                if (god == null) return;
                pawn.rotationTracker.FaceTarget(god);
                if (pawn.IsHashIntervalTick(100, delta) && pawn.Map == Find.CurrentMap) GodFx.Prayer(pawn, GodAvatar.Of(god)?.ColorA ?? new Color(1f, 0.9f, 0.6f));
            };
            before.defaultCompleteMode = ToilCompleteMode.Delay;
            before.defaultDuration = Duration;
            before.handlingFacing = true;
            yield return before;
            yield return Toils_General.Do(() =>
            {
                float fit = 0f;
                if (laid != null)
                {
                    var g = GodWalk.GodOf(GodAvatar.Of(God));
                    fit = g == null ? 0f : GodWorshipDef.Believed(g, Offerings.Kind(laid.def));
                }
                GodWalkAsk.Answer(pawn, God, Ask, job.targetB.Thing as Pawn, laid, fit);
            });
        }
    }
}
