using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// What guards on contract and escorts share (Services/Guards.cs, Services/Escorts.cs; docs/hired-work.md): who would
    /// take the work and their offers (fighters of a people at peace with the colony, how many they can spare, what they ask
    /// a day or a season, goods they would take instead), the contract's terms from the request and the offer taken, the
    /// payment carried out to them by one of the colony, what their wages hold of the stores until paid, and their look in
    /// the services' pass. They are never the colony's to command: their own group on the map, by the game's own fighting.
    /// </summary>
    public static class Hired
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        public static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        // ================= Reading =================

        /// <summary>The live contract of guards or escorts a pawn belongs to, or null.</summary>
        public static ServiceContract ContractOf(Pawn p)
        {
            var b = Book;
            if (p == null || b == null) return null;
            foreach (var c in b.contracts)
                if (c != null && c.kind != HiredWork.Bounty && c.kind != HiredWork.Lend && c.Live && c.pawns.Contains(p))
                    return c;
            return null;
        }

        /// <summary>Those of the band alive and on the home's map.</summary>
        public static List<Pawn> Here(ServiceContract c) =>
            c?.pawns.Where(p => p != null && !p.Dead && !p.Discarded && p.Spawned && p.Map == c.home).ToList() ?? new List<Pawn>();

        /// <summary>Those of the band alive anywhere (on a map, or held with a caravan).</summary>
        public static List<Pawn> Alive(ServiceContract c) => c?.pawns.Where(p => p != null && !p.Dead && !p.Discarded).ToList() ?? new List<Pawn>();

        /// <summary>The one who speaks for them: the first up and about.</summary>
        public static Pawn Leader(ServiceContract c) => Here(c).OrderBy(p => p.Downed ? 1 : 0).FirstOrDefault();

        // ================= Words =================

        /// <summary>"a day", "a season", "a day away": what a payment is for.</summary>
        public static string Per(HiredWork kind, ServicePayWhen when) =>
            W(kind == HiredWork.Escort ? "CC_Hire_Per_DayAway" : when == ServicePayWhen.PerSeason ? "CC_Hire_Per_Season" : "CC_Hire_Per_Day");

        /// <summary>A payment in its coin with what it is for: "45 silver a day", "610 silver a season", "30 wood a day".</summary>
        public static string Price(HiredWork kind, ServicePayWhen when, ServicePay pay, int silver, string goods, int count) =>
            W("CC_Hire_PricePer", Services.Coin(pay, silver, goods, count).Named("PRICE"), Per(kind, when).Named("PER"));

        /// <summary>What else an offer would take, in words ("" when silver only).</summary>
        public static string OfferWays(ServiceRequest r, ServiceOffer o)
        {
            if (o.goods.NullOrEmpty() || o.count <= 0) return "";
            return Services.W("CC_Svc_OrInstead", Price(r.kind, r.payWhen, ServicePay.Goods, 0, o.goods, o.count).Named("WAYS"));
        }

        /// <summary>The work in words: "3 guards for a season", "4 guards, open-ended", "3 escorts for the next caravan".</summary>
        public static string About(HiredWork kind, int fighters, int days) =>
            kind == HiredWork.Escort ? W("CC_Hire_About_Escort", fighters.Named("COUNT"))
            : days > 0 ? W("CC_Hire_About_Season", fighters.Named("COUNT")) : W("CC_Hire_About_Open", fighters.Named("COUNT"));

        /// <summary>The fighters of a people by its age: warriors of a tribe, men-at-arms, mercenaries (keys CC_Hire_Fighters_*).</summary>
        public static string FightersOf(Faction f) => W("CC_Hire_Fighters_" + AgeWord(Peoples.AgeOf(f)), Services.People(f).Named("PEOPLE"));

        /// <summary>An age's word for the keys: tribal, medieval, industrial, spacer.</summary>
        public static string AgeWord(int age) => age <= 0 ? "tribal" : age == 1 ? "medieval" : age == 2 ? "industrial" : "spacer";

        // ================= Who would take it =================

        private static bool CanSendFighters(Faction f) => f?.def?.pawnGroupMakers != null && f.def.pawnGroupMakers.Any(m => m.kindDef == PawnGroupKindDefOf.Combat);

        /// <summary>
        /// The peoples who would send guards or escorts now: who can send fighters, at peace with the colony (mercenaries
        /// whatever their goodwill), not at war with a camp on the land; each with how likely they are to answer (a bounty's
        /// chance, less for the longer ask: HiredMath.FindChance). Never sure.
        /// </summary>
        public static List<Bounties.Taker> Takers(Map home, HiredWork kind, bool generous, bool openEnded)
        {
            var list = new List<Bounties.Taker>();
            if (home == null || Find.FactionManager == null) return list;
            bool winter = GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter;
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.Hidden || f.defeated || f.temporary || f.def == null || !f.def.humanlikeFaction) continue;
                try
                {
                    int goodwill = f.HasGoodwill ? f.PlayerGoodwill : 0;
                    var why = BountyMath.Why(CanSendFighters(f), f.HostileTo(Faction.OfPlayer), false, goodwill, Allies.IsAlly(f), Bounties.Mercenaries(f), false, false);
                    if (why == TakerWhy.None || !CampCrowds.AtPeaceHere(home, f)) continue;
                    var town = WorldSituationWorker.NearestTown(f, home);
                    float tiles = town != null ? WorldSituationWorker.Distance(home, town) : 60f;
                    var fortune = town != null ? RegionFortunes.Of(town.ID) : null;
                    int towns = Find.WorldObjects.Settlements.Count(s => s.Faction == f);
                    float chance = HiredMath.FindChance(ServiceMath.AnswerChance(why, goodwill, generous, tiles, winter, fortune.HasValue ? (int)fortune.Value : -1, towns), kind, openEnded);
                    if (chance <= 0f) continue;
                    list.Add(new Bounties.Taker { people = f, why = why, chance = chance, tiles = tiles });
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: who would take it", e);
                }
            }
            return list.OrderBy(t => (int)t.why).ThenByDescending(t => t.chance).ToList();
        }

        /// <summary>The colony's enemies on the world that a people is at war with too: the raiders its fighters would fight.</summary>
        public static int SharedFoes(Faction f, out int foes)
        {
            foes = 0;
            if (f == null || Find.FactionManager == null) return 0;
            int shared = 0;
            foreach (var o in Find.FactionManager.AllFactionsListForReading)
            {
                if (o == null || o == f || o.IsPlayer || o.Hidden || o.defeated || o.def == null || !o.def.humanlikeFaction || !o.HostileTo(Faction.OfPlayer)) continue;
                foes++;
                if (f.HostileTo(o)) shared++;
            }
            return shared;
        }

        /// <summary>The towns of a people in the world.</summary>
        public static int Towns(Faction f) => f == null ? 0 : Find.WorldObjects.Settlements.Count(s => s.Faction == f);

        /// <summary>
        /// The word is out (Services.WordOut): each people it reaches decides now whether it answers, how many fighters it can
        /// spare and what it asks; their answers come some hours later, nearest first. Nobody may answer at all.
        /// </summary>
        public static void Offers(ServiceRequest r)
        {
            var takers = Takers(r.home, r.kind, r.generous, r.days == 0 && r.kind == HiredWork.Guards).Where(t => (r.to == null || t.people == r.to) && Bounties.Reached(t, r)).ToList();
            int before = r.offers.Count;
            foreach (var t in takers)
            {
                if (r.offers.Count >= ServiceMath.MaxOffers) break;
                if (!Rand.Chance(t.chance)) continue;
                r.offers.Add(MakeOffer(r, t, r.wordOut, r.way == WordWay.Comms));
            }
            // Nobody answered by their own chance: the likeliest of those reached most often answers all the same.
            if (ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value))
                r.offers.Add(MakeOffer(r, Bounties.Likeliest(takers), r.wordOut, r.way == WordWay.Comms));
        }

        /// <summary>
        /// A fair payment for so many of a people's fighters: their wage a day by their age (and their camp, and whether they
        /// fight for a living), for a day or a season, half again with a generous offer.
        /// </summary>
        public static int Fair(HiredWork kind, int fighters, Faction f, GuardLiving living, ServicePayWhen when, bool generous)
        {
            int age = f != null ? Peoples.AgeOf(f) : (int)Ages.Ours;
            bool mercs = Bounties.Mercenaries(f);
            int day = kind == HiredWork.Escort ? HiredMath.EscortDayWage(fighters, age, mercs) : HiredMath.GuardDayWage(fighters, age, living, mercs);
            int v = HiredMath.Period(day, kind == HiredWork.Escort ? ServicePayWhen.PerDay : when);
            if (!generous) return v;
            return kind != HiredWork.Escort && when == ServicePayWhen.PerSeason ? ServiceMath.Generous(v) : Mathf.Max(1, Mathf.RoundToInt(v * 1.5f));
        }

        /// <summary>One people's offer: how many they send, their asking a payment by their own worth (for those they send), goods they value instead.</summary>
        public static ServiceOffer MakeOffer(ServiceRequest r, Bounties.Taker t, int from, bool comms)
        {
            int sent = HiredMath.Sends(r.fighters, Towns(t.people), Rand.Value);
            var when = r.kind == HiredWork.Escort ? ServicePayWhen.PerDay : r.payWhen;
            int fair = Fair(r.kind, sent, t.people, r.living, when, r.generous);
            var o = new ServiceOffer
            {
                people = t.people, why = t.why, tiles = t.tiles, fighters = sent,
                at = from + Mathf.RoundToInt(ServiceMath.AnswerHours(t.tiles, comms) * GenDate.TicksPerHour),
                silver = HiredMath.Asking(fair, t.why, Rand.Value, ServiceMath.Dear(Rand.Value), when)
            };
            if (r.goodsOk && BountyMath.GoodsFit(t.why))
            {
                // What their people value: the plain goods the colony can spare, the kinds their age uses first (Pacts.CartChoices).
                foreach (var (def, _, valuable) in Pacts.CartChoices(r.home, t.people))
                {
                    if (valuable || def == null) continue;
                    // Enough for a few payments in the stores, or it is no way to pay them.
                    if (!ServiceMath.GoodsFit(o.silver, def.BaseMarketValue, PlayCarry.Have(r.home, def.defName, def) / 2)) continue;
                    o.goods = def.defName;
                    o.count = ServiceMath.GoodsCount(o.silver, def.BaseMarketValue);
                    break;
                }
            }
            return o;
        }

        /// <summary>Why the colony can't take this offer of guards or escorts now (beyond the coin), or null.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o)
        {
            if (r.kind == HiredWork.Guards && r.living == GuardLiving.Camp && !CampTracker.Enabled) return W("CC_Hire_Why_CampsOff");
            if (r.kind == HiredWork.Escort && !RimfolkPatches.On) return W("CC_Hire_Why_Hooks");
            if (Services.LiveAt(r.home, r.kind).Any()) return W("CC_Hire_Why_OneLive_" + r.kind);
            return null;
        }

        /// <summary>The contract's terms from the request and the offer taken (Services.Accept): how many, how long, how they live, when paid.</summary>
        public static void Terms(ServiceContract c, ServiceRequest r, ServiceOffer o)
        {
            c.fighters = Mathf.Max(1, o.fighters);
            c.living = r.living;
            c.spot = r.spot;
            c.days = r.kind == HiredWork.Escort ? 0 : Mathf.Max(0, r.days);
            c.when = r.kind == HiredWork.Escort ? ServicePayWhen.OnDone : r.payWhen;
            c.morale = ServiceMath.MoraleStart;
            c.about = About(r.kind, c.fighters, c.days);
            c.beds = r.kind == HiredWork.Guards && r.living == GuardLiving.Beds ? Guards.MarkedBeds(r.home) : new List<Thing>();
        }

        // ================= The pass =================

        /// <summary>Every 250 ticks: guards and escorts at work looked at (cheap); once an hour, their hour (pay, spirits, the term).</summary>
        public static void Rare(ServiceBook b, int now, bool hour)
        {
            if (!b.contracts.Any(x => x != null && x.stage == DealStage.Running && x.kind != HiredWork.Bounty && x.kind != HiredWork.Lend)) return;
            foreach (var c in b.contracts.ToList())
            {
                // The colony's own people hired out have their own hour (Services/Lend.cs).
                if (c == null || c.stage != DealStage.Running || c.kind == HiredWork.Bounty || c.kind == HiredWork.Lend) continue;
                try
                {
                    // A guide goes with a caravan the escorts' way (Services/Guides.cs).
                    if (c.kind == HiredWork.Escort || c.kind == HiredWork.Guide) Escorts.Look(c, now, hour);
                    else if (!hour) continue;
                    else if (c.kind == HiredWork.Haulers) Haulers.Hour(c, now);
                    else if (HandsMath.Stays(c.kind)) Hands.Hour(c, now);
                    else if (HiredWorldMath.IsWorld(c.kind)) WorldHire.Hour(c, now);
                    else Guards.Hour(c, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: a contract's hour", e);
                }
            }
        }

        // ================= Payment =================

        /// <summary>The coin's words for the stores: "silver", or the goods' defName or word.</summary>
        public static string What(ServiceContract c) => c.pay == ServicePay.Goods && !c.goods.NullOrEmpty() ? c.goods : "silver";

        public static ThingDef DefOf(ServiceContract c) => c.pay == ServicePay.Goods && !c.goods.NullOrEmpty() ? PlayCarry.DefOf(c.goods, null) : ThingDefOf.Silver;

        /// <summary>A payment in the contract's coin: so many silver, or so many of its goods.</summary>
        public static int Payment(ServiceContract c) => c.pay == ServicePay.Goods ? c.count : c.silver;

        /// <summary>What the shelves hold of the contract's coin as they stand (what it holds as promised is its own).</summary>
        public static int Stocked(ServiceContract c) => c.home == null ? 0 : PlayCarry.Stocked(c.home, What(c), DefOf(c));

        /// <summary>
        /// A payment carried out to them: one of the colony takes it from the stores to their camp's fire, or to the one who
        /// speaks for them where they are (DilemmaEffect_CarryOut); with nobody to carry it, it leaves the stores now.
        /// </summary>
        public static void PayOut(ServiceContract c, int n)
        {
            if (c?.home == null || n <= 0) return;
            string what = What(c);
            string label = W("CC_Hire_PayLabel", Services.People(c.people).Named("PEOPLE"));
            var camp = c.campId >= 0 ? CampTracker.Instance?.ById(c.campId) : null;
            if (camp != null && camp.Active && camp.map == c.home)
            {
                CampAnswers.Carry(camp, what, n, null, label);
                return;
            }
            var to = Leader(c);
            if (to == null)
            {
                Services.Pay(c, n, out _);
                return;
            }
            var ctx = new DilemmaContext { map = c.home, faction = c.people, stranger = to };
            // apart: one of the colony carries the wage out to the one who speaks for them, where they are.
            new DilemmaEffect_CarryOut { what = what, count = n, to = PlaySpot.Stranger, who = PlayWho.None, steward = false, label = label }.Apply(ctx);
        }

        /// <summary>What a live contract of guards or escorts holds of the stores until paid: the wages earned and not yet settled.</summary>
        public static int Owing(ServiceContract c, int now)
        {
            // The colony's own people hired out are paid, never paying: nothing of the stores is held for them.
            if (c == null || !c.Live || c.kind == HiredWork.Lend) return 0;
            if (HandsMath.IsHands(c.kind)) return Hands.Owing(c, now);
            if (HiredWorldMath.IsWorld(c.kind)) return WorldHire.Owing(c, now);
            if (c.stage != DealStage.Running) return 0;
            if (c.kind == HiredWork.Escort) return c.away < 0 ? 0 : HiredMath.EscortOwed(HireEnd.Kept, c.fighters, 0, Payment(c), HiredMath.DaysOwed(c.away, now), c.pay != ServicePay.Goods);
            if (c.when == ServicePayWhen.PerDay) return Payment(c) * HiredMath.DaysOwed(c.settled, now);
            return 0;
        }
    }
}
