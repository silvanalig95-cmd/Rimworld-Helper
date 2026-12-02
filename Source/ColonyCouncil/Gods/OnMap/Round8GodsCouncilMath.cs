using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The content round 8's eight happenings of the gods (docs/content-round-8-gods-council.md; Gods/OnMap/OwnRound8.cs on the
    /// land, Gods/OnMap/Between/BetweenRound8.cs between two of the colony's people), added after every older one: their pace
    /// and what calls each, pure so Tools/Tests reads the same rules. Each is its own god's.
    /// </summary>
    public static partial class OwnHappeningsMath
    {
        /// <summary>The first of the content round 8's happenings in the shared list (added last, so a save keeps its order).</summary>
        public const OwnHappening FirstRound8 = OwnHappening.MurmurFishRain;

        /// <summary>The five on the land, in order.</summary>
        public static readonly OwnHappening[] Round8Land =
        {
            OwnHappening.MurmurFishRain, OwnHappening.MogGraveWatch, OwnHappening.HushWindbreak, OwnHappening.HollinCleanGround, OwnHappening.DucatLostCaravan
        };

        /// <summary>The three between two of the colony's people, in order.</summary>
        public static readonly OwnHappening[] Round8Between = { OwnHappening.DucatRepaid, OwnHappening.UndertowHunger, OwnHappening.MogMouser };

        /// <summary>A happening is one of the content round 8's.</summary>
        public static bool IsRound8(OwnHappening h) => h >= FirstRound8 && h < FirstRound9;

        /// <summary>A happening is one of the content round 8's on the land.</summary>
        public static bool IsRound8Land(OwnHappening h) => Array.IndexOf(Round8Land, h) >= 0;

        /// <summary>Their pace (PaceOf's own for them): each drawn, far apart, on its own reason.</summary>
        public static (float gap, float mean, float ramp) Round8PaceOf(OwnHappening h)
        {
            switch (h)
            {
                case OwnHappening.MurmurFishRain: return (30f, 8f, 20f);
                case OwnHappening.MogGraveWatch: return (20f, 6f, 15f);
                case OwnHappening.HushWindbreak: return (20f, 3f, 10f);
                case OwnHappening.HollinCleanGround: return (30f, 8f, 20f);
                case OwnHappening.DucatLostCaravan: return (40f, 12f, 25f);
                case OwnHappening.DucatRepaid: return (15f, 4f, 10f);
                case OwnHappening.UndertowHunger: return (12f, 3f, 8f);
                case OwnHappening.MogMouser: return (15f, 6f, 15f);
                default: return (30f, 0f, 0f);
            }
        }

        private static GodPaceMath.Trigger Pick(bool any, bool strong) =>
            !any ? GodPaceMath.Trigger.None : strong ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;

        // ================= Murmur: the fish in the rain (R8G-1) =================

        /// <summary>Warm enough for it (degrees), and the day's hours it is looked for.</summary>
        public const float FishRainWarm = 15f;
        public const int FishRainFrom = 9, FishRainTo = 17;

        /// <summary>The spots of open ground the fish lie on, and the fish at each.</summary>
        public const int FishSpotsMin = 3, FishSpotsMax = 5, FishStackMin = 3, FishStackMax = 7;

        /// <summary>
        /// A warm rain falling: on wet land (the jungle, the marsh) any rain, strongly a storm; by the sea, a lake or a river only
        /// a storm (a waterspout's fish); nowhere else.
        /// </summary>
        public static GodPaceMath.Trigger FishRainTrigger(bool raining, bool storm, float outdoorTemp, bool wetLand, bool waterLand)
        {
            if (!raining || float.IsNaN(outdoorTemp) || outdoorTemp < FishRainWarm) return GodPaceMath.Trigger.None;
            if (wetLand) return storm ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
            return waterLand && storm ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;
        }

        // ================= Tamiu: the cat on the graves (R8G-2) =================

        /// <summary>The night hours it is looked for (eight in the evening to five).</summary>
        public static bool GraveWatchHour(int hour) => hour >= 20 || hour < 5;

        /// <summary>How near the dead a wild beast must prowl (cells), and the hours the cat has to get to its place.</summary>
        public const float GraveWatchReach = 20f;
        public const int GraveWatchHours = 2;

        /// <summary>A wild beast of prey near the colony's graves, with a cat to go to them; strongly when one of the colony's dead lies unburied.</summary>
        public static GodPaceMath.Trigger GraveWatchTrigger(bool nearGrave, bool nearBodyLeftOut, bool cat) =>
            !cat ? GodPaceMath.Trigger.None : Pick(nearGrave || nearBodyLeftOut, nearBodyLeftOut);

        // ================= Hush: the snow banked up (R8G-3) =================

        /// <summary>Cold enough (degrees), bitter, the hypothermia that calls it (the game's moderate stage), what is kept of it, and the snow laid.</summary>
        public const float WindbreakCold = -8f, WindbreakBitter = -20f, WindbreakFrom = 0.2f, WindbreakKept = 0.35f, WindbreakSnow = 0.8f;

        /// <summary>The cells of the bank, in a half ring on the open side.</summary>
        public const int WindbreakCells = 7;

        /// <summary>
        /// Someone of the colony out of doors in the hard cold with the game's hypothermia past its moderate stage; strongly in
        /// bitter cold, or for one who holds the Long White, or one of the colony's old.
        /// </summary>
        public static GodPaceMath.Trigger WindbreakTrigger(float outdoorTemp, float hypothermia, bool outdoors, bool holdsOrOld)
        {
            if (!outdoors || float.IsNaN(outdoorTemp) || float.IsNaN(hypothermia) || outdoorTemp > WindbreakCold || hypothermia < WindbreakFrom) return GodPaceMath.Trigger.None;
            return outdoorTemp <= WindbreakBitter || holdsOrOld ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
        }

        /// <summary>The hypothermia left once they are out of the wind: a third of it, never below the game's first stage.</summary>
        public static float WindbreakSeverity(float severity) => float.IsNaN(severity) || severity <= 0f ? 0f : Math.Max(Math.Min(severity, 0.05f), severity * WindbreakKept);

        // ================= Hollin: the clean ground (R8G-4) =================

        /// <summary>The dawn hours it is looked for, how near the tree the poisoned ground is looked at (cells), how much is needed, how much comes clean at most.</summary>
        public const int CleanFrom = 5, CleanTo = 8, CleanPollutedFrom = 6, CleanMost = 24;
        public const float CleanReach = 4.9f;

        /// <summary>One cell in this many of the cleaned ground comes up in grass at once.</summary>
        public const int CleanGrassEvery = 3;

        /// <summary>
        /// The growing season at a home whose ground is poisoned (Biotech's pollution) round a living tree; strongly where two
        /// or more of the colony hold the Rootmother.
        /// </summary>
        public static GodPaceMath.Trigger CleanGroundTrigger(bool pollutionOn, bool growingSeason, int pollutedNearTree, int holders) =>
            !pollutionOn || !growingSeason || pollutedNearTree < CleanPollutedFrom ? GodPaceMath.Trigger.None : Pick(true, holders >= 2);

        /// <summary>How many of the poisoned cells come clean.</summary>
        public static int CleanCells(int polluted) => Math.Max(0, Math.Min(CleanMost, polluted));

        // ================= Ducat: the lost caravan (R8G-5) =================

        /// <summary>The day's hours, the dry days that make any land dry enough, the wind that uncovers it, and how far out it lies (cells).</summary>
        public const int CaravanFrom = 8, CaravanTo = 16, CaravanDryDays = 8;
        public const float CaravanWind = 1f, CaravanNear = 15f, CaravanFar = 40f;

        /// <summary>Its goods: the stacks in its packs, at most this worth (silver) in all.</summary>
        public const int CaravanStacks = 3;
        public const float CaravanWorth = 220f;

        /// <summary>A windy day in a desert (strongly), or in a land long dry, with open ground out past the colony for it to lie on.</summary>
        public static GodPaceMath.Trigger LostCaravanTrigger(bool desert, int dryRun, float wind, bool spot)
        {
            if (!spot || float.IsNaN(wind) || wind < CaravanWind) return GodPaceMath.Trigger.None;
            if (desert) return GodPaceMath.Trigger.Strong;
            return dryRun >= CaravanDryDays ? GodPaceMath.Trigger.Ordinary : GodPaceMath.Trigger.None;
        }

        /// <summary>How many of a good fill its share of the packs' worth (one at least, a stack's own limit at most).</summary>
        public static int CaravanCount(float unitValue, int stacks, int stackLimit)
        {
            if (float.IsNaN(unitValue) || unitValue <= 0f || stacks <= 0) return 0;
            int n = (int)Math.Floor(CaravanWorth / stacks / unitValue);
            return Math.Max(1, Math.Min(Math.Max(1, stackLimit), n));
        }

        // ================= Ducat: a good turn repaid (R8G-6) =================

        /// <summary>The evening hours it is looked for, and how lately the one carried out must have been carried (days).</summary>
        public const int RepaidFrom = 17, RepaidTo = 21;
        public const float RepaidWithinDays = 20f;

        /// <summary>One of the colony carried out of a fight lately by another, both up and free now, with a meal in the stores; strongly a fine one.</summary>
        public static GodPaceMath.Trigger RepaidTrigger(bool carriedOut, bool bothFree, bool meal, bool fineMeal) =>
            !carriedOut || !bothFree || !meal ? GodPaceMath.Trigger.None : Pick(true, fineMeal);

        // ================= The Hunger: fed in the night (R8G-7) =================

        /// <summary>The night hours it is looked for (eight in the evening to two).</summary>
        public static bool HungerHour(int hour) => hour >= 20 || hour < 2;

        /// <summary>The colony's days of food under which it is a hungry time, and under which very hungry; the malnutrition that counts.</summary>
        public const float HungerFoodDays = 3f, HungerStarving = 1f, HungerFrom = 0.1f;

        /// <summary>A hungry time, someone of the colony going hungry, a meal left and another free to carry it; strongly when the stores are nearly bare.</summary>
        public static GodPaceMath.Trigger HungerTrigger(float foodDays, float malnutrition, bool meal, bool other)
        {
            if (!meal || !other || float.IsNaN(foodDays) || float.IsNaN(malnutrition) || foodDays >= HungerFoodDays || malnutrition < HungerFrom) return GodPaceMath.Trigger.None;
            return foodDays < HungerStarving ? GodPaceMath.Trigger.Strong : GodPaceMath.Trigger.Ordinary;
        }

        // ================= Tamiu: the cat in the stores (R8G-8) =================

        /// <summary>A wild beast this small (body size) counts as vermin, and the hours the cat has for it.</summary>
        public const float MouserBodyMax = 0.4f;
        public const int MouserHours = 3;

        /// <summary>
        /// A house cat by its race's name and size (as the gods' belief counts cats: "cat" or "... cat", the game's Cat), no
        /// bigger than one (a great hunting cat is no stray at the door), never an undead one: any mod's breed, for the strays.
        /// </summary>
        public static bool HouseCat(string defName, string label, float bodySize)
        {
            string l = (label ?? "").Trim().ToLowerInvariant(), d = defName ?? "";
            bool cat = d == "Cat" || l == "cat" || l.EndsWith(" cat");
            return cat && !float.IsNaN(bodySize) && bodySize > 0f && bodySize <= 1f && d.IndexOf("Undead", StringComparison.OrdinalIgnoreCase) < 0
                   && l.IndexOf("undead", StringComparison.Ordinal) < 0;
        }

        /// <summary>
        /// A wild beast the cat may go after: small enough, one the game lets a hunter take (its own predators leave some be),
        /// and never one that bursts when it dies (a boomrat's blast and its fire in the stores would hurt the cat and burn the
        /// food, a hurt outside the shared budget).
        /// </summary>
        public static bool MouserPrey(float bodySize, bool predatorPrey, bool bursts) =>
            !float.IsNaN(bodySize) && bodySize <= MouserBodyMax && predatorPrey && !bursts;

        /// <summary>Vermin on the colony's ground with a cat of the colony's free to go after it, and two to come and look; strongly in the stores.</summary>
        public static GodPaceMath.Trigger MouserTrigger(bool vermin, bool inStores, bool cat, bool two) =>
            !vermin || !cat || !two ? GodPaceMath.Trigger.None : Pick(true, inStores);
    }

    /// <summary>
    /// The content round 8's ten council questions (Dilemmas/DilemmaWorkers_Round8.cs; Defs/DilemmaDefs/Rimfolk_Round8_Council.xml):
    /// what calls each, pure so Tools/Tests reads the same rules. The colony's age and another people's are 0 tribal, 1 medieval,
    /// 2 industrial, 3 spacer.
    /// </summary>
    public static class R8GCouncilMath
    {
        // ---------------- The sea too rough ----------------

        /// <summary>A wind this strong (the game's wind speed) makes the water rough, and the stores this short (days) send the fishers out.</summary>
        public const float RoughWind = 1.4f, RoughFoodDays = 8f;

        public static bool RoughWater(bool fishingZone, bool falling, bool storm, float wind, float foodDays) =>
            fishingZone && falling && (storm || !float.IsNaN(wind) && wind >= RoughWind) && !float.IsNaN(foodDays) && foodDays < RoughFoodDays;

        // ---------------- Travellers in the cold ----------------

        /// <summary>The cold that calls it (degrees), the cold that calls it with nobody chilled yet, and the wood the fire takes.</summary>
        public const float TravellersCold = -10f, TravellersBitter = -18f;
        public const int FireWood = 30, MealsOut = 3;

        /// <summary>
        /// The logs the travellers' fire takes from the stores: the answer's, but never more than the fire can hold (the game's
        /// campfire takes twenty; any more would vanish from the stores unburned). Its whole when the fire's hold isn't known.
        /// </summary>
        public static int FireLogs(int wood, float capacity) => float.IsNaN(capacity) || capacity <= 0f ? Math.Max(0, wood) : Math.Max(0, Math.Min(wood, (int)Math.Floor(capacity)));

        public static bool TravellersChilled(float outdoorTemp, bool anyChilled) =>
            !float.IsNaN(outdoorTemp) && outdoorTemp <= TravellersCold && (anyChilled || outdoorTemp <= TravellersBitter);

        // ---------------- The furred one in the heat ----------------

        /// <summary>
        /// The heat outside (degrees), the comfortable warmth at most of a kind made for the cold (six under a plain human's: the
        /// game's heat weakness, a race of the player's mods), how far past it, and the mood under which it tells.
        /// </summary>
        public const float HeatFrom = 30f, ColdMadeComfy = 20f, HeatOver = 6f, HeatMood = 0.6f, CoolerBy = 3f;

        public static bool TooHot(float outdoorTemp, float comfyMax, float mood) =>
            !float.IsNaN(outdoorTemp) && !float.IsNaN(comfyMax) && outdoorTemp >= HeatFrom && comfyMax <= ColdMadeComfy && outdoorTemp >= comfyMax + HeatOver && mood <= HeatMood;

        /// <summary>Another's bedroom cool enough to trade for.</summary>
        public static bool Cooler(float theirs, float other) => !float.IsNaN(theirs) && !float.IsNaN(other) && other <= theirs - CoolerBy;

        // ---------------- The damp floors ----------------

        /// <summary>The wet days that make any land damp, the warmth (degrees), the bare cells a room needs, and the floor laid at most.</summary>
        public const int DampWetDays = 4, BareFrom = 4, FloorOneRoom = 40, FloorAllRooms = 120;
        public const float DampWarm = 12f;

        public static bool Damp(bool wetLand, int wetRun, float outdoorTemp) => (wetLand || wetRun >= DampWetDays) && !float.IsNaN(outdoorTemp) && outdoorTemp >= DampWarm;

        // ---------------- Their fire at the edge ----------------

        /// <summary>The hours it is asked (the afternoon into the evening).</summary>
        public const int TheirFireFrom = 15, TheirFireTo = 20;

        public static bool OtherAge(int theirs, int ours) => theirs >= 0 && ours >= 0 && theirs != ours;

        // ---------------- The hard winter remembered ----------------

        /// <summary>How long one must have been here to remember it (years), and how new one must be to have missed it.</summary>
        public const float OldHandYears = 1f;

        public static bool Remembered(bool autumn, bool hardWinterBefore, bool oldHand, bool newcomer) => autumn && hardWinterBefore && oldHand && newcomer;

        // ---------------- The sleeper's casket ----------------

        /// <summary>An illness this far on, and the body this far behind it.</summary>
        public const float LosingFrom = 0.45f, LosingBy = 0.15f;

        public static bool Losing(float severity, float immunity) => !float.IsNaN(severity) && !float.IsNaN(immunity) && severity >= LosingFrom && immunity + LosingBy < severity;

        // ---------------- Short of power at night ----------------

        /// <summary>The batteries' share left that calls it, the lights on that make it worth it, the hours it is asked.</summary>
        public const float PowerLow = 0.25f;
        public const int LightsOnFrom = 4, PowerFrom = 16, PowerTo = 21;

        public static bool PowerShort(float stored, float capacity, float gain, int lightsOn) =>
            !float.IsNaN(stored) && !float.IsNaN(capacity) && capacity > 0f && stored < capacity * PowerLow && gain < 0f && lightsOn >= LightsOnFrom;

        /// <summary>The hour of first light, when the lights switched off for the night are switched on again.</summary>
        public const int MorningHour = 6;

        /// <summary>Hours from <paramref name="hour"/> to the coming first light (three at least: a night, not a moment).</summary>
        public static int HoursToMorning(int hour)
        {
            int h = ((MorningHour - hour) % 24 + 24) % 24;
            return h < 3 ? h + 24 : h;
        }

        // ---------------- The child afraid of the dark ----------------

        /// <summary>The mood under which the child's fear tells.</summary>
        public const float DarkMood = 0.6f;

        public static bool DarkFear(bool child, bool lightInRoom, bool longNights, float mood) => child && !lightInRoom && longNights && !float.IsNaN(mood) && mood <= DarkMood;

        // ---------------- The newcomer's own ways ----------------

        /// <summary>How new (days with the colony), and the skill they show at least.</summary>
        public const int NewDays = 20, ShowSkillFrom = 6;

        public static bool OtherWays(float daysHere, int theirAge, int ourAge) => !float.IsNaN(daysHere) && daysHere <= NewDays && theirAge >= 0 && ourAge >= 0 && theirAge != ourAge;
    }
}
