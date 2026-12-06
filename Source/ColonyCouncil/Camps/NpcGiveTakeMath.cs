using System;

namespace ColonyCouncil
{
    /// <summary>
    /// How much the people staying on the map do on the colony's land (the setting "Their mark on our land", NPC mind 4):
    /// how much they take from it each day and how often the greedy or desperate take from the colony.
    /// </summary>
    public enum NpcMark
    {
        /// <summary>Half as much from the land, and nobody takes from the colony.</summary>
        Light,
        /// <summary>As the land's share has it.</summary>
        Usual,
        /// <summary>Half again as much from the land, and a theft a little more often.</summary>
        Much
    }

    /// <summary>How a camp short of firewood gets more (NpcGiveTake.cs): the first way open to them, in this order.</summary>
    public enum WoodWay
    {
        None,
        /// <summary>The grove by their camp still stands: the day's felling is raised, within the land's share.</summary>
        FellMore,
        /// <summary>Old wood on the land: a burned tree or an old stump dug out for the fire.</summary>
        Deadwood,
        /// <summary>The grove by their camp is thinned: a tree further out, past the trees they have cut.</summary>
        FarTree,
        /// <summary>Nothing of their own left to try: they ask to buy wood from the colony.</summary>
        Buy
    }

    /// <summary>What becomes of what a camp can't carry away when it goes (NpcGiveTakeTidy.cs).</summary>
    public enum SurplusFate
    {
        /// <summary>It fits in their packs.</summary>
        Take,
        /// <summary>Left for the colony at the camp's edge, said so (food they can't carry; anything, from a camp warm to the colony).</summary>
        Gift,
        /// <summary>Offered to the colony for silver before they go.</summary>
        Sell,
        /// <summary>Left lying, anyone's, as before.</summary>
        Leave
    }

    /// <summary>
    /// Give and take (NPC mind 4, the player's go of 6 December 2026: "Sometimes the Lord giveth, sometimes the Lord taketh
    /// away"): a fair mark on the land (the firewood they burn against what they have, the game they have thinned, saplings
    /// planted where trees were cut), less clutter (what has gone bad burned at their fire, what they can't carry given,
    /// sold or left), and help both ways (hands at a fire, a harvest, a raid for the brave; food or medicine asked of the
    /// colony; a rare theft). Pure numbers, for the tests.
    /// </summary>
    public static class NpcGiveTakeMath
    {
        // ---------------- The mark (G 21) ----------------

        /// <summary>What the setting does to how much they take from the land each day (at Much, never beyond the land's share: AtMark).</summary>
        public static float MarkFactor(NpcMark m) => m == NpcMark.Light ? 0.5f : m == NpcMark.Much ? 1.5f : 1f;

        /// <summary>
        /// The day's count of a land work at the mark: the planned count times the factor, the fraction a chance by
        /// <paramref name="roll"/> (0 to 1); unchanged at Usual. Never below none.
        /// </summary>
        public static int AtMark(int planned, float factor, double roll)
        {
            if (planned <= 0) return 0;
            if (Math.Abs(factor - 1f) < 0.001f) return planned;
            float x = planned * Math.Max(0f, factor);
            int whole = (int)Math.Floor(x);
            if (roll < x - whole) whole++;
            return whole;
        }

        /// <summary>
        /// The day's count at the mark, held to the land's fair share for the day (<paramref name="share"/>, -1 for none): at
        /// Much they take more than their needs call for, but never beyond the share (the player's answer of 6 December 2026,
        /// "Stay within the fair share"); a count already over it (their wood's own need) is never cut by the mark.
        /// </summary>
        public static int AtMark(int planned, float factor, double roll, int share)
        {
            int n = AtMark(planned, factor, roll);
            if (share < 0 || n <= planned) return n;
            return Math.Max(planned, Math.Min(n, share));
        }

        // ---------------- Firewood (C, point 9) ----------------

        /// <summary>The logs they put on a fire each time they build it up (Camp.FireTended).</summary>
        public const float LogsPerFill = 3f;

