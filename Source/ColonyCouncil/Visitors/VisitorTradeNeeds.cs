using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony's market for whoever needs something (NPC mind 3, the player's go, 6 December 2026: "every NPC should be
    /// able to buy ... from my market as well ... If they need the stuff"): one of any group staying on the map (the game's
    /// visitors and caravans, Rimfolk's visits, envoys, feast guests, Hospitality's guests, hired hands, a camp's people)
    /// walks to the stall that has what they need now (a meal, a drink, feed: NpcShop) and buys that, as a RimMarket shopper
    /// buys, beside their group's own turns at the market.
    /// </summary>
    public static partial class VisitorTrade
    {
        /// <summary>Who went to the market for a need of their own, and what (cleared at the sale, or after a few hours).</summary>
        private static readonly Dictionary<int, (TradeGoods goods, int at)> needs = new Dictionary<int, (TradeGoods, int)>();
        private static Game needGame;

        private static void Fresh()
        {
            if (needGame == Current.Game) return;
            needGame = Current.Game;
            needs.Clear();
        }

        /// <summary>The need this one went to the market for, while it's fresh (a few hours).</summary>
        public static bool NeedOf(Pawn p, out TradeGoods goods)
        {
            Fresh();
            goods = TradeGoods.None;
            if (p == null || !needs.TryGetValue(p.thingIDNumber, out var n)) return false;
            if (Now - n.at > GenDate.TicksPerHour * 4)
            {
                needs.Remove(p.thingIDNumber);
                return false;
            }
            goods = n.goods;
            return true;
        }

        private static void ClearNeed(Pawn p)
        {
            if (p != null) needs.Remove(p.thingIDNumber);
        }

        /// <summary>
        /// Coin in their pack for what they need: their own; a visit's or a caravan's people from their trader or the group's
        /// purse for the road (once a visit); one of Rimfolk's visits from its purse for the road (once). False when there's none.
        /// </summary>
        public static bool NeedCoin(Pawn p, int least)
        {
            if (p?.inventory == null) return false;
            least = Math.Max(least, VisitorTradeMath.LeastSilver);
            if (RimMarketStall.SilverIn(p) >= least) return true;
            try
            {
                var lord = p.GetLord();
                var g = GroupOf(lord);
                if (g != GuestGroup.None)
                {
                    var call = CallOf(lord, true);
                    if (call == null) return false;
                    var trader = TraderOf(lord);
                    if (!GuestCoin(p, lord, g, call, WhoOf(p, g, trader), trader)) return false;
                    return RimMarketStall.SilverIn(p) >= least;
                }
                var t = TripOf(p);
                if (t != null && !t.purse)
                {
                    t.purse = true;
                    var (min, max) = VisitorTradeMath.Purse(t.what, t.robbed);
                    if (max > 0) GivePurse(p, Rand.RangeInclusive(min, max));
                    return RimMarketStall.SilverIn(p) >= least;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("market: coin for a need", e);
            }
            return false;
        }

        /// <summary>An open stall on the map has this kind of goods at a price within <paramref name="purse"/>.</summary>
        public static bool Sells(Map map, TradeGoods goods, int purse)
        {
            if (!(On || GuestsOn) || map == null || goods == TradeGoods.None) return false;
            try
            {
                var wants = new[] { goods };
                foreach (var s in RimMarketStall.OpenStalls(map))
                    if (BestOn(s, wants, purse, false, out _) != null)
                        return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("market: what the stalls sell", e);
            }
            return false;
        }

        /// <summary>
        /// The walk to the stall that has what they need, coin in their pack for it; the need remembered for the counter
        /// (WantsOf). Null when the market is shut, nothing there fits, or they can't pay.
        /// </summary>
        public static Job NeedJob(Pawn p, TradeGoods goods)
        {
            if (!(On || GuestsOn) || p?.Map == null || goods == TradeGoods.None || !MayShop(p.Map, p.Faction)) return null;
            if (RimMarketStall.OpenStalls(p.Map).Count == 0 || !NeedCoin(p, VisitorTradeMath.LeastSilver)) return null;
            var job = ShopJob(p, new[] { goods });
            if (job == null) return null;
            Fresh();
            if (needs.Count > 200) needs.Clear();
            needs[p.thingIDNumber] = (goods, Now);
            return job;
        }

    }
}
