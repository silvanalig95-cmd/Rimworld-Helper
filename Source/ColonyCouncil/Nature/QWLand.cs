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
    /// Quiet Wonders' effects and sounds in the land's and the weather's moments (the player's picks of 29 November 2026:
    /// "Birds leave in autumn and return in spring with the wild animals' migration; fish leap and frogs come out at the water
    /// events; steam at new springs; rock chips at landslides and sinkholes; embers and ash at a waking mountain; seeds
    /// drifting where the land grows back; mist at fog events", and "Its 8 sounds where they fit"). Each moment is made as
    /// Quiet Wonders' own code makes it (QWLandMath) and answers whether it showed anything, so the caller keeps the game's
    /// own effect for when it didn't: without Quiet Wonders, with the setting off, or with a name it no longer has. Only on
    /// the map in view, a few at a time; docs/quiet-wonders-land.md lists each place.
    /// </summary>
    public static class QWLand
    {
        private static bool On => QuietWondersFx.On;

        // ================= Made with everything given =================

        private static bool looked;
        private static MethodInfo spawn;
        /// <summary>Its spawn as a direct call when it returns nothing (no array of boxed arguments for each effect); else null and it is invoked.</summary>
        private static Action<Map, FleckDef, Vector3, float, float, float, Color, Vector3, float, float, float, float> spawnCall;
        private static readonly Dictionary<FleckDef, float> speeds = new Dictionary<FleckDef, float>();

        private static void Look()
        {
            if (looked) return;
            looked = true;
            try
            {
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
                spawn = null;
                spawnCall = null;
                CouncilLog.ErrorOnce("Quiet Wonders' effects on the land: finding its spawn", e);
            }
        }

        /// <summary>
        /// One of its effects with its turn, its wait and its rise or landing height given (QuietWondersFx.ShowWith picks
        /// those at random): a frog facing its hop, birds setting off one after another, a chip's throw and the moment it
        /// lies, a wave's foam along the shore. Through Quiet Wonders' own spawn where found. False when nothing was shown.
        /// </summary>
        private static bool Raw(Map map, string name, Vector3 at, float height, float life, float scale, Color color, Vector3 vel,
            float rotation = 0f, float rotRate = 0f, float orbit = 0f, float rest = 0f)
        {
            var def = QuietWondersFx.Fleck(name);
            if (def == null || map == null || !at.ShouldSpawnMotesAt(map)) return false;
            // Brief and out of sight: nothing made, and nothing for the caller to make in its place (QuietWondersFx.ShowWith's rule).
            if (QuietWondersFxMath.Brief(height, life, rest) && !QuietWondersFx.OnScreen(map, at)) return true;
            Look();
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
                CouncilLog.ErrorOnce("Quiet Wonders' effects on the land: " + name, e);
                spawn = null;
                spawnCall = null;
                return false;
            }
        }

        /// <summary>One of the land's own ways of making an effect (QWLandMath.Made), at a point.</summary>
        private static bool Made(Map map, string way, Vector3 at, Color? tint = null, float size = 1f, Vector3? drift = null) =>
            QWLandMath.Made.TryGetValue(way, out var m) && QuietWondersFx.ShowWith(map, m.effect, at, m.preset, tint, size, drift);

        /// <summary>A kind's own speed (its QWFleckProps), read once by name; <paramref name="fallback"/> when it has none.</summary>
        private static float Speed(FleckDef def, float fallback)
        {
            if (def == null) return fallback;
            if (speeds.TryGetValue(def, out float s)) return s;
            s = fallback;
            try
            {
                var ext = def.modExtensions?.FirstOrDefault(x => x != null && x.GetType().Name == "QWFleckProps");
                if (ext != null && AccessTools.Field(ext.GetType(), "speed")?.GetValue(ext) is float v && v > 0f) s = v;
            }
            catch
            {
                // Its props read otherwise now: the usual speed.
            }
            speeds[def] = s;
            return s;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private static Vector3 Jitter(float r)
        {
            var o = Rand.InsideUnitCircle * r;
            return new Vector3(o.x, 0f, o.y);
        }

        /// <summary>One of its sounds at a cell (QuietWondersFx.Play): false without it.</summary>
        internal static bool Play(Map map, string sound, IntVec3 cell) => QuietWondersFx.Play(map, sound, cell);

        // ================= Stone and earth =================

        /// <summary>A rock's colour as Quiet Wonders' mining reads it: its chunk's stuff, else its own drawing, else its chunk's, else stone.</summary>
        internal static Color RockColour(ThingDef rock)
        {
            var chunk = rock?.building?.mineableThing;
            if (chunk?.stuffProps != null) return Opaque(chunk.stuffProps.color);
            if (rock?.graphicData != null && !White(rock.graphicData.color)) return Opaque(rock.graphicData.color);
            if (chunk?.graphicData != null && !White(chunk.graphicData.color)) return Opaque(chunk.graphicData.color);
            return new Color(QWLandMath.StoneR, QWLandMath.StoneG, QWLandMath.StoneB);
        }

        private static bool White(Color c) => QWLandMath.NearWhite(c.r, c.g, c.b);

        private static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);

        private static Color Soil => new Color(QWLandMath.SoilR, QWLandMath.SoilG, QWLandMath.SoilB);

        /// <summary>
        /// Stones coming off at a cell: <paramref name="chips"/> chips of the rock thrown out, falling and lying a moment, and a
        /// puff of its dust, as Quiet Wonders' mining makes them (QWMining.Burst). False when nothing was shown.
        /// </summary>
        internal static bool RockFall(Map map, IntVec3 cell, ThingDef rock, int chips, float dust = 1f)
        {
            if (!On || map == null || !cell.InBounds(map)) return false;
            return Burst(map, Flat(cell.ToVector3Shifted()), RockColour(rock), chips, dust);
        }

        private static bool Burst(Map map, Vector3 at, Color tone, int chips, float dust)
        {
            QWLandMath.ChipTone(tone.r, tone.g, tone.b, out float cr, out float cg, out float cb);
            bool shown = false;
            for (int i = 0; i < chips; i++)
            {
                float a = Rand.Range(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float shade = Rand.Range(0.85f, 1.15f);
                var colour = new Color(Mathf.Clamp01(cr * shade), Mathf.Clamp01(cg * shade), Mathf.Clamp01(cb * shade), 1f);
                shown |= Raw(map, QWLandMath.Chips[Rand.Range(0, QWLandMath.Chips.Length)], at + dir * Rand.Range(0.05f, 0.35f), Rand.Range(0.35f, 0.9f), 2.5f,
                    Rand.Range(0.28f, 0.48f), colour, dir * Rand.Range(0.8f, 2.2f), Rand.Range(0f, 360f), Rand.Range(-540f, 540f), Rand.Range(1.8f, 3.4f), Rand.Range(0.6f, 1.4f));
            }
            if (dust > 0f)
            {
                QWLandMath.DustTone(tone.r, tone.g, tone.b, out float dr, out float dg, out float db);
                for (int i = 0, n = Rand.RangeInclusive(1, 2); i < n; i++)
                {
                    float a = Rand.Range(0f, Mathf.PI * 2f);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    shown |= Made(map, QWLandMath.MineDust, at + dir * Rand.Range(0.1f, 0.3f), new Color(dr, dg, db, 0.55f), dust, dir * Rand.Range(0.3f, 0.6f));
                }
            }
            return shown;
        }

        /// <summary>Earth crumbling at a cell (the ground cracking or giving way): crumbs of soil dropping, and a few small clods thrown. False when nothing was shown.</summary>
        internal static bool Crumbs(Map map, IntVec3 cell, int clods = 2)
        {
            if (!On || map == null || !cell.InBounds(map)) return false;
            var at = Flat(cell.ToVector3Shifted());
            bool shown = false;
            for (int i = 0, n = Rand.RangeInclusive(2, 3); i < n; i++) shown |= Made(map, QWLandMath.EarthCrumb, at + Jitter(0.45f));
            if (clods > 0) shown |= Burst(map, at, Soil, clods, 0f);
            return shown;
        }

        /// <summary>
        /// The ground giving way into a sinkhole at a cell: clods of earth falling in and crumbs, and where water now stands,
        /// its splash and a ring on it. False when nothing was shown.
        /// </summary>
        internal static bool GivesWay(Map map, IntVec3 cell, bool water)
        {
            if (!Crumbs(map, cell, Rand.RangeInclusive(2, 3))) return false;
            if (water)
            {
                var at = Flat(cell.ToVector3Shifted());
                Made(map, QWLandMath.PondSplash, at + Jitter(0.3f));
                QuietWondersFx.Show(map, QWLandMath.Ripple, at);
            }
            return true;
        }

        // ================= Water =================

        /// <summary>A fish leaping out of the water at a cell and back in, with its splash and the sound of it (QWPond.Leap). False when nothing was shown.</summary>
        internal static bool FishLeap(Map map, IntVec3 c)
        {
            if (!On || map == null || !c.InBounds(map) || c.GetTerrain(map)?.IsWater != true) return false;
            var at = Flat(c.ToVector3Shifted() + Jitter(0.3f));
            float len = Rand.Range(0.6f, 1f);
            var leap = new Vector3(Rand.Bool ? len : -len, 0f, Rand.Range(-0.15f, 0.15f));
            var p = QWLandMath.Made[QWLandMath.Leap].preset;
            if (!QuietWondersFx.ShowWith(map, QWLandMath.FishName(leap.x), at, p, null, 1f, leap)) return false;
            Made(map, QWLandMath.PondSplash, at);
            Play(map, QWLandMath.FishSplash, c);
            return true;
        }

        /// <summary>
        /// Frogs out on the bank by the water near <paramref name="near"/>: each sits a moment where it came out (one after
        /// another), then hops into the water facing the way it goes, as Quiet Wonders' frogs do (QWPond.Jump). How many.
        /// </summary>
        internal static int Frogs(Map map, IntVec3 near, int count, float radius = 6f)
        {
            if (!On || map == null || !near.InBounds(map)) return 0;
            var def = QuietWondersFx.Fleck(QWLandMath.Frog);
            if (def == null) return 0;
            float flight = QWLandMath.FrogFlight(Speed(def, 4.5f));
            int n = 0;
            foreach (var bank in GenRadial.RadialCellsAround(near, radius, true).InRandomOrder().Take(80))
            {
                if (n >= count) break;
                if (!bank.InBounds(map) || bank.Fogged(map) || bank.Roofed(map) || !bank.Standable(map) || bank.GetTerrain(map).IsWater) continue;
                var water = IntVec3.Invalid;
                foreach (var d in GenAdj.AdjacentCells)
                {
                    var w = bank + d;
                    if (!w.InBounds(map) || w.GetTerrain(map)?.IsWater != true) continue;
                    water = w;
                    break;
                }
                if (!water.IsValid) continue;
                var from = Flat(bank.ToVector3Shifted() + Jitter(0.3f));
                var to = Flat(water.ToVector3Shifted() + Jitter(0.25f));
                var hop = to - from;
                if (hop.sqrMagnitude < 0.04f) continue;
                hop += hop.normalized * 0.2f;
                float sit = Rand.Range(1f, 3f) + n * 0.8f;
                if (Raw(map, QWLandMath.Frog, from, 0f, sit + 1f, Rand.Range(0.55f, 0.68f), Color.white, hop / flight, QWLandMath.FacingDegrees(hop.x, hop.z), 0f, 0f, sit)) n++;
            }
            return n;
        }

        /// <summary>Wet ground: water, marsh, mud or bog (by the game's own water flag, else by name).</summary>
        internal static bool Wet(TerrainDef t) =>
            t != null && (t.IsWater || t.defName.IndexOf("Marsh", StringComparison.Ordinal) >= 0 || t.defName.IndexOf("Mud", StringComparison.Ordinal) >= 0
                          || t.defName.IndexOf("Bog", StringComparison.Ordinal) >= 0);

        /// <summary>Bubbles coming up out of the wet ground round a cell (none on dry ground), and the sound of them. False when nothing was shown.</summary>
        internal static bool MarshBubbles(Map map, IntVec3 at, int count = 4, float radius = 1.5f)
        {
            if (!On || map == null || !at.InBounds(map)) return false;
            var centre = Flat(at.ToVector3Shifted());
            bool shown = false;
            for (int i = 0, n = 0; i < count * 3 && n < count; i++)
            {
                var spot = centre + Jitter(radius);
                var c = spot.ToIntVec3();
                if (!c.InBounds(map) || !Wet(c.GetTerrain(map))) continue;
                n++;
                shown |= Made(map, QWLandMath.MarshBubbles, spot);
            }
            if (shown) Play(map, QWLandMath.MarshBubble, at);
            return shown;
        }

        /// <summary>Mud splashing where something stuck in it struggles or people wade in to it, and the sound of the wading. False when nothing was shown.</summary>
        internal static bool Wading(Map map, IntVec3 at)
        {
            if (!On || map == null || !at.InBounds(map)) return false;
            var centre = Flat(at.ToVector3Shifted());
            bool shown = Made(map, QWLandMath.MudSplash, centre + Jitter(0.4f)) | Made(map, QWLandMath.MarshBubbles, centre + Jitter(0.6f));
            if (shown) Play(map, QWLandMath.PuddleStep, at);
            return shown;
        }

        /// <summary>Water welling up at a cell of a new spring: its splash, a ring and bubbles, and over a warm one, steam. False when nothing was shown.</summary>
        internal static bool Welling(Map map, IntVec3 c, bool warm)
        {
            if (!On || map == null || !c.InBounds(map)) return false;
            var at = Flat(c.ToVector3Shifted());
            bool shown = Made(map, QWLandMath.PondSplash, at + Jitter(0.3f)) | QuietWondersFx.Show(map, QWLandMath.Ripple, at) | Made(map, QWLandMath.MarshBubbles, at + Jitter(0.4f));
            if (warm) shown |= Steam(map, at, 0.8f, 2);
            return shown;
        }

        /// <summary>Steam rising at a point (a vent opening, a warm spring): puffs going up and a haze over it. False when nothing was shown.</summary>
        internal static bool Steam(Map map, Vector3 at, float size, int puffs = 5)
        {
            if (!On || map == null) return false;
            at = Flat(at);
            bool shown = false;
            for (int i = 0; i < puffs; i++) shown |= Made(map, QWLandMath.VentSteam, at + Jitter(0.4f), null, size);
            for (int i = 0, n = Math.Max(1, puffs / 2); i < n; i++) shown |= Made(map, QWLandMath.SpringHaze, at + Jitter(0.6f), null, size);
            return shown;
        }

        /// <summary>
        /// A wave washing up from the sea onto a shore cell, its foam along the shore as Quiet Wonders' surf makes it
        /// (QWPlaces.SpawnFoam), <paramref name="reach"/> cells onto the land, and its splash there. False when nothing was
        /// shown (no sea beside it either).
        /// </summary>
        internal static bool Surf(Map map, IntVec3 shore, float reach)
        {
            if (!On || map == null || !shore.InBounds(map)) return false;
            var land = Vector3.zero;
            foreach (var d in GenAdj.AdjacentCells)
            {
                var c = shore + d;
                if (c.InBounds(map) && c.GetTerrain(map)?.IsWater == true) land -= d.ToVector3();
            }
            if (land.sqrMagnitude < 0.01f) return false;
            land = Flat(land).normalized;
            var along = new Vector3(land.z, 0f, -land.x);
            float turn = QWLandMath.ShoreDegrees(land.x, land.z);
            var edge = Flat(shore.ToVector3Shifted()) - land * 0.9f;
            bool shown = false;
            for (int i = 0; i < 2; i++)
            {
                var at = edge - land * Rand.Range(0.25f, 0.5f) + along * Rand.Range(-0.45f, 0.45f);
                shown |= Raw(map, QWLandMath.Surf, at, 0f, Rand.Range(3f, 4.8f), Rand.Range(0.9f, 1.9f), new Color(1f, 1f, 1f, 0.55f * Rand.Range(0.65f, 1f)),
                    land * reach * Rand.Range(0.7f, 1.2f), turn + Rand.Range(-8f, 8f));
            }
            if (shown) Made(map, QWLandMath.PondSplash, Flat(shore.ToVector3Shifted()) + Jitter(0.3f), null, 1.3f);
            return shown;
        }

        /// <summary>Something coming up out of the water onto the bank at a cell: a splash and a ring on the water beside it. False when nothing was shown.</summary>
        internal static bool OutOfWater(Map map, IntVec3 bank)
        {
            if (!On || map == null || !bank.InBounds(map)) return false;
            foreach (var d in GenAdj.AdjacentCells.InRandomOrder())
            {
                var w = bank + d;
                if (!w.InBounds(map) || w.GetTerrain(map)?.IsWater != true) continue;
                var at = Flat(w.ToVector3Shifted());
                return Made(map, QWLandMath.PondSplash, at + Jitter(0.2f), null, 1.2f) | QuietWondersFx.Show(map, QWLandMath.Ripple, at);
            }
            return false;
        }

        /// <summary>Water dripping from the roof of a new cave at a cell, and the sound of the drop. False when nothing was shown.</summary>
        internal static bool CaveDrip(Map map, IntVec3 c)
        {
            if (!On || map == null || !c.InBounds(map)) return false;
            if (!QuietWondersFx.Show(map, QWLandMath.Drip, Flat(c.ToVector3Shifted() + Jitter(0.3f)))) return false;
            Play(map, QWLandMath.CaveDrip, c);
            return true;
        }

        // ================= Air =================

        /// <summary>A few banks of mist drifting round a point. How many.</summary>
        internal static int Mist(Map map, IntVec3 at, int count, float radius = 4f) =>
            !On || map == null || !at.InBounds(map) ? 0 : QuietWondersFx.Scatter(map, QWLandMath.Mist, Flat(at.ToVector3Shifted()), count, radius);

        /// <summary>The weather now is a fog (the game's, Odyssey's, Seasonal Weather's, ReGrowth's: by its name, as the lost-in-the-fog event reads it).</summary>
        internal static bool Foggy(Map map) => map?.weatherManager?.curWeather?.defName?.IndexOf("Fog", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Seeds drifting up off the ground round a cell where the land grows back. How many.</summary>
        internal static int Seeds(Map map, IntVec3 at, int count, float radius) =>
            !On || map == null || !at.InBounds(map) ? 0 : QuietWondersFx.Scatter(map, QWLandMath.Seed, Flat(at.ToVector3Shifted()), count, radius);

        /// <summary>Embers thrown up over a waking mountain round <paramref name="at"/> (or at the edge it lies beyond). How many.</summary>
        internal static int Embers(Map map, IntVec3 at, int count)
        {
            if (!On || map == null || !at.InBounds(map)) return 0;
            int n = 0;
            for (int i = 0; i < count; i++)
                if (Made(map, QWLandMath.MountainEmber, Flat(at.ToVector3Shifted()) + Jitter(2.5f))) n++;
            return n;
        }

        /// <summary>Ash coming down over the land in view: grey flakes falling on open ground (only on the map being looked at). How many.</summary>
        internal static int AshFall(Map map, int count)
        {
            if (!On || map == null || Find.CurrentMap != map) return 0;
            CellRect view;
            try
            {
                view = Find.CameraDriver.CurrentViewRect.ClipInsideMap(map);
            }
            catch
            {
                return 0;
            }
            if (view.Area <= 0) return 0;
            int n = 0;
            for (int i = 0; i < count * 3 && n < count; i++)
            {
                var c = view.RandomCell;
                if (!c.InBounds(map) || c.Roofed(map) || c.Fogged(map)) continue;
                bool near = Rand.Chance(0.4f);
                if (Made(map, near ? QWLandMath.AshFlakeNear : QWLandMath.AshFlakeFar, Flat(c.ToVector3Shifted() + Jitter(0.5f)))) n++;
            }
            return n;
        }

        // ================= Birds =================

        /// <summary>
        /// A flock of Quiet Wonders' birds (one kind a flock) setting off one after another from <paramref name="from"/>, after
        /// <paramref name="wait"/> seconds, and flying toward <paramref name="to"/> at its own pace (QWWild.Flush): rising as it
        /// goes with <paramref name="land"/> 0, or coming down to that height at the end. How many.
        /// </summary>
        internal static int Flock(Map map, Vector3 from, Vector3 to, int count, float height, float land = 0f, float wait = 0f)
        {
            if (!On || map == null) return 0;
            string name = Rand.Bool ? QWLandMath.BirdBrown : QWLandMath.BirdGrey;
            var def = QuietWondersFx.Fleck(name);
            if (def == null) return 0;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                float rest = wait + i * 0.12f + Rand.Range(0f, 0.1f);
                var start = Flat(from + new Vector3(Rand.Range(-0.3f, 0.3f), 0f, Rand.Range(-0.2f, 0.3f)));
                var fly = Flat(to + Jitter(0.8f)) - start;
                float life = QWLandMath.FlightLife(fly.magnitude, Rand.Range(3.4f, 4.2f), rest, def.fadeInTime, def.fadeOutTime);
                if (Raw(map, name, start, height + Rand.Range(-0.1f, 0.2f), life, Rand.Range(0.62f, 0.72f), Color.white, fly, 0f, 0f, land, rest)) n++;
            }
            return n;
        }

        /// <summary>The way to the map's nearest edge from a cell, as a flat unit step.</summary>
        internal static Vector3 ToEdge(Map map, IntVec3 c)
        {
            QWLandMath.NearestEdge(c.x, c.z, map.Size.x, map.Size.z, out int dx, out int dz);
            return new Vector3(dx, 0f, dz);
        }

        /// <summary>The land's birds leaving for the winter (Nature/WildMigrations.cs): a flock rising from among them and flying off toward the nearest edge.</summary>
        internal static int BirdsLeave(Map map, IntVec3 middle, int birds)
        {
            if (!On || map == null || !middle.InBounds(map)) return 0;
            var dir = ToEdge(map, middle);
            var from = middle.ToVector3Shifted();
            return Flock(map, from, from + dir * Rand.Range(16f, 22f) + Jitter(3f), QWLandMath.FlockSize(birds), 0.5f);
        }

        /// <summary>A flock of the land's birds back for the spring (Nature/WildMigrations.cs): flying in from the edge and coming down where they arrived.</summary>
        internal static int BirdsArrive(Map map, IntVec3 edge, IntVec3 middle, int birds)
        {
            if (!On || map == null || !edge.InBounds(map) || !middle.InBounds(map)) return 0;
            var inward = (middle - edge).ToVector3();
            var to = middle.ToVector3Shifted() + (inward.sqrMagnitude > 0.01f ? Flat(inward).normalized * 3f : Vector3.zero);
            return Flock(map, edge.ToVector3Shifted(), to, QWLandMath.FlockSize(birds), 2.6f, 0.3f);
        }

        /// <summary>
        /// A herd crossing the land in spring or fall (Beasts/GreatHerds.cs): now and then a flock flies over it high up, the
        /// way the herd is going (in fall leaving for the winter, in spring coming back), on the map in view.
        /// </summary>
        internal static void HerdBirds(Map map, List<Pawn> herd)
        {
            if (!On || map == null || Find.CurrentMap != map || herd == null || herd.Count == 0 || !Rand.Chance(QWLandMath.HerdBirdsChance)) return;
            var season = GenLocalDate.Season(map);
            int index = season == Season.Spring ? 0 : season == Season.Fall ? 2 : 1;
            if (!QWLandMath.HerdBirdsSeason(index)) return;
            var way = Vector3.zero;
            int x = 0, z = 0;
            foreach (var p in herd)
            {
                x += p.Position.x;
                z += p.Position.z;
                if (p.pather != null && p.pather.Moving && p.pather.Destination.IsValid) way += Flat((p.pather.Destination.Cell - p.Position).ToVector3());
            }
            if (way.sqrMagnitude < 0.01f) return;
            way = way.normalized;
            var middle = new IntVec3(x / herd.Count, 0, z / herd.Count);
            var from = middle - (way * 8f).ToIntVec3();
            if (!from.InBounds(map)) from = middle;
            var start = from.ToVector3Shifted();
            Flock(map, start, start + way * Rand.Range(18f, 24f), Rand.RangeInclusive(4, 7), Rand.Range(2.6f, 3.2f));
        }

        /// <summary>The birds come back in spring (the land's event of it): two flocks flying in from an edge over the colony, coming down there.</summary>
        internal static int BirdsComeBack(Map map)
        {
            if (!On || map == null) return 0;
            var mid = CampSite.ColonyCenter(map);
            if (!mid.IsValid || !mid.InBounds(map)) mid = map.Center;
            int n = 0;
            for (int i = 0; i < 2; i++)
            {
                if (!CellFinder.TryFindRandomEdgeCellWith(c => !c.Fogged(map), map, CellFinder.EdgeRoadChance_Ignore, out var edge)) break;
                var inward = Flat((mid - edge).ToVector3());
                float reach = Mathf.Min(inward.magnitude, 26f);
                var to = edge.ToVector3Shifted() + (inward.sqrMagnitude > 0.01f ? inward.normalized * reach : Vector3.zero);
                n += Flock(map, edge.ToVector3Shifted(), to, Rand.RangeInclusive(5, 7), 2.8f, 0.4f, i * 2.5f);
            }
            return n;
        }

        // ================= The wild on the move, plants that sicken, the colony's work out on the land =================

        /// <summary>
        /// Dust kicked up where an animal sets off running or comes onto the land, a puff of snow where it lies deep (the review of
        /// 2 December 2026: animals running from a fire, grazers coming down in deep snow, hunters on a herd's trail, the small
        /// game of a mild winter's spring, newcomers from other lands). False when nothing was shown.
        /// </summary>
        internal static bool Running(Map map, Pawn p)
        {
            if (!On || map == null || p == null || !p.Spawned || p.Map != map) return false;
            bool snow = map.snowGrid != null && map.snowGrid.GetDepth(p.Position) >= QWLandMath.SnowPuffFrom;
            return QuietWondersFx.Show(map, snow ? QWLandMath.SnowPuff : QWLandMath.RunDust, Flat(p.DrawPos) + Jitter(0.15f));
        }

        /// <summary>
        /// A wild plant falling sick or withering (QWLandMath.WitherTone): a tree drops a few leaves in the colour of it, grass or a
        /// bush gives off a few motes (a rust's orange spores, a rot's grey mould, a dry land's straw). How many; nothing without
        /// it, where the plant's own look (blighted or bare) shows it as before.
        /// </summary>
        internal static int Withering(Map map, Plant p, int how)
        {
            if (!On || map == null || p == null || !p.Spawned || p.Map != map) return 0;
            QWLandMath.WitherTone(how, out float r, out float g, out float b);
            var at = Flat(p.Position.ToVector3Shifted());
            var tint = new Color(r, g, b, 1f);
            return p.def.plant?.IsTree == true
                ? QuietWondersFx.Scatter(map, QWLandMath.Leaf, at, QWLandMath.LeavesFalling, 0.5f, tint)
                : QuietWondersFx.Scatter(map, QWLandMath.Dust, at, QWLandMath.SporeMotes, 0.4f, tint);
        }

        /// <summary>A torch put to the sick plants (the council's burn): embers rising and a thread of smoke at the plant. False when nothing was shown.</summary>
        internal static bool Torch(Map map, IntVec3 at)
        {
            if (!On || map == null || !at.InBounds(map)) return false;
            var v = Flat(at.ToVector3Shifted());
            return QuietWondersFx.Show(map, QWLandMath.Ember, v + Jitter(0.2f)) | QuietWondersFx.Show(map, QWLandMath.SmokeThread, v + Jitter(0.15f));
        }

        /// <summary>Water poured at the foot of a tree being tended: a drop falling and its splash on the soil. False when nothing was shown.</summary>
        internal static bool Watering(Map map, IntVec3 at)
        {
            if (!On || map == null || !at.InBounds(map)) return false;
            var v = Flat(at.ToVector3Shifted());
            return QuietWondersFx.Show(map, QWLandMath.Drip, v + Jitter(0.3f)) | Made(map, QWLandMath.MudSplash, v + Jitter(0.3f));
        }

        // ================= A pond drawn back =================

        /// <summary>
        /// The fish crowded into what is left of a pond the dry weather drew back (the land's event of it): a few leaping in
        /// the water by the mud it left, and the sound of them. How many.
        /// </summary>
        internal static int StrandedFish(Map map)
        {
            if (!On || map == null) return 0;
            var b = LandBook.Of(map);
            if (b == null) return 0;
            var water = new List<IntVec3>();
            foreach (var w in b.Water.Where(w => w != null && w.dried).Take(40))
            {
                var c = map.cellIndices.IndexToCell(w.cell);
                foreach (var d in GenAdj.AdjacentCells)
                {
                    var x = c + d;
                    if (x.InBounds(map) && !x.Fogged(map) && x.GetTerrain(map)?.IsWater == true && !water.Contains(x)) water.Add(x);
                }
                if (water.Count >= 12) break;
            }
            int n = 0;
            foreach (var c in water.InRandomOrder().Take(QWLandMath.StrandedFish))
                if (FishLeap(map, c)) n++;
            return n;
        }
    }

    /// <summary>
    /// What one of the land's events told from data shows on the map as it is told, with Quiet Wonders (Nature/QWLand.cs):
    /// <c>birdsBack</c>, the birds coming back in spring flying in over the colony; <c>strandedFish</c>, the fish crowded into
    /// a pond the dry weather drew back leaping in what is left of it. Nothing without Quiet Wonders, as before.
    /// </summary>
    public class DilemmaEffect_LandSight : DilemmaEffect
    {
        public string sight;

        public override bool ChanceEach => false;

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null || !QuietWondersFx.On) return;
            switch (sight)
            {
                case "birdsBack":
                    QWLand.BirdsComeBack(map);
                    break;
                case "strandedFish":
                    QWLand.StrandedFish(map);
                    break;
            }
        }
    }
}
