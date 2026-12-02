using System;

namespace ColonyCouncil
{
    /// <summary>
    /// S13, the master's last work (content round 10; StorylineMaster.cs, docs/content-round-10-quests.md). An old master
    /// carver of a neighbouring people (the artisans' first): 1. asks to work some days at the colony's art bench and carve one
    /// last piece, the colony's carvers watching and learning beside them; at the end a card asks whether the piece stays with
    /// the colony or goes to their people's hall. 2. With someone of the colony taught, the master asks to see a piece of that
    /// carver's own, good or better, and pays its worth. 3. A season later the master, who has put the chisel down for good,
    /// comes once more with one or two of their people and a last small piece for the colony (their people alone when the
    /// master can no longer travel), and they spend the evening at the colony. Nobody taught, or nothing made, the master
    /// simply goes home.
    /// </summary>
    public sealed class MasterFlow : StorylineFlow
    {
        public const string Key = "master";

        public override string Kind => Key;

        public override int Number => 13;

        public override string[] Parts => new[] { "stay", "test", "legacy" };

        public override string[] Endings => new[] { "declined", "harmed", "parted", "refused", "heir", "remembered", "gone", "faded" };

        /// <summary>
        /// The stay ends with how much the colony's carvers learned (taught, watched, alone; the card's answer is a flag, kept
        /// or sent), the test with how good the piece was, the legacy as the pupil's heir or as a friend remembered.
        /// </summary>
        public override string[] Outcomes(string part)
        {
            switch (part)
            {
                case "stay": return new[] { "taught", "watched", "alone", "harmed" };
                case "test": return new[] { "fine", "good", "none" };
                case "legacy": return new[] { "heir", "remembered" };
            }
            return new string[0];
        }

        public override bool Failed(string outcome) => outcome == "harmed" || outcome == "none";

        public override StorylineMath.Step Next(string part, string outcome, int times, float roll)
        {
            switch (part)
            {
                case "stay":
                    if (outcome == "taught" || outcome == "watched") return To("test", 5f, 10f, outcome);
                    if (outcome == "alone") return End("parted", 1f, 3f);
                    if (outcome == "harmed") return End("harmed");
                    if (outcome == StorylineMath.Declined) return End("declined");
                    return End(StorylineMath.Faded);
                case "test":
                    // The piece seen: a season later word comes of the master.
                    if (outcome == "fine" || outcome == "good") return To("legacy", StorylineMath.SeasonDays, StorylineMath.SeasonDays + 5f, outcome, true);
                    if (outcome == "none" || outcome == StorylineMath.Declined) return End("parted", 1f, 3f);
                    return End(StorylineMath.Faded);
                case "legacy":
                    if (outcome == "heir") return End("heir");
                    if (outcome == "remembered") return End("remembered");
                    if (outcome == StorylineMath.Declined) return End("refused");
                    return End(StorylineMath.Faded);
            }
            return End(StorylineMath.Faded);
        }

        public override bool EndingHasLetter(string ending) => ending == "parted" || ending == "refused" || ending == StorylineMath.Gone;

        // ================= The numbers =================

        /// <summary>Days the master stays, once they come.</summary>
        public const float StayMinDays = 3f, StayMaxDays = 4f;

        /// <summary>Hours the master carves each day, between these hours of the clock.</summary>
        public const float CarveHoursPerDay = 4f;

        public const int CarveFrom = 8, CarveTo = 17;

        /// <summary>Experience a tick of watching and helping the master gives a carver (Artistic, through the game's own learning).</summary>
        public const float WatchXpPerTick = 0.09f;

        /// <summary>Hours of watching in all (any of the colony's carvers) for taught, and for watched.</summary>
        public const float TaughtHours = 6f, WatchedHours = 2f;

        /// <summary>How much the colony's carvers learned from the master's stay: taught, watched or alone.</summary>
        public static string Teaching(float hours) => hours >= TaughtHours ? "taught" : hours >= WatchedHours ? "watched" : "alone";

        /// <summary>The master's piece: excellent, a masterwork one time in three.</summary>
        public const float MasterworkChance = 1f / 3f;

        /// <summary>Days to make the piece the master asks to see.</summary>
        public const float TestMinDays = 8f, TestMaxDays = 10f;

        /// <summary>The piece's quality (the game's own: 2 normal, 3 good, 4 excellent): fine is excellent or better, good is good.</summary>
        public static string TestOutcome(int quality) => quality >= 4 ? "fine" : quality >= 3 ? "good" : "none";

        /// <summary>What they pay for the pupil's piece: its worth, and a quarter more for a fine one.</summary>
        public static int TestPay(float worth, bool fine) => Math.Max(30, StorylineMath.Round10(Safe(worth) * (fine ? 1.25f : 1f)));

        /// <summary>
        /// The last visit ends as the pupil's heirship only when the pupil's piece was a fine one and the master came; with the
        /// master no longer able to travel, their people's visit is one of remembering.
        /// </summary>
        public static bool Heir(bool finePiece, bool masterAway) => finePiece && !masterAway;

        /// <summary>The people who bring the master's legacy and keep the evening of remembering: two or three.</summary>
        public static int Mourners(float roll) => 2 + Clamp((int)Math.Floor(Safe(roll) * 2f), 0, 1);

        /// <summary>Goodwill: the master's stay kept, the piece sent to their hall, the pupil's piece, the evening of remembering.</summary>
        public const int StayGoodwill = 8, SentGoodwill = 12, TestGoodwill = 8, LegacyGoodwill = 10, RefusedGoodwill = -6;
    }
}
