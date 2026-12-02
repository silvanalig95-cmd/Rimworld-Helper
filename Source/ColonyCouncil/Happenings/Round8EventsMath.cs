using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 8's events on the map (docs/content-round-8-events.md, R8E-E1 to R8E-E8, the three callers,
    /// the two small troubles of visitors), without game types, so Tools/Tests/Round8EventsTests.cs runs them: when the land is
    /// in the state an event speaks of (a hot summer, a pond drawn back, a boom of game, a winter without snow, an early spring,
    /// hungry grazers), how much is marked or found, and how near a guest or a camp must be to keep someone awake.
    /// </summary>
    public static class R8EMath
    {
        // ---------------- What an event needs (R8ESetting.need) ----------------

        public const string Ripe = "ripe", Eggs = "eggs", Pond = "pond", Boom = "boom", Snowless = "snowless", Overgrown = "overgrown",
            Hungry = "hungry", Early = "early", Ore = "ore", SeaFish = "seafish";

        public static readonly string[] Needs = { Ripe, Eggs, Pond, Boom, Snowless, Overgrown, Hungry, Early, Ore, SeaFish };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Array.IndexOf(Needs, s) >= 0;

        // ---------------- The harvest by night (R8E-E1) ----------------

        /// <summary>Ripe crops in the fields worth a night's harvest.</summary>
        public const int MinRipe = 10;

        /// <summary>
        /// A summer hot enough that the field work is better done in the cool: a hot land (a yearly mean of 26 °C or more), a dry
        /// warm one (20 °C or more with under 600 mm of rain: the deserts and the dry grass), or any land of 14 °C or more in a
        /// summer the climate made a warm one.
        /// </summary>
        public static bool HotSummer(float tileTemp, float rain, bool warmSeason) =>
            tileTemp >= 26f || (tileTemp >= 20f && rain < 600f) || (warmSeason && tileTemp >= 14f);

        // ---------------- The pond drawn back (R8E-E3) ----------------

        /// <summary>Cells of still water drawn back to mud before anyone speaks of it.</summary>
        public const int MinDried = 6;

        /// <summary>The still water has drawn back far enough, and the dry spell that drew it back still runs.</summary>
        public static bool PondDrawnBack(int driedCells, int dryRun) => driedCells >= MinDried && dryRun >= LandMath.SpellDays;

        // ---------------- A year of plenty (R8E-E4) ----------------

        /// <summary>A kind at this many times the land's usual is a boom (WildMath: 1 the usual, 2 twice as many).</summary>
        public const float BoomAt = 1.6f;

        /// <summary>And at least this many of it on the map now, to be seen.</summary>
        public const int MinSeen = 3;

        /// <summary>Small game and grazers boom in a way people notice; hunters following them are another story.</summary>
        public static bool Booming(WildClass cls, float number, int onMap) =>
            (cls == WildClass.SmallGame || cls == WildClass.Grazer) && number >= BoomAt && onMap >= MinSeen;

        // ---------------- A winter without snow (R8E-E5), an early spring (R8E-E8) ----------------

        /// <summary>A winter where snow usually falls, and this year none lies (the climate's snowless season, its winter).</summary>
        public static bool SnowlessWinter(int role, SeasonKind kind, bool snowSeason) => role == 4 && snowSeason && kind == SeasonKind.Snowless;

        /// <summary>A spring the climate made warm: the ground is ready before its usual time.</summary>
        public static bool EarlySpring(int role, SeasonKind kind) => role == 1 && kind == SeasonKind.Warm;

        /// <summary>Wild trees near the colony a winter felling marks: a day's work for a few.</summary>
        public const int FellTrees = 8;

        /// <summary>Wild trees there must be for the felling to be worth asking about.</summary>
        public const int MinTrees = 4;

        /// <summary>Empty cells of the colony's fields a sowing party is worth asking about.</summary>
        public const int MinToSow = 8;

        // ---------------- The jungle at the walls (R8E-E6) ----------------

        /// <summary>Wild growth inside the colony's home area worth cutting back, and the most one answer marks.</summary>
        public const int MinOvergrown = 12, CutBackMax = 30;

        /// <summary>
        /// A wild plant inside the home area that the cutting back takes: never a crop, a grown tree, anything sown or set apart;
        /// a bush, grass, a young tree, a vine. <paramref name="growth"/> 0 to 1.
        /// </summary>
        public static bool CutBack(bool tree, float growth, bool sown, bool special) => !sown && !special && (!tree || growth < 0.5f);

        // ---------------- Deer in the deep snow (R8E-E7) ----------------

        /// <summary>A grazer this hungry (its food need, 0 to 1) can't find enough under the snow.</summary>
        public const float HungryBelow = 0.35f;

        /// <summary>Hungry grazers on the map before the colony notices them.</summary>
        public const int MinHungry = 2;

        public static bool Starving(float food) => food < HungryBelow;

        /// <summary>Hay carried out to them: enough for a few days for a few deer.</summary>
        public const int HayOut = 30;

        // ---------------- The prospector (R8E-C3) ----------------

        /// <summary>
        /// How far from the colony's middle the vein may lie, and the most cells of it marked. Inside the game's radial pattern
        /// (GenRadial: about 56 cells; a wider look logs an error every time, as the prospector's first reach of 60 did).
        /// </summary>
        public const float OreReach = 50f;
        public const int OreMax = 14;

        // ---------------- The small troubles of visitors (R8E-N1, R8E-N2) ----------------

        /// <summary>Guests this near someone's bed in the morning kept them awake (cells).</summary>
        public const float GuestsNear = 8f;

        /// <summary>A camp's fire this near someone's bed kept them awake (cells).</summary>
        public const float CampNear = 26f;

        public static bool Near(float distSquared, float within) => distSquared <= within * within;

        /// <summary>The night the troubles tell of began at this hour of the evening before.</summary>
        public const int NightFrom = 22;

        /// <summary>
        /// The guests or the camp were here through the night: on the map since the night began (<paramref name="ticksHere"/>
        /// since they came, <paramref name="hourNow"/> the morning's hour; 2500 ticks an hour). One come at first light kept
        /// nobody awake.
        /// </summary>
        public static bool HereOvernight(int ticksHere, int hourNow)
        {
            int hours = ((hourNow - NightFrom) % 24 + 24) % 24;
            return ticksHere >= hours * 2500;
        }
    }
}
