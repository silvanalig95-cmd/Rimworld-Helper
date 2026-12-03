using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The weather page's marks (UI/WeatherPage.cs), drawn with the kit's tokens: its glyphs (Tools/make_icons.py), the
    /// temperature scale as two textures made once (a bar from a low to a high is one draw, its colour running along it as
    /// the temperature does), a fog hatch, axes with ticks clean in the player's own temperature unit, a diverging bar, a
    /// meter, and the scale's legend. Nothing is made per frame; the marks are drawn only when the frame is painted.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class WeatherCharts
    {
        // ---------------- The glyphs ----------------

        public static readonly Texture2D Sun = Load("WxSun"), Moon = Load("WxMoon"), Cloud = Load("WxCloud"), Rain = Load("WxRain"), Storm = Load("WxStorm"),
            Snow = Load("WxSnow"), Fog = Load("WxFog"), Wind = Load("WxWind"), Drop = Load("WxDrop"), NoRain = Load("WxNoRain"), Cold = Load("WxCold"),
            Hot = Load("WxHot"), Sprout = Load("WxSprout"), Frost = Load("WxFrost"), Heat = Load("WxHeat"), FireOut = Load("WxFireOut"), Steps = Load("WxSteps"),
            Solar = Load("WxSolar"), Turbine = Load("WxTurbine"), Aim = Load("WxAim"), Daylight = Load("WxDaylight"), Quake = Load("WxQuake"),
            Tornado = Load("WxTornado"), Hail = Load("WxHail"), Flood = Load("WxFlood"), Flash = Load("WxFlash"), Thermo = Load("Temperature");

        private static Texture2D Load(string name) => ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/" + name, false);

        /// <summary>A day's weather word's glyph and colour (WeatherPageMath.DayWord).</summary>
        public static Texture2D DayGlyph(string word)
        {
            switch (word)
            {
                case "rain": return Rain;
                case "snow": return Snow;
                case "storm": return Storm;
                case "fog": return Fog;
                case "some": return Cloud;
                default: return Sun;
            }
        }

        public static Color DayColor(string word)
        {
            switch (word)
            {
                case "rain": return UiKit.WxRain;
                case "snow": return UiKit.WxSnow;
                case "storm": return UiKit.WxStorm;
                case "fog": return UiKit.WxFog;
                case "some": return UiKit.Quieter(UiKit.WxRain, 0.5f);
                default: return UiKit.Quieter(UiKit.WxSun, 0.35f);
            }
        }

        /// <summary>The glyph of a kind of weather (WeatherDynamics.KindOf), the moon for clear skies at night.</summary>
        public static Texture2D KindGlyph(WeatherKind k, bool night)
        {
            switch (k)
            {
                case WeatherKind.Rain:
                case WeatherKind.Downpour: return Rain;
                case WeatherKind.Snow: return Snow;
                case WeatherKind.Storm:
                case WeatherKind.DryStorm: return Storm;
                case WeatherKind.Fog: return Fog;
                case WeatherKind.Windy:
                case WeatherKind.Dust: return Wind;
                case WeatherKind.Cloudy:
                case WeatherKind.Special: return Cloud;
                default: return night ? Moon : Sun;
            }
        }

        public static Color KindColor(WeatherKind k, bool night)
        {
            switch (k)
            {
                case WeatherKind.Rain:
                case WeatherKind.Downpour: return UiKit.WxRain;
                case WeatherKind.Snow: return UiKit.WxSnow;
                case WeatherKind.Storm:
                case WeatherKind.DryStorm: return UiKit.WxStorm;
                case WeatherKind.Fog: return UiKit.WxFog;
                case WeatherKind.Clear: return night ? UiKit.Faint : UiKit.WxSun;
                default: return UiKit.Faint;
            }
        }

        /// <summary>A disaster's glyph (AfterStormMath's kinds).</summary>
        public static Texture2D DisasterGlyph(string kind)
        {
            switch (kind)
            {
                case AfterStormMath.Quake: return Quake;
                case AfterStormMath.Tornado: return Tornado;
                case AfterStormMath.Flashstorm: return Flash;
                case AfterStormMath.Hail: return Hail;
                case AfterStormMath.Flood: return Flood;
                default: return Icons.Warning;
            }
        }

        // ---------------- The textures, made once ----------------

        private const int TexSteps = 210;
        private static Texture2D tempV, tempH, hatch;

        /// <summary>The temperature scale up a texture (its foot the coldest) and along one (its left the coldest).</summary>
        private static Texture2D TempTexture(bool vertical)
        {
            try
            {
                var t = new Texture2D(vertical ? 1 : TexSteps, vertical ? TexSteps : 1, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = vertical ? "RimfolkTempV" : "RimfolkTempH"
                };
                var px = new Color32[TexSteps];
                for (int i = 0; i < TexSteps; i++)
                {
                    float temp = WeatherChartMath.TexMin + (WeatherChartMath.TexMax - WeatherChartMath.TexMin) * (i + 0.5f) / TexSteps;
                    uint rgb = WeatherChartMath.TempRgb(temp);
                    px[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                }
                t.SetPixels32(px);
                t.Apply(false, true);
                return t;
            }
            catch (Exception e)
            {
                Log.Warning("[Rimfolk] Couldn't make the weather page's temperature scale: " + e.Message);
                return null;
            }
        }

        /// <summary>A fog's hatch: white lines at 45 degrees, tiled, tinted when drawn.</summary>
        private static Texture2D Hatch()
        {
            try
            {
                const int n = 6;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "RimfolkHatch" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        px[y * n + x] = new Color32(255, 255, 255, (byte)((x + y) % n < 2 ? 255 : 0));
                t.SetPixels32(px);
                t.Apply(false, true);
                return t;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool Painting => Event.current.type == EventType.Repaint;

        /// <summary>A bar up from a low to a high, its colour running with the temperature (one draw); a flat box where the scale is missing.</summary>
        public static void TempBarV(Rect r, float lo, float hi)
        {
            if (!Painting || r.height <= 0f) return;
            tempV ??= TempTexture(true);
            if (tempV == null)
            {
                Widgets.DrawBoxSolid(r, UiKit.TempColor((lo + hi) / 2f));
                return;
            }
            float a = WeatherChartMath.TexAt(lo), b = WeatherChartMath.TexAt(hi);
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(r, tempV, new Rect(0f, a, 1f, Mathf.Max(0.0001f, b - a)));
        }

        /// <summary>A bar along from a low to a high, its colour running with the temperature (one draw).</summary>
        public static void TempBarH(Rect r, float lo, float hi, float alpha = 1f)
        {
            if (!Painting || r.width <= 0f) return;
            tempH ??= TempTexture(false);
            if (tempH == null)
            {
                Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.TempColor((lo + hi) / 2f), alpha));
                return;
            }
            float a = WeatherChartMath.TexAt(lo), b = WeatherChartMath.TexAt(hi);
            GUI.color = UiKit.WithAlpha(Color.white, alpha);
            GUI.DrawTextureWithTexCoords(r, tempH, new Rect(a, 0f, Mathf.Max(0.0001f, b - a), 1f));
            GUI.color = Color.white;
        }

        /// <summary>A rect hatched at 45 degrees in a colour (fog).</summary>
        public static void HatchFill(Rect r, Color c)
        {
            if (!Painting || r.width <= 0f || r.height <= 0f) return;
            hatch ??= Hatch();
            if (hatch == null)
            {
                Widgets.DrawBoxSolid(r, UiKit.WithAlpha(c, 0.4f));
                return;
            }
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, hatch, new Rect(r.x / 6f, r.y / 6f, r.width / 6f, r.height / 6f));
            GUI.color = Color.white;
        }

        /// <summary>A solid box, drawn only when painting.</summary>
        public static void Box(Rect r, Color c)
        {
            if (Painting && r.width > 0f && r.height > 0f) Widgets.DrawBoxSolid(r, c);
        }

        /// <summary>A one-unit frame round a rect in a colour (today's cell, the legend's sample of it).</summary>
        public static void Frame(Rect r, Color c)
        {
            Box(new Rect(r.x, r.y, r.width, 1f), c);
            Box(new Rect(r.x, r.yMax - 1f, r.width, 1f), c);
            Box(new Rect(r.x, r.y, 1f, r.height), c);
            Box(new Rect(r.xMax - 1f, r.y, 1f, r.height), c);
        }

        /// <summary>A hairline across, drawn only when painting.</summary>
        public static void HLine(float x, float y, float w, Color c, float thick = 1f) => Box(new Rect(x, y - thick / 2f, w, thick), c);

        public static void VLine(float x, float y, float h, Color c, float thick = 1f) => Box(new Rect(x - thick / 2f, y, thick, h), c);

        /// <summary>A glyph, drawn only when painting.</summary>
        public static void Glyph(Rect r, Texture2D tex, Color c)
        {
            if (Painting) UiKit.Icon(r, tex, c);
        }

        // ---------------- Axes ----------------

        private static readonly float[] ticks = new float[16];
        private static readonly string[] tickLabels = new string[64];
        private static readonly float[] tickFor = new float[64];
        private static int tickCount;

        /// <summary>A temperature as a tick's label in the player's unit, kept so the axes don't format text each frame.</summary>
        public static string TickLabel(float c)
        {
            for (int i = 0; i < tickCount; i++)
                if (Mathf.Abs(tickFor[i] - c) < 0.001f)
                    return tickLabels[i];
            string s = c.ToStringTemperature("F0");
            int at = tickCount < tickFor.Length ? tickCount++ : 0;
            tickFor[at] = c;
            tickLabels[at] = s;
            return s;
        }

        /// <summary>Forgets the kept labels (the player may have changed the temperature unit).</summary>
        public static void ForgetLabels() => tickCount = 0;

        /// <summary>
        /// The temperature axis down the left of a plot, clean in the player's unit: faint gridlines across, the labels in the
        /// gutter right-aligned, freezing a little stronger in the cold's colour.
        /// </summary>
        public static void TempAxis(Rect plot, float gutterX, float gutterW, float lo, float hi, int most)
        {
            int n = WeatherChartMath.UnitTicks(lo, hi, most, (int)Prefs.TemperatureMode, ticks);
            for (int i = 0; i < n; i++)
            {
                float y = WeatherChartMath.Place(ticks[i], lo, hi, plot.yMax, plot.y);
                HLine(plot.x, y, plot.width, UiKit.WithAlpha(UiKit.Ink, 0.05f));
                UiKit.LabelFit(new Rect(gutterX, y - 8f, gutterW - 6f, 16f), TickLabel(ticks[i]), UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            }
            if (lo < 0f && hi > 0f) HLine(plot.x, WeatherChartMath.Place(0f, lo, hi, plot.yMax, plot.y), plot.width, UiKit.WithAlpha(UiKit.TempScale[2], 0.55f));
        }

        // ---------------- Bars and meters ----------------

        /// <summary>
        /// A bar that runs from its middle: right in the warm arm's colour when warmer, left in the cold's when colder, as far
        /// as the difference against <paramref name="maxAbs"/>; a hairline at the middle.
        /// </summary>
        public static void Diverging(Rect r, float delta, float maxAbs)
        {
            Box(r, UiKit.MeterBack);
            float mid = r.center.x;
            float f = WeatherChartMath.Diverge(delta, maxAbs) * r.width / 2f;
            if (Mathf.Abs(f) >= 1f)
                Box(f > 0f ? new Rect(mid, r.y + 1f, f, r.height - 2f) : new Rect(mid + f, r.y + 1f, -f, r.height - 2f), f > 0f ? UiKit.TempScale[5] : UiKit.TempScale[1]);
            VLine(mid, r.y - 2f, r.height + 4f, UiKit.WithAlpha(UiKit.Ink, 0.5f));
        }

        /// <summary>A small labelled gauge row: its word on the left, the bar, a value on the right; returns the bar's rect.</summary>
        public static Rect GaugeRow(Rect row, string label, string value, float labelW, float valueW, Texture2D icon, Color iconColor)
        {
            float x = row.x;
            if (icon != null)
            {
                Glyph(new Rect(x, row.y + (row.height - 16f) / 2f, 16f, 16f), icon, iconColor);
                x += 20f;
            }
            UiKit.LabelFit(new Rect(x, row.y, labelW - (x - row.x), row.height), label, UiKit.Faint, GameFont.Tiny);
            if (!value.NullOrEmpty()) UiKit.LabelFit(new Rect(row.xMax - valueW, row.y, valueW, row.height), value, UiKit.Ink, GameFont.Tiny);
            return new Rect(row.x + labelW, row.y + row.height / 2f - 5f, Mathf.Max(10f, row.width - labelW - valueW - 8f), 10f);
        }

        // ---------------- Legends ----------------

        private static readonly float[] legendTicks = new float[8];

        /// <summary>
        /// The temperature scale's legend: the scale as a bar from <paramref name="lo"/> to <paramref name="hi"/> with clean ticks in the
        /// player's unit and freezing marked, its words at either end. Returns the height used.
        /// </summary>
        public static float TempLegend(float x, float y, float w, float lo, float hi, string coldWord, string hotWord)
        {
            float cw = UiKit.KeptWidth(coldWord, GameFont.Tiny) + 6f, hw = UiKit.KeptWidth(hotWord, GameFont.Tiny) + 6f;
            var bar = new Rect(x + cw, y + 3f, Mathf.Max(40f, w - cw - hw), 8f);
            UiKit.LabelFit(new Rect(x, y - 2f, cw, 16f), coldWord, UiKit.Faint, GameFont.Tiny);
            UiKit.LabelFit(new Rect(bar.xMax + 4f, y - 2f, hw, 16f), hotWord, UiKit.Faint, GameFont.Tiny);
            TempBarH(bar, lo, hi);
            int n = WeatherChartMath.UnitTicks(lo, hi, Mathf.Clamp((int)(bar.width / 60f), 2, 7), (int)Prefs.TemperatureMode, legendTicks);
            for (int i = 0; i < n; i++)
            {
                float tx = WeatherChartMath.Place(legendTicks[i], lo, hi, bar.x, bar.xMax);
                VLine(tx, bar.yMax, 3f, UiKit.WithAlpha(UiKit.Ink, Mathf.Abs(legendTicks[i]) < 0.01f ? 0.8f : 0.35f));
                UiKit.LabelFit(new Rect(tx - 24f, bar.yMax + 2f, 48f, 14f), TickLabel(legendTicks[i]), UiKit.Faint, GameFont.Tiny, TextAnchor.UpperCenter);
            }
            return 30f;
        }
    }
}
