using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the weather (docs/review-weather.md; 2 December 2026): the faults found in the weather that changes like
/// weather, its record, the disasters' work parties, the rain's washing and the weather mods, each kept fixed. The game's
/// own rains (and nearly every mod's) were read as special weathers for the soaking they give, so the dynamics, the
/// forecasts, the land's reading of itself, the gods' and the rite's rain and the Conclave's drought broken never reached
/// rain; Odyssey's torrential rain is a downpour and its sandstorm dust; the weather's choice is weighed by the game's own
/// list and weights; no record is kept in a vacuum; snow and a drizzle wash nothing; a forecaster gone is let go; a
/// hurricane is a storm; the hail's green sky shows; Quiet Wonders at the hail, the breath and the steam. The weather defs
/// are the game's and the player's mods' own values; the player's save is read as the code reads it.
/// </summary>
public static class ReviewWeatherTests
{
    /// <summary>A weather def as its file has it: name, rain, snow, sand, mood, very good, very bad, poisons, monolith, lightning, worker, overlays.</summary>
    private sealed class Def
    {
        public string name, mood, worker, from;
        public float rain, snow, sand, wind = 1f;
        public bool veryGood, veryBad, poisons, monolith, lightning;
        public string[] overlays = new string[0];
        public WeatherKind want;
    }

    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the weather: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        bool Near(float a, float b, float eps = 1e-4f) => Math.Abs(a - b) < eps;

        // ================= The game's rains are rain, not special weathers =================

