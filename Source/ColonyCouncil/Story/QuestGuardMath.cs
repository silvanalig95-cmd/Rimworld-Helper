namespace ColonyCouncil
{
    /// <summary>The pure part of the quest guard (Story/QuestGuard.cs): a quest's words that the game couldn't resolve.</summary>
    public static class QuestGuardMath
    {
        /// <summary>
        /// The game's grammar marks words it couldn't resolve with "ERR" and the rule it missed in brackets ("ERR: Shelter for
        /// [lodgerIndef]"): such a name or description means the quest came out broken.
        /// </summary>
        public static bool Broken(string name, string description) => Unresolved(name) || Unresolved(description);

        private static bool Unresolved(string s) => !string.IsNullOrEmpty(s) && s.TrimStart().StartsWith("ERR", System.StringComparison.Ordinal);
    }
}
