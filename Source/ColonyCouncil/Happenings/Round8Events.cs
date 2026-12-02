using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Content round 8's events on the map, callers and small troubles of visitors (docs/content-round-8-events.md;
    // Defs/IncidentDefs/Rimfolk_Round8_Events.xml and Rimfolk_Round8_Visitors.xml, Defs/EncounterDefs/Rimfolk_Round8_Visitors.xml).
    // Every event is told from data (HappeningWorker_Setting) with one more thing the land must show, read from the map and from
    // the living land's record: ripe crops in a hot summer, eggs laid by the land's own birds by the water, still water drawn back
    // in a dry spell, a boom of game, a winter without snow, wild growth inside the home area, grazers starving in deep snow, a
    // warm spring, an ore vein in the rock, the sea's fish. The answers are the effects there are, and four small ones below that
    // mark the game's own work (trees to fell, growth to cut back, ore to mine) or pick what a search brings home. The rules
    // without game types are in R8EMath. Nothing is saved but what the event's letter keeps (its thing, its tale, its place).

    /// <summary>
    /// What a round 8 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R8EMath.Needs"/>), the land
    /// as tags (<see cref="HappeningWorker_Setting.AddLandTags"/>: "desert|hot", "jungle"), and the things it may pick by name,
    /// the first loaded of them (the pond's fish, the sea's fish): any active mod's, the game's after.
    /// </summary>
    public class R8ESetting : DefModExtension
    {
        public string need;
        public string land;
        public List<string> things;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!need.NullOrEmpty() && !R8EMath.IsNeed(need)) yield return "unknown need " + need;
            if ((need == R8EMath.Pond || need == R8EMath.SeaFish) && things.NullOrEmpty()) yield return need + " needs the things it may pick";
        }
    }

    /// <summary>A round 8 event: a <see cref="HappeningWorker_Setting"/> with the land's state its <see cref="R8ESetting"/> asks for.</summary>
    public class HappeningWorker_R8E : HappeningWorker_Setting
    {
        public R8ESetting R8 => def.GetModExtension<R8ESetting>() ?? NoR8;

        private static readonly R8ESetting NoR8 = new R8ESetting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            // The cheap checks first (the land, the people), the map's reading last.
            var r = R8;
            if (!R8E.LandIs(map, r.land) || !base.CanHappen(map, ext)) return false;
            return r.need.NullOrEmpty() || R8E.Find(map, r, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R8;
            R8EFound found = null;
            if (!r.need.NullOrEmpty() && !R8E.Find(ctx.map, r, out found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found == null) return true;
            if (found.thing != null) ctx.thing = found.thing;
            if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
            if (!found.beast.NullOrEmpty()) ctx.beast = found.beast;
            if (found.place != null) ctx.place = found.place;
            if (found.animal != null) ctx.stranger = found.animal;
            if (found.count > 0 && ext.amount.max <= 0) ctx.count = found.count;
            return true;
        }
    }

    /// <summary>What a round 8 event found on the map for its letter: {THING}, {TALE}, {BEAST}, the place, the animal, {COUNT}.</summary>
    public sealed class R8EFound
    {
        public ThingDef thing;
        public string tale, beast;
        public Thing place;
        public Pawn animal;
        public int count;
    }

    /// <summary>The round's readings of the map and the living land.</summary>
    public static class R8E
    {
        /// <summary>The land's tags fit the expression ("desert|hot"); none asked: any land.</summary>
        public static bool LandIs(Map map, string land)
        {
            if (land.NullOrEmpty()) return true;
            if (map == null) return false;
            var tags = new HashSet<string>();
            HappeningWorker_Setting.AddLandTags(map, tags);
            return Flavor.Match("[" + land + "]", tags) >= 0;
        }

        /// <summary>The state an event needs is on the map now, and what it found.</summary>
        public static bool Find(Map map, R8ESetting r, out R8EFound found)
        {
            found = null;
            if (map == null || r == null) return false;
            try
            {
                switch (r.need)
                {
                    case R8EMath.Ripe: return RipeNow(map, out found);
                    case R8EMath.Eggs: return EggsNow(map, out found);
                    case R8EMath.Pond: return PondNow(map, r.things, out found);
                    case R8EMath.Boom: return BoomNow(map, out found);
                    case R8EMath.Snowless: return SnowlessNow(map);
                    case R8EMath.Overgrown: return OvergrownNow(map, out found);
                    case R8EMath.Hungry: return HungryNow(map, out found);
                    case R8EMath.Early: return EarlyNow(map, out found);
                    case R8EMath.Ore: return OreNow(map, out found);
                    case R8EMath.SeaFish: return SeaFishNow(r.things, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 event's land " + r.need, e);
            }
            return false;
        }

        /// <summary>The first of these things that is loaded (any active mod's, by name), or null.</summary>
        public static ThingDef First(List<string> names) =>
            names?.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).FirstOrDefault(d => d != null);

        // ---------------- R8E-E1: the harvest by night ----------------

        /// <summary>The ripe crops in the colony's fields (each counted once, up to a little more than the event needs).</summary>
        public static int Ripe(Map map, int stopAt)
        {
            int n = 0;
            foreach (var z in map.zoneManager.AllZones.OfType<Zone_Growing>())
                foreach (var c in z.Cells)
                {
                    if (c.GetPlant(map) is Plant p && p.HarvestableNow && p.def.plant.harvestedThingDef != null && !p.def.plant.IsTree) n++;
                    if (n >= stopAt) return n;
                }
            return n;
        }

        private static bool RipeNow(Map map, out R8EFound found)
        {
            found = null;
            var tile = map.TileInfo;
            if (tile == null) return false;
            bool warm = LandClimate.Works(map) && LandClimate.SeasonNow(map).kind == SeasonKind.Warm;
            if (!R8EMath.HotSummer(tile.temperature, tile.rainfall, warm)) return false;
            int ripe = Ripe(map, R8EMath.MinRipe * 4);
            if (ripe < R8EMath.MinRipe) return false;
            found = new R8EFound { count = ripe };
            return true;
        }

        // ---------------- R8E-E2: eggs by the water ----------------

        /// <summary>The egg a kind lays (unfertilized), or null.</summary>
        public static ThingDef EggOf(PawnKindDef k) => k?.race?.GetCompProperties<CompProperties_EggLayer>()?.eggUnfertilizedDef;

        private static bool EggsNow(Map map, out R8EFound found)
        {
            found = null;
            // Water near the colony to walk along.
            if (!WildLife.Water(map, GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map)).IsValid) return false;
            // The land's own layers that nest in the season now: any mod's birds and turtles, the commonest first; never a hunter.
            var layers = WildLife.LandKinds(map, k => EggOf(k) != null && !k.RaceProps.predator && k.RaceProps.baseBodySize <= 1.2f);
            if (layers.Count == 0) return false;
            var best = layers.OrderByDescending(x => x.weight).First().kind;
            found = new R8EFound { thing = EggOf(best), tale = WildLife.Many(best), beast = best.label };
            return true;
        }

        // ---------------- R8E-E3: the pond drawn back ----------------

        private static bool PondNow(Map map, List<string> fish, out R8EFound found)
        {
            found = null;
            if (!LandWater.On) return false;
            var b = LandBook.Of(map);
            if (b == null) return false;
            int dried = b.Water.Count(w => w != null && w.dried);
            if (!R8EMath.PondDrawnBack(dried, b.dryRun)) return false;
            var f = First(fish);
            if (f == null) return false;
            found = new R8EFound { thing = f, tale = f.label, count = dried };
            return true;
        }

        // ---------------- R8E-C2: the sea's fish ----------------

        private static bool SeaFishNow(List<string> fish, out R8EFound found)
        {
            found = null;
            var f = First(fish);
            if (f == null) return false;
            found = new R8EFound { thing = f, tale = f.label };
            return true;
        }

        // ---------------- R8E-E4: a year of plenty ----------------

        private static bool BoomNow(Map map, out R8EFound found)
        {
            found = null;
            if (!WildBook.NumbersOn) return false;
            var book = WildBook.Of(map);
            if (book == null || book.Kinds.Count == 0) return false;
            var on = WildLife.On(map);
            PawnKindDef best = null;
            float bestNumber = 0f;
            foreach (var k in book.Kinds)
            {
                var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                if (def == null || def.RaceProps.predator) continue;
                int here = on.Count(p => p.kindDef == def);
                if (!R8EMath.Booming(k.cls, k.number, here) || k.number <= bestNumber) continue;
                best = def;
                bestNumber = k.number;
            }
            if (best == null) return false;
            found = new R8EFound { thing = best.race, tale = WildLife.Many(best), beast = best.label };
            return true;
        }

        // ---------------- R8E-E5: a winter without snow ----------------

        private static bool SnowlessNow(Map map)
        {
            if (!LandClimate.Works(map)) return false;
            var c = LandClimate.SeasonNow(map);
            return R8EMath.SnowlessWinter(c.role, c.kind, c.snowSeason) && YearFour.TreesForWood(map, R8EMath.MinTrees).Count >= R8EMath.MinTrees;
        }

        // ---------------- R8E-E8: an early spring ----------------

        /// <summary>Cells of the colony's fields with nothing growing in them yet, up to a little more than the event needs.</summary>
        public static int ToSow(Map map, int stopAt)
        {
            int n = 0;
            foreach (var z in map.zoneManager.AllZones.OfType<Zone_Growing>())
            {
                if (!z.allowSow) continue;
                foreach (var c in z.Cells)
                {
                    if (c.GetPlant(map) == null && c.GetEdifice(map) == null) n++;
                    if (n >= stopAt) return n;
                }
            }
            return n;
        }

        private static bool EarlyNow(Map map, out R8EFound found)
        {
            found = null;
            if (!LandClimate.Works(map)) return false;
            var c = LandClimate.SeasonNow(map);
            if (!R8EMath.EarlySpring(c.role, c.kind)) return false;
            int n = ToSow(map, R8EMath.MinToSow * 4);
            if (n < R8EMath.MinToSow) return false;
            found = new R8EFound { count = n };
            return true;
        }

        // ---------------- R8E-E6: the jungle at the walls ----------------

        /// <summary>No one at home whose faith holds felling trees wrong.</summary>
        public static bool TreesAllowed(Map map) => !map.mapPawns.FreeColonistsSpawned.Any(p => Beliefs.Forbids(p, Belief.NoTreeCutting));

        /// <summary>
        /// The wild growth inside the colony's home area that cutting back takes (R8EMath.CutBack), nearest the middle first:
        /// bushes, vines and young trees, as the letter tells; never the grass of the yard (LandPlants' grasses), which is no
        /// jungle at the walls.
        /// </summary>
        public static List<Plant> Overgrowth(Map map, int max)
        {
            var home = map.areaManager.Home;
            var dm = map.designationManager;
            var center = TemplatePlanner.ColonyCenter(map);
            bool trees = TreesAllowed(map);
            return map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>()
                .Where(p => p.Spawned && home[p.Position] && p.Position.GetZone(map) == null && dm.DesignationOn(p) == null && !p.Position.Fogged(map)
                            && (trees || !p.def.plant.IsTree) && LandPlants.ClassOf(p.def) != LandPlants.Grass
                            && !(p.HarvestableNow && (p.def.plant.harvestedThingDef?.IsNutritionGivingIngestible ?? false))
                            && R8EMath.CutBack(p.def.plant.IsTree, p.Growth, p.def.plant.Sowable && p.Position.GetZone(map) != null, !p.def.plant.allowAutoCut))
                .OrderBy(p => p.Position.DistanceToSquared(center)).Take(Mathf.Max(0, max)).ToList();
        }

        private static bool OvergrownNow(Map map, out R8EFound found)
        {
            found = null;
            int n = Overgrowth(map, R8EMath.CutBackMax).Count;
            if (n < R8EMath.MinOvergrown) return false;
            found = new R8EFound { count = n };
            return true;
        }

        // ---------------- R8E-E7: grazers in the deep snow ----------------

        private static bool HungryNow(Map map, out R8EFound found)
        {
            found = null;
            var center = TemplatePlanner.ColonyCenter(map);
            var hungry = WildLife.On(map).Where(p => WildLife.Free(p) && WildLife.Grazer(p.kindDef) && !p.RaceProps.predator
                                                     && p.needs?.food != null && R8EMath.Starving(p.needs.food.CurLevelPercentage))
                .OrderBy(p => p.Position.DistanceToSquared(center)).ToList();
            if (hungry.Count < R8EMath.MinHungry) return false;
            var x = hungry[0];
            found = new R8EFound { animal = x, tale = WildLife.Many(x.kindDef), beast = x.kindDef.label, count = hungry.Count(p => p.kindDef == x.kindDef) };
            return true;
        }

        // ---------------- R8E-C3: the prospector ----------------

        /// <summary>The nearest seam of ore in the rock the colony can see and hasn't marked, within reach of its middle.</summary>
        public static Thing Seam(Map map)
        {
            var center = TemplatePlanner.ColonyCenter(map);
            var dm = map.designationManager;
            foreach (var c in GenRadial.RadialCellsAround(center, Mathf.Min(R8EMath.OreReach, GenRadial.MaxRadialPatternRadius - 1f), true))
            {
                if (!c.InBounds(map) || c.Fogged(map)) continue;
                var m = c.GetFirstMineable(map);
                if (m == null || m.def.building == null || !m.def.building.isResourceRock || m.def.building.mineableThing == null) continue;
                if (dm.DesignationAt(c, DesignationDefOf.Mine) != null || dm.DesignationAt(c, DesignationDefOf.MineVein) != null) continue;
                return m;
            }
            return null;
        }

        /// <summary>The cells of the seam a rock is part of (the same ore, side by side), unmarked and seen, nearest first.</summary>
        public static List<IntVec3> SeamCells(Map map, Thing rock, int max)
        {
            var cells = new List<IntVec3>();
            if (rock == null || !rock.Spawned || rock.Map != map) return cells;
            var dm = map.designationManager;
            var open = new Queue<IntVec3>();
            var seen = new HashSet<IntVec3> { rock.Position };
            open.Enqueue(rock.Position);
            while (open.Count > 0 && cells.Count < max)
            {
                var c = open.Dequeue();
                var m = c.GetFirstMineable(map);
                if (m == null || m.def != rock.def || c.Fogged(map)) continue;
                if (dm.DesignationAt(c, DesignationDefOf.Mine) == null && dm.DesignationAt(c, DesignationDefOf.MineVein) == null) cells.Add(c);
                foreach (var d in GenAdj.CardinalDirections)
                {
                    var n = c + d;
                    if (n.InBounds(map) && seen.Add(n)) open.Enqueue(n);
                }
            }
            return cells;
        }

        private static bool OreNow(Map map, out R8EFound found)
        {
            found = null;
            var rock = Seam(map);
            if (rock == null) return false;
            found = new R8EFound { place = rock, tale = rock.def.label, count = SeamCells(map, rock, R8EMath.OreMax).Count };
            return true;
        }
    }

    // ===================== The round's effects =====================

    /// <summary>
    /// A search (<see cref="DilemmaEffect_Search"/>) whose find is the event's own thing: the eggs of the land's birds, the fish
    /// stranded by the water drawn back. Found at the feet of whoever found it when they're back, as any search's.
    /// </summary>
    public class DilemmaEffect_R8EFind : DilemmaEffect_Search
    {
        private T With<T>(DilemmaContext ctx, Func<T> f)
        {
            var was = thing;
            if (ctx?.thing != null) thing = ctx.thing;
            try
            {
                return f();
            }
            finally
            {
                thing = was;
            }
        }

        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label) =>
            With(ctx, () =>
            {
                base.DescribePlay(ctx, sheet, label);
                return true;
            });

        public override void Apply(DilemmaContext ctx) =>
            With(ctx, () =>
            {
                base.Apply(ctx);
                return true;
            });

        protected override bool Fill(PlayOut p, DilemmaContext ctx) => With(ctx, () => base.Fill(p, ctx));
    }

    /// <summary>A hunting party (<see cref="DilemmaEffect_HuntParty"/>) after the kind the event is about (its thing, the animal's race) first.</summary>
    public class DilemmaEffect_R8EHuntKind : DilemmaEffect_HuntParty
    {
        private T With<T>(DilemmaContext ctx, Func<T> f)
        {
            var was = kinds;
            if (ctx?.thing?.race != null) kinds = ctx.thing.defName;
            try
            {
                return f();
            }
            finally
            {
                kinds = was;
            }
        }

        protected override void DescribePlay(DilemmaContext ctx, ImpactSheet sheet, string label) =>
            With(ctx, () =>
            {
                base.DescribePlay(ctx, sheet, label);
                return true;
            });

        protected override bool Fill(PlayOut p, DilemmaContext ctx) => With(ctx, () => base.Fill(p, ctx));
    }

    /// <summary>
    /// A winter felling: the nearest wild grown trees outside the home area and the colony's zones marked for the game's own
    /// cutting (<see cref="count"/>), the logs the woodcutters' to bring in. A faith at home that holds felling wrong is named
    /// under the answer.
    /// </summary>
    public class DilemmaEffect_R8EMarkTrees : DilemmaEffect
    {
        public int count = R8EMath.FellTrees;

        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && YearFour.TreesForWood(ctx.map, 1).Count == 0 ? "CC_R8E_NoTrees".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            int n = YearFour.TreesForWood(ctx.map, count).Count;
            if (n == 0) return;
            sheet.Play("CC_R8E_Impact_Fell".Translate(n).Resolve(), "CC_R8E_Impact_FellBrief".Translate().Resolve());
            if (!R8E.TreesAllowed(ctx.map))
                sheet.Add(ImpactKind.Mood, -1, "CC_Impact_TreesFaith".Translate().Resolve(), "CC_Impact_TreesFaithBrief".Translate().Resolve(), "treesfaith");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var trees = YearFour.TreesForWood(map, count);
                foreach (var p in trees) FieldBlight.Mark(map, p, DesignationDefOf.CutPlant);
                if (trees.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R8E_TreesMarked".Translate(trees.Count.Named("N")).Resolve(), new LookTargets(trees.Cast<Thing>()),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 trees marked", e);
            }
        }
    }

    /// <summary>
    /// The wild growth inside the colony's home area cut back: up to <see cref="max"/> bushes, vines and young trees (never the
    /// yard's grass, a crop, a grown tree, anything sown or set apart, nor a ripe food plant) marked for the game's own cutting, nearest the
    /// middle of the colony first. Young trees only when nobody's faith at home holds felling wrong.
    /// </summary>
    public class DilemmaEffect_R8ECutBack : DilemmaEffect
    {
        public int max = R8EMath.CutBackMax;

        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx?.map == null) return;
            int n = R8E.Overgrowth(ctx.map, max).Count;
            if (n > 0) sheet.Play("CC_R8E_Impact_CutBack".Translate(n).Resolve(), "CC_R8E_Impact_CutBackBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var plants = R8E.Overgrowth(map, max);
                foreach (var p in plants) FieldBlight.Mark(map, p, DesignationDefOf.CutPlant);
                if (plants.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R8E_CutBackMarked".Translate(plants.Count.Named("N")).Resolve(), new LookTargets(plants.Cast<Thing>()),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 growth marked", e);
            }
        }
    }

    /// <summary>
    /// The seam the event's place is part of marked for the game's own mining (up to <see cref="max"/> cells of the same ore side
    /// by side, seen and not marked already): the prospector's find, for the colony's miners.
    /// </summary>
    public class DilemmaEffect_R8EMarkOre : DilemmaEffect
    {
        public int max = R8EMath.OreMax;

        public override bool ChanceEach => false;

        private static Thing Rock(DilemmaContext ctx) => (ctx as HappeningContext)?.place;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R8E.SeamCells(ctx.map, Rock(ctx), 1).Count == 0 ? "CC_R8E_NoSeam".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var rock = Rock(ctx);
            if (ctx?.map == null || rock?.def?.building?.mineableThing == null) return;
            int n = R8E.SeamCells(ctx.map, rock, max).Count;
            if (n > 0) sheet.Play("CC_R8E_Impact_Ore".Translate(n, rock.def.label).Resolve(), "CC_R8E_Impact_OreBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var rock = Rock(ctx);
            if (map == null || rock == null) return;
            try
            {
                var cells = R8E.SeamCells(map, rock, max);
                var dm = map.designationManager;
                foreach (var c in cells) dm.AddDesignation(new Designation(c, DesignationDefOf.Mine));
                if (cells.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map,
                        "CC_R8E_OreMarked".Translate(cells.Count.Named("N"), rock.def.label.Named("ORE")).Resolve(),
                        new LookTargets(new GlobalTargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8 seam marked", e);
            }
        }
    }

    // ===================== The small troubles of visitors (R8E-N1, R8E-N2) =====================

    /// <summary>
    /// Guests up late (a nuisance, Strangers/Nuisances.cs): in the morning, a visitor of another people at peace with the colony
    /// (a guest, a trader, a caller; never a prisoner) stands a few steps from the bed this colonist slept in: they were up and
    /// talking near it in the night. {THING} is their people. Fixed by giving guests a place to sleep away from the bedrooms.
    /// </summary>
    public class NuisanceCheck_R8EGuestsLate : NuisanceCheckWorker
    {
        public override string Check(Pawn p, Map map)
        {
            var bed = p.ownership?.OwnedBed;
            if (bed == null || !bed.Spawned || bed.Map != map || bed.Medical) return null;
            int now = Find.TickManager.TicksGame, hour = GenLocalDate.HourOfDay(map);
            foreach (var x in map.mapPawns.AllPawnsSpawned)
            {
                if (x == p || x.Faction == null || x.Faction == Faction.OfPlayer || x.HostileTo(Faction.OfPlayer) || x.IsPrisoner || x.IsSlave) continue;
                if (x.RaceProps?.Humanlike != true || x.Downed || x.Dead) continue;
                // Here through the night: a trader come at first light kept nobody awake.
                if (!R8EMath.HereOvernight(now - x.spawnedTick, hour)) continue;
                if (!R8EMath.Near(x.Position.DistanceToSquared(bed.Position), R8EMath.GuestsNear)) continue;
                return x.Faction.Name;
            }
            return null;
        }
    }

    /// <summary>
    /// A camp's late night (a nuisance): in the morning, a camp of strangers on the colony's land (Camps/) has its fire within a
    /// short walk of the bed this colonist slept in, and they were up by it late. {THING} is the camp's people. Fixed by the
    /// camp moving on, or by sleeping on the far side of the colony.
    /// </summary>
    public class NuisanceCheck_R8ECampLate : NuisanceCheckWorker
    {
        public override string Check(Pawn p, Map map)
        {
            var bed = p.ownership?.OwnedBed;
            if (bed == null || !bed.Spawned || bed.Map != map || bed.Medical) return null;
            int now = Find.TickManager.TicksGame, hour = GenLocalDate.HourOfDay(map);
            foreach (var c in CampTracker.VisitorsAt(map))
            {
                if (c == null || !c.Settled || c.Hostile || !c.center.IsValid || c.Here.Count == 0) continue;
                // Camped there through the night: one that came this morning kept nobody awake.
                if (c.arrivedTick < 0 || !R8EMath.HereOvernight(now - c.arrivedTick, hour)) continue;
                if (!R8EMath.Near(c.center.DistanceToSquared(bed.Position), R8EMath.CampNear)) continue;
                return c.faction?.Name ?? "";
            }
            return null;
        }
    }
}
