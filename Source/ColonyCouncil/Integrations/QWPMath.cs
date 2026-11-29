namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects in people's moments, the camps and the visitors (Integrations/QWPeople.cs,
    /// QWPCamps.cs; the player, 29 November 2026: "A sparkle at an inspiration or a granted wish, a wisp over the bed of a
    /// dream that comes true, petals at a wedding, memory lights at a farewell" and "Smoke threads and embers over camp fires;
    /// the snow crew's snow puffs, the beach-seiners' splashes, the well-diggers' dust and rock chips; dust as a caravan comes
    /// in"): which of its effects each moment shows, how many, and the few made otherwise than its table has them.
    /// </summary>
    public static class QWPMath
    {
        // ---------------- People's moments ----------------

        /// <summary>A sparkle at an inspiration Rimfolk gives, and at a wish granted.</summary>
        public const string Sparkle = "QW_Sparkle";
        /// <summary>A wisp over the bed of a dream that came true.</summary>
        public const string Wisp = "QW_Wisp";
        /// <summary>
        /// The petals at a wedding: its falling leaf in a petal's colours and smaller. Its own petal floats only on water
        /// (kind Float: on dry ground it is gone at once), so it is never used on land.
        /// </summary>
        public const string WeddingPetal = "QW_Leaf";
        /// <summary>Memory lights at a farewell, at a death in old age, and over a grave someone remembers at.</summary>
        public const string Memory = "QW_Memory";
        /// <summary>The candle's low glow at a grave after dark.</summary>
        public const string Glow = "QW_Glow";
        /// <summary>The cups raised at a toast.</summary>
        public const string Glint = "QW_Glint";

        // ---------------- Camps and visitors ----------------

        public const string SmokeThread = "QW_SmokeThread", Ember = "QW_Ember", SnowPuff = "QW_SnowPuff", Splash = "QW_Splash", Ripple = "QW_Ripple",
            BuildDust = "QW_BuildDust", RunDust = "QW_RunDust";

        /// <summary>Its three rock chips (its mining's), one picked each time.</summary>
        public static readonly string[] RockChips = { "QW_RockChip", "QW_RockChipB", "QW_RockChipC" };

        /// <summary>The sound of fish in the seiners' net as it comes in.</summary>
        public const string FishSound = "QW_FishSplash";

        /// <summary>Every effect named here, for the tests (each must be Quiet Wonders' own in the player's mods).</summary>
        public static readonly string[] All =
        {
            Sparkle, Wisp, WeddingPetal, Memory, Glow, Glint, SmokeThread, Ember, SnowPuff, Splash, Ripple, BuildDust, RunDust,
            "QW_RockChip", "QW_RockChipB", "QW_RockChipC"
        };

        // ---------------- How many ----------------

        public const int InspiredSparkles = 4, GrantedSparkles = 6, InspiredGrantedSparkles = 9, DreamWisps = 2, PetalsEach = 6, FarewellLights = 5,
            PartingLights = 3, LastSleepLights = 6, HaulSplashes = 6, WellSplashes = 4, SnowFigurePuffs = 5, StoneDust = 3;

        /// <summary>At most this many puffs of dust a look for all the caravans coming in together, and for one camp's work.</summary>
        public const int MostDust = 3, MostWork = 3;

        /// <summary>
        /// How strong the candle's and the torch's soft glow is: its glow lasts two or three times the game's, so as many
        /// overlap (a torch's is made each look, a candle's every other), and each is fainter to come to about the same light.
        /// </summary>
        public const float CandleGlowAlpha = 0.26f, TorchGlowAlpha = 0.18f;

        /// <summary>The chance of an ember over a camp's fire at each look: twice as likely after dark, when it shows.</summary>
        public static float EmberChance(bool dark) => dark ? 0.7f : 0.35f;

        /// <summary>
        /// A visit that comes in as a caravan, so raises dust on the road: a pack animal of their caravans, a herd driven in,
        /// or three people or more.
        /// </summary>
        public static bool Caravan(bool pack, int livestock, int people) => pack || livestock > 0 || people >= 3;

        /// <summary>A courier trip that comes in as a caravan: a pack animal for a big load, or riders on their beasts.</summary>
        public static bool CourierCaravan(bool packAnimal, int mounts) => packAnimal || mounts > 0;

        // ---------------- Made otherwise than its table has them ----------------

        /// <summary>The wedding's petals: higher than a falling leaf, smaller, slower to come down, drifting a little.</summary>
        public static readonly QuietWondersFxMath.Preset Petal = new QuietWondersFxMath.Preset(1.1f, 1.9f, 4f, 6f, 0.24f, 0.32f, 0.92f, 0.66f, 0.76f, 0.88f, 0.12f, -0.06f, 0.04f);

        /// <summary>A rock chip thrown up from a spade's cut (its mining's own hop: up, then down again).</summary>
        public static readonly QuietWondersFxMath.Preset Chip = new QuietWondersFxMath.Preset(0.1f, 0.3f, 2.5f, 2.5f, 0.16f, 0.24f, 0.55f, 0.5f, 0.44f, 1f, 0.5f, -0.2f, 0.4f, 400f, 2.4f);

        /// <summary>The dust behind someone walking in on a dry road: a low cloud, longer than a runner's puff.</summary>
        public static readonly QuietWondersFxMath.Preset RoadDust = new QuietWondersFxMath.Preset(0.06f, 0.1f, 0.9f, 1.5f, 0.6f, 0.9f, 0.86f, 0.78f, 0.64f, 0.4f, 0.15f, -0.05f, 0.1f, 20f);

        /// <summary>Wisps over a bed: longer than over the marsh at night, so whoever looks there after the news still sees one.</summary>
        public static readonly QuietWondersFxMath.Preset BedWisp = new QuietWondersFxMath.Preset(0.3f, 0.6f, 8f, 12f, 0.45f, 0.6f, 0.6f, 0.9f, 1f, 0.75f, 0.02f, 0f, 0.03f);
    }
}
