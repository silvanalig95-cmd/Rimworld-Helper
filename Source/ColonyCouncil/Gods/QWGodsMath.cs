using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of Quiet Wonders' effects for the gods (Gods/QWGodFx.cs; the player, 29 November 2026: "the Quiet Wonders
    /// mod should really also provide you with a ton of visual effects for gods and all other rimfolk occurences"). Which of
    /// its effects each god shows where it acts (its domain's, with a few gods' own where the domain would show the wrong
    /// thing: Hush is winter, Helios the sun, Ducat gold, Revel drink and smoke), which may show where (living things and
    /// weather under the open sky only, the water's own on water, fireflies at night), which take a god's colour (the lights;
    /// living things keep their own), and what shows at a shrine, an offering, a grave and each festival.
    /// </summary>
    public static class QWGodsMath
    {
        // ================= Each god's own =================

        /// <summary>The gods whose domain's effects would say the wrong thing, and what they show instead.</summary>
        private static readonly Dictionary<string, string[]> OwnOf = new Dictionary<string, string[]>
        {
            // The walker who comes with winter: snow and a cold light, never moths or fireflies.
            ["Hush"] = new[] { "QW_SnowBokeh", "QW_LitFlake", "QW_Wisp" },
            // The sun: warm light.
            ["Helios"] = new[] { "QW_Glow", "QW_Sparkle", "QW_Ember" },
            // The gold that will not stay still: glints.
            ["Ducat"] = new[] { "QW_Glint", "QW_Sparkle" },
            // The cup poured again: smoke, a warm ember, a sparkle.
            ["Revel"] = new[] { "QW_SmokeThread", "QW_Ember", "QW_Sparkle" }
        };

        /// <summary>
        /// The effects of a domain (the shared table's, QuietWondersFxMath.Domain), the Waters' with their splash for dry ground,
        /// and the Storm's rain as falling drops (the shared table's lit flake is Quiet Wonders' snowflake in lamplight, and its
        /// lit rain is a slanted streak the shared helper can't turn the right way).
        /// </summary>
        public static IReadOnlyList<string> Domain(string domain)
        {
            if (domain == "Waters") return new[] { "QW_Bubble", "QW_Ripple", "QW_FishJump", "QW_Drip", "QW_Splash" };
            if (domain == "Storm") return new[] { "QW_Drip", "QW_Swirl", "QW_Glint" };
            return QuietWondersFxMath.Domain(domain);
        }

        /// <summary>A god's effects where it acts: its own (<see cref="OwnOf"/>) where it has them, else its domain's.</summary>
        public static IReadOnlyList<string> Of(string godKey, string domain) =>
            godKey != null && OwnOf.TryGetValue(godKey, out var own) ? own : Domain(domain);

        /// <summary>What a god's wrath shows of its domain: the withered, the smoke and the mist, never butterflies.</summary>
        public static IReadOnlyList<string> Dark(string godKey, string domain)
        {
            if (godKey == "Hush") return new[] { "QW_SnowBokeh", "QW_Mist" };
            if (godKey == "Ducat") return new[] { "QW_Glint", "QW_Dust" };
            switch (domain)
            {
                case "Wild":
                case "Harvest":
                case "Hunt": return new[] { "QW_Leaf", "QW_Dust" };
                case "Night": return new[] { "QW_Moth", "QW_Wisp" };
                case "Dead":
                case "Void": return new[] { "QW_Mist", "QW_Wisp", "QW_SmokeThread" };
                case "Healing": return new[] { "QW_Mist", "QW_SmokeThread" };
                case "Waters": return new[] { "QW_Bubble", "QW_Drip" };
                case "Hearth":
                case "Craft":
                case "War": return new[] { "QW_Ember", "QW_Smoke" };
                case "Storm": return new[] { "QW_Swirl", "QW_Drip" };
                case "Way": return new[] { "QW_RunDust", "QW_Dust" };
                case "Machine": return new[] { "QW_Spark", "QW_Smoke" };
                default: return Array.Empty<string>();
            }
        }

        // ================= Where each may show =================

        private static readonly HashSet<string> OpenSky = new HashSet<string>
        {
            "QW_Butterfly", "QW_ButterflyBlue", "QW_ButterflyWhite", "QW_Bee", "QW_BirdBrown", "QW_BirdGrey", "QW_Firefly", "QW_LitFlake", "QW_SnowBokeh", "QW_Pollen", "QW_Seed",
            "QW_Leaf", "QW_Petal", "PetalFall", "QW_Mist", "QW_Swirl", "QW_FishJump"
        };

        private static readonly HashSet<string> OnWater = new HashSet<string> { "QW_Bubble", "QW_Ripple", "QW_FishJump" };

        private static readonly HashSet<string> NightOnly = new HashSet<string> { "QW_Firefly" };

        /// <summary>Living things and weather: under the open sky only (butterflies, bees, birds, fireflies, falling snow, seeds and leaves, mist).</summary>
        public static bool Outdoors(string name) => OpenSky.Contains(name);

        /// <summary>The water's own: bubbles, ripples and a leaping fish, on water only.</summary>
        public static bool WaterOnly(string name) => OnWater.Contains(name);

        /// <summary>Fireflies, after dark only.</summary>
        public static bool Nightly(string name) => NightOnly.Contains(name);

        /// <summary>Large or busy ones: one at a time in a scatter (a bank of mist, a ring of light, a leaping fish, a bird crossing, a swirl).</summary>
        public static bool Single(string name) => name == "QW_Mist" || name == "QW_GlowRing" || name == "QW_FishJump" || name == "QW_BirdBrown" || name == "QW_BirdGrey" || name == "QW_Swirl";

        private static readonly HashSet<string> Lights = new HashSet<string> { "QW_Glow", "QW_GlowRing", "QW_Sparkle", "QW_Wisp", "QW_Memory", "QW_Glint" };

        /// <summary>The lights take a god's colour; living things, snow, smoke, water and embers keep their own.</summary>
        public static bool Tints(string name) => Lights.Contains(name);

        /// <summary>
        /// Those of <paramref name="names"/> that fit the place: none of the open sky's under a roof, the water's own only on
        /// water, fireflies only at night. Empty when none fits (the caller's own effect then).
        /// </summary>
        public static List<string> Fit(IReadOnlyList<string> names, bool roofed, bool water, bool night)
        {
            var list = new List<string>();
            if (names == null) return list;
            foreach (var n in names)
            {
                if (n == null) continue;
                if (roofed && Outdoors(n)) continue;
                if (!water && WaterOnly(n)) continue;
                if (!night && Nightly(n)) continue;
                list.Add(n);
            }
            return list;
        }

        /// <summary>How many of a god's effects show with its acts (small, notable, great).</summary>
        public static int Count(int tier) => tier >= 3 ? 9 : tier == 2 ? 5 : 3;

        // ================= Shrines, offerings, the dead =================

        /// <summary>The soft ring of light on the ground at a shrine while people pray, and the lights drifting up from it.</summary>
        public const string Ring = "QW_GlowRing";

        public static readonly string[] ShrineLights = { "QW_Wisp", "QW_Sparkle" };

        /// <summary>A burnt offering: embers rising, a thread of smoke.</summary>
        public static readonly string[] Burnt = { "QW_Ember", "QW_Ember", "QW_SmokeThread" };

        /// <summary>Silver or gold given: glints.</summary>
        public static readonly string[] Silver = { "QW_Glint", "QW_Glint", "QW_Sparkle" };

        /// <summary>A memory light over a grave (Quiet Wonders' own, as it lights them on a death's anniversary), and the low mist.</summary>
        public const string Memory = "QW_Memory", Mist = "QW_Mist";

        // ================= The festivals =================

        /// <summary>
        /// Each festival's own (Gods/OnMap/OwnFeasts.cs; the player's words): petals and pollen at the Greening, glints at the
        /// Deep Silver, seeds and butterflies over the long grass at the Letting Pass, steam off the stew at the Turning Under,
        /// moths and fireflies at the lamps on the First Spark's and the Shuttered Night's nights, snow sparkle at Hush's
        /// supper. None for Selene's watch (nothing on the map but the watch).
        /// </summary>
        public static IReadOnlyList<string> Feast(string god)
        {
            switch (god)
            {
                case "Hollin": return new[] { "PetalFall", "QW_Pollen", "PetalFall" };
                case "Smoulder": return Silver;
                case "Bellwether": return new[] { "QW_Seed", "QW_Pollen", "QW_Butterfly" };
                case "Morel": return new[] { "QW_Steam" };
                case "Pip":
                case "Undertow": return new[] { "QW_Moth", "QW_Firefly" };
                case "Hush": return new[] { "QW_SnowBokeh", "QW_Sparkle" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>The festivals that light every lamp for the night (the moths come to them).</summary>
        public static bool LampNight(string god) => god == "Pip" || god == "Undertow";

        // ================= Own presets =================

        /// <summary>
        /// Effects made otherwise than the shared table makes them: the shrine's ring held a while (the table's flashes for a
        /// fifth of a second), the memory light over a grave as Quiet Wonders lights it (QWLife), the low mist over the graves.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, QuietWondersFxMath.Preset> Own = new Dictionary<string, QuietWondersFxMath.Preset>
        {
            ["Ring"] = new QuietWondersFxMath.Preset(0f, 0f, 1.6f, 2.4f, 1.8f, 2.3f, 1f, 0.9f, 0.7f, 0.28f),
            ["Grave"] = new QuietWondersFxMath.Preset(0f, 0.2f, 2.5f, 4f, 0.3f, 0.5f, 0.78f, 0.86f, 1f, 0.85f, 0.03f, 0.12f, 0.2f),
            ["LowMist"] = new QuietWondersFxMath.Preset(0.05f, 0.15f, 12f, 18f, 3f, 4.5f, 0.86f, 0.9f, 0.95f, 0.26f, 0.04f, 0f, 0.02f, 2f)
        };

        /// <summary>The effect each own preset makes.</summary>
        public static string OwnName(string preset) => preset == "Ring" ? Ring : preset == "Grave" ? Memory : preset == "LowMist" ? Mist : null;

        /// <summary>Every effect named here (for the tests: each one Quiet Wonders' own, each in the shared table).</summary>
        public static IEnumerable<string> All()
        {
            var all = new HashSet<string> { Ring, Memory, Mist };
            foreach (var d in QuietWondersFxMath.Domains)
            {
                all.UnionWith(Domain(d));
                all.UnionWith(Dark(null, d));
            }
            foreach (var k in OwnOf.Keys)
            {
                all.UnionWith(OwnOf[k]);
                all.UnionWith(Dark(k, ""));
            }
            all.UnionWith(ShrineLights);
            all.UnionWith(Burnt);
            all.UnionWith(Silver);
            foreach (var g in Gods) all.UnionWith(Feast(g));
            return all.OrderBy(x => x, StringComparer.Ordinal);
        }

        /// <summary>The fifteen gods of Rimfolk_Gods.xml by key, with their domains (the gods' own tests check the defs agree).</summary>
        public static readonly string[] Gods = { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Hush", "Undertow", "Helios", "Selene", "Mog", "Murmur", "Ducat", "Revel" };

        public static readonly string[] GodDomains = { "Wild", "Craft", "Hunt", "Dead", "Way", "Machine", "Storm", "Night", "Void", "Hearth", "Night", "Dead", "Waters", "Way", "Hearth" };
    }
}
