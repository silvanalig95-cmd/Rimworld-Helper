using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects lent to Rimfolk (the player's rule since 29 November 2026: "the Quiet Wonders mod should really
    /// also provide you with a ton of visual effects for gods and all other rimfolk occurences"; CLAUDE.md). Its 70 effects
    /// are flecks of its own fleck system, made through the game's own <c>map.flecks.CreateFleck</c>; Rimfolk makes them by
    /// name, through its own <c>QWSpawn.Fleck</c> where found (its height bands and its check for air on a space map), each
    /// as Quiet Wonders' code makes it (<see cref="QuietWondersFxMath.Presets"/>). Its eight sounds play by name. Every call
    /// answers whether it showed anything, so the caller shows the game's own effect when it didn't: without Quiet Wonders,
    /// with the setting off, or with a name it no longer has. A brief effect (over within a few seconds) beyond the camera's
    /// view of the map being looked at (a few cells past its edge, or the world map shown) is not made at all and answers
    /// true, as if shown: nobody would see it, so the caller's own effect isn't made there either. A lasting one is made
    /// wherever it is, so whoever looks there next sees it.
    /// </summary>
    public static class QuietWondersFx
    {
        public const string PackageId = "choco.quietwonders";

        private static bool looked;
        private static MethodInfo spawn;
        /// <summary>QWSpawn.Fleck as a direct call (no array of boxed arguments for each effect), when it returns nothing; else null and it is invoked.</summary>
        private static Action<Map, FleckDef, Vector3, float, float, float, Color, Vector3, float, float, float, float> spawnCall;
        private static bool loaded;
        private static readonly Dictionary<string, FleckDef> flecks = new Dictionary<string, FleckDef>();
        private static readonly Dictionary<string, SoundDef> sounds = new Dictionary<string, SoundDef>();

        /// <summary>Quiet Wonders is loaded (its fleck system found).</summary>
        public static bool Loaded
        {
            get
            {
                Look();
                return loaded;
            }
        }

        /// <summary>Loaded, and the setting (Quiet Wonders' effects in Rimfolk's moments) on.</summary>
        public static bool On => Loaded && (ColonyCouncilMod.Settings?.quietWondersFx ?? true);

        private static void Look()
        {
            if (looked) return;
            looked = true;
            try
            {
                loaded = GenTypes.GetTypeInAnyAssembly("QuietWonders.QWFleckSystem") != null;
                var t = GenTypes.GetTypeInAnyAssembly("QuietWonders.QWSpawn");
                spawn = t == null ? null : AccessTools.Method(t, "Fleck", new[]
                {
                    typeof(Map), typeof(FleckDef), typeof(Vector3), typeof(float), typeof(float), typeof(float), typeof(Color), typeof(Vector3),
                    typeof(float), typeof(float), typeof(float), typeof(float)
                });
                if (spawn != null && spawn.IsStatic && spawn.ReturnType == typeof(void))
                    spawnCall = (Action<Map, FleckDef, Vector3, float, float, float, Color, Vector3, float, float, float, float>)Delegate.CreateDelegate(
                        typeof(Action<Map, FleckDef, Vector3, float, float, float, Color, Vector3, float, float, float, float>), spawn, false);
            }
            catch (Exception e)
            {
                loaded = false;
                CouncilLog.ErrorOnce("Quiet Wonders' effects: finding them", e);
            }
        }

        /// <summary>One of its effects by name, while on; null otherwise.</summary>
        public static FleckDef Fleck(string name)
        {
            if (!On || name.NullOrEmpty()) return null;
            if (!flecks.TryGetValue(name, out var def))
            {
                def = DefDatabase<FleckDef>.GetNamedSilentFail(name);
                flecks[name] = def;
            }
            return def;
        }

        /// <summary>
        /// One of its effects at a point, made as Quiet Wonders makes it; <paramref name="tint"/> replaces its colour (its
        /// alpha kept unless given), <paramref name="size"/> scales it, <paramref name="drift"/> sets its movement. False
        /// when nothing was shown (the caller's own effect then).
        /// </summary>
        public static bool Show(Map map, string name, Vector3 at, Color? tint = null, float size = 1f, Vector3? drift = null)
        {
            if (!QuietWondersFxMath.Presets.TryGetValue(name ?? "", out var p))
                p = new QuietWondersFxMath.Preset(0f, 0.3f, 1f, 2f, 0.5f, 0.6f, 1f, 1f, 1f, 1f);
            return ShowWith(map, name, at, p, tint, size, drift);
        }

        /// <summary>
        /// One of its effects made as <paramref name="p"/> says (for one the table doesn't have, or made otherwise than usual);
        /// <paramref name="facing"/> turns it (a frog facing its hop), else a random turn.
        /// </summary>
        public static bool ShowWith(Map map, string name, Vector3 at, QuietWondersFxMath.Preset p, Color? tint = null, float size = 1f, Vector3? drift = null,
            float? facing = null)
        {
            var def = Fleck(QuietWondersFxMath.DefOf(name));
            if (def == null || map == null || !at.ShouldSpawnMotesAt(map)) return false;
            // Brief and out of sight: nothing made, and nothing for the caller to make in its place.
            if (QuietWondersFxMath.Brief(p.h1, p.life1, p.rest1) && !OnScreen(map, at)) return true;
            // One that floats on water ends at once anywhere else: not shown, so the caller's own effect is.
            if (QuietWondersFxMath.WaterOnly.Contains(name))
            {
                var c = at.ToIntVec3();
                if (!c.InBounds(map) || !(c.GetTerrain(map)?.IsWater ?? false)) return false;
            }
            float height = Rand.Range(p.h0, p.h1), life = Rand.Range(p.life0, p.life1), scale = Rand.Range(p.s0, p.s1) * size;
            var color = new Color(p.r, p.g, p.b, p.a);
            if (tint.HasValue) color = new Color(tint.Value.r, tint.Value.g, tint.Value.b, tint.Value.a < 1f ? tint.Value.a : p.a);
            var vel = drift ?? new Vector3(Rand.Range(-p.side, p.side), 0f, Rand.Range(p.up0, p.up1));
            float rotation = facing ?? Rand.Range(0f, 360f), rotRate = p.spin > 0f ? Rand.Range(-p.spin, p.spin) : 0f, orbit = p.orbit > 0f ? Rand.Range(p.orbit * 0.6f, p.orbit * 1.4f) : 0f;
            float rest = p.rest1 > 0f ? Rand.Range(p.rest0, p.rest1) : 0f;
            try
            {
                if (spawnCall != null)
                    spawnCall(map, def, at, height, life, scale, color, vel, rotation, rotRate, orbit, rest);
                else if (spawn != null)
                    spawn.Invoke(null, new object[] { map, def, at, height, life, scale, color, vel, rotation, rotRate, orbit, rest });
                else
                    map.flecks.CreateFleck(new FleckCreationData
                    {
                        def = def, spawnPosition = at, airTimeLeft = height, solidTimeOverride = life, scale = scale, instanceColor = color,
                        velocity = vel, rotation = rotation, rotationRate = rotRate, orbitSpeed = orbit, targetSize = rest, ageTicksOverride = -1
                    });
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders' effects: showing " + name, e);
                spawn = null;
                spawnCall = null;
                return false;
            }
        }

        /// <summary>
        /// The point is within the camera's view of the map (by <see cref="QuietWondersFxMath.ViewMargin"/> cells past its
        /// edge, so an effect drifting in from just outside still shows); false with the world map shown. True when the view
        /// can't be read, as before this check.
        /// </summary>
        public static bool OnScreen(Map map, Vector3 at)
        {
            try
            {
                if (map != Find.CurrentMap || Find.CameraDriver == null) return true;
                if (WorldRendererUtility.WorldRendered) return false;
                var view = Find.CameraDriver.CurrentViewRect;
                var c = at.ToIntVec3();
                return QuietWondersFxMath.InView(c.x, c.z, view.minX, view.minZ, view.maxX, view.maxZ);
            }
            catch
            {
                return true;
            }
        }

        /// <summary>A few of an effect scattered round a point within <paramref name="radius"/> cells; how many were shown.</summary>
        public static int Scatter(Map map, string name, Vector3 at, int count, float radius, Color? tint = null, float size = 1f)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * radius;
                if (Show(map, name, at + new Vector3(o.x, 0f, o.y), tint, size)) n++;
            }
            return n;
        }

        /// <summary>A few effects picked from <paramref name="names"/> (those it has), scattered round a point; how many were shown.</summary>
        public static int ScatterAny(Map map, IReadOnlyList<string> names, Vector3 at, int count, float radius, Color? tint = null, float size = 1f)
        {
            if (names == null || names.Count == 0 || !On) return 0;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * radius;
                if (Show(map, names[Rand.Range(0, names.Count)], at + new Vector3(o.x, 0f, o.y), tint, size)) n++;
            }
            return n;
        }

        /// <summary>A god's domain's effects at a point (<see cref="QuietWondersFxMath.Domain"/>), in its colour where given; how many were shown.</summary>
        public static int Domain(Map map, string domain, Vector3 at, int count, float radius, Color? tint = null) =>
            ScatterAny(map, QuietWondersFxMath.Domain(domain), at, count, radius, tint);

        /// <summary>One of its sounds at a cell; false when it isn't there (the caller's own sound then, or none).</summary>
        public static bool Play(Map map, string name, IntVec3 cell)
        {
            if (!On || map == null || name.NullOrEmpty() || !cell.InBounds(map)) return false;
            if (!sounds.TryGetValue(name, out var def))
            {
                def = DefDatabase<SoundDef>.GetNamedSilentFail(name);
                sounds[name] = def;
            }
            if (def == null) return false;
            try
            {
                def.PlayOneShot(new TargetInfo(cell, map));
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders' sounds: " + name, e);
                return false;
            }
        }
    }
}
