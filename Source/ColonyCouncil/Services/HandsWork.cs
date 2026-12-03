using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class HandsDefOf
    {
        public static JobDef Rimfolk_HiredBuild;
        public static JobDef Rimfolk_HiredReap;
        public static JobDef Rimfolk_HiredTend;
        public static JobDef Rimfolk_HiredSurgery;
        public static JobDef Rimfolk_HiredTeach;
        public static JobDef Rimfolk_HiredLesson;
        public static JobDef Rimfolk_HiredTame;
        public static JobDef Rimfolk_HiredTrain;
        public static DutyDef Rimfolk_HiredHandPost;

        static HandsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(HandsDefOf));
        }
    }

    /// <summary>
    /// What hired hands do on the colony's map (Services/Hands.cs; docs/hired-work.md, "How hired hands work"), chosen by
    /// each of them in the think tree (in the colony's beds, JobGiver_HiredGuard) or by their camp's day (CampWorker_HiredHands),
    /// never by the player. Each is the game's own work done by someone not of the colony:
    /// <list type="bullet">
    /// <item>Builders: the colony's blueprints in the set it chose, laid out as the colony's own frames (the game's own
    /// MakeSolidThing, the frame kept the colony's: the game's way gives the frame its builder's people), its materials
    /// carried from its stores by the game's hauling into a container, and the frame finished by the game's own construction
    /// (speed, stuff, effect, quality, CompleteConstruction); the work counted for their pay.</item>
    /// <item>Harvest hands: the colony's ripe crops in its growing zones reaped as the game reaps them (the yield by their
    /// harvest yield, their share kept in their packs), and the yield carried to the colony's stores by the game's hauling.</item>
    /// <item>A doctor: the game's own tending (TendUtility.DoTend) of whoever the game says should be tended now, with their
    /// own medicine (charged a dose) or the colony's as its setting for the patient allows; and the operations the colony
    /// asked for (its bills on a patient in bed), the ingredients fetched from the stores, the game's own surgery and risks.</item>
    /// <item>A master: once a day the lesson, the students the colony named at their side, learning by the game's own skill
    /// learning (passion and the day's limit) at a rate by how far below the master they are.</item>
    /// <item>A tamer: the wild animals named, tried a few times each at the game's own taming odds (the tamer's chance, the
    /// animal's wildness), the animal turning on the tamer at the game's own risk; the colony's animals trained a step at a
    /// time by the game's own training, keeping their master.</item>
    /// </list>
    /// </summary>
    public static class HandsWork
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => Hands.W(key, args);

        /// <summary>The working day, six in the morning to nine at night (a doctor tends whoever needs it at any hour).</summary>
        public static bool WorkHour(Map map)
        {
            int h = GenLocalDate.HourOfDay(map);
            return h >= 6 && h < 21;
        }

        /// <summary>Their jobs that keep the one worked on standing still (Callers.HoldStill's own end condition).</summary>
        public static bool Holds(JobDef d) => d != null && (d == HandsDefOf.Rimfolk_HiredTend || d == HandsDefOf.Rimfolk_HiredTame || d == HandsDefOf.Rimfolk_HiredTrain);

        // ================= Their work, by kind =================

        /// <summary>
        /// One of them looks for work: none in a fight on the land (they keep out of it) or outside the working day; else the
        /// work they were hired for. Finding something counts as working (a crew with nothing to do goes home in time).
        /// </summary>
        public static Job WorkJob(ServiceContract c, Pawn p)
        {
            if (c?.work == null || p?.Map == null || p.Downed || p.InMentalState || c.stage != DealStage.Running || p.Map != c.home) return null;
            if (MapFacts.ThreatOn(p.Map)) return null;
            if (c.kind != HiredWork.Doctor && !WorkHour(p.Map)) return null;
            Job job = null;
            try
            {
                switch (c.kind)
                {
                    case HiredWork.Builders: job = BuildJob(c, p); break;
                    case HiredWork.Harvest: job = HarvestJob(c, p); break;
                    case HiredWork.Doctor: job = DoctorJob(c, p); break;
                    case HiredWork.Tamer: job = TamerJob(c, p); break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hands: work for " + c.kind, e);
                job = null;
            }
            if (job != null) c.work.lastWorked = Now;
            return job;
        }

        /// <summary>The work's own hour (Hands.Hour): the lesson called, the wood from trees felled for the colony left free to it.</summary>
        public static void Hour(ServiceContract c, List<Pawn> here, int now)
        {
            switch (c.kind)
            {
                case HiredWork.Builders: FreeFelled(c); break;
                case HiredWork.Teacher: TeachHour(c, here, now); break;
            }
        }

        /// <summary>The work is all done: nothing left to build in the set; every animal named tamed, given up or gone and none left to train; no student left.</summary>
        public static bool Finished(ServiceContract c)
        {
            var w = c.work;
            if (w == null) return false;
            switch (c.kind)
            {
                case HiredWork.Builders:
                    return Set(c.home, w).Count(t => t.Spawned && !t.Destroyed) == 0;
                case HiredWork.Teacher:
                    return !w.students.Any(s => s != null && !s.Dead && s.Faction == Faction.OfPlayer);
                case HiredWork.Tamer:
                    for (int i = 0; i < c.targets.Count; i++)
                    {
                        if (!(c.targets[i] is Pawn a) || a.Dead || a.Discarded) continue;
                        if (a.Faction == null && a.Spawned && a.Map == c.home && (i >= w.tries.Count || w.tries[i] >= 0 && w.tries[i] < ServiceMath.TameTries)) return false;
                        if (w.train && a.Faction == Faction.OfPlayer && a.Spawned && a.training?.NextTrainableToTrain() != null) return false;
                    }
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The contract over: what they carried for it let go, a lesson under way ended.</summary>
        public static void Ended(ServiceContract c)
        {
            toCarry.Remove(c.id);
            if (c.kind != HiredWork.Teacher || c.work == null) return;
            foreach (var s in c.work.students)
                if (s != null && s.Spawned && s.CurJobDef == HandsDefOf.Rimfolk_HiredLesson)
                    s.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        // ================= A building crew =================

        /// <summary>The colony's blueprint or unfinished frame at a cell, or null.</summary>
        public static Thing BuildableAt(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map)) return null;
            foreach (var t in cell.GetThingList(map))
                if ((t is Blueprint_Build || t is Frame) && t.Faction == Faction.OfPlayer)
                    return t;
            return null;
        }

        /// <summary>The colony marked this blueprint (or the frame risen from it) for its hired builders.</summary>
        public static bool Marked(Thing t)
        {
            var marks = Book?.buildMarks;
            if (marks == null || t?.Map == null) return false;
            var rect = t.OccupiedRect();
            foreach (var m in marks)
                if (m != null && m.map == t.Map && rect.Contains(m.cell))
                    return true;
            return false;
        }

        public static void Mark(Thing t, bool on)
        {
            var b = Book;
            if (b == null || t?.Map == null) return;
            var rect = t.OccupiedRect();
            b.buildMarks.RemoveAll(m => m != null && m.map == t.Map && rect.Contains(m.cell));
            if (on) b.buildMarks.Add(new BuildMark { map = t.Map, cell = t.Position });
            sets.Clear();
        }

        /// <summary>A blueprint or frame of the colony's in the set a crew builds: every one, those in the area chosen, or those marked.</summary>
        public static bool InSet(WorkOrder w, Thing t)
        {
            if (w == null || t == null || t.Destroyed || !t.Spawned || t.Faction != Faction.OfPlayer || !(t is Blueprint_Build || t is Frame)) return false;
            switch (w.scope)
            {
                case BuildScope.Area: return w.area != null && t.Position.InBounds(t.Map) && w.area[t.Position];
                case BuildScope.Marked: return Marked(t);
                default: return true;
            }
        }

        private static readonly Dictionary<WorkOrder, (int tick, Map map, List<Thing> set)> sets = new Dictionary<WorkOrder, (int, Map, List<Thing>)>();

        /// <summary>The set's blueprints and frames on a map, looked again every 250 ticks.</summary>
        public static List<Thing> Set(Map map, WorkOrder w)
        {
            if (map == null || w == null) return new List<Thing>();
            int now = Now;
            if (sets.TryGetValue(w, out var kept) && kept.map == map && now - kept.tick < 250 && now >= kept.tick) return kept.set;
            var list = new List<Thing>();
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
                if (t is Blueprint_Build && InSet(w, t))
                    list.Add(t);
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
                if (InSet(w, t))
                    list.Add(t);
            if (sets.Count > 16) sets.Clear();
            sets[w] = (now, map, list);
            return list;
        }

        /// <summary>The work left on a blueprint or frame: the game's own work to build, by its stuff.</summary>
        public static float WorkLeft(Thing t)
        {
            try
            {
                if (t is Frame f) return Mathf.Max(0f, f.WorkLeft);
                if (t is Blueprint_Build b && b.def.entityDefToBuild != null) return b.def.entityDefToBuild.GetStatValueAbstract(StatDefOf.WorkToBuild, b.stuffToUse);
            }
            catch (Exception)
            {
            }
            return 0f;
        }

        public static float SetWork(Map map, WorkOrder w) => Set(map, w).Where(t => t.Spawned).Sum(WorkLeft);

        /// <summary>The materials the set still needs, each with how many and how many the colony's stores hold, the shortest first.</summary>
        public static List<(ThingDef def, int need, int have)> Materials(Map map, WorkOrder w)
        {
            var need = new Dictionary<ThingDef, int>();
            foreach (var t in Set(map, w))
            {
                if (!t.Spawned) continue;
                var cost = t is Frame f ? f.TotalMaterialCost() : (t as Blueprint_Build)?.TotalMaterialCost();
                if (cost == null) continue;
                foreach (var c in cost)
                {
                    if (c?.thingDef == null) continue;
                    int n = t is Frame fr ? fr.ThingCountNeeded(c.thingDef) : c.count;
                    if (n <= 0) continue;
                    need.TryGetValue(c.thingDef, out int had);
                    need[c.thingDef] = had + n;
                }
            }
            return need.Select(kv => (kv.Key, kv.Value, map.resourceCounter.GetCount(kv.Key))).OrderByDescending(x => x.Item2 - x.Item3).ToList();
        }

        /// <summary>
        /// A builder's next step on the set, nearest first: a wild plant or a loose thing in the way cleared (nothing else of
        /// the colony's is touched: that piece waits); a blueprint laid out as the colony's frame once something can be brought
        /// for it; the colony's materials carried to a frame from its stores; a frame with all it needs built. One of them at a
        /// frame at a time.
        /// </summary>
        public static Job BuildJob(ServiceContract c, Pawn p)
        {
            if (p.WorkTypeIsDisabled(WorkTypeDefOf.Construction)) return null;
            var set = Set(p.Map, c.work).Where(t => t.Spawned && !t.Destroyed).OrderBy(t => t.Position.DistanceToSquared(p.Position)).Take(30).ToList();
            foreach (var t0 in set)
            {
                var t = t0;
                if (!CampWork.Skilled(p, t.def.entityDefToBuild)) continue;
                if (c.pawns.Any(o => o != p && o?.CurJob != null && o.CurJob.targetA.Thing == t && (o.CurJobDef == HandsDefOf.Rimfolk_HiredBuild))) continue;
                if (!p.CanReach(t, PathEndMode.Touch, Danger.Some)) continue;
                var block = GenConstruct.FirstBlockingThing(t, p);
                if (block != null)
                {
                    if (!Clearable(block)) continue;
                    var clear = GenConstruct.HandleBlockingThingJob(t, p);
                    if (clear != null && (clear.def == JobDefOf.CutPlant || clear.def == JobDefOf.HaulToCell)) return clear;
                    continue;
                }
                if (t is Blueprint_Build bp)
                {
                    var made = MakeFrame(bp, p);
                    if (made == null) continue;
                    t = made;
                }
                if (!(t is Frame f)) continue;
                if (f.IsCompleted())
                {
                    if (p.CanReserve(f)) return JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredBuild, f);
                    continue;
                }
                var haul = Deliver(p, f);
                if (haul != null) return haul;
            }
            return null;
        }

        /// <summary>What a builder may clear from a blueprint's ground: a wild plant nobody sowed or marked, a loose chunk or item.</summary>
        private static bool Clearable(Thing t)
        {
            if (t is Plant plant) return !plant.sown && t.Map.designationManager.DesignationOn(t) == null;
            return t.def.category == ThingCategory.Item && t.def.EverHaulable;
        }

        /// <summary>The colony's own of this in its stores, nearest first (never what lies forbidden or out of storage).</summary>
        private static Thing Stock(Pawn p, ThingDef def) =>
            GenClosest.ClosestThingReachable(p.Position, p.Map, ThingRequest.ForDef(def), PathEndMode.ClosestTouch, TraverseParms.For(p, Danger.Some), 9999f,
                x => x.Spawned && !x.IsForbidden(Faction.OfPlayer) && StoreUtility.IsInAnyStorage(x) && p.CanReserve(x));

        /// <summary>The colony's materials carried to a frame from its stores (the game's own hauling into a container).</summary>
        private static Job Deliver(Pawn p, Frame f)
        {
            if (p.WorkTagIsDisabled(WorkTags.Hauling)) return null;
            foreach (var need in f.TotalMaterialCost())
            {
                if (need?.thingDef == null) continue;
                int n = f.ThingCountNeededWithEnroute(need.thingDef, p);
                if (n <= 0) continue;
                var res = Stock(p, need.thingDef);
                if (res == null) continue;
                var job = JobMaker.MakeJob(JobDefOf.HaulToContainer, res, f);
                job.count = Mathf.Min(n, res.stackCount);
                job.haulMode = HaulMode.ToContainer;
                return job;
            }
            return null;
        }

        private static readonly MethodInfo makeSolid = AccessTools.Method(typeof(Blueprint), "MakeSolidThing");

        /// <summary>
        /// A blueprint laid out as the colony's frame (the game's own frame for it, its style and stuff), only once something
        /// can be brought for it or it costs nothing: an empty frame waiting on nothing helps nobody. The game's own way would
        /// make the frame its builder's people's; the colony's it stays, and so does what is built from it.
        /// </summary>
        public static Frame MakeFrame(Blueprint_Build bp, Pawn by)
        {
            if (bp == null || !bp.Spawned || bp.Destroyed) return null;
            if (GenConstruct.FirstBlockingThing(bp, by) != null) return null;
            var cost = bp.TotalMaterialCost();
            if (!cost.NullOrEmpty() && !cost.Any(x => x?.thingDef != null && Stock(by, x.thingDef) != null)) return null;
            Thing made = null;
            try
            {
                made = makeSolid?.Invoke(bp, new object[] { false }) as Thing;
            }
            catch (Exception)
            {
                made = null;
            }
            if (made == null)
            {
                var fd = bp.def.entityDefToBuild?.frameDef;
                if (fd == null) return null;
                made = ThingMaker.MakeThing(fd, bp.stuffToUse);
            }
            if (!(made is Frame frame)) return null;
            var map = bp.Map;
            var pos = bp.Position;
            var rot = bp.Rotation;
            bp.Destroy();
            frame.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(frame, pos, map, rot);
            sets.Clear();
            return frame;
        }

        /// <summary>Work put into a frame by one of the crew: counted toward their pay.</summary>
        public static void Worked(Pawn p, float work)
        {
            var w = Hired.ContractOf(p)?.work;
            if (w == null || work <= 0f) return;
            w.workDone += work;
            w.earned = HandsMath.ForWork(w.workDone, w.rate);
        }

        /// <summary>A piece finished by the crew: counted, and now and then a word about it.</summary>
        public static void Built(Pawn p, Frame f)
        {
            var w = Hired.ContractOf(p)?.work;
            if (w == null) return;
            w.built++;
            if (Rand.Chance(0.12f)) Speech.Say(p, W("CC_Work_Line_Built"));
        }

        /// <summary>
        /// A stranger's felling leaves the logs forbidden to the colony: those lying by the set's pieces are left free to it,
        /// as the colony's own (they were cut to clear its ground).
        /// </summary>
        private static void FreeFelled(ServiceContract c)
        {
            var map = c.home;
            if (map == null) return;
            foreach (var t in Set(map, c.work).Where(x => x.Spawned).Take(40))
            foreach (var x in GenRadial.RadialDistinctThingsAround(t.Position, map, 2.5f, true))
                if (x.def.category == ThingCategory.Item && x.IsForbidden(Faction.OfPlayer) && (x.def == ThingDefOf.WoodLog || (x.def.stuffProps?.categories?.Contains(StuffCategoryDefOf.Woody) ?? false)))
                    x.SetForbidden(false, false);
        }

        // ================= Harvest hands =================

        private static readonly Dictionary<int, (int tick, List<Plant> ripe)> ripe = new Dictionary<int, (int, List<Plant>)>();

        /// <summary>The colony's ripe crops in its growing zones, not marked for cutting (looked again every 250 ticks).</summary>
        public static List<Plant> Ripe(Map map)
        {
            if (map == null) return new List<Plant>();
            int now = Now;
            if (ripe.TryGetValue(map.uniqueID, out var kept) && now - kept.tick < 250 && now >= kept.tick) return kept.ripe;
            var list = CampLand.Crops(map).Where(x => x != null && x.Spawned && x.HarvestableNow && map.designationManager.DesignationOn(x, DesignationDefOf.CutPlant) == null).ToList();
            if (ripe.Count > 16) ripe.Clear();
            ripe[map.uniqueID] = (now, list);
            return list;
        }

        /// <summary>What they reaped, lying where it grew, to carry to the colony's stores (not kept in a save: after a load the colony's own haulers take it).</summary>
        private static readonly Dictionary<int, List<Thing>> toCarry = new Dictionary<int, List<Thing>>();

        /// <summary>A harvest hand's next step: what they reaped carried to the colony's stores first, then the nearest ripe crop.</summary>
        public static Job HarvestJob(ServiceContract c, Pawn p)
        {
            if (p.WorkTypeIsDisabled(WorkTypeDefOf.Growing)) return null;
            var carry = CarryJob(c, p);
            if (carry != null) return carry;
            foreach (var plant in Ripe(p.Map).Where(x => x.Spawned && x.HarvestableNow).OrderBy(x => x.Position.DistanceToSquared(p.Position)).Take(20))
            {
                if (c.pawns.Any(o => o != p && o?.CurJob != null && o.CurJobDef == HandsDefOf.Rimfolk_HiredReap && o.CurJob.targetA.Thing == plant)) continue;
                if (!p.CanReserveAndReach(plant, PathEndMode.Touch, Danger.Some)) continue;
                return JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredReap, plant);
            }
            return null;
        }

        private static Job CarryJob(ServiceContract c, Pawn p)
        {
            if (p.WorkTagIsDisabled(WorkTags.Hauling) || !toCarry.TryGetValue(c.id, out var list)) return null;
            list.RemoveAll(t => t == null || t.Destroyed || !t.Spawned || t.Map != p.Map || StoreUtility.IsInAnyStorage(t));
            foreach (var t in list.OrderBy(x => x.Position.DistanceToSquared(p.Position)).Take(10))
            {
                if (!p.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                if (!StoreUtility.TryFindBestBetterStoreCellFor(t, p, p.Map, StoragePriority.Unstored, Faction.OfPlayer, out var cell)) continue;
                var job = HaulAIUtility.HaulToCellStorageJob(p, t, cell, false);
                if (job != null) return job;
            }
            return null;
        }

        /// <summary>
        /// A crop of the colony's reaped as the game reaps one: what it yields (by the hand's harvest yield) left free to the
        /// colony where it grew, to be carried in; their share, if that was the bargain, into their own pack.
        /// </summary>
        public static void Reaped(Pawn p, Plant plant)
        {
            var c = Hired.ContractOf(p);
            var w = c?.work;
            if (w == null || plant == null || !plant.Spawned || !plant.HarvestableNow) return;
            var map = plant.Map;
            var def = plant.def.plant.harvestedThingDef;
            var cell = plant.Position;
            int n = plant.YieldNow();
            float yieldStat = p.GetStatValue(StatDefOf.PlantHarvestYield);
            if (yieldStat > 1f) n = GenMath.RoundRandom(n * yieldStat);
            int share = c.pay == ServicePay.Share ? HandsMath.Share(n, ref w.shareCarry) : 0;
            plant.PlantCollected(p, PlantDestructionMode.Cut);
            if (def != null && n - share > 0)
            {
                var t = ThingMaker.MakeThing(def);
                t.stackCount = n - share;
                if (GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Near, out var put) && put != null)
                {
                    put.SetForbidden(false, false);
                    if (!toCarry.TryGetValue(c.id, out var list)) toCarry[c.id] = list = new List<Thing>();
                    list.Add(put);
                }
            }
            if (def != null && share > 0 && p.inventory != null)
            {
                var s = ThingMaker.MakeThing(def);
                s.stackCount = share;
                p.inventory.TryAddItemNotForSale(s);
            }
            w.reaped++;
            w.units += n;
            w.shareUnits += share;
            if (w.reaped % 20 == 1) Speech.Say(p, W("CC_Work_Line_Reap"));
        }

        // ================= A travelling doctor =================

        /// <summary>The colony's own a doctor may tend: its people, its animals, its slaves, its prisoners.</summary>
        public static IEnumerable<Pawn> Patients(Map map) => map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Concat(map.mapPawns.PrisonersOfColonySpawned);

        /// <summary>
        /// The doctor's next step: an operation the colony asked for whose patient lies in bed and whose ingredients are to
        /// hand; else whoever the game says should be tended now, the most urgent first, with their own medicine while it
        /// lasts, then the colony's as its setting for the patient allows.
        /// </summary>
        public static Job DoctorJob(ServiceContract c, Pawn p)
        {
            if (p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)) return null;
            var map = p.Map;
            var op = OperationJob(c, p);
            if (op != null) return op;
            // At night only the urgent: the rest wait for the morning.
            bool day = WorkHour(map);
            Pawn best = null;
            float bestScore = float.MaxValue;
            foreach (var x in Patients(map))
            {
                if (x == p || x.Dead || !x.Spawned || !HealthAIUtility.ShouldBeTendedNowByPlayer(x)) continue;
                bool urgent = HealthAIUtility.ShouldBeTendedNowByPlayerUrgent(x);
                if (!day && !urgent) continue;
                if (!p.CanReserveAndReach(x, PathEndMode.Touch, Danger.Some)) continue;
                float score = x.Position.DistanceToSquared(p.Position) - (urgent ? 1e6f : 0f);
                if (score < bestScore)
                {
                    best = x;
                    bestScore = score;
                }
            }
            if (best == null) return null;
            var job = JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredTend, best);
            if (!(c.work.ownMedicine && OwnMedicine(p, best) != null))
            {
                var med = HealthAIUtility.FindBestMedicine(p, best, false);
                if (med != null && med.Spawned && !med.IsForbidden(Faction.OfPlayer) && p.CanReserve(med))
                {
                    job.targetB = med;
                    job.count = 1;
                }
            }
            return job;
        }

        /// <summary>Medicine of the doctor's own in their pack that the patient's setting allows (null: none, or none allowed).</summary>
        public static Medicine OwnMedicine(Pawn doctor, Pawn patient, List<Thing> except = null)
        {
            var m = doctor?.inventory?.innerContainer?.OfType<Medicine>().FirstOrDefault(x => except == null || !except.Contains(x));
            if (m == null) return null;
            if (patient?.playerSettings != null && !MedicalCareUtility.AllowsMedicine(patient.playerSettings.medCare, m.def)) return null;
            return m;
        }

        /// <summary>One of the colony's medicine taken into the doctor's pack (from the shelf they walked to), or null.</summary>
        public static Thing Take(Pawn p, Thing from, int count)
        {
            if (p?.inventory == null || from == null || from.Destroyed || count <= 0) return null;
            var piece = from.SplitOff(Mathf.Min(count, from.stackCount));
            if (piece == null) return null;
            // Kept apart from their own stacks, so what is the colony's stays the colony's (and is never charged as theirs).
            if (!p.inventory.innerContainer.TryAdd(piece, false)) return null;
            return piece;
        }

        /// <summary>What a doctor took from the colony's stores and didn't use goes back down where they stand, the colony's.</summary>
        public static void DropTaken(Pawn p, List<Thing> taken)
        {
            if (p?.inventory == null || taken == null) return;
            foreach (var t in taken.ToList())
            {
                if (t == null || t.Destroyed || t.holdingOwner != p.inventory.innerContainer) continue;
                if (p.Spawned && p.inventory.innerContainer.TryDrop(t, p.Position, p.Map, ThingPlaceMode.Near, out var dropped)) dropped?.SetForbidden(false, false);
            }
            taken.Clear();
        }

        /// <summary>
        /// The tend done, the game's own: with the medicine they fetched from the colony's stores, else their own (a dose
        /// charged at its worth and the markup), else none; counted for the board.
        /// </summary>
        public static void Tended(Pawn doctor, Pawn x, List<Thing> taken)
        {
            if (doctor == null || x == null || x.Dead) return;
            var w = Hired.ContractOf(doctor)?.work;
            Medicine med = taken?.OfType<Medicine>().FirstOrDefault(m => !m.Destroyed);
            bool own = false;
            if (med == null && w != null && w.ownMedicine)
            {
                med = OwnMedicine(doctor, x, taken);
                own = med != null;
            }
            TendUtility.DoTend(doctor, x, med);
            if (w == null) return;
            w.tended++;
            if (own)
            {
                w.doses++;
                w.earned += HandsMath.MedicineDose(med.def.BaseMarketValue);
            }
        }

        /// <summary>An operation the colony asked for that this doctor can do now: its patient in bed, its ingredients to hand.</summary>
        private static Job OperationJob(ServiceContract c, Pawn p)
        {
            foreach (var x in Patients(p.Map))
            {
                if (x == p || x.Dead || !x.Spawned || !x.InBed() || x.health?.surgeryBills == null || x.health.surgeryBills.Count == 0) continue;
                if (!p.CanReserveAndReach(x, PathEndMode.Touch, Danger.Some)) continue;
                foreach (var bill in x.health.surgeryBills.Bills)
                {
                    if (!(bill is Bill_Medical bm) || bm.suspended || bm.recipe == null || !bm.ShouldDoNow()) continue;
                    if (!bm.recipe.PawnSatisfiesSkillRequirements(p)) continue;
                    var parts = Ingredients(p, bm, c.work.ownMedicine);
                    if (parts == null) continue;
                    var job = JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredSurgery, x);
                    job.bill = bm;
                    job.targetQueueB = parts.Select(t => new LocalTargetInfo(t.thing)).ToList();
                    job.countQueue = parts.Select(t => t.count).ToList();
                    return job;
                }
            }
            return null;
        }

        /// <summary>
        /// What an operation takes from the colony's stores (in storage, not forbidden, as the bill allows), each with how many;
        /// the medicine from the doctor's own pack when that was the bargain. Null when something is missing.
        /// </summary>
        private static List<(Thing thing, int count)> Ingredients(Pawn p, Bill_Medical bill, bool own)
        {
            var list = new List<(Thing thing, int count)>();
            var used = new Dictionary<Thing, int>();
            foreach (var ic in bill.recipe.ingredients)
            {
                int need = Mathf.CeilToInt(ic.GetBaseCount());
                if (own)
                {
                    var m = p.inventory?.innerContainer?.OfType<Medicine>().FirstOrDefault(x => ic.filter.Allows(x) && bill.ingredientFilter.Allows(x));
                    if (m != null)
                    {
                        used.TryGetValue(m, out int u);
                        int n = Mathf.Min(need, m.stackCount - u);
                        if (n > 0)
                        {
                            used[m] = u + n;
                            need -= n;
                        }
                    }
                }
                if (need <= 0) continue;
                var req = ic.filter.BestThingRequest;
                var near = p.Map.listerThings.ThingsMatching(req)
                    .Where(t => t.Spawned && ic.filter.Allows(t) && bill.ingredientFilter.Allows(t) && StoreUtility.IsInAnyStorage(t) && !t.IsForbidden(Faction.OfPlayer)
                                && p.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some))
                    .OrderBy(t => t.Position.DistanceToSquared(p.Position)).Take(10);
                foreach (var t in near)
                {
                    used.TryGetValue(t, out int u);
                    int n = Mathf.Min(need, t.stackCount - u);
                    if (n <= 0) continue;
                    used[t] = u + n;
                    list.Add((t, n));
                    need -= n;
                    if (need <= 0) break;
                }
                if (need > 0) return null;
            }
            return list;
        }

        /// <summary>
        /// The operation done, the game's own: the ingredients (what they fetched, and their own medicine for the rest) used up
        /// and the bill completed on the patient, its success or failure the game's own; the fee and their doses counted.
        /// </summary>
        public static void Operated(Pawn doctor, Pawn x, Bill_Medical bill, List<Thing> taken)
        {
            if (doctor == null || x == null || x.Dead || bill == null || bill.DeletedOrDereferenced) return;
            var w = Hired.ContractOf(doctor)?.work;
            var ings = (taken ?? new List<Thing>()).Where(t => t != null && !t.Destroyed).ToList();
            int ownUsed = 0;
            if (w != null && w.ownMedicine)
                foreach (var ic in bill.recipe.ingredients)
                {
                    int need = Mathf.CeilToInt(ic.GetBaseCount()) - ings.Where(t => ic.filter.Allows(t)).Sum(t => t.stackCount);
                    if (need <= 0) continue;
                    var m = doctor.inventory?.innerContainer?.OfType<Medicine>().FirstOrDefault(t => !ings.Contains(t) && ic.filter.Allows(t));
                    if (m == null) continue;
                    var piece = m.SplitOff(Mathf.Min(need, m.stackCount));
                    ings.Add(piece);
                    ownUsed += piece.stackCount;
                }
            foreach (var t in ings.ToList()) bill.recipe.Worker.ConsumeIngredient(t, bill.recipe, doctor.Map);
            bill.Notify_IterationCompleted(doctor, ings);
            taken?.Clear();
            if (w == null) return;
            w.ops++;
            w.earned += w.fee;
            if (ownUsed > 0)
            {
                w.doses += ownUsed;
                w.earned += ownUsed * HandsMath.MedicineDose(Hands.MedicineOf(w.age).BaseMarketValue);
            }
        }

        // ================= A master who teaches =================

        /// <summary>The lesson's hour, every day.</summary>
        public const int LessonHour = 10;

        /// <summary>A student who can sit with the master now: the colony's, here, up and awake, not drafted, called away or worn out, not in their sleeping hours.</summary>
        public static bool CanSit(Pawn s, Map map, WorkOrder w)
        {
            if (s == null || s.Dead || !s.Spawned || s.Map != map || s.Faction != Faction.OfPlayer || !s.Awake() || s.InBed()) return false;
            if (!PlayOuts.CanJoin(s) || PlayOuts.NeedsPress(s)) return false;
            if (s.timetable?.CurrentAssignment == TimeAssignmentDefOf.Sleep) return false;
            return w?.skill != null && s.skills?.GetSkill(w.skill) is SkillRecord r && !r.TotallyDisabled;
        }

        /// <summary>
        /// The lesson, once a day at its hour: the master goes to the lesson's place by the colony's middle and the students who
        /// can come sit with them (taken from what they were doing, as the colony asked); nobody who can't is called.
        /// </summary>
        private static void TeachHour(ServiceContract c, List<Pawn> here, int now)
        {
            var w = c.work;
            var map = c.home;
            int day = GenDate.DaysPassed;
            if (w?.skill == null || w.lessonDay == day || GenLocalDate.HourOfDay(map) != LessonHour || MapFacts.ThreatOn(map)) return;
            var master = here.FirstOrDefault(p => !p.Downed && p.Awake() && !p.InMentalState);
            if (master == null || HandsDefOf.Rimfolk_HiredTeach == null || HandsDefOf.Rimfolk_HiredLesson == null) return;
            w.lessonDay = day;
            var come = w.students.Where(s => CanSit(s, map, w)).ToList();
            if (come.Count == 0)
            {
                // apart: the master waits at the lesson's place and nobody comes; told once that day.
                Tell.Message(NewsKind.World, Importance.Flavor, map, W("CC_Work_Lesson_Nobody", master.Named("MASTER"), w.skill.label.Named("SKILL")), new LookTargets(master),
                    MessageTypeDefOf.SilentInput);
                return;
            }
            int ticks = Mathf.RoundToInt(ServiceMath.LessonHours * GenDate.TicksPerHour);
            var spot = LessonSpot(map, master);
            var teach = JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredTeach, spot);
            teach.count = ticks + GenDate.TicksPerHour / 2;
            // together: the master walks to the lesson's place; the students go to them there.
            master.jobs.StartJob(teach, JobCondition.InterruptForced, null, false, true);
            foreach (var s in come)
            {
                var job = JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredLesson, master);
                job.count = ticks;
                if (s.Drafted) continue;
                s.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            }
            w.lessons++;
            Speech.Say(master, W("CC_Work_Line_Lesson"));
            Tell.Message(NewsKind.World, Importance.Flavor, map, W("CC_Work_Lesson_Begins", master.Named("MASTER"), w.skill.label.Named("SKILL"),
                TextUtil.JoinAnd(come.Select(s => s.LabelShort).ToList()).Named("STUDENTS")), new LookTargets(master), MessageTypeDefOf.SilentInput);
        }

        /// <summary>Where a lesson is held: a free spot by the colony's middle the master can reach.</summary>
        public static IntVec3 LessonSpot(Map map, Pawn master)
        {
            var mid = CampSite.ColonyCenter(map);
            return CellFinder.TryFindRandomCellNear(mid, map, 8, c => c.Standable(map) && c.GetEdifice(map) == null && !c.Fogged(map) && master.CanReach(c, PathEndMode.OnCell, Danger.Some),
                out var cell) ? cell : master.Position;
        }

        /// <summary>A student at the master's side learns: by the game's own learning, at the lesson's rate for how far below the master they stand; counted.</summary>
        public static void Learn(Pawn master, Pawn student, int delta)
        {
            var w = Hired.ContractOf(master)?.work;
            if (w?.skill == null || student?.skills == null) return;
            int i = w.students.IndexOf(student);
            if (i < 0) return;
            var rec = student.skills.GetSkill(w.skill);
            if (rec == null || rec.TotallyDisabled) return;
            int ml = master.skills?.GetSkill(w.skill)?.Level ?? w.level;
            float xp = HandsMath.LessonXpPerHour(ml, rec.Level) / GenDate.TicksPerHour * delta;
            if (xp <= 0f) return;
            float factor = rec.LearnRateFactor();
            rec.Learn(xp);
            while (w.learnt.Count <= i) w.learnt.Add(0f);
            w.learnt[i] += xp * factor;
        }

        /// <summary>The student nearest the master at their lesson, to face and speak to.</summary>
        public static Pawn StudentNear(Pawn master)
        {
            var w = Hired.ContractOf(master)?.work;
            if (w == null) return null;
            return w.students.Where(s => s != null && s.Spawned && s.Map == master.Map && s.CurJobDef == HandsDefOf.Rimfolk_HiredLesson && s.Position.InHorDistOf(master.Position, 6f))
                .OrderBy(s => s.Position.DistanceToSquared(master.Position)).FirstOrDefault();
        }

        // ================= A tamer =================

        /// <summary>
        /// The tamer's next step: a wild animal named and not yet given up on, calm and on its feet, not tried within the game's
        /// own wait between tries; else one of the colony's animals named that has training wanted and isn't due a rest from it.
        /// </summary>
        public static Job TamerJob(ServiceContract c, Pawn p)
        {
            if (p.WorkTypeIsDisabled(WorkTypeDefOf.Handling)) return null;
            var w = c.work;
            while (w.tries.Count < c.targets.Count) w.tries.Add(0);
            for (int i = 0; i < c.targets.Count; i++)
            {
                if (!(c.targets[i] is Pawn a) || a.Dead || !a.Spawned || a.Map != p.Map || a.Downed || a.InMentalState) continue;
                if (TrainableUtility.TrainedTooRecently(a)) continue;
                if (a.Faction == null)
                {
                    if (w.tries[i] < 0 || w.tries[i] >= ServiceMath.TameTries || !p.CanReserveAndReach(a, PathEndMode.Touch, Danger.Some)) continue;
                    return JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredTame, a);
                }
                if (w.train && a.Faction == Faction.OfPlayer && a.training?.NextTrainableToTrain() != null && Callers.CanHold(a, p.Map)
                    && p.CanReserveAndReach(a, PathEndMode.Touch, Danger.Some))
                    return JobMaker.MakeJob(HandsDefOf.Rimfolk_HiredTrain, a);
            }
            return null;
        }

        private static readonly FieldInfo tameCurve = AccessTools.Field(typeof(InteractionWorker_RecruitAttempt), "TameChanceFactorCurve_Wildness");

        /// <summary>How the animal's wildness weighs on a try to tame it: the game's own curve, else HandsMath's.</summary>
        public static float TameFactor(float wildness)
        {
            try
            {
                if (tameCurve?.GetValue(null) is SimpleCurve curve) return curve.Evaluate(wildness);
            }
            catch (Exception)
            {
            }
            return HandsMath.WildnessFactor(wildness);
        }

        /// <summary>
        /// One try to tame, the game's own odds (the tamer's taming chance, the animal's wildness): tamed, it is the colony's
        /// (for the colony, never the tamer's people) and the fee is earned; else a try is counted, the animal may turn on the
        /// tamer at the game's own risk for that beast (the tamer's alone), and after enough tries they give it up.
        /// </summary>
        public static void TameTry(Pawn tamer, Pawn a)
        {
            var c = Hired.ContractOf(tamer);
            var w = c?.work;
            if (w == null || a == null || a.Dead || a.Faction != null || !a.Spawned) return;
            var map = a.Map;
            while (w.tries.Count < c.targets.Count) w.tries.Add(0);
            int i = c.targets.IndexOf(a);
            float wild = Hands.Wildness(a);
            float chance = HandsMath.TameChance(tamer.GetStatValue(StatDefOf.TameAnimalChance), TameFactor(wild));
            tamer.skills?.Learn(SkillDefOf.Animals, 120f);
            if (Rand.Chance(chance))
            {
                var colony = Faction.OfPlayer;
                // The animal is tamed for the colony, never for the tamer's own people (the game's own taming would give it theirs).
                a.SetFaction(colony);
                map.designationManager.TryRemoveDesignationOn(a, DesignationDefOf.Tame);
                w.tamed++;
                w.earned += Mathf.Max(1, Mathf.RoundToInt(HandsMath.TameFee(w.age, wild) * Mathf.Max(0.1f, w.rate)));
                FleckMaker.ThrowMetaIcon(a.Position, map, FleckDefOf.Heart);
                Speech.Say(tamer, W("CC_Work_Line_Tamed"));
                // apart: told as it happens, the animal on the map.
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Work_Tamed", tamer.Named("TAMER"), a.LabelShort.Named("ANIMAL")), new LookTargets(a), MessageTypeDefOf.PositiveEvent);
                return;
            }
            if (i >= 0) w.tries[i]++;
            w.failed++;
            // The game's own risk of that beast turning on whoever tries to tame it: here on the tamer alone, their risk.
            if (Rand.Chance(a.RaceProps.manhunterOnTameFailChance) && JobDefOf.AttackMelee != null)
            {
                var job = JobMaker.MakeJob(JobDefOf.AttackMelee, tamer);
                job.killIncappedTarget = false;
                job.expiryInterval = 1500;
                job.checkOverrideOnExpire = true;
                a.jobs?.StartJob(job, JobCondition.InterruptForced, null, false, true);
                // apart: told as it happens, the animal at the tamer on the map.
                Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Work_TameTurned", a.LabelShort.Named("ANIMAL"), tamer.Named("TAMER")), new LookTargets(a), MessageTypeDefOf.NegativeEvent);
            }
            else if (i >= 0 && w.tries[i] >= ServiceMath.TameTries)
                // apart: told as they give it up.
                Tell.Message(NewsKind.World, Importance.Flavor, map, W("CC_Work_TameGivenUp", tamer.Named("TAMER"), a.LabelShort.Named("ANIMAL")), new LookTargets(a), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>One session of training, the game's own odds and steps (the animal keeps the master it had); a skill learnt for good earns the fee.</summary>
        public static void TrainTry(Pawn trainer, Pawn a)
        {
            var w = Hired.ContractOf(trainer)?.work;
            if (w == null || a?.training == null || a.Dead) return;
            var td = a.training.NextTrainableToTrain();
            if (td == null) return;
            trainer.skills?.Learn(SkillDefOf.Animals, 80f);
            if (!Rand.Chance(HandsMath.TrainChance(trainer.GetStatValue(StatDefOf.TrainAnimalChance), Hands.Wildness(a)))) return;
            bool had = a.training.HasLearned(td);
            R8CCamps.TrainKeepingMaster(a, td, trainer);
            if (had || !a.training.HasLearned(td)) return;
            w.trained++;
            w.earned += Mathf.Max(1, w.fee);
            // apart: told as the animal learns it for good.
            Tell.Message(NewsKind.World, Importance.Flavor, a.Map, W("CC_Work_Trained", trainer.Named("TAMER"), a.LabelShort.Named("ANIMAL"), td.label.Named("SKILL")), new LookTargets(a),
                MessageTypeDefOf.PositiveEvent);
        }
    }
}
