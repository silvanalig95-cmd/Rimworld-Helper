using System.Text;

namespace ColonyCouncil
{
    /// <summary>
    /// The small rules behind the colony's voice and memory that the review of 2 December 2026 set down
    /// (docs/review-voice-memory.md): who may speak, how many habit lines an hour, a thing named as a person writes it, and a
    /// memory's own words in a journal giving way to the happening's line. No game types, so Tools/Tests checks them.
    /// </summary>
    public static class VoiceMath
    {
        /// <summary>
        /// A line said over someone's head comes from someone awake, or from a sleeper only where the line is one said in
        /// sleep (the sleep talker's mumble).
        /// </summary>
        public static bool MaySpeak(bool awake, bool asleepToo) => awake || asleepToo;

        /// <summary>
        /// At most this many habit lines over heads in one hour on the map being looked at: with many colonists keeping
        /// habits, a dozen bubbles at the top of the hour are a crowd talking at once, not a habit noticed.
        /// </summary>
        public const int HabitBubblesPerHour = 2;

        /// <summary>
        /// A thing's name as a person writes it in a journal: without rich text (a quality's colour) and without what the
        /// game adds in brackets (its size, its quality, its wear): "wooden table (2x2) (good)" is "wooden table".
        /// </summary>
        public static string PlainThing(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            var sb = new StringBuilder(label.Length);
            int depth = 0;
            for (int i = 0; i < label.Length; i++)
            {
                char c = label[i];
                if (c == '<')
                {
                    int shut = label.IndexOf('>', i + 1);
                    if (shut > i)
                    {
                        i = shut;
                        continue;
                    }
                }
                if (c == '(')
                {
                    depth++;
                    continue;
                }
                if (c == ')' && depth > 0)
                {
                    depth--;
                    continue;
                }
                if (depth == 0) sb.Append(c);
            }
            // The spaces left where a bracket was taken out.
            string s = sb.ToString();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s.Trim();
        }

        /// <summary>
        /// A memory's own words written in the journal in place of a mood (a stand-in, Moods/RewardInstead.cs) give way to the
        /// line the happening that gave the memory writes itself, when that comes in the same moment (within
        /// <paramref name="within"/> ticks) and the stand-in is still the journal's last line: one happening, one line.
        /// </summary>
        public static bool StandInGivesWay(int standInTick, int now, bool standInIsLast, int within) =>
            standInIsLast && standInTick <= now && now - standInTick <= within;

        // ---------------- Quiet Wonders' effects at the colony's small moments ----------------

        /// <summary>Its bee: a few stir round the hive when the keeper tells the bees (Immersion/TellingBees.cs).</summary>
        public const string QwBee = "QW_Bee";

        /// <summary>Its lit snowflake: one catches on someone out in the first snow (Immersion/EventTouches.cs).</summary>
        public const string QwFlake = "QW_LitFlake";

        /// <summary>How many bees stir round the hive at the telling.</summary>
        public const int BeesAtTelling = 3;

        /// <summary>Every effect named here, for the tests (each must be Quiet Wonders' own in the player's mods).</summary>
        public static readonly string[] QwAll = { QwBee, QwFlake };
    }
}
