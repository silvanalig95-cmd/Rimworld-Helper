using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects lent to Rimfolk (Integrations/QuietWondersFx.cs; the player, 29 November 2026:
    /// "the Quiet Wonders mod should really also provide you with a ton of visual effects for gods and all other rimfolk
    /// occurences"): how each of its effects is made (its height, life, size, colour and drift, as Quiet Wonders' own code
    /// makes them), and which effects belong to each of the gods' domains.
    /// </summary>
    public static class QuietWondersFxMath
    {
        /// <summary>How an effect is made: ranges as (min, max); colour as r, g, b, a; drift up the screen (z) and sideways (x).</summary>
        public struct Preset
        {
            public float h0, h1, life0, life1, s0, s1;
            public float r, g, b, a;
            public float side, up0, up1;
            public float spin, orbit;
            /// <summary>How long it lies where it lands (seconds): a falling leaf or a thrown chip ends the moment it lands without it.</summary>
            public float rest0, rest1;

            public Preset(float h0, float h1, float life0, float life1, float s0, float s1, float r, float g, float b, float a,
                float side = 0f, float up0 = 0f, float up1 = 0f, float spin = 0f, float orbit = 0f, float rest0 = 0f, float rest1 = 0f)
            {
                this.h0 = h0; this.h1 = h1; this.life0 = life0; this.life1 = life1; this.s0 = s0; this.s1 = s1;
                this.r = r; this.g = g; this.b = b; this.a = a;
                this.side = side; this.up0 = up0; this.up1 = up1; this.spin = spin; this.orbit = orbit; this.rest0 = rest0; this.rest1 = rest1;
            }
        }

        private static Preset P(float h0, float h1, float l0, float l1, float s0, float s1, float r, float g, float b, float a,
            float side = 0f, float up0 = 0f, float up1 = 0f, float spin = 0f, float orbit = 0f, float rest0 = 0f, float rest1 = 0f) =>
            new Preset(h0, h1, l0, l1, s0, s1, r, g, b, a, side, up0, up1, spin, orbit, rest0, rest1);

        /// <summary>Quiet Wonders' effects Rimfolk uses, each made as its own code makes it (QWLife, QWClassics, QWLandscape, QWWinter...).</summary>
        public static readonly IReadOnlyDictionary<string, Preset> Presets = new Dictionary<string, Preset>
        {
            // Lights.
            ["QW_Sparkle"] = P(0f, 0.3f, 0.8f, 1.6f, 0.28f, 0.38f, 1f, 0.95f, 0.8f, 0.9f, 0.04f, 0.12f, 0.25f),
            ["QW_Glint"] = P(0.3f, 1f, 0.3f, 0.7f, 0.32f, 0.48f, 1f, 0.98f, 0.9f, 0.8f),
            ["QW_Glow"] = P(0f, 0f, 0.4f, 1f, 0.8f, 1.3f, 1f, 0.9f, 0.7f, 0.35f),
            ["QW_GlowRing"] = P(0f, 0f, 0.2f, 0.2f, 2f, 2.6f, 1f, 0.85f, 0.6f, 0.5f),
            ["QW_Memory"] = P(0f, 0.2f, 2.5f, 4f, 0.3f, 0.5f, 0.85f, 0.9f, 1f, 0.8f, 0.03f, 0.12f, 0.2f),
            ["QW_Wisp"] = P(0.2f, 0.6f, 4f, 8f, 0.4f, 0.6f, 0.6f, 0.9f, 1f, 0.7f, 0.03f, 0.02f, 0.06f),
            ["QW_Firefly"] = P(0.25f, 0.9f, 10f, 20f, 0.5f, 0.65f, 0.82f, 1f, 0.38f, 1f),
            ["QW_LitFlake"] = P(0.6f, 1.2f, 1.5f, 2.5f, 0.22f, 0.34f, 0.85f, 0.92f, 1f, 0.9f, 0.05f, -0.2f, -0.1f, 60f, 0f, 0.2f, 0.4f),
            // Fire.
            ["QW_Ember"] = P(0f, 0.2f, 0.6f, 1.4f, 0.12f, 0.22f, 1f, 0.5f, 0.15f, 0.85f, 0.06f, 0.2f, 0.4f),
            ["QW_Spark"] = P(0.1f, 0.4f, 0.6f, 1.5f, 0.2f, 0.3f, 1f, 0.75f, 0.35f, 1f, 0.18f, -0.05f, 0.1f),
            ["QW_Smoke"] = P(0.15f, 0.35f, 2f, 4f, 0.5f, 0.7f, 0.6f, 0.6f, 0.6f, 0.5f, 0.04f, 0.15f, 0.3f, 25f),
            ["QW_SmokeThread"] = P(0.2f, 0.3f, 3f, 5f, 0.35f, 0.45f, 0.65f, 0.65f, 0.65f, 0.45f, 0.02f, 0.2f, 0.3f),
            // Water and air.
            ["QW_Steam"] = P(0.15f, 0.15f, 0.4f, 0.8f, 0.34f, 0.5f, 1f, 1f, 1f, 0.75f, 0.05f, 0.3f, 0.45f, 20f),
            ["QW_SpringSteam"] = P(0.05f, 0.05f, 1f, 2f, 0.9f, 1.5f, 1f, 1f, 1f, 0.09f, 0f, 0.18f, 0.3f, 15f),
            ["QW_Vapor"] = P(0f, 0f, 3f, 5f, 1.1f, 1.7f, 0.85f, 0.93f, 1f, 0.4f, 0.05f, 0f, 0.05f, 6f),
            ["QW_Mist"] = P(0.05f, 0.35f, 12f, 20f, 4f, 6.5f, 0.94f, 0.96f, 0.98f, 0.32f, 0.04f, 0f, 0.03f, 2f),
            ["QW_Swirl"] = P(0f, 0.25f, 1.2f, 2.2f, 0.6f, 1f, 0.9f, 0.9f, 0.85f, 0.6f, 0.1f, 0f, 0.1f, 60f, 0.25f),
            ["QW_Drip"] = P(1.2f, 1.2f, 2f, 2f, 0.28f, 0.34f, 0.7f, 0.86f, 1f, 0.85f),
            ["QW_Splash"] = P(0f, 0f, 0.08f, 0.12f, 0.16f, 0.22f, 0.85f, 0.9f, 1f, 0.6f),
            ["QW_Ripple"] = P(0f, 0f, 0.2f, 0.2f, 0.9f, 1.2f, 0.88f, 0.94f, 1f, 0.2f),
            ["QW_Bubble"] = P(0f, 0f, 1f, 2f, 0.2f, 0.3f, 0.8f, 0.9f, 1f, 0.7f),
            // A fish leaps along its drift up to its height and back (Quiet Wonders' Leap kind): about half a second.
            ["QW_FishJump"] = P(0.5f, 0.8f, 0.45f, 0.6f, 0.5f, 0.6f, 1f, 1f, 1f, 1f, 0.5f, -0.2f, 0.2f),
            ["QW_Frog"] = P(0f, 0f, 1.5f, 2.5f, 0.55f, 0.68f, 1f, 1f, 1f, 1f),
            // Snow.
            ["QW_SnowPuff"] = P(0.05f, 0.05f, 0.15f, 0.3f, 0.5f, 0.7f, 1f, 1f, 1f, 0.7f, 0.15f, -0.15f, 0.15f),
            ["QW_SnowBokeh"] = P(0f, 0f, 1.8f, 3f, 0.9f, 1.5f, 1f, 1f, 1f, 0.32f, 0.05f, -0.05f, 0f, 20f),
            // Living things.
            ["QW_Butterfly"] = P(0.3f, 0.8f, 8f, 14f, 0.42f, 0.5f, 1f, 1f, 1f, 1f),
            ["QW_ButterflyWhite"] = P(0.3f, 0.8f, 8f, 14f, 0.42f, 0.5f, 1f, 1f, 1f, 1f),
            ["QW_ButterflyBlue"] = P(0.3f, 0.8f, 8f, 14f, 0.42f, 0.5f, 1f, 1f, 1f, 1f),
            ["QW_Bee"] = P(0.25f, 0.45f, 6f, 12f, 0.34f, 0.4f, 1f, 1f, 1f, 1f),
            ["QW_Moth"] = P(0.45f, 0.75f, 7f, 14f, 0.4f, 0.5f, 1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0.6f),
            ["QW_BirdBrown"] = P(1.5f, 2.5f, 5f, 8f, 0.45f, 0.55f, 1f, 1f, 1f, 1f, 1.2f, 0.3f, 0.6f),
            ["QW_BirdGrey"] = P(1.5f, 2.5f, 5f, 8f, 0.45f, 0.55f, 1f, 1f, 1f, 1f, 1.2f, 0.3f, 0.6f),
            // The green and growing.
            ["QW_Pollen"] = P(0.2f, 1.1f, 6f, 11f, 0.36f, 0.52f, 1f, 0.88f, 0.4f, 0.9f, 0.1f, 0.02f, 0.08f, 40f),
            ["QW_Seed"] = P(0.3f, 0.9f, 8f, 14f, 0.5f, 0.66f, 1f, 1f, 1f, 1f, 0.12f, 0.02f, 0.08f, 25f),
            ["QW_Petal"] = P(0.3f, 0.9f, 3f, 5f, 0.3f, 0.42f, 0.92f, 0.66f, 0.76f, 0.88f, 0.1f, -0.1f, 0f, 14f),
            ["QW_Leaf"] = P(0.6f, 1.2f, 3f, 5f, 0.4f, 0.5f, 0.85f, 0.55f, 0.2f, 1f, 0.15f, -0.15f, -0.05f, 30f, 0f, 3f, 6f),
            // Petals that fall and lie on the ground: Quiet Wonders' own petal floats on water only (it ends at once on land),
            // so on land its falling leaf in a petal's colours (<see cref="Aliases"/>).
            ["PetalFall"] = P(0.5f, 1.1f, 3f, 5f, 0.3f, 0.4f, 0.92f, 0.66f, 0.76f, 0.95f, 0.15f, -0.15f, -0.05f, 30f, 0f, 3f, 6f),
            // Earth.
            ["QW_Dust"] = P(0.05f, 0.4f, 2f, 4f, 0.07f, 0.12f, 1f, 0.96f, 0.85f, 0.9f, 0.05f, -0.03f, 0.05f),
            ["QW_RunDust"] = P(0.06f, 0.06f, 0.15f, 0.25f, 0.32f, 0.48f, 0.8f, 0.72f, 0.6f, 0.6f, 0.4f, -0.1f, 0.2f, 60f),
            ["QW_BuildDust"] = P(0.1f, 0.1f, 0.8f, 1.4f, 0.7f, 1f, 0.75f, 0.68f, 0.58f, 0.45f, 0.4f, 0f, 0.3f, 20f),
            // A chip is thrown up at its "orbit" speed and falls back (Quiet Wonders' QWMining: life 2.5, up about 1.5, a second on the ground).
            ["QW_RockChip"] = P(0.2f, 0.4f, 2.5f, 2.5f, 0.2f, 0.3f, 1f, 1f, 1f, 1f, 0.4f, -0.1f, 0.3f, 540f, 1.5f, 0.6f, 1.4f),
            ["QW_Crumb"] = P(0.1f, 0.3f, 1.5f, 2f, 0.18f, 0.26f, 0.7f, 0.65f, 0.6f, 1f, 0f, 0f, 0f, 0f, 0f, 0.6f, 1.2f)
        };

        /// <summary>The effects a god's domain shows in its signs, happenings and appearances (Defs/GodDefs/Rimfolk_Gods.xml's domains).</summary>
        public static IReadOnlyList<string> Domain(string domain)
        {
            switch (domain)
            {
                case "Harvest": return new[] { "QW_Seed", "QW_Pollen", "QW_Butterfly" };
                case "Storm": return new[] { "QW_Drip", "QW_Swirl", "QW_Glint" };
                case "Hunt": return new[] { "QW_Leaf", "QW_BirdBrown", "QW_Dust" };
                case "Healing": return new[] { "QW_Glow", "QW_Sparkle" };
                case "War": return new[] { "QW_Ember", "QW_Smoke" };
                case "Craft": return new[] { "QW_Spark", "QW_Ember", "QW_SmokeThread" };
                case "Way": return new[] { "QW_RunDust", "QW_Leaf", "QW_Glint" };
                case "Dead": return new[] { "QW_Memory", "QW_Wisp", "QW_Mist" };
                case "Night": return new[] { "QW_Moth", "QW_Firefly", "QW_Wisp" };
                case "Hearth": return new[] { "QW_Ember", "QW_Spark", "QW_Steam" };
                case "Wild": return new[] { "QW_Butterfly", "QW_ButterflyBlue", "QW_Bee", "QW_Pollen", "PetalFall" };
                case "Waters": return new[] { "QW_Bubble", "QW_Ripple", "QW_Drip", "QW_FishJump" };
                case "Machine": return new[] { "QW_Spark", "QW_Glint" };
                case "Void": return new[] { "QW_Wisp", "QW_Mist", "QW_SmokeThread" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>Rimfolk's names for one of its effects made otherwise (PetalFall: its falling leaf in a petal's colours), and the effect each is.</summary>
        public static readonly IReadOnlyDictionary<string, string> Aliases = new Dictionary<string, string> { ["PetalFall"] = "QW_Leaf" };

        /// <summary>Its effects that float on water and end at once anywhere else (Quiet Wonders' Float kind).</summary>
        public static readonly HashSet<string> WaterOnly = new HashSet<string> { "QW_Petal", "QW_FloatLeaf", "QW_Ice" };

        /// <summary>The effect a name stands for (an alias's, else itself).</summary>
        public static string DefOf(string name) => name != null && Aliases.TryGetValue(name, out var d) ? d : name;

        /// <summary>The domains the gods have (Rimfolk_Gods.xml), for the tests.</summary>
        public static readonly string[] Domains = { "Harvest", "Storm", "Hunt", "Healing", "War", "Craft", "Way", "Dead", "Night", "Hearth", "Wild", "Waters", "Machine", "Void" };

        /// <summary>Quiet Wonders' sounds Rimfolk uses where they fit.</summary>
        public static readonly string[] Sounds = { "QW_CaveDrip", "QW_EaveDrip", "QW_FishSplash", "QW_MarshBubble", "QW_PuddleStep", "QW_RockCrumble", "QW_SurfWash", "QW_WallCrumbs" };

        /// <summary>A value between two by a share 0 to 1.</summary>
        public static float Between(float a, float b, float t) => a + (b - a) * (t < 0f ? 0f : t > 1f ? 1f : t);

        /// <summary>
        /// How many cells past the edge of the camera's view an effect is still made (its drift and its size can carry it in;
        /// the largest the gods make are a few cells across).
        /// </summary>
        public const int ViewMargin = 6;

        /// <summary>A cell within the view (its corners inclusive) widened by <see cref="ViewMargin"/>.</summary>
        public static bool InView(int x, int z, int minX, int minZ, int maxX, int maxZ) =>
            x >= minX - ViewMargin && x <= maxX + ViewMargin && z >= minZ - ViewMargin && z <= maxZ + ViewMargin;

        /// <summary>
        /// The longest an effect may last (its rise, its life and its rest, in seconds) to be left unmade out of view: over before
        /// anyone could look there. A longer one (a mist, a vapour, a thread of smoke) is still made, so whoever jumps to an
        /// event sees what its words say.
        /// </summary>
        public const float BriefSeconds = 3f;

        /// <summary>An effect over within <see cref="BriefSeconds"/>.</summary>
        public static bool Brief(float air, float life, float rest) => air + life + rest <= BriefSeconds;
    }
}
