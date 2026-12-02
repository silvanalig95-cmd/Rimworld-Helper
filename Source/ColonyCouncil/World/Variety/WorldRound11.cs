using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 11's world events (docs/content-round-11-world.md, R11W-W1 to R11W-W6; Defs/WorldSituationDefs/
    // Rimfolk_Round11_World.xml): the herb year (a year of plenty for medicine), the lambing (a spring of young in the folds),
    // the grass fire (open land in summer), the fever season (hot wet land), the low water (a friendly town on a river or
    // the coast in summer), and the great clearing (wooded land in the cold months). Each in its people's age's form
    // (SituationWorker_Variety's tags) and on the frame's own effects: visitors at the gate, goods carried out, sold, bought
    // and set down, the far errand, the region's fortunes (the defs' prosperity) and prices (RegionPricesMath). Their own
    // pieces are the goods each beat sells or asks for ({THING}, {COUNT}) and the young beasts handed over at the gate. The
    // pure rules are R11WMath (Round11WorldMath.cs).

    /// <summary>What the round's world events share: the land as Rimfolk reads it, and the goods of a people's age.</summary>
    public static class R11WWorld
    {
        /// <summary>The colony's land is wooded (the biome's own words: forest, the northern forest, jungle, marsh).</summary>
        public static bool Wooded(Map map)
        {
            var l = Lands.Of(map);
            return l.Contains("forest") || l.Contains("boreal") || l.Contains("jungle") || l.Contains("swamp");
        }

        public static float Temp(Map map) => map?.TileInfo?.temperature ?? float.NaN;

        public static float Rain(Map map) => map?.TileInfo?.rainfall ?? float.NaN;

        /// <summary>The medicine of a people's age: the game's herbal medicine for the old ages, its industrial medicine after.</summary>
        public static ThingDef Medicine(Faction f) =>
            R9WWorld.AgeOf(f) <= 1 ? R9WWorld.First("MedicineHerbal", "MedicineIndustrial") : R9WWorld.First("MedicineIndustrial", "MedicineHerbal");

        /// <summary>
        /// The water a town's tile lies on, read as Rimfolk reads a map's (Strangers/Lands.cs): "river", "coast" or "lake",
        /// null for none.
        /// </summary>
        public static string WaterOf(PlanetTile tile)
        {
            try
            {
                if (!tile.Valid) return null;
                var t = Find.WorldGrid[tile];
                if (t == null) return null;
                if (t is SurfaceTile surface && !surface.Rivers.NullOrEmpty()) return "river";
                bool coast = t.IsCoastal, lake = false;
                var mutators = t.Mutators;
                if (mutators != null)
                    foreach (var m in mutators)
                    {
                        string n = m?.defName?.ToLowerInvariant();
                        if (n == null) continue;
                        if (n.Contains("river")) return "river";
                        if (n.Contains("coast") || n.Contains("fjord") || n.Contains("bay") || n.Contains("peninsula") || n.Contains("archipelago")) coast = true;
                        if (n.Contains("lake") && !n.Contains("drylake")) lake = true;
                    }
                return coast ? "coast" : lake ? "lake" : null;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 world events: a town's water", e);
                return null;
            }
        }

        /// <summary>A friendly people's towns within reach on a river, a lake or the coast, nearest first.</summary>
        public static List<(Faction f, Settlement town, string water)> WaterTowns(SituationFactionNeed need, Map map)
        {
            var list = new List<(Faction, Settlement, string)>();
            if (map == null || need == null) return list;
            foreach (var f in WorldSituationWorker.Candidates(need, null, map))
                foreach (var town in WorldSituationWorker.TownsOf(f, map))
                {
                    if (WorldSituationWorker.Distance(map, town) > R11WMath.LowWaterTiles) continue;
                    string w = WaterOf(town.Tile);
                    if (w != null) list.Add((f, town, w));
                }
            return list.OrderBy(x => WorldSituationWorker.Distance(map, x.Item2)).ToList();
        }
    }

    /// <summary>
    /// Young beasts handed over at the gate (the lambing, R11W-W2): <see cref="count"/> of {THING}'s kind, weaned and not yet
    /// grown, the colony's from the moment they are set down beside the herder at the gate (by <see cref="by"/> Home: beside
    /// the colonist who comes home with one). A little of Quiet Wonders' dust where they are let down, the game's after.
    /// </summary>
    public class WorldEffect_R11WYoung : WorldEffect
    {
        public int count = 1;
        public GoodsBy by = GoodsBy.Outsiders;

        /// <summary>A kind's label for this many ("goat", "goats").</summary>
        public static string Many(string label, int n) => n == 1 ? label : Find.ActiveLanguageWorker?.Pluralize(label, n) ?? label;

        public static PawnKindDef KindOf(ThingDef race) =>
            race == null ? null : DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.race == race && k.RaceProps.Animal);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var d = ctx?.thing;
            if (d == null || !Allowed(ctx)) return;
            string many = Many(d.label, count);
            sheet.Add(ImpactKind.People, 1, "CC_R11W_Young_Impact".Translate(count, many).Resolve(), "CC_R11W_Young_ImpactBrief".Translate(Many(d.label, 2)).Resolve(), "r11wyoung");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            var kind = KindOf(ctx?.thing);
            if (map == null || kind == null || !Gate(ctx)) return;
            var near = by == GoodsBy.Home && ctx.a != null && ctx.a.Spawned && ctx.a.Map == map ? ctx.a.Position
                : ctx.stranger != null && ctx.stranger.Spawned && ctx.stranger.Map == map ? ctx.stranger.Position : DropCellFinder.TradeDropSpot(map);
            var made = new List<Pawn>();
            try
            {
                // Weaned and not yet grown: half the age at which the kind is grown.
                float grown = kind.RaceProps.lifeStageAges.NullOrEmpty() ? 1f : kind.RaceProps.lifeStageAges.Last().minAge;
                for (int i = 0; i < Mathf.Max(1, count); i++)
                {
                    var young = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true,
                        fixedBiologicalAge: Mathf.Max(0.05f, grown * 0.5f), fixedChronologicalAge: Mathf.Max(0.05f, grown * 0.5f)));
                    if (young == null) continue;
                    var cell = CellFinder.RandomClosewalkCellNear(near, map, 3);
                    GenSpawn.Spawn(young, cell, map);
                    made.Add(young);
                    if (!QWSweep.Kick(map, cell, 0.6f)) FleckMaker.ThrowDustPuff(cell, map, 0.6f);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 world events: the young beasts", e);
            }
            if (made.Count > 0)
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R11W_Young_Given".Translate(made.Count, Many(kind.race.label, made.Count)).Resolve(), new LookTargets(made),
                    MessageTypeDefOf.PositiveEvent);
        }
    }

    // ===================== R11W-W1. The herb year =====================

    /// <summary>
    /// The herb year (R11W-W1): in spring and summer, on land where herbs grow (R11WMath.HerbYearFits), a friendly people's
    /// gatherers have more than they can use. Their herb-sellers sell medicine of their age cheaply at the gate ({THING},
    /// {COUNT}); later their herb-keeper asks the colony's best grower to their gardens (the far errand) or shows them the
    /// herbs at the gate. Medicine is cheap at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R11WHerbYear : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => R11WMath.HerbYearFits(R11WWorld.Temp(map), R11WWorld.Rain(map));

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key == "herbs")
            {
                var d = R11WWorld.Medicine(s.ctx.faction);
                if (d == null) return false;
                ctx.thing = d;
                ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 200f), R11WMath.CheapShare);
                return true;
            }
            if (beat.key == "garden")
            {
                // What the grower brings home from their gardens: herbal medicine, whatever the age (the gardens grow herbs).
                ctx.thing = R9WWorld.First("MedicineHerbal", "MedicineIndustrial");
                return ctx.thing != null;
            }
            return true;
        }
    }

    // ===================== R11W-W2. The lambing =====================

    /// <summary>
    /// The lambing (R11W-W2): in spring, anywhere a flock can winter, a friendly people's flocks have had more young than the
    /// folds can take. Their herders bring a pair of young beasts of a farm kind that can live on the colony's land now
    /// ({THING}; {COUNT} their price), for silver or for hay; later they ask a hand for the lambing (the far errand), paid with
    /// one young beast. The kind is chosen once and kept (the event's note).
    /// </summary>
    public class SituationWorker_R11WLambing : SituationWorker_Variety
    {
        /// <summary>Farm beasts of a fold, the game's first, a mod's after: the first that can live on the colony's land now are picked from.</summary>
        public static readonly string[] Folds = { "Sheep", "Goat", "Alpaca", "Yak", "Cow", "Muskox", "AEXP_Camel" };

        public static List<ThingDef> Kinds(Map map) =>
            Folds.Select(n => DefDatabase<PawnKindDef>.GetNamedSilentFail(n)).Where(k => k?.race?.race != null && k.RaceProps.Animal
                && (map == null || map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(k.race, 0f))).Select(k => k.race).Distinct().ToList();

        protected override bool CanHappen(Map map) => R11WMath.LambingFits(R11WWorld.Temp(map)) && Kinds(map).Count > 0;

        public override bool Cast(WorldSituation s, Map map)
        {
            if (!base.Cast(s, map)) return false;
            var d = Kinds(map).RandomElementWithFallback();
            if (d == null) return false;
            s.ctx.note = d.defName;
            // {TALE}: the kind, as many of them ("goats", "sheep").
            s.ctx.tale = Find.ActiveLanguageWorker?.Pluralize(d.label) ?? d.label;
            return true;
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            var d = DefDatabase<ThingDef>.GetNamedSilentFail(s.ctx.note ?? "") ?? Kinds(s.ctx.map).FirstOrDefault();
            if (d == null) return false;
            ctx.thing = d;
            if (beat.key == "lambs") ctx.count = R11WMath.YoungPrice(d.BaseMarketValue, R11WMath.YoungPair);
            return true;
        }
    }

    // ===================== R11W-W3. The grass fire =====================

    /// <summary>
    /// The grass fire (R11W-W3): in summer, on open grassland or warm dry open land (R11WMath.GrassFireFits), a fire has run
    /// across a friendly people's grazing. Their herder asks to buy hay for the herd at a good price ({COUNT} for sixty), or
    /// for it as a gift; later their town asks the colony's best grower to help cut a firebreak round their fields (the far
    /// errand) or meals for the fire crews. Food goes dear at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R11WGrassFire : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) =>
            R11WMath.GrassFireFits(Lands.Of(map).Contains("grassland"), R11WWorld.Wooded(map), R11WWorld.Temp(map), R11WWorld.Rain(map));

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "herd") return true;
            var hay = R9WWorld.First("Hay");
            if (hay == null) return false;
            ctx.thing = hay;
            ctx.count = R11WMath.Price(hay.BaseMarketValue, R11WMath.HayAsked, R11WMath.DearShare);
            return true;
        }
    }

    // ===================== R11W-W4. The fever season =====================

    /// <summary>
    /// The fever season (R11W-W4): in summer and fall, on jungle or hot wet land (R11WMath.FeverFits), a fever goes through a
    /// friendly people's town. They ask to buy medicine at a good price ({COUNT} for six doses), or for it as a gift; later
    /// their healer asks for the colony's doctor for a few days (the far errand: a town with sickness in it, so its own risk of
    /// bringing it home, through the shared harm budget: Harm/SickHome.cs) or for cloth for the sickhouse. Medicine goes dear
    /// at their towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R11WFever : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => R11WMath.FeverFits(Lands.Of(map).Contains("jungle"), R11WWorld.Temp(map), R11WWorld.Rain(map));

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "medicine") return true;
            ctx.count = R11WMath.Price(Missions.UnitValue("medicine"), R11WMath.MedicineAsked, R11WMath.DearShare);
            return true;
        }
    }

    // ===================== R11W-W5. The low water =====================

    /// <summary>
    /// The low water (R11W-W5): in summer and fall, a friendly people's town within reach on a river or a lake has its water too
    /// low for the boats, or on the coast its harbour silted up ([river], [lake], [coast]: the town's own water, read as
    /// Rimfolk reads a map's). Boatmen stranded on the colony's side sell their cargo cheaply at the gate ({THING}, by their
    /// people's age); later their boatmaster asks the colony's best builder to help dig a channel at the town (the far errand,
    /// a wage), or to buy logs for rollers. Comes only where such a town is in reach.
    /// </summary>
    public class SituationWorker_R11WLowWater : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => R11WMath.LowWaterFits(R11WWorld.WaterTowns(def.faction, map).Count);

        public override bool Cast(WorldSituation s, Map map)
        {
            if (!base.Cast(s, map)) return false;
            var towns = R11WWorld.WaterTowns(def.faction, map);
            if (towns.Count == 0) return false;
            // The nearest few, one of them: their own town, on its own water.
            var (f, town, water) = towns.Take(3).RandomElement();
            s.ctx.faction = f;
            s.At(town, f.Name);
            s.Set(water);
            if (!def.names.NullOrEmpty()) s.ctx.name = Pick(def.names, s);
            return true;
        }

        /// <summary>The boats' cargo, by their people's age (the game's own, a mod's drink first).</summary>
        public static ThingDef Cargo(Faction f)
        {
            switch (R9WWorld.AgeOf(f))
            {
                case 0: return R9WWorld.First("Pemmican");
                case 1: return R9WWorld.First("VFEM2_Wine", "Beer", "Cloth");
                case 2: return R9WWorld.First("Chemfuel", "Cloth");
                default: return R9WWorld.First("ComponentIndustrial", "Chemfuel");
            }
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "boats") return true;
            var d = Cargo(s.ctx.faction);
            if (d == null) return false;
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 180f), R11WMath.CheapShare);
            return true;
        }
    }

    // ===================== R11W-W6. The great clearing =====================

    /// <summary>
    /// The great clearing (R11W-W6): in fall and winter, on wooded land (R11WMath.ClearingFits), a friendly people's town clears
    /// a stretch of woods for new fields. Their carters sell logs cheaply at the gate ({THING}, {COUNT}); later their reeve asks
    /// the colony's best woodcutter to the felling (the far errand), a cart of logs following them home. Wood is cheap at their
    /// towns while it lasts (RegionPricesMath).
    /// </summary>
    public class SituationWorker_R11WClearing : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => R11WMath.ClearingFits(R11WWorld.Wooded(map), CampWorker_R4KWoodcarvers.WildTrees(map, R11WMath.ClearingTrees));

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "logs" && beat.key != "fellers") return true;
            var d = ThingDefOf.WoodLog;
            ctx.thing = d;
            if (beat.key == "logs") ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 120f), R11WMath.CheapShare);
            return true;
        }
    }
}