        // The values in the game's own files (Core, Anomaly, Odyssey) and the player's mods (Seasonal Weather, ReGrowth,
        // Alpha Biomes, Vanilla Events Expanded, Vanilla Landmarks Expanded, A RimWorld of Magic), 2 December 2026.
        var defs = new List<Def>
        {
            new Def { from = "Core", name = "Clear", want = WeatherKind.Clear },
            new Def { from = "Core", name = "Fog", overlays = new[] { "WeatherOverlay_Fog" }, want = WeatherKind.Fog },
            new Def { from = "Core", name = "Rain", rain = 1f, mood = "SoakingWet", overlays = new[] { "WeatherOverlay_Rain" }, want = WeatherKind.Rain },
            new Def { from = "Core", name = "RainyThunderstorm", rain = 1f, mood = "SoakingWet", lightning = true, overlays = new[] { "WeatherOverlay_Rain" }, want = WeatherKind.Storm },
            new Def { from = "Core", name = "FoggyRain", rain = 1f, mood = "SoakingWet", overlays = new[] { "WeatherOverlay_Fog", "WeatherOverlay_Rain" }, want = WeatherKind.Rain },
            new Def { from = "Core", name = "DryThunderstorm", veryBad = true, lightning = true, want = WeatherKind.DryStorm },
            new Def { from = "Core", name = "SnowGentle", rain = 1f, snow = 0.8f, overlays = new[] { "WeatherOverlay_SnowGentle" }, want = WeatherKind.Snow },
            new Def { from = "Core", name = "SnowHard", rain = 1f, snow = 1.2f, overlays = new[] { "WeatherOverlay_SnowHard" }, want = WeatherKind.Snow },
            new Def { from = "Anomaly", name = "BloodRain", rain = 1f, mood = "SoakingWet", veryBad = true, overlays = new[] { "WeatherOverlay_BloodRain", "WeatherOverlay_BloodFog" }, want = WeatherKind.Special },
            new Def { from = "Anomaly", name = "GrayPall", mood = "GrayPall", monolith = true, overlays = new[] { "WeatherOverlay_GrayPallFog" }, want = WeatherKind.Special },
            new Def { from = "Anomaly", name = "UnnaturalFog", mood = "DeathPall", veryBad = true, overlays = new[] { "WeatherOverlay_DeathpallFog" }, want = WeatherKind.Special },
            new Def { from = "Anomaly", name = "UnnaturalDarkness_Stage1", veryBad = true, want = WeatherKind.Special },
            new Def { from = "Odyssey", name = "TorrentialRain", rain = 1f, mood = "SoakingWet", worker = "WeatherWorker_TorrentialRain", overlays = new[] { "WeatherOverlay_TorrentialRain" }, want = WeatherKind.Downpour },
            new Def { from = "Odyssey", name = "ToxRain", rain = 1f, mood = "ToxWater", veryBad = true, poisons = true, overlays = new[] { "WeatherOverlay_ToxRain" }, want = WeatherKind.Special },
            new Def { from = "Odyssey", name = "Sandstorm", sand = 1.6f, mood = "BlowingSand", overlays = new[] { "WeatherOverlay_SandHard" }, want = WeatherKind.Dust },
            new Def { from = "Odyssey", name = "Blizzard", rain = 1f, snow = 1.5f, overlays = new[] { "WeatherOverlay_SnowBlizzard" }, want = WeatherKind.Snow },
            new Def { from = "Odyssey", name = "BlindFog", overlays = new[] { "WeatherOverlay_FogBlind" }, want = WeatherKind.Fog },
            new Def { from = "Odyssey", name = "Overcast", want = WeatherKind.Cloudy },
            new Def { from = "Odyssey", name = "Windy", wind = 1.5f, want = WeatherKind.Windy },
            new Def { from = "Seasonal Weather", name = "DoubleRainbow", rain = 0.01f, veryGood = true, want = WeatherKind.Special },
            new Def { from = "Seasonal Weather", name = "DryDuststorm", veryBad = true, lightning = true, wind = 2f, overlays = new[] { "SeasonalWeather.WeatherOverlay_DustCloud" }, want = WeatherKind.DryStorm },
            new Def { from = "Seasonal Weather", name = "Dust", overlays = new[] { "SeasonalWeather.WeatherOverlay_DustCloud" }, want = WeatherKind.Dust },
            new Def { from = "Seasonal Weather", name = "Cloudy", want = WeatherKind.Cloudy },
            new Def { from = "Seasonal Weather", name = "FogSnow", rain = 1f, snow = 1.2f, overlays = new[] { "WeatherOverlay_Fog", "WeatherOverlay_SnowHard" }, want = WeatherKind.Snow },
            new Def { from = "ReGrowth", name = "RG_Drizzle", rain = 0.5f, mood = "RG_Wet", want = WeatherKind.Rain },
            new Def { from = "ReGrowth", name = "RG_BoilingRainyThunderstorm", rain = 1f, mood = "SoakingWet", lightning = true, want = WeatherKind.Storm },
            new Def { from = "ReGrowth", name = "RG_ToxicRain", rain = 1f, mood = "SoakingWet", want = WeatherKind.Special },
            new Def { from = "Alpha Biomes", name = "AB_AcidRainWeather", rain = 1f, mood = "SoakingWet", veryBad = true, want = WeatherKind.Special },
            new Def { from = "Alpha Biomes", name = "AB_ReddishRain", rain = 1f, mood = "SoakingWet", overlays = new[] { "WeatherOverlay_BloodRain" }, want = WeatherKind.Rain },
            new Def { from = "Alpha Biomes", name = "AB_PetalStorms", mood = "AB_PetalStorms", want = WeatherKind.Special },
            new Def { from = "Vanilla Events Expanded", name = "VEE_PsychicRain", rain = 1f, mood = "SoakingWet", veryBad = true, want = WeatherKind.Special },
            new Def { from = "Vanilla Events Expanded", name = "VEE_LongNight", veryBad = true, want = WeatherKind.Special },
            new Def { from = "Vanilla Landmarks Expanded", name = "VEE_DustStorm", mood = "VEE_DustStorm", want = WeatherKind.Special },
            new Def { from = "A RimWorld of Magic", name = "TM_HealingRainWD", rain = 1f, mood = "TM_HealingRainTD", want = WeatherKind.Special },
            new Def { from = "Dynamic Atmosphere", name = "DA_HurricaneWeather", rain = 1f, mood = "SoakingWet", veryBad = true, lightning = true, wind = 2.5f, want = WeatherKind.Storm },
            new Def { from = "Dynamic Atmosphere", name = "DA_HurricaneBandsWeather", rain = 1f, mood = "SoakingWet", wind = 1.8f, want = WeatherKind.Storm },
        };
        // The game side's reading (WeatherDynamics.TraitsOf), with its storm test (Flavor.IsStorm: "storm", "thunder", "hurricane").
        bool IsStormName(string name) { string l = name.ToLowerInvariant(); return l.Contains("thunder") || l.Contains("storm") || l.Contains("hurricane"); }
        WeatherTraits Read(Def d, bool before)
        {
            string l = d.name.ToLowerInvariant();
            bool dust = d.sand > 0f || l.Contains("dust") || l.Contains("sand");
            return new WeatherTraits
            {
                rainRate = d.rain, snowRate = d.snow,
                storm = before ? d.lightning || l.Contains("thunder") || l.Contains("storm") : d.lightning || IsStormName(d.name) && !dust,
                fog = d.overlays.Any(o => o.Contains("Fog")) || l.Contains("fog"),
                windy = l.Contains("wind") || (d.wind >= 2.5f && d.rain < 0.1f && d.snow < 0.05f),
                cloudy = l.Contains("cloud") || l.Contains("overcast"),
                dust = dust,
                torrent = !before && WeatherDynamicsMath.Torrential(d.name, d.worker, d.overlays),
                special = before
                    ? d.veryGood || d.poisons || d.monolith || d.mood != null
                    : WeatherDynamicsMath.Special(d.name, d.mood, d.veryGood, d.veryBad, d.poisons, d.monolith, d.lightning)
            };
        }
        foreach (var d in defs)
        {
            var k = WeatherDynamicsMath.KindOf(Read(d, false));
            C(k == d.want, d.from + "'s " + d.name + " is read as " + d.want + " (read " + k + ")");
        }
        // As the defs were read before: every rain with the game's soaking mood was special.
        var wasSpecial = defs.Where(d => WeatherDynamicsMath.KindOf(Read(d, true)) == WeatherKind.Special).Select(d => d.name).ToList();
        C(new[] { "Rain", "RainyThunderstorm", "FoggyRain", "TorrentialRain", "Sandstorm", "RG_Drizzle", "AB_ReddishRain" }.All(wasSpecial.Contains),
            "as read before the review, the game's rain, its thunderstorm, its foggy rain, Odyssey's torrential rain and sandstorm and the mods' drizzles were all special (left out of everything)");
        C(WeatherDynamicsMath.OrdinaryMoods.SequenceEqual(new[] { "SoakingWet", "RG_Wet", "BlowingSand" }) && !WeatherDynamicsMath.OwnMood("SoakingWet") && !WeatherDynamicsMath.OwnMood(null)
          && WeatherDynamicsMath.OwnMood("GrayPall") && WeatherDynamicsMath.OwnMood("DeathPall"),
            "the soaking under rain, ReGrowth's wet and the blowing sand are the ordinary weathers' moods; a pall's is its own");
        C(WeatherDynamicsMath.Special("DryThunderstorm", null, false, true, false, false, true) == false && WeatherDynamicsMath.Special("BloodRain", "SoakingWet", false, true, false, false, false),
            "a very bad storm is weather like any other, a very bad rain without lightning (blood rain) is an event's");
        C(!WeatherDynamicsMath.Torrential("Rain", "WeatherWorker", new[] { "WeatherOverlay_Rain" }) && WeatherDynamicsMath.Torrential("X", null, new[] { "WeatherOverlay_TorrentialRain" })
          && WeatherDynamicsMath.Torrential("X", "WeatherWorker_TorrentialRain", null) && !WeatherDynamicsMath.Torrential(null, null, null),
            "a rain that floods is known by its name, its worker or its overlay");
        var traits = Between(Code("Weather/WeatherDynamics.cs"), "private static WeatherTraits TraitsOf(WeatherDef w)", "// ---------------- The land ----------------");
        C(traits.Contains("storm = lightning || Flavor.IsStorm(w) && !dust") && traits.Contains("WeatherDynamicsMath.Torrential(w.defName, w.workerClass?.Name")
          && traits.Contains("WeatherDynamicsMath.Special(w.defName, w.weatherThought?.defName, w.favorability == Favorability.VeryGood, w.favorability == Favorability.VeryBad")
          && !traits.Contains("w.weatherThought != null"),
            "the game side reads each def as this test does (the mood by name, never any mood at all)");
        string flavor = Between(Code("Flavor.cs"), "public static bool IsStorm(WeatherDef w)", "/// <summary>");
        C(flavor.Contains("n.Contains(\"hurricane\")"), "a hurricane (Dynamic Atmosphere's, Vanilla Psycasts Expanded's) is a storm: caravans wait it out, the record counts its hours");

