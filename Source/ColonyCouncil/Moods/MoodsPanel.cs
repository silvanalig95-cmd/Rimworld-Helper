using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Colony → Moods: every mood in the colony added up. What weighs on the colony and what lifts it, who has it and
    /// what to do about it, who is closest to breaking, and how much comes from the base game, Rimfolk and each mod.
    /// Compact (the default, the same switch as the Mood tab): the moods grouped by what the player can do, one line per
    /// kind of mood, its card a click away (MoodCompact). Details: every kind as a card. Everything is worked out about
    /// once a second, not every frame.
    /// </summary>
    public static class MoodsPanel
    {
        private static Vector2 scroll;
        private static float height = 800f;
        /// <summary>The compact view's folds, open card and groups' places.</summary>
        private static readonly CompactState state = new CompactState(false);

        private class Report
        {
            public List<PawnMood> pawns;
            public List<ColonyMoodLine> bad, good;
            public string summary, sources, badHeader, goodHeader, average;
            public Color averageColor;
            public List<PawnMood> shaky;
            /// <summary>Each of the shaky's names as a link to their card, made with the report.</summary>
            public List<string> shakyNames;
            /// <summary>The colony's mood these last days (a week and today), oldest first, for its line of days.</summary>
            public readonly List<float> moodDays = new List<float>();
            public HeartView.ColonyModel heart;
            public CompactModel compact;
            public string nothingBad;
            /// <summary>
            /// Where the moods come from, per colonist: each source (the base game, Rimfolk, each mod) with its sum, its number
            /// and its bar's share of the largest, worst first, drawn as chips (UiKitCouncilPeople.SourceChip).
            /// </summary>
            public readonly List<(string name, float sum, string number, float share)> sourceParts = new List<(string, float, string, float)>();
        }

        private static Report report;
        private static float reportAt = -1f;
        private static int reportView = -1;

        /// <summary>Forget the last game's colonists (called when a game loads).</summary>
        public static void Reset()
        {
            report = null;
            scroll = Vector2.zero;
            state.Forget();
            MoodSummary.Reset();
        }

        private static Report Build()
        {
            // The colony in view's own people with more than one colony, everyone a click away (UI/ColonyView.cs).
            var r = new Report { pawns = MoodInsight.Colonists().Where(ColonyView.Shows).Select(p => MoodInsight.MoodOf(p)).ToList() };
            var colony = MoodInsight.Colony(r.pawns);
            foreach (var c in colony) c.texts = MoodView.TextsFor(c);
            r.bad = colony.Where(c => !c.good && c.total < -0.05f).OrderBy(c => c.total).Take(20).ToList();
            r.good = colony.Where(c => c.good && c.total > 0.05f).OrderByDescending(c => c.total).Take(12).ToList();
            if (!MoodCompact.Details)
            {
                r.compact = MoodCompact.For(r.bad.Concat(r.good).ToList());
                r.nothingBad = "CC_MoodC_NothingBadColony".Translate().Resolve();
            }
            r.badHeader = "CC_Moods_Weighing".Translate() + "  (" + MoodView.Number(colony.Where(c => !c.good).Sum(c => c.total)) + ")";
            r.goodHeader = "CC_Moods_Lifting".Translate() + "  (" + MoodView.Number(colony.Where(c => c.good).Sum(c => c.total)) + ")";
            var history = CouncilGameComponent.Instance?.history;
            if (history != null)
                for (int i = Mathf.Max(0, history.Count - 8); i < history.Count; i++) r.moodDays.Add(history[i].mood * 100f);
            r.shaky = r.pawns.OrderBy(m => m.now - m.minor).Take(6).ToList();
            r.shakyNames = r.shaky.Select(m => ThingRefs.Link(m.pawn.LabelShort, ThingRefs.Of(m.pawn))).ToList();
            r.heart = HeartView.BuildColony(r.pawns.Select(m => m.pawn));
            if (r.pawns.Count > 0)
            {
                int near = r.pawns.Count(m => !m.pawn.InMentalState && m.now < m.minor + 0.05f);
                int inBreak = r.pawns.Count(m => m.pawn.InMentalState);
                float avg = r.pawns.Average(m => m.now);
                r.average = "CC_UI_Stat_AverageMood".Translate(avg.ToStringPercent()).Resolve();
                r.averageColor = near + inBreak > 0 ? UiKit.Warn : UiKit.Good;
                r.summary = "CC_Moods_Summary".Translate(avg.ToStringPercent(), near, r.pawns.Count).Resolve();
                if (inBreak > 0) r.summary += " " + "CC_Moods_InBreak".Translate(inBreak).Resolve();
                string sources = MoodView.Sources(r.pawns.SelectMany(m => m.lines), r.pawns.Count);
                if (sources != null) r.sources = sources + " " + "CC_Moods_PerColonist".Translate();
                // The same sums as chips with a little bar each, against the largest (MoodView.Sources' grouping and cut).
                var parts = r.pawns.SelectMany(m => m.lines).GroupBy(l => MoodInsight.SourceOf(l.def).name)
                    .Select(g => (name: g.Key, sum: g.Sum(l => l.mood) / Mathf.Max(1, r.pawns.Count)))
                    .Where(x => Mathf.Abs(x.sum) >= 0.5f).OrderBy(x => x.sum).ToList();
                float widest = CouncilPeopleLooksMath.Widest(parts.Select(x => x.sum));
                foreach (var (name, sum) in parts) r.sourceParts.Add((name, sum, MoodView.Number(sum), CouncilPeopleLooksMath.SourceShare(sum, widest)));
            }
            return r;
        }

        private static string sourcesHead;
        private static string SourcesHead => sourcesHead ??= "CC_UiRevCP_MoodSources".Translate();

        /// <summary>Where the moods come from as chips, each with its little bar and number, wrapping; the sentence as their tooltip. Returns the height used.</summary>
        private static float DrawSources(Report r, float y, float w)
        {
            if (r.sourceParts.Count == 0) return UiKit.Paragraph(0f, y, w, r.sources, MoodView.Faint) + 2f;
            float start = y;
            float hw = UiKit.KeptWidth(SourcesHead, GameFont.Tiny) + 8f;
            UiKit.LabelFit(new Rect(0f, y, hw, UiKit.PillHeight), SourcesHead, MoodView.Faint, GameFont.Tiny);
            if (!r.sources.NullOrEmpty()) TooltipHandler.TipRegion(new Rect(0f, y, hw, UiKit.PillHeight), r.sources);
            float x = hw;
            foreach (var (name, sum, number, share) in r.sourceParts)
            {
                float cw = UiKitCouncilPeople.SourceWidth(name, number);
                if (x > hw && x + cw > w)
                {
                    x = hw;
                    y += UiKit.PillHeight + 4f;
                }
                x += UiKitCouncilPeople.SourceChip(x, y, name, number, sum, share, MoodView.ColorFor(sum), r.sources) + 4f;
            }
            return y - start + UiKit.PillHeight + 6f;
        }

        public static void Draw(Rect rect)
        {
            if (!ColonyCouncilMod.Settings.moodInsight)
            {
                UiKit.EmptyState(rect, Icons.Moods, "CC_Moods_Off".Translate());
                return;
            }
            bool compact = !MoodCompact.Details;
            if (report == null || Time.realtimeSinceStartup - reportAt > 1f || Time.realtimeSinceStartup < reportAt || compact != (report.compact != null) || reportView != ColonyView.Version)
            {
                if (report != null && compact != (report.compact != null))
                {
                    scroll = Vector2.zero;
                    state.Forget();
                }
                report = Build();
                reportAt = Time.realtimeSinceStartup;
                reportView = ColonyView.Version;
            }
            var r = report;
            float top = UiKit.PageHeader(rect, Icons.Moods, "CC_Moods_Header".Translate(), "CC_UI_Sub_Moods".Translate(), r.average, r.averageColor,
                MoodCompact.ViewToggleWidth + 12f);
            MoodCompact.DrawViewToggle(rect.xMax, rect.y + 8f, 26f);
            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            if (r.compact != null)
            {
                float to = MoodCompact.TakeScroll(state);
                if (to >= 0f) scroll.y = Mathf.Min(to, Mathf.Max(0f, height - outRect.height));
            }
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float y = 0f;
                float w = view.width;
                if (r.pawns.Count == 0)
                {
                    UiKit.EmptyState(0f, y, w, Icons.Moods, "CC_Moods_NoColonists".Translate(), 140f);
                    return;
                }
                y += UiKit.Paragraph(0f, y, w, r.summary, UiKit.Ink) + 2f;
                // The colony's mood over the last week: a line of days with where it is heading in a word.
                if (r.moodDays.Count >= 2)
                {
                    UiKit.LabelFit(new Rect(0f, y, 150f, 20f), WeekWord, UiKit.Faint, GameFont.Tiny);
                    UiKit.DaysLineWithWord(new Rect(150f, y, 150f, 20f), r.moodDays, r.moodDays.Count, 0f, 100f, 2f);
                    y += 22f;
                }
                y += DrawSources(r, y, w);
                y += UiKit.Paragraph(0f, y, w, "CC_Moods_Intro".Translate(), MoodView.Faint) + 10f;
                // The groups' totals; a click goes down to the group.
                if (r.compact != null)
                {
                    float ch = MoodCompact.DrawChips(0f, y, w, r.compact, state);
                    if (ch > 0f) y += ch + 12f;
                }

                // Who's closest to breaking.
                y += UiKit.SectionTitle(0f, y, w, "CC_Moods_Closest".Translate(), Icons.Warning, UiKit.Soon);
                for (int i = 0; i < r.shaky.Count; i++)
                {
                    var m = r.shaky[i];
                    var row = new Rect(0f, y, w, UiKit.RowPortrait);
                    UiKit.Zebra(row, i);
                    UiKit.RowHover(row);
                    // Their portrait and name lead to their card; the rest of the row to their Mood tab.
                    var face = new Rect(4f, y + 5f, 30f, 30f);
                    UiKit.Portrait(face, m.pawn, StateColor(m));
                    var who = ThingRefs.Of(m.pawn);
                    if (Mouse.IsOver(face)) Previews.Hover(who, face);
                    if (Widgets.ButtonInvisible(face, false))
                    {
                        Cards.Click();
                        Cards.Open(who);
                    }
                    LinkText.Line(new Rect(42f, y, 130f, row.height), r.shakyNames[i], UiKit.Ink);
                    MoodView.DrawBar(new Rect(176f, y + 13f, 160f, 14f), m);
                    UiKit.LabelFit(new Rect(346f, y, Mathf.Max(0f, w - 350f), row.height), m.worst, MoodView.Faint, GameFont.Tiny);
                    var pm = m;
                    TooltipHandler.TipRegion(new Rect(176f, y, Mathf.Max(0f, w - 176f), row.height), () => pm.state + "\n\n" + "CC_Moods_ClickPerson".Translate(),
                        Gen.HashCombineInt(m.pawn.thingIDNumber, 0x300D));
                    if (Widgets.ButtonInvisible(new Rect(176f, y, Mathf.Max(0f, w - 176f), row.height))) MoodView.ShowMoodTab(m.pawn);
                    y += UiKit.RowPortrait;
                }
                y += UiKit.SectionGap;
                // Who is worn down (strain, Heart/).
                if (r.heart != null) y = HeartView.DrawColony(r.heart, y, w) + 4f;

                if (r.compact != null)
                {
                    y = MoodCompact.DrawGroups(r.compact, state, y, w, scroll.y, outRect.height, r.nothingBad);
                    height = Mathf.Max(y + 10f, 100f);
                    return;
                }
                y += UiKit.SectionTitle(0f, y, w, r.badHeader, Icons.TrendDown, MoodView.BadColor);
                if (r.bad.Count == 0)
                {
                    UiKit.EmptyLine(new Rect(0f, y, w, UiKit.RowDense + 4f), Nothing);
                    y += UiKit.RowDense + 8f;
                }
                y = MoodView.DrawList(r.bad, y, w, scroll.y, outRect.height, c => c.texts, c => c.total, c => () => MoodInsight.Description(c.sample));
                y += UiKit.SectionGap;
                y += UiKit.SectionTitle(0f, y, w, r.goodHeader, Icons.TrendUp, MoodView.GoodColor);
                if (r.good.Count == 0)
                {
                    UiKit.EmptyLine(new Rect(0f, y, w, UiKit.RowDense + 4f), Nothing);
                    y += UiKit.RowDense + 8f;
                }
                y = MoodView.DrawList(r.good, y, w, scroll.y, outRect.height, c => c.texts, c => c.total, c => () => MoodInsight.Description(c.sample));
                height = Mathf.Max(y + 10f, 100f);
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = UiKit.Ink;
            }
        }

        private static string nothing, weekWord;
        private static string WeekWord => weekWord ??= "CC_Moods_LastWeek".Translate();
        private static string Nothing => nothing ??= "CC_Mood_Nothing".Translate();

        /// <summary>Sour when breaking or below the major break line, soon below the minor one, faint otherwise.</summary>
        private static Color StateColor(PawnMood m) =>
            m.pawn.InMentalState || m.now < m.major ? UiKit.Sour : m.now < m.minor ? UiKit.Soon : UiKit.Faint;
    }
}
