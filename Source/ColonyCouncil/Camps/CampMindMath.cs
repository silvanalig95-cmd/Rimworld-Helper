using System;

namespace ColonyCouncil
{
    /// <summary>What a camp sees it is short of when it takes stock (CampMind.cs), the most pressing first.</summary>
    public enum CampNeed
    {
        None,
        /// <summary>Food for the rest of their stay and the road.</summary>
        Food,
        /// <summary>One of their own hurt and not yet tended.</summary>
        Tend,
        /// <summary>Their goods lying on the ground.</summary>
        Store,

        // Give and take (NPC mind 4, Camps/NpcGiveTake*.cs; the words in NpcGiveTakeMath.WhyKey).

        /// <summary>Firewood running short for their fires.</summary>
        Wood,
        /// <summary>Something of theirs gone bad, to burn at their fire.</summary>
        Burn,
        /// <summary>Saplings planted where trees were cut, before they go.</summary>
        Sapling,
        /// <summary>The colony's harvest, which they offered to help bring in.</summary>
        Help,
        /// <summary>Their goods with no room on a shelf: a store going up for them.</summary>
        Room
    }

    /// <summary>A place on the land worth a look (CampTrips.cs).</summary>
    public enum CampPlace
    {
        None,
        /// <summary>A cave under the mountain's thick rock.</summary>
        Cave,
        /// <summary>Something old left on the land: an ancient machine, a wreck, a casket.</summary>
        Ruin,
        /// <summary>A steam geyser.</summary>
        Geyser,
        /// <summary>An old or strange tree: an anima tree, a gauranlen tree, a polux or archean tree, a harbinger tree.</summary>
        Tree,
        /// <summary>The water's edge: a lake, a river, the sea.</summary>
        Water
    }

    /// <summary>What one of them sets off to do on their own, away from the camp (CampTrips.cs).</summary>
    public enum CampTripKind
    {
        None,
        /// <summary>A look at a place on the land: a cave, ruins, a geyser, an old tree.</summary>
        Explore,
        /// <summary>A wild animal of the land they want for their own, tamed.</summary>
        Tame
    }

    /// <summary>
    /// A camp's mind (the player, 5 December 2026: "that their action should make kind of sense", "they think about stuff
    /// like that or analyze the situation"): the counts it takes stock by each hour, and what each count calls for. Pure
    /// numbers, for the tests.
    /// </summary>
    public static class CampMindMath
    {
        // ---------------- Food ----------------

        /// <summary>Meals a grown person eats in a day (about 1.6 of nutrition at 0.9 a meal), and a child.</summary>
        public const float MealsPerAdultDay = 1.8f, MealsPerChildDay = 1f;

        /// <summary>The raw food in a meal as their cook makes it (Camp.Cooked: half a meal's nutrition of raw food).</summary>
        public const float RawPerMeal = 0.5f;

        /// <summary>The meals they have: carried, cooked and lying at the fire, their dried provisions, and their raw food as meals.</summary>
        public static float Meals(int carried, int lying, int provisions, float rawNutrition) =>
            Math.Max(0, carried) + Math.Max(0, lying) + Math.Max(0, provisions) + Math.Max(0f, rawNutrition) / RawPerMeal;

        /// <summary>The days their food lasts them all (99 for nobody to feed).</summary>
        public static float FoodDays(float meals, int adults, int children)
        {
            float per = Math.Max(0, adults) * MealsPerAdultDay + Math.Max(0, children) * MealsPerChildDay;
            return per <= 0f ? 99f : Math.Max(0f, meals) / per;
        }

        /// <summary>The food they want in hand: the rest of their stay and a day for the road, at least a day and at most three.</summary>
        public static float FoodWanted(float daysLeft) => Math.Min(3f, Math.Max(1f, daysLeft + 1f));

        /// <summary>How short of food they are: 0 with what they want in hand, 1 with nothing.</summary>
        public static float FoodUrgency(float days, float daysLeft)
        {
            float want = FoodWanted(daysLeft);
            return Clamp01((want - days) / want);
        }

        /// <summary>A third short: someone goes for food before their own choice; two thirds: two of them (three from six hands).</summary>
        public const float FoodOneGoes = 0.34f, FoodTwoGo = 0.67f;

