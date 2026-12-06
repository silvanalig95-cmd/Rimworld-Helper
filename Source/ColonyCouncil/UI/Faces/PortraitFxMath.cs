using System;
using System.Collections.Generic;
using Mv = ColonyCouncil.PortraitFxStyle;
using Pt = ColonyCouncil.PortraitFxPattern;
using Rh = ColonyCouncil.PortraitFxRhythm;

namespace ColonyCouncil
{
    /// <summary>
    /// The effects on the large portrait, each its own (the player's pick of 5 December 2026): outdoors rain with variation,
    /// lightning, snow by strength and wind, the mods' weathers, the air by season and hour, the sky's light; at a fire its
    /// light, embers, sparks and smoke; in a room by day the light falling in and dust in it; and on the person, masked to
    /// their shape, wet from the rain, snow on head and shoulders, the low sun's and the moon's light, and what they go
    /// through (cold, ill, too hot, bleeding, asleep). The haze of fog and dust stays as it was (<c>FaceEngineAlive.cs</c>);
    /// these are drawn by <c>FaceEngineFx.cs</c>.
    /// </summary>
    public enum PortraitFx
    {
        Rain,
        Snow,
        Whiteout,
        Hail,
        Hurricane,
        PetalStorm,
        Rainbow,
        AshRain,
        PsychicRain,
        HealingRain,
        Darkness,
        Leaves,
        Petals,
        Fireflies,
        Moths,
        Dust,
        CloudShadows,
        LowSun,
        Moonlight,
        Aurora,
        Eclipse,
        Toxic,
        HeatWave,
        Lightning,
        Firelight,
        Embers,
        Sparks,
        Smoke,
        WindowLight,
        Motes,
        Wet,
        SnowCap,
        SunRim,
        MoonRim,
        Frozen,
        Sick,
        Hot,
        Bleeding,
        Asleep
    }

    /// <summary>
    /// What the large portrait's effects are made from, read from the game every second or two (<c>PortraitFx</c>): under the
    /// open sky where the backdrop shows them; the weather's name and its rain and snow as the game eases them from one weather
    /// to the next; the wind; the hour and the sun's light; the season (0 spring, 1 summer, 2 autumn, 3 winter, -1 none); the
    /// outdoor temperature; the land's latitude either side of the equator; trees and flowering plants near the person; a lit
    /// light near them; a dry land; the game conditions on the map and the world, by name; the days passed, for the day's own
    /// sky; and the weather's overlays by name, for its colours. Wherever they are: in a room (<see cref="room"/>); a lit fire
    /// near them in the same room or the open (<see cref="fire"/> by its size and nearness, <see cref="fireBig"/> a campfire's
    /// or a hearth's rather than a torch's); how wet they are (<see cref="wet"/>, from the game's "Soaking wet" as it wears
    /// off); the snow settled on them (<see cref="snowOn"/>); and what they go through as their portrait's effects read it
    /// (<see cref="cold"/>, <see cref="sick"/>, <see cref="heat"/>, <see cref="bleed"/>, <see cref="asleep"/>; nothing where
    /// the setting for those is off).
    /// </summary>
    public struct PortraitFxScene
    {
        public bool open, dry, lightNear;
        public string weather, overlays;
        public float rain, snow, wind, hour, sun, temp, latitude;
        public int season, trees, flowers, day;
        public ICollection<string> conditions;
        public bool room;
        /// <summary>A room the sky reaches into: part of it open to the sky (the player's mods have no windows), so daylight falls in.</summary>
        public bool skyIn;
        public float fire, fireBig, wet, snowOn;
        /// <summary>How strongly a lit lamp near them (not a fire) lights them (0 to 1), for the dust in its light.</summary>
        public float lamp;
        public float cold, sick, heat, bleed, asleep;
        /// <summary>
        /// How much of the open sky's light the weather takes away as the map is drawn (<see cref="PortraitFxMath.SkyCut"/>):
        /// 0 under a clear sky (and where it is not known), more under rain clouds.
        /// </summary>
        public float skyCut;
        /// <summary>
        /// The moon's light tonight by Rimfolk's own calendar (GodsOnMapMath.Face and MoonLight: 0 no moon, 0.4 thin, 0.7
        /// half, 1 full), the moon the gods' signs go by; 0 where it is not known.
        /// </summary>
        public float moon;
    }

    /// <summary>
    /// The rules of the large portrait's effects, kept pure (no game types) for the tests: how strong each effect should be in a
    /// scene, how quickly it comes and goes, which of its versions a person gets for a spell of weather or a day, and the
    /// numbers each draws with (the player, 5 December 2026: "a bunch of different variants, at least, like a handful at the
    /// very least. So it doesn't look each image the same"; and "each of these effects could have ... a appearing and
    /// disappearing animation ... if the rain becomes hail, or if it becomes morning from night, that these are also kind of
    /// then smoother transitions").
    /// </summary>
    public static class PortraitFxMath
    {
        public static readonly int Count = Enum.GetValues(typeof(PortraitFx)).Length;

        // ---------------- How strong each effect should be ----------------

        /// <summary>
        /// How strong each effect should be now (0 to 1, by <see cref="PortraitFx"/>), from the scene. The weather, the air and
        /// the sky only where the backdrop shows the open sky; a fire's wherever one burns near; the light falling into a room
        /// by day; and what is on the person wherever they are. Lightning is not a level: it follows the map's own flashes.
        /// </summary>
        public static float[] Targets(PortraitFxScene s)
        {
            var t = new float[Count];
            Near(s, t);
            if (!s.open) return t;
            string w = (s.weather ?? "").ToLowerInvariant();
            bool Cond(params string[] names)
            {
                if (s.conditions == null) return false;
                foreach (var n in names)
                    if (s.conditions.Contains(n))
                        return true;
                return false;
            }
            float rain = Clamp(s.rain / 1.5f, 0f, 1f), snow = Clamp(s.snow / 1.5f, 0f, 1f), wind = Math.Max(0f, s.wind);
            bool night = s.sun < 0.25f, day = s.sun > 0.5f;

            // The weathers of their own: drawn as what they are, not as plain rain. A psychic or healing rain at its usual rate
            // (1) at full, as the preview page drew them; a raging wind's debris and dark gusts as a hurricane's without its rain.
            bool psychic = w.Contains("psychicrain") || w.Contains("psychicstorm") || Cond("PsychicRain");
            bool healing = w.Contains("healingrain") || Cond("VEE_FertileRainsGameCondition") || w.Contains("fertilerains");
            bool hurricane = w.Contains("hurricane");
            bool ashRain = w.Contains("volcanicashrain"), ash = !ashRain && w.Contains("volcanicash");
            if (hurricane) t[(int)PortraitFx.Hurricane] = 1f;
            else
            {
                if (GaleOnly(s.weather, s.conditions)) t[(int)PortraitFx.Hurricane] = 0.8f;
                if (psychic) t[(int)PortraitFx.PsychicRain] = Math.Max(0.6f, Clamp(s.rain, 0f, 1f));
                else if (healing) t[(int)PortraitFx.HealingRain] = Math.Max(0.6f, Clamp(s.rain, 0f, 1f));
                else if (ashRain)
                {
                    t[(int)PortraitFx.AshRain] = 1f;
                    t[(int)PortraitFx.Rain] = 0.6f * rain;
                }
                else t[(int)PortraitFx.Rain] = RainLevel(s.rain, s.weather);
            }
            if (ash) t[(int)PortraitFx.AshRain] = 0.75f;
            if (w.Contains("hail") || Cond("Council_Hail")) t[(int)PortraitFx.Hail] = 1f;
            if (w.Contains("petalstorm")) t[(int)PortraitFx.PetalStorm] = 1f;
            if ((w.Contains("rainbow") || Cond("DoubleRainbow")) && s.sun > 0.3f) t[(int)PortraitFx.Rainbow] = 1f;

            // Snow by its strength (hard snow near full, a blizzard full); the air whitened as the preview page did above three
            // quarters of full, thicker in a whiteout or a blizzard, or in hard snow in a gale.
            float snowLevel = SnowLevel(s.snow, s.weather);
            t[(int)PortraitFx.Snow] = snowLevel;
            float white = Clamp((snowLevel - 0.75f) * 3.1f, 0f, 0.78f);
            if (w.Contains("whiteout") || Cond("VEE_Whiteout")) white = Math.Max(white, 0.85f);
            else if (w.Contains("blizzard")) white = Math.Max(white, 0.6f);
            if (snow > 0.6f && wind > 1f) white = Math.Max(white, Clamp((wind - 1f) * 0.5f, 0f, 0.35f));
            t[(int)PortraitFx.Whiteout] = white;

            // Darkness that is not the night's: the anomaly's, the long night, the forsaken nights.
            float dark = 0f;
            if (w.Contains("unnaturaldarkness")) dark = w.EndsWith("2") ? 0.9f : 0.6f;
            if (Cond("UnnaturalDarkness")) dark = Math.Max(dark, 0.8f);
            if (w.Contains("longnight") || Cond("VEE_LongNight")) dark = Math.Max(dark, 0.7f);
            if (w.Contains("forsaken")) dark = Math.Max(dark, 0.55f);
            t[(int)PortraitFx.Darkness] = dark;

            // The air: autumn leaves where trees grow, spring petals where trees or flowers do, fireflies on warm summer nights,
            // moths at a lit light, dust in a dry wind.
            bool wet = rain > 0.5f || snow > 0.3f;
            if (s.season == 2 && s.trees > 0 && s.temp > -10f)
                t[(int)PortraitFx.Leaves] = Clamp(0.3f + 0.1f * Math.Min(s.trees, 6) + 0.15f * Math.Min(wind, 1.5f), 0f, 1f) * (wet ? 0.5f : 1f);
            // Spring petals as many as the preview page's (22) where a few trees or flowers grow, fewer by a single one.
            if (s.season == 0 && s.trees + s.flowers > 0 && s.temp > 4f && rain < 0.6f && snow < 0.05f)
                t[(int)PortraitFx.Petals] = Clamp(0.55f + 0.1f * Math.Min(s.trees + s.flowers, 5), 0f, 1f);
            if (Cond("Council_Fireflies") && night) t[(int)PortraitFx.Fireflies] = 1f;
            else if (night && !s.dry && s.temp > 14f && rain < 0.3f && snow <= 0f && (s.season == 1 || s.season == 0 && s.temp > 18f))
                t[(int)PortraitFx.Fireflies] = 0.7f;
            if (night && s.lightNear && s.temp > 8f && s.season != 3 && rain < 0.4f && snow <= 0f) t[(int)PortraitFx.Moths] = 0.8f;
            if (w.Contains("dust") || w.Contains("sand")) t[(int)PortraitFx.Dust] = 1f;
            else if (s.dry && wind > 0.6f && rain < 0.05f && snow < 0.05f) t[(int)PortraitFx.Dust] = Clamp(0.3f + (wind - 0.6f) * 1.2f, 0f, 1f);

            // The sky's light: cloud shadows on a cloudy or a partly cloudy day, the low sun, moonlight on a clear night, an
            // aurora (the game's, or now and then far from the equator), an eclipse, a toxic sky, a heat wave's shimmer.
            bool clouded = w.Contains("overcast") || w.Contains("fog") || w.Contains("pall") || w.Contains("darkness") || w.Contains("forsaken");
            float clear = (clouded ? 0.3f : 1f - 0.75f * Clamp(rain * 2f + snow * 2f, 0f, 1f)) * SunThrough(s.skyCut);
            if (day && rain < 0.05f && snow < 0.05f && !clouded) t[(int)PortraitFx.CloudShadows] = CloudShadows(s.weather, s.day, s.skyCut);
            t[(int)PortraitFx.LowSun] = LowSun(s.sun) * clear;
            // Moonlight only as the moon gives it: by its face tonight and how high it stands (the player, 5 December 2026, of
            // a portrait at eight in the evening: "it's supposed to be night, and it's like a flashlight basically on every
            // image ... only have it really in few occasions where the moon is actually super high").
            float dusk = Clamp((0.12f - s.sun) / 0.12f, 0f, 1f), moonUp = Clamp(s.moon, 0f, 1f) * MoonHeight(s.hour);
            if (dark <= 0f) t[(int)PortraitFx.Moonlight] = dusk * MoonFull * moonUp * clear;
            if (s.sun < 0.1f && rain < 0.05f && snow < 0.3f && !clouded)
            {
                if (Cond("Aurora")) t[(int)PortraitFx.Aurora] = 1f;
                else if (Math.Abs(s.latitude) >= 58f && DayChance(s.day, 29) < 0.3f) t[(int)PortraitFx.Aurora] = 0.7f;
            }
            if (Cond("Eclipse", "AA_Eclipse", "SunBlocker", "DarkenedSkies") && s.hour >= 6f && s.hour <= 18f) t[(int)PortraitFx.Eclipse] = 0.9f;
            if (Cond("ToxicFallout", "NuclearFallout", "RadioactiveFallout", "NoxiousHaze") || w.Contains("toxicdust")) t[(int)PortraitFx.Toxic] = 0.85f;
            else if (w.Contains("toxrain") || w.Contains("toxicrain")) t[(int)PortraitFx.Toxic] = 0.4f;
            float heat = Cond("HeatWave", "AB_VolcanicHeatWave", "UnnaturalHeat", "HeatVentHeat", "VEE_Scorch") || w.Contains("swelter") ? 0.8f : 0f;
            if (s.temp > 38f && s.sun > 0.4f) heat = Math.Max(heat, Clamp((s.temp - 38f) / 8f, 0f, 1f));
            if (rain > 0.2f) heat *= 0.3f;
            t[(int)PortraitFx.HeatWave] = heat;

            // The light on the person outdoors: the low sun from its side, the moon's from above.
            t[(int)PortraitFx.SunRim] = t[(int)PortraitFx.LowSun];
            // The moon's light on the person only under a half or full moon well up in the sky, strongest at a full moon near midnight.
            if (dark <= 0f) t[(int)PortraitFx.MoonRim] = dusk * Clamp((moonUp - MoonRimFrom) / (1f - MoonRimFrom), 0f, 1f) * clear;
            // Raining on them now: wet at once, by the rain's strength.
            if (rain > 0.15f || hurricane || t[(int)PortraitFx.HealingRain] > 0f || t[(int)PortraitFx.PsychicRain] > 0f)
                t[(int)PortraitFx.Wet] = Math.Max(t[(int)PortraitFx.Wet], Clamp(0.4f + rain, 0f, 1f));
            return t;
        }

