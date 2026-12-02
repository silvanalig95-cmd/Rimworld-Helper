namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects in diplomacy (Diplomacy/QWDiplomacy.cs; the player's rule since 29 November
    /// 2026, CLAUDE.md): which of its effects each moment shows and how many. The signal fire's smoke and embers, the race's
    /// stumble and the match's shots in dust, a contest's winner and the feast's champion in sparkles, the prize in a glint.
    /// </summary>
    public static class QWDiplomacyMath
    {
        /// <summary>The signal fire's smoke going up, and the embers from it.</summary>
        public const string SmokeThread = "QW_SmokeThread", Ember = "QW_Ember";
        /// <summary>A runner going down at the turn, and where a shot lands.</summary>
        public const string RunDust = "QW_RunDust", Dust = "QW_Dust";
        /// <summary>A contest won and the feast's champion named; the prize where it changes hands.</summary>
        public const string Sparkle = "QW_Sparkle", Glint = "QW_Glint";

        /// <summary>Every effect named here, for the tests (each must be Quiet Wonders' own in the player's mods).</summary>
        public static readonly string[] All = { SmokeThread, Ember, RunDust, Dust, Sparkle, Glint };

        /// <summary>How many of each a moment shows: a handful at most.</summary>
        public const int FireThreads = 3, FireEmbers = 3, StumbleDust = 2, ShotDust = 2, MissDust = 3, WinnerSparkles = 4, ChampionSparkles = 7, PrizeGlints = 3;

        /// <summary>A contest's winner gets a few sparkles, the feast's champion more.</summary>
        public static int Sparkles(bool champion) => champion ? ChampionSparkles : WinnerSparkles;

        /// <summary>A shot that misses throws up a little more dust than one that hits the mark.</summary>
        public static int ShotPuffs(bool hit) => hit ? ShotDust : MissDust;
    }
}