        // The land as it reads itself: the game's rainforest and temperate forest (their own lists, Core's BiomeDefs).
        float WetShare((string def, float w)[] list, bool before)
        {
            float wet = 0f, all = 0f;
            foreach (var (def, w) in list)
            {
                var d = defs.FirstOrDefault(x => x.name == def);
                if (d == null) continue;
                all += w;
                if (WeatherDynamicsMath.Wet(WeatherDynamicsMath.KindOf(Read(d, before)))) wet += w;
            }
            return all > 0f ? wet / all : 0f;
        }
        var rainforest = new[] { ("Clear", 18f), ("Fog", 1f), ("Rain", 2f), ("DryThunderstorm", 0.3f), ("RainyThunderstorm", 1.7f), ("FoggyRain", 1f), ("SnowGentle", 4f), ("SnowHard", 4f), ("GrayPall", 1f), ("Overcast", 2f), ("TorrentialRain", 0.5f) };
        var temperate = new[] { ("Clear", 18f), ("Fog", 1f), ("Rain", 2f), ("DryThunderstorm", 1f), ("RainyThunderstorm", 1f), ("FoggyRain", 1f), ("SnowGentle", 4f), ("SnowHard", 4f), ("GrayPall", 1f), ("Overcast", 2f) };
        var trop = new BiomeWeather { rainfall = 3000f, coldest = 22f, warmest = 30f, wetShare = WetShare(rainforest, false) };
        var tropBefore = trop;
        tropBefore.wetShare = WetShare(rainforest, true);
        var temp = new BiomeWeather { rainfall = 1100f, coldest = -6f, warmest = 24f, wetShare = WetShare(temperate, false) };
        var tempBefore = temp;
        tempBefore.wetShare = WetShare(temperate, true);
        C(tropBefore.wetShare == 0f && tropBefore.Arid && tempBefore.Arid, "as read before, no land had any rain of its own, so every land was taken for a dry one");
        C(trop.wetShare > 0.12f && !trop.Arid && trop.Humid && temp.wetShare > 0.1f && !temp.Arid && !temp.Humid,
            $"now the rainforest is humid ({trop.wetShare:P0} of its weather rain) and the temperate forest neither ({temp.wetShare:P0})");
        // What that did to the temperature: a clear night, a sunny day, a warm afternoon's rain.
        float NightBefore = WeatherDynamicsMath.TempTarget(WeatherKind.Clear, 0f, true, 0f, tempBefore, 0f, 10f, 0f);
        float NightNow = WeatherDynamicsMath.TempTarget(WeatherKind.Clear, 0f, true, 0f, temp, 0f, 10f, 0f);
        C(Near(NightBefore, -3f) && Near(NightNow, -1.5f), "a clear night in a temperate forest: 1.5 °C colder, not the desert's 3");
        C(Near(WeatherDynamicsMath.TempTarget(WeatherKind.Clear, 0f, false, 0.9f, tropBefore, 0f, 28f, 0f), 1.5f) && Near(WeatherDynamicsMath.TempTarget(WeatherKind.Clear, 0f, false, 0.9f, trop, 0f, 28f, 0f), 0.5f),
            "a sunny day in the rainforest: half a degree warmer, not the desert's one and a half");
        C(WeatherDynamicsMath.TempTarget(WeatherDynamicsMath.KindOf(Read(defs.First(d => d.name == "Rain"), true)), 1f, false, 0.8f, tropBefore, 0f, 30f, 0f) == 0f
          && WeatherDynamicsMath.TempTarget(WeatherDynamicsMath.KindOf(Read(defs.First(d => d.name == "Rain"), false)), 1f, false, 0.8f, trop, 0f, 30f, 0f) < -2f,
            "rain on a hot afternoon cools the air now (it moved nothing while it was read as special)");