        /// <summary>
        /// The effects that do not need the open sky: a fire's light near them with its embers, and a big fire's sparks and
        /// smoke; the light falling into a room by day and dust in it (in a fire's light too); and what is on the person.
        /// </summary>
        private static void Near(PortraitFxScene s, float[] t)
        {
            float fire = Clamp(s.fire, 0f, 1f), big = Clamp(s.fireBig, 0f, 1f);
            if (fire > 0.05f)
            {
                t[(int)PortraitFx.Firelight] = fire;
                t[(int)PortraitFx.Embers] = fire * (0.5f + 0.5f * big);
                // Sparks and a thread of smoke from a campfire or a hearth, not a torch; rain puts the sparks down.
                t[(int)PortraitFx.Sparks] = fire * big * (s.open && s.rain > 0.5f ? 0.4f : 1f);
                t[(int)PortraitFx.Smoke] = fire * big * 0.85f;
            }
            // Daylight falls into a room only where the sky reaches it (a gap in the roof): a closed room is dark by day as on the map.
            if (s.room && s.skyIn && s.sun > 0.35f)
            {
                t[(int)PortraitFx.WindowLight] = Clamp((s.sun - 0.35f) / 0.3f, 0f, 1f) * (s.rain > 0.3f || s.snow > 0.3f ? 0.45f : 0.8f) * (1f - Clamp(s.skyCut, 0f, 0.8f));
                t[(int)PortraitFx.Motes] = 0.4f + 0.3f * t[(int)PortraitFx.WindowLight];
            }
            else if (fire > 0.3f && !s.open) t[(int)PortraitFx.Motes] = 0.3f;
            // Dust in a lamp's light (the options page, the player's pick of 6 December 2026), in a room.
            else if (s.room && s.lamp > 0.3f) t[(int)PortraitFx.Motes] = 0.2f + 0.2f * Clamp(s.lamp, 0f, 1f);
            t[(int)PortraitFx.Wet] = Clamp(s.wet, 0f, 1f);
            t[(int)PortraitFx.SnowCap] = Clamp(s.snowOn, 0f, 1f);
            t[(int)PortraitFx.Frozen] = Clamp(s.cold, 0f, 1f);
            t[(int)PortraitFx.Sick] = Clamp(s.sick, 0f, 1f);
            t[(int)PortraitFx.Hot] = Clamp(s.heat, 0f, 1f);
            t[(int)PortraitFx.Bleeding] = Clamp(s.bleed, 0f, 1f);
            t[(int)PortraitFx.Asleep] = Clamp(s.asleep, 0f, 1f);
        }

        /// <summary>The effects drawn on the person, masked to their shape (where the picture is a painted one).</summary>
        public static bool OnPerson(PortraitFx fx) => fx >= PortraitFx.Wet;

        /// <summary>
        /// The snow settled on the person after <paramref name="ticks"/> more of the game's time, from <paramref name="now"/>:
        /// out in falling snow it builds up (fully in about half an hour of the game's in a heavy fall); in the cold it stays;
        /// in the warm it melts (quicker the warmer). <paramref name="snow"/> is the snow falling on them (0 under a roof).
        /// </summary>
        public static float SnowOn(float now, float snow, float temp, int ticks)
        {
            now = Clamp(now, 0f, 1f);
            if (ticks <= 0) return now;
            if (snow > 0.02f && temp < 2f) return Clamp(now + ticks / 1500f * Clamp(snow, 0.15f, 1.5f), 0f, 1f);
            if (temp < 0f) return now;
            return Clamp(now - ticks / 1500f * (1f + Clamp(temp, 0f, 30f) / 8f), 0f, 1f);
        }

        /// <summary>How wet the game's "Soaking wet" leaves them as it wears off: wet through when new, drying to damp, then dry.</summary>
        public static float WetFrom(bool soaking, int age, int duration)
        {
            if (!soaking) return 0f;
            if (duration <= 0) return 1f;
            return Clamp(1f - 0.8f * age / (float)duration, 0.2f, 1f);
        }

        /// <summary>
        /// How hard it rains in the picture (0 to 1), from the weather's rain rate and its name. Every rain in the game and in the
        /// player's mods has a rate of 1, torrential rain and thunderstorms too, and a drizzle 0.5 (the player, 5 December 2026:
        /// "the rain is like pouring down a lot. And in the image, it looks more like a light drizzle"): an ordinary rain is
        /// strong, a torrential rain or a rainy thunderstorm full, a drizzle light.
        /// </summary>
        public static float RainLevel(float rate, string weather)
        {
            float r = Clamp(rate, 0f, 1f);
            if (r <= 0f) return 0f;
            string w = (weather ?? "").ToLowerInvariant();
            bool heavy = w.Contains("torrential") || w.Contains("thunderstorm") || w.Contains("downpour") || w.Contains("monsoon") || w.Contains("heavyrain");
            return heavy ? r : 0.85f * r;
        }

        /// <summary>
        /// The rain's version for how hard it rains: no near-upright drizzle in a downpour, no fine even rain in a torrential
        /// one, and no heavy streaks or sheets in a drizzle. The others as they are.
        /// </summary>
        public static int RainVersion(int version, float level)
        {
            if (level >= 0.95f)
            {
                if (version == 3) return 1;
                if (version == 0) return 5;
                return version;
            }
            if (level >= 0.6f) return version == 3 ? 1 : version;
            if (level > 0f && level < 0.5f && (version == 1 || version == 4 || version == 5)) return 3;
            return version;
        }

        /// <summary>
        /// How hard it snows in the picture (0 to 1), from the weather's snow rate and its name: the game's gentle snow (0.6)
        /// about half, its hard snow (1.2) near full, a blizzard or a whiteout full (the preview page: light below 0.3, snow,
        /// a blizzard from three quarters).
        /// </summary>
        public static float SnowLevel(float rate, string weather)
        {
            float r = Clamp(rate / 1.3f, 0f, 1f);
            if (r <= 0f) return 0f;
            string w = (weather ?? "").ToLowerInvariant();
            return w.Contains("blizzard") || w.Contains("whiteout") ? Clamp(rate / 0.6f, 0f, 1f) : r;
        }

        /// <summary>A raging wind (Vanilla Expanded's) without a hurricane: its debris and dark gusts drawn as a hurricane's, but no rain of its own.</summary>
        public static bool GaleOnly(string weather, ICollection<string> conditions) =>
            conditions != null && conditions.Contains("VEE_RagingWind") && (weather ?? "").IndexOf("hurricane", StringComparison.OrdinalIgnoreCase) < 0;

        /// <summary>
        /// Cloud shadows on a day without rain or snow: a cloudy day's at full (the preview page's), a windy day's a little
        /// fainter, half of the clear days partly cloudy. Under a sky so dark that the land is all in shade (the weather's sky
        /// and Dynamic Atmosphere's clouds taking more than 0.4 of the light) they fade out, as no single shadow shows there.
        /// </summary>
        public static float CloudShadows(string weather, int day, float skyCut)
        {
            string w = (weather ?? "").ToLowerInvariant();
            float level = w == "cloudy" ? 1f : w.Contains("windy") ? 0.85f : w == "clear" && DayChance(day, 17) < 0.5f ? 0.7f : 0f;
            return level * Clamp((0.7f - skyCut) / 0.3f, 0f, 1f);
        }

        /// <summary>
        /// How much of the open sky's light the weather takes away as the map is drawn (0 none, at most 0.85): the weather's
        /// sky colour against a clear sky's at the same hour (<paramref name="skyLum"/>, <paramref name="clearLum"/>), and
        /// Dynamic Atmosphere's cloud shadows (their cover times their darkness, at the strength it draws them) and its haze
        /// where it is on. The game itself counts the open ground under rain clouds by day as full daylight; the map looks
        /// darker only by these (the player, 5 December 2026: "just because I guess someone is outside during day doesn't
        /// mean they immediately are also in the sun").
        /// </summary>
        public static float SkyCut(float skyLum, float clearLum, float cloudCover, float cloudDark, float haze)
        {
            float tint = clearLum > 0.01f ? Clamp(skyLum / clearLum, 0.25f, 1f) : 1f;
            float clouds = Clamp(cloudCover, 0f, 1f) * Clamp(cloudDark, 0f, 1f);
            float hz = Clamp(haze, 0f, 1f) * 0.3f;
            return Clamp(1f - tint * (1f - clouds) * (1f - hz), 0f, 0.85f);
        }

        /// <summary>
        /// The light where the person stands (0 dark to 1 full daylight): the game's own (<paramref name="glow"/>), and under
        /// the open sky the sky's share cut by the weather, never below the light of lamps and fires there
        /// (<paramref name="lampGlow"/>, the game's light without the sky's).
        /// </summary>
        public static float LightAt(float glow, float lampGlow, bool open, float cut)
        {
            if (float.IsNaN(glow)) glow = 1f;
            if (!open) return Clamp(glow, 0f, 1f);
            if (float.IsNaN(lampGlow)) lampGlow = 0f;
            return Clamp(Math.Max(lampGlow, glow * (1f - Clamp(cut, 0f, 0.85f))), 0f, 1f);
        }

        /// <summary>
        /// How dark it is on the person for the light where they stand (0 to 1): none in full daylight, a little under rain
        /// clouds or at the edge of a lamp's light, all of it in the dark. The person's own colours are taken down that much
        /// (<see cref="PortraitPersonMath.Dark"/>) and the picture sinks into the dark toward its edges (<see cref="EdgeShade"/>).
        /// </summary>
        public static float Shade(float light) => ShadeMost * Clamp((0.8f - light) / 0.8f, 0f, 1f);

        /// <summary>
        /// How dark it is on the person in full dark (no lamp, fire or daylight where they stand): their own colours fully
        /// darkened, a little below the backdrop's darkest step (drawn at 52%), so a night without light looks like night on
        /// the person too (the player, 5 December 2026: "the power being out in the night should really also feel like in the
        /// night, not like under a flashlight"; 6 December 2026, from the options page: "I want a darker room at night to
        /// replace what is now").
        /// </summary>
        public const float ShadeMost = 1f;

        /// <summary>
        /// How dark sleep makes it on the person and round them, whatever the room's light (the options page's "Breath and
        /// edges", the player's pick of 6 December 2026, in place of the deep blue over the whole picture): their own colours
        /// taken down and the picture sinking into the dark at its edges, a little over half way; the breath slower and deeper.
        /// </summary>
        public const float SleepDark = 0.6f;

        /// <summary>How dark it is on and round the person: the room's dark (<see cref="Shade"/>) or sleep's (<see cref="SleepDark"/>), the darker.</summary>
        public static float DarkOn(float shade, float asleep) => Math.Max(Clamp(shade, 0f, 1f), SleepDark * Clamp(asleep, 0f, 1f));

