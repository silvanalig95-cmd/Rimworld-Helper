using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The large portrait's effects outdoors (the player's pick of 5 December 2026): rain by its strength and the wind, with
    /// versions; the map's lightning flashing on the picture; snow from a few flakes to a sideways whiteout, with soft flakes
    /// close by; the mods' weathers drawn as what they are (hail, a hurricane, a petal storm, a rainbow, ash, psychic and
    /// healing rain, unnatural darkness); the air by season and hour (autumn leaves, spring petals and pollen, fireflies, moths
    /// at a light, dust in a dry wind); and the sky's light (cloud shadows, the low sun, moonlight, an aurora, an eclipse, a
    /// toxic sky, a heat wave's shimmer). Each has its versions, chosen for each person and each spell of weather or day, so no
    /// two portraits or days look alike (the player: "a bunch of different variants, at least, like a handful at the very
    /// least"), and each comes and goes as it would (the player: "each of these effects could have, so to say, a appearing
    /// and disappearing animation"): falling things thin out and the last of them fall out of the picture, new ones come in
    /// from the top or the windward side, lights and skies fade over seconds, and a new version blends over the old. Each
    /// version also moves its own way (the player: "different kind of animations and angles and intervals and patterns"; the
    /// numbers in <c>PortraitFxMath.Motion</c>): falling straight, swaying, tumbling, in a pendulum zigzag, spiralling, in
    /// eddies or a whirl, lifted by warm air; slanting more or less; steady, in pulses, waves or volleys, or one at a time;
    /// evenly, in sheets, bands, patches or columns; and the sky's light steady, breathing, or dimmed by a passing cloud.
    /// <para>The scene is read with the backdrop alive (every two seconds); the map's lightning each frame. Drawn in two layers:
    /// behind the person, over the backdrop; and in front of them. Pieces live in small pools per person, on the movement
    /// clock (held while the game is paused), with the setting "The backdrop alive".</para>
    /// </summary>
    public static partial class FaceEngine
    {
        private struct FxBit
        {
            public bool on;
            public float x, y, vx, vy, size, len, rot, spin, phase, age, life, alpha;
            public byte sprite;
            public Color32 col;
            // The version it came in with (its way of moving all its life), its own way where the version mixes them, whether
            // it rises rather than falls, its own share of the version's sway (0 to 1), and a resting value (a pendulum leaf's
            // tilt at rest, the highest a firefly flies).
            public byte ver, mode;
            public bool up;
            public float k, home;
        }

        private const int FxMotionVersions = 10;

        /// <summary>Each version's motion (PortraitFxMath.Motion), worked out once: the pieces read theirs every frame.</summary>
        private static readonly PortraitFxMotion[] fxMotions = FxMotions();

        private static PortraitFxMotion[] FxMotions()
        {
            var all = new PortraitFxMotion[PortraitFxMath.Count * FxMotionVersions];
            for (int f = 0; f < PortraitFxMath.Count; f++)
                for (int ver = 0; ver < FxMotionVersions; ver++)
                    all[f * FxMotionVersions + ver] = PortraitFxMath.Motion((PortraitFx)f, ver);
            return all;
        }

        private static ref readonly PortraitFxMotion FxMotion(PortraitFx fx, int ver) => ref fxMotions[(int)fx * FxMotionVersions + Mathf.Clamp(ver, 0, FxMotionVersions - 1)];

        /// <summary>A person's own start in an effect's rhythms, gusts and patterns, so two portraits are seldom in step.</summary>
        private static int FxSeed(FxView v, PortraitFx fx) => v.pawn * 31 + (int)fx;

        private static readonly PortraitFxStyle[] fxMixed = { PortraitFxStyle.Sway, PortraitFxStyle.Pendulum, PortraitFxStyle.Tumble, PortraitFxStyle.Spiral };

        private sealed class FxPool
        {
            public FxBit[] bits;
            public float budget;
        }

        private sealed class FxView
        {
            public readonly float[] level = new float[PortraitFxMath.Count], target = new float[PortraitFxMath.Count], fade = new float[PortraitFxMath.Count];
            public readonly int[] version = new int[PortraitFxMath.Count], before = new int[PortraitFxMath.Count];
            public readonly Dictionary<int, FxPool> pools = new Dictionary<int, FxPool>();
            public Map map;
            // A raging wind without a hurricane: its debris and gusts, no rain of its own.
            public bool open, windRight, read, gale;
            public int pawn, day, weatherSpell, shownFrame = -100, steppedFrame = -1;
            public float clock = -1f, wind, slant, hour, sun;
            // How tall the picture is for its width, as last drawn (the rain's slant frame fits it).
            public float tall = 1.25f;
            public byte rr = 200, rg = 210, rb = 225;
            public WeatherEvent flashEvent;
            public int flashes, bolt;
            // The newest flash's start on the movement clock, for its strike (PortraitFxMath.Strike).
            public float flash, boltX, boltTall, flashAt = -100f;
            // How far the snow's sheets have fallen and drifted (picture heights and widths at the usual pace), and how far
            // the cloud shadows have come (picture widths): running totals, so a change of wind or strength never makes
            // them jump.
            public double snowDown, snowSide;
            public float cloudRun;
            // What the effects were last read from, for the window "Effects showing now" (FaceEngineFxNow.cs).
            public PortraitFxScene scene;
        }

        private static readonly Dictionary<int, FxView> fxViews = new Dictionary<int, FxView>();
        private static readonly HashSet<string> fxConditions = new HashSet<string>();
        private static readonly System.Random fxRnd = new System.Random();

        private static float FxR(float lo, float hi) => lo + (float)fxRnd.NextDouble() * (hi - lo);

        private static FxView FxViewOf(int pawn)
        {
            if (!fxViews.TryGetValue(pawn, out var v))
            {
                if (fxViews.Count > 6) fxViews.Clear();
                v = new FxView { pawn = pawn };
                for (int i = 0; i < PortraitFxMath.Count; i++) v.fade[i] = 1f;
                fxViews[pawn] = v;
            }
            return v;
        }

        // ---------------- Reading the scene ----------------

        /// <summary>
        /// With the backdrop alive (every two seconds): what each effect should be now for this person, outdoors under the open
        /// sky where the backdrop shows it, and which version of each they get for this spell of weather or this day.
        /// </summary>
        private static void FxRead(Pawn p, BackdropWhere where, bool paintedHearth = false)
        {
            var v = FxViewOf(p.thingIDNumber);
            v.read = true;
            var map = p.MapHeld;
            var s = new PortraitFxScene();
            s.open = BackdropAliveOn && map != null && where != null && where.place == BackdropPlace.Outdoors && where.open && where.group != "cave";
            v.open = s.open;
            v.map = map;
            if (s.open)
            {
                try
                {
                    FxScene(p, map, ref s);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the large portrait's effects: reading the weather and the sky", e);
                    s.open = false;
                }
            }
            // A fire near, a room by day, and what is on the person (FaceEngineFxNear.cs).
            try
            {
                FxNearScene(p, map, where, v, paintedHearth, ref s);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's effects: reading a fire, the room and the person", e);
            }
            var t = PortraitFxMath.Targets(s);
            Array.Copy(t, v.target, t.Length);
            v.scene = s;
            v.day = s.day;
            v.windRight = PortraitFxMath.WindRight(s.day);
            v.wind = s.wind;
            v.gale = s.open && PortraitFxMath.GaleOnly(s.weather, s.conditions);
            v.hour = s.hour;
            v.sun = s.sun;
            var colours = PortraitLifeMath.WeatherOf(s.weather, s.rain, s.snow, s.overlays?.Split(' '));
            v.rr = colours.rr;
            v.rg = colours.rg;
            v.rb = colours.rb;
            if ((s.weather ?? "").IndexOf("reddish", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                v.rr = 196;
                v.rg = 132;
                v.rb = 120;
            }
            for (int i = 0; i < PortraitFxMath.Count; i++)
            {
                var fx = (PortraitFx)i;
                int ver = PortraitFxMath.Version(v.pawn, PortraitFxMath.ByWeather(fx) ? v.weatherSpell : v.day, fx, FxVersions(fx));
                // Rain's version for how hard it rains: no drizzle in a downpour.
                if (fx == PortraitFx.Rain) ver = PortraitFxMath.RainVersion(ver, v.target[i]);
                if (ver == v.version[i]) continue;
                if (v.level[i] < 0.01f)
                {
                    v.version[i] = ver;
                    v.fade[i] = 1f;
                }
                else
                {
                    v.before[i] = v.version[i];
                    v.version[i] = ver;
                    v.fade[i] = 0f;
                }
            }
        }

        private static void FxScene(Pawn p, Map map, ref PortraitFxScene s)
        {
            var wm = map.weatherManager;
            s.weather = wm.curWeather?.defName ?? "";
            var overlays = wm.curWeather?.overlayClasses;
            if (overlays != null)
            {
                var names = new List<string>();
                foreach (var o in overlays)
                    if (o != null)
                        names.Add(o.Name);
                s.overlays = string.Join(" ", names);
            }
            s.rain = wm.RainRate;
            s.snow = wm.SnowRate;
            s.wind = map.windManager?.WindSpeed ?? 0f;
            s.hour = GenLocalDate.HourFloat(map);
            s.sun = GenCelestial.CurCelestialSunGlow(map);
            s.temp = map.mapTemperature?.OutdoorTemp ?? 15f;
            s.day = GenDate.DaysPassed;
            // The moon of the night that began at dusk (Rimfolk's own calendar, as the gods' signs read it).
            s.moon = GodsOnMapMath.MoonLight(GodsOnMapMath.Face((Find.TickManager.TicksAbs - (s.hour < 6f ? GenDate.TicksPerDay / 2 : 0)) / GenDate.TicksPerDay));
            var fxv = FxViewOf(p.thingIDNumber);
            fxv.weatherSpell = Find.TickManager.TicksGame - wm.curWeatherAge;
            switch (GenLocalDate.Season(map))
            {
                case Season.Spring:
                    s.season = 0;
                    break;
                case Season.Summer:
                case Season.PermanentSummer:
                    s.season = 1;
                    break;
                case Season.Fall:
                    s.season = 2;
                    break;
                case Season.Winter:
                case Season.PermanentWinter:
                    s.season = 3;
                    break;
                default:
                    s.season = -1;
                    break;
            }
            try
            {
                s.latitude = Find.WorldGrid.LongLatOf(map.Tile).y;
            }
            catch (Exception)
            {
                s.latitude = 0f;
            }
            string biome = map.Biome?.defName?.ToLowerInvariant() ?? "";
            s.dry = biome.Contains("desert") || biome.Contains("arid") || biome.Contains("dune") || biome.Contains("badland") || biome.Contains("salt") || biome.Contains("wasteland");
            fxConditions.Clear();
            foreach (var c in map.gameConditionManager.ActiveConditions)
                if (c?.def != null)
                    fxConditions.Add(c.def.defName);
            var world = Find.World?.gameConditionManager;
            if (world != null)
                foreach (var c in world.ActiveConditions)
                    if (c?.def != null)
                        fxConditions.Add(c.def.defName);
            s.conditions = fxConditions;
            // Trees and flowering plants within a few steps, and a lit light (for the moths) close by.
            var at = p.PositionHeld;
            if (at.IsValid)
            {
                int cells = GenRadial.NumCellsInRadius(7.9f), lightCells = GenRadial.NumCellsInRadius(6.9f);
                for (int i = 0; i < cells; i++)
                {
                    var c = at + GenRadial.RadialPattern[i];
                    if (!c.InBounds(map)) continue;
                    var list = map.thingGrid.ThingsListAtFast(c);
                    for (int k = 0; k < list.Count; k++)
                    {
                        var t = list[k];
                        if (t is Plant plant && plant.def.plant != null)
                        {
                            if (plant.def.plant.IsTree && plant.Growth > 0.4f) s.trees++;
                            else if (plant.def.plant.purpose == PlantPurpose.Beauty && plant.Growth > 0.6f) s.flowers++;
                        }
                        else if (i < lightCells && !s.lightNear && t is ThingWithComps tc && tc.def.category == ThingCategory.Building && tc.TryGetComp<CompGlower>() is CompGlower g && g.Glows)
                            s.lightNear = true;
                    }
                }
            }
        }

        /// <summary>How many versions an effect has here: its own, and one more of Quiet Wonders' own pictures where it lends them.</summary>
        private static int FxVersions(PortraitFx fx) => PortraitFxMath.Versions(fx) + (FxWonderKey(fx) != null && PortraitFxSprites.Ready() && PortraitFxSprites.Wonder(FxWonderKey(fx)) != null ? 1 : 0);

        private static string FxWonderKey(PortraitFx fx)
        {
            switch (fx)
            {
                case PortraitFx.Leaves:
                    return "leaf";
                case PortraitFx.Petals:
                    return "petal";
                case PortraitFx.Fireflies:
                    return "firefly";
                case PortraitFx.Moths:
                    return "moth";
                case PortraitFx.Snow:
                    return "snow";
                default:
                    return null;
            }
        }

        /// <summary>Whether this version is Quiet Wonders' own (the one after the effect's own versions).</summary>
        private static bool FxIsWonder(PortraitFx fx, int version) => version >= PortraitFxMath.Versions(fx) && FxWonderKey(fx) != null;

        // ---------------- Each frame ----------------

        /// <summary>
        /// Once a frame for the person shown: the levels eased toward what they should be, each at its own pace; a new version
        /// blended in; the map's lightning read; the pieces moved, ended and sent again as their effect's level allows. A person
        /// shown afresh starts as things are, with the pieces already falling.
        /// </summary>
        private static FxView FxStep(int pawn)
        {
            if (!fxViews.TryGetValue(pawn, out var v) || !v.read) return null;
            if (v.steppedFrame == Time.frameCount) return v;
            bool fresh = Time.frameCount - v.shownFrame > 30;
            v.shownFrame = v.steppedFrame = Time.frameCount;
            float now = Clock;
            float dt = fresh || v.clock < 0f ? 0f : Mathf.Clamp(now - v.clock, 0f, 0.1f);
            v.clock = now;
            // An effect switched off in the window "Effects showing now" goes as it would go when its weather ends.
            var off = PortraitFxOff.SceneFlags;
            if (fresh)
            {
                for (int i = 0; i < PortraitFxMath.Count; i++)
                {
                    v.level[i] = off[i] ? 0f : v.target[i];
                    v.fade[i] = 1f;
                }
                v.slant = PortraitFxMath.Slant(v.wind, now, pawn, v.version[(int)PortraitFx.Rain] == 4);
                foreach (var pool in v.pools.Values)
                    for (int k = 0; k < pool.bits.Length; k++)
                        pool.bits[k].on = false;
                FxRunAll(v, 0f, true);
                return v;
            }
            for (int i = 0; i < PortraitFxMath.Count; i++)
            {
                v.level[i] = PortraitFxMath.Approach((PortraitFx)i, v.level[i], off[i] ? 0f : v.target[i], dt);
                if (v.fade[i] < 1f) v.fade[i] = Mathf.Min(1f, v.fade[i] + dt / 3f);
            }
            v.slant = PortraitFxMath.Ease(v.slant, PortraitFxMath.Slant(v.wind, now, pawn, v.version[(int)PortraitFx.Rain] == 4), dt, 1.2f);
            FxLightning(v);
            if (dt > 0f)
            {
                FxDrift(v, now, dt);
                FxRunAll(v, dt, false);
            }
            return v;
        }

        /// <summary>
        /// The snow's sheets and the cloud shadows carried on by this step: the snow falling at the preview page's pace for its
        /// strength, drifting with the wind in the version's gusts and at its lean; the clouds at the page's pace (three
        /// hundredths of the picture's width a second) in their version's gusts.
        /// </summary>
        private static void FxDrift(FxView v, float t, float dt)
        {
            float snow = v.level[(int)PortraitFx.Snow];
            if (snow > 0.005f)
            {
                ref readonly var m = ref FxMotion(PortraitFx.Snow, v.version[(int)PortraitFx.Snow]);
                PortraitFxMath.PageSnow(snow, out _, out float fall, out _, out _);
                fall *= m.speed;
                float side = PortraitFxMath.SnowDrift(v.wind, snow) * PortraitFxMath.Gust(m, t, FxSeed(v, PortraitFx.Snow)) + FxTan(m) * fall;
                v.snowDown += dt * fall;
                v.snowSide += dt * (v.windRight ? side : -side);
            }
            if (v.level[(int)PortraitFx.CloudShadows] > 0.005f)
            {
                ref readonly var m = ref FxMotion(PortraitFx.CloudShadows, v.version[(int)PortraitFx.CloudShadows]);
                v.cloudRun += dt * 0.03f * m.speed * PortraitFxMath.Gust(m, t, FxSeed(v, PortraitFx.CloudShadows));
            }
        }

        /// <summary>The map's lightning: its brightest live flash now, a new bolt and its place for each new flash.</summary>
        private static void FxLightning(FxView v)
        {
            v.flash = 0f;
            if (!v.open || v.map == null) return;
            try
            {
                WeatherEvent best = null;
                float most = 0f;
                var live = v.map.weatherManager?.eventHandler?.LiveEventsListForReading;
                if (live == null) return;
                for (int i = 0; i < live.Count; i++)
                    if (live[i] is WeatherEvent_LightningFlash f)
                    {
                        float b = f.SkyTargetLerpFactor;
                        if (b > most)
                        {
                            most = b;
                            best = f;
                        }
                    }
                if (best != null && best != v.flashEvent)
                {
                    v.flashEvent = best;
                    v.flashAt = Clock;
                    v.flashes++;
                    v.bolt = (int)(PortraitFxMath.Hash(v.pawn, v.flashes, v.weatherSpell) % 6u);
                    v.boltX = FxR(0.12f, 0.88f);
                    v.boltTall = FxR(0.45f, 0.7f);
                }
                v.flash = Mathf.Clamp01(most);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's effects: the map's lightning", e);
            }
        }

        private const int Far = 0, Mid = 1, Near = 2, Nearest = 3;

        private static void FxRunAll(FxView v, float dt, bool warm)
        {
            // Rain and the rains of their own, by depth: as many drops over the picture as the preview page's
            // (PortraitFxMath.RainDrops), kept as thick as their number (as many sent as fall out of the frame).
            for (int d = Far; d <= Near; d++) FxRainRun(v, PortraitFx.Rain, d, dt, warm);
            FxRainRun(v, PortraitFx.PsychicRain, Far, dt, warm);
            FxRainRun(v, PortraitFx.PsychicRain, Near, dt, warm);
            FxRun(v, PortraitFx.PsychicRain, Mid, 14, PortraitFxMath.Active(v.level[(int)PortraitFx.PsychicRain], v.version[(int)PortraitFx.PsychicRain] % 2 == 0 ? 12 : 6), dt, warm);
            FxRainRun(v, PortraitFx.HealingRain, Far, dt, warm);
            FxRainRun(v, PortraitFx.HealingRain, Near, dt, warm);
            FxRun(v, PortraitFx.HealingRain, Mid, 16, PortraitFxMath.Active(v.level[(int)PortraitFx.HealingRain], 14), dt, warm);
            FxRainRun(v, PortraitFx.Hurricane, Far, dt, warm);
            FxRainRun(v, PortraitFx.Hurricane, Near, dt, warm);
            // The storm's debris, as many as the preview page's (14), a few in the spray's version.
            FxRun(v, PortraitFx.Hurricane, Nearest, 16, PortraitFxMath.Active(v.level[(int)PortraitFx.Hurricane], v.version[(int)PortraitFx.Hurricane] == 3 ? 4 : 14), dt, warm);
            // Snow as the preview page's: its flakes less those its sheets show (FxSnowSheet), six in ten behind the person,
            // more and smaller or fewer and bigger by version; eight soft flakes close by.
            int snowV = v.version[(int)PortraitFx.Snow];
            float snowMany = snowV == 2 ? 1.4f : snowV == 1 ? 0.7f : 1f, snow = v.level[(int)PortraitFx.Snow];
            float flakes = PortraitFxMath.SnowFlakes(snow, FxSnowBig(snowV), v.tall) * snowMany;
            FxRun(v, PortraitFx.Snow, Far, 180, FxMany(0.6f * flakes, snow), dt, warm);
            FxRun(v, PortraitFx.Snow, Near, 120, FxMany(0.4f * flakes, snow), dt, warm);
            FxRun(v, PortraitFx.Snow, Nearest, 10, PortraitFxMath.Active(Mathf.Min(1f, snow * 3f), 8), dt, warm);
            // Hail, ash: as many as the page's (90 stones, 120 flakes of ash; the near ones bigger).
            int hailV = v.version[(int)PortraitFx.Hail];
            float hailMany = hailV == 1 ? 0.5f : hailV == 4 ? 1.4f : 1f;
            FxRun(v, PortraitFx.Hail, Far, 92, PortraitFxMath.Active(v.level[(int)PortraitFx.Hail], (int)(62 * hailMany)), dt, warm);
            FxRun(v, PortraitFx.Hail, Near, 42, PortraitFxMath.Active(v.level[(int)PortraitFx.Hail], (int)(28 * hailMany)), dt, warm);
            float ashMany = v.version[(int)PortraitFx.AshRain] == 4 ? 1.4f : 1f;
            FxRun(v, PortraitFx.AshRain, Far, 96, PortraitFxMath.Active(v.level[(int)PortraitFx.AshRain], (int)(66 * ashMany)), dt, warm);
            FxRun(v, PortraitFx.AshRain, Near, 64, PortraitFxMath.Active(v.level[(int)PortraitFx.AshRain], (int)(44 * ashMany)), dt, warm);
            // Petals in a storm, the air's leaves, petals, pollen, fireflies, moths, dust and the toxic sky's specks.
            FxRun(v, PortraitFx.PetalStorm, Far, 44, PortraitFxMath.Active(v.level[(int)PortraitFx.PetalStorm], 40), dt, warm);
            FxRun(v, PortraitFx.PetalStorm, Near, 18, PortraitFxMath.Active(v.level[(int)PortraitFx.PetalStorm], 15), dt, warm);
            FxRun(v, PortraitFx.Leaves, Far, 16, PortraitFxMath.Active(v.level[(int)PortraitFx.Leaves], 14), dt, warm);
            FxRun(v, PortraitFx.Leaves, Near, 8, PortraitFxMath.Active(v.level[(int)PortraitFx.Leaves], 7), dt, warm);
            // Spring petals and pollen as the preview page's: 22 petals, 26 motes (more in a breeze, fewer in warm air).
            int petalV = v.version[(int)PortraitFx.Petals];
            FxRun(v, PortraitFx.Petals, Far, 18, PortraitFxMath.Active(v.level[(int)PortraitFx.Petals], 16), dt, warm);
            FxRun(v, PortraitFx.Petals, Near, 7, PortraitFxMath.Active(v.level[(int)PortraitFx.Petals], 6), dt, warm);
            FxRun(v, PortraitFx.Petals, Mid, 32, PortraitFxMath.Active(v.level[(int)PortraitFx.Petals], petalV == 5 ? 30 : petalV == 2 ? 22 : 26), dt, warm);
            int flyV = v.version[(int)PortraitFx.Fireflies];
            int flies = flyV == 4 ? 8 : flyV == 5 ? 26 : 16;
            FxRun(v, PortraitFx.Fireflies, Far, 28, PortraitFxMath.Active(v.level[(int)PortraitFx.Fireflies], flies), dt, warm);
            // As many in front of the person as the preview page's (it drew them all in front).
            FxRun(v, PortraitFx.Fireflies, Near, 12, PortraitFxMath.Active(v.level[(int)PortraitFx.Fireflies], flyV == 5 ? 10 : flyV == 4 ? 5 : 8), dt, warm);
            int mothV = v.version[(int)PortraitFx.Moths];
            // Six moths at the light as the page's (at the usual 0.8 of full), a few big ones or many small ones by version.
            FxRun(v, PortraitFx.Moths, Near, 12, PortraitFxMath.Active(v.level[(int)PortraitFx.Moths], mothV == 3 ? 4 : mothV == 4 ? 12 : 7), dt, warm);
            // Dust as the page's 120 grains (a sparse slow version far fewer); the toxic sky's 60 specks at its usual 0.85.
            int dustV = v.version[(int)PortraitFx.Dust];
            FxRun(v, PortraitFx.Dust, Far, 120, PortraitFxMath.Active(v.level[(int)PortraitFx.Dust], dustV == 4 ? 30 : 110), dt, warm);
            FxRun(v, PortraitFx.Dust, Near, 26, PortraitFxMath.Active(v.level[(int)PortraitFx.Dust], dustV == 4 ? 6 : 22), dt, warm);
            FxRun(v, PortraitFx.Toxic, Far, 80, PortraitFxMath.Active(v.level[(int)PortraitFx.Toxic], v.version[(int)PortraitFx.Toxic] == 4 ? 0 : 72), dt, warm);
            // A fire's embers, sparks and smoke, dust in a room's light, and what falls from the person (FaceEngineFxNear.cs).
            FxRunNear(v, dt, warm);
        }

        /// <summary>A number of pieces as a count: none once the effect has gone, at least one while it shows.</summary>
        private static int FxMany(float n, float level) => level <= 0.01f || n <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(n));

        /// <summary>How much bigger a snow version's flakes are (and its sheets' tiles): big flakes, fine flakes, or as the page's.</summary>
        private static float FxSnowBig(int version) => version == 1 ? 1.6f : version == 2 ? 0.6f : 1f;

        /// <summary>
        /// One rain's drops at one depth: as many as show on the preview page for its strength (PortraitFxMath.RainDrops),
        /// in a pool with room for the most any slant needs.
        /// </summary>
        private static void FxRainRun(FxView v, PortraitFx fx, int depth, float dt, bool warm)
        {
            int at = FxRainAt(fx, depth);
            float strength = FxRainStrength(v, fx);
            int active = strength <= 0.005f ? 0 : Mathf.RoundToInt(PortraitFxMath.RainDrops(at, FxRainVersion(v, fx), strength, FxRainSlant(v, fx), v.tall));
            FxRun(v, fx, depth, active > 0 ? PortraitFxMath.RainRoom(at, v.tall) : 0, active, dt, warm, FxRainLife(v, fx, depth));
        }

        /// <summary>
        /// Which of the preview page's rain layers a rain's drops at a depth are drawn as (PortraitFxMath.RainDepth): plain rain
        /// in three depths; the rains of their own (psychic, healing, the hurricane's) the page's whole back layer far behind
        /// the person and its front layer in front.
        /// </summary>
        private static int FxRainAt(PortraitFx fx, int depth) => fx != PortraitFx.Rain && depth == Far ? PortraitFxMath.RainBack : depth;

        /// <summary>The rain's own version for its drops; the rains of their own as the page's plain rain, a hurricane's as long streaks.</summary>
        private static int FxRainVersion(FxView v, PortraitFx fx) => fx == PortraitFx.Rain ? v.version[(int)fx] : fx == PortraitFx.Hurricane ? 1 : 0;

        /// <summary>
        /// How hard a rain falls in the preview page's terms (0 to 1): plain rain by its level; the psychic rain at 0.6, the
        /// healing rain at 0.5 and a hurricane's at 0.95 of theirs, as the page drew them; a raging wind alone none.
        /// </summary>
        private static float FxRainStrength(FxView v, PortraitFx fx)
        {
            float level = v.level[(int)fx];
            switch (fx)
            {
                case PortraitFx.PsychicRain:
                    return 0.6f * level;
                case PortraitFx.HealingRain:
                    return 0.5f * level;
                case PortraitFx.Hurricane:
                    return v.gale ? 0f : 0.95f * level;
                default:
                    return level;
            }
        }

        /// <summary>
        /// How long a rain's drop at a depth takes to fall through its slant frame (seconds), for sending as many each second
        /// as fall out of it.
        /// </summary>
        private static float FxRainLife(FxView v, PortraitFx fx, int depth)
        {
            PortraitFxMath.RainDepth(FxRainAt(fx, depth), FxRainVersion(v, fx), FxRainStrength(v, fx), out float speed, out float length, out _, out _);
            speed *= FxMotion(fx, v.version[(int)fx]).speed;
            PortraitFxMath.RainFrame(Mathf.Abs(FxRainSlant(v, fx)) + PortraitFxMath.RainFrameRoom, v.tall, out _, out _, out float top, out float bottom);
            return (bottom - top + PortraitFxMath.RainEntry / 2f + length) / Mathf.Max(0.2f, speed);
        }

        /// <summary>
        /// One pool of pieces: those still about move on, and end when they leave the picture or their time is up; pieces
        /// within the number its effect allows now are sent again, a few each second (all at once, anywhere in the picture,
        /// for a person shown afresh), the rest stay away. So an effect thins and fills as its level goes and comes. Falling
        /// drops with a <paramref name="life"/> are sent as fast as they fall out, so they are as many as their number.
        /// </summary>
        private static void FxRun(FxView v, PortraitFx fx, int depth, int capacity, int active, float dt, bool warm, float life = 0f)
        {
            int key = (int)fx * 4 + depth;
            float rate = Mathf.Max(3f, active / 1.5f), most = 4f;
            if (life > 0f && active > 0)
            {
                rate = Mathf.Max(rate, active / life * 1.15f);
                most = Mathf.Max(most, rate * 0.1f);
            }
            if (fx <= PortraitFx.Lightning && active > 0)
            {
                // The weather and the air come in their version's rhythm: more and fewer in pulses, waves or volleys (sent
                // quicker as they build), or one at a time at long intervals.
                ref readonly var m = ref FxMotion(fx, v.version[(int)fx]);
                if (m.rhythm == PortraitFxRhythm.Sparse)
                {
                    active = Mathf.Max(1, Mathf.CeilToInt(active * m.depth));
                    rate = 1f / Mathf.Max(0.5f, m.period);
                    most = 1f;
                }
                else if (m.rhythm != PortraitFxRhythm.Steady)
                {
                    float r = PortraitFxMath.Rhythm(m, Clock, FxSeed(v, fx));
                    active = Mathf.RoundToInt(active * r);
                    rate *= Mathf.Max(1f, r);
                }
            }
            if (!v.pools.TryGetValue(key, out var pool))
            {
                if (active <= 0) return;
                pool = new FxPool { bits = new FxBit[fx <= PortraitFx.Lightning ? FxRoom(fx, capacity) : capacity] };
                v.pools[key] = pool;
            }
            pool.budget = Mathf.Min(pool.budget + dt * rate, most);
            var bits = pool.bits;
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                if (b.on && !FxMove(v, fx, depth, ref b, dt)) b.on = false;
                if (b.on || i >= active) continue;
                if (!warm)
                {
                    if (pool.budget < 1f) continue;
                    pool.budget -= 1f;
                }
                FxSpawn(v, fx, depth, ref b, warm);
                b.on = true;
            }
        }

        /// <summary>A pool's room: enough for the most its effect's rhythms bring in any of its versions.</summary>
        private static int FxRoom(PortraitFx fx, int capacity)
        {
            float peak = 1f;
            for (int ver = 0; ver <= PortraitFxMath.Versions(fx) && ver < FxMotionVersions; ver++) peak = Mathf.Max(peak, PortraitFxMath.Peak(FxMotion(fx, ver)));
            return Mathf.CeilToInt(capacity * peak);
        }

        // ---------------- The pieces: how each comes in ----------------

        // The looks the pieces are made in, kept here so sending a piece makes nothing new.
        private static readonly Color32 fxWhite = new Color32(255, 255, 255, 255);

        private static readonly Color32[] fxDebris = { new Color32(120, 140, 60, 255), new Color32(150, 120, 60, 255), new Color32(90, 110, 50, 255) };

        private static readonly Color32[][] fxStormPetals =
        {
            new[] { new Color32(255, 182, 200, 255), new Color32(250, 160, 185, 255) }, new[] { new Color32(255, 252, 248, 255), new Color32(246, 240, 236, 255) },
            new[] { new Color32(220, 60, 80, 255), new Color32(255, 150, 170, 255) }, new[] { new Color32(170, 90, 220, 255), new Color32(205, 150, 245, 255) },
            new[] { new Color32(250, 200, 80, 255), new Color32(255, 225, 130, 255) },
            new[] { new Color32(255, 182, 200, 255), new Color32(255, 252, 248, 255), new Color32(205, 150, 245, 255), new Color32(255, 225, 130, 255) }
        };

        private static readonly Color32[][] fxLeafColours =
        {
            new[] { new Color32(214, 96, 38, 255), new Color32(196, 60, 32, 255), new Color32(230, 140, 40, 255) },
            new[] { new Color32(238, 196, 64, 255), new Color32(224, 170, 40, 255), new Color32(246, 214, 100, 255) },
            new[] { new Color32(150, 98, 52, 255), new Color32(128, 82, 44, 255), new Color32(170, 120, 60, 255) },
            new[] { new Color32(190, 40, 40, 255), new Color32(214, 80, 50, 255), new Color32(160, 30, 50, 255) },
            new[] { new Color32(190, 190, 70, 255), new Color32(160, 170, 60, 255), new Color32(214, 180, 60, 255) },
            new[] { new Color32(170, 24, 40, 255), new Color32(200, 40, 60, 255), new Color32(140, 20, 30, 255) },
            new[] { new Color32(232, 220, 130, 255), new Color32(214, 204, 110, 255), new Color32(240, 230, 160, 255) },
            new[] { new Color32(214, 96, 38, 255), new Color32(238, 196, 64, 255), new Color32(150, 98, 52, 255), new Color32(190, 40, 40, 255) }
        };

        private static readonly byte[][] fxLeafShapes = { new byte[] { 1 }, new byte[] { 3 }, new byte[] { 4 }, new byte[] { 1, 0 }, new byte[] { 0, 2 }, new byte[] { 1, 0 }, new byte[] { 2 }, new byte[] { 0, 1, 2, 3, 4 } };

        private static readonly Color32[][] fxPetalColours =
        {
            new[] { new Color32(255, 190, 205, 255), new Color32(250, 170, 190, 255) }, new[] { new Color32(255, 250, 245, 255), new Color32(250, 240, 235, 255) },
            new[] { new Color32(255, 205, 170, 255), new Color32(250, 190, 160, 255) }, new[] { new Color32(210, 180, 240, 255), new Color32(190, 160, 230, 255) },
            new[] { new Color32(255, 190, 205, 255), new Color32(255, 250, 245, 255), new Color32(255, 205, 170, 255), new Color32(210, 180, 240, 255) },
            new[] { new Color32(255, 252, 240, 255) }
        };

        private static readonly byte[][] fxPetalShapes = { new byte[] { 1 }, new byte[] { 0, 3 }, new byte[] { 0 }, new byte[] { 2, 0 }, new byte[] { 0, 1, 2, 3 }, new byte[] { 3, 0 } };

        private static readonly Color32[] fxFireflyColours =
            { new Color32(200, 255, 90, 255), new Color32(255, 220, 90, 255), new Color32(150, 255, 120, 255), new Color32(170, 255, 220, 255), new Color32(255, 180, 70, 255), new Color32(220, 255, 140, 255) };

        private static readonly Color32[][] fxMothColours =
        {
            new[] { new Color32(240, 236, 225, 255) }, new[] { new Color32(150, 120, 90, 255), new Color32(170, 140, 100, 255) },
            new[] { new Color32(240, 236, 225, 255), new Color32(150, 120, 90, 255), new Color32(170, 168, 160, 255) }, new[] { new Color32(190, 240, 180, 255) },
            new[] { new Color32(170, 170, 165, 255), new Color32(150, 148, 144, 255) }
        };

        // The versions' colours, about the preview page's on average: its dust and sand, its toxic specks, its violet and green
        // rains, its silver rain (behind the person; the drops in front a little lighter, FxRainColour).
        private static readonly Color32[] fxDustColours = { new Color32(200, 170, 112, 255), new Color32(200, 130, 90, 255), new Color32(150, 145, 140, 255), new Color32(205, 175, 110, 255), new Color32(210, 190, 140, 255) };

        private static readonly Color32[] fxToxicColours = { new Color32(190, 220, 90, 255), new Color32(160, 190, 130, 255), new Color32(176, 250, 70, 255), new Color32(190, 172, 100, 255), new Color32(214, 226, 100, 255) };

        private static readonly Color32[] fxPsychicColours = { new Color32(200, 160, 255, 255), new Color32(236, 146, 240, 255), new Color32(162, 160, 255, 255), new Color32(222, 204, 255, 255), new Color32(180, 130, 240, 255) };

        private static readonly Color32[] fxHealingColours = { new Color32(170, 255, 190, 255), new Color32(220, 245, 160, 255), new Color32(150, 245, 215, 255), new Color32(190, 255, 200, 255), new Color32(225, 250, 205, 255) };

        private static readonly Color32[] fxRainColours = { new Color32(205, 220, 235, 255), new Color32(193, 208, 224, 255), new Color32(211, 224, 237, 255), new Color32(226, 234, 243, 255), new Color32(200, 215, 230, 255), new Color32(196, 211, 227, 255) };

        /// <summary>
        /// How much wider a soft glow (PortraitFxSprites.Soft) is drawn than the preview page's to give as much light: the page
        /// faded its glows evenly to their edge, the sprite falls off faster.
        /// </summary>
        private const float FxSoftWide = 1.225f;

        private static void FxSpawn(FxView v, PortraitFx fx, int depth, ref FxBit b, bool warm)
        {
            int ver = v.version[(int)fx];
            b.age = 0f;
            b.rot = 0f;
            b.spin = 0f;
            b.vx = 0f;
            b.phase = FxR(0f, 6.283f);
            b.sprite = 0;
            b.alpha = 1f;
            // The piece keeps the version it came in with, and so its way of moving, all its life (PortraitFxMath.Motion): a new
            // version changes only the pieces still to come.
            ref readonly var m = ref FxMotion(fx, ver);
            b.ver = (byte)Mathf.Clamp(ver, 0, FxMotionVersions - 1);
            b.mode = (byte)(m.style == PortraitFxStyle.Mixed ? fxMixed[fxRnd.Next(fxMixed.Length)] : m.style);
            b.up = false;
            b.k = FxR(0f, 1f);
            b.home = 0f;
            int seed = FxSeed(v, fx);
            float dir = v.windRight ? 1f : -1f;
            switch (fx)
            {
                case PortraitFx.Rain:
                case PortraitFx.PsychicRain when depth != Mid:
                case PortraitFx.HealingRain when depth != Mid:
                case PortraitFx.Hurricane when depth != Nearest:
                {
                    // Drops in the slant's frame: across it, no wider than the slant needs (with room for its gusts), in the
                    // version's pattern, coming in just above it and done when they have fallen out of it. Each as the
                    // preview page's drops for the rain's strength at this depth: 0.8 to 1.2 of their speed and length.
                    int rv = FxRainVersion(v, fx);
                    PortraitFxMath.RainDepth(FxRainAt(fx, depth), rv, FxRainStrength(v, fx), out float speed, out float length, out float width, out float alpha);
                    b.size = FxR(0.8f, 1.2f);
                    b.vy = speed * b.size * m.speed;
                    b.len = length * b.size;
                    PortraitFxMath.RainFrame(Mathf.Abs(FxRainSlant(v, fx)) + PortraitFxMath.RainFrameRoom, v.tall, out float left, out float right, out float top, out float bottom);
                    b.x = left + (right - left) * FxPlace(v, m, seed);
                    b.y = warm ? FxR(top, bottom + b.len) : FxR(top - PortraitFxMath.RainEntry, top);
                    b.home = bottom + b.len;
                    b.vx = width * (rv == 2 && FxR(0f, 1f) < 0.25f ? 1.8f : 1f);
                    b.alpha = alpha * FxR(0.85f, 1.15f);
                    b.col = FxRainColour(v, fx, ver, depth == Near);
                    return;
                }
                case PortraitFx.PsychicRain:
                case PortraitFx.HealingRain:
                {
                    // Glints: the psychic rain's shimmer where it lands, the healing rain's motes rising; still or rising, and
                    // in patches, bands or columns, by the version.
                    b.x = 0.03f + 0.94f * FxPlace(v, m, seed);
                    b.y = FxR(0.15f, 0.98f);
                    b.life = fx == PortraitFx.PsychicRain ? FxR(0.8f, 1.6f) : FxR(2.5f, 4.5f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    b.vy = -m.lift * FxR(0.03f, 0.07f);
                    b.size = FxR(0.025f, 0.05f);
                    b.col = FxRainColour(v, fx, ver);
                    return;
                }
                case PortraitFx.Hurricane:
                {
                    // Debris across the picture: leaves, twigs, both, spray, or a few.
                    b.x = warm ? FxR(-0.1f, 1.1f) : v.windRight ? FxR(-0.25f, -0.1f) : FxR(1.1f, 1.25f);
                    b.y = 0.05f + 0.8f * FxPlace(v, m, seed);
                    b.vx = dir * FxR(1.1f, 2f) * m.speed;
                    b.vy = FxR(-0.15f, 0.25f) + FxTan(m) * Mathf.Abs(b.vx);
                    b.spin = FxR(-9f, 9f) * 57f * m.spin;
                    b.size = FxR(0.025f, 0.05f);
                    bool twig = ver == 1 || ver == 2 && FxR(0f, 1f) < 0.5f;
                    b.sprite = (byte)(twig ? 200 : fxRnd.Next(5));
                    b.col = twig ? new Color32(96, 76, 56, 255) : FxPick(fxDebris);
                    if (ver == 3)
                    {
                        b.sprite = 201;
                        b.size = FxR(0.15f, 0.3f);
                        b.col = new Color32(235, 240, 245, 255);
                        b.alpha = 0.35f;
                    }
                    return;
                }
                case PortraitFx.Snow:
                {
                    if (depth == Nearest)
                    {
                        // Soft flakes close to the eye, out of focus, as the preview page's eight: a soft glow 0.35 at its
                        // middle, a twentieth to an eighth of the picture across, falling slowly and carried by the wind.
                        b.x = FxR(-0.1f, 1.1f);
                        b.y = warm ? FxR(-0.1f, 1f) : FxR(-0.25f, -0.15f);
                        b.size = FxR(0.05f, 0.12f) * FxSoftWide;
                        b.vy = FxR(0.034f, 0.056f);
                        b.alpha = 0.35f * FxR(0.85f, 1.15f);
                        b.col = fxWhite;
                        b.sprite = 100;
                        b.vx = dir * v.wind * 0.15f;
                        return;
                    }
                    // As the preview page's flakes: half to one and a third of a hundredth of the picture across (the near ones
                    // bigger), 0.88 strong on average, falling at its pace for the strength (the near ones quicker).
                    bool near = depth == Near;
                    float big = FxSnowBig(ver);
                    PortraitFxMath.PageSnow(v.level[(int)fx], out _, out float fall, out _, out _);
                    b.size = (near ? FxR(0.011f, 0.02f) : FxR(0.0065f, 0.013f)) * big;
                    b.vy = fall * (near ? FxR(0.9f, 1.5f) : FxR(0.6f, 1.1f)) * m.speed;
                    b.alpha = near ? FxR(0.85f, 1f) : FxR(0.78f, 0.95f);
                    b.col = fxWhite;
                    b.sprite = ver == 3 && FxR(0f, 1f) < 0.3f ? (byte)1 : ver == 4 && FxR(0f, 1f) < 0.5f ? (byte)2 : ver == 5 ? (byte)3 : (byte)0;
                    if (FxIsWonder(PortraitFx.Snow, ver)) b.sprite = (byte)(50 + fxRnd.Next(PortraitFxSprites.Wonder("snow")?.Length ?? 1));
                    FxEnterFalling(v, ref b, warm, PortraitFxMath.SnowDrift(v.wind, v.level[(int)fx]), m, seed);
                    return;
                }
                case PortraitFx.Hail:
                {
                    bool near = depth == Near;
                    float big = ver == 1 ? 1.7f : ver == 4 ? 0.75f : 1f;
                    b.size = (near ? FxR(0.012f, 0.018f) : FxR(0.006f, 0.011f)) * big;
                    b.vy = (near ? FxR(1.8f, 2.4f) : FxR(1.3f, 1.8f)) * m.speed;
                    // Driven by the wind, slanting more in a version; coming in that much further upwind.
                    float lean = Mathf.Min(0.4f, v.wind * 0.15f) + FxTan(m) * b.vy;
                    b.vx = dir * lean;
                    b.x = -0.1f + 1.2f * FxPlace(v, m, seed) - dir * lean / b.vy * 0.5f;
                    b.y = warm ? FxR(0f, 0.9f) : FxR(-0.2f, -0.05f);
                    b.len = near ? FxR(0.92f, 0.99f) : FxR(0.84f, 0.93f);
                    b.alpha = near ? FxR(0.85f, 1f) : FxR(0.7f, 0.9f);
                    b.col = ver == 3 ? new Color32(205, 228, 255, 255) : new Color32(246, 250, 255, 255);
                    b.sprite = (byte)(FxR(0f, 1f) < 0.4f ? 1 : 0);
                    // Kept with the stone, so a new version only changes the stones still to come: a trail behind it.
                    b.phase = ver == 2 ? 1f : 0f;
                    return;
                }
                case PortraitFx.AshRain:
                {
                    // As the preview page's ash: dark warm grey flakes, half to one and a fifth of a hundredth of the picture
                    // across (the near ones bigger), 0.75 strong, falling slowly and drifting a little.
                    bool near = depth == Near;
                    b.size = near ? FxR(0.011f, 0.018f) : FxR(0.006f, 0.011f);
                    b.vy = (near ? FxR(0.07f, 0.12f) : FxR(0.04f, 0.08f)) * m.speed;
                    b.spin = FxR(-40f, 40f) * m.spin;
                    b.rot = FxR(0f, 360f);
                    bool ember = (ver == 1 || ver == 3) && FxR(0f, 1f) < 0.12f;
                    b.sprite = ember ? (byte)100 : (byte)fxRnd.Next(3);
                    b.col = ember ? new Color32(255, 140, 50, 255) : ver == 2 ? new Color32(64, 60, 56, 255) : ver == 3 ? new Color32(124, 120, 114, 255) : new Color32(82, 77, 72, 255);
                    b.alpha = ember ? 1f : FxR(0.6f, 0.9f);
                    if (ember)
                    {
                        // Embers rise among the ash.
                        b.mode = (byte)PortraitFxStyle.Rise;
                        b.vy = FxR(0.05f, 0.12f);
                    }
                    FxEnterFalling(v, ref b, warm, Mathf.Min(0.15f, 0.03f + v.wind * 0.075f), m, seed);
                    return;
                }
                case PortraitFx.PetalStorm:
                {
                    var pal = fxStormPetals[ver % fxStormPetals.Length];
                    b.col = FxPick(pal);
                    bool near = depth == Near;
                    b.size = near ? FxR(0.03f, 0.045f) : FxR(0.014f, 0.026f);
                    b.sprite = (byte)fxRnd.Next(4);
                    b.spin = FxR(-5f, 5f) * 57f * m.spin;
                    b.rot = FxR(0f, 360f);
                    b.vx = dir * FxR(0.35f, 0.6f) * m.speed;
                    b.vy = FxR(0.02f, 0.1f) + FxTan(m) * Mathf.Abs(b.vx);
                    b.x = warm ? FxR(-0.1f, 1.1f) : v.windRight ? FxR(-0.2f, -0.05f) : FxR(1.05f, 1.2f);
                    b.y = -0.05f + 1.05f * FxPlace(v, m, seed);
                    b.alpha = FxR(0.8f, 1f);
                    return;
                }
                case PortraitFx.Leaves:
                {
                    if (FxIsWonder(fx, ver))
                    {
                        b.sprite = (byte)(50 + fxRnd.Next(PortraitFxSprites.Wonder("leaf")?.Length ?? 1));
                        b.col = fxWhite;
                    }
                    else
                    {
                        int pv = ver % fxLeafColours.Length;
                        b.col = FxPick(fxLeafColours[pv]);
                        var sh = fxLeafShapes[pv];
                        b.sprite = sh[fxRnd.Next(sh.Length)];
                    }
                    bool near = depth == Near;
                    b.size = near ? FxR(0.05f, 0.07f) : FxR(0.024f, 0.04f);
                    b.vy = (near ? FxR(0.1f, 0.16f) : FxR(0.06f, 0.11f)) * m.speed;
                    b.spin = (FxR(0f, 1f) < 0.5f ? -1f : 1f) * FxR(30f, 90f) * m.spin * (b.mode == (byte)PortraitFxStyle.Tumble && m.style == PortraitFxStyle.Mixed ? 3f : 1f);
                    b.rot = FxR(0f, 360f);
                    b.alpha = near ? 1f : FxR(0.75f, 0.95f);
                    FxEnterFalling(v, ref b, warm, Mathf.Min(0.3f, v.wind * 0.12f), m, seed);
                    FxRest(ref b, m);
                    return;
                }
                case PortraitFx.Petals:
                {
                    if (depth == Mid)
                    {
                        // Pollen: tiny golden motes drifting in the light (carried up where the petals' version has warm air).
                        b.x = FxR(0f, 1f);
                        b.y = FxR(0.1f, 0.95f);
                        b.life = FxR(4f, 8f);
                        b.age = warm ? FxR(0f, b.life) : 0f;
                        b.vx = FxR(-0.02f, 0.02f) + dir * Mathf.Min(0.05f, v.wind * 0.03f);
                        b.vy = FxR(-0.015f, 0.01f) - 0.02f * m.lift;
                        // A soft glow as the preview page's pollen (a twelfth of the picture across, fading to its edge).
                        b.size = FxR(0.085f, 0.115f);
                        b.col = new Color32(255, 232, 130, 255);
                        b.sprite = 100;
                        return;
                    }
                    if (FxIsWonder(fx, ver))
                    {
                        b.sprite = (byte)(50 + fxRnd.Next(PortraitFxSprites.Wonder("petal")?.Length ?? 1));
                        b.col = fxWhite;
                    }
                    else
                    {
                        int pv = ver % fxPetalColours.Length;
                        b.col = FxPick(fxPetalColours[pv]);
                        b.sprite = fxPetalShapes[pv][fxRnd.Next(fxPetalShapes[pv].Length)];
                    }
                    bool near = depth == Near;
                    b.size = near ? FxR(0.025f, 0.035f) : FxR(0.012f, 0.02f);
                    b.vy = (near ? FxR(0.06f, 0.1f) : FxR(0.035f, 0.07f)) * m.speed;
                    b.spin = (FxR(0f, 1f) < 0.5f ? -1f : 1f) * FxR(40f, 120f) * m.spin;
                    b.rot = FxR(0f, 360f);
                    b.alpha = near ? 1f : FxR(0.75f, 0.95f);
                    FxEnterFalling(v, ref b, warm, Mathf.Min(0.2f, v.wind * 0.1f), m, seed);
                    FxRest(ref b, m);
                    return;
                }
                case PortraitFx.Fireflies:
                {
                    b.col = FxIsWonder(fx, ver) ? fxWhite : fxFireflyColours[ver % fxFireflyColours.Length];
                    b.sprite = (byte)(FxIsWonder(fx, ver) ? 50 + fxRnd.Next(PortraitFxSprites.Wonder("firefly")?.Length ?? 1) : 0);
                    // Where they keep: low near the ground, or anywhere; in a few groups where the version has them so.
                    bool low = m.pattern == PortraitFxPattern.Low;
                    b.x = 0.03f + 0.94f * FxPlace(v, m, seed);
                    b.y = low ? 0.55f + 0.42f * PortraitFxMath.Place(PortraitFxPattern.Low, FxR(0f, 1f), 0f, 0f, 0) : FxR(0.3f, 0.95f);
                    b.home = b.mode == (byte)PortraitFxStyle.Rise ? 0.03f : low ? 0.55f : 0.25f;
                    b.life = FxR(7f, 15f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    b.vx = FxR(-0.03f, 0.03f);
                    b.vy = FxR(-0.02f, 0.02f);
                    float big = ver == 4 ? 1.6f : ver == 5 ? 0.6f : 1f;
                    b.size = (depth == Near ? FxR(0.11f, 0.15f) : FxR(0.07f, 0.1f)) * big;
                    b.len = ver;
                    return;
                }
                case PortraitFx.Moths:
                {
                    bool wonder = FxIsWonder(fx, ver);
                    b.col = wonder ? fxWhite : FxPick(fxMothColours[ver % fxMothColours.Length]);
                    b.sprite = (byte)(wonder ? 50 + fxRnd.Next(PortraitFxSprites.Wonder("moth")?.Length ?? 1) : ver == 3 ? 2 : fxRnd.Next(2));
                    b.life = FxR(5f, 12f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    // How wide and how quick its circle round the light, by version.
                    b.len = FxR(0.05f, 0.2f) * m.scale;
                    b.spin = FxR(1.8f, 3.6f) * (FxR(0f, 1f) < 0.5f ? -1f : 1f) * m.speed;
                    b.size = (ver == 3 ? FxR(0.05f, 0.065f) : ver == 4 ? FxR(0.018f, 0.026f) : FxR(0.025f, 0.038f));
                    FxMothLight(ver, out float lx, out float ly);
                    b.vx = lx;
                    b.vy = ly;
                    FxMothAt(ref b, b.len);
                    return;
                }
                case PortraitFx.Dust:
                {
                    b.col = fxDustColours[ver % fxDustColours.Length];
                    bool near = depth == Near, low = m.pattern == PortraitFxPattern.Low;
                    b.sprite = (byte)(near && FxR(0f, 1f) < 0.35f ? 1 : 0);
                    b.size = b.sprite == 1 ? FxR(0.12f, 0.22f) : near ? FxR(0.006f, 0.011f) : FxR(0.003f, 0.006f);
                    // Driven across at the preview page's pace for the wind (0.3 of the picture's width a second and 0.65 more
                    // for each 1 of wind), the near grains quicker.
                    b.vx = dir * (near ? FxR(1f, 1.6f) : FxR(0.6f, 1.3f)) * Mathf.Clamp(0.3f + 0.65f * v.wind, 0.45f, 1.4f) * m.speed;
                    // Rising or sinking a little as it goes (along the ground where it rolls low), and in bands where the version has them.
                    b.vy = (low ? FxR(-0.01f, 0.01f) : FxR(-0.05f, 0.08f)) + FxTan(m) * Mathf.Abs(b.vx);
                    b.x = warm ? FxR(-0.1f, 1.1f) : dir > 0f ? FxR(-0.25f, -0.05f) : FxR(1.05f, 1.25f);
                    b.y = low ? 0.5f + 0.48f * PortraitFxMath.Place(PortraitFxPattern.Low, FxR(0f, 1f), 0f, 0f, 0) : 0.2f + 0.8f * FxPlace(v, m, seed);
                    b.alpha = b.sprite == 1 ? FxR(0.12f, 0.22f) : FxR(0.5f, 0.9f);
                    return;
                }
                case PortraitFx.Toxic:
                {
                    b.col = fxToxicColours[ver % fxToxicColours.Length];
                    b.size = FxR(0.005f, 0.011f);
                    b.vy = FxR(0.025f, 0.06f) * m.speed;
                    b.alpha = FxR(0.5f, 0.85f);
                    b.sprite = 100;
                    FxEnterFalling(v, ref b, warm, Mathf.Min(0.08f, v.wind * 0.04f), m, seed);
                    return;
                }
                default:
                    FxSpawnNear(v, fx, depth, ref b, warm);
                    return;
            }
        }

        /// <summary>
        /// A falling piece comes in above the picture, in its version's pattern and leaning at its angle, or from the windward
        /// side when the wind drives it hard; a rising one from below; anywhere for a person shown afresh.
        /// </summary>
        private static void FxEnterFalling(FxView v, ref FxBit b, bool warm, float drift, in PortraitFxMotion m, int seed)
        {
            b.vx = (v.windRight ? 1f : -1f) * (drift + FxTan(m) * Mathf.Abs(b.vy));
            float across = -0.1f + 1.2f * FxPlace(v, m, seed);
            if (b.mode == (byte)PortraitFxStyle.Rise)
            {
                b.up = true;
                b.vy = -Mathf.Abs(b.vy);
            }
            if (warm)
            {
                b.x = Mathf.Clamp(across, -0.05f, 1.05f);
                b.y = FxR(-0.05f, 1f);
                return;
            }
            if (b.up)
            {
                b.x = across;
                b.y = FxR(1.04f, 1.12f);
                return;
            }
            bool side = Mathf.Abs(b.vx) > b.vy * 0.8f && FxR(0f, 1f) < Mathf.Abs(b.vx) / (Mathf.Abs(b.vx) + b.vy);
            if (side)
            {
                b.x = b.vx > 0f ? FxR(-0.12f, -0.04f) : FxR(1.04f, 1.12f);
                b.y = FxR(-0.05f, 0.95f);
            }
            else
            {
                b.x = across;
                b.y = FxR(-0.12f, -0.04f);
            }
        }

        /// <summary>Where a new piece comes in across the picture (0 to 1) in its version's pattern; thicker on the windward side where that is the pattern.</summary>
        private static float FxPlace(FxView v, in PortraitFxMotion m, int seed)
        {
            var p = m.pattern == PortraitFxPattern.Low || m.pattern == PortraitFxPattern.Edges ? PortraitFxPattern.Even : m.pattern;
            float at = PortraitFxMath.Place(p, FxR(0f, 1f), FxR(0f, 1f), Clock, seed);
            return p == PortraitFxPattern.Windward && !v.windRight ? 1f - at : at;
        }

        /// <summary>A version's lean as a slope: how far across for each step down (or down for each step across).</summary>
        private static float FxTan(in PortraitFxMotion m) => Mathf.Tan(Mathf.Clamp(m.slant, -80f, 80f) * Mathf.Deg2Rad);

        /// <summary>Where a piece is in its swing (radians): its version's pace, a little quicker or slower for each piece.</summary>
        private static float FxTheta(in PortraitFxMotion m, in FxBit b, float t) => t * m.swayRate * (0.8f + 0.4f * b.k) + b.phase;

        /// <summary>A pendulum leaf or petal starts tilted as its swing has it, so it never jumps on its first step.</summary>
        private static void FxRest(ref FxBit b, in PortraitFxMotion m)
        {
            if (b.mode != (byte)PortraitFxStyle.Pendulum) return;
            b.home = FxR(-25f, 25f);
            b.rot = b.home + 40f * Mathf.Cos(FxTheta(m, b, Clock));
        }

        /// <summary>Where the light the moths fly round is, by version: just past a top corner.</summary>
        private static void FxMothLight(int version, out float x, out float y)
        {
            x = version % 2 == 0 ? 0.1f : 0.9f;
            y = 0.1f + 0.04f * (version % 3);
        }

        /// <summary>A moth on its circle round the light (b.vx, b.vy) at its angle: a flattened circle, or a figure of eight.</summary>
        private static void FxMothAt(ref FxBit b, float r)
        {
            b.x = b.vx + Mathf.Cos(b.phase) * r;
            b.y = b.vy + (b.mode == (byte)PortraitFxStyle.Spiral ? Mathf.Sin(2f * b.phase) * r * 0.45f : Mathf.Sin(b.phase) * r * 0.7f);
        }

        private static Color32 FxPick(Color32[] cols) => cols[fxRnd.Next(cols.Length)];

        private static readonly Color32 fxRainLight = new Color32(255, 255, 255, 255);

        /// <summary>A rain's colour by version; the drops in front of the person a little lighter, as the preview page's front layer.</summary>
        private static Color32 FxRainColour(FxView v, PortraitFx fx, int ver, bool near = false)
        {
            var c = FxRainColourOf(v, fx, ver);
            return near ? Color32.Lerp(c, fxRainLight, 0.3f) : c;
        }

        private static Color32 FxRainColourOf(FxView v, PortraitFx fx, int ver)
        {
            if (fx == PortraitFx.PsychicRain) return fxPsychicColours[ver % fxPsychicColours.Length];
            if (fx == PortraitFx.HealingRain) return fxHealingColours[ver % fxHealingColours.Length];
            if (fx == PortraitFx.Hurricane) return new Color32(200, 212, 224, 255);
            // Plain rain, a little lighter or greyer by version; a coloured rain (blood, acid, ash) its own colour.
            if (v.rr == 200 && v.rg == 210 && v.rb == 225)
            {
                if (v.level[(int)PortraitFx.AshRain] > 0.05f) return new Color32(150, 148, 144, 255);
                return fxRainColours[ver % fxRainColours.Length];
            }
            return new Color32(v.rr, v.rg, v.rb, 255);
        }

        // ---------------- The pieces: how each moves ----------------

        /// <summary>One step of a piece, in the way of the version it came in with; false when it has left the picture or its time is up.</summary>
        private static bool FxMove(FxView v, PortraitFx fx, int depth, ref FxBit b, float dt)
        {
            float t = Clock;
            ref readonly var m = ref FxMotion(fx, b.ver);
            switch (fx)
            {
                case PortraitFx.Rain:
                case PortraitFx.PsychicRain when depth != Mid:
                case PortraitFx.HealingRain when depth != Mid:
                case PortraitFx.Hurricane when depth != Nearest:
                    b.y += b.vy * dt;
                    // A drizzle wafts a little in the slant's frame as it falls.
                    if (b.mode == (byte)PortraitFxStyle.Sway) b.x += m.sway * (0.7f + 0.6f * b.k) * Mathf.Sin(FxTheta(m, b, t)) * dt;
                    return b.y < (b.home > 0f ? b.home : 1.5f);
                case PortraitFx.PsychicRain:
                case PortraitFx.HealingRain:
                    // Glints and motes: still or rising by the version, wafting where it sways.
                    b.age += dt;
                    b.x += m.sway * (0.7f + 0.6f * b.k) * Mathf.Sin(FxTheta(m, b, t)) * dt;
                    b.y += b.vy * dt;
                    return b.age < b.life;
                case PortraitFx.Fireflies:
                    b.age += dt;
                    FxFly(ref b, m, t, dt);
                    return b.age < b.life;
                case PortraitFx.Hurricane:
                    FxAcross(v, ref b, m, t, dt, FxSeed(v, fx));
                    return b.x > -0.4f && b.x < 1.4f && b.y < 1.2f;
                case PortraitFx.PetalStorm:
                    FxAcross(v, ref b, m, t, dt, FxSeed(v, fx));
                    return b.x > -0.3f && b.x < 1.3f && b.y > -0.3f && b.y < 1.15f;
                case PortraitFx.Dust:
                    FxAcross(v, ref b, m, t, dt, FxSeed(v, fx));
                    return b.x > -0.3f && b.x < 1.3f && b.y > -0.1f && b.y < 1.1f;
                case PortraitFx.Snow when depth == Nearest:
                    b.y += b.vy * dt;
                    b.x += b.vx * PortraitFxMath.Gust(m, t, FxSeed(v, fx), v.windRight ? b.x : 1f - b.x) * dt;
                    return b.y < 1.2f && b.x > -0.25f && b.x < 1.25f;
                case PortraitFx.Snow:
                case PortraitFx.AshRain:
                case PortraitFx.Leaves:
                case PortraitFx.Toxic:
                case PortraitFx.Petals when depth != Mid:
                    FxFall(v, ref b, m, t, dt, FxSeed(v, fx));
                    return FxInside(ref b);
                case PortraitFx.Hail:
                    b.x += b.vx * dt;
                    b.y += b.vy * dt;
                    if (b.spin == 0f && b.y >= b.len && m.bounce > 0f)
                    {
                        // It hits the ground and bounces once, as high as its version has it.
                        b.spin = 1f;
                        b.vy = -b.vy * m.bounce * FxR(0.7f, 1.2f);
                        b.vx = FxR(-0.12f, 0.12f) + b.vx * 0.3f;
                    }
                    else if (b.spin > 0f)
                    {
                        b.vy += 5f * dt;
                        if (b.y >= b.len + 0.01f) return false;
                    }
                    return b.y < 1.05f && b.x > -0.15f && b.x < 1.15f;
                case PortraitFx.Petals:
                {
                    // Pollen: drifting in small circles; carried up, turned in eddies or in wider loops with the petals' version.
                    b.age += dt;
                    float px = b.vx + Mathf.Sin(t * 0.7f + b.phase) * 0.01f, py = b.vy + Mathf.Cos(t * 0.6f + b.phase) * 0.008f;
                    switch ((PortraitFxStyle)b.mode)
                    {
                        case PortraitFxStyle.Eddy:
                            PortraitFxMath.Eddy(b.x, b.y, t, m.scale, FxSeed(v, fx), out float ex, out float ey);
                            px += 0.03f * ex;
                            py += 0.03f * ey;
                            break;
                        case PortraitFxStyle.Spiral:
                            px += 0.02f * Mathf.Cos(FxTheta(m, b, t));
                            py += 0.015f * Mathf.Sin(FxTheta(m, b, t));
                            break;
                        case PortraitFxStyle.Updraft:
                            py -= 0.03f * m.lift * PortraitFxMath.Updraft(b.x, t, m.scale, FxSeed(v, fx));
                            break;
                    }
                    b.x += px * dt;
                    b.y += py * dt;
                    return b.age < b.life;
                }
                case PortraitFx.Moths:
                {
                    b.age += dt;
                    float pace = 1f + 0.3f * Mathf.Sin(t * 2.3f + b.len * 40f);
                    float r = b.len * (1f + m.sway * Mathf.Sin(t * 1.7f + b.phase * 0.5f));
                    if (b.mode == (byte)PortraitFxStyle.Dart)
                    {
                        // Erratic: a quick dash round the light now and then, nearly still between, darting in and out.
                        float dash = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.9f + b.k * 40f)), 6f);
                        pace = 0.25f + 3.5f * dash;
                        r = b.len * (1f + m.sway * Mathf.Sin(t * 5.3f + b.k * 20f));
                    }
                    b.phase += b.spin * dt * pace;
                    FxMothAt(ref b, r);
                    return b.age < b.life;
                }
            }
            return FxMoveNear(v, fx, depth, ref b, dt);
        }

        /// <summary>
        /// One step of a piece falling through the air (snow, ash, leaves, petals, the toxic sky's specks; embers and specks
        /// rising), its version's way: straight; swaying; tumbling; a pendulum zigzag; spiralling; turned by eddies; lifted by
        /// warm air; each piece a little its own. The wind's drift comes in the version's gusts.
        /// </summary>
        private static void FxFall(FxView v, ref FxBit b, in PortraitFxMotion m, float t, float dt, int seed)
        {
            float vx = b.vx * PortraitFxMath.Gust(m, t, seed, v.windRight ? b.x : 1f - b.x), vy = b.vy;
            float sway = m.sway * (0.7f + 0.6f * b.k), th = FxTheta(m, b, t);
            switch ((PortraitFxStyle)b.mode)
            {
                case PortraitFxStyle.Sway:
                case PortraitFxStyle.Rise:
                case PortraitFxStyle.Stream:
                    vx += sway * Mathf.Sin(th);
                    break;
                case PortraitFxStyle.Tumble:
                    vx += sway * Mathf.Sin(th);
                    vy *= 1f + 0.5f * Mathf.Sin(th * 1.7f + b.phase);
                    break;
                case PortraitFxStyle.Pendulum:
                {
                    // Wide swings, gliding fastest through the middle, slowing and even lifting a little at each end, tilting with the swing.
                    float c = Mathf.Cos(th);
                    vx += sway * c;
                    vy *= 1.15f * c * c - 0.15f;
                    b.rot = b.home + 40f * c;
                    break;
                }
                case PortraitFxStyle.Spiral:
                    vx += sway * Mathf.Cos(th);
                    vy *= 1f + 0.3f * Mathf.Sin(th);
                    break;
                case PortraitFxStyle.Eddy:
                {
                    PortraitFxMath.Eddy(b.x, b.y, t, m.scale, seed, out float ex, out float ey);
                    vx += sway * ex;
                    vy += sway * ey;
                    break;
                }
                case PortraitFxStyle.Updraft:
                    vx += sway * Mathf.Sin(th);
                    vy -= m.lift * (Mathf.Abs(b.vy) * 1.8f + 0.03f) * PortraitFxMath.Updraft(b.x, t, m.scale, seed);
                    break;
            }
            b.x += vx * dt;
            b.y += vy * dt;
            if (b.mode != (byte)PortraitFxStyle.Pendulum) b.rot += b.spin * dt;
        }

        /// <summary>
        /// One step of a piece carried across the picture by the wind (a hurricane's debris, a petal storm, dust), its
        /// version's way: streaming and fluttering; lifted and dropped in hops; in loops; turned by eddies; round a whirl;
        /// lifted by warm air. The wind comes in the version's gusts, passing across from the windward side.
        /// </summary>
        private static void FxAcross(FxView v, ref FxBit b, in PortraitFxMotion m, float t, float dt, int seed)
        {
            float vx = b.vx * PortraitFxMath.Gust(m, t, seed, v.windRight ? b.x : 1f - b.x), vy = b.vy;
            float sway = m.sway * (0.7f + 0.6f * b.k), th = FxTheta(m, b, t);
            switch ((PortraitFxStyle)b.mode)
            {
                case PortraitFxStyle.Spiral:
                    vx += sway * Mathf.Cos(th);
                    vy += sway * 0.64f * Mathf.Sin(th * 0.82f);
                    break;
                case PortraitFxStyle.Tumble:
                    // Lifted and dropped: hops up from its line and back down.
                    vy -= sway * Mathf.Cos(th) * Mathf.Sign(Mathf.Sin(th));
                    break;
                case PortraitFxStyle.Eddy:
                {
                    PortraitFxMath.Eddy(b.x, b.y, t, m.scale, seed, out float ex, out float ey);
                    vx += sway * ex;
                    vy += sway * ey;
                    break;
                }
                case PortraitFxStyle.Vortex:
                {
                    PortraitFxMath.Vortex(b.x, b.y, t, m.scale, seed, out float wx, out float wy);
                    vx += sway * wx;
                    vy += sway * wy;
                    break;
                }
                case PortraitFxStyle.Updraft:
                    vy += sway * Mathf.Sin(th) - m.lift * 0.3f * PortraitFxMath.Updraft(b.x, t, m.scale, seed);
                    break;
                default:
                    vy += sway * Mathf.Sin(th);
                    break;
            }
            b.x += vx * dt;
            b.y += vy * dt;
            b.rot += b.spin * dt;
        }

        /// <summary>
        /// One step of a firefly, its version's way: wandering, turning now and then; hovering and bobbing; drifting up
        /// together; darting and stopping; floating in slow loops. It keeps within the picture, and low where it keeps low.
        /// </summary>
        private static void FxFly(ref FxBit b, in PortraitFxMotion m, float t, float dt)
        {
            b.vx = Mathf.Clamp(b.vx + FxR(-0.06f, 0.06f) * dt * 4f, -0.05f, 0.05f);
            b.vy = Mathf.Clamp(b.vy + FxR(-0.05f, 0.05f) * dt * 4f, -0.035f, 0.035f);
            float vx = b.vx * m.speed, vy = b.vy * m.speed, sway = m.sway * (0.7f + 0.6f * b.k), th = FxTheta(m, b, t);
            switch ((PortraitFxStyle)b.mode)
            {
                case PortraitFxStyle.Hover:
                    vy += sway * Mathf.Sin(th);
                    break;
                case PortraitFxStyle.Rise:
                    vx += sway * Mathf.Sin(th);
                    vy = vy * 0.4f - 0.022f * m.lift;
                    break;
                case PortraitFxStyle.Dart:
                {
                    float dash = 0.15f + 4f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(th)), 8f);
                    vx *= dash;
                    vy *= dash;
                    break;
                }
                case PortraitFxStyle.Spiral:
                    vx = vx * 0.3f + sway * Mathf.Cos(th);
                    vy = vy * 0.3f + sway * 0.6f * Mathf.Sin(th);
                    break;
            }
            b.x += vx * dt;
            b.y += vy * dt;
            if (b.x < 0.02f) b.vx = Mathf.Abs(b.vx);
            else if (b.x > 0.98f) b.vx = -Mathf.Abs(b.vx);
            if (b.y < b.home) b.vy = Mathf.Abs(b.vy);
            else if (b.y > 0.98f) b.vy = -Mathf.Abs(b.vy);
            b.x = Mathf.Clamp(b.x, -0.02f, 1.02f);
            b.y = Mathf.Clamp(b.y, b.home - 0.04f, 1.02f);
        }

        /// <summary>
        /// A falling piece is still in the picture: below its foot it is done (a rising one above its head); past a side it
        /// comes round from the other side, so a hard wind never empties the picture.
        /// </summary>
        private static bool FxInside(ref FxBit b)
        {
            if (b.up ? b.y < -0.12f : b.y > 1.06f) return false;
            if (b.y < -0.45f || b.y > 1.2f) return false;
            if (b.x < -0.14f) b.x += 1.26f;
            else if (b.x > 1.14f) b.x -= 1.26f;
            return true;
        }

        // ---------------- Drawing ----------------

        /// <summary>
        /// The heat's shimmer for the backdrop: how far its rows sway (a share of the picture's width), how fast, in how many
        /// rows; 0 where there is no heat wave.
        /// </summary>
        private static float FxShimmer(int pawn, out float speed, out int rows)
        {
            speed = 3f;
            rows = 40;
            if (!BackdropAliveOn || !fxViews.TryGetValue(pawn, out var v) || !v.read || v.level[(int)PortraitFx.HeatWave] < 0.01f) return 0f;
            // By version: how far and how fast the rows sway, how fine they are, which way the waves travel, and in what rhythm.
            // A new version takes over in the middle of its blending, where the shimmer has died down, so the rows never jump.
            float f = v.fade[(int)PortraitFx.HeatWave];
            int ver = f < 0.5f ? v.before[(int)PortraitFx.HeatWave] : v.version[(int)PortraitFx.HeatWave];
            float blend = f < 1f ? Mathf.Abs(1f - 2f * f) : 1f;
            ref readonly var m = ref FxMotion(PortraitFx.HeatWave, ver);
            speed = m.swayRate * (m.spin < 0f ? -1f : 1f);
            rows = Mathf.RoundToInt(36f * m.scale);
            return 0.0045f * m.sway * blend * v.level[(int)PortraitFx.HeatWave] * PortraitFxMath.Rhythm(m, Clock, FxSeed(v, PortraitFx.HeatWave));
        }

        /// <summary>
        /// The backdrop drawn in rows that sway a little, more toward the ground, for a heat wave's shimmer: rows of about four
        /// pixels (fine, as the preview page's), the waves as many down the picture as the version has them.
        /// </summary>
        private static void DrawShimmered(Rect back, Texture2D tex, float amp, float speed, int rows)
        {
            int n = PortraitFxMath.ShimmerRows(back.height, rows / 36f);
            float t = Clock, rowH = back.height / n, waves = rows * 0.55f;
            float uvPad = amp / back.width;
            for (int i = 0; i < n; i++)
            {
                float low = (i + 0.5f) / n;
                float off = amp * Mathf.Sin(t * speed + low * waves) * (0.35f + 0.65f * low);
                var r = new Rect(back.x + off - amp, back.y + i * rowH, back.width + 2f * amp, rowH + 0.6f);
                GUI.DrawTextureWithTexCoords(r, tex, new Rect(-uvPad, 1f - (i + 1f) / n, 1f + 2f * uvPad, 1f / n));
            }
        }

        /// <summary>Behind the person, over the backdrop: the sky's light, the far weather and the air (inside the portrait's group).</summary>
        private static void FxBehind(Rect local, int pawn, float depth)
        {
            var v = FxStep(pawn);
            if (v == null || !PortraitFxSprites.Ready()) return;
            try
            {
                var lv = v.level;
                v.tall = local.height / Mathf.Max(1f, local.width);
                // A fire's light and the light falling into a room, behind the person (FaceEngineFxNear.cs).
                FxBehindNear(local, v);
                FxEach(v, PortraitFx.LowSun, (ver, a) => FxLowSun(local, v, ver, a, false));
                FxEach(v, PortraitFx.Moonlight, (ver, a) => FxMoon(local, ver, a, false));
                FxEach(v, PortraitFx.Eclipse, (ver, a) => FxEclipse(local, ver, a, false));
                FxEach(v, PortraitFx.Aurora, (ver, a) => FxAurora(local, ver, a));
                FxEach(v, PortraitFx.Rainbow, (ver, a) => FxRainbow(local, ver, a));
                FxEach(v, PortraitFx.Darkness, (ver, a) => FxDark(local, ver, a, false));
                FxEach(v, PortraitFx.Toxic, (ver, a) => FxTint(local, ver, a, false));
                if (lv[(int)PortraitFx.Hail] > 0.01f) FxHaze(local, v, PortraitFx.Hail, lv[(int)PortraitFx.Hail]);
                if (lv[(int)PortraitFx.AshRain] > 0.01f) FxHaze(local, v, PortraitFx.AshRain, lv[(int)PortraitFx.AshRain]);
                if (lv[(int)PortraitFx.Dust] > 0.01f) FxHaze(local, v, PortraitFx.Dust, lv[(int)PortraitFx.Dust]);
                if (lv[(int)PortraitFx.Whiteout] > 0.01f) FxWhiteout(local, v, lv[(int)PortraitFx.Whiteout], false);
                if (lv[(int)PortraitFx.Hurricane] > 0.01f) FxGusts(local, v, lv[(int)PortraitFx.Hurricane]);
                if (lv[(int)PortraitFx.PsychicRain] > 0.01f) FxHaze(local, v, PortraitFx.PsychicRain, lv[(int)PortraitFx.PsychicRain]);
                if (FxFlashNow(v) > 0.01f) FxFlash(local, v, false);
                // The far pieces with the snow's mass behind them, then those nearer.
                PortraitLifeMath.Shift(0.2f, depthX, depthY, depth, local.width, out float fx0, out float fy0);
                PortraitLifeMath.Shift(0.5f, depthX, depthY, depth, local.width, out float fx1, out float fy1);
                if (lv[(int)PortraitFx.Snow] > 0.01f) FxSnowSheet(local, v, false, fx0, fy0);
                FxDrawPools(local, v, Far, fx0, fy0);
                FxDrawPools(local, v, Mid, fx1, fy1);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's effects: drawing behind the person", e);
            }
            finally
            {
                GUI.color = Color.white;
            }
        }

        /// <summary>
        /// In front of the person (inside the portrait's group, not leaning with them): the near weather with the snow's mass,
        /// the air close by, the light and the weathers' colour over the whole picture, and last its corners darkened, always
        /// with the backdrop alive, as the preview page drew them (much of its atmosphere).
        /// </summary>
        private static void FxFront(Rect local, int pawn, float depth)
        {
            if (Event.current.type != EventType.Repaint) return;
            var v = FxStep(pawn);
            if (v == null || !PortraitFxSprites.Ready()) return;
            try
            {
                var lv = v.level;
                v.tall = local.height / Mathf.Max(1f, local.width);
                PortraitLifeMath.Shift(1.25f, depthX, depthY, depth, local.width, out float dx, out float dy);
                if (lv[(int)PortraitFx.Snow] > 0.01f) FxSnowSheet(local, v, true, dx, dy);
                FxDrawPools(local, v, Near, dx, dy);
                PortraitLifeMath.Shift(1.5f, depthX, depthY, depth, local.width, out float nx, out float ny);
                FxDrawPools(local, v, Nearest, nx, ny);
                if (lv[(int)PortraitFx.Whiteout] > 0.01f) FxWhiteout(local, v, lv[(int)PortraitFx.Whiteout], true);
                FxEach(v, PortraitFx.CloudShadows, (ver, a) => FxClouds(local, v, ver, a));
                FxEach(v, PortraitFx.LowSun, (ver, a) => FxLowSun(local, v, ver, a, true));
                FxEach(v, PortraitFx.Moonlight, (ver, a) => FxMoon(local, ver, a, true));
                FxEach(v, PortraitFx.Eclipse, (ver, a) => FxEclipse(local, ver, a, true));
                FxEach(v, PortraitFx.Darkness, (ver, a) => FxDark(local, ver, a, true));
                FxEach(v, PortraitFx.Toxic, (ver, a) => FxTint(local, ver, a, true));
                FxWeatherTint(local, v);
                if (lv[(int)PortraitFx.HeatWave] > 0.01f)
                {
                    // The heat's warm haze over all as the preview page's (0.1 at a heat wave's usual 0.8), a little warmer low down.
                    FxFill(local, FxPaint(255, 200, 120), 0.12f * lv[(int)PortraitFx.HeatWave]);
                    FxGradient(local, PortraitFxSprites.BottomFade, FxPaint(255, 217, 153), 0.06f * lv[(int)PortraitFx.HeatWave]);
                }
                if (FxFlashNow(v) > 0.01f) FxFlash(local, v, true);
                // A fire's or a lamp's light over the whole picture (FaceEngineFxNear.cs).
                FxFrontNear(local, v);
                // The edges sinking into the dark take the place of the darker corners as the dark comes on.
                float corners = PortraitFxMath.Corners(BackdropAliveOn, lv) * FxEdges(local, v);
                if (PortraitFxOff.Corners) corners = 0f;
                if (corners > 0.01f)
                {
                    GUI.color = FxPaint(0, 0, 0, corners);
                    GUI.DrawTexture(local, PortraitFxSprites.Corners);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's effects: drawing in front of the person", e);
            }
            finally
            {
                GUI.color = Color.white;
            }
        }

        /// <summary>
        /// The mods' weathers' own colour over the whole picture, the person too, as the preview page laid it: the psychic
        /// rain's violet (0.08, breathing by 0.05) and the healing rain's green (0.06, breathing by 0.04), the ash's warm grey
        /// (0.22), the dust's sand (0.18, its colour by version).
        /// </summary>
        private static void FxWeatherTint(Rect local, FxView v)
        {
            var lv = v.level;
            float t = Clock, psychic = lv[(int)PortraitFx.PsychicRain], healing = lv[(int)PortraitFx.HealingRain], ash = lv[(int)PortraitFx.AshRain], dust = lv[(int)PortraitFx.Dust];
            if (psychic > 0.01f) FxFill(local, FxPaint(160, 110, 255), (0.08f + 0.05f * Mathf.Sin(t * 1.4f)) * psychic);
            if (healing > 0.01f) FxFill(local, FxPaint(120, 255, 160), (0.06f + 0.04f * Mathf.Sin(t * 1.2f)) * healing);
            if (ash > 0.01f) FxFill(local, FxPaint(110, 95, 80), 0.22f * ash);
            if (dust > 0.01f) FxFill(local, FxColour(fxDustColours[v.version[(int)PortraitFx.Dust] % fxDustColours.Length]), 0.18f * dust);
        }

        /// <summary>An effect drawn at its level, its old version fading out under the new one while a new version blends in.</summary>
        private static void FxEach(FxView v, PortraitFx fx, Action<int, float> draw)
        {
            float level = v.level[(int)fx];
            if (level < 0.005f) return;
            float f = v.fade[(int)fx];
            if (f < 1f) draw(v.before[(int)fx], level * (1f - f));
            draw(v.version[(int)fx], level * f);
        }

        /// <summary>Every pool's pieces at one depth, each effect's own way.</summary>
        private static void FxDrawPools(Rect local, FxView v, int depth, float dx, float dy)
        {
            foreach (var kv in v.pools)
            {
                if (kv.Key % 4 != depth) continue;
                var fx = (PortraitFx)(kv.Key / 4);
                var pool = kv.Value;
                if (fx >= PortraitFx.Firelight)
                {
                    // What falls from the person is drawn with them; a fire's and a room's pieces their own way (FaceEngineFxNear.cs).
                    if (!PortraitFxMath.OnPerson(fx)) FxDrawNear(local, v, fx, depth, pool, dx, dy);
                    continue;
                }
                switch (fx)
                {
                    case PortraitFx.Rain:
                    case PortraitFx.PsychicRain when depth != Mid:
                    case PortraitFx.HealingRain when depth != Mid:
                    case PortraitFx.Hurricane when depth != Nearest:
                        FxDrawDrops(local, v, fx, pool, dx, dy);
                        break;
                    default:
                        FxDrawBits(local, v, fx, depth, pool, dx, dy);
                        break;
                }
            }
        }

        /// <summary>
        /// Falling drops as streaks, drawn in the slant's frame: the picture turned about its middle by the wind's slant
        /// (steeper in a hurricane) with the version's own lean and swing on it, the drops falling straight down in it; solid
        /// lines as the preview page drew them, at least a pixel and a half wide. Only the drops over the picture are drawn.
        /// </summary>
        private static void FxDrawDrops(Rect local, FxView v, PortraitFx fx, FxPool pool, float dx, float dy)
        {
            float slant = FxRainSlant(v, fx);
            float angle = v.windRight ? -slant : slant;
            float w = local.width, h = local.height, t = Clock, cx = local.center.x, cy = local.center.y;
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad), sin = Mathf.Sin(angle * Mathf.Deg2Rad);
            var saved = GUI.matrix;
            try
            {
                if (Mathf.Abs(angle) > 0.1f) UI.RotateAroundPivot(angle, local.center);
                else
                {
                    cos = 1f;
                    sin = 0f;
                }
                var bits = pool.bits;
                for (int i = 0; i < bits.Length; i++)
                {
                    ref var b = ref bits[i];
                    if (!b.on) continue;
                    float pw = Mathf.Max(1.4f, b.vx * w), ph = Mathf.Max(3f, b.len * h);
                    float x = local.x + b.x * w + dx, foot = local.y + b.y * h + dy;
                    // Its foot and its top where they show once the frame is turned: none drawn wholly off the picture.
                    float ux = x - cx, uf = foot - cy, ut = uf - ph;
                    float fx0 = cx + ux * cos - uf * sin, fy0 = cy + ux * sin + uf * cos, fx1 = cx + ux * cos - ut * sin, fy1 = cy + ux * sin + ut * cos;
                    if (Mathf.Max(fx0, fx1) < local.x - pw || Mathf.Min(fx0, fx1) > local.xMax + pw || Mathf.Max(fy0, fy1) < local.y - pw || Mathf.Min(fy0, fy1) > local.yMax + pw) continue;
                    float a = b.alpha;
                    // Rain that comes in sheets: its drops stronger and fainter in slow waves sweeping across.
                    if (FxMotion(fx, b.ver).pattern == PortraitFxPattern.Sheets) a *= 1f + 0.35f * Mathf.Sin(t * 0.9f + b.x * 7f);
                    GUI.color = FxPaint(b.col, Mathf.Clamp01(a));
                    GUI.DrawTexture(new Rect(x - pw / 2f, foot - ph, pw, ph), PortraitFxSprites.Line);
                }
            }
            finally
            {
                GUI.matrix = saved;
            }
        }

        /// <summary>
        /// The slant a rain falls at now, in degrees (to the side the wind blows), with the version's own lean: the wind's (the
        /// preview page's), steeper in a hurricane, half in a psychic rain, all but upright in a healing rain, as the page drew them.
        /// </summary>
        private static float FxRainSlant(FxView v, PortraitFx fx)
        {
            float lean = FxLean(v, fx);
            switch (fx)
            {
                case PortraitFx.Hurricane:
                    return Mathf.Clamp(v.slant + 38f + lean, 55f, 74f);
                case PortraitFx.PsychicRain:
                    return Mathf.Clamp(v.slant * 0.5f + lean, -65f, 65f);
                case PortraitFx.HealingRain:
                    return Mathf.Clamp(Mathf.Min(5f, v.slant) + lean, -65f, 65f);
                default:
                    return Mathf.Clamp(v.slant + lean, -65f, 65f);
            }
        }

        /// <summary>
        /// The mass of a snowfall behind its flakes (far, behind the person) or before them (in front): repeating sheets of
        /// flakes falling and drifting as far as the snow has (FxDrift), the nearer sheet quicker, one as it snows, a second,
        /// denser one toward a blizzard; bigger flakes and fewer, or finer and more, by version. Together with the flakes that
        /// move on their own as many as the preview page's (PortraitFxMath.SnowFlakes).
        /// </summary>
        private static void FxSnowSheet(Rect local, FxView v, bool front, float dx, float dy)
        {
            float level = v.level[(int)PortraitFx.Snow];
            PortraitFxMath.SheetShares(level, 0.08f, 0.9f, out float first, out float second);
            if (first <= 0.01f || PortraitFxSprites.SnowSheets == null) return;
            int ver = v.version[(int)PortraitFx.Snow];
            ref readonly var m = ref FxMotion(PortraitFx.Snow, ver);
            if (m.rhythm == PortraitFxRhythm.Sparse) return;
            float t = Clock, w = local.width, h = local.height;
            float tile = (front ? PortraitFxMath.SnowTileFront : PortraitFxMath.SnowTileBack) * FxSnowBig(ver) * w, dense = tile * PortraitFxMath.SnowTileDense;
            double pace = front ? 1.2 : 0.85;
            float a = (front ? PortraitFxMath.SnowSheetFront : PortraitFxMath.SnowSheetBack)
                      * (m.rhythm == PortraitFxRhythm.Steady ? 1f : Mathf.Clamp(PortraitFxMath.Rhythm(m, t, FxSeed(v, PortraitFx.Snow)), 0f, 1.4f));
            var r = new Rect(local.x + dx, local.y + dy, w, h);
            float sway = 0.03f * Mathf.Sin(t * 0.7f);
            GUI.color = FxPaint(255, 255, 255, Mathf.Clamp01(a * first));
            GUI.DrawTextureWithTexCoords(r, PortraitFxSprites.SnowSheets[0],
                new Rect(FxFrac(sway - v.snowSide * pace * w / tile), FxFrac(v.snowDown * pace * h / tile), w / tile, h / tile));
            if (second <= 0.01f) return;
            GUI.color = FxPaint(255, 255, 255, Mathf.Clamp01(a * second));
            GUI.DrawTextureWithTexCoords(r, PortraitFxSprites.SnowSheets[1],
                new Rect(FxFrac(0.41 + 1.25 * sway - v.snowSide * pace * 1.1 * w / dense), FxFrac(v.snowDown * pace * 1.1 * h / dense), w / dense, h / dense));
        }

        /// <summary>The part of a running total past its whole number, for a repeating texture's offset.</summary>
        private static float FxFrac(double x) => (float)(x - Math.Floor(x));

        /// <summary>
        /// A rain's own lean on the wind's slant, in degrees: its version's angle (fuller as the wind's slant grows) and the
        /// swing of a gusty one; blended from the old version's over the few seconds a new one takes to come in.
        /// </summary>
        private static float FxLean(FxView v, PortraitFx fx)
        {
            float t = Clock, f = v.fade[(int)fx], now = FxLeanOf(v, fx, v.version[(int)fx], t);
            return f >= 1f ? now : Mathf.Lerp(FxLeanOf(v, fx, v.before[(int)fx], t), now, f);
        }

        private static float FxLeanOf(FxView v, PortraitFx fx, int ver, float t)
        {
            ref readonly var m = ref FxMotion(fx, ver);
            return m.slant * (0.4f + 0.6f * Mathf.Clamp01(v.slant / 22f)) + m.swing * Mathf.Sin(t * m.swayRate + (float)PortraitFxMath.Phase(FxSeed(v, fx)) * 6.283f);
        }

        /// <summary>
        /// How broad a flat piece looks as it turns (1 face on, toward 0 edge on), by how it moves: flickering as it tumbles,
        /// edge on and back with each turn of a spiral, turning slowly at each end of a pendulum's swing, little while it streams.
        /// </summary>
        private static float FxFlip(in FxBit b, in PortraitFxMotion m, float t, float rate)
        {
            switch ((PortraitFxStyle)b.mode)
            {
                case PortraitFxStyle.Tumble:
                    return Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(t * rate * 2.6f + b.phase)));
                case PortraitFxStyle.Spiral:
                    return Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(FxTheta(m, b, t))));
                case PortraitFxStyle.Pendulum:
                    return 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(FxTheta(m, b, t)));
                case PortraitFxStyle.Straight:
                case PortraitFxStyle.Stream:
                    return Mathf.Max(0.3f, Mathf.Abs(Mathf.Cos(t * rate * 0.5f + b.phase)));
                default:
                    return Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(t * rate + b.phase)));
            }
        }

        /// <summary>Pieces that are not drops: flakes, stones, leaves, petals, ash, glints, fireflies, moths, dust.</summary>
        private static void FxDrawBits(Rect local, FxView v, PortraitFx fx, int depth, FxPool pool, float dx, float dy)
        {
            float w = local.width, h = local.height, t = Clock;
            int ver = v.version[(int)fx];
            if (fx == PortraitFx.Moths)
            {
                // The light they fly round: its warm glow at the corner (0.55 at its middle, 0.35 of the picture's width round)
                // and the lamp itself, as the preview page drew it.
                FxEach(v, PortraitFx.Moths, (mv, a) =>
                {
                    FxMothLight(mv, out float lx, out float ly);
                    float d = 0.7f * FxSoftWide * w, lamp = Mathf.Max(4f, 0.05f * w);
                    GUI.color = FxPaint(255, 220, 150, Mathf.Clamp01(0.55f * a));
                    GUI.DrawTexture(new Rect(local.x + lx * w - d / 2f, local.y + ly * h - d / 2f, d, d), PortraitFxSprites.Soft);
                    GUI.color = FxPaint(255, 243, 214, Mathf.Clamp01(a));
                    GUI.DrawTexture(new Rect(local.x + lx * w - lamp / 2f, local.y + ly * h - lamp / 2f, lamp, lamp), PortraitFxSprites.Dot);
                });
            }
            var bits = pool.bits;
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                if (!b.on) continue;
                float a = b.alpha, size = b.size * w;
                Texture2D tex;
                float flip = 1f, sizeY = size;
                switch (fx)
                {
                    case PortraitFx.Snow:
                        tex = b.sprite == 100 ? PortraitFxSprites.Soft : b.sprite >= 50 ? FxWonderTex("snow", b.sprite) : b.sprite == 1 ? PortraitFxSprites.Star : b.sprite == 2 ? PortraitFxSprites.Clump : b.sprite == 3 ? PortraitFxSprites.StreakSoft : PortraitFxSprites.Dot;
                        // Never under two pixels or so, so a flake shows on a small portrait as on the preview page.
                        if (b.sprite < 50) size = sizeY = Mathf.Max(size, depth == Near ? 2.6f : 2f);
                        if (b.sprite == 3) sizeY = size * 3f;
                        break;
                    case PortraitFx.Hail:
                        tex = b.sprite == 1 ? PortraitFxSprites.PelletRough : PortraitFxSprites.Pellet;
                        size = sizeY = Mathf.Max(size, 2.2f);
                        if (b.phase > 0f && b.spin == 0f)
                        {
                            // A short trail behind the stone as it falls, leaning with its fall.
                            float tx = local.x + b.x * w + dx, ty = local.y + b.y * h + dy, lean = Mathf.Atan2(b.vx * w, b.vy * h) * Mathf.Rad2Deg;
                            GUI.color = FxPaint(b.col, a * 0.35f);
                            var held = GUI.matrix;
                            if (Mathf.Abs(lean) > 1f) UI.RotateAroundPivot(-lean, new Vector2(tx, ty));
                            GUI.DrawTexture(new Rect(tx - size * 0.3f, ty - size * 5f, size * 0.6f, size * 5f), PortraitFxSprites.StreakSoft);
                            GUI.matrix = held;
                        }
                        break;
                    case PortraitFx.AshRain:
                        tex = b.sprite == 100 ? PortraitFxSprites.Soft : PortraitFxSprites.Ash[b.sprite % 3];
                        size = sizeY = Mathf.Max(size, depth == Near ? 2.6f : 2f);
                        if (b.sprite == 100)
                        {
                            a *= 0.6f + 0.4f * Mathf.Sin(t * 9f + b.phase);
                            size *= 1.6f;
                            sizeY = size;
                        }
                        break;
                    case PortraitFx.Hurricane:
                        tex = b.sprite == 200 ? PortraitFxSprites.Twig : b.sprite == 201 ? PortraitFxSprites.Smear : PortraitFxSprites.Leaves[b.sprite % 5];
                        if (b.sprite == 200) sizeY = size * 0.25f;
                        if (b.sprite == 201) sizeY = size * 0.3f;
                        break;
                    case PortraitFx.PetalStorm:
                        tex = PortraitFxSprites.Petals[b.sprite % 4];
                        flip = FxFlip(b, FxMotion(fx, b.ver), t, 2.2f);
                        break;
                    case PortraitFx.Leaves:
                        tex = b.sprite >= 50 ? FxWonderTex("leaf", b.sprite) : PortraitFxSprites.Leaves[b.sprite % 5];
                        flip = FxFlip(b, FxMotion(fx, b.ver), t, 1.6f);
                        break;
                    case PortraitFx.Petals:
                        if (depth == Mid)
                        {
                            tex = PortraitFxSprites.Soft;
                            a = FxLife(b) * (0.8f + 0.1f * Mathf.Sin(t * 2f + b.phase));
                        }
                        else
                        {
                            tex = b.sprite >= 50 ? FxWonderTex("petal", b.sprite) : PortraitFxSprites.Petals[b.sprite % 4];
                            flip = FxFlip(b, FxMotion(fx, b.ver), t, 2f);
                        }
                        break;
                    case PortraitFx.PsychicRain:
                    case PortraitFx.HealingRain:
                        tex = PortraitFxSprites.Soft;
                        a = FxLife(b) * (fx == PortraitFx.PsychicRain ? 0.7f : 0.55f);
                        break;
                    case PortraitFx.Fireflies:
                    {
                        float glow = PortraitFxMath.FireflyGlow((int)b.len, t, b.phase) * FxLife(b);
                        if (glow < 0.02f) continue;
                        if (b.sprite >= 50)
                        {
                            tex = FxWonderTex("firefly", b.sprite);
                            a = glow;
                            break;
                        }
                        // A broad soft glow round a small bright body, as big and bright as the preview page's.
                        GUI.color = FxPaint(b.col, Mathf.Clamp01(glow));
                        GUI.DrawTexture(new Rect(local.x + b.x * w + dx - size / 2f, local.y + b.y * h + dy - size / 2f, size, size), PortraitFxSprites.Soft);
                        tex = PortraitFxSprites.Dot;
                        size = sizeY = Mathf.Max(2.2f, size * 0.15f);
                        a = glow;
                        break;
                    }
                    case PortraitFx.Moths:
                        tex = b.sprite >= 50 ? FxWonderTex("moth", b.sprite) : PortraitFxSprites.Moths[b.sprite % 3];
                        // Its wing beat by version: quick for the small ones, slow for the big flapper.
                        flip = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(t * FxMotion(fx, b.ver).swayRate + b.phase * 3f));
                        a = FxLife(b);
                        break;
                    case PortraitFx.Dust:
                        tex = b.sprite == 1 ? PortraitFxSprites.Smear : PortraitFxSprites.Dot;
                        if (b.sprite == 1) sizeY = size * 0.25f;
                        else size = sizeY = Mathf.Max(size, 1.6f);
                        break;
                    case PortraitFx.Toxic:
                        tex = PortraitFxSprites.Soft;
                        size = sizeY = Mathf.Max(size * 1.8f, 3f);
                        break;
                    default:
                        continue;
                }
                if (tex == null || a <= 0.01f) continue;
                GUI.color = FxPaint(b.col, Mathf.Clamp01(a));
                float cx = local.x + b.x * w + dx, cy = local.y + b.y * h + dy;
                var r = new Rect(cx - size * flip / 2f, cy - sizeY / 2f, size * flip, sizeY);
                if (b.rot != 0f && (fx == PortraitFx.Leaves || fx == PortraitFx.Petals || fx == PortraitFx.PetalStorm || fx == PortraitFx.AshRain || fx == PortraitFx.Hurricane))
                {
                    var saved = GUI.matrix;
                    UI.RotateAroundPivot(b.rot, new Vector2(cx, cy));
                    GUI.DrawTexture(r, tex);
                    GUI.matrix = saved;
                }
                else GUI.DrawTexture(r, tex);
            }
        }

        /// <summary>How far a piece with a life of its own has come in and not yet gone (0 to 1): it fades in over its first second and out over its last.</summary>
        private static float FxLife(in FxBit b) => b.life <= 0f ? 1f : Mathf.Clamp01(Mathf.Min(b.age / 0.9f, (b.life - b.age) / 0.9f));

        private static Texture2D FxWonderTex(string key, byte sprite)
        {
            var all = PortraitFxSprites.Wonder(key);
            return all == null || all.Length == 0 ? PortraitFxSprites.Dot : all[(sprite - 50) % all.Length];
        }

        private static Color FxColour(Color32 c) => FxPaint(c);

        // The weather's own painted colours (rain, snow, sky light), as the portrait effects paint theirs: these colour the
        // picture, not the window, so they are not interface tokens.
        private static Color FxPaint(byte r, byte g, byte b, float a = 1f)
        {
            Color c = new Color32(r, g, b, 255);
            c.a = a;
            return c;
        }

        private static Color FxPaint(Color32 from, float a = 1f)
        {
            Color c = from;
            c.a = a;
            return c;
        }

        /// <summary>The whole picture washed with a colour.</summary>
        private static void FxFill(Rect local, Color c, float alpha)
        {
            if (alpha <= 0.003f) return;
            c.a = Mathf.Clamp01(alpha);
            GUI.color = c;
            GUI.DrawTexture(local, BaseContent.WhiteTex);
        }

        /// <summary>A gradient laid over the whole picture in a colour, mirrored left to right where asked.</summary>
        private static void FxGradient(Rect local, Texture2D tex, Color c, float alpha, bool mirrored = false)
        {
            if (alpha <= 0.003f) return;
            c.a = Mathf.Clamp01(alpha);
            GUI.color = c;
            if (mirrored) GUI.DrawTextureWithTexCoords(local, tex, new Rect(1f, 0f, -1f, 1f));
            else GUI.DrawTexture(local, tex);
        }

        /// <summary>A repeating picture (clouds, haze) laid over the whole picture at a scale (in picture widths), moved by (<paramref name="u"/>, <paramref name="v"/>) tiles.</summary>
        private static void FxTile(Rect local, Texture2D tex, Color c, float alpha, float scale, float u, float v)
        {
            if (tex == null || alpha <= 0.003f) return;
            c.a = Mathf.Clamp01(alpha);
            GUI.color = c;
            float tw = scale * local.width;
            GUI.DrawTextureWithTexCoords(local, tex, new Rect(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f), local.width / tw, local.height / tw));
        }

        // ---------------- The sky's light, by version ----------------

        // The looks the sky's light is drawn in, kept here so a frame makes nothing new.
        private static readonly float[] fxSunSizes = { 0.5f, 0.38f, 0.62f, 0.45f, 0.55f, 0.42f }, fxSunHeights = { 0.6f, 0.66f, 0.56f, 0.7f, 0.62f, 0.58f };
        private static readonly Color[] fxEclipseRims = { FxPaint(255, 171, 89), FxPaint(240, 240, 255), FxPaint(255, 89, 69), FxPaint(255, 209, 110), FxPaint(178, 209, 255) };
        private static readonly Color[] fxDarkTints = { FxPaint(5, 5, 8), FxPaint(5, 10, 26), FxPaint(8, 8, 10), FxPaint(5, 5, 8), FxPaint(26, 5, 5) };
        private static readonly Color[] fxToxicTints = { FxPaint(178, 199, 82), FxPaint(140, 168, 120), FxPaint(161, 242, 64), FxPaint(171, 153, 92), FxPaint(199, 209, 102) };
        private static readonly float[] fxBowAt = { 0.5f, 0.5f, 0.3f, 0.75f, 0.55f }, fxBowRadius = { 0.85f, 0.85f, 0.7f, 1f, 1f }, fxBowStrength = { 0.32f, 0.3f, 0.32f, 0.2f, 0.28f };
        private static readonly Color[] fxFlashColours = { Color.white, FxPaint(235, 219, 255), FxPaint(214, 230, 255), FxPaint(255, 245, 224), Color.white, FxPaint(199, 219, 255) };

        /// <summary>
        /// The low sun from its side (rising on the left, setting on the right): a warm wash over the backdrop from that side
        /// and the sun's glow low at its edge; in front, a softer warm light over the whole picture from that side. By version
        /// it holds steady, dims now and then as a cloud passes, its glow breathes, thin cloud comes and goes, or it throbs slowly.
        /// </summary>
        private static void FxLowSun(Rect local, FxView v, int ver, float a, bool front)
        {
            ref readonly var m = ref FxMotion(PortraitFx.LowSun, ver);
            float t = Clock;
            a *= PortraitFxMath.Rhythm(m, t, FxSeed(v, PortraitFx.LowSun));
            PortraitFxMath.SunColour(ver, out byte r, out byte g, out byte b);
            var c = FxPaint(r, g, b);
            bool morning = PortraitFxMath.Morning(v.hour);
            if (front)
            {
                // Over the whole picture from the sun's side, the person too, as warm as the preview page's.
                FxGradient(local, PortraitFxSprites.SideGlow, c, 0.32f * a, !morning);
                return;
            }
            FxGradient(local, PortraitFxSprites.SideGlow, c, 0.38f * a, !morning);
            float d = fxSunSizes[ver % 6] * local.width * (1f + m.sway * Mathf.Sin(t * m.swayRate));
            float x = morning ? local.x + 0.04f * local.width : local.xMax - 0.04f * local.width, y = local.y + fxSunHeights[ver % 6] * local.height;
            var glow = c;
            glow.g = Mathf.Min(1f, glow.g + 0.1f);
            glow.b = Mathf.Min(1f, glow.b + 0.1f);
            glow.a = Mathf.Clamp01(0.55f * a);
            GUI.color = glow;
            GUI.DrawTexture(new Rect(x - d / 2f, y - d / 2f, d, d), PortraitFxSprites.Soft);
        }

        /// <summary>
        /// Moonlight: a cool light from above over the backdrop and the moon's glow high at a side (a halo, a misty one, a bright
        /// one by version); in front, the preview page's dark blue over all. By version steady, shimmering slowly, the halo swelling and
        /// shrinking, behind drifting cloud that dims it as it passes, or in long slow waves.
        /// </summary>
        private static void FxMoon(Rect local, int ver, float a, bool front)
        {
            ref readonly var m = ref FxMotion(PortraitFx.Moonlight, ver);
            float t = Clock, r = PortraitFxMath.Rhythm(m, t, 7 * ver + 3), lit = a * r;
            var cool = ver == 1 ? FxPaint(115, 148, 255) : FxPaint(158, 178, 235);
            if (front)
            {
                // The preview page's night: a dark blue over the whole picture, 0.3 under the brightest moon.
                FxFill(local, FxPaint(20, 35, 90), 0.3f * Mathf.Clamp01(lit / PortraitFxMath.MoonFull));
                return;
            }
            FxGradient(local, PortraitFxSprites.TopFade, cool, (ver == 4 ? 0.34f : 0.24f) * lit);
            float x = local.x + (ver % 2 == 0 ? 0.82f : 0.18f) * local.width, y = local.y + 0.12f * local.height, d = (ver == 4 ? 0.5f : 0.36f) * local.width;
            GUI.color = FxPaint(230, 237, 255, Mathf.Clamp01(0.5f * lit));
            GUI.DrawTexture(new Rect(x - d / 2f, y - d / 2f, d, d), PortraitFxSprites.Soft);
            if (ver == 2)
            {
                float hd = d * 1.6f * (1f + m.sway * Mathf.Sin(t * m.swayRate));
                GUI.color = FxPaint(217, 230, 255, 0.22f * a);
                GUI.DrawTexture(new Rect(x - hd / 2f, y - hd / 2f, hd, hd), PortraitFxSprites.Ring);
            }
            // The cloud drifting over the moon, thicker as its light dims.
            if (ver == 3) FxTile(local, PortraitFxSprites.Hazes[1], FxPaint(191, 204, 242), 0.16f * a * (1f + 1.5f * (1f - r)), 2f, t * 0.006f * m.speed, 0.2f);
        }

        /// <summary>
        /// An eclipse: the day darkened, the sun a dark disc with its glowing rim high in the sky, the rim's colour by version;
        /// the rim steady, shimmering, swelling and shrinking, coming and going behind thin cloud, or dimmed by a passing cloud.
        /// </summary>
        private static void FxEclipse(Rect local, int ver, float a, bool front)
        {
            if (front)
            {
                // The preview page's: 0.35 dark at an eclipse's usual 0.9.
                FxFill(local, FxPaint(10, 8, 8), 0.39f * a);
                return;
            }
            ref readonly var m = ref FxMotion(PortraitFx.Eclipse, ver);
            float t = Clock;
            FxFill(local, FxPaint(15, 13, 18), 0.38f * a);
            float x = local.x + (ver % 2 == 0 ? 0.74f : 0.28f) * local.width, y = local.y + 0.14f * local.height, d = 0.22f * local.width;
            float rd = d * (1f + m.sway * Mathf.Sin(t * m.swayRate));
            var rim = fxEclipseRims[ver % fxEclipseRims.Length];
            rim.a = Mathf.Clamp01(0.75f * a * PortraitFxMath.Rhythm(m, t, 11 * ver + 5));
            GUI.color = rim;
            GUI.DrawTexture(new Rect(x - rd, y - rd, 2f * rd, 2f * rd), PortraitFxSprites.Ring);
            GUI.color = FxPaint(8, 8, 10, 0.9f * a);
            GUI.DrawTexture(new Rect(x - d * 0.42f, y - d * 0.42f, d * 0.84f, d * 0.84f), PortraitFxSprites.Dot);
        }

        /// <summary>
        /// Unnatural darkness: the backdrop darkened, wisps of shadow drifting over it (deep, bluish, wispy, red-black by
        /// version); in front, as the preview page drew it, the dark closing in round the head (a quarter dark at the face, all
        /// but black half a picture's width from it). By version the wisps drift one way or back the other, or swirl; the
        /// dark holds, deepens and lifts, breathes, or creeps in from the edges and draws back.
        /// </summary>
        private static void FxDark(Rect local, int ver, float a, bool front)
        {
            ref readonly var m = ref FxMotion(PortraitFx.Darkness, ver);
            var c = fxDarkTints[ver % fxDarkTints.Length];
            float t = Clock, r = PortraitFxMath.Rhythm(m, t, 13 * ver + 1);
            if (front)
            {
                // At its full from three quarters of the darkness's level (the anomaly's first stage a little lighter).
                float k = PortraitFxMath.PageDark * Mathf.Clamp01(a / 0.75f);
                if (m.pattern == PortraitFxPattern.Edges)
                {
                    // Creeping in from the edges and drawing back: the dark drawn wider than the picture, closing in.
                    float creep = Mathf.Clamp01((r - 1f + m.depth) / (2f * Mathf.Max(0.01f, m.depth)));
                    float pad = (1f - creep) * 0.3f * local.width;
                    c.a = Mathf.Clamp01(k);
                    GUI.color = c;
                    GUI.DrawTexture(new Rect(local.x - pad, local.y - pad, local.width + 2f * pad, local.height + 2f * pad), PortraitFxSprites.DarkAround);
                    return;
                }
                c.a = Mathf.Clamp01(k * r);
                GUI.color = c;
                GUI.DrawTexture(local, PortraitFxSprites.DarkAround);
                return;
            }
            FxFill(local, c, 0.45f * a * r);
            // The wisps drifting at the version's pace and way, swirling where it swirls.
            float way = (m.slant - 22f) * Mathf.Deg2Rad, run = 0.016f * m.speed * t;
            float u = Mathf.Cos(way) * run, w = Mathf.Sin(way) * run;
            if (m.style == PortraitFxStyle.Eddy)
            {
                u += m.sway * Mathf.Sin(t * m.swayRate);
                w += m.sway * Mathf.Cos(t * m.swayRate * 0.8f);
            }
            FxTile(local, PortraitFxSprites.Hazes[ver % 3], c, (ver == 2 ? 0.5f : 0.28f) * a, 1.4f, u, w);
        }

        /// <summary>A toxic sky: a sickly haze over the backdrop, its colour by version, drifting at the version's pace and way, thickening and thinning in its rhythm; the preview page's green over the whole picture.</summary>
        private static void FxTint(Rect local, int ver, float a, bool front)
        {
            ref readonly var m = ref FxMotion(PortraitFx.Toxic, ver);
            var c = fxToxicTints[ver % fxToxicTints.Length];
            float t = Clock;
            a *= PortraitFxMath.Rhythm(m, t, 17 * ver + 2);
            if (front)
            {
                // The preview page's green haze over all: 0.22 at the fallout's usual 0.85.
                FxFill(local, FxPaint(130, 170, 40), 0.26f * a);
                return;
            }
            FxFill(local, c, 0.12f * a);
            FxTile(local, PortraitFxSprites.Hazes[(ver + 1) % 3], c, 0.3f * a, 1.7f, (m.slant < 0f ? -1f : 1f) * t * 0.008f * m.speed, t * 0.003f * m.speed);
        }

        /// <summary>
        /// An aurora high in the night sky: curtains of light whose lower edge waves slowly, drawn in narrow columns, in the
        /// version's colours (the lower in front, the upper fainter above it). By version the folds are broad or tight, ripple
        /// slowly or fast, travel one way or the other, and the curtains hold steady, brighten in waves or surges, or dim.
        /// </summary>
        private static void FxAurora(Rect local, int ver, float a)
        {
            ref readonly var m = ref FxMotion(PortraitFx.Aurora, ver);
            PortraitFxMath.AuroraColours(ver, out byte lr, out byte lg, out byte lb, out byte hr, out byte hg, out byte hb);
            const int cols = 40;
            float way = m.spin < 0f ? -1f : 1f, t = Clock * m.speed * way, ripple = Clock * m.swayRate * way, cw = local.width / cols, seed = ver * 1.7f, k = m.scale;
            a *= PortraitFxMath.Rhythm(m, Clock, 19 * ver + 4);
            for (int pass = 0; pass < 2; pass++)
            {
                var c = pass == 0 ? FxPaint(lr, lg, lb) : FxPaint(hr, hg, hb);
                float tall = (pass == 0 ? 0.3f : 0.22f) * local.height;
                for (int i = 0; i < cols; i++)
                {
                    float x = (i + 0.5f) / cols;
                    float edge = 0.3f + m.sway * Mathf.Sin(x * 5f * k + t * 0.3f + seed) + 0.4f * m.sway * Mathf.Sin(x * 13f * k - t * 0.7f) - pass * 0.1f;
                    float strength = (0.55f + 0.45f * Mathf.Sin(x * 9f * k + ripple + seed)) * (pass == 0 ? 0.68f : 0.42f) * a;
                    if (strength <= 0.01f) continue;
                    c.a = Mathf.Clamp01(strength);
                    GUI.color = c;
                    float y = local.y + edge * local.height - tall;
                    GUI.DrawTextureWithTexCoords(new Rect(local.x + i * cw, y, cw + 0.6f, tall), PortraitFxSprites.Curtain, new Rect(Mathf.Repeat(x * 2.3f + seed, 1f), 0f, 1f / cols * 2.3f, 1f));
                }
            }
        }

        /// <summary>
        /// A rainbow behind the land: single or double, centred, to one side, low and wide, or faint, by version; steady,
        /// brightening and fading slowly, coming and going with the light, brighter now and then, or dimmed by a passing cloud.
        /// </summary>
        private static void FxRainbow(Rect local, int ver, float a)
        {
            bool twice = ver == 1 || ver == 4;
            int i = ver % 5;
            var tex = PortraitFxSprites.Rainbows[twice ? 1 : 0];
            float rw = fxBowRadius[i] * local.width * 2f, rh = rw / 2f;
            float foot = local.y + 0.74f * local.height;
            GUI.color = FxPaint(255, 255, 255, Mathf.Clamp01(fxBowStrength[i] * a * PortraitFxMath.Rhythm(FxMotion(PortraitFx.Rainbow, ver), Clock, 23 * ver + 6)));
            GUI.DrawTexture(new Rect(local.x + fxBowAt[i] * local.width - rw / 2f, foot - rh, rw, rh), tex);
        }

        /// <summary>
        /// Cloud shadows passing over the whole picture with the wind, as the preview page drew them: three big soft shadows
        /// (0.3 dark at their middle, fading to nothing at their edge, half to four fifths of the picture's width round)
        /// drifting across and coming round again. By version their size, pace and angle across; steady, thickening and
        /// thinning, in gusts, a big cloud now and then, or in long waves.
        /// </summary>
        private static void FxClouds(Rect local, FxView v, int ver, float a)
        {
            ref readonly var m = ref FxMotion(PortraitFx.CloudShadows, ver);
            int seed = FxSeed(v, PortraitFx.CloudShadows);
            float w = local.width, h = local.height;
            float dark = PortraitFxMath.PageCloud * a * PortraitFxMath.Rhythm(m, Clock, seed);
            if (dark <= 0.003f || PortraitFxSprites.Blob == null) return;
            GUI.color = FxPaint(20, 25, 35, Mathf.Clamp01(dark));
            for (int i = 0; i < 3; i++)
            {
                PortraitFxMath.CloudShadow(i, v.cloudRun, seed, m.scale, m.slant, h / Mathf.Max(1f, w), out float x, out float y, out float r);
                if (!v.windRight) x = 1f - x;
                float d = 2f * r * w;
                GUI.DrawTexture(new Rect(local.x + x * w - d / 2f, local.y + y * h - d / 2f, d, d), PortraitFxSprites.Blob);
            }
        }

        /// <summary>A whiteout at its level, a new version blending over the old one, each driven its own way.</summary>
        private static void FxWhiteout(Rect local, FxView v, float a, bool front)
        {
            float f = v.fade[(int)PortraitFx.Whiteout];
            if (f < 1f) FxWhiteoutOf(local, v, v.before[(int)PortraitFx.Whiteout], a * (1f - f), front);
            FxWhiteoutOf(local, v, v.version[(int)PortraitFx.Whiteout], a * f, front);
        }

        /// <summary>
        /// A whiteout: white haze driven across, behind and thicker in front; by version driven in waves, fast in bursts and
        /// gusts, slower and settling (blue-white), swirling, or flat and still.
        /// </summary>
        private static void FxWhiteoutOf(Rect local, FxView v, int ver, float a, bool front)
        {
            if (a < 0.003f) return;
            ref readonly var m = ref FxMotion(PortraitFx.Whiteout, ver);
            int seed = FxSeed(v, PortraitFx.Whiteout);
            var c = ver == 2 ? FxPaint(224, 237, 255) : Color.white;
            float t = Clock, dir = v.windRight ? -1f : 1f;
            float run = PortraitFxMath.GustTravel(m, t, seed) * 0.12f * m.speed, fall = Mathf.Sin(m.slant * Mathf.Deg2Rad) * run;
            float swirl = m.style == PortraitFxStyle.Eddy ? m.sway * Mathf.Sin(t * m.swayRate) : 0f;
            a *= PortraitFxMath.Rhythm(m, t, seed);
            if (front)
            {
                FxTile(local, PortraitFxSprites.Hazes[(ver + 1) % 3], c, 0.38f * a, 1.3f, dir * run * 1.4f, swirl - fall * 1.4f);
                // The person in the white too, as the preview page hazed the whole picture in a whiteout.
                FxFill(local, c, (ver == 4 ? 0.22f : 0.1f) * a);
                return;
            }
            FxFill(local, c, 0.22f * a);
            FxTile(local, PortraitFxSprites.Hazes[ver % 3], c, 0.4f * a, 1.9f, dir * run, 0.4f + swirl - fall);
        }

        /// <summary>A hurricane's dark gusts sweeping across the backdrop at its level, a new version blending over the old.</summary>
        private static void FxGusts(Rect local, FxView v, float a)
        {
            float f = v.fade[(int)PortraitFx.Hurricane];
            if (f < 1f) FxGustsOf(local, v, v.before[(int)PortraitFx.Hurricane], a * (1f - f));
            FxGustsOf(local, v, v.version[(int)PortraitFx.Hurricane], a * f);
        }

        /// <summary>A hurricane's dark gusts, sweeping across quicker in the version's gusts and darker in its rhythm.</summary>
        private static void FxGustsOf(Rect local, FxView v, int ver, float a)
        {
            if (a < 0.003f) return;
            ref readonly var m = ref FxMotion(PortraitFx.Hurricane, ver);
            int seed = FxSeed(v, PortraitFx.Hurricane);
            float t = Clock, dir = v.windRight ? -1f : 1f;
            a *= PortraitFxMath.Rhythm(m, t, seed);
            FxFill(local, FxPaint(20, 26, 31), (ver == 4 ? 0.32f : 0.2f) * a);
            FxTile(local, PortraitFxSprites.Hazes[ver % 3], FxPaint(31, 36, 41), 0.3f * a, 1.5f, dir * PortraitFxMath.GustTravel(m, t, seed) * 0.35f, t * 0.02f);
        }

        /// <summary>A weather's haze or sky behind the person (hail's, ash's, dust's, the psychic rain's) at its level, a new version blending over the old.</summary>
        private static void FxHaze(Rect local, FxView v, PortraitFx fx, float a)
        {
            float f = v.fade[(int)fx];
            if (f < 1f) FxHazeOf(local, v, fx, v.before[(int)fx], a * (1f - f));
            FxHazeOf(local, v, fx, v.version[(int)fx], a * f);
        }

        private static void FxHazeOf(Rect local, FxView v, PortraitFx fx, int ver, float a)
        {
            if (a < 0.003f) return;
            ref readonly var m = ref FxMotion(fx, ver);
            float t = Clock, run = PortraitFxMath.GustTravel(m, t, FxSeed(v, fx)) * m.speed;
            switch (fx)
            {
                case PortraitFx.Hail:
                    // The hail's sky: green-grey before and while it falls (icy blue in that version).
                    FxFill(local, ver == 3 ? FxPaint(184, 209, 242) : FxPaint(140, 173, 140), 0.14f * a);
                    return;
                case PortraitFx.AshRain:
                    // The ash's haze drifting at the version's pace, quicker sideways where the ash is driven across.
                    FxTile(local, PortraitFxSprites.Hazes[0], FxPaint(115, 112, 107), 0.22f * a, 1.8f, run * 0.01f * (1f + 2f * Mathf.Abs(FxTan(m))), t * 0.004f * m.speed);
                    return;
                case PortraitFx.Dust:
                {
                    // The dust's haze driven across at the version's pace, quicker in its gusts.
                    var c = FxColour(ver == 1 ? fxDustColours[1] : ver == 2 ? fxDustColours[2] : fxDustColours[3]);
                    float dir = v.windRight ? 1f : -1f;
                    FxTile(local, PortraitFxSprites.Hazes[ver % 3], c, (ver == 4 ? 0.32f : 0.18f) * a, 1.6f, -dir * run * 0.08f, t * 0.01f);
                    return;
                }
                case PortraitFx.PsychicRain:
                    FxFill(local, FxColour(FxRainColour(v, fx, ver)), 0.07f * a * (0.6f + 0.4f * Mathf.Sin(t * 0.8f)));
                    return;
            }
        }

        /// <summary>
        /// How bright the map's lightning shows on the picture now (0 to 1): its strike in the first moments, bright, in the
        /// version's flickers and gone in under a second (<see cref="PortraitFxMath.Strike"/>, the preview page's), or the map's
        /// own flash as the version shows it, whichever is brighter.
        /// </summary>
        private static float FxFlashNow(FxView v) => PortraitFxOff.Scene(PortraitFx.Lightning) ? 0f : FxFlashSeen(v);

        /// <summary>How bright the map's lightning shows on the picture now, its switch in the window "Effects showing now" aside.</summary>
        private static float FxFlashSeen(FxView v)
        {
            if (!v.open) return 0f;
            int ver = PortraitFxMath.Version(v.pawn, v.weatherSpell, PortraitFx.Lightning, 6);
            float f = v.flash > 0.01f ? 0.55f * PortraitFxMath.Flash(ver, v.flash, Clock) : 0f;
            return Mathf.Max(f, PortraitFxMath.Strike(ver, Clock - v.flashAt));
        }

        /// <summary>
        /// The map's lightning on the picture: behind, the bolt in the sky (not in the distant version) and the backdrop lit
        /// up; in front, the whole picture lit, the person too, nearly white at its brightest as the preview page showed it.
        /// As the map's own flash begins and lingers, flickering by version (<see cref="FxFlashNow"/>).
        /// </summary>
        private static void FxFlash(Rect local, FxView v, bool front)
        {
            int ver = PortraitFxMath.Version(v.pawn, v.weatherSpell, PortraitFx.Lightning, 6);
            float f = FxFlashNow(v);
            var c = fxFlashColours[ver % fxFlashColours.Length];
            if (front)
            {
                // As bright as the preview page's strike at its brightest (0.75).
                FxFill(local, c, 0.75f * f);
                return;
            }
            FxFill(local, c, 0.45f * f);
            if (ver == 3) return;
            float bh = v.boltTall * local.height, bw = bh / 4f;
            c.a = Mathf.Clamp01(1.3f * f);
            GUI.color = c;
            GUI.DrawTexture(new Rect(local.x + v.boltX * local.width - bw / 2f, local.y - 0.02f * local.height, bw, bh), PortraitFxSprites.Bolts[v.bolt % PortraitFxSprites.Bolts.Length]);
        }

        /// <summary>A new game or the settings changed: every person's effects start again.</summary>
        private static void ClearFx() => fxViews.Clear();
    }
}
