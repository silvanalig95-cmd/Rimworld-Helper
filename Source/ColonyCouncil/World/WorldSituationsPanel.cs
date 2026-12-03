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
    /// The cards of the region window's World events page (UI/Region/WorldEventsView.cs; the player, 3 December 2026: "there
    /// should be a dedicated world event part of the ui somewhere ... Showing what the world event is about, what happened as a
    /// result of it etc"). A running world event's card: its name and when it began; what it is about (its start letter's
    /// own words); what it means for the colony and what it makes likelier or rarer; who it concerns (its people, the other
    /// side, those its letters name, the colonist it sent away, those it hurt); where it is, in words and with "Show on the
    /// map" where the region map can show it; what has happened (its letters and the colony's answers with what they
    /// changed, the colony's part, its numbers in words); what is still open (a question waiting, with its letter a click
    /// away, how long it may still last in words, never a countdown); and how it may end, of the endings the colony can know
    /// of. An ended one's: how it ended, what came of it, where. Every name is a link to its card. The world events' own lines
    /// keep their style; everything around them is plain. No world event names a god by more than its letters did. Built at
    /// most once a second, measured again only when the width changes.
    /// </summary>
    public static class WorldSituationsPanel
    {
        /// <summary>What goes on in the world: the world's colour (UI/UiKit.cs's tokens; the old tan gave way).</summary>
        private static Color Accent => UiKit.World;
        private const float IconX = 10f;
        private const float TextX = 46f;
        private const float ButtonH = 26f;

        /// <summary>One part of a card: its small heading and its words (with links).</summary>
        internal sealed class Part
        {
            public string head, text;
            public float h;
        }

        /// <summary>One world event's card: running (its id) or over (-1).</summary>
        internal sealed class EventCard
        {
            public int id = -1;
            public string title, sub, tip;
            public Faction people;
            public ThingRef place = ThingRef.None;
            public string placeName;
            public EventPlaceShow show;
            public ChoiceLetter_Situation waiting;
            public readonly List<Part> parts = new List<Part>();
            public float width = -1f, height;

            public bool HasButtons => WorldEventsMath.CanShow(show) || waiting != null;
        }

        internal static List<EventCard> running = new List<EventCard>(), over = new List<EventCard>();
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
            }
        }

        private static void Build(WorldSituations inst)
        {
            var r = new List<EventCard>();
            var o = new List<EventCard>();
            if (inst != null)
            {
                int now = Find.TickManager.TicksGame;
                foreach (var s in inst.Running.OrderBy(s => s.startTick))
                    if (s?.def != null)
                        r.Add(Running(s, now));
                for (int i = inst.history.Count - 1; i >= 0; i--)
                    if (inst.history[i] != null)
                        o.Add(Over(inst.history[i]));
            }
            running = r;
            over = o;
        }

        // ---------------- A running world event ----------------

        private static EventCard Running(WorldSituation s, int now)
        {
            var ctx = s.ctx;
            var c = new EventCard { id = s.id, title = s.Label, people = ctx.faction };
            int ago = WorldEventsMath.DaysSince(now, s.startTick), day = WorldEventsMath.DayOf(s.startTick);
            c.sub = ago <= 0 ? T("CC_WEv_BeganToday", day) : ago == 1 ? T("CC_WEv_BeganYesterday", day) : T("CC_WEv_Began", day, ago);
            Add(c, "CC_WEv_About", AboutOf(s));
            var forColony = new List<string>();
            string summary = Summary(s);
            if (!summary.NullOrEmpty()) forColony.Add(summary);
            string changes = WhileItLasts(s);
            if (!changes.NullOrEmpty()) forColony.Add(changes);
            Add(c, "CC_WEv_ForColony", string.Join("\n", forColony));
            Add(c, "CC_WEv_Who", Who(s));
            Where(c, s.place, ctx.placeName, ctx.faction, true);
            Add(c, "CC_WEv_Happened", Happened(s));
            c.waiting = Waiting(s);
            Add(c, "CC_WEv_Open", Open(s, c.waiting));
            Add(c, "CC_WEv_MayEnd", MayEnd(s));
            return c;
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

        /// <summary>What it makes likelier or rarer while it lasts, in the game's names for them.</summary>
        public static string WhileItLasts(WorldSituation s)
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
                (m.factor > 1f ? up : down).Add(name);
            }
            var lines = new List<string>();
            if (up.Count > 0) lines.Add("CC_WS_Likelier".Translate(TextUtil.JoinAnd(up.Distinct().ToList())).Resolve());
            if (down.Count > 0) lines.Add("CC_WS_Rarer".Translate(TextUtil.JoinAnd(down.Distinct().ToList())).Resolve());
            return lines.Count == 0 ? null : string.Join(" ", lines);
        }

        /// <summary>Its people, the other side, the people its letters name, the colonist it is about or sent away, those it hurt.</summary>
        private static string Who(WorldSituation s)
        {
            var ctx = s.ctx;
            var lines = new List<string>();
            if (ctx.faction != null) lines.Add(T("CC_WEv_People", People(ctx.faction)));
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
            var hurt = s.sufferers.Where(p => p != null).Select(Person).ToList();
            if (hurt.Count > 0) lines.Add(T("CC_WEv_Hurt", TextUtil.JoinAnd(hurt)));
            if (lines.Count == 0) lines.Add(T("CC_WEv_NoPeople"));
            return string.Join("\n", lines);
        }

        /// <summary>
        /// What has happened: its letters and the colony's answers with what they changed, oldest first (from the history's
        /// answers for one that began before the page kept them), the colony's part, and its numbers in words.
        /// </summary>
        private static string Happened(WorldSituation s)
        {
            var lines = new List<string>();
            if (s.stepsKept)
            {
                foreach (var st in s.steps) lines.Add(StepLine(st));
                if (lines.Count == 0) lines.Add(T("CC_WEv_NothingYet"));
            }
            else
            {
                // Begun before its steps were kept: the colony's answers from the history, and where its letters are.
                lines.AddRange(OldAnswers(s));
                lines.Add(T("CC_WEv_OldSteps"));
            }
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

        /// <summary>One step in words: "Day 26: Timber from the rafts: ..." or "Day 26: The colony answered "...". ...".</summary>
        private static string StepLine(SituationStep st)
        {
            string body;
            if (st.IsAnswer)
            {
                body = T(st.byDefault ? "CC_WEv_AnsweredByDefault" : "CC_WEv_Answered", st.answer.TrimEnd('.', ' '), st.text ?? "").TrimEnd();
                if (st.risk) body += " " + T("CC_WEv_WentWrong");
            }
            else body = st.title.NullOrEmpty() ? st.text ?? "" : st.text.NullOrEmpty() ? st.title : T("CC_WEv_TitleText", st.title, st.text);
            if (!st.moved.NullOrEmpty()) body += " " + T("CC_WEv_Changed", st.moved);
            return T("CC_WEv_DayLine", WorldEventsMath.DayOf(st.tick), body);
        }

        /// <summary>The colony's answers to a world event that began before its steps were kept, from the history's answers' log.</summary>
        private static List<string> OldAnswers(WorldSituation s)
        {
            var lines = new List<string>();
            var who = s.ctx.faction != null ? Refs.Of(s.ctx.faction) : Ref.None;
            if (who.IsNone) return lines;
            string question = s.def.LabelCap.ToString();
            var found = History.Of(who, new[] { AnswerMath.KindFor("worldEvent") }, s.startTick - 1, 24);
            for (int i = found.Count - 1; i >= 0; i--)
            {
                var e = found[i];
                if (e?.values == null || AnswerMath.Get(e.values, AnswerMath.Question) != question || !WorldEventsMath.Within(e.tick, s.startTick, -1)) continue;
                string answer = AnswerMath.Get(e.values, AnswerMath.Answer);
                if (answer.NullOrEmpty()) continue;
                string body = T(AnswerMath.ByDefault(e.values) ? "CC_WEv_AnsweredByDefault" : "CC_WEv_Answered", answer.TrimEnd('.', ' '), AnswerMath.Get(e.values, AnswerMath.Outcome)).TrimEnd();
                string came = Chronicle.CameOf(e.values);
                if (!came.NullOrEmpty()) body += " " + came;
                lines.Add(T("CC_WEv_DayLine", WorldEventsMath.DayOf(e.tick), body));
            }
            return lines;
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

        /// <summary>What is still open: a question waiting, what an answer set going, and how long it may still last, in words.</summary>
        private static string Open(WorldSituation s, ChoiceLetter_Situation waiting)
        {
            var lines = new List<string>();
            if (waiting != null) lines.Add(T("CC_WEv_Waiting", waiting.Label.Resolve()));
            else lines.Add(T("CC_WEv_NothingWaits"));
            if (s.beats.Any(b => s.def.Beat(b.key)?.called == true)) lines.Add(T("CC_WEv_StillToCome"));
            var errand = FarErrands.Of(s);
            var lasting = WorldEventsMath.Lasting(s.TicksLeft, s.pendingTick > 0 && !s.pendingEnding.NullOrEmpty(), errand != null);
            lines.Add(lasting == EventLasting.WaitsForErrand && errand?.x != null ? T("CC_WEv_Last_WaitsForErrand", Person(errand.x)) : T("CC_WEv_Last_" + lasting));
            return string.Join("\n", lines);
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

        /// <summary>How it may end: the endings the colony can know of, in the order its time running out would try them.</summary>
        private static string MayEnd(WorldSituation s)
        {
            var def = s.def;
            var known = AnswerFlags(def);
            var flagsNow = new HashSet<string>(s.flags);
            var endings = def.endings.Where(e => e != null && e.timeout).ToList();
            var show = WorldEventsMath.EndingsToShow(endings.Count,
                i => WorldEventsMath.EndingKnown(endings[i].requires, endings[i].forbids, known, flagsNow),
                i => WorldEventsMath.EndingHelp(endings[i].minHelp, endings[i].maxHelp, s.help),
                i => endings[i].chance >= 1f);
            var lines = new List<string>();
            foreach (int i in show)
            {
                var e = endings[i];
                string title = Steady(s, e.titles, 7 + i);
                if (title.NullOrEmpty() && !e.chronicle.NullOrEmpty()) title = WorldSituationWorker.Sentences(s.ctx.Format(e.chronicle));
                if (title.NullOrEmpty() || lines.Contains(title)) continue;
                lines.Add(WorldEventsMath.EndingHelp(e.minHelp, e.maxHelp, s.help) == 1 ? T("CC_WEv_MayEndHelp", title) : title);
            }
            return string.Join("\n", lines);
        }

        // ---------------- One that is over ----------------

        private static EventCard Over(SituationRecord r)
        {
            var def = DefDatabase<WorldSituationDef>.GetNamedSilentFail(r.defName ?? "");
            var c = new EventCard { title = r.label ?? r.Called, people = r.faction != null && !r.faction.defeated ? r.faction : null };
            int days = Mathf.Max(1, WorldEventsMath.DaysSince(r.endTick, r.startTick));
            c.sub = T("CC_WEv_Ran", WorldEventsMath.DayOf(r.startTick), WorldEventsMath.DayOf(r.endTick), days);
            string placeName = !r.placeName.NullOrEmpty() ? r.placeName : PlaceName(r.place);
            // How it ended: its ending letter's title and line, or, for one that ended before they were kept, its ending's line.
            string how;
            if (r.ending == WorldSituations.Quietly) how = T("CC_WEv_Quiet");
            else if (!r.endTitle.NullOrEmpty()) how = r.endText.NullOrEmpty() ? r.endTitle : T("CC_WEv_TitleText", r.endTitle, r.endText);
            else
            {
                var e = def?.Ending(r.ending);
                string line = e == null ? null : WorldEventsMath.FillBasic(Flavor.Strip(e.chronicle ?? e.titles?.FirstOrDefault() ?? ""), r.name ?? def.label, placeName, r.faction?.Name);
                how = line.NullOrEmpty() ? T("CC_WEv_EndedPlain") : WorldSituationWorker.Sentences(line);
            }
            Add(c, "CC_WEv_Ended", how);
            var came = new List<string>();
            if (!r.moved.NullOrEmpty()) came.Add(T("CC_WEv_Changed", r.moved));
            if (r.deeds.Count > 0) came.Add("CC_WS_YourPart".Translate(TextUtil.JoinAnd(r.deeds)).Resolve());
            if (r.helped && r.faction != null) came.Add(T("CC_WEv_Helped", People(r.faction)));
            else came.Add(T(r.help > 0 ? "CC_WEv_TookPart" : "CC_WEv_KeptOut"));
            Add(c, "CC_WEv_CameOf", string.Join("\n", came));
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
        /// With <paramref name="far"/> (a running one) also how far it is by caravan and which way: the game's caravan estimate,
        /// kept per place, is left out for the ended ones so a long list costs nothing.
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
            var lines = new List<string>();
            switch (c.show)
            {
                case EventPlaceShow.None:
                    lines.Add(people != null ? T("CC_WEv_NoPlace", People(people)) : T("CC_WEv_NoPlaceAtAll"));
                    break;
                case EventPlaceShow.Gone:
                    lines.Add(T("CC_WEv_Gone", c.placeName.NullOrEmpty() ? T("CC_WEv_ItsPlace") : c.placeName));
                    break;
                case EventPlaceShow.Elsewhere:
                    lines.Add(T("CC_WEv_Elsewhere", name));
                    break;
                default:
                    var town = ThingRefs.Settlement(r);
                    string what = town != null && r.kind == ThingKind.Town ? CardWords.TownKind(town) : null;
                    lines.Add(what.NullOrEmpty() ? T("CC_WEv_At", name) : T("CC_WEv_AtTown", name, what));
                    if (far && Math.Abs(x) + Math.Abs(y) > 0.5)
                    {
                        string distance = CardWords.Distance(tile);
                        string dir = T("CC_WEv_Toward", ("CC_WS_Dir_" + WorldEventsMath.Dir8(x, y)).Translate().Resolve());
                        lines.Add(distance.NullOrEmpty() ? dir : distance + " " + dir);
                    }
                    lines.Add(c.show == EventPlaceShow.OnMap ? T("CC_WEv_OnMap") : T("CC_WEv_Beyond", reach));
                    break;
            }
            Add(c, "CC_WEv_Where", string.Join("\n", lines));
            c.tip = c.show == EventPlaceShow.Beyond ? T("CC_WEv_ShowBeyondTip", c.placeName) : T("CC_WEv_ShowTip", c.placeName);
        }

        // ---------------- Words ----------------

        private static string T(string key, params object[] args)
        {
            var named = new NamedArgument[args.Length];
            for (int i = 0; i < args.Length; i++) named[i] = new NamedArgument(args[i], i.ToString());
            return key.Translate(named).Resolve();
        }

        private static string People(Faction f) => f == null ? "" : ThingRefs.Link(f.Name, ThingRefs.Of(f));

        private static string Person(Pawn p) => p == null ? "" : ThingRefs.Link(p.LabelShort, ThingRefs.Of(p));

        private static void Add(EventCard c, string headKey, string text)
        {
            if (text.NullOrEmpty()) return;
            c.parts.Add(new Part { head = headKey.Translate().Resolve(), text = text });
        }

        // ---------------- Drawing ----------------

        /// <summary>The card's height at this width, worked out again only when the width changes.</summary>
        internal static float Measure(EventCard c, float w)
        {
            if (Mathf.Abs(c.width - w) < 0.5f) return c.height;
            c.width = w;
            float tw = w - TextX - 10f;
            float h = 8f + 24f;
            if (!c.sub.NullOrEmpty()) h += 18f;
            foreach (var p in c.parts)
            {
                p.h = LinkText.Height(p.text, tw);
                h += 6f + 16f + p.h;
            }
            if (c.HasButtons) h += 8f + ButtonH;
            c.height = h + 10f;
            return c.height;
        }

        /// <summary>A card: its badge, name and people, when, then each part under its small heading, and its buttons.</summary>
        internal static void Draw(Rect r, EventCard c, bool lit)
        {
            UiKit.Card(r, UiKit.WithAlpha(Accent, c.id >= 0 ? 0.8f : 0.4f), lit, false);
            UiKit.Badge(new Rect(r.x + IconX, r.y + 8f, 28f, 28f), Icons.WorldEvent, c.id >= 0 ? Accent : UiKit.Faint);
            float x = r.x + TextX, w = r.width - TextX - 10f;
            float cy = r.y + 6f;
            float chipW = 0f;
            if (c.people != null && !c.people.defeated)
            {
                float maxChip = Mathf.Min(220f, w * 0.45f);
                chipW = UiKit.FactionChipWidth(c.people, 22f, maxChip);
                UiKit.FactionChip(r.xMax - 8f - chipW, cy, c.people, 22f, maxChip, true);
                chipW += 8f;
            }
            UiKit.LabelFit(new Rect(x, cy, w - chipW, 24f), c.title, UiKit.HeaderColor);
            cy += 26f;
            if (!c.sub.NullOrEmpty())
            {
                UiKit.LabelFit(new Rect(x, cy - 2f, w, 18f), c.sub, UiKit.Faint, GameFont.Tiny);
                cy += 18f;
            }
            foreach (var p in c.parts)
            {
                cy += 6f;
                UiKit.LabelFit(new Rect(x, cy, w, 16f), p.head, UiKit.WithAlpha(Accent, 0.95f), GameFont.Tiny);
                cy += 16f;
                LinkText.Draw(new Rect(x, cy, w, p.h), p.text, UiKit.Ink);
                cy += p.h;
            }
            if (!c.HasButtons) return;
            cy += 8f;
            float bx = x;
            if (WorldEventsMath.CanShow(c.show))
            {
                string label = "CC_WEv_ShowOnMap".Translate();
                float bw = Mathf.Min(w, UiKit.KeptWidth(label, GameFont.Small) + 28f);
                if (UiKit.Button(new Rect(bx, cy, bw, ButtonH), label, ButtonKind.Normal, true, c.tip))
                    Cards.ShowOnMap(c.place, UiKit.WorldColor);
                bx += bw + 8f;
            }
            if (c.waiting != null && !c.waiting.resolved)
            {
                string label = "CC_WEv_OpenLetter".Translate();
                float bw = Mathf.Min(Mathf.Max(0f, x + w - bx), UiKit.KeptWidth(label, GameFont.Small) + 28f);
                if (bw > 40f && UiKit.Button(new Rect(bx, cy, bw, ButtonH), label, ButtonKind.Normal, true, "CC_WEv_OpenLetterTip".Translate()))
                    c.waiting.OpenLetter();
            }
        }
    }
}