        /// <summary>
        /// How dark the picture is at a distance <paramref name="d"/> from the face (in shares of <see cref="EdgeReach"/>), as the
        /// options page's "Edges into the dark" drew it: clear round the face (a fifth of the way), half dark by about two thirds
        /// of the way, all but black (0.95) from there to the corners.
        /// </summary>
        public static float EdgeShade(float d)
        {
            const float clear = 0.205f, half = 0.642f;
            if (d <= clear) return 0f;
            if (d <= half) return 0.55f * (d - clear) / (half - clear);
            return Math.Min(0.95f, 0.55f + 0.4f * (d - half) / (1f - half));
        }

        /// <summary>How far from the face the edges reach their darkest, in picture widths (the options page: 0.78).</summary>
        public const float EdgeReach = 0.78f;

        /// <summary>How far the edges' texture reaches each way from the face, in picture widths (so it covers the whole picture wherever the face is).</summary>
        public const float EdgeTexHalf = 1.25f;

        /// <summary>
        /// How much of a lamp's light reaches a person <paramref name="dist"/> cells from it, for its glow's reach
        /// <paramref name="radius"/> (0 to 1): all of it within a cell and a half, fading evenly to nothing where its glow ends.
        /// </summary>
        public static float LampReach(float dist, float radius)
        {
            if (!(radius > 1.5f) || dist >= radius) return 0f;
            return Clamp((radius - dist) / (radius - 1.5f), 0f, 1f);
        }

        /// <summary>
        /// A fire that burns up off the floor (a torch, a lantern, candles, a brazier on its stand): not a campfire, a hearth, a
        /// fire pit or a bonfire, and smaller than one. Its glow is drawn at a lamp's height, not low at the foot.
        /// </summary>
        public static bool FireUpHigh(string defName, float size)
        {
            string n = (defName ?? "").ToLowerInvariant();
            if (n.Contains("campfire") || n.Contains("hearth") || n.Contains("fireplace") || n.Contains("firepit") || n.Contains("bonfire") || n.Contains("pyre")) return false;
            return size < 0.9f;
        }

        /// <summary>The moon's height over the night (0 at six in the evening and six in the morning, 1 at midnight); 0 by day.</summary>
        public static float MoonHeight(float hour)
        {
            float h = hour >= 18f ? hour - 18f : hour < 6f ? hour + 6f : -1f;
            return h < 0f ? 0f : (float)Math.Sin(Math.PI * h / 12f);
        }

        /// <summary>The moon's light on the person begins above this (its face times its height): a half moon only near midnight, a full moon from about nine to three.</summary>
        public const float MoonRimFrom = 0.55f;

        /// <summary>Moonlight at its brightest: a full moon at midnight under a clear sky.</summary>
        public const float MoonFull = 0.7f;

        /// <summary>
        /// How much direct sun comes through for the sun's own light (the low sun, a rim of light, moonlight): all under a clear
        /// sky or a few passing clouds, none under heavy cloud.
        /// </summary>
        public static float SunThrough(float cut) => Clamp(1f - (Clamp(cut, 0f, 1f) - 0.1f) / 0.3f, 0f, 1f);

        /// <summary>The low sun at dawn and dusk: strongest at a sun's light of about 0.4, nothing in the dark or full day.</summary>
        public static float LowSun(float sun)
        {
            if (sun <= 0.06f || sun >= 0.8f) return 0f;
            return Clamp(1f - Math.Abs(sun - 0.4f) / 0.36f, 0f, 1f);
        }

        /// <summary>Whether the low sun is the morning's (it rises on the left) or the evening's (it sets on the right).</summary>
        public static bool Morning(float hour) => hour < 12f;

        /// <summary>A number 0 to 1 that is the same for everyone all day, for a day's own sky (a partly cloudy day, an aurora night).</summary>
        public static float DayChance(int day, int salt) => (Hash(day, salt, 7) % 1000u) / 1000f;

        // ---------------- Coming and going ----------------

        /// <summary>
        /// How many seconds an effect takes to come in and to go (about two thirds of the way): hail sets in at once, a rainbow
        /// and the sky's light come slowly; going takes a little longer than coming, as rain thins out before it stops.
        /// </summary>
        public static void InOut(PortraitFx fx, out float comeIn, out float goOut)
        {
            switch (fx)
            {
                case PortraitFx.Hail:
                    comeIn = 1.5f;
                    goOut = 3f;
                    return;
                case PortraitFx.Moths:
                case PortraitFx.Dust:
                    comeIn = 3f;
                    goOut = 4f;
                    return;
                case PortraitFx.Rainbow:
                    comeIn = 9f;
                    goOut = 12f;
                    return;
                case PortraitFx.LowSun:
                case PortraitFx.Moonlight:
                case PortraitFx.CloudShadows:
                case PortraitFx.Toxic:
                    comeIn = 8f;
                    goOut = 10f;
                    return;
                case PortraitFx.Aurora:
                    comeIn = 12f;
                    goOut = 12f;
                    return;
                case PortraitFx.Darkness:
                case PortraitFx.Whiteout:
                case PortraitFx.HeatWave:
                case PortraitFx.Eclipse:
                    comeIn = 6f;
                    goOut = 8f;
                    return;
                case PortraitFx.Firelight:
                case PortraitFx.Embers:
                case PortraitFx.Sparks:
                    comeIn = 2f;
                    goOut = 3f;
                    return;
                case PortraitFx.WindowLight:
                case PortraitFx.SunRim:
                case PortraitFx.MoonRim:
                    comeIn = 8f;
                    goOut = 10f;
                    return;
                case PortraitFx.Wet:
                    comeIn = 3f;
                    goOut = 12f;
                    return;
                case PortraitFx.SnowCap:
                    comeIn = 5f;
                    goOut = 10f;
                    return;
                case PortraitFx.Frozen:
                case PortraitFx.Sick:
                case PortraitFx.Hot:
                case PortraitFx.Bleeding:
                case PortraitFx.Asleep:
                    comeIn = 1.5f;
                    goOut = 2.5f;
                    return;
                default:
                    comeIn = 4f;
                    goOut = 6f;
                    return;
            }
        }

        /// <summary>One step of an effect's level toward its target over <paramref name="dt"/> seconds, by its own times for coming and going.</summary>
        public static float Approach(PortraitFx fx, float now, float target, float dt)
        {
            InOut(fx, out float comeIn, out float goOut);
            return Ease(now, target, dt, target >= now ? comeIn : goOut);
        }

        /// <summary>Easing toward a target, about two thirds of the way in <paramref name="time"/> seconds; settles on it when within a hair.</summary>
        public static float Ease(float now, float target, float dt, float time)
        {
            if (dt <= 0f || float.IsNaN(dt)) return now;
            if (time <= 0f) return target;
            float k = 1f - (float)Math.Exp(-dt / time);
            float v = now + (target - now) * k;
            return Math.Abs(v - target) < 0.001f ? target : v;
        }

        /// <summary>
        /// How many of an effect's pieces (drops, flakes, leaves) are about at a level: the pieces after that many finish what
        /// they are doing (fall out of the picture, burn out) and are not sent again, so an effect thins out as it goes and
        /// fills in as it comes, never all at once. A version meant to have none (<paramref name="most"/> 0) has none.
        /// </summary>
        public static int Active(float level, int most) => level <= 0.01f || most <= 0 ? 0 : Math.Max(1, Math.Min(most, (int)Math.Round(Clamp(level, 0f, 1f) * most)));

        // ---------------- Versions ----------------

        /// <summary>How many versions an effect has (the player: "like a handful at the very least"); Quiet Wonders adds its own to some where it is on.</summary>
        public static int Versions(PortraitFx fx)
        {
            switch (fx)
            {
                case PortraitFx.Leaves:
                    return 8;
                case PortraitFx.Rain:
                case PortraitFx.Snow:
                case PortraitFx.PetalStorm:
                case PortraitFx.Petals:
                case PortraitFx.Fireflies:
                case PortraitFx.LowSun:
                case PortraitFx.Aurora:
                case PortraitFx.Lightning:
                case PortraitFx.Embers:
                case PortraitFx.WindowLight:
                    return 6;
                default:
                    return 5;
            }
        }

        /// <summary>
        /// Which version a person gets for a spell (a spell of weather, a day): the same for as long as it lasts, another for
        /// the next, and two people side by side seldom alike.
        /// </summary>
        public static int Version(int pawn, int spell, PortraitFx fx, int versions) => versions <= 1 ? 0 : (int)(Hash(pawn, spell, (int)fx + 101) % (uint)versions);

        /// <summary>Whether an effect's spell is a spell of weather (a new weather, a new spell) rather than a day.</summary>
        public static bool ByWeather(PortraitFx fx) =>
            fx <= PortraitFx.Darkness || fx == PortraitFx.Dust || fx == PortraitFx.Toxic || fx == PortraitFx.Lightning || fx == PortraitFx.Wet || fx == PortraitFx.SnowCap;

        // ---------------- Numbers the effects draw with ----------------

        // ---------------- The preview page's weather (6 December 2026) ----------------
        // The player: "Please ensure all the effects are really shown exactly the way as in the preview as much as you can ...
        // the whole atmosphere, it's much more realistic in this preview." The page's picture is 400 by 500; its numbers are
        // kept here as shares of the picture's width and height, so a portrait of any size draws them alike.

        /// <summary>
        /// The preview page's rain at a strength (0 to 1), in front of the person or behind them (its two layers): how many drops
        /// it keeps, how fast they fall (picture heights a second, each drop 0.8 to 1.2 of that), how long their streaks (picture
        /// heights), how strong, and how wide (picture widths). It sends its drops over a frame 1.6 picture widths wide and from
        /// above the picture, so about <see cref="PageRainSeen"/> of them are over the picture at a time.
        /// </summary>
        public static void PageRain(bool front, float strength, out float count, out float speed, out float length, out float alpha, out float width)
        {
            float s = Clamp(strength, 0f, 1f);
            count = (20f + 220f * s) * (front ? 1f : 0.6f);
            speed = (1f + 1.8f * s) * (front ? 1.2f : 0.7f);
            length = (0.012f + 0.044f * s) * (front ? 1.3f : 0.7f);
            alpha = (0.22f + 0.4f * s) * (front ? 1f : 0.55f);
            width = front ? 1f / 300f : 1f / 450f;
        }

        /// <summary>The share of the preview page's drops over its picture at a time (counted on the page itself: 0.55 to 0.58 at any strength and wind).</summary>
        public const float PageRainSeen = 0.57f;

        /// <summary>How much of the rain's line sprite reads as a solid line: its middle half solid, its edges faint.</summary>
        public const float LineCore = 0.65f;

        // The rain by version, each about 1 over the versions as they come (RainVersion): how many drops, how long, how wide and
        // how strong. A fine even rain; long heavy streaks; big drops; a light silver rain; a gusty one; one in sheets. How fast
        // each falls is its motion's (Motion).
        private static readonly float[] rainMany = { 1f, 0.9f, 0.85f, 1.1f, 1.05f, 1.15f }, rainLonger = { 1f, 1.25f, 0.85f, 0.9f, 1f, 0.95f };
        private static readonly float[] rainWider = { 1f, 1f, 1.45f, 0.85f, 1f, 1f }, rainStrong = { 1f, 1.05f, 1.1f, 0.85f, 1f, 1f };

        // The page's back layer split into two depths behind the person: a farther one (55% of its drops) finer, slower and
        // fainter, a nearer one (45%) the other way, together the page's; then its front layer, and its back layer whole (for
        // the rains drawn at one depth behind the person).
        private static readonly float[] rainShare = { 0.55f, 0.45f, 1f, 1f }, rainDepthK = { 0.85f, 1.18f, 1f, 1f }, rainDepthW = { 0.9f, 1.12f, 1f, 1f };

        /// <summary>The rain's depth that is the preview page's whole back layer in one (<see cref="RainDepth"/>).</summary>
        public const int RainBack = 3;

        /// <summary>
        /// One drop of rain at one of its depths (0 far behind the person, 1 behind, 2 in front; <see cref="RainBack"/> the page's
        /// back layer whole), at a strength in a version: how fast it falls (picture heights a second), how long and how wide
        /// its streak is drawn (shares of the picture's height and width; the line sprite drawn wider by its faint edges,
        /// <see cref="LineCore"/>) and how strong. The page's layers: in front as its front, behind as its back.
        /// </summary>
        public static void RainDepth(int depth, int version, float strength, out float speed, out float length, out float width, out float alpha)
        {
            int d = Math.Max(0, Math.Min(RainBack, depth)), v = ((version % 6) + 6) % 6;
            PageRain(d == 2, strength, out _, out speed, out length, out alpha, out width);
            speed *= rainDepthK[d];
            length *= rainDepthK[d] * rainLonger[v];
            alpha *= rainDepthK[d] * rainStrong[v];
            width *= rainDepthW[d] * rainWider[v] / LineCore;
        }

