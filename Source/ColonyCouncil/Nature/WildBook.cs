using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// What the wild's passes give the game's own spawners on one map, worked out once a day (Nature/WildPatches.cs reads
    /// it): how fast and how thick the land's wild plants grow, how many wild animals the land carries, and each kind's
    /// weight among them.
    /// </summary>
    internal sealed class WildFactors
    {
        public float growth = 1f, plants = 1f, animals = 1f;
        public readonly Dictionary<PawnKindDef, float> kinds = new Dictionary<PawnKindDef, float>();
        public bool birdsAway;
    }

    /// <summary>
    /// The wild life of one home map (docs/design/living-land-life.md; the player's picks A5, C1, C2 and C3 of 28 November
    /// 2026): each followed kind's number (<see cref="WildMath"/>), how the weather has left the land, the hunters on a herd's
    /// trail waiting their hour, and when each of its happenings last came. Its clock is its own 250-tick slot
    /// (<see cref="Sched.RareWild"/>): a fire looked for every fourth pass, its hour on the slot's tick of the hour, and four
    /// small parts a day at their hours (the season and the numbers, the weather's touch, the carcasses, the hungry hunter at
    /// dusk), each looking at a few dozen cells and the animals on the map once at most. Kept small and capped: the kinds
    /// (<see cref="WildMath.MaxKinds"/>) and the arrivals waiting (<see cref="WildMath.MaxPending"/>) as short lines.
    /// </summary>
    public class WildBook : MapComponent
    {
        private List<string> kinds = new List<string>();
        private List<string> pending = new List<string>();

        /// <summary>The season (year * 4 + quadrum) last stepped, and the land's look with the day it began.</summary>
        internal int seasonKey = -1;
        internal WildLand land;
        internal int landSince = -1;
        /// <summary>The season the green and the brown land were told in; the days the deer, the drink, the scavengers, the bold hunter and a fire's run last came.</summary>
        internal int toldGreen = -1, toldBrown = -1, lastDeer = -99999, lastDrink = -99999, lastScavenge = -99999, lastBold = -99999, lastFire = -99999, lastRemark = -1;
        /// <summary>The birds left for this winter (its season key), or -1.</summary>
        internal int birdsAway = -1;
        /// <summary>The flock that came back in spring after the birds left (Nature/WildMigrations.cs): when, or -1, and its kind (the birds' event names it).</summary>
        internal int birdsBackTick = -1;
        internal string birdsBackKind;
        /// <summary>The hard season told by the climate (Weather/LandClimate.cs, ExtremeBegan): its season key, or -1.</summary>
        internal int hardFrom = -1;
        /// <summary>The part the season plays in the year (1 spring .. 4 winter) as it began, and this season's days of a green land, a brown one, deep snow, a drought.</summary>
        internal int seasonRole, greenDays, brownDays, snowDays, droughtDays;

        [Unsaved] internal List<WildKind> Kinds = new List<WildKind>();
        [Unsaved] internal List<WildMath.Pending> Pending = new List<WildMath.Pending>();
        /// <summary>The herds on the map already looked at for their hunters (their groups), not saved.</summary>
        [Unsaved] internal readonly HashSet<int> herdsSeen = new HashSet<int>();
        /// <summary>The animals of the herds looked at (a stampede is a new group of the same herd, never a second roll), not saved.</summary>
        [Unsaved] internal readonly HashSet<int> herdPawns = new HashSet<int>();
        /// <summary>A hungry hunter come close (not saved: after a load it is just a wild animal again), until when, and whether it has gone for someone.</summary>
        [Unsaved] internal Pawn bold;
        [Unsaved] internal int boldUntil = -1;
        [Unsaved] internal bool boldWent;
        [Unsaved] internal string boldWhy;

        public WildBook(Map map) : base(map)
        {
        }

        public static WildBook Of(Map map) => map?.GetComponent<WildBook>();

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public static bool WeatherOn => S?.wildWeather ?? true;
        public static bool NumbersOn => (S?.wildNumbers ?? true) && RimfolkPatches.On;
        public static bool MigrationsOn => S?.wildMigrations ?? true;
        public static bool PredatorsOn => S?.wildPredators ?? true;
        public static bool AnyOn => WeatherOn || NumbersOn || MigrationsOn || PredatorsOn;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        /// <summary>The wild's day: the local year's days counted on (as the weather record counts them).</summary>
        public int Today => GenLocalDate.Year(map) * WeatherMath.YearDays + GenLocalDate.DayOfYear(map);

        /// <summary>The season now: year * 4 + quadrum, a quadrum being the year's fifteen days in order.</summary>
        public int SeasonKeyNow => GenLocalDate.Year(map) * 4 + GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays;

        // ---------------- The factors the spawners read ----------------

        private static readonly Dictionary<int, WildFactors> factors = new Dictionary<int, WildFactors>();
        private static Game factorsGame;

        /// <summary>This map's factors, or null where the wild has none (not a home map, nothing worked out yet).</summary>
        internal static WildFactors FactorsOf(Map map)
        {
            if (map == null || Current.Game != factorsGame) return null;
            return factors.TryGetValue(map.uniqueID, out var f) ? f : null;
        }

        /// <summary>Some map's wild plants grow faster or slower now (the growth hook's quick way out).</summary>
        internal static bool AnyGrowth;

        /// <summary>The factors worked out again from the record: the land's look, the numbers, the birds away.</summary>
        internal void Refresh()
        {
            if (Current.Game != factorsGame)
            {
                factors.Clear();
                factorsGame = Current.Game;
            }
            var f = new WildFactors();
            if (WeatherOn)
            {
                f.growth = WildMath.PlantGrowth(land);
                f.plants = WildMath.PlantDensity(land);
                f.animals = WildMath.LandDensity(land);
            }
            if (NumbersOn && Kinds.Count > 0)
            {
                float sum = 0f, w = 0f;
                foreach (var k in Kinds)
                {
                    var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(k.def);
                    if (def == null) continue;
                    f.kinds[def] = WildMath.Commonality(k.number);
                    float weight = Math.Max(0.05f, LandWeight(map, def));
                    sum += weight * k.number;
                    w += weight;
                }
                if (w > 0f) f.animals *= WildMath.Density(sum / w);
            }
            f.birdsAway = MigrationsOn && birdsAway >= 0 && birdsAway == SeasonKeyNow;
            factors[map.uniqueID] = f;
            AnyGrowth = factors.Values.Any(x => Math.Abs(x.growth - 1f) > 0.001f);
        }

        /// <summary>A map's factors let go (a map that is no longer a home, a game left).</summary>
        internal static void Drop(Map map)
        {
            if (map != null) factors.Remove(map.uniqueID);
            AnyGrowth = factors.Values.Any(x => Math.Abs(x.growth - 1f) > 0.001f);
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            WildClimate.Listen();
            if (!map.IsPlayerHome) return;
            Refresh();
            // The Almanac's part on the wild is this game's (the page's def outlives a game).
            WildNumbers.FillAlmanac(map);
        }

        public override void MapRemoved()
        {
            base.MapRemoved();
            Drop(map);
        }

        // ---------------- The kinds ----------------

        internal WildKind KindOf(PawnKindDef def) => def == null ? null : Kinds.FirstOrDefault(k => k.def == def.defName);

        /// <summary>A kind followed from now (with its class), making room if the list is full; null when there is none to make.</summary>
        internal WildKind Follow(PawnKindDef def)
        {
            var k = KindOf(def);
            if (k != null || def == null || !WildLife.KindOk(def)) return k;
            if (Kinds.Count >= WildMath.MaxKinds)
            {
                int spare = WildMath.Spare(Kinds);
                if (spare < 0) return null;
                Kinds.RemoveAt(spare);
            }
            k = new WildKind { def = def.defName, cls = WildLife.ClassOf(def) };
            Kinds.Add(k);
            return k;
        }

        /// <summary>
        /// A kind's weight on this land: the game's commonality for it in the map's lands, or a little for one from beyond.
        /// With <paramref name="coastal"/>, its commonality on the land's coasts is added (a map by the sea).
        /// </summary>
        internal static float LandWeight(Map map, PawnKindDef def, bool coastal = false)
        {
            float w = 0f;
            try
            {
                foreach (var b in map.Biomes) w = Math.Max(w, BiomeAnimals.Commonality(b, def) + (coastal ? BiomeAnimals.CoastalCommonality(b, def) : 0f));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: a kind's weight", e);
            }
            return w;
        }

        // ---------------- The clock ----------------

        public override void MapComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (!Sched.Every(tick, Sched.RareTicks, Sched.RareWild)) return;
            if (!map.IsPlayerHome || MapFacts.InVacuum(map))
            {
                if (FactorsOf(map) != null) Drop(map);
                return;
            }
            if (!AnyOn)
            {
                if (FactorsOf(map) != null) Drop(map);
                return;
            }
            using var clock = PassClock.Time(Pass.RareWild);
            if (tick / Sched.RareTicks % 4 == 0 && MigrationsOn) Safe("a fire", () => WildMigrations.Fire(map, this, tick));
            if (!Sched.Hourly(tick, Sched.RareWild)) return;
            Safe("the hour", () => Hour(tick));
        }

        /// <summary>The wild's hour: the hunters waiting their hour, a herd's hunters, the hungry hunter's night; and the day's parts at their hours.</summary>
        internal void Hour(int now)
        {
            if (PredatorsOn)
            {
                Safe("hunters on a trail", () => WildHunt.Hour(map, this, now));
                Safe("the hungry hunter", () => WildHunt.BoldHour(map, this, now));
            }
            int hour = GenLocalDate.HourOfDay(map);
            // Each part once a day, the maps a few hours apart.
            int h = (hour - map.uniqueID % 3 + 24) % 24;
            switch (h)
            {
                case 1:
                    Safe("the season and the numbers", () => WildNumbers.Day(map, this, now));
                    break;
                case 7:
                    // The land is read whatever is on: the numbers and the hungry hunter go by its look too.
                    Safe("the weather's touch", () => WildWeather.Day(map, this, now));
                    break;
                case 13:
                    if (PredatorsOn) Safe("the carcasses", () => WildHunt.Carcasses(map, this, now));
                    break;
            }
            if (PredatorsOn && hour == WildMath.DuskHour) Safe("the hungry hunter comes", () => WildHunt.Dusk(map, this, now));
        }

        internal static void Safe(string what, Action a)
        {
            try
            {
                a();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: " + what, e);
            }
        }

        // ---------------- Dev mode ----------------

        internal string Describe()
        {
            var lines = new List<string>
            {
                "season " + seasonKey + " (role " + seasonRole + ": " + greenDays + " green, " + brownDays + " brown, " + snowDays + " deep snow, " + droughtDays + " drought), the land " + land + " since day " + landSince + (birdsAway >= 0 ? ", the birds away for " + birdsAway : "") + (hardFrom >= 0 ? ", hard from " + hardFrom : ""),
                Kinds.Count + " kind(s): " + string.Join("; ", Kinds.Select(k => k.def + " (" + k.cls + ") " + k.number.ToString("0.00") + " was " + k.last.ToString("0.00") + ", taken " + k.taken + "/" + k.takenBefore + ", " + k.why + (k.seen ? ", seen" : ""))),
                Pending.Count + " waiting: " + string.Join("; ", Pending.Select(p => p.hunter + " after " + p.herd + " at " + p.tick)),
                "bold: " + (bold == null ? "none" : bold.LabelShort + " until " + boldUntil + (boldWent ? ", went" : "")),
                "factors: " + (FactorsOf(map) is WildFactors f ? "growth " + f.growth.ToString("0.00") + ", plants " + f.plants.ToString("0.00") + ", animals " + f.animals.ToString("0.00") + ", " + f.kinds.Count + " kinds" + (f.birdsAway ? ", birds away" : "") : "none")
            };
            return string.Join("\n", lines);
        }

        // ---------------- The save ----------------

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                kinds = Kinds.Select(WildMath.Pack).ToList();
                pending = Pending.Select(WildMath.Pack).ToList();
            }
            Scribe_Collections.Look(ref kinds, "kinds", LookMode.Value);
            Scribe_Collections.Look(ref pending, "pending", LookMode.Value);
            Scribe_Values.Look(ref seasonKey, "seasonKey", -1);
            Scribe_Values.Look(ref land, "land");
            Scribe_Values.Look(ref landSince, "landSince", -1);
            Scribe_Values.Look(ref toldGreen, "toldGreen", -1);
            Scribe_Values.Look(ref toldBrown, "toldBrown", -1);
            Scribe_Values.Look(ref lastDeer, "lastDeer", -99999);
            Scribe_Values.Look(ref lastDrink, "lastDrink", -99999);
            Scribe_Values.Look(ref lastScavenge, "lastScavenge", -99999);
            Scribe_Values.Look(ref lastBold, "lastBold", -99999);
            Scribe_Values.Look(ref lastFire, "lastFire", -99999);
            Scribe_Values.Look(ref lastRemark, "lastRemark", -1);
            Scribe_Values.Look(ref birdsAway, "birdsAway", -1);
            Scribe_Values.Look(ref birdsBackTick, "birdsBackTick", -1);
            Scribe_Values.Look(ref birdsBackKind, "birdsBackKind");
            Scribe_Values.Look(ref hardFrom, "hardFrom", -1);
            Scribe_Values.Look(ref seasonRole, "seasonRole");
            Scribe_Values.Look(ref greenDays, "greenDays");
            Scribe_Values.Look(ref brownDays, "brownDays");
            Scribe_Values.Look(ref snowDays, "snowDays");
            Scribe_Values.Look(ref droughtDays, "droughtDays");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Kinds = (kinds ?? new List<string>()).Select(WildMath.Unpack).Where(k => k != null).Take(WildMath.MaxKinds).ToList();
                Pending = (pending ?? new List<string>()).Select(WildMath.UnpackPending).Where(p => p != null).Take(WildMath.MaxPending).ToList();
            }
            if (Scribe.mode == LoadSaveMode.Saving || Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                kinds = new List<string>();
                pending = new List<string>();
            }
        }
    }

    /// <summary>
    /// The wild animals as the wild's passes read them (Nature/Wild*.cs): which kinds count, their class, the birds, who is
    /// free to be moved (wild, up and about, in nobody's story), the way in from an edge, an arrival from beyond the map, the
    /// colony's water, and the colony's hunter.
    /// </summary>
    public static class WildLife
    {
        private static readonly Dictionary<PawnKindDef, WildClass> classes = new Dictionary<PawnKindDef, WildClass>();
        private static readonly Dictionary<PawnKindDef, bool> birds = new Dictionary<PawnKindDef, bool>();

        /// <summary>A kind the wild follows: an animal, not an insect, a dryad, a thing of the dark or a Pokémon PokéWorld keeps from the wild.</summary>
        public static bool KindOk(PawnKindDef k)
        {
            var r = k?.race?.race;
            if (r == null || !r.Animal || r.Humanlike || r.Insect || r.Dryad || r.IsAnomalyEntity) return false;
            return !PokeWorldLink.IsPokemon(k) || PokeWorldLink.Allows(k);
        }

        public static WildClass ClassOf(PawnKindDef k)
        {
            if (k?.race?.race == null) return WildClass.Grazer;
            if (classes.TryGetValue(k, out var c)) return c;
            c = WildMath.ClassOf(PetHunts.Judge(k.race).level, k.RaceProps.baseBodySize);
            classes[k] = c;
            return c;
        }

        /// <summary>A bird: a bird's body or one that flies, small (no emu or ostrich).</summary>
        public static bool Bird(PawnKindDef k)
        {
            var r = k?.race?.race;
            if (r == null) return false;
            if (birds.TryGetValue(k, out bool b)) return b;
            string body = r.body?.defName ?? "";
            b = r.baseBodySize <= WildMath.BirdMaxBody && (body.IndexOf("Bird", StringComparison.OrdinalIgnoreCase) >= 0 || r.canFlyIntoMap || r.canLeaveMapFlying
                                                        || r.flightStartChanceOnJobStart > 0f);
            birds[k] = b;
            return b;
        }

        /// <summary>A grazer that browses: eats plants, hunts nothing, a deer's size give or take.</summary>
        public static bool Grazer(PawnKindDef k) =>
            k?.race?.race != null && ClassOf(k) == WildClass.Grazer && k.RaceProps.Eats(FoodTypeFlags.Plant) && k.RaceProps.baseBodySize <= 2.6f;

        /// <summary>Wild and up: no faction, an animal of a kind followed, spawned, not down, not in a rage.</summary>
        public static bool Wild(Pawn p) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && p.Faction == null && p.RaceProps?.Animal == true && !p.InMentalState && KindOk(p.kindDef);

        /// <summary>Wild, up, and free to be sent somewhere: in no group, not leaving already, in nobody's story (an alpha, a nemesis, the colony's beast, a named one).</summary>
        public static bool Free(Pawn p) =>
            Wild(p) && p.GetLord() == null && p.mindState != null && p.mindState.exitMapAfterTick < 0 && !PackAlphas.Storied(p) && !SacredAnimals.HeldSacred(p);

        /// <summary>The wild animals on the map now, read once.</summary>
        public static List<Pawn> On(Map map) => map.mapPawns.AllPawnsSpawned.Where(Wild).ToList();

        /// <summary>A way in at an edge, near <paramref name="near"/> where given.</summary>
        public static bool Edge(Map map, IntVec3 near, out IntVec3 cell)
        {
            if (near.IsValid && CellFinder.TryFindRandomEdgeCellNearWith(near, 40f, map, c => c.Standable(map) && !c.Fogged(map) && map.reachability.CanReachColony(c), out cell))
                return true;
            return RCellFinder.TryFindRandomPawnEntryCell(out cell, map, CellFinder.EdgeRoadChance_Animal);
        }

        /// <summary>Some of a kind come onto the land from beyond it at an edge (an arrival, never a birth).</summary>
        public static List<Pawn> Arrive(Map map, PawnKindDef kind, int count, IntVec3 at)
        {
            var list = new List<Pawn>();
            if (kind == null || count <= 0 || !at.IsValid) return list;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null, PawnGenerationContext.NonPlayer, map.Tile));
                    GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(at, map, 6), map, Rot4.Random);
                    list.Add(p);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the wild: an arrival", e);
            }
            return list;
        }

        /// <summary>
        /// The land's own kinds that suit the season now, by a test, each with its share of what the land's spawner would bring of
        /// them (WildMath.SpawnShare: PokéWorld's slider first, as its spawner picks; times its number).
        /// </summary>
        public static List<(PawnKindDef kind, float weight)> LandKinds(Map map, Func<PawnKindDef, bool> test, bool coastal = false)
        {
            var book = WildBook.Of(map);
            var raw = new List<(PawnKindDef, float)>();
            var seen = new HashSet<PawnKindDef>();
            foreach (var b in map.Biomes)
                foreach (var k in BiomeAnimals.Of(b))
                {
                    if (k == null || !seen.Add(k) || !KindOk(k) || !test(k)) continue;
                    if (!map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(k.race)) continue;
                    float w = WildBook.LandWeight(map, k, coastal);
                    if (w > 0f) raw.Add((k, w));
                }
            var list = new List<(PawnKindDef, float)>();
            foreach (var kv in Shares(raw))
            {
                float w = kv.Value;
                if (w <= 0f) continue;
                var wk = book?.KindOf(kv.Key);
                if (wk != null && WildBook.NumbersOn) w *= wk.number;
                list.Add((kv.Key, w));
            }
            return list;
        }

        private static readonly Dictionary<(PawnKindDef, LandRole), bool> roles = new Dictionary<(PawnKindDef, LandRole), bool>();

        /// <summary>The kind fits one of the parts the land's events ask for (LandRolesMath.Fits: a deer of the rut, an animal of the shore, a bird of the fields, a bear).</summary>
        public static bool Role(PawnKindDef k, LandRole role)
        {
            var r = k?.race?.race;
            if (r == null || !KindOk(k)) return false;
            if (roles.TryGetValue((k, role), out bool fits)) return fits;
            var a = new LandAnimal
            {
                defName = k.defName,
                label = k.label ?? k.race.label,
                body = r.body?.defName,
                size = r.baseBodySize,
                predator = r.predator,
                eatsPlants = (r.foodType & (FoodTypeFlags.Plant | FoodTypeFlags.Tree | FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Seed)) != 0,
                eatsMeat = (r.foodType & FoodTypeFlags.Meat) != 0,
                flies = r.canFlyIntoMap || r.canLeaveMapFlying || r.flightStartChanceOnJobStart > 0f,
                water = r.waterSeeker
            };
            fits = LandRolesMath.Fits(a, role);
            roles[(k, role)] = fits;
            return fits;
        }

        /// <summary>
        /// One of the land's own kinds for a part (R1, docs/content-B3-proposals.md): those of <see cref="LandKinds"/> that fit the
        /// role (and <paramref name="also"/>, where given), picked by their share; with <paramref name="coastal"/> the land's coasts
        /// count too. Null when the land has none.
        /// </summary>
        public static PawnKindDef LandKind(Map map, LandRole role, bool coastal = false, Func<PawnKindDef, bool> also = null)
        {
            if (map == null) return null;
            var kinds = LandKinds(map, k => Role(k, role) && (also == null || also(k)), coastal);
            return kinds.Count == 0 ? null : kinds.RandomElementByWeight(x => x.weight).kind;
        }

        /// <summary>The old names for a part, those the game has loaded (and that pass <paramref name="also"/>), in their order.</summary>
        public static List<PawnKindDef> Named(IEnumerable<string> names, Func<PawnKindDef, bool> also = null)
        {
            var list = new List<PawnKindDef>();
            foreach (var n in names)
            {
                var def = DefDatabase<PawnKindDef>.GetNamedSilentFail(n);
                if (def?.race != null && (also == null || also(def))) list.Add(def);
            }
            return list;
        }

        /// <summary>
        /// Kinds with their weights turned into their share of what the game's spawner brings (WildMath.SpawnShare): with PokéWorld,
        /// its slider's share split between the Pokémon and the rest, each side by its weights; without it, the weights over their
        /// whole. In the kinds' own order.
        /// </summary>
        public static Dictionary<PawnKindDef, float> Shares(IEnumerable<(PawnKindDef kind, float weight)> kinds)
        {
            var list = new List<(PawnKindDef kind, float weight, bool pokemon)>();
            float pokemonSum = 0f, otherSum = 0f;
            foreach (var (k, w) in kinds)
            {
                if (k == null || w <= 0f) continue;
                bool p = PokeWorldLink.IsPokemon(k);
                if (p) pokemonSum += w;
                else otherSum += w;
                list.Add((k, w, p));
            }
            float share = pokemonSum > 0f ? PokeWorldLink.PokemonShare() : 0f;
            var d = new Dictionary<PawnKindDef, float>();
            foreach (var (k, w, p) in list) d[k] = WildMath.SpawnShare(w, p, share, pokemonSum, otherSum);
            return d;
        }

        /// <summary>The middle of the colony: its buildings', else its home area's.</summary>
        public static IntVec3 Colony(Map map) => CampSite.ColonyCenter(map);

        private static int waterDay = -1, waterMap = -1;
        private static IntVec3 water = IntVec3.Invalid;

        /// <summary>
        /// A dry cell beside the colony's water: of a few hundred cells sampled within reach of the colony, the water nearest it
        /// (shallow or moving water, marsh), then a standable cell next to it. Looked for once a day a map.
        /// </summary>
        public static IntVec3 Water(Map map, int today)
        {
            if (waterMap == map.uniqueID && waterDay == today) return water;
            waterMap = map.uniqueID;
            waterDay = today;
            water = IntVec3.Invalid;
            var mid = Colony(map);
            float best = float.MaxValue;
            for (int i = 0; i < WildMath.WaterSamples; i++)
            {
                var c = mid + (Rand.InsideUnitCircleVec3 * WildMath.WaterReach).ToIntVec3();
                if (!c.InBounds(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || !t.IsWater) continue;
                float d = c.DistanceToSquared(mid);
                if (d >= best) continue;
                foreach (var n in GenAdj.AdjacentCellsAround)
                {
                    var x = c + n;
                    if (!x.InBounds(map) || !x.Standable(map) || x.GetTerrain(map).IsWater || x.Fogged(map)) continue;
                    best = d;
                    water = x;
                    break;
                }
            }
            return water;
        }

        /// <summary>The colony's best hunter at home: up, grown, with an inner life; the one who hunts first, by their shooting.</summary>
        public static Pawn Hunter(Map map, Pawn rather = null)
        {
            if (rather != null && rather.Spawned && rather.Map == map && rather.RaceProps?.Humanlike == true && People.HasInnerLife(rather) && !rather.Downed) return rather;
            return map.mapPawns.FreeColonistsSpawned.Where(p => People.HasInnerLife(p) && !p.Downed && !p.InMentalState && !p.DevelopmentalStage.Juvenile())
                .OrderByDescending(p => p.workSettings != null && p.workSettings.EverWork && WorkTypeDefOf.Hunting != null && p.workSettings.WorkIsActive(WorkTypeDefOf.Hunting) ? 1 : 0)
                .ThenByDescending(p => p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0).FirstOrDefault();
        }

        public const string Pool = "Rimfolk_Wild_Pool_Said";

        /// <summary>A line from the wild's pool over someone's head (one sentence), with {PAWN} and {KIND} filled.</summary>
        public static bool Say(Pawn p, string tag, string kinds)
        {
            if (p == null || !p.Spawned) return false;
            string line = Flavor.FromPool(Pool, p, null, null, tag);
            if (line.NullOrEmpty()) return false;
            return Speech.Say(p, line.Formatted(p.Named("PAWN"), (kinds ?? "").Named("KIND")).Resolve());
        }

        /// <summary>Someone of the colony up and about who can see <paramref name="at"/> from within 30 cells, or null.</summary>
        public static Pawn Seer(Map map, IntVec3 at)
        {
            if (!at.IsValid) return null;
            return map.mapPawns.FreeColonistsSpawned.Where(p => People.HasInnerLife(p) && !p.Downed && !p.InMentalState && p.Awake() && p.Position.InHorDistOf(at, 30f)
                                                                 && GenSight.LineOfSight(p.Position, at, map, true))
                .OrderBy(p => p.Position.DistanceToSquared(at)).FirstOrDefault();
        }

        /// <summary>The middle of some pawns.</summary>
        public static IntVec3 Middle(IList<Pawn> pawns)
        {
            if (pawns == null || pawns.Count == 0) return IntVec3.Invalid;
            int x = 0, z = 0;
            foreach (var p in pawns)
            {
                x += p.Position.x;
                z += p.Position.z;
            }
            return new IntVec3(x / pawns.Count, 0, z / pawns.Count);
        }

        /// <summary>A kind's name for many of it ("hares").</summary>
        public static string Many(PawnKindDef k) => k?.GetLabelPlural() ?? "";
    }
}