        /// <summary>
        /// The logs a fire of theirs takes in a day, their way of feeding it (a few logs each time it is built up, as often as
        /// it burns down): its burning in a day over what it holds, by the logs a fill takes; a quarter of a log at the least.
        /// </summary>
        public static float LogsADay(float burnPerDay, float capacity)
        {
            if (capacity <= 0f || burnPerDay <= 0f) return 0f;
            return Math.Max(0.25f, burnPerDay / capacity * LogsPerFill);
        }

        /// <summary>The days their logs last their fires (99 with no fire to feed).</summary>
        public static float WoodDays(int logs, float logsADay) => logsADay <= 0f ? 99f : Math.Max(0, logs) / logsADay;

        /// <summary>The firewood they want in hand: the rest of their stay, a day at least and two at most (none is carried on the road).</summary>
        public static float WoodWanted(float daysLeft) => Math.Min(2f, Math.Max(1f, daysLeft));

        /// <summary>How short of firewood they are: 0 with what they want in hand, 1 with none.</summary>
        public static float WoodUrgency(float days, float daysLeft)
        {
            float want = WoodWanted(daysLeft);
            return Clamp01((want - days) / want);
        }

        /// <summary>A third short: they see to it.</summary>
        public const float WoodShort = 0.34f;

        /// <summary>Hours short with no way of their own before they ask to buy wood of the colony.</summary>
        public const int BuyAfterHours = 6;

        /// <summary>
        /// The way they get the firewood they're short of: the near grove while it isn't thinned and the land's share allows;
        /// else old wood on the land (a burned tree, an old stump); else a tree further out (never past a boundary the colony
        /// set them); else, once short for <see cref="BuyAfterHours"/> with nothing of their own to try, buying from the
        /// colony (once a day, if the colony has wood to spare).
        /// </summary>
        public static WoodWay WayFor(float urgency, float thinned, bool shareLeft, bool deadwood, bool farTree, bool boundary, int hoursShort, bool colonyHasWood,
            bool askedToday)
        {
            if (urgency < WoodShort) return WoodWay.None;
            if (thinned < CampMindMath.ThinStarts && shareLeft) return WoodWay.FellMore;
            if (deadwood) return WoodWay.Deadwood;
            if (farTree && !boundary) return WoodWay.FarTree;
            if (hoursShort >= BuyAfterHours && colonyHasWood && !askedToday) return WoodWay.Buy;
            return WoodWay.None;
        }

        /// <summary>Trees more the day's felling is raised by when short of firewood: one, two when badly short.</summary>
        public static int FellsMore(float urgency) => urgency < WoodShort ? 0 : urgency >= 0.67f ? 2 : 1;

        /// <summary>Trees further out they fell in a day at most, and over a stay.</summary>
        public const int FarTreesADay = 1, FarTreesStay = 4;

        /// <summary>How far out a tree past their grove may be: beyond their work's reach, never across the land.</summary>
        public const float FarReach = 42f;

        /// <summary>The logs old wood gives: a burned tree's charred trunk, an old stump dug out.</summary>
        public static int DeadwoodLogs(bool burned) => burned ? 6 : 4;

        /// <summary>Old wood dug out in a day at most.</summary>
        public const int DeadwoodADay = 3;

        /// <summary>The logs they ask to buy: their want and a day more, in fives, ten at least and fifty at most.</summary>
        public static int WoodToBuy(float logsADay, int have, float daysLeft)
        {
            float want = Math.Max(0f, logsADay) * (WoodWanted(daysLeft) + 1f) - Math.Max(0, have);
            int n = (int)Math.Ceiling(Math.Max(0f, want) / 5f) * 5;
            return Math.Min(50, Math.Max(10, n));
        }

        /// <summary>What they pay for the wood: its worth, in fives, five at least.</summary>
        public static int WoodPrice(int count, float unitValue) =>
            count <= 0 ? 0 : Math.Max(5, (int)Math.Round(count * Math.Max(0f, unitValue) / 5f, MidpointRounding.AwayFromZero) * 5);

        // ---------------- Game grown scarce (C, point 9) ----------------