        /// <summary>
        /// How many drops of rain to keep at a depth, at a strength in a version, so that as many show over the picture as on
        /// the preview page (its count times <see cref="PageRainSeen"/>): the game's drops are sent only over the frame the
        /// slant needs, so fewer are lost there in still air and more on a slant (<see cref="RainSeen"/>). None as the strength
        /// goes to nothing.
        /// </summary>
        public static float RainDrops(int depth, int version, float strength, float slant, float tall)
        {
            int d = Math.Max(0, Math.Min(RainBack, depth)), v = ((version % 6) + 6) % 6;
            PageRain(d == 2, strength, out float count, out _, out float length, out _, out _);
            return count * PageRainSeen * rainShare[d] * rainMany[v] * Smooth(0f, 0.1f, strength) / RainSeen(slant, tall, length);
        }

        /// <summary>
        /// The room a pool of rain at a depth needs: the most drops any slant up to a hurricane's asks for at full strength in
        /// the version with the most, and a little over.
        /// </summary>
        public static int RainRoom(int depth, float tall)
        {
            float most = 0f;
            for (int slant = 0; slant <= 80; slant += 8) most = Math.Max(most, RainDrops(depth, 5, 1f, slant, tall));
            return (int)Math.Ceiling(most * 1.15f) + 4;
        }

        /// <summary>
        /// The share of the game's drops over the picture at a time: those placed over the slant's frame (<see cref="RainFrame"/>,
        /// with room for the gusts) that fall over the picture itself, and the time each spends in it after coming in from just
        /// above the frame.
        /// </summary>
        public static float RainSeen(float slant, float tall, float length)
        {
            tall = Clamp(tall, 0.5f, 3f);
            RainFrame(Math.Abs(float.IsNaN(slant) ? 0f : slant) + RainFrameRoom, tall, out float left, out float right, out float top, out float bottom);
            float down = bottom - top, len = Clamp(length, 0f, 0.5f);
            return Clamp(1f / ((right - left) * down) * (down + len) / (down + RainEntry / 2f + len), 0.2f, 1f);
        }

        /// <summary>The degrees added to the slant for the frame the drops are sent over, so the gusts never leave a corner bare.</summary>
        public const float RainFrameRoom = 8f;

        /// <summary>How far above the frame a drop comes in (a share of the picture's height): each drop its own way in that.</summary>
        public const float RainEntry = 0.12f;

        /// <summary>
        /// The slant of falling rain in degrees (to the side the day's wind blows), from the map's wind, as the preview page leant
        /// it: 0.9 radians (52 degrees) for each 1 of the map's wind, with slow gusts of a quarter of that (more in a gusty version)
        /// and a quick flutter; none in still air, never past 65 degrees.
        /// </summary>
        public static float Slant(float wind, float clock, int seed, bool gusty)
        {
            wind = Clamp(wind, 0f, 2.5f);
            double rad = wind * 0.9 + Math.Sin(clock * 0.5 + (seed & 255) * 0.1) * (gusty ? 0.45 : 0.25) * wind + Math.Sin(clock * 1.7 + 1.3) * 0.06 * Math.Min(1.0, wind * 4.0);
            return Clamp((float)(rad * 180.0 / Math.PI), 0f, 65f);
        }

        /// <summary>Which way the wind blows on a day, the same for everyone that day: true to the right.</summary>
        public static bool WindRight(int day) => DayChance(day, 3) < 0.5f;

        /// <summary>
        /// How far sideways snow drifts each second, in picture widths, as on the preview page: the wind times 0.1 in light snow
        /// up to 0.75 in a blizzard; flakes sway as they fall.
        /// </summary>
        public static float SnowDrift(float wind, float level) => Clamp(wind, 0f, 2.5f) * (0.1f + 0.65f * Clamp(level, 0f, 1f));

        /// <summary>
        /// The preview page's snow at a strength (0 to 1): how many flakes (30 in the lightest to 360 in a blizzard), how fast
        /// they fall (picture heights a second, each flake 0.7 to 1.3 of that), and how big across (shares of the picture's
        /// width, from <paramref name="smallest"/> to <paramref name="biggest"/>).
        /// </summary>
        public static void PageSnow(float strength, out float count, out float fall, out float smallest, out float biggest)
        {
            float s = Clamp(strength, 0f, 1f);
            count = 30f + 330f * s;
            fall = 0.08f + 0.12f * s;
            smallest = 0.005f;
            biggest = 0.013f;
        }

        // The snow's two sheets of flakes (PortraitFxSprites.SnowSheets): how many flakes on each tile, how wide a tile is behind
        // the person and in front (picture widths; the second sheet's tiles smaller), how strongly each is drawn, and a flake's
        // strength on it on average against the page's (0.88).
        public static readonly int[] SnowSheetFlakes = { 34, 46 };
        public const float SnowTileBack = 0.62f, SnowTileFront = 1.05f, SnowTileDense = 0.8f, SnowSheetBack = 0.55f, SnowSheetFront = 0.66f;
        private const float SnowSheetFlake = 0.75f / 0.88f;

        /// <summary>
        /// How many flakes the snow's sheets show over the picture at a strength, counted by how strongly each is drawn against
        /// the page's flakes: the first sheet behind and in front filling in with the snow, the second toward a blizzard
        /// (<see cref="SheetShares"/>), bigger tiles and so fewer flakes where the version's flakes are bigger.
        /// </summary>
        public static float SnowSheetSeen(float strength, float big, float tall)
        {
            SheetShares(strength, 0.08f, 0.9f, out float first, out float second);
            float seen = 0f;
            for (int k = 0; k < 2; k++)
            {
                bool front = k == 1;
                float tile = (front ? SnowTileFront : SnowTileBack) * Math.Max(0.3f, big), a = (front ? SnowSheetFront : SnowSheetBack) * SnowSheetFlake;
                seen += a * tall * (first * SnowSheetFlakes[0] / (tile * tile) + second * SnowSheetFlakes[1] / (tile * tile * SnowTileDense * SnowTileDense));
            }
            return seen;
        }

        /// <summary>
        /// How many flakes to keep moving on their own at a strength (behind the person and in front together): the page's
        /// count less the flakes its sheets show, never under half of it, so most flakes fall and sway each their own way.
        /// </summary>
        public static float SnowFlakes(float strength, float big, float tall)
        {
            PageSnow(strength, out float count, out _, out _, out _);
            count *= Smooth(0f, 0.08f, strength);
            return Math.Max(0.45f * count, count - SnowSheetSeen(strength, big, tall));
        }

        /// <summary>The colour of the low sun in a version: golden, rose, deep orange, pale, crimson, amber.</summary>
        public static void SunColour(int version, out byte r, out byte g, out byte b)
        {
            byte[,] c = { { 255, 190, 110 }, { 255, 150, 140 }, { 255, 122, 60 }, { 255, 222, 170 }, { 232, 92, 72 }, { 255, 170, 80 } };
            int v = ((version % 6) + 6) % 6;
            r = c[v, 0];
            g = c[v, 1];
            b = c[v, 2];
        }

        /// <summary>The colours of an aurora in a version, low and high: green, green under violet, green under red, blue-white, violet, green under pink.</summary>
        public static void AuroraColours(int version, out byte lr, out byte lg, out byte lb, out byte hr, out byte hg, out byte hb)
        {
            byte[,] c =
            {
                { 90, 255, 160, 90, 255, 200 }, { 90, 255, 170, 160, 110, 255 }, { 100, 255, 150, 255, 80, 90 }, { 150, 220, 255, 230, 240, 255 },
                { 170, 120, 255, 120, 90, 230 }, { 110, 255, 170, 255, 120, 200 }
            };
            int v = ((version % 6) + 6) % 6;
            lr = c[v, 0];
            lg = c[v, 1];
            lb = c[v, 2];
            hr = c[v, 3];
            hg = c[v, 4];
            hb = c[v, 5];
        }

        /// <summary>
        /// How a firefly glows at <paramref name="clock"/> in a version (0 to 1): a slow pulse, a double flash, all together, a
        /// quick flicker, a long glow, many small ones twinkling.
        /// </summary>
        public static float FireflyGlow(int version, float clock, float phase)
        {
            double t = clock + phase;
            switch (version % 6)
            {
                case 1:
                {
                    double c = (t * 0.55) % 1.0;
                    return (float)(Bump(c, 0.08, 0.06) + Bump(c, 0.22, 0.06));
                }
                case 2:
                {
                    double c = ((clock + phase * 0.05) * 0.4) % 1.0;
                    return (float)Bump(c, 0.15, 0.1);
                }
                case 3:
                    return (float)Math.Max(0, Math.Sin(t * 7.0) * Math.Sin(t * 2.3));
                case 4:
                    return (float)(0.5 + 0.5 * Math.Sin(t * 0.7));
                case 5:
                    return (float)Math.Max(0, Math.Sin(t * 3.1)) * 0.8f;
                default:
                    return (float)Math.Max(0, Math.Sin(t * 1.6));
            }
        }

        /// <summary>
        /// The flash of a lightning in a version as it shows on the picture, from the map's own (0 to 1), by the version's
        /// motion (<see cref="Motion"/>): once; flickering hard and quickly; flickering softly; the light lingering;
        /// flickering hard and slowly; flickering softly as it lingers.
        /// </summary>
        public static float Flash(int version, float mapFlash, float clock)
        {
            mapFlash = Clamp(mapFlash, 0f, 1f);
            var m = Motion(PortraitFx.Lightning, version);
            double f = m.speed > 0f && Math.Abs(m.speed - 1f) > 0.001f ? Math.Pow(mapFlash, m.speed) : mapFlash;
            if (m.depth > 0f && m.swayRate > 0f)
            {
                double s = Math.Sin(clock * m.swayRate);
                f *= m.style == Mv.Sway ? 1 - m.depth + m.depth * Math.Abs(s) : 1 - m.depth + m.depth * Math.Sign(s);
            }
            return Clamp((float)f, 0f, 1f);
        }

        /// <summary>
        /// A fire's light at <paramref name="clock"/> in a version (about 0.3 to 1): steady with a slow breath, lively, guttering
        /// with sudden dips, two fires out of step, banked low and slow.
        /// </summary>
        public static float FireFlicker(int version, float clock, int seed)
        {
            double t = clock + (seed & 1023) * 0.37;
            double f;
            switch (((version % 5) + 5) % 5)
            {
                case 1:
                    f = 0.72 + 0.16 * Math.Sin(t * 9.1) + 0.1 * Math.Sin(t * 14.7 + 1.1) + 0.06 * Math.Sin(t * 23.3);
                    break;
                case 2:
                {
                    double dip = Math.Max(0, Math.Sin(t * 0.9) * Math.Sin(t * 2.7 + 0.4));
                    f = 0.85 + 0.08 * Math.Sin(t * 6.3) - 0.45 * dip * dip;
                    break;
                }
                case 3:
                    f = 0.68 + 0.13 * Math.Sin(t * 5.2) + 0.13 * Math.Sin(t * 7.9 + 2.1) + 0.06 * Math.Sin(t * 17.0);
                    break;
                case 4:
                    f = 0.55 + 0.08 * Math.Sin(t * 1.3) + 0.04 * Math.Sin(t * 3.1);
                    break;
                default:
                    f = 0.8 + 0.08 * Math.Sin(t * 2.2) + 0.07 * Math.Sin(t * 5.7 + 0.8) + 0.04 * Math.Sin(t * 11.3);
                    break;
            }
            return Clamp((float)f, 0.3f, 1f);
        }

        /// <summary>A fire's colour in a version: warm orange, deep red-orange, yellow, amber, pale gold.</summary>
        public static void FireColour(int version, out byte r, out byte g, out byte b)
        {
            byte[,] c = { { 255, 158, 77 }, { 255, 118, 58 }, { 255, 196, 102 }, { 255, 140, 64 }, { 255, 208, 146 } };
            int v = ((version % 5) + 5) % 5;
            r = c[v, 0];
            g = c[v, 1];
            b = c[v, 2];
        }

