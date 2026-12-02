using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects and sounds in the land's and the weather's moments (Nature/QWLand.cs; the
    /// player's picks of 29 November 2026): which of its effects and sounds each moment uses, how many, how each is made
    /// where it differs from the shared table (<see cref="QuietWondersFxMath.Presets"/>), and the sums for a bird's flight, a
    /// frog's hop, a fish's leap and a wave's turn, each as Quiet Wonders' own code works them out (QWWild, QWPond, QWMining,
    /// QWPlaces, QWClassics).
    /// </summary>
    public static class QWLandMath
    {
        // ---------------- Its effects (FleckDefs of choco.quietwonders) ----------------

        public const string FishRight = "QW_FishJump", FishLeft = "QW_FishJumpL", Frog = "QW_Frog";
        public const string Splash = "QW_Splash", Ripple = "QW_Ripple", Bubble = "QW_Bubble", Drip = "QW_Drip", Surf = "QW_Surf";
        public const string BirdBrown = "QW_BirdBrown", BirdGrey = "QW_BirdGrey";
        public const string Seed = "QW_Seed", Mist = "QW_Mist";
        public const string Steam = "QW_Steam", SpringSteam = "QW_SpringSteam";
        public const string Ember = "QW_Ember", AshNear = "QW_SnowNear", AshFar = "QW_SnowFar";
        public const string Crumb = "QW_Crumb", MiningDust = "QW_MiningDust";

        /// <summary>
        /// The wild on the move and the plants that sicken or wither (the review of 2 December 2026): dust (or snow) kicked up by
        /// a running animal, a tree's falling leaves, motes of dust in a sickness's colour, and a thread of smoke at a torch.
        /// </summary>
        public const string RunDust = "QW_RunDust", SnowPuff = "QW_SnowPuff", Leaf = "QW_Leaf", Dust = "QW_Dust", SmokeThread = "QW_SmokeThread";

        /// <summary>Its three rock chips, picked at random for each (QWMining.ChipDef).</summary>
        public static readonly string[] Chips = { "QW_RockChip", "QW_RockChipB", "QW_RockChipC" };

        /// <summary>Every effect the land's moments use, for the tests against the player's catalogue.</summary>
        public static readonly string[] Effects =
        {
            FishRight, FishLeft, Frog, Splash, Ripple, Bubble, Drip, Surf, BirdBrown, BirdGrey, Seed, Mist, Steam, SpringSteam, Ember, AshNear, AshFar, Crumb, MiningDust,
            Chips[0], Chips[1], Chips[2], RunDust, SnowPuff, Leaf, Dust, SmokeThread
        };

        // ---------------- Its sounds ----------------

        public const string RockCrumble = "QW_RockCrumble", WallCrumbs = "QW_WallCrumbs", FishSplash = "QW_FishSplash", SurfWash = "QW_SurfWash",
            MarshBubble = "QW_MarshBubble", CaveDrip = "QW_CaveDrip", PuddleStep = "QW_PuddleStep";

        /// <summary>The sounds the land's moments play (seven of its eight: the dripping eaves are its own, after rain).</summary>
        public static readonly string[] SoundsUsed = { RockCrumble, WallCrumbs, FishSplash, SurfWash, MarshBubble, CaveDrip, PuddleStep };

        // ---------------- How many ----------------

        /// <summary>Chips thrown at most over a whole mark (a landslide's twenty cells share them), and the fewest and most at one cell.</summary>
        public const int ChipsPerMark = 60, ChipsLeast = 2, ChipsMost = 8;

        /// <summary>Chips at each cell of a mark of <paramref name="cells"/> cells.</summary>
        public static int ChipsEach(int cells) => cells <= 0 ? ChipsMost : Clamp(ChipsPerMark / cells, ChipsLeast, ChipsMost);

        /// <summary>Birds in a flock, from how many of the land's birds there are (three to seven).</summary>
        public static int FlockSize(int birds) => Clamp(birds, 3, 7);

        /// <summary>The chance, each quarter-hour look, that a flock flies over a herd crossing the land in spring or fall.</summary>
        public const float HerdBirdsChance = 0.1f;

        /// <summary>The herds' birds fly in spring (0) and fall (2) only, the seasons the herds cross in (Beasts/GreatHerds.cs).</summary>
        public static bool HerdBirdsSeason(int season) => season == 0 || season == 2;

        /// <summary>Ash flakes over the land in view and embers over the mountain, each look while the ash comes down.</summary>
        public const int AshFlakesLeast = 6, AshFlakesMost = 9, EmbersLeast = 2, EmbersMost = 4;

        /// <summary>Seeds drifting over a patch as a stage of it is told, and over the first few plants set on a growing day.</summary>
        public const int SeedsAtStage = 6, SeedsShownEach = 2;

        /// <summary>The chance, each look while someone is lost in the fog, that a bank of mist drifts by them.</summary>
        public const float MistChance = 0.15f;

        /// <summary>Frogs out by the water when a pond rises over its banks; fish leaping in a pond drawn back.</summary>
        public const int FrogsOut = 3, StrandedFish = 4;

        /// <summary>Leaves falling from a tree that sickens or withers, motes off grass or a bush, seeds over a newcomer's first plants or a field sown again.</summary>
        public const int LeavesFalling = 3, SporeMotes = 4, SeedsWhereNew = 4;

        /// <summary>Snow this deep (of the game's 0 to 1) where an animal runs puffs up as snow rather than dust.</summary>
        public const float SnowPuffFrom = 0.25f;

        /// <summary>How a plant sickens or withers, for its colour: a dry land's straw, a wilt's brown leaves, a rust's orange spores, a rot's grey mould.</summary>
        public const int WitherDry = 0, WitherWilt = 1, WitherRust = 2, WitherRot = 3;

        /// <summary>The colour a plant's sickness or withering shows in (<see cref="WitherDry"/> to <see cref="WitherRot"/>; anything else as dry).</summary>
        public static void WitherTone(int how, out float r, out float g, out float b)
        {
            switch (how)
            {
                case WitherWilt:
                    r = 0.55f; g = 0.4f; b = 0.2f;
                    break;
                case WitherRust:
                    r = 0.86f; g = 0.46f; b = 0.16f;
                    break;
                case WitherRot:
                    r = 0.56f; g = 0.58f; b = 0.52f;
                    break;
                default:
                    r = 0.78f; g = 0.68f; b = 0.42f;
                    break;
            }
        }

        /// <summary>A sickness of the wild plants (LandSickKind: 0 the wilt, 1 the rust, 2 the rot) as its colour.</summary>
        public static int WitherOfSickness(int kind) => kind == 1 ? WitherRust : kind == 2 ? WitherRot : WitherWilt;

        // ---------------- The sums ----------------

        /// <summary>The fish that leaps right faces right; the other leaps left (QWPond.Leap).</summary>
        public static string FishName(float dx) => dx >= 0f ? FishRight : FishLeft;

        /// <summary>
        /// A bird's life for a flight of <paramref name="distance"/> cells at <paramref name="speed"/> cells a second, after
        /// waiting <paramref name="rest"/> seconds, its fading in and out taken off (QWWild.Flush); never under 0.3 seconds.
        /// </summary>
        public static float FlightLife(float distance, float speed, float rest, float fadeIn, float fadeOut) =>
            Math.Max(0.3f, (speed > 0f ? distance / speed : 0f) + rest - fadeIn - fadeOut);

        /// <summary>A frog's time in the air for its kind's speed (QWPond.Jump: its rise is speed·t − 4.5·t², back down at 2·speed/9).</summary>
        public static float FrogFlight(float speed) => speed > 0f ? 2f * speed / 9f : 1f;

        /// <summary>The turn of something drawn facing up the screen so it faces the way it moves (QWPond.Jump: 90° − its heading).</summary>
        public static float FacingDegrees(float dx, float dz) => 90f - (float)(Math.Atan2(dz, dx) * 180.0 / Math.PI);

        /// <summary>The turn of a wave's foam, along the shore for the way onto the land (QWPlaces.SpawnFoam).</summary>
        public static float ShoreDegrees(float landX, float landZ) => -(float)(Math.Atan2(-landX, landZ) * 180.0 / Math.PI);

        /// <summary>The way to the nearest edge of a map from a cell, as one step along x or z (±1).</summary>
        public static void NearestEdge(int x, int z, int sizeX, int sizeZ, out int dx, out int dz)
        {
            int west = x, east = sizeX - 1 - x, south = z, north = sizeZ - 1 - z;
            int least = Math.Min(Math.Min(west, east), Math.Min(south, north));
            dx = least == west ? -1 : least == east ? 1 : 0;
            dz = dx != 0 ? 0 : least == south ? -1 : 1;
        }

        /// <summary>A colour so near white that a rock's own is better (QWMining.NearWhite).</summary>
        public static bool NearWhite(float r, float g, float b) => r > 0.97f && g > 0.97f && b > 0.97f;

        /// <summary>A chip's colour from its rock's: lightened toward pale stone a third of the way (QWMining.Burst).</summary>
        public static void ChipTone(float r, float g, float b, out float cr, out float cg, out float cb)
        {
            cr = Between(r, 0.86f, 0.3f);
            cg = Between(g, 0.84f, 0.3f);
            cb = Between(b, 0.8f, 0.3f);
        }

        /// <summary>A rock's dust: its colour lightened toward dust almost half way (QWMining.Burst).</summary>
        public static void DustTone(float r, float g, float b, out float dr, out float dg, out float db)
        {
            dr = Between(r, 0.8f, 0.45f);
            dg = Between(g, 0.76f, 0.45f);
            db = Between(b, 0.7f, 0.45f);
        }

        /// <summary>Stone when the rock gives none (QWMining's fallback), and the brown of soil and mud.</summary>
        public const float StoneR = 0.55f, StoneG = 0.5f, StoneB = 0.44f, SoilR = 0.42f, SoilG = 0.34f, SoilB = 0.25f;

        // ---------------- How the land's effects are made, where the shared table makes them otherwise ----------------

        private static QuietWondersFxMath.Preset P(float h0, float h1, float l0, float l1, float s0, float s1, float r, float g, float b, float a,
            float side = 0f, float up0 = 0f, float up1 = 0f, float spin = 0f) =>
            new QuietWondersFxMath.Preset(h0, h1, l0, l1, s0, s1, r, g, b, a, side, up0, up1, spin);

        public const string PondSplash = "pondSplash", MarshBubbles = "marshBubble", MudSplash = "mudSplash", VentSteam = "ventSteam", SpringHaze = "springHaze",
            MountainEmber = "mountainEmber", AshFlakeNear = "ashNear", AshFlakeFar = "ashFar", MineDust = "mineDust", EarthCrumb = "earthCrumb", Leap = "fishLeap";

        /// <summary>The land's own ways of making an effect, each named for what it shows, with the effect it is made of.</summary>
        public static readonly IReadOnlyDictionary<string, (string effect, QuietWondersFxMath.Preset preset)> Made =
            new Dictionary<string, (string, QuietWondersFxMath.Preset)>
            {
                // QWPond.Splash: the splash of a fish or a frog, the colour of water.
                [PondSplash] = (Splash, P(0f, 0f, 0.12f, 0.2f, 0.3f, 0.4f, 0.85f, 0.92f, 1f, 0.7f)),
                // QWLandscape's marsh: bubbles coming up out of wet ground.
                [MarshBubbles] = (Bubble, P(0f, 0f, 0.3f, 0.7f, 0.3f, 0.5f, 0.9f, 0.95f, 0.9f, 0.85f)),
                // The same splash in mud, where someone or something stuck in it moves.
                [MudSplash] = (Splash, P(0f, 0f, 0.15f, 0.25f, 0.34f, 0.46f, SoilR, SoilG, SoilB, 0.75f)),
                // QWLife's steam puff, bigger and longer for a vent in the ground or a warm spring opening.
                [VentSteam] = (Steam, P(0.15f, 0.3f, 0.8f, 1.6f, 0.6f, 0.95f, 1f, 1f, 1f, 0.7f, 0.08f, 0.35f, 0.55f, 20f)),
                // QWLandscape's hot spring haze, thicker as the spring first opens.
                [SpringHaze] = (SpringSteam, P(0.05f, 0.05f, 1.5f, 2.5f, 1.2f, 1.8f, 1f, 1f, 1f, 0.22f, 0.04f, 0.18f, 0.3f, 15f)),
                // QWLife's ember, thrown higher over a waking mountain.
                [MountainEmber] = (Ember, P(0.2f, 0.6f, 1f, 2.2f, 0.14f, 0.24f, 1f, 0.5f, 0.15f, 0.9f, 0.15f, 0.5f, 0.9f)),
                // QWClassics' snowflakes, grey: ash coming down (life: its height at its fall speed, and a second).
                [AshFlakeNear] = (AshNear, P(1.6f, 3.2f, 2.5f, 3.9f, 0.3f, 0.42f, 0.38f, 0.36f, 0.35f, 0.9f, 0.3f, -0.15f, 0.05f, 60f)),
                [AshFlakeFar] = (AshFar, P(1.6f, 3.2f, 3.6f, 6.3f, 0.14f, 0.2f, 0.45f, 0.43f, 0.42f, 0.7f, 0.2f, -0.1f, 0.05f, 60f)),
                // QWMining.Burst's dust (its colour and drift given for each).
                [MineDust] = (MiningDust, P(0.15f, 0.15f, 0.9f, 1.5f, 1.1f, 1.6f, 0.75f, 0.7f, 0.62f, 0.55f, 0f, 0f, 0f, 20f)),
                // QWBuild's crumbs, dropping off broken ground.
                [EarthCrumb] = (Crumb, P(0.2f, 0.5f, 2f, 2f, 0.18f, 0.26f, SoilR, SoilG, SoilB, 1f)),
                // QWPond.Leap: up to its height and over in half a second or so (its drift is the way it goes).
                [Leap] = (FishRight, P(0.5f, 0.8f, 0.44f, 0.64f, 0.45f, 0.6f, 1f, 1f, 1f, 1f))
            };

        // ---------------- Small sums ----------------

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        public static float Between(float a, float b, float t) => QuietWondersFxMath.Between(a, b, t);
    }
}