        // As read before, nothing moved the rain's weight: a wet spell, a long dry spell breaking, the wet season, an event's pull.
        var rainBefore = WeatherDynamicsMath.KindOf(Read(defs.First(d => d.name == "Rain"), true));
        var rainNow = WeatherDynamicsMath.KindOf(Read(defs.First(d => d.name == "Rain"), false));
        var wetSpell = WeatherNow.Calm;
        wetSpell.wetRun = 3;
        var dryBreaks = WeatherNow.Calm;
        dryBreaks.dryRun = 10;
        var pulled = WeatherNow.Calm;
        WeatherDynamicsMath.AddPull(ref pulled, "rain", 1.8f);
        C(new[] { wetSpell, dryBreaks, pulled }.All(s => WeatherDynamicsMath.Factor(rainBefore, s, temp) == 1f),
            "as read before, a wet spell, a dry spell breaking and the long rains' pull left the rain exactly as the game weighs it");
        C(WeatherDynamicsMath.Factor(rainNow, wetSpell, temp) > 1.3f && WeatherDynamicsMath.Factor(rainNow, dryBreaks, temp) > 1f && WeatherDynamicsMath.Factor(rainNow, pulled, temp) > 1.5f,
            "now a wet spell holds, a long dry spell breaks with rain and the long rains bring rain");