        /// <summary>
        /// The light falling into a room by day in a version: from which side (-1 left, 1 right), how many shafts, how wide (a
        /// share of the picture's width), at what slant in degrees, and how strong. One wide shaft from the left, one from the
        /// right, two narrow ones, three panes, a small high one, and a soft wash with no edge.
        /// </summary>
        public static void Shafts(int version, out int side, out int count, out float width, out float slant, out float strength)
        {
            switch (((version % 6) + 6) % 6)
            {
                case 1:
                    side = 1; count = 1; width = 0.3f; slant = 28f; strength = 0.15f;
                    return;
                case 2:
                    side = -1; count = 2; width = 0.13f; slant = 34f; strength = 0.14f;
                    return;
                case 3:
                    side = 1; count = 3; width = 0.09f; slant = 24f; strength = 0.13f;
                    return;
                case 4:
                    side = -1; count = 1; width = 0.16f; slant = 42f; strength = 0.17f;
                    return;
                case 5:
                    side = 1; count = 0; width = 0.8f; slant = 0f; strength = 0.1f;
                    return;
                default:
                    side = -1; count = 1; width = 0.32f; slant = 30f; strength = 0.15f;
                    return;
            }
        }

        /// <summary>
        /// A drop running off the person's lowest edges (water, melting snow, blood) in a version: how long it gathers before it
        /// falls (seconds), how big it is (a share of the picture's width), and how many fall a second from the whole picture
        /// at full strength.
        /// </summary>
        public static void Drip(int version, out float gather, out float size, out float perSecond)
        {
            switch (((version % 5) + 5) % 5)
            {
                case 1:
                    gather = 0.5f; size = 0.006f; perSecond = 3.5f;
                    return;
                case 2:
                    gather = 1.6f; size = 0.011f; perSecond = 1.2f;
                    return;
                case 3:
                    gather = 0.8f; size = 0.008f; perSecond = 2.2f;
                    return;
                case 4:
                    gather = 0.35f; size = 0.005f; perSecond = 5f;
                    return;
                default:
                    gather = 1f; size = 0.009f; perSecond = 1.8f;
                    return;
            }
        }

        // ---------------- At the preview page's level (5 December 2026) ----------------
        // The player: "I also want you to really, really have the visual effects on the pawn's portrait as much as possible, if
        // not one-on-one exactly the same, on the level in as in the artifact that you created to show me the preview".

        /// <summary>
        /// The frame rain falls straight down in, turned by <paramref name="slant"/> degrees about the picture's middle: how far
        /// it must reach across (picture widths from the picture's left) and down (picture heights from its top) to cover a
        /// picture <paramref name="tall"/> times as high as it is wide. No wider than that, so the drops sent are seen.
        /// </summary>
        public static void RainFrame(float slant, float tall, out float left, out float right, out float top, out float bottom)
        {
            double a = Math.Min(80.0, Math.Abs(float.IsNaN(slant) ? 0f : slant)) * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a);
            tall = Clamp(tall, 0.5f, 3f);
            float across = (float)(0.5 * c + 0.5 * tall * s), down = (float)(0.5 * c + 0.5 / tall * s);
            left = 0.5f - across;
            right = 0.5f + across;
            top = 0.5f - down;
            bottom = 0.5f + down;
        }

        /// <summary>
        /// How much of a rain's or snow's two sheets shows at a level (0 to 1 each): the mass behind the drops and flakes, the
        /// first sheet filling in between <paramref name="from"/> and halfway to <paramref name="to"/>, the second, denser one
        /// after it, full at <paramref name="to"/>. None below <paramref name="from"/>, so a drizzle stays a few drops.
        /// </summary>
        public static void SheetShares(float level, float from, float to, out float first, out float second)
        {
            float mid = (from + to) / 2f;
            first = level <= from ? 0f : Smooth(from, mid, level);
            second = level <= mid ? 0f : Smooth(mid, to, level);
        }

        // The ways a lightning strikes the picture in its first moments, by version: pairs of (brightness, seconds), then the
        // light left after them and how long it takes to go. Once; flickering hard and quickly; flickering softly; a distant
        // glow lingering; flickering hard and slowly (the preview page's: bright, a short dark gap, bright again); softly as
        // it lingers.
        private static readonly float[][] strikes =
        {
            new[] { 1f, 0.14f }, new[] { 1f, 0.09f, 0.15f, 0.07f, 0.85f, 0.08f, 0.1f, 0.06f, 0.7f, 0.07f }, new[] { 0.8f, 0.15f, 0.35f, 0.09f, 0.6f, 0.1f },
            new[] { 0.55f, 0.25f }, new[] { 1f, 0.16f, 0.2f, 0.09f, 0.73f, 0.09f }, new[] { 0.8f, 0.15f, 0.2f, 0.09f, 0.65f, 0.1f }
        };

        private static readonly float[] strikeAfter = { 0.45f, 0.35f, 0.3f, 0.5f, 0.36f, 0.4f }, strikeGone = { 0.35f, 0.25f, 0.3f, 0.6f, 0.28f, 0.5f };

        /// <summary>
        /// A lightning's strike on the picture (0 to 1), <paramref name="since"/> seconds after the map's flash began, in a
        /// version: bright at once, in the version's flickers, then fading in well under a second.
        /// </summary>
        public static float Strike(int version, float since)
        {
            if (float.IsNaN(since) || since < 0f) return 0f;
            int v = ((version % 6) + 6) % 6;
            var steps = strikes[v];
            float at = 0f;
            for (int i = 0; i + 1 < steps.Length; i += 2)
            {
                at += steps[i + 1];
                if (since < at) return steps[i];
            }
            return Math.Max(0f, strikeAfter[v] * (1f - (since - at) / strikeGone[v]));
        }

        /// <summary>
        /// How dark the picture's corners are drawn, last over everything: with the backdrop alive always as the preview page
        /// did (<see cref="PageCorners"/>, its gradient <see cref="CornerShade"/>), which is much of the page's atmosphere;
        /// without it, only by the weather and the dim light on the picture (<see cref="Vignette"/>).
        /// </summary>
        public static float Corners(bool alive, float[] level) => alive ? PageCorners : Vignette(level);

        /// <summary>How dark the preview page's corners are at their darkest (black at 0.45).</summary>
        public const float PageCorners = 0.45f;

        /// <summary>
        /// Where a point of the picture is in the preview page's shading of the corners (0 none to 1 the darkest), from the
        /// share across (<paramref name="x"/>) and down (<paramref name="y"/>) a picture <paramref name="tall"/> times as high as
        /// wide: a radial gradient from a circle 0.35 widths round a point at the middle 0.45 down (clear inside it) to one 0.85
        /// widths round the middle at half way down (darkest), as the page's canvas laid it.
        /// </summary>
        public static float CornerShade(float x, float y, float tall)
        {
            // The canvas's two-circle gradient: the largest t at which the point lies on the circle between the two.
            double px = x - 0.5, py = (y - 0.45) * tall, dy = 0.05 * tall, r0 = 0.35, dr = 0.5;
            double a = dy * dy - dr * dr, b = -2 * (py * dy + r0 * dr), c = px * px + py * py - r0 * r0;
            double disc = b * b - 4 * a * c;
            if (disc < 0) return 0f;
            double q = Math.Sqrt(disc), t1 = (-b + q) / (2 * a), t2 = (-b - q) / (2 * a), t = Math.Max(t1, t2);
            if (r0 + t * dr < 0) t = Math.Min(t1, t2);
            return Clamp((float)t, 0f, 1f);
        }

        /// <summary>
        /// How dark an unnatural darkness leaves a point of the picture, as the preview page drew it (0 to 1 of its darkest,
        /// 0.93): a quarter dark round the head (half a width wide from a point at the middle 0.4 down), closing to black-dark
        /// by half a width from it, so only the face is seen.
        /// </summary>
        public static float DarkAround(float x, float y, float tall)
        {
            double dx = x - 0.5, dy = (y - 0.4) * Clamp(tall, 0.5f, 3f), d = Math.Sqrt(dx * dx + dy * dy);
            return (0.25f + 0.68f * Clamp((float)((d - 0.05) / 0.45), 0f, 1f)) / 0.93f;
        }

        /// <summary>How dark the preview page's unnatural darkness is at its edges.</summary>
        public const float PageDark = 0.93f;

        /// <summary>
        /// Where one of the preview page's three cloud shadows is (<paramref name="i"/> 0 to 2), after the clouds have drifted
        /// <paramref name="run"/> picture widths with the wind: its middle across (picture widths) and down (picture heights)
        /// and its size (picture widths round), half to four fifths of a width at <paramref name="scale"/> 1. Each crosses from
        /// out of sight on one side to out of sight on the other and comes round again elsewhere, never jumping where it shows;
        /// it climbs or drops a little as it goes by the <paramref name="slant"/>.
        /// </summary>
        public static void CloudShadow(int i, float run, int seed, float scale, float slant, float tall, out float x, out float y, out float r)
        {
            scale = Clamp(scale, 0.3f, 2f);
            float off = 0.8f * scale + 0.05f, lap = 1f + 2f * off;
            double u = run + lap * (i / 3.0 + Phase(seed + 31 * i));
            int k = (int)Math.Floor(u / lap);
            float along = (float)(u - k * lap);
            x = -off + along;
            r = (0.5f + 0.3f * (Hash(seed, i, k) % 1000u) / 1000f) * scale;
            float rise = (float)Math.Tan(Clamp(slant, -40f, 40f) * Math.PI / 180.0) * (along - lap / 2f) / Clamp(tall, 0.5f, 3f);
            y = 0.1f + 0.8f * (Hash(seed, i + 7, k) % 1000u) / 1000f + rise;
        }

        /// <summary>How dark the middle of each of the preview page's cloud shadows is (it laid three, each fading out to its edge).</summary>
        public const float PageCloud = 0.3f;

        /// <summary>
        /// How dark the picture's corners are drawn without the backdrop alive (0 to 0.42): by the strongest weather or dim sky
        /// on the picture now (rain, snow, the storms and the mods' weathers, the night's lights, a heat wave, a fire in the
        /// dark); none under a clear, quiet sky.
        /// </summary>
        public static float Vignette(float[] level)
        {
            if (level == null || level.Length < Count) return 0f;
            float L(PortraitFx fx, float k) => Clamp(level[(int)fx], 0f, 1f) * k;
            float most = Math.Max(L(PortraitFx.Rain, 0.9f), L(PortraitFx.Snow, 0.85f));
            most = Math.Max(most, Math.Max(L(PortraitFx.Whiteout, 1f), L(PortraitFx.Hail, 0.9f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.Hurricane, 1f), L(PortraitFx.PsychicRain, 1f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.HealingRain, 0.7f), L(PortraitFx.AshRain, 1f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.Dust, 0.8f), L(PortraitFx.Toxic, 1f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.Eclipse, 1f), L(PortraitFx.Moonlight, 1f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.LowSun, 0.8f), L(PortraitFx.Fireflies, 0.8f)));
            most = Math.Max(most, Math.Max(L(PortraitFx.Aurora, 0.8f), L(PortraitFx.HeatWave, 0.6f)));
            most = Math.Max(most, L(PortraitFx.Firelight, 0.8f));
            return 0.42f * most;
        }

        /// <summary>
        /// How far a heat wave's shimmer sways the backdrop's rows, in pixels, from its share of the picture's width: at the
        /// preview page's size (about 420 across) or more, so it shows on a portrait of the first size (192) too.
        /// </summary>
        public static float ShimmerPixels(float share, float width) => share * Math.Max(width, 420f);

        /// <summary>How many rows the heat's shimmer sways in, for a backdrop this tall and a version's fineness: rows of about four pixels, 24 to 90.</summary>
        public static int ShimmerRows(float height, float fineness) => Math.Max(24, Math.Min(90, (int)Math.Round(Clamp(height, 0f, 4000f) / 4f * Clamp(fineness, 0.5f, 2f))));

        // ---------------- Motion by version ----------------

