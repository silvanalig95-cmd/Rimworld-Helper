using System;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>
    /// Content round 11, the people (docs/content-round-11-people.md): the rules of its stories, wishes and ambitions without
    /// game types, so Tools/Tests checks them. Who a story or a wish can be about, how much is enough, and how what a story
    /// keeps is written into its key. The code that reads the map is in Round11People.cs.
    /// </summary>
    public static class R11PMath
    {
        // ================= The kitchen garden =================

        /// <summary>A grower good enough to lay out a bed (or keen and learning), and a cook to grow it for.</summary>
        public const int GardenGrowerMin = 4, GardenGrowerKeen = 2, GardenCookMin = 3;

        /// <summary>The grower thinks well enough of the cook, and the cook no ill of the grower.</summary>
        public const int GardenFondness = 5, GardenDislike = -5;

        /// <summary>The bed: about a dozen cells of good ground, no fewer than six, within this many cells of the kitchen.</summary>
        public const int GardenCells = 12, GardenMinCells = 6;

        public const float GardenReach = 16f;

        /// <summary>Good ground for it: the game's soil and better (fertility).</summary>
        public const float GardenFertility = 0.7f;

        public static bool GardenGrower(int plants, bool keen) => plants >= GardenGrowerMin || (keen && plants >= GardenGrowerKeen);

        public static bool GardenPair(int cooking, int growerOfCook, int cookOfGrower) =>
            cooking >= GardenCookMin && growerOfCook >= GardenFondness && cookOfGrower > GardenDislike;

        /// <summary>
        /// When a bed is laid out: in spring, or on land where the growing never stops (the game's endless summer), and only
        /// while things grow outside now.
        /// </summary>
        public static bool GardenSeason(bool spring, bool endlessSummer, bool growingNow) => growingNow && (spring || endlessSummer);

        /// <summary>Sown: at least half the bed has the crop in it.</summary>
        public static bool GardenSown(int sown, int cells) => cells > 0 && sown * 2 >= cells;

        /// <summary>Ready: a third of the bed or more stands ripe (two at least).</summary>
        public static bool GardenRipe(int ripe, int cells) => cells > 0 && ripe >= Math.Max(2, (cells + 2) / 3);

        /// <summary>Nearly there: the crop in the bed has grown most of the way, on average.</summary>
        public const float GardenNearlyGrown = 0.8f;

        /// <summary>Brought in: once nearly grown, two in three of the bed's plants gone again (the colony's growers harvested it).</summary>
        public static bool GardenBroughtIn(bool wasNearlyGrown, int left, int cells) => wasNearlyGrown && cells > 0 && left * 3 <= cells;

        /// <summary>What the story keeps: the bed's zone and the crop.</summary>
        public static string GardenKey(int zoneId, string plant) => zoneId.ToString(CultureInfo.InvariantCulture) + "|" + (plant ?? "");

        public static bool ReadGardenKey(string key, out int zoneId, out string plant)
        {
            zoneId = -1;
            plant = null;
            if (string.IsNullOrEmpty(key)) return false;
            int i = key.IndexOf('|');
            if (i <= 0 || i == key.Length - 1) return false;
            plant = key.Substring(i + 1);
            return int.TryParse(key.Substring(0, i), NumberStyles.Integer, CultureInfo.InvariantCulture, out zoneId) && zoneId >= 0;
        }

        /// <summary>
        /// The crop for a kitchen bed, as a score (higher is better; below zero, not at all): food people eat, sown in the ground,
        /// ripe within a few weeks; a vegetable or fruit before grain, one the colony doesn't grow yet before one it does, and the
        /// quicker the better.
        /// </summary>
        public static float GardenCropScore(bool humanFood, bool drug, bool tree, bool vegetable, bool grownAlready, float growDays)
        {
            if (!humanFood || drug || tree || growDays <= 0f || growDays > 20f) return -1f;
            float s = 10f - growDays * 0.25f;
            if (vegetable) s += 4f;
            if (!grownAlready) s += 3f;
            return s;
        }

        /// <summary>
        /// A crop the colony's growers can sow here (the second review of the lives): the game lets a zone be set to it (its
        /// research, a crop sown only where it grows wild or only in the dark), and it needs no poisoned ground, doesn't die in
        /// the light and isn't a cave's. A bed of one of those was laid out and never sown.
        /// </summary>
        public static bool CropAllowed(bool gameAllows, bool needsPollution, bool diesToLight, bool cavePlant) => gameAllows && !needsPollution && !diesToLight && !cavePlant;

        // ================= A hound for the hunt =================

        /// <summary>A hunter of the colony's: they hunt, and can hit something (Shooting).</summary>
        public const int HoundHunterMin = 4;

        public static bool HoundHunter(int shooting, bool hunts) => hunts && shooting >= HoundHunterMin;

        /// <summary>
        /// An animal for it: the colony's own, no one else's (no master but them, no bond with anyone else), able to learn to go
        /// for game and not knowing it yet.
        /// </summary>
        public static bool HoundAnimal(bool ours, bool masterIsOtherPerson, bool bondedToOther, bool canLearnRelease, bool knowsRelease) =>
            ours && !masterIsOtherPerson && !bondedToOther && canLearnRelease && !knowsRelease;

        // ================= A seat outside =================

        /// <summary>A builder good enough, here long enough to know where people stand about in the evenings.</summary>
        public const int SeatBuilderMin = 5, SeatDaysHere = 10;

        /// <summary>A seat counts as the colony's outside one this near its middle.</summary>
        public const float SeatNear = 22f;

        public static bool SeatBuilder(int construction, float daysHere) => construction >= SeatBuilderMin && daysHere >= SeatDaysHere;

        /// <summary>In summer, or on land where it is always summer.</summary>
        public static bool SeatSeason(bool summer, bool endlessSummer) => summer || endlessSummer;

        /// <summary>
        /// The seat for it, as a score (below zero, not at all): something to sit on that the colony can build, a bench first
        /// (by its name: the game's, Alpha Props' park benches, Vanilla Furniture's), small, and cheap.
        /// </summary>
        public static float SeatScore(bool sittable, bool buildable, int sizeX, int sizeZ, bool namedBench, float marketValue)
        {
            if (!sittable || !buildable || sizeX < 1 || sizeZ < 1 || sizeX * sizeZ > 3) return -1f;
            float s = 10f - Math.Min(8f, marketValue / 50f);
            if (namedBench) s += 6f;
            return s;
        }

        /// <summary>A bench by its name (only things to sit on are asked, so a workbench never comes into it).</summary>
        public static bool BenchName(string defName, string label) => ((defName ?? "") + " " + (label ?? "")).ToLowerInvariant().Contains("bench");

        private static readonly string[] OddSeats = { "throne", "kneel", "sauna", "pew", "toilet", "latrine", "bath", "chamberpot" };

        /// <summary>Something to sit on that is not for an evening outside: a throne, a kneeling cushion, a sauna's bench, a pew, a toilet.</summary>
        public static bool OddSeat(string defName, string label)
        {
            string s = ((defName ?? "") + " " + (label ?? "")).ToLowerInvariant();
            foreach (var o in OddSeats)
                if (s.Contains(o)) return true;
            return false;
        }

        // ================= Talked round =================

        /// <summary>A warden who talks well enough (or keenly), and a prisoner the colony means to win over.</summary>
        public const int TalkerMin = 5, TalkerKeen = 3;

        public static bool Talker(int social, bool keen, bool wardens) => wardens && (social >= TalkerMin || (keen && social >= TalkerKeen));

        /// <summary>What the first visits take off the prisoner's resistance: a share of what is left, at least a little.</summary>
        public const float ResistanceShare = 0.3f, ResistanceMin = 2f;

        public static float ResistanceAfter(float resistance)
        {
            if (resistance <= 0f || float.IsNaN(resistance)) return 0f;
            float off = Math.Max(ResistanceMin, resistance * ResistanceShare);
            return Math.Max(0f, resistance - off);
        }

        /// <summary>The first visits: this many of the warden's own chats with this prisoner (the second review of the lives).</summary>
        public const int TalkedVisits = 2;

        public static bool TalkedEnough(int chats) => chats >= TalkedVisits;

        /// <summary>The game's warden's chats with a prisoner: wearing down resistance, or trying to recruit.</summary>
        public static bool WardenChat(string interaction) => interaction == "BuildRapport" || interaction == "RecruitAttempt";

        /// <summary>What the story keeps of the visits: how many so far, the last entry of the play log read, the warden's record when it began.</summary>
        public static string ChatsKey(int chats, int lastLogId, float baseRecord) =>
            "chats:" + chats.ToString(CultureInfo.InvariantCulture) + ":" + lastLogId.ToString(CultureInfo.InvariantCulture) + ":" + baseRecord.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>Reads <see cref="ChatsKey"/>; an older story's tag (none) reads as nothing counted, every entry still to read.</summary>
        public static bool ReadChats(string tag, out int chats, out int lastLogId, out float baseRecord)
        {
            chats = 0;
            lastLogId = -1;
            baseRecord = 0f;
            if (string.IsNullOrEmpty(tag) || !tag.StartsWith("chats:", StringComparison.Ordinal)) return false;
            var parts = tag.Split(':');
            if (parts.Length != 4) return false;
            bool ok = int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out chats)
                      & int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out lastLogId)
                      & float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out baseRecord);
            if (!ok)
            {
                chats = 0;
                lastLogId = -1;
                baseRecord = 0f;
            }
            return ok;
        }

        // ================= A path to the fields (wish) =================

        /// <summary>
        /// Worth asking for: the way from the door to the fields is long enough to matter and short enough to lay, with this
        /// much bare ground on it.
        /// </summary>
        public const int PathMinLength = 10, PathMaxLength = 50, PathMinBare = 8;

        public static bool PathWorth(int length, int bare) => length >= PathMinLength && length <= PathMaxLength && bare >= PathMinBare;

        /// <summary>Laid: four in five of the cells it named have a floor now.</summary>
        public static bool PathLaid(int laid, int cells) => cells > 0 && laid * 5 >= cells * 4;

        /// <summary>
        /// The floor for the way, as a score (0 or below, none): the cells of the way it will lie on first (soft or wet ground
        /// takes no stone), stone before the rest, then the cheapest. The second review of the lives: the wish named every bare
        /// cell and the soft ground's stone floor, so a way half over mud could never be laid.
        /// </summary>
        public static float PathFloorScore(int fits, bool stony, float costPerCell)
        {
            if (fits <= 0) return 0f;
            return fits * 1000f + (stony ? 100f : 0f) + Math.Max(0f, 99f - Math.Min(99f, costPerCell));
        }

        // ================= Showing the newcomer round (wish) =================

        /// <summary>An old hand (here a month) who talks well enough, and someone who came in the last few days.</summary>
        public const int GuideDaysHere = 30, GuideSocialMin = 4;

        public const float NewcomerDays = 6f;

        public static bool Guide(float daysHere, int social, bool keen) => daysHere >= GuideDaysHere && (social >= GuideSocialMin || keen);

        public static bool Newcomer(float daysHere) => daysHere >= 0f && daysHere <= NewcomerDays;

        // ================= Fruit from the wild (wish) =================

        /// <summary>Worth a wish: this many ripe wild plants of something to eat near the colony.</summary>
        public const int FruitMin = 6, FruitMax = 20;

        public const float FruitReach = 45f;

        public static bool FruitWorth(int ripe) => ripe >= FruitMin;

        /// <summary>In: two in three of the plants it named no longer stand ripe.</summary>
        public static bool FruitIn(int stillRipe, int named) => named > 0 && stillRipe * 3 <= named;

        /// <summary>When the wild things ripen: summer and autumn, or land where it is always summer.</summary>
        public static bool FruitSeason(bool summer, bool autumn, bool endlessSummer) => summer || autumn || endlessSummer;

        // ================= Something made for a friend (wish) =================

        /// <summary>An artist good enough (or keen), and a friend they think a lot of.</summary>
        public const int GiftArtistMin = 4, GiftFondness = 20;

        public static bool GiftArtist(int artistic, bool keen) => artistic >= GiftArtistMin || (keen && artistic >= 2);

        // ================= Blocks of the land's own stone (the stonemason) =================

        /// <summary>The name the game gives a rock's blocks, when its chunk doesn't say.</summary>
        public static string BlocksName(string rock) => string.IsNullOrEmpty(rock) ? null : "Blocks" + rock;
    }
}
