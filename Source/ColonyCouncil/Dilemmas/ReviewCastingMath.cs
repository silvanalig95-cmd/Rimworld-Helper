using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The review of how the council's questions, the events, camps and world events pick their people and their moment
    /// (docs/review-casting.md): the rules its fixes read, kept pure (no game types) for the tests.
    /// </summary>
    public static class ReviewCastingMath
    {
        /// <summary>
        /// One an event may name when it has no role of its own (the one who meets the visitors, hears the news, speaks for
        /// the colony): a grown-up, up and in their right mind, as a role's people are (DilemmaRole.Allows). Never a child,
        /// someone down in a sickbed after a raid, or someone in a mental break.
        /// </summary>
        public static bool MayBeNamed(bool juvenile, bool downed, bool broken) => !juvenile && !downed && !broken;

        /// <summary>
        /// Rimfolk's own jobs that walk one of the colony to the map's edge to set out as a caravan of their own: a season
        /// away or a far errand, an envoy or a ward to a town, the colony's rider with the post, the conscript, the rider
        /// after the thieves, the digger lent to the neighbours. Until they reach the edge they are still on the map, and away
        /// in all but name.
        /// </summary>
        public static readonly string[] SetOutJobs =
        {
            "Rimfolk_PEv2_SetOut", "Rimfolk_EnvoySetOut", "Rimfolk_WardSetOut", "Rimfolk_RiderSetOut", "Rimfolk_PeoplesF_ConscriptOut",
            "Rimfolk_PEv3_RideOut", "Rimfolk_Storyline_LentOut"
        };

        /// <summary>A job (by its defName) that is one of the colony setting out (<see cref="SetOutJobs"/>).</summary>
        public static bool SettingOut(string jobDef) => jobDef != null && Array.IndexOf(SetOutJobs, jobDef) >= 0;

        /// <summary>
        /// What an answer given already still owes the stores: <paramref name="amount"/> promised, <paramref name="done"/>
        /// of it handed over, <paramref name="inHand"/> of it in the carrier's hands on the way (off the shelves already).
        /// Never below nothing.
        /// </summary>
        public static int Owed(int amount, int done, int inHand) => Math.Max(0, amount - Math.Max(0, done) - Math.Max(0, inHand));

        /// <summary>What the stores hold that no answer given already has promised: never below nothing.</summary>
        public static int Free(int have, int promised) => Math.Max(0, have - Math.Max(0, promised));

        /// <summary>The answer can't be given: there's enough, but too much of it is promised.</summary>
        public const string Promised = "CC_RC_Promised";

        /// <summary>The answer can't be given: the stores hold too little.</summary>
        public const string Short = "CC_Dilemma_NotEnough";

        /// <summary>
        /// Why an answer that takes <paramref name="need"/> from the stores can't be given, as the key of its words, or null
        /// when it can: the stores hold too little (<see cref="Short"/>), or hold enough but some is promised to an errand or a
        /// courier of an answer given within the last hours and still to be taken (<see cref="Promised"/>).
        /// </summary>
        public static string Why(int have, int promised, int need)
        {
            if (Free(have, promised) >= need) return null;
            return have >= need ? Promised : Short;
        }

        // ---------------- The second part (docs/review-casting.md, "Second part") ----------------

        /// <summary>
        /// Raw food an answer held for a feast (<paramref name="units"/>) still to be cooked: all of it before the pot is on
        /// (<paramref name="perMeal"/> not known); once it is, at most what the <paramref name="meals"/> take, less the
        /// <paramref name="cooked"/> meals' share. Never below nothing.
        /// </summary>
        public static int FeastHeld(int units, int meals, int perMeal, int cooked)
        {
            if (units <= 0) return 0;
            if (perMeal <= 0) return units;
            return Owed(Math.Min(units, Math.Max(0, meals) * perMeal), Math.Max(0, cooked) * perMeal, 0);
        }

        /// <summary>
        /// An outsider read as a teen in the talk: under twenty years and not a child (Biotech's stage), as the colony's own are
        /// (Flavor.TagsFor). A child of eight was a teen.
        /// </summary>
        public static bool Teen(bool juvenile, float age) => !juvenile && age < 20f;

        /// <summary>The answer can't be given: B, whom it needs to walk, sit with someone or teach, died or left the colony since it was asked.</summary>
        public const string BGone = "CC_RC_BGone";

        /// <summary>
        /// B is gone by the answer: dead, or of the colony when the question was put (<paramref name="wasOurs"/>) and not now. One
        /// away with a caravan is still the colony's (DilemmaGoneMath, as for A).
        /// </summary>
        public static bool Gone(bool dead, bool wasOurs, bool ours) => DilemmaGoneMath.Key(dead, wasOurs, ours) != null;
    }
}
