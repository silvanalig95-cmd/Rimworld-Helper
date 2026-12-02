using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// The stranger joins the colony: a visitor who stays, a prisoner won over, a wild animal that follows A home. A
    /// Hospitality guest joins too: the council's answer overrides the guest tab (the player, 12 November 2026: "i need to
    /// be able to join despite hospitality, events like these should always override"), taken in by Hospitality's own
    /// recruiting so its guest state is closed as its Recruit button closes it (GuestWill.RecruitNow, with no goodwill price
    /// of its own: the event's own effects carry what the guest's people think of it).
    /// </summary>
    public class DilemmaEffect_Recruit : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (x == null || x.Dead || !x.Spawned || x.Faction == Faction.OfPlayer || (x.Downed && x.RaceProps.Humanlike)) return;
            sheet.Add(ImpactKind.People, 1, (x.RaceProps.Humanlike ? "CC_Impact_Join" : "CC_Impact_JoinAnimal").Translate(x.LabelShort).Resolve(), "CC_Impact_JoinBrief".Translate(x.LabelShort).Resolve(), "join|" + x.thingIDNumber);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx.stranger == null || ctx.stranger.Dead || !ctx.stranger.Spawned) return "CC_Stranger_Gone".Translate(ctx.stranger?.LabelShort ?? "?").ToString();
            return null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx.stranger;
            if (x == null || x.Dead || !x.Spawned || x.Faction == Faction.OfPlayer) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            var recruiter = ctx.a != null && !ctx.a.Dead ? ctx.a : ctx.Colonists.FirstOrDefault();
            if (recruiter == null) return;
            if (x.Downed && x.RaceProps.Humanlike) return;
            // A Hospitality guest: through its own recruiting first; where that can't be found, out of its guests' lord and
            // in as anyone else.
            if (Strangers.IsHospitalityGuest(x))
            {
                if (GuestWill.RecruitNow(x, 0, false)) return;
                x.GetLord()?.Notify_PawnLost(x, PawnLostCondition.ChangedFaction);
            }
            if (x.Faction != Faction.OfPlayer) InteractionWorker_RecruitAttempt.DoRecruit(recruiter, x, true);
        }
    }

    /// <summary>
    /// The visitors pay the colony {COUNT} silver (times <see cref="factor"/>): set down by whoever of them is here, X or
    /// those who came with the event; else their people's courier brings it.
    /// </summary>
    public class DilemmaEffect_Paid : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            int n = Mathf.RoundToInt((ctx?.count ?? 0) * factor);
            if (ctx?.map != null && n > 0) sheet.Silver(n);
        }

        public float factor = 1f;

        public override void Apply(DilemmaContext ctx)
        {
            int n = Mathf.RoundToInt(ctx.count * factor);
            if (ctx.map == null || n <= 0) return;
            var by = new[] { ctx.stranger }.Concat((ctx as HappeningContext)?.group ?? new List<Pawn>()).FirstOrDefault(p => p != null && !p.Dead && p.Spawned && p.Map == ctx.map);
            // together: set down by the one of them who is here.
            Couriers.Hand(ThingDefOf.Silver, n, ctx.map, by?.Position ?? IntVec3.Invalid, Couriers.PeopleOf(ctx), by);
        }
    }

    /// <summary>The stranger's group leaves the map now (thrown out, or sent on their way with thanks).</summary>
    public class DilemmaEffect_SendAway : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx == null ? null : Whom(ctx, ofGroup);
            if (x == null || x.Dead || !x.Spawned || x.Faction == null || x.Faction.IsPlayer || x.IsPrisoner) return;
            sheet.Add(ImpactKind.People, 0, "CC_Impact_SendAway".Translate(x.LabelShort).Resolve(), "CC_Impact_SendAwayBrief".Translate(x.LabelShort).Resolve());
            // A challenger turned away: the colony's champion, if proud or hot-tempered, takes it to heart (Diplomacy/Nature.cs).
            if (Challenge(ctx) is Pawn champion) Nature.ImpactRefused(sheet, champion);
        }

        /// <summary>The colony's champion, there to see it, when the one sent away came with a challenge (a travelling champion, a rematch), else null.</summary>
        private Pawn Challenge(DilemmaContext ctx) => !ofGroup && ctx is HappeningContext h && h.contest && Nature.There(h.a, ctx.map) ? h.a : null;

        /// <summary>Walked back to the road: they set off when the answer's visit to them starts, the visitor beside them.</summary>
        public bool walked;
        /// <summary>The ones who came with the event (a story's pilgrims), not X.</summary>
        public bool ofGroup;

        private static Pawn Whom(DilemmaContext ctx, bool group) =>
            group ? (ctx as HappeningContext)?.group.FirstOrDefault(g => g != null && g.Spawned && g.Map == ctx.map) : ctx.stranger;

        /// <summary>
        /// Hospitality's guests leave when their visit ends, not when the council says: the answer can't be given. Nor for one a
        /// quest of the game's holds (<see cref="OfQuest"/>).
        /// </summary>
        public override string Unavailable(DilemmaContext ctx)
        {
            var x = Whom(ctx, ofGroup);
            if (x != null && !x.Dead && x.Spawned && Strangers.IsHospitalityGuest(x)) return "CC_Stranger_HospitalitySendAway".Translate(x.LabelShort).ToString();
            if (x != null && !x.Dead && x.Spawned && OfQuest(x)) return "CC_ROE_QuestSendAway".Translate(x.Named("PAWN")).Resolve();
            return null;
        }

        /// <summary>
        /// One a quest of the game's holds, or whose group is a quest's: their quest ends their stay, and sending them off in a group
        /// of Rimfolk's would take them out of the quest's own (the review of the open ends).
        /// </summary>
        public static bool OfQuest(Pawn x) => x != null && (QuestUtility.IsReservedByQuestOrQuestBeingGenerated(x) || !(x.GetLord()?.questTags).NullOrEmpty());

        public override void Apply(DilemmaContext ctx)
        {
            var x = Whom(ctx, ofGroup);
            if (x == null || x.Dead || !x.Spawned || x.Faction == null || x.Faction.IsPlayer || x.IsPrisoner) return;
            // A challenge turned down, the challenger still here to be sent away (as the answer's sheet says): the champion who
            // would have faced it takes it to heart, if proud or hot-tempered (Diplomacy/Nature.cs).
            if (Challenge(ctx) is Pawn champion) Nature.Felt(champion, NatureAct.RefusedChallenge, ctx.faction, ctx.stranger?.LabelShort);
            // With a visit to them the answer set going, they go when it's over, or (walked back to the road) set off when it
            // starts with the visitor beside them (PlayOut/PlayDepart.cs).
            if (PlayDepart.HoldSendAway(x, walked)) return;
            Send(x);
        }

        /// <summary>They and their people set off for the edge of the map now.</summary>
        public static void Send(Pawn x)
        {
            if (x == null || x.Dead || !x.Spawned || x.Faction == null || x.Faction.IsPlayer || x.IsPrisoner) return;
            var map = x.Map;
            var lord = x.GetLord();
            // Hospitality runs its own visits; leave its guests to it rather than break its bookkeeping. A quest's people are left
            // to their quest the same way.
            if (lord?.LordJob != null && lord.LordJob.GetType().Namespace == "Hospitality") return;
            if (OfQuest(x)) return;
            var group = (lord != null ? lord.ownedPawns.ToList() : new List<Pawn> { x }).Where(p => p.Spawned && !p.Dead && !p.Downed).ToList();
            if (group.Count == 0) return;
            if (lord != null) map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(x.Faction, new LordJob_ExitMapBest(Pace.Errand, false, true), map, group);
        }
    }

    /// <summary>Sets what the wardens do with the prisoner: Release, Execution, ReduceResistance, AttemptRecruit...</summary>
    public class DilemmaEffect_PrisonerOrder : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (mode == null || x == null || x.Dead || !x.IsPrisonerOfColony) return;
            sheet.Add(ImpactKind.People, 0, "CC_Impact_PrisonerOrder".Translate(x.LabelShort, mode.label).Resolve(), "CC_Impact_PrisonerOrderBrief".Translate(mode.label).Resolve());
        }

        public PrisonerInteractionModeDef mode;

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx.stranger;
            if (mode == null || x == null || x.Dead || !x.IsPrisonerOfColony || x.guest == null) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            x.guest.SetExclusiveInteraction(mode);
        }
    }

    /// <summary>Changes the prisoner's resistance to recruitment (and will, for enslaving). Negative softens them.</summary>
    public class DilemmaEffect_Resistance : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (x?.guest == null || x.Dead || !x.IsPrisonerOfColony) return;
            if (resistance != 0f) sheet.Add(ImpactKind.People, resistance < 0f ? 1 : -1, "CC_Impact_Resistance".Translate(x.LabelShort, ImpactMath.Signed(resistance)).Resolve(),
                "CC_Impact_ResistanceBrief".Translate(ImpactMath.Signed(resistance)).Resolve());
            if (will != 0f) sheet.Add(ImpactKind.People, will < 0f ? 1 : -1, "CC_Impact_Will".Translate(x.LabelShort, ImpactMath.Signed(will)).Resolve());
        }

        public float resistance;
        public float will;

        public override void Apply(DilemmaContext ctx)
        {
            var g = ctx.stranger?.guest;
            if (g == null || ctx.stranger.Dead || !ctx.stranger.IsPrisonerOfColony) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            g.resistance = Mathf.Max(0f, g.resistance + resistance);
            g.will = Mathf.Max(0f, g.will + will);
        }
    }

    /// <summary>A ends the stranger's life: a mercy for a dying enemy, or not.</summary>
    public class DilemmaEffect_EndIt : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (x == null || x.Dead || !x.Spawned) return;
            sheet.Add(ImpactKind.People, 0, "CC_Impact_EndIt".Translate(x.LabelShort).Resolve(), "CC_Impact_EndItBrief".Translate(x.LabelShort).Resolve());
        }

        /// <summary>A does it, so A must be here and able: on the map, up and in their right mind (the words have them kneel beside them).</summary>
        public override string Unavailable(DilemmaContext ctx)
        {
            var a = ctx?.a;
            var x = ctx?.stranger;
            if (x == null || x.Dead || !x.Spawned) return "CC_Stranger_Gone".Translate(x?.LabelShort ?? "?").ToString();
            if (a == null || !x.RaceProps.Humanlike) return null;
            if (a.Dead || !a.Spawned || a.Map != x.Map) return "CC_Stranger_Away".Translate(a.LabelShort).ToString();
            if (a.Downed || a.InMentalState) return "CC_VisR7_NotAble".Translate(a.LabelShort).ToString();
            return null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx.stranger;
            if (x == null || x.Dead || !x.Spawned) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            var a = ctx.a;
            if (a == null || !x.RaceProps.Humanlike)
            {
                x.Kill(null);
                return;
            }
            if (a.Dead || !a.Spawned || a.Map != x.Map || a.Downed || a.InMentalState) return;
            // Beside them: done there and then, as the words tell. Further off, A walks over and does it on the map (the game's
            // own attack on one lying down, the council's answer being the order), not from across the field.
            if (a.Position.InHorDistOf(x.Position, VisitorReviewMath.BesideCells))
            {
                ExecutionUtility.DoExecutionByCut(a, x, 8, true);
                return;
            }
            if (!a.CanReach(x, PathEndMode.Touch, Danger.Deadly)) return;
            var job = JobMaker.MakeJob(JobDefOf.AttackMelee, x);
            job.killIncappedTarget = true;
            a.jobs?.TryTakeOrderedJob(job, JobTag.Misc, false);
        }
    }

    /// <summary>A carries the downed stranger to a prisoner bed (if there's one free).</summary>
    public class DilemmaEffect_Capture : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            var a = ctx?.a;
            if (x == null || a == null || x.Dead || !x.Spawned || !x.Downed || !a.Spawned) return;
            sheet.Play("CC_Impact_Capture".Translate(a.LabelShort, x.LabelShort).Resolve(), "CC_Impact_CaptureBrief".Translate(x.LabelShort).Resolve());
        }

        /// <summary>A carries them, so A must be here and able: on the map, up and in their right mind.</summary>
        public override string Unavailable(DilemmaContext ctx)
        {
            var a = ctx?.a;
            var x = ctx?.stranger;
            if (x == null || x.Dead || !x.Spawned) return "CC_Stranger_Gone".Translate(x?.LabelShort ?? "?").ToString();
            if (a == null) return null;
            if (a.Dead || !a.Spawned || a.Map != x.Map) return "CC_Stranger_Away".Translate(a.LabelShort).ToString();
            if (a.Downed || a.InMentalState) return "CC_VisR7_NotAble".Translate(a.LabelShort).ToString();
            return null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx.stranger;
            var a = ctx.a;
            // Never an order to one in a mental break: the council's answer waits on them being themselves (Unavailable).
            if (x == null || a == null || x.Dead || !x.Spawned || !x.Downed || !a.Spawned || a.Downed || a.InMentalState || a.Map != x.Map) return;
            var bed = RestUtility.FindBedFor(x, a, false, false, GuestStatus.Prisoner);
            if (bed == null)
            {
                Messages.Message("CC_Stranger_NoPrisonBed".Translate(a.Named("PAWN"), x.Named("X")).Resolve(), x, MessageTypeDefOf.RejectInput, false);
                return;
            }
            var job = JobMaker.MakeJob(JobDefOf.Capture, x, bed);
            job.count = 1;
            a.jobs?.TryTakeOrderedJob(job, JobTag.Misc, false);
        }
    }

    /// <summary>Marks the animal for hunting or taming.</summary>
    public class DilemmaEffect_Designate : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = ctx?.stranger;
            if (designation == null || x == null || x.Dead || !x.Spawned || x.Map.designationManager.DesignationOn(x) != null) return;
            sheet.Play("CC_Impact_Designate".Translate(x.LabelShort, designation.label).Resolve(), "CC_Impact_DesignateBrief".Translate(x.LabelShort, designation.label).Resolve());
        }

        public DesignationDef designation;

        /// <summary>
        /// An animal the game won't let anyone tame (too wild, a mod's beast no hand can tame, already someone's) can't be marked
        /// for taming, as the events' own taming answers read it (the review of the open ends: it was marked and never taken).
        /// </summary>
        public override string Unavailable(DilemmaContext ctx)
        {
            var x = ctx?.stranger;
            if (designation != DesignationDefOf.Tame || x == null || x.Dead || !x.Spawned) return null;
            return TameUtility.CanTame(x) ? null : "Rimfolk_Evt_CantTame".Translate(x.KindLabel).ToString();
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = ctx.stranger;
            if (designation == null || x == null || x.Dead || !x.Spawned) return;
            if (designation == DesignationDefOf.Tame && !TameUtility.CanTame(x)) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            var dm = x.Map.designationManager;
            if (dm.DesignationOn(x) != null) return;
            dm.AddDesignation(new Designation(x, designation));
        }
    }

    /// <summary>A's secret comes out (told by the stranger: a visitor who knew them before).</summary>
    public class DilemmaEffect_RevealSecret : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var s = CouncilGameComponent.Instance?.secrets.Of(ctx?.a);
            if (s == null || s.revealed) return;
            sheet.Add(ImpactKind.Other, -1, "CC_Impact_Reveal".Translate(ctx.a.LabelShort).Resolve(), "CC_Impact_RevealBrief".Translate(ctx.a.LabelShort).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var comp = CouncilGameComponent.Instance;
            // apart: the answer to a stranger's question, told in its letter.
            var s = comp?.secrets.Of(ctx.a);
            if (s == null || s.revealed) return;
            if (chance < 1f && !Rand.Chance(chance)) return;
            comp.secrets.Reveal(comp, s, null);
        }
    }

    /// <summary>A sells the heirloom they carry to the stranger (a trader) for its worth in silver, times a factor.</summary>
    public class DilemmaEffect_SellHeirloom : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var h = CouncilGameComponent.Instance?.legacy.HeirloomCarriedBy(ctx?.a);
            if (h?.thing == null || h.thing.Destroyed) return;
            sheet.Goods(-1, h.thing.LabelNoCount, 1, "heirloom");
            sheet.Silver(Mathf.Max(1, Mathf.RoundToInt(h.thing.MarketValue * priceFactor)));
        }

        public float priceFactor = 1.5f;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx.stranger == null || ctx.stranger.Dead || !ctx.stranger.Spawned || ctx.stranger.Map != ctx.map)
                return "CC_Stranger_Gone".Translate(ctx.stranger?.LabelShort ?? "?").ToString();
            if (ctx.a == null || !ctx.a.Spawned || ctx.a.Map != ctx.map) return "CC_Stranger_Away".Translate(ctx.a?.LabelShort ?? "?").ToString();
            return CouncilGameComponent.Instance?.legacy.HeirloomCarriedBy(ctx.a) == null ? "CC_Stranger_NoHeirloom".Translate(ctx.a?.LabelShort ?? "?").ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var comp = CouncilGameComponent.Instance;
            var a = ctx.a;
            var h = comp?.legacy.HeirloomCarriedBy(a);
            if (h?.thing == null || h.thing.Destroyed || a == null || !a.Spawned || ctx.stranger == null || !ctx.stranger.Spawned) return;
            var thing = h.thing;
            int price = Mathf.Max(1, Mathf.RoundToInt(thing.MarketValue * priceFactor));
            comp.legacy.Forget(h);
            if (thing is ThingWithComps eq && a.equipment?.Primary == eq) a.equipment.Remove(eq);
            else if (thing is Apparel ap && (a.apparel?.WornApparel.Contains(ap) ?? false)) a.apparel.Remove(ap);
            else a.inventory?.innerContainer?.Remove(thing);
            var buyer = ctx.stranger;
            if (buyer?.inventory?.innerContainer == null || buyer.Dead || !buyer.inventory.innerContainer.TryAdd(thing)) thing.Destroy();
            // The buyer counts the silver out in person (Couriers/: with a word), or it's left by the seller, as before.
            var map = a.MapHeld ?? ctx.map;
            if (!Couriers.Deliver(map, Couriers.Make(ThingDefOf.Silver, price), buyer?.Faction, a.PositionHeld, buyer))
            {
                int left = price;
                while (left > 0)
                {
                    var silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = Mathf.Min(left, ThingDefOf.Silver.stackLimit);
                    left -= silver.stackCount;
                    GenPlace.TryPlaceThing(silver, a.PositionHeld, map, ThingPlaceMode.Near);
                }
            }
            ctx.count = price;
        }
    }

    /// <summary>A's animal goes with the stranger: given or sold to a visitor, it leaves with their group.</summary>
    public class DilemmaEffect_GivePet : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var pet = ctx?.pet;
            if (pet == null || pet.Dead || pet.Faction != Faction.OfPlayer) return;
            var x = ctx.stranger;
            bool goes = x != null && !x.Dead && x.Spawned && x.Faction != null && !x.Faction.IsPlayer;
            sheet.Add(ImpactKind.People, -1, goes ? "CC_Impact_GivePet".Translate(pet.LabelShort, x.LabelShort).Resolve() : "CC_Impact_ReleasePet".Translate(pet.LabelShort).Resolve(),
                "CC_Impact_ReleasePetBrief".Translate(pet.LabelShort).Resolve());
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx.stranger == null || ctx.stranger.Dead || !ctx.stranger.Spawned || ctx.stranger.Map != ctx.map)
                return "CC_Stranger_Gone".Translate(ctx.stranger?.LabelShort ?? "?").ToString();
            if (ctx.pet == null || ctx.pet.Dead || ctx.pet.Faction != Faction.OfPlayer) return "CC_Stranger_PetGone".Translate().ToString();
            // Away with a caravan, or on another of the colony's maps: it can't go with them from here.
            if (!ctx.pet.Spawned || ctx.pet.Map != ctx.stranger.Map) return "CC_VisR7_PetAway".Translate(ctx.pet.LabelShort).ToString();
            return null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var pet = ctx.pet;
            var x = ctx.stranger;
            if (pet == null || pet.Dead || pet.Faction != Faction.OfPlayer) return;
            if (x == null || x.Dead || !x.Spawned || x.Faction == null || x.Faction.IsPlayer)
            {
                // Nobody to take it: it's turned loose instead, and moves on off the land within a few hours.
                if (pet.Spawned) pet.jobs?.StopAll();
                pet.SetFaction(null);
                if (pet.Spawned && pet.mindState != null && !pet.RaceProps.Humanlike)
                    pet.mindState.exitMapAfterTick = Find.TickManager.TicksGame + Rand.Range(GenDate.TicksPerHour, GenDate.TicksPerHour * 4);
                return;
            }
            if (!pet.Spawned || pet.Map != x.Map) return;
            pet.jobs?.StopAll();
            // Out of any group of the colony's (a caravan forming, a gathering) before it goes with theirs.
            Lords.Leave(pet);
            pet.SetFaction(x.Faction);
            var lord = x.GetLord();
            if (lord != null && lord.CanAddPawn(pet))
            {
                lord.AddPawn(pet);
                return;
            }
            // Their group can't take it: it sets off on its own the way they go, never left wandering the colony's land as theirs.
            LordMaker.MakeNewLord(x.Faction, new LordJob_ExitMapBest(Pace.Errand, false, false), x.Map, new List<Pawn> { pet });
        }
    }

    /// <summary>Something a life goal can grow from (a spark: battle, loss, news...) or count (a counter).</summary>
    public class DilemmaEffect_LifeEvent : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            // A spark for a life goal, or a step counted toward one: shown when a goal grows from it.
        }

        public string spark;
        public string counter;

        public override void Apply(DilemmaContext ctx)
        {
            var asp = CouncilGameComponent.Instance?.aspirations;
            if (asp == null) return;
            foreach (var p in Targets(ctx))
            {
                if (!spark.NullOrEmpty()) asp.Notify_Event(p, spark);
                if (!counter.NullOrEmpty()) asp.Notify(p, counter);
            }
        }
    }
}
