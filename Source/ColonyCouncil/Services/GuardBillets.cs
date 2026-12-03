using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Guards in the colony's beds and on its meals (Services/Guards.cs): their own group at the colony's gate (their post),
    /// each choosing for themselves in the think tree (JobGiver_HiredGuard): a beast that threatens the colony first, a
    /// comrade down tended, a meal of the colony's when hungry, their turn on watch at the gate, a bed when tired (those the
    /// colony marked for them first, then any it keeps free; the floor when there is none), else about their post. The
    /// game's own fight against what comes near; out after raiders on the land, or holding the post against a hopeless fight
    /// (the contract's hour sends the word). Never the colony's to command.
    /// </summary>
    public static class GuardBillets
    {
        /// <summary>Their post: the colony's gate, else its middle.</summary>
        public static IntVec3 Post(Map map) => PeoplesD.GateSpot(map) ?? CampSite.ColonyCenter(map);

        /// <summary>They walk in from the edge to their post.</summary>
        public static bool Start(ServiceContract c, List<Pawn> pawns)
        {
            var map = c.home;
            if (map == null || !Arrivals.TryEntryCell(map, out var entry)) return false;
            foreach (var p in pawns)
            {
                // A couple of days' food of their own, for a day the colony's stores have nothing for them.
                Hosting.Provision(p, 2f);
                if (!p.Spawned) GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entry, map, 4), map);
            }
            try
            {
                LordMaker.MakeNewLord(c.people, NewLord(c), map, pawns);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the guards' group", e);
                Arrivals.SendAway(pawns);
                return false;
            }
        }

        /// <summary>Their group's own way: guards keep the gate and go out after raiders; hired hands keep about the colony and work (Services/HandsCamp.cs).</summary>
        private static LordJob NewLord(ServiceContract c) =>
            HandsMath.Stays(c.kind) ? new LordJob_HiredHands(CampSite.ColonyCenter(c.home), c.id) : (LordJob)new LordJob_HiredGuards(Post(c.home), c.id);

        public static Lord LordOf(ServiceContract c)
        {
            var map = c?.home;
            if (map == null) return null;
            foreach (var l in map.lordManager.lords)
                if (l?.LordJob is LordJob_HiredGuards j && j.contract == c.id || l?.LordJob is LordJob_HiredHands h && h.contract == c.id)
                    return l;
            return null;
        }

        /// <summary>Their group kept: those of them on the map back in it if they fell out of it (a load, a rescue). False with none left here.</summary>
        public static bool Keep(ServiceContract c)
        {
            var here = Hired.Here(c);
            if (here.Count == 0) return false;
            var lord = LordOf(c);
            var lost = here.Where(p => p.GetLord() == null && !p.Downed).ToList();
            if (lost.Count == 0) return lord != null || here.Any(p => p.GetLord() != null);
            try
            {
                if (lord != null) foreach (var p in lost) lord.AddPawn(p);
                else LordMaker.MakeNewLord(c.people, NewLord(c), c.home, lost);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the guards regrouped", e);
            }
            return true;
        }

        /// <summary>The colony turned on them: their group fights its way off the land.</summary>
        public static bool Scattered(ServiceContract c) => LordOf(c)?.CurLordToil is LordToil_ExitMapAndDefendSelf;

        public static void Fight(ServiceContract c)
        {
            var lord = LordOf(c);
            if (lord?.CurLordToil is LordToil_HiredPost) lord.ReceiveMemo(LordJob_HiredGuards.MemoFight);
        }

        public static void Hold(ServiceContract c) => LordOf(c)?.ReceiveMemo(LordJob_HiredGuards.MemoHold);

        public static void Calm(ServiceContract c)
        {
            var lord = LordOf(c);
            if (lord != null && !(lord.CurLordToil is LordToil_HiredPost)) lord.ReceiveMemo(LordJob_HiredGuards.MemoCalm);
        }

        /// <summary>They go: off the land in good order (or fighting their way out), the colony's beds given back.</summary>
        public static void Leave(ServiceContract c, bool betrayed)
        {
            foreach (var p in c.pawns) Hosting.GiveBack(p, c.home);
            if (!betrayed) LordOf(c)?.ReceiveMemo(LordJob_HiredGuards.MemoLeave);
        }

        // ================= Their watch =================

        /// <summary>
        /// Their turn on watch: by turns of three hours, the turn going round those up and about by who they are; one at a time,
        /// two with four of them or more, day and night alike.
        /// </summary>
        public static bool OnWatch(ServiceContract c, Pawn p)
        {
            var up = c.pawns.Where(x => x != null && !x.Dead && x.Spawned && x.Map == c.home && !x.Downed).OrderBy(x => x.thingIDNumber).ToList();
            int i = up.IndexOf(p);
            if (i < 0) return false;
            int n = up.Count >= 4 ? 2 : 1;
            int turn = Find.TickManager.TicksGame / (GenDate.TicksPerHour * 3) % up.Count;
            for (int k = 0; k < n; k++)
                if ((turn + k) % up.Count == i)
                    return true;
            return false;
        }

        /// <summary>A place to stand watch near the gate, facing out from the colony.</summary>
        public static Job WatchJob(Pawn p, Map map)
        {
            if (GuardsDefOf.Rimfolk_HiredWatch == null) return null;
            var gate = Post(map);
            if (!gate.IsValid) return null;
            if (!CellFinder.TryFindRandomCellNear(gate, map, 5, c => c.Standable(map) && c.GetEdifice(map) == null && c.GetFirstPawn(map) == null && p.CanReach(c, PathEndMode.OnCell, Danger.Some),
                    out var cell)) return null;
            var from = CampSite.ColonyCenter(map);
            var v = (cell - from).ToVector3();
            v.Normalize();
            var outward = (cell + new IntVec3(Mathf.RoundToInt(v.x * 8f), 0, Mathf.RoundToInt(v.z * 8f))).ClampInsideMap(map);
            return JobMaker.MakeJob(GuardsDefOf.Rimfolk_HiredWatch, cell, outward);
        }

        // ================= A beast that threatens the colony =================

        private static readonly Dictionary<int, (int tick, List<Pawn> beasts)> beastsSeen = new Dictionary<int, (int, List<Pawn>)>();

        /// <summary>The beasts on a map that are a danger to the colony now (Bounties.BeastDanger), looked at once every 250 ticks.</summary>
        public static List<Pawn> Beasts(Map map)
        {
            if (map == null) return new List<Pawn>();
            int now = Find.TickManager.TicksGame;
            if (beastsSeen.TryGetValue(map.uniqueID, out var seen) && now - seen.tick < 250 && now >= seen.tick) return seen.beasts;
            var list = new List<Pawn>();
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (p.RaceProps != null && p.RaceProps.Animal && p.Faction == null && Bounties.BeastDanger(p))
                    list.Add(p);
            if (beastsSeen.Count > 16) beastsSeen.Clear();
            beastsSeen[map.uniqueID] = (now, list);
            return list;
        }

        /// <summary>The nearest beast threatening the colony that a guard fit to fight can reach, within the land around them.</summary>
        public static Pawn BeastNear(Pawn p, float range = 45f)
        {
            if (p?.Map == null || p.Downed || p.WorkTagIsDisabled(WorkTags.Violent) || (p.health?.summaryHealth?.SummaryHealthPercent ?? 1f) < 0.6f) return null;
            Pawn best = null;
            float bestD = range * range;
            foreach (var b in Beasts(p.Map))
            {
                if (b.Dead || b.Downed || !b.Spawned) continue;
                float d = b.Position.DistanceToSquared(p.Position);
                if (d < bestD && p.CanReach(b, PathEndMode.Touch, Danger.Deadly))
                {
                    best = b;
                    bestD = d;
                }
            }
            return best;
        }

        // ================= Meals and beds =================

        /// <summary>A meal of the colony's (the plainest first, then the nearest), else raw food it has, else their own pack's.</summary>
        public static Job EatJob(Pawn p, out bool ours)
        {
            ours = true;
            var food = Hosting.Meal(p, false) ?? Hosting.Raw(p);
            if (food == null)
            {
                ours = false;
                food = Hosting.Pack(p);
            }
            if (food == null || food.Destroyed) return null;
            int count = Mathf.Max(1, Mathf.Min(food.stackCount, FoodUtility.WillIngestStackCountOf(p, food.def, FoodUtility.NutritionForEater(p, food))));
            if (ours && !p.CanReserve(food, 10, count))
            {
                count = 1;
                if (!p.CanReserve(food, 10, count)) return null;
            }
            var job = JobMaker.MakeJob(JobDefOf.Ingest, food);
            job.count = count;
            return job;
        }

        /// <summary>A bed for the night: the one they have, else one marked for them or kept free (claimed for the stay), else the floor.</summary>
        public static Job SleepJob(ServiceContract c, Pawn p, out bool rough)
        {
            rough = false;
            var owned = p.ownership?.OwnedBed;
            bool housed = c.kind != HiredWork.Escort && c.kind != HiredWork.Guide;
            if (housed && owned != null && owned.Spawned && owned.Map == p.Map && owned.Faction == Faction.OfPlayer
                && p.CanReserveAndReach(owned, PathEndMode.OnCell, Danger.Some, owned.SleepingSlotsCount, 0))
                return JobMaker.MakeJob(JobDefOf.LayDown, owned);
            // Escorts and a guide sleep by the gate, on what they carry: the colony's beds are for its guards and hired hands.
            var beds = !housed ? new List<Building_Bed>()
                : Guards.BedsFor(c).OrderByDescending(b => c.beds.Contains(b)).ThenBy(b => b.Position.DistanceToSquared(p.Position)).ToList();
            foreach (var bed in beds)
            {
                if (bed.OwnersForReading.Count >= bed.SleepingSlotsCount || !Hosting.CanShare(bed, p)) continue;
                if (!p.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some, bed.SleepingSlotsCount, 0)) continue;
                if (p.ownership == null || !p.ownership.ClaimBedIfNonMedical(bed)) continue;
                return JobMaker.MakeJob(JobDefOf.LayDown, bed);
            }
            rough = true;
            var map = p.Map;
            if (!CellFinder.TryFindRandomCellNear(Post(map), map, 6, x => x.Standable(map) && x.GetEdifice(map) == null && x.GetFirstPawn(map) == null && p.CanReach(x, PathEndMode.OnCell, Danger.Some),
                    out var cell)) cell = p.Position;
            return JobMaker.MakeJob(JobDefOf.LayDown, cell);
        }
    }

    [DefOf]
    public static class GuardsDefOf
    {
        public static DutyDef Rimfolk_HiredGuardPost;
        public static JobDef Rimfolk_HiredWatch;
        public static LetterDef Rimfolk_HiredStayLetter;

        static GuardsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(GuardsDefOf));
        }
    }

    /// <summary>
    /// Hired guards in the colony's beds as a group (Services/GuardBillets.cs): they walk to their post, keep it, go out after
    /// raiders on the land or hold the post against a hopeless fight (the contract's word), and leave when it ends; hurt by
    /// the colony on purpose or at war with it, they fight their way out.
    /// </summary>
    public class LordJob_HiredGuards : LordJob
    {
        public IntVec3 post;
        public int contract = -1;

        public const string MemoFight = "HiredFight", MemoHold = "HiredHold", MemoCalm = "HiredCalm", MemoLeave = "HiredLeave";

        public LordJob_HiredGuards()
        {
        }

        public LordJob_HiredGuards(IntVec3 post, int contract)
        {
            this.post = post;
            this.contract = contract;
        }

        public override bool AddFleeToil => false;

        public override bool ShouldExistWithoutPawns => false;

        public override bool AlwaysShowWeapon => true;

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var travel = new LordToil_TravelOnErrand(post);
            graph.StartingToil = travel;
            var keep = new LordToil_HiredPost(post);
            graph.AddToil(keep);
            var fight = new LordToil_HuntEnemies(post);
            graph.AddToil(fight);
            var hold = new LordToil_DefendPoint(post, 10f, 6f);
            graph.AddToil(hold);
            var leave = new LordToil_ExitMap(Pace.Errand, false, true);
            graph.AddToil(leave);
            var flee = new LordToil_ExitMapAndDefendSelf();
            graph.AddToil(flee);

            var arrived = new Transition(travel, keep);
            arrived.AddTrigger(new Trigger_Memo("TravelArrived"));
            arrived.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 6));
            graph.AddTransition(arrived);
            // Out after raiders on the land, each in their own moment (CampRhythm's spread).
            var toFight = new Transition(keep, fight);
            toFight.AddSource(travel);
            toFight.AddTrigger(new Trigger_Memo(MemoFight));
            toFight.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.FightSpread, true));
            graph.AddTransition(toFight);
            var toHold = new Transition(keep, hold);
            toHold.AddSources(travel, fight);
            toHold.AddTrigger(new Trigger_Memo(MemoHold));
            graph.AddTransition(toHold);
            var calm = new Transition(fight, keep);
            calm.AddSource(hold);
            calm.AddTrigger(new Trigger_Memo(MemoCalm));
            calm.AddTrigger(new Trigger_TicksPassed(GenDate.TicksPerHour * 12));
            calm.AddPostAction(new TransitionAction_InTurn(NpcRhythmMath.EaseSpread));
            graph.AddTransition(calm);
            var goes = new Transition(travel, leave);
            goes.AddSources(keep, fight, hold);
            goes.AddTrigger(new Trigger_Memo(MemoLeave));
            goes.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(goes);
            // Only the colony meaning it (CampHarmMath.Scatters): never a stray shot of the fight they keep the gate against.
            var scatter = new Transition(travel, flee);
            scatter.AddSources(keep, fight, hold, leave);
            scatter.AddTrigger(new Trigger_BecamePlayerEnemy());
            scatter.AddTrigger(new Trigger_CampHarmed());
            scatter.AddPostAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(scatter);
            return graph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref post, "post");
            Scribe_Values.Look(ref contract, "contract", -1);
        }
    }

    /// <summary>At their post: each chooses for themselves in the think tree (Rimfolk_HiredGuardPost, JobGiver_HiredGuard).</summary>
    public class LordToil_HiredPost : LordToil
    {
        private readonly IntVec3 post;

        public LordToil_HiredPost(IntVec3 post)
        {
            this.post = post;
        }

        /// <summary>Their meals and beds are the job giver's (the colony's food, the beds it gives them), not the game's own.</summary>
        public override bool AllowSatisfyLongNeeds => false;

        public override void UpdateAllDuties()
        {
            if (GuardsDefOf.Rimfolk_HiredGuardPost == null) return;
            foreach (var p in lord.ownedPawns) p.mindState.duty = new PawnDuty(GuardsDefOf.Rimfolk_HiredGuardPost, post, 12f);
        }
    }

    /// <summary>
    /// A hired guard's own choice (in the colony's beds): a beast threatening the colony, a comrade down, a meal when
    /// hungry, their turn on watch, a bed when tired; else nothing (they keep about their post). Escorts waiting at the gate
    /// choose the same way, but eat from their own packs and sleep by the gate, and keep no turns.
    /// </summary>
    public class JobGiver_HiredGuard : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            var c = Hired.ContractOf(pawn);
            if (c == null || c.kind == HiredWork.Bounty || pawn.Downed || pawn.InMentalState || pawn.Map == null) return null;
            bool guard = c.kind == HiredWork.Guards;
            // Hired hands (work and skills) live in the colony's beds and on its meals as guards do, and work (Services/HandsWork.cs).
            bool hands = HandsMath.Stays(c.kind);
            try
            {
                var beast = guard ? GuardBillets.BeastNear(pawn) : null;
                if (beast != null) return JobGiver_BountyTargets.Attack(pawn, beast);
                var tend = TendComrade(c, pawn);
                if (tend != null) return tend;
                var food = pawn.needs?.food;
                if (food != null && food.CurLevelPercentage < 0.3f)
                {
                    if (guard || hands)
                    {
                        var eat = GuardBillets.EatJob(pawn, out bool ours);
                        if (eat != null)
                        {
                            if (ours) c.fedToday = true;
                            return eat;
                        }
                    }
                    else
                    {
                        var pack = Hosting.Pack(pawn);
                        if (pack != null)
                        {
                            var job = JobMaker.MakeJob(JobDefOf.Ingest, pack);
                            job.count = Mathf.Max(1, Mathf.Min(pack.stackCount, FoodUtility.WillIngestStackCountOf(pawn, pack.def, FoodUtility.NutritionForEater(pawn, pack))));
                            return job;
                        }
                    }
                }
                if (guard && GuardBillets.OnWatch(c, pawn) && (pawn.needs?.rest?.CurLevelPercentage ?? 1f) > 0.2f)
                {
                    var watch = GuardBillets.WatchJob(pawn, pawn.Map);
                    if (watch != null) return watch;
                }
                if (Hosting.WantsSleep(pawn))
                {
                    var sleep = GuardBillets.SleepJob(c, pawn, out bool rough);
                    if (rough) c.roughToday = true;
                    return sleep;
                }
                if (hands) return HandsWork.WorkJob(c, pawn);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: a guard's choice", e);
            }
            return null;
        }

        /// <summary>One of theirs down with wounds untended: the one of them best at it goes to them, without the colony's medicine.</summary>
        public static Job TendComrade(ServiceContract c, Pawn pawn)
        {
            if (OutsiderTendDefOf.Rimfolk_TendOutsider == null || pawn.WorkTagIsDisabled(WorkTags.Caring)) return null;
            var down = c.pawns.FirstOrDefault(o => o != null && o != pawn && !o.Dead && o.Spawned && o.Map == pawn.Map && o.Downed && o.health.HasHediffsNeedingTend()
                                                   && !c.pawns.Any(x => x != null && x != pawn && x.CurJob?.def == OutsiderTendDefOf.Rimfolk_TendOutsider && x.CurJob.targetA.Thing == o)
                                                   && pawn.CanReach(o, PathEndMode.Touch, Danger.Some));
            return down == null ? null : JobMaker.MakeJob(OutsiderTendDefOf.Rimfolk_TendOutsider, down);
        }
    }

    /// <summary>A hired guard on watch at the colony's gate (target A), facing out (target B), a turn of about an hour.</summary>
    public class JobDriver_HiredWatch : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var stand = ToilMaker.MakeToil("HiredWatch");
            stand.defaultCompleteMode = ToilCompleteMode.Delay;
            stand.defaultDuration = 2500;
            stand.handlingFacing = true;
            stand.socialMode = RandomSocialMode.Quiet;
            stand.tickIntervalAction = delta =>
            {
                if (job.targetB.IsValid) pawn.rotationTracker.FaceCell(job.targetB.Cell);
            };
            yield return stand;
        }
    }

    /// <summary>The bed's button: keep it for the hired guards (Services/GuardBillets.cs), shown while guards in the colony's beds are hired or asked for.</summary>
    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetGizmos))]
    public static class Patch_HiredGuardBed
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Building_Bed __instance)
        {
            if (__result != null)
                foreach (var g in __result)
                    yield return g;
            if (!RimfolkPatches.On || __instance == null) yield break;
            Gizmo more = null;
            try
            {
                more = Gizmo(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the bed's button", e);
            }
            if (more != null) yield return more;
        }

        private static Gizmo Gizmo(Building_Bed bed)
        {
            var book = ServiceBook.Instance;
            if (book == null || bed.Faction != Faction.OfPlayer || !bed.Spawned || bed.Medical || bed.ForPrisoners || bed.ForSlaves || bed.def.building?.bed_humanlike != true) return null;
            var map = bed.Map;
            bool marked = Guards.Marked(bed);
            bool wanted = marked || book.contracts.Any(c => c != null && c.Live && (c.kind == HiredWork.Guards || HandsMath.Stays(c.kind)) && c.living == GuardLiving.Beds && c.home == map)
                          || book.requests.Any(r => r != null && r.Live && (r.kind == HiredWork.Guards || HandsMath.Stays(r.kind)) && r.living == GuardLiving.Beds && r.home == map);
            if (!wanted) return null;
            return new Command_Toggle
            {
                defaultLabel = Hired.W("CC_Hire_Bed_Label"), defaultDesc = Hired.W("CC_Hire_Bed_Desc"), icon = Icons.Raid,
                isActive = () => Guards.Marked(bed), toggleAction = () => Guards.Mark(bed, !Guards.Marked(bed))
            };
        }
    }
}
