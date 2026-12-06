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
    /// index.csv), the sheets of whole bodies and creatures (body-01.png, creature-01.png: which people are drawn, where each
    /// goes, what each cell says), and the pixels the sheets are drawn with.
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

        /// <summary>
        /// The sheets' index: the first nine for every picture; the rest for a person drawn whole and a creature (their sex,
        /// a creature's life stage, a person's skin, build, head and hair, and the pixels a map cell was drawn at), empty on
        /// the other lines.
        /// </summary>
        public static readonly string[] IndexColumns =
        {
            "sheet", "cell", "what", "defName", "mod", "label", "word", "measured", "texture",
            "sex", "stage", "skin", "skinColour", "build", "bodyType", "head", "hair", "hairColour", "scale"
        };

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

            /// <summary>How many different values of a thing the kind and sex had (none counted as one).</summary>
            public int Distinct(string kind, string sex, string what) => counts.Keys.Count(c => c.kind == kind && c.sex == sex && c.what == what);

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

        /// <summary>What the index says of a person drawn whole or a creature (the columns after <c>texture</c>).</summary>
        public sealed class Figure
        {
            public string sex = "", stage = "", skin = "", skinColour = "", build = "", bodyType = "", head = "", hair = "", hairColour = "", scale = "";
        }

        private static readonly Figure NoFigure = new Figure();

        /// <summary>One line of the sheets' index (<paramref name="f"/> for a person drawn whole or a creature, else its columns empty).</summary>
        public static string IndexLine(string sheet, int cell, string what, string defName, string mod, string label, string word, string measured, string texture,
            Figure f = null)
        {
            f = f ?? NoFigure;
            return string.Join(",", new[]
            {
                sheet, cell.ToString(CultureInfo.InvariantCulture), what, defName, mod, label, word, measured, texture,
                f.sex, f.stage, f.skin, f.skinColour, f.build, f.bodyType, f.head, f.hair, f.hairColour, f.scale
            }.Select(Quote));
        }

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
            fileName != null && Regex.IsMatch(fileName, @"^(hair|beard|head|tattoo|body|creature)-\d{2,3}\.png$", RegexOptions.IgnoreCase);

        /// <summary>The sheets' ground, a picture's box and the frames round it (red, green and blue from 0 to 255).</summary>
        public const byte GroundR = 24, GroundG = 26, GroundB = 30, BoxR = 46, BoxG = 49, BoxB = 55, EdgeR = 70, EdgeG = 74, EdgeB = 82;

        /// <summary>The words' inks: a name bright, what is said of it quieter, and the red of a crossed frame where nothing could be drawn.</summary>
        public const byte InkR = 236, InkG = 232, InkB = 222, QuietR = 160, QuietG = 168, QuietB = 150, CrossR = 150, CrossG = 70, CrossB = 60;

        // ---------------- The whole bodies and the creatures ----------------
        // The player, 6 December 2026 (docs/HANDOFF.md, "the kinds' whole bodies drawn on sheets"): "Running bodies on
        // sheets. So yeah, please go ahead and set it up so that I can export any kind of image that you need that would
        // enhance the image generation process, please."

        /// <summary>The index's <c>what</c> for a person drawn whole and for a creature, and their sheets' names (body-01.png, creature-01.png).</summary>
        public const string BodyWhat = "body", CreatureWhat = "creature";

        /// <summary>
        /// How many of each kind and sex are drawn whole, and how many may be made to find them: from <see cref="SpreadRelax"/>
        /// made one bringing a new skin or build will do, from <see cref="SpreadTries"/> anyone.
        /// </summary>
        public const int FiguresPer = 4, SpreadRelax = 6, SpreadTries = 12;

        /// <summary>The most people made for one kind and sex before it is left with those drawn.</summary>
        public static int MostTries => SpreadTries + FiguresPer;

        /// <summary>
        /// Whether the person just made is drawn (the census makes them one by one and draws four of each kind and sex,
        /// spread over their skins and builds): the first always; then one who brings what is still missing, a skin word
        /// not drawn yet while the census saw more (<paramref name="skins"/>, how many it saw of the kind and sex) and a
        /// build likewise (<paramref name="builds"/>), in a pairing of skin and build not drawn yet while more are possible;
        /// where the kind has one skin and one build, anyone. After <see cref="SpreadRelax"/> tries one new skin, build or
        /// pairing will do; after <see cref="SpreadTries"/>, anyone.
        /// </summary>
        public static bool Takes(IList<(string skin, string build)> chosen, string skin, string build, int tries, int skins, int builds)
        {
            if (chosen == null || chosen.Count >= FiguresPer) return false;
            if (chosen.Count == 0) return true;
            skin = skin ?? "";
            build = build ?? "";
            bool newSkin = chosen.All(c => c.skin != skin), newBuild = chosen.All(c => c.build != build);
            bool newPair = chosen.All(c => c.skin != skin || c.build != build);
            bool skinsLeft = chosen.Select(c => c.skin).Distinct().Count() < Math.Max(1, skins);
            bool buildsLeft = chosen.Select(c => c.build).Distinct().Count() < Math.Max(1, builds);
            bool pairsLeft = chosen.Distinct().Count() < Math.Max(1, skins) * Math.Max(1, builds);
            if ((newSkin || !skinsLeft) && (newBuild || !buildsLeft) && (newPair || !pairsLeft)) return true;
            if (tries >= SpreadRelax && (newSkin && skinsLeft || newBuild && buildsLeft || newPair)) return true;
            return tries >= SpreadTries;
        }

        /// <summary>
        /// A kind's body sheet: its sexes one after the other, each four people two to a row, as wide as the other sheets.
        /// A cell: the face (<see cref="FaceBox"/> square) at the left, then four figures (<see cref="FigW"/> by
        /// <see cref="FigH"/>), then three lines of words under them.
        /// </summary>
        public const int BodyCols = 2, BodyCellW = 640, BodyCellH = 240, FaceBox = 196, FigW = 98, FigH = 196, FigGap = 6, FigLeft = Pad + FaceBox + 10;

        /// <summary>
        /// The figures' size on the sheets, in pixels a map cell: the game's own textures' (a person's 128-pixel textures on
        /// the 1.5-cell mesh they are drawn on), so a figure shows what its textures hold, no more and no less.
        /// </summary>
        public const float FigPerUnit = 128f / 1.5f;

        /// <summary>The room a figure is first drawn in, in map cells (a tall race or a long tail widens it), and how far up its middle is from the pawn's.</summary>
        public const float FigViewW = 2.8f, FigViewH = 3.2f, FigCamZ = 0.15f;

        /// <summary>The largest picture the game is asked to draw for one figure, in pixels a side (a giant is drawn with fewer pixels a cell).</summary>
        public const int MostCanvas = 1600;

        /// <summary>How much larger a figure is drawn than it is shown (shrunk on the processor, each pixel the average of those it covers).</summary>
        public const int Supersample = 2;

        public static int BodySheetW => BodyCols * BodyCellW;

        public static int BodySheetH(int sexes) => Math.Max(1, sexes) * (FiguresPer / BodyCols) * BodyCellH;

        /// <summary>Where the <paramref name="person"/>-th person of a kind's <paramref name="sex"/>-th sex goes: its cell (from 1, by rows) and the cell's corner.</summary>
        public static void BodyPlace(int sex, int person, out int cell, out int x, out int yTop)
        {
            int at = sex * FiguresPer + person;
            cell = at + 1;
            x = at % BodyCols * BodyCellW;
            yTop = at / BodyCols * BodyCellH;
        }

        /// <summary>A figure's box from its cell's left, left to right: clothed facing south, clothed facing east, bare facing south, bare facing east.</summary>
        public static int FigX(int view) => FigLeft + view * (FigW + FigGap);

        /// <summary>The creature sheets: five creatures a row, six rows, each drawn facing south and east side by side, three lines of words under them.</summary>
        public const int CreatureCols = 5, CreatureRows = 6, CreatureCellW = 256, CreatureCellH = 166, CreatureBox = 118, CreatureGap = 4;

        public static int CreaturesPerSheet => CreatureCols * CreatureRows;

        public static int CreatureSheetW => CreatureCols * CreatureCellW;

        public static int CreatureSheetH => CreatureRows * CreatureCellH;

        /// <summary>Where the <paramref name="i"/>-th creature picture goes: its sheet, its cell (from 1, by rows) and the cell's corner.</summary>
        public static void CreaturePlace(int i, out int sheet, out int cell, out int x, out int yTop)
        {
            sheet = i / CreaturesPerSheet;
            int at = i % CreaturesPerSheet;
            cell = at + 1;
            x = at % CreatureCols * CreatureCellW;
            yTop = at / CreatureCols * CreatureCellH;
        }

        /// <summary>A creature's box from its cell's left: facing south, then facing east.</summary>
        public static int CreatureX(int view) => Pad + view * (CreatureBox + CreatureGap);

        /// <summary>The room a creature is first drawn in: its drawing's size at that age (in map cells) and a margin.</summary>
        public static float CreatureView(float drawW, float drawH)
        {
            float size = Math.Max(drawW, drawH);
            if (!(size > 0.05f && size < 40f)) size = 1.5f;
            return size * 1.2f + 0.4f;
        }

        /// <summary>One picture of a creature: the life stages it stands for (indices into the race's), and its sex (any where the sexes look alike).</summary>
        public sealed class CreatureLook
        {
            public readonly List<int> stages = new List<int>();
            public string sex = "any";
        }

        /// <summary>
        /// A creature's pictures from what the game draws at each life stage (<paramref name="maleKeys"/> and
        /// <paramref name="femaleKeys"/>: the texture and colours of its male and female drawing at that stage, empty where
        /// the game gives none): stages drawn alike are one picture (a baby drawn as a smaller adult shows nothing new), a
        /// stage without a drawing of its own is its own picture, and male and female are drawn apart where the game draws
        /// them differently (a stag's antlers). In the order of the stages, male before female.
        /// </summary>
        public static List<CreatureLook> CreatureLooks(IList<string> maleKeys, IList<string> femaleKeys, bool hasGenders)
        {
            var looks = new List<CreatureLook>();
            int n = maleKeys?.Count ?? 0;
            var groups = new List<(string m, string f, List<int> stages)>();
            for (int i = 0; i < n; i++)
            {
                string m = maleKeys[i] ?? "";
                string f = hasGenders && femaleKeys != null && i < femaleKeys.Count && !string.IsNullOrEmpty(femaleKeys[i]) ? femaleKeys[i] : m;
                int at = m.Length == 0 ? -1 : groups.FindIndex(g => g.m == m && g.f == f);
                if (at < 0) groups.Add((m, f, new List<int> { i }));
                else groups[at].stages.Add(i);
            }
            foreach (var g in groups)
            {
                if (hasGenders && g.m != g.f)
                    foreach (var sex in new[] { "male", "female" })
                    {
                        var l = new CreatureLook { sex = sex };
                        l.stages.AddRange(g.stages);
                        looks.Add(l);
                    }
                else
                {
                    var l = new CreatureLook();
                    l.stages.AddRange(g.stages);
                    looks.Add(l);
                }
            }
            if (looks.Count == 0) looks.Add(new CreatureLook { stages = { 0 } });
            return looks;
        }

        /// <summary>
        /// The age a creature is made at to be in a life stage (the race's stages' first ages, in years, youngest first): the
        /// middle of the stage, or a little past the start of the last.
        /// </summary>
        public static float StageAge(IList<float> minAges, int stage)
        {
            if (minAges == null || minAges.Count == 0) return 1f;
            stage = Math.Max(0, Math.Min(minAges.Count - 1, stage));
            float from = Math.Max(0f, minAges[stage]);
            if (stage + 1 < minAges.Count && minAges[stage + 1] > from) return (from + minAges[stage + 1]) / 2f;
            return from + Math.Max(0.25f, from * 0.25f);
        }

        /// <summary>A share of a picture's size that fits it in a box (<paramref name="most"/> at the most).</summary>
        public static float Fit(float w, float h, float boxW, float boxH, float most) =>
            Math.Min(most, Math.Min(boxW / Math.Max(1f, w), boxH / Math.Max(1f, h)));

        /// <summary>The scale column: a figure's pixels a map cell on the sheet, whole.</summary>
        public static string Scale(float perCell) => Math.Max(0, (int)Math.Round(perCell)).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A person's three lines under their figures: the kind's name and its label; their sex, skin and build; their head
        /// and hair. Each cut to <paramref name="perLine"/> characters.
        /// </summary>
        public static List<string> PersonLines(string kind, string label, Figure f, int perLine)
        {
            f = f ?? NoFigure;
            string Join(params string[] parts) => string.Join(", ", parts.Where(s => !string.IsNullOrEmpty(s)));
            string first = string.IsNullOrEmpty(label) || string.Equals(label, kind, StringComparison.OrdinalIgnoreCase) ? kind ?? "" : (kind ?? "") + " - " + label;
            string skin = string.IsNullOrEmpty(f.skin) ? "" : f.skin + " skin" + (string.IsNullOrEmpty(f.skinColour) ? "" : " " + f.skinColour);
            string build = string.IsNullOrEmpty(f.build) ? "" : f.build + " build" + (string.IsNullOrEmpty(f.bodyType) ? "" : " (" + f.bodyType + ")");
            string head = string.IsNullOrEmpty(f.head) ? "" : "head " + f.head;
            string hair = string.IsNullOrEmpty(f.hair) ? "" : "hair " + f.hair + (string.IsNullOrEmpty(f.hairColour) ? "" : " (" + f.hairColour + ")");
            return new List<string> { Clip(first, perLine), Clip(Join(f.sex, skin, build), perLine), Clip(Join(head, hair), perLine) };
        }

        /// <summary>
        /// A creature's three lines under its pictures: its def name (on two lines where it is long), its label, and its
        /// stages and sex (the label and the stages on one line where the name took two).
        /// </summary>
        public static List<string> CreatureLines(string defName, string label, IList<string> stages, string sex, int perLine)
        {
            var lines = LabelLines(defName ?? "", perLine);
            string when = string.Join("/", stages ?? new string[0]);
            string age = sex == "male" || sex == "female" ? (when.Length > 0 ? when + ", " + sex : sex) : when;
            if (lines.Count < 2)
            {
                lines.Add(Clip(label ?? "", perLine));
                lines.Add(Clip(age, perLine));
            }
            else lines.Add(Clip(string.IsNullOrEmpty(label) ? age : label + " - " + age, perLine));
            return lines;
        }

        private static string Clip(string s, int perLine)
        {
            s = s ?? "";
            if (perLine <= 1 || s.Length <= perLine) return s;
            return s.Substring(0, perLine - 1) + "~";
        }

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

        // ---------------- The game's drawing of a whole figure, read back ----------------

        /// <summary>
        /// Whether a pixel of a picture the game drew (at <paramref name="i"/>) is part of the drawing: seen (its alpha) or
        /// unlike the ground it was drawn on (<paramref name="gr"/>, <paramref name="gg"/>, <paramref name="gb"/>).
        /// </summary>
        public static bool Drawn(byte[] px, int i, byte gr, byte gg, byte gb) =>
            px[i + 3] > 10 || Math.Abs(px[i] - gr) + Math.Abs(px[i + 1] - gg) + Math.Abs(px[i + 2] - gb) > 30;

        /// <summary>
        /// The drawn part of a picture the game drew (rows from the foot): its first and last column and its top and foot row
        /// from the picture's top, inclusive. The ground is the picture's top left pixel (a drawing that reaches it touches the
        /// edge and is drawn again in more room). False where nothing is drawn.
        /// </summary>
        public static bool Bounds(byte[] px, int w, int h, out int x0, out int yTop0, out int x1, out int yTop1)
        {
            x0 = yTop0 = x1 = yTop1 = 0;
            if (px == null || w <= 0 || h <= 0 || px.Length < w * h * 4) return false;
            int g = At(w, h, 0, 0);
            byte gr = px[g], gg = px[g + 1], gb = px[g + 2];
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int yy = 0; yy < h; yy++)
            for (int xx = 0; xx < w; xx++)
            {
                if (!Drawn(px, At(w, h, xx, yy), gr, gg, gb)) continue;
                if (xx < minX) minX = xx;
                if (xx > maxX) maxX = xx;
                if (yy < minY) minY = yy;
                if (yy > maxY) maxY = yy;
            }
            if (maxX < 0) return false;
            x0 = minX;
            yTop0 = minY;
            x1 = maxX;
            yTop1 = maxY;
            return true;
        }

        /// <summary>Whether the drawn part reaches the picture's edge (more of it may lie outside).</summary>
        public static bool TouchesEdge(int x0, int yTop0, int x1, int yTop1, int w, int h) => x0 <= 0 || yTop0 <= 0 || x1 >= w - 1 || yTop1 >= h - 1;

        /// <summary>
        /// A picture the game drew made whole on the sheets' box: its ground (as <see cref="Bounds"/> reads it) in the box's
        /// colour, every pixel opaque (the drawing's edges were blended over the ground the camera cleared to).
        /// </summary>
        public static void Flatten(byte[] px, int w, int h, byte r, byte g, byte b)
        {
            if (px == null || w <= 0 || h <= 0 || px.Length < w * h * 4) return;
            int c = At(w, h, 0, 0);
            byte gr = px[c], gg = px[c + 1], gb = px[c + 2];
            for (int i = 0; i + 3 < w * h * 4; i += 4)
            {
                if (!Drawn(px, i, gr, gg, gb))
                {
                    px[i] = r;
                    px[i + 1] = g;
                    px[i + 2] = b;
                }
                px[i + 3] = 255;
            }
        }

        /// <summary>A part of a picture (rows from the foot), <paramref name="cw"/> by <paramref name="ch"/> from (x, yTop) counted from its top left; outside it clear.</summary>
        public static byte[] Cut(byte[] px, int w, int h, int x, int yTop, int cw, int ch)
        {
            var dst = new byte[Math.Max(0, cw) * Math.Max(0, ch) * 4];
            if (px == null || cw <= 0 || ch <= 0) return dst;
            for (int yy = 0; yy < ch; yy++)
            {
                int sy = yTop + yy;
                if (sy < 0 || sy >= h) continue;
                for (int xx = 0; xx < cw; xx++)
                {
                    int sx = x + xx;
                    if (sx < 0 || sx >= w) continue;
                    Array.Copy(px, At(w, h, sx, sy), dst, At(cw, ch, xx, yy), 4);
                }
            }
            return dst;
        }

        /// <summary>A picture (rows from the foot) copied onto the sheet at (x, yTop) as it is, opaque; what falls outside the sheet left out.</summary>
        public static void Paste(byte[] dst, int dw, int dh, int x, int yTop, byte[] src, int sw, int sh)
        {
            if (dst == null || src == null || src.Length < sw * sh * 4) return;
            for (int yy = 0; yy < sh; yy++)
            {
                int dy = yTop + yy;
                if (dy < 0 || dy >= dh) continue;
                for (int xx = 0; xx < sw; xx++)
                {
                    int dx = x + xx;
                    if (dx < 0 || dx >= dw) continue;
                    int si = At(sw, sh, xx, yy), di = At(dw, dh, dx, dy);
                    dst[di] = src[si];
                    dst[di + 1] = src[si + 1];
                    dst[di + 2] = src[si + 2];
                    dst[di + 3] = 255;
                }
            }
        }
    }
}