        // Sixty years on the test's rainforest (no Seasonal Weather), as read now, against the game alone.
        var lands = WeatherDynamicsTests.Lands();
        var tropLand = lands.First(l => l.name.StartsWith("tropical rainforest", StringComparison.Ordinal));
        var game = WeatherDynamicsTests.Simulate(tropLand, false, 5, 60);
        var fixedNow = WeatherDynamicsTests.Simulate(tropLand, true, 5, 60);
        C(fixedNow.meanWetRun > game.meanWetRun * 1.15f && fixedNow.wetSeasonShare > fixedNow.drySeasonShare * 1.5f,
            $"read now, a rainforest's rains come in spells ({fixedNow.meanWetRun:0.0} days against the game's {game.meanWetRun:0.0}) and in a wet season ({fixedNow.wetSeasonShare:P0} of its days wet against {fixedNow.drySeasonShare:P0})");
        float ratio = game.wetShare > 0f ? fixedNow.wetShare / game.wetShare : 1f;
        C(ratio > 0.8f && ratio < 1.25f, $"and over the years about the rain the game alone gives ({fixedNow.wetShare:P0} of days against {game.wetShare:P0})");

        // Everything else that looks for the land's rain finds it again.
        C(Code("Gods/OnMap/GodWeather.cs").Contains("LandOf(map, k => k == WeatherKind.Rain)") && Code("Nature/TiesSeasons.cs").Contains("WeatherDynamics.KindOf(r.weather) == WeatherKind.Rain")
          && Code("Peoples/Events6/DroughtBroken.cs").Contains("Land(map, WeatherKind.Rain).Count > 0"),
            "the gods' rain, the rite's rain at first light and the Conclave's drought broken all look for the land's rain by its kind, which the game's rain now is");
        var forecast = Between(Code("Weather/WeatherDynamics.cs"), "private static void Forecast(Map map, WeatherBook book, int now)", "internal static Pawn BestReader(");
        C(forecast.Contains("KindOf(next) == WeatherKind.Special) return;"), "a forecast is made for any weather but a special one, so rain and a rainy storm are foretold now");

        // ================= The weather's choice by the game's own list and weights =================

        var dyn = Code("Weather/WeatherDynamics.cs");
        var share = Between(dyn, "private static void Share(Map map, WeatherBook book, int tick)", "// ---------------- The temperature ----------------");
        C(share.Contains("var list = Choices(map);") && share.Contains("ws[i] = Commonality(wd, list[i]);") && share.Contains("map.weatherDecider?.WeatherCommonalities")
          && share.Contains("st.factorsTick = tick;") && share.IndexOf("st.factorsTick = tick;", StringComparison.Ordinal) < share.IndexOf("Commonality(wd, list[i])", StringComparison.Ordinal),
            "the shares are worked out on the game's own list (Odyssey's tile weathers too) and weights (rain held off, a big fire's rain, the conditions), the factors empty while asking so the game's weights come back as they are");
        C(forecast.Contains("Choices(map).Where(") && !forecast.Contains("map.Biome.baseWeatherCommonalities"), "a wrong forecast names another weather that could come now, by the game's own weights");

        // ================= No weather record in a vacuum =================

        var book = Code("Weather/WeatherBook.cs");
        var tick = Between(book, "public override void MapComponentTick()", "private void Hour(int tick)");
        C(tick.Contains("bool weather = HasWeather(map);") && tick.Contains("if (weather) Hour(tick);") && tick.Contains("if (weather) RainWash.Hourly(map);")
          && book.Contains("public static bool HasWeather(Map map) => map != null && !map.IsPocketMap && !(map.Biome?.inVacuum ?? false);"),
            "a home in orbit keeps no record of its weather (no coldest night of the void, no season named for it, no disasters, no rain washing)");
        C(dyn.Contains("public static bool Applies(Map map) =>") && Between(dyn, "public static bool Applies(Map map) =>", ";").Contains("inVacuum"),
            "and its weather is never chosen, foretold or let move its temperature there (as before)");

        // ================= Snow and a drizzle wash nothing =================

