using System.Collections.Generic;

namespace ColonyCouncil
{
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
        // roofs to the weather be more smooth? to make it look less noticeable". The layers fade over a cell and a half
        // round each roof's edge, most of it outside: a third of a cell in under the roof (on its wall, as a rule) and a
        // cell and a bit out, in quarter cells and eight steps of strength.

        /// <summary>How far the fade reaches in under a roof, and out from it, in cells.</summary>
        public const float FadeIn = 0.35f, FadeOut = 1.15f;

        /// <summary>The steps of strength (the last, full strength, is the layer as the mod draws it), and the parts a cell is cut into along the fade.</summary>
        public const int Levels = 8, Sub = 4;

        /// <summary>How far round a cell the edge is looked for (cells).</summary>
        public const int Reach = 2;

        /// <summary>The layer's strength at a point this far from a roof's edge (out positive, in negative): 0 in under the roof past the fade, 1 out past it.</summary>
        public static float Fade(float signedDistance)
        {
            float f = (signedDistance + FadeIn) / (FadeIn + FadeOut);
            return f < 0f ? 0f : f > 1f ? 1f : f;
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

        /// <summary>Open to the sky at a cell; off the map counts as open.</summary>
        private static bool OpenAt(bool[] open, int w, int h, int x, int z) => x < 0 || z < 0 || x >= w || z >= h || open[z * w + x];

        /// <summary>
        /// How far a point is from the nearest roof's edge: positive in the open (to the nearest roofed cell), negative under
        /// a roof (to the nearest open cell); <see cref="Reach"/> where none is that near.
        /// </summary>
        public static float Signed(bool[] open, int w, int h, float px, float pz)
        {
            int cx = (int)System.Math.Floor(px), cz = (int)System.Math.Floor(pz);
            bool here = OpenAt(open, w, h, cx, cz);
            float best = Reach;
            for (int dz = -Reach; dz <= Reach; dz++)
                for (int dx = -Reach; dx <= Reach; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (OpenAt(open, w, h, x, z) == here) continue;
                    float ddx = System.Math.Max(System.Math.Max(x - px, 0f), px - (x + 1));
                    float ddz = System.Math.Max(System.Math.Max(z - pz, 0f), pz - (z + 1));
                    float d = (float)System.Math.Sqrt(ddx * ddx + ddz * ddz);
                    if (d < best) best = d;
                }
            return here ? best : -best;
        }

        /// <summary>A rectangle of the map drawn at one step of strength.</summary>
        public struct Piece
        {
            public float x0, x1, z0, z1;
            public int level;
        }

        /// <summary>
        /// The map cut into the pieces drawn at each step: a row with no roof's edge near as runs of open cells at full
        /// strength; a row with one, in quarter rows, each a run of quarter cells of one step (equal steps side by side
        /// joined). Nothing under a roof past the fade.
        /// </summary>
        public static List<Piece> Pieces(bool[] open, int width, int height)
        {
            var pieces = new List<Piece>();
            if (open == null || width <= 0 || height <= 0 || open.Length < width * height) return pieces;
            // Cells near another kind: the open within Reach of a roof, the roofed beside the open.
            var near = new bool[width * height];
            var rowNear = new bool[height];
            for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                {
                    bool o = open[z * width + x];
                    int r = o ? Reach : 1;
                    bool found = false;
                    for (int dz = -r; dz <= r && !found; dz++)
                        for (int dx = -r; dx <= r && !found; dx++)
                            if ((dx != 0 || dz != 0) && OpenAt(open, width, height, x + dx, z + dz) != o) found = true;
                    near[z * width + x] = found;
                    if (found) rowNear[z] = true;
                }
            for (int z = 0; z < height; z++)
            {
                if (!rowNear[z])
                {
                    foreach (var run in Runs(OneRow(open, width, z), width, 1))
                        pieces.Add(new Piece { x0 = run.x0, x1 = run.x1 + 1, z0 = z, z1 = z + 1, level = Levels });
                    continue;
                }
                for (int s = 0; s < Sub; s++)
                {
                    float zc = z + (s + 0.5f) / Sub, z0 = z + (float)s / Sub, z1 = z + (float)(s + 1) / Sub;
                    int runLevel = 0, runStart = 0;
                    for (int sx = 0; sx <= width * Sub; sx++)
                    {
                        int level = 0;
                        if (sx < width * Sub)
                        {
                            int cx = sx / Sub, i = z * width + cx;
                            level = !near[i] ? (open[i] ? Levels : 0) : Level(Fade(Signed(open, width, height, (sx + 0.5f) / Sub, zc)));
                        }
                        if (level == runLevel) continue;
                        if (runLevel > 0) pieces.Add(new Piece { x0 = (float)runStart / Sub, x1 = (float)sx / Sub, z0 = z0, z1 = z1, level = runLevel });
                        runLevel = level;
                        runStart = sx;
                    }
                }
            }
            return pieces;
        }

        private static bool[] OneRow(bool[] open, int width, int z)
        {
            var row = new bool[width];
            System.Array.Copy(open, z * width, row, 0, width);
            return row;
        }
    }
}
