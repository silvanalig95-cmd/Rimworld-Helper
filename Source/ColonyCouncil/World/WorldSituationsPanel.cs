using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The model of the region window's World events page (UI/Region/WorldEventsView.cs, drawn by UI/Region/WorldEventCards.cs;
    /// the player, 3 December 2026: "there should be a dedicated world event part of the ui somewhere ... Showing what the world
    /// event is about, what happened as a result of it etc", then "review and improve the world events page for just visual
    /// enhancement, clarity"). A running world event's card: its kind's glyph, its name, its people and a pill of where it
    /// stands (waiting on the colony, under way, drawing to its end), how far along it is in words; a question waiting, with
    /// its letter a click away; what it is about (its start letter's own words, folded to their start), what it means for the
    /// colony and what it makes likelier or rarer; what has happened as a line of its letters and the colony's answers, each
    /// answer under its question with what it changed as chips (goodwill, prosperity, goods and silver), and how it may end
    /// as the line's dashed end (only endings the colony can know of); where it lies (a small sketch of the region map's square
    /// with the place or an arrow toward it, in words, with "Show on the map"); who it concerns and the colony's part. An ended
    /// one's row: the colony's part as a glyph, its name, its days and chips of what it changed, unfolding to how it ended,
    /// what came of it and where; grouped by the season it ended in. Every name is a link to its card. The world events' own
    /// lines keep their style; everything around them is plain. No world event names a god by more than its letters did.
    /// Built at most once a second; the cards are measured again only when the width or a fold changes.
    /// </summary>
    public static class WorldSituationsPanel
    {
        /// <summary>A mark on a card's line of what happened, or of what may come.</summary>
        internal enum MarkKind
        {
            Began,
            Letter,
            Message,
            Question,
            Answer,
            Note,
            Coming,
            Ending
        }

        /// <summary>One mark on the line: its day, title and words, an answer's words and its chips.</summary>
        internal sealed class Mark
        {
            public MarkKind kind;
            public string day, title, text, answerLead, answer, note;
            /// <summary>An answer drawn under the question it answers; the question still waiting; went by default; its gamble went wrong.</summary>
            public bool under, open, byDefault, wrong;
            /// <summary>Its day is written beside it: it differs from the day of the mark shown before it.</summary>
            public bool dayShown;
            public readonly List<UiKit.PillSpec> chips = new List<UiKit.PillSpec>();
            // Measured with the card.
            public float h, titleH, textH, answerH, noteH, chipsH;
        }

        /// <summary>One world event's card: running (its id, above 0) or over (-1).</summary>
        internal sealed class EventCard
        {
            public int id = -1;
            public bool Running => id > 0;
            /// <summary>Its key on the page, for what is folded open (an ended one's row).</summary>
            public string key;
            public string title, sub, kindTip;
            public Texture2D glyph;
            public Faction people;

            // Running: where it stands.
            public EventStatus status;
            public string statusWord, statusTip, phaseTip;
            public int phase;
            public ChoiceLetter_Situation waiting;
            public string waitingLine;

            // What it is about and means for the colony.
            public string about, lead, forColony, whileTip;
            public readonly List<UiKit.PillSpec> whileLasts = new List<UiKit.PillSpec>();

            // The line: what happened, then what may come; how many earlier steps are folded away.
            public readonly List<Mark> marks = new List<Mark>();
            public readonly List<Mark> coming = new List<Mark>();
            public int earlier;
            public string earlierLabel;
            public readonly List<Mark> allMarks = new List<Mark>();

            // Where, who, the colony's part.
            public ThingRef place = ThingRef.None;
            public string placeName, whereText, farText, mapText, tip;
            public EventPlaceShow show;
            public bool sketch;
            public double px, py, half;
            public string who, part;

            // Over.
            public EndedPart ended;
            public string partWord, how, cameOf;
            public int season;
            public string seasonLabel;
            public bool lately;
            public readonly List<UiKit.PillSpec> chips = new List<UiKit.PillSpec>();

            // Laid out for a width and the folds as they are (UI/Region/WorldEventCards.cs).
            public float width = -1f, height;
            public int foldsAt = -1;
            public float headH, waitingH, aboutH, leadH, forH, whileH, lineH, comingH, sideH, whereH, whoH, partH, mainH, rowH, openH;
            public float waitingTextH, aboutTextH, forTextH, whoTextH, partTextH, whereTextH, farTextH, mapTextH, howH, cameH;
            public bool twoColumns;

            public bool CanShow => WorldEventsMath.CanShow(show);
        }

        /// <summary>The page's words, translated once a build (no translating while drawing).</summary>
        internal sealed class Words
        {
            public string about, forColony, happened, mayEnd, where, who, part, whileLasts, showOnMap, openLetter, openLetterTip, readAll, readLess,
                earlierTip, fewer, running, over, waitingNone, phaseTipHead, ended, cameOf, sketchTip, moreChipsTip;
            public readonly string[] phases = new string[WorldEventsMath.Phases.Length];
        }

        internal static List<EventCard> running = new List<EventCard>(), over = new List<EventCard>();
        internal static Words words = new Words();
        /// <summary>The page's strip: how many wait on the colony, how many ended lately, and the first running card waiting.</summary>
        internal static int waitingCount, latelyCount, firstWaiting = -1;
        private static float builtAt = -1f;
        private static Game builtFor;

        /// <summary>The cards, built again when they are more than a second old (only while the page shows).</summary>
        internal static void Refresh()
        {
            float now = Time.realtimeSinceStartup;
            if (builtFor == Current.Game && now - builtAt < 1f && now >= builtAt) return;
            builtAt = now;
            builtFor = Current.Game;
            try
            {
                Build(WorldSituations.Instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world events page: the cards", e);
                running = new List<EventCard>();
                over = new List<EventCard>();
                waitingCount = latelyCount = 0;
                firstWaiting = -1;
            }
        }

        private static void Build(WorldSituations inst)
        {
            words = MakeWords();
            var r = new List<EventCard>();
            var o = new List<EventCard>();
            int waits = 0, lately = 0, first = -1;
            if (inst != null)
            {
                int now = Find.TickManager.TicksGame;
                foreach (var s in inst.Running.OrderBy(s => s.startTick))
                    if (s?.def != null)
                    {
                        var c = Running(s, now);
                        r.Add(c);
                        if (c.waiting == null) continue;
                        waits++;
                        if (first < 0) first = c.id;
                    }
                float longitude = Longitude();
                for (int i = inst.history.Count - 1; i >= 0; i--)
                    if (inst.history[i] != null)
                    {
                        var c = Over(inst.history[i], now, longitude);
                        o.Add(c);
                        if (c.lately) lately++;
                    }
            }
            running = r;
            over = o;
            waitingCount = waits;
            latelyCount = lately;
            firstWaiting = first;
        }

        private static Words MakeWords()
        {
            var w = new Words
            {
                about = T("CC_WEv_About"), forColony = T("CC_WEv_ForColony"), happened = T("CC_WEv_Happened"), mayEnd = T("CC_WEv_MayEnd"),
                where = T("CC_WEv_Where"), who = T("CC_WEv_Who"), part = T("CC_WEv_Part"), whileLasts = T("CC_WEv_WhileItLasts"),
                showOnMap = T("CC_WEv_ShowOnMap"), openLetter = T("CC_WEv_OpenLetter"), openLetterTip = T("CC_WEv_OpenLetterTip"), readAll = T("CC_WEv_ReadAll"),
                readLess = T("CC_WEv_ReadLess"), earlierTip = T("CC_WEv_EarlierTip"), fewer = T("CC_WEv_Fewer"), running = T("CC_WEv_Running"), over = T("CC_WEv_Over"),
                waitingNone = T("CC_WEv_SumNoneWaiting"), phaseTipHead = T("CC_WEv_PhaseTip"), ended = T("CC_WEv_Ended"), cameOf = T("CC_WEv_CameOf"),
                sketchTip = T("CC_WEv_SketchTip"), moreChipsTip = T("CC_WEv_MoreChipsTip")
            };
            for (int i = 0; i < WorldEventsMath.Phases.Length; i++) w.phases[i] = T("CC_WEv_Phase_" + WorldEventsMath.Phases[i]);
            return w;
        }

        /// <summary>The home's longitude, for the season an ended one ended in (as the game's dates there).</summary>
        private static float Longitude()
        {
            try
            {
                return RegionMap.HomeTile(out _, out var home) ? Find.WorldGrid.LongLatOf(home).x : 0f;
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        // ---------------- A running world event ----------------

        private static EventCard Running(WorldSituation s, int now)
        {
            var ctx = s.ctx;
            var c = new EventCard { id = s.id, key = "r" + s.id, people = ctx.faction != null && !ctx.faction.defeated ? ctx.faction : null };
            Head(c, s.def, ctx.name, s.Label);
            int ago = WorldEventsMath.DaysSince(now, s.startTick), day = WorldEventsMath.DayOf(s.startTick);
            string began = ago <= 0 ? T("CC_WEv_BeganToday", day) : ago == 1 ? T("CC_WEv_BeganYesterday", day) : T("CC_WEv_Began", day, ago);
            c.sub = ctx.name.NullOrEmpty() ? began : T("CC_WEv_SubKind", s.def.LabelCap.ToString(), began);
            // Where it stands: a question waiting, how long it may still last (in words), the colonist away for it.
            c.waiting = Waiting(s);
            var errand = FarErrands.Of(s);
            var lasting = WorldEventsMath.Lasting(s.TicksLeft, s.pendingTick > 0 && !s.pendingEnding.NullOrEmpty(), errand != null);
            c.status = WorldEventsMath.Status(c.waiting != null, lasting);
            string away = errand?.x != null ? Person(errand.x, false) : null;
            c.statusWord = c.status == EventStatus.Away && away != null ? T("CC_WEv_Status_AwayNamed", away) : T("CC_WEv_Status_" + c.status);
            string lastingLine = lasting == EventLasting.WaitsForErrand && away != null ? T("CC_WEv_Last_WaitsForErrand", away) : T("CC_WEv_Last_" + lasting);
            c.statusTip = T("CC_WEv_StatusTip_" + c.status) + (c.status == EventStatus.Waiting ? "" : "\n\n" + lastingLine);
            c.phase = WorldEventsMath.Phase(lasting);
            c.phaseTip = words.phaseTipHead + "\n\n" + lastingLine;
            if (c.waiting != null) c.waitingLine = T("CC_WEv_Waiting", c.waiting.Label.Resolve());
            // What it is about, folded to its start; what it means for the colony and what it makes likelier or rarer.
            c.about = AboutOf(s);
            c.lead = WorldEventsMath.Lead(c.about);
            c.forColony = Summary(s);
            WhileItLasts(s, c.whileLasts, out c.whileTip);
            // The line of what happened, then what may come.
            Happened(s, c);
            Coming(s, c);
            Where(c, s.place, ctx.placeName, ctx.faction, true);
            c.who = Who(s, c.people != null);
            c.part = Part(s);
            return c;
        }

        /// <summary>Its name (its own, or what it is), its kind's glyph and the kind's word.</summary>
        private static void Head(EventCard c, WorldSituationDef def, string name, string label)
        {
            c.title = !name.NullOrEmpty() ? name.CapitalizeFirst() : def != null ? def.LabelCap.ToString() : label ?? "?";
            var group = WorldEventsMath.GroupOf(def?.kind);
            c.glyph = WorldEventCards.Glyph(group);
            c.kindTip = T("CC_WEv_Group_" + group);
        }

        /// <summary>The same line for as long as nothing changes (picked with a seed, so it doesn't flicker).</summary>
        public static string Summary(WorldSituation s)
        {
            Rand.PushState(Gen.HashCombineInt(s.id, s.flags.Count * 31 + s.help));
            try
            {
                return s.Worker?.Summary(s);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world situation summary", e);
                return null;
            }
            finally
            {
                Rand.PopState();
            }
        }

        /// <summary>A line of the world event's own picked with a seed, so the card says the same each time it is built.</summary>
        private static string Steady(WorldSituation s, List<string> lines, int salt)
        {
            if (lines.NullOrEmpty() || s.Worker == null) return null;
            Rand.PushState(Gen.HashCombineInt(s.id * 131 + salt, s.flags.Count * 31 + s.help));
            try
            {
                return s.Worker.Line(lines, s);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world events page: a line", e);
                return null;
            }
            finally
            {
                Rand.PopState();
            }
        }

        private static readonly Dictionary<long, string> fromArchive = new Dictionary<long, string>();
        private static Game archiveFor;

        /// <summary>
        /// What it is about: its start letter's words as kept since the page came; for one that began before, the start
        /// letter itself from the game's letter history (its words without the colony's part); else one of its start lines.
        /// </summary>
        private static string AboutOf(WorldSituation s)
        {
            if (!s.about.NullOrEmpty()) return s.about;
            if (archiveFor != Current.Game)
            {
                fromArchive.Clear();
                archiveFor = Current.Game;
            }
            long key = (long)s.id << 32 | (uint)s.startTick;
            if (!fromArchive.TryGetValue(key, out var text))
            {
                text = "";
                try
                {
                    var archive = Find.Archive?.ArchivablesListForReading;
                    string forColony = ForColonyStart();
                    if (archive != null)
                        foreach (var a in archive)
                            if (a is ChoiceLetter l && l.arrivalTick == s.startTick && !(l is ChoiceLetter_Situation) && IsStartLetter(l, s.def))
                            {
                                text = WorldEventsMath.AboutFromLetter(l.Text.Resolve(), forColony) ?? "";
                                if (text.Length > 0) break;
                            }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world events page: the start letter", e);
                    text = "";
                }
                if (fromArchive.Count > 64) fromArchive.Clear();
                fromArchive[key] = text;
            }
            return text.Length > 0 ? text : Steady(s, s.def.texts, 1);
        }

        private static bool IsStartLetter(Letter l, WorldSituationDef def) =>
            l.def == WorldSituationDefOf.Council_WorldNews || l.def == WorldSituationDefOf.Council_WorldNewsBad || def?.letter != null && l.def == def.letter;

        private static string forColonyStart;

        /// <summary>The words the start letter's closing paragraph opens with ("For the colony:"), read from its key.</summary>
        private static string ForColonyStart()
        {
            if (forColonyStart != null) return forColonyStart;
            string raw = "CC_WS_ForTheColony".Translate().RawText ?? "";
            int cut = raw.IndexOf('{');
            return forColonyStart = (cut > 0 ? raw.Substring(0, cut) : raw).TrimEnd();
        }

        /// <summary>What it makes likelier or rarer while it lasts, in the game's names for them: a chip each, up or down, and the whole in words.</summary>
        private static void WhileItLasts(WorldSituation s, List<UiKit.PillSpec> chips, out string tip)
        {
            var up = new List<string>();
            var down = new List<string>();
            bool hooks = RimfolkPatches.On;
            foreach (var m in s.def.modifiers)
            {
                if (!m.Applies(s) || Mathf.Approximately(m.factor, 1f)) continue;
                string name = null;
                if (!m.incident.NullOrEmpty())
                {
                    if (!hooks) continue;
                    name = DefDatabase<IncidentDef>.GetNamedSilentFail(m.incident)?.label;
                }
                else if (!m.rimfolk.NullOrEmpty()) name = DefDatabase<IncidentDef>.GetNamedSilentFail(m.rimfolk)?.label;
                else if (m.Group.HasValue) name = ("CC_WS_Group_" + m.Group.Value).Translate();
                if (name.NullOrEmpty()) continue;
                var list = m.factor > 1f ? up : down;
                if (!list.Contains(name)) list.Add(name);
            }
            var lines = new List<string>();
            if (up.Count > 0) lines.Add("CC_WS_Likelier".Translate(TextUtil.JoinAnd(up)).Resolve());
            if (down.Count > 0) lines.Add("CC_WS_Rarer".Translate(TextUtil.JoinAnd(down)).Resolve());
            tip = lines.Count == 0 ? null : string.Join("\n", lines);
            foreach (var n in up) chips.Add(new UiKit.PillSpec(n, UiKit.Cool, Icons.TrendUp, tip));
            foreach (var n in down) chips.Add(new UiKit.PillSpec(n, UiKit.Cool, Icons.TrendDown, tip));
        }

        /// <summary>The other side, the people its letters name, the colonist it is about or sent away, those it hurt (its own people are in its head).</summary>
        private static string Who(WorldSituation s, bool peopleInHead)
        {
            var ctx = s.ctx;
            var lines = new List<string>();
            if (ctx.faction != null && !peopleInHead) lines.Add(T("CC_WEv_People", People(ctx.faction)));
            if (ctx.enemy != null && ctx.enemy != ctx.faction) lines.Add(T("CC_WEv_Enemy", People(ctx.enemy)));
            var named = new List<string>();
            var seen = new HashSet<Pawn>();
            void Name(Pawn p)
            {
                if (p == null || p.IsColonist || !seen.Add(p)) return;
                named.Add(Person(p));
            }
            if (s.Num("hasX") == 1) Name(ctx.stranger);
            if (s.Num("hasOther") == 1) Name(ctx.other);
            foreach (var p in s.held) Name(p);
            if (named.Count > 0) lines.Add(T("CC_WEv_Named", TextUtil.JoinAnd(named)));
            if (s.def.colonist != null && ctx.a != null && ctx.a.IsColonist && !ctx.a.Dead) lines.Add(T("CC_WEv_Colonist", Person(ctx.a)));
            var errand = FarErrands.Of(s);
            if (errand?.x != null) lines.Add(T("CC_WEv_AwayAt", Person(errand.x), ctx.placeName.NullOrEmpty() ? "CC_WS_Away_ThePlace".Translate().Resolve() : ctx.placeName));
            var hurt = s.sufferers.Where(p => p != null).Select(p => Person(p)).ToList();
            if (hurt.Count > 0) lines.Add(T("CC_WEv_Hurt", TextUtil.JoinAnd(hurt)));
            if (lines.Count == 0 && ctx.faction == null) lines.Add(T("CC_WEv_NoPeople"));
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        /// <summary>The colony's part: what it did so far, how often it took part, its numbers in words, and what it did to its town's fortunes.</summary>
        private static string Part(WorldSituation s)
        {
            var lines = new List<string>();
            if (s.deeds.Count > 0) lines.Add("CC_WS_ColonyPart".Translate(TextUtil.JoinAnd(s.deeds.Select(d => SituationContext.Filled(s.ctx, d)).Distinct().ToList())).Resolve());
            lines.Add(T("CC_WEv_Part_" + WorldEventsMath.PartKey(s.help), s.help));
            // Its numbers, where they mean something to the colony.
            int owed = s.Num("owed");
            if (owed > 0) lines.Add(T("CC_WEv_Owed", owed));
            if (s.Num("repelled") > 0) lines.Add(T("CC_WEv_Repelled", s.Num("repelled")));
            if (s.Num("gifts") > 0) lines.Add(T("CC_WEv_Gifts", s.Num("gifts")));
            if (s.Num("seen") > 0) lines.Add(T("CC_WEv_Seen", s.Num("seen")));
            if (s.Num("bounty") > 0) lines.Add(T("CC_WEv_Bounty", s.Num("bounty")));
            // What it did to its town's fortunes, where the region keeps them (a town within the map's reach).
            int fortuneDays = s.Num(RegionFortunes.AppliedKey);
            if (fortuneDays > 0 && Math.Abs(s.def.prosperity) > 0.01f && RegionBook.FortunesOn && !s.ctx.placeName.NullOrEmpty())
            {
                var town = ThingRefs.Settlement(s.place.IsNone ? ThingRef.None : ThingRef.From(s.place));
                if (town != null && RegionTowns.InReach(town.Tile))
                    lines.Add(T(s.def.prosperity > 0f ? "CC_WEv_FortuneUp" : "CC_WEv_FortuneDown", s.ctx.placeName, fortuneDays));
            }
            return string.Join("\n", lines);
        }

        /// <summary>
        /// What has happened, as marks on the card's line, oldest first: when it began, its letters and messages, the colony's
        /// answers (each under its question when it came right after it) with what they changed as chips. For one that began
        /// before its steps were kept, the colony's answers from the history and a note on where its letters are. The newest
        /// <see cref="WorldEventsMath.LineShown"/> show; the rest fold away under "earlier".
        /// </summary>
        private static void Happened(WorldSituation s, EventCard c)
        {
            var all = c.allMarks;
            all.Add(new Mark { kind = MarkKind.Began, day = Day(s.startTick), title = T("CC_WEv_ItBegan"), text = s.stepsKept && s.steps.Count == 0 ? T("CC_WEv_NothingYet") : null });
            if (s.stepsKept)
            {
                var beats = new List<string>();
                var asked = new List<bool>();
                var answers = new List<bool>();
                foreach (var st in s.steps)
                {
                    beats.Add(st?.beat);
                    asked.Add(st != null && st.asked);
                    answers.Add(st != null && st.IsAnswer);
                }
                int open = c.waiting != null ? WorldEventsMath.OpenQuestion(beats, asked, answers, c.waiting.beatKey) : -1;
                for (int i = 0; i < s.steps.Count; i++)
                {
                    var st = s.steps[i];
                    if (st == null) continue;
                    var prev = i > 0 ? s.steps[i - 1] : null;
                    bool under = prev != null && WorldEventsMath.UnderQuestion(prev.beat, prev.asked, prev.IsAnswer, st.beat, st.IsAnswer);
                    all.Add(StepMark(st, under, i == open));
                }
            }
            else
            {
                // Begun before its steps were kept: the colony's answers from the history, and where its letters are.
                OldAnswers(s, all);
                all.Add(new Mark { kind = MarkKind.Note, text = T("CC_WEv_OldSteps") });
            }
            Fold(c, false);
        }

        /// <summary>The marks shown: all, or the newest (the start always first, an answer never without its question).</summary>
        internal static void Fold(EventCard c, bool showAll)
        {
            c.marks.Clear();
            var all = c.allMarks;
            if (all.Count == 0) return;
            // The start is always first; the steps after it fold.
            int steps = all.Count - 1;
            int first = WorldEventsMath.FirstShown(steps, showAll, i => all[i + 1].under);
            c.earlier = first;
            c.earlierLabel = first == 1 ? T("CC_WEv_EarlierOne") : first > 0 ? T("CC_WEv_Earlier", first) : null;
            c.marks.Add(all[0]);
            for (int i = 1 + first; i < all.Count; i++) c.marks.Add(all[i]);
            // A day is written once, beside the first of its marks.
            string day = null;
            foreach (var m in c.marks)
            {
                m.dayShown = !m.day.NullOrEmpty() && m.day != day;
                if (!m.day.NullOrEmpty()) day = m.day;
            }
        }

        private static Mark StepMark(SituationStep st, bool under, bool open)
        {
            var m = new Mark { day = Day(st.tick), under = under, open = open };
            if (st.IsAnswer)
            {
                m.kind = MarkKind.Answer;
                m.title = under ? null : st.title;
                m.byDefault = st.byDefault;
                m.wrong = st.risk;
                m.answerLead = T(st.byDefault ? "CC_WEv_AnswerByDefaultLead" : "CC_WEv_AnswerLead");
                m.answer = (st.answer ?? "").TrimEnd('.', ' ');
                m.text = st.text;
                if (st.risk) m.note = T("CC_WEv_WentWrong");
            }
            else
            {
                m.kind = st.asked ? MarkKind.Question : st.title.NullOrEmpty() ? MarkKind.Message : MarkKind.Letter;
                m.title = st.title;
                m.text = st.text;
            }
            Chips(m.chips, st.moved, st.gave);
            return m;
        }

        /// <summary>What a step or an ending changed, a chip each: the colony's goods and silver first, then goodwill and fortunes; up or down by their sign.</summary>
        private static void Chips(List<UiKit.PillSpec> chips, string moved, string gave)
        {
            foreach (var item in WorldEventsMath.SplitItems(gave))
                chips.Add(Chip(item, "CC_WEv_GaveTip"));
            foreach (var item in WorldEventsMath.SplitMoved(moved, "CC_And".Translate().Resolve()))
                chips.Add(Chip(item, "CC_WEv_MovedTip"));
        }

        private static UiKit.PillSpec Chip(string item, string tipKey)
        {
            int sign = WorldEventsMath.SignOf(item);
            return new UiKit.PillSpec(item, sign > 0 ? UiKit.Good : sign < 0 ? UiKit.Bad : UiKit.Faint, sign > 0 ? Icons.TrendUp : sign < 0 ? Icons.TrendDown : null,
                T(tipKey, item));
        }

        /// <summary>The colony's answers to a world event that began before its steps were kept, from the history's answers' log.</summary>
        private static void OldAnswers(WorldSituation s, List<Mark> marks)
        {
            var who = s.ctx.faction != null ? Refs.Of(s.ctx.faction) : Ref.None;
            if (who.IsNone) return;
            string question = s.def.LabelCap.ToString();
            var found = History.Of(who, new[] { AnswerMath.KindFor("worldEvent") }, s.startTick - 1, 24);
            for (int i = found.Count - 1; i >= 0; i--)
            {
                var e = found[i];
                if (e?.values == null || AnswerMath.Get(e.values, AnswerMath.Question) != question || !WorldEventsMath.Within(e.tick, s.startTick, -1)) continue;
                string answer = AnswerMath.Get(e.values, AnswerMath.Answer);
                if (answer.NullOrEmpty()) continue;
                bool byDefault = AnswerMath.ByDefault(e.values);
                string body = AnswerMath.Get(e.values, AnswerMath.Outcome) ?? "";
                string came = Chronicle.CameOf(e.values);
                if (!came.NullOrEmpty()) body = (body + " " + came).Trim();
                marks.Add(new Mark
                {
                    kind = MarkKind.Answer, day = Day(e.tick), byDefault = byDefault, answerLead = T(byDefault ? "CC_WEv_AnswerByDefaultLead" : "CC_WEv_AnswerLead"),
                    answer = answer.TrimEnd('.', ' '), text = body.NullOrEmpty() ? null : body
                });
            }
        }

        /// <summary>Its question waiting for the colony's answer on the letter stack, or null.</summary>
        private static ChoiceLetter_Situation Waiting(WorldSituation s)
        {
            var stack = Find.LetterStack?.LettersListForReading;
            if (stack == null) return null;
            foreach (var l in stack)
                if (l is ChoiceLetter_Situation c && !c.resolved && c.ctx?.situationId == s.id)
                    return c;
            return null;
        }

        private static readonly Dictionary<WorldSituationDef, HashSet<string>> answerFlags = new Dictionary<WorldSituationDef, HashSet<string>>();

        /// <summary>The flags a world event's answers set: the only ones the colony can know of.</summary>
        private static HashSet<string> AnswerFlags(WorldSituationDef def)
        {
            if (answerFlags.TryGetValue(def, out var set)) return set;
            set = new HashSet<string>();
            foreach (var b in def.beats)
                if (b.options != null)
                    foreach (var o in b.options)
                    {
                        if (o.flags != null) set.UnionWith(o.flags);
                        if (o.riskFlags != null) set.UnionWith(o.riskFlags);
                    }
            answerFlags[def] = set;
            return set;
        }

        /// <summary>
        /// What may come, the line's dashed end: something an answer set going, then how it may end, of the endings the colony
        /// can know of, in the order its time running out would try them.
        /// </summary>
        private static void Coming(WorldSituation s, EventCard c)
        {
            if (s.beats.Any(b => s.def.Beat(b.key)?.called == true)) c.coming.Add(new Mark { kind = MarkKind.Coming, text = T("CC_WEv_StillToCome") });
            var def = s.def;
            var known = AnswerFlags(def);
            var flagsNow = new HashSet<string>(s.flags);
            var endings = def.endings.Where(e => e != null && e.timeout).ToList();
            var show = WorldEventsMath.EndingsToShow(endings.Count,
                i => WorldEventsMath.EndingKnown(endings[i].requires, endings[i].forbids, known, flagsNow),
                i => WorldEventsMath.EndingHelp(endings[i].minHelp, endings[i].maxHelp, s.help),
                i => endings[i].chance >= 1f);
            var seen = new HashSet<string>();
            foreach (int i in show)
            {
                var e = endings[i];
                string title = Steady(s, e.titles, 7 + i);
                if (title.NullOrEmpty() && !e.chronicle.NullOrEmpty()) title = WorldSituationWorker.Sentences(s.ctx.Format(e.chronicle));
                if (title.NullOrEmpty() || !seen.Add(title)) continue;
                c.coming.Add(new Mark { kind = MarkKind.Ending, text = WorldEventsMath.EndingHelp(e.minHelp, e.maxHelp, s.help) == 1 ? T("CC_WEv_MayEndHelp", title) : title });
            }
        }

        // ---------------- One that is over ----------------

        private static EventCard Over(SituationRecord r, int now, float longitude)
        {
            var def = DefDatabase<WorldSituationDef>.GetNamedSilentFail(r.defName ?? "");
            var c = new EventCard { key = "o" + r.startTick + ":" + r.defName, people = r.faction != null && !r.faction.defeated ? r.faction : null };
            Head(c, def, r.name, r.label ?? r.Called);
            int days = Mathf.Max(1, WorldEventsMath.DaysSince(r.endTick, r.startTick));
            c.sub = T("CC_WEv_RanShort", WorldEventsMath.DayOf(r.startTick), WorldEventsMath.DayOf(r.endTick));
            c.lately = WorldEventsMath.Lately(now, r.endTick);
            try
            {
                long abs = GenDate.TickGameToAbs(r.endTick);
                var quadrum = GenDate.Quadrum(abs, longitude);
                int year = GenDate.Year(abs, longitude);
                c.season = WorldEventsMath.SeasonKey(year, (int)quadrum);
                c.seasonLabel = T("CC_WEv_SeasonHead", quadrum.Label(), year);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world events page: an ended one's season", e);
                c.seasonLabel = "";
            }
            string placeName = !r.placeName.NullOrEmpty() ? r.placeName : PlaceName(r.place);
            // How it ended: its ending letter's title and line, or, for one that ended before they were kept, its ending's line.
            if (r.ending == WorldSituations.Quietly) c.how = T("CC_WEv_Quiet");
            else if (!r.endTitle.NullOrEmpty()) c.how = r.endText.NullOrEmpty() ? r.endTitle : T("CC_WEv_TitleText", r.endTitle, r.endText);
            else
            {
                var e = def?.Ending(r.ending);
                string line = e == null ? null : WorldEventsMath.FillBasic(Flavor.Strip(e.chronicle ?? e.titles?.FirstOrDefault() ?? ""), r.name ?? def.label, placeName, r.faction?.Name);
                c.how = line.NullOrEmpty() ? T("CC_WEv_EndedPlain") : WorldSituationWorker.Sentences(line);
            }
            // The colony's part, at the head of its row; what came of it in words; what it changed as chips.
            c.ended = WorldEventsMath.PartOf(r.helped, r.faction != null, r.help);
            c.partWord = T("CC_WEv_EndedPart_" + c.ended);
            var came = new List<string>();
            if (r.deeds.Count > 0) came.Add("CC_WS_YourPart".Translate(TextUtil.JoinAnd(r.deeds)).Resolve());
            if (c.ended == EndedPart.Helped) came.Add(T("CC_WEv_Helped", People(r.faction)));
            else came.Add(T(c.ended == EndedPart.TookPart ? "CC_WEv_TookPart" : "CC_WEv_KeptOut"));
            if (!r.moved.NullOrEmpty()) came.Add(T("CC_WEv_Changed", r.moved));
            c.cameOf = string.Join("\n", came);
            c.chips.Clear();
            Chips(c.chips, r.moved, r.gave);
            c.statusTip = T("CC_WEv_Ran", WorldEventsMath.DayOf(r.startTick), WorldEventsMath.DayOf(r.endTick), days);
            Where(c, r.place, placeName, r.faction, false);
            return c;
        }

        private static string PlaceName(Ref place)
        {
            if (place.IsNone) return null;
            var t = ThingRef.From(place);
            string n = ThingRefs.Exists(t) ? ThingRefs.Name(t) : null;
            return n == "?" ? null : n;
        }

        // ---------------- Where ----------------

        /// <summary>
        /// Where it is, in words, and whether the region map can show it: on the map (the map centres on it), past the map's
        /// edge (an arrow points to it there), gone, on another layer of the world, or with no one place (among its people).
        /// With <paramref name="far"/> (a running one) also how far it is by caravan and which way, and the small sketch of
        /// where it lies on the map's square: the game's caravan estimate, kept per place, is left out for the ended ones so a
        /// long list costs nothing.
        /// </summary>
        private static void Where(EventCard c, Ref place, string placeName, Faction people, bool far)
        {
            var r = place.IsNone ? ThingRef.None : ThingRef.From(place);
            bool has = !r.IsNone && r.IsPlace;
            var tile = has ? ThingRefs.TileOf(r) : PlanetTile.Invalid;
            bool exists = tile.Valid;
            bool same = false, onMap = false;
            double x = 0, y = 0;
            int reach = Mathf.Clamp(ColonyCouncilMod.Settings?.regionMapRadius ?? (int)RegionMath.DefaultReach, RegionMapView.ReachMin, RegionMapView.ReachMax);
            if (exists && RegionMap.HomeTile(out var layer, out var home) && RegionMap.Where(layer, home, tile, out x, out y))
            {
                same = true;
                // As the region map draws its tiles: those whose middle is inside the square and a row past it (RegionMap.Draw).
                onMap = RegionMapMath.InSquare(x, y, RegionMapMath.Half(reach) + 1.0);
            }
            c.place = r;
            c.show = WorldEventsMath.PlaceShow(has, exists, same, onMap);
            c.placeName = placeName.NullOrEmpty() && has ? ThingRefs.Name(r) : placeName;
            string name = has && exists ? ThingRefs.Link(c.placeName, r) : c.placeName;
            c.farText = c.mapText = null;
            switch (c.show)
            {
                case EventPlaceShow.None:
                    c.whereText = people != null ? T("CC_WEv_NoPlace", People(people)) : T("CC_WEv_NoPlaceAtAll");
                    break;
                case EventPlaceShow.Gone:
                    c.whereText = T("CC_WEv_Gone", c.placeName.NullOrEmpty() ? T("CC_WEv_ItsPlace") : c.placeName);
                    break;
                case EventPlaceShow.Elsewhere:
                    c.whereText = T("CC_WEv_Elsewhere", name);
                    break;
                default:
                    var town = ThingRefs.Settlement(r);
                    string what = town != null && r.kind == ThingKind.Town ? CardWords.TownKind(town) : null;
                    c.whereText = what.NullOrEmpty() ? T("CC_WEv_At", name) : T("CC_WEv_AtTown", name, what);
                    if (far && Math.Abs(x) + Math.Abs(y) > 0.5)
                    {
                        string distance = CardWords.Distance(tile);
                        string dir = T("CC_WEv_Toward", ("CC_WS_Dir_" + WorldEventsMath.Dir8(x, y)).Translate().Resolve());
                        c.farText = distance.NullOrEmpty() ? dir : distance + " " + dir;
                    }
                    c.mapText = c.show == EventPlaceShow.OnMap ? T("CC_WEv_OnMap") : T("CC_WEv_Beyond", reach);
                    // The sketch: home in the middle of the map's square, the place on it or an arrow at its edge toward it.
                    c.sketch = far;
                    c.px = x;
                    c.py = y;
                    c.half = RegionMapMath.Half(reach);
                    break;
            }
            c.tip = c.show == EventPlaceShow.Beyond ? T("CC_WEv_ShowBeyondTip", c.placeName) : T("CC_WEv_ShowTip", c.placeName);
        }

        // ---------------- Words ----------------

        private static string T(string key, params object[] args)
        {
            var named = new NamedArgument[args.Length];
            for (int i = 0; i < args.Length; i++) named[i] = new NamedArgument(args[i], i.ToString());
            return key.Translate(named).Resolve();
        }

        private static string Day(int tick) => T("CC_WEv_Day", WorldEventsMath.DayOf(tick));

        private static string People(Faction f) => f == null ? "" : ThingRefs.Link(f.Name, ThingRefs.Of(f));

        private static string Person(Pawn p, bool link = true) => p == null ? "" : link ? ThingRefs.Link(p.LabelShort, ThingRefs.Of(p)) : p.LabelShort;
    }
}
