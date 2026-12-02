namespace ColonyCouncil
{
    /// <summary>
    /// The rules of the subject's memory and of a question whose people are gone, without game types, so Tools/Tests can
    /// check them (Dilemmas/SubjectMemory.cs, DilemmaTracker.Resolve).
    /// </summary>
    public static class SubjectMemoryMath
    {
        /// <summary>The later of two ticks, -1 standing for never.</summary>
        public static int Later(int a, int b) => b > a ? b : a;

        /// <summary>
        /// Another of the group came at <paramref name="last"/> (-1: never), and this one waits <paramref name="days"/> after it:
        /// it still waits at <paramref name="now"/>. A time after now is another game's (one loaded since): no wait.
        /// </summary>
        public static bool Waits(int now, int last, float days, int ticksPerDay) =>
            last >= 0 && last <= now && days > 0f && now - last < days * ticksPerDay;
    }

    /// <summary>A council question whose A is gone by the answer: why it falls away, as the key of its message, or null when it stands.</summary>
    public static class DilemmaGoneMath
    {
        public const string Died = "CC_RQ2_Lapsed_Died";
        public const string Left = "CC_RQ2_Lapsed_Left";

        /// <summary>
        /// A died: it falls away. A was one of the colony when it was put (<paramref name="wasOurs"/>) and is not now: it falls away.
        /// Otherwise (A still here, or away from home with a caravan and still the colony's) it stands.
        /// </summary>
        public static string Key(bool dead, bool wasOurs, bool ours) => dead ? Died : wasOurs && !ours ? Left : null;
    }
}
