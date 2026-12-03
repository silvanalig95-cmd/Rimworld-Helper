using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure parts of how the council window's People pages and This week show what they track (the review of their looks,
    /// docs/ui-review/council-people.md, 3 December 2026): trust as a bar from the middle, strain as a bar with its bands'
    /// starts, a wish's patience as the share left, a personal story's stages as marks, how far a colonist's name carries as
    /// three marks, the colony's faiths as shares of one bar, the moods' sources as bars against the largest, a vendetta's debt
    /// as marks. No game types, so Tools/Tests can check them.
    /// </summary>
    public static class CouncilPeopleLooksMath
    {
        // ---------------- Trust: -100 to 100, from the middle ----------------

        public const float TrustLow = -100f, TrustHigh = 100f;

        /// <summary>Where a trust's fill starts and ends along its bar (0 to 1, the middle at a half): right of the middle above nothing, left below.</summary>
        public static void TrustSpan(float trust, out float from, out float to)
        {
            float t = Clamp(trust, TrustLow, TrustHigh) / (TrustHigh - TrustLow);
            from = t >= 0f ? 0.5f : 0.5f + t;
            to = t >= 0f ? 0.5f + t : 0.5f;
        }

        /// <summary>A week's move in trust is worth a mark beside the bar from this much (the table's sub line said it from 1 before).</summary>
        public const float TrendShownFrom = 1f;

        // ---------------- Strain: 0 to 100, its bands' starts as ticks ----------------

        /// <summary>Where strained, worn down and near breaking begin (HeartMath.BandStart; the tests hold them equal).</summary>
        public static readonly float[] StrainTicks = { 30f, 55f, 75f };

        public static float StrainFill(float strain) => Clamp(strain / 100f, 0f, 1f);

        // ---------------- A wish's patience ----------------

        /// <summary>The share of a wish's time still left (0 when it is past or has no time).</summary>
        public static float PatienceLeft(int ticksLeft, int total) => total <= 0 ? 0f : Clamp(ticksLeft / (float)total, 0f, 1f);

        // ---------------- A story's stages ----------------

        /// <summary>The most stage marks a cell shows; a longer story shows its marks smaller, never fewer.</summary>
        public const int StageMarksRoomy = 6;

        /// <summary>The size of one stage mark and the step between marks for a story of <paramref name="stages"/> in a width.</summary>
        public static void StageMarks(int stages, float width, out float size, out float step)
        {
            int n = Math.Max(1, stages);
            size = n <= StageMarksRoomy ? 7f : 5f;
            step = size + (n <= StageMarksRoomy ? 4f : 3f);
            // Never wider than the cell's half: the stage's name takes the rest. Closer first, down to marks just touching;
            // then smaller marks.
            float most = Math.Max(size, width * 0.5f);
            if ((n - 1) * step + size > most)
            {
                if (n > 1) step = Math.Max(size, (most - size) / (n - 1));
                if ((n - 1) * step + size > most)
                {
                    size = Math.Max(2f, most / n);
                    step = size;
                }
            }
        }

        // ---------------- How far a name carries ----------------

        /// <summary>The marks for how far a name carries: the next town, the region, the peoples in reach.</summary>
        public const int ReachMarks = 3;

        /// <summary>
        /// How many of the three marks are lit for a band: none while nobody outside knows the name, one for the next town, two
        /// for the region, three for the peoples in reach; the infamous are spoken of across the region (two, in the bad colour).
        /// </summary>
        public static int ReachLit(RenownBand band)
        {
            switch (band)
            {
                case RenownBand.Town: return 1;
                case RenownBand.Region: return 2;
                case RenownBand.Peoples: return 3;
                case RenownBand.Infamous: return 2;
                default: return 0;
            }
        }

        // ---------------- The colony's faiths as one bar ----------------

        /// <summary>Each faith's width along the bar by its believers, none narrower than <paramref name="least"/> while the bar has room for that.</summary>
        public static float[] Shares(IList<int> counts, float width, float least)
        {
            int n = counts?.Count ?? 0;
            var w = new float[n];
            if (n == 0 || width <= 0f) return w;
            float total = 0f;
            for (int i = 0; i < n; i++) total += Math.Max(0, counts[i]);
            if (total <= 0f) return w;
            if (least * n > width) least = width / n;
            // The narrow ones are raised to the least; the rest share what is left by their counts.
            var raised = new bool[n];
            float fixedW = 0f, rest = total;
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = 0; i < n; i++)
                {
                    if (raised[i]) continue;
                    float c = Math.Max(0, counts[i]);
                    if (rest > 0f && (width - fixedW) * c / rest < least)
                    {
                        raised[i] = true;
                        fixedW += least;
                        rest -= c;
                        changed = true;
                    }
                }
            }
            float left = Math.Max(0f, width - fixedW);
            for (int i = 0; i < n; i++)
                w[i] = raised[i] ? least : rest > 0f ? left * Math.Max(0, counts[i]) / rest : 0f;
            return w;
        }

        /// <summary>A faith's segment shows its icon when it is at least this wide.</summary>
        public const float ShareIconFrom = 22f;

        // ---------------- Where the moods come from ----------------

        /// <summary>A source's bar against the largest source's (0 to 1); the largest fills its half of the little bar.</summary>
        public static float SourceShare(float value, float widest) => widest <= 0f ? 0f : Clamp(Math.Abs(value) / widest, 0f, 1f);

        /// <summary>The largest source, by size either way (0 for none).</summary>
        public static float Widest(IEnumerable<float> values)
        {
            float w = 0f;
            if (values == null) return w;
            foreach (var v in values) w = Math.Max(w, Math.Abs(v));
            return w;
        }

        // ---------------- A vendetta's debt ----------------

        /// <summary>How many of a vendetta's marks are paid (never more than it takes to settle).</summary>
        public static int Paid(int kills, int toSettle) => Math.Max(0, Math.Min(kills, toSettle));

        // ---------------- This week's mood beside a name ----------------

        /// <summary>The small mood bar's width in a row of This week's How people are.</summary>
        public const float WeekMoodBar = 56f;

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
