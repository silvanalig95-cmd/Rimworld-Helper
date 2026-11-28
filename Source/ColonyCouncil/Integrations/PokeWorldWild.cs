using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Three of the player's PokéWorld picks (28 November 2026), as changes to its defs' own numbers, each undone when its
    /// setting is switched off (<see cref="Apply"/>, at startup and from the settings window). Read by name; nothing without
    /// PokéWorld.
    /// <list type="bullet">
    /// <item>More later stages (pokemonLaterStages): in each land's wild animals, a line's middle stage weighs at least half
    /// its first there and a final form at least a quarter (PokéWorld has a final form 1 in 16), split between the forms
    /// of the same stage (<see cref="PokeWorldWildMath.LandWeights"/>). Each kind comes at its own wild levels, so the later
    /// stages come stronger.</item>
    /// <item>Easier legendary quests (pokemonEasierQuests): its quest conditions ask half the catches and sightings, rounded
    /// up (73 catches of the first generation: 37; three of six named kinds: two).</item>
    /// <item>With taming on (pokemonTaming, Integrations/PokeWorldTaming.cs), its legendaries' wildness is 0.985 instead of
    /// 1: the game tames nothing of wildness 1, and at 0.985 (the thrumbo's) only barely.</item>
    /// </list>
    /// </summary>
    [StaticConstructorOnStartup]
    public static class PokeWorldWild
    {
        public static bool LaterStages => ColonyCouncilMod.Settings?.pokemonLaterStages ?? true;
        public static bool EasierQuests => ColonyCouncilMod.Settings?.pokemonEasierQuests ?? true;
        public static bool Taming => ColonyCouncilMod.Settings?.pokemonTaming ?? true;

        /// <summary>PokéWorld's own weight of each record changed, to put back.</summary>
        private static readonly Dictionary<BiomeAnimalRecord, (BiomeDef land, float own, float raised)> records = new Dictionary<BiomeAnimalRecord, (BiomeDef, float, float)>();
        /// <summary>Each quest count changed: its holder, its field, PokéWorld's own and the halved.</summary>
        private static readonly List<(object holder, FieldInfo field, int own, int half)> counts = new List<(object, FieldInfo, int, int)>();
        /// <summary>Each legendary's wildness entry, with PokéWorld's own.</summary>
        private static readonly List<(StatModifier mod, float own)> wildness = new List<(StatModifier, float)>();

        private static bool read;

        /// <summary>The stage weights as applied now, for the debug log: how many records were raised.</summary>
        public static int Raised => records.Count(r => r.Value.raised > r.Value.own);

        static PokeWorldWild()
        {
            LongEventHandler.ExecuteWhenFinished(Apply);
        }

        /// <summary>Each change as its setting stands now. Never throws.</summary>
        public static void Apply()
        {
            if (!PokeWorldLink.Active) return;
            try
            {
                if (!read)
                {
                    read = true;
                    ReadStages();
                    ReadQuests();
                    ReadWildness();
                }
                var lands = new HashSet<BiomeDef>();
                foreach (var kv in records)
                {
                    float want = LaterStages ? kv.Value.raised : kv.Value.own;
                    if (kv.Key.commonality == want) continue;
                    kv.Key.commonality = want;
                    lands.Add(kv.Value.land);
                }
                foreach (var land in lands)
                {
                    BiomeAnimalsMend.ClearCaches(land);
                    BiomeAnimals.Forget(land);
                }
                foreach (var c in counts) c.field.SetValue(c.holder, EasierQuests ? c.half : c.own);
                foreach (var w in wildness) w.mod.value = Taming ? PokeWorldWildMath.LegendDefWildness(w.own) : w.own;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("PokéWorld: its stage weights, quests and legendaries' wildness", e);
            }
        }

        // ---------------- More later stages ----------------

        private static void ReadStages()
        {
            var into = new Dictionary<string, List<string>>();
            foreach (var race in PokeWorldLink.AllSpecies)
                into[race.defName] = PokeWorldLink.EvolvesInto(race).Where(k => k?.race != null).Select(k => k.race.defName).Distinct().ToList();
            var stages = PokeWorldWildMath.Stages(into);
            foreach (var land in DefDatabase<BiomeDef>.AllDefsListForReading)
            {
                if (land == null) continue;
                foreach (var list in new[] { BiomeAnimals.WildRecords(land), BiomeAnimals.CoastalRecords(land) })
                {
                    if (list == null) continue;
                    var listed = new List<PokeWorldWildMath.Listed>();
                    var byName = new Dictionary<string, BiomeAnimalRecord>();
                    foreach (var r in list)
                    {
                        var race = r?.animal?.race;
                        if (race == null || !PokeWorldLink.IsPokemon(race) || byName.ContainsKey(race.defName)) continue;
                        byName[race.defName] = r;
                        listed.Add(new PokeWorldWildMath.Listed
                        {
                            name = race.defName, line = PokeWorldLink.LineOf(race), own = r.commonality,
                            stage = stages.TryGetValue(race.defName, out int st) ? st : 0,
                            final = !into.TryGetValue(race.defName, out var next) || next.All(n => n == race.defName)
                        });
                    }
                    if (listed.Count == 0) continue;
                    foreach (var kv in PokeWorldWildMath.LandWeights(listed))
                    {
                        var r = byName[kv.Key];
                        if (kv.Value > r.commonality && !records.ContainsKey(r)) records[r] = (land, r.commonality, kv.Value);
                    }
                }
            }
            if (Prefs.DevMode)
                Log.Message("[Rimfolk] PokéWorld: " + records.Count + " later stages weighed up in " + records.Values.Select(v => v.land).Distinct().Count() + " lands.");
        }

        // ---------------- Easier legendary quests ----------------

        private static readonly string[] CountFields = { "allGenerationsMinSeen", "allGenerationsMinCaught" };
        private static readonly string[] RequirementFields = { "minCaught", "minNoLegCaught", "minNoLegSeen", "minSeen" };

        private static void ReadQuests()
        {
            var type = GenTypes.GetTypeInAnyAssembly("PokeWorld.QuestConditionDef");
            if (type == null || !typeof(Def).IsAssignableFrom(type)) return;
            var all = typeof(DefDatabase<>).MakeGenericType(type).GetProperty("AllDefsListForReading", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IEnumerable;
            if (all == null) return;
            foreach (var def in all)
            {
                if (def == null) continue;
                foreach (string name in CountFields) Count(def, name, -1);
                Count(def, "requiredCaughtMinCount", ListCount(def, "requiredKindCaught"));
                Count(def, "requiredSeenMinCount", ListCount(def, "requiredKindSeen"));
                if (AccessTools.Field(type, "generationsRequirements")?.GetValue(def) is IEnumerable reqs)
                    foreach (var req in reqs)
                        if (req != null)
                            foreach (string name in RequirementFields) Count(req, name, -1);
            }
            if (Prefs.DevMode) Log.Message("[Rimfolk] PokéWorld: " + counts.Count + " legendary quest counts read.");
        }

        private static int ListCount(object holder, string field) => AccessTools.Field(holder.GetType(), field)?.GetValue(holder) is ICollection c ? c.Count : -1;

        /// <summary>A count noted with its half; a "this many of the list" one (<paramref name="listCount"/> 0 or more) with -1 read as all of it.</summary>
        private static void Count(object holder, string field, int listCount)
        {
            var f = AccessTools.Field(holder.GetType(), field);
            if (f == null || f.FieldType != typeof(int)) return;
            int own = (int)f.GetValue(holder);
            int half = listCount >= 0 ? PokeWorldWildMath.HalfOfList(own, listCount) : PokeWorldWildMath.Half(own);
            if (half != own) counts.Add((holder, f, own, half));
        }

        // ---------------- The legendaries' wildness ----------------

        private static void ReadWildness()
        {
            foreach (var race in PokeWorldLink.AllSpecies)
            {
                if (!PokeWorldLink.LegendaryRace(race) || race.statBases == null) continue;
                var mod = race.statBases.FirstOrDefault(m => m?.stat == StatDefOf.Wildness);
                if (mod != null && mod.value > PokeWorldWildMath.LegendWildness) wildness.Add((mod, mod.value));
            }
        }
    }
}