        /// <summary>
        /// How each version of an effect moves (the player, 5 December 2026: "what is more important is, that there's
        /// different kind of animations and angles and intervals and patterns ... And not just the same, so to say, rain
        /// pattern over and over again"): its way of moving, its angle, its rhythm over time and its pattern over the
        /// picture. For falling and drifting pieces, how each piece moves (a piece keeps its version's motion from the moment
        /// it comes in, so a new version changes only the pieces still to come); for the sky's light, how it changes over
        /// time. The version after an effect's own is Quiet Wonders' where it lends its pictures (snow, leaves, petals,
        /// fireflies, moths). The effects after <see cref="PortraitFx.Lightning"/> move their own way.
        /// </summary>
        public static PortraitFxMotion Motion(PortraitFx fx, int version)
        {
            int n = Versions(fx), v = version < 0 ? 0 : version > n ? version % (n + 1) : version;
            switch (fx)
            {
                case PortraitFx.Rain:
                    // A fine even rain; long streaks driven steeply, heavier and lighter in turn; big drops in drifting
                    // shafts as showers pass; a near-upright drizzle, wafting; a gusty rain whose angle swings; rain in
                    // sweeping sheets. Their leans about even either way, so on average the rain slants as the page's.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, speed: 1.1f, slant: 8f, rhythm: Rh.Pulses, period: 7f, depth: 0.35f);
                        case 2: return M(Mv.Straight, slant: -6f, rhythm: Rh.Volleys, period: 9f, depth: 0.5f, pattern: Pt.Columns);
                        case 3: return M(Mv.Sway, speed: 0.9f, sway: 0.025f, swayRate: 1.3f, slant: -4f);
                        case 4: return M(Mv.Straight, slant: 4f, swing: 14f, swayRate: 0.55f, rhythm: Rh.Waves, period: 5f, depth: 0.3f);
                        case 5: return M(Mv.Straight, slant: 6f, swing: 4f, swayRate: 0.3f, rhythm: Rh.Pulses, period: 4f, depth: 0.25f, pattern: Pt.Sheets);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.Snow:
                    // Flakes swaying in flurries that thicken and thin; big flakes tumbling slowly with a wide sway; fine
                    // flakes swirling in small eddies; star flakes zigzagging; clumps falling straighter and faster, in
                    // patches; sleet straight, fast and slanted; Quiet Wonders' flakes drifting, thicker to windward.
                    switch (v)
                    {
                        case 1: return M(Mv.Tumble, speed: 0.8f, sway: 0.06f, swayRate: 0.75f);
                        case 2: return M(Mv.Eddy, speed: 0.85f, sway: 0.07f, scale: 0.3f, gust: 0.4f, gustEvery: 7f);
                        case 3: return M(Mv.Pendulum, speed: 2f, sway: 0.05f, swayRate: 1.8f, rhythm: Rh.Pulses, period: 9f, depth: 0.3f);
                        case 4: return M(Mv.Straight, speed: 1.35f, slant: 6f, pattern: Pt.Clusters);
                        case 5: return M(Mv.Straight, speed: 2.6f, slant: 14f, rhythm: Rh.Pulses, period: 5f, depth: 0.3f);
                        case 6: return M(Mv.Sway, sway: 0.04f, swayRate: 0.9f, rhythm: Rh.Waves, period: 18f, depth: 0.4f, gust: 0.3f, gustEvery: 10f, pattern: Pt.Windward);
                        default: return M(Mv.Sway, sway: 0.025f, swayRate: 1.3f, rhythm: Rh.Waves, period: 14f, depth: 0.35f);
                    }
                case PortraitFx.Whiteout:
                    // The white haze driven across in waves; driven fast in bursts; slower and settling; swirling; flat and still.
                    switch (v)
                    {
                        case 1: return M(Mv.Stream, speed: 1.7f, rhythm: Rh.Volleys, period: 5f, depth: 0.4f, gust: 0.5f, gustEvery: 5f);
                        case 2: return M(Mv.Stream, speed: 0.8f, slant: 12f, rhythm: Rh.Pulses, period: 7f, depth: 0.3f);
                        case 3: return M(Mv.Eddy, speed: 0.9f, sway: 0.05f, swayRate: 0.7f);
                        case 4: return M(Mv.Straight, speed: 0.5f);
                        default: return M(Mv.Stream, rhythm: Rh.Waves, period: 9f, depth: 0.25f);
                    }
                case PortraitFx.Hail:
                    // Volleys every few seconds; big stones heavier and lighter in turn, bouncing high; driven slanting
                    // with trails; long gaps between volleys, thicker to windward; a fine pelting without a bounce.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, speed: 1.1f, rhythm: Rh.Pulses, period: 7f, depth: 0.4f, bounce: 0.35f);
                        case 2: return M(Mv.Straight, slant: 20f, bounce: 0.2f);
                        case 3: return M(Mv.Straight, rhythm: Rh.Volleys, period: 6f, depth: 0.75f, pattern: Pt.Windward, bounce: 0.2f);
                        case 4: return M(Mv.Straight, speed: 0.9f, slant: 10f, rhythm: Rh.Waves, period: 3f, depth: 0.2f);
                        default: return M(Mv.Straight, rhythm: Rh.Volleys, period: 4f, depth: 0.6f, bounce: 0.25f);
                    }
                case PortraitFx.Hurricane:
                    // The debris streaming straight; lifted and dropped in waves of gusts; spinning in loops; spray in
                    // bursts; swirled about. The rain's angle a little steeper or flatter with each.
                    switch (v)
                    {
                        case 1: return M(Mv.Tumble, speed: 0.85f, sway: 0.55f, swayRate: 2.2f, slant: 6f, rhythm: Rh.Waves, period: 4f, depth: 0.4f, gust: 0.5f, gustEvery: 4f);
                        case 2: return M(Mv.Spiral, sway: 0.35f, swayRate: 4.5f, spin: 2.2f, slant: -4f);
                        case 3: return M(Mv.Stream, speed: 1.4f, slant: 10f, rhythm: Rh.Volleys, period: 3.5f, depth: 0.6f);
                        case 4: return M(Mv.Eddy, sway: 0.5f, scale: 0.35f, slant: -8f, rhythm: Rh.Pulses, period: 6f, depth: 0.3f, gust: 0.7f, gustEvery: 6f);
                        default: return M(Mv.Stream, sway: 0.08f, swayRate: 3f);
                    }
                case PortraitFx.PetalStorm:
                    // Swirling in wide loops; in small quick loops; a whirl that wanders over the picture; streaming in
                    // waves of gusts; lifted by warm air; streaming straight and fast.
                    switch (v)
                    {
                        case 1: return M(Mv.Spiral, speed: 1.15f, sway: 0.12f, swayRate: 2.6f, spin: 1.6f);
                        case 2: return M(Mv.Vortex, speed: 0.6f, sway: 0.5f, scale: 0.3f);
                        case 3: return M(Mv.Stream, sway: 0.04f, swayRate: 1.5f, slant: -4f, rhythm: Rh.Waves, period: 5f, depth: 0.4f, gust: 0.8f, gustEvery: 5f);
                        case 4: return M(Mv.Updraft, speed: 0.8f, sway: 0.08f, swayRate: 0.9f, lift: 1f, scale: 0.35f);
                        case 5: return M(Mv.Stream, speed: 1.7f, sway: 0.03f, swayRate: 2f, spin: 0.6f, slant: 6f);
                        default: return M(Mv.Spiral, sway: 0.25f, swayRate: 1.1f);
                    }
                case PortraitFx.Rainbow:
                    // Steady; brightening and fading slowly; coming and going with the light; brightening now and then as
                    // the sun breaks through; dimmed now and then by a passing cloud.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, rhythm: Rh.Pulses, period: 20f, depth: 0.25f);
                        case 2: return M(Mv.Straight, rhythm: Rh.Waves, period: 14f, depth: 0.4f);
                        case 3: return M(Mv.Straight, rhythm: Rh.Volleys, period: 26f, depth: 0.3f);
                        case 4: return M(Mv.Straight, rhythm: Rh.Dips, period: 18f, depth: 0.5f);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.AshRain:
                    // Ash swaying down; with embers rising among it, thicker and thinner in turn; heavy ash falling straight
                    // and fast; light ash floating with lazy swings, lifted by updrafts; ash driven sideways in bands.
                    switch (v)
                    {
                        case 1: return M(Mv.Sway, sway: 0.03f, swayRate: 0.8f, rhythm: Rh.Pulses, period: 10f, depth: 0.3f);
                        case 2: return M(Mv.Straight, speed: 1.9f, spin: 0.4f, slant: 8f);
                        case 3: return M(Mv.Updraft, speed: 0.6f, sway: 0.05f, swayRate: 0.6f, lift: 1f, scale: 0.3f);
                        case 4: return M(Mv.Stream, sway: 0.02f, swayRate: 1.5f, slant: 55f, rhythm: Rh.Waves, period: 8f, depth: 0.3f, gust: 0.5f, gustEvery: 6f, pattern: Pt.Bands);
                        default: return M(Mv.Sway, sway: 0.035f, swayRate: 1.2f);
                    }
                case PortraitFx.PsychicRain:
                    // The drops and their glints: falling plainly, the glints still; throbbing, the glints in patches; leaning
                    // against the wind, in bands; falling slowly and wafting, the glints rising; in volleys and sheets.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, rhythm: Rh.Pulses, period: 2.6f, depth: 0.45f, pattern: Pt.Clusters);
                        case 2: return M(Mv.Straight, slant: -24f, lift: 0.5f, pattern: Pt.Bands);
                        case 3: return M(Mv.Sway, speed: 0.6f, sway: 0.04f, swayRate: 0.9f, lift: 1f);
                        case 4: return M(Mv.Straight, slant: 10f, rhythm: Rh.Volleys, period: 6f, depth: 0.6f, pattern: Pt.Sheets);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.HealingRain:
                    // The drops and the motes rising from them: plainly; wafting slowly, the motes rising gently; in soft
                    // waves, the motes rising quickly; in drifting shafts of light; wafting in long waves, thicker to windward.
                    switch (v)
                    {
                        case 1: return M(Mv.Sway, speed: 0.75f, sway: 0.03f, swayRate: 0.8f, lift: 0.6f);
                        case 2: return M(Mv.Straight, slant: -8f, lift: 1.4f, rhythm: Rh.Pulses, period: 8f, depth: 0.4f);
                        case 3: return M(Mv.Straight, speed: 1.2f, lift: 0.4f, pattern: Pt.Columns);
                        case 4: return M(Mv.Sway, sway: 0.02f, swayRate: 1.2f, lift: 0.8f, rhythm: Rh.Waves, period: 12f, depth: 0.5f, pattern: Pt.Windward);
                        default: return M(Mv.Straight, lift: 1f);
                    }
                case PortraitFx.Darkness:
                    // The shadow's wisps drifting; drifting back the other way, slowly, the dark deepening and lifting;
                    // swirling; the dark breathing; the dark creeping in from the edges and drawing back.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, speed: 0.6f, slant: 160f, rhythm: Rh.Pulses, period: 16f, depth: 0.15f);
                        case 2: return M(Mv.Eddy, speed: 1.8f, sway: 0.04f, swayRate: 0.3f);
                        case 3: return M(Mv.Straight, speed: 0.8f, rhythm: Rh.Pulses, period: 10f, depth: 0.2f);
                        case 4: return M(Mv.Straight, speed: 0.7f, slant: -30f, rhythm: Rh.Waves, period: 14f, depth: 0.35f, pattern: Pt.Edges);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.Leaves:
                    // A gentle flutter; spinning down like seeds; a pendulum zigzag, the fall slowing at each end of the
                    // swing; tumbling fast in the wind; several let go together in a gust, then a pause; one leaf at a time
                    // at long intervals; swirling in eddies; each leaf its own way; Quiet Wonders' leaves gliding to and
                    // fro, thicker to windward.
                    switch (v)
                    {
                        case 1: return M(Mv.Spiral, speed: 1.25f, sway: 0.035f, swayRate: 5.5f, spin: 6f);
                        case 2: return M(Mv.Pendulum, speed: 2.1f, sway: 0.11f, swayRate: 1.5f, spin: 0f);
                        case 3: return M(Mv.Tumble, speed: 1.5f, sway: 0.03f, swayRate: 3.2f, spin: 3f, slant: 40f, gust: 0.6f, gustEvery: 6f);
                        case 4: return M(Mv.Sway, sway: 0.05f, swayRate: 1.6f, rhythm: Rh.Volleys, period: 8f, depth: 0.85f, gust: 0.7f, gustEvery: 8f);
                        case 5: return M(Mv.Sway, speed: 0.9f, sway: 0.07f, swayRate: 0.8f, spin: 0.6f, rhythm: Rh.Sparse, period: 5f, depth: 0.3f);
                        case 6: return M(Mv.Eddy, sway: 0.12f, scale: 0.4f, gust: 0.3f, gustEvery: 9f);
                        case 7: return M(Mv.Mixed, sway: 0.06f, swayRate: 1.5f, rhythm: Rh.Pulses, period: 10f, depth: 0.3f);
                        case 8: return M(Mv.Pendulum, speed: 1.8f, sway: 0.07f, swayRate: 1.1f, spin: 0f, rhythm: Rh.Waves, period: 12f, depth: 0.35f, pattern: Pt.Windward);
                        default: return M(Mv.Sway, sway: 0.04f, swayRate: 1.3f);
                    }
                case PortraitFx.Petals:
                    // Petals (and the pollen with them) in a quick flutter; in slow spirals; carried up in warm air; in a
                    // small zigzag, more and fewer in turn; swirling in eddies; tumbling, several let go together in a
                    // breeze; Quiet Wonders' petals drifting, thicker to windward.
                    switch (v)
                    {
                        case 1: return M(Mv.Spiral, speed: 0.75f, sway: 0.045f, swayRate: 0.9f, spin: 0.5f);
                        case 2: return M(Mv.Updraft, sway: 0.02f, swayRate: 1f, lift: 1f, scale: 0.35f);
                        case 3: return M(Mv.Pendulum, speed: 2f, sway: 0.06f, swayRate: 2.2f, rhythm: Rh.Pulses, period: 8f, depth: 0.35f);
                        case 4: return M(Mv.Eddy, sway: 0.06f, scale: 0.3f, gust: 0.5f, gustEvery: 8f);
                        case 5: return M(Mv.Tumble, speed: 1.2f, sway: 0.03f, swayRate: 2.8f, spin: 2f, slant: 28f, rhythm: Rh.Volleys, period: 6f, depth: 0.6f);
                        case 6: return M(Mv.Sway, sway: 0.03f, swayRate: 1.1f, rhythm: Rh.Waves, period: 10f, depth: 0.3f, pattern: Pt.Windward);
                        default: return M(Mv.Sway, sway: 0.035f, swayRate: 1.9f);
                    }
                case PortraitFx.Fireflies:
                    // Wandering; hovering low near the ground; drifting upward together; darting quickly and stopping;
                    // big ones floating in slow loops; small ones all but still, twinkling, more and fewer in turn; Quiet
                    // Wonders' in a few groups.
                    switch (v)
                    {
                        case 1: return M(Mv.Hover, speed: 0.5f, sway: 0.008f, swayRate: 1.2f, pattern: Pt.Low);
                        case 2: return M(Mv.Rise, speed: 0.6f, sway: 0.012f, swayRate: 0.8f, lift: 1f, pattern: Pt.Low);
                        case 3: return M(Mv.Dart, swayRate: 1.7f);
                        case 4: return M(Mv.Spiral, speed: 0.4f, sway: 0.03f, swayRate: 0.4f);
                        case 5: return M(Mv.Hover, speed: 0.12f, sway: 0.004f, swayRate: 2.5f, rhythm: Rh.Pulses, period: 7f, depth: 0.35f);
                        case 6: return M(Mv.Wander, speed: 0.8f, pattern: Pt.Clusters);
                        default: return M(Mv.Wander);
                    }
                case PortraitFx.Moths:
                    // Round the light: tight quick orbits; wide loops in and out; erratic darting; a big slow flapper; many,
                    // coming and going; Quiet Wonders' in figures of eight. Their wing beat by version.
                    switch (v)
                    {
                        case 1: return M(Mv.Orbit, speed: 0.65f, sway: 0.45f, swayRate: 20f, scale: 1.7f);
                        case 2: return M(Mv.Dart, sway: 0.3f, swayRate: 28f);
                        case 3: return M(Mv.Orbit, speed: 0.4f, sway: 0.2f, swayRate: 9f, scale: 1.2f);
                        case 4: return M(Mv.Orbit, speed: 1.2f, sway: 0.25f, swayRate: 30f, scale: 0.9f, rhythm: Rh.Pulses, period: 6f, depth: 0.45f);
                        case 5: return M(Mv.Spiral, speed: 0.9f, sway: 0.25f, swayRate: 22f, scale: 1.2f);
                        default: return M(Mv.Orbit, speed: 1.4f, sway: 0.15f, swayRate: 24f, scale: 0.55f);
                    }
                case PortraitFx.Dust:
                    // Gusts in pulses; rolling low near the ground in hops; streaming in bands, rising a little; eddies;
                    // sparse and slow.
                    switch (v)
                    {
                        case 1: return M(Mv.Tumble, speed: 0.75f, sway: 0.06f, swayRate: 5f, pattern: Pt.Low);
                        case 2: return M(Mv.Stream, speed: 1.1f, sway: 0.02f, swayRate: 1.2f, slant: -10f, pattern: Pt.Bands);
                        case 3: return M(Mv.Eddy, speed: 0.8f, sway: 0.12f, scale: 0.35f, gust: 0.3f, gustEvery: 7f);
                        case 4: return M(Mv.Sway, speed: 0.45f, sway: 0.02f, swayRate: 0.7f);
                        default: return M(Mv.Stream, sway: 0.04f, swayRate: 2f, rhythm: Rh.Pulses, period: 4f, depth: 0.35f, gust: 0.6f, gustEvery: 4f);
                    }
                case PortraitFx.CloudShadows:
                    // The shadows' pace, size and way across: steady; big and slow, slanting, thickening and thinning; small
                    // and quick, the other slant, in gusts; a big cloud now and then; huge and slow in long waves.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, speed: 0.75f, slant: 18f, scale: 1.35f, rhythm: Rh.Pulses, period: 20f, depth: 0.3f);
                        case 2: return M(Mv.Straight, speed: 1.5f, slant: -22f, scale: 0.8f, gust: 0.5f, gustEvery: 9f);
                        case 3: return M(Mv.Straight, speed: 1.15f, slant: 8f, scale: 1.15f, rhythm: Rh.Volleys, period: 16f, depth: 0.5f);
                        case 4: return M(Mv.Straight, speed: 0.55f, slant: -6f, scale: 1.55f, rhythm: Rh.Waves, period: 30f, depth: 0.35f);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.LowSun:
                    // Steady; dimmed now and then by a passing cloud; its glow breathing; thin high cloud in long waves; a
                    // slow throb; long gaps between clouds, the glow breathing slowly.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, rhythm: Rh.Dips, period: 11f, depth: 0.45f);
                        case 2: return M(Mv.Straight, sway: 0.06f, swayRate: 0.8f);
                        case 3: return M(Mv.Straight, rhythm: Rh.Waves, period: 24f, depth: 0.2f);
                        case 4: return M(Mv.Straight, rhythm: Rh.Pulses, period: 7f, depth: 0.12f);
                        case 5: return M(Mv.Straight, sway: 0.03f, swayRate: 0.5f, rhythm: Rh.Dips, period: 18f, depth: 0.3f);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.Moonlight:
                    // Steady; a slow shimmer; the halo swelling and shrinking; behind drifting cloud, dimmed as it passes;
                    // in long slow waves.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, rhythm: Rh.Pulses, period: 25f, depth: 0.12f);
                        case 2: return M(Mv.Straight, sway: 0.08f, swayRate: 0.5f);
                        case 3: return M(Mv.Straight, speed: 1.6f, rhythm: Rh.Dips, period: 14f, depth: 0.5f);
                        case 4: return M(Mv.Straight, rhythm: Rh.Waves, period: 20f, depth: 0.2f);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.Aurora:
                    // The curtains: rippling at an even pace; broad folds rolling slowly in long waves; tight folds
                    // rippling fast the other way; a calm band brightening and fading; deep waves in surges; folds
                    // drifting back, dimming now and then.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, speed: 0.6f, sway: 0.1f, swayRate: 0.5f, scale: 0.6f, rhythm: Rh.Waves, period: 22f, depth: 0.3f);
                        case 2: return M(Mv.Straight, speed: 1.6f, sway: 0.05f, swayRate: 2.2f, spin: -1f, scale: 1.6f);
                        case 3: return M(Mv.Straight, speed: 0.4f, sway: 0.03f, swayRate: 0.3f, rhythm: Rh.Pulses, period: 12f, depth: 0.35f);
                        case 4: return M(Mv.Straight, speed: 1.2f, sway: 0.12f, swayRate: 1.4f, scale: 0.8f, rhythm: Rh.Volleys, period: 9f, depth: 0.5f);
                        case 5: return M(Mv.Straight, speed: 0.9f, sway: 0.08f, swayRate: 0.8f, spin: -1f, scale: 1.3f, rhythm: Rh.Dips, period: 15f, depth: 0.4f);
                        default: return M(Mv.Straight, sway: 0.07f, swayRate: 1.1f);
                    }
                case PortraitFx.Eclipse:
                    // Steady; the rim shimmering; the rim's glow swelling and shrinking; light coming and going behind thin
                    // cloud; dimmed now and then by a passing cloud.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, rhythm: Rh.Pulses, period: 6f, depth: 0.2f);
                        case 2: return M(Mv.Straight, sway: 0.05f, swayRate: 0.4f);
                        case 3: return M(Mv.Straight, rhythm: Rh.Waves, period: 18f, depth: 0.3f);
                        case 4: return M(Mv.Straight, rhythm: Rh.Dips, period: 12f, depth: 0.4f);
                        default: return M(Mv.Straight);
                    }
                case PortraitFx.Toxic:
                    // The specks and the haze: swaying down; rising from the ground, the haze thickening and thinning;
                    // swirling, the haze drifting back quickly; slow clumps in patches, in long waves; the haze alone,
                    // slow, thinning now and then.
                    switch (v)
                    {
                        case 1: return M(Mv.Rise, speed: 0.8f, sway: 0.015f, swayRate: 0.9f, lift: 1f, rhythm: Rh.Pulses, period: 14f, depth: 0.25f);
                        case 2: return M(Mv.Eddy, speed: 1.6f, sway: 0.04f, slant: -10f, scale: 0.3f);
                        case 3: return M(Mv.Straight, speed: 0.6f, rhythm: Rh.Waves, period: 20f, depth: 0.3f, pattern: Pt.Clusters);
                        case 4: return M(Mv.Straight, speed: 0.4f, rhythm: Rh.Dips, period: 16f, depth: 0.4f);
                        default: return M(Mv.Sway, sway: 0.012f, swayRate: 1.3f, slant: 6f);
                    }
                case PortraitFx.HeatWave:
                    // The shimmer: steady; wide and slow in waves; fine and quick; in pulses; rising in bursts.
                    switch (v)
                    {
                        case 1: return M(Mv.Sway, sway: 1.4f, swayRate: 2f, rhythm: Rh.Waves, period: 8f, depth: 0.4f);
                        case 2: return M(Mv.Sway, sway: 0.7f, swayRate: 4.5f, scale: 1.4f);
                        case 3: return M(Mv.Sway, sway: 1.2f, swayRate: 2.6f, rhythm: Rh.Pulses, period: 5f, depth: 0.35f);
                        case 4: return M(Mv.Sway, sway: 0.9f, swayRate: 3.5f, spin: -1f, rhythm: Rh.Volleys, period: 7f, depth: 0.5f);
                        default: return M(Mv.Sway, sway: 1f, swayRate: 3f);
                    }
                case PortraitFx.Lightning:
                    // The flash (Flash): once; flickering hard and quickly; flickering softly; lingering; flickering hard
                    // and slowly; flickering softly as it lingers.
                    switch (v)
                    {
                        case 1: return M(Mv.Straight, swayRate: 38f, depth: 0.25f);
                        case 2: return M(Mv.Sway, swayRate: 22f, depth: 0.3f);
                        case 3: return M(Mv.Hover, speed: 0.5f);
                        case 4: return M(Mv.Straight, swayRate: 13f, depth: 0.3f);
                        case 5: return M(Mv.Sway, speed: 0.7f, swayRate: 30f, depth: 0.15f);
                        default: return M(Mv.Straight);
                    }
                default:
                    return M(Mv.Straight);
            }
        }

        private static PortraitFxMotion M(PortraitFxStyle style, float speed = 1f, float sway = 0f, float swayRate = 0f, float swing = 0f, float spin = 1f, float slant = 0f,
            float lift = 0f, PortraitFxRhythm rhythm = PortraitFxRhythm.Steady, float period = 0f, float depth = 0f, float gust = 0f, float gustEvery = 0f,
            PortraitFxPattern pattern = PortraitFxPattern.Even, float scale = 1f, float bounce = 0f) =>
            new PortraitFxMotion
            {
                style = style, speed = speed, sway = sway, swayRate = swayRate, swing = swing, spin = spin, slant = slant, lift = lift, rhythm = rhythm, period = period,
                depth = depth, gust = gust, gustEvery = gustEvery, pattern = pattern, scale = scale, bounce = bounce
            };

        /// <summary>A number 0 to 1 for a person and an effect, where its rhythms and gusts start in their cycles, so two people's are seldom in step.</summary>
        public static double Phase(int seed) => ((seed & 0x7fffffff) * 0.6180339887) % 1.0;

        /// <summary>
        /// How many of an effect's pieces are about at <paramref name="clock"/> against its usual number, in its version's
        /// rhythm: steady; in pulses, more and fewer in turn; in waves, building slowly and clearing quicker; in volleys, a
        /// burst then a lull; with dips now and then; one at a time (that is the pieces' own count, here 1). Always
        /// continuous over time, never below 0, and 1 on average over a cycle, so the effect's strength still follows its
        /// level. The sky's light uses it for its brightness.
        /// </summary>
        public static float Rhythm(in PortraitFxMotion m, float clock, int seed)
        {
            if (m.period <= 0f || m.depth <= 0f) return 1f;
            double x = 2 * Math.PI * (clock / m.period + Phase(seed)), d = Math.Min(1f, m.depth);
            switch (m.rhythm)
            {
                case Rh.Pulses:
                    return (float)(1 + d * (0.8 * Math.Sin(x) + 0.2 * Math.Sin(2 * x + 1.1)));
                case Rh.Waves:
                    return (float)(1 - d * (Math.Sin(x) + 0.5 * Math.Sin(2 * x) + Math.Sin(3 * x) / 3) / 1.45);
                case Rh.Volleys:
                    return (float)(1 + d * Burst(x));
                case Rh.Dips:
                    return (float)(1 - d * Burst(x) / 2.2);
                default:
                    return 1f;
            }
        }

        /// <summary>The most a rhythm brings above the usual number (for the room its pieces need).</summary>
        public static float Peak(in PortraitFxMotion m)
        {
            if (m.period <= 0f || m.depth <= 0f) return 1f;
            float d = Math.Min(1f, m.depth);
            switch (m.rhythm)
            {
                case Rh.Pulses:
                case Rh.Waves:
                    return 1f + d;
                case Rh.Volleys:
                    return 1f + 2.2f * d;
                case Rh.Dips:
                    return 1f + d / 2.2f;
                default:
                    return 1f;
            }
        }

        /// <summary>
        /// How hard the wind pushes a piece now against the usual, in its version's gusts (1 where it has none): a gust
        /// coming and going every <see cref="PortraitFxMotion.gustEvery"/> seconds, calmer between, passing across the
        /// picture from the windward side (<paramref name="along"/> 0 windward, 1 leeward). Continuous, 1 on average; a
        /// version's volleys come with its gusts when they keep the same time.
        /// </summary>
        public static float Gust(in PortraitFxMotion m, float clock, int seed, float along = 0f)
        {
            if (m.gust <= 0f || m.gustEvery <= 0f) return 1f;
            double x = 2 * Math.PI * (clock / m.gustEvery + Phase(seed) - 0.25 * along), g = Math.Min(1f, m.gust);
            return (float)(1 + g * (-4.0 / 3 * Math.Cos(x) + Math.Cos(2 * x) / 3));
        }

        /// <summary>How far something drifting with the wind has come by <paramref name="clock"/> (in seconds of the usual pace), quicker in the gusts: the sum of <see cref="Gust"/> over time, so a drifting haze or cloud never jumps.</summary>
        public static float GustTravel(in PortraitFxMotion m, float clock, int seed)
        {
            if (m.gust <= 0f || m.gustEvery <= 0f) return clock;
            double x = 2 * Math.PI * (clock / m.gustEvery + Phase(seed)), g = Math.Min(1f, m.gust);
            return (float)(clock + g * m.gustEvery / (2 * Math.PI) * (-4.0 / 3 * Math.Sin(x) + Math.Sin(2 * x) / 6));
        }

        /// <summary>
        /// Where a new piece comes in across the picture (0 to 1) in a pattern, from two even chances: evenly; in sheets
        /// sweeping across; in narrower bands drifting slowly; in three patches wandering; in narrow columns drifting
        /// across; thicker toward the windward side (toward 0); thicker low (toward 1, for a height). The patterns move
        /// with <paramref name="clock"/>, slowly and without a jump.
        /// </summary>
        public static float Place(PortraitFxPattern pattern, float u, float w, float clock, int seed)
        {
            u = Clamp(u, 0f, 1f);
            w = Clamp(w, 0f, 0.9999f);
            double s = Phase(seed);
            switch (pattern)
            {
                case Pt.Windward:
                    return (float)(1 - Math.Sqrt(1 - u));
                case Pt.Low:
                    return (float)Math.Sqrt(u);
                case Pt.Clusters:
                {
                    int k = (int)(w * 3);
                    double c = 0.5 + 0.36 * Math.Sin(clock * (0.07 + 0.03 * k) + 2.1 * k + 2 * Math.PI * s);
                    return (float)(c + (u - 0.5) * 0.18);
                }
                case Pt.Columns:
                {
                    int k = (int)(w * 4);
                    double c = k / 4.0 + clock * 0.012 + s;
                    return (float)Frac(c + (u - 0.5) * 0.1);
                }
                case Pt.Bands:
                    return Bend(u, 3, 0.85, clock * 0.05 + s);
                case Pt.Sheets:
                    return Bend(u, 1, 0.75, clock * 0.15 + s);
                default:
                    return u;
            }
        }

        /// <summary>
        /// How strongly warm air lifts a piece at <paramref name="x"/> across the picture now (0 to 1): two warm columns
        /// <paramref name="width"/> wide drifting slowly across and round again out of sight, so the lift never jumps.
        /// </summary>
        public static float Updraft(float x, float clock, float width, int seed)
        {
            double w = Math.Max(0.05, width), s = Phase(seed), lift = 0;
            for (int k = 0; k < 2; k++)
            {
                double c = -0.35 - w + Frac(clock * 0.025 + s + 0.5 * k) * (1.7 + 2 * w);
                double d = (x - c) / w;
                if (d > -1 && d < 1) lift += (1 - d * d) * (1 - d * d);
            }
            return (float)Math.Min(1, lift);
        }

        /// <summary>
        /// The air turning in eddies <paramref name="size"/> across, slowly drifting: the push on a piece at (x, y), at
        /// most 1 each way. Pieces close together turn together, and the eddies neither gather nor scatter them.
        /// </summary>
        public static void Eddy(float x, float y, float clock, float size, int seed, out float ex, out float ey)
        {
            double k = 2 * Math.PI / Math.Max(0.08, size), s = 2 * Math.PI * Phase(seed);
            double ax = k * x + clock * 0.31 + s, ay = k * y - clock * 0.23 + 1.7 * s;
            ex = (float)(Math.Sin(ax) * Math.Cos(ay));
            ey = (float)(-Math.Cos(ax) * Math.Sin(ay));
        }

        /// <summary>
        /// A whirl wandering slowly over the picture: the push on a piece at (x, y), round the whirl's eye (quickest at
        /// <paramref name="size"/> from it, calm at the eye and far out; at most 1), turning one way or the other by seed.
        /// </summary>
        public static void Vortex(float x, float y, float clock, float size, int seed, out float vx, out float vy)
        {
            double s = 2 * Math.PI * Phase(seed), r0 = Math.Max(0.05, size);
            double dx = x - (0.5 + 0.28 * Math.Sin(clock * 0.09 + s)), dy = y - (0.48 + 0.16 * Math.Sin(clock * 0.13 + 2 * s));
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r < 1e-4)
            {
                vx = vy = 0f;
                return;
            }
            double speed = (r < r0 ? r / r0 : r0 / r) * ((seed & 1) == 0 ? 1 : -1);
            vx = (float)(-dy / r * speed);
            vy = (float)(dx / r * speed);
        }

        // A burst once a cycle: lowest (-1) at the cycle's start, highest (2.2) in its middle, 0 on average.
        private static double Burst(double x) => -1.5 * Math.Cos(x) + 0.6 * Math.Cos(2 * x) - 0.1 * Math.Cos(3 * x);

        // An even chance bent into a whole number of bands, thicker where the bands are, moving with the phase and coming round
        // from one side to the other; monotone, so no stretch between the bands is left empty.
        private static float Bend(float u, int bands, double strength, double phase) =>
            Clamp((float)Frac(u + strength * Math.Sin(2 * Math.PI * (bands * u - phase)) / (2 * Math.PI * bands)), 0f, 1f);

        private static double Frac(double v) => v - Math.Floor(v);

        // ---------------- Helpers ----------------

        private static double Bump(double x, double at, double width) => Math.Max(0, 1 - Math.Abs(x - at) / width);

        internal static uint Hash(int a, int b, int c)
        {
            uint h = 2166136261u;
            unchecked
            {
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h = (h ^ (uint)c) * 16777619u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
            }
            return h;
        }

        private static float Smooth(float lo, float hi, float x)
        {
            float t = Clamp((x - lo) / (hi - lo), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>How a piece of an effect moves, or how the sky's light changes (<see cref="PortraitFxMath.Motion"/>).</summary>
    public enum PortraitFxStyle : byte
    {
        /// <summary>Straight down (or straight across), as the wind leans it.</summary>
        Straight,
        /// <summary>Swaying gently from side to side.</summary>
        Sway,
        /// <summary>Tumbling: turning over fast, its fall quickening and slowing; across the picture, lifted and dropped in hops.</summary>
        Tumble,
        /// <summary>A pendulum zigzag: wide swings from side to side, the fall slowing at each end, tilting with the swing.</summary>
        Pendulum,
        /// <summary>Spiralling down (spinning like a seed); across the picture, in loops; moths in figures of eight; fireflies in slow loops.</summary>
        Spiral,
        /// <summary>Carried round by eddies in the air, pieces close together turning together.</summary>
        Eddy,
        /// <summary>Caught in a whirl that wanders over the picture.</summary>
        Vortex,
        /// <summary>Falling, but lifted by warm air where a warm column passes.</summary>
        Updraft,
        /// <summary>Rising from below, as specks off the ground or fireflies drifting up together.</summary>
        Rise,
        /// <summary>Streaming straight with the wind, fluttering a little.</summary>
        Stream,
        /// <summary>Each piece one of the ways of falling (sway, pendulum, tumble, spiral), chosen as it comes in.</summary>
        Mixed,
        /// <summary>A slow wandering flight, turning now and then.</summary>
        Wander,
        /// <summary>Hovering nearly still, bobbing.</summary>
        Hover,
        /// <summary>Darting quickly, then nearly still, then darting again.</summary>
        Dart,
        /// <summary>Circling round a light.</summary>
        Orbit
    }

    /// <summary>The rhythm of an effect over time (<see cref="PortraitFxMath.Rhythm"/>).</summary>
    public enum PortraitFxRhythm : byte
    {
        Steady,
        Pulses,
        Waves,
        Volleys,
        Dips,
        /// <summary>One piece at a time at long intervals (<see cref="PortraitFxMotion.period"/> seconds apart).</summary>
        Sparse
    }

    /// <summary>Where an effect's pieces come in over the picture (<see cref="PortraitFxMath.Place"/>); the darkness's creeping in from the edges.</summary>
    public enum PortraitFxPattern : byte
    {
        Even,
        Sheets,
        Bands,
        Clusters,
        Columns,
        Windward,
        Low,
        Edges
    }

    /// <summary>
    /// The numbers of a version's motion (<see cref="PortraitFxMath.Motion"/>), read by each effect its own way:
    /// <see cref="speed"/> how fast it falls, flies or drifts against the effect's usual (a lightning's flash: how long it
    /// lingers, below 1 longer); <see cref="sway"/> how far it swings (a share of the picture a second; for a moth how much its
    /// circle widens and narrows; for a heat's shimmer how far the rows sway) and <see cref="swayRate"/> how fast (radians a
    /// second; a moth's wing beat, a lightning's flicker); <see cref="swing"/> how many degrees the angle of a falling rain
    /// swings; <see cref="spin"/> how fast it turns against the usual (below 0: an aurora's folds and a shimmer's rows travel
    /// the other way); <see cref="slant"/> the degrees it leans (added to the wind's slant for rain, the lean of a fall, the
    /// climb or drop of something streaming across, the way a shadow or a haze drifts); <see cref="lift"/> how strongly warm
    /// air lifts it (or glints and motes rise); the <see cref="rhythm"/> with its <see cref="period"/> in seconds and its
    /// <see cref="depth"/> (0 none to 1 all; for one at a time, the share of the usual number about); the wind's
    /// <see cref="gust"/> (0 none to 1) every <see cref="gustEvery"/> seconds; the <see cref="pattern"/> over the picture;
    /// <see cref="scale"/> the size of its eddies, whirls, warm columns, folds, shadows or circles against the usual; and
    /// <see cref="bounce"/> how high a hailstone bounces (0 none).
    /// </summary>
    public struct PortraitFxMotion
    {
        public PortraitFxStyle style;
        public float speed, sway, swayRate, swing, spin, slant, lift;
        public PortraitFxRhythm rhythm;
        public float period, depth, gust, gustEvery;
        public PortraitFxPattern pattern;
        public float scale, bounce;
    }
}
