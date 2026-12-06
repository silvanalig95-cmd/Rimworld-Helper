using System;

namespace ColonyCouncil
{
    /// <summary>
    /// How many camps come to the colony's land (the setting "How many camps", the player's request of 8 November 2026: "my
    /// current map is quite huge, so i don't mind a fair amount of camps ... maybe i can set a setting slider for different
    /// levels of amount of camps possible"). Usual is one or two a year. Since 3 December 2026 the level sets only how often
    /// they come, never how many may stand at once (the player: "the different camp frequency settings should impact how many
    /// camps occur, but never restrict how many camps can be on at the same time"): that is the map's room alone.
    /// </summary>
    public enum CampCrowd
    {
        Rare,
        Usual,
        Many,
        Crowded
    }

    /// <summary>
    /// The levels' numbers and the rules for camps side by side (Camps/CampCrowds.cs): each level's daily chance (with no
    /// rest after a camp leaves since 3 December 2026); how many may stand at once, by the map's size and open ground alone
    /// (a small map never takes more than one or two, a huge one four, at every level); how far apart two camps keep; and
    /// that two peoples at war with each other never camp on the same map, unless one came to attack the other. Pure (no
    /// game types), so Tools/Tests checks it.
    /// </summary>
    public static class CampCrowdMath
    {
        // ---------------- The levels ----------------

        /// <summary>
        /// The rest after a camp left that the levels once had, in days, before the next could come: no longer kept (the
        /// player, 3 December 2026: "i don't think there should be a "cooldown" for camps, there chance should allow for
        /// variety, two or more camps in short time or stretches without them"). The daily chance is worked out from it, so
        /// as many camps come in a year as with it (<see cref="DailyChance"/>).
        /// </summary>
        public static float FormerRestDays(CampCrowd c)
        {
            switch (c)
            {
                case CampCrowd.Rare: return 22f;
                case CampCrowd.Many: return 5f;
                case CampCrowd.Crowded: return 1f;
                default: return 15f;
            }
        }

        /// <summary>The daily chance the levels had after that rest.</summary>
        public static float FormerChance(CampCrowd c)
        {
            switch (c)
            {
                case CampCrowd.Rare: return 0.03f;
                case CampCrowd.Many: return 0.12f;
                case CampCrowd.Crowded: return 0.3f;
                default: return 0.05f;
            }
        }

        /// <summary>
        /// The days a camp's stay once kept the next one away, at the levels that took one camp at a time (Rare and Usual:
        /// a stay of about five days, the camps' kinds' own <c>days</c> on average); none at the levels that took more.
        /// </summary>
        public static float FormerStayDays(CampCrowd c) => c == CampCrowd.Rare || c == CampCrowd.Usual ? 5f : 0f;

        /// <summary>
        /// Each day's chance that a camp comes, while one could (CampTimer), with no rest after the last and whether or not
        /// others are here: as many camps in a year as the former stay, rest and chance gave, 1 / (stay + rest ×
        /// <paramref name="restShare"/> + 1 / (chance × <paramref name="chanceBoost"/>)). About 1.7 in 100 at Rare (about one
        /// camp a year of 60 days), 2.5 at Usual (one or two), 7.5 at Many (four or five), 23 at Crowded (about fourteen). So
        /// two camps may come within days of each other, even stand side by side, or none come for a long while: at Usual
        /// the next comes within a week about one time in six, a camp finds another still here about one time in eight, and
        /// none comes for 80 days about one time in eight. <paramref name="restShare"/> is what shortened the rest (a colony
        /// of good hosts, ColonyTraitDef.campGap; a remote home, TravelMath.GapFactor), <paramref name="chanceBoost"/> what
        /// raised the chance (a remote home, TravelMath.CampChance; the storyteller's leaning, StoryDirection): each brings
        /// as many more camps a year as it did.
        /// </summary>
        public static float DailyChance(CampCrowd c, float restShare = 1f, float chanceBoost = 1f)
        {
            float chance = FormerChance(c) * Math.Max(0f, chanceBoost);
            if (chance <= 0f) return 0f;
            float wait = FormerStayDays(c) + FormerRestDays(c) * Math.Max(0f, restShare) + 1f / chance;
            return wait <= 0f ? 1f : Math.Min(1f, 1f / wait);
        }

        // ---------------- The map's room ----------------

        /// <summary>Below this many cells (225 by 225 is 50,625) a map takes one camp at most.</summary>
        public const int SmallCells = 45000;
        /// <summary>Below this (250 by 250 is 62,500) two at most.</summary>
        public const int MediumCells = 57000;
        /// <summary>Below this (275 by 275 is 75,625) three at most; this or more, four.</summary>
        public const int LargeCells = 70000;

        /// <summary>The most camps a map of this many cells takes.</summary>
        public static int SizeCap(int cells) => cells < SmallCells ? 1 : cells < MediumCells ? 2 : cells < LargeCells ? 3 : 4;

        /// <summary>Below this share of the map open to a camp (ground a fire could stand on, clear of the colony), one camp fewer.</summary>
        public const float SomeRoom = 0.3f;
        /// <summary>Below this share, one camp only.</summary>
        public const float LittleRoom = 0.12f;

        /// <summary>
        /// How many camps may visit this map at once, at every level of "How many camps": as many as the map's size takes,
        /// one fewer on a map mostly mountain, marsh, water or colony, one only on a map with little open ground left; never
        /// fewer than one.
        /// </summary>
        public static int Cap(int cells, float openShare)
        {
            int cap = SizeCap(cells);
            if (openShare < LittleRoom) cap = 1;
            else if (openShare < SomeRoom) cap--;
            return Math.Max(1, cap);
        }

        /// <summary>
        /// What keeps another camp from coming for the camps already here: "here" while the land takes one and one is here,
        /// "full" while it takes more and they are all here; null while there is room for another.
        /// </summary>
        public static string Full(int here, int cap) => here <= 0 || here < cap ? null : cap <= 1 ? "here" : "full";

        // ---------------- Keeping apart ----------------

        /// <summary>
        /// Fewest cells between two camps' fires: their own sites, each its reach round its fire (CampBuildMath.Reach) and
        /// a dozen cells of open ground between, never one camp's beds by another's fire.
        /// </summary>
        public const int Apart = 2 * CampBuildMath.Reach + 12;

        /// <summary>Two camps' fires far enough apart.</summary>
        public static bool FarEnough(int ax, int az, int bx, int bz)
        {
            int dx = ax - bx, dz = az - bz;
            return dx * dx + dz * dz >= Apart * Apart;
        }

        /// <summary>
        /// Two peoples may both camp on the colony's land: not while at war with each other, unless the one is here to attack
        /// the other (Camps/CampRaid.cs).
        /// </summary>
        public static bool MayShare(bool atWar, bool attack) => !atWar || attack;

        /// <summary>
        /// Two peoples at war may now and then camp on the same land after all (NPC mind 5, the player: "I would also love
        /// that people at war with each other can appear on the map at the same time and then fight each other"): the
        /// chance a people at war with one camped here is let come that day, by the "bad events" setting
        /// (Camps/NpcMeetWar.cs has what follows).
        /// </summary>
        public const float WarShareChance = 0.3f;

        /// <summary>The camp's choice of people: at peace with those camped here, or at war and let come that day (<paramref name="roll"/> the day's, 0 to 1).</summary>
        public static bool MayCampBeside(bool atWar, float roll, float bad) => !atWar || roll < WarShareChance * Math.Max(0f, Math.Min(2f, bad));
    }
}
