using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Escorts for a caravan or an expedition (docs/hired-work.md): hired fighters walk in and wait at the gate for the
    /// colony's next caravan, go with it and come back with it, paid when back by the days away (a part if it went badly).
    ///
    /// How they travel: the game's caravans carry only the colony's own (its people, prisoners, slaves, animals), and the
    /// caravan's forming, its loads, food and speed are built round them; outsiders put in as guests would carry and eat
    /// as the colony's own and be arranged by the player. So the escorts walk with the caravan out of sight, carrying their
    /// own food, held with it in the world (kept, never discarded), and come onto the map beside its people wherever it comes
    /// onto one (an ambush, a site, a town to attack, home): their own group following one of the caravan's people and
    /// fighting what comes near (the game's escort duty), never under the player's hand. When the caravan's people leave a
    /// map, the escorts go with them; the caravan's inspect line says they are with it. Back at a home of the colony, they
    /// are paid and go home. Hooks: CaravanEnterMapUtility.Enter, CaravanMaker.MakeCaravan, MapDeiniter.Deinit, the caravan's
    /// inspect string.
    /// </summary>
    public static class Escorts
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => Hired.W(key, args);

        /// <summary>The escorts' live contracts, and a guide's (Services/Guides.cs: one who goes with a caravan the same way).</summary>
        public static IEnumerable<ServiceContract> Live() =>
            Book?.contracts.Where(c => c != null && (c.kind == HiredWork.Escort || c.kind == HiredWork.Guide) && c.stage == DealStage.Running) ?? Enumerable.Empty<ServiceContract>();

        // ================= They come =================

        /// <summary>Their band is due: they walk in from the edge and wait at the colony's gate for its next caravan.</summary>
        public static void Arrive(ServiceContract c)
        {
            var home = c.home;
            var f = c.people;
            if (home == null || !Find.Maps.Contains(home) || f == null || f.defeated || f.HostileTo(Faction.OfPlayer))
            {
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                return;
            }
            var pawns = Guards.MakeBand(f, c.fighters);
            if (pawns.Count == 0 || !Arrivals.TryEntryCell(home, out var entry))
            {
                foreach (var p in pawns) Arrivals.Discard(p);
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            foreach (var p in pawns)
            {
                // Their own food for the wait and the road (the colony feeds its caravan, not them).
                Hosting.Provision(p, ServiceMath.EscortWaitDays + 8f);
                GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entry, home, 4), home);
            }
            try
            {
                LordMaker.MakeNewLord(f, new LordJob_HiredEscort(GuardBillets.Post(home), c.id), home, pawns);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the escorts' group", e);
                Arrivals.SendAway(pawns);
                c.hireEnd = HireEnd.Gone;
                Services.End(c, DealStage.Ended);
                return;
            }
            int now = Now;
            c.pawns = pawns.ToList();
            c.fighters = pawns.Count;
            c.stage = DealStage.Running;
            c.came = now;
            c.away = -1;
            c.waitUntil = now + Mathf.RoundToInt(ServiceMath.EscortWaitDays * GenDate.TicksPerDay);
            Inbox.Dirty();
            VisualTouches.BandArrives(home, pawns);
            if (c.kind == HiredWork.Guide)
            {
                // A guide: their own words, by their people's age (Services/Guides.cs).
                Speech.Say(pawns[0], WorldHire.W("CC_Far_Line_Guide_Arrive"));
                Tell.Letter(NewsKind.World, Importance.Important, home, WorldHire.W("CC_Far_Guide_ArrivedLabel", Services.People(f).Named("PEOPLE")),
                    WorldHire.W("CC_Far_Guide_Arrived", WorldHire.Who(HiredWork.Guide, c.work?.age ?? Peoples.AgeOf(f), 1).Named("WHO"), Services.People(f).Named("PEOPLE"),
                        WorldHire.Price(HiredWork.Guide, c.pay, c.silver, c.goods, c.count, 0, c.work).Named("PRICE")) + "\n\n" + W("CC_Hire_Guards_NotYours"),
                    LetterDefOf.PositiveEvent, new LookTargets(pawns.Cast<Thing>()), f);
                return;
            }
            Speech.Say(pawns[0], W("CC_Hire_Line_Arrive_" + Hired.AgeWord(Peoples.AgeOf(f))));
            Tell.Letter(NewsKind.World, Importance.Important, home, W("CC_Hire_Escort_ArrivedLabel", Services.People(f).Named("PEOPLE")),
                W("CC_Hire_Escort_Arrived", Hired.FightersOf(f).Named("FIGHTERS"), pawns.Count.Named("COUNT"), Hired.Price(HiredWork.Escort, c.when, c.pay, c.silver, c.goods, c.count).Named("PRICE"))
                + "\n\n" + W("CC_Hire_Guards_NotYours"), LetterDefOf.PositiveEvent, new LookTargets(pawns.Cast<Thing>()), f);
        }

        public static Lord LordOf(ServiceContract c, Map map)
        {
            if (map == null) return null;
            foreach (var l in map.lordManager.lords)
                if (l?.LordJob is LordJob_HiredEscort j && j.contract == c.id)
                    return l;
            return null;
        }

        // ================= Their look =================

        /// <summary>
        /// Every 250 ticks: waiting at the gate (a caravan forming has them go to its people; nobody setting out in some days
        /// sends them home); on the road (the caravan's people still somewhere, else the caravan is lost; on a map, still
        /// following one of them).
        /// </summary>
        public static void Look(ServiceContract c, int now, bool hour)
        {
            var f = c.people;
            if (f == null || f.HostileTo(Faction.OfPlayer))
            {
                End(c, HireEnd.Betrayed, null);
                return;
            }
            var alive = Hired.Alive(c);
            c.fell = Mathf.Max(c.fell, c.fighters - alive.Count);
            if (alive.Count == 0)
            {
                End(c, HireEnd.Gone, null);
                return;
            }
            // The colony turned on them where they are (CampHarmMath.Scatters): their group fights its way off.
            var on = alive.FirstOrDefault(p => p.Spawned)?.Map;
            if (on != null && LordOf(c, on)?.CurLordToil is LordToil_ExitMapAndDefendSelf)
            {
                End(c, HireEnd.Betrayed, on);
                return;
            }
            if (c.away < 0)
            {
                var home = c.home;
                if (home == null || !Find.Maps.Contains(home) || Hired.Here(c).Count == 0)
                {
                    End(c, HireEnd.Gone, null);
                    return;
                }
                if (now >= c.waitUntil)
                {
                    End(c, HireEnd.NoCaravan, home);
                    return;
                }
                var lord = LordOf(c, home);
                var forming = Forming(home);
                if (lord?.LordJob is LordJob_HiredEscort job) job.Follow(lord, forming);
                return;
            }
            var spawned = alive.Where(p => p.Spawned).ToList();
            if (spawned.Count > 0)
            {
                var map = spawned[0].Map;
                var withThem = c.party.Where(p => p != null && !p.Dead && p.Spawned && p.Map == map).ToList();
                var lord = LordOf(c, map);
                if (withThem.Count > 0)
                {
                    if (lord?.LordJob is LordJob_HiredEscort job) job.Follow(lord, withThem.FirstOrDefault(p => !p.Downed) ?? withThem[0]);
                    return;
                }
                // The caravan's people are off this map: with them, wherever they are.
                if (PartyCaravan(c) != null) TakeIn(c, map);
                else if (hour && !PartyAnywhere(c)) End(c, HireEnd.CaravanLost, null);
                return;
            }
            if (hour && !PartyAnywhere(c)) End(c, HireEnd.CaravanLost, null);
        }

        /// <summary>A caravan being formed at a home: one of its people to go to, or null.</summary>
        private static Pawn Forming(Map map)
        {
            foreach (var l in map.lordManager.lords)
                if (l?.LordJob is LordJob_FormAndSendCaravan)
                    return l.ownedPawns.FirstOrDefault(p => p != null && p.IsColonist && !p.Downed) ?? l.ownedPawns.FirstOrDefault(p => p != null && p.IsColonist);
            return null;
        }

        /// <summary>The caravan the colony's people they go with are in, or null.</summary>
        public static Caravan PartyCaravan(ServiceContract c)
        {
            foreach (var p in c.party)
            {
                if (p == null || p.Dead) continue;
                var cv = p.GetCaravan();
                if (cv != null) return cv;
            }
            return null;
        }

        /// <summary>One of the colony's people they go with still somewhere: on a map, or in a caravan.</summary>
        private static bool PartyAnywhere(ServiceContract c) => c.party.Any(p => p != null && !p.Dead && !p.Discarded && (p.Spawned || p.GetCaravan() != null));

        // ================= With the caravan =================

        /// <summary>They go with the caravan: off the map with it, held in the world beside it (kept, never let go).</summary>
        public static void TakeIn(ServiceContract c, Map map)
        {
            foreach (var p in c.pawns.Where(p => p != null && !p.Dead && p.Spawned && p.Map == map).ToList())
            {
                try
                {
                    Lords.Leave(p);
                    p.jobs?.StopAll(false, true);
                    if (p.carryTracker?.CarriedThing != null) p.carryTracker.TryDropCarriedThing(p.Position, ThingPlaceMode.Near, out _);
                    p.DeSpawn(DestroyMode.Vanish);
                    if (!Find.WorldPawns.Contains(p)) Find.WorldPawns.PassToWorld(p, PawnDiscardDecideMode.KeepForever);
                    else Find.WorldPawns.ForcefullyKeptPawns.Add(p);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: an escort with the caravan", e);
                }
            }
        }

        /// <summary>
        /// A caravan of the colony's set out (CaravanMaker.MakeCaravan): escorts waiting at a home on its tile go with it; escorts
        /// on a map whose caravan's people left with it go too.
        /// </summary>
        public static void CaravanMade(Caravan cv, Map from)
        {
            if (cv == null || from == null || !cv.IsPlayerControlled) return;
            var ours = cv.PawnsListForReading.Where(p => p != null && p.RaceProps != null && p.RaceProps.Humanlike && p.Faction == Faction.OfPlayer && !p.IsPrisoner).ToList();
            if (ours.Count == 0) return;
            foreach (var c in Live().ToList())
            {
                if (c.away < 0)
                {
                    if (c.home != from || Hired.Here(c).Count == 0) continue;
                    c.away = Now;
                    c.party = ours.ToList();
                    TakeIn(c, c.home);
                    Inbox.Dirty();
                    // apart: told as the caravan sets out; they walk with it from here, out of sight.
                    Tell.Message(NewsKind.World, Importance.Notable, c.home, c.kind == HiredWork.Guide
                            ? WorldHire.W("CC_Far_Guide_SetOut", Services.People(c.people).Named("PEOPLE"), WorldHire.Who(HiredWork.Guide, c.work?.age ?? 1, 1).Named("WHO"))
                            : W("CC_Hire_Escort_SetOut", Services.People(c.people).Named("PEOPLE"), c.fighters.Named("COUNT")),
                        new LookTargets(cv), MessageTypeDefOf.NeutralEvent);
                    continue;
                }
                if (!ours.Any(p => c.party.Contains(p))) continue;
                foreach (var p in ours) if (!c.party.Contains(p)) c.party.Add(p);
                if (c.pawns.Any(p => p != null && !p.Dead && p.Spawned && p.Map == from) && !c.party.Any(p => p != null && !p.Dead && p.Spawned && p.Map == from)) TakeIn(c, from);
            }
        }

        /// <summary>
        /// A caravan of the colony's came onto a map (CaravanEnterMapUtility.Enter): escorts going with its people come onto it
        /// beside them, following one of them; at a home of the colony the journey is over.
        /// </summary>
        public static void Entered(List<Pawn> caravanPawns, Map map)
        {
            if (map == null || caravanPawns == null) return;
            foreach (var c in Live().ToList())
            {
                if (c.away < 0 || !caravanPawns.Any(p => c.party.Contains(p))) continue;
                var near = caravanPawns.FirstOrDefault(p => p != null && p.Spawned && p.Map == map && c.party.Contains(p));
                if (near == null) continue;
                var come = c.pawns.Where(p => p != null && !p.Dead && !p.Discarded && !p.Spawned).ToList();
                if (come.Count == 0) continue;
                foreach (var p in come)
                {
                    Find.WorldPawns.ForcefullyKeptPawns.Remove(p);
                    if (Find.WorldPawns.Contains(p)) Find.WorldPawns.RemovePawn(p);
                    GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(near.Position, map, 6), map);
                }
                var lord = LordOf(c, map);
                try
                {
                    if (lord != null) foreach (var p in come) lord.AddPawn(p);
                    else lord = LordMaker.MakeNewLord(c.people, new LordJob_HiredEscort(near.Position, c.id), map, come);
                    if (!map.IsPlayerHome && lord?.LordJob is LordJob_HiredEscort job) job.Follow(lord, near);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("hired: the escorts on a map", e);
                }
                if (map.IsPlayerHome) End(c, HireEnd.Kept, map);
            }
        }

        /// <summary>A map going away (a site left, an ambush over) with escorts still on it: they go with the caravan's people first.</summary>
        public static void MapGoing(Map map)
        {
            if (map == null) return;
            foreach (var c in Live().ToList())
                if (c.away >= 0 && c.pawns.Any(p => p != null && !p.Dead && p.Spawned && p.Map == map))
                    TakeIn(c, map);
        }

        /// <summary>The caravan's inspect line: escorts with it, by their people.</summary>
        public static string InspectLine(Caravan cv)
        {
            if (cv == null || !cv.IsPlayerControlled) return null;
            foreach (var c in Live())
            {
                if (c.away < 0 || !cv.PawnsListForReading.Any(p => c.party.Contains(p))) continue;
                int n = Hired.Alive(c).Count(p => !p.Spawned);
                if (n > 0 && c.kind == HiredWork.Guide) return WorldHire.W("CC_Far_Guide_Inspect", Services.People(c.people).Named("PEOPLE"));
                if (n > 0) return W("CC_Hire_Escort_Inspect", n.Named("COUNT"), Services.People(c.people).Named("PEOPLE"));
            }
            return null;
        }

        // ================= Back, or not =================

        /// <summary>
        /// The journey is over: back at a home, they are paid the days away and their fee (their people's courier comes for it,
        /// Services.Pay); the caravan lost, half the days; none of them left, a part for the fallen; no caravan set out, the
        /// fee alone. Their people remember, and they go home.
        /// </summary>
        public static void End(ServiceContract c, HireEnd end, Map at)
        {
            if (c == null || !c.Live) return;
            var f = c.people;
            int now = Now;
            int days = c.away >= 0 ? HiredMath.DaysOwed(c.away, now) : 0;
            bool silver = c.pay != ServicePay.Goods;
            // A guide (Services/Guides.cs): a day's wage for each day away, a day's for coming.
            bool guide = c.kind == HiredWork.Guide;
            int owed = guide ? Guides.Owed(c, end, days)
                : end == HireEnd.NoCaravan ? (silver ? ServiceMath.Round10(c.fighters * ServiceMath.FeeEach) : 0) : HiredMath.EscortOwed(end, c.fighters, c.fell, Hired.Payment(c), days, silver);
            c.hireEnd = end;
            var map = at ?? c.home;
            var here = map != null ? c.pawns.Where(p => p != null && !p.Dead && p.Spawned && p.Map == map).ToList() : new List<Pawn>();
            Services.End(c, end == HireEnd.Betrayed ? DealStage.Broken : end == HireEnd.Kept ? DealStage.Kept : DealStage.Ended);
            bool paidInFull = true;
            int paid = 0;
            // Their people's courier comes to the gate of the home they set out from for it (Couriers), else it leaves the stores now.
            if (owed > 0 && c.home != null && Find.Maps.Contains(c.home))
            {
                paid = Services.Pay(c, owed, out bool shortOf);
                paidInFull = !shortOf;
                if (shortOf) c.stage = DealStage.Broken;
            }
            int goodwill = HiredMath.Goodwill(end, paidInFull);
            if (f != null && goodwill != 0 && !f.IsPlayer && f.HasGoodwill) WorldSituationWorker.Goodwill(f, goodwill, goodwill > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken);
            if (f != null && end == HireEnd.Kept && paidInFull) FactionMemory.Note(f, "contractKept", c.about);
            if (f != null && (end == HireEnd.Betrayed || !paidInFull)) FactionMemory.Note(f, "contractBroken", c.about);
            // On a map: they carry their dead and walk off it. Held in the world: let go to their people.
            if (here.Count > 0)
            {
                var lord = LordOf(c, map);
                if (end != HireEnd.Betrayed)
                {
                    if (!MapFacts.HostilesOn(map))
                        try
                        {
                            Camp.CarryDead(map, f, here, IntVec3.Invalid);
                        }
                        catch (Exception e)
                        {
                            CouncilLog.ErrorOnce("hired: the escorts' dead carried home", e);
                        }
                    if (lord != null) lord.ReceiveMemo(LordJob_HiredEscort.MemoLeave);
                    else Arrivals.SendAway(here);
                    var speaker = here.FirstOrDefault(p => !p.Downed);
                    if (speaker != null) Speech.Say(speaker, guide ? WorldHire.W("CC_Far_Line_Guide_" + Guides.EndWord(end)) : W("CC_Hire_Line_Escort_" + end));
                }
            }
            foreach (var p in c.pawns.Where(p => p != null && !p.Dead && !p.Spawned)) Arrivals.Release(p);
            string text = guide ? Guides.EndText(c, end, days, Services.Coin(c.pay, paid, c.goods, paid))
                : W("CC_Hire_Escort_End_" + end, Services.People(f).Named("PEOPLE"), c.fighters.Named("COUNT"), c.fell.Named("FELL"), days.Named("DAYS"),
                    Services.Coin(c.pay, paid, c.goods, paid).Named("PAID"));
            if (paid > 0) text += " " + W(Couriers.On ? "CC_Hire_PaidCourier" : "CC_Hire_PaidNow", Services.Coin(c.pay, paid, c.goods, paid).Named("PAID"));
            if (!paidInFull) text += " " + W("CC_Hire_Short", Services.People(f).Named("PEOPLE"));
            Tell.Letter(NewsKind.World, Importance.Notable, map, guide ? WorldHire.W("CC_Far_EndLabel_Guide", Services.People(f).Named("PEOPLE")) : W("CC_Hire_Escort_EndLabel", Services.People(f).Named("PEOPLE")), text,
                end == HireEnd.Kept ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent, here.Count > 0 ? new LookTargets(here.Cast<Thing>()) : LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
            Inbox.Dirty();
        }

        /// <summary>The colony sends the escorts (or a guide) home before a caravan set out: their fee each for coming (a guide's day's wage).</summary>
        public static void Dismiss(ServiceContract c)
        {
            if (c == null || c.away >= 0) return;
            End(c, HireEnd.NoCaravan, c.home);
        }
    }

    /// <summary>
    /// Hired escorts as a group (Services/Escorts.cs): waiting at the colony's gate (holding it, fighting what comes near),
    /// going with the caravan's people (the game's escort duty, following one of them and fighting what comes near), and
    /// leaving; hurt by the colony on purpose or at war with it, they fight their way out.
    /// </summary>
    public class LordJob_HiredEscort : LordJob
    {
        public IntVec3 spot;
        public int contract = -1;
        /// <summary>The one of the colony's they follow, or null while they wait at the gate.</summary>
        public Pawn with;

        [Unsaved] private LordToil_EscortPawn escortToil;

        public const string MemoFollow = "EscortFollow", MemoWait = "EscortWait", MemoLeave = "EscortLeave";

        public LordJob_HiredEscort()
        {
        }

        public LordJob_HiredEscort(IntVec3 spot, int contract, Pawn with = null)
        {
            this.spot = spot;
            this.contract = contract;
            this.with = with;
        }

        public override bool AddFleeToil => false;

        public override bool ShouldExistWithoutPawns => false;

        public override bool AlwaysShowWeapon => true;

        public override StateGraph CreateGraph()
        {
            // The toils always in this order (a saved group finds its toil again by its place): waiting first, then following.
            var graph = new StateGraph();
            // At the gate: the guards' post, each choosing for themselves (their own food, sleep by the gate; JobGiver_HiredGuard).
            var wait = new LordToil_HiredPost(spot);
            escortToil = new LordToil_EscortPawn(with, 7f);
            graph.StartingToil = wait;
            graph.AddToil(escortToil);
            var leave = new LordToil_ExitMap(Pace.Errand, false, true);
            graph.AddToil(leave);
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);
            var follow = new Transition(wait, escortToil);
            follow.AddTrigger(new Trigger_Memo(MemoFollow));
            graph.AddTransition(follow);
            var back = new Transition(escortToil, wait);
            back.AddTrigger(new Trigger_Memo(MemoWait));
            graph.AddTransition(back);
            var goes = new Transition(wait, leave);
            goes.AddSource(escortToil);
            goes.AddTrigger(new Trigger_Memo(MemoLeave));
            goes.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(goes);
            var scatter = new Transition(wait, flee);
            scatter.AddSources(escortToil, leave);
            scatter.AddTrigger(new Trigger_BecamePlayerEnemy());
            scatter.AddTrigger(new Trigger_CampHarmed());
            scatter.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(scatter);
            return graph;
        }

        /// <summary>Follow this one of the colony's (null: back to waiting at the spot).</summary>
        public void Follow(Lord lord, Pawn who)
        {
            if (lord == null || escortToil == null) return;
            if (who == null || who.Dead || !who.Spawned || who.Map != lord.Map)
            {
                if (lord.CurLordToil == escortToil)
                {
                    with = null;
                    lord.ReceiveMemo(MemoWait);
                }
                return;
            }
            if (with == who && lord.CurLordToil == escortToil) return;
            with = who;
            escortToil.escortee = who;
            if (lord.CurLordToil == escortToil) escortToil.UpdateAllDuties();
            else lord.ReceiveMemo(MemoFollow);
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref spot, "spot");
            Scribe_Values.Look(ref contract, "contract", -1);
            Scribe_References.Look(ref with, "with");
        }
    }

    // ================= The game's hooks =================

    /// <summary>A caravan of the colony's set out: escorts waiting for it, or with its people, go with it (Services/Escorts.cs).</summary>
    [HarmonyPatch(typeof(CaravanMaker), nameof(CaravanMaker.MakeCaravan))]
    public static class Patch_EscortCaravanMade
    {
        /// <summary>The map its people set out from, read before the game takes them off it.</summary>
        public static void Prefix(IEnumerable<Pawn> pawns, Faction faction, out Map __state)
        {
            __state = null;
            if (!RimfolkPatches.On || faction != Faction.OfPlayer || pawns == null) return;
            try
            {
                foreach (var p in pawns)
                    if (p != null && p.Spawned)
                    {
                        __state = p.Map;
                        break;
                    }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: where a caravan set out from", e);
            }
        }

        public static void Postfix(Caravan __result, Map __state)
        {
            if (!RimfolkPatches.On || __result == null || __state == null) return;
            try
            {
                Escorts.CaravanMade(__result, __state);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: a caravan set out", e);
            }
        }
    }

    /// <summary>A caravan of the colony's came onto a map: the escorts with it come onto it beside its people (Services/Escorts.cs).</summary>
    [HarmonyPatch(typeof(CaravanEnterMapUtility), nameof(CaravanEnterMapUtility.Enter),
        new[] { typeof(Caravan), typeof(Map), typeof(Func<Pawn, IntVec3>), typeof(CaravanDropInventoryMode), typeof(bool) })]
    public static class Patch_EscortCaravanEnters
    {
        public static void Prefix(Caravan caravan, out List<Pawn> __state) => __state = caravan?.PawnsListForReading?.ToList();

        public static void Postfix(Map map, List<Pawn> __state)
        {
            if (!RimfolkPatches.On || __state == null) return;
            try
            {
                Escorts.Entered(__state, map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: a caravan came onto a map", e);
            }
        }
    }

    /// <summary>A map going away with escorts still on it: they go with the caravan's people first (Services/Escorts.cs).</summary>
    [HarmonyPatch(typeof(MapDeiniter), nameof(MapDeiniter.Deinit))]
    public static class Patch_EscortMapGoing
    {
        public static void Prefix(Map map)
        {
            if (map == null) return;
            try
            {
                Escorts.MapGoing(map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: a map going away", e);
            }
        }
    }

    /// <summary>The caravan's inspect line names the escorts with it (Services/Escorts.cs).</summary>
    [HarmonyPatch(typeof(Caravan), nameof(Caravan.GetInspectString))]
    public static class Patch_EscortCaravanInspect
    {
        public static void Postfix(Caravan __instance, ref string __result)
        {
            if (!RimfolkPatches.On) return;
            try
            {
                string line = Escorts.InspectLine(__instance);
                if (!line.NullOrEmpty()) __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the caravan's inspect line", e);
            }
        }
    }
}
