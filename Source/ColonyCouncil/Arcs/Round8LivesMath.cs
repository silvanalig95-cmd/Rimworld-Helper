using System;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>
    /// Content round 8, the colonists' own lives (docs/content-round-8-lives.md): the rules of its stories, wishes and
    /// quirks without game types, so Tools/Tests checks them. Who a story or a wish can be about, how much is enough, and
    /// how what a story keeps is written into its key. The code that reads the map is in Round8Lives.cs.
    /// </summary>
    public static class R8LMath
    {
        // ================= The first hunt =================

        /// <summary>A learner the colony sets to hunt and who is still poor with a bow or a gun.</summary>
        public const int HuntLearnerMax = 8;

        /// <summary>The hunter they learn from: good, and a good deal better than them.</summary>
        public const int HunterMin = 10, HunterLead = 4;

        /// <summary>Wild game on the land, enough head to go out after (not the predators).</summary>
        public const int GameHead = 3;

        public static bool HuntPair(int learner, int hunter) => learner >= 0 && learner <= HuntLearnerMax && hunter >= Math.Max(HunterMin, learner + HunterLead);

        public static bool GameEnough(int head) => head >= GameHead;

        // ================= The seam =================

        /// <summary>A miner who can tell ore from rock, and the size of a seam they pick (a few blocks of one kind, together).</summary>
        public const int SeamMinMining = 3, SeamMinCells = 2, SeamMaxCells = 12;

        /// <summary>How far from where they are a seam may be, in cells.</summary>
        public const float SeamReach = 45f;

        /// <summary>A seam is dug out when half of its blocks or more are gone.</summary>
        public static bool SeamOut(int left, int total) => total > 0 && left >= 0 && left * 2 <= total;

        /// <summary>What the story keeps: the ore's def and the seam's cells (LifeNewMath.Encode).</summary>
        public static string SeamKey(string def, string cells) => (def ?? "") + "|" + (cells ?? "");

        public static bool ReadSeamKey(string key, out string def, out string cells)
        {
            def = cells = null;
            if (string.IsNullOrEmpty(key)) return false;
            int i = key.IndexOf('|');
            if (i <= 0) return false;
            def = key.Substring(0, i);
            cells = key.Substring(i + 1);
            return cells.Length > 0;
        }

        // ================= A dish from home =================

        /// <summary>A cook who has been at the colony long enough to miss where they came from.</summary>
        public const int DishMinCooking = 4;

        public const float DishMinDays = 20f;

        public static bool DishCook(int cooking, float daysHere) => cooking >= DishMinCooking && daysHere >= DishMinDays;

        // ================= Sparring partners =================

        /// <summary>The one who asks is keen and not yet a master; the partner is good, and better than them.</summary>
        public const int SparMaxLevel = 12, SparPartnerMin = 6, SparPartnerLead = 3;

        /// <summary>Evening bouts before the story moves on, and what each finished bout teaches the two.</summary>
        public const int SparBouts = 2;

        public const float SparXpLearner = 300f, SparXpPartner = 100f;

        public static bool SparPair(int mine, int theirs, int opinionMine, int opinionTheirs, bool rivals) =>
            mine >= 0 && mine <= SparMaxLevel && theirs >= Math.Max(SparPartnerMin, mine + SparPartnerLead) && opinionMine >= 0 && opinionTheirs >= 0 && !rivals;

        /// <summary>What the story keeps between bouts: how many were had, and the day of the last one called.</summary>
        public static string SparKey(int bouts, int day) => bouts.ToString(CultureInfo.InvariantCulture) + "|" + day.ToString(CultureInfo.InvariantCulture);

        public static void ReadSparKey(string key, out int bouts, out int day)
        {
            bouts = 0;
            day = -1;
            if (string.IsNullOrEmpty(key)) return;
            var parts = key.Split('|');
            if (parts.Length >= 1) int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out bouts);
            if (parts.Length >= 2 && !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out day)) day = -1;
            if (bouts < 0) bouts = 0;
        }

        /// <summary>One bout a day at most, called in the evening.</summary>
        public static bool BoutDue(int bouts, int lastDay, int today) => bouts < SparBouts && today != lastDay;

        // ================= A day at the water =================

        /// <summary>Warm enough for the water to be welcome, and not so hot that standing out in it is foolish.</summary>
        public const float WaterMinTemp = 22f, WaterMaxTemp = 44f;

        public static bool WaterDay(bool summer, bool hot, float outdoorTemp) => (summer || hot) && outdoorTemp >= WaterMinTemp && outdoorTemp <= WaterMaxTemp;

        // ================= To see the newcomers =================

        /// <summary>A newcomer animal that came onto the land is near enough to walk out to (in cells from the colony's middle).</summary>
        public const float NewcomerReach = 70f;

        // ================= Meat put up for the winter =================

        /// <summary>Raw meat in store worth putting up, and how long the food made of it must keep.</summary>
        public const int PreserveMeat = 60;

        public const float PreserveRotDays = 25f;

        /// <summary>How many to make: a bill of this many.</summary>
        public const int PreserveCount = 3;

        public static bool Keeps(bool rots, float rotDays) => !rots || rotDays >= PreserveRotDays;

        public static bool PreserveWorth(bool autumn, bool realWinter, int meat) => autumn && realWinter && meat >= PreserveMeat;

        /// <summary>Made: at least this many more of it in the colony than when it was asked.</summary>
        public static bool PreserveDone(int have, int baseline, int count) => count > 0 && have - baseline >= count;

        // ================= Mended before the cold =================

        /// <summary>A building is damaged when it is below this share of its hit points; a wish needs this many of them.</summary>
        public const float MendShare = 0.8f;

        public const int MendMin = 5;

        public static bool Damaged(int hp, int max) => max > 0 && hp >= 0 && hp < max * MendShare;

        public static bool MendWorth(bool autumn, bool realWinter, int damaged) => autumn && realWinter && damaged >= MendMin;

        /// <summary>Mended: two in three of those it named are whole again (or gone: a wall pulled down isn't damaged).</summary>
        public static bool Mended(int left, int asked) => asked > 0 && left >= 0 && left * 3 <= asked;

        // ================= Wild herbs gathered =================

        /// <summary>Ripe wild plants whose harvest is medicine, enough to be worth a walk out.</summary>
        public const int HerbsMin = 4;

        public static bool HerbsWorth(int ripe) => ripe >= HerbsMin;

        /// <summary>In: seven in ten of those it named are no longer standing ripe.</summary>
        public static bool HerbsIn(int left, int total) => total > 0 && left >= 0 && left * 10 <= total * 3;

        // ================= The quirks' words over the head =================

        /// <summary>Near enough to the fresh kill to say something over it, in cells; and how fresh is fresh, in hours.</summary>
        public const float KillNear = 4f, FreshKillHours = 6f;

        /// <summary>A kill is fresh for the word over it.</summary>
        public static bool FreshKill(float hoursDead) => hoursDead >= 0f && hoursDead <= FreshKillHours;
    }
}
