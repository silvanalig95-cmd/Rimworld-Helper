using System;
using System.Collections.Generic;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>Where a wild kind stands for its numbers: small game, a grazer, or a hunter by its step in the food chain.</summary>
    public enum WildClass
    {
        /// <summary>Rats, hares, squirrels, small birds: prey of 0.45 body or less. Quick to boom and quick to crash.</summary>
        SmallGame,
        /// <summary>Deer, elk, muffalo, boar: prey bigger than small game. Slower both ways.</summary>
        Grazer,
        /// <summary>Foxes, cats, small hawks: they live on small game.</summary>
        SmallHunter,
        /// <summary>Wolves, cougars, eagles: small game and grazers up to a deer's size.</summary>
        Hunter,
        /// <summary>Bears, big cats, the great beasts: grazers.</summary>
        Apex
    }

    /// <summary>Why a wild kind stands where it does this season, for the Almanac's words and the hunters' remarks.</summary>
    public enum WildWhy
    {
        None,
        /// <summary>A wet, mild or green season behind it.</summary>
        GoodYear,
        /// <summary>A dry, cold or hard season behind it.</summary>
        HardYear,
        MildWinter,
        HardWinter,
        Drought,
        /// <summary>The colony took a large share of it in a season.</summary>
        Hunted,
        /// <summary>A hunter whose prey is plenty, or prey whose hunters are few.</summary>
        PreyPlenty,
        /// <summary>A hunter whose prey is scarce.</summary>
        PreyFew,
        /// <summary>Prey whose hunters are many.</summary>
        Hunters
    }

    /// <summary>How the weather has left the land for its wild life (A5).</summary>
    public enum WildLand
    {
        Usual,
        /// <summary>A wet spell in the growing season: wild plants grow faster, more wild plants come up.</summary>
        Green,
        /// <summary>A drought or a long dry spell in the growing season: wild plants die back, grazers move off.</summary>
        Brown,
        /// <summary>Deep snow over the land: grazers come down to the fields.</summary>
        DeepSnow
    }

    /// <summary>One wild kind's number on a home map, as Nature/WildBook.cs keeps it (a short line each in the save).</summary>
    public sealed class WildKind
    {
        public string def;
        public WildClass cls;
        /// <summary>1 is the land's usual; 2 twice as many; 0.5 half.</summary>
        public float number = 1f;
        /// <summary>The number at the season before (for the change told).</summary>
        public float last = 1f;
        /// <summary>How many of it the colony took this season, and the season before.</summary>
        public int taken, takenBefore;
        public WildWhy why;
        /// <summary>The colony has seen it on its land (on the map at a count, or taken).</summary>
        public bool seen;
        /// <summary>The hunters were told this season that they took too many of it.</summary>
        public bool warned;
    }

    /// <summary>
    /// The wild life of the land (docs/design/living-land-life.md): the player's picks A5 (weather that touches wild life),
    /// C1 (numbers that boom and crash), C2 (migrations by season and weather) and C3 (predators and prey on the map), as pure
    /// rules with no game types, so Tools/Tests/LivingWildTests.cs runs them over many years. Each wild kind on a home map has
    /// a number, 1 being the land's usual: small game moves fast with the seasons (a mild, wet year doubles the hares), grazers
    /// slower, hunters follow their prey a season or two behind, and the colony's hunting takes its share off and leaves a kind
    /// scarce until it is left alone. The game side (Nature/Wild*.cs) steers the game's own wild animal spawner by these numbers
    /// and never makes births of its own.
    /// </summary>
    public static class WildMath
    {
        public const int DayTicks = 60000, HourTicks = 2500;
        public const int SeasonDays = 15;

        // ================= What is kept =================

        /// <summary>Wild kinds followed on a home map: the land's commonest and any the colony took or saw.</summary>
        public const int MaxKinds = 16;
        /// <summary>Arrivals waiting their hour (predators on a herd's trail), at most.</summary>
        public const int MaxPending = 4;

        // ================= The classes =================

        /// <summary>Prey of this body size or less is small game.</summary>
        public const float SmallGameMax = 0.45f;

        public static WildClass ClassOf(FoodChain level, float bodySize)
        {
            switch (level)
            {
                case FoodChain.SmallHunter: return WildClass.SmallHunter;
                case FoodChain.Hunter: return WildClass.Hunter;
                case FoodChain.Apex: return WildClass.Apex;
                default: return bodySize <= SmallGameMax ? WildClass.SmallGame : WildClass.Grazer;
            }
        }

        public static bool Prey(WildClass c) => c == WildClass.SmallGame || c == WildClass.Grazer;

        /// <summary>A hunter's share of each prey class: a fox lives on small game, a wolf on both, a bear on grazers.</summary>
        public static float PreyShare(WildClass hunter, WildClass prey)
        {
            switch (hunter)
            {
                case WildClass.SmallHunter: return prey == WildClass.SmallGame ? 1f : 0f;
                case WildClass.Hunter: return prey == WildClass.SmallGame ? 0.4f : prey == WildClass.Grazer ? 0.6f : 0f;
                case WildClass.Apex: return prey == WildClass.Grazer ? 1f : 0f;
                default: return 0f;
            }
        }

        /// <summary>The prey class's hunters: what eats small game, what eats grazers.</summary>
        public static bool HuntedBy(WildClass prey, WildClass hunter) => PreyShare(hunter, prey) > 0f;

        // ================= The numbers' range =================

        public const float MinNumber = 0.2f;

        public static float MaxNumber(WildClass c) => c == WildClass.SmallGame ? 2.5f : c == WildClass.Apex ? 1.5f : 1.8f;

        public static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;

        // ================= A season's good or harm =================

        /// <summary>
        /// How good the season that ended was for a class, -1.5 (a disaster) to 1.5 (a boom), from its character (the land's
        /// climate, Weather/ClimateMath.cs) and a drought seen on the map. Rain feeds the grass, the grazers and the small game;
        /// a dry season starves the grazers most; a mild or snowless winter lets the small game through (more rats and hares in
        /// spring), a hard or snowy one kills them; floods drown the burrows. Hunters feel the weather a little themselves (a
        /// third of their prey's) and mostly through their prey (<see cref="Step"/>).
        /// </summary>
        public static float Good(WildClass c, SeasonKind kind, bool extreme, int role, YearKind year, bool drought)
        {
            // A season of a year's own extreme takes the year's character where it has none of its own.
            if (kind == SeasonKind.Ordinary && year != YearKind.Ordinary)
            {
                kind = year == YearKind.Drought ? SeasonKind.Dry : year == YearKind.Floods ? SeasonKind.Wet : SeasonKind.Cold;
                extreme = true;
            }
            if (!Prey(c)) return 0.3f * (Good(WildClass.SmallGame, kind, extreme, role, YearKind.Ordinary, drought) + Good(WildClass.Grazer, kind, extreme, role, YearKind.Ordinary, drought)) / 2f;
            bool small = c == WildClass.SmallGame;
            bool winter = role == 4;
            float g;
            switch (kind)
            {
                case SeasonKind.Wet:
                    g = small ? (extreme ? -0.4f : 0.8f) : (extreme ? 0.2f : 0.6f);
                    break;
                case SeasonKind.Dry:
                    g = small ? (extreme ? -0.8f : -0.5f) : (extreme ? -1f : -0.6f);
                    break;
                case SeasonKind.Warm:
                    if (winter) g = small ? (extreme ? 1.2f : 1f) : 0.6f;
                    else if (role == 2 && extreme) g = small ? -0.3f : -0.4f;
                    else g = small ? 0.3f : 0.2f;
                    break;
                case SeasonKind.Cold:
                    if (winter) g = small ? (extreme ? -1f : -0.8f) : (extreme ? -0.9f : -0.6f);
                    else g = small ? (extreme ? -0.6f : -0.3f) : (extreme ? -0.5f : -0.2f);
                    break;
                case SeasonKind.Snowy:
                    g = small ? (extreme ? -0.8f : -0.5f) : (extreme ? -0.9f : -0.6f);
                    break;
                case SeasonKind.Snowless:
                    g = small ? 0.8f : 0.5f;
                    break;
                default:
                    g = 0f;
                    break;
            }
            // A drought on the map (Odyssey's, Vanilla Events Expanded's, the region's) is a dry season whatever the character said.
            if (drought) g = Math.Min(g, small ? -0.5f : -0.6f);
            return Clamp(g, -1.5f, 1.5f);
        }

        /// <summary>A winter the small game comes through: warm or snowless, or ordinary with no hard frost.</summary>
        public static bool MildWinter(SeasonKind kind, bool extreme) => kind == SeasonKind.Warm || kind == SeasonKind.Snowless;

        /// <summary>A winter that drives the hunters close: cold or snowy, or a year without a summer.</summary>
        public static bool HardWinter(SeasonKind kind, bool extreme, int role, YearKind year) =>
            year == YearKind.NoSummer || role == 4 && (kind == SeasonKind.Cold || kind == SeasonKind.Snowy && extreme);

        // ================= The season's step =================

        /// <summary>How far a class's number moves with a season's good or harm.</summary>
        public static float Rate(WildClass c) => c == WildClass.SmallGame ? 0.5f : c == WildClass.Grazer ? 0.3f : 0.3f;

        /// <summary>The share of the way back to the usual a kind comes each season when nothing pushes it: small game quickest.</summary>
        public static float Back(WildClass c) => c == WildClass.SmallGame ? 0.35f : c == WildClass.Grazer ? 0.2f : 0.15f;

        /// <summary>How hard hunters bear on their prey: a share of the hunters' number above the usual taken off each season (below it, added).</summary>
        public static float Eaten(WildClass c) => c == WildClass.SmallGame ? 0.35f : c == WildClass.Grazer ? 0.25f : 0f;

        /// <summary>The share of the way to their prey's number hunters come each season: a year to follow a boom.</summary>
        public const float Follow = 0.45f;

        /// <summary>Taking this share of a kind in a season leaves it scarce: hunted hard.</summary>
        public const float ScarceShare = 0.3f;

        /// <summary>A kind's number falls by this times the share the colony took of it.</summary>
        public const float HuntBite = 1.4f;

        /// <summary>Under this many of a kind counted, the share taken is reckoned against this many (a few kills of a rare kind still count).</summary>
        public const int MinStock = 3;

        /// <summary>The share of a kind the colony took in a season: what it took against what there was (on the land then, and taken).</summary>
        public static float Pressure(int taken, int onLand) => taken <= 0 ? 0f : taken / (float)Math.Max(MinStock, onLand + taken);

        /// <summary>
        /// A kind's number for the season after: prey moves by the season's good or harm, back toward the usual, and down
        /// under many hunters; hunters move toward their prey's number (<paramref name="prey"/>, 1 with none followed) and a
        /// little with the weather; the colony's hunting takes its share off either. <paramref name="hunters"/> is the mean
        /// number of what hunts it (1 with none followed). Returns the new number and why it stands where it does.
        /// </summary>
        public static float Step(WildClass c, float number, float good, float hunters, float prey, float pressure, out WildWhy why)
        {
            float n = number;
            why = WildWhy.None;
            if (Prey(c))
            {
                n += Rate(c) * good;
                n += Back(c) * (1f - number);
                // Many hunters thin their prey; few let it rise.
                n -= Eaten(c) * (hunters - 1f);
                if (good >= 0.4f) why = WildWhy.GoodYear;
                else if (good <= -0.4f) why = WildWhy.HardYear;
                else if (hunters >= 1.3f) why = WildWhy.Hunters;
                else if (hunters <= 0.7f && n > 1.1f) why = WildWhy.PreyPlenty;
            }
            else
            {
                n += Follow * (prey - number);
                n += Rate(c) * good;
                if (prey >= 1.25f) why = WildWhy.PreyPlenty;
                else if (prey <= 0.75f) why = WildWhy.PreyFew;
                else if (good <= -0.3f) why = WildWhy.HardYear;
            }
            if (pressure > 0f)
            {
                n -= HuntBite * pressure;
                if (pressure >= ScarceShare) why = WildWhy.Hunted;
            }
            return Clamp(n, MinNumber, MaxNumber(c));
        }

        /// <summary>The reason a season's weather gives, where it said more than the step's own (a mild winter, a hard winter, a drought).</summary>
        public static WildWhy WeatherWhy(WildWhy why, SeasonKind kind, bool extreme, int role, YearKind year, bool drought)
        {
            if (why != WildWhy.GoodYear && why != WildWhy.HardYear) return why;
            if (drought || year == YearKind.Drought || kind == SeasonKind.Dry && extreme) return why == WildWhy.HardYear ? WildWhy.Drought : why;
            if (role == 4 && MildWinter(kind, extreme)) return why == WildWhy.GoodYear ? WildWhy.MildWinter : why;
            if (HardWinter(kind, extreme, role, year)) return why == WildWhy.HardYear ? WildWhy.HardWinter : why;
            return why;
        }

        // ================= What the numbers steer =================

        /// <summary>A kind's weight in the game's wild animal spawner: its number, within the spawner's sense.</summary>
        public static float Commonality(float number) => Clamp(number, MinNumber, 2.5f);

        /// <summary>How many wild animals the land carries, by the numbers of what lives on it (each by its weight on the land).</summary>
        public static float Density(float weightedMean) => Clamp(weightedMean, 0.6f, 1.6f);

        /// <summary>The weather's share in how many wild animals the land carries: a green land more, a brown one or deep snow fewer.</summary>
        public static float LandDensity(WildLand land) => land == WildLand.Green ? 1.1f : land == WildLand.Brown ? 0.8f : land == WildLand.DeepSnow ? 0.9f : 1f;

        /// <summary>How fast the land's own wild plants grow: faster on green land, slower on brown.</summary>
        public static float PlantGrowth(WildLand land) => land == WildLand.Green ? 1.25f : land == WildLand.Brown ? 0.75f : 1f;

        /// <summary>How many wild plants the land keeps: more on green land, fewer on brown.</summary>
        public static float PlantDensity(WildLand land) => land == WildLand.Green ? 1.2f : land == WildLand.Brown ? 0.75f : 1f;

        /// <summary>A bird's weight in the spawner while its kind is away for the winter.</summary>
        public const float BirdsAway = 0.1f;

        /// <summary>
        /// With RimKeeper breeding wild animals: the share of a kind's matings held back in a hard season (its number down for
        /// the weather or its hunters, never for the colony's hunting: a kind hunted scarce breeds back as it always would).
        /// </summary>
        public static float MateHold(float number, WildWhy why)
        {
            if (number >= 1f) return 0f;
            bool hard = why == WildWhy.HardYear || why == WildWhy.HardWinter || why == WildWhy.Drought || why == WildWhy.PreyFew || why == WildWhy.Hunters;
            return hard ? Clamp((1f - number) * 0.8f, 0f, 0.8f) : 0f;
        }

        // ================= The land's look (A5) =================

        /// <summary>Snow this deep on average over the land is deep snow.</summary>
        public const float DeepSnow = 0.45f;
        /// <summary>The season's wetness (LandWet.SeasonWet, 0.5 as usual) at which the land greens, and below which it browns; with a margin to leave each.</summary>
        public const float GreenAt = 0.7f, GreenLeave = 0.55f, BrownAt = 0.25f, BrownLeave = 0.4f;

        /// <summary>
        /// How the land stands today: deep snow over it; a drought, or a dry spell in the growing season, browns it; a wet spell
        /// in the growing season greens it. Each holds a little past its edge so it doesn't flip from day to day.
        /// </summary>
        public static WildLand LandOf(WildLand before, float wet, bool drought, bool growing, float snow)
        {
            if (snow >= DeepSnow) return WildLand.DeepSnow;
            if (drought && growing) return WildLand.Brown;
            if (growing)
            {
                if (wet <= BrownAt || before == WildLand.Brown && wet < BrownLeave) return WildLand.Brown;
                if (wet >= GreenAt || before == WildLand.Green && wet > GreenLeave) return WildLand.Green;
            }
            return WildLand.Usual;
        }

        /// <summary>A brown land's die-back: cells looked at a day, and the wild plants that wither of them at most.</summary>
        public const int DieBackCells = 80, DieBackMax = 16;
        /// <summary>Wild grazers that move off as the land browns.</summary>
        public const int GrazersLeave = 4;
        /// <summary>Snow is judged by this many open cells a day.</summary>
        public const int SnowCells = 40;
        /// <summary>Deep snow: a day's chance the grazers come down to the fields, the days between, and how many come.</summary>
        public const float DeerChance = 0.5f;
        public const int DeerGapDays = 8, DeerMax = 4;
        /// <summary>After a mild winter, groups of small game come onto the land in spring (two after a very mild one), each this many at most.</summary>
        public const int SpringGroupMax = 6;

        public static int SpringGroups(SeasonKind winter, bool extreme) => !MildWinter(winter, extreme) ? 0 : extreme ? 2 : 1;

        // ================= Migrations (C2) =================

        /// <summary>A winter whose mean is this cold or colder sends the birds away.</summary>
        public const float BirdsLeaveBelow = 4f;
        /// <summary>A bird: this size or smaller.</summary>
        public const float BirdMaxBody = 1f;
        /// <summary>A flock coming back in spring, at most.</summary>
        public const int FlockMax = 8;
        /// <summary>A fire this close to them sends wild animals running; this many at most, once a day.</summary>
        public const float FireReach = 35f;
        public const int FireRunners = 8;
        /// <summary>In a brown land, wild animals come to the colony's water every few days, a few at a time.</summary>
        public const int DrinkGapDays = 4, DrinkMax = 5;
        /// <summary>The colony's water: looked for within this of the colony, this many cells sampled.</summary>
        public const float WaterReach = 50f;
        public const int WaterSamples = 300;

        // ================= Predators and prey (C3) =================

        /// <summary>A herd on the land draws its hunters after it this often (at the hunters' usual number), a few hours behind.</summary>
        public const float FollowChance = 0.35f;
        public const int FollowMinHours = 2, FollowMaxHours = 5;
        /// <summary>A herd of this many of one kind draws hunters.</summary>
        public const int HerdMin = 4;
        /// <summary>The followers move on a day and a half after they come.</summary>
        public const float MoveOnDays = 1.5f;

        public static float FollowOdds(float hunterNumber) => Clamp(FollowChance * Clamp(hunterNumber, 0.5f, 1.5f), 0f, 0.6f);

        /// <summary>How many hunters follow: two or three of a pack kind, one of anything bigger.</summary>
        public static int Followers(WildClass c, float roll) => c == WildClass.Apex ? 1 : roll < 0.5f ? 2 : 3;

        /// <summary>A carcass lying out this long draws scavengers, one a day at this chance; one or two come, and leave after a day.</summary>
        public const int CarcassHours = 6;
        public const float ScavengeChance = 0.3f;
        public const int ScavengersMax = 2;

        /// <summary>
        /// A hungry hunter comes close to the colony at dusk: a day's chance in a hard winter, in a lean year or a brown land
        /// (the land's prey at seven tenths or less of the usual), never within the gap of the last.
        /// </summary>
        public const float BoldHardWinter = 0.15f, BoldLean = 0.08f;
        public const int BoldGapDays = 6;
        /// <summary>The land's prey this low is a lean year for its hunters.</summary>
        public const float LeanBelow = 0.7f;
        /// <summary>
        /// The night's chance it goes for someone of the colony out alone (or one of its animals out in the open) within reach,
        /// before the shared harm budget; once a visit.
        /// </summary>
        public const float BoldNight = 0.25f, BoldNightAnimal = 0.35f;
        public const float BoldReach = 25f, AloneRange = 10f;

        public static float BoldChance(bool hardWinter, bool lean) => hardWinter ? BoldHardWinter : lean ? BoldLean : 0f;

        /// <summary>The hour the hungry hunter comes, and the night it may go for someone.</summary>
        public const int DuskHour = 18;

        /// <summary>The hours one come in from beyond the land stays: its night close to the colony (12 hours) and a little more to go.</summary>
        public const int BoldStayHours = 14;
        public static bool Night(int hour) => hour >= 21 || hour <= 4;

        // ================= Remarks and words (C1) =================

        /// <summary>A kill tells the hunter's word at this chance, once a day a map at most.</summary>
        public const float RemarkChance = 0.35f;

        /// <summary>The colony took too many of a kind this season: this share of what there was, three at least.</summary>
        public static bool TooMany(int taken, int onLand) => taken >= MinStock && Pressure(taken, onLand) >= ScarceShare;

        /// <summary>A change worth telling at a season's turn.</summary>
        public static bool Notable(float before, float after) => Math.Abs(after - before) >= 0.2f || Level(before) != Level(after);

        /// <summary>The number in words: 0 scarce, 1 fewer than usual, 2 about as usual, 3 more than usual, 4 far more.</summary>
        public static int Level(float n) => n >= 1.6f ? 4 : n >= 1.2f ? 3 : n > 0.8f ? 2 : n > 0.5f ? 1 : 0;

        /// <summary>The remark's tag for a kind's level: many, few or hunted (none for about as usual).</summary>
        public static string RemarkTag(float n, WildWhy why)
        {
            if (why == WildWhy.Hunted && n <= 0.8f) return "hunted";
            int l = Level(n);
            return l >= 3 ? "many" : l <= 1 ? "few" : null;
        }

        // ================= The numbers together =================

        /// <summary>The mean number of a class's hunters (or a hunter's prey), each kind by its share; 1 when none is followed.</summary>
        public static float MeanOf(IList<WildKind> kinds, Func<WildClass, float> share)
        {
            float sum = 0f, w = 0f;
            foreach (var k in kinds)
            {
                if (k == null) continue;
                float s = share(k.cls);
                if (s <= 0f) continue;
                sum += s * k.number;
                w += s;
            }
            return w <= 0f ? 1f : sum / w;
        }

        public static float HuntersOf(IList<WildKind> kinds, WildClass prey) => MeanOf(kinds, h => PreyShare(h, prey));

        public static float PreyOf(IList<WildKind> kinds, WildClass hunter) => MeanOf(kinds, p => PreyShare(hunter, p));

        /// <summary>The land's prey together: small game and grazers.</summary>
        public static float PreyMean(IList<WildKind> kinds) => MeanOf(kinds, c => Prey(c) ? 1f : 0f);

        /// <summary>
        /// Every kind followed, a season on: each by the season's good or harm for its class, the hunters by their prey's
        /// numbers before the step (so they follow a season behind), the colony's take off each, and the counts reset.
        /// </summary>
        public static void Season(IList<WildKind> kinds, SeasonKind kind, bool extreme, int role, YearKind year, bool drought, Func<WildKind, int> onLand)
        {
            var before = new Dictionary<WildKind, float>();
            foreach (var k in kinds) if (k != null) before[k] = k.number;
            var snapshot = new List<WildKind>();
            foreach (var k in kinds) if (k != null) snapshot.Add(new WildKind { def = k.def, cls = k.cls, number = k.number });
            foreach (var k in kinds)
            {
                if (k == null) continue;
                float good = Good(k.cls, kind, extreme, role, year, drought);
                float hunters = Prey(k.cls) ? HuntersOf(snapshot, k.cls) : 1f;
                float prey = Prey(k.cls) ? 1f : PreyOf(snapshot, k.cls);
                float pressure = Pressure(k.taken, onLand?.Invoke(k) ?? 0);
                k.last = before[k];
                k.number = Step(k.cls, k.number, good, hunters, prey, pressure, out var why);
                // Hunted hard and coming back: still the reason while it is short of the usual and nothing else explains it.
                if (why == WildWhy.None && k.why == WildWhy.Hunted && k.number <= 0.8f) why = WildWhy.Hunted;
                k.why = WeatherWhy(why, kind, extreme, role, year, drought);
                k.takenBefore = k.taken;
                k.taken = 0;
                k.warned = false;
            }
        }

        // ================= The save's lines =================

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private static float ParseF(string s, float fallback) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

        private static int ParseI(string s, int fallback) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

        /// <summary>"defName|class|number|last|taken|before|why|seen|warned".</summary>
        public static string Pack(WildKind k) =>
            string.Join("|", k.def ?? "", ((int)k.cls).ToString(CultureInfo.InvariantCulture), F(k.number), F(k.last), k.taken.ToString(CultureInfo.InvariantCulture),
                k.takenBefore.ToString(CultureInfo.InvariantCulture), ((int)k.why).ToString(CultureInfo.InvariantCulture), k.seen ? "1" : "0", k.warned ? "1" : "0");

        public static WildKind Unpack(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            var p = line.Split('|');
            if (p.Length < 9 || p[0].Length == 0) return null;
            int cls = ParseI(p[1], 0), why = ParseI(p[6], 0);
            if (cls < 0 || cls > (int)WildClass.Apex || why < 0 || why > (int)WildWhy.Hunters) return null;
            var c = (WildClass)cls;
            return new WildKind
            {
                def = p[0], cls = c, number = Clamp(ParseF(p[2], 1f), MinNumber, MaxNumber(c)), last = Clamp(ParseF(p[3], 1f), MinNumber, MaxNumber(c)),
                taken = Math.Max(0, ParseI(p[4], 0)), takenBefore = Math.Max(0, ParseI(p[5], 0)), why = (WildWhy)why, seen = p[7] == "1", warned = p[8] == "1"
            };
        }

        /// <summary>An arrival waiting its hour: hunters on a herd's trail. "hunter|herd|tick|x|z".</summary>
        public sealed class Pending
        {
            public string hunter, herd;
            public int tick, x, z;
        }

        public static string Pack(Pending p) =>
            string.Join("|", p.hunter ?? "", p.herd ?? "", p.tick.ToString(CultureInfo.InvariantCulture), p.x.ToString(CultureInfo.InvariantCulture), p.z.ToString(CultureInfo.InvariantCulture));

        public static Pending UnpackPending(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            var p = line.Split('|');
            if (p.Length < 5 || p[0].Length == 0) return null;
            return new Pending { hunter = p[0], herd = p[1], tick = ParseI(p[2], 0), x = ParseI(p[3], 0), z = ParseI(p[4], 0) };
        }

        // ================= What the land's spawner brings =================

        /// <summary>PokéWorld's share of Pokémon taken where its slider can't be read: half, neither side favoured.</summary>
        public const float UnreadShare = 0.5f;

        /// <summary>The land's commonest kinds followed (the rest come in as they are seen on the land or taken).</summary>
        public const int CommonKinds = 10;

        /// <summary>
        /// A kind's share of what the game's wild animal spawner brings onto this land (the review of 2 December 2026): PokéWorld's
        /// spawner first picks a Pokémon or not by its slider (<paramref name="share"/>, below 0 when it can't be read), then one of
        /// that side by its weight, so a kind's share is its weight over its side's whole, times its side's share; where one side
        /// has nothing, the other has it all, as its spawner falls back. Without PokéWorld every kind is on the one side and the
        /// shares are the weights over their whole. A land whose lists PokéWorld filled with hundreds of species otherwise counted
        /// each Pokémon at its full weight, so the ten "commonest" were Pokémon its slider never let in.
        /// </summary>
        public static float SpawnShare(float weight, bool pokemon, float share, float pokemonSum, float otherSum)
        {
            if (weight <= 0f || float.IsNaN(weight)) return 0f;
            float s = share < 0f || float.IsNaN(share) ? UnreadShare : Clamp(share, 0f, 1f);
            if (pokemonSum <= 0f) s = 0f;
            else if (otherSum <= 0f) s = 1f;
            float side = pokemon ? s : 1f - s, sum = pokemon ? pokemonSum : otherSum;
            return side <= 0f || sum <= 0f ? 0f : weight / sum * side;
        }

        /// <summary>
        /// A kind followed only for being among the land's commonest, which it no longer is (the spawner's shares, or a slider
        /// turned down): never seen on the land and nothing taken of it, so let go and its place left for one the land shows.
        /// </summary>
        public static bool LetGo(WildKind k, bool common) => k != null && !common && !k.seen && k.taken + k.takenBefore == 0;

        /// <summary>
        /// Room for a new kind: the least telling one goes (never seen, nothing taken, its number nearest the usual), or none
        /// when every one is telling. Returns the index to drop, or -1.
        /// </summary>
        public static int Spare(IList<WildKind> kinds)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < kinds.Count; i++)
            {
                var k = kinds[i];
                if (k == null) return i;
                float score = Math.Abs(k.number - 1f) + (k.seen ? 1f : 0f) + (k.taken + k.takenBefore > 0 ? 2f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }
    }
}
