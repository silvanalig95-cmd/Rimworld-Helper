using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>What a hard season is to the colony, for the rites asked and the land's questions: a drought, a long winter, a hot summer, a wet one, a mild one.</summary>
    public enum TiesHard
    {
        None,
        Drought,
        Winter,
        Heat,
        Wet,
        Mild
    }

    /// <summary>
    /// How the colony's believers may read a season's or a year's extreme (docs/design/living-land-ties.md, E1): the gods they
    /// tie it to (the first is whose hand it is in the gods' hidden history; a believer names the one they hold, maybe
    /// another), whether they take it for an anger, a gift or a sign, its tag for the lines, and what it is to the colony.
    /// </summary>
    public readonly struct TiesReading
    {
        public readonly string[] gods;
        public readonly HandKind kind;
        public readonly string tag;
        public readonly TiesHard hard;

        public TiesReading(HandKind kind, string tag, TiesHard hard, params string[] gods)
        {
            this.gods = gods;
            this.kind = kind;
            this.tag = tag;
            this.hard = hard;
        }

        public bool Valid => gods != null && gods.Length > 0 && !string.IsNullOrEmpty(tag);
    }

    /// <summary>The colony's reading of a hard season as a god's temper, kept while it lasts and a few days after (TiesBook).</summary>
    public sealed class TiesSeasonRec
    {
        public int home, god = -1, truth = -1, from, until = -1, year, quadrum;
        public HandKind kind;
        public TiesHard hard;
        public bool severe, answered, asked;
        public string tag = "", label = "", by = "";

        public bool Open(int now) => now >= from && (until < 0 || now <= until);
    }

    /// <summary>A field the colony sows, as the land's questions count it: growing seasons in use, and a rest under way (TiesBook).</summary>
    public sealed class TiesFieldRec
    {
        public int home, zone, seasons;
        /// <summary>The season key (year × 4 + quadrum) the field rests through, -1 when it isn't resting.</summary>
        public int rest = -1;
        public bool fodder, asked;
        /// <summary>The crop the field grew before a rest under fodder, given back when it ends.</summary>
        public string crop = "";
    }

    /// <summary>A believer's rite or offering in a hard season, with its chance of rain (or the cold snap breaking) at the next dawn.</summary>
    public sealed class TiesAnswerRec
    {
        public int home, god = -1, at, chance;
        /// <summary>"rain" in a drought, "cold" in a long winter.</summary>
        public string what = "";
    }

    /// <summary>
    /// The living land's ties (docs/design/living-land-ties.md; the player's picks E1 and E2 of 28 November 2026): the gods in
    /// the seasons and the council's questions about the land. The pure rules, with no game types, so Tools/Tests checks
    /// them: how a season's or a year's extreme is read as a god's temper, how the keeper's reading leans while it lasts and
    /// how near it draws its god, the rain after a rite, how wet the season reads with the climate's own lean, and the
    /// questions' numbers (a field's rest, a lean year's hunt, the water shared, the herd thinned, the crop for a changing
    /// land). The short lines the book saves.
    /// </summary>
    public static class TiesMath
    {
        // ================= E1: the gods in the seasons =================

        /// <summary>
        /// How a season's or a year's extreme may be read as a god's temper (scope Season or Year; once in a lifetime is the
        /// climate's own, Weather/LandClimate.cs). <paramref name="role"/> is the part the season plays in the year (1 spring
        /// to 4 winter). None for an ordinary season.
        /// </summary>
        public static TiesReading ReadingOf(ExtremeScope scope, SeasonKind kind, YearKind year, int role)
        {
            if (scope == ExtremeScope.Year)
            {
                switch (year)
                {
                    case YearKind.NoSummer: return new TiesReading(HandKind.Wrath, "nosummer", TiesHard.Winter, "Selene", "Helios");
                    case YearKind.Drought: return new TiesReading(HandKind.Wrath, "droughtyear", TiesHard.Drought, "Helios", "Murmur");
                    case YearKind.Floods: return new TiesReading(HandKind.Wrath, "floodyear", TiesHard.Wet, "Murmur", "Cirrus");
                }
            }
            if (scope != ExtremeScope.Season) return default;
            switch (kind)
            {
                case SeasonKind.Dry: return new TiesReading(HandKind.Wrath, "dry", TiesHard.Drought, "Helios", "Murmur");
                case SeasonKind.Wet: return new TiesReading(HandKind.Wrath, "wet", TiesHard.Wet, "Murmur", "Cirrus");
                case SeasonKind.Warm:
                    return role == 2
                        ? new TiesReading(HandKind.Wrath, "heat", TiesHard.Heat, "Helios", "Smoulder")
                        : new TiesReading(HandKind.Gift, "mild", TiesHard.Mild, "Helios", "Selene");
                case SeasonKind.Cold:
                    switch (role)
                    {
                        case 4: return new TiesReading(HandKind.Wrath, "winter", TiesHard.Winter, "Hush", "Selene");
                        case 2: return new TiesReading(HandKind.Wrath, "coldsummer", TiesHard.Winter, "Selene", "Hush");
                        case 1: return new TiesReading(HandKind.Wrath, "latespring", TiesHard.Winter, "Hush", "Selene");
                        default: return new TiesReading(HandKind.Wrath, "earlywinter", TiesHard.Winter, "Hush", "Selene");
                    }
                case SeasonKind.Snowy: return new TiesReading(HandKind.Wrath, "snow", TiesHard.Winter, "Hush", "Cirrus");
                case SeasonKind.Snowless: return new TiesReading(HandKind.Sign, "nosnow", TiesHard.Mild, "Hush", "Selene");
                default: return default;
            }
        }

        /// <summary>Every tag a reading can carry (the lines' pool has believer, unnamed and scoffer lines for each).</summary>
        public static readonly string[] Tags = { "dry", "wet", "heat", "mild", "winter", "coldsummer", "latespring", "earlywinter", "snow", "nosnow", "nosummer", "droughtyear", "floodyear" };

        /// <summary>A believer says it, once the gods' quiet spell allows (GodHandsMath.Remarked), this often.</summary>
        public const float ReadChance = 0.85f;

        /// <summary>A year's extreme is severe: the keeper reads it as anger outright, a season's as coldness.</summary>
        public static bool Severe(ExtremeScope scope) => scope != ExtremeScope.Season;

        /// <summary>The rite or offering is asked for in a drought or a long winter (the player: "Rites and offerings are asked for in a drought or a long winter").</summary>
        public static bool AsksRite(TiesHard hard) => hard == TiesHard.Drought || hard == TiesHard.Winter;

        /// <summary>The reading is kept this many days after its season or year ends (the keeper's reading still leans on it).</summary>
        public const int AfterDays = 6;

        /// <summary>Readings kept at once (each home's, a few a year at most).</summary>
        public const int MaxReadings = 8;

        /// <summary>
        /// The keeper's reading of a god the colony takes a hard season for (Gods/GodTemper.cs): the step it reads toward while
        /// the season lasts, from the god's true standing (0 wrathful to 6 beloved). Taken for an anger, at most cold (angry in a
        /// severe one); once a rite or an offering was given for it, at most silent; taken for a gift, at least warm. Possibly
        /// wrong, and said as some say.
        /// </summary>
        public static int Tilted(int truth, HandKind kind, bool severe, bool answered)
        {
            int t = Math.Max(0, Math.Min(GodTemperMath.Steps - 1, truth));
            switch (kind)
            {
                case HandKind.Wrath:
                    return Math.Min(t, answered ? GodTemperMath.Unknown : severe ? 0 : 1);
                case HandKind.Gift:
                    return Math.Max(t, 3);
                default:
                    return t;
            }
        }

        /// <summary>The reading's band agrees with what the season was taken for: cold or angry for an anger, warm or glad for a gift.</summary>
        public static bool BandFits(int band, HandKind kind) => kind == HandKind.Wrath ? band <= 1 : kind == HandKind.Gift && band >= 3;

        /// <summary>
        /// How strongly a season draws the gods whose shape names this stir nearer (Gods/GodNear.cs: a drought for Murmur, a hard
        /// winter for Hush, the heat for Helios): the season's character as drawn (hidden, the same every time), its year's own
        /// extreme. 0 to 1; the most of this and the land as it is now counts.
        /// </summary>
        public static float Stir(GodStir s, SeasonKind kind, bool extreme, int role, YearKind year)
        {
            switch (s)
            {
                case GodStir.Drought:
                    if (year == YearKind.Drought) return 0.9f;
                    return kind == SeasonKind.Dry ? extreme ? 0.8f : 0.35f : 0f;
                case GodStir.HardWinter:
                    if (year == YearKind.NoSummer) return 0.6f;
                    if (kind == SeasonKind.Cold) return role == 4 ? extreme ? 0.85f : 0.4f : extreme ? 0.5f : 0.2f;
                    return kind == SeasonKind.Snowy && extreme ? 0.6f : 0f;
                case GodStir.Heat:
                    return kind == SeasonKind.Warm && role == 2 ? extreme ? 0.75f : 0.3f : 0f;
                case GodStir.Storm:
                    return year == YearKind.Floods || kind == SeasonKind.Wet && extreme ? 0.3f : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// The chance of rain at the next dawn after a rite (or the cold snap breaking, in a long winter), for the god it was
        /// given to: only a god people hold keeps the rain (or the cold) and only one worship moves (Helios gives without
        /// looking); more for one that stands well with the colony (hidden) or is drawn near, less for an offering alone.
        /// </summary>
        public static float AnswerChance(bool keeps, bool moved, int standing, bool near, bool offering)
        {
            if (!keeps || !moved) return 0f;
            float c = 0.25f;
            if (standing >= 4) c += 0.2f;
            else if (standing >= 3) c += 0.1f;
            else if (standing <= 1) c -= 0.15f;
            if (near) c += 0.2f;
            if (offering) c *= 0.6f;
            return Clamp(c, 0.05f, 0.7f);
        }

        /// <summary>The gods people hold to keep the rain, and the cold, as the colony's faiths tell it.</summary>
        public static bool KeepsRain(string god) => god == "Murmur" || god == "Cirrus";

        public static bool KeepsCold(string god) => god == "Hush" || god == "Selene";

        /// <summary>The rain a rite may bring lasts this many hours (a land's own rain, as the weather would).</summary>
        public const int RainHoursMin = 6, RainHoursMax = 12;

        /// <summary>The next dawn after a tick, as an hour of the local day: the rite is in the evening, its answer at first light.</summary>
        public const int DawnHour = 6;

        /// <summary>
        /// A long winter's rite answered at first light with no cold snap of the game's on the land to break (the hard winter is the
        /// land's own climate, its push on the temperature): the push eases by this share at once, if it is at least
        /// <see cref="EaseColdFrom"/> °C colder, and the season's cold comes back in over the day as the climate always eases (the
        /// review of 2 December 2026: the winter rite's answer only ever broke a cold snap, which a hard winter of the climate
        /// seldom has, so it nearly never came).
        /// </summary>
        public const float EaseColdShare = 0.5f, EaseColdFrom = 1f;

        /// <summary>The climate's push (°C, below 0 colder) after a winter rite's answer eased it: half its cold taken off; nothing to ease, unchanged.</summary>
        public static float EasedCold(float push) => push <= -EaseColdFrom ? push * (1f - EaseColdShare) : push;

        // ================= B5 read with the climate: how wet the season is =================

        /// <summary>
        /// How wet the season reads (LandWet.SeasonWet), the weather record's reading (<paramref name="record"/>, 0 to 1) leaned by
        /// the climate (LandClimate): a dry season a little drier, a very dry one more so, a wet one wetter (not in a season where
        /// snow is what falls, when still water is frozen or fed by thaw); a season of a drought year is a drought, of a year of
        /// floods a flood; the neighbours drawing from the colony's water (<paramref name="drawn"/>) take a little off.
        /// </summary>
        public static float Wet(float record, SeasonKind kind, bool extreme, bool snowSeason, YearKind year, bool drawn)
        {
            float w = record;
            if (!snowSeason)
            {
                if (kind == SeasonKind.Dry) w -= extreme ? DryLeanExtreme : DryLean;
                else if (kind == SeasonKind.Wet) w += extreme ? DryLeanExtreme : DryLean;
            }
            if (drawn) w -= DrawnLean;
            w = Clamp(w, 0f, 1f);
            if (year == YearKind.Drought) w = Math.Min(w, DroughtYearWet);
            if (year == YearKind.Floods) w = Math.Max(w, FloodYearWet);
            return w;
        }

        public const float DryLean = 0.08f, DryLeanExtreme = 0.16f, DrawnLean = 0.1f, DroughtYearWet = 0.15f, FloodYearWet = 0.85f;

        /// <summary>The neighbours draw water for this many days after the council lets them.</summary>
        public const int DrawnDays = 3;

        // ================= E2: the council's questions about the land =================

        /// <summary>A field is worn after this many seasons in use without rest, and the grower asks to rest it.</summary>
        public const int FallowAfter = 6;

        /// <summary>Cells of a rested field whose ground improves a step: a quarter of what can improve, 4 at least and 30 at most; half that under fodder.</summary>
        public static int FallowCells(int improvable, bool fodder)
        {
            if (improvable <= 0) return 0;
            int n = Math.Max(4, Math.Min(30, improvable / 4));
            if (fodder) n = Math.Max(2, n / 2);
            return Math.Min(n, improvable);
        }

        /// <summary>A rested field's ground a step better (the game's own terrains): gravel and packed dirt to soil, soil to rich soil; null for what doesn't change.</summary>
        public static string Rested(string terrain)
        {
            switch (terrain)
            {
                case "Soil": return "SoilRich";
                case "Gravel":
                case "PackedDirt": return "Soil";
                default: return null;
            }
        }

        /// <summary>A field needs this many cells that could improve before resting it is worth asking.</summary>
        public const int FallowMinCells = 12;

        /// <summary>Fields counted at once (a home's few biggest).</summary>
        public const int MaxFields = 16;

        /// <summary>
        /// A lean year for the hunters: the year's own extreme (no summer, a drought), a hard season now (cold, dry or snowy
        /// beyond the usual), or a winter with the stores short.
        /// </summary>
        public static bool Lean(SeasonKind kind, bool extreme, YearKind year, int role, float foodDays)
        {
            if (year == YearKind.NoSummer || year == YearKind.Drought) return true;
            if (extreme && (kind == SeasonKind.Cold || kind == SeasonKind.Dry || kind == SeasonKind.Snowy)) return true;
            return role == 4 && foodDays < LeanFoodDays;
        }

        public const float LeanFoodDays = 8f;

        /// <summary>The hard hunt marks a third of the good game on the land, 2 to 6 head; the careful one 2 of the many.</summary>
        public static int HardHunt(int game) => Math.Max(2, Math.Min(6, game / 3));

        public const int FewHunt = 2, LeanGameMin = 4, ForageCount = 12;

        /// <summary>The questions asked in their moment are asked within this many days of a season's start.</summary>
        public const int EarlyDays = 6;

        /// <summary>Silver asked of the neighbours for the water: by the heads that come, 25 a head.</summary>
        public static int WaterPrice(int people) => Math.Max(1, people) * 25;

        public const int WaterPeopleMin = 2, WaterPeopleMax = 3, WaterHours = 5;

        public const int WaterGoodwillShared = 8, WaterGoodwillPaid = 2, WaterGoodwillRefused = -6;

        /// <summary>The herd thinned on a worn pasture: a quarter of the grazers, 1 to 4.</summary>
        public static int Thin(int grazers) => Math.Max(1, Math.Min(4, grazers / 4));

        public const int PastureGrazersMin = 4;

        /// <summary>A block is asked about once it has been overgrazed this many days (the land wears it from LandMath.WornAfter).</summary>
        public const int PastureAskDays = 4;

        /// <summary>What a changing land asks of the fields: a quick crop where the season shortens, a hardy one where it dries, a long one where it lengthens, one for wet ground where it wets.</summary>
        public static string CropWant(TrendKind t)
        {
            switch (t)
            {
                case TrendKind.GrowShorter:
                case TrendKind.WinterHarsher:
                case TrendKind.SummerCooler:
                case TrendKind.SnowEarlier:
                    return "quick";
                case TrendKind.Drier:
                case TrendKind.SummerHotter:
                    return "hardy";
                case TrendKind.Wetter:
                    return "wet";
                default:
                    return "long";
            }
        }

        /// <summary>
        /// The crop that fits a want best, from candidates (growing days, fertility sensitivity, yield, and whether it is a crop
        /// of wet ground): quick the fewest days, hardy the least put off by poor ground, long the most yield, wet the crop of wet
        /// ground where there is one, else quick. -1 for none.
        /// </summary>
        public static int CropFor(string want, IList<(float days, float sensitivity, float yield, bool wet)> crops)
        {
            if (crops == null || crops.Count == 0) return -1;
            int best = -1;
            for (int i = 0; i < crops.Count; i++)
            {
                if (best < 0)
                {
                    best = i;
                    continue;
                }
                var c = crops[i];
                var b = crops[best];
                bool better;
                switch (want)
                {
                    case "hardy": better = c.sensitivity < b.sensitivity || c.sensitivity == b.sensitivity && c.days < b.days; break;
                    case "long": better = c.yield > b.yield || c.yield == b.yield && c.days < b.days; break;
                    case "wet": better = c.wet && !b.wet || c.wet == b.wet && c.days < b.days; break;
                    default: better = c.days < b.days; break;
                }
                if (better) best = i;
            }
            return best;
        }

        /// <summary>A trend of the land is asked about once in this many years.</summary>
        public const int TrendAgainYears = 10;

        /// <summary>The newcomer kinds the council was asked about, and the old trees it kept, at most.</summary>
        public const int MaxKinds = 24, MaxKept = 8, MaxTrends = 10, MaxAnswers = 4, MaxTemper = 8, MaxDrawn = 4, MaxSeen = 8;

        /// <summary>An old tree: grown, at least this many years old, and among the oldest half of its kind's life.</summary>
        public static bool Old(float ageYears, float lifeYears) => ageYears >= OldYears && (lifeYears <= 0f || ageYears >= lifeYears * 0.5f);

        public const float OldYears = 3f;

        /// <summary>What the old tree gives as dead wood when kept: a quarter of its yield, 10 at least.</summary>
        public static int DeadWood(float yield) => Math.Max(10, (int)Math.Round(yield * 0.25f));

        // ================= The book's short lines =================

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string Clean(string s) => (s ?? "").Replace('|', '/');

        public static string Pack(TiesSeasonRec r) => r == null
            ? ""
            : string.Join("|", r.home, r.god, r.truth, r.from, r.until, r.year, r.quadrum, (int)r.kind, (int)r.hard, r.severe ? 1 : 0, r.answered ? 1 : 0, r.asked ? 1 : 0,
                Clean(r.tag), Clean(r.label), Clean(r.by));

        public static TiesSeasonRec UnpackSeason(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 15) return null;
            try
            {
                return new TiesSeasonRec
                {
                    home = I(p[0]), god = I(p[1]), truth = I(p[2]), from = I(p[3]), until = I(p[4]), year = I(p[5]), quadrum = I(p[6]), kind = (HandKind)I(p[7]),
                    hard = (TiesHard)I(p[8]), severe = p[9] == "1", answered = p[10] == "1", asked = p[11] == "1", tag = p[12], label = p[13], by = p[14]
                };
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string Pack(TiesFieldRec r) => r == null ? "" : string.Join("|", r.home, r.zone, r.seasons, r.rest, r.fodder ? 1 : 0, r.asked ? 1 : 0, Clean(r.crop));

        public static TiesFieldRec UnpackField(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 6) return null;
            try
            {
                return new TiesFieldRec { home = I(p[0]), zone = I(p[1]), seasons = I(p[2]), rest = I(p[3]), fodder = p[4] == "1", asked = p[5] == "1", crop = p.Length > 6 ? p[6] : "" };
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string Pack(TiesAnswerRec r) => r == null ? "" : string.Join("|", r.home, r.god, r.at, r.chance, Clean(r.what));

        public static TiesAnswerRec UnpackAnswer(string s)
        {
            var p = (s ?? "").Split('|');
            if (p.Length < 5) return null;
            try
            {
                return new TiesAnswerRec { home = I(p[0]), god = I(p[1]), at = I(p[2]), chance = I(p[3]), what = p[4] };
            }
            catch (FormatException)
            {
                return null;
            }
        }

        /// <summary>A short line of a home and a value ("12|Muffalo"), for the kinds asked, the trees kept, the trends asked, the water drawn.</summary>
        public static string Pair(int home, string value) => home.ToString(Inv) + "|" + Clean(value);

        public static bool PairOf(string s, out int home, out string value)
        {
            home = 0;
            value = null;
            int i = (s ?? "").IndexOf('|');
            if (i <= 0) return false;
            if (!int.TryParse(s.Substring(0, i), NumberStyles.Integer, Inv, out home)) return false;
            value = s.Substring(i + 1);
            return true;
        }

        /// <summary>A list kept to its cap, the oldest let go first.</summary>
        public static void Cap(List<string> list, int max)
        {
            if (list == null) return;
            while (list.Count > max) list.RemoveAt(0);
        }

        private static int I(string s) => int.Parse(s, NumberStyles.Integer, Inv);

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>The questions this part asks (Defs/DilemmaDefs/Rimfolk_Ties_Dilemmas.xml).</summary>
        public static readonly string[] Questions =
        {
            "Rimfolk_Ties_HardSeasonRite", "Rimfolk_Ties_OldTree", "Rimfolk_Ties_Fallow", "Rimfolk_Ties_LeanHunt", "Rimfolk_Ties_ShareWater",
            "Rimfolk_Ties_NewBeast", "Rimfolk_Ties_WornPasture", "Rimfolk_Ties_ChangingLand"
        };

        /// <summary>The key a season goes by (year × 4 + quadrum).</summary>
        public static int SeasonKey(int year, int quadrum) => year * 4 + quadrum;

        /// <summary>Every name in a list given once, in order.</summary>
        public static List<string> Distinct(IEnumerable<string> names) => names?.Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList() ?? new List<string>();
    }
}
