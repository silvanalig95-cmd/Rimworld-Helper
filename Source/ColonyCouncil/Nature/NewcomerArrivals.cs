using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// B4, newcomers from other lands (docs/design/living-land-newcomers.md). The land's climate (LandClimate) is watched once a
    /// day: each whole degree the drift goes warmer or colder and each tenth it leans wetter or drier, a year that had its own
    /// extreme once it is over, and (half the time) once in a lifetime once it has passed, set newcomers going from the lands next
    /// to this one that way: one or two plants and, as often as not, an animal (northern animals after a cold turn). Drawn from the
    /// wild plants and animals of every land in the player's game (NewcomerLands: the biomes' lists after every mod's patches), a
    /// little warmer, colder, wetter or drier than this land, never from lands far off and never from the strange ones.
    ///
    /// They come a few days apart. A plant comes up in a patch or two out in the wild (never in the home area, a zone, on a floor,
    /// under a roof or by a building; it takes the place of a little grass or brush), a few plants or young trees; animals come
    /// onto the land at the edge on the side their land lies (warm lands' from the side of the equator), a pair most times, and
    /// stay wild. A plant newcomer spreads a little on growing days. A year on, one with enough of its kind still there has taken
    /// hold: the news and the chronicle say so, the annals keep it, its plants are the land's own from then on (the land's
    /// regrowth sets them too), and an animal that took hold is joined by a few more of its kind once a year when its numbers are
    /// low. One with none left is gone. Small numbers throughout.
    /// </summary>
    public static class NewcomerArrivals
    {
        public const string Pool = "Rimfolk_Newc_Pool_Said";

        // ================= The day =================

        internal static void Day(Map map, NewcomerBook b)
        {
            int today = b.Today;
            Watch(map, b, today);
            Arrive(map, b, today);
            Spread(map, b);
            Judge(map, b, today);
        }

        // ================= What sets newcomers going =================

        /// <summary>The climate's turns: the drift a step further, a year with its own extreme over, once in a lifetime passed.</summary>
        private static void Watch(Map map, NewcomerBook b, int today)
        {
            if (!LandClimate.Works(map)) return;
            var (temp, wet) = LandClimate.DriftNow(map);
            if (!b.driftBegun)
            {
                // A save that already has a drift sends nothing for what came before.
                b.told = NewcomerMath.StepsNow(temp, wet);
                b.driftBegun = true;
            }
            else
            {
                var dir = NewcomerMath.DriftDue(b.told, temp, wet);
                if (dir != NewcomerDir.None) Queue(map, b, dir, "drift", false, today);
            }
            var x = LandClimate.ExtremeNow(map);
            int year = GenLocalDate.Year(map);
            if (x != null && x.scope == ExtremeScope.Year && x.yearKind != YearKind.Ordinary)
            {
                b.extremeYear = x.year;
                b.extremeYearKind = x.yearKind;
            }
            else if (b.extremeYear >= 0 && year > b.extremeYear)
            {
                Queue(map, b, NewcomerMath.OfYear(b.extremeYearKind), "Year:" + b.extremeYearKind, false, today);
                b.extremeYear = -1;
            }
            string rare = x != null && x.scope == ExtremeScope.Rare ? x.year + ":" + x.quadrum + ":" + x.rareKind : null;
            if (b.rareSeen != null && b.rareSeen != rare)
            {
                var parts = b.rareSeen.Split(':');
                if (parts.Length == 3 && Enum.TryParse(parts[2], out RareKind kind))
                {
                    b.boostUntil = today + NewcomerMath.TreeBoostDays;
                    if (Rand.Chance(NewcomerMath.RareWaveChance)) Queue(map, b, NewcomerMath.OfRare(kind), "Rare:" + kind, true, today);
                }
            }
            b.rareSeen = rare;
        }

        /// <summary>A wave of newcomers due, its kinds counted; the oldest let go when more than three wait.</summary>
        internal static NewcomerWave Queue(Map map, NewcomerBook b, NewcomerDir dir, string cause, bool small, int today)
        {
            if (dir == NewcomerDir.None) return null;
            var (plants, animals) = NewcomerMath.WaveKinds(dir, small, Rand.Value, Rand.Value);
            if (plants + animals == 0) return null;
            var w = new NewcomerWave { dir = dir, cause = cause, day = today, next = today + Rand.RangeInclusive(NewcomerMath.FirstAfterMin, NewcomerMath.FirstAfterMax), plants = plants, animals = animals };
            b.Waves.Add(w);
            NewcomerMath.Trim(b.Waves, NewcomerMath.MaxWaves);
            b.boostUntil = Math.Max(b.boostUntil, today + NewcomerMath.TreeBoostDays);
            return w;
        }

        // ================= Coming =================

        /// <summary>A wave given up after this many days without its newcomers coming (none fitting, no ground for them).</summary>
        private const int GiveUpDays = 150;

        /// <summary>The first wave, once it may begin: one newcomer of it a day at most, a plant on a growing day, an animal when its weather suits.</summary>
        private static void Arrive(Map map, NewcomerBook b, int today)
        {
            var w = b.Waves.FirstOrDefault();
            if (w == null) return;
            if (!w.started)
            {
                if (!NewcomerMath.CanStart(b.lastWave, today)) return;
                w.started = true;
                b.lastWave = today;
                w.next = Math.Max(w.next, today + Rand.RangeInclusive(NewcomerMath.FirstAfterMin, NewcomerMath.FirstAfterMax));
            }
            if (today - w.day > GiveUpDays)
            {
                b.Waves.Remove(w);
                return;
            }
            if (today < w.next || MapFacts.ThreatOn(map)) return;
            var known = b.Known();
            foreach (var d in Fields(map)) known.Add(d.defName);
            bool growing = LandBook.GrowingToday(map);
            bool done = false;
            if (w.plants > 0 && growing)
            {
                var def = NewcomerLands.PickPlant(map, w.dir, known);
                if (def == null) w.plants--;
                else if (Plants(map, b, w, def))
                {
                    w.plants--;
                    done = true;
                }
            }
            else if (w.animals > 0)
            {
                var kind = NewcomerLands.PickAnimal(map, w.dir, known);
                if (kind == null) w.animals = today - w.day > GiveUpDays / 3 ? w.animals - 1 : w.animals;
                else if (Animals(map, b, w, kind))
                {
                    w.animals--;
                    done = true;
                }
            }
            if (done) w.next = today + Rand.RangeInclusive(NewcomerMath.NextAfterMin, NewcomerMath.NextAfterMax);
            if (w.plants + w.animals <= 0) b.Waves.Remove(w);
        }

        /// <summary>The crops the colony grows in its fields now: never a newcomer (a field's crop come up in the wild would only confuse).</summary>
        private static HashSet<ThingDef> Fields(Map map)
        {
            var set = new HashSet<ThingDef>();
            foreach (var z in map.zoneManager.AllZones)
                if (z is Zone_Growing g && g.GetPlantDefToGrow() is ThingDef d)
                    set.Add(d);
            return set;
        }

        /// <summary>A plant newcomer comes up in a patch or two in the wild: a few plants, or one or two young trees each.</summary>
        private static bool Plants(Map map, NewcomerBook b, NewcomerWave w, ThingDef def)
        {
            bool tree = def.plant.IsTree;
            if (!NewcomerMath.MakeRoom(b.Kinds)) return false;
            var set = new List<Plant>();
            int clusters = NewcomerMath.Clusters(tree, Rand.Value);
            for (int i = 0; i < clusters; i++)
            {
                if (!StorytellerEvents.TryOpenSpot(map, 12f, 70f, out var center, c => Spot(map, def, c, tree))) continue;
                int size = NewcomerMath.ClusterSize(tree, Rand.Value), made = 0;
                for (int t = 0; t < size * 8 && made < size; t++)
                {
                    var c = t == 0 ? center : center + new IntVec3(Rand.RangeInclusive(-3, 3), 0, Rand.RangeInclusive(-3, 3));
                    if (!Spot(map, def, c, tree)) continue;
                    var p = Set(map, def, c, tree ? Rand.Range(NewcomerMath.TreeGrowthMin, NewcomerMath.TreeGrowthMax) : Rand.Range(NewcomerMath.PlantGrowthMin, NewcomerMath.PlantGrowthMax));
                    if (p == null) continue;
                    set.Add(p);
                    made++;
                }
            }
            if (set.Count == 0) return false;
            // Seeds drifting over where they came up (Quiet Wonders', where it is on), as where the land grows back.
            QWLand.Seeds(map, set[0].Position, QWLandMath.SeedsWhereNew, 2f);
            b.Kinds.Add(new NewcomerKind { def = def.defName, tree = tree, dir = w.dir, cause = w.cause, day = b.Today, year = GenLocalDate.Year(map), count = set.Count });
            b.Note(NewcomerNoteKind.Arrived, def.defName, w.dir, false);
            var at = set[0].Position;
            string key = tree ? "CC_Newc_Came_Trees" : "CC_Newc_Came_Plant";
            Tell.Message(NewsKind.Land, Importance.Notable, map,
                key.Translate(def.label.Named("PLANT"), Find.ActiveLanguageWorker.Pluralize(def.label).Named("TREES"), StorytellerEvents.Direction(map, at).Named("PLACE"), set.Count.Named("COUNT"),
                    Lands(w.dir).Named("LANDS")).Resolve(), new LookTargets(set.Cast<Thing>()), MessageTypeDefOf.PositiveEvent);
            Said(map, at, "plants:" + Tag(w.dir), def.label);
            NewcomerGods.Said(map, "plants", NewcomerGods.Plants, at);
            return true;
        }

        /// <summary>
        /// Animals come onto the land at the edge on the side their land lies (warm lands' from the equator's side, cold lands' from the
        /// pole's; wet and dry lands' from any side), a pair most times, and stay wild.
        /// </summary>
        private static bool Animals(Map map, NewcomerBook b, NewcomerWave w, PawnKindDef kind)
        {
            if (!NewcomerMath.MakeRoom(b.Kinds)) return false;
            var list = Bring(map, kind, w.dir, NewcomerMath.AnimalCount(kind.RaceProps.herdAnimal, Rand.Value));
            if (list.Count == 0) return false;
            b.Kinds.Add(new NewcomerKind { def = kind.defName, animal = true, dir = w.dir, cause = w.cause, day = b.Today, year = GenLocalDate.Year(map), count = list.Count });
            b.Note(NewcomerNoteKind.Arrived, kind.defName, w.dir, true);
            string key = list.Count == 1 ? "CC_Newc_Came_Animal" : "CC_Newc_Came_Animals";
            Tell.Message(NewsKind.Land, Importance.Notable, map,
                key.Translate(Find.ActiveLanguageWorker.WithIndefiniteArticle(kind.label).Named("ANIMAL"), kind.GetLabelPlural().Named("ANIMALS"), list.Count.Named("COUNT"), Edge(map, list[0].Position).Named("EDGE"), Lands(w.dir).Named("LANDS")).Resolve(),
                new LookTargets(list.Cast<Thing>()), MessageTypeDefOf.PositiveEvent);
            Said(map, list[0].Position, "animals:" + Tag(w.dir), kind.GetLabelPlural());
            NewcomerGods.Said(map, "animals", NewcomerGods.Animals, list[0].Position);
            return true;
        }

        /// <summary>A few of a kind walk onto the land at an edge (the side asked, else any), wild; a male and a female first where the kind has both.</summary>
        internal static List<Pawn> Bring(Map map, PawnKindDef kind, NewcomerDir dir, int count)
        {
            var list = new List<Pawn>();
            bool Ok(IntVec3 c) => c.Standable(map) && !c.Fogged(map) && map.reachability.CanReachColony(c);
            var side = Side(map, dir);
            IntVec3 cell;
            if (!(side.HasValue && CellFinder.TryFindRandomEdgeCellWith(Ok, map, side.Value, CellFinder.EdgeRoadChance_Animal, out cell))
                && !CellFinder.TryFindRandomEdgeCellWith(Ok, map, CellFinder.EdgeRoadChance_Animal, out cell)) return list;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    Gender? g = kind.RaceProps.hasGenders && i < 2 ? (i == 0 ? Gender.Male : Gender.Female) : (Gender?)null;
                    var p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null, PawnGenerationContext.NonPlayer, map.Tile, fixedGender: g));
                    GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(cell, map, 4), map);
                    list.Add(p);
                    // Dust where it comes onto the land (Quiet Wonders', where it is on; nothing without it, as before).
                    QWLand.Running(map, p);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: animals come onto the land", e);
            }
            return list;
        }

        /// <summary>The side a land that way lies on: a warmer land toward the equator, a colder toward the pole; none for wetter or drier.</summary>
        private static Rot4? Side(Map map, NewcomerDir dir)
        {
            if (dir != NewcomerDir.Warm && dir != NewcomerDir.Cold) return null;
            bool north = Find.WorldGrid.LongLatOf(map.Tile).y >= 0f;
            return (dir == NewcomerDir.Warm) == north ? Rot4.South : Rot4.North;
        }

        /// <summary>The map edge a cell lies at, in words: "north", "east", "south", "west".</summary>
        private static string Edge(Map map, IntVec3 c)
        {
            int n = map.Size.z - 1 - c.z, s = c.z, e = map.Size.x - 1 - c.x, wst = c.x;
            int min = Math.Min(Math.Min(n, s), Math.Min(e, wst));
            string k = min == n ? "North" : min == s ? "South" : min == e ? "East" : "West";
            return ("CC_Newc_Edge_" + k).Translate().Resolve();
        }

        // ================= Where a plant may come up =================

        /// <summary>
        /// A cell a newcomer plant may come up on: seen, open to the sky, natural ground it can grow on, outside the home area and
        /// zones, nothing built, lying or standing there, no mark, nothing on it but a little wild grass or brush (which it takes
        /// the place of); a tree with no tree within two cells nor anything built within three.
        /// </summary>
        public static bool Spot(Map map, ThingDef def, IntVec3 c, bool tree)
        {
            if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || map.areaManager.Home[c] || c.GetZone(map) != null) return false;
            var t = c.GetTerrain(map);
            if (t == null || !t.natural || t.IsWater || map.terrainGrid.FoundationAt(c) != null) return false;
            if (c.GetEdifice(map) != null || c.GetFirstItem(map) != null || c.GetFirstPawn(map) != null) return false;
            if (map.designationManager.AllDesignationsAt(c).Count > 0 || !PlantUtility.SnowAllowsPlanting(c, map)) return false;
            if (c.GetPlant(map) is Plant p && (p.sown || p.def.plant.IsTree || LandPlants.ClassOf(p.def) < 0 || p.def == def)) return false;
            if (tree && Crowded(map, c)) return false;
            return def.CanEverPlantAt(c, map, true, true);
        }

        private static bool Crowded(Map map, IntVec3 c)
        {
            foreach (var x in GenRadial.RadialCellsAround(c, 3f, false))
            {
                if (!x.InBounds(map)) continue;
                if (x.GetEdifice(map) != null) return true;
                if (x.InHorDistOf(c, 2f) && x.GetPlant(map) is Plant p && p.def.plant.IsTree) return true;
            }
            return false;
        }

        /// <summary>A newcomer set on a cell found by <see cref="Spot"/>: the grass or brush there gives way to it.</summary>
        internal static Plant Set(Map map, ThingDef def, IntVec3 c, float growth)
        {
            try
            {
                c.GetPlant(map)?.Destroy();
                var plant = (Plant)ThingMaker.MakeThing(def);
                plant.Growth = Mathf.Clamp01(growth);
                GenSpawn.Spawn(plant, c, map);
                return plant;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: a plant set", e);
                return null;
            }
        }

        // ================= Spreading =================

        /// <summary>The wild ones of a plant kind: not sown, not in a field.</summary>
        internal static List<Plant> Wild(Map map, ThingDef def)
        {
            var list = new List<Plant>();
            foreach (var t in map.listerThings.ThingsOfDef(def))
                if (t is Plant p && p.Spawned && !p.sown && p.Position.GetZone(map) == null)
                    list.Add(p);
            return list;
        }

        /// <summary>On a growing day, each plant newcomer still spreading sets a few young ones of its kind near its grown ones, up to its cap.</summary>
        private static void Spread(Map map, NewcomerBook b)
        {
            if (!LandBook.GrowingToday(map)) return;
            foreach (var k in NewcomerMath.Spreading(b.Kinds))
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(k.def);
                if (def?.plant == null) continue;
                var wild = Wild(map, def);
                if (wild.Count == 0 || wild.Count >= NewcomerMath.Cap(k.tree)) continue;
                int made = 0, reach = NewcomerMath.Reach(k.tree);
                for (int i = 0; i < NewcomerMath.SpreadLooks && made < NewcomerMath.SpreadMadeMax; i++)
                {
                    var p = wild.RandomElement();
                    if (p.Growth < NewcomerMath.SpreadGrowth || p.Blighted || !Rand.Chance(NewcomerMath.SpreadChance(k.tree))) continue;
                    for (int t = 0; t < 6; t++)
                    {
                        var c = p.Position + new IntVec3(Rand.RangeInclusive(-reach, reach), 0, Rand.RangeInclusive(-reach, reach));
                        if (!Spot(map, def, c, k.tree)) continue;
                        if (Set(map, def, c, k.tree ? NewcomerMath.TreeGrowthMin : NewcomerMath.PlantGrowthMin * 0.5f) != null) made++;
                        break;
                    }
                }
            }
        }

        // ================= Taking hold =================

        /// <summary>How many of a newcomer kind are on the land: a plant's wild ones, an animal's (wild, or the colony's now).</summary>
        internal static int Alive(Map map, NewcomerKind k, out Thing one)
        {
            one = null;
            if (k.animal)
            {
                var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                if (kind?.race == null) return 0;
                int n = 0;
                foreach (var p in map.mapPawns.AllPawnsSpawned)
                {
                    if (p.def != kind.race || p.Dead || (p.Faction != null && p.Faction != Faction.OfPlayer)) continue;
                    one ??= p;
                    n++;
                }
                return n;
            }
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(k.def);
            if (def?.plant == null) return 0;
            var wild = Wild(map, def);
            one = wild.FirstOrDefault();
            return wild.Count;
        }

        /// <summary>Each newcomer judged: taken hold a year on with enough of it still there, gone with none left; an animal that took hold joined by a few more once a year when few are left.</summary>
        private static void Judge(Map map, NewcomerBook b, int today)
        {
            int year = GenLocalDate.Year(map);
            foreach (var k in b.Kinds)
            {
                if (k.state == NewcomerState.Gone) continue;
                int alive = Alive(map, k, out var one);
                var s = NewcomerMath.Judge(k, today, alive);
                if (s == NewcomerState.Settled && k.state != NewcomerState.Settled)
                {
                    k.state = s;
                    k.settledYear = year;
                    Settled(map, b, k, alive, one);
                }
                else if (s == NewcomerState.Gone)
                {
                    k.state = s;
                    k.goneYear = year;
                    Gone(map, b, k);
                }
                else if (NewcomerMath.TopUp(k, alive, year)) TopUp(map, k, year);
            }
        }

        private static string Label(NewcomerKind k, bool plural)
        {
            if (k.animal)
            {
                var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                return kind == null ? k.def : plural ? kind.GetLabelPlural() : kind.label;
            }
            var d = DefDatabase<ThingDef>.GetNamedSilentFail(k.def);
            return d == null ? k.def : plural ? Find.ActiveLanguageWorker.Pluralize(d.label) : d.label;
        }

        private static void Settled(Map map, NewcomerBook b, NewcomerKind k, int alive, Thing one)
        {
            b.Note(NewcomerNoteKind.Settled, k.def, k.dir, k.animal);
            if (!k.animal) LandPlants.Forget();
            string key = k.animal ? "CC_Newc_Held_Animals" : k.tree ? "CC_Newc_Held_Trees" : "CC_Newc_Held_Plant";
            string place = one != null ? StorytellerEvents.Direction(map, one.Position) : "";
            Tell.Message(NewsKind.Land, Importance.Notable, map,
                key.Translate(Label(k, false).Named("PLANT"), Label(k, true).Named("TREES"), Label(k, true).Named("ANIMALS"), alive.Named("COUNT"), place.Named("PLACE"), Lands(k.dir).Named("LANDS")).Resolve(),
                one != null ? new LookTargets(one) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.Note,
                "CC_Newc_Held_Chronicle".Translate(Label(k, k.animal || k.tree).Named("WHAT"), Lands(k.dir).Named("LANDS")).Resolve().CapitalizeFirst()));
        }

        private static void Gone(Map map, NewcomerBook b, NewcomerKind k)
        {
            b.Note(NewcomerNoteKind.Gone, k.def, k.dir, k.animal);
            Tell.Minor(NewsKind.Land, Importance.Flavor, map,
                (k.animal ? "CC_Newc_Gone_Animals" : "CC_Newc_Gone_Plant").Translate(Label(k, false).Named("PLANT"), Label(k, true).Named("ANIMALS")).Resolve(), LookTargets.Invalid,
                MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>An animal kind that took hold, with few left: a few more of it come onto the land, when the weather suits it.</summary>
        private static void TopUp(Map map, NewcomerKind k, int year)
        {
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
            if (kind?.race == null || !map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(kind.race, 0f) || MapFacts.ThreatOn(map)) return;
            k.topYear = year;
            var list = Bring(map, kind, k.dir, NewcomerMath.AnimalCount(kind.RaceProps.herdAnimal, Rand.Value));
            if (list.Count == 0) return;
            Tell.Minor(NewsKind.Land, Importance.Flavor, map,
                "CC_Newc_More".Translate(kind.GetLabelPlural().Named("ANIMALS"), Edge(map, list[0].Position).Named("EDGE")).Resolve(), new LookTargets(list.Cast<Thing>()), MessageTypeDefOf.PositiveEvent);
        }

        // ================= Words =================

        /// <summary>"warmer lands", "colder lands", "wetter lands", "drier lands", "other lands".</summary>
        public static string Lands(NewcomerDir dir) => ("CC_Newc_Lands_" + dir).Translate().Resolve();

        public static string Tag(NewcomerDir dir) => dir.ToString().ToLowerInvariant();

        /// <summary>Who of the colony can say something now: up, awake, free, not held by the player.</summary>
        internal static bool Able(Pawn p) => p != null && p.Spawned && !p.Dead && !p.Downed && !p.InMentalState && !p.Drafted && p.Awake() && !OwnHappenings.Held(p)
                                             && !p.DevelopmentalStage.Baby() && People.HasInnerLife(p);

        /// <summary>The one of the colony nearest a place, within 40 cells, says a line of the newcomers' pool about it (one sentence).</summary>
        internal static bool Said(Map map, IntVec3 at, string tag, string thing)
        {
            var p = map.mapPawns.FreeColonistsSpawned.Where(Able).Where(x => x.Position.InHorDistOf(at, 40f)).OrderBy(x => x.Position.DistanceToSquared(at)).FirstOrDefault();
            return p != null && Say(p, tag, thing.Named("THING"));
        }

        /// <summary>A line from the newcomers' pool over someone's head (one sentence), with {PAWN} and the arguments given.</summary>
        internal static bool Say(Pawn p, string tag, params NamedArgument[] more)
        {
            if (p == null || !p.Spawned) return false;
            string line = Flavor.FromPool(Pool, p, null, null, tag);
            if (line.NullOrEmpty()) return false;
            var args = new List<NamedArgument> { p.Named("PAWN") };
            args.AddRange(more);
            // apart: a word about what came onto the land, said where the speaker stands, to nobody in particular.
            return Speech.Say(p, line.Formatted(args.ToArray()).Resolve());
        }

        // ================= Dev =================

        internal static string DevWave(Map map, NewcomerDir dir)
        {
            var b = NewcomerBook.Of(map);
            if (b == null) return "no newcomers' record here.";
            var w = Queue(map, b, dir, "dev", false, b.Today);
            if (w == null) return "nothing set going.";
            b.Waves.Remove(w);
            b.Waves.Insert(0, w);
            w.started = true;
            w.next = b.Today;
            b.lastWave = b.Today;
            int before = b.Kinds.Count;
            for (int i = 0; i < 4 && b.Waves.Contains(w); i++)
            {
                w.next = b.Today;
                Arrive(map, b, b.Today);
            }
            return (b.Kinds.Count - before) + " newcomer(s) came from " + dir + " lands (" + (b.Kinds.Count > before ? string.Join(", ", b.Kinds.Skip(before).Select(k => k.def + " x" + k.count)) : "none fitted, or no ground for them") + ").";
        }

        internal static string DevYearOn(Map map)
        {
            var b = NewcomerBook.Of(map);
            if (b == null) return "no newcomers' record here.";
            foreach (var k in b.Kinds) k.day -= NewcomerMath.HoldAfterDays;
            for (int i = 0; i < 20; i++) Spread(map, b);
            Judge(map, b, b.Today);
            return b.Describe().Split('\n')[1];
        }
    }
}
