using System;

namespace ColonyCouncil
{
    /// <summary>What one of the people staying on the map needs to buy (Visitors/NpcShop.cs).</summary>
    public enum BuyNeed
    {
        None,
        /// <summary>A meal: getting hungry, with no food of their own.</summary>
        Meal,
        /// <summary>A drink of an evening, with none of their own (a people whose ways allow it).</summary>
        Drink,
        /// <summary>Feed for one of their animals gone hungry, with none of their own.</summary>
        Feed
    }

    /// <summary>One person's needs as the shopping rules see them (NpcShop.FactsOf fills it).</summary>
    public sealed class ShopFacts
    {
        public int hour = 12;
        /// <summary>Their food need (0 to 1), and food of their own in their pack.</summary>
        public float food = 1f;
        public bool ownFood;
        public bool ownDrink, drugsAllowed = true;
        public bool child;
        /// <summary>One of their group's animals near them gone hungry; feed of their own in their pack.</summary>
        public bool hungryAnimal, ownFeed;
        /// <summary>A roll in [0, 1) for the evening's drink, so not everyone wants one every evening.</summary>
        public float roll = 0.5f;
    }

    /// <summary>
    /// The plain rules for what the people staying on the map buy from the colony when they need something (NPC mind 3, the
    /// player's go, 6 December 2026: "every NPC should be able to buy from the hospitality trading zone and also buy from my
    /// market as well. If it makes sense for them also, right? If they need the stuff"): a meal when they get hungry with no
    /// food of their own, feed for a hungry animal, a drink of an evening; from the colony's market stalls (RimMarket) or what
    /// lies in Hospitality's shopping area, paid in silver. And the camps' use of the
    /// colony's things (point 11): a seat at its tables, its games, its altar for those of its faith, free; its doctor paid
    /// for. No game types, so the tests can check them.
    /// </summary>
    public static class NpcShopMath
    {
        /// <summary>Getting hungry: below this they look for a meal to buy when they carry none.</summary>
        public const float MealBelow = 0.45f;

        /// <summary>The share of evenings one of them would like a drink with none of their own.</summary>
        public const float DrinkChance = 0.35f;

        /// <summary>
        /// What they need to buy now, the most pressing first: a meal when getting hungry, feed for a hungry animal, a drink of
        /// an evening (not every evening). A child buys nothing; the grown buy for them.
        /// </summary>
        public static BuyNeed NeedOf(ShopFacts f)
        {
            if (f == null || f.child) return BuyNeed.None;
            if (f.food < MealBelow && !f.ownFood) return BuyNeed.Meal;
            if (f.hungryAnimal && !f.ownFeed) return BuyNeed.Feed;
            if (f.hour >= 17 && f.hour < 23 && !f.ownDrink && f.drugsAllowed && f.roll < DrinkChance) return BuyNeed.Drink;
            return BuyNeed.None;
        }

        /// <summary>The kind of goods that meets the need, as the market's counter sorts them (VisitorTrade.FactsOf).</summary>
        public static TradeGoods GoodsOf(BuyNeed n)
        {
            switch (n)
            {
                case BuyNeed.Meal: return TradeGoods.Meal;
                case BuyNeed.Drink: return TradeGoods.Drink;
                case BuyNeed.Feed: return TradeGoods.Feed;
                default: return TradeGoods.None;
            }
        }

        /// <summary>The need a kind of goods meets, or None.</summary>
        public static BuyNeed NeedFor(TradeGoods g)
        {
            if ((g & TradeGoods.Meal) != 0) return BuyNeed.Meal;
            if ((g & TradeGoods.Feed) != 0) return BuyNeed.Feed;
            if ((g & TradeGoods.Drink) != 0) return BuyNeed.Drink;
            return BuyNeed.None;
        }

        /// <summary>How many to buy for the need: a meal, a drink; feed for their hungry animals, a few portions each.</summary>
        public static int HowMany(BuyNeed n, int hungryAnimals, int stack)
        {
            int want;
            switch (n)
            {
                case BuyNeed.Feed:
                    want = Math.Max(1, hungryAnimals) * FeedPerAnimal;
                    break;
                case BuyNeed.Meal:
                case BuyNeed.Drink:
                    want = 1;
                    break;
                default:
                    return 0;
            }
            return Math.Max(0, Math.Min(want, stack));
        }

        /// <summary>Portions of feed bought for each hungry animal (a hay bale, a portion of kibble: a little each).</summary>
        public const int FeedPerAnimal = 8;

        /// <summary>The price paid for what lies in Hospitality's shopping area: its worth, rounded up, a silver at least.</summary>
        public static int Price(float unitValue, int count) => count <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(Math.Max(0f, unitValue) * count));

        /// <summary>As many as they can pay for, up to what they want.</summary>
        public static int Affordable(int want, float unitValue, int silver)
        {
            if (want <= 0 || silver <= 0) return 0;
            if (unitValue <= 0f) return want;
            int n = want;
            while (n > 0 && Price(unitValue, n) > silver) n--;
            return n;
        }

        /// <summary>How far they go for it: about the colony, nearer for feed (their beasts wait where they are).</summary>
        public static float Reach(BuyNeed n) => n == BuyNeed.Feed ? 35f : 45f;

        // ---------------- The camps and the colony's things (point 11) ----------------

        /// <summary>The share of a camp's games and prayers had at the colony's (a free game, the altar of their faith) when there is one within reach.</summary>
        public const float ColonyGameChance = 0.35f, ColonyAltarChance = 0.5f;

        /// <summary>The share of a camp's meals eaten at a free seat at the colony's tables near them: more when they have no table of their own.</summary>
        public static float ColonyTableChance(bool ownTable) => ownTable ? 0.15f : 0.35f;

        /// <summary>How far from their camp they go for the colony's game, altar or table.</summary>
        public const float ColonyReach = 40f;

        /// <summary>
        /// What a camp pays for the colony's doctor: the medicine's worth and a fee by the doctor's skill (five silver at the
        /// least): the colony's care is paid for, as a doctor's is.
        /// </summary>
        public static int DoctorFee(float medicineValue, int skill) => Math.Max(5, (int)Math.Round(Math.Max(0f, medicineValue) + 4f + Math.Max(0, Math.Min(20, skill)) * 1.5f));

        /// <summary>Hours an ask for the colony's doctor stands before it is asked again.</summary>
        public const int DoctorAskHours = 12;
    }
}
