using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The small pictures the large portrait's effects are drawn with (<see cref="PortraitFx"/>), made once by code the first
    /// time they are needed: white with their own soft edges, coloured as they are drawn. Several of each, so no two showers,
    /// falls of leaves or skies look alike: rain streaks, flakes (soft, star, clump), hailstones, five leaf shapes, four petal
    /// shapes, moths, ash, twigs, lightning bolts, a rainbow (single and double), an aurora's curtain, clouds and haze, and the
    /// soft glows and gradients the light is laid with. Where Quiet Wonders is on, its own leaves, petals, fireflies, moths
    /// and snow are added to them (its effects drawn with plain blending only, so none shows as a dark square).
    /// </summary>
    internal static class PortraitFxSprites
    {
        public static Texture2D Streak, StreakSoft, Line, Dot, Soft, Bokeh, Star, Clump, Pellet, PelletRough, Twig, Smear, Curtain, SideGlow, TopFade, BottomFade, Vignette, Corners, Ring;
        public static Texture2D[] Leaves, Petals, Moths, Ash, Bolts, Clouds, Hazes, Rainbows, RainSheets, SnowSheets;

        /// <summary>Quiet Wonders' own pictures for an effect, where it is on and found ("leaf", "petal", "firefly", "moth", "snow"); empty otherwise.</summary>
        public static readonly Dictionary<string, Texture2D[]> Wonders = new Dictionary<string, Texture2D[]>();

        private static bool made, failed;

        /// <summary>Whether the pictures are there (made now if they weren't).</summary>
        public static bool Ready()
        {
            if (made) return !failed;
            made = true;
            try
            {
                Make();
                LendWonders();
            }
            catch (Exception e)
            {
                failed = true;
                CouncilLog.ErrorOnce("the large portrait's effects: making their pictures", e);
            }
            return !failed;
        }

        private static void Make()
        {
            var rnd = new System.Random(4711);
            Streak = A("Streak", 8, 64, (u, v) => Gauss(u, 0.32f) * Along(v));
            StreakSoft = A("StreakSoft", 12, 64, (u, v) => Gauss(u, 0.55f) * Along(v) * 0.85f);
            // A raindrop's streak as the preview page drew it: a solid line, a little stronger at its foot.
            Line = A("Line", 4, 32, (u, v) => (Mathf.Abs(u) < 0.5f ? 1f : 0.3f) * (0.6f + 0.4f * (1f - v) / 2f) * (1f - Smooth(0.88f, 1f, Mathf.Abs(v))));
            // The mass of a rain and of a snowfall: repeating tiles of fine streaks and of flakes, a sparser and a denser one,
            // drawn behind the drops and flakes that move on their own.
            RainSheets = new[] { Sheet("RainSheet0", 128, 20, 9, 15, false, new System.Random(611)), Sheet("RainSheet1", 128, 26, 8, 14, false, new System.Random(612)) };
            SnowSheets = new[] { Sheet("SnowSheet0", 128, 34, 1, 2, true, new System.Random(613)), Sheet("SnowSheet1", 128, 46, 1, 2, true, new System.Random(614)) };
            Dot = A("Dot", 16, 16, (u, v) => 1f - Smooth(0.5f, 1f, R(u, v)));
            Soft = A("Soft", 32, 32, (u, v) => Mathf.Exp(-4.5f * R(u, v) * R(u, v)) * (1f - Smooth(0.9f, 1f, R(u, v))));
            Bokeh = A("Bokeh", 64, 64, (u, v) =>
            {
                float r = R(u, v);
                return (0.45f + 0.35f * Smooth(0.55f, 0.85f, r)) * (1f - Smooth(0.86f, 1f, r));
            });
            Ring = A("Ring", 64, 64, (u, v) =>
            {
                float r = R(u, v);
                return Mathf.Exp(-Sq((r - 0.62f) / 0.12f)) + 0.35f * Mathf.Exp(-Sq((r - 0.62f) / 0.3f)) * (1f - Smooth(0.9f, 1f, r));
            });
            Star = A("Star", 32, 32, (u, v) =>
            {
                float r = R(u, v), a = Mathf.Atan2(v, u);
                float arm = 0f;
                for (int k = 0; k < 6; k++)
                {
                    float d = Mathf.Abs(Mathf.Sin(a - k * Mathf.PI / 3f)) * r;
                    if (Mathf.Cos(a - k * Mathf.PI / 3f) > 0f) arm = Mathf.Max(arm, Mathf.Exp(-Sq(d / 0.07f)));
                }
                return Mathf.Max(arm * (1f - Smooth(0.7f, 0.95f, r)), 1f - Smooth(0.15f, 0.3f, r));
            });
            var lumps = new List<Vector3>();
            for (int i = 0; i < 6; i++) lumps.Add(new Vector3((float)rnd.NextDouble() * 1f - 0.5f, (float)rnd.NextDouble() * 1f - 0.5f, 0.25f + (float)rnd.NextDouble() * 0.2f));
            Clump = A("Clump", 32, 32, (u, v) =>
            {
                float best = 0f;
                foreach (var l in lumps) best = Mathf.Max(best, 1f - Smooth(l.z * 0.6f, l.z, Mathf.Sqrt(Sq(u - l.x) + Sq(v - l.y))));
                return best * 0.95f;
            });
            Pellet = A("Pellet", 16, 16, (u, v) =>
            {
                float r = R(u, v);
                // Solid ice, a little clearer at its middle, a bright spot where the light catches it.
                return Mathf.Min(1f, 0.82f + 0.12f * Smooth(0.4f, 0.8f, r) + 0.3f * Smooth(0.25f, 0f, R(u + 0.3f, v - 0.3f))) * (1f - Smooth(0.72f, 1f, r));
            });
            var bumps = new float[8];
            for (int i = 0; i < bumps.Length; i++) bumps[i] = 0.7f + 0.3f * (float)rnd.NextDouble();
            PelletRough = A("PelletRough", 16, 16, (u, v) =>
            {
                float a = (Mathf.Atan2(v, u) / (2f * Mathf.PI) + 1f) * bumps.Length;
                int i = (int)a % bumps.Length;
                float edge = Mathf.Lerp(bumps[i], bumps[(i + 1) % bumps.Length], a - Mathf.Floor(a));
                return (0.75f + 0.25f * Smooth(0.3f, 0.7f, R(u, v))) * (1f - Smooth(edge * 0.75f, edge, R(u, v)));
            });
            Twig = A("Twig", 48, 12, (u, v) =>
            {
                float main = Mathf.Exp(-Sq((v - 0.1f * u) / 0.2f)) * (1f - Smooth(0.85f, 1f, Mathf.Abs(u)));
                float fork = u > 0.1f ? Mathf.Exp(-Sq((v - 0.1f * u - 1.3f * (u - 0.1f)) / 0.18f)) * (1f - Smooth(0.5f, 0.6f, u)) : 0f;
                return Mathf.Max(main, fork);
            });
            Smear = A("Smear", 64, 16, (u, v) => Mathf.Exp(-Sq(v / 0.45f)) * Mathf.Exp(-Sq(u / 0.75f)) * 0.8f);
            SideGlow = A("SideGlow", 64, 8, (u, v) => Mathf.Pow(Mathf.Clamp01((1f - u) / 2f), 1.6f));
            TopFade = A("TopFade", 8, 64, (u, v) => Mathf.Pow(Mathf.Clamp01((v + 1f) / 2f), 1.3f));
            BottomFade = A("BottomFade", 8, 64, (u, v) => Mathf.Pow(Mathf.Clamp01((1f - v) / 2f), 1.5f));
            Vignette = A("Vignette", 64, 64, (u, v) => Smooth(0.35f, 1.35f, R(u, v)));
            // The preview page's darker corners: nothing over the middle, a little at the edges' middles, most in the corners.
            Corners = A("Corners", 64, 64, (u, v) => Mathf.Pow(Mathf.Clamp01((R(u, v * 1.08f) - 0.7f) / 0.75f), 1.2f));
            Curtain = A("Curtain", 64, 64, (u, v) =>
            {
                // Rays up from a bright lower edge, each of its own height and strength.
                float x = (u + 1f) * 32f;
                float ray = 0.55f + 0.45f * Mathf.Sin(x * 0.9f) * Mathf.Sin(x * 0.37f + 1.1f);
                float up = (v + 1f) / 2f;
                return Mathf.Clamp01(ray) * Mathf.Exp(-3.2f * up) * Smooth(0f, 0.12f, up);
            });
            Curtain.wrapMode = TextureWrapMode.Repeat;

            Leaves = new[]
            {
                // Oval with a point, a five-lobed (maple), long and narrow (willow), round (birch), wavy (oak).
                Leaf("Oval", (u, v) => 0.42f * Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.7f)),
                A("LeafLobed", 48, 48, (u, v) =>
                {
                    // Five broad lobes with pointed tips and small teeth, like a maple's.
                    float r = R(u, v * 1.05f + 0.1f), a = Mathf.Atan2(v + 0.1f, u) - Mathf.PI / 2f;
                    float lobe = Mathf.Abs(Mathf.Cos(2.5f * a));
                    float edge = 0.4f + 0.42f * Mathf.Pow(lobe, 1.4f) + 0.05f * Mathf.Abs(Mathf.Cos(7.5f * a)) * lobe;
                    float body = (1f - Smooth(edge - 0.06f, edge, r)) * (v > -0.75f || Mathf.Abs(u) < 0.05f ? 1f : 0f);
                    return Mathf.Max(body * Veins(u, v), Stem(u, v));
                }),
                Leaf("Willow", (u, v) => 0.17f * Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.8f)),
                Leaf("Round", (u, v) => 0.55f * Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.5f) * (v > 0.75f ? 0.7f : 1f)),
                Leaf("Wavy", (u, v) => 0.4f * Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.6f) * (0.78f + 0.22f * Mathf.Abs(Mathf.Sin(7f * v))))
            };
            Petals = new[]
            {
                // A drop, a notched one (cherry), a long one, a small round one.
                A("PetalDrop", 32, 32, (u, v) => Inside(u, 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)) * (0.55f + 0.45f * (v + 1f) / 2f)) * PetalShade(u, v)),
                A("PetalNotch", 32, 32, (u, v) =>
                {
                    float body = Inside(u, 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)) * (0.55f + 0.45f * (v + 1f) / 2f));
                    return body * Smooth(0.12f, 0.22f, R(u, v - 0.95f)) * PetalShade(u, v);
                }),
                A("PetalLong", 32, 32, (u, v) => Inside(u, 0.26f * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v))) * PetalShade(u, v)),
                A("PetalRound", 32, 32, (u, v) => (1f - Smooth(0.6f, 0.75f, R(u, v))) * PetalShade(u, v))
            };
            Moths = new[]
            {
                A("MothBroad", 32, 32, (u, v) => Moth(u, v, 0.55f, 0.4f, 0f)),
                A("MothSlim", 32, 32, (u, v) => Moth(u, v, 0.42f, 0.28f, 0.2f)),
                A("MothTails", 32, 32, (u, v) => Mathf.Max(Moth(u, v, 0.5f, 0.38f, 0.1f), Tails(u, v)))
            };
            Ash = new Texture2D[3];
            for (int k = 0; k < Ash.Length; k++)
            {
                var edge = new float[9];
                for (int i = 0; i < edge.Length; i++) edge[i] = 0.45f + 0.5f * (float)rnd.NextDouble();
                Ash[k] = A("Ash" + k, 24, 24, (u, v) =>
                {
                    float a = (Mathf.Atan2(v, u) / (2f * Mathf.PI) + 1f) * edge.Length;
                    int i = (int)a % edge.Length;
                    float e = Mathf.Lerp(edge[i], edge[(i + 1) % edge.Length], a - Mathf.Floor(a));
                    return 0.9f * (1f - Smooth(e * 0.8f, e, R(u, v)));
                });
            }
            Bolts = new Texture2D[6];
            for (int k = 0; k < Bolts.Length; k++) Bolts[k] = Bolt("Bolt" + k, new System.Random(900 + k * 37), 1 + k % 3);
            Clouds = new[] { Noise("Cloud0", 128, 3, 6, 0.45f, rnd), Noise("Cloud1", 128, 4, 8, 0.5f, rnd), Noise("Cloud2", 128, 2, 5, 0.4f, rnd) };
            Hazes = new[] { Noise("Haze0", 64, 4, 8, 0.25f, rnd), Noise("Haze1", 64, 3, 6, 0.2f, rnd), Noise("Haze2", 64, 5, 10, 0.3f, rnd) };
            Rainbows = new[] { Rainbow("Rainbow1", false), Rainbow("Rainbow2", true) };
        }

        // ---------------- Shapes ----------------

        private static Texture2D Leaf(string name, Func<float, float, float> halfWidth) =>
            A("Leaf" + name, 48, 48, (u, v) => Mathf.Max(Inside(u, halfWidth(u, v * 1.1f + 0.08f)) * Veins(u, v), Stem(u, v)));

        /// <summary>Inside a shape of this half width at this height, with a soft edge.</summary>
        private static float Inside(float u, float half) => half <= 0f ? 0f : 1f - Smooth(half - 0.06f, half, Mathf.Abs(u));

        /// <summary>A leaf's midrib and side veins, a little lighter so the colour shows them.</summary>
        private static float Veins(float u, float v)
        {
            float mid = Mathf.Exp(-Sq(u / 0.035f));
            float side = Mathf.Exp(-Sq((Mathf.Abs(u) * 0.8f - Mathf.Repeat(v + Mathf.Abs(u) * 0.8f, 0.3f) + 0.15f) / 0.05f)) * 0.5f;
            return 1f - 0.28f * Mathf.Max(mid, side);
        }

        private static float Stem(float u, float v) => v < -0.78f ? Mathf.Exp(-Sq(u / 0.04f)) * (1f - Smooth(-0.95f, -1f, v)) : 0f;

        private static float PetalShade(float u, float v) => 0.82f + 0.18f * (v + 1f) / 2f - 0.12f * Mathf.Exp(-Sq(u / 0.06f)) * (v < 0f ? 1f : 0f);

        private static float Moth(float u, float v, float wingW, float wingH, float back)
        {
            float au = Mathf.Abs(u);
            float fore = 1f - Smooth(0.85f, 1f, R((au - wingW * 0.55f) / wingW, (v - 0.15f + back * au) / wingH));
            float hind = 1f - Smooth(0.85f, 1f, R((au - wingW * 0.45f) / (wingW * 0.75f), (v + 0.3f) / (wingH * 0.8f)));
            float body = 1f - Smooth(0.8f, 1f, R(u / 0.09f, v / 0.55f));
            float pattern = 0.8f + 0.2f * Mathf.Sin(au * 14f) * Mathf.Sin(v * 9f);
            return Mathf.Max(Mathf.Max(fore, hind) * 0.85f * pattern, body);
        }

        private static float Tails(float u, float v) => v < -0.4f ? Mathf.Exp(-Sq((Mathf.Abs(u) - 0.25f + (v + 0.4f) * 0.15f) / 0.06f)) * (1f - Smooth(-0.85f, -0.95f, v)) * 0.85f : 0f;

        /// <summary>A lightning bolt down from the top: a jagged path, its glow round it, and a few branches.</summary>
        private static Texture2D Bolt(string name, System.Random rnd, int branches)
        {
            const int w = 64, h = 256;
            var a = new float[w * h];
            void Line(float x0, float y0, float x1, float y1, float core)
            {
                int steps = (int)(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    float x = Mathf.Lerp(x0, x1, s / (float)steps), y = Mathf.Lerp(y0, y1, s / (float)steps);
                    for (int dy = -6; dy <= 6; dy++)
                    for (int dx = -6; dx <= 6; dx++)
                    {
                        int px = (int)x + dx, py = (int)y + dy;
                        if (px < 0 || px >= w || py < 0 || py >= h) continue;
                        float d = Mathf.Sqrt(Sq(px + 0.5f - x) + Sq(py + 0.5f - y));
                        float val = core * Mathf.Exp(-Sq(d / 1.1f)) + 0.3f * core * Mathf.Exp(-Sq(d / 4.5f));
                        int i = py * w + px;
                        if (val > a[i]) a[i] = val;
                    }
                }
            }
            void Path(float x, float y, float endY, float core, int depth)
            {
                while (y > endY)
                {
                    float nx = Mathf.Clamp(x + ((float)rnd.NextDouble() - 0.5f) * 14f, 6f, w - 6f), ny = y - 6f - (float)rnd.NextDouble() * 12f;
                    Line(x, y, nx, ny, core);
                    if (depth < branches && rnd.NextDouble() < 0.12) Path(nx, ny, Mathf.Max(endY, ny - 40f - (float)rnd.NextDouble() * 50f), core * 0.55f, depth + 1);
                    x = nx;
                    y = ny;
                }
            }
            Path(w / 2f + ((float)rnd.NextDouble() - 0.5f) * 16f, h - 2f, 4f, 1f, 0);
            return FromAlpha(name, w, h, a);
        }

        /// <summary>
        /// A tile that repeats without a seam: <paramref name="count"/> fine streaks (one texel wide, <paramref name="shortest"/>
        /// to <paramref name="longest"/> long, strongest at their foot) or, for <paramref name="flakes"/>, round flakes of that
        /// radius, each of its own strength, scattered over it.
        /// </summary>
        private static Texture2D Sheet(string name, int size, int count, int shortest, int longest, bool flakes, System.Random rnd)
        {
            var a = new float[size * size];
            void Put(int x, int y, float val)
            {
                int i = ((y % size + size) % size) * size + (x % size + size) % size;
                if (val > a[i]) a[i] = val;
            }
            for (int k = 0; k < count; k++)
            {
                int x = rnd.Next(size), y = rnd.Next(size);
                float strength = 0.5f + 0.5f * (float)rnd.NextDouble();
                if (flakes)
                {
                    float r = 0.7f * shortest + (float)rnd.NextDouble() * (longest - shortest) * 0.8f;
                    int reach = (int)Math.Ceiling(r) + 1;
                    for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                        Put(x + dx, y + dy, strength * (1f - Smooth(r - 0.6f, r + 0.6f, Mathf.Sqrt(dx * dx + dy * dy))));
                    continue;
                }
                int len = shortest + rnd.Next(longest - shortest + 1);
                for (int j = 0; j < len; j++)
                {
                    // Rows from the foot: the drop leads at the streak's foot, its tail fainter above it.
                    float along = 1f - 0.6f * j / Mathf.Max(1f, len - 1f);
                    Put(x, y + j, strength * along);
                    Put(x + 1, y + j, 0.18f * strength * along);
                }
            }
            var tex = FromAlpha(name, size, size, a);
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        /// <summary>Soft clouds that repeat without a seam (two layers of smooth noise on wrapping grids), thinned to patches below <paramref name="cut"/>.</summary>
        private static Texture2D Noise(string name, int size, int coarse, int fine, float cut, System.Random rnd)
        {
            float[] Grid(int n)
            {
                var g = new float[n * n];
                for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
                return g;
            }
            float Sample(float[] g, int n, float x, float y)
            {
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
                float G(int i, int j) => g[((j % n + n) % n) * n + (i % n + n) % n];
                return Mathf.Lerp(Mathf.Lerp(G(x0, y0), G(x0 + 1, y0), fx), Mathf.Lerp(G(x0, y0 + 1), G(x0 + 1, y0 + 1), fx), fy);
            }
            var gc = Grid(coarse);
            var gf = Grid(fine);
            var a = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = 0.68f * Sample(gc, coarse, x * (float)coarse / size, y * (float)coarse / size) + 0.32f * Sample(gf, fine, x * (float)fine / size, y * (float)fine / size);
                a[y * size + x] = Mathf.Clamp01((v - cut) / (1f - cut - 0.1f));
            }
            var tex = FromAlpha(name, size, size, a);
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        /// <summary>A rainbow's arc (its foot at the texture's foot), the seven colours blended softly; a double one has a fainter second arc outside, its colours the other way round.</summary>
        private static Texture2D Rainbow(string name, bool twice)
        {
            const int w = 256, h = 128;
            var cols = new Color[] { new Color32(255, 77, 77, 255), new Color32(255, 158, 61, 255), new Color32(255, 224, 77, 255), new Color32(107, 219, 89, 255), new Color32(77, 181, 255, 255), new Color32(107, 107, 255, 255), new Color32(176, 107, 255, 255) };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float r = Mathf.Sqrt(Sq(x + 0.5f - w / 2f) + Sq(y + 0.5f)) / (w / 2f);
                Color c = Band(r, 0.78f, 0.1f, cols, false, 1f);
                if (twice)
                {
                    Color c2 = Band(r, 0.93f, 0.08f, cols, true, 0.45f);
                    if (c2.a > c.a) c = c2;
                }
                // Its feet fade into the land.
                c.a *= Smooth(0f, 28f, y);
                px[y * w + x] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "RimfolkFx" + name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Color Band(float r, float mid, float width, Color[] cols, bool reverse, float strength)
        {
            float t = (r - (mid - width / 2f)) / width;
            if (t < -0.15f || t > 1.15f) return Color.clear;
            float at = Mathf.Clamp01(t) * (cols.Length - 1);
            if (!reverse) at = cols.Length - 1 - at;
            int i = Mathf.Min(cols.Length - 2, (int)at);
            var c = Color.Lerp(cols[i], cols[i + 1], at - i);
            c.a = strength * (1f - Smooth(0f, 0.15f, -t)) * (1f - Smooth(1f, 1.15f, t));
            return c;
        }

        // ---------------- Quiet Wonders' own ----------------

        private static void LendWonders()
        {
            Wonders.Clear();
            Lend("leaf", "QW_Leaf", "QW_FloatLeaf");
            Lend("petal", "QW_Petal");
            Lend("firefly", "QW_Firefly");
            Lend("moth", "QW_Moth");
            Lend("snow", "QW_SnowBokeh", "QW_SnowNear");
        }

        /// <summary>
        /// Quiet Wonders' pictures for its effects by these names, where it is on and the effect is drawn with plain blending
        /// (an additive glow's picture would show as a dark square in a window); a random one's whole folder.
        /// </summary>
        private static void Lend(string key, params string[] names)
        {
            var found = new List<Texture2D>();
            foreach (var n in names)
            {
                try
                {
                    var def = QuietWondersFx.Fleck(n);
                    var gd = def?.graphicData;
                    if (gd == null || gd.texPath.NullOrEmpty()) continue;
                    string shader = gd.shaderType?.defName ?? "Cutout";
                    if (shader != "Mote" && shader != "Transparent" && shader != "TransparentPostLight" && shader != "Cutout" && shader != "CutoutComplex") continue;
                    if (gd.graphicClass != null && typeof(Graphic_Collection).IsAssignableFrom(gd.graphicClass))
                        found.AddRange(ContentFinder<Texture2D>.GetAllInFolder(gd.texPath));
                    else
                    {
                        var t = ContentFinder<Texture2D>.Get(gd.texPath, false);
                        if (t != null) found.Add(t);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the large portrait's effects: Quiet Wonders' " + n, e);
                }
            }
            found.RemoveAll(t => t == null);
            if (found.Count > 0) Wonders[key] = found.ToArray();
        }

        /// <summary>Quiet Wonders' pictures for an effect, or null.</summary>
        public static Texture2D[] Wonder(string key) => Wonders.TryGetValue(key, out var t) ? t : null;

        // ---------------- Making ----------------

        /// <summary>A white picture with this soft shape, drawn by a function of the place in it (-1 to 1 across, -1 foot to 1 top).</summary>
        private static Texture2D A(string name, int w, int h, Func<float, float, float> f)
        {
            var a = new float[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                a[y * w + x] = Mathf.Clamp01(f((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f));
            return FromAlpha(name, w, h, a);
        }

        private static Texture2D FromAlpha(string name, int w, int h, float[] a)
        {
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(a[i] * 255f), 0, 255));
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "RimfolkFx" + name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>A streak's strength along it: strongest at its foot (the drop leading as it falls), fading up its tail.</summary>
        private static float Along(float v) => Mathf.Pow(Mathf.Clamp01((1f - v) / 2f), 0.8f) * (1f - Smooth(-0.85f, -1f, v));

        private static float Gauss(float u, float width) => Mathf.Exp(-Sq(u / width));

        private static float R(float u, float v) => Mathf.Sqrt(u * u + v * v);

        private static float Sq(float x) => x * x;

        private static float Smooth(float e0, float e1, float x)
        {
            if (e0 == e1) return x < e0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }
    }
}