        /// <summary>How many of them go out for food at once before anything they'd choose: none while it's only a little short.</summary>
        public static int FoodHands(float urgency, int hands)
        {
            if (hands <= 0 || urgency < FoodOneGoes) return 0;
            int n = urgency >= FoodTwoGo ? (hands >= 6 ? 3 : 2) : 1;
            return Math.Min(hands, n);
        }

        /// <summary>The day's catches, hunts or gatherings more for the food they're short of (by the mouths to feed).</summary>
        public static int FoodWorkMore(float urgency, int mouths) =>
            urgency < FoodOneGoes || mouths <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(urgency * mouths / 2f));

        /// <summary>The food work they try, by what they're best at: the work with the best skill first, a hunt before a catch before gathering when even.</summary>
        public static CampLabour[] FoodOrder(int hunt, int fish, int gather)
        {
            var order = new[] { CampLabour.Hunt, CampLabour.Fish, CampLabour.Gather };
            var skill = new[] { hunt, fish, gather };
            // A stable sort of three: the higher skill first, the set order kept between equals; one who can't do a work (-1) tries it last.
            for (int i = 1; i < 3; i++)
                for (int j = i; j > 0 && skill[j] > skill[j - 1]; j--)
                {
                    (skill[j], skill[j - 1]) = (skill[j - 1], skill[j]);
                    (order[j], order[j - 1]) = (order[j - 1], order[j]);
                }
            return order;
        }

        // ---------------- Their own hurt ----------------

        /// <summary>Their healer: a grown one of them who can doctor, the best at it.</summary>
        public const int HealerMinSkill = 2;

        // ---------------- The grove by their camp ----------------

        /// <summary>The share of the trees within their reach they have felled over their stay.</summary>
        public static float Thinned(int felled, int standing) => felled <= 0 ? 0f : felled / (float)(felled + Math.Max(0, standing));

        /// <summary>
        /// How much of the day's felling they still do (the player, 5 December 2026: "oh, I have cut a bunch of trees nearby,
        /// now maybe I'm going to slow down a bit"): all of it until a sixth is felled, less as the grove thins, a quarter once
        /// a third is gone.
        /// </summary>
        public static float ChopFactor(float thinned)
        {
            if (thinned <= ThinStarts) return 1f;
            if (thinned >= ThinMost) return 0.25f;
            return 1f - 0.75f * (thinned - ThinStarts) / (ThinMost - ThinStarts);
        }

        public const float ThinStarts = 0.16f, ThinMost = 0.34f;

        /// <summary>They say once that the grove has thinned and they'll fell less: once a fifth is gone.</summary>
        public static bool NoticesThinned(float thinned, bool told) => !told && thinned >= 0.2f;

        /// <summary>The day's felling after the grove's thinning, at least one tree while any was planned and the grove isn't bare.</summary>
        public static int ChopsAfter(int planned, float thinned)
        {
            if (planned <= 0) return 0;
            return Math.Max(thinned >= 0.6f ? 0 : 1, (int)Math.Round(planned * ChopFactor(thinned)));
        }

        // ---------------- Why ----------------

        /// <summary>The words' key for why someone is at a need's work ("the camp has food for a day"); null for none.</summary>
        public static string WhyKey(CampNeed need, float foodDays)
        {
            switch (need)
            {
                case CampNeed.Food: return foodDays < 0.5f ? "CC_CampMind_Why_NoFood" : foodDays < 1.5f ? "CC_CampMind_Why_FoodDay" : "CC_CampMind_Why_FoodDays";
                case CampNeed.Tend: return "CC_CampMind_Why_Tend";
                case CampNeed.Store: return "CC_CampMind_Why_Store";
                default: return null;
            }
        }

        /// <summary>The chance one of them says what they're setting off to do (the player: "it doesn't have to trigger that every single time").</summary>
        public const float SaysChance = 0.3f;

        // ---------------- Trips ----------------

        /// <summary>Trips a camp makes in a day, on average, once it has settled: one every two days or so.</summary>
        public const float TripsPerDay = 0.5f;

        /// <summary>The hours of the day a trip may start in (the morning to early afternoon), and the chance each such hour.</summary>
        public const int TripHoursADay = 6, TripFirstHour = 8;

