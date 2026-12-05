using System.IO.Compression;
using ColonyCouncil;

/// <summary>
/// The large portrait's effects outdoors (the player's pick of 5 December 2026: rain with variation, lightning, snow by
/// strength and wind, the mods' weathers, the air by season and hour, the sky's light; "a bunch of different variants, at
/// least, like a handful at the very least"; "each of these effects could have ... a appearing and disappearing animation").
/// The pure rules: what each effect should be in a scene, how quickly each comes and goes, the versions and how they are
/// chosen, the numbers they draw with; the names they read found in the player's active mods; and the seams in the game.
/// </summary>
public static class PortraitFxTests
{
    private static PortraitFxScene Out(string weather = "Clear", float rain = 0f, float snow = 0f, float wind = 0.4f, float hour = 13f, float sun = 1f, int season = 1,
        float temp = 18f, float latitude = 30f, int trees = 0, int flowers = 0, bool light = false, bool dry = false, int day = 10, params string[] conditions) =>
        new PortraitFxScene
        {
            open = true, weather = weather, rain = rain, snow = snow, wind = wind, hour = hour, sun = sun, season = season, temp = temp, latitude = latitude, trees = trees,
            flowers = flowers, lightNear = light, dry = dry, day = day, conditions = new HashSet<string>(conditions)
        };

    private static float L(float[] t, PortraitFx fx) => t[(int)fx];

    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "portrait effects: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.Exists(Path.Combine(src, rel)) ? File.ReadAllText(Path.Combine(src, rel)) : "";

        // ---------------- What each effect should be ----------------
        var indoors = Out("Rain", rain: 1.5f);
        indoors.open = false;
        C(PortraitFxMath.Targets(indoors).All(x => x == 0f), "nothing under a roof or where the backdrop shows no open sky");
        var rain = PortraitFxMath.Targets(Out("Rain", rain: 0.75f));
        C(Math.Abs(L(rain, PortraitFx.Rain) - 0.5f) < 0.001f, "rain by its strength (the game's rain rate, full at 1.5)");
        C(L(rain, PortraitFx.PsychicRain) == 0f && L(rain, PortraitFx.Hail) == 0f, "plain rain is only rain");
        var psychic = PortraitFxMath.Targets(Out("VEE_PsychicRain", rain: 0.6f));
        C(L(psychic, PortraitFx.PsychicRain) >= 0.45f && L(psychic, PortraitFx.Rain) == 0f, "psychic rain drawn as itself, not as plain rain");
        var healing = PortraitFxMath.Targets(Out("TM_HealingRainWD", rain: 0.3f));
        C(L(healing, PortraitFx.HealingRain) >= 0.4f && L(healing, PortraitFx.Rain) == 0f, "healing rain drawn as itself");
        var hurricane = PortraitFxMath.Targets(Out("VPE_Hurricane", rain: 2f, wind: 2f));
        C(L(hurricane, PortraitFx.Hurricane) == 1f && L(hurricane, PortraitFx.Rain) == 0f, "a hurricane draws its own driven rain");
        var ashRain = PortraitFxMath.Targets(Out("AB_VolcanicAshRain", rain: 1.5f));
        C(L(ashRain, PortraitFx.AshRain) == 1f && Math.Abs(L(ashRain, PortraitFx.Rain) - 0.6f) < 0.001f, "ash rain: ash falling with a lighter rain");
        var ash = PortraitFxMath.Targets(Out("AB_VolcanicAsh"));
        C(L(ash, PortraitFx.AshRain) > 0.5f && L(ash, PortraitFx.Rain) == 0f, "volcanic ash without rain");
        C(L(PortraitFxMath.Targets(Out("TM_HailstormWD", rain: 1f)), PortraitFx.Hail) == 1f, "A RimWorld of Magic's hailstorm hails");
        C(L(PortraitFxMath.Targets(Out("Rain", rain: 1f, conditions: "Council_Hail")), PortraitFx.Hail) == 1f, "Rimfolk's own hailstorm hails, whatever the weather");
        C(L(PortraitFxMath.Targets(Out("AB_PetalStorms")), PortraitFx.PetalStorm) == 1f, "Alpha Biomes' petal storm");
        C(L(PortraitFxMath.Targets(Out("DoubleRainbow")), PortraitFx.Rainbow) == 1f && L(PortraitFxMath.Targets(Out("Clear", sun: 0.1f, conditions: "DoubleRainbow")), PortraitFx.Rainbow) == 0f,
            "a rainbow by day, never in the dark");
        var snow = PortraitFxMath.Targets(Out("SnowGentle", snow: 0.6f, season: 3, temp: -4f));
        C(Math.Abs(L(snow, PortraitFx.Snow) - 0.4f) < 0.001f && L(snow, PortraitFx.Whiteout) == 0f, "gentle snow by its strength, no whiteout");
        C(L(PortraitFxMath.Targets(Out("VEE_Whiteout", snow: 1.5f)), PortraitFx.Whiteout) > L(PortraitFxMath.Targets(Out("Blizzard", snow: 1.5f)), PortraitFx.Whiteout)
          && L(PortraitFxMath.Targets(Out("Blizzard", snow: 1.5f)), PortraitFx.Whiteout) > 0f, "a whiteout thicker than a blizzard, both driven white");
        C(L(PortraitFxMath.Targets(Out("SnowHard", snow: 1.5f, wind: 1.8f)), PortraitFx.Whiteout) > 0f && L(PortraitFxMath.Targets(Out("SnowHard", snow: 1.5f, wind: 0.5f)), PortraitFx.Whiteout) == 0f,
            "hard snow in a gale whitens the air, in still air it doesn't");
        float d1 = L(PortraitFxMath.Targets(Out("UnnaturalDarkness_Stage1", sun: 0f)), PortraitFx.Darkness), d2 = L(PortraitFxMath.Targets(Out("UnnaturalDarkness_Stage2", sun: 0f)), PortraitFx.Darkness);
        C(d1 > 0f && d2 > d1, "the anomaly's darkness, deeper at its second stage");
        C(L(PortraitFxMath.Targets(Out("UnnaturalDarkness_Stage2", sun: 0f)), PortraitFx.Moonlight) == 0f, "no moonlight in unnatural darkness");
        C(L(PortraitFxMath.Targets(Out("VEE_LongNight", sun: 0f)), PortraitFx.Darkness) > 0f && L(PortraitFxMath.Targets(Out("AB_ForsakenNight", sun: 0f)), PortraitFx.Darkness) > 0f,
            "the long night and the forsaken nights are dark");

