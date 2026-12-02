namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects in the rest of Rimfolk's occurrences (Integrations/QWSweep.cs,
    /// QWSweepCreatures.cs; the player, 2 December 2026: "are quiet wonders also considered for all kinsd of occurences
    /// besides gods? perhaps they also fit elsewhere"): which of its effects each kind of moment shows, how many, the few
    /// made otherwise than its table has them, and each Pokémon type's own.
    /// </summary>
    public static class QWSweepMath
    {
        // ---------------- Its effects (FleckDefs of choco.quietwonders) ----------------

        public const string Dust = "QW_BuildDust", Kick = "QW_RunDust", Mote = "QW_Dust", Crumb = "QW_Crumb";
        public const string Spark = "QW_Spark", Glint = "QW_Glint", Glow = "QW_Glow", Ember = "QW_Ember", Smoke = "QW_Smoke", SmokeThread = "QW_SmokeThread";
        public const string Splash = "QW_Splash", Ripple = "QW_Ripple", Drip = "QW_Drip", Bubble = "QW_Bubble", Vapor = "QW_Vapor";
        public const string SnowPuff = "QW_SnowPuff", Leaf = "QW_Leaf", Pollen = "QW_Pollen", Swirl = "QW_Swirl", Wisp = "QW_Wisp";
        public const string Memory = "QW_Memory", Sparkle = "QW_Sparkle";

        /// <summary>Its three rock chips (its mining's), one picked each time.</summary>
        public static readonly string[] Chips = { "QW_RockChip", "QW_RockChipB", "QW_RockChipC" };

        /// <summary>Every effect named here, for the tests (each must be Quiet Wonders' own in the player's mods).</summary>
        public static readonly string[] All =
        {
            Dust, Kick, Mote, Crumb, Spark, Glint, Glow, Ember, Smoke, SmokeThread, Splash, Ripple, Drip, Bubble, Vapor, SnowPuff, Leaf, Pollen, Swirl, Wisp,
            Memory, Sparkle, Chips[0], Chips[1], Chips[2]
        };

        /// <summary>The sound of stone coming down (a rockfall at a dig).</summary>
        public const string RockSound = "QW_RockCrumble";
        /// <summary>The sound of grit trickling off a face that creaks.</summary>
        public const string GritSound = "QW_WallCrumbs";

        // ---------------- How many ----------------

        /// <summary>
        /// Sparks at metal or power work, at a mast or a rod set up, a mech mended or linked; at a cut through salvage, at the
        /// twitching scrap's first jump; and at someone the scrap's charge catches.
        /// </summary>
        public const int SparksWork = 3, SparksCut = 4, SparksScrap = 5;

        /// <summary>Embers off something burnt where it lies, and off a campfire as it's lit.</summary>
        public const int EmbersBurnt = 4, EmbersLit = 2;

        /// <summary>Chips of stone at a rockfall, at the face of a den dug open, at work torn down, at a chisel's blow, and at a setter's or a road-layer's.</summary>
        public const int ChipsRockfall = 8, ChipsDen = 5, ChipsTornDown = 4, ChipsChisel = 2, ChipsWork = 1;

        /// <summary>Leaves off a tree as it comes down, and off one shaking in the wind.</summary>
        public const int LeavesFelled = 6, LeavesShaken = 2;

        /// <summary>Splashes round a hull let down into the water.</summary>
        public const int LaunchSplashes = 6;

        /// <summary>Memory lights over the founder's grave when it is found and marked, and when the mourners stand at it.</summary>
        public const int GraveFound = 3, GraveMourned = 2;

        /// <summary>Sparkles rising round an animal just bound as a mage's familiar, and memory lights over the mage when it dies.</summary>
        public const int FamiliarBound = 6, FamiliarLost = 4;

        /// <summary>Of a legendary visitor's own effects: at its arrival, and on a look while it stays.</summary>
        public const int LegendArrives = 3, LegendStays = 2;

        /// <summary>The chance of its own effect at a legendary visitor's feet on each 250-tick look while it is in view.</summary>
        public const float LegendChance = 0.4f;

        // ---------------- The herds crossing ----------------

        /// <summary>A herd counts as crossing with at least this many head (BeastsMath.MinHerd's four).</summary>
        public const int HerdAtLeast = 4;

        /// <summary>At most this many puffs of dust a look behind all the herds crossing in view.</summary>
        public const int MostHerdDust = 3;

        /// <summary>
        /// The chance of dust behind one beast of a herd crossing on a look: a herd walking raises little, a stampede much.
        /// </summary>
        public static float HerdDustChance(bool running) => running ? 0.6f : 0.15f;

        // ---------------- Each Pokémon type's own ----------------

        /// <summary>
        /// The effect a Pokémon of this type (PokéWorld's PW_Fire or Fire) shows at its feet as a legendary visitor: embers
        /// for fire, snow for ice, sparks for electric, drips for water, leaves for grass and bugs, sparkles for psychic and
        /// fairy, a wisp for ghost and dark, a gust for flying and dragon, bubbles for poison, chips for rock, a glint for
        /// steel, dust for ground, and kicked-up dust for the rest.
        /// </summary>
        public static string TypeEffect(string type)
        {
            switch (PokeWorldWildMath.StripType(type))
            {
                case "Fire": return Ember;
                case "Ice": return SnowPuff;
                case "Electric": return Spark;
                case "Water": return Drip;
                case "Grass":
                case "Bug": return Leaf;
                case "Psychic":
                case "Fairy": return Sparkle;
                case "Ghost":
                case "Dark": return Wisp;
                case "Flying":
                case "Dragon": return Swirl;
                case "Poison": return Bubble;
                case "Rock": return Chips[0];
                case "Steel": return Glint;
                case "Ground": return Dust;
                default: return Kick;
            }
        }

        /// <summary>Every Pokémon type PokéWorld has, for the tests.</summary>
        public static readonly string[] Types =
        {
            "Normal", "Fire", "Water", "Grass", "Electric", "Ice", "Fighting", "Poison", "Ground", "Flying", "Psychic", "Bug", "Rock", "Ghost", "Dragon", "Dark",
            "Steel", "Fairy"
        };

        // ---------------- Made otherwise than its table has them ----------------

        /// <summary>Grit or plaster dropping off a face or a roof: its crumb, from higher up and a little smaller.</summary>
        public static readonly QuietWondersFxMath.Preset Trickle = new QuietWondersFxMath.Preset(0.7f, 1.1f, 2f, 2f, 0.12f, 0.18f, 0.72f, 0.68f, 0.62f, 1f);

        /// <summary>A leaf off a tree or a crop: its falling leaf, from the height of a crown and lying a moment.</summary>
        public static readonly QuietWondersFxMath.Preset TreeLeaf = new QuietWondersFxMath.Preset(0.9f, 1.6f, 3f, 5f, 0.36f, 0.48f, 0.85f, 0.55f, 0.2f, 1f, 0.2f, -0.18f, -0.06f, 30f, 0f, 2f, 4f);

        /// <summary>A light passing between a mage and the animal becoming their familiar: a sparkle drifting the way it goes.</summary>
        public static readonly QuietWondersFxMath.Preset Passing = new QuietWondersFxMath.Preset(0.2f, 0.4f, 1.6f, 2.2f, 0.26f, 0.34f, 0.74f, 0.62f, 1f, 0.85f);

        /// <summary>How far a light passing between two drifts in its life (cells a second for each cell between them).</summary>
        public static float PassingSpeed(float distance) => distance <= 0f ? 0f : distance / 1.9f;
    }
}
