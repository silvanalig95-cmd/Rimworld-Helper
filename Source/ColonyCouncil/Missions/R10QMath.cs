using System;

namespace ColonyCouncil
{
    /// <summary>
    /// Content round 10's six single quests at home (docs/content-round-10-quests.md): each fills a gap the earlier quests left,
    /// a skill none of them asked for, a season or a state of the land none of them read, or someone none of them came from.
    /// </summary>
    public enum R10QQuest
    {
        /// <summary>An old fighter's worn weapon mended at the colony's smithy (Crafting).</summary>
        Mend,
        /// <summary>A roofed shelter with a door and a place to sleep built where their road comes onto the colony's land (Construction).</summary>
        Shelter,
        /// <summary>A seam their prospector found in the colony's rock, dug out and their share stored (Mining).</summary>
        Seam,
        /// <summary>A dish their old one remembers, cooked at the colony's stove from its own stores (Cooking).</summary>
        Dish,
        /// <summary>A strip of grass and brush cut back in the dry months between the colony's land and their fields (Plants).</summary>
        Firebreak,
        /// <summary>The road their carts come in by cleared of deep snow, then their caravan comes through (winter).</summary>
        SnowRoad
    }

    /// <summary>How an old fighter's weapon stands.</summary>
    public enum MendEnd
    {
        Mending,
        /// <summary>Back to its full condition.</summary>
        Mended,
        /// <summary>The time up with half the mending done at least.</summary>
        Half,
        /// <summary>The time up with less than half done.</summary>
        Unmended,
        /// <summary>Destroyed, or no longer on the colony's land.</summary>
        Lost
    }

    /// <summary>How the seam's share stands.</summary>
    public enum SeamEnd
    {
        Digging,
        /// <summary>Their whole share in the colony's stores.</summary>
        All,
        /// <summary>The time up with half their share at least.</summary>
        Part,
        /// <summary>The time up with less than half.</summary>
        None
    }

    /// <summary>How a strip of ground being cleared stands (the firebreak, the snowed-in road).</summary>
    public enum ClearEnd
    {
        Working,
        /// <summary>Nine cells in ten clear.</summary>
        Cleared,
        /// <summary>The time up with half of it clear at least.</summary>
        Half,
        /// <summary>The time up with less than half clear.</summary>
        Not
    }

    /// <summary>
    /// The pure rules of content round 10's six quests at home (the workers in Workers_MissionR10Q.cs and
    /// Workers_MissionR10Q2.cs, what they share in R10QQuests.cs): their kinds, their share of the missions' one draw, the
    /// reward by the asking people's age (the quests at home's own scale, HomeQuestsMath), the days, the work and what counts
    /// as done. No game types, so Tools/Tests can check it.
    /// </summary>
    public static class R10QMath
    {
        public const string MendKind = "r10qmend", ShelterKind = "r10qshelter", SeamKind = "r10qseam", DishKind = "r10qdish", FirebreakKind = "r10qfirebreak",
            SnowRoadKind = "r10qsnowroad";

        /// <summary>Their mission kinds, in the order of <see cref="R10QQuest"/>.</summary>
        public static readonly string[] Kinds = { MendKind, ShelterKind, SeamKind, DishKind, FirebreakKind, SnowRoadKind };

        public static string KindOf(R10QQuest q) => Kinds[(int)q];

        public static bool IsKind(string kind) => kind != null && Array.IndexOf(Kinds, kind) >= 0;

        // ---------------- Pace ----------------

        /// <summary>Each one's base chance, the quests at home's own: a small share of the missions' one draw (MissionPool).</summary>
        public const float BaseChance = 0.3f;

        /// <summary>The same quest not again for this long (days).</summary>
        public const int RestDays = 75;

        // ---------------- The reward ----------------

        /// <summary>The silver each quest is worth before the people's age and the colony's wealth (the seam pays in ore instead).</summary>
        public static void Base(R10QQuest q, out float min, out float max)
        {
            switch (q)
            {
                case R10QQuest.Mend: min = 140f; max = 240f; break;
                case R10QQuest.Shelter: min = 240f; max = 380f; break;
                case R10QQuest.Seam: min = 0f; max = 0f; break;
                case R10QQuest.Dish: min = 110f; max = 190f; break;
                case R10QQuest.Firebreak: min = 140f; max = 240f; break;
                default: min = 120f; max = 200f; break;
            }
        }

        /// <summary>
        /// The reward: the quest's own range (by <paramref name="roll"/>) times the people's age (a tribe 0.8 to a spacer
        /// people 1.3) and the colony's wealth (0.6 to 2), rounded to tens, thirty at least; nothing for the seam.
        /// </summary>
        public static int Reward(R10QQuest q, int age, bool empire, float wealth, float roll)
        {
            Base(q, out float min, out float max);
            if (max <= 0f) return 0;
            float r = Clamp01(roll);
            float w = Math.Max(0.6f, Math.Min(2f, Safe(wealth)));
            return HomeQuestsMath.Tens(Math.Max(30f, (min + (max - min) * r) * HomeQuestsMath.AgeFactor(age, empire) * w));
        }