        // ---------------- The air ----------------
        C(L(PortraitFxMath.Targets(Out(season: 2, trees: 3)), PortraitFx.Leaves) > 0f && L(PortraitFxMath.Targets(Out(season: 2, trees: 0)), PortraitFx.Leaves) == 0f,
            "autumn leaves only where trees grow near");
        C(L(PortraitFxMath.Targets(Out(season: 2, trees: 6, wind: 1.5f)), PortraitFx.Leaves) > L(PortraitFxMath.Targets(Out(season: 2, trees: 1, wind: 0.2f)), PortraitFx.Leaves),
            "more leaves with more trees and more wind");
        C(L(PortraitFxMath.Targets(Out(season: 1, trees: 6)), PortraitFx.Leaves) == 0f, "no falling leaves in summer");
        C(L(PortraitFxMath.Targets(Out(season: 0, flowers: 2, temp: 12f)), PortraitFx.Petals) > 0f && L(PortraitFxMath.Targets(Out(season: 0, temp: 12f)), PortraitFx.Petals) == 0f,
            "spring petals where trees or flowers grow");
        C(L(PortraitFxMath.Targets(Out(season: 0, flowers: 2, temp: 1f)), PortraitFx.Petals) == 0f, "no petals in a spring frost");
        var night = Out(hour: 23f, sun: 0.05f, season: 1, temp: 20f);
        C(L(PortraitFxMath.Targets(night), PortraitFx.Fireflies) > 0f && L(PortraitFxMath.Targets(Out(season: 1, temp: 20f)), PortraitFx.Fireflies) == 0f, "fireflies on a warm summer night, not by day");
        var desertNight = night;
        desertNight.dry = true;
        C(L(PortraitFxMath.Targets(desertNight), PortraitFx.Fireflies) == 0f, "no fireflies in a desert");
        C(L(PortraitFxMath.Targets(Out(hour: 23f, sun: 0.05f, season: 3, temp: -5f, conditions: "Council_Fireflies")), PortraitFx.Fireflies) == 1f, "Rimfolk's own fireflies at night");
        var lit = night;
        lit.lightNear = true;
        C(L(PortraitFxMath.Targets(lit), PortraitFx.Moths) > 0f && L(PortraitFxMath.Targets(night), PortraitFx.Moths) == 0f, "moths only at a lit light");
        C(L(PortraitFxMath.Targets(Out(dry: true, wind: 1.2f)), PortraitFx.Dust) > 0f && L(PortraitFxMath.Targets(Out(dry: true, wind: 1.2f, rain: 0.5f)), PortraitFx.Dust) == 0f,
            "dust in a dry wind, none in the rain");
        C(L(PortraitFxMath.Targets(Out("Sandstorm")), PortraitFx.Dust) > 0f && L(PortraitFxMath.Targets(Out("DryDuststorm")), PortraitFx.Dust) > 0f, "a sand or dust storm carries dust");

