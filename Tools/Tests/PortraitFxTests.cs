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
            flowers = flowers, lightNear = light, dry = dry, day = day, conditions = new HashSet<string>(conditions), moon = 1f
        };

    private static PortraitFxScene Moon(float hour, float moon)
    {
        var s = Out(hour: hour, sun: 0f);
        s.moon = moon;
        return s;
    }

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
        C(Math.Abs(L(rain, PortraitFx.Rain) - 0.85f * 0.75f) < 0.001f, "rain by its strength (the game's rain rate, every ordinary rain 1)");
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
        // The moon as it is (the player, 5 December 2026: "it's like a flashlight basically on every image ... only have it
        // really in few occasions where the moon is actually super high"): none without a moon, weaker under a thin one and
        // early in the evening; on the person only under a half or full moon well up.
        C(L(PortraitFxMath.Targets(Moon(0f, 0f)), PortraitFx.Moonlight) == 0f && L(PortraitFxMath.Targets(Moon(0f, 0f)), PortraitFx.MoonRim) == 0f, "no moon, no moonlight");
        C(L(PortraitFxMath.Targets(Moon(0f, 0.4f)), PortraitFx.Moonlight) < L(PortraitFxMath.Targets(Moon(0f, 1f)), PortraitFx.Moonlight)
          && L(PortraitFxMath.Targets(Moon(20f, 1f)), PortraitFx.Moonlight) < L(PortraitFxMath.Targets(Moon(0f, 1f)), PortraitFx.Moonlight), "moonlight by the moon's face and height");
        C(L(PortraitFxMath.Targets(Moon(20f, 1f)), PortraitFx.MoonRim) == 0f && L(PortraitFxMath.Targets(Moon(0f, 0.4f)), PortraitFx.MoonRim) == 0f
          && L(PortraitFxMath.Targets(Moon(0f, 1f)), PortraitFx.MoonRim) > 0.9f && L(PortraitFxMath.Targets(Moon(0f, 0.7f)), PortraitFx.MoonRim) > 0f
          && L(PortraitFxMath.Targets(Moon(0f, 0.7f)), PortraitFx.MoonRim) < 0.5f, "the moon's light on the person: a full moon near midnight, a little under a half moon, none early or under a thin moon");
        C(PortraitFxMath.MoonHeight(0f) > 0.99f && PortraitFxMath.MoonHeight(12f) == 0f && PortraitFxMath.MoonHeight(18f) < 0.01f && PortraitFxMath.MoonHeight(3f) > 0.6f, "the moon's height over the night");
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

        // At the preview page's level (the player, 5 December 2026: "really, really have the visual effects on the pawn's
        // portrait ... on the level of animation and impact and how it looks like"): the drops where they show, the mass
        // behind them, the strike's flicker, the shading, the shimmer in pixels.
        PortraitFxMath.RainFrame(0f, 1.25f, out float rl, out float rr, out float rt, out float rb);
        C(Math.Abs(rl) < 0.001f && Math.Abs(rr - 1f) < 0.001f && Math.Abs(rt) < 0.001f && Math.Abs(rb - 1f) < 0.001f, "rain falling straight down falls over just the picture");
        bool framed = true, tight = true;
        foreach (float slantDeg in new[] { 12f, 35f, 60f })
            foreach (float tall in new[] { 1f, 1.25f, 1.6f })
            {
                PortraitFxMath.RainFrame(slantDeg, tall, out rl, out rr, out rt, out rb);
                double ang = slantDeg * Math.PI / 180.0, cs = Math.Cos(ang), si = Math.Sin(ang);
                float most = 0f;
                foreach (var (x, y) in new[] { (-0.5, -0.5 * tall), (0.5, -0.5 * tall), (-0.5, 0.5 * tall), (0.5, 0.5 * tall) })
                    foreach (int way in new[] { -1, 1 })
                    {
                        // A corner of the picture seen in the slant's frame, in its shares.
                        float u = (float)(0.5 + x * cs + way * y * si), v = (float)(0.5 + (-way * x * si + y * cs) / tall);
                        framed &= u >= rl - 0.001f && u <= rr + 0.001f && v >= rt - 0.001f && v <= rb + 0.001f;
                        most = Math.Max(most, u);
                    }
                tight &= Math.Abs(most - rr) < 0.002f;
            }
        C(framed && tight, "slanted rain falls over the whole picture, from a frame no wider than the slant needs");
        PortraitFxMath.SheetShares(0.2f, 0.35f, 1f, out float sh1, out float sh2);
        PortraitFxMath.SheetShares(0.6f, 0.35f, 1f, out float sm1, out float sm2);
        PortraitFxMath.SheetShares(1f, 0.35f, 1f, out float sf1, out float sf2);
        C(sh1 == 0f && sh2 == 0f && sm1 > 0.5f && sm2 < sm1 && sf1 == 1f && sf2 == 1f, "a drizzle stays a few drops; the rain's mass behind them grows with it, a second sheet in a downpour");
        C(PortraitFxMath.Strike(4, 0.05f) == 1f && PortraitFxMath.Strike(4, 0.2f) < 0.3f && PortraitFxMath.Strike(4, 0.3f) > 0.6f && PortraitFxMath.Strike(4, 0.6f) < 0.4f,
            "a strike as the preview page's: bright, a short dark gap, bright again, then fading");
        bool strikeOk = true;
        var strikeWays = new HashSet<string>();
        for (int v = 0; v < 6; v++)
        {
            var row = Enumerable.Range(0, 40).Select(i => PortraitFxMath.Strike(v, i * 0.03f)).ToList();
            strikeOk &= row[0] >= 0.5f && row.All(x => x >= 0f && x <= 1f) && PortraitFxMath.Strike(v, 1.6f) == 0f && PortraitFxMath.Strike(v, -0.1f) == 0f;
            strikeWays.Add(string.Join(",", row.Select(x => x.ToString("0.0"))));
        }
        C(strikeOk && strikeWays.Count == 6, "six ways a lightning strikes the picture, each bright at once and gone within two seconds");
        var calm = new float[PortraitFxMath.Count];
        var storm = new float[PortraitFxMath.Count];
        storm[(int)PortraitFx.Rain] = 1f;
        C(PortraitFxMath.Vignette(calm) == 0f && PortraitFxMath.Vignette(storm) > 0.3f && PortraitFxMath.Vignette(storm) <= 0.42f && PortraitFxMath.Vignette(null!) == 0f,
            "the corners shaded in weather and dim light, as the preview page's, never under a clear quiet sky");
        C(PortraitFxMath.ShimmerPixels(0.004f, 192f) >= 1.5f && Math.Abs(PortraitFxMath.ShimmerPixels(0.004f, 600f) - 2.4f) < 0.001f,
            "the heat's shimmer shows on the smallest portrait, at least as far as on the preview page");
        C(PortraitFxMath.ShimmerRows(300f, 1f) == 75 && PortraitFxMath.ShimmerRows(20f, 1f) == 24 && PortraitFxMath.ShimmerRows(4000f, 2f) == 90, "the shimmer in rows of about four pixels, 24 to 90");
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
        var flashes = new HashSet<string>();
        for (int v = 0; v < 6; v++)
            flashes.Add(string.Join(",", Enumerable.Range(0, 40).Select(i => PortraitFxMath.Flash(v, 0.6f, i * 0.017f).ToString("0.00"))));
        C(flashes.Count == 6, "six ways for a lightning's flash to show (" + flashes.Count + ")");

        // ---------------- Motion by version ----------------
        // The player, 5 December 2026: "what is more important is, that there's different kind of animations and angles and
        // intervals and patterns ... And not just the same, so to say, rain pattern over and over again."
        var withPieces = new[]
        {
            PortraitFx.Rain, PortraitFx.Snow, PortraitFx.Hail, PortraitFx.Hurricane, PortraitFx.PetalStorm, PortraitFx.AshRain, PortraitFx.PsychicRain, PortraitFx.HealingRain,
            PortraitFx.Leaves, PortraitFx.Petals, PortraitFx.Fireflies, PortraitFx.Moths, PortraitFx.Dust, PortraitFx.Toxic
        };
        var wondered = new[] { PortraitFx.Snow, PortraitFx.Leaves, PortraitFx.Petals, PortraitFx.Fireflies, PortraitFx.Moths };
        float[] Numbers(PortraitFxMotion m) => new[] { m.speed, m.sway, m.swayRate, m.swing, m.spin, m.slant, m.lift, m.period, m.depth, m.gust, m.gustEvery, m.scale, m.bounce };
        bool Apart(float a, float b) => Math.Abs(a - b) > 0.004f && Math.Abs(a - b) >= 0.2f * Math.Max(Math.Abs(a), Math.Abs(b));
        bool MovesOtherwise(PortraitFxMotion a, PortraitFxMotion b) =>
            a.style != b.style || a.rhythm != b.rhythm || a.pattern != b.pattern || Numbers(a).Zip(Numbers(b), Apart).Any(x => x);
        var allMotions = new List<(PortraitFx fx, int v, PortraitFxMotion m)>();
        foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx)))
        {
            if (fx > PortraitFx.Lightning) break;
            int vs = PortraitFxMath.Versions(fx) + (wondered.Contains(fx) ? 1 : 0);
            var ms = Enumerable.Range(0, vs).Select(v => PortraitFxMath.Motion(fx, v)).ToList();
            for (int v = 0; v < vs; v++) allMotions.Add((fx, v, ms[v]));
            var twins = new List<string>();
            for (int a = 0; a < vs; a++)
                for (int b = a + 1; b < vs; b++)
                    if (!MovesOtherwise(ms[a], ms[b]))
                        twins.Add(a + "/" + b);
            C(twins.Count == 0, fx + ": every version moves its own way, not by colour or picture alone" + (twins.Count > 0 ? " (alike: " + string.Join(", ", twins) + ")" : ""));
            if (withPieces.Contains(fx))
                C(ms.Select(m => m.style).Distinct().Count() >= 2 || ms.Select(m => m.rhythm).Distinct().Count() >= 3,
                    fx + ": its pieces have more than one way of moving, or several rhythms");
            C(PortraitFxMath.Motion(fx, 2).style == ms[2].style && PortraitFxMath.Motion(fx, -1).style == ms[0].style, fx + ": a version's motion is the same each time it is asked");
        }
        foreach (var (fx, v, m) in allMotions)
        {
            bool sane = m.speed > 0f && m.depth >= 0f && m.depth <= 1f && (m.rhythm == PortraitFxRhythm.Steady || m.period > 0f && m.depth > 0f) && m.gust >= 0f && m.gust <= 1f
                        && (m.gust == 0f || m.gustEvery > 0f) && m.scale > 0f && m.bounce >= 0f && m.bounce < 1f && m.lift >= 0f && Math.Abs(m.slant) <= 180f;
            C(sane, fx + " version " + v + ": its motion's numbers are in range");
        }
        var rhythmic = allMotions.Where(x => x.m.rhythm != PortraitFxRhythm.Steady && x.m.rhythm != PortraitFxRhythm.Sparse).ToList();
        C(rhythmic.Select(x => x.fx).Distinct().Count() >= 18, "most effects have a version that comes in a rhythm (" + rhythmic.Select(x => x.fx).Distinct().Count() + ")");
        C(allMotions.Any(x => x.m.rhythm == PortraitFxRhythm.Sparse && x.fx == PortraitFx.Leaves), "one version of the leaves lets them go one at a time");
        foreach (var (fx, v, m) in rhythmic)
        {
            foreach (int seed in new[] { 0, 7, 123457 })
            {
                float most = 0f, least = 9f, jump = 0f;
                double sum = 0;
                int count = 0;
                float step = m.period / 400f;
                float prev = PortraitFxMath.Rhythm(m, 0f, seed);
                for (float t = step; t < m.period * 10f; t += step)
                {
                    float r = PortraitFxMath.Rhythm(m, t, seed);
                    jump = Math.Max(jump, Math.Abs(r - prev));
                    prev = r;
                    most = Math.Max(most, r);
                    least = Math.Min(least, r);
                    sum += r;
                    count++;
                }
                float mean = (float)(sum / count);
                C(jump < 0.06f, fx + " version " + v + ": its rhythm never jumps (" + jump.ToString("0.000") + ")");
                C(least >= 0f && most <= PortraitFxMath.Peak(m) + 0.01f, fx + " version " + v + ": its rhythm never below none nor above its peak");
                C(Math.Abs(mean - 1f) < 0.03f, fx + " version " + v + ": its rhythm averages its level (" + mean.ToString("0.000") + ")");
                C(most - least >= m.depth * 0.9f, fx + " version " + v + ": its rhythm can be seen (" + least.ToString("0.00") + " to " + most.ToString("0.00") + ")");
                if (m.rhythm == PortraitFxRhythm.Volleys)
                    C(most >= 1f + 1.5f * m.depth && least <= 1f - 0.9f * m.depth, fx + " version " + v + ": volleys are a burst, then a lull");
                if (m.rhythm == PortraitFxRhythm.Dips)
                    C(least <= 1f - 0.9f * m.depth && most <= 1f + m.depth / 2f, fx + " version " + v + ": dips now and then, otherwise near its level");
            }
        }
        foreach (var (fx, v, m) in allMotions.Where(x => x.m.gust > 0f))
        {
            float jump = 0f, least = 9f;
            double sum = 0;
            int count = 0;
            float step = m.gustEvery / 400f, prev = PortraitFxMath.Gust(m, 0f, 5, 0.3f);
            bool travels = true;
            for (float t = step; t < m.gustEvery * 10f; t += step)
            {
                float g = PortraitFxMath.Gust(m, t, 5, 0.3f);
                jump = Math.Max(jump, Math.Abs(g - prev));
                prev = g;
                least = Math.Min(least, g);
                sum += g;
                count++;
                float slope = (PortraitFxMath.GustTravel(m, t + 0.01f, 5) - PortraitFxMath.GustTravel(m, t - 0.01f, 5)) / 0.02f;
                travels &= Math.Abs(slope - PortraitFxMath.Gust(m, t, 5)) < 0.03f;
            }
            C(jump < 0.06f && least >= 0f && Math.Abs(sum / count - 1) < 0.03, fx + " version " + v + ": its gusts come and go without a jump, as strong as the wind on average");
            C(travels, fx + " version " + v + ": what drifts with its gusts goes quicker in them and never jumps");
            C(PortraitFxMath.Gust(m, 3f, 5, 0f) != PortraitFxMath.Gust(m, 3f, 5, 1f), fx + " version " + v + ": a gust passes across the picture");
        }
        C(PortraitFxMath.Rhythm(PortraitFxMath.Motion(PortraitFx.Rain, 0), 5f, 1) == 1f && PortraitFxMath.Gust(PortraitFxMath.Motion(PortraitFx.Rain, 0), 5f, 1) == 1f
          && PortraitFxMath.GustTravel(PortraitFxMath.Motion(PortraitFx.Rain, 0), 5f, 1) == 5f, "a steady version holds steady");
        int sync = Enumerable.Range(0, 100).Count(p => Math.Abs(PortraitFxMath.Rhythm(PortraitFxMath.Motion(PortraitFx.Hail, 0), 10f, p) - PortraitFxMath.Rhythm(PortraitFxMath.Motion(PortraitFx.Hail, 0), 10f, p + 1)) < 0.05f);
        C(sync < 40, "two people's volleys seldom in step (" + sync + " of 100)");
        var leafVolley = PortraitFxMath.Motion(PortraitFx.Leaves, 4);
        C(leafVolley.rhythm == PortraitFxRhythm.Volleys && leafVolley.gustEvery == leafVolley.period
          && Enumerable.Range(0, 80).Select(i => i * leafVolley.period / 80f).OrderByDescending(t => PortraitFxMath.Rhythm(leafVolley, t, 9)).Take(1)
              .All(t => PortraitFxMath.Gust(leafVolley, t, 9) > 1.5f), "leaves let go together in a gust");

        // Where pieces come in.
        var rnd = new Random(5);
        foreach (PortraitFxPattern p in Enum.GetValues(typeof(PortraitFxPattern)))
        {
            var at = Enumerable.Range(0, 4000).Select(i => PortraitFxMath.Place(p, (float)rnd.NextDouble(), (float)rnd.NextDouble(), 12f, 3)).ToList();
            var bins = new int[20];
            foreach (var x in at) bins[Math.Min(19, (int)(x * 20))]++;
            C(at.All(x => x >= 0f && x <= 1f), p + ": pieces come in within the picture");
            switch (p)
            {
                case PortraitFxPattern.Windward:
                    C(at.Average() < 0.4f, "thicker toward the windward side (" + at.Average().ToString("0.00") + ")");
                    break;
                case PortraitFxPattern.Low:
                    C(at.Average() > 0.6f, "thicker low (" + at.Average().ToString("0.00") + ")");
                    break;
                case PortraitFxPattern.Clusters:
                case PortraitFxPattern.Columns:
                    C(bins.Max() >= 1.6 * 4000 / 20 && bins.Count(b => b == 0) >= 3, p + ": in patches, with gaps between (" + bins.Max() + ")");
                    break;
                case PortraitFxPattern.Bands:
                case PortraitFxPattern.Sheets:
                    C(bins.Max() >= 1.5 * 4000 / 20 && bins.Min() > 0, p + ": thicker in bands, none empty (" + bins.Max() + "/" + bins.Min() + ")");
                    break;
                default:
                    C(Math.Abs(at.Average() - 0.5f) < 0.03f && bins.Max() < 1.3 * 4000 / 20, p + ": even (" + at.Average().ToString("0.00") + ")");
                    break;
            }
            float drift = 0f;
            for (float t = 0f; t < 60f; t += 0.05f)
                for (int i = 0; i < 6; i++)
                {
                    float u = i / 6f + 0.05f, w = (i * 0.37f) % 1f;
                    float d = Math.Abs(PortraitFxMath.Place(p, u, w, t + 0.05f, 3) - PortraitFxMath.Place(p, u, w, t, 3));
                    drift = Math.Max(drift, Math.Min(d, 1f - d));
                }
            C(drift < 0.01f, p + ": the pattern moves slowly, without a jump");
        }
        C(Math.Abs(PortraitFxMath.Place(PortraitFxPattern.Clusters, 0.5f, 0.1f, 0f, 3) - PortraitFxMath.Place(PortraitFxPattern.Clusters, 0.5f, 0.1f, 30f, 3)) > 0.05f, "the patches wander");

        // The air's own movements: warm columns, eddies, a whirl.
        float upJump = 0f, upMost = 0f;
        for (float t = 0f; t < 200f; t += 0.1f)
            for (float x = -0.3f; x <= 1.3f; x += 0.05f)
            {
                float u = PortraitFxMath.Updraft(x, t, 0.3f, 4);
                upJump = Math.Max(upJump, Math.Abs(PortraitFxMath.Updraft(x, t + 0.1f, 0.3f, 4) - u));
                if (u < 0f || u > 1f) upJump = 9f;
                if (x >= 0f && x <= 1f) upMost = Math.Max(upMost, u);
            }
        C(upJump < 0.05f && upMost > 0.9f, "warm air lifts where a warm column passes, coming and going without a jump");
        float LiftAt(float t) => Enumerable.Range(0, 21).Select(i => i / 20f).OrderByDescending(x => PortraitFxMath.Updraft(x, t, 0.3f, 4)).First();
        C(Math.Abs(LiftAt(0f) - LiftAt(8f)) > 0.1f, "the warm columns drift across");
        bool eddyOk = true;
        for (float x = 0f; x <= 1f; x += 0.1f)
            for (float y = 0f; y <= 1f; y += 0.1f)
            {
                const float h = 0.001f;
                PortraitFxMath.Eddy(x, y, 7f, 0.3f, 2, out float ex, out float ey);
                PortraitFxMath.Eddy(x + h, y, 7f, 0.3f, 2, out float ex1, out _);
                PortraitFxMath.Eddy(x - h, y, 7f, 0.3f, 2, out float ex0, out _);
                PortraitFxMath.Eddy(x, y + h, 7f, 0.3f, 2, out _, out float ey1);
                PortraitFxMath.Eddy(x, y - h, 7f, 0.3f, 2, out _, out float ey0);
                float spread = (ex1 - ex0 + ey1 - ey0) / (2 * h);
                eddyOk &= Math.Abs(ex) <= 1f && Math.Abs(ey) <= 1f && Math.Abs(spread) < 0.05f;
            }
        C(eddyOk, "eddies turn pieces round without gathering or scattering them");
        PortraitFxMath.Vortex(0.5f, 0.48f, 0f, 0.3f, 2, out float vx0, out float vy0);
        bool whirlOk = true;
        float turn = 0f;
        for (float a = 0f; a < 6.28f; a += 0.3f)
            for (float r = 0.02f; r < 0.6f; r += 0.02f)
            {
                PortraitFxMath.Vortex(0.5f + r * (float)Math.Cos(a), 0.48f + r * (float)Math.Sin(a), 0f, 0.3f, 2, out float wx, out float wy);
                whirlOk &= Math.Sqrt(wx * wx + wy * wy) <= 1.0001;
                turn += r * (float)Math.Cos(a) * wy - r * (float)Math.Sin(a) * wx;
            }
        C(whirlOk && Math.Abs(turn) > 1f, "a whirl turns pieces round its eye, never faster than its edge");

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
        C(alive.Contains("FxRead(p, now ?? where, look.hearth);") && alive.Contains("ClearFx();"), "the scene read with the backdrop alive, the effects let go with the faces");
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
        // The motion: the pieces keep theirs, the light and the hazes blend their versions' movements.
        C(fxs.Contains("b.ver = (byte)") && fxs.Contains("FxMotion(fx, b.ver)") && fxs.Contains("PortraitFxMath.Motion((PortraitFx)f, ver)"),
            "each piece moves by the version it came in with, so a new version changes only the pieces still to come");
        C(fxs.Contains("PortraitFxMath.Rhythm(m, Clock, FxSeed(v, fx))") && fxs.Contains("rate *= Mathf.Max(1f, r);") && fxs.Contains("FxRoom(fx, capacity)"),
            "pieces come in their version's rhythm, with room for its most");
        C(fxs.Contains("FxWhiteoutOf(local, v, v.before[") && fxs.Contains("FxGustsOf(local, v, v.before[") && fxs.Contains("FxHazeOf(local, v, fx, v.before[")
          && fxs.Contains("Mathf.Lerp(FxLeanOf(v, fx, v.before[(int)fx], t), now, f)"), "a new version's drift and lean blend in over the old one's, never jump");
        C(!System.Text.RegularExpressions.Regex.IsMatch(fxs, @"\n {12,}(float|int|byte|Color|Color32|Texture2D)\[\]\[?\]? +\w+ *="),
            "nothing made each frame or for each piece: the looks are kept, not made again");
        C(!fxs.Contains("new Color("), "the effects' colours made as the interface asks");
        C(fxs.Contains("PortraitFxMath.Strike(") && fxs.Contains("FxRainSheets(") && fxs.Contains("FxSnowSheet(") && fxs.Contains("PortraitFxMath.Vignette(")
          && sprites.Contains("RainSheets") && sprites.Contains("SnowSheets"), "the strike's flicker, the rain's and snow's mass and the shaded corners drawn");
        return n;
    }
}
