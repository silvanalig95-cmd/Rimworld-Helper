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
    /// Carriers to a town (docs/hired-work.md, "Carriers to a town"): a people's carriers take a load of the colony's goods to
    /// a town to sell at its prices less their cut, or to give to its people, or take the colony's silver there and bring a
    /// load of the town's goods back. No caravan of the colony's goes: their carriers come to the gate through the couriers'
    /// frame (Couriers.Collect: they walk in, take the load or the silver from the stores and go), are away the days the road
    /// takes there and back and a day in the town, and their courier brings the silver of the sale or the goods bought back to
    /// the gate (Couriers.PaySilver, Couriers.Deliver). The road is theirs: now and then part of a load is lost on it (a longer
    /// road and winter make it likelier), and the colony is told plainly.
    /// </summary>
    public static class Haulers
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => Hands.W(key, args);

        // ================= The town and the goods =================

        /// <summary>The town a request or contract goes to, or null when it is gone.</summary>
        public static Settlement Town(WorkOrder w) => w == null || w.town < 0 ? null : Find.WorldObjects.Settlements.FirstOrDefault(s => s != null && s.ID == w.town);

        /// <summary>Towns of peoples at peace with the colony the colony could send a load to, nearest first, within reach.</summary>
        public static List<Settlement> Towns(Map home, float most = 60f)
        {
            var list = new List<Settlement>();
            if (home == null) return list;
            foreach (var s in Find.WorldObjects.Settlements)
            {
                if (s == null || s.Faction == null || s.Faction.IsPlayer || s.Faction.HostileTo(Faction.OfPlayer) || s.Faction.def?.humanlikeFaction != true) continue;
                if (WorldSituationWorker.Distance(home, s) > most) continue;
                list.Add(s);
            }
            return list.OrderBy(s => WorldSituationWorker.Distance(home, s)).Take(12).ToList();
        }

        /// <summary>A town's fortune for its prices (-1 unknown).</summary>
        public static int FortuneOf(Settlement s)
        {
            var f = s != null ? RegionFortunes.Of(s.ID) : null;
            return f.HasValue ? (int)f.Value : -1;
        }

        /// <summary>The goods a load is made of, by its defName.</summary>
        public static ThingDef LoadDef(WorkOrder w) => w?.load == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(w.load);

        /// <summary>The colony's goods in its stores fit for a load (stackable things worth something, not silver), the most valuable first.</summary>
        public static List<(ThingDef def, int count)> StoreGoods(Map home)
        {
            var list = new List<(ThingDef def, int count)>();
            if (home?.resourceCounter == null) return list;
            foreach (var kv in home.resourceCounter.AllCountedAmounts)
            {
                var def = kv.Key;
                if (def == null || kv.Value <= 0 || def == ThingDefOf.Silver || def.stackLimit <= 1 || def.BaseMarketValue <= 0f || !def.tradeability.PlayerCanSell()) continue;
                list.Add((def, kv.Value));
            }
            return list.OrderByDescending(x => x.def.BaseMarketValue * x.count).Take(16).ToList();
        }

        /// <summary>What a town has to sell that carriers can bring back (stackable goods), its price each.</summary>
        public static List<(ThingDef def, int count)> TownGoods(Settlement s)
        {
            var list = new List<(ThingDef def, int count)>();
            try
            {
                var stock = s?.trader?.StockListForReading;
                if (stock == null) return list;
                foreach (var g in stock.Where(t => t != null && t.def != null && t.def.stackLimit > 1 && t.def != ThingDefOf.Silver && t.def.BaseMarketValue > 0f).GroupBy(t => t.def))
                    list.Add((g.Key, g.Sum(t => t.stackCount)));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("haulers: a town's goods", e);
            }
            return list.OrderByDescending(x => x.def.BaseMarketValue * x.count).Take(16).ToList();
        }

        /// <summary>A load's weight, for how many carriers it takes.</summary>
        public static float Mass(ThingDef def, int count) => def == null ? 0f : Mathf.Max(0f, def.BaseMass) * Mathf.Max(0, count);

        /// <summary>
        /// The worth of a load at the town: a sale's price there (what it pays), a purchase's price (what it asks), a gift's
        /// worth (as the goods are valued).
        /// </summary>
        public static int Worth(HaulErrand errand, ThingDef def, int count, Settlement town)
        {
            if (def == null || count <= 0) return 0;
            float worth = def.BaseMarketValue * count;
            switch (errand)
            {
                case HaulErrand.Sell: return HandsMath.TownPrice(worth, FortuneOf(town), false);
                case HaulErrand.Buy: return HandsMath.TownPrice(worth, FortuneOf(town), true);
                default: return Mathf.RoundToInt(worth);
            }
        }

        /// <summary>The road there in tiles.</summary>
        public static float Tiles(Map home, WorkOrder w) => WorldSituationWorker.Distance(home, Town(w));

        // ================= Their offer =================

        /// <summary>
        /// Carriers' offer (Hands.MakeOffer): how many by the load's weight (their pack animals carry more), and for a sale their
        /// cut of it, else their fee for the days on the road, by why they take it, now and then dear.
        /// </summary>
        public static void Offer(ServiceRequest r, ServiceOffer o, Bounties.Taker t, int age, float gen, float ask)
        {
            var w = r.work;
            var def = LoadDef(w);
            bool beasts = Couriers.AnimalKind(t.people, r.home) != null;
            o.fighters = HandsMath.Carriers(Mass(def, w?.loadCount ?? 0), beasts);
            if (w?.errand == HaulErrand.Sell)
            {
                o.rate = Mathf.Clamp(Mathf.Round(ServiceMath.HaulCut * gen * ask * 100f) / 100f, 0.05f, 0.5f);
                o.silver = HandsMath.Cut(w.loadWorth, o.rate);
            }
            else o.silver = ServiceMath.Round10(HandsMath.HaulFee(o.fighters, age, Tiles(r.home, w)) * gen * ask);
        }

        /// <summary>Why the colony can't take carriers' offer now, or null: the town gone, the goods no longer in the stores, too little silver for a purchase.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o)
        {
            var w = r.work;
            if (w == null || Town(w) == null || Town(w).Faction.HostileTo(Faction.OfPlayer)) return W("CC_Work_Why_TownGone", (w?.townName ?? "?").Named("TOWN"));
            var def = LoadDef(w);
            if (def == null) return W("CC_Work_Why_NoLoad");
            if (w.errand == HaulErrand.Buy)
            {
                int free = PlayCarry.Have(r.home, "silver", ThingDefOf.Silver) + r.silver;
                int need = w.loadWorth + o.silver;
                return free >= need ? null : W("CC_Svc_Why_Silver", need.Named("COUNT"), free.Named("FREE"));
            }
            int have = PlayCarry.Have(r.home, def.defName, def);
            return have >= w.loadCount ? null : W("CC_Svc_Why_Goods", Couriers.Amount(w.loadCount, def.defName, def).Named("GOODS"), have.Named("FREE"));
        }

        /// <summary>The contract's terms: paid when they are back (their cut taken from the sale, or their fee).</summary>
        public static void Terms(ServiceContract c, ServiceRequest r, ServiceOffer o)
        {
            c.when = ServicePayWhen.OnDone;
            c.days = 0;
            c.living = GuardLiving.Camp;
        }

        // ================= They come for the load =================

        /// <summary>
        /// Their carriers are due at the gate: they take the load (or the silver to buy with, and their fee) from the stores
        /// through the couriers' frame, and set out; their way back is the road's days there and back and a day in the town.
        /// </summary>
        public static void Arrive(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            var town = Town(w);
            var def = LoadDef(w);
            if (home == null || !Find.Maps.Contains(home) || f == null || f.defeated || f.HostileTo(Faction.OfPlayer) || town == null || def == null)
            {
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Work_Haul_Off", Services.People(f).Named("PEOPLE"), (w?.townName ?? "?").Named("TOWN")), LookTargets.Invalid,
                    MessageTypeDefOf.NeutralEvent);
                return;
            }
            string what = w.errand == HaulErrand.Buy ? "silver" : def.defName;
            var takeDef = w.errand == HaulErrand.Buy ? ThingDefOf.Silver : def;
            int n = w.errand == HaulErrand.Buy ? w.loadWorth + (c.pay == ServicePay.Silver ? c.silver : 0) : w.loadCount;
            int stocked = PlayCarry.Stocked(home, what, takeDef);
            if (stocked < n)
            {
                // The stores no longer hold the load: they go home, nothing owed but their people's word on it.
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Work_Haul_NoLoad", Services.People(f).Named("PEOPLE"), Couriers.Amount(n, what, takeDef).Named("LOAD")),
                    LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
                return;
            }
            // They walk in for it at the gate (the couriers' frame), or with couriers off it leaves the stores now.
            if (!Couriers.Collect(home, what, takeDef, n, f)) PlayCarry.Take(home, what, takeDef, n);
            int now = Now;
            if (w.errand == HaulErrand.Buy && c.pay == ServicePay.Silver) c.paid = c.silver;
            w.collected = true;
            w.away = now;
            w.back = now + Mathf.RoundToInt(HandsMath.TripDays(Tiles(home, w)) * GenDate.TicksPerDay);
            c.stage = DealStage.Running;
            c.came = now;
            Inbox.Dirty();
            Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Work_Haul_SetOut_" + w.errand, Hands.Who(HiredWork.Haulers, w.age, c.fighters).Named("WHO"),
                Services.People(f).Named("PEOPLE"), Couriers.Amount(w.loadCount, def.defName, def).Named("LOAD"), w.townName.Named("TOWN")), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        // ================= On the road =================

        /// <summary>Their hour away: back when the road's days are done.</summary>
        public static void Hour(ServiceContract c, int now)
        {
            var w = c.work;
            if (w == null) return;
            // The colony no longer holds the land they set out from (left, or lost): there is no gate to come back to.
            if (c.home == null || !Find.Maps.Contains(c.home))
            {
                End(c, HireEnd.Gone, W("CC_Work_Haul_End_HomeGone", Services.People(c.people).Named("PEOPLE"), (w.townName ?? "?").Named("TOWN")));
                return;
            }
            if (c.people == null || c.people.defeated)
            {
                End(c, HireEnd.Gone);
                return;
            }
            if (w.back >= 0 && now >= w.back) Back(c);
        }

        /// <summary>
        /// Back from the town: the road's risk (part of the load lost now and then), then the sale's silver less their cut
        /// brought to the gate, or the gift told to its people and their fee paid, or the goods bought brought to the gate.
        /// </summary>
        private static void Back(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var def = LoadDef(w);
            var town = Town(w);
            bool winter = home != null && (GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter);
            if (Rand.Chance(HandsMath.LossChance(Tiles(home, w), winter))) w.lost = HandsMath.Lost(w.loadCount);
            int count = Mathf.Max(0, w.loadCount - w.lost);
            var gate = PeoplesD.GateSpot(home) ?? CampSite.ColonyCenter(home);
            switch (w.errand)
            {
                case HaulErrand.Sell:
                {
                    w.sale = Worth(HaulErrand.Sell, def, count, town);
                    int cut = HandsMath.Cut(w.sale, w.rate);
                    c.paid = cut;
                    int net = Mathf.Max(0, w.sale - cut);
                    if (net > 0 && home != null) Couriers.PaySilver(home, gate, net, c.people);
                    break;
                }
                case HaulErrand.Deliver:
                {
                    var to = w.townPeople ?? town?.Faction;
                    int gift = Worth(HaulErrand.Deliver, def, count, town);
                    if (to != null && !to.IsPlayer && to.HasGoodwill && gift > 0) WorldSituationWorker.Goodwill(to, Mathf.Clamp(gift / 40, 1, 15), GoodwillWhy.Gift);
                    if (home != null && c.silver > 0)
                    {
                        Services.Pay(c, Hands.ToCoin(c, c.silver), out bool short_);
                        if (short_) c.stage = DealStage.Broken;
                    }
                    break;
                }
                case HaulErrand.Buy:
                {
                    if (count > 0 && def != null && home != null)
                    {
                        var things = Couriers.Make(def, count);
                        if (!Couriers.Deliver(home, things, c.people, gate)) Couriers.Hand(def, count, home, gate, c.people);
                    }
                    // The road's loss of a purchase is the colony's: what was lost is not made good (CC_Work_Haul_End_Robbed_Buy).
                    break;
                }
            }
            End(c, w.lost > 0 ? HireEnd.Robbed : HireEnd.Done);
        }

        // ================= What it holds of the stores =================

        /// <summary>What a live carriers' contract holds of the stores: the load (or the silver to buy with) until they take it, a gift's fee until paid.</summary>
        public static IEnumerable<(string what, ThingDef def, int n)> Held(ServiceContract c)
        {
            var w = c?.work;
            if (w == null || !c.Live) yield break;
            var def = LoadDef(w);
            if (!w.collected)
            {
                if (w.errand == HaulErrand.Buy) yield return ("silver", ThingDefOf.Silver, w.loadWorth + (c.pay == ServicePay.Silver ? c.silver : 0));
                else if (def != null) yield return (def.defName, def, w.loadCount);
            }
            if (w.errand == HaulErrand.Deliver && c.silver > 0) yield return ("silver", ThingDefOf.Silver, c.silver);
        }

        /// <summary>The fee earned and not yet paid, in its coin (a gift's carriers are paid when back).</summary>
        public static int Owing(ServiceContract c) => c?.work != null && c.work.errand == HaulErrand.Deliver && c.Live ? c.silver : 0;

        // ================= The end =================

        /// <summary>Why the colony can't call them off now: once they have the load, they are on the road.</summary>
        public static string EndWhyNot(ServiceContract c) => c?.work != null && c.work.collected ? W("CC_Work_Why_OnTheRoad") : null;

        /// <summary>
        /// The trip over: done (the silver or the goods at the gate), part lost on the road, or called off before they came
        /// (nothing owed). Their people remember a trip done, or a gift's fee paid short; the colony is told plainly what came
        /// of it (<paramref name="text"/>: the words, when the ending has its own).
        /// </summary>
        public static void End(ServiceContract c, HireEnd end, string text = null)
        {
            if (c == null || !c.Live) return;
            var w = c.work;
            var f = c.people;
            c.hireEnd = end;
            // A gift's fee the stores couldn't cover in full when they came back (Back).
            bool paidInFull = c.stage != DealStage.Broken;
            bool done = end == HireEnd.Done || end == HireEnd.Robbed;
            Services.End(c, done ? (paidInFull ? DealStage.Kept : DealStage.Broken) : DealStage.Ended);
            if (f != null && f.HasGoodwill && !f.IsPlayer && end == HireEnd.Done && paidInFull) WorldSituationWorker.Goodwill(f, 2, GoodwillWhy.DealKept);
            if (f != null && end == HireEnd.Done && paidInFull) FactionMemory.Note(f, "contractKept", c.about);
            if (f != null && done && !paidInFull) FactionMemory.Note(f, "contractBroken", c.about);
            var def = LoadDef(w);
            text ??= W("CC_Work_Haul_End_" + Hands.EndWord(end) + (done ? "_" + (w?.errand ?? HaulErrand.Sell) : ""),
                Services.People(f).Named("PEOPLE"), (w?.townName ?? "?").Named("TOWN"), Couriers.Amount(w?.loadCount ?? 0, def?.defName, def).Named("LOAD"),
                (w?.sale ?? 0).Named("SALE"), c.paid.Named("CUT"), Mathf.Max(0, (w?.sale ?? 0) - c.paid).Named("NET"), (w?.lost ?? 0).Named("LOST"), c.silver.Named("FEE"));
            // A gift's carriers are paid their fee as they come back: in full, or short, said as it went.
            if (done && w?.errand == HaulErrand.Deliver && c.silver > 0)
                text += " " + W(paidInFull ? "CC_Work_Haul_FeePaid" : "CC_Work_Haul_FeeShort", c.silver.Named("FEE"), Services.People(f).Named("PEOPLE"));
            Tell.Letter(NewsKind.World, Importance.Notable, c.home, W("CC_Work_EndLabel_Haulers", Services.People(f).Named("PEOPLE")), text,
                end == HireEnd.Robbed || !paidInFull ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent, LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
            Inbox.Dirty();
        }

        /// <summary>What they did, in words: "sold 200 corn for 260 silver in Ashford".</summary>
        public static string DoneWords(ServiceContract c)
        {
            var w = c.work;
            var def = LoadDef(w);
            if (w == null) return "";
            string load = Couriers.Amount(Mathf.Max(0, w.loadCount - w.lost), def?.defName, def);
            return W("CC_Work_Done_Haul_" + w.errand, load.Named("LOAD"), (w.townName ?? "?").Named("TOWN"), w.sale.Named("SALE"));
        }
    }
}