        /// <summary>The share of the land's fair game they have hunted over their stay.</summary>
        public static float GameThinned(int hunted, int left) => hunted <= 0 ? 0f : hunted / (float)(hunted + Math.Max(0, left));

        /// <summary>Their hunting slows once a fifth of the game is gone, and stops at half.</summary>
        public const float GameStarts = 0.2f, GameStops = 0.5f;

        /// <summary>How much of the day's hunting they still do as the game thins: all of it, less, none at half.</summary>
        public static float HuntFactor(float thinned)
        {
            if (thinned <= GameStarts) return 1f;
            if (thinned >= GameStops) return 0f;
            return 1f - (thinned - GameStarts) / (GameStops - GameStarts);
        }

        /// <summary>The day's hunts after the game's thinning (the morning's count, and the cap on a hunt for food).</summary>
        public static int HuntsAfter(int planned, float thinned) => planned <= 0 ? 0 : (int)Math.Round(planned * HuntFactor(thinned), MidpointRounding.AwayFromZero);

        /// <summary>They say once that the game has grown scarce, and fish instead: once a quarter is gone.</summary>
        public static bool NoticesGame(float thinned, bool told, int hunted) => !told && hunted >= 2 && thinned >= 0.25f;

        /// <summary>Catches more in a day while short of food with the game thinned (the hunts they no longer make).</summary>
        public static int FishMore(int huntsDropped, float foodUrgency) => foodUrgency < CampMindMath.FoodOneGoes ? 0 : Math.Max(0, huntsDropped) + 1;

        // ---------------- Saplings before they go (C, point 9) ----------------

        /// <summary>
        /// The chance a camp plants saplings where trees were cut before it goes in its own time, by its ways: a people whose
        /// faith holds trees dear or one of them who cares for the land (an ecologist) always; a people who leave no trace
        /// most often; a tribe now and then; anyone else never. Only after felling two trees or more.
        /// </summary>
        public static float PlantChance(bool treeWays, bool ecologist, bool noTrace, bool tribal, int felled)
        {
            if (felled < 2) return 0f;
            if (treeWays || ecologist) return 1f;
            if (noTrace) return 0.6f;
            return tribal ? 0.35f : 0f;
        }

        /// <summary>The saplings they plant: one for every two trees felled, six at most, as many as there are spots.</summary>
        public static int Saplings(int felled, int spots) => Math.Max(0, Math.Min(SaplingsMost, Math.Min((felled + 1) / 2, spots)));

        public const int SaplingsMost = 6;

        /// <summary>Planting begins on the last day of the stay, with this little left, by day.</summary>
        public const float PlantFromDaysLeft = 0.6f;

        /// <summary>A sapling's growth when set in the ground.</summary>
        public const float SaplingGrowth = 0.08f;

        // ---------------- What has gone bad, burned at their fire (C, point 10) ----------------

        /// <summary>
        /// Something of theirs goes on their fire (<paramref name="rotStage"/>: 0 fresh, 1 rotting, 2 dried out): rotting food
        /// and the bodies of their kills gone bad, and dried-out remains; a careless camp burns only a body rotting by its fire.
        /// </summary>
        public static bool Burns(int rotStage, bool corpse, CampTidy tidy)
        {
            if (rotStage <= 0) return false;
            if (tidy == CampTidy.Careless) return corpse && rotStage == 1;
            return true;
        }

        /// <summary>Things burned at their fire in a day at most.</summary>
        public const int BurnsADay = 6;

        // ---------------- What they can't carry (C, point 10) ----------------

        /// <summary>
        /// What of each stack their bearers can't carry, the stacks in the order they are packed (food and medicine first,
        /// then the most worth for its weight): each taken while the room left holds it, the rest left. Weightless things
        /// always go.
        /// </summary>
        public static int[] Uncarried(float[] massEach, int[] counts, float room)
        {
            int n = Math.Min(massEach?.Length ?? 0, counts?.Length ?? 0);
            var left = new int[n];
            float free = Math.Max(0f, room);
            for (int i = 0; i < n; i++)
            {
                int c = Math.Max(0, counts[i]);
                if (massEach[i] <= 0.001f)
                {
                    left[i] = 0;
                    continue;
                }
                int take = Math.Min(c, (int)Math.Floor(free / massEach[i] + 1e-4f));
                free -= take * massEach[i];
                left[i] = c - take;
            }
            return left;
        }

