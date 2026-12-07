using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The times as the region window and the Chronicle show them (docs/the-times-proposals.md, C2 and C3; Story/Times/
    /// TimesShow.cs has the words and pictures). The time now as a pill with its picture on the World events strip and the
    /// History strip: the dot in the time's colour by its stage, the game's own picture beside its words, what people say
    /// on hover, a click to the History page's timeline. That timeline: the times kept along one track by the clock, each
    /// a bar of its stages (early lighter, the heart in full, the after faded) with its picture above, the colony's years
    /// marked beneath, its turning point a mark on its bar, a time that came of the one before it joined to it; then each
    /// time as a card, newest first, with why it came, what it came of, its stages' days, its turning point and how it
    /// ended, and the events of its own beneath it, each with how it followed from the cause. The Chronicle's seasons each
    /// open with a heading, with the times of that season. Never a meter or a countdown.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class TimesStrip
    {
        private const float PicSide = 16f;

        // ================= The pill =================

        /// <summary>The World events strip's chip for the time now (its height): click to the History page's timeline. Returns true when clicked.</summary>
        public static bool StripPill(ref float x, Rect strip, TimeShown s)
        {
            if (s == null) return false;
            float w = Mathf.Min(UiKit.KeptWidth(s.label, GameFont.Small) + 50f, strip.xMax - x);
            if (w < 60f) return false;
            var r = new Rect(x, strip.y, w, strip.height);
            x += w + 8f;
            bool over = Mouse.IsOver(r);
            UiKit.ChipBack(r, false, over);
            UiKit.DiscFill(new Rect(r.x + 8f, r.center.y - 3f, 6f, 6f), TimesShow.StageTone(s.tone, s.stage));
            UiKitRegion.Draw(new Rect(r.x + 18f, r.center.y - PicSide / 2f, PicSide, PicSide), s.picture);
            UiKit.LabelFit(new Rect(r.x + 40f, r.y, r.width - 46f, r.height), s.label, UiKit.Ink);
            if (!s.tip.NullOrEmpty()) TooltipHandler.TipRegion(r, s.tip);
            if (!Widgets.ButtonInvisible(r, false)) return false;
            Cards.Click();
            return true;
        }

        /// <summary>A small pill for the time (the History strip, the Chronicle's seasons, the timeline's cards). Returns its width.</summary>
        public static float Pill(float x, float y, TimeShown s, float maxWidth = 9999f, bool withTip = true) =>
            UiKitRegion.PicturePill(x, y, new UiKit.PillSpec(s.label, TimesShow.StageTone(s.tone, s.stage), null, withTip ? s.tip : null), s.picture, maxWidth);

        public static float PillWidth(TimeShown s) => UiKitRegion.PicturePillWidth(new UiKit.PillSpec(s.label, s.tone), s.picture);

        // ================= The History page's timeline =================

        private static string title, noneYet, nowWord;
        private const float TrackH = 50f, CardGap = 6f, CameH = 17f;

        /// <summary>
        /// The section at the top of the History page: its fold title, the track of the times kept and a card for each, newest
        /// first (only those in sight drawn). Returns the height used.
        /// </summary>
        public static float Section(float x, float y, float w, Folds folds, float viewTop, float viewBottom)
        {
            var list = TimesShow.Timeline;
            if (!Times.On && list.Count == 0) return 0f;
            title ??= "CC_Times_Title".Translate().Resolve();
            float y0 = y;
            y += UiKit.FoldTitle(x, y, w, title, folds, "times", out bool open, Calendar ?? Icons.Week, null, list.Count > 0 ? list.Count.ToString() : null);
            if (!open) return y - y0 + 6f;
            if (list.Count == 0)
            {
                noneYet ??= "CC_Times_None".Translate().Resolve();
                return y - y0 + UiKit.EmptyState(x, y, w, Calendar ?? Icons.Week, noneYet, 60f) + 8f;
            }
            if (y + TrackH >= viewTop && y <= viewBottom)
                try
                {
                    Track(new Rect(x, y + 2f, w, TrackH), list);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the times: the track", e);
                }
            y += TrackH + 8f;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var s = list[i];
                float h = CardHeight(s);
                if (y + h >= viewTop && y <= viewBottom)
                    try
                    {
                        Card(new Rect(x, y, w, h), s);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("the times: a card", e);
                    }
                y += h + CardGap;
            }
            return y - y0 + 6f;
        }

        private static readonly Texture2D Calendar = ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/Calendar", false);

        /// <summary>
        /// The times along one track by the clock: the last two years (or since the first time kept), each a rounded bar of its
        /// stages with its picture above where there is room, the years' turns marked under the line, now at the right end.
        /// </summary>
        private static void Track(Rect r, List<TimeShown> list)
        {
            int now = Find.TickManager.TicksGame;
            int from = TimesShowMath.WindowFrom(now, list[0].start);
            float left = r.x + 4f, width = r.width - 40f;
            var shown = list.Where(s => s.end > from).ToList();
            var spans = shown.Select(s => (Math.Max(s.start, from), s.end)).ToList();
            var bars = TimesShowMath.Bars(spans, from, now, width);
            float picY = r.y, barY = r.y + 20f, lineY = r.y + 36f;
            // The line and the seasons on it; the colony's years named.
            Widgets.DrawBoxSolid(new Rect(left, lineY, width, 1f), UiKit.CardBorder);
            long offset = TimesShow.Offset;
            foreach (int t in TimesShowMath.SeasonMarks(from, now, offset))
            {
                float mx = left + TimesShowMath.At(t, from, now, width);
                int season = TimesShow.SeasonOf(t, offset);
                bool year = ((season % 4) + 4) % 4 == 0;
                Widgets.DrawBoxSolid(new Rect(mx, lineY - (year ? 4f : 2f), 1f, year ? 9f : 5f), UiKit.WithAlpha(UiKit.Faint, year ? 0.8f : 0.45f));
                if (year) UiKit.LabelFit(new Rect(mx + 3f, lineY + 2f, 60f, 14f), (5500 + Mathf.FloorToInt(season / 4f)).ToString(), UiKit.Faint, GameFont.Tiny);
            }
            nowWord ??= "CC_Times_NowMark".Translate().Resolve();
            Widgets.DrawBoxSolid(new Rect(left + width, lineY - 5f, 2f, 11f), UiKit.Gold);
            UiKit.LabelFit(new Rect(left + width + 5f, lineY - 8f, 36f, 16f), nowWord, UiKit.Gold, GameFont.Tiny);
            float picRight = float.MinValue;
            Rect last = default;
            for (int i = 0; i < shown.Count; i++)
            {
                var s = shown[i];
                var (bx, bw) = bars[i];
                var bar = new Rect(left + bx, barY, bw, 12f);
                foreach (var (stage, sx, sw) in TimesShowMath.Segments(s.stretches, bar.x, bar.width))
                    UiKit.RoundBox(new Rect(sx, bar.y, Mathf.Max(1f, sw), bar.height), TimesShow.StageTone(s.tone, stage), UiKit.WithAlpha(UiKit.Ink, 0.08f), SkinMath.RadiusSmall);
                if (s.running) Widgets.DrawBoxSolidWithOutline(bar.ExpandedBy(1f), Color.clear, UiKit.WithAlpha(UiKit.Gold, 0.7f), 1);
                // Its turning point, a mark on its bar where it came.
                if (s.turnTick >= s.start && s.end > s.start)
                    TurnMark(new Vector2(bar.x + bar.width * Mathf.Clamp01((s.turnTick - s.start) / (float)(s.end - s.start)), bar.center.y), s.tone);
                // A time that came of the one before it, joined to it beneath the bars.
                if (i > 0 && TimesStoryMath.Linked(s.followed, shown[i - 1].key)) Link(last, bar);
                last = bar;
                // Its picture above where there is room; else the bar alone, its words on hover.
                float px = bar.x + Mathf.Max(0f, (bar.width - PicSide) / 2f);
                if (px >= picRight + 2f)
                {
                    UiKitRegion.Draw(new Rect(px, picY, PicSide, PicSide), s.picture);
                    picRight = px + PicSide;
                }
                var hit = new Rect(bar.x, picY, bar.width, lineY - picY);
                UiKit.RowHover(hit);
                TooltipHandler.TipRegion(hit, s.tip + "\n\n" + StagesLine(s));
            }
        }

        /// <summary>A turning point's mark: a small ring in ink with the time's colour inside.</summary>
        private static void TurnMark(Vector2 c, Color tone)
        {
            UiKit.DiscFill(new Rect(c.x - 4f, c.y - 4f, 8f, 8f), UiKit.Ink);
            UiKit.DiscFill(new Rect(c.x - 2.5f, c.y - 2.5f, 5f, 5f), tone);
        }

        /// <summary>Two bars joined beneath: down from the one before, across, up into the one that came of it.</summary>
        private static void Link(Rect from, Rect to)
        {
            var col = UiKit.WithAlpha(UiKit.Gold, 0.75f);
            float y = from.yMax + 2f, x0 = Mathf.Max(from.x + 2f, from.xMax - 6f), x1 = Mathf.Min(to.xMax - 2f, to.x + 6f);
            if (x1 <= x0) return;
            Widgets.DrawBoxSolid(new Rect(x0, from.yMax, 1f, 3f), col);
            Widgets.DrawBoxSolid(new Rect(x0, y, x1 - x0 + 1f, 1f), col);
            Widgets.DrawBoxSolid(new Rect(x1, to.yMax, 1f, 3f), col);
        }

        /// <summary>Its story's rows on the card: why it came, what it came of, its turning point, how it ended.</summary>
        private static int StoryRows(TimeShown s) =>
            (s.why.NullOrEmpty() ? 0 : 1) + (s.cameOf.NullOrEmpty() ? 0 : 1) + (s.turnText.NullOrEmpty() ? 0 : 1) + (s.endText.NullOrEmpty() ? 0 : 1);

        private static float CardHeight(TimeShown s) => 24f + 18f + (StoryRows(s) + s.came.Count) * CameH + 8f;

        /// <summary>
        /// One time: its pill, when it ran and for how many days; its stages as a bar with their days beside it; the events
        /// of its own beneath, by the day they came (for a time of signs, what people took for signs).
        /// </summary>
        private static void Card(Rect r, TimeShown s)
        {
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, s.running ? UiKit.WithAlpha(UiKit.Gold, 0.55f) : UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, s.running ? UiKit.WithAlpha(UiKit.Gold, 0.55f) : UiKit.CardBorder, 1);
            float x = r.x + 8f, y = r.y + 4f, inner = r.width - 16f;
            string days = TimesShow.DaysWord(TimesShowMath.Days(s.end - s.start));
            string right = s.span + " · " + days;
            float rw = Mathf.Min(UiKit.KeptWidth(right, GameFont.Tiny) + 6f, inner * 0.45f);
            float pw = Pill(x, y, NamedPill(s), inner - rw - 8f, false);
            UiKit.LabelFit(new Rect(r.xMax - 8f - rw, y, rw, UiKit.PillHeight), right, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(new Rect(x, y, pw, UiKit.PillHeight), s.tip);
            y += 24f;
            // Its stages: a bar of them, and their words and days beside it.
            float bw = Mathf.Min(180f, inner * 0.35f);
            foreach (var (stage, sx, sw) in TimesShowMath.Segments(s.stretches, x, bw))
                UiKit.RoundBox(new Rect(sx, y + 4f, Mathf.Max(1f, sw), 7f), TimesShow.StageTone(s.tone, stage), UiKit.WithAlpha(UiKit.Ink, 0.08f), SkinMath.RadiusSmall);
            if (s.turnTick >= s.start && s.end > s.start) TurnMark(new Vector2(x + bw * Mathf.Clamp01((s.turnTick - s.start) / (float)(s.end - s.start)), y + 7.5f), s.tone);
            UiKit.LabelFit(new Rect(x + bw + 10f, y, inner - bw - 10f, 16f), StagesLine(s), UiKit.Faint, GameFont.Tiny);
            y += 18f;
            // Its story: why it came, what it came of, its turning point, how it ended.
            y = StoryRow(x, y, inner, "CC_Times_Card_Why", s.why, null, s.tone);
            y = StoryRow(x, y, inner, "CC_Times_Card_CameOf", s.cameOf, null, s.tone);
            y = StoryRow(x, y, inner, "CC_Times_Card_Turn", s.turnText, s.turnTick >= 0 ? MainTabWindow_Council.DayString(s.turnTick) : null, s.tone, true);
            y = StoryRow(x, y, inner, "CC_Times_Card_End", s.endText, null, s.tone);
            // What came of it, by day, and how each followed from its cause.
            foreach (var c in s.came)
            {
                UiKit.DiscFill(new Rect(x + 4f, y + CameH / 2f - 2.5f, 5f, 5f), TimesShow.StageTone(s.tone, c.stage));
                string label = MainTabWindow_Council.DayString(c.tick) + ": " + TimesShow.CameLabel(c);
                string how = TimesShow.HowItFollows(s, c.stage);
                if (!how.NullOrEmpty()) label += " " + ("(" + how + ")").Colorize(UiKit.Faint);
                var row = new Rect(x + 14f, y, inner - 14f, CameH);
                UiKit.LabelFit(row, label, UiKit.Ink, GameFont.Tiny);
                if (!how.NullOrEmpty()) TooltipHandler.TipRegion(row, TimesShow.CameLabel(c) + ": " + how);
                y += CameH;
            }
        }

        private static readonly Dictionary<string, string> rowWords = new Dictionary<string, string>();

        /// <summary>One row of its story: its word in faint ink ("Why", "Came of"), the words beside it, the whole on hover.</summary>
        private static float StoryRow(float x, float y, float inner, string wordKey, string text, string when, Color tone, bool turn = false)
        {
            if (text.NullOrEmpty()) return y;
            if (!rowWords.TryGetValue(wordKey, out var word)) rowWords[wordKey] = word = wordKey.Translate().Resolve();
            if (when != null) word += ", " + when;
            float ww = Mathf.Min(UiKit.KeptWidth(word, GameFont.Tiny) + 6f, inner * 0.35f);
            if (turn) TurnMark(new Vector2(x + 4.5f, y + CameH / 2f), tone);
            else UiKit.DiscFill(new Rect(x + 3f, y + CameH / 2f - 1.5f, 3f, 3f), UiKit.Faint);
            var r = new Rect(x + 14f, y, inner - 14f, CameH);
            UiKit.LabelFit(new Rect(r.x, y, ww, CameH), word, UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(r.x + ww + 4f, y, r.width - ww - 4f, CameH), text, UiKit.Ink, GameFont.Tiny);
            TooltipHandler.TipRegion(r, word + ": " + text);
            return y + CameH;
        }

        /// <summary>The card's pill: the time's name rather than its stage's words.</summary>
        private static TimeShown NamedPill(TimeShown s) =>
            new TimeShown { label = s.name.CapitalizeFirst(), tone = s.tone, stage = s.running ? s.stage : 1, picture = s.picture };

        /// <summary>Its stages and their days: "Early, 4 days · At its height, 18 days · After, 5 days".</summary>
        private static string StagesLine(TimeShown s)
        {
            var parts = new List<string>();
            foreach (int stage in new[] { -1, 0, 1, 2 })
            {
                int ticks = TimesShowMath.TicksAt(s.stretches, stage);
                if (ticks > 0) parts.Add(TimesShow.StageDays(stage, ticks));
            }
            return string.Join(" · ", parts);
        }

        // ================= The Chronicle's seasons =================

        public const float SeasonHeadH = 26f;

        /// <summary>A season's heading in the Chronicle: its name, then the times that ran in it as pills (none for a season without one).</summary>
        public static void SeasonHead(Rect r, int season, List<TimeShown> times)
        {
            // Over the Chronicle's line: the heading's own ground, a thin rule in the heading's colour on top.
            Widgets.DrawBoxSolid(r, UiKit.CardFill);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 1f), UiKit.WithAlpha(UiKit.Heading, 0.25f));
            string label = TimesShow.SeasonLabel(season);
            float lw = UiKit.KeptWidth(label, GameFont.Small) + 8f;
            UiKit.LabelFit(new Rect(r.x + 4f, r.y + 2f, lw, r.height - 2f), label, UiKit.Heading);
            float x = r.x + 4f + lw + 6f, py = r.y + (r.height - UiKit.PillHeight) / 2f + 1f;
            foreach (var s in times)
            {
                if (x > r.xMax - 40f) break;
                x += Pill(x, py, s, r.xMax - x - 4f) + 4f;
            }
        }
    }
}
