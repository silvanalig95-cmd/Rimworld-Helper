using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules the review of content round 14 put right (docs/review-round-14.md), without game types, so Tools/Tests checks
    /// them: who is still owed an hour for prayer, which role of the faith may be offered, what counts as a soft drink for the
    /// feast and how many batches make the cups, and which drug policy is theirs but for drink.
    /// </summary>
    public static class RR14Math
    {
        // ---------------- An hour for prayer (R14-E2) ----------------

        /// <summary>The timetable's hours off work an evening hour of prayer may already be (the game's recreation, Royalty's meditation).</summary>
        public static readonly string[] OffHours = { "Joy", "Meditate" };

        /// <summary>
        /// They already have an hour off work among the evening's prayer hours (one an answer gave them, or the player's own), read
        /// from their timetable's assignments at those hours: the event asks no second hour of them.
        /// </summary>
        public static bool EveningHourKept(IEnumerable<string> assignments) => assignments != null && assignments.Any(a => a != null && OffHours.Contains(a));

        // ---------------- A role of the faith left empty (R14-E4) ----------------

        /// <summary>
        /// A role is offered only while the game holds it active (enough believers of the faith in the colony): a role named while
        /// it is inactive gives none of its powers, which the card promises.
        /// </summary>
        public static bool RoleOffered(bool empty, bool active, int fit) => active && R14Math.RoleOpen(empty, fit);

        // ---------------- A brew for the feast (R14-E7) ----------------

        /// <summary>
        /// A drink without alcohol to make for the feast: a fluid (never a dessert the game files as a social drug, as Vanilla
        /// Cooking Expanded's are), one a teetotaler may have, never made from people (Vanilla Brewing Expanded's cannibal coffee).
        /// </summary>
        public static bool SoftDrink(bool fluid, bool teetotaler, bool fromPeople) => fluid && teetotaler && !fromPeople;

        /// <summary>How many times the bill is done to make at least the cups wanted, when one batch makes <paramref name="perBatch"/>.</summary>
        public static int Batches(int cups, int perBatch)
        {
            if (cups <= 0) return 0;
            int per = Math.Max(1, perBatch);
            return (cups + per - 1) / per;
        }

        // ---------------- Going to bed drunk (R14-E8) ----------------

        /// <summary>One drug's line in a drug policy: for pleasure, for a habit, on a schedule and how often.</summary>
        public struct DrugEntry
        {
            public bool joy, addiction, scheduled;
            public float days;

            public DrugEntry(bool joy, bool addiction, bool scheduled, float days)
            {
                this.joy = joy;
                this.addiction = addiction;
                this.scheduled = scheduled;
                this.days = days;
            }
        }

        /// <summary>
        /// Another policy's line is the same as theirs but for drink: for a drink, never for pleasure and otherwise as theirs (a habit
        /// still fed, a schedule kept as it was); for anything else exactly as theirs. Only a policy alike in every line may stand in
        /// for "theirs with no drink for pleasure".
        /// </summary>
        public static bool SameButDrink(bool drink, DrugEntry theirs, DrugEntry other)
        {
            if (other.addiction != theirs.addiction || other.scheduled != theirs.scheduled) return false;
            if (theirs.scheduled && Math.Abs(other.days - theirs.days) > 0.001f) return false;
            return drink ? !other.joy : other.joy == theirs.joy;
        }
    }
}
