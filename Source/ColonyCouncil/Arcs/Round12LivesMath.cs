using System;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>
    /// Content round 12, the colonists' own lives (docs/content-round-12-lives.md): the rules of its stories, wishes, life goals
    /// and ambitions without game types, so Tools/Tests checks them. Who counts as old and as a teen, who a story or a wish can
    /// be about, how much is enough, and how what a story keeps is written into its key. The code that reads the map is in
    /// Round12Lives.cs.
    /// </summary>
    public static class R12LMath
    {
        // ================= The old and the young =================

        /// <summary>Old for the round's pieces: fifty in human years (a long-lived people at their own pace), as the lives' measure counts the old.</summary>
        public const float OldAge = 50f;

        /// <summary>A teen past the game's own teenage stage: the age the game makes them grown (18), for a race with no stage of that name.</summary>
        public const float TeenUntil = 18f;

        public static bool Old(float humanAge) => humanAge >= OldAge;

        /// <summary>
        /// A teen: no longer a child (the game's own stage), in the game's teenage stage (HumanlikeTeenager, a race of another mod by
        /// its stage's name), or under eighteen in human years where the race has none.
        /// </summary>
        public static bool Teen(bool grownStage, bool teenStage, bool raceHasTeenStage, float humanAge) =>
            grownStage && (teenStage || (!raceHasTeenStage && humanAge < TeenUntil));

        /// <summary>Who of several is asked first to learn something: a teen first, then the younger, then the one with less of it.</summary>
        public static float PupilOrder(bool teen, float humanAge, int level) => (teen ? 1000f : 0f) - humanAge * 4f - level;

        // ================= S1. The old hand at the rock face =================

        public const int RockTeacherMin = 6, RockTeacherKeen = 4, RockGap = 3;

        /// <summary>The old hand is this much older than the one they show (a generation, near enough).</summary>
        public const float RockYears = 15f;

        public const float RockDaysHere = 10f;

        /// <summary>The face marked: about a dozen cells of the rock nearest the colony, no fewer than six, within this reach of its middle.</summary>
        public const int FaceCells = 12, FaceMinCells = 6;

        public const float FaceReach = 45f;

        public static bool RockTeacher(float humanAge, int mining, bool keen, float daysHere) =>
            Old(humanAge) && daysHere >= RockDaysHere && (mining >= RockTeacherMin || (keen && mining >= RockTeacherKeen));

        public static bool RockPupil(int teacherMining, int pupilMining, float teacherAge, float pupilAge, int teacherOfPupil, int pupilOfTeacher, bool rivals) =>
            !rivals && pupilMining <= teacherMining - RockGap && teacherAge - pupilAge >= RockYears && teacherOfPupil >= 5 && pupilOfTeacher >= 0;

        /// <summary>Worked out: two in three of the marked cells are no longer rock.</summary>
        public static bool FaceMined(int mined, int total) => total > 0 && mined * 3 >= total * 2;

        /// <summary>A face worth showing: ore first, then any of the land's rock, the nearer the better.</summary>
        public static float FaceScore(bool ore, float distance) => (ore ? 100f : 0f) - distance;

        // ================= S2. Meat for the lean months =================

        public const int LeanHunterMin = 5, LeanHunterKeen = 3, LeanCookMin = 4;

        /// <summary>Game worth the hunt: a body this size at least, never a predator, and one the game seldom has turn on its hunters.</summary>
        public const float GameBodyMin = 0.6f, GameTurnMax = 0.15f, GameReach = 80f;

        /// <summary>Food that keeps: this many days before it starts to spoil (pemmican's seventy, a mod's preserved meat), or never.</summary>
        public const float KeepsDays = 25f;

        /// <summary>
        /// When: autumn, before the lean months; on land with no seasons (the game's endless summer, where meat turns in a day,
        /// or its endless winter) any time.
        /// </summary>
        public static bool LeanSeason(bool autumn, bool noSeasons) => autumn || noSeasons;

        public static bool LeanHunter(int shooting, bool keen) => shooting >= LeanHunterMin || (keen && shooting >= LeanHunterKeen);

        /// <summary>A cook the hunter gets on with: one of them fond of the other, neither ill-disposed.</summary>
        public static bool LeanPair(int cooking, int hunterOfCook, int cookOfHunter) =>
            cooking >= LeanCookMin && (hunterOfCook >= 5 || cookOfHunter >= 5) && hunterOfCook >= 0 && cookOfHunter >= 0;

        public static bool Game(bool predator, float bodySize, float turnChance, float distance) =>
            !predator && bodySize >= GameBodyMin && turnChance <= GameTurnMax && distance <= GameReach;

        /// <summary>
        /// The recipe for food that keeps, of the colony's benches: food people eat, never a drug, that keeps long (or never
        /// spoils), and takes meat; the longest keeping first, then the cheaper. Below 0: none of these.
        /// </summary>
        public static float KeepsScore(bool humanEdible, bool drug, bool takesMeat, float daysToRot, float value)
        {
            if (!humanEdible || drug || !takesMeat || daysToRot < KeepsDays) return -1f;
            return Math.Min(daysToRot, 120f) - Math.Max(0f, value) * 0.1f + 1f;
        }

        /// <summary>Put up: the colony holds half a batch more of it than when the bill was set.</summary>
        public static bool LeanStored(int now, int before, int batch) => now >= before + Math.Max(1, batch / 2);

        // ================= S3. A blade of their own =================

        public const int BladeTeacherMin = 8, BladeTeacherKeen = 6, BladePupilMax = 4;

        public static bool BladeSeason(bool summer, bool noSeasons) => summer || noSeasons;

        public static bool BladeTeacher(int melee, bool keen) => melee >= BladeTeacherMin || (keen && melee >= BladeTeacherKeen);

        /// <summary>One who can fight but has never had a weapon of their own (none in hand), with little skill, and the two fond of each other.</summary>
        public static bool BladePupil(int melee, bool unarmed, int teacherOfPupil, int pupilOfTeacher, bool rivals) =>
            !rivals && unarmed && melee <= BladePupilMax && teacherOfPupil >= 5 && pupilOfTeacher >= 5;

        /// <summary>The blade from the stores: one they may take up, the better it is the better.</summary>
        public static float BladeScore(bool canEquip, bool spare, float value) => canEquip && spare ? 1f + Math.Max(0f, value) : -1f;

        /// <summary>Handed over: the blade lies at their feet (within a few cells), in their hands or their pack.</summary>
        public const float HandedReach = 4f;

        // ================= S4. Handing over the kitchen =================

        public const int KitchenOldMin = 6, KitchenPupilMax = 5, KitchenGap = 3;

        /// <summary>The supper: this many simple meals cooked by the younger one, for everyone (at least four, at most eight).</summary>
        public static int SupperMeals(int colonists) => Math.Max(4, Math.Min(8, colonists));

        public static bool KitchenOld(float humanAge, int cooking) => Old(humanAge) && cooking >= KitchenOldMin;

        public static bool KitchenPupil(int oldCooking, int pupilCooking, int oldOfPupil, int pupilOfOld, bool rivals) =>
            !rivals && pupilCooking <= KitchenPupilMax && pupilCooking <= oldCooking - KitchenGap && oldOfPupil >= 0 && pupilOfOld >= 0 && (oldOfPupil >= 5 || pupilOfOld >= 5);

        /// <summary>Cooked: their own record of meals grown by the supper's count (some of it, half at least, as the work allows).</summary>
        public static bool SupperCooked(float now, float before, int meals) => now - before >= Math.Max(2, meals / 2);

        // ================= S5. The winter carving =================

        public const int CarverMin = 6, CarverKeen = 4, CarvingPupilMax = 3, CarvingGap = 4;

        /// <summary>The long evenings: winter, or on land with no seasons any time.</summary>
        public static bool CarvingSeason(bool winter, bool noSeasons) => winter || noSeasons;

        public static bool Carver(int art, bool keen) => art >= CarverMin || (keen && art >= CarverKeen);

        public static bool CarvingPupil(int carverArt, int pupilArt, int carverOfPupil, int pupilOfCarver, bool rivals) =>
            !rivals && pupilArt <= CarvingPupilMax && carverArt - pupilArt >= CarvingGap && carverOfPupil >= 0 && pupilOfCarver >= 0 && (carverOfPupil >= 5 || pupilOfCarver >= 5);

        /// <summary>Watched enough: the pupil's own practice at art grown by this much (the lessons at the bench).</summary>
        public const float CarvingWatched = 600f;

        // ================= W1. Taught to fight =================

        /// <summary>The teen's teacher: the colony's best up close, at least this good and a few levels better than the teen.</summary>
        public const int TaughtMin = 6, TaughtGap = 3;

        public static bool TaughtPair(int teenMelee, int theirs, int teenOfThem, int themOfTeen, bool rivals) =>
            !rivals && theirs >= TaughtMin && theirs >= teenMelee + TaughtGap && teenOfThem >= 0 && themOfTeen >= 0;

        // ================= W2. Out with the hunter =================

        public const int HuntAlongMin = 6, HuntAlongGap = 3;

        public static bool HuntAlongPair(int teenShooting, int hunterShooting, int teenOfHunter, int hunterOfTeen) =>
            hunterShooting >= HuntAlongMin && hunterShooting >= teenShooting + HuntAlongGap && teenOfHunter >= 0 && hunterOfTeen >= 0;

        public const float HuntAlongXpPerHour = 140f;

        // ================= W3. Stone worth carving =================

        /// <summary>Stone or ore worth carving: its stuff makes a piece at least this much more beautiful than plain rock.</summary>
        public const float FineBeauty = 1.25f;

        public const int FineMinCells = 4, FineMaxCells = 10;

        public const float FineReach = 60f;

        public static bool FineStuff(bool stuff, bool carvable, float beautyFactor) => stuff && carvable && beautyFactor >= FineBeauty;

        public static bool FineArtist(int art, bool keen) => art >= 4 || (keen && art >= 2);

        /// <summary>Dug out: two in three of its cells.</summary>
        public static bool FineDug(int dug, int total) => total > 0 && dug * 3 >= total * 2;

        // ================= W4. A seat by the water =================

        /// <summary>Water near enough to walk to of an evening, and no seat already by it.</summary>
        public const float WaterReach = 40f, SeatClear = 6f;

        // ================= W5. Out after game once more =================

        /// <summary>An old one who could shoot (or who hunted much before) and doesn't hunt now.</summary>
        public static bool OnceMore(float humanAge, int shooting, float killsBefore, bool huntsNow) =>
            Old(humanAge) && !huntsNow && (shooting >= 6 || killsBefore >= 10f);

        // ================= W6. Practice blades =================

        /// <summary>An old fighter thinking of those with nothing to hold up close, and blades for at most two of them.</summary>
        public const int BladesOldMin = 6, BladesMax = 2;

        public static bool BladesOld(float humanAge, int melee) => Old(humanAge) && melee >= BladesOldMin;

        /// <summary>How many to make: those who can fight with nothing in hand, less the spare blades in store, two at most.</summary>
        public static int BladesWanted(int unarmed, int spare) => Math.Max(0, Math.Min(BladesMax, unarmed - spare));

        // ================= The ambitions =================

        /// <summary>Everyone able to hold their own: each who can fight at Melee 4 or more (three such people at least).</summary>
        public const int FloorLevel = 4, FloorPeople = 3;

        public static bool FloorPossible(int able, int below) => able >= FloorPeople && below > 0;

        /// <summary>The land's own larder: so many kinds of the land's own game's meat in store at once, so much of each.</summary>
        public const int LarderKinds = 3, LarderEach = 10;

        // ================= Keys =================

        /// <summary>What the rock face keeps: the rock's def and its cells (encoded elsewhere).</summary>
        public static string FaceKey(string rock, string cells) => (rock ?? "") + "|" + (cells ?? "");

        public static bool ReadFaceKey(string key, out string rock, out string cells)
        {
            rock = cells = null;
            if (string.IsNullOrEmpty(key)) return false;
            int i = key.IndexOf('|');
            if (i <= 0 || i == key.Length - 1) return false;
            rock = key.Substring(0, i);
            cells = key.Substring(i + 1);
            return true;
        }

        /// <summary>A number and a count kept together (the animal and the store before; the piece's newest thing).</summary>
        public static string Pair(int a, int b) => a.ToString(CultureInfo.InvariantCulture) + "|" + b.ToString(CultureInfo.InvariantCulture);

        public static bool ReadPair(string key, out int a, out int b)
        {
            a = b = -1;
            if (string.IsNullOrEmpty(key)) return false;
            int i = key.IndexOf('|');
            if (i <= 0 || i == key.Length - 1) return false;
            return int.TryParse(key.Substring(0, i), NumberStyles.Integer, CultureInfo.InvariantCulture, out a)
                   && int.TryParse(key.Substring(i + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
        }
    }
}
