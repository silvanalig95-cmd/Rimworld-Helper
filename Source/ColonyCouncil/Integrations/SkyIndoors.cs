using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Dynamic Atmosphere (astryl.DynamicAtmosphere) draws its cloud shadows, its haze (with a condition's tint, the yellow of
    /// a heat wave) and its event tints as one plane over the whole map, so roofed rooms with their own light darkened and
    /// coloured with the sky outside; its rain and ripples it already keeps out from under roofs. The player, 28 November
    /// 2026: "indoor areas should not be impacted by clouds, haze etc". While the setting is on, those sky layers are drawn
    /// over the cells open to the sky only (not roofed, not fogged, as its own roof mask reads them): the same material, at
    /// the same height and with the same texture coordinates as its plane, on a mesh of the open cells' runs, built again at
    /// most twice a second when a roof or the fog changes. Everything else it draws is its own. Found by name; without the
    /// mod, or with a version whose drawing differs, nothing happens and its own drawing stands. The edge is soft (the
    /// player, the same day: "could the transition from outside roofs to the weather be more smooth?", then "smoothed out
    /// quite a bit further, over a longer length"): the layers fade in from half a cell under each roof's edge to a few cells
    /// out (the setting skyIndoorsEdge: 1.5, 4 or 7 cells in all; 4 by default), eased, drawn with copies of the mod's own
    /// materials at a share of their strength in 24 steps (<see cref="SkyIndoorsMath.Pieces"/>).
    /// </summary>
    public static class SkyIndoors
    {
        public const string PackageId = "astryl.dynamicatmosphere";
        public const string ComponentType = "DynamicAtmosphere.MapComponent_Atmosphere", DrawMethod = "DrawQuad", LayerField = "RenderLayer";

        public static bool On => ColonyCouncilMod.Settings?.skyIndoorsClear ?? true;

        /// <summary>How long the fade at a roof's edge is (the setting).</summary>
        public static SkyEdge Edge => ColonyCouncilMod.Settings?.skyIndoorsEdge ?? SkyEdge.Long;

        /// <summary>The share of its own strength its cloud shadows are drawn at (the setting skyClouds).</summary>
        public static float CloudShare => SkyIndoorsMath.CloudShare(ColonyCouncilMod.Settings?.skyClouds ?? SkyClouds.ALittleLighter);

        /// <summary>
        /// Its cloud shadows drawn lighter, at the setting's share of the strength it set for this frame (it sets it anew each
        /// frame before drawing, so the share is never taken twice).
        /// </summary>
        public static void Lighten(Material mat)
        {
            if (mat == null || mat.name != SkyIndoorsMath.ShadowMaterial) return;
            float share = CloudShare;
            if (share >= 0.999f || !mat.HasProperty(StrengthId)) return;
            mat.SetFloat(StrengthId, mat.GetFloat(StrengthId) * share);
        }

        private static MethodInfo target;
        private static bool looked;
        private static int layer = -1;

        /// <summary>Its static DrawQuad(Material, Vector3, float), or null.</summary>
        public static MethodInfo Target()
        {
            if (looked) return target;
            looked = true;
            try
            {
                var type = GenTypes.GetTypeInAnyAssembly(ComponentType);
                target = type == null ? null : AccessTools.Method(type, DrawMethod, new[] { typeof(Material), typeof(Vector3), typeof(float) });
                if (target != null && !target.IsStatic) target = null;
                var f = type == null ? null : AccessTools.Field(type, LayerField);
                if (f != null && f.IsStatic && f.FieldType == typeof(int)) layer = (int)f.GetValue(null);
            }
            catch (Exception e)
            {
                target = null;
                CouncilLog.ErrorOnce("Dynamic Atmosphere's sky over roofed rooms: finding its drawing", e);
            }
            return target;
        }

        /// <summary>A map's mesh of its open-sky cells, and when it was built.</summary>
        private sealed class Sky
        {
            public Map map;
            /// <summary>A mesh for each step of strength (index 1 to Levels; Levels is full strength), null where a step has no piece.</summary>
            public readonly Mesh[] meshes = new Mesh[SkyIndoorsMath.Levels + 1];
            public bool dirty = true, hooked, built;
            /// <summary>The fade's length it was built with.</summary>
            public SkyEdge edge;
            public float builtAt = -1000f;
            public Vector3 center;

            public void Destroy()
            {
                for (int i = 0; i < meshes.Length; i++)
                    if (meshes[i] != null)
                    {
                        UnityEngine.Object.Destroy(meshes[i]);
                        meshes[i] = null;
                    }
            }
        }

        /// <summary>For each of the mod's sky materials, a copy for each step below full, its strength scaled each frame.</summary>
        private static readonly Dictionary<Material, Material[]> steps = new Dictionary<Material, Material[]>();
        private static readonly int StrengthId = Shader.PropertyToID("_Strength"), DensityId = Shader.PropertyToID("_Density");

        private static readonly Dictionary<int, Sky> skies = new Dictionary<int, Sky>();
        private static bool failed;

        /// <summary>A roof or the fog changed on the map: its mesh is built again soon.</summary>
        public static void MarkDirty(Map map)
        {
            if (map != null && skies.TryGetValue(map.uniqueID, out var s)) s.dirty = true;
        }

        /// <summary>Drops the meshes (a game left, a map gone).</summary>
        public static void Clear()
        {
            foreach (var s in skies.Values) s.Destroy();
            skies.Clear();
        }

        /// <summary>
        /// Draws a sky layer over the open cells instead of the whole map. True when it did (Dynamic Atmosphere's own plane is
        /// then skipped); false leaves its drawing as it is.
        /// </summary>
        public static bool Draw(Material mat, Vector3 center, float altitude)
        {
            if (failed || mat == null || !SkyIndoorsMath.SkyMaterial(mat.name)) return false;
            var map = Find.CurrentMap;
            if (map == null) return false;
            try
            {
                var sky = SkyFor(map, center);
                var at = new Vector3(0f, altitude, 0f);
                int lay = layer >= 0 ? layer : 0;
                // Full strength as the mod sets it; each step of the soft edge with a copy of its material at that share of its
                // strength (its shadows' strength, its haze's density, its events' strength). Nothing open: nothing drawn.
                var full = sky.meshes[SkyIndoorsMath.Levels];
                if (full != null) Graphics.DrawMesh(full, at, Quaternion.identity, mat, lay);
                Material[] copies = null;
                for (int level = 1; level < SkyIndoorsMath.Levels; level++)
                {
                    var mesh = sky.meshes[level];
                    if (mesh == null) continue;
                    copies ??= StepsOf(mat);
                    var m = copies[level];
                    m.CopyPropertiesFromMaterial(mat);
                    float share = SkyIndoorsMath.Share(level);
                    if (mat.HasProperty(StrengthId)) m.SetFloat(StrengthId, mat.GetFloat(StrengthId) * share);
                    if (mat.HasProperty(DensityId)) m.SetFloat(DensityId, mat.GetFloat(DensityId) * share);
                    Graphics.DrawMesh(mesh, at, Quaternion.identity, m, lay);
                }
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                CouncilLog.ErrorOnce("Dynamic Atmosphere's sky over roofed rooms: drawing (its own drawing is left as it is from now)", e);
                return false;
            }
        }

        /// <summary>The material's copies for the steps below full (made once for each of the mod's materials).</summary>
        private static Material[] StepsOf(Material mat)
        {
            if (steps.TryGetValue(mat, out var copies)) return copies;
            copies = new Material[SkyIndoorsMath.Levels];
            for (int i = 1; i < copies.Length; i++) copies[i] = new Material(mat) { name = mat.name + "_RimfolkEdge" + i };
            steps[mat] = copies;
            return copies;
        }

        private static Sky SkyFor(Map map, Vector3 center)
        {
            if (!skies.TryGetValue(map.uniqueID, out var s) || s.map != map)
            {
                // A map gone since, or another game's of the same number: its meshes with it.
                s?.Destroy();
                if (skies.Count > 8) Clear();
                skies[map.uniqueID] = s = new Sky { map = map };
            }
            if (!s.hooked && map.events != null)
            {
                int id = map.uniqueID;
                map.events.CellFogChanged += (c, fogged) =>
                {
                    if (skies.TryGetValue(id, out var k)) k.dirty = true;
                };
                map.events.MapFogged += () =>
                {
                    if (skies.TryGetValue(id, out var k)) k.dirty = true;
                };
                s.hooked = true;
            }
            float now = Time.realtimeSinceStartup;
            if (!s.built || center != s.center || s.edge != Edge || (s.dirty && (now - s.builtAt >= SkyIndoorsMath.RebuildEvery || now < s.builtAt)))
            {
                Build(map, center, s);
                s.built = true;
                s.builtAt = now;
                s.dirty = false;
                s.center = center;
                s.edge = Edge;
            }
            return s;
        }

        private static void Build(Map map, Vector3 center, Sky s)
        {
            int w = map.Size.x, h = map.Size.z;
            var open = new bool[w * h];
            var roofs = map.roofGrid;
            var fog = map.fogGrid;
            var idx = map.cellIndices;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = idx.CellToIndex(x, z);
                    open[z * w + x] = !roofs.Roofed(i) && !fog.IsFogged(i);
                }
            var (fadeIn, fadeOut) = SkyIndoorsMath.Lengths(Edge);
            var pieces = SkyIndoorsMath.Pieces(open, w, h, fadeIn, fadeOut);
            var byLevel = new List<SkyIndoorsMath.Piece>[SkyIndoorsMath.Levels + 1];
            foreach (var p in pieces)
                (byLevel[p.level] ??= new List<SkyIndoorsMath.Piece>()).Add(p);
            for (int level = 1; level <= SkyIndoorsMath.Levels; level++)
            {
                var list = byLevel[level];
                if (list == null || list.Count == 0)
                {
                    if (s.meshes[level] != null)
                    {
                        UnityEngine.Object.Destroy(s.meshes[level]);
                        s.meshes[level] = null;
                    }
                    continue;
                }
                s.meshes[level] = Fill(s.meshes[level], list, center, level);
            }
        }

        /// <summary>A mesh of the pieces, its texture coordinates the whole-map plane's.</summary>
        private static Mesh Fill(Mesh mesh, List<SkyIndoorsMath.Piece> list, Vector3 center, int level)
        {
            int n = SkyIndoorsMath.Vertices(list.Count);
            var verts = new Vector3[n];
            var uvs = new Vector2[n];
            var tris = new int[list.Count * 6];
            for (int r = 0; r < list.Count; r++)
            {
                var p = list[r];
                int v = r * 4;
                verts[v] = new Vector3(p.x0, 0f, p.z0);
                verts[v + 1] = new Vector3(p.x0, 0f, p.z1);
                verts[v + 2] = new Vector3(p.x1, 0f, p.z1);
                verts[v + 3] = new Vector3(p.x1, 0f, p.z0);
                for (int k = 0; k < 4; k++)
                    uvs[v + k] = new Vector2(SkyIndoorsMath.PlaneUv(verts[v + k].x, center.x), SkyIndoorsMath.PlaneUv(verts[v + k].z, center.z));
                int t = r * 6;
                tris[t] = v;
                tris[t + 1] = v + 1;
                tris[t + 2] = v + 2;
                tris[t + 3] = v;
                tris[t + 4] = v + 2;
                tris[t + 5] = v + 3;
            }
            if (mesh == null) mesh = new Mesh { name = "Rimfolk_OpenSky" + level };
            else mesh.Clear();
            mesh.indexFormat = n > SkyIndoorsMath.MaxVertices16 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Dynamic Atmosphere's sky layers (cloud shadows, haze, event tints) drawn over the open sky only (<see cref="SkyIndoors"/>).</summary>
    [HarmonyPatch]
    public static class Patch_SkyIndoors
    {
        public static bool Prepare() => SkyIndoors.Target() != null;

        public static MethodBase TargetMethod() => SkyIndoors.Target();

        public static string StandsDownWhy() =>
            GenTypes.GetTypeInAnyAssembly(SkyIndoors.ComponentType) == null ? "Dynamic Atmosphere isn't loaded" : "Dynamic Atmosphere's map drawing isn't the one Rimfolk knows";

        public static bool Prefix(Material mat, Vector3 center, float altitude)
        {
            if (!RimfolkPatches.On) return true;
            try
            {
                SkyIndoors.Lighten(mat);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Dynamic Atmosphere's cloud shadows drawn lighter", e);
            }
            if (!SkyIndoors.On) return true;
            return !SkyIndoors.Draw(mat, center, altitude);
        }
    }

    /// <summary>A roof built or taken down: the open sky's mesh is built again (<see cref="SkyIndoors"/>).</summary>
    [HarmonyPatch(typeof(RoofGrid), nameof(RoofGrid.SetRoof))]
    public static class Patch_SkyIndoorsRoof
    {
        private static readonly AccessTools.FieldRef<RoofGrid, Map> MapOf = AccessTools.FieldRefAccess<RoofGrid, Map>("map");

        public static bool Prepare() => SkyIndoors.Target() != null;

        public static string StandsDownWhy() => GenTypes.GetTypeInAnyAssembly(SkyIndoors.ComponentType) == null ? "Dynamic Atmosphere isn't loaded" : "";

        public static void Postfix(RoofGrid __instance)
        {
            try
            {
                SkyIndoors.MarkDirty(MapOf(__instance));
            }
            catch
            {
                // a roof changed on a map Rimfolk can't read: its mesh is built again when the map is drawn anew
            }
        }
    }
}