        // ---------------- The sky's light ----------------
        C(L(PortraitFxMath.Targets(Out("Cloudy")), PortraitFx.CloudShadows) > 0f && L(PortraitFxMath.Targets(Out("Cloudy", hour: 23f, sun: 0f)), PortraitFx.CloudShadows) == 0f,
            "cloud shadows on a cloudy day, not at night");
        C(L(PortraitFxMath.Targets(Out("Overcast")), PortraitFx.CloudShadows) == 0f, "no cloud shadows under a sky all overcast");
        int partly = Enumerable.Range(0, 200).Count(d => L(PortraitFxMath.Targets(Out("Clear", day: d)), PortraitFx.CloudShadows) > 0f);
        C(partly > 40 && partly < 110, "about a third of clear days partly cloudy (" + partly + " of 200)");
        C(PortraitFxMath.LowSun(0.4f) > 0.9f && PortraitFxMath.LowSun(0f) == 0f && PortraitFxMath.LowSun(1f) == 0f, "the low sun at dawn and dusk, not in the dark or at noon");
        C(PortraitFxMath.Morning(6f) && !PortraitFxMath.Morning(18f), "the low sun rises in the morning, sets in the evening");
        C(L(PortraitFxMath.Targets(Out(hour: 6f, sun: 0.4f, rain: 1.5f)), PortraitFx.LowSun) < L(PortraitFxMath.Targets(Out(hour: 6f, sun: 0.4f)), PortraitFx.LowSun), "the low sun weaker in rain");
        C(L(PortraitFxMath.Targets(Out(hour: 1f, sun: 0f)), PortraitFx.Moonlight) > 0.5f && L(PortraitFxMath.Targets(Out()), PortraitFx.Moonlight) == 0f, "moonlight at night");
        C(L(PortraitFxMath.Targets(Out(hour: 1f, sun: 0f, conditions: "Aurora")), PortraitFx.Aurora) == 1f && L(PortraitFxMath.Targets(Out(conditions: "Aurora")), PortraitFx.Aurora) == 0f,
            "the game's aurora at night, not by day");
        int north = Enumerable.Range(0, 200).Count(d => L(PortraitFxMath.Targets(Out(hour: 1f, sun: 0f, latitude: 66f, day: d)), PortraitFx.Aurora) > 0f);
        int south = Enumerable.Range(0, 200).Count(d => L(PortraitFxMath.Targets(Out(hour: 1f, sun: 0f, latitude: 20f, day: d)), PortraitFx.Aurora) > 0f);
        C(north > 30 && north < 90 && south == 0, "an aurora some nights far from the equator, never near it (" + north + " of 200)");
        C(L(PortraitFxMath.Targets(Out(conditions: "Eclipse")), PortraitFx.Eclipse) > 0f && L(PortraitFxMath.Targets(Out(hour: 22f, sun: 0f, conditions: "Eclipse")), PortraitFx.Eclipse) == 0f,
            "an eclipse by day");
        C(L(PortraitFxMath.Targets(Out(conditions: "ToxicFallout")), PortraitFx.Toxic) > 0f && L(PortraitFxMath.Targets(Out(conditions: "NuclearFallout")), PortraitFx.Toxic) > 0f, "a toxic sky in fallout");
        C(L(PortraitFxMath.Targets(Out(conditions: "HeatWave")), PortraitFx.HeatWave) > 0f && L(PortraitFxMath.Targets(Out(temp: 45f)), PortraitFx.HeatWave) > 0f
          && L(PortraitFxMath.Targets(Out(temp: 30f)), PortraitFx.HeatWave) == 0f, "a heat wave's shimmer, or a fierce heat's");