        /// <summary>The goodwill a quest done well brings.</summary>
        public static int Goodwill(R10QQuest q) => q == R10QQuest.Shelter ? 12 : 10;

        /// <summary>The goodwill a quest failed costs.</summary>
        public static int Penalty(R10QQuest q) => q == R10QQuest.Dish ? 4 : q == R10QQuest.Shelter ? 8 : 6;

        /// <summary>
        /// The whole days a quest names, by <paramref name="roll"/>: the weapon mended within 4 to 6, the shelter built
        /// within 6 to 9, the seam's share stored within 6 to 8, the dish cooked within 3 to 5, the strip cut within 4 to 6,
        /// the road cleared within 3 to 4.
        /// </summary>
        public static int Days(R10QQuest q, float roll)
        {
            int min, max;
            switch (q)
            {
                case R10QQuest.Mend: min = 4; max = 6; break;
                case R10QQuest.Shelter: min = 6; max = 9; break;
                case R10QQuest.Seam: min = 6; max = 8; break;
                case R10QQuest.Dish: min = 3; max = 5; break;
                case R10QQuest.Firebreak: min = 4; max = 6; break;
                default: min = 3; max = 4; break;
            }
            float r = Math.Max(0f, Math.Min(0.999f, Safe(roll)));
            return min + (int)(r * (max - min + 1));
        }

        /// <summary>Half the pay, rounded to tens, for a job half done.</summary>
        public static int HalfPay(int reward) => HomeQuestsMath.Tens(Math.Max(0, reward) * 0.5f);

        // ---------------- An old fighter's weapon mended ----------------

        /// <summary>The weapon comes in at a quarter to a little under half of its condition.</summary>
        public const float WornMin = 0.25f, WornMax = 0.45f;

        public static float Worn(float roll) => WornMin + (WornMax - WornMin) * Clamp01(roll);

        /// <summary>Hours at the bench (in ticks) to mend a weapon from nothing to whole: a worn one takes two to three hours.</summary>
        public const int MendTicksWhole = 9000;

        /// <summary>
        /// The condition one tick at the bench gives back, as a share of the whole: the weapon's whole in
        /// <see cref="MendTicksWhole"/> ticks, faster at a better bench (its work speed, 0.5 to 2).
        /// </summary>
        public static float MendPerTick(float benchSpeed) => Math.Max(0.5f, Math.Min(2f, Safe(benchSpeed) <= 0f ? 1f : benchSpeed)) / MendTicksWhole;

        /// <summary>Experience a tick at the mending gives, through the game's own learning: the game's own rate at a bench's bill.</summary>
        public const float MendXpPerTick = 0.1f;

        /// <summary>How much of the mending is done: the condition won back over the condition that was missing when it came.</summary>
        public static float MendProgress(float startShare, float nowShare)
        {
            float missing = 1f - Clamp01(startShare);
            if (missing <= 0.0001f) return 1f;
            return Clamp01((Clamp01(nowShare) - Clamp01(startShare)) / missing);
        }

        /// <summary>Where the mending stands: gone, whole, else at the time's end half or less, else still mending.</summary>
        public static MendEnd MendOutcome(bool gone, float progress, bool timeUp)
        {
            if (gone) return MendEnd.Lost;
            if (progress >= 0.999f) return MendEnd.Mended;
            if (!timeUp) return MendEnd.Mending;
            return progress >= 0.5f ? MendEnd.Half : MendEnd.Unmended;
        }

        /// <summary>
        /// The weapon still out of reach (in a transport pod, a mod's container) a whole day after the days were up: their
        /// people take it as it is where it lies, so the quest is never open for good. <paramref name="ticksPast"/> since the
        /// deadline.
        /// </summary>
        public static bool MendStuck(int ticksPast) => ticksPast >= DayTicks;

        /// <summary>A day in the game's ticks.</summary>
        public const int DayTicks = 60000;

        /// <summary>The pay by how it ended: all of it mended, half for half the mending, else nothing.</summary>
        public static int MendPay(int reward, MendEnd end) => end == MendEnd.Mended ? Math.Max(0, reward) : end == MendEnd.Half ? HalfPay(reward) : 0;

        // ---------------- A shelter on their road ----------------

        /// <summary>The marked ground: a square this many cells across, its middle this far in from the map's edge.</summary>
        public const int ShelterSize = 9, ShelterFromEdgeMin = 10, ShelterFromEdgeMax = 18;

        /// <summary>The room at least this big inside (cells), and no bigger than the marked ground.</summary>
        public const int ShelterMinCells = 6;

        /// <summary>A shelter: a room walled in and roofed, of six cells or more, with a door and somewhere to sleep.</summary>
        public static bool ShelterReady(bool enclosedRoofed, int cells, bool door, bool sleep) => enclosedRoofed && cells >= ShelterMinCells && door && sleep;

