using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>Rimfolk's defs for talks that win a slave over: all of them Ideology's (MayRequire on each def).</summary>
    [DefOf]
    public static class SlaveTalksDefOf
    {
        [MayRequireIdeology]
        public static SlaveInteractionModeDef Rimfolk_WinOver;

        [MayRequireIdeology]
        public static JobDef Rimfolk_SlaveTalk;

        [MayRequireIdeology]
        public static JobDef Rimfolk_SlaveListen;

        [MayRequireIdeology]
        public static HediffDef Rimfolk_SlaveTalksEasing;

        [MayRequireIdeology]
        public static LetterDef Rimfolk_SlaveTalksLetter;

        [MayRequireIdeology]
        public static ThoughtDef Rimfolk_Thought_SlaveTalkGood;

        [MayRequireIdeology]
        public static ThoughtDef Rimfolk_Thought_SlaveTalkBad;

        [MayRequireIdeology]
        public static ThoughtDef Rimfolk_Thought_SlaveKept;

        [MayRequireIdeology]
        public static ThoughtDef Rimfolk_Thought_SlaveHomeDenied;

        [MayRequireIdeology]
        public static ThoughtDef Rimfolk_Thought_SlaveFreed;

        static SlaveTalksDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(SlaveTalksDefOf));
        }
    }

    /// <summary>One slave's talks: how far they have come round (never shown as a number), how many talks, the last, and an ask waiting.</summary>
    public class SlaveTalkRecord : IExposable
    {
        public Pawn slave;
        /// <summary>The warden of the last talk.</summary>
        public Pawn warden;
        /// <summary>How far the talks have won them over (SlaveTalksMath: 0 at first, won at 1, lost at -0.6).</summary>
        public float measure;
        public int talks;
        public int first = -1, last = -1;
        /// <summary>Their ask waiting for the colony's answer: 0 none, 1 to stay free, 2 to go home.</summary>
        public int asked;
        public int askedTick = -1;
        /// <summary>What helped most and what held them back most at the last talk (a <see cref="SlaveTalkPart"/>; -1 nothing).</summary>
        public int help = -1, hold = -1;

        public void ExposeData()
        {
            Scribe_References.Look(ref slave, "slave");
            Scribe_References.Look(ref warden, "warden");
            Scribe_Values.Look(ref measure, "measure");
            Scribe_Values.Look(ref talks, "talks");
            Scribe_Values.Look(ref first, "first", -1);
            Scribe_Values.Look(ref last, "last", -1);
            Scribe_Values.Look(ref asked, "asked");
            Scribe_Values.Look(ref askedTick, "askedTick", -1);
            Scribe_Values.Look(ref help, "help", -1);
            Scribe_Values.Look(ref hold, "hold", -1);
        }
    }

    /// <summary>The colony's talks with its slaves, one record a slave (a game component of its own: an older save starts it empty).</summary>
    public class SlaveTalksBook : GameComponent
    {
        public List<SlaveTalkRecord> records = new List<SlaveTalkRecord>();

        private static SlaveTalksBook cached;
        private static Game cachedGame;

        public SlaveTalksBook(Game game)
        {
        }

        public static SlaveTalksBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<SlaveTalksBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
        }

        public SlaveTalkRecord Find(Pawn p, bool make)
        {
            if (p == null) return null;
            foreach (var r in records)
                if (r?.slave == p)
                    return r;
            if (!make) return null;
            var n = new SlaveTalkRecord { slave = p, first = Verse.Find.TickManager.TicksGame };
            records.Add(n);
            if (records.Count > SlaveTalksMath.MaxRecords) Prune();
            return n;
        }

        public void Remove(Pawn p) => records.RemoveAll(r => r == null || r.slave == p);

        /// <summary>
        /// Records of those no longer the colony's slaves are let go (freed, sold, gone or dead), and the oldest past
        /// <see cref="SlaveTalksMath.MaxRecords"/>. A warden dead or gone is forgotten.
        /// </summary>
        public void Prune()
        {
            records.RemoveAll(r => r?.slave == null || r.slave.Dead || r.slave.Discarded || !r.slave.IsSlaveOfColony);
            foreach (var r in records)
                if (r.warden != null && (r.warden.Dead || r.warden.Discarded))
                    r.warden = null;
            if (records.Count > SlaveTalksMath.MaxRecords)
            {
                records.SortBy(r => -Math.Max(r.last, r.first));
                records.RemoveRange(SlaveTalksMath.MaxRecords, records.Count - SlaveTalksMath.MaxRecords);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) Prune();
            Scribe_Collections.Look(ref records, "records", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                records ??= new List<SlaveTalkRecord>();
                records.RemoveAll(r => r?.slave == null);
            }
        }
    }

    /// <summary>
    /// Talks that win a slave over (the player, 3 December 2026: "while there is emancipate that would make it free, I feel
    /// like there should also be some option where I can convince the slave to become just a free pawn in my colony").
    /// Ideology only. The slave tab's own options gain one, "win over" (Rimfolk_WinOver, beside suppress and emancipate):
    /// a warden walks to the slave about once a day and they talk a while, their lines over their heads
    /// (Slaves/SlaveTalksJobs.cs). Each talk moves how far the slave is won over (SlaveTalksMath: the warden's Social,
    /// the slave's mood, their opinion of the warden and the colony's people, their days here, their ties to their own
    /// people, their traits). The warden still suppresses them when it's due, by the game's own suppression; while the
    /// talks go well their suppression falls more slowly. Won over, the slave asks to stay free; when the talks fail, to go
    /// home to their people; either ask comes as a card (Slaves/SlaveTalksLetter.cs).
    /// </summary>
    public static class SlaveTalks
    {
        public static bool On => ModsConfig.IdeologyActive && SlaveTalksDefOf.Rimfolk_WinOver != null;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static SlaveTalksBook Book => SlaveTalksBook.Instance;

        /// <summary>A slave of the colony set to be won over (the slave tab's option).</summary>
        public static bool InTalks(Pawn p) => On && p != null && !p.Dead && p.IsSlaveOfColony && p.guest != null && p.guest.slaveInteractionMode == SlaveTalksDefOf.Rimfolk_WinOver;

        public static SlaveTalkRecord Record(Pawn p) => Book?.Find(p, false);

        /// <summary>Shown on the slave (inspect line, slave tab): set to be won over, or an ask of theirs waiting.</summary>
        public static bool Shown(Pawn p)
        {
            if (!On || p == null || !p.IsSlaveOfColony) return false;
            if (InTalks(p)) return true;
            var r = Record(p);
            return r != null && r.asked != 0;
        }

        // ---------------- When ----------------

        /// <summary>A talk is due with the slave: none yet, or a day since the last, and no ask of theirs waiting.</summary>
        public static bool TalkDue(Pawn slave)
        {
            var r = Record(slave);
            if (r == null) return true;
            Lapse(r);
            return SlaveTalksMath.TalkDue(r.talks, r.last, r.asked, Now);
        }

        /// <summary>The slave's suppression is due as the game has it (low enough, and a day since the last).</summary>
        public static bool SuppressDue(Pawn slave)
        {
            var need = slave?.needs?.TryGetNeed<Need_Suppression>();
            return need != null && slave.mindState != null && SlaveTalksMath.SuppressDue(need.CanBeSuppressedNow, slave.mindState.lastSlaveSuppressedTick, Now);
        }

        /// <summary>An ask whose card is no longer waiting (dismissed, or let lapse) is let go after a day: the next talk asks again.</summary>
        private static void Lapse(SlaveTalkRecord r)
        {
            if (r == null || r.asked == 0) return;
            if (SlaveTalksMath.AskLapsed(r.asked, r.askedTick, ChoiceLetter_SlaveTalks.Waiting(r.slave), Now)) r.asked = 0;
        }

        /// <summary>The slave can be talked with now: up, awake, not in bed, in a mental state or at a gathering.</summary>
        public static bool Free(Pawn slave) =>
            slave != null && slave.Spawned && !slave.Dead && !slave.Downed && slave.Awake() && !slave.InBed() && !slave.InMentalState && slave.GetLord() == null;

        // ---------------- Holding the slave for a talk ----------------

        /// <summary>The slave stops for the warden and faces them for <paramref name="ticks"/> (their listen job, ended with the warden's).</summary>
        public static bool Hold(Pawn slave, Pawn warden, int ticks)
        {
            if (slave?.jobs == null || warden == null || SlaveTalksDefOf.Rimfolk_SlaveListen == null) return false;
            if (Holding(slave, warden)) return true;
            var job = JobMaker.MakeJob(SlaveTalksDefOf.Rimfolk_SlaveListen, warden);
            job.count = Mathf.Max(300, ticks);
            slave.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            return Holding(slave, warden);
        }

        public static bool Holding(Pawn slave, Pawn warden) =>
            slave?.CurJob != null && slave.CurJobDef == SlaveTalksDefOf.Rimfolk_SlaveListen && slave.CurJob.targetA.Thing == warden;

        /// <summary>The warden is still at their talk with this slave (the slave's listen job ends when it does).</summary>
        public static bool WithMe(Pawn warden, Pawn slave) =>
            warden?.CurJob != null && warden.CurJobDef == SlaveTalksDefOf.Rimfolk_SlaveTalk && warden.CurJob.targetA.Thing == slave;

        // ---------------- What a talk is worked out from ----------------

        /// <summary>The people the slave was taken from (the game's slave faction), or null: none, or the colony's own.</summary>
        public static Faction Home(Pawn slave)
        {
            var f = slave?.guest?.SlaveFaction;
            return f == null || f.IsPlayer ? null : f;
        }

        /// <summary>They can be let go home to that people: it still stands, and isn't at war with the colony.</summary>
        public static bool HomeOpen(Faction f) => f != null && !f.IsPlayer && !f.defeated && !f.HostileTo(Faction.OfPlayer);

        public static SlaveTalkInput Input(Pawn warden, Pawn slave)
        {
            var i = new SlaveTalkInput { noise = Rand.Value, mood = slave.needs?.mood?.CurLevelPercentage ?? 0.5f };
            i.social = warden?.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
            i.opinionOfWarden = warden != null && slave.relations != null ? slave.relations.OpinionOf(warden) : 0f;
            // The colony's free people on the map, as the slave thinks of them on average (a few at most are asked).
            float sum = 0f;
            int n = 0;
            if (slave.Map != null && slave.relations != null)
                foreach (var c in slave.Map.mapPawns.FreeColonistsSpawned)
                {
                    if (c == slave || c.DevelopmentalStage.Baby()) continue;
                    sum += slave.relations.OpinionOf(c);
                    if (++n >= 20) break;
                }
            i.opinionOfColony = n > 0 ? sum / n : 0f;
            i.days = (slave.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f) / GenDate.TicksPerDay;
            var home = Home(slave);
            i.hasHome = home != null && !home.defeated;
            if (i.hasHome)
            {
                i.goodwill = home.HasGoodwill ? home.PlayerGoodwill : 0;
                i.hostile = home.HostileTo(Faction.OfPlayer);
                i.kin = KinAmong(slave, home);
            }
            if (slave.story?.traits != null)
                i.traits = SlaveTalksMath.Traits(slave.story.traits.allTraits.Where(t => t?.def != null).Select(t => (t.def.defName, t.Degree)));
            return i;
        }

        /// <summary>Their living family by blood, spouse, fiancé or lover among that people (counted to <see cref="SlaveTalksMath.KinMost"/>).</summary>
        private static int KinAmong(Pawn slave, Faction home)
        {
            if (slave.relations == null || home == null) return 0;
            var seen = new HashSet<Pawn>();
            foreach (var k in slave.relations.FamilyByBlood)
            {
                if (k != null && k != slave && !k.Dead && k.Faction == home) seen.Add(k);
                if (seen.Count >= SlaveTalksMath.KinMost) return seen.Count;
            }
            foreach (var rel in slave.relations.DirectRelations)
            {
                var o = rel?.otherPawn;
                if (o == null || o.Dead || o.Faction != home) continue;
                if (rel.def == PawnRelationDefOf.Spouse || rel.def == PawnRelationDefOf.Fiance || rel.def == PawnRelationDefOf.Lover) seen.Add(o);
            }
            return Math.Min(seen.Count, SlaveTalksMath.KinMost);
        }

        // ---------------- A talk ----------------

        /// <summary>
        /// The talk begins (the warden is at the slave's side, the slave stopped for them): how it goes is worked out now,
        /// so its lines say it, and they're said in turn over their heads (the warden's opening, the slave's answer, the
        /// warden's reply, and the slave's last word: what helps or what holds them back, or their ask when the talks end
        /// here). Returns how long the lines take, and the step, the measure after it and the end, kept by the job to
        /// apply when the talk ends (<see cref="Talked"/>).
        /// </summary>
        public static int Begin(Pawn warden, Pawn slave, out float step, out float after, out SlaveTalkEnd end)
        {
            var r = Book?.Find(slave, true);
            var input = Input(warden, slave);
            step = SlaveTalksMath.Step(input);
            float before = r == null ? 0f : r.talks > 0 ? SlaveTalksMath.Faded(r.measure, (Now - r.last) / (float)GenDate.TicksPerDay) : r.measure;
            after = SlaveTalksMath.After(before, step);
            int talks = (r?.talks ?? 0) + 1;
            end = SlaveTalksMath.Outcome(after, talks);
            var tone = SlaveTalksMath.Tone(step);
            var parts = SlaveTalksMath.Parts(input);
            if (r != null)
            {
                var help = SlaveTalksMath.Strongest(parts, true);
                var hold = SlaveTalksMath.Strongest(parts, false);
                r.help = help.HasValue ? (int)help.Value : -1;
                r.hold = hold.HasValue ? (int)hold.Value : -1;
            }
            var home = Home(slave);
            var lines = new List<(bool us, string text)>
            {
                (true, Say(r == null || r.talks == 0 ? "OpenFirst" : "Open", warden, slave, home)),
                (false, Say("Answer_" + tone, warden, slave, home)),
                (true, Say("Reply_" + tone, warden, slave, home))
            };
            string last;
            if (end == SlaveTalkEnd.Won) last = Say("AskStay", warden, slave, home);
            else if (end == SlaveTalkEnd.Failed) last = Say(HomeOpen(home) ? "AskHome" : "AskLeave", warden, slave, home);
            else
            {
                var about = SlaveTalksMath.LastWordAbout(parts, tone);
                last = about.HasValue ? Say((about.Value.helps ? "Help_" : "Hold_") + about.Value.part, warden, slave, home) : null;
                last ??= Say("Last_" + tone, warden, slave, home);
            }
            lines.Add((false, last));
            lines.RemoveAll(l => l.text.NullOrEmpty());
            // together: the talk job brought the warden to the slave's side and holds the slave there; each line is said
            // only while they're still together (OutsiderTalk.Play checks it).
            int ticks = lines.Count > 0 ? OutsiderTalk.Play(warden, slave, lines) : -1;
            return SlaveTalksMath.TalkTicks(ticks > 0 ? ticks : SlaveTalksMath.TalkTicksMin);
        }

        /// <summary>
        /// The talk ended as it began (<see cref="Begin"/>): the measure moved, the slave's memory of it (a good or a hard
        /// talk, about the warden), their suppression eased or not, and their ask when the talks end here.
        /// </summary>
        public static void Talked(Pawn warden, Pawn slave, float step, float after, SlaveTalkEnd end)
        {
            if (!InTalks(slave)) return;
            var r = Book?.Find(slave, true);
            if (r == null) return;
            r.measure = after;
            r.talks++;
            r.last = Now;
            if (r.first < 0) r.first = r.last;
            r.warden = warden;
            var tone = SlaveTalksMath.Tone(step);
            // together: the talk job brought the warden to the slave's side; the memory is of the talk the two just had.
            if (tone == SlaveTalkTone.Good) CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveTalkGood, warden);
            else if (tone == SlaveTalkTone.Bad) CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveTalkBad, warden);
            Ease(slave, SlaveTalksMath.EaseStage(SlaveTalksMath.State(r.measure, r.talks, end == SlaveTalkEnd.Won ? 1 : 0)));
            if (end != SlaveTalkEnd.None) Ask(r, end);
        }

        /// <summary>The slave's suppression eased by the talks, as a hediff on the game's own stat (stage 0: none, it goes).</summary>
        private static void Ease(Pawn slave, int stage)
        {
            var def = SlaveTalksDefOf.Rimfolk_SlaveTalksEasing;
            if (def == null || slave?.health?.hediffSet == null) return;
            var h = slave.health.hediffSet.GetFirstHediffOfDef(def) as Hediff_SlaveTalks;
            if (stage <= 0)
            {
                if (h != null) slave.health.RemoveHediff(h);
                return;
            }
            if (h == null)
            {
                h = HediffMaker.MakeHediff(def, slave) as Hediff_SlaveTalks;
                if (h == null) return;
                h.Severity = stage;
                h.until = Now + SlaveTalksMath.EaseTicks;
                slave.health.AddHediff(h);
                return;
            }
            h.Severity = stage;
            h.until = Now + SlaveTalksMath.EaseTicks;
        }

        /// <summary>
        /// The warden suppresses the slave when it's due, by the game's own suppression (its interaction, which the social
        /// log shows; or the game's own sum when the interaction can't happen just now), and marks it done as the game does.
        /// </summary>
        public static bool Suppress(Pawn warden, Pawn slave)
        {
            if (!ModsConfig.IdeologyActive || warden == null || slave == null || !SuppressDue(slave)) return false;
            var need = slave.needs.TryGetNeed<Need_Suppression>();
            float before = need.CurLevel;
            bool done = false;
            var def = InteractionDefOf.Suppress;
            try
            {
                // together: the talk job brought the warden to the slave's side.
                if (def != null && warden.interactions != null) done = warden.interactions.TryInteractWith(slave, def);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks: suppressing", e);
            }
            if (!done || need.CurLevel <= before) SlaveRebellionUtility.IncrementInteractionSuppression(warden, slave);
            slave.mindState.lastSlaveSuppressedTick = Now;
            return true;
        }

        // ---------------- The ends ----------------

        /// <summary>The talks end here: the slave asks (to stay free, or to go home), and the colony is asked by a card.</summary>
        private static void Ask(SlaveTalkRecord r, SlaveTalkEnd end)
        {
            r.asked = end == SlaveTalkEnd.Won ? 1 : 2;
            r.askedTick = Now;
            try
            {
                ChoiceLetter_SlaveTalks.Send(r, end == SlaveTalkEnd.Won);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks: the ask", e);
            }
        }

        /// <summary>The talks are over: the record goes, and so does the eased suppression.</summary>
        private static void End(Pawn slave)
        {
            Book?.Remove(slave);
            Ease(slave, 0);
        }

        /// <summary>Back to the game's own suppression, as before the talks.</summary>
        private static void BackToSuppress(Pawn slave)
        {
            if (!ModsConfig.IdeologyActive || slave?.guest == null) return;
            var mode = SlaveInteractionModeDefOf.Suppress;
            if (mode != null && slave.IsSlaveOfColony) slave.guest.slaveInteractionMode = mode;
        }

        /// <summary>Won over, and let stay free: a free colonist of the colony from now on.</summary>
        public static void LetStay(Pawn slave)
        {
            if (slave == null || slave.Dead || !slave.IsSlaveOfColony) return;
            End(slave);
            DilemmaEffect_Emancipate.FreeIntoColony(slave);
            CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveFreed);
            Speech.Say(slave, Word("CC_SlvT_Line_Freed"));
            Tell.Message(NewsKind.Colony, Importance.Important, slave.MapHeld, "CC_SlvT_Msg_Freed".Translate(slave.Named("SLAVE")).Resolve(), new LookTargets(slave),
                MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>Won over, and kept a slave all the same: it's taken hard, the talks end, and suppression is back as before.</summary>
        public static void Keep(Pawn slave)
        {
            if (slave == null || slave.Dead || !slave.IsSlaveOfColony) return;
            End(slave);
            BackToSuppress(slave);
            CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveKept);
            Speech.Say(slave, Word("CC_SlvT_Line_Kept"));
            Tell.Message(NewsKind.Colony, Importance.Notable, slave.MapHeld, "CC_SlvT_Msg_Kept".Translate(slave.Named("SLAVE")).Resolve(), new LookTargets(slave),
                MessageTypeDefOf.NegativeEvent);
        }

        /// <summary>The talks failed, and the slave is let go home: set free by the game's own release, and on their way off the land.</summary>
        public static void LetGo(Pawn slave)
        {
            if (slave == null || slave.Dead || !slave.IsSlaveOfColony || !HomeOpen(Home(slave))) return;
            var home = Home(slave);
            End(slave);
            Speech.Say(slave, Word("CC_SlvT_Line_LetGo"));
            DilemmaEffect_Emancipate.GoHome(slave);
            Tell.Message(NewsKind.Colony, Importance.Notable, slave.MapHeld, "CC_SlvT_Msg_LetGo".Translate(slave.Named("SLAVE"), home.Name.Named("PEOPLE")).Resolve(),
                new LookTargets(slave), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>
        /// The talks failed and the slave stays: suppression back as before, the talks end. Refused when they could have
        /// gone home, they take it hard; with no people to go back to (or theirs at war with the colony), it ends there.
        /// </summary>
        public static void Refuse(Pawn slave)
        {
            if (slave == null || slave.Dead || !slave.IsSlaveOfColony) return;
            bool could = HomeOpen(Home(slave));
            End(slave);
            BackToSuppress(slave);
            if (could) CouncilGameComponent.GiveThought(slave, SlaveTalksDefOf.Rimfolk_Thought_SlaveHomeDenied);
            Speech.Say(slave, Word(could ? "CC_SlvT_Line_Refused" : "CC_SlvT_Line_Ended"));
            Tell.Message(NewsKind.Colony, Importance.Notable, slave.MapHeld, (could ? "CC_SlvT_Msg_Refused" : "CC_SlvT_Msg_Ended").Translate(slave.Named("SLAVE")).Resolve(),
                new LookTargets(slave), could ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>Won over and kept a slave all the same, while the memory of it lasts: likelier to rebel (Slaves/SlaveTalksPatches.cs).</summary>
        public static bool KeptAfterAsking(Pawn slave)
        {
            var def = SlaveTalksDefOf.Rimfolk_Thought_SlaveKept;
            return def != null && slave?.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(def) != null;
        }

        // ---------------- Shown ----------------

        /// <summary>How the talks stand now (a pause fading them as the next talk will find them).</summary>
        public static SlaveTalkState StateOf(Pawn slave)
        {
            var r = Record(slave);
            if (r == null) return SlaveTalkState.NotBegun;
            float m = r.talks > 0 ? SlaveTalksMath.Faded(r.measure, (Now - r.last) / (float)GenDate.TicksPerDay) : r.measure;
            return SlaveTalksMath.State(m, r.talks, r.asked);
        }

        public static string StateWord(SlaveTalkState s) => SlaveTalksMath.StateKey(s).Translate().Resolve();

        public static Color StateColour(SlaveTalkState s)
        {
            switch (SlaveTalksMath.StateSign(s))
            {
                case 1: return UiKit.Good;
                case -1: return UiKit.Bad;
                case 2: return UiKit.Info;
                default: return UiKit.Faint;
            }
        }

        /// <summary>The slave's inspect line: "Talks: coming round".</summary>
        public static string InspectLine(Pawn slave) => Shown(slave) ? "CC_SlvT_Inspect".Translate(StateWord(StateOf(slave)).Named("STATE")).Resolve() : null;

        /// <summary>
        /// What the talks rest on, in words: who talked with them last, what helped most and what held them back most at
        /// that talk, and how the option works. Never the measure itself.
        /// </summary>
        public static string Tip(Pawn slave)
        {
            var r = Record(slave);
            var s = StateOf(slave);
            var lines = new List<string> { "CC_SlvT_Tip_State".Translate(slave.Named("SLAVE"), StateWord(s).Named("STATE")).Resolve() };
            if (r != null && r.talks > 0)
            {
                if (r.warden != null) lines.Add("CC_SlvT_Tip_Warden".Translate(r.warden.Named("WARDEN")).Resolve());
                string help = PartWord(r.help, true), hold = PartWord(r.hold, false);
                if (help != null) lines.Add("CC_SlvT_Tip_Help".Translate(help.Named("WHAT")).Resolve());
                if (hold != null) lines.Add("CC_SlvT_Tip_Hold".Translate(hold.Named("WHAT")).Resolve());
            }
            if (r != null && r.asked != 0) lines.Add("CC_SlvT_Tip_Asked".Translate().Resolve());
            if (slave.health?.hediffSet?.HasHediff(SlaveTalksDefOf.Rimfolk_SlaveTalksEasing) == true) lines.Add("CC_SlvT_Tip_Eased".Translate().Resolve());
            lines.Add("CC_SlvT_Tip_How".Translate().Resolve());
            return string.Join("\n", lines);
        }

        // ---------------- Words ----------------

        private static string Word(string key) => key.Translate().Resolve();

        /// <summary>What helped or held them back, in words ("a low mood"); null for none, or a part that can't count that way.</summary>
        private static string PartWord(int part, bool helps)
        {
            if (part < 0) return null;
            string key = (helps ? "CC_SlvT_Help_" : "CC_SlvT_Hold_") + (SlaveTalkPart)part;
            return key.CanTranslate() ? key.Translate().Resolve() : null;
        }

        /// <summary>How many lines a slot of the talk has (CC_SlvT_Say_slot_1, _2, ...), counted once.</summary>
        private static readonly Dictionary<string, int> variants = new Dictionary<string, int>();

        /// <summary>One of a slot's lines, said by the warden or the slave: {WARDEN}, {SLAVE}, {PEOPLE} (their home people).</summary>
        private static string Say(string slot, Pawn warden, Pawn slave, Faction home)
        {
            string stem = "CC_SlvT_Say_" + slot;
            if (!variants.TryGetValue(stem, out int n))
            {
                n = 0;
                while ((stem + "_" + (n + 1)).CanTranslate()) n++;
                variants[stem] = n;
            }
            if (n == 0) return null;
            return (stem + "_" + Rand.RangeInclusive(1, n)).Translate(warden.Named("WARDEN"), slave.Named("SLAVE"), (home?.Name ?? "").Named("PEOPLE")).Resolve();
        }
    }
}
