using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 9's half of the land and the world (docs/content-round-9-world.md), without game types, so
    /// Tools/Tests/Round9WorldTests.cs runs them: when the land is in the state each of the eight events on the map speaks of,
    /// when the eight council questions are asked, where the four camps come and the five world events start, and how much each
    /// answer marks, digs or finds. The gods' six are below in <see cref="OwnHappeningsMath"/> (their pace and their reasons).
    /// </summary>
    public static class R9WMath
    {
        // ================= Events on the map (R9W-E1 to R9W-E8): what each needs (R9WSetting.need) =================

        public const string Newcomer = "newcomer", Flock = "flock", Fog = "fog", Wreck = "wreck", EarlyCold = "earlycold", Drifted = "drifted",
            Grazers = "grazers", Lean = "lean";

        public static readonly string[] Needs = { Newcomer, Flock, Fog, Wreck, EarlyCold, Drifted, Grazers, Lean };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Array.IndexOf(Needs, s) >= 0;

        /// <summary>The hour is within the window (from and to both in it); a window that wraps past midnight (21 to 4) too; -1 any hour.</summary>
        public static bool HourIn(int hour, int from, int to)
        {
            if (from < 0 || to < 0) return true;
            return from <= to ? hour >= from && hour <= to : hour >= from || hour <= to;
        }

        // ---------------- R9W-E1: fruit from another land ----------------

        /// <summary>Plants of a newcomer kind on the map before anyone takes it for more than a stray, and the most an answer marks.</summary>
        public const int NewcomerPlantsFrom = 3, MarkMax = 30;

        /// <summary>A newcomer kind the event speaks of: a plant, come from another land and not yet one of the land's own (or gone).</summary>
        public static bool NewcomerPlant(bool animal, NewcomerState state, int onMap) => !animal && state == NewcomerState.Arrived && onMap >= NewcomerPlantsFrom;

        // ---------------- R9W-E2: the birds gathering to go ----------------

        /// <summary>Birds of one kind on the land before a flock is seen gathering.</summary>
        public const int FlockFrom = 5;

        /// <summary>A winter this cold or colder ahead sends the land's birds away (WildMath.BirdsLeaveBelow, the living land's own).</summary>
        public static bool BirdsWillGo(float winterMean, bool snowWinter) => snowWinter || !float.IsNaN(winterMean) && winterMean <= WildMath.BirdsLeaveBelow;

        /// <summary>The second half of fall: the flocks gather before they go (days of the season's fifteen).</summary>
        public static bool LateFall(int dayOfSeason) => dayOfSeason >= 7;

        // ---------------- R9W-E3: fog down the hills ----------------

        public const int FogFrom = 15, FogTo = 19;

        /// <summary>A fog over hills or mountains, toward evening.</summary>
        public static bool FogEvening(bool fog, bool highGround, int hour) => fog && highGround && HourIn(hour, FogFrom, FogTo);

        /// <summary>Someone of the colony this far past the home area's edge is out on the hillside (cells from the colony's middle).</summary>
        public const float OutFar = 30f;

        // ---------------- R9W-E4: the wreck at low tide ----------------

        public const int WreckFrom = 5, WreckTo = 9;

        /// <summary>What two bring back from the wreck, and one alone (silver's worth of the colony's own age's things).</summary>
        public const float WreckTwoMin = 140f, WreckTwoMax = 260f, WreckOneMin = 60f, WreckOneMax = 110f;

        // ---------------- R9W-E5: the cold came early ----------------

        /// <summary>A fall the land's climate made a cold one (its role 3, the fall; the kind Cold), or the year without a summer's fall.</summary>
        public static bool EarlyColdNow(int role, SeasonKind kind, YearKind year) => role == 3 && (kind == SeasonKind.Cold || year == YearKind.NoSummer);

        /// <summary>Crops still standing in the fields for the cold to catch.</summary>
        public const int StandingFrom = 8;

        // ---------------- R9W-E6: drifted in ----------------

        public const int DriftFrom = 5, DriftTo = 10;

        /// <summary>Snow this deep against a door to the outside is a drift (the game's snow depth, 0 to 1).</summary>
        public const float DriftDepth = 0.5f;

        /// <summary>Doors drifted in before the colony speaks of it.</summary>
        public const int DriftedDoorsFrom = 1;

        public static bool DriftedIn(int driftedDoors, bool winter) => winter && driftedDoors >= DriftedDoorsFrom;

        // ---------------- R9W-E7: deer in the crops at night ----------------

        public const int NightFrom = 21, NightTo = 4;

        /// <summary>Wild grazers in the colony's fields at night: one is enough to be seen at it.</summary>
        public static bool InTheCrops(int grazersInFields, int hour) => grazersInFields >= 1 && HourIn(hour, NightFrom, NightTo);

        /// <summary>How near the fields a grazer counts as at them (cells).</summary>
        public const float FieldsReach = 6f;

        // ---------------- R9W-E8: the lean winter ----------------

        public const int DuskFrom = 15, DuskTo = 19;

        /// <summary>A winter with the land's prey thin (the living land's lean year) and a hunter of the land near the colony.</summary>
        public static bool LeanWinter(bool winter, bool lean, bool hardWinter, bool hunterNear) => winter && (lean || hardWinter) && hunterNear;

        /// <summary>How near the colony's middle a hunter counts as close (cells).</summary>
        public const float HunterNear = 60f;

        // ================= Council questions (R9W-C1 to R9W-C8) =================

        // ---------------- C1: the long dark ----------------

        public const int LongDarkFrom = 15, LongDarkTo = 19;

        /// <summary>A winter evening on cold land (a cold tile, the tundra or the northern forest), when the dark comes early.</summary>
        public static bool LongDark(bool winter, bool coldLand, int hour) => winter && coldLand && HourIn(hour, LongDarkFrom, LongDarkTo);

        /// <summary>A tile this cold in its yearly mean is cold land for the long dark.</summary>
        public const float ColdTile = 2f;

        // ---------------- C2: which trees for the winter ----------------

        /// <summary>Wild trees out on the land, and trees by the walls, enough to choose between (the woodpile's want is YearFour.WoodShort's).</summary>
        public const int WildTreesFrom = 8, WallTreesFrom = 3;

        // ---------------- C3: a cellar in the hill ----------------

        /// <summary>Food that spoils this much in the stores, in a room this warm, before the cook speaks of it.</summary>
        public const int SpoilingFrom = 60;
        public const float WarmStore = 10f;

        /// <summary>How far from the colony's middle the rock face may be (cells), and the cells a cold room and a niche are dug to.</summary>
        public const float RockReach = 28f;
        public const int CellarCells = 9, NicheCells = 4;

        // ---------------- C4: the beachcomber ----------------

        public const int ShoreFrom = 5, ShoreTo = 8;

        /// <summary>What one finds walking the shore at first light, and two (silver's worth of the colony's own age's things).</summary>
        public const float ShoreOneMin = 50f, ShoreOneMax = 100f, ShoreTwoMin = 80f, ShoreTwoMax = 160f;

        // ---------------- C5: the felled ground ----------------

        /// <summary>A felled patch near the colony (cells from its middle), the most young trees planted on it, and the most scrub cut.</summary>
        public const float FelledReach = 45f;
        public const int SaplingsOnFelled = 6, ScrubMax = 30, OpenCellsFrom = 6;

        /// <summary>A patch the colony felled, still coming back (grass or brush), with open ground on it for young trees.</summary>
        public static bool FelledComingBack(bool felled, bool done, int openCells) => felled && !done && openCells >= OpenCellsFrom;

        // ---------------- C6: the herd on the hills ----------------

        /// <summary>The colony's grazing animals out past its home ground (cells from the middle) before anyone worries about the snow.</summary>
        public const float HerdOutFar = 25f;
        public const int HerdOutFrom = 3, HayOut = 30;

        /// <summary>Fall on high ground, the colony's herd out on it, and the cold coming (the day's mean at 5 °C or below).</summary>
        public static bool HerdUpHigh(bool fall, bool highGround, int herdOut, float outdoorTemp) =>
            fall && highGround && herdOut >= HerdOutFrom && !float.IsNaN(outdoorTemp) && outdoorTemp <= 5f;

        // ---------------- C7: learning to swim ----------------

        /// <summary>Warm enough for the children in the water (degrees outside).</summary>
        public const float SwimWarm = 22f;

        public static bool SwimWeather(bool summer, float outdoorTemp, bool water, int children) =>
            summer && water && children > 0 && !float.IsNaN(outdoorTemp) && outdoorTemp >= SwimWarm;

        // ---------------- C8: more fruit than anyone can eat ----------------

        /// <summary>Fruit and vegetables in the stores this many and spoiling within this many days.</summary>
        public const int GlutFrom = 80;
        public const float GlutDays = 3f;

        public static bool Glut(int spoilingSoon, bool harvestSeason) => harvestSeason && spoilingSoon >= GlutFrom;

        // ================= Camps (R9W-K1 to R9W-K4) =================

        /// <summary>Shepherds on the high pasture: hills or mountains, the warm half of the year, grass enough.</summary>
        public static bool ShepherdsFit(bool highGround, bool warmHalf) => highGround && warmHalf;

        /// <summary>Eel-trappers: marsh or wet ground with water to set the traps in, out of the frost.</summary>
        public static bool TrappersFit(bool marsh, bool wetLand, bool water, float outdoorTemp) =>
            (marsh || wetLand) && water && !float.IsNaN(outdoorTemp) && outdoorTemp > 2f;

        /// <summary>Swineherds at the pannage: the fall, wooded land, grown trees enough near the colony for the mast.</summary>
        public static bool SwineherdsFit(bool fall, bool wooded, int grownTrees) => fall && wooded && grownTrees >= 20;

        /// <summary>Naturalists: something new on the land (a newcomer kind, plant or beast), or a boom of game the region talks of.</summary>
        public static bool NaturalistsFit(int newcomers, bool boom) => newcomers > 0 || boom;

        /// <summary>The fleece the shepherds sell, the eels, the cured pork, a pig sold live (silver).</summary>
        public const int FleeceCount = 40, EelCount = 25, PorkCount = 30;

        // ================= World events (R9W-W1 to R9W-W5) =================

        /// <summary>The pass closing: high ground, the fall or the start of winter.</summary>
        public static bool PassFits(bool highGround, bool fallOrWinter) => highGround && fallOrWinter;

        /// <summary>A year of game: the land's own wild numbers at 1.6 times the usual or more for a grazer or small game kind.</summary>
        public const float GameYearAt = 1.6f;

        public static bool GameYear(float bestNumber) => !float.IsNaN(bestNumber) && bestNumber >= GameYearAt;

        /// <summary>The pressing: a land where fruit and grain grow well enough to press (a growing season), in the fall.</summary>
        public static bool PressingFits(float tileTemp, bool fall) => fall && !float.IsNaN(tileTemp) && tileTemp >= 6f && tileTemp <= 26f;

        /// <summary>The bog road: marsh or wet low land.</summary>
        public static bool BogRoadFits(bool marsh, bool wetLand, bool highGround) => marsh || wetLand && !highGround;

        /// <summary>The frost fair: winter on a river or a lake, cold enough for the water to freeze hard (the tile's yearly mean).</summary>
        public static bool FrostFairFits(bool winter, bool water, float tileTemp) => winter && water && !float.IsNaN(tileTemp) && tileTemp <= 8f;
    }

    /// <summary>
    /// The content round 9's six happenings of the gods (docs/content-round-9-world.md; Gods/OnMap/OwnRound9.cs on the land,
    /// Gods/OnMap/Between/BetweenRound9.cs between two of the colony's people), added after every older one: their pace and what
    /// calls each. Each comes only for a reason of its god's own on the map (a deed in its domain, believers, its place), never on
    /// a condition nearly always true, with a low base chance; the one door its chance goes through is R9GGods.Calls.
    /// </summary>
    public static partial class OwnHappeningsMath
    {
        /// <summary>The first of the content round 9's happenings in the shared list (added last, so a save keeps its order).</summary>
        public const OwnHappening FirstRound9 = OwnHappening.HeliosSaplings;

        /// <summary>The three on the land, in order.</summary>
        public static readonly OwnHappening[] Round9Land = { OwnHappening.HeliosSaplings, OwnHappening.MurmurSpring, OwnHappening.MogStrayCat };

        /// <summary>The three between two of the colony's people, in order.</summary>
        public static readonly OwnHappening[] Round9Between = { OwnHappening.CirrusFireRain, OwnHappening.BellwetherNaming, OwnHappening.SmoulderForgeNight };

        /// <summary>A happening is one of the content round 9's.</summary>
        public static bool IsRound9(OwnHappening h) => h >= FirstRound9;

        /// <summary>A happening is one of the content round 9's on the land.</summary>
        public static bool IsRound9Land(OwnHappening h) => Array.IndexOf(Round9Land, h) >= 0;

        /// <summary>Their pace (PaceOf's own for them): each drawn, far apart, on its own reason, with a low base chance.</summary>
        public static (float gap, float mean, float ramp) Round9PaceOf(OwnHappening h)
        {
            switch (h)
            {
                case OwnHappening.HeliosSaplings: return (30f, 10f, 20f);
                case OwnHappening.MurmurSpring: return (40f, 12f, 25f);
                case OwnHappening.MogStrayCat: return (40f, 12f, 25f);
                case OwnHappening.CirrusFireRain: return (30f, 4f, 10f);
                case OwnHappening.BellwetherNaming: return (15f, 6f, 12f);
                case OwnHappening.SmoulderForgeNight: return (20f, 10f, 20f);
                default: return (30f, 0f, 0f);
            }
        }

        private static GodPaceMath.Trigger R9Pick(bool any, bool strong) =>
            !any ? GodPaceMath.Trigger.None : strong ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;

        // ================= Helios: the saplings taken (R9W-G1) =================

        /// <summary>The sunrise hours it is looked for, the young trees the colony planted that call it, the growth each is given, and how young a tree still counts.</summary>
        public const int SaplingsFrom = 5, SaplingsTo = 8, SaplingsCallFrom = 3, SaplingsMost = 12;
        public const float SaplingGrowth = 0.15f, SaplingYoung = 0.6f;

        /// <summary>
        /// The colony planted young trees (by hand, still young), a clear sunrise in the growing season, and someone of it holds
        /// the sun; strongly where they were planted on ground the colony felled, where two or more hold him, or by his place.
        /// </summary>
        public static GodPaceMath.Trigger SaplingsTrigger(bool clearGrowingDawn, int planted, int holders, bool onFelled, bool place) =>
            !clearGrowingDawn || planted < SaplingsCallFrom || holders < 1 ? GodPaceMath.Trigger.None : R9Pick(true, onFelled || holders >= 2 || place);

        /// <summary>A planted tree's growth after: <see cref="SaplingGrowth"/> more, never past the young tree's mark.</summary>
        public static float SaplingGrown(float growth) => float.IsNaN(growth) ? 0f : Math.Max(growth, Math.Min(SaplingYoung, growth + SaplingGrowth));

        // ================= Murmur: the spring on the hillside (R9W-G2) =================

        /// <summary>The dawn hours, the dry days that call it, the spring's cells, and how far out from the colony it may rise (cells).</summary>
        public const int SpringFrom = 4, SpringTo = 7, SpringDryDays = 8, SpringCellsMin = 2, SpringCellsMax = 4;
        public const float SpringNear = 12f, SpringFar = 40f;

        /// <summary>A dry spell of eight days or more, someone of the colony holding Murmur, and ground for a spring; strongly on high ground, by two holders or by its place.</summary>
        public static GodPaceMath.Trigger SpringTrigger(int dryRun, int holders, bool spot, bool highGround, bool place) =>
            dryRun < SpringDryDays || holders < 1 || !spot ? GodPaceMath.Trigger.None : R9Pick(true, highGround || holders >= 2 || place);

        // ================= Tamiu: the stray cat on the doorstep (R9W-G3) =================

        /// <summary>The dawn hours, the cold of the night that calls it (°C), the bitter cold, and the cats the colony keeps at most for one to come.</summary>
        public const int StrayFrom = 5, StrayTo = 8, StrayCatsMax = 2;
        public const float StrayCold = -5f, StrayBitter = -15f;

        /// <summary>
        /// A hard cold dawn, a door to the outside, the colony keeping few cats, and someone of it holding the great cat; strongly
        /// in bitter cold, by two holders or by her place.
        /// </summary>
        public static GodPaceMath.Trigger StrayCatTrigger(float outdoorTemp, bool door, int cats, int holders, bool place)
        {
            if (!door || float.IsNaN(outdoorTemp) || outdoorTemp > StrayCold || cats > StrayCatsMax || holders < 1) return GodPaceMath.Trigger.None;
            return R9Pick(true, outdoorTemp <= StrayBitter || holders >= 2 || place);
        }

        // ================= Cirrus: the rain on the fire (R9W-G4) =================

        /// <summary>Fires burning on or near the colony's home ground before it calls (the game's own fires), how near (cells), and how near the two beating it out stand.</summary>
        public const int FireRainFrom = 3;
        public const float FireRainNear = 12f, FightersNear = 15f;

        /// <summary>Two of the colony beating out a fire at its edge, no rain falling, the colony holding the sky; strongly when one of the two holds it.</summary>
        public static GodPaceMath.Trigger FireRainTrigger(int firesNear, bool twoFighting, bool raining, int holders, bool oneHolds) =>
            raining || !twoFighting || firesNear < FireRainFrom || holders < 1 ? GodPaceMath.Trigger.None : R9Pick(true, oneHolds);

        // ================= Bellwether: the newborn named (R9W-G5) =================

        /// <summary>A newborn of the colony's own herd this young (hours) calls it, and the practice each of the two has with animals.</summary>
        public const int NamingNewbornHours = 18;
        public const float NamingXp = 150f;

        /// <summary>A newborn in the herd, two to look at it, and the colony holding the Old Horn; strongly when one of the two holds him.</summary>
        public static GodPaceMath.Trigger NamingTrigger(bool newborn, bool two, int holders, bool oneOfTwoHolds) =>
            !newborn || !two || holders < 1 ? GodPaceMath.Trigger.None : R9Pick(true, oneOfTwoHolds);

        // ================= Smoulder: the forge at night (R9W-G6) =================

        /// <summary>The night hours, how near the forge one must be to come and watch (cells), and what the watcher learns.</summary>
        public const int ForgeFrom = 20, ForgeTo = 1;
        public const float ForgeNear = 30f, ForgeXp = 300f;

        public static bool ForgeHour(int hour) => R9WMath.HourIn(hour, ForgeFrom, ForgeTo);

        /// <summary>Someone at the colony's forge in the night, another awake to come and watch, and the colony holding Smoulder; strongly when the smith holds him.</summary>
        public static GodPaceMath.Trigger ForgeTrigger(bool atForge, bool night, bool watcher, int holders, bool smithHolds) =>
            !atForge || !night || !watcher || holders < 1 ? GodPaceMath.Trigger.None : R9Pick(true, smithHolds);
    }
}
