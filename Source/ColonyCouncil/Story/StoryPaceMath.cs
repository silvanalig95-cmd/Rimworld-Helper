using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of the storytellers' pace (Story/StoryPace.cs). The player, 28 November 2026: "could you please just
    /// increase the general event density of the game (all storytellers) by a little bit?". Every storyteller's events come
    /// a share more often: the everyday ones by the event density, threats by their own (as the game has them unless set).
    /// </summary>
    public static class StoryPaceMath
    {
        /// <summary>The settings' bounds and defaults: events a quarter more often, threats as the game has them.</summary>
        public const float Min = 0.5f, Max = 2f, EventsDefault = 1.25f, ThreatsDefault = 1f;

        public static float Clamp(float f) => float.IsNaN(f) ? 1f : f < Min ? Min : f > Max ? Max : f;

        /// <summary>A "once in so many days" made more often by <paramref name="f"/> (0 or less, "never", left as it is).</summary>
        public static float Mtb(float own, float f) => own <= 0f ? own : own / Clamp(f);

        /// <summary>A count (of events in a cycle, or a year) made more by <paramref name="f"/>.</summary>
        public static float Count(float own, float f) => own * Clamp(f);

        /// <summary>
        /// The fewest days between a part's events when its count is made more by <paramref name="f"/> (to at most
        /// <paramref name="maxNow"/> in <paramref name="onDays"/> days): its own while the larger count still fits by the game's
        /// own rule for a cycle (its spacing times its most events within nine tenths of its days on), else just close enough
        /// that it does, and never closer than its own over the factor (which always fits when its own did). Never further
        /// apart when the count is made less or left; 0 or less ("none") is left as it is; with no days on known, its own over
        /// the factor.
        /// </summary>
        public static float Spacing(float own, float f, float onDays, float maxNow)
        {
            float c = Clamp(f);
            if (own <= 0f || c <= 1f) return own;
            float fit = onDays > 0f && maxNow > 0f ? onDays * 0.9f / maxNow : 0f;
            return Math.Max(own / c, Math.Min(own, fit));
        }

        /// <summary>A part's days: a yearly count's is the game's year (its faction visits are spread over sixty days).</summary>
        public const float YearDays = 60f;

        /// <summary>
        /// The game's own rule for a cycle (its config check): its spacing times its most events stays within nine tenths of
        /// its days on.
        /// </summary>
        public static bool SpacingFits(float onDays, float spacing, float maxCount) => spacing <= 0f || spacing * maxCount <= onDays * 0.9f + 1e-4f;

        /// <summary>
        /// A storyteller that draws its events from one pool by category weights (the game's Randy): with threats a share
        /// <paramref name="threatShare"/> of its draws, its days between events scaled so the everyday events come
        /// <paramref name="events"/> times as often and the threats <paramref name="threats"/> times.
        /// </summary>
        public static float MixedMtb(float own, float threatShare, float events, float threats)
        {
            float s = Math.Max(0f, Math.Min(1f, float.IsNaN(threatShare) ? 0f : threatShare));
            float rate = s * Clamp(threats) + (1f - s) * Clamp(events);
            return own <= 0f || rate <= 0f ? own : own / rate;
        }

        /// <summary>A category's weight in such a pool: threats by their factor, the rest by theirs (the pool is shared out by weight).</summary>
        public static float MixedWeight(float own, bool threat, float events, float threats) => own * (threat ? Clamp(threats) : Clamp(events));

        /// <summary>
        /// A pool's share of threats by weight (its categories', or a way's named happenings by their events' categories):
        /// the threats' weight over the whole; 0 for an empty pool.
        /// </summary>
        public static float ThreatShare(float threatWeight, float allWeight) =>
            allWeight <= 0f || float.IsNaN(allWeight) || float.IsNaN(threatWeight) ? 0f : Math.Max(0f, Math.Min(1f, threatWeight / allWeight));
    }
}
