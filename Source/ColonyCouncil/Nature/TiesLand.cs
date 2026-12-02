using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// E2, the council's questions about the land (docs/design/living-land-ties.md): what each question reads from the map, the
    /// land's record and the climate (the oldest tree of the land's own, a field worn by seasons of sowing, a lean year's game,
    /// a beast of a kind new to the land, a pasture grazed bare, the trend the land's record shows), and the fields' seasons
    /// counted in the ties' hour, with a field's rest ended and its ground the better for it.
    /// </summary>
    public static class TiesLand
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>The season key now on a map (year × 4 + quadrum, local).</summary>
        public static int SeasonKey(Map map) => TiesMath.SeasonKey(GenLocalDate.Year(map), GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays);

        /// <summary>The day of the season now (0 to 14).</summary>
        public static int DayInSeason(Map map) => GenLocalDate.DayOfYear(map) % WeatherMath.QuarterDays;

        /// <summary>The colony's grown people at home, able to take part.</summary>
        public static List<Pawn> Grown(Map map) => VarietyThree.Grown(map);

        // ================= The old tree =================

        /// <summary>
        /// The oldest tree of the land's own out on its land (LandPlants.WildHere: a tree not of this land, or the gods' great trees,
        /// never), grown, outside the home area and any zone, not marked for anything, not one the council kept; old by its years
        /// and its kind's life (TiesMath.Old). Null when there is none.
        /// </summary>
        public static Plant OldTree(Map map)
        {
            var book = TiesBook.Instance;
            if (map == null || book == null) return null;
            int hk = Homes.KeyOf(map);
            var home = map.areaManager.Home;
            Plant best = null;
            float bestAge = 0f;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
            {
                if (!(t is Plant p) || !p.Spawned || p.sown || p.def?.plant == null || !p.def.plant.IsTree || p.LifeStage != PlantLifeStage.Mature || p.Blighted) continue;
                if (p.def.plant.treeCategory == TreeCategory.Super || !LandPlants.WildHere(map, p.def)) continue;
                if (home[p.Position] || p.Position.Fogged(map) || p.Position.GetZone(map) != null || map.designationManager.DesignationOn(p) != null) continue;
                if (TiesBook.Has(book.kept, hk, p.thingIDNumber.ToString())) continue;
                float age = p.Age / (float)GenDate.TicksPerYear;
                float life = p.def.plant.LimitedLifespan ? p.def.plant.LifespanTicks / (float)GenDate.TicksPerYear : 0f;
                if (!TiesMath.Old(age, life) || age <= bestAge) continue;
                best = p;
                bestAge = age;
            }
            return best;
        }

        /// <summary>The colony's wood is short of what a winter wants (YearFourMath.WoodWanted).</summary>
        public static bool WoodShort(Map map)
        {
            var age = Ages.Of(map);
            int wanted = YearFourMath.WoodWanted(map.mapPawns.FreeColonistsSpawnedCount, age == WorldAge.Tribal || age == WorldAge.Medieval);
            return map.resourceCounter.GetCount(ThingDefOf.WoodLog) < wanted;
        }

        // ================= Fields =================

        /// <summary>A growing zone by its ID, or null.</summary>
        public static Zone_Growing Zone(Map map, int id) => map?.zoneManager?.AllZones.OfType<Zone_Growing>().FirstOrDefault(z => z.ID == id);

        /// <summary>Cells of a field whose ground a rest would better (TiesMath.Rested), with nothing built on them.</summary>
        public static List<IntVec3> Improvable(Zone_Growing z)
        {
            var map = z?.Map;
            var list = new List<IntVec3>();
            if (map == null) return list;
            foreach (var c in z.Cells)
            {
                var t = c.GetTerrain(map);
                if (t == null || TiesMath.Rested(t.defName) == null || map.terrainGrid.FoundationAt(c) != null || c.GetEdifice(map) != null) continue;
                list.Add(c);
            }
            return list;
        }

        /// <summary>A field worn by seasons of sowing (TiesMath.FallowAfter), still sown, out in the open, with enough ground a rest would better; not asked yet.</summary>
        public static (Zone_Growing zone, TiesFieldRec rec) TiredField(Map map)
        {
            var book = TiesBook.Instance;
            if (book == null || map == null) return (null, null);
            int hk = Homes.KeyOf(map);
            foreach (var f in book.Fields().Where(f => f.home == hk && f.rest < 0 && !f.asked && f.seasons >= TiesMath.FallowAfter).OrderByDescending(f => f.seasons))
            {
                var z = Zone(map, f.zone);
                if (z == null || !z.allowSow || !YearFour.Fields(map).Contains(z) || !YearFour.FoodField(z)) continue;
                if (Improvable(z).Count < TiesMath.FallowMinCells) continue;
                return (z, f);
            }
            return (null, null);
        }

        /// <summary>A field record changed: saved back (by home and zone).</summary>
        public static void Save(TiesFieldRec rec)
        {
            var book = TiesBook.Instance;
            if (book == null || rec == null) return;
            var list = book.Fields();
            int i = list.FindIndex(f => f.home == rec.home && f.zone == rec.zone);
            if (i < 0) list.Add(rec);
            else list[i] = rec;
            book.SaveFields(list);
        }

        /// <summary>
        /// The ties' hour: when a home's season turns, the fields sown in the open count another season (a third of each sown at
        /// least), a field's rest through the season just ended is over (sown again, its ground a step better here and there),
        /// and fields gone are let go.
        /// </summary>
        internal static void Fields(TiesBook book, int now)
        {
            foreach (var map in Homes.All.ToList())
            {
                if (map == null || !map.IsPlayerHome) continue;
                int hk = Homes.KeyOf(map), key = SeasonKey(map);
                string last = TiesBook.Of(book.seen, hk);
                if (last == key.ToString()) continue;
                TiesBook.Add(book.seen, hk, key.ToString(), TiesMath.MaxSeen);
                if (last == null) continue;
                Turned(map, book, hk, key);
            }
        }

        private static void Turned(Map map, TiesBook book, int hk, int key)
        {
            var list = book.Fields();
            foreach (var f in list.Where(f => f.home == hk && f.rest >= 0 && key > f.rest).ToList())
            {
                EndRest(map, f);
                f.rest = -1;
                f.seasons = 0;
                f.asked = false;
                f.fodder = false;
                f.crop = "";
            }
            foreach (var z in YearFour.Fields(map).ToList())
            {
                if (YearFour.Sown(z) * 3 < z.Cells.Count) continue;
                var f = list.FirstOrDefault(x => x.home == hk && x.zone == z.ID);
                if (f == null) list.Add(f = new TiesFieldRec { home = hk, zone = z.ID });
                if (f.rest < 0) f.seasons++;
            }
            list.RemoveAll(f => f.home == hk && Zone(map, f.zone) == null);
            // The fields kept are each home's longest-sown, a few at most.
            list = list.OrderBy(f => f.rest >= 0 ? 0 : 1).ThenByDescending(f => f.seasons).Take(TiesMath.MaxFields).ToList();
            book.SaveFields(list);
        }

        /// <summary>A field's rest is over: sown again (its old crop back after fodder), a few cells of its ground a step better.</summary>
        private static void EndRest(Map map, TiesFieldRec f)
        {
            var z = Zone(map, f.zone);
            if (z == null) return;
            try
            {
                // Rested only if it was left as the council said: not sown again by hand, the fodder not taken out early.
                bool rested = f.fodder ? z.GetPlantDefToGrow()?.defName != f.crop : !z.allowSow;
                z.allowSow = true;
                if (!rested)
                {
                    Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_Ties_FallowBroken".Translate(z.label.Named("FIELD")).Resolve(), new LookTargets(z.Cells[z.Cells.Count / 2], map),
                        MessageTypeDefOf.NeutralEvent);
                    return;
                }
                if (f.fodder)
                {
                    var crop = f.crop.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(f.crop);
                    if (crop != null && PlantUtility.CanSowOnGrower(crop, z)) z.SetPlantDefToGrow(crop);
                }
                var cells = Improvable(z);
                int n = TiesMath.FallowCells(cells.Count, f.fodder), done = 0;
                foreach (var c in cells.InRandomOrder())
                {
                    if (done >= n) break;
                    var to = DefDatabase<TerrainDef>.GetNamedSilentFail(TiesMath.Rested(c.GetTerrain(map).defName));
                    if (to == null) continue;
                    map.terrainGrid.SetTerrain(c, to);
                    done++;
                }
                Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_Ties_FallowDone".Translate(z.label.Named("FIELD"), done.Named("N")).Resolve(),
                    new LookTargets(z.Cells[z.Cells.Count / 2], map), MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the land's ties: a field's rest over", e);
            }
        }

        // ================= A lean year =================

        /// <summary>A lean year for the hunters now (TiesMath.Lean): the year's or the season's extreme, or a winter with the stores short.</summary>
        public static bool Lean(Map map)
        {
            if (map == null || !LandClimate.Works(map)) return false;
            var c = LandClimate.SeasonNow(map);
            return TiesMath.Lean(c.kind, c.extreme, c.yearKind, c.role, AdvisorWorker_Food.DaysOfFood(map));
        }

        /// <summary>Wild game on the land the hunters could take (PlayHunt.Safe).</summary>
        public static List<Pawn> Game(Map map) => map.mapPawns.AllPawnsSpawned.Where(a => PlayHunt.Safe(a, map)).ToList();

        /// <summary>Someone of the colony hunts and has a weapon to hunt with.</summary>
        public static bool AnyHunter(Map map) =>
            map.mapPawns.FreeColonistsSpawned.Any(p => !p.Downed && p.workSettings != null && p.workSettings.WorkIsActive(WorkTypeDefOf.Hunting) && WorkGiver_HunterHunt.HasHuntingWeapon(p));

        // ================= A beast new to the land =================

        /// <summary>
        /// A wild animal of a kind the land doesn't have (not among the wild animals of any of the map's lands, nor of the colony's
        /// own kinds), out in the open on the map, calm, nobody's, not a god's; one of a kind the council was asked about before
        /// never. Null when none. The map's lands are all of them (GreatHerds.LandAnimals), as the wild's own passes read them: a
        /// map with biome transitions has its swamp's or grassland's animals as its own too (the review of 2 December 2026: only the
        /// main land's were counted, and the player's rainforest, with swamp and grassland at its edges, was asked about a bullfrog).
        /// </summary>
        public static Pawn NewBeast(Map map)
        {
            var book = TiesBook.Instance;
            if (map == null || book == null) return null;
            int hk = Homes.KeyOf(map);
            var own = new HashSet<ThingDef>(GreatHerds.LandAnimals(map).Select(k => k.race).Where(r => r != null));
            var colony = new HashSet<ThingDef>(map.mapPawns.SpawnedColonyAnimals.Select(a => a.def));
            foreach (var a in map.mapPawns.AllPawnsSpawned)
            {
                if (a == null || a.Faction != null || a.RaceProps == null || !a.RaceProps.Animal || a.Dead || a.Downed || a.InMentalState || a.RaceProps.Dryad) continue;
                if (a.Position.Fogged(map) || a.GetLord() != null || a.IsQuestLodger() || colony.Contains(a.def) || own.Contains(a.def)) continue;
                if (a.health?.hediffSet?.hediffs?.Any(h => h?.def?.defName != null && h.def.defName.StartsWith("Rimfolk_God")) == true) continue;
                if (TiesBook.Has(book.kinds, hk, a.def.defName)) continue;
                return a;
            }
            return null;
        }

        /// <summary>The beast can be tamed by the handler now: a kind the game lets be tamed, by someone skilled enough, not marked already.</summary>
        public static string CantTame(Pawn beast, Pawn handler)
        {
            if (beast == null || beast.Dead || !beast.Spawned || beast.Faction != null) return "CC_Ties_BeastGone".Translate().ToString();
            if (!beast.RaceProps.Animal || beast.GetStatValue(StatDefOf.Wildness) >= 1f || !TameUtility.CanTame(beast)) return "CC_Ties_BeastWild".Translate(beast.LabelShort.Named("BEAST")).Resolve();
            if (handler == null || handler.Dead || handler.WorkTypeIsDisabled(WorkTypeDefOf.Handling)) return "CC_Ties_NoHandler".Translate().ToString();
            int need = TrainableUtility.MinimumHandlingSkill(beast), have = handler.skills?.GetSkill(SkillDefOf.Animals)?.Level ?? 0;
            return need > have ? "CC_Ties_HandlerGreen".Translate(handler.LabelShort.Named("PAWN"), need.Named("NEED")).Resolve() : null;
        }

        // ================= A pasture grazed bare =================

        /// <summary>The colony's most overgrazed block now (LandBook's grazing record), at least TiesMath.PastureAskDays days on, and its middle; -1 for none.</summary>
        public static int WornBlock(Map map, out IntVec3 at)
        {
            at = IntVec3.Invalid;
            var b = LandBook.Of(map);
            if (b == null) return -1;
            var g = b.Grazing.Where(x => x.days >= TiesMath.PastureAskDays).OrderByDescending(x => x.days).FirstOrDefault();
            if (g == null) return -1;
            int per = (map.Size.x + LandMath.Block - 1) / LandMath.Block;
            at = new IntVec3(g.block % per * LandMath.Block + LandMath.Block / 2, 0, g.block / per * LandMath.Block + LandMath.Block / 2);
            if (!at.InBounds(map)) at = IntVec3.Invalid;
            return g.block;
        }

        /// <summary>
        /// The worn pasture sown again: its worn cells given back as they were (as the land's own rest does), the land's grass set
        /// on bare good ground in it, and its grazing count begun again. How many cells were mended.
        /// </summary>
        public static int Resow(Map map, int block)
        {
            var b = LandBook.Of(map);
            if (b == null || block < 0) return 0;
            int mended = 0;
            foreach (var w in b.Worn.Where(x => x.block == block).ToList())
            {
                var c = map.cellIndices.IndexToCell(w.cell);
                var t = c.InBounds(map) ? c.GetTerrain(map) : null;
                var was = DefDatabase<TerrainDef>.GetNamedSilentFail(w.was);
                b.Worn.Remove(w);
                if (t == null || was == null || t.defName != LandMath.WornTo(w.was) || c.GetZone(map) != null || c.GetEdifice(map) != null || map.terrainGrid.FoundationAt(c) != null) continue;
                map.terrainGrid.SetTerrain(c, was);
                mended++;
            }
            int per = (map.Size.x + LandMath.Block - 1) / LandMath.Block;
            int x0 = block % per * LandMath.Block, z0 = block / per * LandMath.Block, sown = 0;
            for (int i = 0; i < LandMath.Block && sown < ResowGrass; i++)
                for (int j = 0; j < LandMath.Block && sown < ResowGrass; j++)
                {
                    var c = new IntVec3(x0 + i, 0, z0 + j);
                    if ((i + j) % 2 != 0 || !c.InBounds(map) || c.GetPlant(map) != null || c.GetEdifice(map) != null || c.GetZone(map) != null || c.Roofed(map)) continue;
                    var t = c.GetTerrain(map);
                    if (t == null || !t.natural || t.IsWater || t.fertility < 0.5f || map.snowGrid.GetDepth(c) > 0.2f) continue;
                    var grass = LandPlants.Pick(map, 0);
                    if (grass == null || !grass.CanEverPlantAt(c, map)) continue;
                    if (GenSpawn.Spawn(grass, c, map) is Plant p) p.Growth = 0.15f;
                    sown++;
                }
            var g = b.Grazing.FirstOrDefault(x => x.block == block);
            if (g != null)
            {
                g.days = 0;
                g.told = false;
            }
            return mended + sown;
        }

        public const int ResowGrass = 24;

        // ================= A land that changes =================

        /// <summary>The trends the land's record shows on this map (ClimateMath.Trends), strongest first.</summary>
        public static List<(TrendKind kind, float by)> Trends(Map map)
        {
            var years = WeatherBook.Of(map)?.clim?.years;
            if (years == null || years.Count < 4) return new List<(TrendKind, float)>();
            return ClimateMath.Trends(years.Select(ClimateYear.Unpack).Where(y => y != null).ToList());
        }

        /// <summary>A trend in the record's own words ("The winters are milder than when the colony came, by about 2 °C.").</summary>
        public static string TrendWords(TrendKind t, float by)
        {
            switch (t)
            {
                case TrendKind.WinterMilder:
                case TrendKind.WinterHarsher:
                case TrendKind.SummerHotter:
                case TrendKind.SummerCooler:
                    return ("CC_Clim_Trend_" + t).Translate(by.ToStringTemperatureOffset("F0")).Resolve();
                case TrendKind.GrowLonger:
                case TrendKind.GrowShorter:
                case TrendKind.SnowEarlier:
                case TrendKind.SnowLater:
                    return ("CC_Clim_Trend_" + t).Translate((int)Math.Round(by)).Resolve();
                default:
                    return ("CC_Clim_Trend_" + t).Translate().Resolve();
            }
        }

        /// <summary>The food crops the colony can sow in the open in this field now (the full mod pool: any mod's crop, its research done).</summary>
        public static List<ThingDef> Crops(Zone_Growing z)
        {
            var list = new List<ThingDef>();
            if (z == null) return list;
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                var pp = d.plant;
                if (pp == null || pp.IsTree || !pp.Sowable || YearFour.Crop(d.defName) == null) continue;
                var h = pp.harvestedThingDef;
                if (h == null || !h.IsNutritionGivingIngestible || h.IsDrug || pp.harvestYield <= 0f) continue;
                if (!PlantUtility.CanSowOnGrower(d, z)) continue;
                list.Add(d);
            }
            return list.OrderBy(d => d.defName).ToList();
        }

        /// <summary>The crop a trend asks of a field (TiesMath.CropWant, TiesMath.CropFor), not the one it grows; null for none.</summary>
        public static ThingDef CropFor(TrendKind t, Zone_Growing z)
        {
            var now = z?.GetPlantDefToGrow();
            var crops = Crops(z).Where(d => d != now).ToList();
            int i = TiesMath.CropFor(TiesMath.CropWant(t), crops.Select(d => (d.plant.growDays, d.plant.fertilitySensitivity, d.plant.harvestYield, d.defName.IndexOf("Rice", StringComparison.OrdinalIgnoreCase) >= 0)).ToList());
            return i < 0 ? null : crops[i];
        }
    }
}
