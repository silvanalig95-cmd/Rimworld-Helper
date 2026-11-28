using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // The content round's eighth part, its world events (docs/content-round-8-camps-world.md, R8C-W1 to R8C-W6; Defs/
    // WorldSituationDefs/Rimfolk_Round8_World.xml): a whale on the shore, the dust road, seed corn after the drought, the herds
    // lost to the winter, the cold hearths and the forest in fruit. Each for a land or a time the world events had little of
    // (the sea, the desert, the jungle, the winter, the years after the land's own drought and hard winter), each in its
    // people's age's form (SituationWorker_Variety's tags), their state in the world event's own flags. The pure rules are
    // World/Variety/Round8CampsWorldMath.cs. Their answers use the frame's own effects (the visitors at the gate and on the
    // road, the far errand, goods carried out, set down and paid for at the gate) and three of their own: the whale's share,
    // the colony's animals sold to the herders, and the forest's beasts come to feed.

    // ===================== R8C-W1. A whale on the shore =====================

    /// <summary>
    /// A whale on the shore (R8C-W1): only for a colony on the coast. A great whale has come ashore near a friendly people's
    /// town, and all of them are at it with knives. Their runner at the gate offers the colony a share for silver, or asks for
    /// the colony's cook to help cut it up (the far errand, home with what they learned and a share). The share by the
    /// colony's means and the people's: salted meat (the game's pemmican), or the rendered oil as fuel (chemfuel) where both are
    /// past the old ages ({THING}, R8CMath.WhaleShare); {COUNT} its price.
    /// </summary>
    public class SituationWorker_R8CWhale : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => Lands.Of(map).Contains("coast");

        /// <summary>The share for this colony and this people.</summary>
        public static ThingDef Share(Faction f)
        {
            bool theirs = f == null || Peoples.TechOf(f) <= TechLevel.Medieval;
            return DefDatabase<ThingDef>.GetNamedSilentFail(R8CMath.WhaleShare(Avail.IsPreIndustrial, theirs)) ?? ThingDefOf.Pemmican;
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "runner") return true;
            var d = Share(s.ctx.faction);
            ctx.thing = d;
            ctx.count = R8CMath.WhalePrice(d.BaseMarketValue * R8CMath.WhaleShareCount(d.defName));
            return true;
        }
    }

    /// <summary>
    /// A share of the whale (R8C-W1): {THING} (the beat's), its count by what it is (R8CMath.WhaleShareCount), half of it with
    /// <see cref="half"/>. Bought, it is carried to the gate by their people (Couriers/); brought home by the colony's own
    /// (<see cref="by"/> Home), set down beside them.
    /// </summary>
    public class WorldEffect_R8CWhaleShare : WorldEffect
    {
        public GoodsBy by = GoodsBy.Outsiders;
        public bool half;

        private int Count(ThingDef d) => d == null ? 0 : Mathf.Max(1, R8CMath.WhaleShareCount(d.defName) / (half ? 2 : 1));

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var d = ctx?.thing;
            if (d != null && Allowed(ctx)) sheet.Goods(1, d, Count(d));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var d = ctx?.thing;
            var map = SituationEffectUtil.MapOf(ctx);
            if (d == null || map == null || !Gate(ctx)) return;
            try
            {
                var things = Couriers.Make(d, Count(d));
                var near = ctx.a != null && ctx.a.Spawned && ctx.a.Map == map ? ctx.a.Position : DropCellFinder.TradeDropSpot(map);
                if (by == GoodsBy.Outsiders && Couriers.Deliver(map, things, Couriers.PeopleOf(ctx), near, ctx.stranger)) return;
                foreach (var t in things) GenPlace.TryPlaceThing(t, near, map, ThingPlaceMode.Near);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 world events: the whale's share", e);
            }
        }
    }

    // ===================== R8C-W2. The dust road =====================

    /// <summary>
    /// The dust road (R8C-W2): only for a colony on desert land. Dust storms have buried the region's road between two of a
    /// friendly people's towns; travellers caught by the dust shelter at the colony's gate for a night (fed and paid for, or
    /// for nothing), and the people's road-keepers ask for one of the colony's strongest to dig the road clear for a wage (the
    /// far errand). All in the def; the class gives it its people's age and the land.
    /// </summary>
    public class SituationWorker_R8CDustRoad : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => Lands.Of(map).Contains("desert");
    }

    // ===================== R8C-W3. Seed corn after the drought =====================

    /// <summary>
    /// Seed corn (R8C-W3): after the region's drought ended (which the land's own climate starts in a drought year,
    /// Weather/LandClimate.cs RegionFollows), a friendly people has eaten its seed grain. Their headman asks the colony to lend
    /// seed (raw food carried out, its worth owed back when it ends, and a share of the harvest besides at a good one), or to
    /// send the colony's best grower to show them a crop that stands the dry (the far errand). All in the def; the class gives
    /// it its people's age.
    /// </summary>
    public class SituationWorker_R8CSeedCorn : SituationWorker_Variety
    {
    }

    // ===================== R8C-W4. The herds lost to the winter =====================

    /// <summary>
    /// The herds lost to the winter (R8C-W4): in the spring after the region's hard winter (which the land's own climate starts
    /// in a hard cold winter), a friendly people's herders lost much of their stock in the snow. They come to the gate to buy
    /// breeding stock: a pair of the colony's own farm animals, of a kind it keeps three or more of ({THING}, [stock]),
    /// led out to them at the gate and paid for at a fifth over their worth ({COUNT}); or hay for the beasts they have left.
    /// </summary>
    public class SituationWorker_R8CWinterKill : SituationWorker_Variety
    {
        /// <summary>
        /// The colony's own farm animals of one kind it could spare a pair of: grown and well, not bonded, and walking free (one
        /// shut in a pen can't walk out to the gate, so it is never offered).
        /// </summary>
        public static List<Pawn> Spare(Map map, ThingDef race)
        {
            if (map == null) return new List<Pawn>();
            return map.mapPawns.SpawnedColonyAnimals.Where(a => a != null && !a.Dead && !a.Downed && !a.InMentalState && (race == null || a.def == race) && Farm(a)
                                                                && !(a.relations?.DirectRelations?.Any(r => r.def == PawnRelationDefOf.Bond) ?? false)
                                                                && a.ageTracker != null && a.ageTracker.CurLifeStage?.reproductive == true
                                                                && (a.roping == null || !a.roping.IsRoped) && Free(map, a)).ToList();
        }

        /// <summary>It can walk off the land as it is (not shut in a pen).</summary>
        public static bool Free(Map map, Pawn a)
        {
            try
            {
                return map.reachability.CanReachMapEdge(a.Position, TraverseParms.For(a));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 world events: an animal's way out", e);
                return false;
            }
        }

        /// <summary>A farm animal: one that gives milk, wool or eggs, or a herd beast.</summary>
        public static bool Farm(Pawn a) =>
            a.RaceProps != null && a.RaceProps.Animal && !a.RaceProps.Humanlike
            && (a.RaceProps.herdAnimal || a.def.HasComp(typeof(CompMilkable)) || a.def.HasComp(typeof(CompShearable)) || a.def.HasComp(typeof(CompEggLayer)));

        /// <summary>The kind the colony keeps most of that it could spare a pair of, or null.</summary>
        public static ThingDef Kind(Map map)
        {
            if (map == null) return null;
            return Spare(map, null).GroupBy(a => a.def).Where(g => R8CMath.StockSpare(g.Count())).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "buyers") return true;
            var map = SituationEffectUtil.MapOf(ctx) ?? s.ctx.map;
            var kind = Kind(map);
            if (kind == null)
            {
                s.Clear("stock");
                return true;
            }
            ctx.thing = kind;
            var pair = Spare(map, kind).Take(R8CMath.StockPair).ToList();
            ctx.count = R8CMath.StockPrice(pair.Count == 0 ? kind.BaseMarketValue : pair.Average(a => a.MarketValue), R8CMath.StockPair);
            s.Set("stock");
            return true;
        }
    }

    /// <summary>
    /// A pair of the colony's farm animals of {THING} sold to the herders waiting at the gate (R8C-W4): they walk out to them,
    /// become theirs and go home with them; the herders hand over {COUNT} silver where they stand. Not while nobody waits at
    /// the gate, or the colony has no pair to spare.
    /// </summary>
    public class WorldEffect_R8CStock : WorldEffect
    {
        private static VisitorTrip Trip(DilemmaContext ctx) => VisitorTracker.Instance?.WaitingFor(ctx);

        public override string Unavailable(DilemmaContext ctx)
        {
            var t = Trip(ctx);
            if (t == null || t.lord == null || ctx?.stranger == null || !ctx.stranger.Spawned) return "CC_R8C_Stock_NoBuyer".Translate().Resolve();
            var map = SituationEffectUtil.MapOf(ctx);
            return ctx.thing == null || !R8CMath.StockSpare(SituationWorker_R8CWinterKill.Spare(map, ctx.thing).Count) ? "CC_R8C_Stock_NoPair".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.thing == null || !Allowed(ctx)) return;
            sheet.Add(ImpactKind.Goods, -1, "CC_R8C_Stock_Impact".Translate(R8CMath.StockPair, ctx.thing.label).Resolve(), "CC_R8C_Stock_ImpactBrief".Translate().Resolve(), "r8cstock");
            if (ctx.count > 0) sheet.Silver(ctx.count);
        }

        public override void Apply(DilemmaContext ctx)
        {
            var t = Trip(ctx);
            var map = SituationEffectUtil.MapOf(ctx);
            var x = ctx?.stranger;
            if (t == null || map == null || x == null || ctx.thing == null || !Gate(ctx)) return;
            var pair = SituationWorker_R8CWinterKill.Spare(map, ctx.thing).OrderBy(a => a.Position.DistanceToSquared(x.Position)).Take(R8CMath.StockPair).ToList();
            if (pair.Count == 0) return;
            try
            {
                foreach (var a in pair)
                {
                    // Theirs now: with their group, and home with them when they go; never left on the colony's land as theirs.
                    a.jobs?.StopAll();
                    Lords.Leave(a);
                    a.SetFaction(x.Faction);
                    var lord = t.lord ?? x.GetLord();
                    if (lord != null && lord.CanAddPawn(a))
                    {
                        lord.AddPawn(a);
                        if (!t.animals.Contains(a)) t.animals.Add(a);
                        var to = Round2Map.Near(map, x.Position, 3f, a);
                        if (to.IsValid) Round2Map.GoTo(a, to);
                    }
                    else LordMaker.MakeNewLord(x.Faction, new LordJob_ExitMapBest(Pace.Errand, false, false), map, new List<Pawn> { a });
                }
                Couriers.PaySilver(map, x.Position, ctx.count, x.Faction, x);
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R8C_Stock_Sold".Translate(pair.Count, ctx.thing.label, x.LabelShort, ctx.count).Resolve(),
                    new LookTargets(pair), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 world events: the stock sold", e);
            }
        }
    }

    // ===================== R8C-W5. The cold hearths =====================

    /// <summary>
    /// The cold hearths (R8C-W5): in winter, while the colony's own land is below freezing, a friendly people's town has run out
    /// of fuel, or the thing that warms it has broken (the peat stores flooded and frozen, the woodpiles burned, the coal train
    /// snowed in, the heating plant down). Their runner asks for logs, or for the colony's best builder to help mend it (the far
    /// errand); a few of their old and young come to the gate asking for a warm corner for two nights. All in the def.
    /// </summary>
    public class SituationWorker_R8CHearths : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => map.mapTemperature.OutdoorTemp < 0f;
    }

    // ===================== R8C-W6. The forest in fruit =====================

    /// <summary>
    /// The forest in fruit (R8C-W6): only for a colony on jungle land. Every few years the forest's trees fruit all at once; the
    /// forest's animals come onto the colony's land to feed (WorldEffect_R8CForestBeasts), and a friendly people's gatherers
    /// offer baskets of fruit at the gate, or take one of the colony's growers picking with them (the far errand).
    /// </summary>
    public class SituationWorker_R8CFruiting : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => Lands.Of(map).Contains("jungle") && WorldEffect_R8CForestBeasts.Kinds(map).Count > 0;
    }

    /// <summary>
    /// The forest's animals come to feed (R8C-W6): four to seven wild animals of the forest (the game's monkeys and capybaras,
    /// Odyssey's macaws, Vanilla Animals Expanded's tapirs, each where it can live now; else the land's own grazers), walking in
    /// from the edge of the map, wild and peaceful; the colony's to hunt or tame as any wild animal.
    /// </summary>
    public class WorldEffect_R8CForestBeasts : WorldEffect
    {
        public static readonly string[] Forest = { "Monkey", "Capybara", "Macaw", "AEXP_Tapir" };

        /// <summary>The forest's animals that can live here now, the land's own grazers after.</summary>
        public static List<PawnKindDef> Kinds(Map map)
        {
            var list = new List<PawnKindDef>();
            if (map == null) return list;
            foreach (var n in Forest)
            {
                var k = Round3Map.Kind(map, n);
                if (k != null) list.Add(k);
            }
            if (list.Count > 0) return list;
            if (map.Biome != null)
                list.AddRange(BiomeAnimals.Of(map.Biome).Where(k => k?.race?.race != null && !k.race.race.predator && k.race.race.baseBodySize <= 2f
                                                                    && map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(k.race, 0f)).Take(3));
            return list;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Gate(ctx)) return;
            var kinds = Kinds(map);
            if (kinds.Count == 0) return;
            try
            {
                if (!RCellFinder.TryFindRandomPawnEntryCell(out var edge, map, CellFinder.EdgeRoadChance_Animal)) return;
                int n = R8CMath.ForestBeasts(Rand.Value);
                var come = new List<Pawn>();
                for (int i = 0; i < n; i++)
                {
                    var at = CellFinder.RandomClosewalkCellNear(edge, map, 6);
                    var p = Round3Map.Spawn(kinds[i % kinds.Count], at, map);
                    if (p != null) come.Add(p);
                }
                if (come.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R8C_Fruit_Beasts".Translate(come.Count, ctx.Format("{NAME}")).Resolve(), new LookTargets(come),
                        MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 world events: the forest's beasts", e);
            }
        }
    }

    // ===================== Dev mode =====================

    /// <summary>Dev mode for the round's world events (Debug actions, "Rimfolk"): each new world event started now.</summary>
    public static class R8CWorldDebug
    {
        private static Map Map => Find.CurrentMap ?? HappeningTracker.HomeMap();

        private static void Say(string text) => Messages.Message("Round 8: " + text, MessageTypeDefOf.SilentInput, false);

        /// <summary>The world events of this round.</summary>
        public static readonly string[] WorldEvents =
        {
            "Rimfolk_WS_Whale", "Rimfolk_WS_DustRoad", "Rimfolk_WS_SeedCorn", "Rimfolk_WS_WinterKill", "Rimfolk_WS_ColdHearths", "Rimfolk_WS_Fruiting"
        };

        [DebugAction("Rimfolk", "Round 8: start one of the new world events now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Start()
        {
            var inst = WorldSituations.Instance;
            var map = Map;
            if (inst == null || map == null) return;
            var options = new List<FloatMenuOption>();
            foreach (string n in WorldEvents)
            {
                var def = DefDatabase<WorldSituationDef>.GetNamedSilentFail(n);
                if (def == null) continue;
                bool can;
                try
                {
                    can = def.Worker.CanStart(map);
                }
                catch
                {
                    can = false;
                }
                options.Add(new FloatMenuOption(def.LabelCap + (can ? "" : " (can't now: its people, the land, its season or what it follows)"), () =>
                {
                    var s = inst.TryStart(map, x => x == def, true);
                    Say(s != null ? def.label + " started." : "couldn't start " + def.label + " now (nobody fits, or one of its kind is running).");
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
