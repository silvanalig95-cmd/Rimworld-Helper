using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 9's events on the map, the land and the world's half (docs/content-round-9-world.md, R9W-E1 to R9W-E8;
    // Defs/IncidentDefs/Rimfolk_Round9_Events_World.xml). Every event is told from data (HappeningWorker_Setting) with one more
    // thing the land must show, read from the map and from the living land's record: a plant come from another land, the
    // land's birds gathering before a cold winter, fog down the hills at evening, a wreck at low tide, the climate's cold fall,
    // snow drifted against the doors, wild grazers in the crops at night, a lean winter with a hunter of the land close. The
    // answers are the effects there are, and three small ones below (a newcomer's plants marked for picking or cutting, the
    // grazers driven off the fields, the colony's people out on the hillside called in). What the event found is shown on the map
    // with Quiet Wonders' effects where it is on, the game's own after. The rules without game types are in R9WMath. Nothing is
    // saved but what the event's letter keeps.

    /// <summary>
    /// What a round 9 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R9WMath.Needs"/>), the land
    /// as tags (the setting's land tags and Lands.Of: "hills|mountains"), the hours it may come in, and the things it may pick by
    /// name.
    /// </summary>
    public class R9WSetting : DefModExtension
    {
        public string need;
        public string land;
        public int hourFrom = -1, hourTo = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!need.NullOrEmpty() && !R9WMath.IsNeed(need)) yield return "unknown need " + need;
            if (hourFrom < -1 || hourFrom > 23 || hourTo < -1 || hourTo > 23) yield return "hours out of the day";
        }
    }

    /// <summary>A round 9 event: a <see cref="HappeningWorker_Setting"/> with the land's state its <see cref="R9WSetting"/> asks for.</summary>
    public class HappeningWorker_R9W : HappeningWorker_Setting
    {
        public R9WSetting R9 => def.GetModExtension<R9WSetting>() ?? NoR9;

        private static readonly R9WSetting NoR9 = new R9WSetting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var r = R9;
            if (map == null || !R9WMath.HourIn(GenLocalDate.HourOfDay(map), r.hourFrom, r.hourTo)) return false;
            if (!R9WEvents.LandIs(map, r.land) || !base.CanHappen(map, ext)) return false;
            return r.need.NullOrEmpty() || R9WEvents.Find(map, r.need, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R9;
            R9WFound found = null;
            if (!r.need.NullOrEmpty() && !R9WEvents.Find(ctx.map, r.need, out found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found == null) return true;
            if (found.thing != null) ctx.thing = found.thing;
            if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
            if (!found.beast.NullOrEmpty()) ctx.beast = found.beast;
            if (found.place != null) ctx.place = found.place;
            if (found.animal != null) ctx.stranger = found.animal;
            if (found.spot.IsValid) ctx.spot = found.spot;
            if (!found.note.NullOrEmpty()) ctx.note = found.note;
            if (found.count > 0 && ext.amount.max <= 0) ctx.count = found.count;
            return true;
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            if (!base.Begin(ctx, ext)) return false;
            R9WEvents.Show(ctx, R9.need);
            return true;
        }

        /// <summary>The land as the lines read it (Lands.Of: boreal, mountains, lake...), the hour ([dawn], [evening], [night]) and the newcomer's way ([from:warm]).</summary>
        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (ctx?.map == null) return;
            foreach (var l in Lands.Of(ctx.map)) tags.Add(l);
            int h = GenLocalDate.HourOfDay(ctx.map);
            if (h >= 4 && h <= 8) tags.Add("dawn");
            else if (h >= 15 && h <= 20) tags.Add("evening");
            else if (h >= 21 || h <= 3) tags.Add("night");
            if (!ctx.note.NullOrEmpty()) tags.Add(ctx.note);
        }
    }

    /// <summary>What a round 9 event found on the map for its letter: {THING}, {TALE}, {BEAST}, the place, the animal, a spot, a tag, {COUNT}.</summary>
    public sealed class R9WFound
    {
        public ThingDef thing;
        public string tale, beast, note;
        public Thing place;
        public Pawn animal;
        public IntVec3 spot = IntVec3.Invalid;
        public int count;
    }

    /// <summary>The round's readings of the map and the living land.</summary>
    public static class R9WEvents
    {
        /// <summary>The land's tags (the setting's and Lands.Of) fit the expression ("hills|mountains"); none asked: any land.</summary>
        public static bool LandIs(Map map, string land)
        {
            if (land.NullOrEmpty()) return true;
            if (map == null) return false;
            var tags = new HashSet<string>(Lands.Of(map));
            HappeningWorker_Setting.AddLandTags(map, tags);
            return Flavor.Match("[" + land + "]", tags) >= 0;
        }

        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        /// <summary>The state an event needs is on the map now, and what it found.</summary>
        public static bool Find(Map map, string need, out R9WFound found)
        {
            found = null;
            if (map == null) return false;
            try
            {
                switch (need)
                {
                    case R9WMath.Newcomer: return NewcomerNow(map, out found);
                    case R9WMath.Flock: return FlockNow(map, out found);
                    case R9WMath.Fog: return FogNow(map, out found);
                    case R9WMath.Wreck: return WreckNow(map, out found);
                    case R9WMath.EarlyCold: return EarlyColdNow(map, out found);
                    case R9WMath.Drifted: return DriftedNow(map, out found);
                    case R9WMath.Grazers: return GrazersNow(map, out found);
                    case R9WMath.Lean: return LeanNow(map, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 event's land " + need, e);
            }
            return false;
        }

        // ---------------- R9W-E1: fruit from another land ----------------

        /// <summary>The plants of a kind on the map near the colony, unmarked and seen, the nearest first (at most <paramref name="max"/>).</summary>
        public static List<Plant> PlantsOf(Map map, ThingDef def, int max, bool ripeOnly)
        {
            if (map == null || def == null) return new List<Plant>();
            var mid = Middle(map);
            var dm = map.designationManager;
            return map.listerThings.ThingsOfDef(def).OfType<Plant>()
                .Where(p => p.Spawned && !p.Position.Fogged(map) && dm.DesignationOn(p) == null && p.Position.InHorDistOf(mid, 75f) && (!ripeOnly || p.HarvestableNow))
                .OrderBy(p => p.Position.DistanceToSquared(mid)).Take(Mathf.Max(0, max)).ToList();
        }

        private static bool NewcomerNow(Map map, out R9WFound found)
        {
            found = null;
            if (!NewcomerBook.NewcomersOn) return false;
            var b = NewcomerBook.Of(map);
            if (b == null) return false;
            foreach (var k in b.Kinds.Where(k => k != null && !k.animal).OrderByDescending(k => k.day))
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(k.def);
                if (def?.plant == null || def.plant.IsTree) continue;
                var plants = PlantsOf(map, def, R9WMath.MarkMax, false);
                if (!R9WMath.NewcomerPlant(false, k.state, plants.Count)) continue;
                found = new R9WFound
                {
                    thing = def, beast = def.label, tale = Verse.Find.ActiveLanguageWorker.Pluralize(def.label), place = plants[0], count = plants.Count,
                    note = "from:" + k.dir.ToString().ToLowerInvariant()
                };
                return true;
            }
            return false;
        }

        // ---------------- R9W-E2: the birds gathering to go ----------------

        private static bool FlockNow(Map map, out R9WFound found)
        {
            found = null;
            if (GenLocalDate.Season(map) != Season.Fall || !R9WMath.LateFall(GenLocalDate.DayOfSeason(map))) return false;
            // The winter ahead: the coldest twelfth's mean on this land, and whether the next season is one of snow (the land's
            // climate, Weather/LandClimate.cs), as the living land sends its birds away (WildMigrations).
            var now = LandClimate.SeasonNow(map);
            var next = LandClimate.SeasonAt(map, now.year, (now.quadrum + 1) % 4);
            float mean = Enumerable.Range(0, 12).Min(t => GenTemperature.AverageTemperatureAtTileForTwelfth(map.Tile, (Twelfth)t));
            if (!R9WMath.BirdsWillGo(mean + LandClimate.TempNow(map), next.snowSeason)) return false;
            var flocks = WildLife.On(map).Where(p => WildLife.Free(p) && WildLife.Bird(p.kindDef) && !p.Position.Fogged(map)).GroupBy(p => p.kindDef)
                .OrderByDescending(g => g.Count()).FirstOrDefault();
            if (flocks == null || flocks.Count() < R9WMath.FlockFrom) return false;
            var first = flocks.OrderBy(p => p.Position.DistanceToSquared(Middle(map))).First();
            found = new R9WFound { thing = flocks.Key.race, beast = flocks.Key.label, tale = WildLife.Many(flocks.Key), animal = first, count = flocks.Count() };
            return true;
        }

        // ---------------- R9W-E3: fog down the hills ----------------

        public static bool Foggy(Map map)
        {
            var w = map?.weatherManager?.curWeather;
            return w != null && (w.defName.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0 || w.defName.IndexOf("Mist", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>The colony's own people out past its home ground, on the land (free to walk home: not drafted, down or on an order).</summary>
        public static List<Pawn> OutFar(Map map)
        {
            var mid = Middle(map);
            return map.mapPawns.FreeColonistsSpawned.Where(p => !p.Dead && !p.Downed && !OwnHappenings.Held(p) && !map.areaManager.Home[p.Position]
                                                               && !p.Position.InHorDistOf(mid, R9WMath.OutFar)).ToList();
        }

        private static bool FogNow(Map map, out R9WFound found)
        {
            found = null;
            var l = Lands.Of(map);
            if (!R9WMath.FogEvening(Foggy(map), l.Contains("hills") || l.Contains("mountains"), GenLocalDate.HourOfDay(map))) return false;
            var out_ = OutFar(map);
            if (out_.Count == 0) return false;
            found = new R9WFound { count = out_.Count, spot = out_[0].Position };
            return true;
        }

        // ---------------- R9W-E4: the wreck at low tide ----------------

        /// <summary>The sea's edge nearest the colony: shallow water of the ocean (any water where the land names no ocean), or Invalid.</summary>
        public static IntVec3 Shore(Map map)
        {
            var mid = Middle(map);
            IntVec3 any = IntVec3.Invalid;
            foreach (var c in GenRadial.RadialCellsAround(mid, 56f, true))
            {
                if (!c.InBounds(map) || c.Fogged(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || !t.IsWater || t.passability == Traversability.Impassable) continue;
                if (t.defName.IndexOf("Ocean", StringComparison.OrdinalIgnoreCase) >= 0) return c;
                if (!any.IsValid) any = c;
            }
            return any;
        }

        private static bool WreckNow(Map map, out R9WFound found)
        {
            found = null;
            if (!Lands.Of(map).Contains("coast")) return false;
            var at = Shore(map);
            if (!at.IsValid) return false;
            found = new R9WFound { spot = at };
            return true;
        }

        // ---------------- R9W-E5: the cold came early ----------------

        private static bool EarlyColdNow(Map map, out R9WFound found)
        {
            found = null;
            if (!LandClimate.Works(map)) return false;
            var c = LandClimate.SeasonNow(map);
            if (!R9WMath.EarlyColdNow(c.role, c.kind, c.yearKind)) return false;
            int standing = GameCondition_Hail.Crops(map).Count;
            if (standing < R9WMath.StandingFrom) return false;
            found = new R9WFound { count = standing };
            return true;
        }

        // ---------------- R9W-E6: drifted in ----------------

        /// <summary>The colony's doors to the outside with a drift of snow against them (a cell on their open side), the deepest first.</summary>
        public static List<Building_Door> DriftedDoors(Map map)
        {
            var list = new List<(Building_Door d, float depth)>();
            foreach (var d in map.listerBuildings.allBuildingsColonist.OfType<Building_Door>())
            {
                if (!d.Spawned) continue;
                float deepest = 0f;
                foreach (var c in GenAdj.CellsAdjacentCardinal(d))
                {
                    if (!c.InBounds(map) || c.Roofed(map) || c.GetEdifice(map) != null) continue;
                    deepest = Mathf.Max(deepest, map.snowGrid.GetDepth(c));
                }
                if (deepest >= R9WMath.DriftDepth) list.Add((d, deepest));
            }
            return list.OrderByDescending(x => x.depth).Select(x => x.d).ToList();
        }

        private static bool DriftedNow(Map map, out R9WFound found)
        {
            found = null;
            var s = GenLocalDate.Season(map);
            var doors = DriftedDoors(map);
            if (!R9WMath.DriftedIn(doors.Count, s == Season.Winter || s == Season.PermanentWinter)) return false;
            found = new R9WFound { count = doors.Count, place = doors[0] };
            return true;
        }

        // ---------------- R9W-E7: deer in the crops at night ----------------

        /// <summary>Wild grazers (never a hunter, in nobody's story) in the colony's fields or at their edge, the biggest first.</summary>
        public static List<Pawn> InFields(Map map)
        {
            var fields = FieldBlight.Fields(map).ToList();
            if (fields.Count == 0) return new List<Pawn>();
            return WildLife.On(map).Where(p => WildLife.Free(p) && WildLife.Grazer(p.kindDef) && !p.RaceProps.predator && !p.Position.Fogged(map)
                                               && fields.Any(z => z.ContainsCell(p.Position) || z.Cells.Any(c => c.InHorDistOf(p.Position, R9WMath.FieldsReach))))
                .OrderByDescending(p => p.BodySize).ToList();
        }

        private static bool GrazersNow(Map map, out R9WFound found)
        {
            found = null;
            var g = InFields(map);
            if (!R9WMath.InTheCrops(g.Count, GenLocalDate.HourOfDay(map))) return false;
            var x = g[0];
            found = new R9WFound { animal = x, beast = x.kindDef.label, tale = WildLife.Many(x.kindDef), thing = x.def, count = g.Count };
            return true;
        }

        // ---------------- R9W-E8: the lean winter ----------------

        /// <summary>The nearest wild hunter of the land (a predator in nobody's story, not hunting mad) near the colony, or null.</summary>
        public static Pawn HunterNear(Map map)
        {
            var mid = Middle(map);
            return map.mapPawns.AllPawnsSpawned.Where(p => p.RaceProps?.Animal == true && p.RaceProps.predator && p.Faction == null && !p.Dead && !p.Downed && !p.InMentalState
                                                           && !p.Position.Fogged(map) && p.Position.InHorDistOf(mid, R9WMath.HunterNear))
                .OrderBy(p => p.Position.DistanceToSquared(mid)).FirstOrDefault();
        }

        private static bool LeanNow(Map map, out R9WFound found)
        {
            found = null;
            var wb = WildBook.Of(map);
            if (wb == null) return false;
            var s = GenLocalDate.Season(map);
            var hunter = wb.bold != null && wb.bold.Spawned && !wb.bold.Dead ? wb.bold : HunterNear(map);
            if (!R9WMath.LeanWinter(s == Season.Winter || s == Season.PermanentWinter, WildHunt.Lean(map, wb), WildHunt.HardWinter(map, wb), hunter != null)) return false;
            found = new R9WFound { animal = hunter, beast = hunter.kindDef.label, tale = WildLife.Many(hunter.kindDef) };
            return true;
        }

        // ---------------- On the map, as the letter comes ----------------

        /// <summary>
        /// What the event found, shown where it is (Quiet Wonders' effects where it is on, the game's own after): seed fluff over
        /// the newcomer's plants, birds over the flock, mist on the hillside, the surf at the shore, snow puffs at a drifted door,
        /// dust where the grazers stand, nothing for the hunter (it keeps out of sight).
        /// </summary>
        public static void Show(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (need)
                {
                    case R9WMath.Newcomer:
                        foreach (var p in PlantsOf(map, ctx.thing, 6, false))
                            if (QuietWondersFx.Scatter(map, "QW_Seed", p.TrueCenter(), 3, 0.6f) == 0) FleckMaker.ThrowDustPuff(p.TrueCenter(), map, 0.6f);
                        break;
                    case R9WMath.Flock:
                        if (ctx.stranger != null && ctx.stranger.Spawned && QuietWondersFx.ScatterAny(map, new[] { "QW_BirdBrown", "QW_BirdGrey" }, ctx.stranger.DrawPos, 6, 3f) == 0)
                            FleckMaker.ThrowDustPuff(ctx.stranger.DrawPos, map, 1f);
                        break;
                    case R9WMath.Fog:
                        if (ctx.spot.IsValid && QuietWondersFx.Scatter(map, "QW_Mist", ctx.spot.ToVector3Shifted(), 4, 5f) == 0) FleckMaker.ThrowSmoke(ctx.spot.ToVector3Shifted(), map, 3f);
                        break;
                    case R9WMath.Wreck:
                        if (ctx.spot.IsValid)
                        {
                            if (QuietWondersFx.Scatter(map, "QW_Ripple", ctx.spot.ToVector3Shifted(), 4, 2f) == 0) FleckMaker.WaterSplash(ctx.spot.ToVector3Shifted(), map, 1.5f, 3f);
                            QuietWondersFx.Play(map, "QW_SurfWash", ctx.spot);
                        }
                        break;
                    case R9WMath.Drifted:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.Scatter(map, "QW_SnowPuff", ctx.place.TrueCenter(), 5, 1.2f) == 0)
                            FleckMaker.ThrowAirPuffUp(ctx.place.TrueCenter(), map);
                        break;
                    case R9WMath.Grazers:
                        if (ctx.stranger != null && ctx.stranger.Spawned && !QuietWondersFx.Show(map, "QW_RunDust", ctx.stranger.DrawPos)) FleckMaker.ThrowDustPuff(ctx.stranger.DrawPos, map, 0.8f);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 event shown " + need, e);
            }
        }
    }

    // ===================== The round's effects =====================

    /// <summary>
    /// The event's newcomer plants (its thing) marked for the game's own work (<see cref="mode"/>): "harvest", the ripe ones
    /// marked for picking; "cut", all of them near the colony marked for cutting, so the kind does not take hold here. At most
    /// R9WMath.MarkMax, nearest the colony first.
    /// </summary>
    public class DilemmaEffect_R9WMarkKind : DilemmaEffect
    {
        public string mode = "harvest";

        public override bool ChanceEach => false;

        private bool Harvest => mode == "harvest";

        private List<Plant> Plants(DilemmaContext ctx) => R9WEvents.PlantsOf(ctx?.map, ctx?.thing, R9WMath.MarkMax, Harvest);

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && ctx.thing != null && Plants(ctx).Count == 0 ? (Harvest ? "CC_R9W_NoneRipe" : "CC_R9W_NoneLeft").Translate(ctx.thing.label.Named("PLANT")).Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var n = Plants(ctx).Count;
            if (n == 0) return;
            sheet.Play(("CC_R9W_Impact_Mark_" + mode).Translate(n.Named("N"), ctx.thing.label.Named("PLANT")).Resolve(), ("CC_R9W_Impact_Mark_" + mode + "Brief").Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || ctx.thing == null) return;
            try
            {
                var plants = Plants(ctx);
                foreach (var p in plants) FieldBlight.Mark(map, p, Harvest ? DesignationDefOf.HarvestPlant : DesignationDefOf.CutPlant);
                if (plants.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, ("CC_R9W_Marked_" + mode).Translate(plants.Count.Named("N"), ctx.thing.label.Named("PLANT")).Resolve(),
                        new LookTargets(plants.Cast<Thing>()), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 newcomer plants marked", e);
            }
        }
    }

    /// <summary>
    /// The wild grazers in and about the colony's fields driven off: each leaves the land by the game's own way out, dust where
    /// it bolts (Quiet Wonders' where it is on). Goes with the answer's watch at the field (the vigil), which keeps on into the
    /// night. Can't be chosen once they have gone.
    /// </summary>
    public class DilemmaEffect_R9WDriveOff : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R9WEvents.InFields(ctx.map).Count == 0 ? "CC_R9W_GrazersGone".Translate(((ctx as HappeningContext)?.tale ?? "").Named("BEASTS")).Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            int n = R9WEvents.InFields(ctx.map).Count;
            if (n > 0) sheet.Play("CC_R9W_Impact_Drive".Translate(n.Named("N"), ((ctx as HappeningContext)?.tale ?? "").Named("BEASTS")).Resolve(), "CC_R9W_Impact_DriveBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            int now = Find.TickManager.TicksGame;
            try
            {
                var beasts = R9WEvents.InFields(map);
                foreach (var x in beasts)
                {
                    if (x.mindState == null) continue;
                    x.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
                    x.mindState.exitMapAfterTick = now;
                    if (!QuietWondersFx.Show(map, "QW_RunDust", x.DrawPos)) FleckMaker.ThrowDustPuff(x.DrawPos, map, 0.8f);
                }
                if (beasts.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R9W_Driven".Translate(beasts.Count.Named("N"), WildLife.Many(beasts[0].kindDef).Named("BEASTS")).Resolve(),
                        new LookTargets(beasts.Cast<Thing>()), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 grazers driven off", e);
            }
        }
    }

    /// <summary>
    /// Everyone of the colony out on the land past its home ground walks home now (the game's own walk, to a cell near the
    /// middle), and finds their work there again; nobody drafted, in a break, down or on the player's own order is sent.
    /// </summary>
    public class DilemmaEffect_R9WCallIn : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && R9WEvents.OutFar(ctx.map).Count == 0 ? "CC_R9W_AllIn".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            var out_ = R9WEvents.OutFar(ctx.map);
            if (out_.Count > 0) sheet.Play("CC_R9W_Impact_CallIn".Translate(out_.Count.Named("N")).Resolve(), "CC_R9W_Impact_CallInBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var mid = R9WEvents.Middle(map);
                var sent = new List<Pawn>();
                foreach (var p in R9WEvents.OutFar(map))
                {
                    var to = CellFinder.RandomClosewalkCellNear(mid, map, 8, c => c.Standable(map) && map.areaManager.Home[c]);
                    if (to.IsValid && OwnHappenings.GoTo(p, to, GenDate.TicksPerHour * 2)) sent.Add(p);
                }
                if (sent.Count > 0)
                    Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R9W_CalledIn".Translate(sent.Count.Named("N")).Resolve(), new LookTargets(sent), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9 called in", e);
            }
        }
    }
}
