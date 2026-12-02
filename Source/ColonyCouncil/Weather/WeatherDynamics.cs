using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Weather that changes like weather, in the game (the arithmetic is in WeatherDynamicsMath, checked over every land
    /// and combination in Tools/Tests). The game still chooses each next weather when one ends, from the biome's own
    /// weathers and weights (Seasonal Weather's by season, other mods' too); this only weighs them as the land and the
    /// last days make likely (<see cref="Patch_WeatherChoice"/>): spells that hold and break, one weather following
    /// another, Rimfolk's events and the conditions on the map, the year's lean, and seasons where nothing else gives the
    /// land any. Together the ordinary weathers keep the chance they had, so the special ones (a double rainbow, blood
    /// rain, acid smog) and anything an event forces are left as they are.
    ///
    /// The weather also moves the outdoor temperature a few degrees (<see cref="Patch_WeatherTemperature"/>, eased in
    /// every 250 ticks), a morning fog burns off by late morning (<see cref="Patch_WeatherStarted"/>), and someone who
    /// reads the weather says what's coming a few hours before it does; what comes is then held to unless it can no
    /// longer come (<see cref="Patch_WeatherForecastHeld"/>), and the forecast is right as often as they're good at it.
    /// Nobody foretells the weather while someone whose body sets it is on the map (<see cref="WeatherMakerOn"/>).
    ///
    /// Only on home maps with weather of their own (not a pocket map or open space). Nothing new is put on the map: the
    /// state is in the map's <see cref="WeatherBook"/>, and only the forecast and the events' pulls are saved.
    /// </summary>
    public static class WeatherDynamics
    {
        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public static bool ChoiceOn => RimfolkPatches.On && (S?.dynamicWeather ?? true);
        public static bool TemperatureOn => RimfolkPatches.On && (S?.weatherTemperature ?? true);
        public static bool ForecastOn => RimfolkPatches.On && (S?.weatherForecast ?? true);

        /// <summary>Weather stations from other mods: with one, a forecast is nearly always right (Stormproof, Weather Control).</summary>
        private static readonly string[] Stations = { "Stormproof_WeatherForecaster", "NCWC_WeatherStation", "NCWC_WindSock", "Rimfolk_StormglassRod" };

        /// <summary>A forecast is made this many hours before the weather is due to change, at most and at least.</summary>
        private const int ForecastFromHours = 8, ForecastToHours = 2;

        private static readonly AccessTools.FieldRef<WeatherDecider, Map> MapOf = AccessTools.FieldRefAccess<WeatherDecider, Map>("map");
        private static readonly AccessTools.FieldRef<WeatherDecider, int> DurationOf = AccessTools.FieldRefAccess<WeatherDecider, int>("curWeatherDuration");
        private static readonly MethodInfo ChooseMethod = AccessTools.Method(typeof(WeatherDecider), "ChooseNextWeather");
        private static readonly MethodInfo CommonalityMethod = AccessTools.Method(typeof(WeatherDecider), "CurrentWeatherCommonality");

        /// <summary>What the weather dynamics keep for one home map (in its WeatherBook).</summary>
        public sealed class State
        {
            // Saved: the forecast, and the events' pulls on the weather ("rain:1.8:tick until").
            public List<string> pulls = new List<string>();
            /// <summary>The weather that comes next (held to), what was said would, who said it, the weather it was said in and when that began.</summary>
            public string pin, said, during;
            public Pawn by;
            public int forecastStart = -1;

            // Not saved: the land, the factors for the weather being chosen now, the temperature's lean, a day of hours.
            public BiomeWeather land;
            public int landDay = -1;
            public int factorsTick = -1;
            public readonly Dictionary<WeatherDef, float> factors = new Dictionary<WeatherDef, float>();
            public float offset;
            public readonly float[] hourTemps = new float[24];
            public int hoursSeen;
            /// <summary>Who got the last forecast wrong, to own up to it if in view.</summary>
            public Pawn missedBy;

            public void Expose()
            {
                // Whoever made the forecast is gone from the world (discarded): not saved by reference.
                if (Scribe.mode == LoadSaveMode.Saving && by != null && by.Discarded) by = null;
                Scribe_Collections.Look(ref pulls, "weatherPulls", LookMode.Value);
                Scribe_Values.Look(ref pin, "forecastPin");
                Scribe_Values.Look(ref said, "forecastSaid");
                Scribe_Values.Look(ref during, "forecastDuring");
                Scribe_References.Look(ref by, "forecastBy");
                Scribe_Values.Look(ref forecastStart, "forecastStart", -1);
                if (Scribe.mode == LoadSaveMode.PostLoadInit) pulls = pulls ?? new List<string>();
            }
        }

        /// <summary>The maps it works on: home maps with weather of their own.</summary>
        public static bool Applies(Map map) =>
            map != null && !map.Disposed && map.IsPlayerHome && !map.IsPocketMap && !(map.Biome?.inVacuum ?? false)
            && map.weatherManager != null && map.weatherDecider != null && map.TileInfo != null;

        // ---------------- What a weather is ----------------

        private static readonly Dictionary<WeatherDef, WeatherKind> kinds = new Dictionary<WeatherDef, WeatherKind>();

        public static WeatherKind KindOf(WeatherDef w)
        {
            if (w == null) return WeatherKind.Clear;
            if (kinds.TryGetValue(w, out var k)) return k;
            k = WeatherDynamicsMath.KindOf(TraitsOf(w));
            kinds[w] = k;
            return k;
        }

        /// <summary>
        /// A weather's traits from its def: lightning makes a storm (a sandstorm without it is dust), a fog overlay fog,
        /// sand dust, Odyssey's torrential rain a downpour; special as <see cref="WeatherDynamicsMath.Special"/> reads it
        /// (a double rainbow, one that poisons, one a monolith brings, one with a mood of its own, a very bad one that isn't
        /// a storm). The game's soaking wet under rain is no mood of its own: read as one, every rain of the game's was
        /// special and left out of everything here (the review of the weather, 2 December 2026).
        /// </summary>
        private static WeatherTraits TraitsOf(WeatherDef w)
        {
            string n = w.defName.ToLowerInvariant();
            bool lightning = w.eventMakers?.Any(e => e?.eventClass != null && e.eventClass.Name.IndexOf("Lightning", StringComparison.OrdinalIgnoreCase) >= 0) ?? false;
            bool fogOverlay = w.overlayClasses?.Any(t => t != null && t.Name.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0) ?? false;
            bool dust = w.sandRate > 0f || n.Contains("dust") || n.Contains("sand");
            return new WeatherTraits
            {
                rainRate = w.rainRate,
                snowRate = w.snowRate,
                storm = lightning || Flavor.IsStorm(w) && !dust,
                fog = fogOverlay || n.Contains("fog"),
                windy = n.Contains("wind") || (w.windSpeedFactor >= 2.5f && w.rainRate < 0.1f && w.snowRate < 0.05f),
                cloudy = n.Contains("cloud") || n.Contains("overcast"),
                dust = dust,
                torrent = WeatherDynamicsMath.Torrential(w.defName, w.workerClass?.Name, w.overlayClasses?.Where(t => t != null).Select(t => t.Name)),
                special = WeatherDynamicsMath.Special(w.defName, w.weatherThought?.defName, w.favorability == Favorability.VeryGood, w.favorability == Favorability.VeryBad,
                    w.doToxicBuildup, w.minMonolithLevel > 0, lightning)
            };
        }

        // ---------------- The land ----------------

        /// <summary>The land as its weather goes, worked out once a day: the tile's rain and months, the biome's weathers, open water.</summary>
        private static BiomeWeather Land(Map map, State st)
        {
            int day = GenDate.DaysPassed;
            if (st.landDay == day) return st.land;
            st.landDay = day;
            var b = new BiomeWeather { rainfall = map.TileInfo.rainfall };
            float lo = 999f, hi = -999f;
            for (int t = 0; t < 12; t++)
            {
                float v = SeasonUtil.TwelfthTemp(map, (Twelfth)t);
                lo = Mathf.Min(lo, v);
                hi = Mathf.Max(hi, v);
            }
            b.coldest = lo;
            b.warmest = hi;
            // Seasonal Weather swaps the biome's weathers by season: its four lists together are the land's weather.
            var ext = map.Biome.modExtensions?.FirstOrDefault(e => e != null && e.GetType().FullName == "SeasonalWeather.SeasonalWeatherExtension");
            b.seasonsShaped = ext != null;
            var lists = new List<List<WeatherCommonalityRecord>>();
            if (ext != null)
                foreach (string f in new[] { "spring", "summer", "fall", "winter" })
                    if (AccessTools.Field(ext.GetType(), f)?.GetValue(ext) is List<WeatherCommonalityRecord> l) lists.Add(l);
            if (lists.Count == 0 && map.Biome.baseWeatherCommonalities != null) lists.Add(map.Biome.baseWeatherCommonalities);
            float wet = 0f, all = 0f;
            foreach (var list in lists)
                foreach (var r in list)
                {
                    if (r?.weather == null) continue;
                    all += r.commonality;
                    if (WeatherDynamicsMath.Wet(KindOf(r.weather))) wet += r.commonality;
                }
            b.wetShare = all > 0f ? wet / all : 0f;
            // Open water: a look at every fourth cell each way.
            int water = 0, seen = 0;
            for (int x = 0; x < map.Size.x; x += 4)
                for (int z = 0; z < map.Size.z; z += 4)
                {
                    seen++;
                    if (map.terrainGrid.TerrainAt(new IntVec3(x, 0, z))?.IsWater ?? false) water++;
                }
            b.water = seen > 0 && water >= seen * 0.08f;
            st.land = b;
            return b;
        }

        private static int Seed(Map map) => map.Tile.tileId;

        /// <summary>The land as its weather goes, for the land's climate (Weather/LandClimate.cs).</summary>
        internal static BiomeWeather LandOf(Map map)
        {
            var book = WeatherBook.Of(map);
            return book == null || map?.TileInfo == null ? default : Land(map, book.dyn);
        }

        /// <summary>Every weather the land's own lists hold: the biome's, and Seasonal Weather's four seasons' where it gives them.</summary>
        internal static List<WeatherDef> LandWeathers(Map map)
        {
            var list = new List<WeatherDef>();
            var biome = map?.Biome;
            if (biome == null) return list;
            if (biome.baseWeatherCommonalities != null)
                foreach (var r in biome.baseWeatherCommonalities)
                    if (r?.weather != null && r.commonality > 0f && !list.Contains(r.weather)) list.Add(r.weather);
            var ext = biome.modExtensions?.FirstOrDefault(e => e != null && e.GetType().FullName == "SeasonalWeather.SeasonalWeatherExtension");
            if (ext != null)
                foreach (string f in new[] { "spring", "summer", "fall", "winter" })
                    if (AccessTools.Field(ext.GetType(), f)?.GetValue(ext) is List<WeatherCommonalityRecord> l)
                        foreach (var r in l)
                            if (r?.weather != null && r.commonality > 0f && !list.Contains(r.weather)) list.Add(r.weather);
            return list;
        }

        // ---------------- The weather as it stands ----------------

        private static WeatherNow Now(Map map, WeatherBook book, BiomeWeather b)
        {
            var st = book.dyn;
            var n = WeatherNow.Calm;
            n.current = KindOf(map.weatherManager.curWeather);
            WeatherMath.RunsWithToday(book.DaysBefore, book.Today, out n.wetRun, out n.dryRun, out n.snowRun);
            n.hour = GenLocalDate.HourOfDay(map);
            n.quadrum = GenLocalDate.DayOfYear(map) / WeatherMath.QuarterDays;
            n.season = (int)GenLocalDate.Season(map);
            n.temp = map.mapTemperature.OutdoorTemp - st.offset;
            n.tempFall = TempFall(st, n.temp);
            n.seed = Seed(map);
            n.yearWet = WeatherDynamicsMath.YearOf(n.seed, GenLocalDate.Year(map), b).wet;
            Conditions(map, ref n);
            int now = Find.TickManager.TicksGame;
            foreach (var p in st.pulls)
                if (Pull(p, out string kind, out float factor, out int until) && until > now) WeatherDynamicsMath.AddPull(ref n, kind, factor);
            // The season's character, the drift's wetness and once in a lifetime (Weather/LandClimate.cs).
            LandClimate.WeatherLean(map, book, ref n);
            return n;
        }

        /// <summary>
        /// How much colder it is than about this time yesterday (a cold front), once a day of hours has been seen: the
        /// next hour's slot, written 23 hours ago (this hour's may already hold today's).
        /// </summary>
        private static float TempFall(State st, float temp)
        {
            if (st.hoursSeen < 24) return 0f;
            float then = st.hourTemps[(Find.TickManager.TicksGame / GenDate.TicksPerHour + 1) % 24];
            return Mathf.Max(0f, then - temp);
        }

        /// <summary>
        /// What the conditions on the map ask of the weather: a heat wave or Stormproof's heat dome clear skies and less
        /// rain, a cold snap or its polar front clear skies, Rimfolk's warm spell the same; any drought (the game's,
        /// Vanilla Events Expanded's, or the region's) less rain and never more; the region's hard winter more snow, its
        /// floods more rain.
        /// </summary>
        private static void Conditions(Map map, ref WeatherNow n)
        {
            foreach (var c in map.gameConditionManager.ActiveConditions) Fold(c.def, ref n);
            var world = Find.World?.gameConditionManager?.ActiveConditions;
            if (world != null)
                foreach (var c in world)
                    if (c.CanApplyOnMap(map)) Fold(c.def, ref n);
            var ws = WorldSituations.Instance;
            if (ws == null) return;
            foreach (var s in ws.Running)
                switch (s.def?.defName)
                {
                    case "Council_WS_Drought":
                        n.drought = true;
                        n.eventRain *= 0.6f;
                        break;
                    case "Council_WS_HardWinter":
                        n.eventSnow *= 1.3f;
                        break;
                    case "Council_WS_Flood":
                        n.eventRain *= 1.3f;
                        break;
                }
        }

        private static void Fold(GameConditionDef d, ref WeatherNow n)
        {
            if (d == null) return;
            if (d == GameConditionDefOf.HeatWave || WeatherMods.HeatLike(d))
            {
                n.eventClear *= 1.3f;
                n.eventRain *= 0.8f;
            }
            else if (d == GameConditionDefOf.ColdSnap || WeatherMods.ColdLike(d)) n.eventClear *= 1.2f;
            else if (d.defName == "Council_WarmSpell")
            {
                n.eventClear *= 1.3f;
                n.eventRain *= 0.9f;
            }
            if (d.defName.IndexOf("Drought", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                n.drought = true;
                n.eventRain *= 0.7f;
            }
        }

        // ---------------- The next weather ----------------

        /// <summary>The factor on a weather's weight as the game chooses the next one on this map (1 off home maps).</summary>
        public static float FactorFor(WeatherDecider wd, WeatherDef w) => FactorFor(MapOf(wd), w);

        public static float FactorFor(Map map, WeatherDef w)
        {
            if (w == null || !Applies(map)) return 1f;
            var book = WeatherBook.Of(map);
            if (book == null) return 1f;
            var st = book.dyn;
            int tick = Find.TickManager.TicksGame;
            if (st.factorsTick != tick) Share(map, book, tick);
            return st.factors.TryGetValue(w, out float f) ? f : 1f;
        }

        /// <summary>
        /// The factors for every weather the game chooses among on this map (its own list: the biome's, and Odyssey's tile
        /// weathers with it), worked out once for the choice being made. Each is weighed as the game weighs it now (the
        /// rain held off, fifteen times the rain on a big fire, the conditions' factors, the warmth), so together the
        /// ordinary weathers keep the very chance the game gives them; while they are worked out the factors are empty, so
        /// the game's own weights come back unchanged.
        /// </summary>
        private static void Share(Map map, WeatherBook book, int tick)
        {
            var st = book.dyn;
            st.factorsTick = tick;
            st.factors.Clear();
            var list = Choices(map);
            if (list.Count == 0) return;
            var b = Land(map, st);
            var n = Now(map, book, b);
            var wd = map.weatherDecider;
            var ks = new WeatherKind[list.Count];
            var ws = new float[list.Count];
            var fs = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                ks[i] = KindOf(list[i]);
                ws[i] = Commonality(wd, list[i]);
            }
            WeatherDynamicsMath.Shared(ks, ws, n, b, fs);
            for (int i = 0; i < list.Count; i++) st.factors[list[i]] = fs[i];
        }

        /// <summary>The weathers the game chooses among on this map, each once (its WeatherCommonalities; the biome's list if that can't be read).</summary>
        private static List<WeatherDef> Choices(Map map)
        {
            var list = new List<WeatherDef>();
            try
            {
                var records = map.weatherDecider?.WeatherCommonalities;
                if (records != null)
                    foreach (var r in records)
                        if (r?.weather != null && !list.Contains(r.weather)) list.Add(r.weather);
            }
            catch (Exception e)
            {
                list.Clear();
                CouncilLog.ErrorOnce("weather choice: the game's list", e);
            }
            if (list.Count == 0 && map.Biome?.baseWeatherCommonalities != null)
                foreach (var r in map.Biome.baseWeatherCommonalities)
                    if (r?.weather != null && !list.Contains(r.weather)) list.Add(r.weather);
            return list;
        }

        // ---------------- The temperature ----------------

        /// <summary>
        /// The weather's push on this map's outdoor temperature now (°C), with the land's climate's (the season's character,
        /// once in a lifetime, the drift: Weather/LandClimate.cs), which eases back to nothing once switched off.
        /// </summary>
        public static float OffsetOf(Map map)
        {
            var book = WeatherBook.Of(map);
            if (book == null) return 0f;
            return (TemperatureOn ? book.dyn.offset : 0f) + book.clim.climate;
        }

        /// <summary>
        /// The weather's push on this map's outdoor temperature for each hour ahead (°C), for the fields' forecast
        /// (Fields/FieldWeather.cs): the push now, eased as <see cref="Rare"/> eases it toward what the weather now makes
        /// it for as long as the weather is expected to hold, then toward this year's lean alone (the next weather isn't
        /// known; the fields' margin takes a colder night). <paramref name="raw"/> is each hour's temperature without the
        /// push, <paramref name="glow"/> the sun's light then.
        /// </summary>
        public static float[] PushAhead(Map map, float[] raw, float[] glow)
        {
            int n = raw?.Length ?? 0;
            var push = new float[n];
            var book = WeatherBook.Of(map);
            var st = book?.dyn;
            if (st == null || n == 0) return push;
            // The land's climate holds over the hours ahead (it moves over half a day at the least, at a season's turn).
            float climate = book.clim.climate;
            float cur = st.offset;
            bool on = TemperatureOn && Applies(map);
            var b = default(BiomeWeather);
            var kind = WeatherKind.Clear;
            float rain = 0f, snow = 0f, year = 0f;
            int hold = 0;
            if (on)
            {
                b = Land(map, st);
                var wm = map.weatherManager;
                kind = KindOf(wm.curWeather);
                rain = wm.RainRate;
                snow = map.snowGrid.TotalDepth / Mathf.Max(1, map.Area);
                year = WeatherDynamicsMath.YearOf(Seed(map), GenLocalDate.Year(map), b).temp;
                hold = Mathf.Max(0, DurationOf(map.weatherDecider) - wm.curWeatherAge) / GenDate.TicksPerHour;
            }
            push[0] = cur + climate;
            for (int h = 1; h < n; h++)
            {
                float sun = glow != null && h < glow.Length ? glow[h] : 0.5f;
                float target = !on ? 0f : h <= hold ? WeatherDynamicsMath.TempTarget(kind, rain, sun < 0.3f, sun, b, snow, raw[h] + climate, year) : year;
                cur = FieldWeatherMath.EaseHour(cur, target);
                push[h] = cur + climate;
            }
            return push;
        }

        /// <summary>Every 250 ticks: the temperature eased toward what the weather makes it.</summary>
        public static void Rare(Map map, WeatherBook book)
        {
            var st = book.dyn;
            float target = 0f;
            if (TemperatureOn && Applies(map))
            {
                var b = Land(map, st);
                var wm = map.weatherManager;
                float glow = GenCelestial.CurCelestialSunGlow(map);
                float snow = map.snowGrid.TotalDepth / Mathf.Max(1, map.Area);
                float raw = map.mapTemperature.OutdoorTemp - st.offset;
                float year = WeatherDynamicsMath.YearOf(Seed(map), GenLocalDate.Year(map), b).temp;
                target = WeatherDynamicsMath.TempTarget(KindOf(wm.curWeather), wm.RainRate, glow < 0.3f, glow, b, snow, raw, year);
            }
            st.offset = WeatherDynamicsMath.Ease(st.offset, target);
            if (target == 0f && Mathf.Abs(st.offset) < 0.02f) st.offset = 0f;
        }

        // ---------------- Once an hour: the day's hours, the forecast ----------------

        public static void Hourly(Map map, WeatherBook book)
        {
            var st = book.dyn;
            int now = Find.TickManager.TicksGame;
            st.hourTemps[now / GenDate.TicksPerHour % 24] = map.mapTemperature.OutdoorTemp - st.offset;
            st.hoursSeen++;
            st.pulls.RemoveAll(p => !Pull(p, out _, out _, out int until) || until <= now);
            // The one who foretold it died or is gone from the world: nobody expects it any more (the weather foretold still comes).
            if (st.by != null && (st.by.Dead || st.by.Discarded))
            {
                st.by = null;
                st.said = null;
            }
            // Whoever got the last forecast wrong owns up to it now and then.
            if (st.missedBy != null)
            {
                var p = st.missedBy;
                st.missedBy = null;
                if (p.Spawned && p.Map == map && Rand.Chance(0.5f)) WeatherTalk.SayBy(p, "Council_Pool_SayForecastWrong");
            }
            if (ForecastOn && Applies(map)) Forecast(map, book, now);
        }

        private static void Forecast(Map map, WeatherBook book, int now)
        {
            var st = book.dyn;
            var wd = map.weatherDecider;
            var wm = map.weatherManager;
            // Someone on the map whose body sets the weather: what the sky would do won't come, so nobody foretells it,
            // and a forecast already made is let go.
            if (WeatherMakerOn(map))
            {
                st.pin = null;
                st.said = null;
                st.by = null;
                return;
            }
            if (st.pin != null || wm.curWeather == null || wd.ForcedWeather != null || TutorSystem.TutorialMode) return;
            int start = now - wm.curWeatherAge;
            if (st.forecastStart == start) return;
            int left = DurationOf(wd) - wm.curWeatherAge;
            if (left > ForecastFromHours * GenDate.TicksPerHour || left < ForecastToHours * GenDate.TicksPerHour) return;
            st.forecastStart = start;
            var by = BestReader(map, out float accuracy);
            if (by == null || ChooseMethod == null) return;
            // What comes next is rolled now, by the game's own choice, and held to; the forecast is right or not.
            var next = ChooseMethod.Invoke(wd, null) as WeatherDef;
            if (next == null || KindOf(next) == WeatherKind.Special) return;
            var said = next;
            if (!Rand.Chance(accuracy))
            {
                // Wrong: another weather that could come now, of another kind, by the game's own weights.
                var weights = Choices(map).Where(w => Group(KindOf(w)) != Group(KindOf(next)) && KindOf(w) != WeatherKind.Special)
                    .Select(w => (w, c: Commonality(wd, w))).Where(x => x.c > 0f).ToList();
                if (weights.Count > 0) said = weights.RandomElementByWeight(x => x.c).w;
            }
            st.pin = next.defName;
            st.said = Group(KindOf(said));
            st.during = wm.curWeather.defName;
            st.by = by;
            WeatherTalk.SayBy(by, PoolFor(st.said));
        }

        /// <summary>
        /// The colonist at home who reads the weather best (Plants 6, or 3 for an older hand; anyone with a weather station;
        /// one the Stormglass Conclave taught first), and how often their forecast comes true; null when nobody reads it.
        /// The season's forecast asks the same one (Weather/LandClimate.cs).
        /// </summary>
        internal static Pawn BestReader(Map map, out float accuracy)
        {
            accuracy = 0f;
            bool station = Station(map);
            Pawn by = null;
            int plants = 0;
            float age = 0f;
            foreach (var p in ColonyCalendar.AtHome(map))
            {
                if (p.Downed || p.DevelopmentalStage.Baby() || p.skills == null) continue;
                var skill = p.skills.GetSkill(SkillDefOf.Plants);
                int level = skill == null || skill.TotallyDisabled ? 0 : skill.Level;
                float a = Flavor.HumanAge(p);
                // Taught to read the glass by the Stormglass Conclave (Peoples/PeoplesE.cs): a weather-reader, and the first asked.
                bool glass = HappeningWorker_GlassLesson.IsTaught(p);
                if (glass && !station) level += 20;
                if (!WeatherDynamicsMath.ReadsWeather(level, a, station)) continue;
                if (by == null || level > plants || (level == plants && a > age))
                {
                    by = p;
                    plants = level;
                    age = a;
                }
            }
            if (by == null) return null;
            bool taught = HappeningWorker_GlassLesson.IsTaught(by);
            accuracy = WeatherDynamicsMath.ForecastAccuracy(taught && !station ? Mathf.Max(0, plants - 20) : plants, age, station);
            if (taught && !station) accuracy = PeoplesEMath.Taught(accuracy);
            return by;
        }

        /// <summary>A forecast made is let go (the land's climate brought a weather of its own): nobody is held to it.</summary>
        internal static void ForgetForecast(Map map)
        {
            var st = WeatherBook.Of(map)?.dyn;
            if (st == null) return;
            st.pin = null;
            st.said = null;
            st.by = null;
        }

        /// <summary>How long the weather now lasts from now on (ticks), for a weather brought (Weather/LandClimate.cs).</summary>
        internal static void SetDuration(Map map, int ticks)
        {
            if (map?.weatherDecider == null || map.weatherManager == null) return;
            DurationOf(map.weatherDecider) = map.weatherManager.curWeatherAge + ticks;
        }

        /// <summary>
        /// Someone on the map (a colonist, a visitor, a raider, an animal) carries the Vanilla Expanded Framework's
        /// weather-changing hediff (Alpha Genes' rainmaker, snow maker, fogger and the like), which sets the map's weather
        /// whatever the sky would do. Matched by type name; without the framework it's never there.
        /// </summary>
        public static bool WeatherMakerOn(Map map)
        {
            var pawns = map?.mapPawns?.AllPawnsSpawned;
            if (pawns == null) return false;
            foreach (var p in pawns)
            {
                var hediffs = p?.health?.hediffSet?.hediffs;
                if (hediffs == null) continue;
                foreach (var h in hediffs)
                {
                    if (!(h is HediffWithComps hc) || hc.comps == null) continue;
                    foreach (var c in hc.comps)
                        if (c != null && c.GetType().Name == "HediffComp_ChangeWeather") return true;
                }
            }
            return false;
        }

        private static string PoolFor(string said)
        {
            switch (said)
            {
                case "Rain": return "Council_Pool_SayForecastRain";
                case "Storm": return "Council_Pool_SayForecastStorm";
                case "Snow": return "Council_Pool_SayForecastSnow";
                case "Fog": return "Council_Pool_SayForecastFog";
                case "Cloud": return "Council_Pool_SayForecastCloud";
                case "Wind": return "Council_Pool_SayForecastWind";
                case "Dust": return "Council_Pool_SayForecastDust";
                default: return "Council_Pool_SayForecastClear";
            }
        }

        private static float Commonality(WeatherDecider wd, WeatherDef w)
        {
            if (CommonalityMethod == null) return 0f;
            return CommonalityMethod.Invoke(wd, new object[] { w }) is float f ? f : 0f;
        }

        /// <summary>What a forecast says, by kind: Rain, Storm, Snow, Fog, Clear, Cloud, Wind or Dust.</summary>
        public static string Group(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Rain:
                case WeatherKind.Downpour: return "Rain";
                case WeatherKind.Storm:
                case WeatherKind.DryStorm: return "Storm";
                case WeatherKind.Snow: return "Snow";
                case WeatherKind.Fog: return "Fog";
                case WeatherKind.Cloudy: return "Cloud";
                case WeatherKind.Windy: return "Wind";
                case WeatherKind.Dust: return "Dust";
                default: return "Clear";
            }
        }

        private static bool Station(Map map)
        {
            foreach (var b in map.listerBuildings.allBuildingsColonist)
                if (Array.IndexOf(Stations, b.def.defName) >= 0 && (b.TryGetComp<CompPowerTrader>()?.PowerOn ?? true)) return true;
            return false;
        }

        /// <summary>The weather that was foretold, as the game is about to choose the next one: null when there's none, or it can't come now.</summary>
        public static WeatherDef Held(WeatherDecider wd)
        {
            var map = MapOf(wd);
            var book = WeatherBook.Of(map);
            if (book == null || book.dyn.pin == null) return null;
            var st = book.dyn;
            string pin = st.pin;
            st.pin = null;
            if (!Applies(map) || wd.ForcedWeather != null || TutorSystem.TutorialMode || map.weatherManager.curWeather?.defName != st.during) return null;
            var w = DefDatabase<WeatherDef>.GetNamedSilentFail(pin);
            return w != null && Commonality(wd, w) > 0f ? w : null;
        }

        /// <summary>
        /// What the weather does next on <paramref name="map"/> when it is due to change within <paramref name="within"/> ticks
        /// (<paramref name="left"/>: how soon), with the forecast's setting on: the weather already foretold, else the game's
        /// own choice rolled now and held to as a forecast is (Patch_WeatherForecastHeld). Null otherwise. For one who knows
        /// the weather before it turns (Bellwether's horn child: Gods/OnMap/OwnBellwether.cs), so what they say comes true.
        /// </summary>
        public static WeatherDef Foreseen(Map map, int within, out int left)
        {
            left = -1;
            if (map == null || !ForecastOn || !Applies(map) || ChooseMethod == null || WeatherMakerOn(map)) return null;
            var wd = map.weatherDecider;
            var wm = map.weatherManager;
            if (wm?.curWeather == null || wd.ForcedWeather != null || TutorSystem.TutorialMode) return null;
            var book = WeatherBook.Of(map);
            if (book == null) return null;
            left = DurationOf(wd) - wm.curWeatherAge;
            if (left <= 0 || left > within) return null;
            var st = book.dyn;
            if (st.pin == null)
            {
                var next = ChooseMethod.Invoke(wd, null) as WeatherDef;
                if (next == null || KindOf(next) == WeatherKind.Special) return null;
                st.pin = next.defName;
                st.during = wm.curWeather.defName;
                st.forecastStart = Find.TickManager.TicksGame - wm.curWeatherAge;
            }
            return DefDatabase<WeatherDef>.GetNamedSilentFail(st.pin);
        }

        /// <summary>The next weather has begun: a forecast came true or not, and a fog in the night or morning lifts by late morning.</summary>
        public static void Started(WeatherDecider wd)
        {
            var map = MapOf(wd);
            var book = WeatherBook.Of(map);
            if (book == null) return;
            var st = book.dyn;
            var cur = map.weatherManager?.curWeather;
            if (st.said != null)
            {
                if (cur != null && Group(KindOf(cur)) != st.said && st.by != null) st.missedBy = st.by;
                st.said = null;
                st.by = null;
                st.pin = null;
            }
            if (!ChoiceOn || cur == null || !Applies(map) || wd.ForcedWeather != null || KindOf(cur) != WeatherKind.Fog) return;
            int? ticks = WeatherDynamicsMath.FogTicks(GenLocalDate.HourOfDay(map), DurationOf(wd), Land(map, st));
            if (ticks.HasValue) DurationOf(wd) = Mathf.Max(GenDate.TicksPerHour, ticks.Value);
        }

        /// <summary>The Overview's line on the forecast ("Hector expects rain."), or null.</summary>
        public static string ForecastLine(WeatherBook book)
        {
            var st = book.dyn;
            if (!ForecastOn || st.pin == null || st.said == null || st.by == null) return null;
            return "CC_Overview_WeatherForecast".Translate(st.by.LabelShort, ("CC_Forecast_" + st.said).Translate().Resolve()).Resolve();
        }

        // ---------------- Events ----------------

        /// <summary>An event's pulls on the weather ("rain:1.8:5", its def's weatherAfter), from now for their days.</summary>
        public static void PullFor(Map map, List<string> pulls)
        {
            if (pulls.NullOrEmpty()) return;
            var book = WeatherBook.Of(map);
            if (book == null) return;
            int now = Find.TickManager.TicksGame;
            foreach (string s in pulls)
            {
                if (!WeatherDynamicsMath.TryParsePull(s, out string kind, out float factor, out float days)) continue;
                book.dyn.pulls.Add(kind + ":" + factor.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ":" + (now + Mathf.RoundToInt(days * GenDate.TicksPerDay)));
            }
            while (book.dyn.pulls.Count > WeatherDynamicsMath.MaxPulls) book.dyn.pulls.RemoveAt(0);
        }

        /// <summary>A kept pull: its kind, factor and the tick it lasts until.</summary>
        private static bool Pull(string s, out string kind, out float factor, out int until)
        {
            kind = null;
            factor = 1f;
            until = 0;
            var parts = s?.Split(':');
            if (parts == null || parts.Length != 3) return false;
            kind = parts[0];
            return float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out factor)
                   && int.TryParse(parts[2], out until);
        }
    }

    /// <summary>The game weighs the weathers it could choose next (Weather/WeatherDynamics.cs).</summary>
    [HarmonyPatch(typeof(WeatherDecider), "CurrentWeatherCommonality")]
    public static class Patch_WeatherChoice
    {
        public static void Postfix(WeatherDecider __instance, WeatherDef weather, ref float __result)
        {
            if (__result <= 0f || !WeatherDynamics.ChoiceOn) return;
            try
            {
                __result *= WeatherDynamics.FactorFor(__instance, weather);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather choice", e);
            }
        }
    }

    /// <summary>The weather foretold comes, if it still can (Weather/WeatherDynamics.cs).</summary>
    [HarmonyPatch(typeof(WeatherDecider), "ChooseNextWeather")]
    public static class Patch_WeatherForecastHeld
    {
        public static bool Prefix(WeatherDecider __instance, ref WeatherDef __result)
        {
            if (!WeatherDynamics.ForecastOn) return true;
            try
            {
                var w = WeatherDynamics.Held(__instance);
                if (w == null) return true;
                __result = w;
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather forecast", e);
                return true;
            }
        }
    }

    /// <summary>A new weather has begun (Weather/WeatherDynamics.cs).</summary>
    [HarmonyPatch(typeof(WeatherDecider), nameof(WeatherDecider.StartNextWeather))]
    public static class Patch_WeatherStarted
    {
        public static void Postfix(WeatherDecider __instance)
        {
            if (!RimfolkPatches.On) return;
            try
            {
                WeatherDynamics.Started(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather started", e);
            }
        }
    }

    /// <summary>The weather's push on a map's outdoor temperature (Weather/WeatherDynamics.cs).</summary>
    [HarmonyPatch(typeof(GameConditionManager), "AggregateTemperatureOffset")]
    public static class Patch_WeatherTemperature
    {
        public static void Postfix(GameConditionManager __instance, ref float __result)
        {
            var map = __instance.ownerMap;
            if (map == null || !RimfolkPatches.On) return;
            try
            {
                __result += WeatherDynamics.OffsetOf(map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("weather temperature", e);
            }
        }
    }
}
