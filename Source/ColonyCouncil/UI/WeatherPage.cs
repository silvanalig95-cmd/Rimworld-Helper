using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Colony → Weather (the player, 3 December 2026: "a dedicated weather page with everything my colony knows about the
    /// weather, with the history, stats etc"): the home's own weather record (Weather/WeatherBook.cs) in one place. Now: the
    /// weather today and how long it has held, the temperature against the usual here, the spells running, the season and
    /// the land as the colony knows them, what its weather reader said, anything going on. The last month as a chart and
    /// day by day, with its wet and dry spells. The seasons of the last three years, each against the land's usual and the
    /// year before, with their names and each year's first snow. The records with when they were set. The disasters by year
    /// with the work parties after them. The land's record over the years and what it shows. Only what the colony recorded
    /// since it came (the model is Weather/WeatherPageMath.cs): no forecast the game holds, no climate it hasn't seen, and
    /// nothing of the gods. The home is the colony in view (the map on screen when it is a home, else the seat). Built at
    /// most once a second while it shows; only drawing happens each frame.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class WeatherPage
    {
        /// <summary>One day of the month as the chart and the list show it.</summary>
        private sealed class DayView
        {
            public float low, high, usual;
            public string word, date, weather, details, tip, lowText, highText;
            public bool today;
        }

        private sealed class SeasonView
        {
            public string head, right, name, mean, fell, vs, tip;
            public float vsUsual;
            public bool now;
        }

        private sealed class YearView
        {
            public string head, snow;
            public List<SeasonView> seasons = new List<SeasonView>();
        }

        private sealed class Disaster
        {
            public string head, byYear, after, parties;
            public bool now;
        }

        private sealed class ClimateRow
        {
            public string year, winter, summer, rain, grow, snow;
        }

        private sealed class Model
        {
            public string title, sub, stat;
            /// <summary>Why there is nothing to show (no home, no weather, nothing recorded yet), or null.</summary>
            public string empty;
            public List<string> now = new List<string>(), said = new List<string>(), going = new List<string>();
            public List<DayView> days = new List<DayView>();
            public float lo, hi;
            public string monthCounts, monthExtremes, monthFirst;
            public List<string> spells = new List<string>();
            public List<YearView> years = new List<YearView>();
            public List<string> records = new List<string>();
            public string recordsNote;
            public List<Disaster> disasters = new List<Disaster>();
            public string disastersEmpty;
            public List<string> climate = new List<string>();
            public List<ClimateRow> climateRows = new List<ClimateRow>();
        }

        public static readonly Texture2D Icon = ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/Weather", false);

        private static Model model;
        private static float builtAt = -1f;
        private static int builtView = -1;
        private static Vector2 scroll;
        private static float height = 600f;
        private static readonly Folds folds = Folds.Remembered("weather.sections");

        /// <summary>The home whose record the page shows: the map on screen when it is a home, else the seat.</summary>
        public static Map HomeMap()
        {
            var cur = Find.CurrentMap;
            return cur != null && Homes.IsHome(cur) ? cur : Homes.Seat;
        }

        public static void Draw(Rect rect)
        {
            if (model == null || Time.realtimeSinceStartup - builtAt > 1f || Time.realtimeSinceStartup < builtAt || builtView != ColonyView.Version)
            {
                builtAt = Time.realtimeSinceStartup;
                builtView = ColonyView.Version;
                try
                {
                    model = Build(HomeMap());
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("weather page", e);
                    model ??= new Model { title = "CC_WPage_Title".Translate().Resolve(), empty = "CC_WPage_NotYet".Translate().Resolve() };
                }
            }
            var m = model;
            float top = UiKit.PageHeader(rect, Icon ?? Icons.World, m.title, m.sub, m.stat);
            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            if (m.empty != null)
            {
                UiKit.EmptyState(outRect, Icon ?? Icons.World, m.empty);
                return;
            }
            var view = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(height, outRect.height - 1f));
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width, y = 0f;
                y = Now(m, y, w);
                y = Month(m, y + UiKit.SectionGap, w);
                y = Seasons(m, y + UiKit.SectionGap, w);
                y = Records(m, y + UiKit.SectionGap, w);
                y = Disasters(m, y + UiKit.SectionGap, w);
                y = Climate(m, y + UiKit.SectionGap, w);
                height = y + 12f;
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        // ---------------- Drawing ----------------

        /// <summary>Lines with a small dot before each, in ink; returns the y under them.</summary>
        private static float Lines(float x, float y, float w, List<string> lines, Color dot, Color ink, GameFont font = GameFont.Small)
        {
            foreach (var line in lines)
            {
                if (line.NullOrEmpty()) continue;
                UiKit.DiscFill(new Rect(x + 2f, y + (font == GameFont.Tiny ? 5f : 7f), 4f, 4f), dot);
                y += UiKit.Paragraph(x + 12f, y, w - 12f, line, ink, font) + 3f;
            }
            return y;
        }

        private static float Now(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Now".Translate(), folds, "now", out bool open, Icon);
            if (!open) return y;
            y = Lines(0f, y, w, m.now, UiKit.Dim, UiKit.Ink);
            if (m.said.Count > 0) y = Lines(0f, y + 4f, w, m.said, UiKit.Cool, UiKit.Ink);
            if (m.going.Count > 0) y = Lines(0f, y + 4f, w, m.going, UiKit.Soon, UiKit.Ink);
            return y;
        }

        private static float Month(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Month".Translate(), folds, "month", out bool open, Icons.Chronicle, null,
                m.days.Count > 0 ? m.monthFirst : null);
            if (!open) return y;
            if (m.days.Count == 0)
            {
                y += UiKit.Paragraph(0f, y, w, "CC_WPage_MonthNone".Translate(), UiKit.Faint);
                return y + 4f;
            }
            if (!m.monthCounts.NullOrEmpty()) y += UiKit.Paragraph(0f, y, w, m.monthCounts, UiKit.Ink) + 2f;
            if (!m.monthExtremes.NullOrEmpty()) y += UiKit.Paragraph(0f, y, w, m.monthExtremes, UiKit.Ink) + 6f;
            y = Chart(new Rect(0f, y, w, 180f), m) + 4f;
            y = Legend(0f, y, w) + 8f;

            // The wet and dry spells.
            y += UiKit.SectionTitle(0f, y, w, "CC_WPage_Spells".Translate(), m.spells.Count, null);
            y = m.spells.Count > 0 ? Lines(0f, y, w, m.spells, UiKit.Cool, UiKit.Ink) : y + UiKit.Paragraph(0f, y, w, "CC_WPage_SpellNone".Translate(), UiKit.Faint) + 3f;

            // Day by day, newest first.
            y += 6f + UiKit.FoldTitle(0f, y + 6f, w, "CC_WPage_Days".Translate(), folds, "days", out bool days, null, null, null);
            if (!days) return y;
            float cDate = 0f, cWord = w * 0.18f, cDetails = w * 0.36f, cLow = w * 0.80f, cHigh = w * 0.90f;
            UiKit.LabelFit(new Rect(cDate + 6f, y, cWord - cDate - 8f, 20f), "CC_WPage_Col_Day".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cWord, y, cDetails - cWord - 6f, 20f), "CC_WPage_Col_Weather".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cDetails, y, cLow - cDetails - 6f, 20f), "CC_WPage_Col_Hours".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cLow, y, cHigh - cLow - 4f, 20f), "CC_WPage_Col_Low".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cHigh, y, w - cHigh, 20f), "CC_WPage_Col_High".Translate(), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            for (int i = m.days.Count - 1, row = 0; i >= 0; i--, row++)
            {
                var d = m.days[i];
                var r = new Rect(0f, y, w, 22f);
                // Only rows in sight are drawn.
                if (y + 22f >= scroll.y && y <= scroll.y + 2000f)
                {
                    UiKit.Zebra(r, row);
                    UiKit.DiscFill(new Rect(cWord, y + 8f, 6f, 6f), DayColor(d.word));
                    UiKit.LabelFit(new Rect(cDate + 6f, y, cWord - cDate - 8f, 22f), d.date, d.today ? UiKit.Heading : UiKit.Ink, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cWord + 10f, y, cDetails - cWord - 16f, 22f), d.weather, UiKit.Ink, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cDetails, y, cLow - cDetails - 6f, 22f), d.details, UiKit.Faint, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cLow, y, cHigh - cLow - 4f, 22f), d.lowText, UiKit.Cool, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cHigh, y, w - cHigh, 22f), d.highText, UiKit.Soon, GameFont.Tiny);
                    TooltipHandler.TipRegion(r, d.tip);
                }
                y += 22f;
            }
            return y;
        }

        /// <summary>A day's colour by its weather: rain blue, a storm orange, snow white, fog and a little rain or snow quieter, a dry day faint.</summary>
        private static Color DayColor(string word)
        {
            switch (word)
            {
                case "rain": return UiKit.Cool;
                case "storm": return UiKit.Soon;
                case "snow": return UiKit.Ink;
                case "fog": return UiKit.Dim;
                case "some": return UiKit.Quieter(UiKit.Cool);
                default: return UiKit.Faint;
            }
        }

        /// <summary>
        /// The month as a chart: a bar for each day from its low to its high, in the colour of its weather, today's lighter; the
        /// usual for the time of year as a faint line; freezing marked where it is in range. The day under the mouse says itself.
        /// </summary>
        private static float Chart(Rect r, Model m)
        {
            UiKit.Card(r, null, false, false);
            var inner = r.ContractedBy(UiKit.CardInset);
            const float axis = 46f, foot = 16f;
            var plot = new Rect(inner.x + axis, inner.y + 4f, inner.width - axis, inner.height - foot - 4f);
            float lo = m.lo, hi = m.hi;
            float Y(float t) => plot.yMax - Mathf.Clamp01((t - lo) / (hi - lo)) * plot.height;
            // The scale at the side, and the freezing line.
            UiKit.LabelFit(new Rect(inner.x, plot.y - 8f, axis - 6f, 16f), hi.ToStringTemperature("F0"), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(inner.x, plot.yMax - 8f, axis - 6f, 16f), lo.ToStringTemperature("F0"), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            for (int q = 0; q <= 4; q++) Widgets.DrawBoxSolid(new Rect(plot.x, plot.y + plot.height * q / 4f, plot.width, 1f), UiKit.WithAlpha(UiKit.Ink, 0.04f));
            if (lo < 0f && hi > 0f)
            {
                float zy = Y(0f);
                Widgets.DrawLineHorizontal(plot.x, zy, plot.width, UiKit.WithAlpha(UiKit.Cool, 0.35f));
                UiKit.LabelFit(new Rect(inner.x, zy - 8f, axis - 6f, 16f), 0f.ToStringTemperature("F0"), UiKit.Cool, GameFont.Tiny, TextAnchor.MiddleRight);
            }
            int n = m.days.Count;
            float step = plot.width / Mathf.Max(1, n);
            float bw = Mathf.Clamp(step * 0.6f, 2f, 14f);
            for (int i = 0; i < n; i++)
            {
                var d = m.days[i];
                float cx = plot.x + step * (i + 0.5f);
                float y0 = Y(d.high), y1 = Y(d.low);
                var c = DayColor(d.word);
                Widgets.DrawBoxSolid(new Rect(cx - bw / 2f, y0, bw, Mathf.Max(2f, y1 - y0)), UiKit.WithAlpha(c, d.today ? 0.45f : 0.85f));
            }
            // The usual for the time of year, day by day.
            for (int i = 1; i < n; i++)
                Widgets.DrawLine(new Vector2(plot.x + step * (i - 0.5f), Y(m.days[i - 1].usual)), new Vector2(plot.x + step * (i + 0.5f), Y(m.days[i].usual)),
                    UiKit.WithAlpha(UiKit.Ink, 0.35f), 1f);
            // The first day and today under the plot.
            if (n > 0)
            {
                UiKit.LabelFit(new Rect(plot.x, plot.yMax + 2f, plot.width / 2f, 14f), m.days[0].date, UiKit.Faint, GameFont.Tiny);
                UiKit.LabelFit(new Rect(plot.x + plot.width / 2f, plot.yMax + 2f, plot.width / 2f, 14f), m.days[n - 1].date, UiKit.Faint, GameFont.Tiny,
                    TextAnchor.MiddleRight);
            }
            if (n > 0 && Mouse.IsOver(plot))
            {
                int i = Mathf.Clamp(Mathf.FloorToInt((Event.current.mousePosition.x - plot.x) / step), 0, n - 1);
                Widgets.DrawBoxSolid(new Rect(plot.x + step * i, plot.y, step, plot.height), UiKit.WithAlpha(UiKit.Ink, 0.06f));
                TooltipHandler.TipRegion(plot, m.days[i].tip);
            }
            return r.yMax;
        }

        private static readonly string[] LegendWords = { "rain", "storm", "snow", "fog", "some", "dry" };

        /// <summary>The chart's words for its colours, and the line for the usual.</summary>
        private static float Legend(float x, float y, float w)
        {
            float cx = x;
            foreach (var word in LegendWords)
            {
                string label = ("CC_WPage_Day_" + word).Translate();
                float lw = UiKit.KeptWidth(label, GameFont.Tiny) + 22f;
                if (cx + lw > x + w)
                {
                    cx = x;
                    y += 18f;
                }
                Widgets.DrawBoxSolid(new Rect(cx, y + 5f, 8f, 8f), UiKit.WithAlpha(DayColor(word), 0.85f));
                UiKit.LabelFit(new Rect(cx + 12f, y, lw - 12f, 18f), label, UiKit.Faint, GameFont.Tiny);
                cx += lw;
            }
            string usual = "CC_WPage_Legend_Usual".Translate();
            float uw = UiKit.KeptWidth(usual, GameFont.Tiny) + 26f;
            if (cx + uw > x + w)
            {
                cx = x;
                y += 18f;
            }
            Widgets.DrawBoxSolid(new Rect(cx, y + 8f, 14f, 1.5f), UiKit.WithAlpha(UiKit.Ink, 0.5f));
            UiKit.LabelFit(new Rect(cx + 18f, y, uw - 18f, 18f), usual, UiKit.Faint, GameFont.Tiny);
            return y + 18f;
        }

        private static float Seasons(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Seasons".Translate(), folds, "seasons", out bool open, Icons.Chronicle);
            if (!open) return y;
            if (m.years.Count == 0) return y + UiKit.Paragraph(0f, y, w, "CC_WPage_SeasonsNone".Translate(), UiKit.Faint) + 4f;
            foreach (var yr in m.years)
            {
                y += UiKit.SectionTitle(0f, y, w, yr.head, null, null, yr.snow);
                foreach (var s in yr.seasons)
                {
                    const float barW = 120f;
                    float tw = w - barW - 24f;
                    Text.Font = GameFont.Tiny;
                    float h = 24f + Text.CalcHeight(s.mean, tw) + Text.CalcHeight(s.fell, tw) + (s.vs.NullOrEmpty() ? 0f : Text.CalcHeight(s.vs, tw)) + 8f;
                    Text.Font = GameFont.Small;
                    var r = new Rect(0f, y, w, h);
                    UiKit.Card(r, null, false, false);
                    float hx = UiKit.CardInset;
                    UiKit.LabelFit(new Rect(hx, y + 3f, tw * 0.6f, 22f), s.head, UiKit.Heading);
                    float px = hx + Mathf.Min(UiKit.KeptWidth(s.head, GameFont.Small) + 10f, tw * 0.6f);
                    if (!s.right.NullOrEmpty()) px += UiKit.Pill(px, y + 5f, s.right, UiKit.Faint) + 6f;
                    if (!s.name.NullOrEmpty()) UiKit.Pill(px, y + 5f, s.name, UiKit.Gold, null, null, Mathf.Max(40f, tw - px));
                    float ly = y + 24f;
                    ly += UiKit.Paragraph(hx, ly, tw, s.mean, UiKit.Ink, GameFont.Tiny);
                    ly += UiKit.Paragraph(hx, ly, tw, s.fell, UiKit.Ink, GameFont.Tiny);
                    if (!s.vs.NullOrEmpty()) UiKit.Paragraph(hx, ly, tw, s.vs, UiKit.Faint, GameFont.Tiny);
                    // Against the usual here: a bar to the right when warmer, to the left when colder.
                    var bar = new Rect(w - barW - UiKit.CardInset, y + 12f, barW, 10f);
                    Widgets.DrawBoxSolid(bar, UiKit.WithAlpha(UiKit.Ink, 0.05f));
                    Widgets.DrawBoxSolid(new Rect(bar.center.x - 0.5f, bar.y - 3f, 1f, bar.height + 6f), UiKit.WithAlpha(UiKit.Ink, 0.4f));
                    float f = Mathf.Clamp(s.vsUsual / 8f, -1f, 1f) * bar.width / 2f;
                    if (Mathf.Abs(f) >= 1f)
                        Widgets.DrawBoxSolid(f > 0f ? new Rect(bar.center.x, bar.y + 1f, f, bar.height - 2f) : new Rect(bar.center.x + f, bar.y + 1f, -f, bar.height - 2f),
                            UiKit.WithAlpha(f > 0f ? UiKit.Soon : UiKit.Cool, 0.85f));
                    UiKit.LabelFit(new Rect(bar.x, bar.yMax + 2f, bar.width, 14f), "CC_WPage_BarLabel".Translate(), UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleCenter);
                    TooltipHandler.TipRegion(r, s.tip);
                    y += h + 4f;
                }
                y += 4f;
            }
            return y;
        }

        private static float Records(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Records".Translate(), folds, "records", out bool open, Icons.TrendUp);
            if (!open) return y;
            if (m.records.Count == 0) y += UiKit.Paragraph(0f, y, w, "CC_WPage_Rec_None".Translate(), UiKit.Faint) + 3f;
            else y = Lines(0f, y, w, m.records, UiKit.Heading, UiKit.Ink);
            if (!m.recordsNote.NullOrEmpty()) y += UiKit.Paragraph(0f, y + 2f, w, m.recordsNote, UiKit.Faint, GameFont.Tiny) + 4f;
            return y;
        }

        private static float Disasters(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Disasters".Translate(), folds, "disasters", out bool open, Icons.Warning);
            if (!open) return y;
            if (m.disasters.Count == 0) return y + UiKit.Paragraph(0f, y, w, m.disastersEmpty, UiKit.Faint) + 4f;
            foreach (var d in m.disasters)
            {
                float tw = w - 2f * UiKit.CardInset;
                Text.Font = GameFont.Tiny;
                float h = 26f + Text.CalcHeight(d.byYear, tw) + Text.CalcHeight(d.after, tw) + (d.parties.NullOrEmpty() ? 0f : Text.CalcHeight(d.parties, tw)) + 8f;
                Text.Font = GameFont.Small;
                var r = new Rect(0f, y, w, h);
                UiKit.Card(r, d.now ? UiKit.Soon : (Color?)null, false, false);
                float hx = UiKit.CardInset;
                UiKit.LabelFit(new Rect(hx, y + 3f, tw * 0.6f, 22f), d.head, UiKit.Heading);
                if (d.now) UiKit.Pill(hx + Mathf.Min(UiKit.KeptWidth(d.head, GameFont.Small) + 10f, tw * 0.6f), y + 5f, "CC_WPage_Dis_Now".Translate(), UiKit.Soon);
                float ly = y + 26f;
                ly += UiKit.Paragraph(hx, ly, tw, d.byYear, UiKit.Ink, GameFont.Tiny);
                ly += UiKit.Paragraph(hx, ly, tw, d.after, UiKit.Ink, GameFont.Tiny);
                if (!d.parties.NullOrEmpty()) UiKit.Paragraph(hx, ly, tw, d.parties, UiKit.Faint, GameFont.Tiny);
                y += h + 4f;
            }
            return y;
        }

        private static float Climate(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Climate".Translate(), folds, "climate", out bool open, Icons.LensLand);
            if (!open) return y;
            y = Lines(0f, y, w, m.climate, UiKit.Dim, UiKit.Ink);
            if (m.climateRows.Count == 0) return y;
            y += 6f;
            float[] at = { 0f, 0.14f, 0.30f, 0.46f, 0.64f, 0.80f };
            string[] head = { "CC_WPage_ColY_Year", "CC_WPage_ColY_Winter", "CC_WPage_ColY_Summer", "CC_WPage_ColY_Rain", "CC_WPage_ColY_Grow", "CC_WPage_ColY_Snow" };
            for (int i = 0; i < head.Length; i++)
                UiKit.LabelFit(new Rect(6f + w * at[i], y, w * ((i + 1 < at.Length ? at[i + 1] : 1f) - at[i]) - 8f, 20f), head[i].Translate(), UiKit.Faint, GameFont.Tiny);
            y += 20f;
            for (int k = 0; k < m.climateRows.Count; k++)
            {
                var c = m.climateRows[k];
                UiKit.Zebra(new Rect(0f, y, w, 22f), k);
                string[] cells = { c.year, c.winter, c.summer, c.rain, c.grow, c.snow };
                for (int i = 0; i < cells.Length; i++)
                    UiKit.LabelFit(new Rect(6f + w * at[i], y, w * ((i + 1 < at.Length ? at[i + 1] : 1f) - at[i]) - 8f, 22f), cells[i], i == 0 ? UiKit.Heading : UiKit.Ink,
                        GameFont.Tiny);
                y += 22f;
            }
            return y + UiKit.Paragraph(0f, y + 4f, w, "CC_WPage_ColY_Note".Translate(), UiKit.Faint, GameFont.Tiny) + 6f;
        }

        // ---------------- The model ----------------

        /// <summary>A day of the record (WeatherDay.day: year × 60 + the day of the year) as the game writes a date ("6th of Aprimay, 5501").</summary>
        public static string DateOf(int day)
        {
            WeatherPageMath.Split(day, out int year, out int doy);
            long local = (long)(year - 5500) * GenDate.TicksPerYear + (long)doy * GenDate.TicksPerDay + GenDate.TicksPerDay / 2;
            return GenDate.DateFullStringAt(local, Vector2.zero);
        }

        /// <summary>A day of the record without its year ("6 Aprimay"), for the month's chart and list.</summary>
        private static string ShortDate(int day)
        {
            WeatherPageMath.Split(day, out _, out int doy);
            return "CC_WPage_ShortDate".Translate(doy % WeatherMath.QuarterDays + 1, ((Quadrum)(doy / WeatherMath.QuarterDays)).Label()).Resolve();
        }

        private static string T(float t) => t.ToStringTemperature("F0");

        private static string Off(float t) => Mathf.Abs(t).ToStringTemperatureOffset("F0");

        private static string Signed(float t) => (t >= 0f ? "+" : "-") + Mathf.Abs(t).ToStringTemperatureOffset("F0");

        /// <summary>A season's name: the game's season, or the quadrum where the season never turns.</summary>
        private static string SeasonName(WeatherQuarter q) =>
            q.season >= 1 && q.season <= 4 ? ((Season)q.season).Label() : ((Quadrum)(((q.quadrum % 4) + 4) % 4)).Label();

        /// <summary>The weather conditions of the game the colony sees on the map (not a disaster of the record's, not anything else).</summary>
        private static readonly string[] Conditions = { "HeatWave", "ColdSnap", "VolcanicWinter", "ToxicFallout" };

        private static Model Build(Map map)
        {
            var m = new Model { title = "CC_WPage_Title".Translate().Resolve(), sub = "CC_WPage_Sub".Translate().Resolve() };
            if (map == null)
            {
                m.empty = "CC_WPage_NoHome".Translate().Resolve();
                return m;
            }
            if (ColonyState.Several) m.title = "CC_WPage_TitleAt".Translate(Homes.Name(map)).Resolve();
            if (!WeatherBook.HasWeather(map))
            {
                m.empty = "CC_WPage_NoWeather".Translate().Resolve();
                return m;
            }
            var book = WeatherBook.Of(map);
            if (book == null || book.Today == null && book.DaysBefore.Count == 0)
            {
                m.empty = "CC_WPage_NotYet".Translate().Resolve();
                return m;
            }
            int year = GenLocalDate.Year(map);
            var input = new WeatherPageInput
            {
                days = book.DaysBefore.ToList(), today = book.Today, quarters = book.Quarters.ToList(), current = book.Current, records = book.Records,
                disasters = book.DisastersKept, parties = book.PartiesKept, lastParties = book.LastPartiesKept, year = year,
                firstSnowYear = book.FirstSnowYear, firstSnowDoy = book.FirstSnowDoy, climateYears = book.clim.years.ToList(),
                disastersNow = book.StormsOn.ToList()
            };
            var d = WeatherPageMath.Build(input);
            float outside = map.mapTemperature.OutdoorTemp;
            m.stat = T(outside);

            NowLines(m, map, book, d, outside);
            MonthLines(m, d);
            SeasonLines(m, d);
            RecordLines(m, d);
            DisasterLines(m, d);
            ClimateLines(m, d);
            return m;
        }

        private static void NowLines(Model m, Map map, WeatherBook book, WeatherPageModel d, float outside)
        {
            var wm = map.weatherManager;
            if (wm?.curWeather != null)
            {
                float held = WeatherPageMath.HeldHours(wm.curWeatherAge, GenDate.TicksPerHour);
                string label = wm.curWeather.LabelCap.ToString();
                // How long it has held so far, as a person says it: "for the last hour", "for the last 5 hours", "for the last day".
                m.now.Add(held <= 0f ? "CC_WPage_NowBegun".Translate(label).Resolve()
                    : held <= 1f ? "CC_WPage_NowHeldHour".Translate(label).Resolve()
                    : held == 24f ? "CC_WPage_NowHeldDay".Translate(label).Resolve()
                    : "CC_WPage_NowHeld".Translate(label, UiKit.Duration(Mathf.RoundToInt(held * GenDate.TicksPerHour))).Resolve());
            }
            float usual = d.today?.expected ?? SeasonUtil.TwelfthTemp(map, GenLocalDate.Twelfth(map));
            m.now.Add("CC_WPage_NowTemp".Translate(T(outside), T(usual)).Resolve());
            if (d.today != null && d.today.hours >= 2) m.now.Add("CC_WPage_NowToday".Translate(T(d.today.min), T(d.today.max)).Resolve());
            if (d.wetRun >= 2) m.now.Add("CC_WPage_NowWetRun".Translate(d.wetRun).Resolve());
            if (d.dryRun >= 2) m.now.Add("CC_WPage_NowDryRun".Translate(d.dryRun).Resolve());
            if (d.snowRun >= 2) m.now.Add("CC_WPage_NowSnowRun".Translate(d.snowRun).Resolve());
            if (d.snowLies) m.now.Add("CC_WPage_NowSnowLies".Translate().Resolve());

            // The season and the land, as the colony knows them: the usual for each quadrum here, the land's rain.
            var quads = new float[4];
            for (int i = 0; i < 4; i++)
                quads[i] = (SeasonUtil.TwelfthTemp(map, (Twelfth)(i * 3)) + SeasonUtil.TwelfthTemp(map, (Twelfth)(i * 3 + 1)) + SeasonUtil.TwelfthTemp(map, (Twelfth)(i * 3 + 2))) / 3f;
            int quadrum = Mathf.Clamp(GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays, 0, 3);
            var now = GenLocalDate.Season(map);
            string season = (int)now >= 1 && (int)now <= 4 ? now.Label() : ((Quadrum)quadrum).Label();
            m.now.Add("CC_WPage_NowSeason".Translate(season, T(quads[quadrum])).Resolve());
            string biome = map.Biome?.label;
            if (!biome.NullOrEmpty())
                m.now.Add("CC_WPage_NowLand".Translate(biome, Mathf.RoundToInt(map.TileInfo?.rainfall ?? 0f).ToString("#,0"), T(quads.Min()), T(quads.Max())).Resolve());

            // What people here said: the weather coming, and the season when it began (each a person's word, maybe wrong).
            string forecast = WeatherDynamics.ForecastLine(book);
            if (forecast != null) m.said.Add(forecast);
            try
            {
                string said = LandClimate.SaidLine(map, book);
                if (said != null) m.said.Add(said);
                string rare = LandClimate.RareLine(map, book);
                if (rare != null) m.going.Add(rare);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather page: the land's climate", e);
            }

            // Going on now: a disaster of the record's, and the game's own weather conditions on the map.
            foreach (var x in d.disasters.Where(x => x.now)) m.going.Add(("CC_WPage_On_" + x.kind).Translate().Resolve());
            var on = map.gameConditionManager?.ActiveConditions;
            if (on != null)
            {
                var labels = on.Where(c => c?.def != null && Array.IndexOf(Conditions, c.def.defName) >= 0).Select(c => c.def.label).Distinct().ToList();
                if (labels.Count > 0) m.going.Add("CC_WPage_NowGoing".Translate(labels.ToCommaList(true)).Resolve());
            }
        }

        private static void MonthLines(Model m, WeatherPageModel d)
        {
            if (d.month.Count == 0) return;
            m.lo = Mathf.Floor(Mathf.Min(d.month.Min(x => x.min), d.month.Min(x => x.expected)) / 5f) * 5f;
            m.hi = Mathf.Ceil(Mathf.Max(d.month.Max(x => x.max), d.month.Max(x => x.expected)) / 5f) * 5f;
            if (m.hi - m.lo < 10f) m.hi = m.lo + 10f;
            foreach (var x in d.month)
            {
                bool today = d.today != null && x.day == d.today.day;
                string word = WeatherPageMath.DayWord(x);
                var day = new DayView
                {
                    low = x.min, high = x.max, usual = x.expected, word = word, today = today,
                    date = today ? "CC_WPage_Today".Translate().Resolve() : ShortDate(x.day),
                    weather = ("CC_WPage_Day_" + word).Translate().Resolve(), details = Hours(x), lowText = T(x.min), highText = T(x.max)
                };
                day.tip = "CC_WPage_DayTip".Translate(today ? day.date : DateOf(x.day), day.weather, day.lowText, day.highText, T(x.expected)).Resolve()
                          + (day.details.NullOrEmpty() ? "" : "\n" + day.details.CapitalizeFirst());
                m.days.Add(day);
            }
            m.monthFirst = "CC_WPage_MonthSince".Translate(ShortDate(d.month[0].day)).Resolve();
            if (d.finished > 0)
            {
                m.monthCounts = "CC_WPage_MonthCounts".Translate(d.finished, d.wet, d.snow, d.storm, d.fog, d.dry).Resolve();
                if (d.frozen > 0) m.monthCounts += " " + "CC_WPage_MonthFrozen".Translate(d.frozen).Resolve();
            }
            if (d.coldDay != null && d.warmDay != null)
                m.monthExtremes = "CC_WPage_MonthExtremes".Translate(T(d.coldDay.min), ShortDate(d.coldDay.day), T(d.warmDay.max), ShortDate(d.warmDay.day)).Resolve();
            foreach (var s in d.spells)
            {
                string key = (s.wet ? "CC_WPage_SpellWet" : "CC_WPage_SpellDry") + (s.going ? "Going" : "");
                m.spells.Add(key.Translate(s.days, ShortDate(s.from), ShortDate(s.to)).Resolve());
            }
        }

        /// <summary>A day's hours of rain, snow, storm and fog, and the snow lying, in words ("6 hours of rain, 2 of storm").</summary>
        private static string Hours(WeatherDay x)
        {
            var parts = new List<string>();
            void Add(int h, string what)
            {
                if (h <= 0) return;
                parts.Add((h == 1 ? "CC_WPage_Hours_" + what + "_One" : "CC_WPage_Hours_" + what).Translate(h).Resolve());
            }
            Add(x.rain, "rain");
            Add(x.snow, "snow");
            Add(x.storm, "storm");
            Add(x.fog, "fog");
            if (x.Covered) parts.Add("CC_WPage_Hours_cover".Translate().Resolve());
            return string.Join(", ", parts);
        }

        private static void SeasonLines(Model m, WeatherPageModel d)
        {
            foreach (var yr in d.years)
            {
                var y = new YearView { head = "CC_WPage_Year".Translate(yr.year).Resolve() };
                if (yr.firstSnow >= 0) y.snow = "CC_WPage_YearSnow".Translate(ShortDate(yr.year * WeatherMath.YearDays + yr.firstSnow)).Resolve();
                else if (yr.noSnow) y.snow = "CC_WPage_YearNoSnow".Translate().Resolve();
                foreach (var row in yr.seasons)
                {
                    var q = row.q;
                    string season = SeasonName(q);
                    var s = new SeasonView { now = row.now, vsUsual = row.vsUsual };
                    s.head = season.CapitalizeFirst();
                    s.right = row.now ? "CC_WPage_SeasonSoFar".Translate(q.days).Resolve() : "CC_WPage_SeasonSeen".Translate(q.days).Resolve();
                    s.name = row.name != null ? WeatherBook.NameText(q).CapitalizeFirst() : null;
                    string word = WeatherPageMath.UsualWord(row.vsUsual);
                    s.mean = ("CC_WPage_SeasonMean_" + word).Translate(T(q.Mean), Off(row.vsUsual)).Resolve() + " "
                             + "CC_WPage_SeasonRange".Translate(T(q.coldest), T(q.hottest)).Resolve();
                    s.fell = q.stormHours > 0 ? "CC_WPage_SeasonFell".Translate(q.wetDays, q.snowDays, q.stormHours).Resolve()
                        : "CC_WPage_SeasonFellCalm".Translate(q.wetDays, q.snowDays).Resolve();
                    if (row.before == null || row.before.days <= 0) s.vs = "CC_WPage_Vs_None".Translate().Resolve();
                    else if (row.now)
                        s.vs = ("CC_WPage_VsSoFar_" + WeatherPageMath.UsualWord(row.meanVsBefore)).Translate(Off(row.meanVsBefore)).Resolve();
                    else
                    {
                        switch (row.change)
                        {
                            case WeatherChange.Colder:
                            case WeatherChange.Warmer:
                                s.vs = ("CC_WPage_Vs_" + row.change).Translate(Off(row.by)).Resolve();
                                break;
                            case WeatherChange.Wetter:
                            case WeatherChange.Drier:
                                s.vs = ("CC_WPage_Vs_" + row.change).Translate(q.wetDays, row.before.wetDays).Resolve();
                                break;
                            case WeatherChange.Stormier:
                                s.vs = "CC_WPage_Vs_Stormier".Translate(q.stormHours, row.before.stormHours).Resolve();
                                break;
                            default:
                                s.vs = "CC_WPage_Vs_Same".Translate().Resolve();
                                break;
                        }
                    }
                    s.tip = "CC_WPage_SeasonTip".Translate(Signed(row.vsUsual), T(q.Expected)).Resolve();
                    y.seasons.Add(s);
                }
                m.years.Add(y);
            }
        }

        private static void RecordLines(Model m, WeatherPageModel d)
        {
            foreach (var r in d.records)
            {
                switch (r.kind)
                {
                    case WeatherRecordKind.Coldest:
                        m.records.Add(r.day >= 0 ? "CC_WPage_Rec_Coldest".Translate(T(r.temp), DateOf(r.day)).Resolve() : "CC_WPage_Rec_ColdestNoDay".Translate(T(r.temp)).Resolve());
                        break;
                    case WeatherRecordKind.Hottest:
                        m.records.Add(r.day >= 0 ? "CC_WPage_Rec_Hottest".Translate(T(r.temp), DateOf(r.day)).Resolve() : "CC_WPage_Rec_HottestNoDay".Translate(T(r.temp)).Resolve());
                        break;
                    case WeatherRecordKind.LongestWet:
                        m.records.Add(r.going ? "CC_WPage_Rec_WetGoing".Translate(r.days).Resolve()
                            : r.day >= 0 ? "CC_WPage_Rec_Wet".Translate(r.days, DateOf(r.day)).Resolve() : "CC_WPage_Rec_WetNoDay".Translate(r.days).Resolve());
                        break;
                    default:
                        m.records.Add(r.going ? "CC_WPage_Rec_DryGoing".Translate(r.days).Resolve()
                            : r.day >= 0 ? "CC_WPage_Rec_Dry".Translate(r.days, DateOf(r.day)).Resolve() : "CC_WPage_Rec_DryNoDay".Translate(r.days).Resolve());
                        break;
                }
            }
            if (d.since < 0) return;
            int seen = (d.today?.day ?? d.since) - d.since;
            m.recordsNote = seen < WeatherMath.RecordAfterDays
                ? "CC_WPage_Rec_Early".Translate(DateOf(d.since), WeatherMath.RecordAfterDays).Resolve()
                : "CC_WPage_Rec_Since".Translate(DateOf(d.since)).Resolve();
        }

        private static void DisasterLines(Model m, WeatherPageModel d)
        {
            m.disastersEmpty = "CC_WPage_Dis_Empty".Translate(AfterStormMath.KeptYears).Resolve();
            foreach (var x in d.disasters)
            {
                var parts = new List<string>();
                for (int i = 0; i < x.years.Length; i++)
                    parts.Add("CC_WPage_Dis_InYear".Translate(x.years[i], x.counts[i]).Resolve());
                var row = new Disaster
                {
                    now = x.now, head = ("CC_WPage_Dis_Name_" + x.kind).Translate().Resolve(),
                    byYear = "CC_WPage_Dis_ByYear".Translate(string.Join(", ", parts)).Resolve(),
                    after = ("CC_WPage_After_" + x.kind).Translate().Resolve()
                };
                string done = x.partiesTotal == 0 ? "CC_WPage_Dis_PartiesNone".Translate().Resolve()
                    : x.partiesTotal == 1 ? "CC_WPage_Dis_PartiesOnce".Translate().Resolve() : "CC_WPage_Dis_Parties".Translate(x.partiesTotal).Resolve();
                if (x.lastDay >= 0 && x.lastLeader != null) done += " " + "CC_WPage_Dis_Last".Translate(x.lastLeader, DateOf(x.lastDay)).Resolve();
                row.parties = done;
                m.disasters.Add(row);
            }
        }

        private static void ClimateLines(Model m, WeatherPageModel d)
        {
            int n = d.climate.Count(y => y.days >= 30);
            if (d.climate.Count == 0) m.climate.Add("CC_WPage_Clim_None".Translate().Resolve());
            if (d.recentYears >= 2)
            {
                bool any = false;
                if (Mathf.Abs(d.recentWinter) >= WeatherPageMath.RecentWorth)
                {
                    m.climate.Add((d.recentWinter < 0f ? "CC_WPage_Clim_WinterColder" : "CC_WPage_Clim_WinterMilder").Translate(d.recentYears, Off(d.recentWinter)).Resolve());
                    any = true;
                }
                if (Mathf.Abs(d.recentSummer) >= WeatherPageMath.RecentWorth)
                {
                    m.climate.Add((d.recentSummer < 0f ? "CC_WPage_Clim_SummerCooler" : "CC_WPage_Clim_SummerHotter").Translate(d.recentYears, Off(d.recentSummer)).Resolve());
                    any = true;
                }
                if (!any) m.climate.Add("CC_WPage_Clim_RecentUsual".Translate(d.recentYears).Resolve());
            }
            foreach (var t in d.trends) m.climate.Add(LandClimate.TrendLine(t.kind, t.by));
            if (d.climate.Count > 0 && d.trends.Count == 0)
                m.climate.Add(n >= 4 ? "CC_WPage_Clim_NoTrend".Translate(n).Resolve() : "CC_WPage_Clim_TooFew".Translate(n).Resolve());
            foreach (var y in d.climate)
            {
                m.climateRows.Add(new ClimateRow
                {
                    year = y.year.ToString(), winter = Signed(y.winter), summer = Signed(y.summer),
                    rain = "CC_WPage_ColY_Of".Translate(y.wetDays, y.days).Resolve(),
                    grow = "CC_WPage_ColY_Of".Translate(y.growDays, y.days).Resolve(),
                    snow = y.firstSnow >= 0 ? ShortDate(y.year * WeatherMath.YearDays + y.firstSnow) : "CC_WPage_ColY_SnowNone".Translate().Resolve()
                });
            }
        }
    }
}