        /// <summary>Hours their surveyor stays to look the shelter over.</summary>
        public const float SurveyHours = 3f;

        // ---------------- A seam in the rock ----------------

        /// <summary>What the seam is worth in all, before the colony's wealth (silver).</summary>
        public const float SeamWorthMin = 420f, SeamWorthMax = 720f;

        /// <summary>The seam's cells: its worth in the ore's own yield and value, three to twelve.</summary>
        public static int SeamCells(float worth, int yield, float unitValue)
        {
            float each = Math.Max(1, yield) * Math.Max(0.1f, Safe(unitValue));
            return Math.Max(3, Math.Min(12, (int)Math.Round(Safe(worth) / each)));
        }

        /// <summary>
        /// Their share: half of what the seam gives at an ordinary miner's yield (three quarters of the whole), so a poor
        /// miner still leaves the colony some, rounded down, one at least.
        /// </summary>
        public const float ShareOfWhole = 0.375f;

        public static int SeamShare(int cells, int yield) => Math.Max(1, (int)Math.Floor(Math.Max(0, cells) * Math.Max(1, yield) * ShareOfWhole));

        /// <summary>Their prospector taps the rock this long before the seam shows (ticks: about an hour).</summary>
        public const int ProspectTicks = 2500;

        /// <summary>
        /// What of their share has come out of the rock: their whole share once the seam is dug out, else the share of its
        /// cells dug (rounded up), nothing while none is. <paramref name="placed"/> the seam's cells, <paramref name="left"/>
        /// those still standing.
        /// </summary>
        public static int SeamDue(int share, int placed, int left)
        {
            if (share <= 0 || placed <= 0) return 0;
            if (left <= 0) return share;
            int dug = Math.Max(0, placed - Math.Min(left, placed));
            return Math.Min(share, (int)Math.Ceiling(share * (double)dug / placed));
        }

        /// <summary>Where the share stands: all of it stored, else at the time's end half of it at least, or less.</summary>
        public static SeamEnd SeamOutcome(int have, int share, bool timeUp)
        {
            if (share > 0 && have >= share) return SeamEnd.All;
            if (!timeUp) return SeamEnd.Digging;
            return have * 2 >= share && have > 0 ? SeamEnd.Part : SeamEnd.None;
        }

        // ---------------- A dish their old one remembers ----------------

        /// <summary>Raw food from the colony's stores for the dish (the game's own units: a fine meal's worth, and a little more).</summary>
        public const int DishIngredients = 12;

        /// <summary>Work at the stove (ticks: about an hour and a half), at the game's own rate of learning for cooking.</summary>
        public const int DishTicks = 3600;

        public const float DishXpPerTick = 0.1f;

        /// <summary>A cook this good (Cooking) makes it as they remember it: a quarter more pay.</summary>
        public const int DishFineCook = 10;

        public static int DishPay(int reward, int cookSkill) => cookSkill >= DishFineCook ? HomeQuestsMath.Tens(Math.Max(0, reward) * 1.25f) : Math.Max(0, reward);

        /// <summary>Hours after it is made before their kin come for it (it is kept aside, forbidden, until then).</summary>
        public const float DishFetchHours = 8f;

        // ---------------- A firebreak in the dry months ----------------

        /// <summary>The strip: this wide, this long, at least this many cells with a plant on them to cut.</summary>
        public const int StripWidth = 4, StripLengthMin = 24, StripLengthMax = 30, StripMinPlants = 40;

        /// <summary>The strip's near side this many cells in from the map's edge.</summary>
        public const int StripFromEdge = 8;

        /// <summary>The dry months: summer, a season the land's climate made dry, or a drought year.</summary>
        public static bool DryMonths(bool summer, bool drySeason, bool drought) => summer || drySeason || drought;

        /// <summary>Where a strip being cleared stands: nine in ten clear, else at the time's end half of it at least, or less.</summary>
        public static ClearEnd ClearOutcome(int left, int start, bool timeUp)
        {
            if (start <= 0 || left * 10 <= start) return ClearEnd.Cleared;
            if (!timeUp) return ClearEnd.Working;
            return left * 2 <= start ? ClearEnd.Half : ClearEnd.Not;
        }

        // ---------------- Their road cleared of snow ----------------

        /// <summary>The road: three cells wide, 18 to 26 long, in from the map's edge toward the colony.</summary>
        public const int RoadWidth = 3, RoadLengthMin = 18, RoadLengthMax = 26;

        /// <summary>Deep snow (the game's depth, 0 to 1): the road is worth clearing when half its cells are this deep.</summary>
        public const float DeepSnow = 0.35f;

        /// <summary>A cell is clear at or under this depth.</summary>
        public const float ClearSnow = 0.1f;

        /// <summary>Snow deep enough on the road to ask: half its cells or more.</summary>
        public static bool Snowed(int deep, int all) => all > 0 && deep * 2 >= all;

        // ---------------- Small helpers ----------------

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));

        private static float Safe(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;
    }
}
