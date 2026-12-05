using System;
using System.Collections.Generic;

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
        public float fire, fireBig, wet, snowOn;
        public float cold, sick, heat, bleed, asleep;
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

            // The weathers of their own: drawn as what they are, not as plain rain.
            bool psychic = w.Contains("psychicrain") || w.Contains("psychicstorm") || Cond("PsychicRain");
            bool healing = w.Contains("healingrain") || Cond("VEE_FertileRainsGameCondition") || w.Contains("fertilerains");
            bool hurricane = w.Contains("hurricane");
            bool ashRain = w.Contains("volcanicashrain"), ash = !ashRain && w.Contains("volcanicash");
            if (hurricane) t[(int)PortraitFx.Hurricane] = 1f;
            else if (psychic) t[(int)PortraitFx.PsychicRain] = Math.Max(0.45f, rain);
            else if (healing) t[(int)PortraitFx.HealingRain] = Math.Max(0.4f, rain);
            else if (ashRain)
            {
                t[(int)PortraitFx.AshRain] = 1f;
                t[(int)PortraitFx.Rain] = 0.6f * rain;
            }
            else t[(int)PortraitFx.Rain] = rain;
            if (ash) t[(int)PortraitFx.AshRain] = 0.75f;
            if (w.Contains("hail") || Cond("Council_Hail")) t[(int)PortraitFx.Hail] = 1f;
            if (w.Contains("petalstorm")) t[(int)PortraitFx.PetalStorm] = 1f;
            if ((w.Contains("rainbow") || Cond("DoubleRainbow")) && s.sun > 0.3f) t[(int)PortraitFx.Rainbow] = 1f;

            // Snow by its strength; driven into a whiteout in a blizzard, a whiteout, or hard snow in a gale.
            t[(int)PortraitFx.Snow] = snow;
            if (w.Contains("whiteout") || Cond("VEE_Whiteout")) t[(int)PortraitFx.Whiteout] = 0.85f;
            else if (w.Contains("blizzard")) t[(int)PortraitFx.Whiteout] = 0.6f;
            else if (snow > 0.6f && wind > 1f) t[(int)PortraitFx.Whiteout] = Clamp((wind - 1f) * 0.5f, 0f, 0.35f);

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
            if (s.season == 0 && s.trees + s.flowers > 0 && s.temp > 4f && rain < 0.6f && snow < 0.05f)
                t[(int)PortraitFx.Petals] = Clamp(0.35f + 0.08f * Math.Min(s.trees + s.flowers, 6), 0f, 0.85f);
            if (Cond("Council_Fireflies") && night) t[(int)PortraitFx.Fireflies] = 1f;
            else if (night && !s.dry && s.temp > 14f && rain < 0.3f && snow <= 0f && (s.season == 1 || s.season == 0 && s.temp > 18f))
                t[(int)PortraitFx.Fireflies] = 0.6f;
            if (night && s.lightNear && s.temp > 8f && s.season != 3 && rain < 0.4f && snow <= 0f) t[(int)PortraitFx.Moths] = 0.8f;
            if (w.Contains("dust") || w.Contains("sand")) t[(int)PortraitFx.Dust] = 0.8f;
            else if (s.dry && wind > 0.6f && rain < 0.05f && snow < 0.05f) t[(int)PortraitFx.Dust] = Clamp(0.3f + (wind - 0.6f) * 1.2f, 0f, 1f);

            // The sky's light: cloud shadows on a cloudy or a partly cloudy day, the low sun, moonlight on a clear night, an
            // aurora (the game's, or now and then far from the equator), an eclipse, a toxic sky, a heat wave's shimmer.
            bool clouded = w.Contains("overcast") || w.Contains("fog") || w.Contains("pall") || w.Contains("darkness") || w.Contains("forsaken");
            float clear = clouded ? 0.3f : 1f - 0.75f * Clamp(rain * 2f + snow * 2f, 0f, 1f);
            if (day && rain < 0.05f && snow < 0.05f && !clouded)
            {
                if (w == "cloudy") t[(int)PortraitFx.CloudShadows] = 0.8f;
                else if (w.Contains("windy")) t[(int)PortraitFx.CloudShadows] = 0.6f;
                else if (w == "clear" && DayChance(s.day, 17) < 0.35f) t[(int)PortraitFx.CloudShadows] = 0.5f;
            }
            t[(int)PortraitFx.LowSun] = LowSun(s.sun) * clear;
            if (dark <= 0f) t[(int)PortraitFx.Moonlight] = Clamp((0.12f - s.sun) / 0.12f, 0f, 1f) * 0.9f * clear;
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
            t[(int)PortraitFx.MoonRim] = t[(int)PortraitFx.Moonlight];
            // Raining on them now: wet at once, by the rain's strength.
            if (rain > 0.15f || t[(int)PortraitFx.Hurricane] > 0f || t[(int)PortraitFx.HealingRain] > 0f || t[(int)PortraitFx.PsychicRain] > 0f)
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
            if (s.room && s.sun > 0.35f)
            {
                t[(int)PortraitFx.WindowLight] = Clamp((s.sun - 0.35f) / 0.3f, 0f, 1f) * (s.rain > 0.3f || s.snow > 0.3f ? 0.45f : 0.8f);
                t[(int)PortraitFx.Motes] = 0.4f + 0.3f * t[(int)PortraitFx.WindowLight];
            }
            else if (fire > 0.3f && !s.open) t[(int)PortraitFx.Motes] = 0.3f;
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
        /// fills in as it comes, never all at once.
        /// </summary>
        public static int Active(float level, int most) => level <= 0.01f ? 0 : Math.Max(1, Math.Min(most, (int)Math.Round(Clamp(level, 0f, 1f) * most)));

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

        /// <summary>
        /// One of rain's three depths (0 far behind the person, 1 behind, 2 in front) at full strength in a version: how many
        /// drops, how fast they fall (picture heights a second), how long and how wide their streaks (a share of the picture's
        /// width) and how strong. Heavier rain is more, longer and faster drops; the versions are a fine even rain, long heavy
        /// streaks, rain with big drops, a light silver rain, a gusty one, and one that comes in sheets.
        /// </summary>
        public static void RainDepth(int depth, int version, float level, out int most, out float speed, out float length, out float width, out float alpha)
        {
            level = Clamp(level, 0f, 1f);
            int[] baseMost = { 70, 46, 22 };
            float[] depthSpeed = { 0.9f, 1.25f, 1.7f }, depthLen = { 0.05f, 0.08f, 0.13f }, depthWidth = { 0.0035f, 0.005f, 0.008f }, depthAlpha = { 0.28f, 0.4f, 0.5f };
            int d = Math.Max(0, Math.Min(2, depth));
            float many = 1f, fast = 1f, longer = 1f, wider = 1f, strong = 1f;
            switch (version)
            {
                case 1:
                    longer = 1.5f;
                    fast = 1.15f;
                    many = 0.8f;
                    break;
                case 2:
                    wider = 1.5f;
                    longer = 0.8f;
                    many = 0.75f;
                    break;
                case 3:
                    strong = 0.75f;
                    wider = 0.8f;
                    fast = 0.9f;
                    break;
                case 5:
                    many = 1.15f;
                    break;
            }
            most = (int)Math.Round(baseMost[d] * many);
            speed = depthSpeed[d] * fast * (0.7f + 0.6f * level);
            length = depthLen[d] * longer * (0.55f + 0.6f * level);
            width = depthWidth[d] * wider;
            alpha = depthAlpha[d] * strong * (0.6f + 0.4f * level);
        }

        /// <summary>
        /// The slant of falling rain or snow in degrees (to the side the day's wind blows), from the map's wind: none in still
        /// air, up to about 50 degrees in a gale, with slow gusts that a gusty version makes stronger.
        /// </summary>
        public static float Slant(float wind, float clock, int seed, bool gusty)
        {
            wind = Clamp(wind, 0f, 2.5f);
            float baseDeg = Math.Min(48f, wind * 22f);
            float gust = (float)(Math.Sin(clock * 0.45 + (seed & 255) * 0.1) * (gusty ? 0.45 : 0.22) + Math.Sin(clock * 1.6 + 1.3) * 0.06);
            return Clamp(baseDeg * (1f + gust), 0f, 62f);
        }

        /// <summary>Which way the wind blows on a day, the same for everyone that day: true to the right.</summary>
        public static bool WindRight(int day) => DayChance(day, 3) < 0.5f;

        /// <summary>
        /// How far sideways snow drifts each second, in picture widths: a little in still air, driven hard in a gale; flakes
        /// sway as they fall.
        /// </summary>
        public static float SnowDrift(float wind, float level) => Clamp(wind, 0f, 2.5f) * (0.08f + 0.22f * Clamp(level, 0f, 1f));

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

        /// <summary>The flash of a lightning in a version as it shows on the picture, from the map's own (0 to 1): once, flickering twice or three times, the light lingering.</summary>
        public static float Flash(int version, float mapFlash, float clock)
        {
            mapFlash = Clamp(mapFlash, 0f, 1f);
            switch (version % 6)
            {
                case 1:
                case 4:
                    return mapFlash * (float)(0.75 + 0.25 * Math.Sign(Math.Sin(clock * 38.0)));
                case 2:
                    return mapFlash * (float)(0.7 + 0.3 * Math.Abs(Math.Sin(clock * 22.0)));
                case 3:
                    return (float)Math.Sqrt(mapFlash);
                default:
                    return mapFlash;
            }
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

        private static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;
    }
}
