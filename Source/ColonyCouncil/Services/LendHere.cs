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
    /// The colony's people hired out on its own map (docs/hired-work.md, "The colony's people for hire"): a camp on the land
    /// whose clothes and gear are worn asks for them to be mended (Lend.Ask). The one the colony sends walks over to the
    /// camp and mends piece by piece, the wearer standing by while it is done (JobDriver_LendMend; the work the game's own
    /// crafting work, so it waits behind what the player put first); each piece is paid as it is done from the wearer's coin
    /// or the camp's (as the camp's hurt pay the colony's doctor, Camps/CampDoctor.cs), the silver set down beside the mender.
    /// It ends when nothing worn is left, at the most pieces asked for, after a day and a half, when the camp leaves or when
    /// the colony calls the mender back. The camp's hurt tended by the colony's doctor count toward the colony's name for
    /// doctors (LendNames.Tended), so that work is not duplicated here.
    /// </summary>
    public static class LendHere
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => Lend.W(key, args);

        private static bool Fits(Camp camp) =>
            camp != null && camp.Active && camp.phase == CampPhase.Living && !camp.Hostile && camp.faction != null && camp.map != null && Lend.Usable(camp.faction);

        /// <summary>The camp a mending is for, while it is there and at peace; null otherwise.</summary>
        public static Camp CampOf(LendTerms t)
        {
            var camp = t == null || t.campId < 0 ? null : CampTracker.Instance?.ById(t.campId);
            return Fits(camp) ? camp : null;
        }

        /// <summary>A wearer's pieces worn enough to mend (apparel and their weapon, what wears with use), the most worn first.</summary>
        public static List<Thing> Worn(Pawn wearer)
        {
            var list = new List<Thing>();
            if (wearer == null) return list;
            var apparel = wearer.apparel?.WornApparel;
            if (apparel != null)
                foreach (var a in apparel)
                    if (a != null && a.def.useHitPoints && a.MaxHitPoints > 0 && a.HitPoints < LendMath.MendBelow * a.MaxHitPoints)
                        list.Add(a);
            var weapon = wearer.equipment?.Primary;
            if (weapon != null && weapon.def.useHitPoints && weapon.MaxHitPoints > 0 && weapon.HitPoints < LendMath.MendBelow * weapon.MaxHitPoints) list.Add(weapon);
            return list.OrderBy(t => t.HitPoints / (float)t.MaxHitPoints).ToList();
        }

        /// <summary>Those of the camp here with something worn, able to stand still for it.</summary>
        public static List<Pawn> Wearers(Camp camp)
        {
            if (!Fits(camp)) return new List<Pawn>();
            return camp.Here.Where(p => p != null && p.RaceProps.Humanlike && !p.Downed && !p.InMentalState && !p.Drafted && Worn(p).Count > 0).ToList();
        }

        /// <summary>The pieces worn among the camp, so many at most.</summary>
        public static int WornCount(Camp camp) => Mathf.Min(LendMath.MendMost, Wearers(camp).Sum(p => Worn(p).Count));

        /// <summary>The live mending this one of the colony was sent to, or null.</summary>
        public static ServiceContract ContractFor(Pawn mender)
        {
            var c = Lend.ContractOf(mender);
            return c != null && c.stage == DealStage.Running && c.lend != null && LendMath.Here(c.lend.work) ? c : null;
        }

        /// <summary>This mender may mend this one's gear now: the one sent to their camp, with something of theirs worn.</summary>
        public static bool CanMend(Pawn mender, Pawn wearer)
        {
            var c = ContractFor(mender);
            var camp = CampOf(c?.lend);
            return camp != null && wearer != null && !wearer.Dead && wearer.Spawned && wearer.Map == mender.Map && camp.Here.Contains(wearer) && !wearer.Downed && !wearer.InMentalState
                   && Worn(wearer).Count > 0 && c.lend.mended < LendMath.MendMost;
        }

        // ================= The ask =================

        /// <summary>A camp on this land at peace that might ask: a few pieces worn among them, nothing asked of them already.</summary>
        public static Camp CampToAsk(Map home, Faction only)
        {
            var b = Book;
            if (b == null) return null;
            var asked = new HashSet<int>();
            foreach (var r in b.requests)
                if (r?.lend != null && r.kind == HiredWork.Lend && r.lend.campId >= 0)
                    asked.Add(r.lend.campId);
            foreach (var c in b.contracts)
                if (c?.lend != null && c.kind == HiredWork.Lend && c.lend.campId >= 0)
                    asked.Add(c.lend.campId);
            var camps = CampTracker.VisitorsAt(home).Where(c => Fits(c) && (only == null || c.faction == only) && !asked.Contains(c.id) && WornCount(c) >= 2).ToList();
            return camps.Count == 0 ? null : camps.RandomElement();
        }

        /// <summary>The camp asks: one hand for a day, paid piece by piece; the price shown is what the worn pieces would come to at the hoped skill.</summary>
        public static ServiceRequest Ask(Map home, Camp camp)
        {
            var b = Book;
            if (b == null || !Fits(camp)) return null;
            var f = camp.faction;
            int age = Peoples.AgeOf(f);
            var t = new LendTerms
            {
                work = LendWork.Mend, danger = LendDanger.Little, days = LendMath.AskDays(LendWork.Mend, 0f), wanted = 1, hoped = LendMath.Hoped(age), campId = camp.id,
                townName = camp.place
            };
            float to = LendMath.MendTo(t.hoped);
            int price = 0, n = 0;
            foreach (var w in Wearers(camp))
                foreach (var piece in Worn(w))
                {
                    if (n++ >= LendMath.MendMost) break;
                    price += LendMath.MendFee(WorthOf(piece), Mathf.Max(0f, to - piece.HitPoints / (float)piece.MaxHitPoints));
                }
            if (price <= 0) return null;
            int now = Now;
            var o = new ServiceOffer { people = f, why = TakerWhy.Peace, at = now, heard = true, silver = price, days = t.days, fighters = 1 };
            var r = new ServiceRequest
            {
                id = b.nextId++, kind = HiredWork.Lend, stage = RequestStage.Open, home = home, to = f, about = Lend.About(t, 1, f), unasked = true, posted = now, wordOut = now,
                lend = t, days = t.days, fighters = 1
            };
            r.offers.Add(o);
            b.requests.Add(r);
            b.lastLendAsk = now;
            Inbox.Dirty();
            ChoiceLetter_LendAsk.Send(r);
            return r;
        }

        /// <summary>A piece's worth as new (its hit points not counted), for the mending fee.</summary>
        public static float WorthOf(Thing piece)
        {
            try
            {
                return piece.GetStatValue(StatDefOf.MarketValueIgnoreHp);
            }
            catch
            {
                return piece?.def?.BaseMarketValue ?? 0f;
            }
        }

        // ================= At it =================

        /// <summary>The mender sent walks over to the camp and starts on the first piece.</summary>
        public static void Start(ServiceContract c)
        {
            var t = c.lend;
            var p = t.went.FirstOrDefault();
            var camp = CampOf(t);
            if (p == null || camp == null || !p.Spawned)
            {
                Finish(c);
                return;
            }
            t.SetFate(0, LendTerms.There);
            t.there = Now;
            int count = WornCount(camp);
            GoTo(p, camp);
            Speech.Say(p, W("CC_Lend_Say_MendStart"));
            // apart: the mender walks over to the camp on the map; the message names only them and the camp's people.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W("CC_Lend_MendStart", p.Named("PAWN"), Services.People(c.people).Named("PEOPLE"), count.Named("COUNT")),
                new LookTargets(p), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>The mender to the next wearer of the camp, as the player's order (they were sent for it).</summary>
        private static bool GoTo(Pawn mender, Camp camp)
        {
            var def = LendDefOf.Rimfolk_LendMend;
            if (def == null || mender?.jobs == null || mender.Drafted) return false;
            var wearer = Wearers(camp).Where(w => CanMend(mender, w) && mender.CanReserveAndReach(w, PathEndMode.Touch, Danger.Some))
                .OrderBy(w => w.Position.DistanceToSquared(mender.Position)).FirstOrDefault();
            if (wearer == null) return false;
            return mender.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, wearer), JobTag.Misc);
        }

        /// <summary>The mending's hour: over when there is nothing more to do there, else an idle mender goes back to it.</summary>
        public static void Hour(ServiceContract c, int now)
        {
            var t = c.lend;
            var p = t.went.FirstOrDefault();
            var camp = CampOf(t);
            bool over = p == null || p.Dead || !p.Spawned || p.Map != c.home || camp == null || t.mended >= LendMath.MendMost || Wearers(camp).Count == 0
                        || now - c.came > LendMath.DayTicks * 3 / 2;
            if (over)
            {
                Finish(c);
                return;
            }
            if (p.CurJobDef != LendDefOf.Rimfolk_LendMend && (p.mindState?.IsIdle ?? false)) GoTo(p, camp);
        }

        /// <summary>
        /// A piece mended (JobDriver_LendMend): its hit points most of the way back by the mender's skill, the fee from the
        /// wearer's coin (the camp's when they have too little) set down beside the mender, what the mender learnt; the
        /// mending ends with the last piece.
        /// </summary>
        public static void Mended(Pawn mender, Pawn wearer)
        {
            var c = ContractFor(mender);
            var t = c?.lend;
            var camp = CampOf(t);
            if (camp == null || wearer == null || mender?.Map == null) return;
            var piece = Worn(wearer).FirstOrDefault();
            if (piece == null) return;
            int skill = Mathf.Max(0, Lend.Level(mender, LendWork.Mend));
            float before = piece.HitPoints / (float)piece.MaxHitPoints;
            float to = LendMath.MendTo(skill);
            if (to <= before + 0.01f) return;
            piece.HitPoints = Mathf.Clamp(Mathf.RoundToInt(to * piece.MaxHitPoints), 1, piece.MaxHitPoints);
            t.mended++;
            int fee = LendMath.MendFee(WorthOf(piece), to - before);
            if (RimMarketStall.SilverIn(wearer) < fee && wearer != camp.trader) camp.CoinFor(wearer);
            int paid = Mathf.Min(fee, RimMarketStall.SilverIn(wearer));
            Thing coin = null;
            if (paid > 0 && wearer.inventory != null)
            {
                wearer.inventory.RemoveCount(ThingDefOf.Silver, paid);
                coin = ThingMaker.MakeThing(ThingDefOf.Silver);
                coin.stackCount = paid;
                GenPlace.TryPlaceThing(coin, mender.Position, mender.Map, ThingPlaceMode.Near);
                c.paid += paid;
            }
            mender.skills?.Learn(SkillDefOf.Crafting, 150f);
            var map = mender.Map;
            if (VisualTouches.On && !QuietWondersFx.Show(map, "QW_Glint", wearer.Position.ToVector3Shifted())) FleckMaker.ThrowDustPuff(wearer.Position, map, 0.4f);
            // together: the job walked the mender to the wearer's side, and the wearer stood by while it was done.
            Notify.Message(W(paid > 0 ? "CC_Lend_Mended" : "CC_Lend_MendedUnpaid", mender.Named("PAWN"), wearer.Named("WEARER"), piece.LabelNoCount.Named("THING"), paid.Named("COUNT")),
                new LookTargets(coin != null && coin.Spawned ? new Thing[] { wearer, coin } : new Thing[] { wearer, mender }), MessageTypeDefOf.NeutralEvent, Importance.Flavor);
            if (t.mended >= LendMath.MendMost || Wearers(camp).Count == 0) Finish(c);
        }

        /// <summary>
        /// The mending is over: how it went by the mender's skill (nothing to say of it when nothing was mended), the colony's
        /// name for mending with that people and a little goodwill, a line in the mender's story, and a word to the colony. A
        /// mender called back counts against the name.
        /// </summary>
        public static void Finish(ServiceContract c)
        {
            var t = c?.lend;
            if (t == null || !c.Live) return;
            var p = t.went.FirstOrDefault();
            var f = c.people;
            bool broken = t.calledBack && Lend.Usable(f);
            int outcome = t.mended == 0 ? (broken ? 0 : -1) : LendMath.Outcome(Lend.Level(p, LendWork.Mend), t.hoped, Rand.Value);
            t.outcome = outcome;
            if (p != null)
            {
                t.SetFate(0, p.Dead ? LendTerms.Lost : broken ? LendTerms.HomeEarly : LendTerms.HomeDone);
                t.SetOutcome(0, outcome);
            }
            try
            {
                if ((outcome >= 0 || broken) && Lend.Usable(f))
                {
                    LendNames.Note(f, LendWork.Mend, Mathf.Max(0, outcome), broken);
                    int gw = LendMath.Goodwill(Mathf.Max(0, outcome), broken) / 2;
                    if (gw != 0 && f.HasGoodwill) WorldSituationWorker.Goodwill(f, gw, gw > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken, false);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: a mending's end", e);
            }
            if (p != null && p.jobs != null && p.CurJobDef == LendDefOf.Rimfolk_LendMend) p.jobs.EndCurrentJob(JobCondition.InterruptForced);
            Services.End(c, broken ? DealStage.Broken : t.mended > 0 ? DealStage.Kept : DealStage.Ended);
            string how = outcome >= 0 ? Lend.OutcomeWord(outcome) : W("CC_Lend_Outcome_None");
            string key = broken ? "CC_Lend_MendEnd_Called" : t.mended > 0 ? "CC_Lend_MendEnd" : "CC_Lend_MendEnd_None";
            string text = W(key, (p?.LabelShort ?? "?").Named("PAWN"), Services.People(f).Named("PEOPLE"), t.mended.Named("COUNT"),
                Services.Coin(ServicePay.Silver, c.paid, null, 0).Named("PAY"), how.Named("HOW"));
            if (p != null && t.mended > 0)
                CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.Life, W("CC_Lend_Chronicle_Mend", p.Named("PAWN"), Services.People(f).Named("PEOPLE"),
                    t.mended.Named("COUNT"), how.Named("HOW")), p));
            // apart: the mending's end, told in a message; the mender is back at the colony's own work.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, text, p != null && p.Spawned ? new LookTargets(p) : LookTargets.Invalid,
                t.mended > 0 && !broken ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
        }
    }

    /// <summary>The colony's mender sent to a camp, at the camp's worn gear (the game's crafting work, high in it).</summary>
    public class WorkGiver_LendMend : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => LendHere.ContractFor(pawn) == null;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            var c = LendHere.ContractFor(pawn);
            var camp = LendHere.CampOf(c?.lend);
            return camp == null ? Enumerable.Empty<Thing>() : LendHere.Wearers(camp).Cast<Thing>();
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            t is Pawn w && LendHere.CanMend(pawn, w) && pawn.CanReserveAndReach(w, PathEndMode.Touch, Danger.Some, 1, -1, null, forced);

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => LendDefOf.Rimfolk_LendMend == null ? null : JobMaker.MakeJob(LendDefOf.Rimfolk_LendMend, t);
    }

    /// <summary>The mender walks to the wearer (target A), who stands by while one piece is mended (LendHere.Mended).</summary>
    public class JobDriver_LendMend : JobDriver
    {
        private Pawn Wearer => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !LendHere.CanMend(pawn, Wearer));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            int ticks = LendMath.MendTicks(Mathf.Max(0, Lend.Level(pawn, LendWork.Mend)));
            var work = ToilMaker.MakeToil("LendMend");
            work.initAction = () =>
            {
                if (Wearer != null) PawnUtility.ForceWait(Wearer, ticks + 60, pawn);
            };
            work.tickIntervalAction = delta =>
            {
                var w = Wearer;
                if (w != null) pawn.rotationTracker.FaceTarget(w);
                pawn.skills?.Learn(SkillDefOf.Crafting, 0.04f * delta);
            };
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = ticks;
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.handlingFacing = true;
            yield return work;
            var done = ToilMaker.MakeToil("LendMendDone");
            done.initAction = () => LendHere.Mended(pawn, Wearer);
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }
    }

    [DefOf]
    public static class LendDefOf
    {
        public static JobDef Rimfolk_LendMend;
        public static LetterDef Rimfolk_LendAskLetter;

        static LendDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(LendDefOf));
        }
    }
}
