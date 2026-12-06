using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A god's place shows how it is kept (the player, 6 December 2026; GodPlacesMath.CareOf): a long-kept place has a pair
    /// of the things its believers set by it, by its god's domain, drawn small at its foot (flowers for the fields, the wild,
    /// the sick and the waters; a lit brazier for the hearth, the forge, war, the hunt, the storm and the machines; candles for
    /// the dead and the night; a darklight brazier for the void), each the game's or a mod's own picture (Vanilla Plants
    /// Expanded - Flowers' asters and amaryllis, RimBees' wax candles, Royalty's braziers) where loaded, else the base game's
    /// roses, daylilies and torch lamps; and at night a faint glow in its god's colour, brighter where it is holy. A cold or
    /// defiled place shows nothing. Drawn only, nothing placed or saved; refreshed each hour (GodPlacesKeep.Hourly).
    /// </summary>
    public static class GodPlaceLooks
    {
        private static readonly string[] Flowers = { "VPEF_Plant_Aster", "VPEF_Plant_Amaryllis", "Plant_Rose", "Plant_Daylily" };
        private static readonly string[] Braziers = { "Brazier", "TorchLamp" };
        private static readonly string[] Candles = { "RB_WaxCandle", "TorchLamp" };
        private static readonly string[] Dark = { "DarklightBrazier", "RB_WaxCandle", "TorchLamp" };

        private struct Shown
        {
            public Thing thing;
            public ThingDef piece;
            public Color colour;
            public float glow;
        }

        private static readonly Dictionary<int, List<Shown>> byMap = new Dictionary<int, List<Shown>>();
        private static readonly Dictionary<ThingDef, Material> mats = new Dictionary<ThingDef, Material>();
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        private static Material glowMat;
        private static Game game;

        private static string[] PiecesFor(God g)
        {
            var d = g == null ? GodDomain.None : g.domain == GodDomain.None || g.domain == GodDomain.Way ? g.second : g.domain;
            switch (d)
            {
                case GodDomain.Harvest:
                case GodDomain.Wild:
                case GodDomain.Healing:
                case GodDomain.Waters: return Flowers;
                case GodDomain.Dead:
                case GodDomain.Night: return Candles;
                case GodDomain.Void: return Dark;
                default: return Braziers;
            }
        }

        /// <summary>The first of a god's pieces the game has loaded (a mod's where it is in the player's list).</summary>
        public static ThingDef PieceOf(God g)
        {
            foreach (var name in PiecesFor(g))
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def?.uiIcon != null && def.uiIcon != BaseContent.BadTex) return def;
            }
            return null;
        }

        /// <summary>What stands by a long-kept place of this god, in words ("flowers", "candles", "a lit brazier").</summary>
        public static string PieceWords(God g)
        {
            var p = PiecesFor(g);
            string key = p == Flowers ? "CC_GP_Pieces_Flowers" : p == Candles ? "CC_GP_Pieces_Candles" : p == Dark ? "CC_GP_Pieces_Dark" : "CC_GP_Pieces_Brazier";
            return key.Translate().Resolve();
        }

        /// <summary>The hour: which places at a home show their care, with what, and how bright their glow.</summary>
        public static void Refresh(WorshipBook b, Map map)
        {
            if (Current.Game != game)
            {
                byMap.Clear();
                game = Current.Game;
            }
            var list = new List<Shown>();
            foreach (var s in b.shrines)
            {
                if (s == null || s.pending || !s.Live || s.thing.Map != map) continue;
                var g = Gods.ById(s.god);
                if (g == null) continue;
                var care = GodPlaces.CareOf(s);
                float glow = GodPlacesMath.NightGlow(care, s.holy >= 0);
                var piece = GodPlacesMath.ShowsCare(care) ? PieceOf(g) : null;
                if (piece == null && glow <= 0f) continue;
                list.Add(new Shown { thing = s.thing, piece = piece, colour = g.colour, glow = glow });
            }
            byMap[map.uniqueID] = list;
        }

        private static Material MatOf(ThingDef def)
        {
            if (mats.TryGetValue(def, out var m)) return m;
            // The thing's own icon, already loaded with its def (never looked up by a path), drawn as a cut-out.
            m = def.uiIcon == null ? null : new Material(ShaderDatabase.Cutout) { mainTexture = def.uiIcon };
            mats[def] = m;
            return m;
        }

        internal static void Draw(Map map)
        {
            if (map == null || !byMap.TryGetValue(map.uniqueID, out var list) || list.Count == 0) return;
            try
            {
                var view = Find.CameraDriver.CurrentViewRect.ExpandedBy(2);
                int hour = GenLocalDate.HourOfDay(map);
                bool night = hour >= 19 || hour < 5;
                if (glowMat == null) glowMat = MaterialPool.MatFrom("ColonyCouncil/Gods/Aura/Glow", ShaderDatabase.MoteGlow);
                float top = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.02f;
                float ground = AltitudeLayer.MoteLow.AltitudeFor();
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list[i];
                    var t = s.thing;
                    if (t == null || !t.Spawned || t.Map != map || !view.Contains(t.Position)) continue;
                    var c = t.TrueCenter();
                    if (s.piece != null)
                    {
                        var mat = MatOf(s.piece);
                        if (mat != null)
                        {
                            float half = t.def.size.x * 0.5f;
                            float size = 0.55f;
                            float z = c.z - t.def.size.z * 0.5f + 0.2f;
                            Piece(mat, new Vector3(c.x - half + 0.1f, top, z), size);
                            Piece(mat, new Vector3(c.x + half - 0.1f, top, z), size);
                        }
                    }
                    if (night && s.glow > 0f && glowMat != null)
                    {
                        Block.SetColor(ShaderPropertyIDs.Color, new Color(s.colour.r, s.colour.g, s.colour.b, s.glow));
                        float w = 2.2f + t.def.size.x * 0.6f;
                        var m = Matrix4x4.TRS(new Vector3(c.x, ground, c.z), Quaternion.identity, new Vector3(w, 1f, w));
                        Graphics.DrawMesh(MeshPool.plane10, m, glowMat, 0, null, 0, Block);
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("worship: a place's care shown", e);
            }
        }

        private static void Piece(Material mat, Vector3 at, float size)
        {
            var m = Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size, 1f, size));
            Graphics.DrawMesh(MeshPool.plane10, m, mat, 0);
        }
    }

    /// <summary>Draws the care of the gods' places on the map being looked at (GodPlaceLooks; nothing is saved).</summary>
    public class GodPlaceLooksDrawer : MapComponent
    {
        public GodPlaceLooksDrawer(Map map) : base(map)
        {
        }

        public override void MapComponentDraw()
        {
            if (Find.CurrentMap == map && Worship.On) GodPlaceLooks.Draw(map);
        }
    }
}
