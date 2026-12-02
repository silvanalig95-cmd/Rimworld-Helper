using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 11's world part (docs/content-round-11-world.md, prefix R11W), without game types, so
    /// Tools/Tests/Round11WorldTests.cs runs them: where and when each of the six world events and the five camps comes, and
    /// what each answer is worth. The land is read as Rimfolk reads it everywhere (Strangers/Lands.cs: the biome's words, the
    /// hills, the tile's rivers and coasts) and from the tile's own average warmth (°C) and yearly rain (mm). The shares of
    /// the player's own world each rule holds on are measured in the round's notes.
    /// </summary>
    public static class R11WMath
    {
        // ================= World events (R11W-W1 to R11W-W6) =================

        /// <summary>The herb year (W1): herbs grow wild enough for a year of plenty on land this warm and this wet or more.</summary>
        public const float HerbMinTemp = 2f, HerbMinRain = 500f;

        public static bool HerbYearFits(float temp, float rain) => Num(temp) && Num(rain) && temp >= HerbMinTemp && rain >= HerbMinRain;

        /// <summary>The lambing (W2): a spring's young in the folds anywhere a flock can winter (an average this warm or more).</summary>
        public const float LambingMinTemp = -6f;

        public static bool LambingFits(float temp) => Num(temp) && temp >= LambingMinTemp;

        /// <summary>How many young beasts the herders sell or pay with: a pair bought at the gate, one for a hand's days at the lambing.</summary>
        public const int YoungPair = 2, YoungWage = 1;

        /// <summary>A young beast's price at the gate: this share of a grown one's worth (a lamb is worth less than a ewe).</summary>
        public const float YoungShare = 0.45f;

        /// <summary>What the herders ask for <paramref name="n"/> young beasts whose grown worth is <paramref name="grown"/> (tens, ten at least).</summary>
        public static int YoungPrice(float grown, int n) => Tens(Math.Max(0f, Num(grown) ? grown : 0f) * YoungShare * Math.Max(1, n));

        /// <summary>
        /// The grass fire (W3): open grassland (the biome's own words), or open land warm and dry enough to burn in summer (an
        /// average of 8 °C or more, 250 to 1200 mm of rain, no woods or marsh).
        /// </summary>
        public const float GrassFireMinTemp = 8f, GrassFireMinRain = 250f, GrassFireMaxRain = 1200f;

        public static bool GrassFireFits(bool grassland, bool wooded, float temp, float rain) =>
            grassland || !wooded && Num(temp) && Num(rain) && temp >= GrassFireMinTemp && rain >= GrassFireMinRain && rain <= GrassFireMaxRain;

        /// <summary>The fever season (W4): jungle, or hot wet land (an average of 20 °C or more, 1200 mm of rain or more).</summary>
        public const float FeverMinTemp = 20f, FeverMinRain = 1200f;

        public static bool FeverFits(bool jungle, float temp, float rain) => jungle || Num(temp) && Num(rain) && temp >= FeverMinTemp && rain >= FeverMinRain;

        /// <summary>The low water (W5): a friendly town this many tiles away at most, on a river, a lake or the coast.</summary>
        public const float LowWaterTiles = 15f;

        public static bool LowWaterFits(int waterTownsInReach) => waterTownsInReach > 0;

        /// <summary>The great clearing (W6): wooded land, or grown wild trees enough near the colony to call it woods.</summary>
        public const int ClearingTrees = 60;

        public static bool ClearingFits(bool wooded, int wildTrees) => wooded || wildTrees >= ClearingTrees;

        // ---------------- Prices ----------------

        /// <summary>Goods sold at the gate in a year of plenty (the herbs, the clearing's logs, the boats' cargo): this share of their worth.</summary>
        public const float CheapShare = 0.6f;

        /// <summary>Goods the colony sells into a shortage (the hay after the fire, medicine in the fever): this many times their worth.</summary>
        public const float DearShare = 1.5f;

        /// <summary>How much hay the burned-out herders ask for, and how much medicine the fever town.</summary>
        public const int HayAsked = 60, MedicineAsked = 6;

        /// <summary>A price at <paramref name="factor"/> of <paramref name="count"/> things worth <paramref name="each"/> (tens, ten at least).</summary>
        public static int Price(float each, int count, float factor) => Tens(Math.Max(0f, Num(each) ? each : 0f) * Math.Max(0, count) * (Num(factor) ? factor : 1f));

        // ================= Camps (R11W-K1 to R11W-K5) =================

        /// <summary>
        /// Hay-mowers (K1): grassland, or open land fit for hay (an average of 4 °C or more, 250 to 1400 mm, no woods or marsh),
        /// and wild grass enough near the colony to mow (plants of grass, not a zone's).
        /// </summary>
        public const float MowersMinTemp = 4f, MowersMinRain = 250f, MowersMaxRain = 1400f;

        public const int MowersGrass = 120;

        public static bool MowersFit(bool grassland, bool wooded, float temp, float rain, int wildGrass) =>
            wildGrass >= MowersGrass && (grassland || !wooded && Num(temp) && Num(rain) && temp >= MowersMinTemp && rain >= MowersMinRain && rain <= MowersMaxRain);

        /// <summary>How many grass plants one hour of mowing cuts round where the mower stands.</summary>
        public const int MowPerHour = 3;

        /// <summary>Boatmen (K2): a river, a lake or the coast, water on the map to tie up at, and above freezing.</summary>
        public static bool BoatmenFit(bool riverLakeOrCoast, bool water, float outdoorTemp) => riverLakeOrCoast && water && Num(outdoorTemp) && outdoorTemp > 0f;

        /// <summary>
        /// Honey-hunters (K3): honey in the game (a mod's), warm land (an average of 10 °C or more), and woods: wooded land, or
        /// grown wild trees enough near the colony.
        /// </summary>
        public const float HoneyMinTemp = 10f;

        public const int HoneyTrees = 30;

        public static bool HoneyFit(bool honey, float temp, bool wooded, int wildTrees) => honey && Num(temp) && temp >= HoneyMinTemp && (wooded || wildTrees >= HoneyTrees);

        /// <summary>Berry-pickers (K4): land no warmer on average than this (berries of the cooler lands), and wild berry bushes enough near the colony.</summary>
        public const float BerryMaxTemp = 16f;

        public const int BerryBushes = 8;

        public static bool BerryFit(float temp, int bushes) => Num(temp) && temp <= BerryMaxTemp && bushes >= BerryBushes;

        /// <summary>Charcoal-burners (K5): woods to burn (wooded land, or grown wild trees enough near the colony) and land not frozen most of the year.</summary>
        public const float CharcoalMinTemp = -8f;

        public const int CharcoalTrees = 40;

        public static bool CharcoalFit(bool wooded, int wildTrees, float temp) => Num(temp) && temp >= CharcoalMinTemp && (wooded || wildTrees >= CharcoalTrees);

        /// <summary>The logs the burners buy for their clamp, and what they pay for them: this many times their worth.</summary>
        public const int ClampLogs = 60;

        public const float ClampPay = 1.2f;

        // ================= Small rules =================

        /// <summary>Silver in tens, ten at least.</summary>
        public static int Tens(float v) => Math.Max(10, (int)Math.Round((Num(v) ? v : 0f) / 10f) * 10);

        private static bool Num(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
