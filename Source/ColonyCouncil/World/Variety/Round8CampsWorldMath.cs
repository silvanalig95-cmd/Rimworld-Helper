using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of the content round's eighth part, its camps and world events (docs/content-round-8-camps-world.md,
    /// R8C-C1 to R8C-W6; Camps/CampRound8.cs, World/Variety/WorldRound8.cs): when each comes, how long its work takes and
    /// what it comes to. No game types, so Tools/Tests checks them.
    /// </summary>
    public static class R8CMath
    {
        // ================= The camps =================

        /// <summary>The working hours of the camps' work for the colony (a well dug, paths cleared, timber felled).</summary>
        public static bool WorkHour(int hour) => hour >= 8 && hour < 18;

        // ---------------- R8C-C1. Mahouts ----------------

        /// <summary>The logs their timber comes to: what the keepers fell near their camp for the colony.</summary>
        public const int TimberLogs = 60;

        /// <summary>
        /// The mahouts come with their elephant where it can live in the season, on jungle land or land whose own wild animals
        /// include an elephant (the warm grass country).
        /// </summary>
        public static bool MahoutsFit(bool elephantCanLive, bool jungle, bool elephantWildHere) => elephantCanLive && (jungle || elephantWildHere);

        /// <summary>The elephant is taken to bathe only at water this near their camp (cells); else it is worked by the picket.</summary>
        public const float BatheReach = 30f;

        // ---------------- R8C-C2. Well-diggers ----------------

        /// <summary>
        /// The well-diggers come to dry land: the desert, a dry season or a drought year of the land's own climate, or while the
        /// region's drought runs; never while it is raining.
        /// </summary>
        public static bool WellFits(bool desert, bool drySeason, bool droughtYear, bool droughtRegion, bool raining) =>
            !raining && (desert || drySeason || droughtYear || droughtRegion);

        /// <summary>Spells of digging (each about an hour, one of them at a time) before the colony's well stands.</summary>
        public const int DigTurns = 6;

        /// <summary>A water hole where no well can be built: this many cells of shallow water.</summary>
        public const int HoleCells = 2;

        /// <summary>The well's spot: open ground this far at most beyond the edge of the colony's home ground (cells).</summary>
        public const float SiteBeyondHome = 6f;

        /// <summary>The colony's well is dug only while they stay: after this long with nobody at it, it is given up.</summary>
        public const float DigWaitDays = 1.5f;

        // ---------------- R8C-C3. Snow crew ----------------

        /// <summary>Snow this deep on open ground near the colony brings them; less in a snowy or a hard cold season of the land's climate.</summary>
        public const float SnowDeep = 0.35f, SnowDeepInSnowySeason = 0.2f;

        public static bool SnowFits(float snow, float temp, bool snowySeason) => temp < 0f && snow >= (snowySeason ? SnowDeepInSnowySeason : SnowDeep);

        /// <summary>Snow at least this deep on a cell is worth their shovels.</summary>
        public const float ClearFrom = 0.2f;

        /// <summary>The colony's paths: at most this many cells cleared for the fee, and at most this many of them at it at once.</summary>
        public const int ClearMost = 150, Shovellers = 3;

        /// <summary>Cells cleared round their own camp each day, the snow off their own ground.</summary>
        public const int OwnGround = 12;

        // ---------------- R8C-C4. Beach-seiners ----------------

        /// <summary>The evening haul, once a day.</summary>
        public static bool HaulHour(int hour) => hour >= 17 && hour <= 19;

        /// <summary>The fish one evening's haul brings in: 12 to 24.</summary>
        public static int Catch(float roll) => 12 + Clamp((int)Math.Floor(Clamp01(roll) * 13f), 0, 12);

        /// <summary>With the colony's hands on the rope the haul is half again as big, and half of it is the colony's.</summary>
        public const float HelpedHaul = 1.5f;

        public static int Share(int haul) => Math.Max(1, haul / 2);

        /// <summary>A basket of their catch, bought.</summary>
        public const int Basket = 20;

        /// <summary>They wade out with the net only by day, two of them at most.</summary>
        public static bool NetHour(int hour) => hour >= 7 && hour < 16;

        // ---------------- R8C-C5. Horse-breakers ----------------

        /// <summary>The hours one of theirs works one of the colony's animals (counted while at it) before it has learned a step.</summary>
        public const float SchoolHours = 2f;

        /// <summary>How long they wait for the animal to be brought before they give the fee back.</summary>
        public const float SchoolWaitDays = 0.5f;

        /// <summary>Steps of training two hours with them come to: two from a breaker good with animals (Animals 10 or more), else one.</summary>
        public static int Steps(int trainerAnimals) => trainerAnimals >= 10 ? 2 : 1;

        // ================= The world events =================

        /// <summary>R8C-W1: the share of the whale, by the colony's means and the people's: salted meat, or rendered oil as fuel where both are past the old ages.</summary>
        public static string WhaleShare(bool colonyLowtech, bool theirLowtech) => colonyLowtech || theirLowtech ? "Pemmican" : "Chemfuel";

        public static int WhaleShareCount(string def) => def == "Chemfuel" ? 40 : 60;

        /// <summary>R8C-W1: the price of the share, about two thirds of its worth, in tens.</summary>
        public static int WhalePrice(float worth) => Tens(worth * 0.65f);

        /// <summary>R8C-W4: a pair sold, and one of the kind kept at least.</summary>
        public const int StockPair = 2, StockKeep = 1;

        public static bool StockSpare(int ofKind) => ofKind >= StockPair + StockKeep;

        /// <summary>R8C-W4: what the herders pay for the pair: a fifth over their worth, in tens (they need them).</summary>
        public static int StockPrice(float worthEach, int n) => Tens(worthEach * n * 1.2f);

        /// <summary>R8C-W6: the beasts of the forest that come onto the colony's land to feed: four to seven.</summary>
        public static int ForestBeasts(float roll) => 4 + Clamp((int)Math.Floor(Clamp01(roll) * 4f), 0, 3);

        /// <summary>R8C-W6: berries and fruit bought in baskets, or brought home by the colony's picker.</summary>
        public const int FruitBought = 60, FruitHome = 40;

        /// <summary>R8C-W3: what the seed lent is paid back with at a good harvest besides its worth: half again.</summary>
        public const float SeedHarvestShare = 0.5f;

        // ================= Shared =================

        /// <summary>Silver rounded to tens, at least ten.</summary>
        public static int Tens(float v) => Math.Max(10, (int)Math.Round(v / 10f, MidpointRounding.AwayFromZero) * 10);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
