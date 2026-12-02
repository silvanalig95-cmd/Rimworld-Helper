using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 11's eight events on the map (docs/content-round-11-council.md, R11C-E1 to R11C-E8;
    // Defs/IncidentDefs/Rimfolk_Round11_Events.xml). Every event is told from data (HappeningWorker_Setting) with one more thing
    // the colony or its land must show, read from the map: a dead wild animal near the colony, a prisoner with something to
    // trade, ripe wild healing herbs, the wet got into the wooden walls in a warm wet spell, a mild day in winter, fertile eggs
    // lying where they could hatch, the stores full with things lying about, a weapon carried worn thin. The answers are
    // trade-offs the game keeps (a bill at the butcher's, the carcass dragged off, a prisoner let go for a cache, herbs picked or
    // a bed sown, walls mended or redone in stone, work or a hunt on the mild day, eggs kept to hatch or sold, a new store or a
    // clear-out, a new weapon made or a spare taken up). What the event found is shown with Quiet Wonders' effects where it is
    // on, the game's own after. The rules without game types are in R11CMath. Nothing is saved but what the letter keeps.

    /// <summary>What a round 11 event needs on the map besides its <see cref="HappeningSetting"/> (<see cref="R11CMath.Needs"/>), and its hours.</summary>
    public class R11CSetting : DefModExtension
    {
        public string need;
        public int hourFrom = -1, hourTo = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (!need.NullOrEmpty() && !R11CMath.IsNeed(need)) yield return "unknown need " + need;
            if (hourFrom < -1 || hourFrom > 23 || hourTo < -1 || hourTo > 23) yield return "hours out of the day";
        }
    }

    /// <summary>A round 11 event: a <see cref="HappeningWorker_Setting"/> with the state its <see cref="R11CSetting"/> asks for.</summary>
    public class HappeningWorker_R11C : HappeningWorker_Setting
    {
        public R11CSetting R11 => def.GetModExtension<R11CSetting>() ?? NoR11;

        private static readonly R11CSetting NoR11 = new R11CSetting();

        protected override bool CanHappen(Map map, HappeningExtension ext)
        {
            var r = R11;
            if (map == null || !R11CMath.HourIn(GenLocalDate.HourOfDay(map), r.hourFrom, r.hourTo)) return false;
            if (!base.CanHappen(map, ext)) return false;
            return r.need.NullOrEmpty() || R11CEvents.Find(map, r.need, out _);
        }

        protected override bool Cast(HappeningContext ctx, HappeningExtension ext)
        {
            var r = R11;
            R11CFound found = null;
            if (!r.need.NullOrEmpty() && !R11CEvents.Find(ctx.map, r.need, out found)) return false;
            if (!base.Cast(ctx, ext)) return false;
            if (found == null) return true;
            // The one it is about first (the one whose weapon is worn), the other as B.
            if (found.who != null && found.who != ctx.a)
            {
                if (ctx.b == found.who) ctx.b = ctx.a;
                ctx.a = found.who;
            }
            if (found.thing != null) ctx.thing = found.thing;
            if (!found.tale.NullOrEmpty()) ctx.tale = found.tale;
            if (!found.beast.NullOrEmpty()) ctx.beast = found.beast;
            if (found.place != null) ctx.place = found.place;
            if (found.other != null) ctx.stranger = found.other;
            if (found.faction != null) ctx.faction = found.faction;
            if (found.spot.IsValid) ctx.spot = found.spot;
            if (!found.note.NullOrEmpty()) ctx.note = found.note;
            if (found.count > 0) ctx.count = found.count;
            return true;
        }

        protected override bool Begin(HappeningContext ctx, HappeningExtension ext)
        {
            if (!base.Begin(ctx, ext)) return false;
            R11CEvents.Begin(ctx, R11.need);
            return true;
        }

        /// <summary>The land as the lines read it (Lands.Of), the hour ([dawn], [evening], [night]) and what the event found ([rotting], [hot]...).</summary>
        protected override void AddTags(HappeningContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (ctx?.map == null) return;
            foreach (var l in Lands.Of(ctx.map)) tags.Add(l);
            int h = GenLocalDate.HourOfDay(ctx.map);
            if (h >= 4 && h <= 8) tags.Add("dawn");
            else if (h >= 15 && h <= 20) tags.Add("evening");
            else if (h >= 21 || h <= 3) tags.Add("night");
            if (!ctx.note.NullOrEmpty())
                foreach (var n in ctx.note.Split(','))
                    tags.Add(n);
        }
    }

    /// <summary>What a round 11 event found on the map for its letter.</summary>
    public sealed class R11CFound
    {
        public ThingDef thing;
        public string tale, beast, note;
        public Thing place;
        public Pawn other, who;
        public Faction faction;
        public IntVec3 spot = IntVec3.Invalid;
        public int count;
    }

    /// <summary>The round's readings of the map.</summary>
    public static class R11CEvents
    {
        public static IntVec3 Middle(Map map) => TemplatePlanner.ColonyCenter(map);

        /// <summary>The state an event needs is on the map now, and what it found.</summary>
        public static bool Find(Map map, string need, out R11CFound found)
        {
            found = null;
            if (map == null) return false;
            try
            {
                switch (need)
                {
                    case R11CMath.Carcass: return CarcassNow(map, out found);
                    case R11CMath.Bargain: return BargainNow(map, out found);
                    case R11CMath.Healroot: return HerbsNow(map, out found);
                    case R11CMath.Rot: return RotNow(map, out found);
                    case R11CMath.MildDay: return MildNow(map, out found);
                    case R11CMath.Hens: return HensNow(map, out found);
                    case R11CMath.Full: return FullNow(map, out found);
                    case R11CMath.Worn: return WornNow(map, out found);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event's state " + need, e);
            }
            return false;
        }

        // ---------------- E1: the carcass ----------------

        /// <summary>
        /// A dead wild animal near the colony's middle, out on its ground (not in storage, seen), big enough; the freshest, nearest
        /// first. Only a beast of the kinds the wild follows (no insect, dryad or thing of the dark), never a Pokémon nor one a
        /// faith of the colony's holds sacred, as the hunt's own kill is chosen (review of round 11).
        /// </summary>
        public static Corpse Carcass(Map map)
        {
            if (map == null) return null;
            var mid = Middle(map);
            return map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>()
                .Where(c => c.Spawned && c.InnerPawn != null && !c.Position.Fogged(map) && !c.IsInAnyStorage() && c.InnerPawn.RaceProps.Animal
                            && WildLife.KindOk(c.InnerPawn.kindDef) && !PokeWorldLink.IsPokemon(c.InnerPawn) && !SacredAnimals.HeldSacred(c.InnerPawn)
                            && R11CMath.CarcassNear(c.InnerPawn.Faction == null, c.InnerPawn.BodySize, c.GetRotStage() == RotStage.Fresh, c.GetRotStage() == RotStage.Dessicated,
                                c.Position.DistanceTo(mid))
                            && map.designationManager.DesignationOn(c) == null)
                .OrderBy(c => c.GetRotStage() == RotStage.Fresh ? 0 : 1).ThenBy(c => c.Position.DistanceToSquared(mid)).FirstOrDefault();
        }

        private static bool CarcassNow(Map map, out R11CFound found)
        {
            found = null;
            var c = Carcass(map);
            if (c == null) return false;
            var kind = c.InnerPawn.kindDef;
            found = new R11CFound { place = c, thing = c.def, beast = kind.label, tale = WildLife.Many(kind), note = c.GetRotStage() == RotStage.Fresh ? "fresh" : "rotting" };
            return true;
        }

        // ---------------- E2: the prisoner's bargain ----------------

        /// <summary>A prisoner of a people at war with the colony, awake and not about to join, the longest held first.</summary>
        public static Pawn BargainPrisoner(Map map) =>
            map?.mapPawns.PrisonersOfColonySpawned.Where(p => p.RaceProps.Humanlike && !p.Dead && !p.Downed && p.Faction != null && p.guest != null
                                                              && R11CMath.BargainNow(p.Faction.HostileTo(Faction.OfPlayer), p.Awake(), p.guest.Recruitable && p.guest.resistance <= 2f))
                .OrderBy(p => p.thingIDNumber).FirstOrDefault();

        /// <summary>The place a band would hide what it took: open ground out on the land the colony's people can reach, toward the edge.</summary>
        public static IntVec3 CachePlace(Map map, int seed)
        {
            var mid = Middle(map);
            var cells = GenRadial.RadialCellsAround(mid, Mathf.Min(R11CMath.CacheFar, GenRadial.MaxRadialPatternRadius - 1f), true).Where(c => c.InBounds(map) && !c.InHorDistOf(mid, R11CMath.CacheNear) && !c.Fogged(map)
                                                                                              && !c.Roofed(map) && c.Standable(map) && !map.areaManager.Home[c]
                                                                                              && c.GetTerrain(map)?.IsWater != true && c.GetFirstItem(map) == null)
                .ToList();
            if (cells.Count == 0) return IntVec3.Invalid;
            var rand = new System.Random(seed);
            for (int i = 0; i < 12; i++)
            {
                var c = cells[rand.Next(cells.Count)];
                if (map.mapPawns.FreeColonistsSpawned.Any(p => p.CanReach(c, PathEndMode.OnCell, Danger.Some))) return c;
            }
            return IntVec3.Invalid;
        }

        private static bool BargainNow(Map map, out R11CFound found)
        {
            found = null;
            var x = BargainPrisoner(map);
            if (x == null) return false;
            var at = CachePlace(map, x.thingIDNumber + GenLocalDate.DayOfYear(map));
            if (!at.IsValid) return false;
            found = new R11CFound { other = x, faction = x.Faction, spot = at };
            return true;
        }

        // ---------------- E3: wild healroot ----------------

        /// <summary>Wild plants near the colony whose harvest is medicine (the game's wild healroot, any mod's), ripe and unmarked, the nearest first.</summary>
        public static List<Plant> WildHerbs(Map map, int max)
        {
            if (map == null) return new List<Plant>();
            var mid = Middle(map);
            var dm = map.designationManager;
            return map.listerThings.ThingsInGroup(ThingRequestGroup.HarvestablePlant).OfType<Plant>()
                .Where(p => p.Spawned && !p.sown && p.HarvestableNow && p.def.plant?.harvestedThingDef?.IsMedicine == true && !p.Position.Fogged(map)
                            && p.Position.InHorDistOf(mid, R11CMath.HerbReach) && dm.DesignationOn(p) == null && map.zoneManager.ZoneAt(p.Position) == null)
                .OrderBy(p => p.Position.DistanceToSquared(mid)).Take(Math.Max(0, max)).ToList();
        }

        private static bool HerbsNow(Map map, out R11CFound found)
        {
            found = null;
            var herbs = WildHerbs(map, R11CMath.HerbMax);
            if (!R11CMath.WildHerbs(herbs.Count)) return false;
            found = new R11CFound { place = herbs[0], thing = herbs[0].def, beast = herbs[0].def.label, count = herbs.Count };
            return true;
        }

        /// <summary>The healing herb the colony can sow at home: the game's healroot, else any sowable plant whose harvest is medicine; null with none it has the learning for.</summary>
        public static ThingDef HerbToSow(Pawn sower)
        {
            bool Can(ThingDef d) => d?.plant != null && d.plant.Sowable && d.plant.harvestedThingDef?.IsMedicine == true && !d.plant.IsTree
                                    && (d.plant.sowResearchPrerequisites == null || d.plant.sowResearchPrerequisites.All(r => r.IsFinished))
                                    && (sower == null || VarietyThree.Level(sower, SkillDefOf.Plants) >= d.plant.sowMinSkill);
            var healroot = DefDatabase<ThingDef>.GetNamedSilentFail("Plant_Healroot");
            if (Can(healroot)) return healroot;
            return DefDatabase<ThingDef>.AllDefsListForReading.Where(Can).OrderBy(d => d.plant.sowMinSkill).FirstOrDefault();
        }

        // ---------------- E4: rot in the timbers ----------------

        private static bool Wooden(Thing t) => t?.Stuff?.stuffProps?.categories != null && t.Stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Woody);

        /// <summary>A wooden wall or door of the colony's with a side to the weather (an open cell under the sky beside it).</summary>
        public static bool Weathered(Building b, Map map) =>
            b != null && b.Spawned && b.Faction == Faction.OfPlayer && Wooden(b) && (b.def == ThingDefOf.Wall || b is Building_Door) && b.def.useHitPoints
            && GenAdj.CellsAdjacentCardinal(b).Any(c => c.InBounds(map) && !c.Roofed(map) && c.GetEdifice(map) == null);

        /// <summary>The colony's sound wooden walls and doors open to the weather (seven tenths of their strength or more), the nearest the middle first.</summary>
        public static List<Building> Sound(Map map) =>
            map == null ? new List<Building>() : map.listerBuildings.allBuildingsColonist.Where(b => Weathered(b, map) && b.HitPoints >= b.MaxHitPoints * 0.7f)
                .OrderBy(b => b.Position.DistanceToSquared(Middle(map))).ToList();

        /// <summary>The colony's wooden walls and doors open to the weather the wet got into (under nine tenths of their strength), the worst first.</summary>
        public static List<Thing> Rotten(Map map) =>
            map == null ? new List<Thing>() : map.listerBuildings.allBuildingsColonist.Where(b => Weathered(b, map) && b.HitPoints < b.MaxHitPoints * 0.9f)
                .OrderBy(b => (float)b.HitPoints / Math.Max(1, b.MaxHitPoints)).Cast<Thing>().ToList();

        private static bool RotNow(Map map, out R11CFound found)
        {
            found = null;
            var wood = Sound(map);
            if (!R11CMath.TimberRot(R11CCouncil.WetDays(map, R11CMath.RotOfDays), map.mapTemperature.OutdoorTemp, wood.Count)) return false;
            found = new R11CFound { place = wood[0], count = Math.Min(R11CMath.RotMax, wood.Count) };
            return true;
        }

        // ---------------- E5: a mild day in winter ----------------

        /// <summary>Days of the last five with a frosty night (colder than R11CMath.FrostBelow), by the colony's weather record.</summary>
        public static int FrostDays(Map map)
        {
            var days = WeatherBook.Of(map)?.Days;
            return days == null ? 0 : days.Skip(Math.Max(0, days.Count - 5)).Count(d => d.Counted && d.min < R11CMath.FrostBelow);
        }

        /// <summary>Work out of doors a mild day is good for: building waiting, something damaged, or a woodpile short of the winter.</summary>
        public static bool OutdoorWork(Map map) =>
            map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(t => t.Faction == Faction.OfPlayer)
            || map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).Any(t => t.Faction == Faction.OfPlayer)
            || map.listerBuildings.allBuildingsColonist.Any(b => b.def.useHitPoints && b.HitPoints < b.MaxHitPoints * 0.8f)
            || map.resourceCounter.GetCount(ThingDefOf.WoodLog) < 400;

        private static bool MildNow(Map map, out R11CFound found)
        {
            found = null;
            var s = GenLocalDate.Season(map);
            if (!R11CMath.MildWinterDay(s == Season.Winter, map.mapTemperature.OutdoorTemp, FrostDays(map), GenLocalDate.HourOfDay(map)) || !OutdoorWork(map)) return false;
            found = new R11CFound { count = Mathf.RoundToInt(map.mapTemperature.OutdoorTemp), spot = Middle(map) };
            return true;
        }

        // ---------------- E6: the hens are sitting ----------------

        /// <summary>The eggs of one kind that could hatch where they lie (fertile, not spoiled by the cold or heat, unforbidden), the most of one kind.</summary>
        public static List<Thing> WarmEggs(Map map)
        {
            if (map == null) return new List<Thing>();
            var groups = map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree).Where(t => t.Spawned && t.TryGetComp<CompHatcher>() != null && !t.IsForbidden(Faction.OfPlayer) && !t.Position.Fogged(map)
                                                              && (t.TryGetComp<CompTemperatureRuinable>() is var r && (r == null || !r.Ruined && Safe(t, r))))
                .GroupBy(t => t.def).OrderByDescending(g => g.Sum(t => t.stackCount));
            return groups.FirstOrDefault()?.ToList() ?? new List<Thing>();
        }

        private static bool Safe(Thing t, CompTemperatureRuinable r)
        {
            var p = r.props as CompProperties_TemperatureRuinable;
            if (p == null) return true;
            float temp = t.AmbientTemperature;
            return temp >= p.minSafeTemperature && temp <= p.maxSafeTemperature;
        }

        private static bool HensNow(Map map, out R11CFound found)
        {
            found = null;
            var eggs = WarmEggs(map);
            int n = eggs.Sum(t => t.stackCount);
            if (!R11CMath.HensSitting(n)) return false;
            var hatch = eggs[0].TryGetComp<CompHatcher>()?.Props?.hatcherPawn;
            found = new R11CFound { thing = eggs[0].def, place = eggs[0], count = Math.Min(R11CMath.EggsMax, n), beast = hatch?.label ?? eggs[0].def.label, tale = hatch != null ? WildLife.Many(hatch) : "" };
            return true;
        }

        // ---------------- E7: the stores are full ----------------

        /// <summary>A stockpile for the colony's goods (not a dumping ground for bodies and chunks): it takes wood, silver or food.</summary>
        public static bool Store(Zone_Stockpile z) =>
            z?.settings?.filter != null && (z.settings.filter.Allows(ThingDefOf.WoodLog) || z.settings.filter.Allows(ThingDefOf.Silver) || z.settings.filter.Allows(ThingDefOf.MealSimple));

        /// <summary>How full the colony's stores are (their cells with something in them), and the stacks lying about the home outside any storage.</summary>
        public static float Filled(Map map, out int lying)
        {
            lying = 0;
            if (map == null) return 0f;
            int cells = 0, used = 0;
            foreach (var z in map.zoneManager.AllZones.OfType<Zone_Stockpile>().Where(Store))
                foreach (var c in z.Cells)
                {
                    cells++;
                    if (c.GetFirstItem(map) != null) used++;
                }
            foreach (var t in map.listerHaulables.ThingsPotentiallyNeedingHauling())
                if (t.Spawned && !t.IsForbidden(Faction.OfPlayer) && !t.IsInAnyStorage() && map.areaManager.Home[t.Position] && !(t is Corpse) && t.def.EverHaulable)
                    lying++;
            return cells == 0 ? 1f : (float)used / cells;
        }

        private static bool FullNow(Map map, out R11CFound found)
        {
            found = null;
            float filled = Filled(map, out int lying);
            if (!R11CMath.StoresFull(filled, lying)) return false;
            found = new R11CFound { count = lying };
            return true;
        }

        /// <summary>Open cells for a new store, in one piece: a roofed room's free floor that is neither a bedroom nor a sickroom, else the open ground beside the biggest stockpile.</summary>
        public static List<IntVec3> NewStoreCells(Map map, int max)
        {
            var list = new List<IntVec3>();
            if (map == null) return list;
            bool Free(IntVec3 c) => c.InBounds(map) && !c.Fogged(map) && c.Standable(map) && map.zoneManager.ZoneAt(c) == null && c.GetEdifice(map) == null
                                    && c.GetFirstItem(map) == null && map.areaManager.Home[c] && c.GetTerrain(map)?.IsWater != true
                                    && map.blueprintGrid.InnerArray[map.cellIndices.CellToIndex(c)] == null;
            var store = map.zoneManager.AllZones.OfType<Zone_Stockpile>().Where(Store).OrderByDescending(z => z.Cells.Count).FirstOrDefault();
            var from = store != null && store.Cells.Count > 0 ? store.Cells[0] : Middle(map);
            // In one piece, in one room (the review of the open ends: the nearest free cells could lie in two rooms or apart among
            // what lies on the floor, and the game drops the part of a stockpile cut off from the rest once anything is built on
            // it): the nearest free cell of a fitting room, and the free cells side by side with it in that room.
            int tries = 0;
            var tried = new HashSet<IntVec3>();
            foreach (var c in GenRadial.RadialCellsAround(from, 20f, true))
            {
                if (tried.Contains(c) || !Free(c) || !c.Roofed(map)) continue;
                var room = c.GetRoom(map);
                // A storeroom, a workshop or a room of no other use: never a prison, a barn, a containment room, a dining hall or a
                // temple (review of round 11: any room but a bedroom or a sickroom was taken, a prison's barracks among them).
                if (room == null || room.PsychologicallyOutdoors || room.IsPrisonCell || !RR11Math.StoreRoom(room.Role?.defName)) continue;
                var patch = R13LEvents.Patch(map, c, max, x => Free(x) && x.Roofed(map) && x.GetRoom(map) == room, 20f);
                if (patch.Count >= max / 2) return patch;
                tried.UnionWith(patch);
                if (++tries >= 8) break;
            }
            if (store == null) return list;
            // Else beside the old store, in one piece along its side.
            var inStore = new HashSet<IntVec3>(store.Cells);
            tries = 0;
            foreach (var c in GenRadial.RadialCellsAround(from, 12f, true))
            {
                if (inStore.Contains(c) || !Free(c) || !GenAdj.CardinalDirections.Any(d => inStore.Contains(c + d))) continue;
                var patch = R13LEvents.Patch(map, c, max, x => !inStore.Contains(x) && Free(x), 8f);
                if (patch.Count > list.Count) list = patch;
                if (list.Count >= max || ++tries >= 8) break;
            }
            return list;
        }

        /// <summary>A work table that burns apparel (the game's crematorium or a fire with the recipe), and the recipe.</summary>
        public static Building_WorkTable Burner(Map map, out RecipeDef recipe)
        {
            recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("BurnApparel");
            var r = recipe;
            if (map == null || r == null) return null;
            return map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().FirstOrDefault(b => b.Spawned && b.def.AllRecipes != null && b.def.AllRecipes.Contains(r)
                                                                                                             && b.CurrentlyUsableForBills());
        }

        /// <summary>Tattered clothes in the colony's stores (under half their strength, read as the clear-out's bill reads it).</summary>
        public static int Tattered(Map map) =>
            map == null ? 0 : map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel).Count(t => t.Spawned && t.IsInAnyStorage() && t.def.useHitPoints
                                                                                                   && RR11Math.Tattered(t.HitPoints, t.MaxHitPoints, R11CMath.TatteredBelow));

        // ---------------- E8: the blade worn thin ----------------

        /// <summary>One of the colony's grown people carrying a worn weapon (never one bound to them), the most worn first.</summary>
        public static Pawn WornCarrier(Map map) =>
            map?.mapPawns.FreeColonistsSpawned.Where(p => !p.DevelopmentalStage.Juvenile() && p.equipment?.Primary is ThingWithComps w && w.def.useHitPoints
                                                          && w.TryGetComp<CompBladelinkWeapon>() == null && R11CMath.WornWeapon((float)w.HitPoints / Math.Max(1, w.MaxHitPoints)))
                .OrderBy(p => (float)p.equipment.Primary.HitPoints / Math.Max(1, p.equipment.Primary.MaxHitPoints)).FirstOrDefault();

        private static bool WornNow(Map map, out R11CFound found)
        {
            found = null;
            var p = WornCarrier(map);
            if (p == null) return false;
            var w = p.equipment.Primary;
            found = new R11CFound { who = p, thing = w.def, place = w, beast = w.def.label, note = w.def.IsMeleeWeapon ? "melee" : "ranged" };
            return true;
        }

        /// <summary>A bench of the colony's that makes this weapon now, and its recipe.</summary>
        public static Building_WorkTable MakerOf(Map map, ThingDef weapon, out RecipeDef recipe)
        {
            recipe = null;
            if (map == null || weapon == null) return null;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>())
            {
                if (!b.Spawned || b.def.AllRecipes == null || !b.CurrentlyUsableForBills()) continue;
                var r = b.def.AllRecipes.FirstOrDefault(x => x.ProducedThingDef == weapon && x.AvailableNow);
                if (r == null) continue;
                recipe = r;
                return b;
            }
            return null;
        }

        /// <summary>
        /// The best spare of the same kind (melee or ranged) in the colony's stores, sound enough, nobody's own, and one
        /// <paramref name="who"/> may take up as the game allows (a people's, a role's or a body's own arms: review of round 11).
        /// </summary>
        public static Thing Spare(Map map, Thing worn, Pawn who = null)
        {
            if (map == null || worn == null) return null;
            bool melee = worn.def.IsMeleeWeapon;
            return R11CCouncil.SpareArms(map, 99).Where(t => t.def.IsMeleeWeapon == melee && t.def.IsRangedWeapon == worn.def.IsRangedWeapon && t.def.useHitPoints
                                                             && t.HitPoints >= t.MaxHitPoints * R11CMath.SpareSoundFrom && (who == null || EquipmentUtility.CanEquip(t, who)))
                .OrderByDescending(t => t.MarketValue).FirstOrDefault();
        }

        // ---------------- As the letter comes ----------------

        /// <summary>
        /// What the event found, shown where it is (Quiet Wonders' effects where it is on, the game's own after): birds over the
        /// carcass, pollen over the herbs, drips and crumbs where the wet got into the walls (and the rot itself: each loses a
        /// share of its strength), meltwater dripping on the mild day.
        /// </summary>
        public static void Begin(HappeningContext ctx, string need)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                switch (need)
                {
                    case R11CMath.Carcass:
                        if (ctx.place != null && ctx.place.Spawned && QuietWondersFx.ScatterAny(map, new[] { "QW_BirdGrey", "QW_BirdBrown" }, ctx.place.DrawPos, 3, 2.5f) == 0)
                            FleckMaker.ThrowDustPuff(ctx.place.Position, map, 0.6f);
                        break;
                    case R11CMath.Healroot:
                        foreach (var p in WildHerbs(map, 4))
                            if (QuietWondersFx.Scatter(map, "QW_Pollen", p.TrueCenter(), 2, 0.6f) == 0) FleckMaker.ThrowDustPuff(p.TrueCenter(), map, 0.5f);
                        break;
                    case R11CMath.Rot:
                        Rot(ctx);
                        break;
                    case R11CMath.MildDay:
                        var at = Middle(map);
                        if (QuietWondersFx.Scatter(map, "QW_Drip", at.ToVector3Shifted(), 4, 4f) == 0) FleckMaker.ThrowAirPuffUp(at.ToVector3Shifted(), map);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event begun " + need, e);
            }
        }

        /// <summary>The wet gets into the colony's wooden walls and doors open to the weather: each of a few loses a share of its strength, never below half.</summary>
        private static void Rot(HappeningContext ctx)
        {
            var map = ctx.map;
            int n = 0;
            foreach (var b in Sound(map).Take(R11CMath.RotMax))
            {
                int loss = R11CMath.RotLoss(b.HitPoints, b.MaxHitPoints, Rand.Range(R11CMath.RotLossMin, R11CMath.RotLossMax));
                if (loss <= 0) continue;
                b.HitPoints -= loss;
                map.mapDrawer.MapMeshDirty(b.Position, MapMeshFlagDefOf.Buildings);
                // Told to the game's list of what wants mending, as damage is: else neither the repair party nor the game's own
                // builders ever saw the rot (review of round 11).
                map.listerBuildingsRepairable.Notify_BuildingTookDamage(b);
                n++;
                if (QuietWondersFx.ScatterAny(map, new[] { "QW_WallCrumbs", "QW_Drip" }, b.TrueCenter(), 2, 0.5f) == 0) FleckMaker.ThrowDustPuff(b.TrueCenter(), map, 0.5f);
            }
            if (n > 0) ctx.count = n;
        }
    }

    // ===================== The round's effects (events) =====================

    /// <summary>The carcass the event found butchered: a bill at the colony's butcher's for that kind of body, first in line, and the body left for the butcher to fetch.</summary>
    public class DilemmaEffect_R11CButcher : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Corpse Body(DilemmaContext ctx) => (ctx as HappeningContext)?.place is Corpse c && c.Spawned && !c.Destroyed ? c : null;

        private static Building_WorkTable Butcher(Map map) =>
            map?.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().FirstOrDefault(b => b.Spawned && R11CCouncil.Butchers(b) && b.CurrentlyUsableForBills());

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            var c = Body(ctx);
            if (c == null) return "CC_R11C_CarcassGone".Translate().Resolve();
            if (c.GetRotStage() != RotStage.Fresh) return "CC_R11C_CarcassRotting".Translate().Resolve();
            return Butcher(ctx.map) == null ? "CC_R11C_NoButcher".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = Body(ctx);
            var b = Butcher(ctx?.map);
            if (c == null || b == null) return;
            sheet.Play("CC_R11C_Impact_Butcher".Translate(c.InnerPawn.LabelShort.Named("BEAST"), b.LabelNoCount.Named("TABLE")).Resolve(), "CC_R11C_Impact_ButcherBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = Body(ctx);
            var b = Butcher(ctx?.map);
            var recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("ButcherCorpseFlesh");
            if (c == null || b == null || recipe == null) return;
            try
            {
                c.SetForbidden(false, false);
                if (!(recipe.MakeNewBill() is Bill_Production bill)) return;
                // Every kind out but this body's; the recipe's own fresh and rotten settings stay as they were.
                bill.ingredientFilter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading);
                bill.ingredientFilter.SetAllow(c.def, true);
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = 1;
                VarietyThree.First(b, bill);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R11C_ButcherBill".Translate(c.InnerPawn.LabelShort.Named("BEAST"), b.LabelNoCount.Named("TABLE")).Resolve(),
                    new LookTargets(c), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the carcass butchered", e);
            }
        }
    }

    /// <summary>
    /// The carcass dragged out past the colony's ground by A (else B), the game's own carrying, to a cell R11CMath.DragOut further
    /// from the colony's middle, so what comes to eat it eats it out there. Nobody drafted, in a break, down or on the player's
    /// order is sent.
    /// </summary>
    public class DilemmaEffect_R11CDragOut : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Corpse Body(DilemmaContext ctx) => (ctx as HappeningContext)?.place is Corpse c && c.Spawned && !c.Destroyed ? c : null;

        private static Pawn Carrier(DilemmaContext ctx) =>
            new[] { ctx.a, ctx.b }.FirstOrDefault(p => p != null && p.Spawned && p.Map == ctx.map && !OwnHappenings.Held(p) && p.Awake()
                                                       && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && !p.WorkTagIsDisabled(WorkTags.ManualDumb));

        /// <summary>Where it is dragged: open ground out from the colony's middle past the body, reachable.</summary>
        public static IntVec3 Away(Map map, IntVec3 from)
        {
            var mid = R11CEvents.Middle(map);
            var dir = (from - mid).ToVector3();
            if (dir.sqrMagnitude < 1f) dir = new Vector3(1f, 0f, 0f);
            dir.Normalize();
            var target = (from.ToVector3() + dir * R11CMath.DragOut).ToIntVec3().ClampInsideMap(map);
            return CellFinder.TryFindRandomCellNear(target, map, 6, c => c.Standable(map) && !c.Roofed(map) && !map.areaManager.Home[c] && c.GetFirstItem(map) == null
                                                                         && map.zoneManager.ZoneAt(c) == null, out var cell)
                ? cell
                : IntVec3.Invalid;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (Body(ctx) == null) return "CC_R11C_CarcassGone".Translate().Resolve();
            return Carrier(ctx) == null ? "CC_R11C_NobodyFree".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = Body(ctx);
            var p = ctx?.map == null ? null : Carrier(ctx);
            if (c == null || p == null) return;
            sheet.Play("CC_R11C_Impact_Drag".Translate(p.LabelShort.Named("PAWN"), c.InnerPawn.LabelShort.Named("BEAST")).Resolve(), "CC_R11C_Impact_DragBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = Body(ctx);
            var p = ctx?.map == null ? null : Carrier(ctx);
            if (c == null || p == null) return;
            try
            {
                var to = Away(ctx.map, c.Position);
                if (!to.IsValid || !p.CanReserveAndReach(c, PathEndMode.ClosestTouch, Danger.Some)) return;
                // Forbidden, so the colony's haulers leave it out there for the scavengers (unforbidden, a store that takes
                // bodies had it carried straight back in). The game's haul goes on with a thing forbidden when it began.
                c.SetForbidden(true, false);
                var job = JobMaker.MakeJob(JobDefOf.HaulToCell, c, to);
                job.count = 1;
                job.haulMode = HaulMode.ToCellNonStorage;
                if (OwnHappenings.Job(p, job))
                    Tell.Message(NewsKind.Colony, Importance.Flavor, ctx.map, "CC_R11C_Dragging".Translate(p.Named("PAWN"), c.InnerPawn.LabelShort.Named("BEAST")).Resolve(), new LookTargets(p),
                        MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the carcass dragged out", e);
            }
        }
    }

    /// <summary>The event's prisoner let go (the game's own release: they walk off the land home).</summary>
    public class DilemmaEffect_R11CRelease : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Pawn Prisoner(DilemmaContext ctx) => ctx?.stranger is Pawn x && x.Spawned && !x.Dead && x.IsPrisonerOfColony ? x : null;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Prisoner(ctx) == null ? "CC_R11C_PrisonerGone".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = Prisoner(ctx);
            if (x != null) sheet.Add(ImpactKind.People, -1, "CC_R11C_Impact_Release".Translate(x.LabelShort.Named("X")).Resolve(), "CC_R11C_Impact_ReleaseBrief".Translate().Resolve(), "release");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = Prisoner(ctx);
            if (x == null) return;
            try
            {
                GenGuest.PrisonerRelease(x);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the prisoner let go", e);
            }
        }
    }

    /// <summary>
    /// The place the prisoner named looked over: A and B walk out to it (the game's own walking; nobody held), and with
    /// <see cref="found"/>, what their band hid is there for them, worth R11CMath.CacheMin to CacheMax silver times
    /// <see cref="share"/>, the colony's haulers' to bring in. Without, there is nothing there.
    /// </summary>
    public class DilemmaEffect_R11CCache : DilemmaEffect
    {
        public bool found = true;
        public float share = 1f;

        public override bool ChanceEach => false;

        private static IntVec3 Spot(DilemmaContext ctx) => (ctx as HappeningContext)?.spot ?? IntVec3.Invalid;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var at = Spot(ctx);
            if (ctx?.map == null || !at.IsValid) return;
            sheet.Play("CC_R11C_Impact_Search".Translate((ctx.a?.LabelShort ?? "").Named("A"), (ctx.b?.LabelShort ?? "").Named("B"), ((int)at.DistanceTo(R11CEvents.Middle(ctx.map))).Named("FAR")).Resolve(),
                "CC_R11C_Impact_SearchBrief".Translate().Resolve());
            if (found) sheet.Goods(1, "CC_R11C_TheirCache".Translate().Resolve(), Mathf.RoundToInt((R11CMath.CacheMin + R11CMath.CacheMax) / 2f * share), "cache");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var at = Spot(ctx);
            if (map == null || !at.IsValid) return;
            try
            {
                foreach (var p in new[] { ctx.a, ctx.b })
                {
                    if (p == null || !p.Spawned || p.Map != map || OwnHappenings.Held(p)) continue;
                    var near = CellFinder.RandomClosewalkCellNear(at, map, 2);
                    OwnHappenings.GoTo(p, near.IsValid ? near : at, GenDate.TicksPerHour * 4);
                }
                if (!found) return;
                var things = Loot.Make(Rand.Range(R11CMath.CacheMin, R11CMath.CacheMax) * Mathf.Clamp01(share));
                foreach (var t in things)
                {
                    if (!GenPlace.TryPlaceThing(t, at, map, ThingPlaceMode.Near)) t.Destroy();
                    else t.SetForbidden(false, false);
                }
                if (QuietWondersFx.Scatter(map, "QW_Dust", at.ToVector3Shifted(), 4, 1.2f) == 0) FleckMaker.ThrowDustPuffThick(at.ToVector3Shifted(), map, 1.2f, Color.white);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_CacheFound".Translate(Loot.Describe(things).Named("WHAT")).Resolve(), new LookTargets(new TargetInfo(at, map)),
                    MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the cache looked for", e);
            }
        }
    }

    /// <summary>The ripe wild healing herbs near the colony marked for the game's own harvest: <see cref="share"/> of them (the rest left to seed), at most R11CMath.HerbMax.</summary>
    public class DilemmaEffect_R11CMarkHerbs : DilemmaEffect
    {
        public float share = 1f;

        public override bool ChanceEach => false;

        private List<Plant> Herbs(Map map)
        {
            var all = R11CEvents.WildHerbs(map, R11CMath.HerbMax);
            int n = share >= 1f ? all.Count : Math.Max(1, Mathf.FloorToInt(all.Count * share));
            return all.Take(n).ToList();
        }

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Herbs(ctx.map).Count == 0 ? "CC_R11C_HerbsGone".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var herbs = ctx?.map == null ? new List<Plant>() : Herbs(ctx.map);
            if (herbs.Count == 0) return;
            sheet.Play("CC_R11C_Impact_Herbs".Translate(herbs.Count.Named("N"), herbs[0].def.label.Named("HERB")).Resolve(), "CC_R11C_Impact_HerbsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var herbs = Herbs(map);
                foreach (var p in herbs) FieldBlight.Mark(map, p, DesignationDefOf.HarvestPlant);
                if (herbs.Count > 0)
                    Tell.Message(NewsKind.Land, Importance.Notable, map, "CC_R11C_HerbsMarked".Translate(herbs.Count.Named("N"), herbs[0].def.label.Named("HERB")).Resolve(),
                        new LookTargets(herbs.Cast<Thing>()), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the herbs marked", e);
            }
        }
    }

    /// <summary>
    /// A bed of the colony's own healing herb (the game's healroot, else any mod's it can sow) planted in a small patch by the
    /// fields by B (else A) with their own hands, a cell after another (OnMapTimed's planting), and the patch made a field for
    /// it. Can't be chosen without a herb they know how to sow.
    /// </summary>
    public class DilemmaEffect_R11CHerbBed : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Pawn Sower(DilemmaContext ctx) =>
            new[] { ctx.b, ctx.a }.FirstOrDefault(p => p != null && p.Spawned && p.Map == ctx.map && !OwnHappenings.Held(p) && R11CEvents.HerbToSow(p) != null
                                                       && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing));

        private static List<IntVec3> Bed(Map map, ThingDef herb)
        {
            var list = new List<IntVec3>();
            if (map == null || herb == null) return list;
            var from = R11CCouncil.FieldsMiddle(map);
            foreach (var c in GenRadial.RadialCellsAround(from, 20f, true))
            {
                var block = new[] { c, c + IntVec3.East, c + IntVec3.North, c + IntVec3.NorthEast };
                if (block.All(b => R11CCouncil.OpenGround(map, b) && DilemmaEffect_Plant.Ground(herb, b, map))) return block.ToList();
            }
            return list;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            var p = Sower(ctx);
            if (p == null) return "CC_R11C_NoHerbToSow".Translate().Resolve();
            return Bed(ctx.map, R11CEvents.HerbToSow(p)).Count == 0 ? "CC_R11C_NoBedGround".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var p = ctx?.map == null ? null : Sower(ctx);
            var herb = R11CEvents.HerbToSow(p);
            if (p == null || herb == null || Bed(ctx.map, herb).Count == 0) return;
            sheet.Play("CC_R11C_Impact_HerbBed".Translate(p.LabelShort.Named("PAWN"), herb.label.Named("HERB")).Resolve(), "CC_R11C_Impact_HerbBedBrief".Translate(herb.label.Named("HERB")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var p = map == null ? null : Sower(ctx);
            var herb = R11CEvents.HerbToSow(p);
            if (p == null || herb == null) return;
            try
            {
                var cells = Bed(map, herb);
                if (cells.Count == 0) return;
                var zone = new Zone_Growing(map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.SetPlantDefToGrow(herb);
                if (PlayOuts.On && OnMapTimed.Instance != null)
                {
                    OnMapTimed.Instance.AddPlanting(map, herb, cells, cells.Select(_ => p).ToList(), false);
                    return;
                }
                foreach (var c in cells) DilemmaEffect_Plant.Sapling(herb, c, map, false);
                p.skills?.Learn(SkillDefOf.Plants, 150f, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the herb bed", e);
            }
        }
    }

    /// <summary>The fertile eggs the event found kept out of the kitchen where they lie (forbidden, so the cooks leave them), to hatch by the game's own clock; at most R11CMath.EggsMax.</summary>
    public class DilemmaEffect_R11CKeepEggs : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && R11CEvents.WarmEggs(ctx.map).Count == 0 ? "CC_R11C_EggsGone".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var eggs = ctx?.map == null ? new List<Thing>() : R11CEvents.WarmEggs(ctx.map);
            int n = Math.Min(R11CMath.EggsMax, eggs.Sum(t => t.stackCount));
            if (n == 0) return;
            var hatch = eggs[0].TryGetComp<CompHatcher>()?.Props;
            sheet.Play("CC_R11C_Impact_KeepEggs".Translate(n.Named("N"), (hatch?.hatcherPawn?.label ?? eggs[0].def.label).Named("BIRD"),
                    Mathf.CeilToInt(hatch?.hatcherDaystoHatch ?? 0f).Named("DAYS")).Resolve(), "CC_R11C_Impact_KeepEggsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                int left = R11CMath.EggsMax;
                var kept = new List<Thing>();
                foreach (var t in R11CEvents.WarmEggs(map))
                {
                    if (left <= 0) break;
                    var e = t.stackCount > left ? t.SplitOff(left) : t;
                    if (!e.Spawned && !GenPlace.TryPlaceThing(e, t.Position, map, ThingPlaceMode.Near)) continue;
                    e.SetForbidden(true, false);
                    left -= e.stackCount;
                    kept.Add(e);
                }
                if (kept.Count > 0)
                    Tell.Message(NewsKind.Colony, Importance.Flavor, map, "CC_R11C_EggsKept".Translate((R11CMath.EggsMax - left).Named("N")).Resolve(), new LookTargets(kept), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the eggs kept", e);
            }
        }
    }

    /// <summary>The fertile eggs sold to a people at peace: their courier comes for them and pays R11CMath.EggPremium over their worth (Couriers.Sell).</summary>
    public class DilemmaEffect_R11CSellEggs : DilemmaEffect
    {
        public override bool ChanceEach => false;

        /// <summary>The eggs of the kind found that lie in the colony's stores (only those can be sold from them), at most R11CMath.EggsMax.</summary>
        private static int Count(Map map)
        {
            var eggs = R11CEvents.WarmEggs(map);
            return eggs.Count == 0 ? 0 : Math.Min(R11CMath.EggsMax, VarietyUtil.InStores(map, eggs[0].def));
        }

        private static int Price(Map map)
        {
            var eggs = R11CEvents.WarmEggs(map);
            return eggs.Count == 0 ? 0 : Mathf.CeilToInt(eggs[0].MarketValue * Count(map) * R11CMath.EggPremium);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (ctx.faction == null || ctx.faction.HostileTo(Faction.OfPlayer)) return "CC_R11C_NoNeighbours".Translate().Resolve();
            if (R11CEvents.WarmEggs(ctx.map).Count == 0) return "CC_R11C_EggsGone".Translate().Resolve();
            return Count(ctx.map) == 0 ? "CC_R11C_EggsNotStored".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = ctx?.map;
            var eggs = map == null ? new List<Thing>() : R11CEvents.WarmEggs(map);
            if (eggs.Count == 0) return;
            sheet.Goods(-1, eggs[0].def, Count(map));
            sheet.Silver(Price(map));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || ctx.faction == null) return;
            try
            {
                var eggs = R11CEvents.WarmEggs(map);
                if (eggs.Count == 0) return;
                Couriers.Sell(map, eggs[0].def, Count(map), Price(map), ctx.faction, eggs[0].Position);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the eggs sold", e);
            }
        }
    }

    /// <summary>A new stockpile marked (the game's own zone, its usual settings) in a roofed room that is no one's bedroom, else on the open ground beside the biggest stockpile; at most R11CMath.NewStoreMax cells.</summary>
    public class DilemmaEffect_R11CNewStore : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R11CEvents.NewStoreCells(ctx.map, R11CMath.NewStoreMax).Count < 4 ? "CC_R11C_NoStoreRoom".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var cells = ctx?.map == null ? new List<IntVec3>() : R11CEvents.NewStoreCells(ctx.map, R11CMath.NewStoreMax);
            if (cells.Count == 0) return;
            sheet.Play(("CC_R11C_Impact_NewStore_" + (cells[0].Roofed(ctx.map) ? "room" : "open")).Translate(cells.Count.Named("N")).Resolve(), "CC_R11C_Impact_NewStoreBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var cells = R11CEvents.NewStoreCells(map, R11CMath.NewStoreMax);
                if (cells.Count == 0) return;
                var z = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
                map.zoneManager.RegisterZone(z);
                foreach (var c in cells) z.AddCell(c);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_NewStoreMarked".Translate(cells.Count.Named("N")).Resolve(), new LookTargets(new TargetInfo(cells[0], map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: a new store", e);
            }
        }
    }

    /// <summary>A clear-out: a bill to burn the tattered clothes in the stores (under half their strength) at the colony's crematorium or fire that burns them, as many as there are (at most 30).</summary>
    public class DilemmaEffect_R11CClearOut : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (R11CEvents.Burner(ctx.map, out _) == null) return "CC_R11C_NoBurner".Translate().Resolve();
            return R11CEvents.Tattered(ctx.map) == 0 ? "CC_R11C_NoTattered".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var b = ctx?.map == null ? null : R11CEvents.Burner(ctx.map, out _);
            int n = ctx?.map == null ? 0 : Math.Min(30, R11CEvents.Tattered(ctx.map));
            if (b == null || n == 0) return;
            sheet.Play("CC_R11C_Impact_ClearOut".Translate(n.Named("N"), b.LabelNoCount.Named("FIRE")).Resolve(), "CC_R11C_Impact_ClearOutBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var b = map == null ? null : R11CEvents.Burner(map, out _);
            if (b == null) return;
            try
            {
                int n = Math.Min(30, R11CEvents.Tattered(map));
                if (n == 0 || !(DefDatabase<RecipeDef>.GetNamedSilentFail("BurnApparel")?.MakeNewBill() is Bill_Production bill)) return;
                // Only the worn-out ones: the bill's own hit points (what it takes). Its hpRange only counts what "do until" makes,
                // and set alone it let the fire take any clothes, the good ones in the stores too (review of round 11).
                bill.ingredientFilter.AllowedHitPointsPercents = new FloatRange(0f, RR11Math.BurnTop(R11CMath.TatteredBelow));
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = n;
                VarietyThree.First(b, bill);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_ClearOutBill".Translate(n.Named("N"), b.LabelNoCount.Named("FIRE")).Resolve(), new LookTargets(b),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: the clear-out", e);
            }
        }
    }

    /// <summary>A new one of the worn weapon made: a bill for it at a bench of the colony's that makes it, first in line, for one.</summary>
    public class DilemmaEffect_R11CNewBlade : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && R11CEvents.MakerOf(ctx.map, ctx.thing, out _) == null ? "CC_R11C_NoMaker".Translate((ctx.thing?.label ?? "").Named("WEAPON")).Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var b = ctx?.map == null ? null : R11CEvents.MakerOf(ctx.map, ctx.thing, out _);
            if (b == null) return;
            sheet.Play("CC_R11C_Impact_NewBlade".Translate(ctx.thing.label.Named("WEAPON"), b.LabelNoCount.Named("TABLE")).Resolve(), "CC_R11C_Impact_NewBladeBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            RecipeDef recipe = null;
            var b = map == null ? null : R11CEvents.MakerOf(map, ctx.thing, out recipe);
            if (b == null || recipe == null) return;
            try
            {
                if (!(recipe.MakeNewBill() is Bill_Production bill)) return;
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = 1;
                VarietyThree.First(b, bill);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R11C_NewBladeBill".Translate(ctx.thing.label.Named("WEAPON"), b.LabelNoCount.Named("TABLE")).Resolve(), new LookTargets(b),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: a new weapon made", e);
            }
        }
    }

    /// <summary>A sound spare from the stores taken up by A in place of the worn one (the game's own equipping: A walks to it and takes it; the worn one is dropped where A stands). Never one held.</summary>
    public class DilemmaEffect_R11CSpareBlade : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Thing Worn(DilemmaContext ctx) => ctx?.a?.equipment?.Primary;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (R11CEvents.Spare(ctx.map, Worn(ctx), ctx.a) == null) return "CC_R11C_NoSpare".Translate().Resolve();
            return ctx.a == null || OwnHappenings.Held(ctx.a) ? "CC_R11C_NobodyFree".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var s = ctx?.map == null ? null : R11CEvents.Spare(ctx.map, Worn(ctx), ctx.a);
            if (s == null || ctx.a == null) return;
            sheet.Play("CC_R11C_Impact_Spare".Translate(ctx.a.LabelShort.Named("PAWN"), s.LabelNoCount.Named("SPARE")).Resolve(), "CC_R11C_Impact_SpareBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var s = map == null ? null : R11CEvents.Spare(map, Worn(ctx), ctx?.a);
            var a = ctx?.a;
            if (s == null || a == null || !a.Spawned || OwnHappenings.Held(a) || !a.CanReserveAndReach(s, PathEndMode.ClosestTouch, Danger.Some)) return;
            try
            {
                var job = JobMaker.MakeJob(JobDefOf.Equip, s);
                OwnHappenings.Job(a, job);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 11 event: a spare taken up", e);
            }
        }
    }
}
