using System;
using System.Collections.Generic;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>What picture a time's pill shows (Story/Times/TimesShow.cs finds the game's own for each).</summary>
    public enum TimesPicture
    {
        /// <summary>A war: the people's icon in its colour.</summary>
        People,
        /// <summary>Things falling from the sky: what falls.</summary>
        Sky,
        /// <summary>A hard year of weather: the weather's own glyph.</summary>
        Weather,
        /// <summary>The beasts: the animal that rages, else the land's.</summary>
        Beast,
        /// <summary>A sickness: the medicine the colony would use.</summary>
        Sickness,
        /// <summary>Hard years: the harvest.</summary>
        Hunger,
        /// <summary>Good trade: silver.</summary>
        Plenty,
        /// <summary>The peoples rising and falling: the people of the world event that called it, else the region's mark.</summary>
        Peoples,
        /// <summary>A time of signs: only what people say, a star.</summary>
        Signs,
        /// <summary>The old powers: the strange.</summary>
        Strange,
        /// <summary>A quiet time.</summary>
        Quiet
    }

    /// <summary>How a stage's beginning is told: not at all, as a message now, or in the evening's colony news.</summary>
    public enum TimesTell
    {
        None,
        Message,
        News
    }

    /// <summary>One stretch of a time at one stage, in game ticks; stage -1 where an older save never wrote which.</summary>
    public struct TimeStretch
    {
        public int stage, from, to;

        public TimeStretch(int stage, int from, int to)
        {
            this.stage = stage;
            this.from = from;
            this.to = to;
        }

        public int Ticks => Math.Max(0, to - from);
    }

    /// <summary>One event a time kept to show beneath it: when, at which stage, which.</summary>
    public struct TimeCame
    {
        public int tick, stage;
        public string defName;
    }

    /// <summary>
    /// How the player sees the times (docs/the-times-proposals.md, C): in people's words, never a meter or a countdown. The
    /// pure rules: the tags the talk reads, which words go with which time and stage, when a stage's beginning is told,
    /// what a time keeps of the events that came, its stretches by stage, and the History page's small timeline laid out.
    /// </summary>
    public static class TimesShowMath
    {
        public const int TicksPerDay = 60000, TicksPerQuadrum = 15 * TicksPerDay, QuadrumsPerYear = 4;

        // ================= The tags the talk reads =================

        public const string TagPrefix = "time:";
        /// <summary>The time is about the speaker's own people (a war with them, their world event).</summary>
        public const string TheirsTag = "time:theirs";

        /// <summary>The time's own tag: time:war.</summary>
        public static string Tag(string key) => string.IsNullOrEmpty(key) ? null : TagPrefix + key;

        /// <summary>The time at its stage: time:war:heart (none for a stage it has no name for).</summary>
        public static string StageTag(string key, int stage)
        {
            string s = TimesMath.StageName(stage);
            return string.IsNullOrEmpty(key) || s == null ? null : TagPrefix + key + ":" + s;
        }

        /// <summary>Both tags of a time at its stage (the talk's lines name either).</summary>
        public static string[] Tags(string key, int stage)
        {
            string a = Tag(key), b = StageTag(key, stage);
            if (a == null) return new string[0];
            return b == null ? new[] { a } : new[] { a, b };
        }

        /// <summary>
        /// The tags of a time's story beside the time's and its stage's: its cause (time:beasts:madness), its turn once its
        /// heart has turned (time:war:turned), how it ended in its after (time:war:end:feud).
        /// </summary>
        public static string[] StoryTags(string key, int stage, string variant, bool turned, string ending)
        {
            var list = new List<string>(Tags(key, stage));
            if (list.Count == 0) return list.ToArray();
            string v = TimesStoryMath.VariantTag(key, variant), t = turned ? TimesStoryMath.TurnedTag(key) : null, e = TimesStoryMath.EndingTag(key, ending);
            if (v != null) list.Add(v);
            if (t != null) list.Add(t);
            if (e != null) list.Add(e);
            return list.ToArray();
        }

        /// <summary>Every tag the talk may name: each time, each at its stages (a quiet time only at its heart), and theirs.</summary>
        public static IEnumerable<string> AllTags
        {
            get
            {
                foreach (var k in TimesMath.Keys)
                {
                    yield return Tag(k);
                    foreach (int s in StagesOf(k)) yield return StageTag(k, s);
                }
                yield return TheirsTag;
            }
        }

        /// <summary>The stages a time has: a quiet time only its heart.</summary>
        public static int[] StagesOf(string key) => key == TimesMath.Quiet ? new[] { 1 } : new[] { 0, 1, 2 };

        // ================= The words =================

        /// <summary>The pill's short words: CC_Times_Pill_war_heart.</summary>
        public static string PillKey(string key, int stage) => "CC_Times_Pill_" + key + "_" + (TimesMath.StageName(Clamp(key, stage)) ?? TimesMath.Heart);

        /// <summary>What people say as a stage begins (a message, or the evening's news for its after): CC_Times_Tell_war_heart.</summary>
        public static string TellKey(string key, int stage) => "CC_Times_Tell_" + key + "_" + (TimesMath.StageName(Clamp(key, stage)) ?? TimesMath.Heart);

        /// <summary>The time's name on the timeline and in the Chronicle: CC_Times_Name_war.</summary>
        public static string NameKey(string key) => "CC_Times_Name_" + key;

        /// <summary>The time as the year letter lists it: CC_Times_Year_war.</summary>
        public static string YearKey(string key) => "CC_Times_Year_" + key;

        /// <summary>A stage's word on the timeline: CC_Times_Stage_heart (unknown for an older save's).</summary>
        public static string StageWordKey(int stage) => "CC_Times_Stage_" + (TimesMath.StageName(stage) ?? "unknown");

        /// <summary>Every keyed word a time needs, for the checks.</summary>
        public static IEnumerable<string> KeysFor(string key)
        {
            yield return NameKey(key);
            yield return YearKey(key);
            foreach (int s in StagesOf(key))
            {
                yield return PillKey(key, s);
                yield return TellKey(key, s);
            }
        }

        /// <summary>A quiet time has only its heart: any stage of it reads as the heart.</summary>
        private static int Clamp(string key, int stage) => key == TimesMath.Quiet ? 1 : stage;

        // ================= When a stage is told =================

        /// <summary>
        /// How a stage's beginning is told (C1: "a short message when a time begins and when it turns to its height"): a
        /// beginning, the turn to the heart and the passing into its after each a short message of its own (the player, 7
        /// December 2026: "a time passing into its after stage gets its own short message", with its ending's words);
        /// nothing for the same stage again or a step back (the arc's year turning).
        /// </summary>
        public static TimesTell Tell(int from, int to)
        {
            if (to < 0 || to > 2) return TimesTell.None;
            if (from >= 0 && to <= from) return TimesTell.None;
            return TimesTell.Message;
        }

        // ================= The colonists' talk =================

        /// <summary>A colonist's look brings the times now and then, not each hour (Immersion/StateSpeech.cs): the chance by stage.</summary>
        public static float SayChance(string key, int stage)
        {
            if (key == TimesMath.Quiet) return 0.12f;
            return stage == 1 ? 0.4f : stage == 0 ? 0.3f : stage == 2 ? 0.25f : 0f;
        }

        /// <summary>Its weight among what else is on a colonist's mind (a feeling 1.1 to 1.5, a story 0.9).</summary>
        public const float SayWeight = 0.7f;

        // ================= What came =================

        /// <summary>A time keeps this many of its own events to show beneath it, at most this many of one stage.</summary>
        public const int MaxCame = 6, CamePerStage = 2;

        public static string EncodeCame(int tick, int stage, string defName) =>
            tick.ToString(CultureInfo.InvariantCulture) + "|" + stage.ToString(CultureInfo.InvariantCulture) + "|" + (defName ?? "");

        public static bool DecodeCame(string s, out TimeCame c)
        {
            c = default;
            if (string.IsNullOrEmpty(s)) return false;
            var parts = s.Split('|');
            if (parts.Length != 3 || parts[2].Length == 0) return false;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out c.tick)) return false;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out c.stage)) return false;
            c.defName = parts[2];
            return true;
        }

        /// <summary>
        /// Keeps one of the time's own events to show beneath it: the same event once a stage, at most <see cref="CamePerStage"/>
        /// of a stage and <see cref="MaxCame"/> in all (the first of each stage: what opened it). Returns whether it was kept.
        /// </summary>
        public static bool Keep(List<string> came, int tick, int stage, string defName)
        {
            if (came == null || string.IsNullOrEmpty(defName) || came.Count >= MaxCame) return false;
            int ofStage = 0;
            foreach (var s in came)
            {
                if (!DecodeCame(s, out var c) || c.stage != stage) continue;
                if (c.defName == defName) return false;
                ofStage++;
            }
            if (ofStage >= CamePerStage) return false;
            came.Add(EncodeCame(tick, stage, defName));
            return true;
        }

        /// <summary>What shows beneath a time: up to <paramref name="max"/>, its heart's first, then by when they came.</summary>
        public static List<TimeCame> Beneath(IList<string> came, int max)
        {
            var all = new List<TimeCame>();
            if (came != null)
                foreach (var s in came)
                    if (DecodeCame(s, out var c))
                        all.Add(c);
            var picked = new List<TimeCame>();
            foreach (var c in all)
                if (c.stage == 1 && picked.Count < max)
                    picked.Add(c);
            foreach (var c in all)
                if (c.stage != 1 && picked.Count < max)
                    picked.Add(c);
            picked.Sort((a, b) => a.tick.CompareTo(b.tick));
            return picked;
        }

        // ================= Its stretches =================

        /// <summary>A stage begun at a tick, kept with the time (two numbers each: the stage, the tick).</summary>
        public static void Mark(List<int> marks, int stage, int tick)
        {
            if (marks == null || stage < 0) return;
            if (marks.Count >= 2 && marks[marks.Count - 2] == stage) return;
            // At most a stage's worth of marks a time; an arc that turns back and forth keeps its last ones.
            if (marks.Count >= 16) marks.RemoveRange(0, 2);
            marks.Add(stage);
            marks.Add(tick);
        }

        /// <summary>
        /// A time's stretches by stage, from its marks: what came before the first mark (an older save's time, begun before
        /// the marks were kept) is one stretch of no known stage. Empty stretches are left out.
        /// </summary>
        public static List<TimeStretch> Stretches(IList<int> marks, int start, int end)
        {
            var list = new List<TimeStretch>();
            if (end < start) end = start;
            int n = marks == null ? 0 : marks.Count / 2;
            int firstTick = n > 0 ? Math.Max(start, Math.Min(end, marks[1])) : end;
            if (n == 0 || firstTick > start) list.Add(new TimeStretch(-1, start, firstTick));
            for (int i = 0; i < n; i++)
            {
                int from = Math.Max(start, Math.Min(end, marks[i * 2 + 1]));
                int to = i + 1 < n ? Math.Max(start, Math.Min(end, marks[i * 2 + 3])) : end;
                if (to > from) list.Add(new TimeStretch(marks[i * 2], from, to));
            }
            list.RemoveAll(s => s.to <= s.from);
            if (list.Count == 0) list.Add(new TimeStretch(n > 0 ? marks[0] : -1, start, end));
            return list;
        }

        /// <summary>The ticks a time spent at a stage.</summary>
        public static int TicksAt(IList<TimeStretch> stretches, int stage)
        {
            int t = 0;
            if (stretches != null)
                foreach (var s in stretches)
                    if (s.stage == stage)
                        t += s.Ticks;
            return t;
        }

        /// <summary>
        /// The stage a time showed most of between two ticks (a season), the heart where it was there a day or more; -2 when it
        /// was not there at all, -1 for a stretch an older save never named.
        /// </summary>
        public static int StageWithin(IList<TimeStretch> stretches, int from, int to)
        {
            if (stretches == null) return -2;
            int best = -2, bestTicks = 0, heart = 0;
            var by = new Dictionary<int, int>();
            foreach (var s in stretches)
            {
                int a = Math.Max(from, s.from), b = Math.Min(to, s.to);
                if (b <= a) continue;
                by.TryGetValue(s.stage, out int had);
                by[s.stage] = had + (b - a);
                if (s.stage == 1) heart += b - a;
            }
            if (heart >= TicksPerDay) return 1;
            foreach (var kv in by)
                if (kv.Value > bestTicks || kv.Value == bestTicks && kv.Key == 1)
                {
                    best = kv.Key;
                    bestTicks = kv.Value;
                }
            return best;
        }

        // ================= Seasons =================

        /// <summary>The season (a quadrum) a tick falls in, counted from the world's first: by its local absolute tick.</summary>
        public static int SeasonIndex(long localAbs) => (int)Math.Floor(localAbs / (double)TicksPerQuadrum);

        /// <summary>A season's first local absolute tick.</summary>
        public static long SeasonStart(int season) => (long)season * TicksPerQuadrum;

        /// <summary>
        /// The season boundaries between two game ticks, as game ticks, for the timeline's marks: <paramref name="offset"/> is
        /// what turns a game tick into a local absolute one (the game's start and the home's longitude).
        /// </summary>
        public static List<int> SeasonMarks(int from, int to, long offset)
        {
            var list = new List<int>();
            if (to <= from) return list;
            int first = SeasonIndex(from + offset) + 1;
            for (int s = first; ; s++)
            {
                long game = SeasonStart(s) - offset;
                if (game >= to || list.Count > 400) break;
                if (game > from) list.Add((int)game);
            }
            return list;
        }

        // ================= The timeline =================

        /// <summary>The days the History page's timeline looks back (two of the colony's years), and a bar's least width.</summary>
        public const int WindowDays = 120;
        public const float MinBar = 14f, BarGap = 3f, MinSegment = 4f;

        /// <summary>Where the timeline starts: the window back from now, or the first time kept when that is later.</summary>
        public static int WindowFrom(int now, int firstStart)
        {
            int back = now - WindowDays * TicksPerDay;
            return firstStart >= 0 ? Math.Max(back, Math.Min(firstStart, now)) : back;
        }

        /// <summary>A tick's place along a track of <paramref name="width"/> between two ticks.</summary>
        public static float At(int tick, int from, int to, float width)
        {
            if (to <= from) return 0f;
            float f = (tick - from) / (float)(to - from);
            return Math.Max(0f, Math.Min(1f, f)) * width;
        }

        /// <summary>
        /// The times as bars along one track (oldest first, as given): each from its start to its end by the clock, at least
        /// <see cref="MinBar"/> wide, never over the one before (a gap between), pushed back from the end when the last runs
        /// over, and all made narrower alike when even that is not enough. Returns x and width for each.
        /// </summary>
        public static List<(float x, float w)> Bars(IList<(int start, int end)> spans, int from, int to, float width)
        {
            var bars = new List<(float x, float w)>();
            int n = spans?.Count ?? 0;
            if (n == 0 || width <= 0f) return bars;
            float min = MinBar, gap = BarGap;
            if (n * min + (n - 1) * gap > width)
            {
                gap = Math.Min(gap, width / (n * 4f));
                min = Math.Max(1f, (width - (n - 1) * gap) / n);
            }
            var xs = new float[n];
            var ws = new float[n];
            for (int i = 0; i < n; i++)
            {
                xs[i] = At(spans[i].start, from, to, width);
                ws[i] = Math.Max(min, At(spans[i].end, from, to, width) - xs[i]);
            }
            for (int i = 1; i < n; i++) xs[i] = Math.Max(xs[i], xs[i - 1] + ws[i - 1] + gap);
            if (xs[n - 1] + ws[n - 1] > width)
            {
                xs[n - 1] = width - ws[n - 1];
                for (int i = n - 2; i >= 0; i--) xs[i] = Math.Min(xs[i], xs[i + 1] - gap - ws[i]);
                if (xs[0] < 0f)
                {
                    // Too many to keep their own lengths: each its share, side by side.
                    float each = (width - (n - 1) * gap) / n;
                    for (int i = 0; i < n; i++)
                    {
                        xs[i] = i * (each + gap);
                        ws[i] = each;
                    }
                }
            }
            for (int i = 0; i < n; i++) bars.Add((xs[i], ws[i]));
            return bars;
        }

        /// <summary>A bar's stretches by stage as parts of it, each by its share of the time, none narrower than <see cref="MinSegment"/>.</summary>
        public static List<(int stage, float x, float w)> Segments(IList<TimeStretch> stretches, float x, float w)
        {
            var parts = new List<(int stage, float x, float w)>();
            if (stretches == null || stretches.Count == 0 || w <= 0f) return parts;
            long total = 0;
            foreach (var s in stretches) total += s.Ticks;
            int n = stretches.Count;
            float min = Math.Min(MinSegment, w / n);
            var widths = new float[n];
            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                widths[i] = total > 0 ? Math.Max(min, w * stretches[i].Ticks / (float)total) : w / n;
                sum += widths[i];
            }
            // Brought back to the bar's width, the narrow ones kept at their least.
            float over = sum - w;
            if (over > 0.01f)
            {
                float room = 0f;
                for (int i = 0; i < n; i++) room += Math.Max(0f, widths[i] - min);
                for (int i = 0; i < n && room > 0f; i++) widths[i] -= over * Math.Max(0f, widths[i] - min) / room;
            }
            float cx = x;
            for (int i = 0; i < n; i++)
            {
                parts.Add((stretches[i].stage, cx, widths[i]));
                cx += widths[i];
            }
            return parts;
        }

        /// <summary>Whole days, at least one, for a span of ticks.</summary>
        public static int Days(int ticks) => Math.Max(1, (int)Math.Round(ticks / (double)TicksPerDay));

        // ================= The weather's glyph =================

        /// <summary>
        /// The weather's own glyph for a condition (UI/Region/WeatherCharts.cs' icons, "Wx..."), by the words in its name, any
        /// mod's alike: cold, heat, drought, flood, storm, hail, wind, fog and ash, a flare, an eclipse; null for none known.
        /// </summary>
        public static string WeatherGlyph(string defName)
        {
            if (string.IsNullOrEmpty(defName)) return null;
            string n = defName.ToLowerInvariant();
            if (n.Contains("cold") || n.Contains("snow") || n.Contains("freez") || n.Contains("winter") || n.Contains("ice")) return "WxCold";
            if (n.Contains("heat") || n.Contains("hot")) return "WxHeat";
            if (n.Contains("drought") || n.Contains("dry")) return "WxNoRain";
            if (n.Contains("flood") || n.Contains("rain") || n.Contains("monsoon")) return "WxFlood";
            if (n.Contains("tornado")) return "WxTornado";
            if (n.Contains("hail")) return "WxHail";
            if (n.Contains("storm") || n.Contains("thunder") || n.Contains("lightning")) return "WxStorm";
            if (n.Contains("wind") || n.Contains("gale")) return "WxWind";
            if (n.Contains("fog") || n.Contains("ash") || n.Contains("toxic") || n.Contains("fallout") || n.Contains("dust") || n.Contains("smoke")) return "WxFog";
            if (n.Contains("flare") || n.Contains("solar")) return "WxSolar";
            if (n.Contains("eclipse") || n.Contains("dark")) return "WxMoon";
            if (n.Contains("quake")) return "WxQuake";
            return null;
        }

        /// <summary>The weather's glyph for a season when no condition names one: winter's cold, summer's heat, else storms.</summary>
        public static string SeasonGlyph(int quadrumOfYear, bool south)
        {
            int q = ((quadrumOfYear % 4) + 4) % 4;
            if (south) q = (q + 2) % 4;
            return q == 3 ? "WxCold" : q == 1 ? "WxHeat" : "WxStorm";
        }

        /// <summary>Which picture a time shows.</summary>
        public static TimesPicture PictureOf(string key)
        {
            switch (key)
            {
                case TimesMath.War: return TimesPicture.People;
                case TimesMath.Sky: return TimesPicture.Sky;
                case TimesMath.Weather: return TimesPicture.Weather;
                case TimesMath.Beasts: return TimesPicture.Beast;
                case TimesMath.Sickness: return TimesPicture.Sickness;
                case TimesMath.HardYears: return TimesPicture.Hunger;
                case TimesMath.Plenty: return TimesPicture.Plenty;
                case TimesMath.Peoples: return TimesPicture.Peoples;
                case TimesMath.Signs: return TimesPicture.Signs;
                case TimesMath.OldPowers: return TimesPicture.Strange;
                default: return TimesPicture.Quiet;
            }
        }

        /// <summary>A kept picture of a time (the beast that raged, the weather that came): "race:Warg", "wx:WxCold".</summary>
        public const string RacePrefix = "race:", WeatherPrefix = "wx:";
    }
}
