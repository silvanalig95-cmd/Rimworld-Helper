using System;

namespace ColonyCouncil
{
    /// <summary>
    /// S14, the deserter (content round 10; StorylineDeserter.cs, docs/content-round-10-quests.md). A soldier who left the
    /// fighting force of a people at peace with the colony: 1. asks to stay a few days at the colony until the searchers stop
    /// looking; when the searchers come to the gate a card asks whether the colony hands them over, says nobody is here, or
    /// sends its best speaker to ask for a pardon. 2. Hidden, the deserter goes on after the stay, and their people, having
    /// heard, ask the colony to pay a fine for it. 3. Pardoned, or the fine paid, the deserter comes back and asks to join the
    /// colony. Handed over, found or refused, the searchers take the deserter home.
    /// </summary>
    public sealed class DeserterFlow : StorylineFlow
    {
        public const string Key = "deserter";

        public override string Kind => Key;

        public override int Number => 14;

        public override string[] Parts => new[] { "hide", "fine", "oath" };

        public override string[] Endings => new[] { "declined", "handedover", "taken", "harmed", "grudge", "joined", "wentaway", "gone", "faded" };

        public override string[] Outcomes(string part)
        {
            switch (part)
            {
                case "hide": return new[] { "handed", "hidden", "found", "pardoned", "refused", "harmed" };
                case "fine": return new[] { "paid", "unpaid" };
                case "oath": return new[] { "joined" };
            }
            return new string[0];
        }

        public override bool Failed(string outcome) => outcome == "found" || outcome == "harmed" || outcome == "unpaid";

        public override StorylineMath.Step Next(string part, string outcome, int times, float roll)
        {
            switch (part)
            {
                case "hide":
                    if (outcome == "handed") return End("handedover");
                    if (outcome == "found" || outcome == "refused") return End("taken");
                    if (outcome == "harmed") return End("harmed");
                    if (outcome == "hidden") return To("fine", 4f, 8f, "hidden");
                    if (outcome == "pardoned") return To("oath", 3f, 7f, "pardoned");
                    if (outcome == StorylineMath.Declined) return End("declined");
                    return End(StorylineMath.Faded);
                case "fine":
                    if (outcome == "paid") return To("oath", 2f, 5f, "paid");
                    if (outcome == "unpaid" || outcome == StorylineMath.Declined) return End("grudge");
                    return End(StorylineMath.Faded);
                case "oath":
                    if (outcome == "joined") return End("joined");
                    if (outcome == StorylineMath.Declined) return End("wentaway");
                    return End(StorylineMath.Faded);
            }
            return End(StorylineMath.Faded);
        }

        public override bool EndingHasLetter(string ending) => ending == "grudge" || ending == "wentaway" || ending == StorylineMath.Gone;

        // ================= The numbers =================

        /// <summary>Days the deserter stays, once they come; the searchers come to the gate this far into the stay.</summary>
        public const float StayMinDays = 3f, StayMaxDays = 4f, SearchersMinDays = 0.6f, SearchersMaxDays = 1.4f;

        /// <summary>The searchers: an officer and one or two others.</summary>
        public static int Searchers(float roll) => 2 + Clamp((int)Math.Floor(Safe(roll) * 2f), 0, 1);

        /// <summary>Hours the searchers look round the colony when told nobody is here, and wait at the gate for the colony's speaker.</summary>
        public const float LookHours = 3f, WaitHours = 8f;

        /// <summary>
        /// The searchers find the deserter all the same when told nobody is here: less often the better the colony's speaker
        /// (Social), from a little over half down to one in six.
        /// </summary>
        public static float FoundChance(int social) => Clamp(0.55f - 0.025f * Clamp(social, 0, 20), 0.15f, 0.55f);

        /// <summary>
        /// The officer grants a pardon to the colony's speaker: likelier the better the speaker (Social) and the better the
        /// colony stands with their people (goodwill, -100 to 100), from one in ten to six in seven.
        /// </summary>
        public static float PardonChance(int social, int goodwill) => Clamp(0.2f + 0.03f * Clamp(social, 0, 20) + Clamp(goodwill, -100, 100) / 200f, 0.1f, 0.85f);

        /// <summary>What the speaker learns from the talk at the gate (experience in Social, about an hour's worth of the game's own).</summary>
        public const float PleaXp = 600f;

        /// <summary>What the officer pays for a deserter handed over, before their age and the colony's wealth (silver).</summary>
        public const float RewardMin = 120f, RewardMax = 220f;

        public static int Reward(int age, bool empire, float wealth, float roll)
        {
            float r = Clamp(Safe(roll), 0f, 1f);
            float w = Clamp(wealth, 0.6f, 2f);
            return HomeQuestsMath.Tens(Math.Max(30f, (RewardMin + (RewardMax - RewardMin) * r) * HomeQuestsMath.AgeFactor(age, empire) * w));
        }

        /// <summary>The fine for hiding them: half as much again as the reward for handing them over.</summary>
        public static int Fine(int reward) => Math.Max(50, StorylineMath.Round10(Math.Max(0, reward) * 1.5f));

        /// <summary>Days to have the fine ready for their people to collect, once agreed.</summary>
        public const float FineMinDays = 4f, FineMaxDays = 6f;

        /// <summary>Goodwill: handed over, found out hiding them, a pardon given, the fine paid, the fine refused.</summary>
        public const int HandedGoodwill = 8, FoundGoodwill = -12, PardonGoodwill = 2, PaidGoodwill = 6, GrudgeGoodwill = -15;

        /// <summary>Hours from the colony's yes until the deserter comes back to the gate to join.</summary>
        public const float OathComeMinHours = 6f, OathComeMaxHours = 18f;
    }
}
