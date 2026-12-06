using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// What the people staying on the map buy from the colony when they need it (NPC mind 3, the player's go, 6 December
    /// 2026: "every NPC should be able to buy from the hospitality trading zone and also buy from my market as well. If it
    /// makes sense for them also, right? If they need the stuff"): getting hungry with no food of their own, a meal; one of
    /// their animals gone hungry, feed; of an evening now and then, a drink (NpcShopMath.NeedOf). From the colony's market
    /// stall that has it (RimMarket, VisitorTrade.NeedJob), else from what lies in Hospitality's shopping area (its area
    /// read by name, so nothing happens without the mod): walked to, looked over, paid for at its worth with the silver set
    /// down where it lay, and put in their pack. A meal or a drink bought is had there and then, feed given to the hungry
    /// beast. Every group whose idle hours Rimfolk fills (not a party waiting at the gate, a war band, guests kept indoors),
    /// Hospitality's guests among them beside its own shopping (the player's answer of 6 December 2026: "Yes"; never a
    /// thing someone else is already taking, so never bought or paid for twice), and a camp's people short of a meal.
    /// Nothing saved.
    /// </summary>
    public static class NpcShop
    {
        /// <summary>One of their animals below this is hungry enough to be fed or bought feed for.</summary>
        public const float HungryBelow = 0.3f;

        private static int Day => (Find.TickManager?.TicksGame ?? 0) / GenDate.TicksPerDay;

        /// <summary>When each of a camp's people last looked for a meal to buy (not saved).</summary>
        private static readonly System.Collections.Generic.Dictionary<int, int> campLooked = new System.Collections.Generic.Dictionary<int, int>();

        // ---------------- Hospitality's shopping area ----------------

        private static bool looked;
        private static Type compType, mapCompType;
        private static FieldInfo compArea, mapArea;

        private static void Look()
        {
            if (looked) return;
            looked = true;
            try
            {
                compType = AccessTools.TypeByName("Hospitality.CompGuest");
                compArea = compType != null ? AccessTools.Field(compType, "shoppingArea_int") : null;
                if (compArea != null && !typeof(Area).IsAssignableFrom(compArea.FieldType)) compArea = null;
                mapCompType = AccessTools.TypeByName("Hospitality.Hospitality_MapComponent");
                mapArea = mapCompType != null ? AccessTools.Field(mapCompType, "defaultAreaShopping") : null;
                if (mapArea != null && !typeof(Area).IsAssignableFrom(mapArea.FieldType)) mapArea = null;
            }
            catch
            {
                compArea = null;
                mapArea = null;
            }
        }

        /// <summary>
        /// Hospitality's shopping area for them: a guest's own (its guest tab), else the map's default (both Hospitality's own
        /// records, read by name), else an area the player named for it ("shop"); null without Hospitality or with none set.
        /// </summary>
        public static Area ShoppingArea(Pawn p)
        {
            var map = p?.Map;
            if (map == null || !ModsConfig.IsActive(Guests.Mod)) return null;
            Look();
            try
            {
                if (compArea != null && p is ThingWithComps t)
                    foreach (var c in t.AllComps)
                        if (compType.IsInstanceOfType(c))
                        {
                            if (compArea.GetValue(c) is Area own && own.Map == map && own.TrueCount > 0) return own;
                            break;
                        }
                if (mapArea != null)
                    foreach (var mc in map.components)
                        if (mapCompType.IsInstanceOfType(mc))
                        {
                            if (mapArea.GetValue(mc) is Area a && a.Map == map && a.TrueCount > 0) return a;
                            break;
                        }
                foreach (var a in map.areaManager.AllAreas)
                    if (a is Area_Allowed && (a.Label ?? "").ToLowerInvariant().Contains("shop") && a.TrueCount > 0)
                        return a;
            }
            catch
            {
                // Hospitality's records aren't the ones Rimfolk knows: no shopping area then.
            }
            return null;
        }

        /// <summary>
        /// The nearest thing of the kind they need lying in the shopping area, for sale (not forbidden, nobody of the colony
        /// about to take it, not in a room kept from visitors), within their reach and their purse; null when there's none.
        /// </summary>
        public static Thing AreaItem(Pawn p, TradeGoods goods, int purse, float reach)
        {
            var area = ShoppingArea(p);
            if (area == null || goods == TradeGoods.None) return null;
            var map = p.Map;
            Thing best = null;
            float bestD = float.MaxValue;
            try
            {
                var group = goods == TradeGoods.Drink ? ThingRequestGroup.Drug : ThingRequestGroup.FoodSourceNotPlantOrTree;
                foreach (var t in map.listerThings.ThingsInGroup(group))
                {
                    if (t == null || !t.Spawned || !area[t.Position] || t.IsForbidden(Faction.OfPlayer)) continue;
                    if ((VisitorTrade.FactsOf(t.def) & goods) == 0) continue;
                    if (goods == TradeGoods.Meal && !FoodUtility.WillEat(p, t)) continue;
                    if (!t.Position.InHorDistOf(p.Position, reach) || NpcShopMath.Price(t.MarketValue, 1) > purse) continue;
                    float d = t.Position.DistanceToSquared(p.Position);
                    if (d >= bestD || IdleHours.ColonyHas(map, t, t.Position) || KeepOut.KeptFrom(p, t.Position) || Bought(map, t, p)) continue;
                    if (!p.CanReach(t, PathEndMode.Touch, Danger.Some)) continue;
                    best = t;
                    bestD = d;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("shopping: what lies in the shopping area", e);
            }
            return best;
        }

        /// <summary>
        /// Someone else is on their way to it: another visitor buying it by these rules, a guest buying it by Hospitality's
        /// own (its job and its claim on the thing), or one of the colony taking it; so no two buy the same thing.
        /// </summary>
        private static bool Bought(Map map, Thing t, Pawn buyer)
        {
            if (map.reservationManager.FirstRespectedReserver(t, buyer) != null) return true;
            foreach (var o in map.mapPawns.AllPawnsSpawned)
            {
                if (o == buyer || o.CurJob == null) continue;
                if (o.CurJob.targetA.Thing == t || o.CurJob.targetB.Thing == t) return true;
            }
            return false;
        }

        // ---------------- What they need ----------------

        /// <summary>Their animals near them gone hungry (their group's), for feed.</summary>
        public static int HungryAnimals(Pawn p)
        {
            int n = 0;
            var lord = p?.GetLord();
            if (lord == null) return 0;
            foreach (var a in lord.ownedPawns)
                if (a != null && a != p && a.Spawned && a.RaceProps.Animal && !a.Dead && (a.needs?.food?.CurLevelPercentage ?? 1f) < HungryBelow && EatsFeed(a))
                    n++;
            return n;
        }

        /// <summary>The beast eats hay or kibble.</summary>
        public static bool EatsFeed(Pawn a) => a?.RaceProps != null && (a.RaceProps.foodType & (FoodTypeFlags.Plant | FoodTypeFlags.Kibble)) != 0;

        /// <summary>Feed of their own in their pack (hay, kibble), never a trader's goods.</summary>
        public static Thing OwnFeed(Pawn p, bool trader)
        {
            if (trader || p?.inventory?.innerContainer == null) return null;
            foreach (var t in p.inventory.innerContainer)
                if (t != null && (VisitorTrade.FactsOf(t.def) & TradeGoods.Feed) != 0)
                    return t;
            return null;
        }

        /// <summary>
        /// Their needs as the shopping rules see them, into their idle facts (IdleHours.Build): a hungry animal of theirs and
        /// feed of their own; what they need to buy now, and whether a stall of the colony's or its shopping area has it.
        /// </summary>
        public static void Fill(IdleHours.Look l)
        {
            var f = l.facts;
            var p = l.p;
            try
            {
                l.hungryAnimal = l.animals.Where(a => (a.needs?.food?.CurLevelPercentage ?? 1f) < HungryBelow && EatsFeed(a))
                    .OrderBy(a => a.needs.food.CurLevelPercentage).FirstOrDefault();
                l.feed = OwnFeed(p, f.role == IdleRole.Trader);
                f.hungryAnimal = l.hungryAnimal != null;
                f.ownFeed = l.feed != null;
                if (IdleHoursMath.NotFor(IdleDoing.Buy, f) != null) return;
                var sf = new ShopFacts
                {
                    hour = f.hour, food = f.food, ownFood = l.food != null, ownDrink = l.drug != null && IdleHours.DrugKind(l.drug.def) == OwnDrugKind.Drink,
                    drugsAllowed = f.drugsAllowed, child = f.child, hungryAnimal = f.hungryAnimal, ownFeed = f.ownFeed,
                    roll = Rand.ValueSeeded(p.thingIDNumber * 397 ^ Day)
                };
                f.need = NpcShopMath.NeedOf(sf);
                if (f.need == BuyNeed.None) return;
                var goods = NpcShopMath.GoodsOf(f.need);
                // Coin is found for them once they set out (their own, their trader's, their group's purse): a purse's worth will do to look.
                int purse = Math.Max(RimMarketStall.SilverIn(p), 30);
                l.market = VisitorTrade.MayShop(l.map, p.Faction) && VisitorTrade.Sells(l.map, goods, purse);
                if (!l.market) l.shopItem = AreaItem(p, goods, purse, NpcShopMath.Reach(f.need));
                f.shop = l.market || l.shopItem != null;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("shopping: what they need", e);
            }
        }

        // ---------------- Going to buy ----------------

        /// <summary>The walk to buy what they need: the colony's stall that has it, else the thing in the shopping area. Null when neither will do now.</summary>
        public static Job BuyJob(IdleHours.Look l)
        {
            var p = l.p;
            var goods = NpcShopMath.GoodsOf(l.facts.need);
            if (goods == TradeGoods.None) return null;
            if (l.market)
            {
                var j = VisitorTrade.NeedJob(p, goods);
                if (j != null) return j;
            }
            return AreaJob(p, l.shopItem ?? AreaItem(p, goods, Math.Max(RimMarketStall.SilverIn(p), 30), NpcShopMath.Reach(l.facts.need)));
        }

        /// <summary>The walk to the thing in the shopping area, coin in their pack for at least one of it.</summary>
        private static Job AreaJob(Pawn p, Thing item)
        {
            if (item == null || !item.Spawned || IdleDefOf.Rimfolk_IdleBuy == null) return null;
            if (!VisitorTrade.NeedCoin(p, NpcShopMath.Price(item.MarketValue, 1))) return null;
            var map = p.Map;
            var cell = item.Position;
            if (!cell.Standable(map) || cell.GetFirstPawn(map) != null)
                if (!CellFinder.TryFindRandomCellNear(item.Position, map, 1, c => c.Standable(map) && c.GetFirstPawn(map) == null && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out cell))
                    return null;
            var job = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleBuy, cell, item);
            job.targetC = item;
            return job;
        }

        /// <summary>
        /// One of a camp's people getting hungry with no meal of their own or cooked at their fire: a meal bought at the
        /// colony's market or from its shopping area, coin from their camp's purse. Null when there's none to buy.
        /// </summary>
        public static Job CampMealJob(Camp camp, Pawn p)
        {
            if (camp == null || p?.Map == null || p.DevelopmentalStage.Juvenile() || camp.phase != CampPhase.Living || camp.Hostile) return null;
            // Looked once an hour at most: the market and the shopping area don't change by the minute.
            int now = Find.TickManager.TicksGame;
            if (campLooked.TryGetValue(p.thingIDNumber, out int at) && now - at < GenDate.TicksPerHour && now >= at) return null;
            if (campLooked.Count > 200) campLooked.Clear();
            campLooked[p.thingIDNumber] = now;
            try
            {
                if (!camp.CoinFor(p)) return null;
                var job = VisitorTrade.NeedJob(p, TradeGoods.Meal);
                if (job != null) return job;
                return AreaJob(p, AreaItem(p, TradeGoods.Meal, RimMarketStall.SilverIn(p), NpcShopMath.Reach(BuyNeed.Meal)));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("shopping: a camp's meal", e);
                return null;
            }
        }

        /// <summary>
        /// Bought, at the end of their look over it: as many as the need calls for and their purse pays, at its worth, the
        /// silver set down where it lay for the colony, the rest left there; into their pack, and the colony told.
        /// </summary>
        public static void Bought(Pawn p, Job job)
        {
            var t = job?.targetB.Thing;
            var map = p?.Map;
            if (t == null || !t.Spawned || map == null || p.inventory == null) return;
            try
            {
                if (!p.Position.InHorDistOf(t.Position, 2.5f) || t.IsForbidden(Faction.OfPlayer)) return;
                var area = ShoppingArea(p);
                if (area != null && !area[t.Position]) return;
                // Taken up meanwhile by someone else (a guest buying it by Hospitality's own rules): left to them.
                if (Bought(map, t, p)) return;
                var need = NpcShopMath.NeedFor(VisitorTrade.FactsOf(t.def));
                float unit = t.MarketValue;
                int n = NpcShopMath.Affordable(NpcShopMath.HowMany(need, HungryAnimals(p), t.stackCount), unit, RimMarketStall.SilverIn(p));
                if (n <= 0)
                {
                    if (Rand.Chance(0.5f)) IdleHours.Say(p, "dear");
                    return;
                }
                int price = NpcShopMath.Price(unit, n);
                var cell = t.Position;
                var taken = t.SplitOff(n);
                string label = taken.LabelCap;
                if (!p.inventory.innerContainer.TryAdd(taken))
                {
                    GenPlace.TryPlaceThing(taken, cell, map, ThingPlaceMode.Near);
                    return;
                }
                p.inventory.RemoveCount(ThingDefOf.Silver, price);
                var coin = ThingMaker.MakeThing(ThingDefOf.Silver);
                coin.stackCount = price;
                GenPlace.TryPlaceThing(coin, cell, map, ThingPlaceMode.Near);
                if (VisualTouches.On && !QuietWondersFx.Show(map, "QW_Glint", cell.ToVector3Shifted())) FleckMaker.ThrowDustPuff(cell, map, 0.4f);
                Notify.Message("CC_NpcShop_Bought".Translate(p.Named("PAWN"), (p.Faction?.Name ?? "?").Named("FACTION"), label.Named("THING"), price.Named("COUNT")).Resolve(),
                    new LookTargets(new Thing[] { p, coin }), MessageTypeDefOf.NeutralEvent, Importance.Notable);
                Had(p, taken.def, need);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("shopping: bought from the shopping area", e);
            }
        }

        /// <summary>A meal or a drink bought is had there and then (from their pack, as their own), feed given to their hungriest beast.</summary>
        public static void Had(Pawn p, ThingDef def, BuyNeed need)
        {
            if (p?.jobs == null || def == null || !p.Spawned) return;
            try
            {
                Job job = null;
                if (need == BuyNeed.Feed)
                {
                    var feed = OwnFeed(p, false);
                    var lord = p.GetLord();
                    var beast = lord?.ownedPawns.Where(a => a != null && a != p && a.Spawned && a.RaceProps.Animal && !a.Downed && a.Awake() && EatsFeed(a)
                                                            && (a.needs?.food?.CurLevelPercentage ?? 1f) < HungryBelow
                                                            && a.Position.InHorDistOf(p.Position, 30f) && p.CanReach(a, PathEndMode.Touch, Danger.Some))
                        .OrderBy(a => a.needs.food.CurLevelPercentage).FirstOrDefault();
                    if (feed == null || beast == null) return;
                    job = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleAnimal, beast);
                    job.count = IdleHoursMath.AnimalFeed;
                    job.targetC = feed;
                }
                else if (need == BuyNeed.Meal || need == BuyNeed.Drink)
                {
                    job = JobMaker.MakeJob(need == BuyNeed.Meal ? IdleDefOf.Rimfolk_IdleSnack : IdleDefOf.Rimfolk_IdleOwnDrug, p.Position, p.Position + p.Rotation.FacingCell);
                    job.thingDefToCarry = def;
                }
                if (job != null) p.jobs.jobQueue.EnqueueFirst(job);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("shopping: what was bought, had", e);
            }
        }

        // ---------------- Why ----------------

        /// <summary>Why they're buying, for the Doing line: getting hungry with no food, a drink of an evening, their animals hungry.</summary>
        public static string WhyFor(Pawn p)
        {
            var job = p?.CurJob;
            if (job == null) return null;
            try
            {
                var need = BuyNeed.None;
                if (job.def == IdleDefOf.Rimfolk_IdleBuy) need = NpcShopMath.NeedFor(VisitorTrade.FactsOf(job.targetB.Thing?.def));
                else if (job.def == TradeDefOf.Rimfolk_MarketBuy && VisitorTrade.NeedOf(p, out var g)) need = NpcShopMath.NeedFor(g);
                if (need == BuyNeed.None) return null;
                string key = "CC_NpcShop_Why_" + need;
                return key.CanTranslate() ? key.Translate().Resolve() : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
