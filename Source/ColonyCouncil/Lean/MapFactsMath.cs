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

        private static bool Long(int now, int at, int window) => at < 0 || at <= now && now - at >= window;
    }
}
