using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The other lands, for the newcomers and the tree not of this land (docs/design/living-land-newcomers.md): each natural land's
    /// climate (its mean temperature and rain over the world's own tiles of it; for a land this world doesn't have, over the tiles
    /// its own worker would take), and their wild plants, trees and animals as the game has them after every mod's patches (the
    /// biome's lists, each plant's and animal's own lands: Wild Crops' and Biome Compatibility Project's additions included).
    /// Worked out once a game and kept until the game loads again; nothing is saved.
    /// </summary>
    public static class NewcomerLands
    {
        /// <summary>A land's climate: mean temperature (°C) and rain (mm a year).</summary>
        public struct Clime
        {
            public float temp, rain;
            public bool known;
        }

        private static Dictionary<BiomeDef, Clime> climes;
        private static Game game;

        /// <summary>A new game or a load: worked out again.</summary>
        public static void Forget()
        {
            climes = null;
            game = null;
        }

        /// <summary>A natural land on the surface: made by the world's generator, not water, not a pocket or space.</summary>
        public static bool Natural(BiomeDef b) => b != null && b.implemented && b.generatesNaturally && !b.isWaterBiome && !b.inVacuum && !b.isBackgroundBiome;

        /// <summary>A land whose life is too strange to come in on a turn of the climate: by name (NewcomerMath.Strange), or one with a permanent condition of its own.</summary>
        public static bool Strange(BiomeDef b) => b == null || NewcomerMath.Strange(b.defName) || !b.biomeMapConditions.NullOrEmpty();

        /// <summary>Every natural land's climate, read from the world once a game.</summary>
        public static Dictionary<BiomeDef, Clime> Climes()
        {
            if (climes != null && game == Current.Game) return climes;
            game = Current.Game;
            climes = new Dictionary<BiomeDef, Clime>();
            try
            {
                Read(climes);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: the lands' climates", e);
            }
            return climes;
        }

        private static void Read(Dictionary<BiomeDef, Clime> into)
        {
            var surface = Find.WorldGrid?.Surface;
            if (surface == null) return;
            int count = surface.TilesCount;
            if (count <= 0) return;
            var sums = new Dictionary<BiomeDef, (double t, double r, double n)>();
            int step = Math.Max(1, count / 40000);
            var land = new List<int>();
            for (int i = 0; i < count; i += step)
            {
                var tile = surface[i];
                if (tile == null || tile.WaterCovered) continue;
                land.Add(i);
                var b = tile.PrimaryBiome;
                if (!Natural(b)) continue;
                sums.TryGetValue(b, out var s);
                sums[b] = (s.t + tile.temperature, s.r + tile.rainfall, s.n + 1);
            }
            // A land this world doesn't have: where its own worker would put it, weighted by how well each tile suits it.
            var absent = DefDatabase<BiomeDef>.AllDefsListForReading.Where(b => Natural(b) && !sums.ContainsKey(b)).ToList();
            if (absent.Count > 0 && land.Count > 0)
            {
                int every = Math.Max(1, land.Count / 600);
                foreach (var b in absent)
                {
                    double t = 0, r = 0, n = 0;
                    try
                    {
                        var worker = b.Worker;
                        if (worker == null) continue;
                        for (int j = 0; j < land.Count; j += every)
                        {
                            var tile = surface[land[j]];
                            float score = worker.GetScore(b, tile, new PlanetTile(land[j], surface));
                            if (score <= 0f || float.IsNaN(score)) continue;
                            t += tile.temperature * score;
                            r += tile.rainfall * score;
                            n += score;
                        }
                    }
                    catch
                    {
                        n = 0;
                    }
                    if (n > 0) sums[b] = (t, r, n);
                }
            }
            foreach (var kv in sums)
                if (kv.Value.n > 0)
                    into[kv.Key] = new Clime { temp = (float)(kv.Value.t / kv.Value.n), rain = (float)(kv.Value.r / kv.Value.n), known = true };
        }

        /// <summary>This map's land: its mean temperature and rain.</summary>
        public static Clime Here(Map map) => new Clime { temp = map?.TileInfo?.temperature ?? 10f, rain = map?.TileInfo?.rainfall ?? 600f, known = map?.TileInfo != null };

        /// <summary>This land's coldest and warmest month (°C, the twelfths' means).</summary>
        public static (float coldest, float warmest) Year(Map map)
        {
            float lo = 99f, hi = -99f;
            for (int i = 0; i < 12; i++)
            {
                float t = GenTemperature.AverageTemperatureAtTileForTwelfth(map.Tile, (Twelfth)i);
                lo = Mathf.Min(lo, t);
                hi = Mathf.Max(hi, t);
            }
            return (lo, hi);
        }

        // ---------------- The lands' life ----------------

        /// <summary>A land's wild plants and the game's weight for each there: its own list (patches included), and the plants that name it.</summary>
        public static List<(ThingDef def, float weight)> PlantsOf(BiomeDef b)
        {
            var list = new List<(ThingDef, float)>();
            if (b == null) return list;
            var seen = new HashSet<ThingDef>();
            List<ThingDef> all = null;
            try
            {
                all = b.AllWildPlants;
            }
            catch
            {
                all = null;
            }
            if (all != null)
                foreach (var d in all)
                    if (d?.plant != null && seen.Add(d))
                        list.Add((d, Weight(b, d, 0.1f)));
            if (b.wildPlants != null)
                foreach (var rec in b.wildPlants)
                    if (rec?.plant?.plant != null && seen.Add(rec.plant))
                        list.Add((rec.plant, Mathf.Max(0.02f, rec.commonality)));
            return list;
        }

        private static float Weight(BiomeDef b, ThingDef d, float fallback)
        {
            try
            {
                float w = b.CommonalityOfPlant(d);
                return w > 0f ? w : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>The plants this map's land grows wild: its spawner's (the biome's, the tile's features'), and every land on the map's.</summary>
        public static HashSet<ThingDef> OwnPlants(Map map)
        {
            var own = new HashSet<ThingDef>();
            if (map == null) return own;
            try
            {
                foreach (var d in map.wildPlantSpawner?.AllWildPlants ?? new List<ThingDef>()) own.Add(d);
                foreach (var b in map.Biomes)
                    foreach (var (d, _) in PlantsOf(b))
                        own.Add(d);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: the land's own plants", e);
            }
            return own;
        }

        /// <summary>A plant that may come in from another land: a wild plant of the land's kind (LandPlants.Wildling), a real plant, not a stump, a great tree or an eerie one.</summary>
        public static bool PlantNewcomer(ThingDef d) =>
            LandPlants.Wildling(d) && d.thingClass != null && typeof(Plant).IsAssignableFrom(d.thingClass) && !d.plant.isStump && d.plant.treeCategory != TreeCategory.Super
            && NewcomerMath.TreeNameAllowed(d.defName, d.label);

        /// <summary>A tree that may come from far away: a real tree of ordinary size, wood or fruit, none of the eerie or great ones (NewcomerMath.TreeNameAllowed).</summary>
        public static bool TreeFromAfar(ThingDef d)
        {
            if (d?.plant == null || !d.plant.IsTree || !LandPlants.Wildling(d) || d.thingClass == null || !typeof(Plant).IsAssignableFrom(d.thingClass)) return false;
            if (d.plant.isStump || d.plant.treeCategory != TreeCategory.Full || !NewcomerMath.TreeNameAllowed(d.defName, d.label)) return false;
            var h = d.plant.harvestedThingDef;
            if (h == null) return true;
            if (h.ingestible != null) return (h.ingestible.foodType & FoodTypeFlags.Meat) == 0;
            return h.stuffProps?.categories?.Contains(StuffCategoryDefOf.Woody) == true;
        }

        /// <summary>A newcomer plant can live in this land: grows in its warmest month; one that dies once leafless less likely where winter freezes.</summary>
        public static float Fit(ThingDef d, float coldest, float warmest) =>
            NewcomerMath.PlantFit(d.plant.minOptimalGrowthTemperature, warmest, d.plant.dieIfLeafless, coldest);

        /// <summary>
        /// A plant for newcomers from the lands that are this one's neighbours the way the climate turned (NewcomerMath.Neighbour):
        /// one of their wild plants this land doesn't grow and that hasn't come before, by the land's nearness, the game's weight
        /// for it there (eased) and how it would fare here; after a warm turn, trees twice as likely. Null when none fits.
        /// </summary>
        public static ThingDef PickPlant(Map map, NewcomerDir dir, ICollection<string> known)
        {
            var here = Here(map);
            var (coldest, warmest) = Year(map);
            var own = OwnPlants(map);
            var mine = new HashSet<BiomeDef>(map.Biomes);
            var weights = new Dictionary<ThingDef, float>();
            foreach (var kv in Climes())
            {
                var b = kv.Key;
                if (mine.Contains(b) || Strange(b)) continue;
                float w = NewcomerMath.Neighbour(dir, here.temp, here.rain, kv.Value.temp, kv.Value.rain);
                if (w <= 0f) continue;
                foreach (var (d, c) in PlantsOf(b))
                {
                    if (own.Contains(d) || known.Contains(d.defName) || !PlantNewcomer(d)) continue;
                    float pw = w * Mathf.Sqrt(Mathf.Clamp(c, 0.02f, 4f)) * Fit(d, coldest, warmest) * (dir == NewcomerDir.Warm && d.plant.IsTree ? 2f : 1f);
                    if (pw <= 0f) continue;
                    if (!weights.TryGetValue(d, out float had) || pw > had) weights[d] = pw;
                }
            }
            return weights.Count == 0 ? null : weights.RandomElementByWeight(kv => kv.Value).Key;
        }

        /// <summary>A wild animal that may come in from another land (NewcomerMath.AnimalFits), as PokéWorld lets one roam wild.</summary>
        public static bool AnimalNewcomer(PawnKindDef k)
        {
            if (k?.race?.race == null) return false;
            var r = k.RaceProps;
            if (!NewcomerMath.AnimalFits(r.Animal, r.Humanlike, r.Insect, r.Dryad, r.IsMechanoid, r.IsAnomalyEntity, r.baseBodySize, k.combatPower)) return false;
            return !PokeWorldLink.IsPokemon(k) || PokeWorldLink.Allows(k);
        }

        /// <summary>
        /// An animal for newcomers from the neighbouring lands the way the climate turned: one of their wild animals that doesn't live
        /// here, hasn't come before, can stand the weather now and this land's year, by the land's nearness and the game's weight for
        /// it there (eased). Null when none fits.
        /// </summary>
        public static PawnKindDef PickAnimal(Map map, NewcomerDir dir, ICollection<string> known)
        {
            var here = Here(map);
            var (coldest, warmest) = Year(map);
            var own = GreatHerds.LandAnimals(map);
            var mine = new HashSet<BiomeDef>(map.Biomes);
            var weights = new Dictionary<PawnKindDef, float>();
            foreach (var kv in Climes())
            {
                var b = kv.Key;
                if (mine.Contains(b) || Strange(b)) continue;
                float w = NewcomerMath.Neighbour(dir, here.temp, here.rain, kv.Value.temp, kv.Value.rain);
                if (w <= 0f) continue;
                foreach (var k in BiomeAnimals.Of(b))
                {
                    if (k == null || own.Contains(k) || known.Contains(k.defName) || !AnimalNewcomer(k)) continue;
                    float c = BiomeAnimals.Commonality(b, k);
                    if (c <= 0f) continue;
                    if (!map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(k.race, 0f)) continue;
                    float lo = k.race.GetStatValueAbstract(StatDefOf.ComfyTemperatureMin), hi = k.race.GetStatValueAbstract(StatDefOf.ComfyTemperatureMax);
                    if (!NewcomerMath.AnimalYearFits(lo, hi, coldest, warmest)) continue;
                    float aw = w * Mathf.Sqrt(Mathf.Clamp(c, 0.02f, 4f));
                    if (!weights.TryGetValue(k, out float had) || aw > had) weights[k] = aw;
                }
            }
            // As those lands' spawners would send them: PokéWorld's slider first, then by weight (WildLife.Shares), so its hundreds
            // of species don't crowd out the lands' own animals.
            var shares = WildLife.Shares(weights.Select(kv => (kv.Key, kv.Value))).Where(kv => kv.Value > 0f).ToList();
            return shares.Count == 0 ? null : shares.RandomElementByWeight(kv => kv.Value).Key;
        }

        /// <summary>
        /// A tree from far away for this map: any tree of the player's game that may come (TreeFromAfar) and doesn't grow wild here,
        /// by how near its land is (NewcomerMath.TreeFrom; the strange lands' seldom, a tree no land grows wild as one part way
        /// off), and that grows in this land's warmest month. With the land it grows wild in, or null for none.
        /// </summary>
        public static (ThingDef tree, BiomeDef from) PickTree(Map map, ICollection<string> not)
        {
            var here = Here(map);
            var (_, warmest) = Year(map);
            var own = OwnPlants(map);
            var weights = new Dictionary<ThingDef, (float w, BiomeDef from)>();
            foreach (var kv in Climes())
            {
                var b = kv.Key;
                float w = NewcomerMath.TreeFrom(here.temp, here.rain, kv.Value.temp, kv.Value.rain) * (Strange(b) ? NewcomerMath.TreeFromStrange : 1f);
                foreach (var (d, _) in PlantsOf(b))
                {
                    if (own.Contains(d) || not.Contains(d.defName) || !TreeFromAfar(d) || d.plant.minOptimalGrowthTemperature > warmest) continue;
                    if (!weights.TryGetValue(d, out var had) || w > had.w) weights[d] = (w, b);
                }
            }
            // The trees no land grows wild: an orchard's, a landmark's, a tree that is only sown.
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (weights.ContainsKey(d) || own.Contains(d) || not.Contains(d.defName) || !TreeFromAfar(d) || d.plant.minOptimalGrowthTemperature > warmest) continue;
                weights[d] = (NewcomerMath.TreeFromNowhere, null);
            }
            if (weights.Count == 0) return (null, null);
            var pick = weights.RandomElementByWeight(kv => kv.Value.w);
            return (pick.Key, pick.Value.from);
        }

        /// <summary>Which way another land lies from this one by its climate, for the words: warmer, colder, wetter or drier (the larger difference), or none when unknown.</summary>
        public static NewcomerDir WayOf(Map map, BiomeDef b)
        {
            if (b == null || !Climes().TryGetValue(b, out var c)) return NewcomerDir.None;
            var here = Here(map);
            float dt = (c.temp - here.temp) / 6f, rr = NewcomerMath.RainLean(here.rain, c.rain) / 0.6f;
            if (Mathf.Abs(dt) < 0.5f && Mathf.Abs(rr) < 0.5f) return NewcomerDir.None;
            if (Mathf.Abs(dt) >= Mathf.Abs(rr)) return dt > 0f ? NewcomerDir.Warm : NewcomerDir.Cold;
            return rr > 0f ? NewcomerDir.Wet : NewcomerDir.Dry;
        }

        /// <summary>Dev: the lands that are this one's neighbours each way, with their weight.</summary>
        internal static string DevNeighbours(Map map)
        {
            var here = Here(map);
            var sb = new System.Text.StringBuilder();
            sb.Append("This land: ").Append(here.temp.ToString("0.0")).Append(" °C, ").Append(here.rain.ToString("0")).Append(" mm; ").Append(Climes().Count).AppendLine(" lands known.");
            foreach (NewcomerDir dir in new[] { NewcomerDir.Warm, NewcomerDir.Cold, NewcomerDir.Wet, NewcomerDir.Dry })
            {
                var list = Climes().Where(kv => !Strange(kv.Key) && !map.Biomes.Contains(kv.Key))
                    .Select(kv => (kv.Key, w: NewcomerMath.Neighbour(dir, here.temp, here.rain, kv.Value.temp, kv.Value.rain))).Where(x => x.w > 0f).OrderByDescending(x => x.w).Take(6);
                sb.Append(dir).Append(": ").AppendLine(string.Join(", ", list.Select(x => x.Key.defName + " " + x.w.ToString("0.00"))));
            }
            return sb.ToString();
        }
    }
}
