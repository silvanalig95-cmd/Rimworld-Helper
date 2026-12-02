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

        /// <summary>
        /// "ERR" on its own at the start ("ERR: ...", "ERR [x]", or nothing more): the grammar's mark. A word that only begins
        /// with those letters in capitals ("ERRANT KNIGHT", a mod's shouted title) is a name, not the mark.
        /// </summary>
        private static bool Unresolved(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            var t = s.TrimStart();
            return t.StartsWith("ERR", System.StringComparison.Ordinal) && (t.Length == 3 || !char.IsLetterOrDigit(t[3]));
        }
    }
}
