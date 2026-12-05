using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How long the sky's fade at a roof's edge is (the setting skyIndoorsEdge).</summary>
    public enum SkyEdge
    {
        Short,
        Long,
        VeryLong
    }

    /// <summary>How dark Dynamic Atmosphere's cloud shadows are drawn on the map (the setting skyClouds).</summary>
    public enum SkyClouds
    {
        AsItDraws,
        ALittleLighter,
        Lighter,
        MuchLighter
    }

    /// <summary>
    /// The pure part of keeping another mod's sky effects out of roofed rooms (Integrations/SkyIndoors.cs): the open-sky cells
    /// of a map as runs along each row, so a map of a few hundred rooms is drawn with a few hundred quads, and which of
    /// Dynamic Atmosphere's map materials are the sky's (cloud shadows, haze and the event tints) rather than rain and its
    /// ripples, which it already keeps out of roofed rooms itself.
    /// </summary>
    public static class SkyIndoorsMath
    {
        /// <summary>Dynamic Atmosphere's material for its cloud shadows on the map.</summary>
        public const string ShadowMaterial = "DA_MapCloudShadow";

        /// <summary>Its haze, which carries a condition's tint (the yellow of a heat wave).</summary>
        public const string HazeMaterial = "DA_MapHaze";

        /// <summary>Its event layers' materials begin so (DA_MapEvent0 to 3, DA_MapEventAdd0 to 3: flares, auroras, tints).</summary>
        public const string EventMaterialPrefix = "DA_MapEvent";

        /// <summary>A material of the open sky: drawn only over cells open to the sky.</summary>
        public static bool SkyMaterial(string name) =>
            !string.IsNullOrEmpty(name) && (name == ShadowMaterial || name == HazeMaterial || name.StartsWith(EventMaterialPrefix, System.StringComparison.Ordinal));

        /// <summary>One run of open cells in a row: x from <see cref="x0"/> to <see cref="x1"/> inclusive, at row <see cref="z"/>.</summary>
        public struct Run
        {
            public int x0, x1, z;

            public Run(int x0, int x1, int z)
            {
                this.x0 = x0;
                this.x1 = x1;
                this.z = z;
            }
        }

        /// <summary>
        /// The runs of open cells (open[z * width + x] true where the sky is seen: not roofed, not fogged), row by row, left
        /// to right. Empty where nothing is open; one run per row on a map with no roofs.
        /// </summary>
        public static List<Run> Runs(bool[] open, int width, int height)
        {
            var runs = new List<Run>();
            if (open == null || width <= 0 || height <= 0 || open.Length < width * height) return runs;
            for (int z = 0; z < height; z++)
            {
                int row = z * width, start = -1;
                for (int x = 0; x < width; x++)
                {
                    bool o = open[row + x];
                    if (o && start < 0) start = x;
                    else if (!o && start >= 0)
                    {
                        runs.Add(new Run(start, x - 1, z));
                        start = -1;
                    }
                }
                if (start >= 0) runs.Add(new Run(start, width - 1, z));
            }
            return runs;
        }

        /// <summary>
        /// The texture coordinate the game's whole-map plane gives a point (a plane 2000 cells wide around the draw's centre,
        /// its coordinates 0 to 200 across it), so a shader that reads them sees the same values on Rimfolk's open-sky mesh.
        /// </summary>
        public static float PlaneUv(float world, float center) => (world - center) / 10f + 100f;

        /// <summary>Vertices a mesh of these runs needs (four a run); above 65,000 it needs 32-bit indices.</summary>
        public static int Vertices(int runs) => runs * 4;

        public const int MaxVertices16 = 65000;

        /// <summary>Real seconds between two rebuilds of a map's open-sky mesh, however often its roofs change (as Dynamic Atmosphere's own roof mask).</summary>
        public const float RebuildEvery = 0.5f;

        // ---------------- The soft edge ----------------
        // The player, 28 November 2026, of the line where the sky's layers stop at a roof: "could the transition from outside
        // roofs to the weather be more smooth? to make it look less noticeable", and after the first soft edge (a cell and a
        // half): "the transition from roofs should be smoothed out quite a bit further, over a longer length". The layers fade
        // in from half a cell under a roof's edge to a few cells out (the setting: 1.5, 4 or 7 cells in all), eased at both
        // ends, in quarter cells and 24 steps of strength.

        /// <summary>How far the fade reaches in under a roof, and out from it, in cells, for each length of the setting.</summary>
        /// <summary>
        /// The share of its own strength Dynamic Atmosphere's cloud shadows are drawn at (the player, 5 December 2026: "these
        /// dark clouds are super dark and always make it look like night ... maybe these clouds make them a little bit less
        /// dark"): all of it, 70%, 50% or 30%. Its rain clouds are 45% dark over 88% of the sky (60% over all of it in heavy
        /// rain), at its own setting's 70%, on top of the game's own grey sky in rain.
        /// </summary>
        public static float CloudShare(SkyClouds clouds) =>
            clouds == SkyClouds.ALittleLighter ? 0.7f : clouds == SkyClouds.Lighter ? 0.5f : clouds == SkyClouds.MuchLighter ? 0.3f : 1f;

        public static (float fadeIn, float fadeOut) Lengths(SkyEdge edge) =>
            edge == SkyEdge.Short ? (0.35f, 1.15f) : edge == SkyEdge.VeryLong ? (0.5f, 6.5f) : (0.5f, 3.5f);

        /// <summary>The steps of strength (the last, full strength, is the layer as the mod draws it), and the parts a cell is cut into along the fade.</summary>
        public const int Levels = 24, Sub = 4;

        /// <summary>Eased: slow from nothing and slow into full (smoothstep), so neither end of the fade shows a line.</summary>
        public static float Ease(float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }

        /// <summary>The layer's strength at a point this far from a roof's edge (out positive, in negative): 0 in under the roof past the fade, 1 out past it.</summary>
        public static float Fade(float signedDistance, float fadeIn, float fadeOut)
        {
            float span = fadeIn + fadeOut;
            if (span <= 0f) return signedDistance >= 0f ? 1f : 0f;
            return Ease((signedDistance + fadeIn) / span);
        }

        /// <summary>The step a strength falls in: 0 not drawn, <see cref="Levels"/> drawn as the mod does.</summary>
        public static int Level(float f)
        {
            if (f <= 0f) return 0;
            if (f >= 1f) return Levels;
            int l = (int)System.Math.Round(f * Levels);
            return l < 0 ? 0 : l > Levels ? Levels : l;
        }

        /// <summary>The step's share of the layer's strength.</summary>
        public static float Share(int level) => level <= 0 ? 0f : level >= Levels ? 1f : (float)level / Levels;

        /// <summary>
        /// For each cell, the nearest cell where <paramref name="feature"/> is true (its x and z; -1 where there is none), by
        /// one pass down the map and one up, each cell taking the nearest its neighbours found.
        /// </summary>
        public static void Nearest(bool[] feature, int w, int h, int[] nx, int[] nz)
        {
            var d = new float[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    if (feature[i])
                    {
                        nx[i] = x;
                        nz[i] = z;
                        d[i] = 0f;
                    }
                    else
                    {
                        nx[i] = nz[i] = -1;
                        d[i] = float.MaxValue;
                    }
                }
            void From(int x, int z, int ax, int az)
            {
                if (ax < 0 || az < 0 || ax >= w || az >= h) return;
                int a = az * w + ax;
                if (nx[a] < 0) return;
                int i = z * w + x;
                float dx = x - nx[a], dz = z - nz[a], dd = dx * dx + dz * dz;
                if (dd >= d[i]) return;
                d[i] = dd;
                nx[i] = nx[a];
                nz[i] = nz[a];
            }
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    From(x, z, x - 1, z);
                    From(x, z, x - 1, z - 1);
                    From(x, z, x, z - 1);
                    From(x, z, x + 1, z - 1);
                }
                for (int x = w - 1; x >= 0; x--) From(x, z, x + 1, z);
            }
            for (int z = h - 1; z >= 0; z--)
            {
                for (int x = w - 1; x >= 0; x--)
                {
                    From(x, z, x + 1, z);
                    From(x, z, x + 1, z + 1);
                    From(x, z, x, z + 1);
                    From(x, z, x - 1, z + 1);
                }
                for (int x = 0; x < w; x++) From(x, z, x - 1, z);
            }
        }

        /// <summary>How far a point is from a cell's square (0 inside it).</summary>
        private static float ToSquare(float px, float pz, int cx, int cz)
        {
            float dx = System.Math.Max(System.Math.Max(cx - px, 0f), px - (cx + 1));
            float dz = System.Math.Max(System.Math.Max(cz - pz, 0f), pz - (cz + 1));
            return (float)System.Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The cells nearest each cell of the other kind: the roofed nearest each cell, and the open nearest each cell.</summary>
        public sealed class Field
        {
            public int w, h;
            public bool[] open;
            public int[] rx, rz, ox, oz;

            public Field(bool[] open, int w, int h)
            {
                this.open = open;
                this.w = w;
                this.h = h;
                int n = w * h;
                var roofed = new bool[n];
                for (int i = 0; i < n; i++) roofed[i] = !open[i];
                rx = new int[n];
                rz = new int[n];
                ox = new int[n];
                oz = new int[n];
                Nearest(roofed, w, h, rx, rz);
                Nearest(open, w, h, ox, oz);
            }

            /// <summary>
            /// How far a point is from the nearest roof's edge: positive in the open (to the nearest roofed square), negative
            /// under a roof (to the nearest open square, or the map's edge, past which counts as open); among the nearest found
            /// for its cell and the eight around it.
            /// </summary>
            public float Signed(float px, float pz)
            {
                int cx = System.Math.Min(w - 1, System.Math.Max(0, (int)System.Math.Floor(px)));
                int cz = System.Math.Min(h - 1, System.Math.Max(0, (int)System.Math.Floor(pz)));
                bool here = open[cz * w + cx];
                var fx = here ? rx : ox;
                var fz = here ? rz : oz;
                float best = float.MaxValue;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int ax = cx + dx, az = cz + dz;
                        if (ax < 0 || az < 0 || ax >= w || az >= h) continue;
                        int a = az * w + ax;
                        if (fx[a] < 0) continue;
                        float dd = ToSquare(px, pz, fx[a], fz[a]);
                        if (dd < best) best = dd;
                    }
                if (!here) best = System.Math.Min(best, System.Math.Min(System.Math.Min(px, w - px), System.Math.Min(pz, h - pz)));
                return here ? best : -best;
            }

            /// <summary>A cell's centre is within <paramref name="reach"/> of a cell of the other kind (or, roofed, of the map's edge).</summary>
            public bool Near(int x, int z, float reach)
            {
                int i = z * w + x;
                float d;
                if (open[i]) d = rx[i] < 0 ? float.MaxValue : Dist(x, z, rx[i], rz[i]);
                else d = System.Math.Min(ox[i] < 0 ? float.MaxValue : Dist(x, z, ox[i], oz[i]), System.Math.Min(System.Math.Min(x + 1, w - x), System.Math.Min(z + 1, h - z)));
                return d <= reach;
            }

            private static float Dist(int x, int z, int ax, int az) => (float)System.Math.Sqrt((x - ax) * (x - ax) + (z - az) * (z - az));
        }

        /// <summary>A rectangle of the map drawn at one step of strength.</summary>
        public struct Piece
        {
            public float x0, x1, z0, z1;
            public int level;
        }

        /// <summary>
        /// The map cut into the pieces drawn at each step, for a fade of <paramref name="fadeIn"/> cells under a roof and
        /// <paramref name="fadeOut"/> out from it: a row with no roof's edge near as runs of open cells at full strength; a row
        /// with one, in quarter rows, each a run of quarter cells of one step (equal steps side by side joined, and a run the
        /// same as the one just above it joined to it). Nothing under a roof past the fade.
        /// </summary>
        public static List<Piece> Pieces(bool[] open, int width, int height, float fadeIn, float fadeOut)
        {
            var pieces = new List<Piece>();
            if (open == null || width <= 0 || height <= 0 || open.Length < width * height) return pieces;
            var field = new Field(open, width, height);
            float reach = System.Math.Max(fadeIn, fadeOut) + 1.5f;
            var near = new bool[width * height];
            var rowNear = new bool[height];
            for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                    if (field.Near(x, z, reach))
                    {
                        near[z * width + x] = true;
                        rowNear[z] = true;
                    }
            var above = new Dictionary<long, int>();
            var here = new Dictionary<long, int>();
            int subW = width * Sub;
            for (int z = 0; z < height; z++)
            {
                int subs = rowNear[z] ? Sub : 1;
                for (int s = 0; s < subs; s++)
                {
                    float z0 = z + (float)s / subs, z1 = z + (float)(s + 1) / subs, zc = z + (s + 0.5f) / subs;
                    here.Clear();
                    int runLevel = 0, runStart = 0;
                    for (int sx = 0; sx <= subW; sx++)
                    {
                        int level = 0;
                        if (sx < subW)
                        {
                            int i = z * width + sx / Sub;
                            level = !near[i] ? (open[i] ? Levels : 0) : Level(Fade(field.Signed((sx + 0.5f) / Sub, zc), fadeIn, fadeOut));
                        }
                        if (level == runLevel) continue;
                        if (runLevel > 0)
                        {
                            long key = ((long)runStart << 40) | ((long)sx << 16) | (long)runLevel;
                            if (above.TryGetValue(key, out int idx) && System.Math.Abs(pieces[idx].z1 - z0) < 1e-4f)
                            {
                                var p = pieces[idx];
                                p.z1 = z1;
                                pieces[idx] = p;
                                here[key] = idx;
                            }
                            else
                            {
                                pieces.Add(new Piece { x0 = (float)runStart / Sub, x1 = (float)sx / Sub, z0 = z0, z1 = z1, level = runLevel });
                                here[key] = pieces.Count - 1;
                            }
                        }
                        runLevel = level;
                        runStart = sx;
                    }
                    var t = above;
                    above = here;
                    here = t;
                }
            }
            return pieces;
        }
    }
}
