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
    /// Hired help for the world and goods (docs/hired-work.md, "The world and goods"): scouts who find a place, a guide for a
    /// journey, a messenger, an order for goods and a commissioned piece. The frame's flow (Services.cs) hands each kind's
    /// offers, terms, coming and hour here; each kind's own work is in its file (Services/Scouts.cs, Guides.cs,
    /// Messengers.cs, Orders.cs, Commissions.cs). Who answers is any people at peace with the colony with people to send, their
    /// ally likeliest and a people whose ways fit next, never sure; what they ask is by their age and the kind's knobs
    /// (ServiceMath, "The world and goods"). They are never the colony's to command, and nothing here makes a quest.
    /// </summary>
    public static class WorldHire
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        public static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        public static bool Is(HiredWork k) => HiredWorldMath.IsWorld(k);

        // ================= Words =================

        /// <summary>Who they send by their people's age: "2 outriders", "a herald", "a guild craftsman" (keys CC_Far_Who_*).</summary>
        public static string Who(HiredWork kind, int age, int count) => W("CC_Far_Who_" + kind + "_" + Hired.AgeWord(age), Mathf.Max(1, count).Named("COUNT"));

        /// <summary>The kind in words for the why-nots: "scouts", "a guide".</summary>
        public static string KindWord(HiredWork kind) => W("CC_Far_Kind_" + kind);

        /// <summary>What a payment is for, after the amount on a chip: "for the days out", "a day away", "for the trip", "on delivery", "half up front".</summary>
        public static string Per(HiredWork kind, WorkOrder w)
        {
            switch (kind)
            {
                case HiredWork.Scouts: return W("CC_Far_Per_DaysOut");
                case HiredWork.Guide: return Hired.W("CC_Hire_Per_DayAway");
                case HiredWork.Messenger: return W("CC_Far_Per_Trip");
                default: return W(w != null && w.halfAhead || kind == HiredWork.Commission ? "CC_Far_Per_HalfAhead" : "CC_Far_Per_Delivery");
            }
        }

        /// <summary>A price in words for messages: "120 silver for the days out, and 40 for a find", "12 silver a day away", "540 silver, half up front".</summary>
        public static string Price(HiredWork kind, ServicePay pay, int silver, string goods, int count, int fee, WorkOrder w)
        {
            string coin = Services.Coin(pay, silver, goods, count);
            if (kind == HiredWork.Scouts) return W("CC_Far_Price_Scouts", coin.Named("PRICE"), fee.Named("FEE"));
            return W("CC_Hire_PricePer", coin.Named("PRICE"), Per(kind, w).Named("PER"));
        }

        /// <summary>What else an offer says beside its price, in the offers window: the find fee, how many they can bring and when, the craftsman's days.</summary>
        public static string OfferMore(ServiceRequest r, ServiceOffer o)
        {
            switch (r.kind)
            {
                case HiredWork.Scouts: return W("CC_Far_Offer_Scouts", o.fee.Named("FEE"), o.fighters.Named("COUNT"));
                case HiredWork.Messenger: return W("CC_Far_Offer_Days", o.days.ToString("0.#").Named("DAYS"));
                case HiredWork.Order:
                    return W(o.supply < (r.work?.loadCount ?? 0) ? "CC_Far_Offer_OrderPart" : "CC_Far_Offer_Order", o.supply.Named("COUNT"), (r.work?.loadCount ?? 0).Named("ASKED"),
                        o.days.ToString("0.#").Named("DAYS"));
                case HiredWork.Commission: return W("CC_Far_Offer_Days", o.days.ToString("0.#").Named("DAYS"));
                default: return null;
            }
        }

        /// <summary>What they did, in words for the board and the letters.</summary>
        public static string Done(ServiceContract c)
        {
            var w = c.work;
            if (w == null) return "";
            switch (c.kind)
            {
                case HiredWork.Scouts: return w.foundId >= 0 || w.foundTile >= 0 ? W("CC_Far_Done_Scouts_Found", (w.foundName ?? "?").Named("PLACE")) : W("CC_Far_Done_Scouts_None");
                case HiredWork.Guide: return W("CC_Far_Done_Guide", w.avoided.Named("AVOIDED"), w.warned.Named("WARNED"));
                default: return "";
            }
        }

        // ================= Who would take it =================

        /// <summary>
        /// The peoples who would take this work now: any people at peace with the colony with people to send, not at war with a
        /// camp on the land; for an order, only those with a town in reach that has the goods; for a commission, only those whose
        /// age can make the piece. Their ally likeliest, a people whose ways fit next, a neighbour by its goodwill last.
        /// </summary>
        public static List<Bounties.Taker> Takers(Map home, HiredWork kind, bool generous, WorkOrder w)
        {
            var list = new List<Bounties.Taker>();
            if (home == null || Find.FactionManager == null) return list;
            bool winter = GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter;
            var piece = kind == HiredWork.Commission ? Commissions.PieceDef(w) : null;
            var goods = kind == HiredWork.Order ? Haulers.LoadDef(w) : null;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.Hidden || f.defeated || f.temporary || f.def == null || !f.def.humanlikeFaction || f.HostileTo(Faction.OfPlayer)) continue;
                try
                {
                    if (Arrivals.PersonKind(f) == null || !CampCrowds.AtPeaceHere(home, f)) continue;
                    Settlement town;
                    if (kind == HiredWork.Order)
                    {
                        if (goods == null) continue;
                        town = Orders.TownOf(f, home, goods, out int stock);
                        if (town == null || stock <= 0) continue;
                    }
                    else
                    {
                        if (kind == HiredWork.Commission && (piece == null || !Commissions.CanMake(f, piece, Commissions.StuffDef(w, piece)))) continue;
                        // A warning goes to a people from another's messenger, or their own.
                        town = WorldSituationWorker.NearestTown(f, home);
                    }
                    int goodwill = f.HasGoodwill ? f.PlayerGoodwill : 0;
                    bool fits = HiredWorldMath.Fits(kind, Peoples.CallingOf(f), f.def.defName);
                    var why = Allies.IsAlly(f) ? TakerWhy.Ally : fits ? TakerWhy.Calling : TakerWhy.Peace;
                    float tiles = town != null ? WorldSituationWorker.Distance(home, town) : 60f;
                    var fortune = town != null ? RegionFortunes.Of(town.ID) : null;
                    float chance = HiredWorldMath.FindChance(ServiceMath.AnswerChance(why, goodwill, generous && !HiredWorldMath.Goods(kind), tiles, winter,
                        fortune.HasValue ? (int)fortune.Value : -1, Hired.Towns(f)), kind);
                    if (chance <= 0f) continue;
                    list.Add(new Bounties.Taker { people = f, why = why, chance = chance, tiles = tiles });
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world hire: who would take it", e);
                }
            }
            return list.OrderBy(t => (int)t.why).ThenByDescending(t => t.chance).ToList();
        }

        /// <summary>The word is out: each people it reaches decides now whether it answers and what it asks; their answers come some hours later.</summary>
        public static void Offers(ServiceRequest r)
        {
            var takers = Takers(r.home, r.kind, r.generous, r.work).Where(t => (r.to == null || t.people == r.to) && Bounties.Reached(t, r)).ToList();
            int before = r.offers.Count;
            foreach (var t in takers)
            {
                if (r.offers.Count >= ServiceMath.MaxOffers) break;
                if (!Rand.Chance(t.chance)) continue;
                try
                {
                    var o = MakeOffer(r, t, r.wordOut, r.way == WordWay.Comms);
                    if (o != null) r.offers.Add(o);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world hire: an offer", e);
                }
            }
            // Nobody answered by their own chance: the likeliest of those reached most often answers all the same.
            if (ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value))
            {
                try
                {
                    var o = MakeOffer(r, Bounties.Likeliest(takers), r.wordOut, r.way == WordWay.Comms);
                    if (o != null) r.offers.Add(o);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("world hire: an offer", e);
                }
            }
        }

        /// <summary>
        /// One people's offer: who they send (how many scouts; how skilled a craftsman: the right person is not always to be
        /// found, a people whose ways fit sends a better one), the days it takes, and what they ask by the kind, their age and
        /// why they take it, give or take a tenth, now and then dear; for goods, their town's own price, and goods the colony
        /// may pay with instead for the rest.
        /// </summary>
        public static ServiceOffer MakeOffer(ServiceRequest r, Bounties.Taker t, int from, bool comms)
        {
            var w = r.work ?? new WorkOrder();
            int age = Peoples.AgeOf(t.people);
            bool fits = HiredWorldMath.Fits(r.kind, Peoples.CallingOf(t.people), t.people.def.defName);
            float gen = r.generous ? 1.5f : 1f;
            float ask = HiredWorldMath.Ask(t.why, Rand.Value, ServiceMath.Dear(Rand.Value));
            // For goods their own price moves less: half the asking's lean either way.
            float goodsAsk = 1f + (ask - 1f) * 0.5f;
            var o = new ServiceOffer
            {
                people = t.people, why = t.why, tiles = t.tiles, fighters = 1,
                at = from + Mathf.RoundToInt(ServiceMath.AnswerHours(t.tiles, comms) * GenDate.TicksPerHour)
            };
            switch (r.kind)
            {
                case HiredWork.Scouts:
                    o.fighters = Mathf.Min(ServiceMath.ScoutsMost, HiredMath.Sends(Mathf.Max(1, r.fighters), Hired.Towns(t.people), Rand.Value));
                    o.days = r.days;
                    o.silver = Mathf.Max(1, Mathf.RoundToInt(HiredWorldMath.ScoutWages(o.fighters, age, r.days) * gen * ask));
                    o.fee = Mathf.Max(1, Mathf.RoundToInt(HiredWorldMath.ScoutFindFee(age) * ask));
                    o.skill = fits ? 1 : 0;
                    break;
                case HiredWork.Guide:
                    o.silver = Mathf.Max(1, Mathf.RoundToInt(HiredWorldMath.GuideDayWage(age) * gen * ask));
                    break;
                case HiredWork.Messenger:
                    o.days = Messengers.TripDays(r.home, w, t.people);
                    o.silver = Mathf.Max(1, Mathf.RoundToInt(HiredWorldMath.MessengerPrice(age, o.days, Mathf.Max(1, w.letters.Count)) * gen * ask));
                    break;
                case HiredWork.Order:
                    if (!Orders.Offer(r, o, t, age, goodsAsk)) return null;
                    break;
                case HiredWork.Commission:
                    if (!Commissions.Offer(r, o, t, fits, goodsAsk)) return null;
                    break;
            }
            if (r.goodsOk && !HiredWorldMath.Goods(r.kind) && o.silver > 0 && BountyMath.GoodsFit(t.why))
            {
                // What their people value: the plain goods the colony can spare, the kinds their age uses first (Pacts.CartChoices).
                foreach (var (def, _, valuable) in Pacts.CartChoices(r.home, t.people))
                {
                    if (valuable || def == null) continue;
                    if (!ServiceMath.GoodsFit(o.silver, def.BaseMarketValue, PlayCarry.Have(r.home, def.defName, def) / 2)) continue;
                    o.goods = def.defName;
                    o.count = ServiceMath.GoodsCount(o.silver, def.BaseMarketValue);
                    break;
                }
            }
            return o;
        }

        // ================= Taking an offer =================

        /// <summary>Why the colony can't take this offer now (beyond the coin), or null.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o)
        {
            if (Services.LiveAt(r.home, r.kind).Count() >= ServiceMath.MaxWorldContracts) return W("CC_Far_Why_OneLive", KindWord(r.kind).Named("KIND"));
            switch (r.kind)
            {
                case HiredWork.Guide: return RimfolkPatches.On ? null : W("CC_Far_Why_Hooks");
                case HiredWork.Messenger: return Messengers.WhyNot(r.home, r.work);
                case HiredWork.Order: return Orders.AcceptWhyNot(r, o);
                case HiredWork.Commission: return Commissions.PieceDef(r.work) == null ? W("CC_Far_Why_NoPiece") : null;
                default: return null;
            }
        }

        /// <summary>The contract's terms from the request and the offer taken (Services.Accept): who, how long, how paid, the work.</summary>
        public static void Terms(ServiceContract c, ServiceRequest r, ServiceOffer o)
        {
            c.fighters = Mathf.Max(1, o.fighters);
            c.days = r.kind == HiredWork.Scouts ? Mathf.Max(1, r.days) : 0;
            c.living = GuardLiving.Camp;
            c.about = r.about;
            c.work = r.work?.Copy() ?? new WorkOrder();
            c.work.age = Peoples.AgeOf(o.people);
            c.work.fee = o.fee;
            c.work.skillOf = o.skill;
            c.when = r.kind == HiredWork.Guide ? ServicePayWhen.PerDay : HiredWorldMath.Goods(r.kind) && (c.work.halfAhead || r.kind == HiredWork.Commission) ? ServicePayWhen.UpFront
                : ServicePayWhen.OnDone;
            if (r.kind == HiredWork.Commission) c.work.halfAhead = true;
            if (r.kind == HiredWork.Order) Orders.Terms(c, o);
        }

        // ================= They come =================

        /// <summary>The contract is due: each kind's own coming (scouts and a messenger at the gate, a guide to wait there, an order's or a piece's first half collected).</summary>
        public static void Arrive(ServiceContract c)
        {
            var home = c.home;
            var f = c.people;
            if (home == null || !Find.Maps.Contains(home) || f == null || f.defeated || f.HostileTo(Faction.OfPlayer))
            {
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                Inbox.Dirty();
                return;
            }
            switch (c.kind)
            {
                case HiredWork.Scouts: Scouts.Arrive(c); break;
                case HiredWork.Guide: Escorts.Arrive(c); break;
                case HiredWork.Messenger: Messengers.Arrive(c); break;
                case HiredWork.Order: Orders.Arrive(c); break;
                case HiredWork.Commission: Commissions.Arrive(c); break;
            }
        }

        /// <summary>Their hour (a guide's look is the escorts', Services/Escorts.cs): back when their days are done.</summary>
        public static void Hour(ServiceContract c, int now)
        {
            var f = c.people;
            // Their people gone, or at war with the colony now: the errand is over, nobody's fault, nothing more owed.
            if (f == null || f.defeated || f.HostileTo(Faction.OfPlayer))
            {
                End(c, HireEnd.Gone);
                return;
            }
            var w = c.work;
            if (w == null || w.back < 0 || now < w.back) return;
            switch (c.kind)
            {
                case HiredWork.Scouts: Scouts.Back(c); break;
                case HiredWork.Messenger: Messengers.Back(c); break;
                case HiredWork.Order: Orders.Back(c); break;
                case HiredWork.Commission: Commissions.Back(c); break;
            }
        }

        /// <summary>
        /// Some of their people at the gate for a while, seen on the map: walking in from the edge to the spot, staying some
        /// hours, and going (Arrivals.Visit). Returns them, or none when nobody could come onto the map (the words still tell it).
        /// </summary>
        public static List<Pawn> AtTheGate(ServiceContract c, int count, float hours, IntVec3? spot, bool fighters)
        {
            var list = new List<Pawn>();
            var home = c.home;
            var f = c.people;
            if (home == null || f == null) return list;
            try
            {
                if (fighters) list = Guards.MakeBand(f, count);
                else
                {
                    var kind = Arrivals.PersonKind(f);
                    for (int i = 0; i < Mathf.Max(1, count) && kind != null; i++)
                    {
                        var p = Arrivals.Make(kind, f, new FloatRange(18f, 50f));
                        if (p != null) list.Add(p);
                    }
                }
                if (list.Count == 0) return list;
                var at = spot ?? PeoplesD.GateSpot(home) ?? CampSite.ColonyCenter(home);
                if (Arrivals.Visit(list, home, f, at, hours) == null)
                {
                    foreach (var p in list) Arrivals.Discard(p);
                    return new List<Pawn>();
                }
                VisualTouches.BandArrives(home, list);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("world hire: their people at the gate", e);
                foreach (var p in list.Where(p => !p.Spawned)) Arrivals.Discard(p);
                return list.Where(p => p.Spawned).ToList();
            }
            return list;
        }

        /// <summary>The spot their people come to: the colony's gate, else its middle.</summary>
        public static IntVec3 Gate(Map home) => PeoplesD.GateSpot(home) ?? CampSite.ColonyCenter(home);

        // ================= Pay =================

        /// <summary>The price the contract still holds of the stores: what is agreed and not yet paid (a guide's days away so far).</summary>
        public static int Owing(ServiceContract c, int now)
        {
            if (c == null || !c.Live) return 0;
            switch (c.kind)
            {
                case HiredWork.Guide:
                    return c.stage != DealStage.Running || c.away < 0 ? 0 : HiredWorldMath.GuideOwed(Hired.Payment(c), HiredMath.DaysOwed(c.away, now));
                case HiredWork.Scouts:
                    return Mathf.Max(0, Hired.Payment(c) - c.paid);
                case HiredWork.Order:
                case HiredWork.Commission:
                    return Mathf.Max(0, c.silver - c.paid);
                default:
                    return Mathf.Max(0, Hired.Payment(c) - c.paid);
            }
        }

        /// <summary>What a live contract holds of the stores until paid, in its coin (the frame's Held).</summary>
        public static IEnumerable<(string what, ThingDef def, int n)> Held(ServiceContract c, int now)
        {
            int owing = Owing(c, now);
            if (owing > 0) yield return (Hired.What(c), Hired.DefOf(c), owing);
        }

        /// <summary>
        /// A payment in the contract's coin carried to them: their people's courier comes to the gate for it (Services.Pay), else
        /// it leaves the stores now. False when the stores held less than owed (it is noted, and their people remember).
        /// </summary>
        public static bool Pay(ServiceContract c, int owed, out int paid)
        {
            paid = 0;
            if (owed <= 0 || c.home == null || !Find.Maps.Contains(c.home)) return true;
            paid = Services.Pay(c, owed, out bool shortOf);
            return !shortOf;
        }

        // ================= The end =================

        /// <summary>Why the colony can't call them off now: once they set out, they are on their way (a guide still at the gate may be sent home).</summary>
        public static string EndWhyNot(ServiceContract c)
        {
            if (c == null || !c.Live) return W("CC_Far_Why_Closed");
            if (c.kind == HiredWork.Guide) return c.stage == DealStage.Running && c.away < 0 ? null : c.stage == DealStage.Agreed ? null : Hired.W("CC_Hire_Why_Away");
            return c.stage == DealStage.Agreed ? null : W("CC_Far_Why_OnTheirWay");
        }

        /// <summary>The colony calls them off before they set out (a guide waiting at the gate: their day's wage for coming).</summary>
        public static void CallOff(ServiceContract c)
        {
            if (EndWhyNot(c) != null) return;
            if (c.kind == HiredWork.Guide && c.stage == DealStage.Running)
            {
                Escorts.Dismiss(c);
                return;
            }
            End(c, HireEnd.Dismissed);
        }

        /// <summary>
        /// The contract over: kept (the work done, or nothing found but the days out paid), called off before they came, or
        /// ended with them gone. Their people remember how it went; the colony is told plainly (a letter, the chronicle).
        /// </summary>
        public static void End(ServiceContract c, HireEnd end, string text = null, bool paidInFull = true, LookTargets look = null, LetterDef def = null)
        {
            if (c == null || !c.Live) return;
            var f = c.people;
            c.hireEnd = end;
            bool done = end == HireEnd.Done || end == HireEnd.Idle || end == HireEnd.Kept || end == HireEnd.Robbed;
            Services.End(c, end == HireEnd.Betrayed || !paidInFull ? DealStage.Broken : done ? DealStage.Kept : DealStage.Ended);
            var kept = done ? HireEnd.Kept : end;
            int goodwill = end == HireEnd.Gone ? 0 : HiredMath.Goodwill(kept, paidInFull);
            // A short errand earns less than a season's guard: half the goodwill.
            if (goodwill > 0) goodwill = Mathf.Max(1, goodwill / 2);
            if (f != null && goodwill != 0 && !f.IsPlayer && f.HasGoodwill) WorldSituationWorker.Goodwill(f, goodwill, goodwill > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken);
            if (f != null && done && paidInFull) FactionMemory.Note(f, "contractKept", c.about);
            if (f != null && (end == HireEnd.Betrayed || !paidInFull)) FactionMemory.Note(f, "contractBroken", c.about);
            text ??= W("CC_Far_End_" + Hands.EndWord(end), Services.People(f).Named("PEOPLE"), (c.about ?? "").Named("ABOUT"), KindWord(c.kind).Named("KIND"));
            if (!paidInFull) text += " " + Hired.W("CC_Hire_Short", Services.People(f).Named("PEOPLE"));
            Tell.Letter(NewsKind.World, Importance.Notable, c.home, W("CC_Far_EndLabel_" + c.kind, Services.People(f).Named("PEOPLE")), text,
                def ?? (end == HireEnd.Done ? LetterDefOf.PositiveEvent : end == HireEnd.Robbed || end == HireEnd.Betrayed || !paidInFull ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent),
                look ?? LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
            Inbox.Dirty();
        }

        /// <summary>A season of the home's for the road: winter makes it harder.</summary>
        public static bool Winter(Map home) => home != null && (GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter);
    }
}
