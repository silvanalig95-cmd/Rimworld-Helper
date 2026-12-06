using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The person's shape in their painted picture, for the effects drawn on them (<c>FaceEngineFx.cs</c>), at a smaller size
    /// than the picture (soft edges need no more): each mask is one strength a pixel (0 to 255), rows from the foot as the
    /// picture's own. <see cref="body"/> the whole person; <see cref="top"/> the edges that face up (head, shoulders, a hat's
    /// crown), where snow settles, rain shines and the moon lights; <see cref="rimL"/> and <see cref="rimR"/> the edges that
    /// face left and right, lit by a fire or the low sun on that side; <see cref="cap"/> a layer just above the edges that
    /// face up, uneven, for snow lying on them; <see cref="sideL"/> and <see cref="sideR"/> the person lit broadly from that
    /// side, strongest at the edge and fading a fifth of the way in (the low sun's, the moon's or a fire's light across them,
    /// as the preview page drew it). The points are pairs (across, down from the top, as shares of the picture):
    /// <see cref="drips"/> the lowest points of the edges that face down (chin, sleeves, a hat's brim), where drops gather and
    /// fall; <see cref="tops"/> the highest of those that face up; <see cref="face"/> points on the head; <see cref="runs"/>
    /// points inside the person with a tenth of the picture's height of them below, where a drop can run down.
    /// <see cref="head"/> the person within a soft oval where their layout puts the head (the same oval as their painted
    /// expressions', <see cref="PortraitLifeMath.FaceOverlay"/>), for a sickly pallor on the face.
    /// </summary>
    public sealed class PersonMasks
    {
        public int w, h;
        public byte[] body, top, rimL, rimR, cap, sideL, sideR, head;
        public float[] drips = new float[0], tops = new float[0], face = new float[0], runs = new float[0];
    }

    /// <summary>Making <see cref="PersonMasks"/> from a picture's pixels, kept pure for the tests and the worker thread.</summary>
    public static class PortraitPersonMath
    {
        /// <summary>The masks' width at most (the picture is read down to it by a whole number).</summary>
        public const int MaskWidth = 192;

        /// <summary>How many points of each kind at most.</summary>
        public const int PointsMost = 24;

        /// <summary>
        /// The masks of a picture <paramref name="w"/> by <paramref name="h"/> (RGBA, rows from the foot), its head where its
        /// layout says (<paramref name="headU"/> across, <paramref name="headV"/> down, <paramref name="headShare"/> of its
        /// height); <paramref name="seed"/> makes the snow's lie its own. Null for a picture too small or not whole.
        /// </summary>
        public static PersonMasks Masks(byte[] rgba, int w, int h, float headU, float headV, float headShare, int seed)
        {
            if (rgba == null || w < 8 || h < 8 || rgba.Length < w * h * 4) return null;
            int f = Math.Max(1, (int)Math.Ceiling(w / (float)MaskWidth));
            int mw = w / f, mh = h / f;
            if (mw < 8 || mh < 8) return null;
            var a = new float[mw * mh];
            float norm = 1f / (255f * f * f);
            for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
            {
                int sum = 0;
                for (int j = 0; j < f; j++)
                {
                    int row = (y * f + j) * w;
                    for (int i = 0; i < f; i++) sum += rgba[(row + x * f + i) * 4 + 3];
                }
                a[y * mw + x] = sum * norm;
            }
            float A(int x, int y, float outside) => x < 0 || x >= mw || y < 0 ? outside : y >= mh ? 0f : a[y * mw + x];

            // The edges facing up: inside the person, with clear air a little above.
            int k = Math.Max(2, (int)Math.Round(mh * 0.022f));
            var top = new float[mw * mh];
            for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
            {
                float here = a[y * mw + x];
                if (here < 0.02f) continue;
                float m = 0f;
                for (int d = 1; d <= k; d++) m = Math.Max(m, (1f - A(x, y + d, 0f)) * (1f - (d - 1f) / k));
                top[y * mw + x] = here * m;
            }
            // The edges facing left and right: the picture's own sides count as more of the person (no edge there).
            int ks = Math.Max(2, (int)Math.Round(mw * 0.03f));
            var rimL = new float[mw * mh];
            var rimR = new float[mw * mh];
            for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
            {
                float here = a[y * mw + x];
                if (here < 0.02f) continue;
                float l = 0f, r = 0f;
                for (int d = 1; d <= ks; d++)
                {
                    float fall = 1f - (d - 1f) / ks;
                    l = Math.Max(l, (1f - A(x - d, y, 1f)) * fall);
                    r = Math.Max(r, (1f - A(x + d, y, 1f)) * fall);
                }
                rimL[y * mw + x] = here * l;
                rimR[y * mw + x] = here * r;
            }

            // Snow lying above the edges facing up: as deep as the lie of it there (uneven along the edge), only where the edge
            // is flat enough to hold it.
            var cap = new float[mw * mh];
            // As thick as the preview page's (about a thirty-fifth of the picture's height where it lies deepest).
            int capDeep = Math.Max(2, (int)Math.Round(mh * 0.03f));
            var lie = Lie(mw, seed);
            var tops = new List<(int x, int y)>();
            var drips = new List<(int x, int y)>();
            for (int x = 0; x < mw; x++)
            for (int y = 0; y < mh; y++)
            {
                float here = a[y * mw + x];
                if (here >= 0.5f && A(x, y + 1, 0f) < 0.5f)
                {
                    // How open the air is just above: on a steep side the person is beside it.
                    int clear = 0, all = 0;
                    for (int i = -2; i <= 2; i++)
                    for (int j = 1; j <= 3; j++)
                    {
                        all++;
                        if (A(x + i, y + j, 1f) < 0.5f) clear++;
                    }
                    float flat = Smooth(0.6f, 0.95f, clear / (float)all);
                    if (flat <= 0f) continue;
                    if (flat > 0.5f) tops.Add((x, y));
                    // Solid through most of its depth and lying over the edge a little, as the preview page's: a band of
                    // snow, not a glow.
                    int deep = Math.Max(1, (int)Math.Round(capDeep * (0.5f + 0.9f * lie[x])));
                    float hold = (float)Math.Sqrt(flat);
                    for (int j = -Math.Max(1, deep / 4); j <= 0; j++)
                        if (y + j >= 0) cap[(y + j) * mw + x] = Math.Max(cap[(y + j) * mw + x], hold);
                    for (int j = 1; j <= deep && y + j < mh; j++)
                        cap[(y + j) * mw + x] = Math.Max(cap[(y + j) * mw + x], hold * Math.Min(1f, 2.2f * (1f - (j - 1f) / deep)));
                }
                // The edges facing down, above the picture's foot (the frame cuts the person there) and inside its sides.
                if (here >= 0.5f && y >= 2 && y >= mh * 0.12f && x >= 2 && x < mw - 2 && A(x, y - 1, 1f) < 0.3f && A(x, y - 2, 1f) < 0.3f) drips.Add((x, y));
            }

            // Lit broadly from each side: in each row, from the person's outermost edge on that side inward, fading over a fifth
            // of the width (the head and each arm by its own edge where the row has gaps).
            int reach = Math.Max(3, (int)Math.Round(mw * 0.2f));
            var sideL = new float[mw * mh];
            var sideR = new float[mw * mh];
            for (int y = 0; y < mh; y++)
            {
                int since = int.MaxValue;
                for (int x = 0; x < mw; x++)
                {
                    float here = a[y * mw + x];
                    if (here < 0.3f)
                    {
                        since = int.MaxValue;
                        continue;
                    }
                    if (since == int.MaxValue) since = x;
                    float fade = 1f - (x - since) / (float)reach;
                    if (fade > 0f) sideL[y * mw + x] = here * (float)Math.Pow(fade, 1.4);
                }
                since = int.MaxValue;
                for (int x = mw - 1; x >= 0; x--)
                {
                    float here = a[y * mw + x];
                    if (here < 0.3f)
                    {
                        since = int.MaxValue;
                        continue;
                    }
                    if (since == int.MaxValue) since = x;
                    float fade = 1f - (since - x) / (float)reach;
                    if (fade > 0f) sideR[y * mw + x] = here * (float)Math.Pow(fade, 1.4);
                }
            }

            var m2 = new PersonMasks { w = mw, h = mh };
            m2.body = Bytes(a);
            m2.top = Bytes(Blur(top, mw, mh));
            m2.rimL = Bytes(Blur(rimL, mw, mh));
            m2.rimR = Bytes(Blur(rimR, mw, mh));
            m2.cap = Bytes(Firm(Blur(cap, mw, mh), 1.35f));
            m2.sideL = Bytes(Blur(sideL, mw, mh));
            m2.sideR = Bytes(Blur(sideR, mw, mh));
            m2.head = Bytes(Head(a, mw, mh, headU, headV, headShare));
            m2.runs = Runs(a, mw, mh, seed);
            // The lowest of the downward edges and the highest of the upward ones, one in each stretch across.
            m2.drips = Points(drips, mw, mh, lowest: true);
            m2.tops = Points(tops, mw, mh, lowest: false);
            m2.face = Face(a, mw, mh, headU, headV, headShare, seed);
            return m2;
        }

        /// <summary>
        /// The person within a soft oval round the head (rows from the foot, <paramref name="headV"/> down from the top), the
        /// same oval as the painted expressions' (<see cref="PortraitLifeMath.FaceOverlay"/>).
        /// </summary>
        public static float[] Head(float[] a, int mw, int mh, float headU, float headV, float headShare)
        {
            if (!(headShare > 0.02f) || headShare > 1f || float.IsNaN(headU) || float.IsNaN(headV))
            {
                headU = 0.5f;
                headV = 0.3f;
                headShare = 0.3f;
            }
            float cx = headU * mw, cy = (1f - headV) * mh;
            float rx = Math.Max(2f, PortraitLifeMath.HeadReachX * headShare * mh), ry = Math.Max(2f, PortraitLifeMath.HeadReachY * headShare * mh);
            var head = new float[mw * mh];
            for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
            {
                float here = a[y * mw + x];
                if (here <= 0f) continue;
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                head[y * mw + x] = here * (1f - Smooth(PortraitLifeMath.HeadSoftFrom, 1f, (float)Math.Sqrt(dx * dx + dy * dy)));
            }
            return head;
        }

        /// <summary>How deep snow lies along the picture's width (0 to 1), smooth and uneven, its own for each seed.</summary>
        public static float[] Lie(int width, int seed)
        {
            var lie = new float[Math.Max(1, width)];
            const int knots = 9;
            var at = new float[knots + 1];
            for (int i = 0; i <= knots; i++) at[i] = (PortraitFxMath.Hash(seed, i, 41) % 1000u) / 1000f;
            for (int x = 0; x < lie.Length; x++)
            {
                float p = x / (float)Math.Max(1, lie.Length - 1) * knots;
                int i0 = Math.Min(knots - 1, (int)p);
                float t = p - i0;
                t = t * t * (3f - 2f * t);
                lie[x] = at[i0] + (at[i0 + 1] - at[i0]) * t;
            }
            return lie;
        }

        /// <summary>One point for each stretch across (the lowest or the highest in it), as pairs across and down from the top.</summary>
        private static float[] Points(List<(int x, int y)> found, int mw, int mh, bool lowest)
        {
            var best = new (int x, int y)?[PointsMost];
            foreach (var p in found)
            {
                int b = Math.Min(PointsMost - 1, p.x * PointsMost / mw);
                if (best[b] == null || (lowest ? p.y < best[b].Value.y : p.y > best[b].Value.y)) best[b] = p;
            }
            var list = new List<float>();
            foreach (var p in best)
            {
                if (p == null) continue;
                list.Add((p.Value.x + 0.5f) / mw);
                // A drop hangs from the edge's foot; a glint sits on the edge's top.
                list.Add(lowest ? 1f - p.Value.y / (float)mh : 1f - (p.Value.y + 1f) / mh);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Points inside the person, below the picture's top fifth and above its foot, with the person below them for a
        /// tenth of the picture's height, where a drop of rain can run down them; up to <see cref="PointsMost"/>, their own for
        /// each seed.
        /// </summary>
        private static float[] Runs(float[] a, int mw, int mh, int seed)
        {
            var list = new List<float>();
            int run = Math.Max(2, (int)Math.Round(mh * 0.1f));
            for (int i = 0; i < 160 && list.Count < 2 * PointsMost; i++)
            {
                int x = (int)(PortraitFxMath.Hash(seed, i, 61) % (uint)mw);
                int y = run + (int)(PortraitFxMath.Hash(seed, i, 67) % (uint)Math.Max(1, (int)(mh * 0.8f) - run));
                bool inside = x >= 2 && x < mw - 2;
                for (int j = 0; inside && j <= run; j++) inside = a[(y - j) * mw + x] >= 0.9f;
                if (!inside) continue;
                list.Add((x + 0.5f) / mw);
                list.Add(1f - (y + 0.5f) / mh);
            }
            return list.ToArray();
        }

        /// <summary>Points on the head, inside the person, where its layout puts it.</summary>
        private static float[] Face(float[] a, int mw, int mh, float headU, float headV, float headShare, int seed)
        {
            var list = new List<float>();
            if (headShare <= 0f || float.IsNaN(headU) || float.IsNaN(headV)) return list.ToArray();
            float rv = headShare * 0.32f, ru = rv * mh / mw;
            for (int i = 0; i < 40 && list.Count < 2 * 16; i++)
            {
                float ang = (PortraitFxMath.Hash(seed, i, 53) % 1000u) / 1000f * 6.2832f;
                float dist = (float)Math.Sqrt((PortraitFxMath.Hash(seed, i, 59) % 1000u) / 1000f);
                float u = headU + (float)Math.Cos(ang) * ru * dist, v = headV + (float)Math.Sin(ang) * rv * dist;
                int x = (int)(u * mw), y = (int)((1f - v) * mh);
                if (x < 0 || x >= mw || y < 0 || y >= mh || a[y * mw + x] < 0.9f) continue;
                list.Add(u);
                list.Add(v);
            }
            return list.ToArray();
        }

        private static float[] Blur(float[] v, int w, int h)
        {
            var o = new float[v.Length];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float sum = 0f;
                int n = 0;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int xx = x + i, yy = y + j;
                    if (xx < 0 || xx >= w || yy < 0 || yy >= h) continue;
                    sum += v[yy * w + xx];
                    n++;
                }
                o[y * w + x] = sum / n;
            }
            return o;
        }

        /// <summary>A mask made firmer: its values raised by <paramref name="by"/>, to at most whole.</summary>
        private static float[] Firm(float[] v, float by)
        {
            for (int i = 0; i < v.Length; i++) v[i] = Math.Min(1f, v[i] * by);
            return v;
        }

        private static byte[] Bytes(float[] v)
        {
            var b = new byte[v.Length];
            for (int i = 0; i < v.Length; i++) b[i] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v[i] * 255f)));
            return b;
        }

        /// <summary>A mask as white pixels of its strength (RGBA), for a texture drawn in any colour.</summary>
        public static byte[] White(byte[] mask)
        {
            var px = new byte[mask.Length * 4];
            for (int i = 0; i < mask.Length; i++)
            {
                px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = 255;
                px[i * 4 + 3] = mask[i];
            }
            return px;
        }

        // ---------------- A light from one side ----------------

        /// <summary>A fire's light at its full strength on the person, before its flicker (the proposals page's hearth: 0.6).</summary>
        public const float FireLight = 0.6f;

        /// <summary>The low sun's at dawn (the proposals page: 0.45) and at dusk (0.5).</summary>
        public const float DawnLight = 0.45f, DuskLight = 0.5f;

        /// <summary>The moon's (the proposals page's night: 0.45), only under a bright moon well up (<see cref="PortraitFxMath.MoonRimFrom"/>).</summary>
        public const float MoonLight = 0.45f;

        /// <summary>How deep the night's blue lies over the person under the moon (the proposals page's night: (20,30,70) at 0.35).</summary>
        public const float NightOnPerson = 0.35f;

        /// <summary>
        /// The low sun's colour on the person in a version: at dawn the proposals page's pale gold (255, 200, 150) and four near
        /// it, at dusk its deep orange (255, 140, 70) and four near it.
        /// </summary>
        public static void SunLight(int version, bool morning, out byte r, out byte g, out byte b)
        {
            byte[,] dawn = { { 255, 200, 150 }, { 255, 214, 170 }, { 255, 188, 140 }, { 250, 206, 180 }, { 255, 196, 120 } };
            byte[,] dusk = { { 255, 140, 70 }, { 255, 122, 60 }, { 255, 156, 90 }, { 240, 112, 76 }, { 255, 166, 96 } };
            var c = morning ? dawn : dusk;
            int v = ((version % 5) + 5) % 5;
            r = c[v, 0];
            g = c[v, 1];
            b = c[v, 2];
        }

        /// <summary>The moon's colour on the person in a version: the proposals page's (140, 170, 255) and four near it.</summary>
        public static void MoonColour(int version, out byte r, out byte g, out byte b)
        {
            byte[,] c = { { 140, 170, 255 }, { 160, 186, 255 }, { 128, 158, 240 }, { 170, 192, 255 }, { 150, 176, 250 } };
            int v = ((version % 5) + 5) % 5;
            r = c[v, 0];
            g = c[v, 1];
            b = c[v, 2];
        }

        /// <summary>Where a light from one side is full, as a share of the person's width in from their edge on that side (the proposals page: 3%).</summary>
        public const float LightFull = 0.03f;

        /// <summary>Where it has faded to nothing, straight from <see cref="LightFull"/> (the proposals page: 40%).</summary>
        public const float LightGone = 0.40f;

        /// <summary>
        /// The person's extent across the picture (RGBA, rows either way): the first and last columns where they are in any row
        /// (alpha from 0.3), as shares of the width. The whole width when nobody is there.
        /// </summary>
        public static void Extent(byte[] rgba, int w, int h, out float left, out float right)
        {
            left = 0f;
            right = 1f;
            if (rgba == null || w <= 0 || h <= 0 || rgba.Length < w * h * 4) return;
            int lo = w, hi = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < lo; x++)
                    if (rgba[(row + x) * 4 + 3] >= 77)
                    {
                        lo = x;
                        break;
                    }
                for (int x = w - 1; x > hi; x--)
                    if (rgba[(row + x) * 4 + 3] >= 77)
                    {
                        hi = x;
                        break;
                    }
            }
            if (hi < lo) return;
            left = lo / (float)w;
            right = (hi + 1) / (float)w;
        }

        /// <summary>
        /// How much of a light from one side reaches the column at <paramref name="u"/> (a share of the picture's width), for a
        /// person from <paramref name="left"/> to <paramref name="right"/>: full near their edge on that side, fading straight to
        /// nothing 40% of the way across them, as the proposals page lit them (its gradient from 5% to 40% of the picture, the
        /// sketch's person filling it).
        /// </summary>
        public static float Across(float u, float left, float right, bool fromLeft)
        {
            float span = Math.Max(1e-4f, right - left);
            float d = fromLeft ? (u - left) / span : (right - u) / span;
            return Math.Max(0f, Math.Min(1f, (LightGone - d) / (LightGone - LightFull)));
        }

        /// <summary>
        /// The picture <paramref name="w"/> by <paramref name="h"/> (RGBA) as lit by a light from one side at its full strength
        /// <paramref name="k"/> in the colour <paramref name="r"/>, <paramref name="g"/>, <paramref name="b"/>: each pixel its
        /// own colour with the light's added (as light adds, kept within white), its alpha the picture's times how much of the
        /// light reaches its column (<see cref="Across"/>). Laid over the picture at a strength (the GUI's alpha) it adds that
        /// much of the light where the light reaches and leaves the rest as it was: the proposals page's light (drawn there
        /// with 'lighter'), made with the game's own alpha blending.
        /// </summary>
        public static byte[] Lit(byte[] rgba, int w, int h, float left, float right, bool fromLeft, byte r, byte g, byte b, float k)
        {
            if (rgba == null || w <= 0 || h <= 0 || rgba.Length < w * h * 4) return null;
            var reach = new float[w];
            for (int x = 0; x < w; x++) reach[x] = Across((x + 0.5f) / w, left, right, fromLeft);
            int ar = (int)Math.Round(r * k), ag = (int)Math.Round(g * k), ab = (int)Math.Round(b * k);
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                int alpha = (int)Math.Round(rgba[i + 3] * reach[x]);
                if (alpha <= 0) continue;
                px[i] = (byte)Math.Min(255, rgba[i] + ar);
                px[i + 1] = (byte)Math.Min(255, rgba[i + 1] + ag);
                px[i + 2] = (byte)Math.Min(255, rgba[i + 2] + ab);
                px[i + 3] = (byte)alpha;
            }
            return px;
        }

        // ---------------- A lamp's light ----------------

        /// <summary>
        /// A lamp's light at its full strength on the person, beside it (the options page's lamp at their side: 0.4 of its colour,
        /// a little more here as the light fades across them sooner than the page's gradient).
        /// </summary>
        public const float LampLight = 0.45f;

        /// <summary>Lamps all round or overhead: their light on the top of the head and the shoulders (the options page's: about 0.38).</summary>
        public const float LampAbove = 0.4f;

        /// <summary>How far down the person a light from above reaches before it is gone, as a share of their height (the options page's: just past the shoulders).</summary>
        public const float AboveReach = 0.5f;

        /// <summary>
        /// The picture <paramref name="w"/> by <paramref name="h"/> (RGBA, rows from the foot) as lit from above in a colour at a
        /// strength <paramref name="k"/>: each pixel its own colour with the light's added, its alpha the picture's times how much
        /// of the light reaches its row, full at the top of the person (the first row from the top they fill) and gone
        /// <see cref="AboveReach"/> of their height below it. Laid over the picture at a strength, as <see cref="Lit"/>.
        /// </summary>
        public static byte[] LitAbove(byte[] rgba, int w, int h, byte r, byte g, byte b, float k)
        {
            if (rgba == null || w <= 0 || h <= 0 || rgba.Length < w * h * 4) return null;
            int top = -1, foot = 0;
            for (int y = h - 1; y >= 0 && top < 0; y--)
                for (int x = 0; x < w; x++)
                    if (rgba[(y * w + x) * 4 + 3] >= 77)
                    {
                        top = y;
                        break;
                    }
            if (top < 0) return null;
            float reach = Math.Max(1f, AboveReach * (top - foot + 1));
            int ar = (int)Math.Round(r * k), ag = (int)Math.Round(g * k), ab = (int)Math.Round(b * k);
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                float down = top - y;
                float here = down <= 0f ? 1f : Math.Max(0f, 1f - down / reach);
                if (here <= 0f) continue;
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    int alpha = (int)Math.Round(rgba[i + 3] * here);
                    if (alpha <= 0) continue;
                    px[i] = (byte)Math.Min(255, rgba[i] + ar);
                    px[i + 1] = (byte)Math.Min(255, rgba[i + 1] + ag);
                    px[i + 2] = (byte)Math.Min(255, rgba[i + 2] + ab);
                    px[i + 3] = (byte)alpha;
                }
            }
            return px;
        }

        // ---------------- The dark ----------------

        /// <summary>How much the dark parts are taken down more than the light ones (the options page: the picture multiplied by itself at 0.55).</summary>
        public const float DarkCurve = 0.55f;

        /// <summary>How much colour the dark takes away (the options page: a quarter).</summary>
        public const float DarkGrey = 0.25f;

        /// <summary>What is left of each colour in the dark, a touch of night blue (the options page's (140, 146, 172) of 255).</summary>
        public const byte DarkR = 140, DarkG = 146, DarkB = 172;

        /// <summary>
        /// The picture's own colours in the dark (the options page's "own colours darkened", the player's pick of 6 December
        /// 2026: "I want a darker room at night to replace what is now"): each channel taken down by a curve that lowers the
        /// dark parts most (<see cref="DarkCurve"/>), a quarter of the colour taken away, then what is left of the light in the
        /// night's colour (<see cref="DarkR"/>, <see cref="DarkG"/>, <see cref="DarkB"/>). Its alpha is the picture's. Laid over
        /// the picture at a strength it darkens the person that much and nothing else: no paint, so nothing turns grey.
        /// </summary>
        public static byte[] Dark(byte[] rgba, int w, int h)
        {
            if (rgba == null || w <= 0 || h <= 0 || rgba.Length < w * h * 4) return null;
            var px = new byte[w * h * 4];
            for (int i = 0; i < w * h * 4; i += 4)
            {
                byte alpha = rgba[i + 3];
                if (alpha == 0) continue;
                DarkColour(rgba[i], rgba[i + 1], rgba[i + 2], out px[i], out px[i + 1], out px[i + 2]);
                px[i + 3] = alpha;
            }
            return px;
        }

        /// <summary>One colour in the dark, as <see cref="Dark"/> takes it down.</summary>
        public static void DarkColour(byte r, byte g, byte b, out byte dr, out byte dg, out byte db)
        {
            float Curve(byte c)
            {
                float v = c / 255f;
                return (1f - DarkCurve) * v + DarkCurve * v * v;
            }
            float cr = Curve(r), cg = Curve(g), cb = Curve(b);
            float luma = 0.3f * cr + 0.59f * cg + 0.11f * cb;
            cr += (luma - cr) * DarkGrey;
            cg += (luma - cg) * DarkGrey;
            cb += (luma - cb) * DarkGrey;
            dr = Byte(cr * DarkR / 255f);
            dg = Byte(cg * DarkG / 255f);
            db = Byte(cb * DarkB / 255f);
        }

        // ---------------- Sickness on the skin ----------------

        /// <summary>How an illness shows on the skin: pale, flushed with fever, or pale and cold with chills.</summary>
        public const int SkinPale = 0, SkinFever = 1, SkinChills = 2;

        /// <summary>How much farther round the head than its oval the skin is looked for (the neck and the ears).</summary>
        public const float SkinRound = 1.35f;

        /// <summary>
        /// The colour of the skin in the picture: the most common colour in the middle of the head's oval (where the face is),
        /// leaving out the darkest (hair, brows, the eyes' pupils) and near white (the eyes' whites, shine), averaged over that
        /// colour and those close to it. False where too little of the middle is the person (a helmet's visor, a picture
        /// without a clear face).
        /// </summary>
        public static bool SkinRef(byte[] rgba, int w, int h, float headU, float headV, float headShare, out byte r, out byte g, out byte b)
        {
            r = g = b = 0;
            if (rgba == null || w <= 0 || h <= 0 || rgba.Length < w * h * 4) return false;
            HeadOval(w, h, headU, headV, headShare, out float cx, out float cy, out float rx, out float ry);
            var bins = new int[4096];
            int x0 = Math.Max(0, (int)(cx - rx * 0.5f)), x1 = Math.Min(w - 1, (int)(cx + rx * 0.5f));
            // The middle of the oval, a little below its centre (the face rather than the hair over it).
            float my = cy - ry * 0.1f;
            int y0 = Math.Max(0, (int)(my - ry * 0.45f)), y1 = Math.Min(h - 1, (int)(my + ry * 0.45f));
            int seen = 0;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = (y * w + x) * 4;
                if (rgba[i + 3] < 200) continue;
                int cr = rgba[i], cg = rgba[i + 1], cb = rgba[i + 2];
                int lum = (3 * cr + 6 * cg + cb) / 10;
                if (lum < 40 || cr > 245 && cg > 245 && cb > 245) continue;
                bins[(cr >> 4) << 8 | (cg >> 4) << 4 | cb >> 4]++;
                seen++;
            }
            if (seen < 24) return false;
            int best = 0;
            for (int i = 1; i < bins.Length; i++)
                if (bins[i] > bins[best]) best = i;
            int br = best >> 8, bg = best >> 4 & 15, bb = best & 15;
            long sr = 0, sg = 0, sb = 0, n = 0;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = (y * w + x) * 4;
                if (rgba[i + 3] < 200) continue;
                int cr = rgba[i], cg = rgba[i + 1], cb = rgba[i + 2];
                if (Math.Abs((cr >> 4) - br) > 1 || Math.Abs((cg >> 4) - bg) > 1 || Math.Abs((cb >> 4) - bb) > 1) continue;
                sr += cr;
                sg += cg;
                sb += cb;
                n++;
            }
            if (n == 0) return false;
            r = (byte)(sr / n);
            g = (byte)(sg / n);
            b = (byte)(sb / n);
            return true;
        }

        /// <summary>
        /// How much a colour is the skin's (0 to 1): close to it in hue and how strong its colour is (the shares of red and green
        /// in it, which the light and shadow on a face change little), and neither far darker nor far lighter.
        /// </summary>
        public static float SkinWeight(int r, int g, int b, int sr, int sg, int sb)
        {
            float sum = r + g + b + 1f, ssum = sr + sg + sb + 1f;
            float dr = r / sum - sr / ssum, dg = g / sum - sg / ssum;
            float d = (float)Math.Sqrt(dr * dr + dg * dg);
            float lum = 0.3f * r + 0.59f * g + 0.11f * b + 1f, slum = 0.3f * sr + 0.59f * sg + 0.11f * sb + 1f;
            float ratio = lum / slum;
            return (1f - Smooth(0.025f, 0.06f, d)) * Smooth(0.25f, 0.4f, ratio) * (1f - Smooth(1.6f, 2.1f, ratio));
        }

        /// <summary>One colour of the skin as an illness shows on it: paler (half its colour gone, toward an ashen pale), flushed toward a feverish red, or pale and cold.</summary>
        public static void SkinColour(int look, byte r, byte g, byte b, out byte sr, out byte sg, out byte sb)
        {
            float cr = r, cg = g, cb = b;
            if (look == SkinFever)
            {
                cr += (226f - cr) * 0.32f;
                cg += (112f - cg) * 0.32f;
                cb += (92f - cb) * 0.32f;
            }
            else
            {
                float luma = 0.3f * cr + 0.59f * cg + 0.11f * cb;
                cr += (luma - cr) * 0.55f;
                cg += (luma - cg) * 0.55f;
                cb += (luma - cb) * 0.55f;
                bool cold = look == SkinChills;
                cr += ((cold ? 214f : 226f) - cr) * 0.3f;
                cg += ((cold ? 218f : 218f) - cg) * 0.3f;
                cb += ((cold ? 222f : 196f) - cb) * 0.3f;
            }
            sr = Byte(cr / 255f);
            sg = Byte(cg / 255f);
            sb = Byte(cb / 255f);
        }

        /// <summary>
        /// The person's skin as an illness shows on it (the options page's pale skin, fever and chills, the player's pick of 6
        /// December 2026: "I don't want the green thickness effect anymore"): only the pixels of the skin's own colour
        /// (<see cref="SkinRef"/>, <see cref="SkinWeight"/>) within <see cref="SkinRound"/> of the head's oval, changed by
        /// <see cref="SkinColour"/>; everything else clear, so hair, clothes and the backdrop stay as they are. Null where the
        /// skin can't be told.
        /// </summary>
        public static byte[] Skin(byte[] rgba, int w, int h, float headU, float headV, float headShare, int look)
        {
            if (!SkinRef(rgba, w, h, headU, headV, headShare, out byte kr, out byte kg, out byte kb)) return null;
            HeadOval(w, h, headU, headV, headShare, out float cx, out float cy, out float rx, out float ry);
            rx *= SkinRound;
            ry *= SkinRound;
            var px = new byte[w * h * 4];
            int x0 = Math.Max(0, (int)(cx - rx)), x1 = Math.Min(w - 1, (int)(cx + rx)), y0 = Math.Max(0, (int)(cy - ry)), y1 = Math.Min(h - 1, (int)(cy + ry));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = (y * w + x) * 4;
                byte alpha = rgba[i + 3];
                if (alpha == 0) continue;
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float round = 1f - Smooth(0.75f, 1f, (float)Math.Sqrt(dx * dx + dy * dy));
                if (round <= 0f) continue;
                float weight = round * SkinWeight(rgba[i], rgba[i + 1], rgba[i + 2], kr, kg, kb);
                if (weight <= 0.01f) continue;
                SkinColour(look, rgba[i], rgba[i + 1], rgba[i + 2], out px[i], out px[i + 1], out px[i + 2]);
                px[i + 3] = (byte)Math.Round(alpha * weight);
            }
            return px;
        }

        /// <summary>The head's oval in the picture's pixels (rows from the foot), from its layout, as <see cref="Head"/> draws it.</summary>
        private static void HeadOval(int w, int h, float headU, float headV, float headShare, out float cx, out float cy, out float rx, out float ry)
        {
            if (!(headShare > 0.02f) || headShare > 1f || float.IsNaN(headU) || float.IsNaN(headV))
            {
                headU = 0.5f;
                headV = 0.3f;
                headShare = 0.3f;
            }
            cx = headU * w;
            cy = (1f - headV) * h;
            rx = Math.Max(2f, PortraitLifeMath.HeadReachX * headShare * h);
            ry = Math.Max(2f, PortraitLifeMath.HeadReachY * headShare * h);
        }

        private static byte Byte(float share) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(share * 255f)));

        private static float Smooth(float lo, float hi, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - lo) / (hi - lo)));
            return t * t * (3f - 2f * t);
        }
    }
}
