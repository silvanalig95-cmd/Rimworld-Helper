using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony hiring people from outside for a piece of work (docs/bounties.md, "The frame"): it posts a request (what is
    /// needed, what it is on, what it offers), sends the word out by its means (a call over the comms console, or a signal
    /// fire by the gate the neighbours' watchers see), the peoples who would take such work answer with offers over some hours
    /// (their price in silver, and goods from the colony's stores or the spoils instead where they would take those), the
    /// colony takes one, and the contract made from it plays out on the map and is settled by its terms. The bounty on enemies
    /// on the land is the first kind (Services/Bounties.cs); guards on contract, escorts, crews and the rest would slot in as
    /// further kinds. Run every 250 ticks (ServiceBook), cheap with nothing open.
    /// </summary>
    public static class Services
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        public static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        /// <summary>A people's name in the words of the colony's dealings (DipWords).</summary>
        public static string People(Faction f) => f == null ? W("CC_Svc_Anyone") : PactWords.People(f);

        // ================= Reading =================

        /// <summary>The request of this kind still open (being sent, or taking offers) at a home, or null.</summary>
        public static ServiceRequest OpenAt(Map home, HiredWork kind = HiredWork.Bounty) => Book?.requests.FirstOrDefault(r => r != null && r.Live && r.home == home && r.kind == kind);

        /// <summary>The contracts of this kind under way at a home.</summary>
        public static IEnumerable<ServiceContract> LiveAt(Map home, HiredWork kind = HiredWork.Bounty) =>
            Book?.contracts.Where(c => c != null && c.Live && c.home == home && c.kind == kind) ?? Enumerable.Empty<ServiceContract>();

        /// <summary>Every request still open, of any kind (dev mode, the board).</summary>
        public static ServiceRequest OpenAny(Map home) => Book?.requests.FirstOrDefault(r => r != null && r.Live && r.home == home);

        /// <summary>The open request or live contract a thing is the target of, if any.</summary>
        public static ServiceRequest RequestOn(Thing t) => t == null ? null : Book?.requests.FirstOrDefault(r => r != null && r.Live && r.targets.Contains(t));

        public static ServiceContract ContractOn(Thing t) => t == null ? null : Book?.contracts.FirstOrDefault(c => c != null && c.Live && c.targets.Contains(t));

        /// <summary>A price in its coin, in words: "120 silver", "45 wood", "what is left of them".</summary>
        public static string Coin(ServicePay pay, int silver, string goods, int count)
        {
            switch (pay)
            {
                case ServicePay.Goods:
                    var def = PlayCarry.DefOf(goods, null);
                    return Couriers.Amount(count, goods, def);
                case ServicePay.Spoils:
                    return W("CC_Svc_Coin_Spoils");
                case ServicePay.Share:
                    return Hands.W("CC_Work_Price_Share");
                default:
                    return W("CC_Svc_Coin_Silver", silver.Named("COUNT"));
            }
        }

        // ================= The means =================

        /// <summary>
        /// How the colony can send the word to <paramref name="to"/> (or to anyone, null) now: a call over the comms console
        /// where they can be called and someone can talk; else a signal fire by the gate where its wood is in the stores and
        /// someone can lay it, for those near enough to see it; else None with why not. <paramref name="by"/>: who would.
        /// </summary>
        public static WordWay Means(Map home, Faction to, List<Bounties.Taker> takers, out string why, out Pawn by)
        {
            why = null;
            by = null;
            if (home == null)
            {
                why = W("CC_Svc_Why_NoHome");
                return WordWay.None;
            }
            bool callable = to != null ? PostReach.Callable(to) : takers != null && takers.Any(t => PostReach.Callable(t.people));
            if (callable && NeighbourLetters.Console(home) != null)
            {
                by = PactCalls.Caller(home, PactCalls.Way.Comms);
                if (by != null) return WordWay.Comms;
            }
            if (ThingDefOf.Campfire == null || !ThingDefOf.Campfire.IsResearchFinished)
            {
                why = W("CC_Svc_Why_NoFireKnown");
                return WordWay.None;
            }
            bool seen = to != null ? takers != null && takers.Any(t => t.people == to && t.tiles <= ServiceMath.FireTiles) : takers != null && takers.Any(t => t.tiles <= ServiceMath.FireTiles);
            if (!seen)
            {
                why = W(to != null ? "CC_Svc_Why_TooFarFire" : "CC_Svc_Why_NobodyNear", People(to).Named("PEOPLE"));
                return WordWay.None;
            }
            if (home.resourceCounter.GetCount(ThingDefOf.WoodLog) < PlayFire.Cost)
            {
                why = W("CC_Svc_Why_NoWood", PlayFire.Cost.Named("COUNT"));
                return WordWay.None;
            }
            by = PactCalls.Caller(home, PactCalls.Way.Fire);
            if (by == null)
            {
                why = W("CC_Svc_Why_NoCaller");
                return WordWay.None;
            }
            return WordWay.Fire;
        }

        /// <summary>The way in words by the colony's age: "a radio call", "a fire on the hill"...</summary>
        public static string WayWords(WordWay way, Map home) => way == WordWay.Comms ? PactWords.CallByComms(home) : PactWords.CallByFire(home);

        // ================= Posting =================

        /// <summary>Why the colony can't post a request of this kind at this home now (one already open, the silver it offers not free), or null.</summary>
        public static string PostWhyNot(Map home, int silver, HiredWork kind = HiredWork.Bounty)
        {
            if (Book == null || home == null) return W("CC_Svc_Why_NoHome");
            bool hands = HandsMath.IsHands(kind), world = HiredWorldMath.IsWorld(kind);
            if (Book.requests.Count(r => r != null && r.Live && r.home == home && r.kind == kind) >= ServiceMath.MaxOpen)
                return kind == HiredWork.Bounty ? W("CC_Svc_Why_OneOpen") : hands ? Hands.W("CC_Work_Why_OneOpen", Hands.KindWord(kind).Named("KIND"))
                    : world ? WorldHire.W("CC_Far_Why_OneOpen", WorldHire.KindWord(kind).Named("KIND")) : Hired.W("CC_Hire_Why_OneOpen_" + kind);
            int most = kind == HiredWork.Guards ? ServiceMath.MaxGuardContracts : kind == HiredWork.Escort ? ServiceMath.MaxEscortContracts : hands ? ServiceMath.MaxHandsContracts
                : world ? ServiceMath.MaxWorldContracts : 1;
            if (LiveAt(home, kind).Count() >= most)
                return kind == HiredWork.Bounty ? W("CC_Svc_Why_OneLive") : hands ? Hands.W("CC_Work_Why_OneLive", Hands.KindWord(kind).Named("KIND"))
                    : world ? WorldHire.W("CC_Far_Why_OneLive", WorldHire.KindWord(kind).Named("KIND")) : Hired.W("CC_Hire_Why_OneLive_" + kind);
            int free = PlayCarry.Have(home, "silver", ThingDefOf.Silver);
            if (free < silver) return W("CC_Svc_Why_Silver", silver.Named("COUNT"), free.Named("FREE"));
            return null;
        }

        /// <summary>
        /// The request posted: kept, and the word sent by the colony's means (the caller walks to the console, or carries wood
        /// out to the gate). False, nothing kept, when nobody can send it now.
        /// </summary>
        public static bool Post(ServiceRequest r, List<Bounties.Taker> takers)
        {
            var b = Book;
            if (b == null || r?.home == null) return false;
            var way = Means(r.home, r.to, takers, out _, out var by);
            if (way == WordWay.None || by == null) return false;
            // Kept before the caller sets out, so the call's job finds it as the one this caller is sending.
            r.id = b.nextId++;
            r.stage = RequestStage.Sending;
            r.posted = Now;
            r.way = way;
            r.sender = by;
            b.requests.Add(r);
            if (!Send(r, way, by))
            {
                b.requests.Remove(r);
                return false;
            }
            Inbox.Dirty();
            return true;
        }

        /// <summary>The caller goes to the console, or someone carries wood out to lay a fire by the gate.</summary>
        private static bool Send(ServiceRequest r, WordWay way, Pawn by)
        {
            Job job;
            if (way == WordWay.Comms)
            {
                var console = NeighbourLetters.Console(r.home, by);
                if (console == null || ServicesDefOf.Rimfolk_ServiceCall == null) return false;
                job = JobMaker.MakeJob(ServicesDefOf.Rimfolk_ServiceCall, console);
            }
            else
            {
                var cell = PactCalls.FireCell(r.home, by);
                var wood = PactCalls.WoodFor(r.home, by);
                if (!cell.IsValid || wood == null || PactsDefOf.Rimfolk_SignalFire == null) return false;
                job = JobMaker.MakeJob(PactsDefOf.Rimfolk_SignalFire, cell, wood);
                job.count = Mathf.Min(PlayFire.Cost, wood.stackCount);
            }
            if (by.Drafted) by.drafter.Drafted = false;
            // apart: the player's request; the caller goes to the console or out to the gate to lay the fire, on the map.
            by.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            if (by.CurJob != job) return false;
            Tell.Message(NewsKind.World, Importance.Notable, r.home, W(Key(r.kind, way == WordWay.Comms ? "Send_Comms" : "Send_Fire"), by.Named("PAWN"),
                WayWords(way, r.home).Named("MEANS"), r.about.Named("ABOUT"), PactCalls.FirePlace(r.home).Named("PLACE")), new LookTargets(by), MessageTypeDefOf.NeutralEvent);
            return true;
        }

        /// <summary>A word's key by the kind of work: the bounty's own (CC_Svc_*), the guards' and escorts' (CC_Hire_*), or work and skills' (CC_Work_*).</summary>
        public static string Key(HiredWork kind, string rest) =>
            (kind == HiredWork.Bounty ? "CC_Svc_" : HandsMath.IsHands(kind) ? "CC_Work_" : HiredWorldMath.IsWorld(kind) ? "CC_Far_" : kind == HiredWork.Lend ? "CC_Lend_" : "CC_Hire_") + rest;

        /// <summary>The request a caller is sending (for the console's job), or null.</summary>
        public static ServiceRequest SendingBy(Pawn by) => by == null ? null : Book?.requests.FirstOrDefault(r => r != null && r.stage == RequestStage.Sending && r.sender == by);

        /// <summary>Still at it: walking to the console, at it, or laying the fire.</summary>
        private static bool AtIt(Pawn p) => p != null && p.Spawned && !p.Dead && (p.CurJobDef == ServicesDefOf.Rimfolk_ServiceCall || p.CurJobDef == PactsDefOf.Rimfolk_SignalFire);

        /// <summary>The fire burns: every request being sent by fire from this home has its word out, and keeps the fire as its own.</summary>
        public static void FireLit(Map map, Pawn by, Thing fire = null)
        {
            var b = Book;
            if (b == null) return;
            foreach (var r in b.requests.Where(r => r != null && r.stage == RequestStage.Sending && r.way == WordWay.Fire && r.home == map).ToList())
            {
                if (fire != null && fire.Spawned) r.fire = fire;
                WordOut(r, by);
            }
        }

        /// <summary>The open request whose signal fire this is, or null (the fire's inspect line and button).</summary>
        public static ServiceRequest RequestOfFire(Thing t)
        {
            if (t == null) return null;
            var b = Book;
            if (b == null) return null;
            for (int i = 0; i < b.requests.Count; i++)
            {
                var r = b.requests[i];
                if (r != null && r.fire == t && r.Live) return r;
            }
            return null;
        }

        /// <summary>
        /// A closed request's signal fire burns down to ash, unless another open request still holds it (the player, 5 December
        /// 2026: "it also is not removed once the request expires"). True when it was put out.
        /// </summary>
        public static bool PutOut(ServiceRequest r)
        {
            var fire = r?.fire;
            if (fire == null) return false;
            r.fire = null;
            if (fire.Destroyed || !fire.Spawned) return false;
            if (Book?.requests.Any(o => o != null && o != r && o.Live && o.fire == fire) == true) return false;
            if (QWDiplomacy.SignalFire(fire.Map, fire.Position) == 0) FleckMaker.ThrowSmoke(fire.Position.ToVector3Shifted(), fire.Map, 1.5f);
            PlaySpots.BurnDown(fire);
            return true;
        }

        /// <summary>
        /// The word is out (the call made, the fire seen): the peoples it reaches each decide now whether they will answer and
        /// what they will ask (Bounties.Offers); their answers come over the hours to come, nearest first.
        /// </summary>
        public static void WordOut(ServiceRequest r, Pawn by)
        {
            if (r == null || r.stage != RequestStage.Sending) return;
            r.stage = RequestStage.Open;
            r.wordOut = Now;
            r.sender = null;
            try
            {
                if (r.kind == HiredWork.Bounty) Bounties.Offers(r);
                // The colony's own people for hire: the peoples who would take them on (Services/Lend.cs).
                else if (r.kind == HiredWork.Lend) Lend.Offers(r);
                else if (HandsMath.IsHands(r.kind)) Hands.Offers(r);
                else if (HiredWorldMath.IsWorld(r.kind)) WorldHire.Offers(r);
                else Hired.Offers(r);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("services: the offers", e);
            }
            Inbox.Dirty();
            // apart: told when the call is made or the fire is lit; the answers come in later, each with its own message.
            Tell.Message(NewsKind.World, Importance.Notable, r.home, W(Key(r.kind, "WordOut"), WayWords(r.way, r.home).Named("MEANS"), r.about.Named("ABOUT"),
                People(r.to).Named("PEOPLE")), by != null && by.Spawned ? new LookTargets(by) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        // ================= Offers =================

        /// <summary>Offers whose time has come are heard: a message each, and the inbox asks the colony to choose.</summary>
        private static void Hear(ServiceRequest r, int now)
        {
            foreach (var o in r.offers)
            {
                if (o == null || o.heard || o.at > now) continue;
                o.heard = true;
                Inbox.Dirty();
                if (o.people == null || o.people.defeated || o.people.HostileTo(Faction.OfPlayer)) continue;
                if (r.kind == HiredWork.Lend)
                {
                    // The colony's own people for hire: their answer in their own words (Services/Lend.cs).
                    Lend.Heard(r, o);
                    continue;
                }
                bool hands = HandsMath.IsHands(r.kind), world = HiredWorldMath.IsWorld(r.kind);
                string ways = r.kind == HiredWork.Bounty || hands || world ? OfferWays(o) : Hired.OfferWays(r, o);
                string price = r.kind == HiredWork.Bounty ? Coin(ServicePay.Silver, o.silver, null, 0)
                    : hands ? Hands.Price(r.kind, ServicePay.Silver, o.silver, null, 0, o.rate, o.fee, r.work)
                    : world ? WorldHire.Price(r.kind, ServicePay.Silver, o.silver, null, 0, o.fee, r.work)
                    : Hired.Price(r.kind, r.payWhen, ServicePay.Silver, o.silver, null, 0);
                string who = hands ? Hands.Who(r.kind, Peoples.AgeOf(o.people), Mathf.Max(1, o.fighters))
                    : world ? WorldHire.Who(r.kind, Peoples.AgeOf(o.people), Mathf.Max(1, o.fighters)) : "";
                // apart: their answer comes back by the colony's means (their call, their rider at the gate seen off at once).
                Tell.Message(NewsKind.World, Importance.Important, r.home, W(Key(r.kind, "OfferCame"), People(o.people).Named("PEOPLE"), r.about.Named("ABOUT"),
                    price.Named("PRICE"), ways.Named("WAYS"), o.fighters.Named("COUNT"), who.Named("WHO")), LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            }
        }

        /// <summary>What else an offer would take, in words ("" when silver only).</summary>
        public static string OfferWays(ServiceOffer o)
        {
            var parts = new List<string>();
            if (!o.goods.NullOrEmpty() && o.count > 0) parts.Add(Coin(ServicePay.Goods, 0, o.goods, o.count));
            if (o.spoils) parts.Add(Coin(ServicePay.Spoils, 0, null, 0));
            if (o.share) parts.Add(Coin(ServicePay.Share, 0, null, 0));
            return parts.Count == 0 ? "" : W("CC_Svc_OrInstead", string.Join(W("CC_Svc_Or"), parts).Named("WAYS"));
        }

        /// <summary>The ways an offer may be paid: silver always, goods, the spoils and a share of the harvest where they would take them.</summary>
        public static IEnumerable<ServicePay> Ways(ServiceOffer o)
        {
            yield return ServicePay.Silver;
            if (!o.goods.NullOrEmpty() && o.count > 0) yield return ServicePay.Goods;
            if (o.spoils) yield return ServicePay.Spoils;
            if (o.share) yield return ServicePay.Share;
        }

        /// <summary>Why the colony can't take this offer in this coin now, or null.</summary>
        public static string AcceptWhyNot(ServiceRequest r, ServiceOffer o, ServicePay pay)
        {
            if (r == null || !r.Live || o == null) return W("CC_Svc_Why_Closed");
            if (r.stage != RequestStage.Open || !o.heard) return W("CC_Svc_Why_NotYet");
            if (o.people == null || o.people.defeated || o.people.HostileTo(Faction.OfPlayer)) return W("CC_Svc_Why_TheyAreGone", People(o.people).Named("PEOPLE"));
            if (r.kind == HiredWork.Bounty && Bounties.Alive(r.targets, r.home).Count == 0) return W("CC_Svc_Why_EnemiesGone");
            // The colony's own people for hire: they pay the colony, so no coin of the colony's is asked (Services/Lend.cs).
            if (r.kind == HiredWork.Lend) return Lend.AcceptWhyNot(r, o, pay, null);
            if (r.kind != HiredWork.Bounty)
            {
                string why = HandsMath.IsHands(r.kind) ? Hands.AcceptWhyNot(r, o) : HiredWorldMath.IsWorld(r.kind) ? WorldHire.AcceptWhyNot(r, o) : Hired.AcceptWhyNot(r, o);
                if (why != null) return why;
            }
            switch (pay)
            {
                case ServicePay.Share:
                    return o.share ? null : W("CC_Svc_Why_NoSpoils");
                case ServicePay.Goods:
                    var def = PlayCarry.DefOf(o.goods, null);
                    int have = PlayCarry.Have(r.home, o.goods, def);
                    return have >= o.count ? null : W("CC_Svc_Why_Goods", Coin(ServicePay.Goods, 0, o.goods, o.count).Named("GOODS"), have.Named("FREE"));
                case ServicePay.Spoils:
                    return o.spoils ? null : W("CC_Svc_Why_NoSpoils");
                default:
                    // The request's own silver is held for it: it counts as free for its own offers.
                    int free = PlayCarry.Have(r.home, "silver", ThingDefOf.Silver) + (r.unasked ? 0 : r.silver);
                    return free >= o.silver ? null : W("CC_Svc_Why_Silver", o.silver.Named("COUNT"), free.Named("FREE"));
            }
        }

        /// <summary>
        /// An offer taken, in one of its coins: the request is closed as taken, the contract made from it (paid when it is done),
        /// and their band sets out; they walk in some hours later.
        /// </summary>
        public static ServiceContract Accept(ServiceRequest r, ServiceOffer o, ServicePay pay, bool unasked = false)
        {
            var b = Book;
            // The colony's own people for hire are sent from their own window, with who goes (Services/Lend.cs).
            if (r?.kind == HiredWork.Lend) return Lend.Accept(r, o, pay, null);
            if (b == null || (!unasked && AcceptWhyNot(r, o, pay) != null)) return null;
            int now = Now;
            var c = new ServiceContract
            {
                id = b.nextId++, request = r.id, kind = r.kind, stage = DealStage.Agreed, home = r.home, people = o.people, why = o.why, pay = pay,
                when = ServicePayWhen.OnDone, silver = o.silver, goods = pay == ServicePay.Goods ? o.goods : null, count = pay == ServicePay.Goods ? o.count : 0,
                made = now, targets = r.targets.ToList(), about = r.about, enemy = r.enemy, enemyPeople = r.enemyPeople, tiles = o.tiles
            };
            float hours = ServiceMath.ArriveHours(o.tiles);
            // Someone of theirs at the gate already (an offer unasked): their band is nearer.
            if (r.unasked) hours = Mathf.Min(hours, 8f);
            c.due = now + Mathf.RoundToInt(hours * GenDate.TicksPerHour);
            // Guards and escorts: how many, how long, how they live, when they are paid (Services/Hired.cs); work and skills theirs (Services/Hands.cs).
            bool hands = HandsMath.IsHands(r.kind), world = HiredWorldMath.IsWorld(r.kind);
            if (hands) Hands.Terms(c, r, o);
            else if (world) WorldHire.Terms(c, r, o);
            else if (r.kind != HiredWork.Bounty) Hired.Terms(c, r, o);
            b.contracts.Add(c);
            r.contract = c.id;
            Close(r, RequestStage.Taken, null);
            Inbox.Dirty();
            string price = r.kind == HiredWork.Bounty ? Coin(pay, o.silver, o.goods, o.count)
                : hands ? Hands.Price(r.kind, pay, o.silver, o.goods, o.count, o.rate, o.fee, c.work)
                : world ? WorldHire.Price(r.kind, pay, o.silver, o.goods, o.count, o.fee, c.work)
                : Hired.Price(r.kind, c.when, pay, o.silver, o.goods, o.count);
            string who = hands ? Hands.Who(r.kind, Peoples.AgeOf(o.people), c.fighters) : world ? WorldHire.Who(r.kind, Peoples.AgeOf(o.people), c.fighters) : "";
            // apart: the colony's answer goes back by its means; their band walks in later, on the map.
            Tell.Message(NewsKind.World, Importance.Important, r.home, W(Key(r.kind, "Taken"), People(o.people).Named("PEOPLE"), r.about.Named("ABOUT"),
                price.Named("PRICE"), c.fighters.Named("COUNT"), who.Named("WHO")), LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            return c;
        }

        /// <summary>The colony takes its request back: the silver is free again; offers already made are let go.</summary>
        public static void Withdraw(ServiceRequest r)
        {
            if (r == null || !r.Live) return;
            if (r.sender != null && AtIt(r.sender) && r.sender.CurJobDef == ServicesDefOf.Rimfolk_ServiceCall) r.sender.jobs.EndCurrentJob(JobCondition.InterruptForced);
            Close(r, RequestStage.Withdrawn, W(Key(r.kind, "Withdrawn"), r.about.Named("ABOUT")));
        }

        /// <summary>Closes a request from outside the frame (the colony's own people for hire, Services/Lend.cs), as <see cref="Close"/> does.</summary>
        internal static void CloseAs(ServiceRequest r, RequestStage stage, string message) => Close(r, stage, message);

        private static void Close(ServiceRequest r, RequestStage stage, string message)
        {
            r.stage = stage;
            r.closed = Now;
            r.sender = null;
            Inbox.Dirty();
            if (PutOut(r) && !message.NullOrEmpty()) message += " " + W("CC_Svc_Fire_Out");
            if (!message.NullOrEmpty())
                // apart: what became of the request, told in a message.
                Tell.Message(NewsKind.World, Importance.Notable, r.home, message, LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        // ================= The pass =================

        /// <summary>Every 250 ticks: words being sent, offers coming in and requests closing; contracts whose band is due.</summary>
        public static void Rare(ServiceBook b, int now)
        {
            if (b.requests.Count == 0 && b.contracts.Count == 0) return;
            // A request closed some other way (an offer at the gate let go) still has its fire put out.
            for (int i = 0; i < b.requests.Count; i++)
                if (b.requests[i] != null && b.requests[i].fire != null && !b.requests[i].Live) PutOut(b.requests[i]);
            foreach (var r in b.requests.Where(r => r != null && r.Live).ToList())
            {
                try
                {
                    if (r.home == null || !Find.Maps.Contains(r.home))
                    {
                        Close(r, RequestStage.Lapsed, null);
                        continue;
                    }
                    if (r.stage == RequestStage.Sending)
                    {
                        // Nobody finished it (called away, the fire never lit): let go, and the silver is free again.
                        if (!AtIt(r.sender) || now - r.posted > ServiceMath.StaleSendingTicks)
                            Close(r, RequestStage.Lapsed, W(Key(r.kind, "NotSent"), r.about.Named("ABOUT")));
                        continue;
                    }
                    Hear(r, now);
                    if (r.kind == HiredWork.Bounty && Bounties.Alive(r.targets, r.home).Count == 0)
                    {
                        Close(r, RequestStage.Lapsed, W("CC_Svc_EnemiesGoneFirst", r.about.Named("ABOUT")));
                        continue;
                    }
                    // A hired messenger still carrying its word further keeps it open until they are back (Services/Messengers.cs).
                    if (ServiceMath.Closes(r.wordOut, now) && !Messengers.Carrying(r))
                        Close(r, RequestStage.Lapsed, W(Key(r.kind, r.Heard.Any() ? "LapsedOffers" : "LapsedNobody"), r.about.Named("ABOUT"), People(r.to).Named("PEOPLE")));
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("services: a request", e);
                    Close(r, RequestStage.Lapsed, null);
                }
            }
            foreach (var c in b.contracts.Where(c => c != null && c.stage == DealStage.Agreed).ToList())
            {
                if (now < c.due) continue;
                try
                {
                    if (c.kind == HiredWork.Bounty) Bounties.Arrive(c);
                    // The colony's own people for hire set out, or start on the camp's gear (Services/Lend.cs).
                    else if (c.kind == HiredWork.Lend) Lend.SetOut(c);
                    else if (c.kind == HiredWork.Guards) Guards.Arrive(c);
                    else if (c.kind == HiredWork.Escort) Escorts.Arrive(c);
                    else if (c.kind == HiredWork.Haulers) Haulers.Arrive(c);
                    else if (HandsMath.Stays(c.kind)) Hands.Arrive(c);
                    else if (HiredWorldMath.IsWorld(c.kind)) WorldHire.Arrive(c);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("services: a band due", e);
                    End(c, DealStage.Ended);
                }
            }
            // Guards and escorts at work: their own look every 250 ticks (cheap), and their hour (Services/Hired.cs).
            Hired.Rare(b, now, Sched.Every(now, Sched.HourTicks, Sched.RareServices));
            if (Sched.Every(now, Sched.DayTicks / 4, Sched.RareServices)) b.Tidy(now);
        }

        /// <summary>A contract closed (kept, broken, or ended with nobody at fault).</summary>
        public static void End(ServiceContract c, DealStage stage)
        {
            if (c == null) return;
            c.stage = stage;
            c.closed = Now;
            Inbox.Dirty();
        }

        // ================= Payment =================

        /// <summary>
        /// Pays so much of a contract's price in its coin: their courier comes for it from the stores some hours later (shown
        /// on the map), else it is taken from the stores now. What the stores hold short is noted. Returns what was paid. The
        /// spoils are carried off by the band itself (Bounties.End).
        /// </summary>
        public static int Pay(ServiceContract c, int owed, out bool short_)
        {
            short_ = false;
            if (c == null || owed <= 0 || c.home == null || c.pay == ServicePay.Spoils) return 0;
            string what = c.pay == ServicePay.Silver ? "silver" : c.goods;
            var def = c.pay == ServicePay.Silver ? ThingDefOf.Silver : PlayCarry.DefOf(c.goods, null);
            int stocked = PlayCarry.Stocked(c.home, what, def);
            int n = Mathf.Min(owed, stocked);
            short_ = n < owed;
            if (n <= 0) return 0;
            if (!Couriers.Collect(c.home, what, def, n, c.people)) PlayCarry.Take(c.home, what, def, n);
            c.paid += n;
            return n;
        }

        /// <summary>
        /// What open requests and live contracts hold of the colony's stores, as PlayCarry's words: a request's silver while it
        /// is open, a contract's price (less what was paid) until it is settled. PlayCarry.Promised counts it as gone.
        /// </summary>
        public static IEnumerable<(string what, ThingDef def, int n)> Held(Map map)
        {
            var b = Book;
            if (b == null || map == null) yield break;
            foreach (var r in b.requests)
                if (r != null && r.Live && r.home == map && !r.unasked && r.silver > 0)
                    yield return ("silver", ThingDefOf.Silver, r.silver);
            int now = Now;
            foreach (var c in b.contracts)
            {
                if (c == null || !c.Live || c.home != map) continue;
                if (c.kind == HiredWork.Haulers)
                {
                    // Carriers: the load (or the silver to buy with) until they take it, a gift's fee until paid (Services/Haulers.cs).
                    foreach (var h in Haulers.Held(c)) yield return h;
                    continue;
                }
                if (c.kind != HiredWork.Bounty)
                {
                    // Guards and escorts: the wages earned and not yet settled (Services/Hired.cs).
                    int owing = Hired.Owing(c, now);
                    if (owing > 0) yield return (Hired.What(c), Hired.DefOf(c), owing);
                    continue;
                }
                if (c.pay == ServicePay.Silver && c.silver - c.paid > 0) yield return ("silver", ThingDefOf.Silver, c.silver - c.paid);
                else if (c.pay == ServicePay.Goods && !c.goods.NullOrEmpty() && c.count - c.paid > 0) yield return (c.goods, PlayCarry.DefOf(c.goods, null), c.count - c.paid);
            }
        }
    }

    [DefOf]
    public static class ServicesDefOf
    {
        public static JobDef Rimfolk_ServiceCall;
        public static IncidentDef Rimfolk_Evt_BountyOffer;

        static ServicesDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ServicesDefOf));
        }
    }

    /// <summary>The caller at the comms console (target A), sending the word of a request: a while on the line, then the word is out.</summary>
    public class JobDriver_ServiceCall : JobDriver
    {
        private ServiceRequest Request => Services.SendingBy(pawn);

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport() => Request != null ? Services.W(Services.Key(Request.kind, "Report_Call")) : base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Request == null || !(job.targetA.Thing is Building_CommsConsole c) || !c.CanUseCommsNow);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            var talk = ToilMaker.MakeToil("ServiceCall");
            talk.defaultCompleteMode = ToilCompleteMode.Delay;
            talk.defaultDuration = 450;
            talk.handlingFacing = true;
            talk.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(job.targetA);
            talk.WithProgressBarToilDelay(TargetIndex.A);
            yield return talk;
            var done = ToilMaker.MakeToil("ServiceCallMade");
            done.initAction = () =>
            {
                try
                {
                    var r = Request;
                    if (r != null) Services.WordOut(r, pawn);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("services: the call made", e);
                }
            };
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }
    }
}
