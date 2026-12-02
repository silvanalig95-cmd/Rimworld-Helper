using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // The content round 9's world events, the land and the world's half (docs/content-round-9-world.md, R9W-W1 to R9W-W5;
    // Defs/WorldSituationDefs/Rimfolk_Round9_World.xml): the pass closing (the hills and mountains, the fall), a year of game
    // (after the living land's own boom of game), the pressing (the fall in a land of fruit and grain), the bog road (the marsh)
    // and the frost fair (a frozen river or lake in winter). Each in its people's age's form (SituationWorker_Variety's tags),
    // their state in the world event's own flags. Their answers use the frame's own effects (visitors at the gate and on the
    // road, the far errand, goods carried out, sold, set down and paid for at the gate) and one of their own: the goods of the
    // beat (by the people's age), bought and carried up by their people or brought home by the colony's own. The pure rules
    // are Happenings/Round9WorldMath.cs (R9WMath).

    /// <summary>What the round's world events share: their people's age, the goods each age sells, and how many of them a share is.</summary>
    public static class R9WWorld
    {
        /// <summary>The people's age as 0 tribal, 1 medieval, 2 industrial, 3 spacer (the colony's own without a people).</summary>
        public static int AgeOf(Faction f)
        {
            var t = f != null ? Peoples.TechOf(f) : Avail.EffectiveTech;
            return t <= TechLevel.Neolithic ? 0 : t <= TechLevel.Medieval ? 1 : t <= TechLevel.Industrial ? 2 : 3;
        }

        public static ThingDef First(params string[] names) => names.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).FirstOrDefault(d => d != null);

        /// <summary>A share of goods: how many of a thing (by its worth, about <paramref name="worth"/> silver in all), within its stack.</summary>
        public static int Share(ThingDef d, float worth)
        {
            if (d == null) return 0;
            float each = Mathf.Max(0.5f, d.BaseMarketValue);
            return Mathf.Clamp(Mathf.RoundToInt(worth / each), 1, Mathf.Max(1, d.stackLimit));
        }

        /// <summary>The price of a share at <paramref name="factor"/> of its worth, in tens.</summary>
        public static int Price(ThingDef d, int count, float factor) => d == null ? 0 : Mathf.Max(10, Mathf.RoundToInt(d.BaseMarketValue * count * factor / 10f) * 10);
    }

    /// <summary>
    /// The goods of the beat ({THING}, set by its worker's PrepareBeat), a share of about <see cref="worth"/> silver (half with
    /// <see cref="half"/>). Bought, they are carried to the gate by their people (Couriers/); brought home by the colony's own
    /// (<see cref="by"/> Home), set down beside them.
    /// </summary>
    public class WorldEffect_R9WGoods : WorldEffect
    {
        public GoodsBy by = GoodsBy.Outsiders;
        public float worth = 200f;
        public bool half;

        private int Count(ThingDef d) => Mathf.Max(1, R9WWorld.Share(d, worth) / (half ? 2 : 1));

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
                CouncilLog.ErrorOnce("round 9 world events: the goods", e);
            }
        }
    }

    // ===================== R9W-W1. The pass closing =====================

    /// <summary>
    /// The pass closing (R9W-W1): only for a colony on high ground (hills or mountains), in the fall and the start of winter.
    /// Snow is closing the high pass to a friendly people's town behind the mountains. The last caravan down sells what it
    /// can't take back over cheaply at the colony's gate ({THING}, their age's goods; {COUNT} its price); later the town behind
    /// the pass asks to buy food for the winter it will spend cut off.
    /// </summary>
    public class SituationWorker_R9WPass : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map)
        {
            var l = Lands.Of(map);
            var s = GenLocalDate.Season(map);
            return R9WMath.PassFits(l.Contains("hills") || l.Contains("mountains"), s == Season.Fall || s == Season.Winter || s == Season.PermanentWinter);
        }

        /// <summary>What the last caravan carries, by its people's age (the game's own, by name).</summary>
        public static ThingDef Goods(Faction f)
        {
            switch (R9WWorld.AgeOf(f))
            {
                case 0: return R9WWorld.First("Pemmican");
                case 1: return R9WWorld.First("Cloth", "Pemmican");
                case 2: return R9WWorld.First("MedicineIndustrial", "Cloth");
                default: return R9WWorld.First("ComponentIndustrial", "MedicineIndustrial");
            }
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "lastcaravan") return true;
            var d = Goods(s.ctx.faction);
            if (d == null) return false;
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 200f), 0.6f);
            return true;
        }
    }

    // ===================== R9W-W2. A year of game =====================

    /// <summary>
    /// A year of game (R9W-W2): after the living land's own boom (a grazer or small game kind on the colony's land at 1.6 times
    /// its usual or more, Nature/WildBook.cs), the region has a year of game too. A friendly people holds a great hunt and asks
    /// the colony's best shot along (the far errand, shooting learned, a share of the meat home), or sells its smoked meat at
    /// the gate ({THING}; {COUNT} its price).
    /// </summary>
    public class SituationWorker_R9WGameYear : SituationWorker_Variety
    {
        /// <summary>The highest number of a grazer or small game kind on the colony's land (1 the usual), 0 with the wild's numbers off.</summary>
        public static float Best(Map map)
        {
            if (!WildBook.NumbersOn) return 0f;
            var b = WildBook.Of(map);
            if (b == null || b.Kinds.Count == 0) return 0f;
            return b.Kinds.Where(k => k.cls == WildClass.Grazer || k.cls == WildClass.SmallGame).Select(k => k.number).DefaultIfEmpty(0f).Max();
        }

        protected override bool CanHappen(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s != Season.Winter && s != Season.PermanentWinter && R9WMath.GameYear(Best(map));
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "hunt") return true;
            var d = R9WWorld.First("Pemmican");
            if (d == null) return false;
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 200f), 0.8f);
            return true;
        }
    }

    // ===================== R9W-W3. The pressing =====================

    /// <summary>
    /// The pressing (R9W-W3): in the fall, in a land where fruit and grain grow well, a friendly people's town presses its fruit
    /// and brews its grain. They ask for hands at the press (the far errand, growing learned, a share of the new drink home), or
    /// sell a cask at the gate: the drink of their age ({THING}: Medieval 2's wine, Brewing's cider, the game's beer; {COUNT}).
    /// </summary>
    public class SituationWorker_R9WPressing : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map) => R9WMath.PressingFits(map?.TileInfo?.temperature ?? float.NaN, GenLocalDate.Season(map) == Season.Fall);

        /// <summary>The new drink, by the people's age: the mods' first, the game's beer after.</summary>
        public static ThingDef Drink(Faction f)
        {
            switch (R9WWorld.AgeOf(f))
            {
                case 0: return R9WWorld.First("Beer");
                case 1: return R9WWorld.First("VFEM2_Wine", "VBE_Cider", "Beer");
                default: return R9WWorld.First("VBE_Cider", "VFEM2_Wine", "Beer");
            }
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "hands") return true;
            var d = Drink(s.ctx.faction);
            if (d == null) return false;
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 180f), 0.8f);
            return true;
        }
    }

    // ===================== R9W-W4. The bog road =====================

    /// <summary>
    /// The bog road (R9W-W4): only for a colony on marsh or wet low land. The plank road a friendly people keeps across the bog
    /// has rotted and sunk. They ask for logs for new planks, or the colony's best builder (the far errand); a carter stuck on
    /// the colony's side sells off what can't go round the long way ({THING}; {COUNT} its price).
    /// </summary>
    public class SituationWorker_R9WBogRoad : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map)
        {
            var l = Lands.Of(map);
            float rain = map?.TileInfo?.rainfall ?? 0f;
            return R9WMath.BogRoadFits(l.Contains("swamp"), rain > 1600f, l.Contains("hills") || l.Contains("mountains"));
        }

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "cart") return true;
            var d = SituationWorker_R9WPass.Goods(s.ctx.faction);
            if (d == null) return false;
            ctx.thing = d;
            ctx.count = R9WWorld.Price(d, R9WWorld.Share(d, 160f), 0.7f);
            return true;
        }
    }

    // ===================== R9W-W5. The frost fair =====================

    /// <summary>
    /// The frost fair (R9W-W5): in winter, for a colony on a river or a lake in a land cold enough for the water to freeze
    /// hard, a friendly people's town holds a fair out on the ice. They ask the colony to come (the far errand, talk learned,
    /// goods bought there brought home) or to send firewood for the stalls' braziers, bought at a good price.
    /// </summary>
    public class SituationWorker_R9WFrostFair : SituationWorker_Variety
    {
        protected override bool CanHappen(Map map)
        {
            var l = Lands.Of(map);
            var s = GenLocalDate.Season(map);
            return R9WMath.FrostFairFits(s == Season.Winter || s == Season.PermanentWinter, l.Contains("river") || l.Contains("lake"), map?.TileInfo?.temperature ?? float.NaN);
        }

        /// <summary>What the colony's own bring home from the fair, by the people's age: the game's own treats.</summary>
        public static ThingDef FairGoods(Faction f) =>
            R9WWorld.AgeOf(f) >= 2 ? R9WWorld.First("Chocolate", "Beer") : R9WWorld.First("Beer", "Pemmican");

        public override bool PrepareBeat(WorldSituation s, SituationBeat beat, SituationContext ctx)
        {
            if (beat.key != "herald") return true;
            ctx.thing = FairGoods(s.ctx.faction);
            return ctx.thing != null;
        }
    }
}
