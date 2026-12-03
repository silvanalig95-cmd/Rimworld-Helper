using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Someone comes with an offer for an enemy that has stayed on the colony's land a long time (Services/Bounties.cs,
    /// Stays; docs/bounties.md): salvagers who want a machine's parts, hunters for a beast's hide and meat, a war party of an
    /// old foe of the enemy's people, or mercenaries for the silver, by the enemy's kind and the peoples around. One of them
    /// comes to the gate and asks a price, or the spoils as their pay where those are worth something to them; never free.
    /// The colony pays (when it is done), lets them have the spoils, or sends them away. Yes plays out as a bounty the colony
    /// posted (their band walks in some hours later and hunts them). Fired only by the stay's daily roll
    /// (Rimfolk_Evt_BountyOffer, base chance 0), never by the storyteller.
    /// </summary>
    public class HappeningWorker_BountyOffer : HappeningWorker_Visitors
    {
        /// <summary>Who would come for them unasked: those with a reason (a calling that fits, an old foe, the colony's ally) or mercenaries, never a mere neighbour.</summary>
        public static Bounties.Taker Comer(Map map, List<Thing> group)
        {
            if (group == null || group.Count == 0) return null;
            var takers = Bounties.Takers(map, Bounties.KindOf(group), Bounties.PeopleOf(group), false)
                .Where(t => t.why != TakerWhy.Peace && t.tiles <= ServiceMath.FarTiles).ToList();
            if (takers.Count == 0) return null;
            // A reason of their own first (a calling, an old foe), then mercenaries, then the ally.
            var reason = takers.Where(t => t.why == TakerWhy.Calling || t.why == TakerWhy.OldFoe).ToList();
            if (reason.Count > 0) return reason.RandomElementByWeight(t => t.chance);
            return takers.RandomElementByWeight(t => t.chance);
        }

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var s = Bounties.offering;
            if (s == null || s.map != map || Colonists(map).Count == 0) return false;
            if (Services.OpenAt(map) != null || Services.LiveAt(map).Any()) return false;
            return Comer(map, Bounties.GroupNow(map, s)) != null;
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var group = Bounties.GroupNow(ctx.map, Bounties.offering);
            var t = Comer(ctx.map, group);
            if (t == null) return false;
            ctx.faction = t.people;
            ctx.enemy = Bounties.PeopleOf(group);
            ctx.placeName = Bounties.About(group);
            var kind = Bounties.KindOf(group);
            ctx.note = kind.ToString();
            float points = Bounties.Points(group);
            int price = BountyMath.Price(points, t.tiles);
            ctx.count = ServiceMath.Asking(price, t.why, Rand.Value, 0f, ServiceMath.Dear(Rand.Value));
            // Their kind of person: one who fights (their trackers, their soldiers), else their ordinary member.
            ctx.stranger = Arrivals.Make(PeoplesD.FighterKind(t.people), t.people, ext.ages);
            if (ctx.stranger == null) return false;
            ctx.a = OneToName(ctx.map);
            if (ctx.a == null) return false;
            offer = new ServiceOffer
            {
                people = t.people, why = t.why, tiles = t.tiles, at = Now, heard = true, silver = ctx.count,
                spoils = BountyMath.SpoilsFit(kind, t.why, Bounties.Remains(group))
            };
            targets = group;
            return true;
        }

        private ServiceOffer offer;
        private List<Thing> targets;

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            var book = ServiceBook.Instance;
            if (book == null || offer == null || targets.NullOrEmpty()) return false;
            if (Arrivals.Visit(PeoplesG.Party(ctx), ctx.map, ctx.faction, PeoplesD.GateSpot(ctx.map), ext.stayHours.RandomInRange) == null) return false;
            // Kept as a request brought unasked, with their one offer heard: the answer takes it (DilemmaEffect_BountyOffer).
            var r = new ServiceRequest
            {
                id = book.nextId++, kind = HiredWork.Bounty, stage = RequestStage.Open, home = ctx.map, to = ctx.faction, targets = targets.ToList(), about = ctx.placeName,
                enemy = Bounties.KindOf(targets), enemyPeople = ctx.enemy, silver = offer.silver, goodsOk = true, posted = Now, wordOut = Now, unasked = true
            };
            r.offers.Add(offer);
            book.requests.Add(r);
            ctx.variant = r.id;
            offer = null;
            targets = null;
            return true;
        }

        protected override void Abort(HappeningContext ctx)
        {
            base.Abort(ctx);
            offer = null;
            targets = null;
        }

        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            PeopleEvents.AgeTags(tags, ctx.faction);
            tags.Add((ctx.note ?? "other").ToLowerInvariant());
            var r = ServiceBook.Instance?.Request(ctx.variant);
            var o = r?.offers.FirstOrDefault();
            if (o != null && o.spoils) tags.Add("spoils");
            if (o != null) tags.Add(o.why == TakerWhy.Mercenaries ? "hire" : o.why == TakerWhy.OldFoe ? "oldfoe" : o.why == TakerWhy.Ally ? "ally" : "calling");
            if (r != null && !MapFacts.ThreatOn(ctx.map) && r.targets.Any(t => t is Pawn)) tags.Add("quiet");
        }

        public override string Unavailable(HappeningContext ctx, int option)
        {
            var r = ServiceBook.Instance?.Request(ctx.variant);
            if (option >= 2) return null;
            if (r == null || !r.Live) return Services.W("CC_Svc_Why_Closed");
            if (Bounties.Alive(r.targets, r.home).Count == 0) return Services.W("CC_Svc_Why_EnemiesGone");
            var o = r.offers.FirstOrDefault();
            if (option == 1 && (o == null || !o.spoils)) return Services.W("CC_Svc_Why_SilverOnly", Services.People(ctx.faction).Named("PEOPLE"));
            return null;
        }

        public override string Resolved(HappeningContext ctx, int option, bool risk, bool byDefault, string outcome)
        {
            if (!byDefault) PeoplesG.Say(ctx.stranger, Ext, ctx, option <= 1 ? "taken" : "sentaway");
            return base.Resolved(ctx, option, risk, byDefault, outcome);
        }
    }

    /// <summary>
    /// The answer to an offer brought unasked: taken in its coin (their band walks in later and is paid when it is done), or
    /// refused (<see cref="refuse"/>: the request let go, and they go). Either way the one at the gate goes back to their band.
    /// </summary>
    public class DilemmaEffect_BountyOffer : DilemmaEffect
    {
        public ServicePay pay;
        public bool refuse;

        public override bool ChanceEach => false;

        private static ServiceRequest RequestOf(DilemmaContext ctx) => ServiceBook.Instance?.Request((ctx as HappeningContext)?.variant ?? -1);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var r = RequestOf(ctx);
            var o = r?.offers.FirstOrDefault();
            if (r == null || o == null || refuse) return;
            sheet.Play(Services.W("CC_Svc_Impact_Band", Services.People(o.people).Named("PEOPLE"), r.about.Named("ABOUT")), Services.W("CC_Svc_Impact_BandBrief"));
            sheet.Add(ImpactKind.Goods, -1, Services.W(pay == ServicePay.Spoils ? "CC_Svc_Impact_Spoils" : "CC_Svc_Impact_PayLater", Services.Coin(pay, o.silver, null, 0).Named("PRICE")),
                Services.W("CC_Svc_Impact_PayBrief"), "svcpay");
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (refuse) return null;
            var r = RequestOf(ctx);
            var o = r?.offers.FirstOrDefault();
            if (r == null || o == null) return Services.W("CC_Svc_Why_Closed");
            if (pay == ServicePay.Silver)
            {
                int free = PlayCarry.Have(r.home, "silver", ThingDefOf.Silver);
                if (free < o.silver) return Services.W("CC_Svc_Why_Silver", o.silver.Named("COUNT"), free.Named("FREE"));
            }
            return null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var hc = ctx as HappeningContext;
            var r = RequestOf(ctx);
            var o = r?.offers.FirstOrDefault();
            if (hc != null) Arrivals.SendAway(PeoplesG.Party(hc));
            if (r == null || !r.Live) return;
            if (refuse || o == null)
            {
                r.stage = RequestStage.Withdrawn;
                r.closed = Find.TickManager.TicksGame;
                Inbox.Dirty();
                return;
            }
            Services.Accept(r, o, pay, true);
        }
    }
}
