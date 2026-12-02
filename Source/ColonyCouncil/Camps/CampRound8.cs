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
    // The content round's eighth part, its camps (docs/content-round-8-camps-world.md, R8C-C1 to R8C-C5; Defs/CampDefs/
    // Rimfolk_Round8_Camps.xml): mahouts with their elephant, well-diggers, a snow crew, beach-seiners and horse-breakers,
    // each for a land or a season the camps had little of (the jungle, the desert and the dry years, the snowy winters, the
    // sea's shore). Each is a camp kind with ways of its own (Camps/CampWorker.cs), its state kept with the camp (a
    // CampWorkState of a few values and single references, no collection); the pure rules are World/Variety/
    // Round8CampsWorldMath.cs. What they make, catch or are given goes into their store like any camp's; what the colony
    // gets is set out at the edge of their camp, or made where the words say (a well, cleared paths, an animal taught).

    /// <summary>What the round's camps share: their kinds, a cell beside the colony's own ground, and the land's climate as they read it.</summary>
    public static class R8CCamps
    {
        public const string Mahouts = "Rimfolk_Camp_Mahouts", WellDiggers = "Rimfolk_Camp_WellDiggers", SnowCrew = "Rimfolk_Camp_SnowCrew",
            Seiners = "Rimfolk_Camp_Seiners", Breakers = "Rimfolk_Camp_Breakers";

        public static readonly string[] Kinds = { Mahouts, WellDiggers, SnowCrew, Seiners, Breakers };

        public static int Now => Find.TickManager.TicksGame;

        /// <summary>A free cell near <paramref name="target"/> this one can reach and stand on (also by the colony's own ground: work it asked for).</summary>
        public static IntVec3 Beside(Map map, Pawn p, IntVec3 target, int radius)
        {
            if (map == null || p == null || !target.IsValid) return IntVec3.Invalid;
            return CellFinder.TryFindRandomCellNear(target, map, radius, x => x != target && x.Standable(map) && x.GetEdifice(map) == null && x.GetFirstPawn(map) == null && !x.Fogged(map)
                                                                            && p.CanReach(x, PathEndMode.OnCell, Danger.Some), out var cell)
                ? cell
                : IntVec3.Invalid;
        }

        /// <summary>Their own animals at the camp, up and about.</summary>
        public static List<Pawn> Beasts(Camp c) =>
            c?.herd?.Where(x => x != null && !x.Dead && x.Spawned && !x.Downed && x.Map == c.map && !x.InMentalState).ToList() ?? new List<Pawn>();

        /// <summary>The land's climate: a dry season now, or a drought year (Weather/LandClimate.cs; an ordinary season with the climate off).</summary>
        public static bool DrySeason(Map map) => map != null && LandClimate.SeasonNow(map).kind == SeasonKind.Dry;

        public static bool DroughtYear(Map map) => map != null && (LandClimate.SeasonNow(map).yearKind == YearKind.Drought || LandClimate.YearNow(map).kind == YearKind.Drought);

        /// <summary>The land's climate: a snowy season, or a hard cold one, now.</summary>
        public static bool SnowySeason(Map map)
        {
            if (map == null) return false;
            var ch = LandClimate.SeasonNow(map);
            return ch.kind == SeasonKind.Snowy || ch.kind == SeasonKind.Cold && ch.extreme;
        }

        /// <summary>Silver paid for work they never got to, carried back to the gate by one of them (the round 3 camps' way).</summary>
        public static void Refund(Camp c, int fee, string key, Pawn colonist) => CampRound3.Refund(c, fee, key, colonist);

        /// <summary>
        /// One step of a lesson given to one of the colony's animals by someone not of the colony (a horse-breaker, a visiting
        /// trainer): the game's own training, but the animal keeps the master it had. The game makes whoever finishes its
        /// obedience its master when it has none, and a visitor who walks off the land is no master for the colony's animal.
        /// </summary>
        public static void TrainKeepingMaster(Pawn a, TrainableDef td, Pawn trainer)
        {
            if (a?.training == null || td == null) return;
            var before = a.playerSettings?.Master;
            a.training.Train(td, trainer);
            var after = a.playerSettings?.Master;
            if (after != before && after != null && after.Faction != a.Faction) a.playerSettings.Master = before;
        }

        /// <summary>
        /// A splash where the water is worked: Quiet Wonders' splashes and rings where it is on (Integrations/QWPCamps.cs),
        /// with <paramref name="haul"/> the sound of fish in the net too; the game's own after.
        /// </summary>
        public static void Splash(Map map, IntVec3 at, bool haul = false)
        {
            if (map == null || !at.IsValid || !at.InBounds(map)) return;
            try
            {
                if (QWPCamps.SplashBurst(map, at, haul) == 0) FleckMaker.WaterSplash(at.ToVector3Shifted(), map, 1.6f, 4f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: a splash", e);
            }
        }
    }

    // ===================== R8C-C1. Mahouts =====================

    public class R8CMahoutState : CampWorkState
    {
        /// <summary>Spells their elephant was worked by the picket, and taken down to bathe; the water it bathes at.</summary>
        public int worked, bathed;
        public IntVec3 water = IntVec3.Invalid;
        public int waterDay = -1;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref worked, "worked");
            Scribe_Values.Look(ref bathed, "bathed");
            Scribe_Values.Look(ref water, "water", IntVec3.Invalid);
            Scribe_Values.Look(ref waterDay, "waterDay", -1);
        }
    }

    /// <summary>
    /// Mahouts (R8C-C1): on jungle land, or where the land's own wild animals include an elephant, two to four keepers camp
    /// with their working elephant (Vanilla Animals Expanded's Indian elephant where it is on, the game's own after). By day
    /// one of them works the elephant by their picket, or takes it down to water near their camp to bathe it, the elephant
    /// standing for it. The colony may hire them to fell timber near their camp (the logs left by the stumps for the colony's
    /// haulers, the frame's own felling) or learn how they handle so big a beast.
    /// </summary>
    public class CampWorker_R8CMahouts : CampWorker
    {
        public static readonly string[] Elephants = { "AEXP_IndianElephant", "Elephant" };

        public static R8CMahoutState StateOf(Camp c) => c?.workState as R8CMahoutState;

        private static R8CMahoutState Ensure(Camp c)
        {
            if (!(c.workState is R8CMahoutState)) c.workState = new R8CMahoutState();
            return (R8CMahoutState)c.workState;
        }

        /// <summary>An elephant that can live here in this season (the mod's first, the game's after), or null.</summary>
        public static PawnKindDef Kind(Map map) => map == null ? null : Round3Map.Kind(map, Elephants);

        /// <summary>The land's own wild animals include an elephant (the warm grass country).</summary>
        public static bool WildHere(Map map) =>
            map?.Biome != null && BiomeAnimals.Of(map.Biome).Any(k => k?.race?.defName != null && k.race.defName.IndexOf("Elephant", StringComparison.OrdinalIgnoreCase) >= 0);

        public override bool FitsMap(Map map) =>
            map != null && R8CMath.MahoutsFit(Kind(map) != null, Lands.Of(map).Contains("jungle"), WildHere(map)) && CampWorker_R4KWoodcarvers.WildTrees(map, 12) >= 12;

        public override void Started(Camp c) => Ensure(c);

        /// <summary>Their elephant, up and about.</summary>
        public static Pawn Elephant(Camp c) => R8CCamps.Beasts(c).FirstOrDefault(x => x.def.defName.IndexOf("Elephant", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Shallow water near their camp, clear of the colony, to bathe the elephant at (looked for once a day).</summary>
        private static IntVec3 Water(Camp c, R8CMahoutState st)
        {
            var map = c.map;
            if (st.waterDay == GenDate.DaysPassed) return st.water;
            st.waterDay = GenDate.DaysPassed;
            st.water = IntVec3.Invalid;
            foreach (var x in GenRadial.RadialCellsAround(c.FireCell, R8CMath.BatheReach, true))
            {
                if (!x.InBounds(map) || x.Fogged(map) || !(x.GetTerrain(map) is TerrainDef t) || !t.IsWater || t.passability == Traversability.Impassable) continue;
                if (!c.ClearOfColony(x)) continue;
                st.water = x;
                break;
            }
            return st.water;
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            if (p == c.trader || c.map == null || !Rand.Chance(0.4f)) return null;
            var e = Elephant(c);
            if (e == null || !p.CanReach(e, PathEndMode.Touch, Danger.Some)) return null;
            // One keeper with it at a time.
            if (CampRound3.Up(c).Any(x => x != p && x.CurJob != null && x.CurJob.targetA.Thing == e)) return null;
            var st = Ensure(c);
            var water = Water(c, st);
            if (water.IsValid && Rand.Chance(0.4f))
            {
                // Down to the water to bathe it: the elephant walks there, its keeper beside it.
                var def = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_R8C_CampBatheBeast");
                var at = Round2Map.Near(c.map, water, 3f, e);
                if (def == null || !at.IsValid) return null;
                Round2Map.GoTo(e, at);
                st.bathed++;
                c.SayMoment(p, "bathe", 0.3f);
                return JobMaker.MakeJob(def, e);
            }
            var work = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_R8C_CampWorkBeast");
            if (work == null) return null;
            st.worked++;
            c.SayMoment(p, "work", 0.2f);
            return JobMaker.MakeJob(work, e);
        }

        public override void AddMarks(Camp c, HashSet<string> marks)
        {
            var st = StateOf(c);
            if (st == null) return;
            if (st.bathed > 0) marks.Add("bathed");
            else if (st.worked > 0) marks.Add("worked");
        }
    }

    // ===================== R8C-C2. Well-diggers =====================

    public class R8CWellState : CampWorkState
    {
        /// <summary>The colony's well asked for, its spot, the spells dug, done; the fee and when it was asked; what stands now ("well" or "hole").</summary>
        public bool ordered, done;
        public IntVec3 site = IntVec3.Invalid;
        public int turns, fee, orderedTick = -1, dowsed;
        public string made;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref ordered, "ordered");
            Scribe_Values.Look(ref done, "done");
            Scribe_Values.Look(ref site, "site", IntVec3.Invalid);
            Scribe_Values.Look(ref turns, "turns");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref orderedTick, "orderedTick", -1);
            Scribe_Values.Look(ref dowsed, "dowsed");
            Scribe_Values.Look(ref made, "made");
        }
    }

    /// <summary>
    /// Well-diggers (R8C-C2): on dry land (the desert, a dry season or a drought year of the land's own climate, or while the
    /// region's drought runs), a crew camps with a diviner. By day the diviner walks the ground round their camp with a rod or
    /// a forked stick, and one of them digs a trial pit by their fire. Paid, two of them dig the colony a well at the edge of
    /// its ground nearest their camp, a spell at a time over the working hours: Dubs Bad Hygiene's primitive well where that
    /// mod is on and the colony could build one (its research done), else a water hole of shallow water. If they never get to
    /// it before they go, the fee is carried back to the gate.
    /// </summary>
    public class CampWorker_R8CWellDiggers : CampWorker
    {
        public const string WellAsk = "well";
        public const string DigJob = "Rimfolk_R8C_CampDigWell";

        public static R8CWellState StateOf(Camp c) => c?.workState as R8CWellState;

        private static R8CWellState Ensure(Camp c)
        {
            if (!(c.workState is R8CWellState)) c.workState = new R8CWellState();
            return (R8CWellState)c.workState;
        }

        public static bool Raining(Map map) => (map?.weatherManager?.curWeather?.rainRate ?? 0f) > 0.1f;

        public override bool FitsMap(Map map) =>
            map != null && R8CMath.WellFits(Lands.Of(map).Contains("desert"), R8CCamps.DrySeason(map), R8CCamps.DroughtYear(map), CampWords.Situation(def)?.def?.kind == "drought", Raining(map));

        public override void Started(Camp c) => Ensure(c);

        /// <summary>Dubs Bad Hygiene's primitive well, where the mod is on and the colony could build it now; else null.</summary>
        public static ThingDef WellDef
        {
            get
            {
                var d = DefDatabase<ThingDef>.GetNamedSilentFail("PrimitiveWell");
                return d != null && d.category == ThingCategory.Building && d.IsResearchFinished ? d : null;
            }
        }

        /// <summary>Open natural ground to dig at, out of the colony's home ground but beside it (with <paramref name="passing"/>, someone walking over it doesn't count).</summary>
        public static bool SiteOk(Map map, IntVec3 c, bool passing = false)
        {
            if (map == null || !c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || !c.Standable(map)) return false;
            if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || !passing && c.GetFirstPawn(map) != null || map.zoneManager.ZoneAt(c) != null || CampSite.Marked(c, map)) return false;
            var home = map.areaManager.Home;
            if (home != null && home[c]) return false;
            var t = c.GetTerrain(map);
            if (t == null || !t.natural || t.IsWater) return false;
            var plant = c.GetPlant(map);
            return plant == null || !plant.def.plant.IsTree;
        }

        private static bool NearHome(Map map, IntVec3 c)
        {
            var home = map.areaManager.Home;
            if (home == null) return false;
            foreach (var x in GenRadial.RadialCellsAround(c, R8CMath.SiteBeyondHome, true))
                if (x.InBounds(map) && home[x]) return true;
            return false;
        }

        /// <summary>The spot for the colony's well: on the way from their camp to the colony, where the colony's ground begins.</summary>
        public static IntVec3 Site(Camp c)
        {
            var map = c?.map;
            if (map == null) return IntVec3.Invalid;
            var mid = CampSite.ColonyCenter(map);
            if (!mid.IsValid || !c.center.IsValid) return IntVec3.Invalid;
            for (int i = 0; i <= 50; i++)
            {
                float f = i / 50f;
                var x = new IntVec3(Mathf.RoundToInt(Mathf.Lerp(c.center.x, mid.x, f)), 0, Mathf.RoundToInt(Mathf.Lerp(c.center.z, mid.z, f)));
                if (!x.InBounds(map) || !NearHome(map, x)) continue;
                if (CellFinder.TryFindRandomCellNear(x, map, 6, v => SiteOk(map, v) && NearHome(map, v), out var cell)) return cell;
                break;
            }
            return IntVec3.Invalid;
        }

        public override void Hourly(Camp c, int hour)
        {
            var st = Ensure(c);
            if (!st.ordered || st.done) return;
            if (st.turns == 0 && R8CCamps.Now > st.orderedTick + (int)(R8CMath.DigWaitDays * GenDate.TicksPerDay))
            {
                // Never started: the fee goes back.
                st.ordered = false;
                R8CCamps.Refund(c, st.fee, "CC_R8C_Well_Refund", null);
                return;
            }
            if (st.turns < R8CMath.DigTurns) return;
            // The last spell done and nobody at it now: the well stands.
            if (CampRound3.Up(c).Any(p => p.CurJobDef?.defName == DigJob && p.CurJob.targetB.Cell == st.site)) return;
            Finish(c, st);
        }

        /// <summary>The colony's well: Dubs Bad Hygiene's where it can stand, else a water hole of shallow water.</summary>
        private static void Finish(Camp c, R8CWellState st)
        {
            var map = c.map;
            // Someone standing on the spot: next hour.
            if (st.site.IsValid && st.site.InBounds(map) && st.site.GetFirstPawn(map) != null) return;
            if (!st.site.IsValid || !SiteOk(map, st.site, true)) st.site = Site(c);
            if (!st.site.IsValid) return;
            Thing look = null;
            try
            {
                var well = WellDef;
                if (well != null && GenConstruct.CanPlaceBlueprintAt(well, st.site, Rot4.North, map).Accepted)
                {
                    var plant = st.site.GetPlant(map);
                    if (plant != null && !plant.Destroyed) plant.Destroy();
                    var t = ThingMaker.MakeThing(well, well.MadeFromStuff ? GenStuff.DefaultStuffFor(well) : null);
                    t.SetFaction(Faction.OfPlayer);
                    look = GenSpawn.Spawn(t, st.site, map, Rot4.North);
                    st.made = "well";
                }
                else
                {
                    var cells = new List<IntVec3> { st.site };
                    foreach (var d in GenAdj.CardinalDirections)
                    {
                        if (cells.Count >= R8CMath.HoleCells) break;
                        if (SiteOk(map, st.site + d)) cells.Add(st.site + d);
                    }
                    foreach (var x in cells)
                    {
                        var plant = x.GetPlant(map);
                        if (plant != null && !plant.Destroyed) plant.Destroy();
                        map.terrainGrid.SetTerrain(x, TerrainDefOf.WaterShallow);
                    }
                    st.made = "hole";
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: the well", e);
                return;
            }
            st.done = true;
            R8CCamps.Splash(map, st.site);
            var site = st.site;
            var by = CampRound3.Up(c).OrderBy(p => p.Position.DistanceToSquared(site)).FirstOrDefault();
            if (by != null) c.SayMoment(by, "water");
            ColonyCouncil.Tell.Message(NewsKind.World, Importance.Notable, map, c.Text(st.made == "well" ? "CC_R8C_Well_Done" : "CC_R8C_Well_HoleDone", by),
                look != null ? new LookTargets(look) : new LookTargets(site, map), MessageTypeDefOf.PositiveEvent);
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            var st = Ensure(c);
            var map = c.map;
            if (p == c.trader || map == null) return null;
            int hour = GenLocalDate.HourOfDay(map);
            if (st.ordered && !st.done && R8CMath.WorkHour(hour) && st.turns < R8CMath.DigTurns)
            {
                // The colony's well, a spell at a time, two of them at most.
                if (!st.site.IsValid || !SiteOk(map, st.site, true)) st.site = Site(c);
                if (st.site.IsValid && CampRound3.Up(c).Count(x => x.CurJobDef?.defName == DigJob && x.CurJob.targetB.Cell == st.site) < 2)
                {
                    var at = R8CCamps.Beside(map, p, st.site, 1);
                    if (at.IsValid)
                    {
                        st.turns++;
                        c.SayMoment(p, "dig", 0.25f);
                        return CampRound2.Work(DigJob, at, new LocalTargetInfo(st.site));
                    }
                }
            }
            if (!Rand.Chance(0.35f)) return null;
            if (p == (c.leader ?? p))
            {
                // The diviner walks the ground round the camp with the rod.
                var at = CampRound2.Near(c, p, c.FireCell, 10);
                if (!at.IsValid) return null;
                st.dowsed++;
                c.SayMoment(p, "dowse", 0.2f);
                return CampRound2.Work("Rimfolk_R8C_CampDowse", at, new LocalTargetInfo((at + GenAdj.CardinalDirections[Rand.Range(0, 4)] * 3).ClampInsideMap(map)));
            }
            // A trial pit by their fire: dug from beside it, so the spade's dirt shows at the pit (it showed at the fire).
            var pit = CampRound3.ByFire(c, p, 4);
            if (!pit.IsValid) return null;
            var stand = R8CCamps.Beside(map, p, pit, 1);
            c.SayMoment(p, "dig", 0.1f);
            return stand.IsValid ? CampRound2.Work(DigJob, stand, new LocalTargetInfo(pit)) : CampRound2.Work(DigJob, pit, new LocalTargetInfo(c.FireCell));
        }

        public override void Leaving(Camp c)
        {
            // Half dug or more: they finish it before they go. Asked for and never begun, or begun and left unfinished (less than
            // half dug, or nowhere left to finish it): no well stands, and the fee goes back.
            var st = StateOf(c);
            if (st == null || !st.ordered || st.done) return;
            if (st.turns * 2 >= R8CMath.DigTurns)
            {
                Finish(c, st);
                if (st.done) return;
            }
            st.ordered = false;
            R8CCamps.Refund(c, st.fee, st.turns > 0 ? "CC_R8C_Well_RefundUnfinished" : "CC_R8C_Well_Refund", null);
        }

        public override void AddMarks(Camp c, HashSet<string> marks)
        {
            var st = StateOf(c);
            if (st == null) return;
            if (st.done) marks.Add(st.made == "well" ? "well" : "hole");
            else if (st.dowsed > 0) marks.Add("dowsed");
        }

        public override string AskBlocked(Camp c, CampAsk a)
        {
            if (a?.key != WellAsk) return null;
            var st = StateOf(c);
            if (st != null && st.ordered && !st.done) return "CC_R8C_Well_Busy".Translate().Resolve();
            return Site(c).IsValid ? null : "CC_R8C_Well_NoSite".Translate().Resolve();
        }

        /// <summary>The colony's well asked for (the ask's silver its fee).</summary>
        public static void Ordered(Camp c, int fee)
        {
            var st = StateOf(c);
            if (st == null) return;
            st.ordered = true;
            st.done = false;
            st.turns = 0;
            st.fee = Mathf.Max(0, fee);
            st.orderedTick = R8CCamps.Now;
            st.site = Site(c);
        }
    }

    /// <summary>The well-diggers asked to dig the colony a well (their ask).</summary>
    public class DilemmaEffect_R8CWell : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!(CampOnMap.For(ctx)?.kind?.Worker is CampWorker_R8CWellDiggers)) return;
            string what = (CampWorker_R8CWellDiggers.WellDef != null ? "CC_R8C_Well_KindWell" : "CC_R8C_Well_KindHole").Translate().Resolve();
            sheet.Play("CC_R8C_Well_Impact".Translate(what).Resolve(), "CC_R8C_Well_ImpactBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx) => CampWorker_R8CWellDiggers.Ordered(CampOnMap.For(ctx), ctx?.count ?? 0);
    }

    // ===================== R8C-C3. Snow crew =====================

    public class R8CSnowState : CampWorkState
    {
        /// <summary>The colony's paths asked for; cells given to their shovels; done; the fee; their own ground cleared, and the day of it.</summary>
        public bool ordered, done;
        public int cleared, fee, own, ownDay = -1;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref ordered, "ordered");
            Scribe_Values.Look(ref done, "done");
            Scribe_Values.Look(ref cleared, "cleared");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref own, "own");
            Scribe_Values.Look(ref ownDay, "ownDay", -1);
        }
    }

    /// <summary>
    /// A snow crew (R8C-C3): in a winter with deep snow lying near the colony (less snow brings them in a snowy or a hard cold
    /// season of the land's own climate, and they come more often while the region has a hard winter), winter folk with
    /// shovels camp on the snow and by day clear it from their own ground round their fire (the game's own snow clearing).
    /// Paid, two or three of them clear the snow from the colony's paths and yard over the working hours, nearest its doors
    /// first, up to a hundred and fifty cells. The colony may also learn how they bank the snow into a windbreak.
    /// </summary>
    public class CampWorker_R8CSnowCrew : CampWorker
    {
        public const string PathsAsk = "paths";

        public static R8CSnowState StateOf(Camp c) => c?.workState as R8CSnowState;

        private static R8CSnowState Ensure(Camp c)
        {
            if (!(c.workState is R8CSnowState)) c.workState = new R8CSnowState();
            return (R8CSnowState)c.workState;
        }

        public static JobDef Clear => DefDatabase<JobDef>.GetNamedSilentFail("ClearSnow");

        public override bool FitsMap(Map map) =>
            map != null && Clear != null && R8CMath.SnowFits(CampWorker_R4KSnowCarvers.SnowAround(map), map.mapTemperature.OutdoorTemp, R8CCamps.SnowySeason(map));

        public override void Started(Camp c) => Ensure(c);

        private static bool Deep(Map map, IntVec3 x) => map.snowGrid != null && map.snowGrid.GetDepth(x) >= R8CMath.ClearFrom;

        /// <summary>
        /// The colony's open ground with snow on it, in the order they clear it: by its doors first, then the yard nearest the
        /// middle; never a field, never under a roof.
        /// </summary>
        public static List<IntVec3> ColonyCells(Map map, int most)
        {
            var list = new List<IntVec3>();
            var home = map?.areaManager?.Home;
            if (home == null || map.snowGrid == null) return list;
            var seen = new HashSet<IntVec3>();
            bool Ok(IntVec3 x) => x.InBounds(map) && home[x] && !x.Roofed(map) && x.Standable(map) && !x.Fogged(map) && !(map.zoneManager.ZoneAt(x) is Zone_Growing) && Deep(map, x);
            foreach (var door in map.listerBuildings.allBuildingsColonist.OfType<Building_Door>())
            {
                if (!door.Spawned || !home[door.Position]) continue;
                foreach (var x in GenRadial.RadialCellsAround(door.Position, 6f, false))
                {
                    if (list.Count >= most) return list;
                    if (seen.Add(x) && Ok(x)) list.Add(x);
                }
            }
            var mid = CampSite.ColonyCenter(map);
            if (!mid.IsValid) mid = map.Center;
            foreach (var x in GenRadial.RadialCellsAround(mid, 30f, true))
            {
                if (list.Count >= most) break;
                if (seen.Add(x) && Ok(x)) list.Add(x);
            }
            return list;
        }

        /// <summary>The cells their shovels are on or have queued now.</summary>
        private static HashSet<IntVec3> Taken(Camp c)
        {
            var set = new HashSet<IntVec3>();
            var clear = Clear;
            foreach (var p in CampRound3.Up(c))
            {
                if (p.CurJobDef == clear) set.Add(p.CurJob.targetA.Cell);
                foreach (var q in p.jobs.jobQueue)
                    if (q.job?.def == clear) set.Add(q.job.targetA.Cell);
            }
            return set;
        }

        public override void Hourly(Camp c, int hour)
        {
            var st = Ensure(c);
            var map = c.map;
            var clear = Clear;
            if (!st.ordered || st.done || clear == null) return;
            var up = CampRound3.Up(c).Where(p => p != c.trader && !p.WorkTagIsDisabled(WorkTags.ManualDumb)).ToList();
            var cells = ColonyCells(map, 60);
            // Done: as many cells as were paid for, or no snow left on the colony's paths, and their shovels down.
            bool busy = up.Any(p => p.CurJobDef == clear || p.jobs.jobQueue.Any(q => q.job?.def == clear));
            if ((st.cleared >= R8CMath.ClearMost || cells.Count == 0) && !busy)
            {
                st.done = true;
                var by = up.FirstOrDefault();
                if (by != null) c.SayMoment(by, "done");
                c.Note(c.Text("CC_R8C_Snow_Done", by, null, st.cleared), MessageTypeDefOf.PositiveEvent, Importance.Notable, by, false);
                return;
            }
            if (!R8CMath.WorkHour(hour) || MapFacts.ThreatOn(map)) return;
            var taken = Taken(c);
            int at = up.Count(p => p.CurJobDef == clear);
            foreach (var p in up.Where(p => p.CurJobDef != clear))
            {
                if (at >= R8CMath.Shovellers || st.cleared >= R8CMath.ClearMost) break;
                int given = 0;
                var from = p.Position;
                for (int i = 0; i < 5 && st.cleared < R8CMath.ClearMost; i++)
                {
                    var from0 = from;
                    var free = cells.Where(x => !taken.Contains(x) && p.CanReach(x, PathEndMode.Touch, Danger.Some)).OrderBy(x => x.DistanceToSquared(from0)).ToList();
                    if (free.Count == 0) break;
                    var next = free[0];
                    taken.Add(next);
                    try
                    {
                        var job = JobMaker.MakeJob(clear, next);
                        if (given == 0) p.jobs.StartJob(job, JobCondition.InterruptOptional, null, true, true);
                        else p.jobs.jobQueue.EnqueueLast(job);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("round 8 camps: the snow crew", e);
                        return;
                    }
                    from = next;
                    given++;
                    st.cleared++;
                }
                if (given == 0) break;
                at++;
                c.SayMoment(p, "clear", 0.25f);
            }
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            // Their own ground: the snow off a few cells round their fire each day.
            var st = Ensure(c);
            var map = c.map;
            var clear = Clear;
            if (p == c.trader || clear == null || map == null || !R8CMath.WorkHour(GenLocalDate.HourOfDay(map)) || !Rand.Chance(0.5f)) return null;
            if (st.ownDay != GenDate.DaysPassed)
            {
                st.ownDay = GenDate.DaysPassed;
                st.own = 0;
            }
            if (st.own >= R8CMath.OwnGround) return null;
            var taken = Taken(c);
            foreach (var x in GenRadial.RadialCellsAround(c.FireCell, 7f, true))
            {
                if (!x.InBounds(map) || taken.Contains(x) || x.Roofed(map) || !x.Standable(map) || !Deep(map, x) || !c.ClearOfColony(x) || !p.CanReach(x, PathEndMode.Touch, Danger.Some)) continue;
                st.own++;
                c.SayMoment(p, "shovel", 0.15f);
                return JobMaker.MakeJob(clear, x);
            }
            return null;
        }

        public override void Leaving(Camp c)
        {
            var st = StateOf(c);
            if (st == null || !st.ordered || st.done || st.cleared > 0) return;
            st.ordered = false;
            R8CCamps.Refund(c, st.fee, "CC_R8C_Snow_Refund", null);
        }

        public override void AddMarks(Camp c, HashSet<string> marks)
        {
            var st = StateOf(c);
            if (st == null) return;
            if (st.cleared > 0) marks.Add("paths");
            else if (st.own > 0) marks.Add("own");
        }

        public override string AskBlocked(Camp c, CampAsk a)
        {
            if (a?.key != PathsAsk) return null;
            var st = StateOf(c);
            if (st != null && st.ordered && !st.done) return "CC_R8C_Snow_Busy".Translate().Resolve();
            return ColonyCells(c?.map, 1).Count == 0 ? "CC_R8C_Snow_NoSnow".Translate().Resolve() : null;
        }

        /// <summary>The colony's paths asked for (the ask's silver its fee).</summary>
        public static void Ordered(Camp c, int fee)
        {
            var st = StateOf(c);
            if (st == null) return;
            st.ordered = true;
            st.done = false;
            st.cleared = 0;
            st.fee = Mathf.Max(0, fee);
        }
    }

    /// <summary>The snow crew asked to clear the colony's paths (their ask).</summary>
    public class DilemmaEffect_R8CPaths : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!(CampOnMap.For(ctx)?.kind?.Worker is CampWorker_R8CSnowCrew) || ctx?.map == null) return;
            int n = CampWorker_R8CSnowCrew.ColonyCells(ctx.map, R8CMath.ClearMost).Count;
            if (n > 0) sheet.Play("CC_R8C_Snow_Impact".Translate(n).Resolve(), "CC_R8C_Snow_ImpactBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx) => CampWorker_R8CSnowCrew.Ordered(CampOnMap.For(ctx), ctx?.count ?? 0);
    }

    // ===================== R8C-C4. Beach-seiners =====================

    public class R8CSeineState : CampWorkState
    {
        /// <summary>The shallow sea by their camp; the day of the last haul, hauls and fish brought in; the day the colony helps; what was shared.</summary>
        public IntVec3 sea = IntVec3.Invalid;
        public int haulDay = -1, hauls, fish, helpDay = -1, shared;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref sea, "sea", IntVec3.Invalid);
            Scribe_Values.Look(ref haulDay, "haulDay", -1);
            Scribe_Values.Look(ref hauls, "hauls");
            Scribe_Values.Look(ref fish, "fish");
            Scribe_Values.Look(ref helpDay, "helpDay", -1);
            Scribe_Values.Look(ref shared, "shared");
        }
    }

    /// <summary>
    /// Beach-seiners (R8C-C4): on the coast, from spring to fall, a family camps on the shore with a long net. By day two of
    /// them wade into the shallows with it, and each evening they haul it in: the game's own fish of that water (Odyssey's,
    /// its fish stock going down by the catch; Vanilla Fishing Expanded's fish where Odyssey is off) into their store. The
    /// colony may send its people to help haul the net in the evening (a gathering at their camp): that evening's haul is
    /// half again as big and half of it is set out at the edge of their camp for the colony. Or buy a basket of their catch,
    /// or learn to fish.
    /// </summary>
    public class CampWorker_R8CSeiners : CampWorker
    {
        public const string HelpAsk = "haul", BasketAsk = "basket";

        public static R8CSeineState StateOf(Camp c) => c?.workState as R8CSeineState;

        private static R8CSeineState Ensure(Camp c)
        {
            if (!(c.workState is R8CSeineState)) c.workState = new R8CSeineState();
            return (R8CSeineState)c.workState;
        }

        /// <summary>The sea's own shallow water: open water of the ocean that can be waded.</summary>
        public static bool SeaShallow(Map map, IntVec3 c) =>
            c.InBounds(map) && c.GetTerrain(map) is TerrainDef t && t.IsWater && t.passability != Traversability.Impassable
            && t.defName.IndexOf("Ocean", StringComparison.OrdinalIgnoreCase) >= 0;

        private static readonly Dictionary<int, (int tick, IntVec3 cell)> spots = new Dictionary<int, (int, IntVec3)>();
        private static Game spotsGame;

        /// <summary>Shallow sea beside dry shore, clear of the colony, nearest the colony's middle (kept a day: a look over the whole land).</summary>
        public static IntVec3 SeaSpot(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            if (spotsGame != Current.Game)
            {
                spots.Clear();
                spotsGame = Current.Game;
            }
            int now = R8CCamps.Now;
            if (spots.TryGetValue(map.uniqueID, out var s) && now - s.tick >= 0 && now - s.tick < GenDate.TicksPerDay) return s.cell;
            var found = IntVec3.Invalid;
            var mid = CampSite.ColonyCenter(map);
            int best = int.MaxValue;
            var home = map.areaManager.Home;
            for (int x = 4; x < map.Size.x - 4; x += 5)
                for (int z = 4; z < map.Size.z - 4; z += 5)
                {
                    var c = new IntVec3(x, 0, z);
                    if (!SeaShallow(map, c) || c.Fogged(map) || home != null && home[c]) continue;
                    if (mid.IsValid && c.InHorDistOf(mid, 25f)) continue;
                    if (!GenAdj.CellsAdjacent8Way(new TargetInfo(c, map)).Any(n => n.InBounds(map) && n.Standable(map) && !n.GetTerrain(map).IsWater)) continue;
                    int d = mid.IsValid ? c.DistanceToSquared(mid) : 0;
                    if (d >= best) continue;
                    best = d;
                    found = c;
                }
            if (spots.Count > 30) spots.Clear();
            spots[map.uniqueID] = (now, found);
            return found;
        }

        /// <summary>The game can give fish here: Odyssey's fish stock in that water, or the fishing mod.</summary>
        public static bool Fish(Map map, IntVec3 sea) => sea.IsValid && (CampLand.Odyssey ? CampLand.Fishable(map, sea) : CampLand.FishingMod);

        public override bool FitsMap(Map map) => map != null && Lands.Of(map).Contains("coast") && Fish(map, SeaSpot(map));

        public override IntVec3 SiteFor(Map map, IntVec3 usual, bool shade)
        {
            var w = SeaSpot(map);
            if (!w.IsValid) return usual;
            var c = CampLand.TryFindNear(map, w, 5f, 20f, shade);
            return c.IsValid ? c : usual;
        }

        public override void Started(Camp c)
        {
            var st = Ensure(c);
            if (!st.sea.IsValid) st.sea = SeaSpot(c.map);
        }

        /// <summary>The fish the sea gives them now (the game's catch at their water, or the fishing mod's), or null.</summary>
        public static ThingDef FishDef(Camp c, Pawn p, IntVec3 sea, out List<Thing> catches)
        {
            catches = new List<Thing>();
            var map = c?.map;
            if (map == null || !sea.IsValid) return null;
            try
            {
                if (CampLand.Odyssey && p != null && CampLand.Fishable(map, sea))
                {
                    catches.AddRange(FishingUtility.GetCatchesFor(p, sea, false, out _));
                    return catches.FirstOrDefault(t => t != null && CampLand.IsFish(t.def))?.def;
                }
                return CampLand.FishingMod ? CampLand.ModFish().RandomElementWithFallback() : null;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: the seiners' fish", e);
                return null;
            }
        }

        /// <summary>Someone of the colony at their fire now (the evening's helpers).</summary>
        public static bool ColonyHere(Camp c) =>
            c?.map != null && IncidentWorker_Happening.Colonists(c.map).Any(p => p.Spawned && !p.Downed && p.Position.InHorDistOf(c.FireCell, 10f));

        public override void Hourly(Camp c, int hour)
        {
            var st = Ensure(c);
            if (!st.sea.IsValid) st.sea = SeaSpot(c.map);
            if (!st.sea.IsValid || !c.Settled || !R8CMath.HaulHour(hour) || st.haulDay == GenDate.DaysPassed || MapFacts.ThreatOn(c.map)) return;
            bool helping = st.helpDay == GenDate.DaysPassed;
            // With the colony coming to help, the net waits for them until the last hour of the haul.
            if (helping && hour < 19 && !ColonyHere(c)) return;
            Haul(c, st, helping);
        }

        /// <summary>The evening's haul: the catch into their store; with the colony's hands on the rope, half again as much and half of it set out for the colony.</summary>
        private static void Haul(Camp c, R8CSeineState st, bool helping)
        {
            var map = c.map;
            var by = CampRound3.Up(c).Where(p => p != c.trader).OrderBy(p => p.Position.DistanceToSquared(st.sea)).FirstOrDefault();
            if (by == null) return;
            st.haulDay = GenDate.DaysPassed;
            float before = CampLand.FishAt(map, st.sea);
            var def = FishDef(c, by, st.sea, out var caught);
            if (def == null) return;
            // The game's own catch may already have taken its fish from the water's stock: only the rest of the haul is taken now.
            int taken = Mathf.Approximately(before, CampLand.FishAt(map, st.sea)) ? 0 : caught.Where(t => t != null && t.def == def).Sum(t => t.stackCount);
            int n = R8CMath.Catch(Rand.Value);
            if (helping) n = Mathf.RoundToInt(n * R8CMath.HelpedHaul);
            try
            {
                var at = c.stash.IsValid && c.stash.InBounds(map) ? c.stash : c.FireCell;
                int left = n;
                while (left > 0)
                {
                    var fish = ThingMaker.MakeThing(def);
                    fish.stackCount = Mathf.Min(left, def.stackLimit);
                    left -= fish.stackCount;
                    if (GenPlace.TryPlaceThing(fish, at, map, ThingPlaceMode.Near, out var put)) c.Own(put ?? fish);
                }
                if (CampLand.Odyssey && map.waterBodyTracker != null && n > taken) map.waterBodyTracker.Notify_Fished(st.sea, n - taken);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: the haul", e);
                return;
            }
            st.hauls++;
            st.fish += n;
            R8CCamps.Splash(map, st.sea, true);
            c.SayMoment(by, "haul", helping ? 1f : 0.5f);
            if (!helping) return;
            int share = R8CMath.Share(n);
            int given = c.GiveGoods(def.defName, share, def.defName);
            st.shared += given;
            if (given > 0) c.Note(c.Text("CC_R8C_Seine_Shared", by, null, given, def.label), MessageTypeDefOf.PositiveEvent, Importance.Notable, null, true);
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            var st = StateOf(c);
            var map = c.map;
            if (st == null || map == null || p == c.trader || !st.sea.IsValid || !R8CMath.NetHour(GenLocalDate.HourOfDay(map)) || !Rand.Chance(0.45f)) return null;
            // Two of them in the shallows with the net at most.
            if (CampRound3.Up(c).Count(x => x.CurJobDef?.defName == "Rimfolk_R8C_CampNet") >= 2) return null;
            var at = IntVec3.Invalid;
            for (int i = 0; i < 8 && !at.IsValid; i++)
            {
                var x = st.sea + GenRadial.RadialPattern[Rand.Range(0, 20)];
                if (SeaShallow(map, x) && x.Standable(map) && x.GetFirstPawn(map) == null && p.CanReach(x, PathEndMode.OnCell, Danger.Some)) at = x;
            }
            if (!at.IsValid) return null;
            c.SayMoment(p, "net", 0.2f);
            return CampRound2.Work("Rimfolk_R8C_CampNet", at, new LocalTargetInfo(st.sea));
        }

        public override void AddMarks(Camp c, HashSet<string> marks)
        {
            var st = StateOf(c);
            if (st == null) return;
            if (st.shared > 0) marks.Add("shared");
            else if (st.hauls > 0) marks.Add("hauled");
        }

        public override string AskBlocked(Camp c, CampAsk a)
        {
            if (a?.key == HelpAsk)
            {
                var st = StateOf(c);
                return st != null && st.helpDay >= GenDate.DaysPassed ? "CC_R8C_Seine_Coming".Translate().Resolve() : null;
            }
            if (a?.key == BasketAsk) return Catch(c).Sum(t => t.stackCount) >= R8CMath.Basket ? null : "CC_R8C_Seine_NoCatch".Translate().Resolve();
            return null;
        }

        /// <summary>The fish in their store.</summary>
        public static List<Thing> Catch(Camp c) => c?.Goods().Where(t => t?.def != null && CampLand.IsFish(t.def)).ToList() ?? new List<Thing>();

        /// <summary>The colony comes to help haul the net: this evening's haul, or tomorrow's when this one is in.</summary>
        public static void Helping(Camp c)
        {
            var st = StateOf(c);
            if (st == null || c.map == null) return;
            int hour = GenLocalDate.HourOfDay(c.map);
            st.helpDay = st.haulDay == GenDate.DaysPassed || hour > 19 ? GenDate.DaysPassed + 1 : GenDate.DaysPassed;
        }
    }

    /// <summary>The colony's people help the seiners haul their net (their ask, with its gathering at their camp): a bigger haul, half of it the colony's.</summary>
    public class DilemmaEffect_R8CHaul : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!(CampOnMap.For(ctx)?.kind?.Worker is CampWorker_R8CSeiners)) return;
            int lo = R8CMath.Share(Mathf.RoundToInt(R8CMath.Catch(0f) * R8CMath.HelpedHaul)), hi = R8CMath.Share(Mathf.RoundToInt(R8CMath.Catch(1f) * R8CMath.HelpedHaul));
            sheet.Goods(1, "CC_R8C_Seine_Fish".Translate().Resolve(), (lo + hi) / 2, "r8cfish");
            sheet.Play("CC_R8C_Seine_HaulImpact".Translate(DilemmaImpact.Range(lo, hi)).Resolve(), "CC_R8C_Seine_HaulImpactBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx) => CampWorker_R8CSeiners.Helping(CampOnMap.For(ctx));
    }

    /// <summary>A basket of the seiners' catch bought: set out at the edge of their camp for the colony.</summary>
    public class DilemmaEffect_R8CBasket : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => CampOnMap.For(ctx) == null ? "CC_CampAsk_NotNow".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOnMap.For(ctx);
            if (c == null) return;
            var def = CampWorker_R8CSeiners.Catch(c).FirstOrDefault()?.def;
            if (def != null) sheet.Goods(1, def, R8CMath.Basket);
            else sheet.Goods(1, "CC_R8C_Seine_Fish".Translate().Resolve(), R8CMath.Basket, "r8cfish");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOnMap.For(ctx);
            var def = CampWorker_R8CSeiners.Catch(c).OrderByDescending(t => t.stackCount).FirstOrDefault()?.def;
            if (c == null || def == null) return;
            int given;
            try
            {
                given = c.GiveGoods(def.defName, R8CMath.Basket, null);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: a basket of fish", e);
                return;
            }
            if (given <= 0) return;
            var by = CampRound3.Up(c).FirstOrDefault(p => p != c.trader) ?? c.leader;
            if (by != null) c.SayMoment(by, "sold");
            c.Note(c.Text("CC_R8C_Seine_Sold", by, null, given, def.label), MessageTypeDefOf.PositiveEvent, Importance.Notable, null, true);
        }
    }

    // ===================== R8C-C5. Horse-breakers =====================

    public class R8CSchoolState : CampWorkState
    {
        /// <summary>The colony's animal brought to them, the fee, until when they wait, since when it is worked and the hours it was; animals schooled.</summary>
        public Pawn animal;
        public int fee, waitUntil = -1, withFrom = -1, hoursWith, schooled;

        public override void ExposeData()
        {
            Scribe_References.Look(ref animal, "animal");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref waitUntil, "waitUntil", -1);
            Scribe_Values.Look(ref withFrom, "withFrom", -1);
            Scribe_Values.Look(ref hoursWith, "hoursWith");
            Scribe_Values.Look(ref schooled, "schooled");
        }
    }

    /// <summary>
    /// Horse-breakers (R8C-C5): from spring to fall, two or three breakers camp with a few beasts of their own, and by day one
    /// of them works one of their beasts on a line at the edge of their camp. Paid, they school one of the colony's animals
    /// that walks free (not one kept in a pen) and still has something to learn: it is led over to their camp, one of them
    /// works it there for two hours, and it learns the next of the game's own lessons it can (obedience first), two
    /// steps from a breaker good with animals. It walks home after. If it is never brought, the fee goes back.
    /// </summary>
    public class CampWorker_R8CBreakers : CampWorker
    {
        public const string SchoolAsk = "school", SchoolJob = "Rimfolk_R8C_CampSchool";

        public static R8CSchoolState StateOf(Camp c) => c?.workState as R8CSchoolState;

        private static R8CSchoolState Ensure(Camp c)
        {
            if (!(c.workState is R8CSchoolState)) c.workState = new R8CSchoolState();
            return (R8CSchoolState)c.workState;
        }

        /// <summary>The next of the game's lessons this animal can learn now, or null.</summary>
        public static TrainableDef Next(Pawn a)
        {
            if (a?.training == null) return null;
            foreach (var td in DefDatabase<TrainableDef>.AllDefsListForReading.OrderByDescending(t => t.listPriority))
            {
                try
                {
                    if (a.training.HasLearned(td)) continue;
                    if (a.training.CanAssignToTrain(td, out bool visible).Accepted && visible) return td;
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 8 camps: a lesson " + td.defName, e);
                }
            }
            return null;
        }

        /// <summary>The colony's animals that walk free and could learn more, the least taught first.</summary>
        public static List<Pawn> Pupils(Map map)
        {
            if (map == null) return new List<Pawn>();
            return map.mapPawns.SpawnedColonyAnimals
                .Where(a => a != null && !a.Dead && !a.Downed && !a.InMentalState && a.training != null && !AnimalPenUtility.NeedsToBeManagedByRope(a) && Next(a) != null)
                .OrderBy(a => DefDatabase<TrainableDef>.AllDefsListForReading.Count(td => a.training.HasLearned(td))).ToList();
        }

        public override bool FitsMap(Map map) => Pupils(map).Count > 0;

        public override void Started(Camp c) => Ensure(c);

        public override void Hourly(Camp c, int hour)
        {
            var st = Ensure(c);
            var a = st.animal;
            if (a == null) return;
            if (a.Dead || a.Destroyed || a.Faction != Faction.OfPlayer || !a.Spawned || a.Map != c.map || st.withFrom < 0 && R8CCamps.Now > st.waitUntil)
            {
                // Never brought (or gone): the fee goes back.
                R8CCamps.Refund(c, st.fee, "CC_R8C_School_Refund", null);
                st.animal = null;
                st.withFrom = -1;
                st.hoursWith = 0;
                return;
            }
            var trainer = CampRound4.Best(c, SkillDefOf.Animals);
            if (trainer == null) return;
            // Worked an hour with them (the breaker at it this hour): an hour counted.
            if (st.withFrom >= 0 && At(trainer, a)) st.hoursWith++;
            if (st.hoursWith >= Mathf.CeilToInt(R8CMath.SchoolHours))
            {
                Taught(c, st, a, trainer);
                return;
            }
            if (st.withFrom >= 0 && R8CCamps.Now - st.withFrom > GenDate.TicksPerDay / 2)
            {
                // Never kept with them long enough (it kept wandering off): given up, the fee back.
                R8CCamps.Refund(c, st.fee, "CC_R8C_School_RefundStrayed", null);
                st.animal = null;
                st.withFrom = -1;
                st.hoursWith = 0;
                return;
            }
            if (!a.Position.InHorDistOf(c.FireCell, 9f))
            {
                // Led over to their camp (and back to it, if it strays).
                if (a.CurJobDef != JobDefOf.Goto && !a.Downed)
                {
                    var to = Round2Map.Near(c.map, c.FireCell, 5f, a);
                    if (to.IsValid) Round2Map.GoTo(a, to);
                }
                return;
            }
            if (At(trainer, a)) return;
            var def = DefDatabase<JobDef>.GetNamedSilentFail(SchoolJob);
            if (def == null) return;
            try
            {
                trainer.jobs.StartJob(JobMaker.MakeJob(def, a), JobCondition.InterruptOptional, null, true, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: the schooling", e);
                return;
            }
            if (st.withFrom < 0)
            {
                st.withFrom = R8CCamps.Now;
                c.SayMoment(trainer, "school");
            }
        }

        /// <summary>The breaker is at work with the animal now.</summary>
        private static bool At(Pawn trainer, Pawn a) => trainer?.CurJob != null && trainer.CurJobDef?.defName == SchoolJob && trainer.CurJob.targetA.Thing == a;

        /// <summary>The lesson learned: the next of the game's own steps, two from a breaker good with animals.</summary>
        private static void Taught(Camp c, R8CSchoolState st, Pawn a, Pawn trainer)
        {
            st.animal = null;
            st.withFrom = -1;
            st.hoursWith = 0;
            var td = Next(a);
            if (td == null) return;
            int steps = R8CMath.Steps(trainer?.skills?.GetSkill(SkillDefOf.Animals)?.Level ?? 0);
            try
            {
                for (int i = 0; i < steps && !a.training.HasLearned(td); i++) R8CCamps.TrainKeepingMaster(a, td, trainer);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 camps: a lesson learned", e);
                return;
            }
            st.schooled++;
            if (trainer != null) c.SayMoment(trainer, "taught");
            string text = (a.training.HasLearned(td) ? "CC_R8C_School_Learned" : "CC_R8C_School_Step")
                .Translate((trainer?.LabelShort ?? c.Label).Named("X"), a.LabelShort.Named("ANIMAL"), td.LabelCap.Named("LESSON")).Resolve();
            c.Note(text, MessageTypeDefOf.PositiveEvent, Importance.Notable, a, true);
        }

        public override Job DayJob(Camp c, Pawn p)
        {
            // One of their own beasts on a line at the edge of their camp.
            if (p == c.trader || !Rand.Chance(0.35f)) return null;
            var st = StateOf(c);
            if (st?.animal != null && st.withFrom >= 0) return null;
            var beast = R8CCamps.Beasts(c).Where(x => p.CanReach(x, PathEndMode.Touch, Danger.Some) && !CampRound3.Up(c).Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == x)).RandomElementWithFallback();
            var def = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_R8C_CampLunge");
            if (beast == null || def == null) return null;
            c.SayMoment(p, "lunge", 0.2f);
            return JobMaker.MakeJob(def, beast);
        }

        public override void AddMarks(Camp c, HashSet<string> marks)
        {
            if ((StateOf(c)?.schooled ?? 0) > 0) marks.Add("schooled");
        }

        public override string AskBlocked(Camp c, CampAsk a)
        {
            if (a?.key != SchoolAsk) return null;
            var st = StateOf(c);
            if (st?.animal != null && !st.animal.Dead) return "CC_R8C_School_Busy".Translate().Resolve();
            return Pupils(c?.map).Count == 0 ? "CC_R8C_School_NoAnimal".Translate().Resolve() : null;
        }

        /// <summary>One of the colony's animals sent to them (the ask's silver its fee): the least taught that walks free.</summary>
        public static void Sent(Camp c, int fee)
        {
            var st = StateOf(c);
            var a = Pupils(c?.map).FirstOrDefault();
            if (st == null || a == null) return;
            st.animal = a;
            st.fee = Mathf.Max(0, fee);
            st.withFrom = -1;
            st.hoursWith = 0;
            st.waitUntil = R8CCamps.Now + (int)(R8CMath.SchoolWaitDays * GenDate.TicksPerDay);
        }
    }

    /// <summary>One of the colony's animals schooled by the horse-breakers (their ask).</summary>
    public class DilemmaEffect_R8CSchool : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!(CampOnMap.For(ctx)?.kind?.Worker is CampWorker_R8CBreakers)) return;
            var a = CampWorker_R8CBreakers.Pupils(ctx?.map).FirstOrDefault();
            var td = CampWorker_R8CBreakers.Next(a);
            if (a == null || td == null) return;
            sheet.Add(ImpactKind.Other, 1, "CC_R8C_School_Impact".Translate(a.LabelShort, td.label).Resolve(), "CC_R8C_School_ImpactBrief".Translate().Resolve(), "r8cschool");
        }

        public override void Apply(DilemmaContext ctx) => CampWorker_R8CBreakers.Sent(CampOnMap.For(ctx), ctx?.count ?? 0);
    }

    // ===================== Dev mode =====================

    /// <summary>Dev mode for the round's camps (Debug actions, "Rimfolk"): each new camp brought here now (beside any already here).</summary>
    public static class R8CCampsDebug
    {
        private static Map Map => Find.CurrentMap ?? HappeningTracker.HomeMap();

        private static void Say(string text) => Messages.Message("Round 8: " + text, MessageTypeDefOf.SilentInput, false);

        [DebugAction("Rimfolk", "Round 8: one of the new camps here now...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void Camp()
        {
            var map = Map;
            var options = new List<FloatMenuOption>();
            foreach (string n in R8CCamps.Kinds)
            {
                var kind = DefDatabase<CampKindDef>.GetNamedSilentFail(n);
                if (kind == null) continue;
                options.Add(new FloatMenuOption(kind.label + (kind.FitsMap(map) ? "" : " (the land or the season lacks what they come for)"), () =>
                {
                    var tracker = CampTracker.Instance;
                    if (tracker == null || !CampTracker.Enabled)
                    {
                        Say("camps are off.");
                        return;
                    }
                    var f = Arrivals.Friendly(x => kind.FitsFaction(x));
                    var why = new List<string>();
                    var c = f == null ? null : tracker.StartKind(map, kind, f, why);
                    Say(c != null ? kind.label + " of " + f.Name + " on the way." : "no camp: " + (f == null ? "no people at peace that fits" : string.Join("; ", why)));
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
