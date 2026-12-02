using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyCouncil
{
    // The content round 10's part for the region (docs/content-round-10-peoples.md, prefix R10P): the hamlet's harvest by its land
    // (left by the review of diplomacy and the region, docs/review-diplomacy-region.md: "crops by its land would be a new rule, left for
    // a content round"), and three new fortunes of the region, world events that move its towns' fortunes (RegionFortunes, the def's
    // prosperity), their traders' prices (RegionPricesMath) and show at the gate: wolves at the folds, a good clip, a new seam. Each in
    // its people's age's form (SituationWorker_Variety's tags), their goods drawn from what the player's mods put in the game.

    /// <summary>The hamlet's harvest by its land: a crop that grows on the hamlet's tile, the active mods' first, the game's own after.</summary>
    public static class R10PRegion
    {
        private static readonly Dictionary<ThingDef, bool> sown = new Dictionary<ThingDef, bool>();

        /// <summary>A crop the colony could sow yields this (a plant with sow tags whose harvest it is, an orchard's tree too): never a wild-only fruit.</summary>
        public static bool Sown(ThingDef crop)
        {
            if (crop == null) return false;
            if (sown.TryGetValue(crop, out bool ok)) return ok;
            ok = DefDatabase<ThingDef>.AllDefsListForReading.Any(d => d?.plant != null && d.plant.harvestedThingDef == crop && d.plant.Sowable);
            sown[crop] = ok;
            return ok;
        }

        /// <summary>The land of a tile (its average warmth and rain), temperate when it can't be read.</summary>
        public static HarvestLand LandOf(PlanetTile tile)
        {
            try
            {
                var t = tile.Valid ? Find.WorldGrid[tile] : null;
                return t == null ? HarvestLand.Temperate : R10PMath.LandOf(t.temperature, t.rainfall);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("region: a hamlet's land", e);
                return HarvestLand.Temperate;
            }
        }

        /// <summary>The crops of the land that are in the game and sown, in the land's order.</summary>
        public static List<ThingDef> CropsOf(HarvestLand land) =>
            R10PMath.Crops(land).Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).Where(d => d != null && Sown(d)).ToList();

        /// <summary>
        /// This year's harvest of a hamlet at <paramref name="town"/>: one of its land's crops, the same all year and turning round
        /// them from year to year; the land's own of the game when none of the mods' is in it; null only if even that is missing.
        /// </summary>
        public static ThingDef HarvestCrop(Settlement town, int year)
        {
            if (town == null) return null;
            var land = LandOf(town.Tile);
            var crops = CropsOf(land);
            int i = R10PMath.CropIndex(crops.Count, town.ID, year);
            return i >= 0 ? crops[i] : DefDatabase<ThingDef>.GetNamedSilentFail(R10PMath.Fallback(land));
        }
    }

    /// <summary>What the round's three fortunes share: the town's land and its beasts, the goods their people sell at the gate.</summary>
    public static class R10PFortunes
    {
        /// <summary>The land of their town nearest the colony, else the colony's own.</summary>
        public static BiomeDef BiomeOf(Faction f, Map map)
        {
            var town = f != null ? WorldSituationWorker.NearestTown(f, map) : null;
            try
            {
                return (town != null && town.Tile.Valid ? Find.WorldGrid[town.Tile]?.PrimaryBiome : null) ?? map?.Biome;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("region: a town's land", e);
                return map?.Biome;
            }
        }

        private static IEnumerable<PawnKindDef> Wild(BiomeDef biome) =>
            BiomeAnimals.Of(biome).Where(k => k?.race?.race != null && k.RaceProps.Animal && !k.RaceProps.Insect && !k.RaceProps.Dryad && !k.RaceProps.IsAnomalyEntity)
            ?? Enumerable.Empty<PawnKindDef>();

        /// <summary>The land's hunters big enough to take a fold's beasts: its wild predators of a body of 0.6 or more, the commonest likeliest.</summary>
        public static PawnKindDef Predator(BiomeDef biome) =>
            Wild(biome).Where(k => k.RaceProps.predator && k.RaceProps.baseBodySize >= 0.6f && !PokeWorldLink.IsPokemon(k))
                .RandomElementByWeightWithFallback(k => Math.Max(0.01f, BiomeAnimals.Commonality(biome, k)))
            ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("Wolf_Timber");

        /// <summary>A shearable beast's wool, by its race.</summary>
        public static ThingDef WoolOf(ThingDef race) => race?.GetCompProperties<CompProperties_Shearable>()?.woolDef;

        /// <summary>
        /// The clip's wool: of a shearable beast that lives wild on their land (a mod's mammoth or camel, the game's alpaca or bison),
        /// else of the game's farm sheep; and the beast, for the words.
        /// </summary>
        public static ThingDef Wool(BiomeDef biome, out PawnKindDef beast)
        {
            beast = Wild(biome).Where(k => WoolOf(k.race) != null).RandomElementByWeightWithFallback(k => Math.Max(0.01f, BiomeAnimals.Commonality(biome, k)));
            if (beast != null) return WoolOf(beast.race);
            beast = DefDatabase<PawnKindDef>.GetNamedSilentFail("Sheep");
            return WoolOf(beast?.race) ?? DefDatabase<ThingDef>.GetNamedSilentFail("WoolSheep");
        }

        /// <summary>A kind's label for many of them ("timber wolves").</summary>
        public static string Many(PawnKindDef k) => k == null ? "" : k.GetLabelPlural();

        /// <summary>Their goods at the gate: a share of about the round's worth, at a share of its worth (in tens).</summary>
        public static void Goods(SituationContext ctx, ThingDef d, float share)
        {
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, R10PMath.GoodsWorth), share);
        }
    }

    // ===================== Wolves at the folds =====================

    /// <summary>
    /// Wolves at the folds (a hard year): the land's own hunters ({TALE}: the biggest likely predator of their town's land, a mod's
    /// too) are taking the folds of a friendly people's town. Their herders ask for the colony's best shot for a few days (the far
    /// errand), and later their hunters bring the pelts of the ones they killed to sell at the gate ({THING}: that beast's own leather).
    /// Their wool and leather go dear at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R10PWolves : SituationWorker_Variety
    {
        public override bool Cast(WorldSituation s, Map map)
        {
            if (!base.Cast(s, map)) return false;
            var k = R10PFortunes.Predator(R10PFortunes.BiomeOf(s.ctx.faction, map));
            if (k == null) return false;
            s.ctx.note = k.defName;
            s.ctx.tale = R10PFortunes.Many(k);
            return true;
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "pelts") return true;
            var k = DefDatabase<PawnKindDef>.GetNamedSilentFail(s.ctx.note ?? "");
            var leather = k?.race?.race?.leatherDef ?? DefDatabase<ThingDef>.GetNamedSilentFail("Leather_Plain");
            if (leather == null) return false;
            R10PFortunes.Goods(ctx, leather, 0.8f);
            return true;
        }
    }

    // ===================== A good clip =====================

    /// <summary>
    /// A good clip (a good year): the flocks of a friendly people's town ({TALE}: a shearable beast of their land, a mod's too) gave more
    /// wool than in years. Their carters sell it cheap at the gate ({THING}: that beast's wool), and a spinner of theirs may show the
    /// colony's crafter their way with it. Cloth and leather go cheap at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R10PClip : SituationWorker_Variety
    {
        public override bool Cast(WorldSituation s, Map map)
        {
            if (!base.Cast(s, map)) return false;
            var wool = R10PFortunes.Wool(R10PFortunes.BiomeOf(s.ctx.faction, map), out var beast);
            if (wool == null) return false;
            s.ctx.note = wool.defName;
            s.ctx.tale = beast != null ? R10PFortunes.Many(beast) : wool.label;
            return true;
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "clip") return true;
            var wool = DefDatabase<ThingDef>.GetNamedSilentFail(s.ctx.note ?? "") ?? DefDatabase<ThingDef>.GetNamedSilentFail("WoolSheep");
            if (wool == null) return false;
            R10PFortunes.Goods(ctx, wool, R10PMath.CheapShare);
            return true;
        }
    }

    // ===================== A new seam =====================

    /// <summary>
    /// A new seam (a good year): a friendly people's miners have struck a new seam near their town. Their smiths sell its metal cheap at
    /// the gate ({THING}: steel, plasteel for a spacer people), and their foreman may teach the colony's miner how they timber the new
    /// shaft. Steel goes cheap at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R10PSeam : SituationWorker_Variety
    {
        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "metal") return true;
            var d = DefDatabase<ThingDef>.GetNamedSilentFail(R10PMath.SeamMetal(R9WWorld.AgeOf(s.ctx.faction))) ?? ThingDefOf.Steel;
            R10PFortunes.Goods(ctx, d, R10PMath.CheapShare);
            return true;
        }
    }
}
