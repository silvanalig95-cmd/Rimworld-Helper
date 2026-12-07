using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    public static partial class FaceEngine
    {
        /// <summary>
        /// The large portrait's effects for a person now, for the window "Effects showing now" (PortraitFxNow.cs): copied from
        /// what the drawing keeps for them (read every two seconds and eased each frame by the drawing itself), nothing stepped
        /// or read again here but the names of the weather and the game conditions. Called only while the window is open, a
        /// few times a second; the drawing does no more for it.
        /// </summary>
        internal static void FxNowOf(Pawn p, PortraitFxNowState st)
        {
            if (p == null || st == null) return;
            st.alive = BackdropAliveOn;
            int id = p.thingIDNumber;
            if (fxViews.TryGetValue(id, out var v) && v.read)
            {
                st.sceneDrawn = Time.frameCount - v.shownFrame <= 2;
                Array.Copy(v.level, st.level, PortraitFxMath.Count);
                Array.Copy(v.target, st.target, PortraitFxMath.Count);
                Array.Copy(v.version, st.version, PortraitFxMath.Count);
                for (int i = 0; i < PortraitFxMath.Count; i++) st.versions[i] = FxVersions((PortraitFx)i);
                st.scene = v.scene;
                float flash = FxFlashSeen(v);
                st.flashWant = flash;
                st.flash = PortraitFxOff.Scene(PortraitFx.Lightning) ? 0f : flash;
                st.flashVersion = PortraitFxMath.Version(v.pawn, v.weatherSpell, PortraitFx.Lightning, 6);
                FxNowNames(v.map, st);
            }
            if (fxNears.TryGetValue(id, out var n))
            {
                st.onPersonDrawn = st.sceneDrawn && Time.frameCount - n.masksFrame <= 2;
                st.glow = n.glow;
                st.shade = n.shade;
                st.shadeWant = st.alive ? PortraitFxMath.Shade(n.glow) : 0f;
                st.lamp = n.lamp;
                st.lampWant = st.alive ? n.lampTo : 0f;
                st.fireLabel = n.fireDef?.label;
                st.lampLabel = n.godName ?? n.lampDef?.label;
                st.paintedHearth = n.hearthOnly;
                st.sickLook = n.sickLook;
            }
            // The darker corners as FxFront draws them: what the dark round the face leaves of them.
            float dark = PortraitFxMath.DarkOn(st.shade, st.level[(int)PortraitFx.Asleep]);
            st.cornersWant = PortraitFxMath.Corners(st.alive, st.level) * (1f - Mathf.Clamp01(dark > 0.004f ? dark : 0f));
            st.corners = PortraitFxOff.Corners ? 0f : st.cornersWant;
            // The haze over the backdrop, eased for the person the large portrait showed last.
            if (st.alive && alivePawn == id && Time.frameCount - aliveFrame <= 2)
            {
                st.hazeWant = aliveHaze;
                st.haze = PortraitFxOff.Haze ? 0f : aliveHaze;
            }
        }

        /// <summary>The fire and the lamp lighting the person, as the effects last read them (the window shows their own icons).</summary>
        internal static void FxLightsOf(Pawn p, out ThingDef fire, out ThingDef lamp)
        {
            fire = lamp = null;
            if (p == null || !fxNears.TryGetValue(p.thingIDNumber, out var n)) return;
            fire = n.fireDef;
            lamp = n.lampDef;
        }

        /// <summary>The weather's name, the game conditions on the map and the world by their names, the temperature outdoors.</summary>
        private static void FxNowNames(Map map, PortraitFxNowState st)
        {
            st.conditions.Clear();
            st.weatherLabel = null;
            st.tempText = null;
            if (map == null) return;
            try
            {
                st.weatherLabel = map.weatherManager?.curWeather?.label;
                var temp = map.mapTemperature;
                if (temp != null) st.tempText = temp.OutdoorTemp.ToStringTemperature("F0");
                foreach (var c in map.gameConditionManager.ActiveConditions)
                    if (c?.def != null)
                        st.conditions[c.def.defName] = c.Label;
                var world = Find.World?.gameConditionManager;
                if (world != null)
                    foreach (var c in world.ActiveConditions)
                        if (c?.def != null && !st.conditions.ContainsKey(c.def.defName))
                            st.conditions[c.def.defName] = c.Label;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the window of the effects showing now: the weather's and the conditions' names", e);
            }
        }
    }
}
