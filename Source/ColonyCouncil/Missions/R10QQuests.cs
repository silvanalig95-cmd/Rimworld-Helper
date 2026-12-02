using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class R10QDefOf
    {
        public static JobDef Rimfolk_R10Q_Mend;
        public static JobDef Rimfolk_R10Q_Cook;
        public static JobDef Rimfolk_R10Q_Carve;
        public static JobDef Rimfolk_R10Q_Watch;

        static R10QDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(R10QDefOf));
    }

    /// <summary>A quest of round 10 that marks ground on the colony's map while it runs (drawn as the keepsake's search area is).</summary>
    public interface IR10QArea
    {
        /// <summary>The cells marked now; false when nothing is marked.</summary>
        bool Marked(Mission m, Map map, out List<IntVec3> cells);
    }

    /// <summary>
    /// What content round 10's six quests at home share (the workers in Workers_MissionR10Q.cs and Workers_MissionR10Q2.cs, the
    /// pure rules in R10QMath.cs): the open quest of a kind, the reward, the colony's benches by what they make (a smithy for
    /// weapons, a stove for meals, an art bench), the old fighter's weapon and the old one's dish by the asking people's ways
    /// (every enabled mod's, Things/ThingRoles.cs), the ore of the colony's rock, and a marked rectangle kept in a mission.
    /// </summary>
    public static class R10Q
    {
        private static int Now => Find.TickManager.TicksGame;

        public static bool IsOurs(Mission m) => m != null && R10QMath.IsKind(m.kind);

        /// <summary>The open quest of this kind, if any (a plain loop: the jobs ask it every tick).</summary>
        public static Mission Open(string kind)
        {
            var all = Missions.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Open && all[i].kind == kind)
                    return all[i];
            return null;
        }

        /// <summary>The quest of this kind under way at this home, if any.</summary>
        public static Mission Active(string kind, Map map)
        {
            if (map == null) return null;
            var all = Missions.All;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m.Open && m.state == MissionState.Active && m.kind == kind && m.Map == map) return m;
            }
            return null;
        }

        public static int Reward(R10QQuest q, Faction f, Map map) => R10QMath.Reward(q, HomeQuests.AgeOf(f), Ages.IsEmpire(f), LivingEvents.WealthFactor(map), Rand.Value);

        // ---------------- A marked rectangle ----------------

        /// <summary>A rectangle kept in the mission: its corners in <see cref="Mission.area"/> and <see cref="Mission.cell"/>.</summary>
        public static CellRect Rect(Mission m) => m == null || !m.area.IsValid || !m.cell.IsValid ? CellRect.Empty : CellRect.FromLimits(m.area, m.cell);

        public static void SetRect(Mission m, CellRect r)
        {
            m.area = new IntVec3(r.minX, 0, r.minZ);
            m.cell = new IntVec3(r.maxX, 0, r.maxZ);
        }

        public static List<IntVec3> Cells(Mission m, Map map)
        {
            var r = Rect(m);
            if (map == null || r.Area <= 0) return new List<IntVec3>();
            return r.Cells.Where(c => c.InBounds(map)).ToList();
        }

        /// <summary>A rectangle against one side of the map: <paramref name="side"/> 0 south, 1 east, 2 north, 3 west; <paramref name="from"/> cells in from that edge, <paramref name="depth"/> deep, <paramref name="length"/> long, its middle at <paramref name="along"/>.</summary>
        public static CellRect AgainstSide(Map map, int side, int from, int depth, int length, int along)
        {
            int sx = map.Size.x, sz = map.Size.z;
            int half = length / 2;
            switch (side)
            {
                case 0: return CellRect.FromLimits(along - half, from, along - half + length - 1, from + depth - 1).ClipInsideMap(map);
                case 2: return CellRect.FromLimits(along - half, sz - from - depth, along - half + length - 1, sz - from - 1).ClipInsideMap(map);
                case 1: return CellRect.FromLimits(sx - from - depth, along - half, sx - from - 1, along - half + length - 1).ClipInsideMap(map);
                default: return CellRect.FromLimits(from, along - half, from + depth - 1, along - half + length - 1).ClipInsideMap(map);
            }
        }

        /// <summary>The side of the map a cell lies against (0 south, 1 east, 2 north, 3 west) and where along it.</summary>
        public static int SideOf(Map map, IntVec3 c, out int along)
        {
            int dS = c.z, dN = map.Size.z - 1 - c.z, dW = c.x, dE = map.Size.x - 1 - c.x;
            int min = Mathf.Min(Mathf.Min(dS, dN), Mathf.Min(dW, dE));
            if (min == dS)
            {
                along = c.x;
                return 0;
            }
            if (min == dN)
            {
                along = c.x;
                return 2;
            }
            along = c.z;
            return min == dE ? 1 : 3;
        }

        // ---------------- The colony's benches ----------------

        private static readonly Dictionary<ThingDef, bool> smithy = new Dictionary<ThingDef, bool>(), stove = new Dictionary<ThingDef, bool>(), art = new Dictionary<ThingDef, bool>();

        private static bool Makes(Dictionary<ThingDef, bool> cache, ThingDef def, Func<ThingDef, bool> what)
        {
            if (def == null) return false;
            if (cache.TryGetValue(def, out bool b)) return b;
            try
            {
                b = def.AllRecipes != null && def.AllRecipes.Any(r => r?.ProducedThingDef != null && what(r.ProducedThingDef));
            }
            catch
            {
                b = false;
            }
            cache[def] = b;
            return b;
        }

        /// <summary>A bench that makes weapons (the game's smithies and machining table, every mod's forge).</summary>
        public static bool IsSmithy(ThingDef d) => Makes(smithy, d, p => p.IsWeapon);

        /// <summary>A bench that cooks meals (the game's stoves and campfire, every mod's oven or hearth).</summary>
        public static bool IsStove(ThingDef d) => Makes(stove, d, p => p.ingestible != null && p.ingestible.IsMeal);

        /// <summary>A bench that makes works of art (the game's sculptor's table, every mod's art bench).</summary>
        public static bool IsArtBench(ThingDef d) => Makes(art, d, p => p.HasComp(typeof(CompArt)));

        /// <summary>The colony's benches of a kind that can be worked now (powered, fuelled, not broken or burning), the fastest first.</summary>
        public static IEnumerable<Building_WorkTable> Benches(Map map, Func<ThingDef, bool> kind)
        {
            if (map == null) return Enumerable.Empty<Building_WorkTable>();
            return map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>()
                .Where(b => b.Spawned && kind(b.def) && b.def.hasInteractionCell && !b.IsBurning() && b.CurrentlyUsableForBills())
                .OrderByDescending(b => b.GetStatValue(StatDefOf.WorkTableWorkSpeedFactor));
        }

        /// <summary>One of those benches a pawn can reach and use now (or any, with no pawn).</summary>
        public static Building_WorkTable Bench(Map map, Pawn p, Func<ThingDef, bool> kind) =>
            Benches(map, kind).FirstOrDefault(b => p == null || !b.IsForbidden(p) && p.CanReserveAndReach(b, PathEndMode.InteractionCell, Danger.Some));

        // ---------------- The old fighter's weapon ----------------

        /// <summary>
        /// A blade of the asking people's ways that wears and has a quality (a tribe's, a medieval smith's, a modern or spacer
        /// people's, from the game, its DLCs and every enabled mod: Things/ThingRoles.cs, the blade's role); the game's own
        /// gladius, longsword or knife where none fits.
        /// </summary>
        public static ThingDef BladeFor(Faction f, Map map)
        {
            bool Fits(ThingDef d) => d != null && d.useHitPoints && d.HasComp(typeof(CompQuality)) && d.IsWeapon;
            var d1 = ThingRoles.From(ThingRole.Blade, f, map, 0, Fits);
            if (d1 != null) return d1;
            foreach (var n in new[] { "MeleeWeapon_Gladius", "MeleeWeapon_LongSword", "MeleeWeapon_Knife" })
            {
                var d = DefDatabase<ThingDef>.GetNamedSilentFail(n);
                if (Fits(d)) return d;
            }
            return null;
        }

        /// <summary>The weapon as it comes: of good or normal quality, of a material it may be made of, worn to a share of its condition.</summary>
        public static Thing MakeWorn(ThingDef def, float worn)
        {
            if (def == null) return null;
            ThingDef stuff = null;
            if (def.MadeFromStuff)
            {
                var steel = ThingDefOf.Steel;
                stuff = def.stuffCategories != null && steel?.stuffProps?.categories != null && steel.stuffProps.categories.Any(c => def.stuffCategories.Contains(c))
                    ? steel
                    : GenStuff.DefaultStuffFor(def);
            }
            var t = ThingMaker.MakeThing(def, stuff);
            try
            {
                t.TryGetComp<CompQuality>()?.SetQuality(Rand.Chance(0.4f) ? QualityCategory.Good : QualityCategory.Normal, ArtGenerationContext.Outsider);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: the weapon's quality", e);
            }
            t.HitPoints = Mathf.Clamp(Mathf.RoundToInt(t.MaxHitPoints * worn), 1, t.MaxHitPoints);
            return t;
        }

        // ---------------- The old one's dish ----------------

        /// <summary>A fine or lavish dish of the asking people's ways (every enabled mod's dishes: Things/ThingRoles.cs, the feast's role); the game's fine meal where none fits.</summary>
        public static ThingDef DishFor(Faction f, Map map) =>
            ThingRoles.From(ThingRole.Feast, f, map, 0, d => d.ingestible != null && d.ingestible.HumanEdible && d.stackLimit >= 1) ?? ThingDefOf.MealFine;

        // ---------------- The ore of the colony's rock ----------------

        /// <summary>
        /// The kinds of ore the game would scatter in rock (the game's and every enabled mod's resource rock): what each gives
        /// when mined, a thing that stacks and is worth something. Their scatter commonality is how likely each is.
        /// </summary>
        public static List<ThingDef> Ores() =>
            DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.building != null && d.building.isResourceRock && d.building.mineableThing != null
                                                                  && d.building.mineableScatterCommonality > 0f && d.building.mineableYield > 0
                                                                  && d.building.mineableThing.stackLimit >= 25 && d.building.mineableThing.BaseMarketValue >= 0.5f).ToList();

        public static ThingDef PickOre() => Ores().RandomElementByWeightWithFallback(d => d.building.mineableScatterCommonality);

        /// <summary>Plain natural rock (not ore, not a wall the colony built).</summary>
        public static bool PlainRock(Map map, IntVec3 c) =>
            c.InBounds(map) && c.GetEdifice(map) is Building b && b.def.building != null && b.def.building.isNaturalRock && !b.def.building.isResourceRock && b.def.mineable;

        /// <summary>
        /// A place for a seam: plain rock that faces open ground the colony can walk to from its middle, seen, not under a thick
        /// mountain roof, with enough plain rock round it for <paramref name="cells"/> of ore and no ore beside it already.
        /// </summary>
        public static bool SeamSpot(Map map, int cells, out IntVec3 spot, out IntVec3 stand)
        {
            spot = stand = IntVec3.Invalid;
            if (map == null) return false;
            var center = CampSite.ColonyCenter(map);
            var tp = TraverseParms.For(TraverseMode.PassDoors, Danger.Some, false);
            // A few thousand cells looked at, never the whole map: open ground beside a face of plain rock.
            int faces = 0;
            for (int i = 0; i < 3000 && faces < 40; i++)
            {
                var c = CellFinder.RandomCell(map);
                if (!c.Standable(map) || c.Fogged(map) || c.Roofed(map) && c.GetRoof(map).isThickRoof) continue;
                var rock = IntVec3.Invalid;
                foreach (var n in GenAdj.CardinalDirections)
                    if (PlainRock(map, c + n) && !(c + n).Fogged(map))
                    {
                        rock = c + n;
                        break;
                    }
                if (!rock.IsValid) continue;
                faces++;
                if (!map.reachability.CanReach(center, c, PathEndMode.OnCell, tp)) continue;
                if (SeamRock(map, rock).Count < cells) continue;
                if (GenRadial.RadialCellsAround(rock, R10QSeamRadius + 1f, true).Any(x => x.InBounds(map) && x.GetEdifice(map) is Building b && b.def.building?.isResourceRock == true)) continue;
                spot = rock;
                stand = c;
                return true;
            }
            return false;
        }

        /// <summary>How far round the seam's first cell its ore lies (cells).</summary>
        public const float R10QSeamRadius = 3.9f;

        /// <summary>
        /// The plain rock round the spot a seam may lie in, the nearest first: never rock that also borders another room or the
        /// outside than the side the spot faces (R9WCouncil.OpensOnto), so digging the seam out never opens a way through a
        /// mountain home's wall or into a cave.
        /// </summary>
        public static List<IntVec3> SeamRock(Map map, IntVec3 spot)
        {
            if (map == null || !spot.IsValid) return new List<IntVec3>();
            R9WCouncil.OpensOnto(map, spot, null, out var side);
            return GenRadial.RadialCellsAround(spot, R10QSeamRadius, true).Where(x => PlainRock(map, x) && !R9WCouncil.OpensOnto(map, x, side, out _))
                .OrderBy(x => x.DistanceToSquared(spot)).ToList();
        }

        /// <summary>The seam: plain rock round the spot made ore (SeamRock), the nearest first, up to <paramref name="n"/> cells, each marked for the colony's miners.</summary>
        public static List<IntVec3> PlaceSeam(Map map, IntVec3 spot, ThingDef ore, int n)
        {
            var placed = new List<IntVec3>();
            if (map == null || ore == null || !spot.IsValid) return placed;
            foreach (var c in SeamRock(map, spot).Take(n).ToList())
            {
                try
                {
                    var old = c.GetEdifice(map);
                    old?.Destroy(DestroyMode.Vanish);
                    var t = GenSpawn.Spawn(ThingMaker.MakeThing(ore), c, map);
                    placed.Add(c);
                    if (map.designationManager.DesignationAt(c, DesignationDefOf.Mine) == null) map.designationManager.AddDesignation(new Designation(c, DesignationDefOf.Mine));
                    // The rock opening on the seam: chips of it and its dust, Quiet Wonders' mining look first.
                    if (placed.Count <= 3 && !QWSweep.Stone(map, c, ore, 2, 0.5f)) FleckMaker.ThrowDustPuff(c.ToVector3Shifted(), map, 0.6f);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 10 quests: the seam", e);
                }
            }
            return placed;
        }

        /// <summary>The seam's ore still standing round the spot.</summary>
        public static int SeamLeft(Map map, IntVec3 spot, ThingDef ore)
        {
            if (map == null || ore == null || !spot.IsValid) return 0;
            return GenRadial.RadialCellsAround(spot, R10QSeamRadius, true).Count(c => c.InBounds(map) && c.GetEdifice(map)?.def == ore);
        }

        // ---------------- Words ----------------

        /// <summary>A line from a pool over someone's head (round 1's own way: {PAWN}, {OTHER}, a tag).</summary>
        public static void Say(Pawn p, string pool, Pawn to = null, string tag = null) => HomeQuests.Say(p, pool, to, tag);

        /// <summary>Whoever of the colony is up and about to deal with it: the best at the skill, else any grown one.</summary>
        public static Pawn Best(Map map, SkillDef skill) => VarietyUtil.Best(map, skill) ?? StorytellerEvents.Adults(map).RandomElementWithFallback();
    }

    // ===================== The marked ground =====================

    /// <summary>The ground a round 10 quest marks (the shelter's plot, the firebreak's strip, the road, the seam), drawn while it runs.</summary>
    public class R10QAreaOverlay : MapComponent
    {
        private static readonly Color Edge = new Color(0.95f, 0.8f, 0.35f, 0.8f);
        private List<IntVec3> cells;
        private int cellsFor = -1;
        /// <summary>The quest's stage the kept cells were marked for: the shelter's plot is drawn only while it is being built (its stage 0).</summary>
        private int cellsStage = -1;

        public R10QAreaOverlay(Map map) : base(map)
        {
        }

        public override void MapComponentUpdate()
        {
            if (map != Find.CurrentMap) return;
            try
            {
                Mission open = null;
                List<IntVec3> marked = null;
                foreach (var m in Missions.All)
                {
                    if (!m.Open || m.state != MissionState.Active || !R10Q.IsOurs(m) || !(Missions.Worker(m) is IR10QArea a) || m.Map != map) continue;
                    // The cells kept while the quest stays at the stage they were marked for: one whose ground is no longer
                    // marked at its next stage (the shelter built) is asked again, and drawn no more.
                    if (cellsFor == m.id && cellsStage == m.stage && cells != null)
                    {
                        open = m;
                        break;
                    }
                    if (!a.Marked(m, map, out marked)) continue;
                    open = m;
                    cells = marked;
                    cellsFor = m.id;
                    cellsStage = m.stage;
                    break;
                }
                if (open == null)
                {
                    cells = null;
                    cellsFor = -1;
                    return;
                }
                if (cells != null && cells.Count > 0) GenDraw.DrawFieldEdges(cells, Edge);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: the ground drawn", e);
            }
        }
    }

    // ===================== Mending at the smithy =====================

    /// <summary>
    /// Mending the old fighter's weapon (Workers_MissionR10Q.cs): to the weapon, carried to one of the colony's benches that
    /// make weapons, an hour's work there with the game's smithing look, the weapon's condition coming back as the work goes
    /// on and the game's own learning in Crafting; set down by the bench again, kept aside, when the work stops.
    /// </summary>
    public class JobDriver_R10QMend : JobDriver
    {
        private float carry;
        [Unsaved] private float perTick = -1f;

        private Thing Bench => job.targetA.Thing;

        private Thing Weapon => job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

        public override string GetReport()
        {
            var m = R10Q.Open(R10QMath.MendKind);
            return "CC_R10Q_Mend_Report".Translate((m?.tale ?? Weapon?.LabelShort ?? "?").Named("THING"), (m?.name ?? "?").Named("OWNER")).Resolve();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref carry, "carry");
        }

        private void PutDown()
        {
            try
            {
                var w = Weapon;
                if (w == null || pawn.carryTracker?.CarriedThing != w) return;
                if (pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out var dropped)) dropped?.SetForbidden(true, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: the weapon set down", e);
            }
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnBurningImmobile(TargetIndex.A);
            this.FailOn(() => !(Bench is Building_WorkTable b) || !b.CurrentlyUsableForBills());
            this.FailOn(() => HappeningWorker_MissionR10QMend.Mending(pawn.Map) != Weapon);
            AddFinishAction(_ => PutDown());
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedOrNull(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            var work = ToilMaker.MakeToil("R10QMend");
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = GenDate.TicksPerHour;
            work.handlingFacing = true;
            work.tickIntervalAction = delta =>
            {
                var w = Weapon;
                var bench = Bench;
                if (w == null || bench == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                pawn.rotationTracker.FaceTarget(bench);
                pawn.skills?.Learn(SkillDefOf.Crafting, R10QMath.MendXpPerTick * delta);
                // The bench's speed read once a stint.
                if (perTick < 0f) perTick = R10QMath.MendPerTick(bench.GetStatValue(StatDefOf.WorkTableWorkSpeedFactor));
                carry += w.MaxHitPoints * perTick * delta;
                if (carry >= 1f)
                {
                    int add = Mathf.FloorToInt(carry);
                    carry -= add;
                    w.HitPoints = Mathf.Min(w.MaxHitPoints, w.HitPoints + add);
                }
                // Sparks off the work now and then: Quiet Wonders' sparks at metal work, the game's own where it is off.
                if (pawn.IsHashIntervalTick(450, delta) && pawn.Map != null)
                {
                    var at = bench.TrueCenter();
                    if (!QWSweep.Sparks(pawn.Map, at)) FleckMaker.ThrowMicroSparks(at, pawn.Map);
                }
                if (w.HitPoints >= w.MaxHitPoints) ReadyForNextToil();
            };
            work.WithEffect(() => DefDatabase<EffecterDef>.GetNamedSilentFail("Smith") ?? EffecterDefOf.ConstructMetal, TargetIndex.A);
            work.WithProgressBar(TargetIndex.A, () => Weapon == null ? 0f : Weapon.HitPoints / (float)Mathf.Max(1, Weapon.MaxHitPoints));
            work.activeSkill = () => SkillDefOf.Crafting;
            yield return work;
            yield return Toils_General.Do(PutDown);
        }
    }

    /// <summary>
    /// The colony's crafters mend the old fighter's weapon while the quest asks for it: part of their smithing work, before
    /// the bills. Given at a bench that makes weapons (the weapon itself is kept aside, forbidden, so nobody else takes it up).
    /// </summary>
    public class WorkGiver_R10QMend : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool Prioritized => true;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => HappeningWorker_MissionR10QMend.Mending(pawn?.Map) == null;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => R10Q.Benches(pawn?.Map, R10Q.IsSmithy).Cast<Thing>();

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var w = HappeningWorker_MissionR10QMend.Mending(pawn.Map);
            if (w == null || !w.Spawned || w.HitPoints >= w.MaxHitPoints) return false;
            if (!(t is Building_WorkTable b) || !R10Q.IsSmithy(b.def) || b.IsForbidden(pawn) || b.IsBurning() || !b.CurrentlyUsableForBills()) return false;
            return pawn.CanReserveAndReach(b, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced)
                   && pawn.CanReserveAndReach(w, PathEndMode.ClosestTouch, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var w = HappeningWorker_MissionR10QMend.Mending(pawn.Map);
            if (w == null) return null;
            var job = JobMaker.MakeJob(R10QDefOf.Rimfolk_R10Q_Mend, t, w);
            job.count = 1;
            return job;
        }
    }

    // ===================== Cooking the old one's dish =====================

    /// <summary>
    /// Cooking the dish an old one of theirs remembers (Workers_MissionR10Q2.cs): at one of the colony's stoves, the raw food
    /// for it taken from the colony's stores when the cooking starts, about an hour and a half of work with the game's own look
    /// of cooking and its learning in Cooking, and the dish set down by the stove, kept aside for them.
    /// </summary>
    public class JobDriver_R10QCook : JobDriver
    {
        private Thing Stove => job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport()
        {
            var m = R10Q.Open(R10QMath.DishKind);
            return "CC_R10Q_Dish_Report".Translate((m?.tale ?? "?").Named("THING"), (m?.name ?? "?").Named("OWNER")).Resolve();
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnBurningImmobile(TargetIndex.A);
            this.FailOn(() => !(Stove is Building_WorkTable b) || !b.CurrentlyUsableForBills());
            this.FailOn(() => HappeningWorker_MissionR10QDish.Cooking(pawn.Map) == null);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            var cook = ToilMaker.MakeToil("R10QCook");
            cook.initAction = () =>
            {
                if (!HappeningWorker_MissionR10QDish.Ingredients(pawn.Map)) EndJobWith(JobCondition.Incompletable);
            };
            cook.defaultCompleteMode = ToilCompleteMode.Delay;
            cook.defaultDuration = R10QMath.DishTicks;
            cook.handlingFacing = true;
            cook.tickIntervalAction = delta =>
            {
                var stove = Stove;
                if (stove != null) pawn.rotationTracker.FaceTarget(stove);
                pawn.skills?.Learn(SkillDefOf.Cooking, R10QMath.DishXpPerTick * delta);
                // A little smoke off the pot now and then, where Quiet Wonders is on.
                if (stove != null && pawn.Map != null && pawn.IsHashIntervalTick(700, delta)) QWSweep.Smoke(pawn.Map, stove.TrueCenter(), 0.35f);
                if (HappeningWorker_MissionR10QDish.Worked(pawn.Map, delta)) ReadyForNextToil();
            };
            cook.WithEffect(() => DefDatabase<EffecterDef>.GetNamedSilentFail("Cook") ?? EffecterDefOf.Research, TargetIndex.A);
            cook.WithProgressBar(TargetIndex.A, () => HappeningWorker_MissionR10QDish.Progress(pawn.Map));
            cook.activeSkill = () => SkillDefOf.Cooking;
            yield return cook;
            yield return Toils_General.Do(() => HappeningWorker_MissionR10QDish.Made(pawn, Stove));
        }
    }

    /// <summary>The colony's cooks make the old one's dish while the quest asks for it: part of their cooking, before the bills.</summary>
    public class WorkGiver_R10QCook : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override bool Prioritized => true;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => HappeningWorker_MissionR10QDish.Cooking(pawn?.Map) == null;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => R10Q.Benches(pawn?.Map, R10Q.IsStove).Cast<Thing>();

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_WorkTable b) || !R10Q.IsStove(b.def) || b.IsForbidden(pawn) || b.IsBurning() || !b.CurrentlyUsableForBills()) return false;
            if (HappeningWorker_MissionR10QDish.Cooking(pawn.Map) == null || !HappeningWorker_MissionR10QDish.CanStart(pawn.Map)) return false;
            return pawn.CanReserveAndReach(b, PathEndMode.InteractionCell, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(R10QDefOf.Rimfolk_R10Q_Cook, t);
    }

    // ===================== The old master at the art bench =====================

    /// <summary>
    /// The old master carving at the colony's art bench (Storylines/StorylineMaster.cs): at the bench's place for the job's
    /// count of ticks, the game's own look of sculpting, chips of the master's own material flying now and then (Quiet
    /// Wonders' first).
    /// </summary>
    public class JobDriver_R10QCarve : JobDriver
    {
        private Thing Bench => job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport() => "CC_R10Q_Master_CarveReport".Translate((Bench?.LabelShort ?? "").Named("BENCH")).Resolve();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => pawn.Map == null || MapFacts.DangerOf(pawn.Map) == StoryDanger.High);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            var work = ToilMaker.MakeToil("R10QCarve");
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = Mathf.Max(600, job.count);
            work.handlingFacing = true;
            work.tickIntervalAction = delta =>
            {
                var bench = Bench;
                if (bench == null) return;
                pawn.rotationTracker.FaceTarget(bench);
                // Chips of the master's own block flying off the work: Quiet Wonders' chips, the game's dust where it is off.
                if (pawn.Map != null && pawn.IsHashIntervalTick(600, delta))
                {
                    var stuff = job.thingDefToCarry;
                    if (!QWSweep.Wreck(pawn.Map, bench.Position, stuff, 0.3f)) FleckMaker.ThrowDustPuff(bench.TrueCenter(), pawn.Map, 0.4f);
                }
            };
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.WithEffect(() => DefDatabase<EffecterDef>.GetNamedSilentFail("Sculpt") ?? EffecterDefOf.ConstructMetal, TargetIndex.A);
            yield return work;
        }
    }

    /// <summary>
    /// One of the colony's carvers beside the old master at the bench (Storylines/StorylineMaster.cs): at a place by the
    /// bench, watching and handing tools while the master carves, the game's own learning in Artistic; an hour at most at a
    /// time, and over when the master stops.
    /// </summary>
    public class JobDriver_R10QWatch : JobDriver
    {
        /// <summary>Ticks watched not yet counted in the storyline (counted every few hundred, and when the stint ends).</summary>
        [Unsaved] private int pending;

        private Thing Bench => job.targetA.Thing;

        private void Flush()
        {
            if (pending <= 0) return;
            HappeningWorker_R10QMasterStay.Watched(pawn, pending);
            pending = 0;
        }

        private Pawn Master => job.targetB.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetC, job, 1, -1, null, errorOnFailed);

        public override string GetReport() => "CC_R10Q_Master_WatchReport".Translate((Master?.LabelShort ?? "?").Named("MASTER")).Resolve();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOnDespawnedOrNull(TargetIndex.B);
            this.FailOn(() => Master == null || Master.CurJobDef != R10QDefOf.Rimfolk_R10Q_Carve);
            AddFinishAction(_ => Flush());
            yield return Toils_Goto.GotoCell(TargetIndex.C, PathEndMode.OnCell);
            var watch = ToilMaker.MakeToil("R10QWatch");
            watch.defaultCompleteMode = ToilCompleteMode.Delay;
            watch.defaultDuration = GenDate.TicksPerHour;
            watch.handlingFacing = true;
            watch.socialMode = RandomSocialMode.Off;
            watch.tickIntervalAction = delta =>
            {
                if (Bench != null) pawn.rotationTracker.FaceTarget(Bench);
                pawn.skills?.Learn(SkillDefOf.Artistic, MasterFlow.WatchXpPerTick * delta);
                pending += delta;
                if (pending >= 250) Flush();
            };
            watch.activeSkill = () => SkillDefOf.Artistic;
            yield return watch;
        }
    }

    /// <summary>The colony's carvers go and work beside the old master while the master carves: part of their art work, before the bills.</summary>
    public class WorkGiver_R10QWatch : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool Prioritized => true;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => HappeningWorker_R10QMasterStay.Carving(pawn?.Map, out _, out _) == null;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            var master = HappeningWorker_R10QMasterStay.Carving(pawn?.Map, out _, out _);
            if (master != null) yield return master;
        }

        /// <summary>A place to stand beside the bench, not its own place of work, free.</summary>
        private static IntVec3 Place(Pawn pawn, Thing bench)
        {
            var map = bench.Map;
            foreach (var c in GenAdj.CellsAdjacent8Way(bench).OrderBy(c => c.DistanceToSquared(bench.InteractionCell)))
                if (c.InBounds(map) && c != bench.InteractionCell && c.Standable(map) && c.GetFirstPawn(map) == null && pawn.CanReserveAndReach(c, PathEndMode.OnCell, Danger.Some))
                    return c;
            return IntVec3.Invalid;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var master = HappeningWorker_R10QMasterStay.Carving(pawn.Map, out var bench, out _);
            if (master == null || t != master || bench == null || pawn == master || pawn.WorkTagIsDisabled(WorkTags.Artistic)) return false;
            if (pawn.Map.mapPawns.FreeColonistsSpawned.Count(p => p.CurJobDef == R10QDefOf.Rimfolk_R10Q_Watch) >= 2) return false;
            return Place(pawn, bench).IsValid;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var master = HappeningWorker_R10QMasterStay.Carving(pawn.Map, out var bench, out _);
            if (master == null || bench == null) return null;
            var at = Place(pawn, bench);
            return at.IsValid ? JobMaker.MakeJob(R10QDefOf.Rimfolk_R10Q_Watch, bench, master, at) : null;
        }
    }

    // ===================== Dev mode =====================

    /// <summary>Dev mode ("Rimfolk", "Round 10 quests: ..."): offer one of the six now, bring on what the open one waits for now, and start either storyline.</summary>
    public static class R10QDebug
    {
        private static void Say(string text) => Messages.Message("Round 10 quests: " + text, MessageTypeDefOf.SilentInput, false);

        public static readonly string[] Defs =
        {
            "Rimfolk_Mission_R10QMend", "Rimfolk_Mission_R10QShelter", "Rimfolk_Mission_R10QSeam", "Rimfolk_Mission_R10QDish", "Rimfolk_Mission_R10QFirebreak",
            "Rimfolk_Mission_R10QSnowRoad"
        };

        [DebugAction("Rimfolk", "Round 10 quests: offer one now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugOffer()
        {
            var map = Find.CurrentMap;
            var options = new List<FloatMenuOption>();
            foreach (string n in Defs)
            {
                var def = DefDatabase<IncidentDef>.GetNamedSilentFail(n);
                if (def == null) continue;
                options.Add(new FloatMenuOption(def.label, () =>
                {
                    var open = Missions.All.FirstOrDefault(m => m.Open);
                    if (open != null)
                    {
                        Say("another mission is open (" + open.title + "); end it first.");
                        return;
                    }
                    var parms = StorytellerUtility.DefaultParmsNow(def.category ?? IncidentCategoryDefOf.Misc, map);
                    parms.forced = true;
                    bool ok = def.Worker.TryExecute(parms);
                    Say(ok ? def.label + " offered: it is in the Quests tab." : def.label + " can't be offered here now (no people at peace to ask, the wrong season, or nothing on the map it needs).");
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        [DebugAction("Rimfolk", "Round 10 quests: what the open one waits for comes now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugNow()
        {
            var m = Missions.All.FirstOrDefault(x => x.Open && x.state == MissionState.Active && R10Q.IsOurs(x));
            if (m == null)
            {
                Say("no quest of round 10 under way.");
                return;
            }
            m.due = Find.TickManager.TicksGame;
            m.lastLook = Find.TickManager.TicksGame - GenDate.TicksPerDay;
            Say(m.title + ": its next step comes at the next look.");
        }

        [DebugAction("Rimfolk", "Storylines: start the master's last work now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugMaster() => StorylinesDebug.Start(MasterFlow.Key);

        [DebugAction("Rimfolk", "Storylines: start the deserter now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DebugDeserter() => StorylinesDebug.Start(DeserterFlow.Key);
    }
}
