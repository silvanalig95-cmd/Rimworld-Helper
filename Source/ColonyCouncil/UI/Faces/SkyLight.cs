using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The light where a person stands as the map is drawn, for the large portrait's light on them and its backdrop's step of
    /// light (the player, 5 December 2026, with a screenshot of a colonist in pouring rain under dark clouds at ten in the
    /// morning: "the game clearly doesn't recognize that it's actually the pawn is in a dark space ... just because I guess
    /// someone is outside during day doesn't mean they immediately are also in the sun ... here it should actually be more a
    /// bit darkened"). The game counts open ground by day as full daylight in any weather; the map is drawn darker by the
    /// weather's own sky colour (grey in rain) and, with Dynamic Atmosphere, by its cloud shadows and haze. Those are read
    /// here (Dynamic Atmosphere by name, softly; nothing of it without the mod) at most once a second for a map, and cut the
    /// sky's share of the light on open ground; lamps, fires and roofed rooms keep the game's own light.
    /// </summary>
    public static class SkyLight
    {
        public const string ComponentType = "DynamicAtmosphere.MapComponent_Atmosphere", ModType = "DynamicAtmosphere.DynamicAtmosphereMod";

        private static int cutMap = -1;
        private static float cutRead = -10f, cut;
        private static bool looked, failed;
        private static Type component;
        private static PropertyInfo stateProp;
        private static FieldInfo coverF, darkF, hazeF, settingsF, shadowsOnF, shadowF, hazeOnF, hazeStrF;

        /// <summary>How much of the open sky's light the weather takes away on this map now (0 none, at most 0.85).</summary>
        public static float CutAt(Map map)
        {
            if (map == null) return 0f;
            float now = Time.realtimeSinceStartup;
            if (map.uniqueID == cutMap && now >= cutRead && now - cutRead < 1f) return cut;
            cutMap = map.uniqueID;
            cutRead = now;
            try
            {
                cut = Read(map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's light: reading the sky", e);
                cut = 0f;
            }
            return cut;
        }

        /// <summary>The light where the person stands (0 dark to 1 full daylight), the weather's darkness under the open sky taken in.</summary>
        public static float LightAt(Pawn p)
        {
            var map = p?.MapHeld;
            if (map == null) return 1f;
            var pos = p.PositionHeld;
            if (!pos.IsValid || !pos.InBounds(map)) return 1f;
            float glow = map.glowGrid.GroundGlowAt(pos);
            bool open = !map.roofGrid.Roofed(pos);
            if (!open) return glow;
            float lamps = map.glowGrid.GroundGlowAt(pos, false, true);
            return PortraitFxMath.LightAt(glow, lamps, true, CutAt(map));
        }

        private static float Read(Map map)
        {
            float skyLum = 1f, clearLum = 1f;
            var wm = map.weatherManager;
            var clear = WeatherDefOf.Clear;
            if (wm?.curWeather?.Worker != null && clear?.Worker != null)
            {
                var b = wm.curWeather.Worker.CurSkyTarget(map);
                var last = wm.lastWeather?.Worker != null ? wm.lastWeather : wm.curWeather;
                var a = last.Worker.CurSkyTarget(map);
                skyLum = Lum(Color.Lerp(a.colors.sky, b.colors.sky, wm.TransitionLerpFactor));
                clearLum = Lum(clear.Worker.CurSkyTarget(map).colors.sky);
            }
            float cover = 0f, dark = 0f, haze = 0f;
            // Dynamic Atmosphere settles its sky only for the map on screen.
            if (map == Find.CurrentMap) Atmosphere(map, ref cover, ref dark, ref haze);
            return PortraitFxMath.SkyCut(skyLum, clearLum, cover, dark, haze);
        }

        private static float Lum(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        /// <summary>Dynamic Atmosphere's cloud cover, the darkness its shadows are drawn at (its setting and Rimfolk's share taken in) and its haze, where it is on.</summary>
        private static void Atmosphere(Map map, ref float cover, ref float dark, ref float haze)
        {
            if (failed || !Look()) return;
            try
            {
                MapComponent comp = null;
                var list = map.components;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].GetType() == component)
                    {
                        comp = list[i];
                        break;
                    }
                var state = comp != null ? stateProp.GetValue(comp, null) : null;
                var settings = settingsF.GetValue(null);
                if (state == null || settings == null) return;
                if ((bool)shadowsOnF.GetValue(settings))
                {
                    cover = (float)coverF.GetValue(state);
                    dark = (float)darkF.GetValue(state) * (float)shadowF.GetValue(settings) * SkyIndoors.CloudShare;
                }
                if ((bool)hazeOnF.GetValue(settings)) haze = (float)hazeF.GetValue(state) * (float)hazeStrF.GetValue(settings);
            }
            catch (Exception e)
            {
                failed = true;
                CouncilLog.ErrorOnce("the large portrait's light: Dynamic Atmosphere's clouds (left out from now)", e);
            }
        }

        private static bool Look()
        {
            if (looked) return component != null;
            looked = true;
            try
            {
                component = GenTypes.GetTypeInAnyAssembly(ComponentType);
                var mod = GenTypes.GetTypeInAnyAssembly(ModType);
                if (component == null || mod == null)
                {
                    component = null;
                    return false;
                }
                stateProp = AccessTools.Property(component, "State");
                settingsF = AccessTools.Field(mod, "Settings");
                var stateType = stateProp?.PropertyType;
                var settingsType = settingsF?.FieldType;
                if (stateType == null || settingsType == null || !settingsF.IsStatic)
                {
                    component = null;
                    return false;
                }
                coverF = AccessTools.Field(stateType, "cloudCover");
                darkF = AccessTools.Field(stateType, "cloudDarkness");
                hazeF = AccessTools.Field(stateType, "haze");
                shadowsOnF = AccessTools.Field(settingsType, "mapCloudShadows");
                shadowF = AccessTools.Field(settingsType, "mapShadowStrength");
                hazeOnF = AccessTools.Field(settingsType, "mapHaze");
                hazeStrF = AccessTools.Field(settingsType, "mapHazeStrength");
                bool F(FieldInfo f, Type t) => f != null && f.FieldType == t;
                if (!(F(coverF, typeof(float)) && F(darkF, typeof(float)) && F(hazeF, typeof(float)) && F(shadowsOnF, typeof(bool)) && F(shadowF, typeof(float))
                      && F(hazeOnF, typeof(bool)) && F(hazeStrF, typeof(float))))
                    component = null;
            }
            catch (Exception e)
            {
                component = null;
                CouncilLog.ErrorOnce("the large portrait's light: finding Dynamic Atmosphere's sky", e);
            }
            return component != null;
        }
    }
}
