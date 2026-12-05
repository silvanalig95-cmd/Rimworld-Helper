using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ColonyCouncil
{
    /// <summary>The looks a new person may be adjusted in towards their picture: only what a picture's record says.</summary>
    public enum AdjustField : byte
    {
        HairColour,
        Hair,
        Beard,
        Build,
        Skin
    }

    /// <summary>What became of one look the picture asked for (a line of adjusted.csv).</summary>
    public enum AdjustResult : byte
    {
        /// <summary>Changed towards the picture.</summary>
        Changed,
        /// <summary>Held back: the game's own spread of that look would tilt (<see cref="PortraitAdjustMath.MayMove"/>).</summary>
        HeldByBalance,
        /// <summary>Held back: their genes fix that look, or no gene the game gives them has it.</summary>
        NotByGenes,
        /// <summary>Held back: the game never gives it to someone like them (their style or faith, their age, their kind, the clothes they wear).</summary>
        NotTheirs,
        /// <summary>A change put back by the player in "About this picture".</summary>
        PutBack
    }

    /// <summary>Why a new person is not adjusted at all, or None where they may be.</summary>
    public enum AdjustSkip : byte
    {
        None,
        /// <summary>A starting colonist from the starting pawns' page.</summary>
        StartingPawn,
        /// <summary>Made or styled by hand, or made after another (a creepjoiner, a mutant, a duplicate, a person whose kind fixes their looks).</summary>
        MadeByHand,
        /// <summary>Not of a kind let in (<see cref="PortraitAdjustMath.LetIn(string, string, bool, AdjustField)"/>): only the kinds that look human, and any other only for a look the player let it in for.</summary>
        NotLetIn,
        /// <summary>Pictured, kept by the world or on a map before: someone met before.</summary>
        SeenBefore,
        /// <summary>No picture fitted them.</summary>
        NoPicture,
        /// <summary>Their picture is pinned to them or chosen by hand.</summary>
        OwnPicture,
        /// <summary>Someone else alive keeps that picture's face: never two alike.</summary>
        SharedFace
    }

    /// <summary>A choice of one look (a hairstyle, a beard, a hair colour or skin gene): its name, whether it is of the word or colour asked for, whether the genes allow it, how often the game gives it to them.</summary>
    public struct AdjustOption
    {
        public string name;
        /// <summary>A hairstyle or beard: its word is the one the picture asks for.</summary>
        public bool fits;
        /// <summary>Their genes allow it (the genes' hair and beard filters, a gene it needs).</summary>
        public bool genes;
        /// <summary>How often the game gives it to them (their style's and faith's weights, their sex and age); 0 never.</summary>
        public float weight;
        /// <summary>A hair colour or skin gene's colour.</summary>
        public PortraitColour colour;
        /// <summary>The grey hair the game gives with age.</summary>
        public bool grey;

        public AdjustOption(string name, bool fits, bool genes, float weight)
        {
            this.name = name;
            this.fits = fits;
            this.genes = genes;
            this.weight = weight;
            colour = default;
            grey = false;
        }

        public AdjustOption(string name, PortraitColour colour, float weight, bool grey = false)
        {
            this.name = name;
            fits = true;
            genes = true;
            this.weight = weight;
            this.colour = colour;
            this.grey = grey;
        }

        public override string ToString() => name;
    }

    /// <summary>One line of adjusted.csv.</summary>
    public sealed class AdjustRow
    {
        public string date = "", pawn = "", name = "", kind = "", sex = "", age = "", field = "", from = "", to = "", picture = "", result = "";
    }

    /// <summary>
    /// A new person adjusted towards the picture chosen for them, in looks only (the player, 5 December 2026: "the pawn is
    /// generated first, the image is chosen for them, but it would be very interesting if then ... the pawn is actually
    /// adjusted to fit the image", and "I really don't want to lose variety"; then "hostile readers should also be changed
    /// ... for the visual aspects that don't really have a bigger gameplay impact"). The game decides who a person is; a
    /// picture may change only how they look, and the spread of each look stays the game's. Without game types, so
    /// Tools/Tests try it:
    /// <list type="bullet">
    /// <item>who: every new person of a kind that looks human at their first arrival on a map (colonists, visitors and
    /// raiders alike; any other kind only for a look the player lets it in for, <see cref="LetIn(string, string, bool, AdjustField)"/>),
    /// never a starting colonist, one made or styled by hand, one pictured or met before, one with a picture of their own,
    /// or one whose face someone else alive keeps (<see cref="Who"/>, <see cref="AfterPick"/>);</item>
    /// <item>the looks: hair colour and skin through their genes, the hairstyle and beard by their words, the build by its
    /// body type, each only as the game itself could have given them (<see cref="StyleFor"/>, <see cref="HairColourFor"/>,
    /// <see cref="SkinFor"/>, <see cref="BodyTypeFor"/>);</item>
    /// <item>the balance: per look and value, what the game gave each new person and what they have after; a change from A
    /// to B only while B stays at or under its share as made and A at or over, within a small slack
    /// (<see cref="MayMove"/>);</item>
    /// <item>the list: library\adjusted.csv (<see cref="Columns"/>, <see cref="Line"/>).</item>
    /// </list>
    /// </summary>
    public static class PortraitAdjustMath
    {
        // ---------------- Words ----------------

        /// <summary>The looks' words, as the settings' chips and adjusted.csv write them.</summary>
        public static readonly string[] FieldWords = { "haircolour", "hair", "beard", "build", "skin" };

        public static string Word(AdjustField f) => FieldWords[(int)f];

        /// <summary>A look by its word (the case and spaces aside), or null.</summary>
        public static AdjustField? FieldOf(string word)
        {
            string w = (word ?? "").Trim().ToLowerInvariant();
            int i = Array.IndexOf(FieldWords, w);
            return i >= 0 ? (AdjustField)i : (AdjustField?)null;
        }

        public static readonly string[] ResultWords = { "changed", "held by the balance", "not allowed by the genes", "not one the game gives them", "put back" };

        public static string Word(AdjustResult r) => ResultWords[(int)r];

        public static string Word(PortraitHairStyle h) => h.ToString().ToLowerInvariant();

        public static string Word(PortraitBeard b) => b.ToString().ToLowerInvariant();

        public static string Word(PortraitBuild b) => b.ToString().ToLowerInvariant();

        // ---------------- The kinds let in ----------------

        /// <summary>
        /// The kinds that aren't human-looking let in for one look each, as (kind, look) pairs (a race's or xenotype's def name,
        /// the case aside): none yet. The player, 5 December 2026, from the Studio's chat: "being respectful and mindful still
        /// of all the different fantasy races ... being aware of the limitations the AI has ... in generating the images for
        /// them and also analyzing them ... so this whole process doesn't ruin ... the fantasy creatures ... or gives them all
        /// human traits and haircuts in the end ... we rather kind of exempt these ... and just change pawns for the ones where
        /// it's more consistently and accurately possible to match". A kind comes in here look by look, and only when the
        /// player says so (a kind for its hair colour alone: <c>("Impid", AdjustField.HairColour)</c>).
        /// </summary>
        public static readonly (string kind, AdjustField field)[] LetInLater = { };

        /// <summary>
        /// Whether a person of this race and xenotype (def names, small letters, as the matcher reads them: <see cref="PortraitLook"/>)
        /// may be adjusted in this look: both their race and their xenotype are of the kinds that look human
        /// (<see cref="PortraitLibraryMath.HumanLookingKinds"/>, the catalogue's humanLooking; the human race and a baseliner
        /// count), or are let in for this look (<paramref name="letIn"/>). Every other kind keeps what the game gave it, in
        /// every look: a fantasy race's record is the list's wish, not a reading of the picture. A xenotype of the player's own
        /// making or a hybrid is no kind of the catalogue, so it is let in only by name.
        /// </summary>
        public static bool LetIn(string race, string xenotype, bool baseliner, AdjustField field, IEnumerable<(string kind, AdjustField field)> letIn)
        {
            bool Kind(string k) => !string.IsNullOrEmpty(k) && (PortraitLibraryMath.HumanLookingKinds.Contains(k)
                                                                || letIn != null && letIn.Any(p => p.field == field && string.Equals(p.kind, k, StringComparison.OrdinalIgnoreCase)));
            bool raceIn = string.Equals(race, "human", StringComparison.OrdinalIgnoreCase) || Kind(race);
            bool xenoIn = baseliner || Kind(xenotype);
            return raceIn && xenoIn;
        }

        /// <summary>As <see cref="LetIn(string, string, bool, AdjustField, IEnumerable{ValueTuple{string, AdjustField}})"/> with the pairs let in today (<see cref="LetInLater"/>).</summary>
        public static bool LetIn(string race, string xenotype, bool baseliner, AdjustField field) => LetIn(race, xenotype, baseliner, field, LetInLater);

        /// <summary>Whether a person of this kind may be adjusted in any look at all.</summary>
        public static bool AnyLetIn(string race, string xenotype, bool baseliner, IEnumerable<(string kind, AdjustField field)> letIn = null)
        {
            var pairs = letIn ?? LetInLater;
            foreach (AdjustField f in Enum.GetValues(typeof(AdjustField)))
                if (LetIn(race, xenotype, baseliner, f, pairs))
                    return true;
            return false;
        }

        // ---------------- Who ----------------

        /// <summary>
        /// Whether a person arriving on a map may be adjusted at all, before their picture is picked: never a starting colonist,
        /// one made or styled by hand, one of a kind not let in for any look, or one pictured, kept by the world or on a map
        /// before. The first reason that holds, or None.
        /// </summary>
        public static AdjustSkip Who(bool startingPawn, bool madeByHand, bool notLetIn, bool seenBefore)
        {
            if (startingPawn) return AdjustSkip.StartingPawn;
            if (madeByHand) return AdjustSkip.MadeByHand;
            if (notLetIn) return AdjustSkip.NotLetIn;
            if (seenBefore) return AdjustSkip.SeenBefore;
            return AdjustSkip.None;
        }

        /// <summary>After their picture is picked: none fitted, it is pinned to them or chosen by hand, or someone else alive keeps its face. Or None.</summary>
        public static AdjustSkip AfterPick(bool hasPicture, bool ownPicture, bool faceKeptByAnotherAlive)
        {
            if (!hasPicture) return AdjustSkip.NoPicture;
            if (ownPicture) return AdjustSkip.OwnPicture;
            if (faceKeptByAnotherAlive) return AdjustSkip.SharedFace;
            return AdjustSkip.None;
        }

        /// <summary>
        /// Whether a look is counted and may be adjusted for this person: a beard for a grown man only, a build for a grown-up
        /// only (a child's and a baby's body are the game's own stages), the rest for everyone.
        /// </summary>
        public static bool Applies(AdjustField f, PortraitSex sex, bool grown) =>
            f == AdjustField.Beard ? sex == PortraitSex.Male && grown : f != AdjustField.Build || grown;

        /// <summary>
        /// The group a look is counted in for the balance: the hairstyle and the build by sex (the game gives women and men
        /// different spreads of both), the rest alone.
        /// </summary>
        public static string Group(AdjustField f, PortraitSex sex) =>
            f == AdjustField.Hair || f == AdjustField.Build ? Word(f) + "/" + PortraitLibraryMath.Word(sex) : Word(f);

        // ---------------- The balance ----------------

        /// <summary>The slack: a share of the group's count, at least one person.</summary>
        public const float SlackShare = 0.02f;

        public const int SlackLeast = 1;

        /// <summary>How far a value's count may stray from its count as made, in a group of <paramref name="total"/> new people.</summary>
        public static int Slack(int total) => Math.Max(SlackLeast, (int)Math.Floor(SlackShare * Math.Max(0, total)));

        /// <summary>
        /// Whether one person may move from value A to value B in a group of <paramref name="total"/> (them counted): B stays at
        /// or under its count as made and A at or over, within the slack. Counts as made and now include this person, made
        /// as A and still A.
        /// </summary>
        public static bool MayMove(int total, int madeFrom, int nowFrom, int madeTo, int nowTo)
        {
            int s = Slack(total);
            return nowTo + 1 <= madeTo + s && nowFrom - 1 >= madeFrom - s;
        }

        private static string Key(string group, string value) => group + "|" + (value ?? "");

        /// <summary>
        /// The balance count, kept in the game's component: per group and value, how many new people the game made with it and
        /// how many have it after the adjusting. The dictionaries are the saved ones.
        /// </summary>
        public sealed class Balance
        {
            public readonly Dictionary<string, int> made, now;

            public Balance(Dictionary<string, int> made, Dictionary<string, int> now)
            {
                this.made = made ?? new Dictionary<string, int>();
                this.now = now ?? new Dictionary<string, int>();
            }

            public int Made(string group, string value) => made.TryGetValue(Key(group, value), out int n) ? n : 0;

            public int Now(string group, string value) => now.TryGetValue(Key(group, value), out int n) ? n : 0;

            /// <summary>How many new people were counted in a group.</summary>
            public int Total(string group)
            {
                string at = group + "|";
                int n = 0;
                foreach (var kv in made)
                    if (kv.Key.StartsWith(at, StringComparison.Ordinal))
                        n += kv.Value;
                return n;
            }

            private static void Add(Dictionary<string, int> d, string key, int by)
            {
                d.TryGetValue(key, out int n);
                n += by;
                if (n > 0) d[key] = n;
                else d.Remove(key);
            }

            /// <summary>A new person counted as the game made them: made and now alike.</summary>
            public void Arrived(string group, string value)
            {
                Add(made, Key(group, value), 1);
                Add(now, Key(group, value), 1);
            }

            /// <summary>Whether one person may move from A to B (<see cref="PortraitAdjustMath.MayMove"/>).</summary>
            public bool MayMove(string group, string from, string to) =>
                from != to && PortraitAdjustMath.MayMove(Total(group), Made(group, from), Now(group, from), Made(group, to), Now(group, to));

            /// <summary>One person moved from A to B (a change, or one put back the other way).</summary>
            public void Moved(string group, string from, string to)
            {
                if (from == to || Now(group, from) <= 0) return;
                Add(now, Key(group, from), -1);
                Add(now, Key(group, to), 1);
            }

            /// <summary>The groups counted, each with its values (made, now), for the log.</summary>
            public string Describe()
            {
                var sb = new StringBuilder();
                foreach (var g in made.Keys.Concat(now.Keys).Select(k => k.Substring(0, k.IndexOf('|'))).Distinct().OrderBy(x => x, StringComparer.Ordinal))
                {
                    sb.Append(g).Append(" (").Append(Total(g)).Append("):");
                    foreach (var v in made.Keys.Concat(now.Keys).Where(k => k.StartsWith(g + "|", StringComparison.Ordinal)).Select(k => k.Substring(g.Length + 1)).Distinct()
                                 .OrderBy(x => x, StringComparer.Ordinal))
                        sb.Append(' ').Append(v).Append(' ').Append(Made(g, v)).Append('/').Append(Now(g, v));
                    sb.Append('\n');
                }
                return sb.ToString();
            }
        }

        // ---------------- A hairstyle or a beard ----------------

        /// <summary>
        /// A hairstyle or beard of the word the picture asks for, as the game itself could have given them: of that word, one
        /// their genes allow, and of those one the game gives them at all (weight above 0: their style's and faith's weights,
        /// their sex and age), chosen by those weights with the person's own seed, so the spread within a word is the game's.
        /// NotTheirs where no style of that word exists or none is given to them, NotByGenes where their genes allow none.
        /// </summary>
        public static AdjustResult StyleFor(IList<AdjustOption> options, uint seed, out int chosen)
        {
            chosen = -1;
            if (options == null) return AdjustResult.NotTheirs;
            var fit = Enumerable.Range(0, options.Count).Where(i => options[i].fits).ToList();
            if (fit.Count == 0) return AdjustResult.NotTheirs;
            var allowed = fit.Where(i => options[i].genes).ToList();
            if (allowed.Count == 0) return AdjustResult.NotByGenes;
            var given = allowed.Where(i => options[i].weight > 0f).OrderBy(i => options[i].name, StringComparer.Ordinal).ToList();
            if (given.Count == 0) return AdjustResult.NotTheirs;
            int at = PickWeighted(given.Select(i => options[i].weight).ToList(), seed);
            chosen = given[at];
            return AdjustResult.Changed;
        }

        /// <summary>One of the weights' indices, each as likely as its weight, by the seed (the same seed, the same pick).</summary>
        public static int PickWeighted(IList<float> weights, uint seed)
        {
            if (weights == null || weights.Count == 0) return -1;
            double sum = 0;
            foreach (var w in weights) sum += Math.Max(0f, w);
            if (sum <= 0) return 0;
            double roll = PortraitLibraryMath.Mix(unchecked((int)seed)) / (double)uint.MaxValue * sum;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= Math.Max(0f, weights[i]);
                if (roll < 0) return i;
            }
            return weights.Count - 1;
        }

        // ---------------- The build ----------------

        /// <summary>The game's body type for a build: slim thin, heavy fat, broad hulk, average the standard body of their sex.</summary>
        public static string BodyTypeFor(PortraitBuild b, PortraitSex sex)
        {
            switch (b)
            {
                case PortraitBuild.Slim:
                    return "Thin";
                case PortraitBuild.Heavy:
                    return "Fat";
                case PortraitBuild.Broad:
                    return "Hulk";
                default:
                    return sex == PortraitSex.Female ? "Female" : "Male";
            }
        }

        // ---------------- The hair's colour ----------------

        /// <summary>The age from which the game greys hair (a rising chance from it), and from which it always does.</summary>
        public const float GreyFrom = 40f, AlwaysGreyFrom = 75f;

        /// <summary>Grey hair only at an age the game greys it, never with a gene that keeps hair from greying.</summary>
        public static bool GreyAllowed(float ageYears, bool neverGrey) => !neverGrey && ageYears > GreyFrom;

        /// <summary>A colour other than grey only where the game may not have greyed them yet (or a gene keeps them from it).</summary>
        public static bool ColouredAllowed(float ageYears, bool neverGrey) => neverGrey || ageYears < AlwaysGreyFrom;

        /// <summary>A hair colour gene's colour this far from the picture's (CIE76) still stands for it; past it the genes don't give that colour.</summary>
        public const float HairReach = 30f;

        /// <summary>A gene's colour is taken only when it is at least this much nearer the picture's than what they have.</summary>
        public const float Nearer = 4f;

        /// <summary>
        /// The hair colour gene for them nearest the picture's colour (<paramref name="wanted"/>), of those the game gives them
        /// (weight above 0, the grey only by age): null where theirs fits already (within the matcher's slack) or none is
        /// clearly nearer; NotByGenes where no gene the game gives them reaches the picture's colour; NotTheirs where only their
        /// age keeps them from one (grey hair too young, or a colour too old to keep).
        /// </summary>
        public static AdjustResult? HairColourFor(PortraitColour now, PortraitColour wanted, IList<AdjustOption> options, float ageYears, bool neverGrey, out int chosen)
        {
            chosen = -1;
            float apart = PortraitLibraryMath.ColourApart(now, wanted);
            if (apart <= PortraitLibraryMath.HairSlack || options == null) return null;
            var near = new List<int>();
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                if (!(o.weight > 0f) && !o.grey) continue;
                float d = PortraitLibraryMath.ColourApart(o.colour, wanted);
                if (d <= HairReach && d + Nearer <= apart) near.Add(i);
            }
            if (near.Count == 0)
            {
                // Something nearer of theirs, only not near enough to the picture: the genes don't give that colour.
                return options.Any(o => (o.weight > 0f || o.grey) && PortraitLibraryMath.ColourApart(o.colour, wanted) <= HairReach) ? (AdjustResult?)null : AdjustResult.NotByGenes;
            }
            var ok = near.Where(i => options[i].grey ? GreyAllowed(ageYears, neverGrey) : ColouredAllowed(ageYears, neverGrey)).ToList();
            if (ok.Count == 0) return AdjustResult.NotTheirs;
            chosen = ok.OrderBy(i => PortraitLibraryMath.ColourApart(options[i].colour, wanted)).ThenBy(i => options[i].name, StringComparer.Ordinal).First();
            return AdjustResult.Changed;
        }

        // ---------------- The skin ----------------

        /// <summary>
        /// The skin gene for them nearest the picture's skin within the matched tone: one the game gives them (weight above 0)
        /// whose colour agrees with both theirs and the picture's (the same tone or the next,
        /// <see cref="PortraitLibraryMath.SkinAgrees"/>), clearly nearer the picture's than theirs. Null where theirs fits
        /// already (within the matcher's slack) or none is nearer.
        /// </summary>
        public static AdjustResult? SkinFor(PortraitColour now, PortraitColour wanted, IList<AdjustOption> options, out int chosen)
        {
            chosen = -1;
            float apart = PortraitLibraryMath.SkinApart(now, wanted);
            if (apart <= PortraitLibraryMath.SkinSlack || options == null) return null;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                if (!(o.weight > 0f)) continue;
                if (!PortraitLibraryMath.SkinAgrees(now, o.colour) || !PortraitLibraryMath.SkinAgrees(wanted, o.colour)) continue;
                float d = PortraitLibraryMath.SkinApart(o.colour, wanted);
                if (d + Nearer > apart) continue;
                if (d < bestD || d == bestD && string.CompareOrdinal(o.name, options[best].name) < 0)
                {
                    best = i;
                    bestD = d;
                }
            }
            if (best < 0) return null;
            chosen = best;
            return AdjustResult.Changed;
        }

        // ---------------- The kept changes ----------------

        /// <summary>The most changes kept for putting back; past it the oldest of a stranger's go first, the colony's own last.</summary>
        public const int MostKept = 1000;

        /// <summary>
        /// Which kept change to let go past the cap (an index, -1 none): the oldest (by its game tick) of someone not of the
        /// colony's own, else the oldest of all.
        /// </summary>
        public static int LetGo(IList<(int tick, bool own)> kept)
        {
            if (kept == null || kept.Count == 0) return -1;
            int best = -1;
            for (int i = 0; i < kept.Count; i++)
            {
                if (best < 0) best = i;
                else if (kept[i].own != kept[best].own ? !kept[i].own : kept[i].tick < kept[best].tick) best = i;
            }
            return best;
        }

        // ---------------- adjusted.csv ----------------

        public const string ListFile = "adjusted.csv";

        /// <summary>adjusted.csv's columns, in the order written.</summary>
        public static readonly string[] Columns = { "date", "pawn", "name", "kind", "sex", "age", "field", "from", "to", "picture", "result" };

        /// <summary>The file's first lines: what it is, in plain words, then the columns.</summary>
        public static readonly string[] Header =
        {
            "# How Rimfolk adjusted new people towards their pictures (the setting \"Adjust new people to their picture\"). One line per look it changed, held back or put back.",
            "# pawn: the person's number in the save. kind: race/xenotype. age: their age band. field: haircolour, hair, beard, build or skin. from and to: what the game gave them and what the picture asked for (a gene, a hairstyle, a beard or a body type by its name; where none was chosen, the picture's word or its colour as #rrggbb). result: changed, held by the balance (the game's own spread of that look would tilt), not allowed by the genes, not one the game gives them (their style or faith, their age, their kind, the clothes they wear), or put back (in About this picture, from and to the other way round)."
        };

        private static string Quote(string v)
        {
            v ??= "";
            return v.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }

        public static string ColumnsLine => string.Join(",", Columns);

        /// <summary>A row as a CSV line, its cells in the columns' order.</summary>
        public static string Line(AdjustRow r) =>
            string.Join(",", new[] { r.date, r.pawn, r.name, r.kind, r.sex, r.age, r.field, r.from, r.to, r.picture, r.result }.Select(Quote));

        /// <summary>
        /// The text to add to adjusted.csv: the header and the columns first where the file is new (or empty), then a line
        /// each.
        /// </summary>
        public static string Append(IEnumerable<AdjustRow> rows, bool fileIsNew)
        {
            var sb = new StringBuilder();
            if (fileIsNew)
            {
                foreach (var h in Header) sb.Append(h).Append("\r\n");
                sb.Append(ColumnsLine).Append("\r\n");
            }
            foreach (var r in rows ?? Enumerable.Empty<AdjustRow>()) sb.Append(Line(r)).Append("\r\n");
            return sb.ToString();
        }

        /// <summary>A colour as #rrggbb (small letters).</summary>
        public static string Hex(PortraitColour c)
        {
            int Ch(float v) => (int)Math.Round(Math.Max(0f, Math.Min(1f, float.IsNaN(v) ? 0f : v)) * 255f);
            return "#" + Ch(c.r).ToString("x2", CultureInfo.InvariantCulture) + Ch(c.g).ToString("x2", CultureInfo.InvariantCulture) + Ch(c.b).ToString("x2", CultureInfo.InvariantCulture);
        }

        /// <summary>A colour from #rrggbb (or rrggbb); false where it isn't one.</summary>
        public static bool FromHex(string text, out PortraitColour c)
        {
            c = default;
            string t = (text ?? "").Trim().TrimStart('#');
            if (t.Length != 6 || !int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return false;
            c = new PortraitColour(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
            return true;
        }
    }
}
