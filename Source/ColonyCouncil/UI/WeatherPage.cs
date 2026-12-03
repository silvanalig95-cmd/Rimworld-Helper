using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Region → Weather (the player, 3 December 2026: "a dedicated weather page with everything my colony knows about the
    /// weather, with the history, stats etc", then "this would fit better as a tab under the region menu ... really think how
    /// to best visually represent all the information in the weather"): the home's own weather record (Weather/WeatherBook.cs)
    /// drawn rather than told, with words only where a picture can't say it. Now: the weather's glyph, the temperature large
    /// against the usual, today's low to high against a usual day's range, the day's light, the wind and the snow lying, and
    /// chips for what the weather means on the map now (crops, frost, people out in it, the mood, walking, shooting, fires, the
    /// solar panels and turbines, the weather's conditions; the crop's and the colony's own panels' and turbines' chips by the
    /// game's own pictures of them, UI/UiKitRegion.cs). The last month: each day's low to high as a bar in the
    /// temperature's colours over the usual, freezing and the danger for people and crops marked, the hours of rain, snow,
    /// storm and fog stacked under it, a glyph a day and its wet and dry spells. The year: every recorded year by day as a
    /// heatmap of temperature (or of what fell), the days warm enough for crops underlined, today marked, and the land's
    /// usual year under it with the record's own points. The seasons as cards with bars against the usual and the year before;
    /// the records as tiles; the disasters on a line a year by the day they came, with what the colony did after; the climate
    /// over the years as small bars. Only what the colony recorded or can see (WeatherPageMath, WeatherChartMath): no forecast
    /// the game holds, no season's hidden character, nothing of the gods; the weather reader's forecast as their word. The home
    /// is the colony in view (the map on screen when it is a home, else the seat), another home one chip away. Built at most
    /// once a second while it shows; only drawing happens each frame, and only what is in sight.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class WeatherPage
    {
        private sealed class DayView
        {
            public float low, high, usual;
            public int storm, rain, snow, fog, hours;
            public string word, date, weather, details, tip, lowText, highText;
            public bool today;
        }

        private sealed class SeasonView
        {
            public string head, right, name, meanText, rangeText, usualText, beforeText, tip, wetText, snowText, stormText;
            public float mean, vsUsual, vsBefore;
            public bool now, hasBefore;
            public int quadrum, wet, snow, storm;
        }

        private sealed class YearView
        {
            public string head, snow;
            public bool noSnow;
            public List<SeasonView> seasons = new List<SeasonView>();
        }

        private sealed class HeatRow
        {
            public int year;
            public string label;
            public bool current;
            public WeatherYearStrip strip;
            public readonly Color[] temp = new Color[WeatherMath.YearDays], fell = new Color[WeatherMath.YearDays];
            public readonly bool[] seen = new bool[WeatherMath.YearDays], grow = new bool[WeatherMath.YearDays];
            public readonly float[] lo = new float[WeatherMath.YearDays], hi = new float[WeatherMath.YearDays];
            public readonly string[] word = new string[WeatherMath.YearDays];
        }

        private sealed class Tile
        {
            public Texture2D icon;
            public Color color;
            public string value, label, when, tip;
        }

        private sealed class DisasterYear
        {
            public int year;
            public string label;
            public readonly List<(string kind, int doy, string tip)> marks = new List<(string, int, string)>();
            public string extra, extraTip;
        }

        private sealed class DisasterKind
        {
            public string kind, head, total, after, parties;
            public bool now;
        }

        private sealed class ClimateBar
        {
            public int year;
            public float winter, summer, grow;
            public string tip;
        }

        private sealed class ChartZone
        {
            public float lo, hi;
            /// <summary>Harm to people (the danger's wash) rather than to crops; its word at the zone's top rather than its foot.</summary>
            public bool danger, labelTop;
            public string label, tip;
        }

        private sealed class Model
        {
            public string title, sub, stat, empty;
            /// <summary>The homes with weather of their own, with more than one: their keys and chips' words; the one shown.</summary>
            public readonly List<(int key, string label, string tip)> homes = new List<(int, string, string)>();
            public int shownKey = HomesMath.None;

            // Now.
            public Texture2D glyph;
            public Color glyphColor;
            public string tempText, weatherLine, deltaText, deltaTip;
            public Color deltaColor;
            public Texture2D deltaIcon;
            public readonly List<string> runs = new List<string>();
            public bool hasToday;
            public float now, todayLo, todayHi, usualLo, usualHi, gaugeLo, gaugeHi;
            public string todayValue, todayTip;
            public readonly float[] glow = new float[WeatherChartMath.LightSamples];
            public float nowHour;
            public string lightValue, lightTip;
            public float wind, snowShare;
            public string windValue, windTip, snowValue, snowTip;
            public readonly List<UiKit.PillSpec> chips = new List<UiKit.PillSpec>();
            /// <summary>Each chip's picture of the game's (the crop, the colony's panel or turbine), or none: one each, in order.</summary>
            public readonly List<UiKitRegion.Picture> chipPictures = new List<UiKitRegion.Picture>();
            public readonly List<(Texture2D icon, Color color, string line)> said = new List<(Texture2D, Color, string)>();

            // The last month.
            public readonly List<DayView> days = new List<DayView>();
            public float lo, hi, swingLo, swingHi;
            public string monthFirst, countsTip, extremesTip;
            public readonly List<UiKit.PillSpec> counts = new List<UiKit.PillSpec>();
            public int coldIndex = -1, warmIndex = -1;
            public readonly List<ChartZone> zones = new List<ChartZone>();
            public readonly List<(int from, int to, bool wet, string tip)> spells = new List<(int, int, bool, string)>();

            // The year.
            public readonly List<HeatRow> heat = new List<HeatRow>();
            public int todayDoy = -1;
            public readonly string[] quadLabels = new string[4];
            public readonly float[] usualTwelfths = new float[12];
            public readonly List<(int twelfth, float t, bool current, int year)> points = new List<(int, float, bool, int)>();
            public float climLo, climHi;
            public readonly string[] twelfthTips = new string[12];
            public string landLine, yearKept;

            // The seasons, the records, the disasters, the climate.
            public readonly List<YearView> years = new List<YearView>();
            public readonly List<Tile> tiles = new List<Tile>();
            public string recordsNote;
            public readonly List<DisasterYear> disasterYears = new List<DisasterYear>();
            public readonly List<DisasterKind> disasters = new List<DisasterKind>();
            public string disastersEmpty;
            public readonly List<string> climate = new List<string>();
            public readonly List<ClimateBar> bars = new List<ClimateBar>();
            public float barRange = 2f;
            public string barTop, barBottom, barFirst, barLast;
        }

        public static readonly Texture2D Icon = ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/Weather", false);

        private static Model model;
        private static float builtAt = -1f;
        private static int builtView = -1, builtPick = int.MinValue;
        private static TemperatureDisplayMode builtUnit;
        private static Vector2 scroll;
        private static float height = 600f;
        private static readonly Folds folds = Folds.Remembered("weather.sections", "days");
        private static ViewHeadModel head;

        /// <summary>The home picked with its chip (its key), or none for the home in view.</summary>
        private static int picked = HomesMath.None;

        /// <summary>The year picture coloured by what fell rather than by the temperature (for the session).</summary>
        private static bool byFell;

        /// <summary>The year picture's day under the mouse and its words, made when first hovered.</summary>
        private static int tipRow = -1, tipDay = -1;
        private static string tipText;
        private static Model tipModel;

        /// <summary>The home whose record the page shows by default: the map on screen when it is a home, else the seat.</summary>
        public static Map HomeMap()
        {
            var cur = Find.CurrentMap;
            return cur != null && Homes.IsHome(cur) ? cur : Homes.Seat;
        }

        /// <summary>The home shown: the one picked with its chip while it is still a home with weather, else the home in view.</summary>
        private static Map Shown()
        {
            if (picked != HomesMath.None)
            {
                var m = Homes.MapOf(picked);
                if (m != null && Homes.IsHome(m) && WeatherBook.HasWeather(m)) return m;
                picked = HomesMath.None;
            }
            return HomeMap();
        }

        public static void Draw(Rect rect)
        {
            if (model == null || Time.realtimeSinceStartup - builtAt > 1f || Time.realtimeSinceStartup < builtAt || builtView != ColonyView.Version || builtPick != picked
                || builtUnit != Prefs.TemperatureMode)
            {
                if (builtUnit != Prefs.TemperatureMode) WeatherCharts.ForgetLabels();
                builtAt = Time.realtimeSinceStartup;
                builtView = ColonyView.Version;
                builtPick = picked;
                builtUnit = Prefs.TemperatureMode;
                try
                {
                    model = Build(Shown());
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("weather page", e);
                    model ??= new Model { title = "CC_WPage_Title".Translate().Resolve(), empty = "CC_WPage_NotYet".Translate().Resolve() };
                }
            }
            var m = model;
            float top = UiKit.ViewHeader(rect, Icon ?? Icons.World, m.title, m.sub, m.stat, null, 0f, null,
                head ??= new ViewHeadModel { article = PagesMath.ArticleOf(RegionView.Weather), settings = PagesMath.SettingsOf(RegionView.Weather) });
            if (m.homes.Count > 1) top += HomeChips(m, rect.x, rect.y + top, rect.width) + 6f;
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
                float w = view.width, y = 0f, sight = outRect.height;
                y = Now(m, y, w);
                y = Month(m, y + UiKit.SectionGap, w, sight);
                y = Year(m, y + UiKit.SectionGap, w, sight);
                y = Seasons(m, y + UiKit.SectionGap, w, sight);
                y = Records(m, y + UiKit.SectionGap, w);
                y = Disasters(m, y + UiKit.SectionGap, w);
                y = Climate(m, y + UiKit.SectionGap, w);
                y = Days(m, y + UiKit.SectionGap, w);
                height = y + 12f;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather page: drawing", e);
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        /// <summary>Whether a band from <paramref name="y"/> this tall is in sight in the scroll view.</summary>
        private static bool InSight(float y, float h, float sight) => y + h >= scroll.y - 20f && y <= scroll.y + sight + 20f;

        // ---------------- The homes ----------------

        /// <summary>With more than one home with weather, a chip for each: the one shown lit. Returns the height used.</summary>
        private static float HomeChips(Model m, float x, float y, float w)
        {
            float cx = x, y0 = y;
            foreach (var h in m.homes)
            {
                float cw = Mathf.Min(UiKit.FilterChipWidth(h.label), 220f);
                if (cx > x && cx + cw > x + w)
                {
                    cx = x;
                    y += 26f;
                }
                if (UiKit.FilterChip(new Rect(cx, y, cw, 22f), h.label, h.key == m.shownKey, h.tip))
                {
                    var map = Homes.MapOf(h.key);
                    picked = map == HomeMap() ? HomesMath.None : h.key;
                    scroll = Vector2.zero;
                }
                cx += cw + 6f;
            }
            return y - y0 + 22f;
        }

        // ---------------- Now ----------------

        private const float GaugeRowH = 28f;

        private static float Now(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Now".Translate(), folds, "now", out bool open, WeatherCharts.Daylight ?? Icon);
            if (!open) return y;
            const float inset = UiKit.CardInset;
            float inner = w - 2f * inset;
            bool wide = inner >= 620f;
            float heroW = wide ? 250f : inner;
            float heroH = 50f + 26f + UiKit.PillHeight + 4f + m.runs.Count * 16f;
            float gaugesH = 4f * GaugeRowH;
            float topH = wide ? Mathf.Max(heroH, gaugesH) : heroH + 8f + gaugesH;
            float chipsH = m.chips.Count > 0 ? UiKitRegion.PicturePills(0f, 0f, inner, m.chips, m.chipPictures, false) + 10f : 0f;
            float saidH = m.said.Count * 20f;
            var card = new Rect(0f, y, w, inset + topH + 8f + chipsH + saidH + inset);
            UiKit.Card(card, null, false, false);
            float x = inset, top = y + inset;

            // The weather and the temperature.
            WeatherCharts.Glyph(new Rect(x, top + 2f, 44f, 44f), m.glyph, m.glyphColor);
            UiKit.SizedLabel(x + 54f, top - 2f, heroW - 54f, m.tempText, 30, UiKit.Ink);
            UiKit.LabelFit(new Rect(x, top + 50f, heroW, 22f), m.weatherLine, UiKit.Ink);
            float py = top + 76f;
            if (!m.deltaText.NullOrEmpty()) UiKit.Pill(x, py, m.deltaText, m.deltaColor, m.deltaIcon, m.deltaTip, heroW);
            py += UiKit.PillHeight + 4f;
            foreach (var r in m.runs)
            {
                UiKit.LabelFit(new Rect(x, py, heroW, 16f), r, UiKit.Faint, GameFont.Tiny);
                py += 16f;
            }

            // The gauges: today, the day's light, the wind, the snow.
            float gx = wide ? x + heroW + 16f : x, gy = wide ? top : top + heroH + 8f, gw = wide ? inner - heroW - 16f : inner;
            float labelW = 78f, valueW = Mathf.Min(150f, gw * 0.3f);
            TodayGauge(m, new Rect(gx, gy, gw, GaugeRowH), labelW, valueW);
            LightGauge(m, new Rect(gx, gy + GaugeRowH, gw, GaugeRowH), labelW, valueW);
            var windBar = WeatherCharts.GaugeRow(new Rect(gx, gy + 2f * GaugeRowH, gw, GaugeRowH), "CC_WPage_G_Wind".Translate(), m.windValue, labelW, valueW, WeatherCharts.Wind,
                UiKit.Faint);
            UiKit.Bar(windBar, m.wind / WeatherChartMath.WindTop, UiKit.Faint);
            TooltipHandler.TipRegion(new Rect(gx, gy + 2f * GaugeRowH, gw, GaugeRowH), m.windTip);
            var snowBar = WeatherCharts.GaugeRow(new Rect(gx, gy + 3f * GaugeRowH, gw, GaugeRowH), "CC_WPage_G_Snow".Translate(), m.snowValue, labelW, valueW, WeatherCharts.Snow,
                UiKit.WxSnow);
            UiKit.Bar(snowBar, m.snowShare, UiKit.WxSnow);
            TooltipHandler.TipRegion(new Rect(gx, gy + 3f * GaugeRowH, gw, GaugeRowH), m.snowTip);

            // What it means now, and what the colony's weather readers said.
            float cy = top + topH + 8f;
            // What the weather means now; a chip that names the colony's crop, panels or turbines by the game's own picture of it.
            if (m.chips.Count > 0) cy += UiKitRegion.PicturePills(x, cy, inner, m.chips, m.chipPictures) + 10f;
            foreach (var s in m.said)
            {
                WeatherCharts.Glyph(new Rect(x, cy + 2f, 16f, 16f), s.icon, s.color);
                UiKit.LabelFit(new Rect(x + 22f, cy, inner - 22f, 20f), s.line, UiKit.Faint);
                cy += 20f;
            }
            return card.yMax;
        }

        /// <summary>Today's low to high in the temperature's colours over a usual day's range (the pale band), freezing and now marked.</summary>
        private static void TodayGauge(Model m, Rect row, float labelW, float valueW)
        {
            var bar = WeatherCharts.GaugeRow(row, "CC_WPage_G_Today".Translate(), m.todayValue, labelW, valueW, WeatherCharts.Thermo, UiKit.TempColor(m.now));
            float X(float t) => WeatherChartMath.Place(t, m.gaugeLo, m.gaugeHi, bar.x, bar.xMax);
            WeatherCharts.Box(bar, UiKit.MeterBack);
            WeatherCharts.Box(new Rect(X(m.usualLo), bar.y - 3f, Mathf.Max(2f, X(m.usualHi) - X(m.usualLo)), bar.height + 6f), UiKit.WithAlpha(UiKit.Ink, 0.12f));
            if (m.hasToday) WeatherCharts.TempBarH(new Rect(X(m.todayLo), bar.y + 1f, Mathf.Max(3f, X(m.todayHi) - X(m.todayLo)), bar.height - 2f), m.todayLo, m.todayHi);
            if (m.gaugeLo < 0f && m.gaugeHi > 0f) WeatherCharts.VLine(X(0f), bar.y - 2f, bar.height + 4f, UiKit.WithAlpha(UiKit.TempScale[2], 0.9f));
            WeatherCharts.VLine(X(m.now), bar.y - 5f, bar.height + 10f, UiKit.Ink, 2f);
            UiKit.LabelFit(new Rect(bar.x - 2f, bar.yMax + 1f, 60f, 12f), WeatherCharts.TickLabel(m.gaugeLo), UiKit.Dim, GameFont.Tiny);
            UiKit.LabelFit(new Rect(bar.xMax - 58f, bar.yMax + 1f, 60f, 12f), WeatherCharts.TickLabel(m.gaugeHi), UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(row, m.todayTip);
        }

        /// <summary>The day's light: night to day along the day in half hours, now marked.</summary>
        private static void LightGauge(Model m, Rect row, float labelW, float valueW)
        {
            var bar = WeatherCharts.GaugeRow(row, "CC_WPage_G_Light".Translate(), m.lightValue, labelW, valueW, WeatherCharts.Daylight, UiKit.WxSun);
            int n = WeatherChartMath.LightSamples;
            float step = bar.width / n;
            if (Event.current.type == EventType.Repaint)
                for (int i = 0; i < n; i++)
                {
                    float f = Mathf.Clamp01((m.glow[i] - 0.05f) / 0.8f);
                    Widgets.DrawBoxSolid(new Rect(bar.x + i * step, bar.y, step + 0.5f, bar.height), Color.Lerp(UiKit.Ground, UiKit.WxSun, f * 0.85f));
                }
            WeatherCharts.VLine(bar.x + bar.width * m.nowHour / 24f, bar.y - 5f, bar.height + 10f, UiKit.Gold, 2f);
            TooltipHandler.TipRegion(row, m.lightTip);
        }

        // ---------------- The last month ----------------

        private const float PlotH = 170f, StripH = 30f, GlyphRowH = 20f, AxisW = 46f;

        private static float Month(Model m, float y, float w, float sight)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Month".Translate(), folds, "month", out bool open, WeatherCharts.Thermo, null, m.days.Count > 0 ? m.monthFirst : null);
            if (!open) return y;
            if (m.days.Count == 0) return y + UiKit.Paragraph(0f, y, w, "CC_WPage_MonthNone".Translate(), UiKit.Faint) + 4f;
            if (m.counts.Count > 0) y += UiKit.Pills(0f, y, w, m.counts) + 8f;
            float chartH = UiKit.CardInset * 2f + PlotH + 6f + StripH + 4f + GlyphRowH + 16f;
            var card = new Rect(0f, y, w, chartH);
            if (InSight(card.y, card.height, sight)) MonthChart(m, card);
            y = card.yMax + 6f;
            return MonthLegend(m, 0f, y, w) + 4f;
        }

        private static void MonthChart(Model m, Rect card)
        {
            UiKit.Card(card, null, false, false);
            var inner = card.ContractedBy(UiKit.CardInset);
            var plot = new Rect(inner.x + AxisW, inner.y, inner.width - AxisW, PlotH);
            var strip = new Rect(plot.x, plot.yMax + 6f, plot.width, StripH);
            var glyphs = new Rect(plot.x, strip.yMax + 4f, plot.width, GlyphRowH);
            float lo = m.lo, hi = m.hi;
            float Y(float t) => WeatherChartMath.Place(t, lo, hi, plot.yMax, plot.y);
            int n = m.days.Count;
            float step = plot.width / Mathf.Max(1, n);
            float bw = Mathf.Clamp(step * 0.55f, 3f, 12f);
            bool paint = Event.current.type == EventType.Repaint;

            // The zones where it is too cold or too hot for people out in it, and where frost kills crops: faint washes behind.
            foreach (var z in m.zones)
            {
                float a = Y(Mathf.Min(hi, z.hi)), b = Y(Mathf.Max(lo, z.lo));
                if (b - a < 1f) continue;
                var zr = new Rect(plot.x, a, plot.width, b - a);
                WeatherCharts.Box(zr, UiKit.WithAlpha(z.danger ? UiKit.Danger : UiKit.TempScale[1], 0.07f));
                if (zr.height >= 13f) UiKit.LabelFit(new Rect(plot.x + 4f, z.labelTop ? zr.y + 1f : zr.yMax - 14f, plot.width * 0.6f, 13f), z.label, UiKit.Dim, GameFont.Tiny);
                TooltipHandler.TipRegion(zr, z.tip);
            }
            WeatherCharts.TempAxis(plot, inner.x, AxisW, lo, hi, 6);

            if (paint)
            {
                // A usual day's range for the time of year behind each day, and the usual through them.
                for (int i = 0; i < n; i++)
                {
                    var d = m.days[i];
                    float cx = plot.x + step * (i + 0.5f);
                    float a = Y(d.usual + m.swingHi), b = Y(d.usual + m.swingLo);
                    Widgets.DrawBoxSolid(new Rect(cx - step / 2f + 1f, a, step - 2f, Mathf.Max(1f, b - a)), UiKit.WithAlpha(UiKit.Ink, 0.06f));
                }
                for (int i = 1; i < n; i++)
                    Widgets.DrawLine(new Vector2(plot.x + step * (i - 0.5f), Y(m.days[i - 1].usual)), new Vector2(plot.x + step * (i + 0.5f), Y(m.days[i].usual)),
                        UiKit.WithAlpha(UiKit.Ink, 0.45f), 1.5f);
                // Each day's low to high, in the temperature's colours.
                for (int i = 0; i < n; i++)
                {
                    var d = m.days[i];
                    float cx = plot.x + step * (i + 0.5f);
                    float a = Y(d.high), b = Y(d.low);
                    WeatherCharts.TempBarV(new Rect(cx - bw / 2f, a, bw, Mathf.Max(2f, b - a)), d.low, d.high);
                    if (d.today) Widgets.DrawBoxSolid(new Rect(cx - bw / 2f - 2f, b + 3f, bw + 4f, 2f), UiKit.Gold);
                }
                // The hours of rain, snow, storm and fog under the plot, on the same days.
                Widgets.DrawBoxSolid(strip, UiKit.WithAlpha(UiKit.Ink, 0.03f));
                for (int i = 0; i < n; i++)
                {
                    var d = m.days[i];
                    float cx = plot.x + step * (i + 0.5f), per = strip.height / 24f, yy = strip.yMax;
                    void Seg(int h, Color c)
                    {
                        if (h <= 0) return;
                        float sh = h * per;
                        Widgets.DrawBoxSolid(new Rect(cx - bw / 2f, yy - sh, bw, sh), c);
                        yy -= sh;
                    }
                    Seg(d.storm, UiKit.WxStorm);
                    Seg(d.rain, UiKit.WxRain);
                    Seg(d.snow, UiKit.WxSnow);
                    if (d.fog > 0)
                    {
                        float fh = d.fog * per;
                        WeatherCharts.HatchFill(new Rect(cx - bw / 2f, yy - fh, bw, fh), UiKit.WxFog);
                    }
                }
                WeatherCharts.HLine(strip.x, strip.y, strip.width, UiKit.WithAlpha(UiKit.Ink, 0.08f));
            }
            UiKit.LabelFit(new Rect(inner.x, strip.y - 2f, AxisW - 6f, 14f), "CC_WPage_Strip24".Translate(), UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(inner.x, strip.yMax - 12f, AxisW - 6f, 14f), "CC_WPage_Strip0".Translate(), UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleRight);

            // The wet and dry spells as brackets under the strip.
            foreach (var s in m.spells)
            {
                var sr = new Rect(plot.x + step * s.from + 2f, strip.yMax + 1f, step * (s.to - s.from + 1) - 4f, 3f);
                WeatherCharts.Box(sr, s.wet ? UiKit.WxRain : UiKit.Quieter(UiKit.WxSun, 0.2f));
                TooltipHandler.TipRegion(new Rect(sr.x, sr.y - 2f, sr.width, 8f), s.tip);
            }

            // A glyph for each day, where there is room.
            if (step >= 11f && paint)
            {
                float gs = Mathf.Min(16f, step - 2f);
                for (int i = 0; i < n; i++)
                {
                    float cx = plot.x + step * (i + 0.5f);
                    UiKit.Icon(new Rect(cx - gs / 2f, glyphs.y + (GlyphRowH - gs) / 2f, gs, gs), WeatherCharts.DayGlyph(m.days[i].word), WeatherCharts.DayColor(m.days[i].word));
                }
            }

            // The coldest night and the warmest day named on the chart.
            if (m.coldIndex >= 0)
            {
                var d = m.days[m.coldIndex];
                UiKit.LabelFit(new Rect(plot.x + step * (m.coldIndex + 0.5f) - 30f, Mathf.Min(plot.yMax - 13f, Y(d.low) + 2f), 60f, 13f), d.lowText, UiKit.Ink, GameFont.Tiny,
                    TextAnchor.UpperCenter);
            }
            if (m.warmIndex >= 0)
            {
                var d = m.days[m.warmIndex];
                UiKit.LabelFit(new Rect(plot.x + step * (m.warmIndex + 0.5f) - 30f, Mathf.Max(plot.y, Y(d.high) - 14f), 60f, 13f), d.highText, UiKit.Ink, GameFont.Tiny,
                    TextAnchor.LowerCenter);
            }

            // The dates along the foot, a week apart, today last.
            float ly = glyphs.yMax;
            for (int i = 0; i < n; i += 7)
            {
                if (i >= n - 3) break;
                UiKit.LabelFit(new Rect(plot.x + step * (i + 0.5f) - 40f, ly, 80f, 14f), m.days[i].date, UiKit.Faint, GameFont.Tiny, TextAnchor.UpperCenter);
            }
            UiKit.LabelFit(new Rect(plot.xMax - 90f, ly, 90f, 14f), m.days[n - 1].date, m.days[n - 1].today ? UiKit.Gold : UiKit.Faint, GameFont.Tiny, TextAnchor.UpperRight);

            // The day under the mouse says itself, over the plot, the strip and its glyph alike.
            var hover = new Rect(plot.x, plot.y, plot.width, glyphs.yMax - plot.y);
            if (Mouse.IsOver(hover))
            {
                int i = Mathf.Clamp(Mathf.FloorToInt((Event.current.mousePosition.x - plot.x) / step), 0, n - 1);
                WeatherCharts.Box(new Rect(plot.x + step * i, plot.y, step, hover.height), UiKit.WithAlpha(UiKit.Ink, 0.07f));
                TooltipHandler.TipRegion(hover, m.days[i].tip);
            }
        }

        private static readonly List<LegendItem> monthLegend = new List<LegendItem>();

        private static float MonthLegend(Model m, float x, float y, float w)
        {
            float lw = Mathf.Min(w * 0.5f, 300f);
            WeatherCharts.TempLegend(x, y + 2f, lw, -30f, 45f, "CC_WPage_Scale_Cold".Translate(), "CC_WPage_Scale_Hot".Translate());
            if (monthLegend.Count == 0)
            {
                monthLegend.Add(new LegendItem { word = "CC_WPage_Legend_Usual".Translate(), color = UiKit.WithAlpha(UiKit.Ink, 0.6f), swatch = true });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Legend_Band".Translate(), color = UiKit.WithAlpha(UiKit.Ink, 0.15f), swatch = true });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Day_rain".Translate(), color = UiKit.WxRain, swatch = true });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Day_snow".Translate(), color = UiKit.WxSnow, swatch = true });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Day_storm".Translate(), color = UiKit.WxStorm, swatch = true });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Day_fog".Translate(), color = UiKit.WxFog, icon = WeatherCharts.Fog });
                monthLegend.Add(new LegendItem { word = "CC_WPage_Spells".Translate(), color = UiKit.WxRain, swatch = true });
            }
            float ly = y, lx = x + lw + 16f;
            if (lx + 160f > x + w)
            {
                lx = x;
                ly = y + 34f;
            }
            float cx = lx;
            foreach (var it in monthLegend)
            {
                float iw = UiKit.KeptWidth(it.word, GameFont.Tiny) + 30f;
                if (cx > lx && cx + iw > x + w)
                {
                    cx = lx;
                    ly += 18f;
                }
                // The usual as a line, the spells as their two colours (wet and dry), the rest as their swatch or glyph.
                if (it == monthLegend[0]) WeatherCharts.HLine(cx, ly + 8f, 13f, it.color, 2f);
                else if (it == monthLegend[monthLegend.Count - 1])
                {
                    WeatherCharts.Box(new Rect(cx, ly + 6f, 6f, 3f), UiKit.WxRain);
                    WeatherCharts.Box(new Rect(cx + 7f, ly + 6f, 6f, 3f), UiKit.Quieter(UiKit.WxSun, 0.2f));
                }
                else if (it.icon != null) WeatherCharts.Glyph(new Rect(cx, ly + 2f, 12f, 12f), it.icon, it.color);
                else WeatherCharts.Box(new Rect(cx + 1f, ly + 4f, 11f, 8f), it.color);
                UiKit.LabelFit(new Rect(cx + 16f, ly, iw - 16f, 16f), it.word, UiKit.Faint, GameFont.Tiny);
                cx += iw;
            }
            return Mathf.Max(y + 32f, ly + 18f);
        }

        // ---------------- The year ----------------

        private const float YearLabelW = 46f, HeatRowGap = 4f, ClimH = 110f;

        private static readonly string[] fellModes = new string[2];
        private static readonly string[] fellTips = new string[2];

        private static float Year(Model m, float y, float w, float sight)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Year".Translate(), folds, "year", out bool open, CalendarPanel.Icon ?? Icons.Chronicle);
            if (!open) return y;
            if (m.heat.Count == 0) return y + UiKit.Paragraph(0f, y, w, "CC_WPage_MonthNone".Translate(), UiKit.Faint) + 4f;
            // Colour by the temperature, or by what fell.
            fellModes[0] ??= "CC_WPage_Mode_Temp".Translate();
            fellModes[1] ??= "CC_WPage_Mode_Fell".Translate();
            fellTips[0] ??= "CC_WPage_ModeTip_Temp".Translate();
            fellTips[1] ??= "CC_WPage_ModeTip_Fell".Translate();
            float mw = Mathf.Min(w, UiKit.ModesWidth(fellModes));
            int pick = UiKit.Modes(new Rect(w - mw, y - 2f, mw, UiKit.ModesHeight), fellModes, byFell ? 1 : 0, null, fellTips);
            if (pick >= 0) byFell = pick == 1;
            if (!m.yearKept.NullOrEmpty()) UiKit.LabelFit(new Rect(0f, y, Mathf.Max(0f, w - mw - 8f), UiKit.ModesHeight), m.yearKept, UiKit.Faint, GameFont.Tiny);
            y += UiKit.ModesHeight + 8f;

            float plotX = YearLabelW, cell = WeatherChartMath.CellFor(w - plotX, 16f), rowH = Mathf.Clamp(cell, 8f, 14f);
            float gridW = WeatherChartMath.StripWidth(cell);
            // The quadrums along the top, with this home's season in each.
            for (int q = 0; q < 4; q++)
            {
                float qx = WeatherChartMath.ColumnX(q * WeatherMath.QuarterDays, plotX, cell);
                UiKit.LabelFit(new Rect(qx, y, cell * WeatherMath.QuarterDays, 16f), m.quadLabels[q], UiKit.Faint, GameFont.Tiny);
            }
            y += 18f;
            float gridTop = y, gridH = m.heat.Count * (rowH + HeatRowGap);
            if (InSight(gridTop, gridH, sight)) HeatGrid(m, plotX, gridTop, cell, rowH);
            y += gridH + 4f;
            y = YearLegend(m, 0f, y, w) + 8f;

            // The land's usual year under it, on the same days.
            UiKit.LabelFit(new Rect(0f, y, w, 18f), "CC_WPage_Clim_Title".Translate(), UiKit.Heading, GameFont.Tiny);
            y += 18f;
            if (!m.landLine.NullOrEmpty()) y += UiKit.Paragraph(0f, y, w, m.landLine, UiKit.Faint, GameFont.Tiny) + 4f;
            var clim = new Rect(plotX, y, gridW, ClimH);
            if (InSight(clim.y, clim.height, sight)) Climograph(m, clim, cell);
            y = clim.yMax + 4f;
            float cx = 0f;
            void Key(Texture2D icon, Color c, bool dot, bool line, string word)
            {
                float iw = UiKit.KeptWidth(word, GameFont.Tiny) + 30f;
                if (cx > 0f && cx + iw > w)
                {
                    cx = 0f;
                    y += 18f;
                }
                if (dot) UiKit.DiscFill(new Rect(cx + 3f, y + 4f, 8f, 8f), c);
                else if (line) WeatherCharts.HLine(cx, y + 8f, 14f, c, 2f);
                else WeatherCharts.Box(new Rect(cx + 1f, y + 5f, 12f, 6f), c);
                UiKit.LabelFit(new Rect(cx + 18f, y, iw - 18f, 16f), word, UiKit.Faint, GameFont.Tiny);
                cx += iw;
            }
            Key(null, UiKit.WithAlpha(UiKit.Ink, 0.6f), false, true, "CC_WPage_Legend_Usual".Translate());
            Key(null, UiKit.Gold, true, false, "CC_WPage_Clim_DotsNow".Translate());
            Key(null, UiKit.WithAlpha(UiKit.Faint, 0.8f), true, false, "CC_WPage_Clim_Dots".Translate());
            Key(null, UiKit.WithAlpha(UiKit.WxGrow, 0.5f), false, false, "CC_WPage_Clim_Grow".Translate());
            return y + 20f;
        }

        private static void HeatGrid(Model m, float plotX, float top, float cell, float rowH)
        {
            bool paint = Event.current.type == EventType.Repaint;
            float gap = Mathf.Min(1f, cell * 0.12f);
            int hoverRow = -1, hoverDay = -1;
            var mouse = Event.current.mousePosition;
            for (int r = 0; r < m.heat.Count; r++)
            {
                var row = m.heat[r];
                float ry = top + r * (rowH + HeatRowGap);
                UiKit.LabelFit(new Rect(0f, ry - 2f, YearLabelW - 6f, rowH + 4f), row.label, row.current ? UiKit.Heading : UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
                if (paint)
                    for (int d = 0; d < WeatherMath.YearDays; d++)
                    {
                        float cx = WeatherChartMath.ColumnX(d, plotX, cell);
                        var cr = new Rect(cx, ry, cell - gap, rowH);
                        if (!row.seen[d])
                        {
                            Widgets.DrawBoxSolid(cr, UiKit.WithAlpha(UiKit.Ink, 0.035f));
                            continue;
                        }
                        Widgets.DrawBoxSolid(cr, byFell ? row.fell[d] : row.temp[d]);
                        if (row.grow[d]) Widgets.DrawBoxSolid(new Rect(cx, ry + rowH + 1f, cell - gap, 2f), UiKit.WithAlpha(UiKit.WxGrow, 0.85f));
                    }
                if (mouse.y >= ry && mouse.y < ry + rowH + 3f)
                {
                    hoverRow = r;
                    hoverDay = WeatherChartMath.DayAt(mouse.x, plotX, cell);
                }
            }
            // Today, framed in gold.
            if (m.todayDoy >= 0)
                for (int r = 0; r < m.heat.Count; r++)
                    if (m.heat[r].current)
                    {
                        float cx = WeatherChartMath.ColumnX(m.todayDoy, plotX, cell), ry = top + r * (rowH + HeatRowGap);
                        WeatherCharts.Frame(new Rect(cx - 1f, ry - 1f, cell + 1f, rowH + 2f), UiKit.Gold);
                        WeatherCharts.Box(new Rect(cx - 1f, ry - 4f, cell + 1f, 2f), UiKit.Gold);
                    }
            if (hoverRow < 0 || hoverDay < 0) return;
            float hx = WeatherChartMath.ColumnX(hoverDay, plotX, cell), hy = top + hoverRow * (rowH + HeatRowGap);
            var hr = new Rect(hx - 1f, hy - 1f, cell + 1f, rowH + 2f);
            WeatherCharts.Box(new Rect(hr.x, hr.yMax, hr.width, 1f), UiKit.Ink);
            WeatherCharts.Box(new Rect(hr.x, hr.y - 1f, hr.width, 1f), UiKit.Ink);
            if (tipModel != m || tipRow != hoverRow || tipDay != hoverDay)
            {
                tipModel = m;
                tipRow = hoverRow;
                tipDay = hoverDay;
                tipText = CellTip(m, m.heat[hoverRow], hoverDay);
            }
            TooltipHandler.TipRegion(hr, tipText);
        }

        /// <summary>A day of the year picture in words: its date, low, high and mean, what fell, and whether crops could grow.</summary>
        private static string CellTip(Model m, HeatRow row, int doy)
        {
            bool today = row.current && doy == m.todayDoy;
            string date = today ? "CC_WPage_Today".Translate().Resolve() : DateOf(row.year * WeatherMath.YearDays + doy);
            if (!row.seen[doy]) return "CC_WPage_CellUnseen".Translate(date).Resolve();
            float mean = (row.lo[doy] + row.hi[doy]) / 2f;
            string tip = "CC_WPage_CellTip".Translate(date, T(row.lo[doy]), T(row.hi[doy]), T(mean), ("CC_WPage_Day_" + (row.word[doy] ?? "dry")).Translate().Resolve()).Resolve();
            return row.grow[doy] ? tip + " " + "CC_WPage_CellGrow".Translate().Resolve() : tip;
        }

        private static float YearLegend(Model m, float x, float y, float w)
        {
            if (byFell)
            {
                float cx = x;
                for (int k = 0; k < LegendWords.Length; k++)
                {
                    string word = LegendWords[k];
                    string label = legendLabels[k] ??= ("CC_WPage_Day_" + word).Translate();
                    float iw = UiKit.KeptWidth(label, GameFont.Tiny) + 26f;
                    if (cx > x && cx + iw > x + w)
                    {
                        cx = x;
                        y += 18f;
                    }
                    WeatherCharts.Box(new Rect(cx + 1f, y + 4f, 10f, 10f), WeatherCharts.DayColor(word));
                    UiKit.LabelFit(new Rect(cx + 15f, y, iw - 15f, 16f), label, UiKit.Faint, GameFont.Tiny);
                    cx += iw;
                }
                y += 20f;
            }
            else y += WeatherCharts.TempLegend(x, y + 2f, Mathf.Min(w * 0.55f, 320f), -30f, 45f, "CC_WPage_Scale_Cold".Translate(), "CC_WPage_Scale_Hot".Translate()) + 2f;
            string grow = "CC_WPage_Legend_Grow".Translate(), today = "CC_WPage_Legend_Today".Translate();
            WeatherCharts.Box(new Rect(x + 1f, y + 7f, 14f, 2f), UiKit.WxGrow);
            UiKit.LabelFit(new Rect(x + 20f, y, UiKit.KeptWidth(grow, GameFont.Tiny) + 6f, 16f), grow, UiKit.Faint, GameFont.Tiny);
            float tx = x + 30f + UiKit.KeptWidth(grow, GameFont.Tiny) + 6f;
            WeatherCharts.Box(new Rect(tx, y + 1f, 12f, 2f), UiKit.Gold);
            WeatherCharts.Frame(new Rect(tx, y + 4f, 12f, 10f), UiKit.Gold);
            UiKit.LabelFit(new Rect(tx + 18f, y, UiKit.KeptWidth(today, GameFont.Tiny) + 6f, 16f), today, UiKit.Faint, GameFont.Tiny);
            return y + 18f;
        }

        private static readonly string[] LegendWords = { "dry", "some", "rain", "storm", "snow", "fog" };
        private static readonly string[] legendLabels = new string[LegendWords.Length];

        /// <summary>The land's usual year (the twelfths' usuals here) as a line, a usual day's range around it, the record's own points over it, freezing and the usual growing season marked.</summary>
        private static void Climograph(Model m, Rect r, float cell)
        {
            UiKit.Card(new Rect(r.x - YearLabelW, r.y, r.width + YearLabelW, r.height), null, false, false);
            var plot = new Rect(r.x, r.y + 6f, r.width, r.height - 12f);
            float lo = m.climLo, hi = m.climHi;
            float Y(float t) => WeatherChartMath.Place(t, lo, hi, plot.yMax, plot.y);
            float X(float doy) => WeatherChartMath.ColumnX(Mathf.Clamp((int)doy, 0, WeatherMath.YearDays - 1), plot.x, cell) + (doy - Mathf.Floor(doy)) * cell;
            WeatherCharts.TempAxis(plot, r.x - YearLabelW, YearLabelW, lo, hi, 4);
            bool paint = Event.current.type == EventType.Repaint;
            if (paint)
            {
                // The usual growing season along the foot, and a usual day's range around the usual.
                for (int d = 0; d < WeatherMath.YearDays; d++)
                {
                    float u = WeatherChartMath.UsualOn(m.usualTwelfths, d + 0.5f);
                    float cx = WeatherChartMath.ColumnX(d, plot.x, cell);
                    if (u >= WeatherMath.ColdBelow) Widgets.DrawBoxSolid(new Rect(cx, plot.yMax - 4f, cell, 4f), UiKit.WithAlpha(UiKit.WxGrow, 0.5f));
                    float a = Y(u + m.swingHi), b = Y(u + m.swingLo);
                    Widgets.DrawBoxSolid(new Rect(cx, a, cell, Mathf.Max(1f, b - a)), UiKit.WithAlpha(UiKit.Ink, 0.05f));
                }
                // The usual, day by day.
                float px = X(0f), py = Y(WeatherChartMath.UsualOn(m.usualTwelfths, 0f));
                for (int d = 1; d <= WeatherMath.YearDays * 2; d++)
                {
                    float doy = d / 2f;
                    float nx = doy >= WeatherMath.YearDays ? WeatherChartMath.ColumnX(WeatherMath.YearDays - 1, plot.x, cell) + cell : X(doy);
                    float ny = Y(WeatherChartMath.UsualOn(m.usualTwelfths, doy));
                    if (doy % WeatherMath.QuarterDays > 0.01f) Widgets.DrawLine(new Vector2(px, py), new Vector2(nx, ny), UiKit.WithAlpha(UiKit.Ink, 0.6f), 2f);
                    px = nx;
                    py = ny;
                }
                // The record's own: each year's every five days, this year in gold over the years before.
                foreach (var p in m.points)
                {
                    if (p.current) continue;
                    float cx = X(WeatherChartMath.TwelfthMiddle(p.twelfth)), cy = Y(p.t);
                    UiKit.DiscFill(new Rect(cx - 4f, cy - 4f, 8f, 8f), UiKit.WithAlpha(UiKit.Faint, 0.75f));
                }
                foreach (var p in m.points)
                {
                    if (!p.current) continue;
                    float cx = X(WeatherChartMath.TwelfthMiddle(p.twelfth)), cy = Y(p.t);
                    UiKit.DiscFill(new Rect(cx - 6f, cy - 6f, 12f, 12f), UiKit.Ground);
                    UiKit.DiscFill(new Rect(cx - 4.5f, cy - 4.5f, 9f, 9f), UiKit.Gold);
                }
            }
            if (m.todayDoy >= 0) WeatherCharts.VLine(WeatherChartMath.ColumnX(m.todayDoy, plot.x, cell) + cell / 2f, plot.y, plot.height, UiKit.WithAlpha(UiKit.Gold, 0.6f));
            // A twelfth under the mouse says what is usual then and what each year was.
            if (Mouse.IsOver(plot))
            {
                int d = WeatherChartMath.DayAt(Event.current.mousePosition.x, plot.x, cell);
                if (d >= 0) TooltipHandler.TipRegion(plot, m.twelfthTips[d / 5]);
            }
        }

        // ---------------- The seasons ----------------

        private const float SeasonCardH = 112f;

        /// <summary>A season card's bars are full at this many degrees either way (a season this far from the usual is named for it: WeatherMath.NamedAnomaly is 5).</summary>
        private const float CardBarRange = 6f;

        private static float Seasons(Model m, float y, float w, float sight)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Seasons".Translate(), folds, "seasons", out bool open, Icons.Chronicle);
            if (!open) return y;
            if (m.years.Count == 0) return y + UiKit.Paragraph(0f, y, w, "CC_WPage_SeasonsNone".Translate(), UiKit.Faint) + 4f;
            int cols = w >= 700f ? 4 : w >= 360f ? 2 : 1;
            float cw = (w - (cols - 1) * UiKit.CardGap) / cols;
            foreach (var yr in m.years)
            {
                // The year, and its first snow.
                UiKit.LabelFit(new Rect(0f, y, 120f, 22f), yr.head, UiKit.Heading);
                if (!yr.snow.NullOrEmpty())
                    UiKit.Pill(Mathf.Min(UiKit.KeptWidth(yr.head, GameFont.Small) + 12f, 130f), y + 2f, yr.snow, yr.noSnow ? UiKit.Faint : UiKit.WxSnow, WeatherCharts.Snow, null,
                        Mathf.Max(60f, w - 140f));
                y += 26f;
                for (int i = 0; i < yr.seasons.Count; i++)
                {
                    int col = i % cols;
                    if (col == 0 && i > 0) y += SeasonCardH + UiKit.CardGap;
                    var r = new Rect(col * (cw + UiKit.CardGap), y, cw, SeasonCardH);
                    if (InSight(r.y, r.height, sight)) SeasonCard(yr.seasons[i], r);
                }
                y += SeasonCardH + 12f;
            }
            return y;
        }

        private static void SeasonCard(SeasonView s, Rect r)
        {
            UiKit.Card(r, s.now ? UiKit.Gold : (Color?)null, false, true);
            float x = r.x + UiKit.CardInset, w = r.width - 2f * UiKit.CardInset, y = r.y + 6f;
            UiKit.LabelFit(new Rect(x, y, w * 0.5f, 20f), s.head, UiKit.Heading);
            float px = x + Mathf.Min(UiKit.KeptWidth(s.head, GameFont.Small) + 8f, w * 0.5f);
            if (!s.name.NullOrEmpty()) px += UiKit.Pill(px, y + 1f, s.name, UiKit.Gold, null, null, Mathf.Max(30f, x + w - px)) + 4f;
            else if (!s.right.NullOrEmpty()) UiKit.Pill(px, y + 1f, s.right, UiKit.Faint, null, null, Mathf.Max(30f, x + w - px));
            y += 24f;
            // Its mean in the scale's colour, and its range.
            WeatherCharts.Box(new Rect(x, y + 3f, 12f, 12f), UiKit.TempColor(s.mean));
            UiKit.LabelFit(new Rect(x + 18f, y, w * 0.45f, 18f), s.meanText, UiKit.Ink, GameFont.Tiny);
            UiKit.LabelFit(new Rect(x + w * 0.45f, y, w * 0.55f, 18f), s.rangeText, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            y += 20f;
            // Against the usual here, and against the same season a year before.
            float labelW = Mathf.Min(110f, w * 0.42f), valueW = 44f, barW = Mathf.Max(20f, w - labelW - valueW - 8f);
            UiKit.LabelFit(new Rect(x, y, labelW, 16f), "CC_WPage_BarLabel".Translate(), UiKit.Faint, GameFont.Tiny);
            WeatherCharts.Diverging(new Rect(x + labelW, y + 4f, barW, 8f), s.vsUsual, CardBarRange);
            UiKit.LabelFit(new Rect(x + w - valueW, y, valueW, 16f), s.usualText, UiKit.Ink, GameFont.Tiny, TextAnchor.MiddleRight);
            y += 18f;
            UiKit.LabelFit(new Rect(x, y, labelW, 16f), "CC_WPage_Card_Before".Translate(), UiKit.Faint, GameFont.Tiny);
            if (s.hasBefore)
            {
                WeatherCharts.Diverging(new Rect(x + labelW, y + 4f, barW, 8f), s.vsBefore, CardBarRange);
                UiKit.LabelFit(new Rect(x + w - valueW, y, valueW, 16f), s.beforeText, UiKit.Ink, GameFont.Tiny, TextAnchor.MiddleRight);
            }
            else UiKit.LabelFit(new Rect(x + labelW, y, barW + valueW, 16f), "CC_WPage_Card_NoBefore".Translate(), UiKit.Dim, GameFont.Tiny);
            y += 22f;
            // What fell: days of rain and snow, hours of storm.
            float fx = x;
            void Fell(Texture2D icon, Color c, string text)
            {
                WeatherCharts.Glyph(new Rect(fx, y + 1f, 14f, 14f), icon, c);
                UiKit.LabelFit(new Rect(fx + 17f, y, 50f, 16f), text, UiKit.Ink, GameFont.Tiny);
                fx += 17f + UiKit.KeptWidth(text, GameFont.Tiny) + 12f;
            }
            Fell(WeatherCharts.Drop, UiKit.WxRain, s.wetText);
            Fell(WeatherCharts.Snow, UiKit.WxSnow, s.snowText);
            Fell(WeatherCharts.Storm, UiKit.WxStorm, s.stormText);
            TooltipHandler.TipRegion(r, s.tip);
        }

        // ---------------- Records ----------------

        private static float Records(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Records".Translate(), folds, "records", out bool open, Icons.TrendUp);
            if (!open) return y;
            if (m.tiles.Count == 0) y += UiKit.Paragraph(0f, y, w, "CC_WPage_Rec_None".Translate(), UiKit.Faint) + 3f;
            else
            {
                int cols = w >= 640f ? 4 : 2;
                float tw = (w - (cols - 1) * UiKit.CardGap) / cols;
                const float th = 76f;
                for (int i = 0; i < m.tiles.Count; i++)
                {
                    var t = m.tiles[i];
                    var r = new Rect((i % cols) * (tw + UiKit.CardGap), y + (i / cols) * (th + UiKit.CardGap), tw, th);
                    UiKit.Card(r, null, false, true);
                    WeatherCharts.Glyph(new Rect(r.x + 10f, r.y + 12f, 30f, 30f), t.icon, t.color);
                    UiKit.SizedLabel(r.x + 48f, r.y + 6f, r.width - 54f, t.value, 22, UiKit.Ink);
                    UiKit.LabelFit(new Rect(r.x + 48f, r.y + 36f, r.width - 54f, 16f), t.label, UiKit.Faint, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(r.x + 48f, r.y + 52f, r.width - 54f, 16f), t.when, UiKit.Dim, GameFont.Tiny);
                    TooltipHandler.TipRegion(r, t.tip);
                }
                y += ((m.tiles.Count + cols - 1) / cols) * (th + UiKit.CardGap);
            }
            if (!m.recordsNote.NullOrEmpty()) y += UiKit.Paragraph(0f, y + 2f, w, m.recordsNote, UiKit.Faint, GameFont.Tiny) + 4f;
            return y;
        }

        // ---------------- Disasters ----------------

        private static float Disasters(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Disasters".Translate(), folds, "disasters", out bool open, Icons.Warning);
            if (!open) return y;
            if (m.disasters.Count == 0) return y + UiKit.Paragraph(0f, y, w, m.disastersEmpty, UiKit.Faint) + 4f;
            // A line a year, on the same days as the year picture, a glyph where each came; the quadrums named above.
            float plotX = YearLabelW, cell = WeatherChartMath.CellFor(w - plotX, 16f);
            for (int q = 0; q < 4; q++)
                UiKit.LabelFit(new Rect(WeatherChartMath.ColumnX(q * WeatherMath.QuarterDays, plotX, cell), y, cell * WeatherMath.QuarterDays, 16f), m.quadLabels[q], UiKit.Faint,
                    GameFont.Tiny);
            y += 16f;
            foreach (var dy in m.disasterYears)
            {
                const float rowH = 24f;
                UiKit.LabelFit(new Rect(0f, y, YearLabelW - 6f, rowH), dy.label, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
                WeatherCharts.Box(new Rect(plotX, y + rowH / 2f, WeatherChartMath.StripWidth(cell), 1f), UiKit.WithAlpha(UiKit.Ink, 0.15f));
                for (int q = 1; q < 4; q++)
                    WeatherCharts.VLine(WeatherChartMath.ColumnX(q * WeatherMath.QuarterDays, plotX, cell) - cell * WeatherChartMath.QuadrumGapCells / 2f, y + 6f, rowH - 12f,
                        UiKit.WithAlpha(UiKit.Ink, 0.2f));
                foreach (var mark in dy.marks)
                {
                    float cx = WeatherChartMath.ColumnX(mark.doy, plotX, cell) + cell / 2f;
                    var gr = new Rect(cx - 9f, y + 3f, 18f, 18f);
                    WeatherCharts.Box(gr.ContractedBy(1f), UiKit.Panel);
                    WeatherCharts.Glyph(gr, WeatherCharts.DisasterGlyph(mark.kind), UiKit.Soon);
                    TooltipHandler.TipRegion(gr, mark.tip);
                }
                if (!dy.extra.NullOrEmpty()) UiKit.Pill(plotX + WeatherChartMath.StripWidth(cell) - UiKit.PillWidth(dy.extra) , y + 3f, dy.extra, UiKit.Faint, null, dy.extraTip);
                y += rowH + 2f;
            }
            y += 6f;
            // What each kind is and what the colony did after.
            foreach (var d in m.disasters)
            {
                float tw = w - 2f * UiKit.CardInset - 30f;
                Text.Font = GameFont.Tiny;
                float h = 26f + Text.CalcHeight(d.after, tw) + (d.parties.NullOrEmpty() ? 0f : Text.CalcHeight(d.parties, tw)) + 8f;
                Text.Font = GameFont.Small;
                var r = new Rect(0f, y, w, h);
                UiKit.Card(r, d.now ? UiKit.Danger : (Color?)null, false, false);
                float hx = UiKit.CardInset;
                WeatherCharts.Glyph(new Rect(hx, y + 5f, 20f, 20f), WeatherCharts.DisasterGlyph(d.kind), d.now ? UiKit.Danger : UiKit.Soon);
                UiKit.LabelFit(new Rect(hx + 28f, y + 3f, tw * 0.5f, 22f), d.head, UiKit.Heading);
                float px = hx + 28f + Mathf.Min(UiKit.KeptWidth(d.head, GameFont.Small) + 10f, tw * 0.5f);
                px += UiKit.Pill(px, y + 5f, d.total, UiKit.Faint) + 4f;
                if (d.now) UiKit.Pill(px, y + 5f, "CC_WPage_Dis_Now".Translate(), UiKit.Danger, Icons.Warning);
                float ly = y + 26f;
                ly += UiKit.Paragraph(hx + 28f, ly, tw, d.after, UiKit.Ink, GameFont.Tiny);
                if (!d.parties.NullOrEmpty()) UiKit.Paragraph(hx + 28f, ly, tw, d.parties, UiKit.Faint, GameFont.Tiny);
                y += h + 4f;
            }
            return y;
        }

        // ---------------- The climate over the years ----------------

        private const float SparkH = 64f;

        private static float Climate(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Sec_Climate".Translate(), folds, "climate", out bool open, Icons.LensLand);
            if (!open) return y;
            foreach (var line in m.climate)
            {
                if (line.NullOrEmpty()) continue;
                UiKit.DiscFill(new Rect(2f, y + 7f, 4f, 4f), UiKit.Dim);
                y += UiKit.Paragraph(12f, y, w - 12f, line, UiKit.Ink) + 3f;
            }
            if (m.bars.Count == 0) return y;
            y += 6f;
            // Three small charts side by side (one under another where narrow): winters and summers against the land's usual, the growing days.
            int cols = w >= 600f ? 3 : 1;
            float cw = (w - (cols - 1) * 12f) / cols;
            for (int k = 0; k < 3; k++)
            {
                var r = new Rect((k % cols) * (cw + 12f), y + (k / cols) * (SparkH + 40f), cw, SparkH + 34f);
                Spark(m, r, k);
            }
            y += ((3 + cols - 1) / cols) * (SparkH + 40f);
            return y;
        }

        private static readonly string[] sparkTitles = new string[3];

        /// <summary>One of the climate's small charts: a column a year, from the usual up or down (winters, summers), or up from nothing (growing days).</summary>
        private static void Spark(Model m, Rect r, int which)
        {
            sparkTitles[which] ??= ("CC_WPage_Spark_" + which).Translate();
            UiKit.LabelFit(new Rect(r.x, r.y, r.width, 16f), sparkTitles[which], UiKit.Heading, GameFont.Tiny);
            var plot = new Rect(r.x, r.y + 18f, r.width, SparkH);
            WeatherCharts.Box(plot, UiKit.WithAlpha(UiKit.Ink, 0.03f));
            int n = m.bars.Count;
            float step = plot.width / Mathf.Max(1, n), bw = Mathf.Clamp(step - 2f, 2f, 14f);
            float zero = which == 2 ? plot.yMax : plot.center.y;
            WeatherCharts.HLine(plot.x, zero, plot.width, UiKit.WithAlpha(UiKit.Ink, 0.4f));
            for (int i = 0; i < n; i++)
            {
                var b = m.bars[i];
                float cx = plot.x + step * (i + 0.5f);
                if (which == 2)
                {
                    float h = b.grow * plot.height;
                    WeatherCharts.Box(new Rect(cx - bw / 2f, plot.yMax - h, bw, h), UiKit.WxGrow);
                }
                else
                {
                    float v = which == 0 ? b.winter : b.summer;
                    float h = WeatherChartMath.Diverge(v, m.barRange) * plot.height / 2f;
                    if (Mathf.Abs(h) < 1f) h = v >= 0f ? 1f : -1f;
                    WeatherCharts.Box(h > 0f ? new Rect(cx - bw / 2f, zero - h, bw, h) : new Rect(cx - bw / 2f, zero, bw, -h), h > 0f ? UiKit.TempScale[5] : UiKit.TempScale[1]);
                }
                var hit = new Rect(plot.x + step * i, plot.y, step, plot.height);
                if (Mouse.IsOver(hit))
                {
                    WeatherCharts.Box(hit, UiKit.WithAlpha(UiKit.Ink, 0.06f));
                    TooltipHandler.TipRegion(hit, b.tip);
                }
            }
            if (which < 2)
            {
                UiKit.LabelFit(new Rect(r.x, plot.y - 1f, r.width - 2f, 13f), m.barTop, UiKit.Dim, GameFont.Tiny, TextAnchor.UpperRight);
                UiKit.LabelFit(new Rect(r.x, plot.yMax - 12f, r.width - 2f, 13f), m.barBottom, UiKit.Dim, GameFont.Tiny, TextAnchor.LowerRight);
            }
            UiKit.LabelFit(new Rect(plot.x, plot.yMax + 1f, 60f, 14f), m.barFirst, UiKit.Faint, GameFont.Tiny);
            if (n > 1) UiKit.LabelFit(new Rect(plot.xMax - 60f, plot.yMax + 1f, 60f, 14f), m.barLast, UiKit.Faint, GameFont.Tiny, TextAnchor.UpperRight);
        }

        // ---------------- Day by day ----------------

        private static float Days(Model m, float y, float w)
        {
            y += UiKit.FoldTitle(0f, y, w, "CC_WPage_Days".Translate(), folds, "days", out bool open, Icons.Chronicle);
            if (!open || m.days.Count == 0) return y;
            float cDate = 0f, cWord = w * 0.18f, cDetails = w * 0.36f, cLow = w * 0.80f, cHigh = w * 0.90f;
            UiKit.LabelFit(new Rect(cDate + 6f, y, cWord - cDate - 8f, 20f), "CC_WPage_Col_Day".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cWord, y, cDetails - cWord - 6f, 20f), "CC_WPage_Col_Weather".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cDetails, y, cLow - cDetails - 6f, 20f), "CC_WPage_Col_Hours".Translate(), UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(cLow, y, cHigh - cLow - 4f, 20f), "CC_WPage_Col_Low".Translate(), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(cHigh, y, w - cHigh - 4f, 20f), "CC_WPage_Col_High".Translate(), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            y += 20f;
            for (int i = m.days.Count - 1, row = 0; i >= 0; i--, row++)
            {
                var d = m.days[i];
                var r = new Rect(0f, y, w, 22f);
                // Only rows in sight are drawn.
                if (y + 22f >= scroll.y && y <= scroll.y + 2000f)
                {
                    UiKit.Zebra(r, row);
                    WeatherCharts.Glyph(new Rect(cWord, y + 3f, 16f, 16f), WeatherCharts.DayGlyph(d.word), WeatherCharts.DayColor(d.word));
                    UiKit.LabelFit(new Rect(cDate + 6f, y, cWord - cDate - 8f, 22f), d.date, d.today ? UiKit.Heading : UiKit.Ink, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cWord + 22f, y, cDetails - cWord - 28f, 22f), d.weather, UiKit.Ink, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cDetails, y, cLow - cDetails - 6f, 22f), d.details, UiKit.Faint, GameFont.Tiny);
                    UiKit.LabelFit(new Rect(cLow, y, cHigh - cLow - 4f, 22f), d.lowText, UiKit.Ink, GameFont.Tiny, TextAnchor.MiddleRight);
                    UiKit.LabelFit(new Rect(cHigh, y, w - cHigh - 4f, 22f), d.highText, UiKit.Ink, GameFont.Tiny, TextAnchor.MiddleRight);
                    TooltipHandler.TipRegion(r, d.tip);
                }
                y += 22f;
            }
            return y;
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

        /// <summary>A difference with its sign, as the player's unit shows it rounded: "+2 °C", "-1 °C", "0 °C" (never "-0").</summary>
        private static string Signed(float t)
        {
            float shown = Mathf.Round(GenTemperature.CelsiusToOffset(t, Prefs.TemperatureMode));
            return (shown > 0f ? "+" : shown < 0f ? "-" : "") + (shown == 0f ? 0f : Mathf.Abs(t)).ToStringTemperatureOffset("F0");
        }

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
            m.shownKey = Homes.KeyOf(map);
            var homes = Homes.All.Where(WeatherBook.HasWeather).ToList();
            if (homes.Count > 1)
            {
                var inView = HomeMap();
                foreach (var h in homes)
                {
                    string name = Homes.Name(h);
                    m.homes.Add((Homes.KeyOf(h), h == inView ? "CC_WPage_HomeInView".Translate(name).Resolve() : name, "CC_WPage_HomeTip".Translate(name).Resolve()));
                }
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
            for (int t = 0; t < 12; t++) m.usualTwelfths[t] = SeasonUtil.TwelfthTemp(map, (Twelfth)t);
            Swing(map, out m.swingLo, out m.swingHi);
            var crop = Crop(map, out bool fields);
            People(map, out float safeLo, out float safeHi, out int tooCold, out int tooHot, outside);

            NowPart(m, map, book, d, outside, crop, fields, tooCold, tooHot);
            MonthPart(m, d, crop, safeLo, safeHi);
            YearPart(m, map, book, d, year);
            SeasonPart(m, d);
            RecordPart(m, d);
            DisasterPart(m, book, d, year);
            ClimatePart(m, d);
            return m;
        }

        /// <summary>A usual day's swing around the season's mean here (the game's own sun cycle over today's hours): its lowest and highest offset.</summary>
        private static void Swing(Map map, out float lo, out float hi)
        {
            lo = 0f;
            hi = 0f;
            int start = Find.TickManager.TicksAbs - (int)(GenLocalDate.HourFloat(map) * GenDate.TicksPerHour);
            for (int h = 0; h < 24; h++)
            {
                float o = GenTemperature.OffsetFromSunCycle(start + h * GenDate.TicksPerHour, map.Tile);
                lo = Mathf.Min(lo, o);
                hi = Mathf.Max(hi, o);
            }
        }

        /// <summary>The crop the colony grows most in the open here (the game's potato when it has no fields under the sky).</summary>
        private static ThingDef Crop(Map map, out bool fields)
        {
            fields = false;
            var counts = new Dictionary<ThingDef, int>();
            foreach (var z in map.zoneManager?.AllZones ?? new List<Zone>())
            {
                if (!(z is Zone_Growing g) || g.Cells.Count == 0 || g.Cells[0].Roofed(map)) continue;
                var def = g.GetPlantDefToGrow();
                if (def?.plant == null || def.plant.IsTree) continue;
                fields = true;
                counts.TryGetValue(def, out int n);
                counts[def] = n + g.Cells.Count;
            }
            return counts.Count > 0 ? counts.OrderByDescending(kv => kv.Value).First().Key : ThingDefOf.Plant_Potato;
        }

        /// <summary>
        /// The colonists here and the temperatures they are safe in outdoors, dressed as they are (the game's own range): the
        /// least warmly dressed's lowest and the least lightly dressed's highest, and how many would be out of theirs now.
        /// </summary>
        private static void People(Map map, out float lo, out float hi, out int tooCold, out int tooHot, float now)
        {
            lo = float.NaN;
            hi = float.NaN;
            tooCold = tooHot = 0;
            foreach (var p in map.mapPawns.FreeColonistsSpawned)
            {
                if (p == null || p.Dead) continue;
                var r = p.SafeTemperatureRange();
                lo = float.IsNaN(lo) ? r.min : Mathf.Max(lo, r.min);
                hi = float.IsNaN(hi) ? r.max : Mathf.Min(hi, r.max);
                if (now < r.min) tooCold++;
                if (now > r.max) tooHot++;
            }
        }

        private static void NowPart(Model m, Map map, WeatherBook book, WeatherPageModel d, float outside, ThingDef crop, bool fields, int tooCold, int tooHot)
        {
            var wm = map.weatherManager;
            float glowNow = GenCelestial.CurCelestialSunGlow(map);
            var kind = WeatherDynamics.KindOf(wm?.curWeather);
            bool night = glowNow < WeatherChartMath.NightBelow;
            m.glyph = WeatherCharts.KindGlyph(kind, night);
            m.glyphColor = WeatherCharts.KindColor(kind, night);
            m.tempText = T(outside);
            m.now = outside;
            if (wm?.curWeather != null)
            {
                float held = WeatherPageMath.HeldHours(wm.curWeatherAge, GenDate.TicksPerHour);
                string label = wm.curWeather.LabelCap.ToString();
                // How long it has held so far, as a person says it: "for the last hour", "for the last 5 hours", "for the last day".
                m.weatherLine = held <= 0f ? "CC_WPage_NowBegun".Translate(label).Resolve()
                    : held <= 1f ? "CC_WPage_NowHeldHour".Translate(label).Resolve()
                    : held == 24f ? "CC_WPage_NowHeldDay".Translate(label).Resolve()
                    : "CC_WPage_NowHeld".Translate(label, UiKit.Duration(Mathf.RoundToInt(held * GenDate.TicksPerHour))).Resolve();
            }
            float usual = d.today?.expected ?? SeasonUtil.TwelfthTemp(map, GenLocalDate.Twelfth(map));
            float delta = outside - (usual + OffsetNow(map));
            string word = WeatherPageMath.UsualWord(delta);
            m.deltaText = ("CC_WPage_Delta_" + word).Translate(Off(delta)).Resolve();
            m.deltaColor = word == "warmer" ? UiKit.TempScale[5] : word == "colder" ? UiKit.TempScale[1] : UiKit.Faint;
            m.deltaIcon = word == "warmer" ? Icons.TrendUp : word == "colder" ? Icons.TrendDown : WeatherCharts.Thermo;
            int quadrum = Mathf.Clamp(GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays, 0, 3);
            var season = GenLocalDate.Season(map);
            string seasonName = (int)season >= 1 && (int)season <= 4 ? season.Label() : ((Quadrum)quadrum).Label();
            m.deltaTip = "CC_WPage_NowTemp".Translate(T(outside), T(usual + OffsetNow(map))).Resolve() + "\n\n" + "CC_WPage_NowSeason".Translate(seasonName, T(usual)).Resolve();
            if (d.wetRun >= 2) m.runs.Add("CC_WPage_NowWetRun".Translate(d.wetRun).Resolve());
            if (d.dryRun >= 2) m.runs.Add("CC_WPage_NowDryRun".Translate(d.dryRun).Resolve());
            if (d.snowRun >= 2) m.runs.Add("CC_WPage_NowSnowRun".Translate(d.snowRun).Resolve());

            // Today against a usual day.
            m.usualLo = usual + m.swingLo;
            m.usualHi = usual + m.swingHi;
            m.hasToday = d.today != null && d.today.hours >= 1;
            m.todayLo = m.hasToday ? d.today.min : outside;
            m.todayHi = m.hasToday ? d.today.max : outside;
            WeatherChartMath.Range(Mathf.Min(Mathf.Min(m.todayLo, m.usualLo), outside), Mathf.Max(Mathf.Max(m.todayHi, m.usualHi), outside), 5f, 20f, out m.gaugeLo, out m.gaugeHi);
            m.todayValue = m.hasToday ? "CC_WPage_G_TodayValue".Translate(T(m.todayLo), T(m.todayHi)).Resolve() : "CC_WPage_G_TodayNone".Translate().Resolve();
            m.todayTip = (m.hasToday ? "CC_WPage_G_TodayTip".Translate(T(m.todayLo), T(m.todayHi), T(outside)).Resolve() + " " : "")
                         + "CC_WPage_G_UsualTip".Translate(T(m.usualLo), T(m.usualHi)).Resolve();

            // The day's light, every half hour from midnight.
            int start = Find.TickManager.TicksAbs - (int)(GenLocalDate.HourFloat(map) * GenDate.TicksPerHour);
            for (int i = 0; i < WeatherChartMath.LightSamples; i++)
                m.glow[i] = GenCelestial.CelestialSunGlow(map, start + i * GenDate.TicksPerHour / 2);
            m.nowHour = GenLocalDate.HourFloat(map);
            var light = WeatherChartMath.LightOf(m.glow);
            if (light.rise < 0)
            {
                m.lightValue = "CC_WPage_G_LightNone".Translate().Resolve();
                m.lightTip = "CC_WPage_G_LightTipNone".Translate().Resolve();
            }
            else if (light.allDay)
            {
                m.lightValue = "CC_WPage_G_LightAll".Translate().Resolve();
                m.lightTip = "CC_WPage_G_LightTipAll".Translate().Resolve();
            }
            else
            {
                m.lightValue = "CC_WPage_G_LightValue".Translate(Mathf.RoundToInt(light.hours)).Resolve();
                m.lightTip = "CC_WPage_G_LightTip".Translate(Mathf.RoundToInt(WeatherChartMath.HourOf(light.rise)), Mathf.RoundToInt(WeatherChartMath.HourOf(light.set + 1)),
                    Mathf.RoundToInt(light.hours)).Resolve();
            }

            // The wind, and the snow lying.
            m.wind = map.windManager?.WindSpeed ?? 0f;
            m.windValue = ("CC_WPage_Wind_" + WeatherChartMath.WindWord(m.wind)).Translate().Resolve();
            m.windTip = "CC_WPage_G_WindTip".Translate(m.wind.ToString("0.00"), WeatherChartMath.TurbineFull.ToString("0.0")).Resolve();
            SnowLying(map, out m.snowShare, out var cat);
            m.snowValue = m.snowShare <= 0.01f ? "CC_WPage_Snow_None".Translate().Resolve()
                : "CC_WPage_G_SnowValue".Translate(("CC_WPage_Snow_" + cat).Translate().Resolve(), m.snowShare.ToStringPercent()).Resolve();
            m.snowTip = "CC_WPage_G_SnowTip".Translate(m.snowShare.ToStringPercent()).Resolve();

            // What the weather means now.
            var e = new WeatherEffectsInput
            {
                temp = outside, fields = fields, rainRate = wm?.RainRate ?? 0f, snowRate = wm?.SnowRate ?? 0f, skyGlow = map.skyManager?.CurSkyGlow ?? 0f, wind = m.wind,
                tooCold = tooCold, tooHot = tooHot, accuracy = wm?.curWeather?.accuracyMultiplier ?? 1f, moveFactor = wm?.curWeather?.moveSpeedMultiplier ?? 1f,
                snowWalkTicks = m.snowShare >= 0.5f ? WeatherBuildupUtility.MovementTicksAddOn(cat) : 0
            };
            if (crop?.plant != null)
            {
                e.cropMin = crop.plant.minGrowthTemperature;
                e.cropMinOptimal = crop.plant.minOptimalGrowthTemperature;
                e.cropMaxOptimal = crop.plant.maxOptimalGrowthTemperature;
                e.cropMax = crop.plant.maxGrowthTemperature;
                e.cropFactor = PlantUtility.GrowthRateFactorFor_Temperature(crop, outside);
            }
            var thought = wm?.curWeather?.weatherThought;
            string thoughtLabel = thought?.stages?.FirstOrDefault()?.label ?? thought?.label;
            if (thought != null && !thoughtLabel.NullOrEmpty())
            {
                e.mood = true;
                e.moodOffset = thought.stages?.FirstOrDefault()?.baseMoodEffect ?? 0f;
            }
            // The colony's own panels and turbines (any mod's alike), kept for the chips' pictures.
            ThingDef solarDef = null, windDef = null;
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (!e.solar && b.TryGetComp<CompPowerPlantSolar>() != null)
                {
                    e.solar = true;
                    solarDef = b.def;
                }
                if (!e.turbines && b.TryGetComp<CompPowerPlantWind>() != null)
                {
                    e.turbines = true;
                    windDef = b.def;
                }
                if (e.solar && e.turbines) break;
            }
            var on = map.gameConditionManager?.ActiveConditions;
            if (on != null)
                foreach (var c in on)
                    if (c?.def != null && Array.IndexOf(Conditions, c.def.defName) >= 0 && !e.conditions.Contains(c.def.defName))
                        e.conditions.Add(c.def.defName);
            foreach (var x in d.disasters.Where(x => x.now)) e.disasters.Add(x.kind);
            foreach (var fx in WeatherChartMath.Effects(e))
            {
                m.chips.Add(Chip(fx, map, crop, outside, thoughtLabel, e));
                m.chipPictures.Add(PictureOf(fx, crop, solarDef, windDef));
            }

            // What people here said: the weather coming, and the season when it began (each a person's word, maybe wrong).
            string forecast = WeatherDynamics.ForecastLine(book);
            if (forecast != null)
            {
                var said = SaidKind(book.dyn.said);
                m.said.Add((WeatherCharts.KindGlyph(said, false), WeatherCharts.KindColor(said, false), forecast));
            }
            try
            {
                string seasonSaid = LandClimate.SaidLine(map, book);
                if (seasonSaid != null) m.said.Add((Icons.Chronicle, UiKit.Faint, seasonSaid));
                string rare = LandClimate.RareLine(map, book);
                if (rare != null) m.said.Add((Icons.Warning, UiKit.Soon, rare));
            }
            catch (Exception ex)
            {
                CouncilLog.ErrorOnce("weather page: the land's climate", ex);
            }
        }

        /// <summary>The sun cycle's offset now (the usual for this hour, not the day's mean).</summary>
        private static float OffsetNow(Map map) => GenTemperature.OffsetFromSunCycle(Find.TickManager.TicksAbs, map.Tile);

        /// <summary>What a weather reader said, as a kind for its glyph ("Rain", "Storm"... as WeatherDynamics.Group names them).</summary>
        private static WeatherKind SaidKind(string said)
        {
            switch (said)
            {
                case "Rain": return WeatherKind.Rain;
                case "Storm": return WeatherKind.Storm;
                case "Snow": return WeatherKind.Snow;
                case "Fog": return WeatherKind.Fog;
                case "Cloud": return WeatherKind.Cloudy;
                case "Wind": return WeatherKind.Windy;
                case "Dust": return WeatherKind.Dust;
                default: return WeatherKind.Clear;
            }
        }

        /// <summary>Snow on the open ground (every tenth cell each way, no roof, no water): the share under any, and the game's word for its depth where it lies.</summary>
        private static void SnowLying(Map map, out float share, out WeatherBuildupCategory cat)
        {
            share = 0f;
            cat = WeatherBuildupCategory.None;
            var grid = map.snowGrid;
            if (grid == null) return;
            int open = 0, covered = 0;
            float depth = 0f;
            var size = map.Size;
            for (int x = 5; x < size.x; x += 10)
                for (int z = 5; z < size.z; z += 10)
                {
                    var c = new IntVec3(x, 0, z);
                    if (c.Roofed(map) || c.GetTerrain(map)?.IsWater == true) continue;
                    open++;
                    float dep = grid.GetDepth(c);
                    if (dep < 0.03f) continue;
                    covered++;
                    depth += dep;
                }
            if (open == 0 || covered == 0) return;
            share = covered / (float)open;
            cat = WeatherBuildupUtility.GetBuildupCategory(depth / covered);
        }

        /// <summary>
        /// The game's own picture for a chip that names something of the colony's (UI/UiKitRegion.cs): the crop for the crops'
        /// chips, the colony's own solar panel and wind turbine for theirs; none for the rest, which keep the page's glyphs.
        /// </summary>
        private static UiKitRegion.Picture PictureOf(WeatherEffect fx, ThingDef crop, ThingDef solarDef, ThingDef windDef)
        {
            switch (fx.kind)
            {
                case WeatherEffectKind.CropsGrow:
                case WeatherEffectKind.CropsSlow:
                case WeatherEffectKind.CropsCold:
                case WeatherEffectKind.CropsHot:
                    return UiKitRegion.Of(crop);
                case WeatherEffectKind.Solar:
                    return UiKitRegion.Of(solarDef);
                case WeatherEffectKind.Wind:
                    return UiKitRegion.Of(windDef);
                default:
                    return UiKitRegion.None;
            }
        }

        private static UiKit.PillSpec Chip(WeatherEffect fx, Map map, ThingDef crop, float outside, string thoughtLabel, WeatherEffectsInput e)
        {
            string key = WeatherChartMath.KeyOf(fx);
            Color c = fx.level == WeatherEffectLevel.Danger ? UiKit.Danger : fx.level == WeatherEffectLevel.Soon ? UiKit.Soon : fx.level == WeatherEffectLevel.Good ? UiKit.Warm : UiKit.Cool;
            string cropName = crop?.label == null ? "" : Find.ActiveLanguageWorker.Pluralize(crop.label, 2);
            switch (fx.kind)
            {
                case WeatherEffectKind.Condition:
                    var def = DefDatabase<GameConditionDef>.GetNamedSilentFail(fx.what);
                    return new UiKit.PillSpec(def?.LabelCap.ToString() ?? fx.what, c, fx.what == "HeatWave" ? WeatherCharts.Heat : fx.what == "ColdSnap" ? WeatherCharts.Cold : Icons.Warning,
                        ("CC_WPage_FxTip_" + fx.what).Translate().Resolve());
                case WeatherEffectKind.Disaster:
                    return new UiKit.PillSpec(("CC_WPage_Fx_Disaster_" + fx.what).Translate().Resolve(), c, WeatherCharts.DisasterGlyph(fx.what),
                        ("CC_WPage_On_" + fx.what).Translate().Resolve());
                case WeatherEffectKind.TooCold:
                case WeatherEffectKind.TooHot:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate((int)fx.value).Resolve(), c, fx.kind == WeatherEffectKind.TooCold ? WeatherCharts.Cold : WeatherCharts.Hot,
                        ("CC_WPage_FxTip_" + key).Translate((int)fx.value, T(outside)).Resolve());
                case WeatherEffectKind.Frost:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Frost,
                        "CC_WPage_FxTip_Frost".Translate(T(e.cropMin + WeatherChartMath.FrostFrom), T(e.cropMin + WeatherChartMath.FrostAll)).Resolve());
                case WeatherEffectKind.CropsGrow:
                case WeatherEffectKind.CropsSlow:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Sprout,
                        ("CC_WPage_FxTip_" + key).Translate(cropName, fx.value.ToStringPercent(), T(e.cropMinOptimal), T(e.cropMaxOptimal)).Resolve());
                case WeatherEffectKind.CropsCold:
                case WeatherEffectKind.CropsHot:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Sprout,
                        ("CC_WPage_FxTip_" + key).Translate(cropName, T(fx.kind == WeatherEffectKind.CropsCold ? e.cropMin : e.cropMax)).Resolve());
                case WeatherEffectKind.Mood:
                    return new UiKit.PillSpec("CC_WPage_Fx_Mood".Translate(thoughtLabel.CapitalizeFirst()).Resolve(), c, WeatherCharts.Drop,
                        "CC_WPage_FxTip_Mood".Translate(thoughtLabel, (fx.value > 0f ? "+" : "") + fx.value.ToString("0")).Resolve());
                case WeatherEffectKind.SlowWalk:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Steps,
                        ("CC_WPage_FxTip_" + key).Translate(e.moveFactor.ToStringPercent()).Resolve());
                case WeatherEffectKind.Aim:
                    return new UiKit.PillSpec("CC_WPage_Fx_Aim".Translate().Resolve(), c, WeatherCharts.Aim, "CC_WPage_FxTip_Aim".Translate(fx.value.ToStringPercent()).Resolve());
                case WeatherEffectKind.FiresOut:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.FireOut, ("CC_WPage_FxTip_" + key).Translate().Resolve());
                case WeatherEffectKind.Solar:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Solar, "CC_WPage_FxTip_Solar".Translate(fx.value.ToStringPercent()).Resolve());
                default:
                    return new UiKit.PillSpec(("CC_WPage_Fx_" + key).Translate().Resolve(), c, WeatherCharts.Turbine,
                        "CC_WPage_FxTip_Wind".Translate(fx.value.ToStringPercent(), WeatherChartMath.TurbineFull.ToString("0.0")).Resolve());
            }
        }

        private static void MonthPart(Model m, WeatherPageModel d, ThingDef crop, float safeLo, float safeHi)
        {
            if (d.month.Count == 0) return;
            float lo = Mathf.Min(d.month.Min(x => x.min), d.month.Min(x => x.expected + m.swingLo));
            float hi = Mathf.Max(d.month.Max(x => x.max), d.month.Max(x => x.expected + m.swingHi));
            WeatherChartMath.Range(lo, hi, 5f, 15f, out m.lo, out m.hi);
            float coldest = 999f, warmest = -999f;
            for (int i = 0; i < d.month.Count; i++)
            {
                var x = d.month[i];
                bool today = d.today != null && x.day == d.today.day;
                string word = WeatherPageMath.DayWord(x);
                WeatherChartMath.Stack(x, out int storm, out int rain, out int snow, out int fog);
                var day = new DayView
                {
                    low = x.min, high = x.max, usual = x.expected, word = word, today = today, storm = storm, rain = rain, snow = snow, fog = fog, hours = x.hours,
                    date = today ? "CC_WPage_Today".Translate().Resolve() : ShortDate(x.day),
                    weather = ("CC_WPage_Day_" + word).Translate().Resolve(), details = Hours(x), lowText = T(x.min), highText = T(x.max)
                };
                day.tip = "CC_WPage_DayTip".Translate(today ? day.date : DateOf(x.day), day.weather, day.lowText, day.highText, T(x.expected)).Resolve()
                          + (day.details.NullOrEmpty() ? "" : "\n" + day.details.CapitalizeFirst());
                m.days.Add(day);
                if (x.min < coldest)
                {
                    coldest = x.min;
                    m.coldIndex = i;
                }
                if (x.max > warmest)
                {
                    warmest = x.max;
                    m.warmIndex = i;
                }
            }
            m.monthFirst = "CC_WPage_MonthSince".Translate(ShortDate(d.month[0].day)).Resolve();
            if (d.finished > 0)
            {
                m.countsTip = "CC_WPage_MonthCounts".Translate(d.finished, d.wet, d.snow, d.storm, d.fog, d.dry).Resolve();
                if (d.frozen > 0) m.countsTip += " " + "CC_WPage_MonthFrozen".Translate(d.frozen).Resolve();
                void Count(int n, string what, Texture2D icon, Color c)
                {
                    m.counts.Add(new UiKit.PillSpec(("CC_WPage_Cnt_" + what).Translate(n).Resolve(), c, icon, m.countsTip));
                }
                Count(d.wet, "rain", WeatherCharts.Drop, UiKit.WxRain);
                Count(d.snow, "snow", WeatherCharts.Snow, UiKit.WxSnow);
                Count(d.storm, "storm", WeatherCharts.Storm, UiKit.WxStorm);
                Count(d.fog, "fog", WeatherCharts.Fog, UiKit.WxFog);
                Count(d.dry, "dry", WeatherCharts.Sun, UiKit.WxSun);
                if (d.frozen > 0) Count(d.frozen, "frozen", WeatherCharts.Cold, UiKit.TempScale[1]);
            }
            if (d.coldDay != null && d.warmDay != null)
                m.extremesTip = "CC_WPage_MonthExtremes".Translate(T(d.coldDay.min), ShortDate(d.coldDay.day), T(d.warmDay.max), ShortDate(d.warmDay.day)).Resolve();
            if (m.coldIndex >= 0 && m.extremesTip != null) m.days[m.coldIndex].tip += "\n\n" + m.extremesTip;
            if (m.warmIndex >= 0 && m.warmIndex != m.coldIndex && m.extremesTip != null) m.days[m.warmIndex].tip += "\n\n" + m.extremesTip;

            // Where it is too cold or too hot for people out in it dressed as they are, and where frost kills crops.
            if (!float.IsNaN(safeLo))
                m.zones.Add(new ChartZone { lo = -999f, hi = safeLo, danger = true, label = "CC_WPage_Zone_PeopleCold".Translate().Resolve(), tip = "CC_WPage_ZoneTip_PeopleCold".Translate(T(safeLo)).Resolve() });
            if (!float.IsNaN(safeHi))
                m.zones.Add(new ChartZone { lo = safeHi, hi = 999f, danger = true, labelTop = true, label = "CC_WPage_Zone_PeopleHot".Translate().Resolve(), tip = "CC_WPage_ZoneTip_PeopleHot".Translate(T(safeHi)).Resolve() });
            float frost = (crop?.plant?.minGrowthTemperature ?? 0f) + WeatherChartMath.FrostFrom;
            m.zones.Add(new ChartZone { lo = -999f, hi = frost, danger = false, labelTop = true, label = "CC_WPage_Zone_Crops".Translate().Resolve(), tip = "CC_WPage_ZoneTip_Crops".Translate(T(frost)).Resolve() });

            // The wet and dry spells, by the days they span on the chart.
            foreach (var s in d.spells)
            {
                int from = d.month.FindIndex(x => x.day == s.from), to = d.month.FindIndex(x => x.day == s.to);
                if (from < 0 || to < from) continue;
                if (s.going && d.today != null && m.days.Count > 0 && m.days[m.days.Count - 1].today) to = m.days.Count - 1;
                string key = (s.wet ? "CC_WPage_SpellWet" : "CC_WPage_SpellDry") + (s.going ? "Going" : "");
                m.spells.Add((from, to, s.wet, key.Translate(s.days, ShortDate(s.from), ShortDate(s.to)).Resolve()));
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

        private static void YearPart(Model m, Map map, WeatherBook book, WeatherPageModel d, int year)
        {
            float lat = Find.WorldGrid.LongLatOf(map.Tile).y;
            for (int q = 0; q < 4; q++)
            {
                var season = GenDate.Season((long)q * GenDate.TicksPerQuadrum + GenDate.TicksPerQuadrum / 2, new Vector2(0f, lat));
                string quad = ((Quadrum)q).Label();
                m.quadLabels[q] = (int)season >= 1 && (int)season <= 4 ? "CC_WPage_QuadSeason".Translate(quad, season.Label()).Resolve() : quad;
            }
            m.todayDoy = GenLocalDate.DayOfYear(map);
            m.yearKept = "CC_WPage_YearKept".Translate(WeatherChartMath.StripYears).Resolve();
            var strips = book.YearStrips.ToList();
            if (WeatherChartMath.StripFor(strips, year, false) == null && d.today != null) strips.Add(new WeatherYearStrip { year = year });
            foreach (var s in strips.OrderByDescending(s => s.year))
            {
                var row = new HeatRow { year = s.year, label = s.year.ToString(), current = s.year == year, strip = s };
                for (int i = 0; i < WeatherMath.YearDays; i++)
                {
                    bool seen = s.Seen(i);
                    float lo = s.lo[i], hi = s.hi[i];
                    string word = seen ? WeatherChartMath.WordOf(s.word[i]) : null;
                    // Today so far, from the record's day going on.
                    if (row.current && i == m.todayDoy && d.today != null && d.today.Counted)
                    {
                        seen = true;
                        lo = d.today.min;
                        hi = d.today.max;
                        word = WeatherPageMath.DayWord(d.today);
                    }
                    row.seen[i] = seen;
                    if (!seen) continue;
                    row.lo[i] = lo;
                    row.hi[i] = hi;
                    row.word[i] = word;
                    float mean = (lo + hi) / 2f;
                    row.temp[i] = UiKit.TempColor(mean);
                    row.fell[i] = WeatherCharts.DayColor(word);
                    row.grow[i] = mean >= WeatherMath.ColdBelow;
                }
                m.heat.Add(row);
            }

            // The land's usual year, and the record's own every five days.
            float lo2 = m.usualTwelfths.Min() + m.swingLo, hi2 = m.usualTwelfths.Max() + m.swingHi;
            for (int t = 0; t < 12; t++)
            {
                var lines = new List<string>
                {
                    "CC_WPage_Clim_Tip".Translate(("CC_WPage_Twelfth_" + t % 3).Translate(((Quadrum)(t / 3)).Label()).Resolve(), T(m.usualTwelfths[t])).Resolve()
                };
                foreach (var s in strips.OrderByDescending(s => s.year))
                {
                    float mean = WeatherChartMath.TwelfthMean(s, t);
                    if (s.year == year && t == m.todayDoy / 5 && d.today != null && float.IsNaN(mean)) continue;
                    if (float.IsNaN(mean)) continue;
                    m.points.Add((t, mean, s.year == year, s.year));
                    lo2 = Mathf.Min(lo2, mean);
                    hi2 = Mathf.Max(hi2, mean);
                    lines.Add("CC_WPage_Clim_TipYear".Translate(s.year, T(mean)).Resolve());
                }
                m.twelfthTips[t] = string.Join("\n", lines);
            }
            WeatherChartMath.Range(lo2, hi2, 5f, 15f, out m.climLo, out m.climHi);
            var quads = new float[4];
            for (int i = 0; i < 4; i++) quads[i] = (m.usualTwelfths[i * 3] + m.usualTwelfths[i * 3 + 1] + m.usualTwelfths[i * 3 + 2]) / 3f;
            string biome = map.Biome?.label;
            if (!biome.NullOrEmpty())
                m.landLine = "CC_WPage_NowLand".Translate(biome, Mathf.RoundToInt(map.TileInfo?.rainfall ?? 0f).ToString("#,0"), T(quads.Min()), T(quads.Max())).Resolve();
        }

        private static void SeasonPart(Model m, WeatherPageModel d)
        {
            foreach (var yr in d.years)
            {
                var y = new YearView { head = "CC_WPage_Year".Translate(yr.year).Resolve() };
                if (yr.firstSnow >= 0) y.snow = "CC_WPage_YearSnow".Translate(ShortDate(yr.year * WeatherMath.YearDays + yr.firstSnow)).Resolve();
                else if (yr.noSnow)
                {
                    y.snow = "CC_WPage_YearNoSnow".Translate().Resolve();
                    y.noSnow = true;
                }
                foreach (var row in yr.seasons.OrderBy(s => s.q.quadrum))
                {
                    var q = row.q;
                    var s = new SeasonView
                    {
                        now = row.now, vsUsual = row.vsUsual, quadrum = q.quadrum, mean = q.Mean, wet = q.wetDays, snow = q.snowDays, storm = q.stormHours,
                        head = SeasonName(q).CapitalizeFirst(), name = row.name != null ? WeatherBook.NameText(q).CapitalizeFirst() : null,
                        right = row.now ? "CC_WPage_SeasonSoFar".Translate(q.days).Resolve() : "CC_WPage_SeasonSeen".Translate(q.days).Resolve(),
                        meanText = "CC_WPage_Card_Mean".Translate(T(q.Mean)).Resolve(), rangeText = "CC_WPage_Card_Range".Translate(T(q.coldest), T(q.hottest)).Resolve(),
                        usualText = Signed(row.vsUsual), hasBefore = row.before != null && row.before.days > 0, wetText = q.wetDays.ToString(), snowText = q.snowDays.ToString(),
                        stormText = "CC_WPage_Card_StormHours".Translate(q.stormHours).Resolve()
                    };
                    if (s.hasBefore)
                    {
                        s.vsBefore = row.meanVsBefore;
                        s.beforeText = Signed(row.meanVsBefore);
                    }
                    // The words for what the bars and the counts can't say, in the card's tooltip.
                    string word = WeatherPageMath.UsualWord(row.vsUsual);
                    var tip = new List<string>
                    {
                        ("CC_WPage_SeasonMean_" + word).Translate(T(q.Mean), Off(row.vsUsual)).Resolve() + " " + "CC_WPage_SeasonRange".Translate(T(q.coldest), T(q.hottest)).Resolve(),
                        q.stormHours > 0 ? "CC_WPage_SeasonFell".Translate(q.wetDays, q.snowDays, q.stormHours).Resolve() : "CC_WPage_SeasonFellCalm".Translate(q.wetDays, q.snowDays).Resolve()
                    };
                    if (!s.hasBefore) tip.Add("CC_WPage_Vs_None".Translate().Resolve());
                    else if (row.now) tip.Add(("CC_WPage_VsSoFar_" + WeatherPageMath.UsualWord(row.meanVsBefore)).Translate(Off(row.meanVsBefore)).Resolve());
                    else
                        switch (row.change)
                        {
                            case WeatherChange.Colder:
                            case WeatherChange.Warmer:
                                tip.Add(("CC_WPage_Vs_" + row.change).Translate(Off(row.by)).Resolve());
                                break;
                            case WeatherChange.Wetter:
                            case WeatherChange.Drier:
                                tip.Add(("CC_WPage_Vs_" + row.change).Translate(q.wetDays, row.before.wetDays).Resolve());
                                break;
                            case WeatherChange.Stormier:
                                tip.Add("CC_WPage_Vs_Stormier".Translate(q.stormHours, row.before.stormHours).Resolve());
                                break;
                            default:
                                tip.Add("CC_WPage_Vs_Same".Translate().Resolve());
                                break;
                        }
                    tip.Add("CC_WPage_SeasonTip".Translate(Signed(row.vsUsual), T(q.Expected)).Resolve());
                    s.tip = string.Join("\n\n", tip);
                    y.seasons.Add(s);
                }
                m.years.Add(y);
            }
        }

        private static void RecordPart(Model m, WeatherPageModel d)
        {
            foreach (var r in d.records)
            {
                var t = new Tile();
                string when = r.day >= 0 ? "CC_WPage_Tile_On".Translate(DateOf(r.day)).Resolve() : "CC_WPage_Tile_NoDay".Translate().Resolve();
                switch (r.kind)
                {
                    case WeatherRecordKind.Coldest:
                        t.icon = WeatherCharts.Cold;
                        t.color = UiKit.TempColor(r.temp);
                        t.value = T(r.temp);
                        t.label = "CC_WPage_Tile_Coldest".Translate().Resolve();
                        t.tip = r.day >= 0 ? "CC_WPage_Rec_Coldest".Translate(T(r.temp), DateOf(r.day)).Resolve() : "CC_WPage_Rec_ColdestNoDay".Translate(T(r.temp)).Resolve();
                        break;
                    case WeatherRecordKind.Hottest:
                        t.icon = WeatherCharts.Hot;
                        t.color = UiKit.TempColor(r.temp);
                        t.value = T(r.temp);
                        t.label = "CC_WPage_Tile_Hottest".Translate().Resolve();
                        t.tip = r.day >= 0 ? "CC_WPage_Rec_Hottest".Translate(T(r.temp), DateOf(r.day)).Resolve() : "CC_WPage_Rec_HottestNoDay".Translate(T(r.temp)).Resolve();
                        break;
                    case WeatherRecordKind.LongestWet:
                        t.icon = WeatherCharts.Drop;
                        t.color = UiKit.WxRain;
                        t.value = "CC_WPage_Tile_Days".Translate(r.days).Resolve();
                        t.label = "CC_WPage_Tile_Wet".Translate().Resolve();
                        if (r.going) when = "CC_WPage_Tile_WetGoing".Translate().Resolve();
                        t.tip = r.going ? "CC_WPage_Rec_WetGoing".Translate(r.days).Resolve()
                            : r.day >= 0 ? "CC_WPage_Rec_Wet".Translate(r.days, DateOf(r.day)).Resolve() : "CC_WPage_Rec_WetNoDay".Translate(r.days).Resolve();
                        break;
                    default:
                        t.icon = WeatherCharts.NoRain;
                        t.color = UiKit.WxSun;
                        t.value = "CC_WPage_Tile_Days".Translate(r.days).Resolve();
                        t.label = "CC_WPage_Tile_Dry".Translate().Resolve();
                        if (r.going) when = "CC_WPage_Tile_DryGoing".Translate().Resolve();
                        t.tip = r.going ? "CC_WPage_Rec_DryGoing".Translate(r.days).Resolve()
                            : r.day >= 0 ? "CC_WPage_Rec_Dry".Translate(r.days, DateOf(r.day)).Resolve() : "CC_WPage_Rec_DryNoDay".Translate(r.days).Resolve();
                        break;
                }
                t.when = when;
                m.tiles.Add(t);
            }
            if (d.since < 0) return;
            int seen = (d.today?.day ?? d.since) - d.since;
            m.recordsNote = seen < WeatherMath.RecordAfterDays
                ? "CC_WPage_Rec_Early".Translate(DateOf(d.since), WeatherMath.RecordAfterDays).Resolve()
                : "CC_WPage_Rec_Since".Translate(DateOf(d.since)).Resolve();
        }

        private static void DisasterPart(Model m, WeatherBook book, WeatherPageModel d, int year)
        {
            m.disastersEmpty = "CC_WPage_Dis_Empty".Translate(AfterStormMath.KeptYears).Resolve();
            if (d.disasters.Count == 0) return;
            int n = AfterStormMath.KeptYears;
            for (int i = n - 1; i >= 0; i--)
            {
                int y = year - i;
                var dy = new DisasterYear { year = y, label = y.ToString() };
                var strip = WeatherChartMath.StripFor(book.YearStrips, y, false);
                int placed = 0, counted = 0;
                if (strip != null)
                    foreach (var mark in strip.disasters)
                    {
                        dy.marks.Add((mark.kind, mark.doy, "CC_WPage_Dis_MarkTip".Translate(("CC_WPage_Fx_Disaster_" + mark.kind).Translate().Resolve(),
                            DateOf(y * WeatherMath.YearDays + mark.doy)).Resolve()));
                        placed++;
                    }
                foreach (var row in d.disasters)
                {
                    int at = Array.IndexOf(row.years, y);
                    if (at >= 0) counted += row.counts[at];
                }
                if (counted > placed)
                {
                    dy.extra = "CC_WPage_Dis_Extra".Translate(counted - placed).Resolve();
                    dy.extraTip = "CC_WPage_Dis_ExtraTip".Translate(counted - placed).Resolve();
                }
                m.disasterYears.Add(dy);
            }
            foreach (var x in d.disasters)
            {
                var row = new DisasterKind
                {
                    kind = x.kind, now = x.now, head = ("CC_WPage_Dis_Name_" + x.kind).Translate().Resolve(),
                    total = "CC_WPage_Dis_Total".Translate(x.total, AfterStormMath.KeptYears).Resolve(), after = ("CC_WPage_After_" + x.kind).Translate().Resolve()
                };
                string done = x.partiesTotal == 0 ? "CC_WPage_Dis_PartiesNone".Translate().Resolve()
                    : x.partiesTotal == 1 ? "CC_WPage_Dis_PartiesOnce".Translate().Resolve() : "CC_WPage_Dis_Parties".Translate(x.partiesTotal).Resolve();
                if (x.lastDay >= 0 && x.lastLeader != null) done += " " + "CC_WPage_Dis_Last".Translate(x.lastLeader, DateOf(x.lastDay)).Resolve();
                row.parties = done;
                m.disasters.Add(row);
            }
        }

        private static void ClimatePart(Model m, WeatherPageModel d)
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
            var values = new List<float>();
            foreach (var y in d.climate.OrderBy(y => y.year))
            {
                string snow = y.firstSnow >= 0 ? ShortDate(y.year * WeatherMath.YearDays + y.firstSnow) : "CC_WPage_Spark_SnowNone".Translate().Resolve();
                m.bars.Add(new ClimateBar
                {
                    year = y.year, winter = y.winter, summer = y.summer, grow = y.days > 0 ? Mathf.Clamp01(y.growDays / (float)y.days) : 0f,
                    tip = "CC_WPage_Spark_Tip".Translate(y.year, Signed(y.winter), Signed(y.summer), y.growDays, y.days, y.wetDays, snow).Resolve()
                });
                values.Add(y.winter);
                values.Add(y.summer);
            }
            m.barRange = WeatherChartMath.AroundZero(values, 2f);
            m.barTop = Signed(m.barRange);
            m.barBottom = Signed(-m.barRange);
            if (m.bars.Count > 0)
            {
                m.barFirst = m.bars[0].year.ToString();
                m.barLast = m.bars[m.bars.Count - 1].year.ToString();
            }
        }
    }
}
