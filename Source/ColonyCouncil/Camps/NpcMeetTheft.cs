using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A theft one group lays on another (NPC mind 5): one of a group calls at a camp's fire, and afterwards something of
    /// the camp's is gone from beside it. Seven times in ten the caller really pocketed it on the way out (walked to it and
    /// took it into their pack); else one of the camp's own picked it up and told nobody. Some hours later the camp misses it,
    /// and one of them walks over to the callers' group to accuse the caller to their face; both sides then ask the colony to
    /// judge (ChoiceLetter_NpcMeet). What each carries can be looked at before answering. The colony sides with the camp,
    /// with the accused, or stays out (NpcMeetMath.Judged); the thing goes back by the camp's fire when the thief is made to
    /// give it back, and when it was one of the camp's own it turns up whatever the colony said. Everything is walked and
    /// handed over on the map.
    /// </summary>
    public static class NpcMeetTheft
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>A thing of the camp's worth taking and light enough to pocket: all of the stack at once, worth something but not a fortune.</summary>
        internal static bool Stealable(Thing t)
        {
            if (t == null || !t.Spawned || t is Pawn || t is Corpse || t is Building || !t.def.EverHaulable || t.IsBurning()) return false;
            float worth = t.MarketValue * t.stackCount;
            if (worth < 10f || worth > 300f) return false;
            float mass = t.GetStatValue(StatDefOf.Mass) * t.stackCount;
            return mass <= 20f;
        }

        /// <summary>One of the group, the greedy first, calls at the camp's fire: the call itself (NpcMeet.Call), the theft after it.</summary>
        internal static bool Begin(NpcMeetBook book, NpcMeet.Side guest, NpcMeet.Side host, int now)
        {
            if (host.camp == null) return false;
            var trader = guest.Trader;
            var caller = guest.people.Where(p => NpcMeet.Free(p) && NpcMeet.Grown(p) && p != trader)
                .OrderByDescending(p => (NpcRhythms.TraitsOf(p).greedy ? 2f : 0f) + Rand.Value).FirstOrDefault();
            if (caller == null) return false;
            if (!NpcMeet.Call(book, guest, host, caller, now)) return false;
            book.Add(new NpcMeeting
            {
                kind = MeetKind.Theft, a = guest.key, b = host.key, fa = guest.faction, fb = host.faction, map = host.map, who = caller, started = now,
                truly = NpcMeetMath.TheftTrue(Rand.Range(0, 100)), step = 0
            });
            book.Pair(guest.key, host.key, true).theft = true;
            return true;
        }

        /// <summary>
        /// The call is over (NpcMeet.CallDone): the caller walks over to something of the camp's near the fire and takes it
        /// into their pack, or, when it is not them, one of the camp's own does the same. Nothing to take: it was only a call.
        /// </summary>
        internal static void AfterCall(NpcMeetBook book, NpcMeeting m, NpcMeet.Side host)
        {
            var camp = host?.camp;
            var caller = m.who;
            if (camp == null || caller == null || !caller.Spawned)
            {
                book.meetings.Remove(m);
                return;
            }
            Pawn taker = m.truly ? caller
                : host.people.Where(p => p != camp.leader && p != camp.trader && NpcMeet.Free(p) && NpcMeet.Grown(p)).InRandomOrder().FirstOrDefault();
            var near = taker == null ? null
                : camp.Goods().Where(t => Stealable(t) && t.Position.InHorDistOf(caller.Position, 14f) && taker.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some))
                    .InRandomOrder().FirstOrDefault();
            if (near == null)
            {
                book.meetings.Remove(m);
                return;
            }
            var job = JobMaker.MakeJob(JobDefOf.TakeInventory, near);
            job.count = near.stackCount;
            // apart: one person picks a thing up on their own; nobody else takes part.
            if (taker == caller) caller.jobs.jobQueue.EnqueueFirst(job);
            else taker.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            m.thing = near;
            m.thingDef = near.def;
            m.count = near.stackCount;
            m.owner = m.truly ? null : taker;
            m.step = 1;
            m.next = Now + NpcMeetMath.NoticeHours(Rand.Range(0, 100)) * GenDate.TicksPerHour;
        }

        /// <summary>Whoever has it now, by the truth of it: the caller, or the camp's own.</summary>
        private static Pawn Holder(NpcMeeting m) => m.truly ? m.who : m.owner;

        /// <summary>Its taker is walking over to pick it up (the job at it under way, or next in line after the call).</summary>
        private static bool Taking(NpcMeeting m)
        {
            var h = Holder(m);
            var t = m.thing;
            if (h?.jobs == null || t == null || t.Destroyed || !t.Spawned || !h.Spawned) return false;
            if (h.CurJobDef == JobDefOf.TakeInventory && h.CurJob.targetA.Thing == t) return true;
            return h.jobs.jobQueue.Any(q => q?.job != null && q.job.def == JobDefOf.TakeInventory && q.job.targetA.Thing == t);
        }

        /// <summary>The thing in its holder's pack (its own stack, or merged into one of the same kind), or null when it isn't there.</summary>
        internal static Thing Held(NpcMeeting m)
        {
            var holder = Holder(m);
            if (holder?.inventory == null || m.thingDef == null) return null;
            if (m.thing != null && !m.thing.Destroyed && m.thing.ParentHolder == holder.inventory) return m.thing;
            return holder.inventory.innerContainer.FirstOrDefault(t => t.def == m.thingDef);
        }

        /// <summary>The hour: each step of a theft followed up while both groups are on the land.</summary>
        internal static void Watch(NpcMeetBook book, NpcMeeting m, System.Collections.Generic.List<NpcMeet.Side> sides, int now)
        {
            var accused = NpcMeet.SideOf(sides, m.a);
            var camp = NpcMeet.SideOf(sides, m.b);
            switch (m.step)
            {
                case 0:
                    // The call broke off before it was over: nothing came of it.
                    if (now - m.started > GenDate.TicksPerHour * 3 && m.who?.CurJobDef != NpcMeetDefOf.Rimfolk_NpcCall) book.meetings.Remove(m);
                    return;
                case 1:
                {
                    if (Held(m) == null)
                    {
                        // Still on the way to it: picked up in a moment.
                        if (Taking(m)) return;
                        // Never taken after all (the walk to it broke off), or gone since.
                        book.meetings.Remove(m);
                        return;
                    }
                    if (now < m.next) return;
                    if (camp == null)
                    {
                        book.meetings.Remove(m);
                        return;
                    }
                    if (accused == null)
                    {
                        // The callers left before the camp missed it.
                        if (!m.truly) HandBack(book, m);
                        else
                        {
                            NpcMeet.Relation(m.fa, m.fb, NpcMeetMath.Judged(TheftJudgement.Out, true).between);
                            // apart: the camp finds it gone after the callers have left; nobody else is there.
                            Tell.Message(NewsKind.World, Importance.Notable, m.map, NpcMeet.W("CC_NpcMeet_TheftGone", m.who.Named("PAWN"), Thing(m).Named("THING"),
                                NpcMeet.Words(camp).Named("HOST"), (m.fa?.Name ?? "?").Named("FACTION")).CapitalizeFirst(), new LookTargets(camp.place, m.map), MessageTypeDefOf.NegativeEvent);
                            book.meetings.Remove(m);
                        }
                        return;
                    }
                    var leader = camp.camp?.leader;
                    var accuser = leader != null && camp.people.Contains(leader) && NpcMeet.Free(leader) ? leader
                        : camp.people.Where(p => NpcMeet.Free(p) && NpcMeet.Grown(p) && p != m.owner).InRandomOrder().FirstOrDefault();
                    var suspect = m.who != null && accused.people.Contains(m.who) && NpcMeet.Free(m.who) ? m.who
                        : accused.people.Where(p => NpcMeet.Free(p) && NpcMeet.Grown(p)).InRandomOrder().FirstOrDefault();
                    var cell = suspect == null || accuser == null ? IntVec3.Invalid : NpcMeet.CellNear(m.map, suspect.Position, 1, 2, accuser);
                    if (!cell.IsValid)
                    {
                        if (++m.tries > 4) book.meetings.Remove(m);
                        return;
                    }
                    var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcAccuse, suspect, cell);
                    job.count = NpcMeetMath.AccuseTicks;
                    // together: the accuser walks over to the suspect's group and says it to their face (JobDriver_NpcMeet).
                    accuser.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                    m.other = accuser;
                    m.step = 2;
                    m.tries = 0;
                    return;
                }
                case 2:
                    // The walk over broke off: tried again from the start next hour.
                    if (m.other == null || m.other.CurJobDef != NpcMeetDefOf.Rimfolk_NpcAccuse)
                    {
                        m.step = 1;
                        m.next = now;
                        if (++m.tries > 3) book.meetings.Remove(m);
                    }
                    return;
                case 3:
                    // No word from the colony within the day, or one of the groups gone: they settle it themselves.
                    if (accused == null || camp == null || now - m.next > GenDate.TicksPerDay) Judge(book, m, TheftJudgement.Out);
                    return;
                case 4:
                {
                    var giver = Holder(m);
                    if (giver == null || !giver.Spawned || giver.Dead || Held(m) == null)
                    {
                        book.meetings.Remove(m);
                        return;
                    }
                    if (giver.CurJobDef == NpcMeetDefOf.Rimfolk_NpcHandBack) return;
                    if (++m.tries > 4) book.meetings.Remove(m);
                    else HandBack(book, m);
                    return;
                }
                default:
                    book.meetings.Remove(m);
                    return;
            }
        }

        private static string Thing(NpcMeeting m) => m.thingDef != null ? GenLabel.ThingLabel(m.thingDef, m.thing?.Stuff, Math.Max(1, m.count)) : "?";

        /// <summary>The accuser stands before the suspect: their words, the suspect's answer, and the question to the colony.</summary>
        internal static void AccuserArrived(Pawn accuser, Pawn suspect)
        {
            var book = NpcMeetBook.Instance;
            var m = book?.meetings.FirstOrDefault(x => x.kind == MeetKind.Theft && x.step == 2 && x.other == accuser);
            if (m == null) return;
            NpcMeet.SayTo(accuser, suspect, "accuse");
            NpcMeet.SayTo(suspect, accuser, "deny");
            m.step = 3;
            m.next = Now;
            ChoiceLetter_NpcMeet.AskTheft(m, accuser, suspect, NpcMeet.Words(m.map, m.b, m.fb), Thing(m));
        }

        /// <summary>
        /// The colony's word (or none): each people's goodwill with the colony and with each other (NpcMeetMath.Judged), and
        /// the thing back by the camp's fire when it goes back (the thief made to give it, or the camp's own who had it).
        /// </summary>
        internal static void Judge(NpcMeetBook book, NpcMeeting m, TheftJudgement j)
        {
            if (m == null || m.step >= 4) return;
            m.judgement = j;
            m.step = 4;
            m.tries = 0;
            var (accuser, accused, between) = NpcMeetMath.Judged(j, m.truly);
            NpcMeet.Goodwill(m.fb, accuser, GoodwillWhy.Judged);
            NpcMeet.Goodwill(m.fa, accused, GoodwillWhy.Judged);
            NpcMeet.Relation(m.fa, m.fb, between);
            string host = NpcMeet.Words(m.map, m.b, m.fb);
            string key = j == TheftJudgement.Accuser ? "CC_NpcMeet_SideAccuser" : j == TheftJudgement.Accused ? "CC_NpcMeet_SideAccused" : "CC_NpcMeet_StayedOut";
            // apart: the colony's word is given from afar; what follows is walked on the map (the hand-back).
            Tell.Message(NewsKind.World, Importance.Notable, m.map, NpcMeet.W(key, m.who.Named("PAWN"), host.Named("HOST"), (m.fa?.Name ?? "?").Named("FACTION")).CapitalizeFirst(),
                m.who != null && m.who.Spawned ? new LookTargets(m.who) : LookTargets.Invalid, between < 0 ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
            if (NpcMeetMath.JudgedRightly(j, m.truly)) Thank(m);
            if (NpcMeetMath.GoesBack(j, m.truly)) HandBack(book, m);
            else book.meetings.Remove(m);
        }

        /// <summary>
        /// The colony judged rightly (NpcMeetMath.JudgedRightly; the player's answer, 6 December 2026): one of the wronged group
        /// (the camp's accuser, or the accused themselves, else another of them who is free) walks over to one of the colony's
        /// people with a small gift by their means, as well as the goodwill. A colonist standing still is sought first, so
        /// that the giver finds them where they were.
        /// </summary>
        private static void Thank(NpcMeeting m)
        {
            var map = m.map;
            if (map == null || NpcMeetDefOf.Rimfolk_NpcThank == null) return;
            try
            {
                bool campSide = NpcMeetMath.CampThanks(m.truly);
                var side = NpcMeet.SideOf(NpcMeet.Gather(map, Now), campSide ? m.b : m.a);
                if (side == null || side.faction == null || side.faction.HostileTo(Faction.OfPlayer)) return;
                var first = campSide ? m.other : m.who;
                var holder = Holder(m);
                var giver = first != null && first != holder && side.people.Contains(first) && NpcMeet.Free(first) ? first
                    : side.people.Where(p => p != holder && p != side.Trader && NpcMeet.Free(p) && NpcMeet.Grown(p)).InRandomOrder().FirstOrDefault();
                if (giver == null) return;
                var colonist = map.mapPawns.FreeColonistsSpawned
                    .Where(c => !c.Downed && !c.Drafted && !c.InMentalState && c.Awake() && giver.CanReach(c, PathEndMode.Touch, Danger.Some))
                    .OrderBy(c => c.pather != null && c.pather.Moving ? 1 : 0).ThenBy(c => c.Position.DistanceToSquared(giver.Position)).FirstOrDefault();
                if (colonist == null) return;
                var cell = NpcMeet.CellNear(map, colonist.Position, 1, 2, giver);
                if (!cell.IsValid) return;
                var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcThank, colonist, cell);
                job.count = NpcMeetMath.ThanksTicks;
                // apart: one of the wronged group walks over to a colonist with the gift; what they do there is Thanked.
                giver.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: thanks for a fair word", e);
            }
        }

        /// <summary>
        /// By the colonist: the small gift set down beside them (ThingRoles' gifts from their people's ways, so from the
        /// player's mods too, worth NpcMeetMath.ThanksWorth by their means), a word of thanks, and the message. The colonist
        /// walked on meanwhile: it is set down where they were met.
        /// </summary>
        internal static void Thanked(Pawn giver, Pawn colonist)
        {
            var map = giver?.Map;
            var f = giver?.Faction;
            if (map == null || f == null || f.IsPlayer || f.HostileTo(Faction.OfPlayer)) return;
            var def = ThingRoles.From(ThingRole.Gift, f, map, ThingRoles.Seed("theft thanks", giver)) ?? ThingDefOf.Silver;
            int n = ThingRoles.CountFor(NpcMeetMath.ThanksWorth(Ages.Of(f)), def, 1);
            var gift = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            gift.stackCount = Math.Max(1, Math.Min(n, def.stackLimit));
            string what = GenLabel.ThingLabel(def, gift.Stuff, gift.stackCount);
            bool beside = colonist != null && colonist.Spawned && Together.Can(giver, colonist);
            if (!GenPlace.TryPlaceThing(gift, beside ? colonist.Position : giver.Position, map, ThingPlaceMode.Near, out var placed) || placed == null)
            {
                if (!gift.Destroyed) gift.Destroy();
                return;
            }
            placed.SetForbidden(false, false);
            if (beside) NpcMeet.SayTo(giver, colonist, "thanks");
            if (VisualTouches.On && !QuietWondersFx.Show(map, "QW_Glint", placed.Position.ToVector3Shifted())) FleckMaker.ThrowDustPuff(placed.Position, map, 0.4f);
            string key = beside ? "CC_NpcMeet_Thanks" : "CC_NpcMeet_ThanksLeft";
            // together (beside): the gift handed over to the colonist next to them (Together.Can just above); apart: set down alone.
            Tell.Message(NewsKind.World, Importance.Notable, map, NpcMeet.W(key, giver.Named("PAWN"), (colonist ?? giver).Named("OTHER"), (f.Name ?? "?").Named("FACTION"),
                what.Named("THING")).CapitalizeFirst(), new LookTargets(new Thing[] { giver, placed }), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>Whoever has it walks it back to the camp's fire and puts it down there.</summary>
        private static void HandBack(NpcMeetBook book, NpcMeeting m)
        {
            var giver = Holder(m);
            var camp = CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == m.b);
            if (giver == null || !giver.Spawned || camp == null || !camp.Settled || Held(m) == null)
            {
                book.meetings.Remove(m);
                return;
            }
            m.step = 4;
            var cell = NpcMeet.CellNear(m.map, camp.FireCell, 1, 3, giver);
            if (!cell.IsValid) return;
            var face = camp.leader != null && camp.leader.Spawned ? (LocalTargetInfo)camp.leader : (LocalTargetInfo)camp.FireCell;
            var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcHandBack, face, cell);
            job.count = 120;
            // apart: one person carries the thing back to the camp's fire and puts it down; nobody needs to be there.
            giver.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
        }

        /// <summary>At the camp's fire: the thing put down there, the camp's again, and told.</summary>
        internal static void HandedBack(Pawn giver)
        {
            var book = NpcMeetBook.Instance;
            var m = book?.meetings.FirstOrDefault(x => x.kind == MeetKind.Theft && x.step == 4 && Holder(x) == giver);
            if (m == null) return;
            var held = Held(m);
            book.meetings.Remove(m);
            if (held == null || giver.inventory == null) return;
            int n = Math.Min(Math.Max(1, m.count), held.stackCount);
            if (!giver.inventory.innerContainer.TryDrop(held, giver.Position, giver.Map, ThingPlaceMode.Near, n, out var dropped) || dropped == null) return;
            var camp = CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == m.b);
            camp?.Own(dropped);
            string host = NpcMeet.Words(m.map, m.b, m.fb);
            string key = m.truly ? "CC_NpcMeet_HandedBack" : "CC_NpcMeet_TurnedUp";
            // apart: one person puts the thing down by the camp's fire.
            Tell.Message(NewsKind.World, Importance.Notable, giver.Map, NpcMeet.W(key, giver.Named("PAWN"), dropped.LabelCap.Named("THING"), host.Named("HOST"),
                (giver.Faction?.Name ?? "?").Named("FACTION")).CapitalizeFirst(), new LookTargets(new Thing[] { giver, dropped }), MessageTypeDefOf.NeutralEvent);
        }
    }
}