        /// <summary>A trip may start this hour of the map's day.</summary>
        public static bool TripHour(int hour) => hour >= TripFirstHour && hour < TripFirstHour + TripHoursADay;

        /// <summary>A trip not done by then is given up (half a day), and they come back.</summary>
        public const int TripMostTicks = 30000;

        public static float TripChanceHour(float daysHere, bool living, bool settingUp, bool tense, bool threat, int hands)
        {
            if (!living || settingUp || tense || threat || hands < 2 || daysHere < 0.4f) return 0f;
            return TripsPerDay / TripHoursADay;
        }

        /// <summary>Places a camp keeps in mind as looked at, the newest.</summary>
        public const int ExploredMost = 8;

        /// <summary>How far a trip may go from their fire: past the camp's ground, and not across the whole land.</summary>
        public const float TripNear = 22f, TripFar = 120f;

        /// <summary>How much a place draws them: a cave or a strange tree most, the water's edge least.</summary>
        public static float PlaceWeight(CampPlace place)
        {
            switch (place)
            {
                case CampPlace.Cave: return 1.3f;
                case CampPlace.Tree: return 1.3f;
                case CampPlace.Ruin: return 1f;
                case CampPlace.Geyser: return 0.8f;
                case CampPlace.Water: return 0.5f;
                default: return 0f;
            }
        }

        /// <summary>A place already looked at: within this many cells of one they went to.</summary>
        public const float SeenWithin = 10f;

        /// <summary>The kind of trip one of them is drawn to: a tame for one good with animals and an animal worth it, else a look round.</summary>
        public static CampTripKind TripFor(int animalsSkill, bool animalsPassion, bool beastThere, int tamesSoFar, double roll)
        {
            bool tamer = beastThere && tamesSoFar < TamesMost && (animalsSkill >= TameSkillMin || (animalsPassion && animalsSkill >= TameSkillMin - 2));
            if (tamer && roll < 0.6) return CampTripKind.Tame;
            return CampTripKind.Explore;
        }

        /// <summary>How much one of them is drawn to go off on their own: the loner and the restless more, the lazy and the busy less.</summary>
        public static float TripPull(int social, int industry, bool trader, bool child, int animalsSkill)
        {
            if (child || trader) return 0f;
            float x = 1f;
            if (social < 0) x *= 1.6f;
            if (industry < 0) x *= 0.6f;
            if (industry > 0) x *= 1.15f;
            x *= 1f + 0.03f * Math.Max(0, animalsSkill);
            return x;
        }

        // ---------------- Taming ----------------

        /// <summary>The handling skill a tamer needs, a stay's tames at most, and the tries in one go.</summary>
        public const int TameSkillMin = 5, TamesMost = 1, TriesAGo = 6, GoesMost = 2;

        /// <summary>
        /// An animal of the land worth taming for them: tameable by their tamer's skill, not a predator that hunts people, and
        /// something out of the common run (worth 150 silver or more, or one of only two of its kind on the land).
        /// </summary>
        public static bool TameWorthy(float value, int ofItsKind, bool huntsPeople, float wildness, float minSkill, int tamerSkill)
        {
            if (huntsPeople || wildness >= 1f || tamerSkill < minSkill) return false;
            return value >= 150f || ofItsKind <= 2;
        }

        /// <summary>
        /// The chance of one try: the game's own odds (the tamer's taming chance by the animal's wildness factor, as for the
        /// colony's tamers), at least 2% and at most 95%.
        /// </summary>
        public static float TameChance(float tameStat, float wildnessFactor)
        {
            float x = (float.IsNaN(tameStat) ? 0f : tameStat) * (float.IsNaN(wildnessFactor) ? 0f : wildnessFactor);
            return Math.Max(0.02f, Math.Min(0.95f, x));
        }

        /// <summary>
        /// A failed try sometimes ends with the animal turning on the tamer (the game's own chance for its kind, at most one
        /// in five a try); they keep at it otherwise.
        /// </summary>
        public static float TurnsChance(float manhunterOnTameFail) => Math.Min(0.2f, Clamp01(manhunterOnTameFail));

        // ---------------- A cave ----------------

        /// <summary>A look round a cave now and then ends with a fall: a bruise or a cut, shown (harm at the game's rate).</summary>
        public const float CaveFallChance = 0.04f;

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