        /// <summary>
        /// What becomes of a stack they can't carry: food is left for the colony; something worth selling is offered to it
        /// when the whole lot is worth <see cref="SaleFrom"/> and the colony has the silver; else a camp warm to the colony
        /// leaves it as a gift, and any other leaves it lying. What has gone bad goes on their fire beforehand, never here.
        /// </summary>
        public static SurplusFate FateOf(bool food, float lotValue, bool colonyCanPay, bool warm)
        {
            if (food) return SurplusFate.Gift;
            if (lotValue >= SaleFrom && colonyCanPay) return SurplusFate.Sell;
            return warm ? SurplusFate.Gift : SurplusFate.Leave;
        }

        /// <summary>A lot worth less than this isn't worth a word about selling.</summary>
        public const float SaleFrom = 40f;

        /// <summary>The price they ask for what they can't carry: half its worth (they'd leave it otherwise), in tens, ten at least.</summary>
        public static int SalePrice(float value) => value <= 0f ? 0 : Math.Max(10, (int)Math.Round(value * 0.5f / 10f, MidpointRounding.AwayFromZero) * 10);

        /// <summary>The goods they can't carry are looked at once, on the last day, with this little left.</summary>
        public const float SurplusFromDaysLeft = 0.75f;

        // ---------------- Hands offered (C, point 12) ----------------

        /// <summary>A fire in the open this near their fire (or a visitor) is one they run to.</summary>
        public const float FireReach = 45f, VisitorFireReach = 30f;

        /// <summary>
        /// How many of them run to a fire: none from a camp at odds with the colony or sour with it, nor while the cowards are
        /// most of them; one, two from four hands, one more with a brave one among them; never more than are able.
        /// </summary>
        public static int FireHands(int able, int brave, int cowards, float tension, bool atOdds)
        {
            if (atOdds || able <= 0 || tension >= 70f || cowards * 2 > able) return 0;
            int n = able >= 4 ? 2 : 1;
            if (brave > 0) n++;
            return Math.Min(able - Math.Min(cowards, able), Math.Min(3, n));
        }

        /// <summary>
        /// A camp offers to help bring in the colony's harvest: the colony's growers behind with a ripe crop, two hands at
        /// least, a settled day, not sour with the colony, and warm to it (time spent together, a kind one, a hard worker);
        /// never the reapers who come for it, and once a stay.
        /// </summary>
        public static bool OffersHarvest(bool behind, int hands, float daysHere, float tension, int warmth, bool kind, bool industrious, bool reapers, bool offered)
        {
            if (!behind || reapers || offered || hands < 2 || daysHere < 1f || tension >= 35f) return false;
            return warmth >= 3 || kind || industrious;
        }

        /// <summary>The chance each morning a camp that would offers.</summary>
        public const float HarvestOfferChance = 0.5f;

        /// <summary>Their hands at the colony's harvest, and the hours they give it.</summary>
        public const int HarvestHands = 2, HarvestHours = 8;

        /// <summary>
        /// The chance a camp stands with the colony against raiders rather than leave (a raid for the brave): only with a brave
        /// one among them who is armed, and not while cowards are half of them or they're sour with the colony; more for a
        /// second brave one and the more time spent together.
        /// </summary>
        public static float BraveChance(int brave, int cowards, int armed, int hands, float tension, int warmth)
        {
            if (brave <= 0 || armed <= 0 || hands <= 0 || tension >= 50f || cowards * 2 >= hands) return 0f;
            float x = 0.35f * Math.Min(2, brave) + Math.Min(0.3f, 0.05f * Math.Max(0, warmth));
            return Math.Min(0.8f, x);
        }

        // ---------------- Help asked (C, point 12) ----------------

        /// <summary>They ask the colony for food once this short of it, for this many hours on end.</summary>
        public const float AskFoodFrom = 0.67f;
        public const int AskFoodAfterHours = 6;