        C(WeatherMath.WashChance(1f, 0.8f) == 0f && WeatherMath.WashChance(1f, 1.5f) == 0f, "falling snow (the game keeps its rain rate at a rain's) washes nothing");
        C(WeatherMath.WashChance(0.5f, 0f) == 0f && WeatherMath.WashChance(0.1f, 0f) == 0f && WeatherMath.WashChance(float.NaN, 0f) == 0f, "a drizzle (ReGrowth's, at half a rain) washes nothing, as the setting says");
        C(Near(WeatherMath.WashChance(1f, 0f), 0.15f) && Near(WeatherMath.WashChance(5f, 0f), 0.25f), "the game's rain thins a layer in an hour one time in seven, a quarter at most");
        var wash = Code("Weather/RainWash.cs");
        C(wash.Contains("WeatherMath.WashChance(w.RainRate, w.SnowRate)") && wash.Contains("f.Position.Roofed(map)"), "the yard's washing reads it, and never under a roof");
        C(File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Weather.xml")).Contains("A drizzle or falling snow adds nothing"), "the setting's words say so");

        // ================= A forecaster gone =================

        var expose = Between(dyn, "public void Expose()", "Scribe_Collections.Look(ref pulls");
        C(expose.Contains("Scribe.mode == LoadSaveMode.Saving && by != null && by.Discarded") && expose.Contains("by = null;"), "a forecaster gone from the world is not saved by reference");
        var hourly = Between(dyn, "public static void Hourly(Map map, WeatherBook book)", "private static void Forecast(");
        C(hourly.Contains("st.by != null && (st.by.Dead || st.by.Discarded)") && hourly.Contains("st.said = null;") && !Between(hourly, "(st.by.Dead || st.by.Discarded)", "// Whoever got").Contains("st.pin = null"),
            "a dead forecaster's word is dropped from the Overview, and the weather already rolled still comes");

        // ================= The hail's green sky =================

        var hail = Between(Code("Happenings/Workers_Nature.cs"), "public class GameCondition_Hail : GameCondition", "public override void Init()");
        C(hail.Contains("public override SkyTarget? SkyTarget(Map map) => SkyTint.Hail(this, map);") && hail.Contains("public override float SkyTargetLerpFactor(Map map) => SkyTint.HailLerp(this, map);"),
            "the hail's sky turns as its letter says (\"the sky over the hills has turned a sickly green\")");
        var tint = Code("Touches/SkyTint.cs");
        C(tint.Contains("HailComing = new Color(0.92f, 1.04f, 0.88f)") && tint.Contains("c.Coming ? HailComing : HailFalling") && tint.Contains("other is GameCondition_Hail) skies++;")
          && Between(tint, "public static float HailLerp(", "// ---------------- The tint").Contains("Mathf.InverseLerp(0.2f, 0.5f, GenCelestial.CurCelestialSunGlow(map))"),
            "green while it comes, grey-green while it falls, by day only, standing aside for any other condition's sky (colors only: nothing grows or works differently)");

        // ================= Quiet Wonders at the hail, the breath and the steam =================

        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in new[] { "QW_RockChip", "QW_SnowPuff", "QW_Steam", "QW_Vapor" })
            C(flecks.Contains(name) && QuietWondersFxMath.Presets.ContainsKey(name), name + " is one of Quiet Wonders' effects, active in the player's mods, made as its own code makes it");
        var ping = Between(Code("Touches/VisualTouches.cs"), "private static void Ping(Map map, IntVec3 c, bool hit)", "// ---------------- A camp's fire");
        C(ping.Contains("QuietWondersFx.Scatter(map, \"QW_RockChip\", at, hit ? 3 : 1, 0.3f, IceColor, 0.55f)") && ping.Contains("QuietWondersFx.Show(map, \"QW_SnowPuff\", at, IceColor, 0.8f)")
          && ping.IndexOf("if (shown > 0) return;", StringComparison.Ordinal) < ping.IndexOf("map.flecks.CreateFleck(data);", StringComparison.Ordinal),
            "hailstones bounce up and lie a moment (its chips in the ice's colour), a burst of white where a crop is knocked back; the game's pings when it shows nothing");
        var touches = Code("Immersion/WeatherTouches.cs");
        C(touches.Contains("if (QuietWondersFx.Show(map, \"QW_Steam\", at, null, 0.5f)) continue;") && touches.Contains("if (!QuietWondersFx.Show(map, \"QW_Steam\", at)) FleckMaker.ThrowAirPuffUp(at, map);")
          && touches.Contains("if (!QuietWondersFx.Show(map, \"QW_Vapor\", cloud, null, 0.7f)) FleckMaker.ThrowAirPuffUp(cloud, map);"),
            "breath in the cold, steam off a fire's pot and from the sauna's door are its steam (a cloud of vapour when the door stands open), the game's puffs otherwise");

