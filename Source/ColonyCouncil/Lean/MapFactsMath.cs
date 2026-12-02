namespace ColonyCouncil
{
    /// <summary>The pure part of the map's facts (Lean/MapFacts.cs): when a hostile has kept quiet.</summary>
    public static class MapFactsMath
    {
        /// <summary>
        /// A hostile has kept quiet: it hasn't attacked (<paramref name="lastAttack"/>) or gone for anyone
        /// (<paramref name="lastEngage"/>) in the last <paramref name="window"/> ticks. Never (the game's -99999) counts as
        /// quiet; a tick ahead of now (a load) counts as just now.
        /// </summary>
        public static bool Quiet(int now, int lastAttack, int lastEngage, int window) => Long(now, lastAttack, window) && Long(now, lastEngage, window);

        /// <summary>
        /// The colony's danger from the game's rating (0 none, 1 low, 2 high) and whether a hostile that doesn't keep away is
        /// on the map: the game's rating while one is; none while the only hostiles keep away. The game rates a group by its
        /// strength alone (high past 400 combat power) however far off it keeps, and a colonist hurt by anything at all in
        /// the last few seconds while they are there, so high with nothing coming for the colony is none too.
        /// </summary>
        public static int Danger(int gameRating, bool threat) => gameRating <= 0 || !threat ? 0 : gameRating;

        /// <summary>The threat flag is looked at again for a high rating when it is older than this (the game rates its danger every 101 ticks).</summary>
        public const int HighRecheckTicks = 100;

        private static bool Long(int now, int at, int window) => at < 0 || at <= now && now - at >= window;

        /// <summary>
        /// The colony's people worked out at <paramref name="at"/> (a tick), in frame <paramref name="atFrame"/>, with
        /// <paramref name="atCount"/> free colonists on the map, still hold now: the same tick and the same frame (a paused
        /// game keeps its tick, so a click made while paused is seen the next frame), and nobody has joined or left since.
        /// Never worked out (<see cref="Fresh.Never"/>) never holds.
        /// </summary>
        public static bool SameMoment(int at, int atFrame, int atCount, int now, int frame, int count) =>
            at != Fresh.Never && at == now && atFrame == frame && atCount == count;
    }
}