        // ---------------- Coming and going ----------------
        foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx)))
        {
            PortraitFxMath.InOut(fx, out float comeIn, out float goOut);
            C(comeIn > 0f && goOut >= comeIn, fx + " comes in and goes out over time, going no quicker than coming");
        }
        PortraitFxMath.InOut(PortraitFx.Hail, out float hailIn, out _);
        PortraitFxMath.InOut(PortraitFx.Rainbow, out float bowIn, out _);
        C(hailIn < bowIn, "hail sets in quicker than a rainbow appears");
        float up = PortraitFxMath.Approach(PortraitFx.Rain, 0f, 1f, 1f), down = 1f - PortraitFxMath.Approach(PortraitFx.Rain, 1f, 0f, 1f);
        C(up > 0f && up < 0.5f && down > 0f && down < up, "rain comes in over seconds and thins out more slowly still");
        float lv = 0f;
        for (int i = 0; i < 1200; i++) lv = PortraitFxMath.Approach(PortraitFx.Aurora, lv, 1f, 0.1f);
        C(lv == 1f, "an effect settles on its strength");
        C(PortraitFxMath.Active(0f, 50) == 0 && PortraitFxMath.Active(1f, 50) == 50 && PortraitFxMath.Active(0.5f, 50) == 25 && PortraitFxMath.Active(0.02f, 50) >= 1,
            "pieces about by the effect's strength, at least one while it shows");

        // ---------------- Versions ----------------
        foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx)))
        {
            int vs = PortraitFxMath.Versions(fx);
            C(vs >= 5, fx + " has at least a handful of versions (" + vs + ")");
            var seen = new HashSet<int>(Enumerable.Range(0, 300).Select(p => PortraitFxMath.Version(p, 77, fx, vs)));
            C(seen.Count == vs, fx + ": every version comes up among people");
        }
        C(PortraitFxMath.Version(5, 9, PortraitFx.Rain, 6) == PortraitFxMath.Version(5, 9, PortraitFx.Rain, 6), "the same version all through a spell");
        int changed = Enumerable.Range(0, 100).Count(p => PortraitFxMath.Version(p, 1, PortraitFx.Leaves, 8) != PortraitFxMath.Version(p, 2, PortraitFx.Leaves, 8));
        C(changed > 70, "a new spell or day mostly brings another version (" + changed + " of 100)");
        int alike = Enumerable.Range(0, 100).Count(p => PortraitFxMath.Version(p, 3, PortraitFx.Snow, 6) == PortraitFxMath.Version(p + 1, 3, PortraitFx.Snow, 6));
        C(alike < 35, "two people side by side seldom alike (" + alike + " of 100)");
        C(PortraitFxMath.ByWeather(PortraitFx.Rain) && PortraitFxMath.ByWeather(PortraitFx.Hail) && !PortraitFxMath.ByWeather(PortraitFx.Leaves) && !PortraitFxMath.ByWeather(PortraitFx.LowSun),
            "weather's versions by the spell of weather, the air's and the sky's by the day");

        // ---------------- Numbers they draw with ----------------
        PortraitFxMath.RainDepth(1, 0, 0.2f, out int m0, out float s0, out float l0, out _, out float a0);
        PortraitFxMath.RainDepth(1, 0, 1f, out int m1, out float s1, out float l1, out _, out float a1);
        C(m0 == m1 && s1 > s0 && l1 > l0 && a1 > a0, "heavier rain: faster, longer, stronger drops (more of them by the level)");
        PortraitFxMath.RainDepth(0, 0, 1f, out int far, out float sf, out _, out float wf, out _);
        PortraitFxMath.RainDepth(2, 0, 1f, out int near, out float sn, out _, out float wn, out _);
        C(far > near && sn > sf && wn > wf, "far rain many fine slow drops, near rain few, wide and fast");
        var shapes = new HashSet<string>();
        for (int v = 0; v < 6; v++)
        {
            PortraitFxMath.RainDepth(1, v, 1f, out int mv, out float sv, out float lvv, out float wv, out float av);
            shapes.Add(mv + "|" + sv.ToString("0.000") + "|" + lvv.ToString("0.000") + "|" + wv.ToString("0.0000") + "|" + av.ToString("0.000"));
        }
        C(shapes.Count >= 5, "rain's versions differ in their drops (" + shapes.Count + ")");
        C(PortraitFxMath.Slant(0f, 3f, 1, false) == 0f && PortraitFxMath.Slant(1f, 3f, 1, false) > PortraitFxMath.Slant(0.3f, 3f, 1, false) && PortraitFxMath.Slant(5f, 3f, 1, true) <= 62f,
            "the slant grows with the wind, none in still air, never past 62 degrees");
        var gusts = Enumerable.Range(0, 200).Select(i => PortraitFxMath.Slant(1f, i * 0.1f, 1, true)).ToList();
        C(gusts.Max() - gusts.Min() > 5f, "the wind gusts");
        C(PortraitFxMath.SnowDrift(0f, 1f) == 0f && PortraitFxMath.SnowDrift(1.5f, 1f) > PortraitFxMath.SnowDrift(0.5f, 0.3f), "snow driven harder in a stronger wind");
        var sunColours = new HashSet<string>();
        for (int v = 0; v < 6; v++)
        {
            PortraitFxMath.SunColour(v, out byte r, out byte g, out byte b);
            sunColours.Add(r + "," + g + "," + b);
        }
        C(sunColours.Count == 6, "six colours of the low sun");
        var auroras = new HashSet<string>();
        for (int v = 0; v < 6; v++)
        {
            PortraitFxMath.AuroraColours(v, out byte lr, out byte lg, out byte lb, out byte hr, out byte hg, out byte hb);
            auroras.Add(lr + "," + lg + "," + lb + "/" + hr + "," + hg + "," + hb);
        }
        C(auroras.Count == 6, "six aurora's colourings");
        bool glowOk = true;
        var patterns = new HashSet<string>();
        for (int v = 0; v < 6; v++)
        {
            var row = Enumerable.Range(0, 60).Select(i => PortraitFxMath.FireflyGlow(v, i * 0.13f, 0.4f)).ToList();
            glowOk &= row.All(g => g >= 0f && g <= 1.01f) && row.Max() > 0.3f;
            patterns.Add(string.Join(",", row.Select(g => g.ToString("0.0"))));
        }
        C(glowOk && patterns.Count == 6, "six ways for fireflies to glow, each lighting up");
        C(PortraitFxMath.Flash(0, 0f, 1f) == 0f && Enumerable.Range(0, 6).All(v => PortraitFxMath.Flash(v, 1f, 0.37f) <= 1f && PortraitFxMath.Flash(v, 0.8f, 0.37f) > 0.3f),
            "a flash only while the map's lightning flashes, never brighter than full");

        // ---------------- The names read, in the player's active mods ----------------
        var active = new HashSet<string>();
        string defs = Path.Combine(root, "docs", "player-mods", "defs.tsv.gz");
        if (File.Exists(defs))
        {
            using var gz = new GZipStream(File.OpenRead(defs), CompressionMode.Decompress);
            using var rd = new StreamReader(gz);
            string? line;
            while ((line = rd.ReadLine()) != null)
            {
                var f = line.Split('\t');
                if (f.Length >= 4 && f[3] == "yes") active.Add(f[0] + " " + f[1]);
            }
        }
        string math = Read("UI/Faces/PortraitFxMath.cs"), fxs = Read("UI/Faces/FaceEngineFx.cs"), sprites = Read("UI/Faces/PortraitFxSprites.cs");
        foreach (var name in new[]
                 {
                     "PsychicRain", "VEE_FertileRainsGameCondition", "DoubleRainbow", "VEE_Whiteout", "UnnaturalDarkness", "VEE_LongNight", "Aurora", "Eclipse", "AA_Eclipse", "SunBlocker",
                     "DarkenedSkies", "ToxicFallout", "NuclearFallout", "RadioactiveFallout", "NoxiousHaze", "HeatWave", "AB_VolcanicHeatWave", "UnnaturalHeat", "HeatVentHeat", "VEE_Scorch",
                     "Council_Hail", "Council_Fireflies"
                 })
            C(math.Contains("\"" + name + "\"") && active.Contains("GameConditionDef " + name), "the condition " + name + " is read, and is in the player's active mods");
        foreach (var name in new[] { "QW_Leaf", "QW_FloatLeaf", "QW_Petal", "QW_Firefly", "QW_Moth", "QW_SnowBokeh", "QW_SnowNear" })
            C(sprites.Contains("\"" + name + "\"") && active.Contains("FleckDef " + name), "Quiet Wonders' " + name + " is lent, and is in the player's active mods");
        foreach (var w in new[]
                 {
                     "VEE_PsychicRain", "TM_HealingRainWD", "VPE_Hurricane", "AB_VolcanicAshRain", "AB_VolcanicAsh", "TM_HailstormWD", "AB_PetalStorms", "DoubleRainbow", "Blizzard", "VEE_Whiteout",
                     "UnnaturalDarkness_Stage1", "VEE_LongNight", "AB_ForsakenNight", "Cloudy", "Overcast", "Sandstorm", "VGE_ToxicDustCloud", "VEE_Swelter", "VEE_FertileRains", "VREA_PsychicStorm"
                 })
            C(active.Contains("WeatherDef " + w), "the weather " + w + " the effects know is in the player's active mods");

        // ---------------- The seams ----------------
        string alive = Read("UI/Faces/FaceEngineAlive.cs"), stage = Read("UI/Faces/FaceEngineStage.cs");
        C(alive.Contains("FxRead(p, where, look.hearth);") && alive.Contains("ClearFx();"), "the scene read with the backdrop alive, the effects let go with the faces");
        C(!alive.Contains("RainTile") && !alive.Contains("SnowTile"), "the old rain and snow tiles gone, the haze kept");
        C(stage.Contains("FxBehind(local, s.pawn, depth);") && stage.Contains("FxFront(local, p.thingIDNumber, depth);") && stage.Contains("FxFront(new Rect(0f, 0f, r.width, r.height), p.thingIDNumber, depth);"),
            "drawn behind the person and in front of them, for a painted picture and for the game's own drawing");
        C(stage.IndexOf("GUI.matrix = saved;\n                FxFront", StringComparison.Ordinal) > 0, "the effects in front stay upright whatever the person's lean");
        C(stage.Contains("DrawShimmered(back, s.back"), "the heat's shimmer sways the backdrop itself");
        C(fxs.Contains("BackdropAliveOn") && fxs.Contains("Clock"), "with the setting \"The backdrop alive\", on the movement clock held while the game is paused");
        C(fxs.Contains("SkyTargetLerpFactor") && fxs.Contains("WeatherEvent_LightningFlash"), "lightning from the map's own flashes, no hook");
        C(fxs.Contains("wm.RainRate") && fxs.Contains("wm.SnowRate"), "rain and snow as the game eases them from one weather to the next");
        C(!fxs.Contains("Rand.") && fxs.Contains("System.Random"), "the effects' chance of their own, never the game's");
        C(fxs.Contains("b.on || i >= active") && fxs.Contains("FxEnterFalling"), "pieces past the effect's number finish and are not sent again; new ones come in from the top or the windward side");
        C(fxs.Contains("v.fade[i] = 0f") && fxs.Contains("draw(v.before[(int)fx], level * (1f - f));"), "a new version of a light blends over the old one");
        C(sprites.Contains("shader != \"Mote\"") && sprites.Contains("Graphic_Collection"), "Quiet Wonders' pictures lent only where plainly blended, a random one's whole folder");
        return n;
    }
}
