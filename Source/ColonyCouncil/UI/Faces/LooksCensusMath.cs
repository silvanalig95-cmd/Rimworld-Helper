using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ColonyCouncil
{
    /// <summary>
    /// The looks census's rules, free of game types so Tools/Tests try them (<see cref="LooksCensus"/> runs it): what it
    /// counts and the file it writes (looks-census.csv in the library folder: one line for each kind, sex, thing counted
    /// and value, with how many of the kind and sex had it), the contact sheets' grid (looks-sheets: every hairstyle's,
    /// beard's, head's and tattoo's own texture in a cell, labelled with its def name in a small pixel font, and their
    /// index.csv), and the pixels the sheets are drawn with.
    /// The player, 5 December 2026 (docs/HANDOFF.md, "the looks catalogue"): "And looks catalog, yes, please. Go ahead."
    /// Tools/PortraitArt/looks_census.py reads both files back into the catalogue's tables.
    /// </summary>
    public static class LooksCensusMath
    {
        public const string CensusFile = "looks-census.csv", SheetsFolder = "looks-sheets", IndexFile = "index.csv";

        /// <summary>The value written where a person has none (no beard def, no gene that sets it).</summary>
        public const string None = "none";

        /// <summary>How many grown-ups of each kind are made: half men, half women where the kind has both.</summary>
        public const int PerKind = 200;

        /// <summary>How long a frame may spend making people or drawing pictures, in milliseconds.</summary>
        public const double FrameBudgetMs = 12.0;

        /// <summary>A kind that fails this many times running is left with what it has.</summary>
        public const int FailsInARow = 8;

        public static readonly string[] Columns = { "kind", "race", "sex", "what", "value", "count", "of" };

        /// <summary>What is counted of each person: their style items and body (def names), the genes that set their colours, and the colours' record words.</summary>
        public static readonly string[] Whats =
            { "hair", "beard", "head", "body", "faceTattoo", "bodyTattoo", "hairGene", "hairColour", "skinGene", "skinOverride", "skinColour", "eyeGene" };

        public static readonly string[] IndexColumns = { "sheet", "cell", "what", "defName", "mod", "label", "word", "measured", "texture" };

        /// <summary>The sheets' kinds, in the order they are drawn: hairstyles, beards, heads, tattoos.</summary>
        public static readonly string[] SheetWhats = { "hair", "beard", "head", "tattoo" };

        /// <summary>The person made next is a man (the kinds with both sexes take turns).</summary>
        public static bool MaleNext(int made) => made % 2 == 0;

        // ---------------- Counting ----------------

        /// <summary>The counts of one census: per kind and sex, how many were made and how many had each value of each thing.</summary>
        public sealed class Tally
        {
            private readonly Dictionary<string, string> races = new Dictionary<string, string>();
            private readonly Dictionary<(string kind, string sex), int> made = new Dictionary<(string, string), int>();
            private readonly Dictionary<(string kind, string sex, string what, string value), int> counts = new Dictionary<(string, string, string, string), int>();
            private readonly Dictionary<string, int> failed = new Dictionary<string, int>();
            private readonly List<string> order = new List<string>();

            public int People { get; private set; }
            public int Failures { get; private set; }

            public void Person(string kind, string race, string sex)
            {
                if (!races.ContainsKey(kind))
                {
                    races[kind] = race ?? "";
                    order.Add(kind);
                }
                made.TryGetValue((kind, sex), out int n);
                made[(kind, sex)] = n + 1;
                People++;
            }

            public void Add(string kind, string sex, string what, string value)
            {
                var key = (kind, sex, what, string.IsNullOrEmpty(value) ? None : value);
                counts.TryGetValue(key, out int n);
                counts[key] = n + 1;
            }

            public void Failed(string kind, string race)
            {
                if (!races.ContainsKey(kind))
                {
                    races[kind] = race ?? "";
                    order.Add(kind);
                }
                failed.TryGetValue(kind, out int n);
                failed[kind] = n + 1;
                Failures++;
            }

            public int Made(string kind, string sex) => made.TryGetValue((kind, sex), out int n) ? n : 0;

            public int Count(string kind, string sex, string what, string value) => counts.TryGetValue((kind, sex, what, value), out int n) ? n : 0;

            public int FailedOf(string kind) => failed.TryGetValue(kind, out int n) ? n : 0;

            /// <summary>The file: a run line first (the date and what was made), then each kind in the order counted, its sexes, the people made, the failures, and each thing's values most common first.</summary>
            public string Csv(string run)
            {
                var sb = new StringBuilder();
                sb.Append(string.Join(",", Columns)).Append("\r\n");
                Line(sb, "*", "", "", "run", run, People, People + Failures);
                foreach (var kind in order)
                {
                    string race = races[kind];
                    foreach (var sex in new[] { "male", "female", "none" })
                    {
                        int of = Made(kind, sex);
                        if (of == 0) continue;
                        Line(sb, kind, race, sex, "pawns", "", of, of);
                        foreach (var what in Whats)
                            foreach (var kv in counts.Where(c => c.Key.kind == kind && c.Key.sex == sex && c.Key.what == what)
                                         .OrderByDescending(c => c.Value).ThenBy(c => c.Key.value, StringComparer.Ordinal))
                                Line(sb, kind, race, sex, what, kv.Key.value, kv.Value, of);
                    }
                    if (FailedOf(kind) > 0) Line(sb, kind, race, "", "failed", "", FailedOf(kind), FailedOf(kind));
                }
                return sb.ToString();
            }

            private static void Line(StringBuilder sb, string kind, string race, string sex, string what, string value, int count, int of)
            {
                sb.Append(Quote(kind)).Append(',').Append(Quote(race)).Append(',').Append(Quote(sex)).Append(',').Append(Quote(what)).Append(',')
                    .Append(Quote(value)).Append(',').Append(count.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(of.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            }
        }

        /// <summary>A CSV cell: quoted where it holds a comma, a quote or a line break (as deleted.csv's).</summary>
        public static string Quote(string v) => PortraitDeleteMath.Quote(v, ',');

        /// <summary>
        /// An error in a few words for the census's window: its message, and its kind where the message alone says too little
        /// (an index out of range or a missing object says nothing of where).
        /// </summary>
        public static string Why(string type, string message)
        {
            message = (message ?? "").Trim();
            if (string.IsNullOrEmpty(type)) return message;
            if (message.Length == 0) return type;
            return type == "IOException" || type == "UnauthorizedAccessException" ? message : type + ": " + message;
        }

        /// <summary>One line of the sheets' index.</summary>
        public static string IndexLine(string sheet, int cell, string what, string defName, string mod, string label, string word, string measured, string texture) =>
            string.Join(",", new[] { sheet, cell.ToString(CultureInfo.InvariantCulture), what, defName, mod, label, word, measured, texture }.Select(Quote));

        // ---------------- The contact sheets ----------------

        /// <summary>A cell's picture square, the label band under it, and the sheet's grid.</summary>
        public const int Picture = 144, Pad = 8, LabelH = 30, Cols = 8, Rows = 6;

        public const int CellW = Picture + 2 * Pad, CellH = Picture + Pad + LabelH;

        public static int PerSheet => Cols * Rows;

        /// <summary>
        /// The tints a pale mask is drawn in on the sheets, red, green and blue from 0 to 1, as the game colours them when
        /// it draws a person: a fair skin under hair, beards and tattoos and on the heads, a mid brown for hair and beards,
        /// a dark ink for tattoos; a picture in its own colours untinted.
        /// </summary>
        public static readonly float[] SkinTint = { 0.93f, 0.8f, 0.68f }, HairTint = { 0.45f, 0.31f, 0.2f }, InkTint = { 0.3f, 0.26f, 0.26f }, NoTint = { 1f, 1f, 1f };

        public static int SheetW => Cols * CellW;

        public static int SheetH => Rows * CellH;

        public static int SheetsFor(int items) => items <= 0 ? 0 : (items + PerSheet - 1) / PerSheet;

        /// <summary>Where the <paramref name="i"/>-th item of a kind goes: its sheet, its cell on it (from 1, by rows), and the cell's corner from the sheet's top left.</summary>
        public static void Place(int i, out int sheet, out int cell, out int x, out int yTop)
        {
            sheet = i / PerSheet;
            int at = i % PerSheet;
            cell = at + 1;
            x = at % Cols * CellW;
            yTop = at / Cols * CellH;
        }

        public static string SheetName(string what, int sheet) => what + "-" + (sheet + 1).ToString("00", CultureInfo.InvariantCulture) + ".png";

        /// <summary>A sheet this census wrote (and only those): removed before a new census writes its own, so none is left over from a longer run.</summary>
        public static bool IsSheetFile(string fileName) =>
            fileName != null && Regex.IsMatch(fileName, @"^(hair|beard|head|tattoo)-\d{2,3}\.png$", RegexOptions.IgnoreCase);

        // ---------------- The pixel font ----------------

        /// <summary>A glyph's size in pixels at scale 1, and the space after it.</summary>
        public const int GlyphW = 5, GlyphH = 7, Advance = 6;

        private const string FontChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_-. ()#?~/:+,'=";

        // Each glyph's seven rows of five, the top row in the highest bits.
        private static readonly long[] FontBits =
        {
            0x3A33AE62E, 0x11842108E, 0x3A211111F, 0x7C441062E, 0x08CA97C42, 0x7E1E0862E, 0x1910F462E, 0x7C2222108, 0x3A317462E, 0x3A317844C,
            0x3A31FC631, 0x7A31F463E, 0x3A308422E, 0x72518C65C, 0x7E10F421F, 0x7E10F4210, 0x3A30BC62F, 0x4631FC631, 0x38842108E, 0x1C4210A4C,
            0x4654C5251, 0x42108421F, 0x4775AC631, 0x4639ACE31, 0x3A318C62E, 0x7A31F4210, 0x3A318D64D, 0x7A31F5251, 0x3E107043E, 0x7C8421084,
            0x46318C62E, 0x46318C544, 0x4631AD6AA, 0x462A22A31, 0x463151084, 0x7C222221F, 0x000E0BE2F, 0x4216CC63E, 0x000E8422E, 0x042D9C62F,
            0x000E8FE0E, 0x1928E2108, 0x01F18BC2E, 0x4216CC631, 0x100C2108E, 0x080610A4C, 0x4212A6292, 0x30842108E, 0x001AAD631, 0x0016CC631,
            0x000E8C62E, 0x001E8FA10, 0x000D9BC21, 0x0016CC210, 0x000E8383E, 0x211C42126, 0x00118C66D, 0x00118C544, 0x00118D6AA, 0x001151151,
            0x00118BC2E, 0x001F1111F, 0x00000001F, 0x0000F8000, 0x00000018C, 0x000000000, 0x088842082, 0x208210888, 0x295F57D4A, 0x3A2111004,
            0x0008A8800, 0x002222200, 0x018C03180, 0x0084F9080, 0x000003088, 0x308800000, 0x001F07C00
        };

        public static bool HasGlyph(char c) => FontChars.IndexOf(c) >= 0;

        /// <summary>Whether a glyph's pixel is drawn (row 0 the top); a character the font lacks is drawn as "?".</summary>
        public static bool Lit(char c, int row, int col)
        {
            if (row < 0 || row >= GlyphH || col < 0 || col >= GlyphW) return false;
            int i = FontChars.IndexOf(c);
            if (i < 0) i = FontChars.IndexOf('?');
            return (FontBits[i] >> ((GlyphH - 1 - row) * GlyphW + (GlyphW - 1 - col)) & 1L) != 0;
        }

        public static int TextWidth(string s, int scale) => string.IsNullOrEmpty(s) ? 0 : (s.Length * Advance - 1) * scale;

        /// <summary>
        /// A def name split into at most two lines of <paramref name="perLine"/> characters, at an underscore or a capital
        /// where it can be; what is still too long ends in "~".
        /// </summary>
        public static List<string> LabelLines(string text, int perLine)
        {
            var lines = new List<string>();
            text = text ?? "";
            if (perLine <= 1) return lines;
            if (text.Length <= perLine)
            {
                lines.Add(text);
                return lines;
            }
            int cut = -1;
            for (int i = Math.Min(perLine, text.Length - 1); i > perLine / 2; i--)
                if (text[i] == '_' || text[i] == '-' || char.IsUpper(text[i]) && i > 0 && char.IsLower(text[i - 1]))
                {
                    cut = i;
                    break;
                }
            if (cut < 0) cut = perLine;
            lines.Add(text.Substring(0, cut));
            string rest = text.Substring(cut);
            lines.Add(rest.Length <= perLine ? rest : rest.Substring(0, perLine - 1) + "~");
            return lines;
        }

        // ---------------- Pixels (RGBA bytes, rows from the foot, as the graphics card reads them) ----------------

        private static int At(int w, int h, int x, int yTop) => ((h - 1 - yTop) * w + x) * 4;

        public static void Fill(byte[] px, int w, int h, int x, int yTop, int rw, int rh, byte r, byte g, byte b)
        {
            for (int yy = Math.Max(0, yTop); yy < Math.Min(h, yTop + rh); yy++)
            for (int xx = Math.Max(0, x); xx < Math.Min(w, x + rw); xx++)
            {
                int i = At(w, h, xx, yy);
                px[i] = r;
                px[i + 1] = g;
                px[i + 2] = b;
                px[i + 3] = 255;
            }
        }

        /// <summary>A frame one pixel wide round a rectangle.</summary>
        public static void Frame(byte[] px, int w, int h, int x, int yTop, int rw, int rh, byte r, byte g, byte b)
        {
            Fill(px, w, h, x, yTop, rw, 1, r, g, b);
            Fill(px, w, h, x, yTop + rh - 1, rw, 1, r, g, b);
            Fill(px, w, h, x, yTop, 1, rh, r, g, b);
            Fill(px, w, h, x + rw - 1, yTop, 1, rh, r, g, b);
        }

        public static void Letters(byte[] px, int w, int h, int x, int yTop, string s, int scale, byte r, byte g, byte b)
        {
            if (string.IsNullOrEmpty(s) || scale < 1) return;
            for (int i = 0; i < s.Length; i++)
            {
                int gx = x + i * Advance * scale;
                for (int row = 0; row < GlyphH; row++)
                for (int col = 0; col < GlyphW; col++)
                    if (Lit(s[i], row, col))
                        Fill(px, w, h, gx + col * scale, yTop + row * scale, scale, scale, r, g, b);
            }
        }

        /// <summary>
        /// A picture laid over the sheet at a cell's corner: <paramref name="src"/> (<paramref name="sw"/> by <paramref name="sh"/>,
        /// rows from the foot) by its alpha, its colour multiplied by the tint (the game draws hair, heads and skins from
        /// pale masks the same way).
        /// </summary>
        public static void Over(byte[] dst, int dw, int dh, int x, int yTop, byte[] src, int sw, int sh, float tr, float tg, float tb)
        {
            if (src == null || src.Length < sw * sh * 4) return;
            for (int sy = 0; sy < sh; sy++)
            {
                int yy = yTop + (sh - 1 - sy);
                if (yy < 0 || yy >= dh) continue;
                for (int sx = 0; sx < sw; sx++)
                {
                    int xx = x + sx;
                    if (xx < 0 || xx >= dw) continue;
                    int si = (sy * sw + sx) * 4;
                    float a = src[si + 3] / 255f;
                    if (a <= 0f) continue;
                    int di = At(dw, dh, xx, yy);
                    dst[di] = Mix(dst[di], src[si] * tr, a);
                    dst[di + 1] = Mix(dst[di + 1], src[si + 1] * tg, a);
                    dst[di + 2] = Mix(dst[di + 2], src[si + 2] * tb, a);
                    dst[di + 3] = 255;
                }
            }
        }

        private static byte Mix(byte under, float over, float a) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(under * (1f - a) + over * a)));

        /// <summary>
        /// Whether a picture is a pale mask the game colours as it draws (hair, a human head, a skin): fewer than one in ten
        /// of its drawn pixels has a colour of its own. A picture painted in its own colours (an animal's head, a flowering
        /// crown) is shown as it is.
        /// </summary>
        public static bool IsGrey(byte[] px)
        {
            if (px == null) return true;
            int drawn = 0, coloured = 0;
            for (int i = 0; i + 3 < px.Length; i += 4)
            {
                if (px[i + 3] < 64) continue;
                drawn++;
                int hi = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])), lo = Math.Min(px[i], Math.Min(px[i + 1], px[i + 2]));
                if (hi - lo > 24) coloured++;
            }
            return drawn == 0 || coloured * 10 < drawn;
        }

        /// <summary>How much of each row of a picture is drawn, its alpha summed across, the top row first (for <see cref="PortraitLibraryMath.HairFromShape"/>).</summary>
        public static float[] RowsFromTop(byte[] px, int w, int h)
        {
            if (px == null || w <= 0 || h <= 0 || px.Length < w * h * 4) return null;
            var rows = new float[h];
            for (int y = 0; y < h; y++)
            {
                float sum = 0f;
                for (int x = 0; x < w; x++) sum += px[(y * w + x) * 4 + 3] / 255f;
                rows[h - 1 - y] = sum;
            }
            return rows;
        }
    }
}