        // ================= The player's save: the weather book read as the code reads it =================

        // Eastern Menistan, 29 November 2026 (Rimfolk 0.344, day 25 of 5500, a tropical rainforest, clear skies).
        string[] savedDays =
        {
            "330000,5500,0,0,18,0,0,0,0,22.3,33.9,26.3,0", "330006,5500,0,6,24,0,0,0,0,20.8,53.8,28.3,0", "330008,5500,0,8,24,15,0,0,0,35,55,28.3,0",
            "330012,5500,0,12,24,17,0,7,17,22.6,40.2,29.9,0", "330020,5500,1,20,24,24,0,0,0,23.9,35.7,30.7,0", "330024,5500,1,24,24,8,0,0,0,21.5,36.6,30.7,0"
        };
        var days = savedDays.Select(WeatherMath.UnpackDay).ToList();
        C(days.All(d => d != null && d.hours > 0) && days[2].Wet && days[3].storm == 7 && days[3].fog == 17 && days[4].Wet,
            "the save's days read back: wet days, a day with seven hours of storm and seventeen of fog");
        var q = WeatherMath.UnpackQuarter("5500,0,5,15,5,0,10,7,33,16.7,55,486,422.5,3,8,,0,0,0,1");
        C(q != null && q.days == 15 && q.wetDays == 5 && q.dryDays == 10 && Near(q.Anomaly, (486f - 422.5f) / 15f, 0.01f) && WeatherMath.NameOf(q, true) == null,
            $"its first season read back: five wet days of fifteen, {q?.Anomaly:0.0} °C over the land's usual, no name (it takes five)");
        var rec = WeatherMath.UnpackRecords("16.7,55,330003,330008,3,8,330000,0,0");
        C(rec != null && Near(rec.hottest, 55f) && rec.since == 330000 && rec.longestWet == 3 && rec.longestDry == 8,
            "its records read back: the hottest 55 °C (in a heat wave in its first days, before records count), the longest rain three days, dry eight");
        var counts = AfterStormMath.CountsFor("5500:flood=1", 5500);
        C(counts.Count == 1 && counts["flood"] == 1 && AfterStormMath.Annals("5500:flood=1", 5500).Single().kind == "flood", "its one disaster, a flood, counted for the year's annals");
        string grown = "";
        for (int y = 5500; y < 5520; y++)
            foreach (var kind in AfterStormMath.Kinds) grown = AfterStormMath.Count(grown, y, kind);
        C(grown.Split('|').Length == 2, "the disasters' count keeps two years at most, however long the game");
        string waiting = "";
        for (int i = 0; i < 40; i++) waiting = AfterStormMath.Add(waiting, AfterStormMath.Kinds[i % AfterStormMath.Kinds.Length], i * 2500);
        C(AfterStormMath.Unpack(waiting).Count <= AfterStormMath.MaxWaiting, "and the parties waiting four at most");
        C(WeatherMath.MaxDays == 30 && WeatherMath.MaxQuarters == 12 && WeatherDynamicsMath.MaxPulls == 6, "the book keeps a month of days, three years of seasons and six pulls: it never grows without end");

        // ================= The notes =================

        string review = Path.Combine(root, "docs", "review-weather.md");
        string text = File.Exists(review) ? File.ReadAllText(review) : "";
        C(text.Contains("## What was checked") && text.Contains("## What was found and changed") && text.Contains("## How often, at the defaults") && text.Contains("## What was left")
          && text.Contains("ReviewWeatherTests"),
            "docs/review-weather.md says what was checked, found, changed, how often each comes and what was left");
        string qw = File.ReadAllText(Path.Combine(root, "docs", "quiet-wonders-land.md"));
        C(qw.Contains("review-weather.md") && qw.Contains("`Touches/VisualTouches.cs`, the hail") && qw.Contains("`Immersion/WeatherTouches.cs`, breath"),
            "docs/quiet-wonders-land.md names the weather's places added");

        return n;
    }
}
