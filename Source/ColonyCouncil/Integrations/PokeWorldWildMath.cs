using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure part of the player's four PokéWorld picks (28 November 2026; Integrations/PokeWorldWild.cs,
    /// PokeWorldTaming.cs, PokeWorldVisits.cs). The player: "it's just always base evolution and very weak Pokemon ever
    /// appearing ... Can we change this to be the full variety, even like legendaries occasionally? ... I should also be able
    /// to tame them in addition to catching. And taming should be difficult according to the Pokemon". Their picks: more
    /// later stages, rare legendary visits, easier legendary quests, and taming that is hard by rarity.
    /// </summary>
    public static class PokeWorldWildMath
    {
        // ---------------- More later stages ----------------
        // PokéWorld's lands weigh a line's later stages far down (Caterpie 0.25, Metapod 0.0625, Butterfree 0.0156: a final
        // form 1 in 16 of its first). Each later stage is raised to a share of the line's first in the same land, by how far
        // along the line it is (the player, 5 December 2026: "for one third level generation or evolution, Pokemon, there
        // should be 3 second stage and 5 first stage"): five of the first to three of the second to one of the third, so a
        // second stage (a two-stage line's final form too) three fifths of the first, a third stage a fifth; never lowered.
        // A share, not a count: each wild pick is still a chance.

        public const float SecondShare = 0.6f, ThirdShare = 0.2f;

        /// <summary>
        /// A later stage's weight in a land: <paramref name="own"/> (PokéWorld's) raised to its share of the line's first in
        /// that land (<paramref name="first"/>) by its <paramref name="depth"/> (1 the second stage, 2 the third), split between
        /// the <paramref name="siblings"/> of the line at the same stage there (Eevee's eight). Depth 0 is the first itself,
        /// left as it is.
        /// </summary>
        public static float StageWeight(float own, float first, int depth, int siblings)
        {
            if (depth <= 0 || float.IsNaN(first) || first <= 0f || float.IsNaN(own)) return own;
            float target = first * (depth == 1 ? SecondShare : ThirdShare) / Math.Max(1, siblings);
            return Math.Max(own, target);
        }

        /// <summary>
        /// Each species' stage in its line: 0 for one nothing evolves into, else one more than the deepest of those that
        /// evolve into it. <paramref name="evolvesInto"/> gives each species the ones it evolves into; a loop counts once.
        /// </summary>
        public static Dictionary<string, int> Stages(IDictionary<string, List<string>> evolvesInto)
        {
            var parents = new Dictionary<string, List<string>>();
            foreach (var kv in evolvesInto)
            {
                if (!parents.ContainsKey(kv.Key)) parents[kv.Key] = new List<string>();
                foreach (var child in kv.Value ?? new List<string>())
                {
                    if (child == null || child == kv.Key) continue;
                    if (!parents.TryGetValue(child, out var list)) parents[child] = list = new List<string>();
                    if (!list.Contains(kv.Key)) list.Add(kv.Key);
                }
            }
            var stages = new Dictionary<string, int>();
            int StageOf(string s, HashSet<string> path)
            {
                if (stages.TryGetValue(s, out int known)) return known;
                if (!path.Add(s)) return 0;
                int best = 0;
                foreach (var p in parents.TryGetValue(s, out var ps) ? ps : new List<string>())
                    best = Math.Max(best, StageOf(p, path) + 1);
                path.Remove(s);
                stages[s] = best;
                return best;
            }
            foreach (var s in parents.Keys.ToList()) StageOf(s, new HashSet<string>());
            return stages;
        }

        /// <summary>One species listed in a land, for <see cref="LandWeights"/>.</summary>
        public struct Listed
        {
            public string name;
            public int line, stage;
            public bool final;
            public float own;
        }

        /// <summary>
        /// The weights of a land's listed Pokémon with later stages raised: in each line (by number; 0 counts as a line of its
        /// own), the first is the listed one of the lowest stage, and every later stage is weighed against it.
        /// </summary>
        public static Dictionary<string, float> LandWeights(IEnumerable<Listed> listed)
        {
            var result = new Dictionary<string, float>();
            var all = listed.Where(l => l.name != null).ToList();
            foreach (var group in all.GroupBy(l => l.line <= 0 ? "solo:" + l.name : "line:" + l.line))
            {
                var members = group.ToList();
                int low = members.Min(m => m.stage);
                float first = members.Where(m => m.stage == low).Max(m => m.own);
                foreach (var m in members)
                {
                    int siblings = members.Count(o => o.stage == m.stage);
                    result[m.name] = StageWeight(m.own, first, m.stage - low, siblings);
                }
            }
            return result;
        }

        // ---------------- Taming, hard by rarity ----------------
        // The game's chance to tame falls with the animal's wildness (its own curve: none at 1, full at a half, twice at 0).
        // A Pokémon is tamed as if at least this wild, by PokéWorld's rarity: up to 3 (first stages, the common ones) as
        // itself, 4 to 6 at least 0.75, 7 to 9 at least 0.9, a legendary 0.985 (the thrumbo's: barely, by a master handler).

        public const float RareWildness = 0.75f, VeryRareWildness = 0.9f, LegendWildness = 0.985f;

        /// <summary>The wildness a Pokémon of this rarity is tamed at (its own, raised by rarity; a legendary's always <see cref="LegendWildness"/>).</summary>
        public static float TamingWildness(int rarity, bool legendary, float own)
        {
            if (float.IsNaN(own)) own = 0.5f;
            if (legendary || rarity >= 10) return LegendWildness;
            float floor = rarity >= 7 ? VeryRareWildness : rarity >= 4 ? RareWildness : 0f;
            return Math.Max(own, floor);
        }

        /// <summary>A legendary's wildness with taming on: just under the game's limit (it tames nothing at 1), never raised.</summary>
        public static float LegendDefWildness(float own) => float.IsNaN(own) ? own : Math.Min(own, LegendWildness);

        // ---------------- Easier legendary quests ----------------

        /// <summary>Half a quest's count, rounded up (73 catches: 37; three of six named kinds: two); nothing and "all of the list" (-1) as they are.</summary>
        public static int Half(int n) => n <= 0 ? n : (n + 1) / 2;

        /// <summary>A "this many of the list" count halved: -1 (all of a list of <paramref name="listCount"/>) becomes half the list.</summary>
        public static int HalfOfList(int n, int listCount) => n < 0 ? (listCount > 0 ? Half(listCount) : n) : Half(n);

        // ---------------- Rare legendary visits ----------------
        // About once in a few years a legendary of the land's kind walks onto the map, stays a few days and leaves.

        public const int DayTicks = 60000, YearTicks = 60 * DayTicks;

        /// <summary>At least a year from the game's start and from the last visit; then a chance a day of one in 120 (about two years more, on average).</summary>
        public const float DailyChance = 1f / 120f;

        public const int StayMinTicks = 2 * DayTicks, StayMaxTicks = 4 * DayTicks;

        /// <summary>A visit may come: a year since the last (or since the game began, with none yet).</summary>
        public static bool VisitDue(int now, int last) => now >= 0 && now - Math.Max(0, last) >= YearTicks;

        /// <summary>What the land is like, for which legendary fits it.</summary>
        public struct Land
        {
            public bool cold, hot, dry, wet, coast, hills, forest, swamp;
        }

        /// <summary>One of PokéWorld's types fits this land: ice in the cold, fire and ground in the heat and the dry, water by the sea and in the wet...</summary>
        public static bool TypeFits(string type, Land l)
        {
            switch (type)
            {
                case "Ice": return l.cold;
                case "Fire": return l.hot || l.dry;
                case "Ground": return l.dry || l.hills;
                case "Rock":
                case "Steel": return l.hills;
                case "Water": return l.coast || l.wet || l.swamp;
                case "Grass":
                case "Bug": return l.forest || l.wet;
                case "Electric": return l.wet || l.hills;
                case "Flying": return l.hills || l.coast;
                case "Fairy": return l.forest;
                case "Poison": return l.swamp;
                default: return false;
            }
        }

        /// <summary>How likely a legendary of these types is picked for this land: 1, and 3 more for each type that fits it.</summary>
        public static float VisitWeight(IEnumerable<string> types, Land l) => 1f + 3f * (types ?? Enumerable.Empty<string>()).Distinct().Count(t => TypeFits(StripType(t), l));

        /// <summary>A type's def name as PokéWorld has it (PW_Fire, or Fire) to the bare type.</summary>
        public static string StripType(string t) => t == null ? null : t.StartsWith("PW_", StringComparison.Ordinal) ? t.Substring(3) : t;
    }
}
