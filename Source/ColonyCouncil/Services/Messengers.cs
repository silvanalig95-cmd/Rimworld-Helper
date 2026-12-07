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
    /// A messenger (docs/hired-work.md, "The world and goods"): one of a people's runners, heralds or couriers comes to the
    /// gate and carries, straight and hard, what the post would carry slower or not at all: the colony's letters waiting in
    /// its mailbag (Post/Outbox.cs: taken as any carrier takes them, on the road from when they leave the map, at their haste
    /// and with no relay, to a town out of the post's reach too); the word of one of the colony's open requests to the peoples
    /// its own word did not reach (they answer as to the colony's own, Services.WordOut); or a warning to a friendly people of
    /// an enemy of theirs near the colony (their goodwill, and their memory of it). The road has its risks: now and then they
    /// are held up a couple of days, and rarely lost with what they carry (the letters lost with them, nothing owed). Paid
    /// for the trip when it is done.
    /// </summary>
    public static class Messengers
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        // ================= What they carry =================

        /// <summary>The colony's letters a messenger may take: in the mailbag (not still in the writer's hand, not kept for the colony's own rider).</summary>
        public static List<NeighbourLetter> Takeable(Map home) =>
            Outbox.Waiting(home).Where(l => l != null && PostMath.MayTake(l.stage == LetterStage.Outbox, l.bringing, l.ownRider) && Outbox.TownOf(l, out _) != null).ToList();

        /// <summary>The colony's open requests whose word a messenger may carry further (not a messenger's own, the word already out).</summary>
        public static List<ServiceRequest> Requests(Map home) =>
            Book?.requests.Where(r => r != null && r.home == home && r.stage == RequestStage.Open && !r.unasked && r.kind != HiredWork.Messenger).ToList() ?? new List<ServiceRequest>();

        /// <summary>A people's enemies with a town or a camp near the colony (what a warning may be about).</summary>
        public static List<Faction> Enemies(Map home, Faction warned)
        {
            var list = new List<Faction>();
            if (home == null || warned == null) return list;
            foreach (var o in Find.WorldObjects.AllWorldObjects)
            {
                var f = o?.Faction;
                if (f == null || f.IsPlayer || f == warned || f.Hidden || f.defeated || list.Contains(f) || !f.HostileTo(warned)) continue;
                if (!(o is Settlement) && !(o is Site)) continue;
                if (LivingEvents.Distance(home.Tile, o.Tile) > ServiceMath.WarnNearTiles) continue;
                list.Add(f);
            }
            return list;
        }

        /// <summary>The last time a hired messenger brought a warning to this people (-1 never), from the contracts the book keeps.</summary>
        public static int LastWarned(Faction f)
        {
            int last = -1;
            if (f == null || Book == null) return last;
            foreach (var c in Book.contracts)
                if (c != null && c.kind == HiredWork.Messenger && c.work != null && c.work.message == MessageErrand.Warning && c.work.townPeople == f && c.came >= 0)
                    last = Mathf.Max(last, c.came);
            return last;
        }

        /// <summary>A live messenger carrying this request's word further.</summary>
        public static bool Carrying(ServiceRequest r) =>
            r != null && (Book?.contracts.Any(c => c != null && c.Live && c.kind == HiredWork.Messenger && c.work != null && c.work.message == MessageErrand.Word && c.work.requestOf == r.id) ?? false);

        /// <summary>How the people's messengers travel, by their age: a runner, a rider, a courier, a shuttle.</summary>
        public static LetterMeans MeansOf(Faction f) => LetterMath.MeansOf(f != null ? Ages.Of(f) : Ages.Ours);

        /// <summary>
        /// The days a messenger of this people takes for the errand, at their haste: to the farthest letter's town, a request's
        /// word carried round the region, the warned people's nearest town.
        /// </summary>
        public static float TripDays(Map home, WorkOrder w, Faction f)
        {
            if (home == null || w == null) return 1f;
            var means = MeansOf(f);
            switch (w.message)
            {
                case MessageErrand.Word:
                    return ServiceMath.MessengerWordDays;
                case MessageErrand.Warning:
                {
                    var town = WorldSituationWorker.NearestTown(w.townPeople, home);
                    return HiredWorldMath.MessengerDays(LetterMath.LegDays(town != null ? WorldSituationWorker.Distance(home, town) : 20f, means));
                }
                default:
                {
                    float most = 0.5f;
                    foreach (int id in w.letters)
                    {
                        var town = Outbox.TownOf(NeighbourLetters.Get(id), out _);
                        if (town != null) most = Mathf.Max(most, LetterMath.LegDays(LivingEvents.Distance(home.Tile, town.Tile), means));
                    }
                    return HiredWorldMath.MessengerDays(most);
                }
            }
        }

        /// <summary>Why the errand can't be taken on now, or null: the letters gone from the mailbag, the request closed, the warned people at war with the colony.</summary>
        public static string WhyNot(Map home, WorkOrder w)
        {
            if (w == null) return W("CC_Far_Why_NoErrand");
            switch (w.message)
            {
                case MessageErrand.Word:
                {
                    var r = Book?.Request(w.requestOf);
                    return r != null && r.stage == RequestStage.Open ? null : W("CC_Far_Why_RequestClosed");
                }
                case MessageErrand.Warning:
                    if (w.townPeople == null || w.townPeople.defeated || w.townPeople.HostileTo(Faction.OfPlayer)) return W("CC_Far_Why_WarnGone");
                    return HiredWorldMath.MayWarn(LastWarned(w.townPeople), Now) ? null : W("CC_Far_Why_WarnedLately", Services.People(w.townPeople).Named("PEOPLE"));
                default:
                    return w.letters.Any(id => Takeable(home).Any(l => l.id == id)) ? null : W("CC_Far_Why_NoLetters");
            }
        }

        // ================= They come =================

        /// <summary>
        /// Their messenger comes to the gate (seen on the map, a short stop) and sets out with the errand: the letters taken from
        /// the mailbag as any carrier takes them, then on the road at their haste. The road's luck is cast as they go: held up,
        /// or lost.
        /// </summary>
        public static void Arrive(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            int now = Now;
            if (WhyNot(home, w) is string why)
            {
                // Nothing left to carry: they turn back at the gate, owed nothing.
                WorldHire.End(c, HireEnd.Gone, W("CC_Far_Messenger_Nothing", Services.People(f).Named("PEOPLE"), why.Named("WHY")));
                return;
            }
            var pawns = WorldHire.AtTheGate(c, 1, 1f, LetterSpot(home), false);
            var by = pawns.FirstOrDefault();
            if (by != null) Speech.Say(by, W("CC_Far_Line_Messenger_" + w.message));
            float days = TripDays(home, w, f);
            bool winter = WorldHire.Winter(home);
            w.delayed = Rand.Chance(HiredWorldMath.MessengerDelayChance(days, winter));
            w.lostOnRoad = Rand.Chance(HiredWorldMath.MessengerLossChance(days, winter));
            if (w.delayed) days += ServiceMath.MessengerDelayDays;
            if (w.message == MessageErrand.Letters) Take(c, by, days);
            w.away = now;
            w.back = now + Mathf.RoundToInt(days * GenDate.TicksPerDay);
            c.stage = DealStage.Running;
            c.came = now;
            Inbox.Dirty();
            // apart: told as they set out; they come to the gate first, seen on the map.
            Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Far_Messenger_SetOut_" + w.message, WorldHire.Who(HiredWork.Messenger, w.age, 1).Named("WHO"),
                Services.People(f).Named("PEOPLE"), w.letters.Count.Named("COUNT"), (w.townName ?? "?").Named("TOWN"), Services.People(w.townPeople).Named("WARNED")),
                by != null ? new LookTargets(by) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>Where their messenger stops: the mailbag when there are letters to take, else the gate.</summary>
        private static IntVec3? LetterSpot(Map home)
        {
            var spot = Outbox.Spot(home);
            return spot.IsValid ? spot : (IntVec3?)null;
        }

        /// <summary>
        /// The letters taken (Outbox.Carried, as any carrier takes them; on the road once the messenger is off the map), at the
        /// messenger's haste and straight there, the reply's days as the town's; held up, the days more; lost, they will not
        /// arrive (the letters are given up when the messenger's days are over).
        /// </summary>
        private static void Take(ServiceContract c, Pawn by, float days)
        {
            var w = c.work;
            var home = c.home;
            var means = MeansOf(c.people);
            var carrier = new MailCarrier
            {
                kind = PostCarrier.Messengers, people = c.people, map = home, means = means,
                name = W("CC_Far_Messenger_Name", WorldHire.Who(HiredWork.Messenger, w.age, 1).Named("WHO"), Services.People(c.people).Named("PEOPLE"))
            };
            var takeable = Takeable(home);
            var taken = new List<int>();
            foreach (int id in w.letters)
            {
                var l = takeable.FirstOrDefault(x => x.id == id);
                if (l == null) continue;
                try
                {
                    Outbox.Carried(l, carrier, by);
                    var town = Outbox.TownOf(l, out _);
                    if (l.stage != LetterStage.Travelling || town == null) continue;
                    int reply = Mathf.Max(0, l.due - Now - Mathf.RoundToInt(l.backDays * GenDate.TicksPerDay));
                    float there = HiredWorldMath.MessengerDays(LetterMath.LegDays(LivingEvents.Distance(home.Tile, town.Tile), means));
                    l.relayName = null;
                    l.backDays = there;
                    l.due = w.lostOnRoad ? Now + 120 * GenDate.TicksPerDay : Now + Mathf.RoundToInt((there + (w.delayed ? ServiceMath.MessengerDelayDays : 0f)) * GenDate.TicksPerDay) + reply;
                    taken.Add(id);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("messenger: a letter taken", e);
                }
            }
            w.letters = taken;
            NotableBook.Changed();
        }

        // ================= Back =================

        /// <summary>
        /// Their days are over: lost on the road (the letters with them given up; nothing owed), or the errand done: the letters
        /// at their towns, the request's word with peoples further off (their answers come as to the colony's own), the warning
        /// heard (the people's goodwill, and their memory of it). Paid for the trip.
        /// </summary>
        public static void Back(ServiceContract c)
        {
            var w = c.work;
            var home = c.home;
            var f = c.people;
            if (w.lostOnRoad)
            {
                foreach (int id in w.letters)
                {
                    var l = NeighbourLetters.Get(id);
                    if (l != null && l.Open && l.stage == LetterStage.Travelling) NeighbourLetters.Cancel(l, "CC_Far_Letter_Lost");
                }
                WorldHire.End(c, HireEnd.Gone, W("CC_Far_Messenger_Lost_" + w.message, Services.People(f).Named("PEOPLE"), WorldHire.Who(HiredWork.Messenger, w.age, 1).Named("WHO"),
                    Services.People(w.townPeople).Named("WARNED")), true, null, LetterDefOf.NegativeEvent);
                return;
            }
            string done;
            switch (w.message)
            {
                case MessageErrand.Word:
                {
                    var r = Book?.Request(w.requestOf);
                    int more = Further(r);
                    done = more < 0 ? W("CC_Far_Messenger_Done_WordSettled", (r?.about ?? "?").Named("ABOUT"))
                        : W(more > 0 ? "CC_Far_Messenger_Done_Word" : "CC_Far_Messenger_Done_WordNobody", (r?.about ?? "?").Named("ABOUT"), more.Named("COUNT"));
                    break;
                }
                case MessageErrand.Warning:
                {
                    var to = w.townPeople;
                    if (to != null && !to.defeated && !to.HostileTo(Faction.OfPlayer) && to.HasGoodwill)
                    {
                        WorldSituationWorker.Goodwill(to, HiredWorldMath.WarnGoodwill(Allies.IsAlly(to)), GoodwillWhy.Gift);
                        FactionMemory.Note(to, "warned", w.enemy != null ? Services.People(w.enemy) : null);
                    }
                    done = W("CC_Far_Messenger_Done_Warning", Services.People(to).Named("WARNED"), Services.People(w.enemy).Named("ENEMY"));
                    break;
                }
                default:
                    done = W("CC_Far_Messenger_Done_Letters", w.letters.Count.Named("COUNT"));
                    break;
            }
            int owed = Mathf.Max(0, Hired.Payment(c) - c.paid);
            int paid = owed > 0 ? Services.Pay(c, owed, out _) : 0;
            string coin = Services.Coin(c.pay, paid, c.goods, paid);
            string text = W("CC_Far_Messenger_Done", Services.People(f).Named("PEOPLE"), WorldHire.Who(HiredWork.Messenger, w.age, 1).Named("WHO"), done.Named("DONE"))
                          + (w.delayed ? " " + W("CC_Far_Messenger_WasDelayed") : "");
            if (paid > 0) text += " " + Hired.W(Couriers.On ? "CC_Hire_PaidCourier" : "CC_Hire_PaidNow", coin.Named("PAID"));
            WorldHire.End(c, HireEnd.Done, text, paid >= owed);
        }

        /// <summary>
        /// A request's word carried further (Services.WordOut's offers again): only to the peoples its own word did not reach,
        /// within the messenger's road, who have not answered; the request open some days more for them. The number of new
        /// answers to come, or -1 when the request is no longer open.
        /// </summary>
        public static int Further(ServiceRequest r)
        {
            if (r == null || r.stage != RequestStage.Open) return -1;
            int before = r.offers.Count;
            r.furtherNow = true;
            r.wordOut = Now;
            try
            {
                if (r.kind == HiredWork.Bounty) Bounties.Offers(r);
                // The colony's own people offered out: the peoples further off who would take them on (Services/Lend.cs).
                else if (r.kind == HiredWork.Lend) Lend.Offers(r);
                else if (HandsMath.IsHands(r.kind)) Hands.Offers(r);
                else if (HiredWorldMath.IsWorld(r.kind)) WorldHire.Offers(r);
                else Hired.Offers(r);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("messenger: a request's word further", e);
            }
            finally
            {
                r.furtherNow = false;
            }
            Inbox.Dirty();
            return r.offers.Count - before;
        }
    }
}