        /// <summary>They ask for food: badly short for a while with their own work not enough, once a stay, the colony having it.</summary>
        public static bool AsksFood(float urgency, int hoursShort, bool askedBefore, int colonyMeals, int want) =>
            !askedBefore && urgency >= AskFoodFrom && hoursShort >= AskFoodAfterHours && want > 0 && colonyMeals >= want;

        /// <summary>The meals they ask for: a day's for all of them, three at least and twenty at most.</summary>
        public static int MealsToAsk(int adults, int children) =>
            Math.Min(20, Math.Max(3, (int)Math.Ceiling(Math.Max(0, adults) * CampMindMath.MealsPerAdultDay + Math.Max(0, children) * CampMindMath.MealsPerChildDay)));

        /// <summary>They ask for medicine: one of theirs hurt with none of their own, once a stay, the colony having it.</summary>
        public static bool AsksMedicine(int hurt, bool ownMedicine, int colonyMedicine, bool askedBefore, int want) =>
            !askedBefore && hurt > 0 && !ownMedicine && want > 0 && colonyMedicine >= want;

        /// <summary>The medicine they ask for: one for each hurt and one more, four at most.</summary>
        public static int MedicineToAsk(int hurt) => Math.Min(4, Math.Max(0, hurt) + 1);

        // ---------------- A rare theft (C, point 12) ----------------

        /// <summary>The chance a day of a theft: a greedy one, a kleptomaniac, or a camp desperate for food.</summary>
        public const float GreedyADay = 0.025f, KleptoADay = 0.05f, DesperateADay = 0.08f;

        /// <summary>
        /// The chance this hour of a theft from the colony's stores: once a stay at most, not in the first half day, none at a
        /// light mark; by the likeliest among them (the desperate, a kleptomaniac, the greedy). The same at Much as at Usual
        /// (the player's answer of 6 December 2026, "Stay within the fair share").
        /// </summary>
        public static float TheftChanceHour(bool greedy, bool klepto, bool desperate, NpcMark mark, float daysHere, bool stoleBefore)
        {
            if (stoleBefore || daysHere < 0.5f || mark == NpcMark.Light) return 0f;
            float day = 0f;
            if (desperate) day = Math.Max(day, DesperateADay);
            if (klepto) day = Math.Max(day, KleptoADay);
            if (greedy) day = Math.Max(day, GreedyADay);
            return day / 24f;
        }

        /// <summary>Desperate: badly short of food, out of it or turned down when they asked.</summary>
        public static bool Desperate(float foodUrgency, bool refusedFood) => foodUrgency >= 0.9f || (refusedFood && foodUrgency >= AskFoodFrom);

        /// <summary>The most a theft takes, in silver's worth: a little.</summary>
        public const float TheftWorthMost = 40f;

        /// <summary>How many of a stack a theft takes: as many as are worth no more than <see cref="TheftWorthMost"/>, one at least, and never the whole of a big stack.</summary>
        public static int TheftCount(int stack, float unitValue)
        {
            if (stack <= 0) return 0;
            int byWorth = unitValue <= 0.01f ? stack : (int)Math.Floor(TheftWorthMost / unitValue);
            int n = Math.Max(1, Math.Min(stack, byWorth));
            return stack >= 4 ? Math.Min(n, Math.Max(1, stack / 2)) : n;
        }

        // ---------------- Why ----------------

        /// <summary>The words' key for why someone is at one of these needs' work; null for any other need.</summary>
        public static string WhyKey(CampNeed need)
        {
            switch (need)
            {
                case CampNeed.Wood: return "CC_GiveTake_Why_Wood";
                case CampNeed.Burn: return "CC_GiveTake_Why_Burn";
                case CampNeed.Sapling: return "CC_GiveTake_Why_Sapling";
                case CampNeed.Help: return "CC_GiveTake_Why_Help";
                case CampNeed.Room: return "CC_GiveTake_Why_Room";
                default: return null;
            }
        }

        /// <summary>The chance one of them says what they're off to do (as CampMindMath.SaysChance: now and then, not each time).</summary>
        public const float SaysChance = 0.3f;

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
