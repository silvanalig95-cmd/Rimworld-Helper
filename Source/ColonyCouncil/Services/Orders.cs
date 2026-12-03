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
    /// An order for goods (docs/hired-work.md, "The world and goods"): the colony names a kind of goods and how much, from what
    /// the region's towns have in stock (their own trade stock, so the player's mods' goods with the game's). Each people with
    /// a town in reach that holds it answers with a price: its town's own for what it sells (by the town's fortune), dearer
    /// when the goods are rare in the region, and their carriers' fee for the road; as much as their town holds. Taken, a day
    /// to gather it and the road's days, and their courier brings the goods to the gate (Couriers.Exchange: they set them down
    /// and take the silver owed in one visit). Paid on delivery, or half up front (a twentieth cheaper). The road is theirs:
    /// now and then part is lost on it, and what did not come is not paid for.
    /// </summary>
    public static class Orders
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        /// <summary>How much of a good a town has in its trade stock.</summary>
        public static int StockOf(Settlement s, ThingDef def)
        {
            if (s == null || def == null) return 0;
            try
            {
                var stock = s.trader?.StockListForReading;
                if (stock == null) return 0;
                int n = 0;
                foreach (var t in stock)
                    if (t != null && t.def == def)
                        n += t.stackCount;
                return n;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("orders: a town's stock", e);
                return 0;
            }
        }

        /// <summary>The goods the region's towns in reach have in stock (stackable things, not silver), with how much in all and in how many towns, the most worth first.</summary>
        public static List<(ThingDef def, int stock, int towns)> RegionGoods(Map home, int most = 30)
        {
            var sums = new Dictionary<ThingDef, (int stock, int towns)>();
            foreach (var s in Haulers.Towns(home))
            {
                try
                {
                    var stock = s.trader?.StockListForReading;
                    if (stock == null) continue;
                    foreach (var g in stock.Where(t => t?.def != null && t.def.stackLimit > 1 && t.def != ThingDefOf.Silver && t.def.BaseMarketValue > 0f).GroupBy(t => t.def))
                    {
                        sums.TryGetValue(g.Key, out var had);
                        sums[g.Key] = (had.stock + g.Sum(t => t.stackCount), had.towns + 1);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("orders: the region's goods", e);
                }
            }
            return sums.Select(kv => (kv.Key, kv.Value.stock, kv.Value.towns)).OrderByDescending(x => x.Key.BaseMarketValue * x.stock).Take(most).ToList();
        }

        /// <summary>How much of a good the region's towns in reach hold in all, and in how many of them.</summary>
        public static int Region(Map home, ThingDef def, out int towns)
        {
            towns = 0;
            int n = 0;
            foreach (var s in Haulers.Towns(home))
            {
                int k = StockOf(s, def);
                if (k <= 0) continue;
                n += k;
                towns++;
            }
            return n;
        }

        /// <summary>A people's town in reach with the most of the good in stock, or null.</summary>
        public static Settlement TownOf(Faction f, Map home, ThingDef def, out int stock)
        {
            stock = 0;
            Settlement best = null;
            if (f == null || home == null || def == null) return null;
            foreach (var s in Haulers.Towns(home))
            {
                if (s.Faction != f) continue;
                int k = StockOf(s, def);
                if (k > stock)
                {
                    stock = k;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>The town an order comes from, or null when it is gone.</summary>
        public static Settlement Town(WorkOrder w) => Haulers.Town(w);

        public static float Tiles(Map home, WorkOrder w) => WorldSituationWorker.Distance(home, Town(w));

        // ================= Their offer =================

        /// <summary>
        /// A people's answer (WorldHire.MakeOffer): as much as their town holds, at its own price for what it sells, dearer when
        /// rare in the region, a twentieth less half up front; their carriers' fee for the road; the days to gather it and bring it.
        /// </summary>
        public static bool Offer(ServiceRequest r, ServiceOffer o, Bounties.Taker t, int age, float ask)
        {
            var w = r.work;
            var def = Haulers.LoadDef(w);
            var town = TownOf(t.people, r.home, def, out int stock);
            if (town == null || stock <= 0 || w == null || w.loadCount <= 0) return false;
            int regionStock = Region(r.home, def, out int towns);
            bool rare = HiredWorldMath.Rare(regionStock, w.loadCount, towns);
            float tiles = WorldSituationWorker.Distance(r.home, town);
            bool beasts = Couriers.AnimalKind(t.people, r.home) != null;
            o.supply = Mathf.Min(w.loadCount, stock);
            o.town = town.ID;
            o.tiles = tiles;
            o.days = HiredWorldMath.OrderDays(tiles);
            o.rate = rare ? 1f : 0f;
            int goods = Mathf.RoundToInt(HiredWorldMath.OrderGoodsPrice(def.BaseMarketValue * o.supply, Haulers.FortuneOf(town), rare, w.halfAhead) * ask);
            o.silver = Mathf.Max(1, goods + HiredWorldMath.OrderRoadFee(Haulers.Mass(def, o.supply), beasts, age, tiles));
            return true;
        }

        /// <summary>Why the colony can't take an order's offer now, or null: their town gone or at war with the colony.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o)
        {
            var town = Find.WorldObjects.Settlements.FirstOrDefault(s => s != null && s.ID == o.town);
            return town == null || town.Faction == null || town.Faction.HostileTo(Faction.OfPlayer) ? W("CC_Far_Why_TownGone") : null;
        }

        /// <summary>The contract's terms: their town, how much they bring, paid on delivery (half up front if asked).</summary>
        public static void Terms(ServiceContract c, ServiceOffer o)
        {
            var w = c.work;
            var town = Find.WorldObjects.Settlements.FirstOrDefault(s => s != null && s.ID == o.town);
            w.town = o.town;
            w.townName = town?.LabelCap;
            w.townPeople = o.people;
            w.loadCount = o.supply;
            w.loadWorth = c.silver;
            w.rare = o.rate > 0f;
            c.tiles = o.tiles;
        }

        // ================= Gathering it =================

        /// <summary>The colony's word reaches them: half paid up front if asked (their courier comes to the gate for it), and their town gathers the goods.</summary>
        public static void Arrive(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            int now = Now;
            if (Town(w) == null || Town(w).Faction.HostileTo(Faction.OfPlayer))
            {
                WorldHire.End(c, HireEnd.Gone, W("CC_Far_Order_TownGone", Services.People(c.people).Named("PEOPLE"), (w.townName ?? "?").Named("TOWN")));
                return;
            }
            if (w.halfAhead && c.paid <= 0) Services.Pay(c, HiredWorldMath.Half(c.silver), out _);
            w.away = now;
            w.back = Mathf.Max(now + GenDate.TicksPerHour, c.made + Mathf.RoundToInt(HiredWorldMath.OrderDays(Tiles(home, w)) * GenDate.TicksPerDay));
            c.stage = DealStage.Running;
            c.came = now;
            Inbox.Dirty();
            var def = Haulers.LoadDef(w);
            // apart: their word; the goods come to the gate later, seen on the map.
            Tell.Message(NewsKind.World, Importance.Notable, home, W(w.halfAhead ? "CC_Far_Order_GatheringHalf" : "CC_Far_Order_Gathering", Services.People(c.people).Named("PEOPLE"),
                Couriers.Amount(w.loadCount, def?.defName, def).Named("LOAD"), (w.townName ?? "?").Named("TOWN"), c.paid.Named("PAID")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        // ================= Delivered =================

        /// <summary>
        /// The goods come: the road's risk first (part lost now and then, more on a long road and in winter), then their courier
        /// sets them down at the gate and takes what is still owed for what came in the same visit.
        /// </summary>
        public static void Back(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            var def = Haulers.LoadDef(w);
            if (def == null || home == null || !Find.Maps.Contains(home))
            {
                WorldHire.End(c, HireEnd.Gone);
                return;
            }
            if (Rand.Chance(HandsMath.LossChance(Tiles(home, w), WorldHire.Winter(home)))) w.lost = HandsMath.Lost(w.loadCount);
            int came = Mathf.Max(0, w.loadCount - w.lost);
            int owed = HiredWorldMath.OrderOwed(c.silver, w.loadCount, came, c.paid);
            var gate = WorldHire.Gate(home);
            var things = Couriers.Make(def, came);
            bool paidInFull = true;
            if (owed > 0 && Couriers.Exchange(home, "silver", ThingDefOf.Silver, owed, things, f)) c.paid += owed;
            else
            {
                if (things.Count > 0) Couriers.Loot(things, home, gate, f);
                if (owed > 0)
                {
                    int paid = Services.Pay(c, owed, out bool shortOf);
                    paidInFull = !shortOf && paid >= owed;
                }
            }
            string load = Couriers.Amount(came, def.defName, def);
            string text = W(w.lost > 0 ? "CC_Far_Order_Done_Lost" : "CC_Far_Order_Done", Services.People(f).Named("PEOPLE"), load.Named("LOAD"), (w.townName ?? "?").Named("TOWN"),
                c.paid.Named("PAID"), Couriers.Amount(w.lost, def.defName, def).Named("LOST"));
            WorldHire.End(c, w.lost > 0 ? HireEnd.Robbed : HireEnd.Done, text, paidInFull, LookTargets.Invalid, w.lost > 0 ? LetterDefOf.NeutralEvent : LetterDefOf.PositiveEvent);
        }
    }
}
