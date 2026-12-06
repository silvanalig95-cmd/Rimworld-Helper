using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How a camp's stock of something stands against what it wants in hand (its food, its firewood).</summary>
    public enum StockLevel
    {
        /// <summary>What they want for the rest of their stay, or more.</summary>
        Enough,
        /// <summary>A little short: nobody goes for it yet.</summary>
        Little,
        /// <summary>Short: one of them sees to it.</summary>
        Short,
        /// <summary>Nearly out: more of them see to it.</summary>
        Low,
        /// <summary>None left.</summary>
        Out
    }

    /// <summary>How much room a camp's stores have left.</summary>
    public enum RoomLevel
    {
        Plenty,
        Some,
        Nearly,
        Full,
        /// <summary>Full, and goods of theirs lying out with nowhere to go.</summary>
        Over
    }

    /// <summary>When a group came, in words.</summary>
    public enum StaySince
    {
        Today,
        Yesterday,
        FewDays,
        SomeDays,
        LongWhile
    }

    /// <summary>How long a group means to stay, in words (never a countdown).</summary>
    public enum StayUntil
    {
        Unknown,
        /// <summary>Setting off now.</summary>
        Leaving,
        /// <summary>Within a few hours.</summary>
        Soon,
        WithinDay,
        DayOrTwo,
        FewDays,
        Week,
        LongWhile,
        /// <summary>Settled on the land for good (a camp holding the land).</summary>
        ForGood
    }

    /// <summary>How a group stands toward the colony: their people's goodwill, and a camp's unease with it.</summary>
    public enum GroupWarmth
    {
        Wary,
        Cool,
        Fair,
        Warm,
        Close
    }

    /// <summary>What a moment of a group's stay was like for the colony, as it was told.</summary>
    public enum MomentTone
    {
        Neutral,
        Good,
        Bad,
        /// <summary>A question for the colony (a choice letter).</summary>
        Asked
    }

    /// <summary>The part of the day something happened in.</summary>
    public enum DayPart
    {
        Night,
        Morning,
        Afternoon,
        Evening
    }

    /// <summary>How thinned the trees or the game round a camp are by what it has taken.</summary>
    public enum ThinLevel
    {
        Untouched,
        Little,
        /// <summary>Thinned: they take less now.</summary>
        Thinned,
        /// <summary>Much thinned: they take little or none.</summary>
        Much
    }

    /// <summary>
    /// A group's page in the inspect window (NPC mind 7, the player's go of 5 December 2026: "A camp's (and a caravan's) page
    /// in the inspect window: their stock of food, room and wood as bars with the game's icons, each person's portrait with
    /// what they do and want, a pill for their mood"; UI/ITab_Pawn_Group.cs, UI/GroupPageView.cs, Camps/CampPage.cs): the words
    /// for its stocks, its stay, its warmth toward the colony and the thinning of the land round a camp; when a moment of
    /// the stay happened; what is kept of the moments (Camps/StayMoments.cs); the page's sizes. Pure, for the tests.
    /// </summary>
    public static class GroupPageMath
    {
        // ---------------- Stocks ----------------

        /// <summary>How full a bar is: what they have against what they want (a full bar with nothing wanted).</summary>
        public static float Fill(float have, float want)
        {
            if (float.IsNaN(have) || want <= 0f) return 1f;
            return Clamp01(have / want);
        }

        /// <summary>
        /// A stock's level by how short of it they are (0 none short, 1 nothing left): enough, a little short below the
        /// point where one of them goes for it (<paramref name="oneGoes"/>), short below the point where more do
        /// (<paramref name="moreGo"/>), nearly out, out.
        /// </summary>
        public static StockLevel Level(float urgency, float oneGoes, float moreGo)
        {
            if (float.IsNaN(urgency) || urgency <= 0.02f) return StockLevel.Enough;
            if (urgency < oneGoes) return StockLevel.Little;
            if (urgency < moreGo) return StockLevel.Short;
            return urgency < 0.999f ? StockLevel.Low : StockLevel.Out;
        }

        /// <summary>Their food's level, by the camp mind's own points (CampMindMath: a third short one goes, two thirds more).</summary>
        public static StockLevel FoodLevel(float urgency) => Level(urgency, CampMindMath.FoodOneGoes, CampMindMath.FoodTwoGo);

        /// <summary>Their firewood's level, by the give and take's own point (NpcGiveTakeMath.WoodShort) and two thirds.</summary>
        public static StockLevel WoodLevel(float urgency) => Level(urgency, NpcGiveTakeMath.WoodShort, 0.67f);

        /// <summary>How bad a stock's level is for its colour: 0 good, 1 calm, 2 soon, 3 bad.</summary>
        public static int Badness(StockLevel l) => l == StockLevel.Enough ? 0 : l == StockLevel.Little ? 1 : l == StockLevel.Short ? 2 : 3;

        /// <summary>How bad a store's room is for its colour: 0 good, 1 calm, 2 soon, 3 bad.</summary>
        public static int Badness(RoomLevel l) => l == RoomLevel.Plenty ? 0 : l == RoomLevel.Some ? 1 : l == RoomLevel.Nearly ? 2 : 3;

        /// <summary>The room their stores have: the share of their places in use; full with goods lying out is more than full.</summary>
        public static RoomLevel Room(int used, int capacity, bool lyingOut)
        {
            if (capacity <= 0) return lyingOut ? RoomLevel.Over : RoomLevel.Full;
            float share = Math.Max(0, used) / (float)capacity;
            if (share >= 0.999f) return lyingOut ? RoomLevel.Over : RoomLevel.Full;
            if (lyingOut) return RoomLevel.Nearly;
            return share < 0.5f ? RoomLevel.Plenty : share < 0.85f ? RoomLevel.Some : RoomLevel.Nearly;
        }

        /// <summary>The share of their stores' places in use, for the bar.</summary>
        public static float RoomFill(int used, int capacity) => capacity <= 0 ? 1f : Clamp01(Math.Max(0, used) / (float)capacity);

        /// <summary>Places a store cell holds: the building's own (a shelf holds several stacks a cell), at least one.</summary>
        public static int PerCell(int maxItemsInCell) => Math.Max(1, maxItemsInCell);

        // ---------------- The stay ----------------

        /// <summary>When they came, by the local days between: today, yesterday, a few days ago, some days ago (about a week), a long while.</summary>
        public static StaySince Since(int dayNow, int dayCame)
        {
            int d = dayNow - dayCame;
            if (d <= 0) return StaySince.Today;
            if (d == 1) return StaySince.Yesterday;
            if (d <= 3) return StaySince.FewDays;
            return d <= 9 ? StaySince.SomeDays : StaySince.LongWhile;
        }

        /// <summary>
        /// How long they mean to stay, in words: setting off now, soon (within six hours), within the day, a day or two
        /// (two and a half days), a few days (a week), about a week (a fortnight), a long while; settled for good; or not
        /// known (a stay whose end the colony can't tell: a story keeps it).
        /// </summary>
        public static StayUntil Until(int ticksLeft, bool known, bool forGood, bool leaving, int ticksPerHour = 2500)
        {
            if (leaving) return StayUntil.Leaving;
            if (forGood) return StayUntil.ForGood;
            if (!known || ticksLeft < 0) return StayUntil.Unknown;
            float hours = ticksLeft / (float)Math.Max(1, ticksPerHour);
            if (hours < 6f) return StayUntil.Soon;
            if (hours < 24f) return StayUntil.WithinDay;
            if (hours < 60f) return StayUntil.DayOrTwo;
            if (hours < 168f) return StayUntil.FewDays;
            return hours < 360f ? StayUntil.Week : StayUntil.LongWhile;
        }

        /// <summary>The share of their stay gone, for the stay's bar: all of it when they set off; -1 when the end isn't known.</summary>
        public static float StayFill(int ticksHere, int ticksLeft, bool leaving)
        {
            if (leaving) return 1f;
            if (ticksLeft < 0) return -1f;
            int here = Math.Max(0, ticksHere);
            int all = here + ticksLeft;
            return all <= 0 ? 0f : Clamp01(here / (float)all);
        }

        // ---------------- Warmth ----------------

        /// <summary>
        /// How they stand toward the colony: by their people's goodwill (close from 75, warm from 30, fair from -10, cool from
        /// -50, else wary), a step colder for a camp uneasy with it (tension 40) and two for one near breaking (70);
        /// <paramref name="tension"/> below 0 for a group with none.
        /// </summary>
        public static GroupWarmth Warmth(int goodwill, float tension)
        {
            int level = goodwill >= 75 ? 4 : goodwill >= 30 ? 3 : goodwill >= -10 ? 2 : goodwill >= -50 ? 1 : 0;
            if (tension >= 70f) level -= 2;
            else if (tension >= 40f) level -= 1;
            return (GroupWarmth)Math.Max(0, Math.Min(4, level));
        }

        /// <summary>How bad a warmth is for its colour: 0 good, 1 calm, 2 soon, 3 bad.</summary>
        public static int Badness(GroupWarmth w) => w >= GroupWarmth.Warm ? 0 : w == GroupWarmth.Fair ? 1 : w == GroupWarmth.Cool ? 2 : 3;

        /// <summary>The group's mood: the mean of those whose mood is known (0 to 1), -1 when none is.</summary>
        public static float GroupMood(IEnumerable<float> moods)
        {
            if (moods == null) return -1f;
            float sum = 0f;
            int n = 0;
            foreach (var m in moods)
            {
                if (m < 0f || float.IsNaN(m)) continue;
                sum += m;
                n++;
            }
            return n == 0 ? -1f : sum / n;
        }

        /// <summary>How bad a mood is for its colour: 0 content, 1 fine, 2 uneasy, 3 low.</summary>
        public static int Badness(NpcMood m) => m == NpcMood.Content ? 0 : m == NpcMood.Fine ? 1 : m == NpcMood.Uneasy ? 2 : 3;

        // ---------------- The land round a camp ----------------

        /// <summary>
        /// How thinned the land round a camp is by what it took (the share of what stood that they took): untouched, a
        /// little, thinned once they take less (<paramref name="slows"/>), much thinned once they take little or none
        /// (<paramref name="stops"/>).
        /// </summary>
        public static ThinLevel Thin(float thinned, float slows, float stops)
        {
            if (float.IsNaN(thinned) || thinned < 0.05f) return ThinLevel.Untouched;
            if (thinned < slows) return ThinLevel.Little;
            return thinned < stops ? ThinLevel.Thinned : ThinLevel.Much;
        }

        /// <summary>How bad the thinning is for its colour: 0 untouched, 1 a little, 2 thinned, 3 much thinned.</summary>
        public static int Badness(ThinLevel l) => (int)l;

        /// <summary>The share of the bar a thinning fills: full where they stop taking (<paramref name="stops"/>).</summary>
        public static float ThinFill(float thinned, float stops) => float.IsNaN(thinned) || thinned <= 0f ? 0f : stops <= 0f ? 1f : Clamp01(thinned / stops);

        /// <summary>The grove by their camp: they fell less from a sixth and least from a third (CampMindMath).</summary>
        public static ThinLevel Grove(float thinned) => Thin(thinned, CampMindMath.ThinStarts, CampMindMath.ThinMost);

        /// <summary>The game round their camp: they hunt less from a fifth and stop at half (NpcGiveTakeMath).</summary>
        public static ThinLevel Game(float thinned) => Thin(thinned, NpcGiveTakeMath.GameStarts, NpcGiveTakeMath.GameStops);

        // ---------------- The stay's moments ----------------

        /// <summary>Moments kept for all the groups on the colony's maps, and for how many days.</summary>
        public const int MaxMoments = 80, KeepDays = 20;

        /// <summary>Moments shown on a page (the newest), a line's and a tooltip's most letters.</summary>
        public const int MomentsShown = 8, LineMost = 180, TipMost = 400;

        /// <summary>The same words for the same group within this long are one moment (a line said again).</summary>
        public const int SameWithinTicks = 2500;

        /// <summary>Groups one moment may be about at most (two groups meeting, a third looking on).</summary>
        public const int KeysMost = 3;

        /// <summary>A message's tone by its kind (the game's MessageTypeDef's name).</summary>
        public static MomentTone ToneOfMessage(string typeDefName)
        {
            switch (typeDefName)
            {
                case "PositiveEvent": return MomentTone.Good;
                case "NegativeEvent":
                case "NegativeHealthEvent":
                case "ThreatBig":
                case "ThreatSmall":
                case "PawnDeath":
                    return MomentTone.Bad;
                default: return MomentTone.Neutral;
            }
        }

        /// <summary>A letter's tone: a question is asked; else by its kind (the game's LetterDef's name).</summary>
        public static MomentTone ToneOfLetter(string letterDefName, bool choice)
        {
            if (choice) return MomentTone.Asked;
            switch (letterDefName)
            {
                case "PositiveEvent": return MomentTone.Good;
                case "NegativeEvent":
                case "ThreatSmall":
                case "ThreatBig":
                case "Death":
                    return MomentTone.Bad;
                default: return MomentTone.Neutral;
            }
        }

        /// <summary>
        /// The words name this one: the name as a whole word (not inside another, "Bea" not in "Beatrice"), and a name of
        /// two letters at least.
        /// </summary>
        public static bool Mentions(string text, string name)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name) || name.Length < 2) return false;
            int at = 0;
            while ((at = text.IndexOf(name, at, StringComparison.Ordinal)) >= 0)
            {
                bool before = at == 0 || !char.IsLetterOrDigit(text[at - 1]);
                int end = at + name.Length;
                bool after = end >= text.Length || !char.IsLetterOrDigit(text[end]);
                if (before && after) return true;
                at = end;
            }
            return false;
        }

        /// <summary>The words cut to <paramref name="most"/> letters at a word's end, with "..." when cut.</summary>
        public static string Cut(string s, int most)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= most) return s ?? "";
            int cut = s.LastIndexOf(' ', Math.Max(0, most - 3));
            if (cut < most / 2) cut = Math.Max(0, most - 3);
            return s.Substring(0, cut).TrimEnd(' ', ',', ';', ':') + "...";
        }

        /// <summary>A moment is let go: older than the days kept.</summary>
        public static bool Stale(int tick, int now, int ticksPerDay = 60000) => now - tick > KeepDays * ticksPerDay;

        /// <summary>The local day of a moment (a day's count from the world's first), by its local ticks.</summary>
        public static long DayOf(long localTicks, int ticksPerDay = 60000) => localTicks < 0 ? (localTicks - ticksPerDay + 1) / ticksPerDay : localTicks / ticksPerDay;

        /// <summary>The local hour of a moment, by its local ticks.</summary>
        public static int HourOf(long localTicks, int ticksPerDay = 60000)
        {
            long t = localTicks % ticksPerDay;
            if (t < 0) t += ticksPerDay;
            return (int)(t / (ticksPerDay / 24));
        }

        /// <summary>The part of the day an hour is in: night to six, morning to noon, afternoon to six, evening after.</summary>
        public static DayPart PartOf(int hour) => hour < 6 ? DayPart.Night : hour < 12 ? DayPart.Morning : hour < 18 ? DayPart.Afternoon : DayPart.Evening;

        /// <summary>Days between a moment and now, for its words (today, yesterday, two days ago and so on).</summary>
        public static int DaysAgo(long dayNow, long dayThen) => (int)Math.Max(0, dayNow - dayThen);

        // ---------------- The page's sizes ----------------

        /// <summary>The tab's width and the height it would like.</summary>
        public const float TabWidth = 490f, TabHeight = 660f;

        /// <summary>A person's portrait on the page, a friend's or a grudge's, a game icon in a row, a goods chip's icon.</summary>
        public const float FaceSize = 40f, TieSize = 18f, IconSize = 24f, GoodsIcon = 20f;

        /// <summary>Colonists shown liked, and kept away from, for each person; goods shown from a trader's pack.</summary>
        public const int TiesShown = 3, GoodsShown = 8;

        /// <summary>How many of a kind of goods, as the trade window shows it after the name.</summary>
        public static string CountWords(int n) => "\u00d7" + (n < 1 ? 1 : n).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>How long before the stay Rimfolk saw begin a letter about the group still counts as theirs (the game's letter of their coming).</summary>
        public const int LetterBeforeStayTicks = 2 * 2500;

        /// <summary>How long one of the game's letters waits for the people it points at to be seen as a group (they have no group yet when it comes), and how many wait at most.</summary>
        public const int LetterWaitTicks = 60000, LettersWaiting = 12;

        /// <summary>
        /// One person's card on the page: the name row, the line of what they're doing, the rows of their wants' pills, and
        /// the row of their friends and grudges, with a little padding; never shorter than their portrait.
        /// </summary>
        public static float PersonHeight(bool doing, int wantRows, bool ties)
        {
            float h = 6f + 22f;
            if (doing) h += 16f;
            if (wantRows > 0) h += wantRows * 20f + 2f;
            if (ties) h += TieSize + 4f;
            return Math.Max(FaceSize + 12f, h + 6f);
        }

        /// <summary>A stock's row: its icon beside the words and the bar under them.</summary>
        public const float StockRow = 36f;

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
