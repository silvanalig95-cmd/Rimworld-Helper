using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ColonyCouncil
{
    /// <summary>
    /// One year of the home's days as the weather page's year picture keeps them (Weather/WeatherBook.cs, since 3 December
    /// 2026): each day's low and high (rounded, °C) and its weather in one letter, and the disasters by the day they came.
    /// A day the record didn't see is '.'. Kept as one short line a year (<see cref="Pack"/>).
    /// </summary>
    public sealed class WeatherYearStrip
    {
        public int year;
        public readonly int[] lo = new int[WeatherMath.YearDays], hi = new int[WeatherMath.YearDays];
        public readonly char[] word = new char[WeatherMath.YearDays];
        /// <summary>The disasters that came this year (AfterStormMath's kinds), each with its day of the year, in the order they came.</summary>
        public readonly List<(string kind, int doy)> disasters = new List<(string, int)>();

        public WeatherYearStrip()
        {
            for (int i = 0; i < word.Length; i++) word[i] = WeatherChartMath.Unseen;
        }

        public bool Seen(int doy) => doy >= 0 && doy < word.Length && word[doy] != WeatherChartMath.Unseen;

        /// <summary>The day's mean, from its low and high.</summary>
        public float Mean(int doy) => (lo[doy] + hi[doy]) / 2f;

        /// <summary>"5502|-3:8,,4:12,...|r.d...|quake@12,hail@40": the year, each day's low and high, the days' letters, the disasters.</summary>
        public string Pack()
        {
            var sb = new StringBuilder(400);
            sb.Append(year.ToString(CultureInfo.InvariantCulture)).Append('|');
            for (int i = 0; i < word.Length; i++)
            {
                if (i > 0) sb.Append(',');
                if (!Seen(i)) continue;
                sb.Append(lo[i].ToString(CultureInfo.InvariantCulture)).Append(':').Append(hi[i].ToString(CultureInfo.InvariantCulture));
            }
            sb.Append('|').Append(word).Append('|');
            for (int i = 0; i < disasters.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(disasters[i].kind).Append('@').Append(disasters[i].doy.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        /// <summary>A line back to its year, or null when it can't be read (a damaged line is let go, never a fault).</summary>
        public static WeatherYearStrip Unpack(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var p = s.Split('|');
            if (p.Length < 3 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)) return null;
            var temps = p[1].Split(',');
            string words = p[2];
            if (temps.Length != WeatherMath.YearDays || words.Length != WeatherMath.YearDays) return null;
            var y = new WeatherYearStrip { year = year };
            for (int i = 0; i < WeatherMath.YearDays; i++)
            {
                char c = words[i];
                if (c == WeatherChartMath.Unseen || WeatherChartMath.WordOf(c) == null) continue;
                int colon = temps[i].IndexOf(':');
                if (colon <= 0 || !int.TryParse(temps[i].Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out int l)
                    || !int.TryParse(temps[i].Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int h)) continue;
                y.lo[i] = l;
                y.hi[i] = h;
                y.word[i] = c;
            }
            if (p.Length > 3 && p[3].Length > 0)
                foreach (var part in p[3].Split(','))
                {
                    int at = part.IndexOf('@');
                    if (at <= 0 || !int.TryParse(part.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int doy)) continue;
                    string kind = part.Substring(0, at);
                    if (AfterStormMath.IsKind(kind) && doy >= 0 && doy < WeatherMath.YearDays) y.disasters.Add((kind, doy));
                }
            return y;
        }
    }

    /// <summary>What the weather now means on the map, as the weather page's chips say it (<see cref="WeatherChartMath.Effects"/>).</summary>
    public enum WeatherEffectKind
    {
        /// <summary>The weather's own conditions on the map: a heat wave, a cold snap, a volcanic winter, toxic fallout.</summary>
        Condition,
        /// <summary>A disaster of the record's going on: an earthquake, a tornado, a flashstorm, hail, a flood.</summary>
        Disaster,
        /// <summary>Colonists dressed as they are would get hypothermia outdoors, or heatstroke.</summary>
        TooCold,
        TooHot,
        /// <summary>A frost hard enough to kill crops in the open.</summary>
        Frost,
        /// <summary>Crops in the open: growing well, growing slowly, or not at all for the cold or the heat.</summary>
        CropsGrow,
        CropsSlow,
        CropsCold,
        CropsHot,
        /// <summary>The weather's mood outdoors (soaking wet under rain).</summary>
        Mood,
        /// <summary>Walking is slower: snow lying, or the weather itself.</summary>
        SlowWalk,
        /// <summary>Shooting is harder in this weather.</summary>
        Aim,
        /// <summary>Rain or snow puts out fires in the open.</summary>
        FiresOut,
        /// <summary>The colony's solar panels and wind turbines, by the light and the wind now.</summary>
        Solar,
        Wind
    }

    /// <summary>How an effect reads: good for the colony, worth knowing, soon a worry, harm now.</summary>
    public enum WeatherEffectLevel
    {
        Danger,
        Soon,
        Neutral,
        Good
    }

    /// <summary>One chip of what the weather means now: its kind, how it reads, and a number for its words (a count, a share).</summary>
    public struct WeatherEffect
    {
        public WeatherEffectKind kind;
        public WeatherEffectLevel level;
        public float value;
        /// <summary>The condition's or the disaster's name (a def name or AfterStormMath's kind), for its words.</summary>
        public string what;

        public WeatherEffect(WeatherEffectKind kind, WeatherEffectLevel level, float value = 0f, string what = null)
        {
            this.kind = kind;
            this.level = level;
            this.value = value;
            this.what = what;
        }
    }

    /// <summary>What the map shows now, as the effects' rules read it: all of it what the colony can see on its own map.</summary>
    public sealed class WeatherEffectsInput
    {
        /// <summary>The outdoor temperature now (°C).</summary>
        public float temp;
        /// <summary>The crop the colony grows in the open (or the game's potato), with its growing temperatures (PlantProperties) and the game's growth factor for the temperature now.</summary>
        public float cropMin = 0f, cropMinOptimal = 6f, cropMaxOptimal = 42f, cropMax = 58f, cropFactor = 1f;
        /// <summary>The colony has fields in the open (a growing zone under the sky).</summary>
        public bool fields;
        /// <summary>The game's rain and snow rates now (snow counts as rain for putting out fires).</summary>
        public float rainRate, snowRate;
        /// <summary>The weather's mood outdoors (its ThoughtDef's first stage), and whether it has one.</summary>
        public bool mood;
        public float moodOffset;
        /// <summary>Snow lying on the open ground: the game's extra ticks a step for its depth (0 for none or a dusting), and the weather's own walking factor.</summary>
        public int snowWalkTicks;
        public float moveFactor = 1f;
        /// <summary>The weather's factor on shooting accuracy.</summary>
        public float accuracy = 1f;
        /// <summary>The colony's solar panels and wind turbines on this map, the sky's light now (0 to 1) and the wind's speed.</summary>
        public bool solar, turbines;
        public float skyGlow, wind;
        /// <summary>Colonists at home who, dressed as they are, are out of their safe temperatures outdoors now: too cold, too hot.</summary>
        public int tooCold, tooHot;
        /// <summary>The weather's conditions on the map (def names), and the record's disasters going on.</summary>
        public List<string> conditions = new List<string>();
        public List<string> disasters = new List<string>();
    }

    /// <summary>
    /// The weather page's pictures in numbers (UI/WeatherPage.cs, the region window's Weather view): the colours of the
    /// temperature scale and of the weather, the scales of its charts with clean ticks, the day's light from the sun's
    /// glow, the wind as the turbines feel it, a day's hours of rain, snow, storm and fog stacked, the year picture's
    /// strips (kept by the weather record from 3 December 2026) with their cells, columns and growing days, and the rules of
    /// the chips that say what the weather means now. Pure, with no game types, so Tools/Tests checks it.
    /// </summary>
    public static class WeatherChartMath
    {
        // ---------------- Colours ----------------

        /// <summary>
        /// The temperature scale's stops (°C), cold to hot, and their colours (0xRRGGBB) on the windows' dark grounds: a
        /// diverging scale with a grey middle at a mild <see cref="Mild"/> °C, blue arms getting lighter into the cold (freezing a
        /// steel blue, the deep cold ice) and a warm arm from sand through orange to red. Each step a like distance in OKLab from
        /// the one before (about 10), every stop at least 3:1 against a card; the same in either look.
        /// </summary>
        public static readonly float[] TempStops = { -30f, -15f, 0f, 15f, 25f, 35f, 45f };

        public static readonly uint[] TempStopRgb = { 0xb8dcff, 0x7db3ec, 0x5f8fc4, 0x767a7f, 0xad8a57, 0xe87d3a, 0xff5348 };

        /// <summary>The scale's grey middle: neither cold nor warm.</summary>
        public const float Mild = 15f;

        /// <summary>
        /// The weather's own colours: rain blue, snow white, a storm amber like its lightning, fog grey (drawn as a hatch),
        /// days warm enough for crops green, the sun's light pale gold. Storm, rain and snow told apart in every colour
        /// vision (OKLab ΔE 22 or more, simulated); snow and fog are white and grey by what they are, and always come with
        /// their word or icon.
        /// </summary>
        public const uint RainRgb = 0x4c9be8, SnowRgb = 0xd9e4ee, StormRgb = 0xc4902a, FogRgb = 0x8d949b, GrowRgb = 0x7cbf6e, SunRgb = 0xf0d27a;

        /// <summary>The span the temperature textures cover (°C): the scale's colour at each end holds past its last stop.</summary>
        public const float TexMin = -45f, TexMax = 60f;

        /// <summary>The stop at or below <paramref name="t"/> and how far it is toward the next (0 to 1); the ends hold.</summary>
        public static void TempStop(float t, out int i, out float f)
        {
            var s = TempStops;
            if (float.IsNaN(t) || t <= s[0])
            {
                i = 0;
                f = 0f;
                return;
            }
            for (int k = 0; k < s.Length - 1; k++)
                if (t < s[k + 1])
                {
                    i = k;
                    f = (t - s[k]) / (s[k + 1] - s[k]);
                    return;
                }
            i = s.Length - 2;
            f = 1f;
        }

        /// <summary>A temperature's colour on the scale (0xRRGGBB), blended between its two stops.</summary>
        public static uint TempRgb(float t)
        {
            TempStop(t, out int i, out float f);
            return Blend(TempStopRgb[i], TempStopRgb[i + 1], f);
        }

        /// <summary>Two colours blended (0 the first, 1 the second), each channel rounded.</summary>
        public static uint Blend(uint a, uint b, float f)
        {
            f = Math.Max(0f, Math.Min(1f, f));
            uint C(int shift)
            {
                float x = (a >> shift) & 0xff, y = (b >> shift) & 0xff;
                return (uint)Math.Round(x + (y - x) * f) & 0xff;
            }
            return (C(16) << 16) | (C(8) << 8) | C(0);
        }

        /// <summary>Where a temperature sits along the temperature textures (0 at <see cref="TexMin"/>, 1 at <see cref="TexMax"/>).</summary>
        public static float TexAt(float t) => Math.Max(0f, Math.Min(1f, (t - TexMin) / (TexMax - TexMin)));

        // ---------------- Scales ----------------

        /// <summary>
        /// A chart's range for temperatures from <paramref name="lo"/> to <paramref name="hi"/>: widened to whole steps of
        /// <paramref name="step"/> with a little room, and to <paramref name="minSpan"/> at least (centred), so a quiet month
        /// still has a readable chart.
        /// </summary>
        public static void Range(float lo, float hi, float step, float minSpan, out float a, out float b)
        {
            if (float.IsNaN(lo) || float.IsNaN(hi) || hi < lo)
            {
                a = 0f;
                b = minSpan;
                return;
            }
            a = (float)Math.Floor((lo - step * 0.2f) / step) * step;
            b = (float)Math.Ceiling((hi + step * 0.2f) / step) * step;
            if (b - a < minSpan)
            {
                float grow = (float)Math.Ceiling((minSpan - (b - a)) / 2f / step) * step;
                a -= grow;
                b += grow;
            }
        }

        /// <summary>A clean step for ticks over a span, about <paramref name="most"/> ticks at most: 1, 2, 5, 10, 20, 50...</summary>
        public static float NiceStep(float span, int most)
        {
            if (span <= 0f || most <= 0) return 1f;
            float raw = span / most;
            float mag = (float)Math.Pow(10, Math.Floor(Math.Log10(raw)));
            foreach (float m in new[] { 1f, 2f, 5f, 10f })
                if (m * mag >= raw - 1e-4f)
                    return m * mag;
            return 10f * mag;
        }

        /// <summary>The ticks from <paramref name="lo"/> to <paramref name="hi"/> at a clean step (into <paramref name="into"/>); how many.</summary>
        public static int Ticks(float lo, float hi, int most, float[] into)
        {
            if (into == null || into.Length == 0 || hi <= lo) return 0;
            float step = NiceStep(hi - lo, most);
            int n = 0;
            for (float t = (float)Math.Ceiling(lo / step - 1e-4f) * step; t <= hi + 1e-4f && n < into.Length; t += step) into[n++] = (float)Math.Round(t, 3);
            return n;
        }

        /// <summary>A temperature (°C) in the player's unit (the game's TemperatureDisplayMode: 0 Celsius, 1 Fahrenheit, 2 Kelvin), and back.</summary>
        public static float ToUnit(float c, int mode) => mode == 1 ? c * 9f / 5f + 32f : mode == 2 ? c + 273.15f : c;

        public static float FromUnit(float v, int mode) => mode == 1 ? (v - 32f) * 5f / 9f : mode == 2 ? v - 273.15f : v;

        /// <summary>Ticks over a span of temperatures (°C) at a clean step in the player's unit, returned in °C; how many.</summary>
        public static int UnitTicks(float loC, float hiC, int most, int mode, float[] intoC)
        {
            int n = Ticks(ToUnit(loC, mode), ToUnit(hiC, mode), most, intoC);
            for (int i = 0; i < n; i++) intoC[i] = FromUnit(intoC[i], mode);
            return n;
        }

        /// <summary>A value's place along a span drawn from <paramref name="from"/> to <paramref name="to"/> (pixels; either way round), clamped.</summary>
        public static float Place(float v, float lo, float hi, float from, float to)
        {
            if (hi <= lo) return from;
            float f = Math.Max(0f, Math.Min(1f, (v - lo) / (hi - lo)));
            return from + (to - from) * f;
        }

        /// <summary>A difference as a share of a bar's half (−1 to 1), for a bar that runs one way warmer and the other colder.</summary>
        public static float Diverge(float delta, float maxAbs) => maxAbs <= 0f ? 0f : Math.Max(-1f, Math.Min(1f, delta / maxAbs));

        /// <summary>A range around zero that holds every value (and <paramref name="least"/> at least), the same each way.</summary>
        public static float AroundZero(IList<float> values, float least)
        {
            float m = least;
            if (values != null)
                foreach (var v in values)
                    if (!float.IsNaN(v))
                        m = Math.Max(m, Math.Abs(v));
            return (float)Math.Ceiling(m);
        }

        // ---------------- The day's light ----------------

        /// <summary>The day's light looked at every half hour from midnight.</summary>
        public const int LightSamples = 48;

        /// <summary>The sun's glow below which it is night, and from which it is day (the game's SkyManager: NightMaxCelGlow, DuskMaxCelGlow).</summary>
        public const float NightBelow = 0.1f, DayFrom = 0.6f;

        /// <summary>What a day's light comes to, from its glow every half hour: the first and last half hour of daylight and of any light (-1 for none), and the hours of daylight.</summary>
        public struct Daylight
        {
            public int rise, set, dawn, dusk;
            public float hours;
            public bool allDay => rise == 0 && set == LightSamples - 1;
        }

        public static Daylight LightOf(IList<float> glow)
        {
            var d = new Daylight { rise = -1, set = -1, dawn = -1, dusk = -1 };
            if (glow == null) return d;
            int day = 0;
            for (int i = 0; i < glow.Count; i++)
            {
                if (glow[i] >= DayFrom)
                {
                    if (d.rise < 0) d.rise = i;
                    d.set = i;
                    day++;
                }
                if (glow[i] >= NightBelow)
                {
                    if (d.dawn < 0) d.dawn = i;
                    d.dusk = i;
                }
            }
            d.hours = day * 24f / Math.Max(1, glow.Count);
            return d;
        }

        /// <summary>A half hour's place in the day as an hour (0 to 23.5).</summary>
        public static float HourOf(int sample, int samples = LightSamples) => sample * 24f / Math.Max(1, samples);

        // ---------------- Wind ----------------

        /// <summary>The wind a turbine turns at full with (the game's CompPowerPlantWind: MaxUsableWindIntensity).</summary>
        public const float TurbineFull = 1.5f;

        /// <summary>How much of their most the wind turbines give at a wind speed (before anything in their way).</summary>
        public static float TurbineShare(float wind) => Math.Max(0f, Math.Min(1f, wind / TurbineFull));

        /// <summary>The wind in a word, as a key part: "calm", "light", "fresh", "strong".</summary>
        public static string WindWord(float wind) => wind < 0.2f ? "calm" : wind < 0.7f ? "light" : wind < 1.2f ? "fresh" : "strong";

        /// <summary>The meter's top: the wind past which the meter is full.</summary>
        public const float WindTop = 2f;

        // ---------------- A day's hours ----------------

        /// <summary>
        /// A day's hours as the month's strip stacks them, at most the hours looked at: the hours of storm (those with rain or
        /// snow first, a dry storm's above), then the rest of the rain, then the snow, then fog on top in what is left.
        /// </summary>
        public static void Stack(WeatherDay d, out int storm, out int rain, out int snow, out int fog)
        {
            storm = rain = snow = fog = 0;
            if (d == null || !d.Counted) return;
            int hours = Math.Max(1, d.hours);
            int fell = Math.Min(hours, d.rain + d.snow);
            int wetStorm = Math.Min(d.storm, fell);
            // A storm with rain or snow takes its hours from the rain first, then the snow.
            int fromRain = Math.Min(wetStorm, d.rain), fromSnow = Math.Min(wetStorm - fromRain, d.snow);
            rain = Math.Max(0, Math.Min(d.rain, hours) - fromRain);
            snow = Math.Max(0, Math.Min(d.snow, hours - Math.Min(d.rain, hours)) - fromSnow);
            storm = Math.Min(hours - rain - snow, d.storm);
            fog = Math.Max(0, Math.Min(d.fog, hours - rain - snow - storm));
        }

        // ---------------- The year picture ----------------

        /// <summary>The years of days the record keeps for the year picture (one short line each).</summary>
        public const int StripYears = 10;

        /// <summary>A day the record didn't see.</summary>
        public const char Unseen = '.';

        private static readonly string[] Words = { "dry", "some", "rain", "snow", "storm", "fog" };
        private const string Letters = "dmrstf";

        /// <summary>A day's word (WeatherPageMath.DayWord) as its letter, and back (null for none).</summary>
        public static char LetterOf(string word)
        {
            int i = Array.IndexOf(Words, word);
            return i < 0 ? Unseen : Letters[i];
        }

        public static string WordOf(char letter)
        {
            int i = Letters.IndexOf(letter);
            return i < 0 ? null : Words[i];
        }

        /// <summary>The strip for a year, made if asked and missing (the list kept oldest first, the newest <see cref="StripYears"/> kept).</summary>
        public static WeatherYearStrip StripFor(List<WeatherYearStrip> strips, int year, bool make)
        {
            if (strips == null) return null;
            foreach (var s in strips)
                if (s.year == year)
                    return s;
            if (!make) return null;
            var made = new WeatherYearStrip { year = year };
            strips.Add(made);
            strips.Sort((a, b) => a.year.CompareTo(b.year));
            while (strips.Count > StripYears) strips.RemoveAt(0);
            return strips.Contains(made) ? made : null;
        }

        /// <summary>A finished day into its year's strip: its low and high rounded, its weather's letter.</summary>
        public static void Note(List<WeatherYearStrip> strips, WeatherDay d)
        {
            if (d == null || !d.Counted || d.dayOfYear < 0 || d.dayOfYear >= WeatherMath.YearDays) return;
            var s = StripFor(strips, d.year, true);
            if (s == null) return;
            s.lo[d.dayOfYear] = (int)Math.Round(d.min);
            s.hi[d.dayOfYear] = (int)Math.Round(d.max);
            s.word[d.dayOfYear] = LetterOf(WeatherPageMath.DayWord(d));
        }

        /// <summary>A disaster that came, on its day, into its year's strip (at most twenty a year are kept by their day).</summary>
        public static void NoteDisaster(List<WeatherYearStrip> strips, int year, int doy, string kind)
        {
            if (!AfterStormMath.IsKind(kind) || doy < 0 || doy >= WeatherMath.YearDays) return;
            var s = StripFor(strips, year, true);
            if (s == null || s.disasters.Count >= 20) return;
            s.disasters.Add((kind, doy));
        }

        /// <summary>A day warm enough for crops to grow: its mean at or above WeatherMath.ColdBelow (the advisor's measure).</summary>
        public static bool Growing(WeatherYearStrip s, int doy) => s != null && s.Seen(doy) && s.Mean(doy) >= WeatherMath.ColdBelow;

        /// <summary>A strip's days seen and of those warm enough for crops, with rain, with snow.</summary>
        public static void Counts(WeatherYearStrip s, out int seen, out int growing, out int wet, out int snowy)
        {
            seen = growing = wet = snowy = 0;
            if (s == null) return;
            for (int i = 0; i < WeatherMath.YearDays; i++)
            {
                if (!s.Seen(i)) continue;
                seen++;
                if (Growing(s, i)) growing++;
                char c = s.word[i];
                if (c == 'r' || c == 't') wet++;
                if (c == 's') snowy++;
            }
        }

        /// <summary>A twelfth's mean in a strip (the means of the days seen in it), or NaN with fewer than two seen.</summary>
        public static float TwelfthMean(WeatherYearStrip s, int twelfth)
        {
            if (s == null || twelfth < 0 || twelfth > 11) return float.NaN;
            float sum = 0f;
            int n = 0;
            for (int i = twelfth * 5; i < twelfth * 5 + 5; i++)
            {
                if (!s.Seen(i)) continue;
                sum += s.Mean(i);
                n++;
            }
            return n >= 2 ? sum / n : float.NaN;
        }

        /// <summary>The gap between quadrums in the year picture, in cells.</summary>
        public const float QuadrumGapCells = 0.3f;

        /// <summary>A day's column's left edge in the year picture: its day, and a small gap before each quadrum after the first.</summary>
        public static float ColumnX(int doy, float x0, float cell) => x0 + doy * cell + (doy / WeatherMath.QuarterDays) * cell * QuadrumGapCells;

        /// <summary>The year picture's width for a cell's width: sixty columns and three gaps.</summary>
        public static float StripWidth(float cell) => WeatherMath.YearDays * cell + 3f * cell * QuadrumGapCells;

        /// <summary>The cell's width that fits sixty columns and the gaps in a width (at most <paramref name="most"/>).</summary>
        public static float CellFor(float width, float most) => Math.Max(1f, Math.Min(most, width / (WeatherMath.YearDays + 3f * QuadrumGapCells)));

        /// <summary>The day under an x in the year picture, or -1 in a gap or outside.</summary>
        public static int DayAt(float x, float x0, float cell)
        {
            if (cell <= 0f || x < x0) return -1;
            float quadW = WeatherMath.QuarterDays * cell + cell * QuadrumGapCells;
            int q = (int)Math.Floor((x - x0) / quadW);
            if (q < 0 || q > 3) return -1;
            float within = x - x0 - q * quadW;
            int d = (int)Math.Floor(within / cell);
            return d >= WeatherMath.QuarterDays ? -1 : q * WeatherMath.QuarterDays + d;
        }

        /// <summary>A twelfth's middle day (for the land's usual year drawn under the year picture).</summary>
        public static float TwelfthMiddle(int twelfth) => twelfth * 5f + 2.5f;

        /// <summary>The usual temperature on a day of the year, from the twelfths' usuals, between their middles (round the year's end).</summary>
        public static float UsualOn(IList<float> twelfths, float doy)
        {
            if (twelfths == null || twelfths.Count != 12) return float.NaN;
            float t = (doy - 2.5f) / 5f;
            int a = (int)Math.Floor(t);
            float f = t - a;
            int i = ((a % 12) + 12) % 12, j = (i + 1) % 12;
            return twelfths[i] + (twelfths[j] - twelfths[i]) * f;
        }

        // ---------------- What the weather means now ----------------

        /// <summary>A frost this far below a crop's least growing temperature can strip it (the game's Plant: MaxLeaflessTemperatureOffset, MinLeaflessTemperatureOffset).</summary>
        public const float FrostFrom = -10f, FrostAll = -18f;

        /// <summary>Solar panels near their most from this much of the sky's light, and dimmed below it; little or nothing below <see cref="DimBelow"/>.</summary>
        public const float BrightFrom = 0.75f, DimBelow = 0.3f;

        /// <summary>
        /// The chips that say what the weather means now, worst first: the weather's conditions and the disasters going on,
        /// colonists too cold or too hot outdoors as they are dressed, a frost that kills crops, the crops in the open growing
        /// or not, the weather's mood outdoors, walking slower in snow or in the weather, shooting harder, rain or snow putting
        /// out fires, and the colony's solar panels and wind turbines by the light and the wind. Each only when it is so.
        /// </summary>
        public static List<WeatherEffect> Effects(WeatherEffectsInput e)
        {
            var list = new List<WeatherEffect>();
            if (e == null) return list;
            foreach (var c in e.conditions ?? new List<string>())
                list.Add(new WeatherEffect(WeatherEffectKind.Condition, c == "ToxicFallout" || c == "VolcanicWinter" ? WeatherEffectLevel.Danger : WeatherEffectLevel.Soon, 0f, c));
            foreach (var d in e.disasters ?? new List<string>()) list.Add(new WeatherEffect(WeatherEffectKind.Disaster, WeatherEffectLevel.Danger, 0f, d));
            if (e.tooCold > 0) list.Add(new WeatherEffect(WeatherEffectKind.TooCold, WeatherEffectLevel.Danger, e.tooCold));
            if (e.tooHot > 0) list.Add(new WeatherEffect(WeatherEffectKind.TooHot, WeatherEffectLevel.Danger, e.tooHot));
            // A frost that strips plants says so whether or not the colony has fields (it reaches the wild plants and trees too);
            // the crops' growing only where the colony has fields in the open.
            if (e.temp <= e.cropMin + FrostFrom) list.Add(new WeatherEffect(WeatherEffectKind.Frost, e.fields ? WeatherEffectLevel.Danger : WeatherEffectLevel.Soon, e.temp <= e.cropMin + FrostAll ? 1f : 0f));
            else if (e.fields)
            {
                if (e.cropFactor <= 0f || e.temp <= e.cropMin || e.temp >= e.cropMax)
                    list.Add(new WeatherEffect(e.temp >= (e.cropMinOptimal + e.cropMaxOptimal) / 2f ? WeatherEffectKind.CropsHot : WeatherEffectKind.CropsCold, WeatherEffectLevel.Soon));
                else if (e.cropFactor < 0.99f) list.Add(new WeatherEffect(WeatherEffectKind.CropsSlow, WeatherEffectLevel.Neutral, e.cropFactor));
                else list.Add(new WeatherEffect(WeatherEffectKind.CropsGrow, WeatherEffectLevel.Good, e.cropFactor));
            }
            if (e.mood) list.Add(new WeatherEffect(WeatherEffectKind.Mood, e.moodOffset < 0f ? WeatherEffectLevel.Soon : WeatherEffectLevel.Good, e.moodOffset));
            if (e.snowWalkTicks > 0 || e.moveFactor < 0.99f) list.Add(new WeatherEffect(WeatherEffectKind.SlowWalk, WeatherEffectLevel.Neutral, e.snowWalkTicks > 0 ? e.snowWalkTicks : 0f));
            if (e.accuracy < 0.99f) list.Add(new WeatherEffect(WeatherEffectKind.Aim, WeatherEffectLevel.Neutral, e.accuracy));
            if (e.rainRate > 0.01f) list.Add(new WeatherEffect(WeatherEffectKind.FiresOut, WeatherEffectLevel.Good, e.snowRate >= 0.05f ? 1f : 0f));
            if (e.solar)
                list.Add(new WeatherEffect(WeatherEffectKind.Solar, e.skyGlow >= BrightFrom ? WeatherEffectLevel.Good : e.skyGlow >= DimBelow ? WeatherEffectLevel.Neutral : WeatherEffectLevel.Soon,
                    Math.Max(0f, Math.Min(1f, e.skyGlow))));
            if (e.turbines)
            {
                float share = TurbineShare(e.wind);
                list.Add(new WeatherEffect(WeatherEffectKind.Wind, share >= BrightFrom ? WeatherEffectLevel.Good : share >= DimBelow ? WeatherEffectLevel.Neutral : WeatherEffectLevel.Soon, share));
            }
            // Worst first; within a level, in the order above (a stable sort).
            var ordered = new List<WeatherEffect>(list.Count);
            for (int level = 0; level <= (int)WeatherEffectLevel.Good; level++)
                foreach (var x in list)
                    if ((int)x.level == level)
                        ordered.Add(x);
            return ordered;
        }

        /// <summary>The word key part a chip's words go by: its kind, and for some a way it reads ("CropsCold", "SolarDim", "FrostAll").</summary>
        public static string KeyOf(WeatherEffect e)
        {
            switch (e.kind)
            {
                case WeatherEffectKind.Frost: return e.value >= 1f ? "FrostAll" : "Frost";
                case WeatherEffectKind.FiresOut: return e.value >= 1f ? "FiresOutSnow" : "FiresOut";
                case WeatherEffectKind.Solar:
                case WeatherEffectKind.Wind:
                    return e.kind + (e.level == WeatherEffectLevel.Good ? "Full" : e.level == WeatherEffectLevel.Neutral ? "Dim" : "Little");
                case WeatherEffectKind.SlowWalk: return e.value > 0f ? "SlowWalkSnow" : "SlowWalk";
                default: return e.kind.ToString();
            }
        }
    }
}
