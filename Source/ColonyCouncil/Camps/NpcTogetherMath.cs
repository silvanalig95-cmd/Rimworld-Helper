using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules for what groups on the colony's land do together beyond a call at a fire (NPC mind 6): a hunt two groups go
    /// on together that the colony may join (NpcMeetHunt.cs), a fair day when several groups are about (NpcMeetFair.cs), an
    /// evening that becomes a feast (NpcMeet.Evening), and how the hours of a guest's day are shared out between their own
    /// doings and walking about (point 3 of the deep mind). Pure (no game types), so Tools/Tests checks it.
    /// </summary>
    public static class NpcTogetherMath
    {
        private const int TicksPerHour = 2500;

        // ---------------- A hunt together ----------------

        /// <summary>A hunt is planned from seven in the morning to three in the afternoon, so it ends in daylight.</summary>
        public static bool HuntHour(int hour) => hour >= 7 && hour < 15;

        /// <summary>At most this many hunters from each group, and from the colony when it joins.</summary>
        public const int MostHunters = 2, MostColonists = 2;

        /// <summary>
        /// A beast two groups go after together: wild (nobody's, never tame once), of a kind that lives wild on this land, not
        /// a predator, not marked by the colony for its own hunters or tamers, bigger game than one hunter takes alone (a deer
        /// to an elk or a muffalo), and one that turns on its hunters no more often than this (the game's own chance when it
        /// is hurt: the rest are left alone).
        /// </summary>
        public static bool PreyFits(bool wild, bool predator, float bodySize, bool livesHere, bool marked, bool tameOnce, float revengeChance)
        {
            if (!wild || predator || marked || tameOnce || !livesHere) return false;
            if (bodySize < LeastPreySize || bodySize > MostPreySize) return false;
            return revengeChance <= MostRevenge;
        }

        public const float LeastPreySize = 0.6f, MostPreySize = 3.2f;

        /// <summary>The highest chance, by the game's own rules, that a hurt beast turns on its hunters, for game hunted together.</summary>
        public const float MostRevenge = 0.35f;

        /// <summary>How far from the two groups' middle they go after game.</summary>
        public const float HuntRange = 70f;

        /// <summary>Which beast is chosen: bigger game first, nearer before farther.</summary>
        public static float PreyWeight(float bodySize, float distance) =>
            Clamp(bodySize, 0f, MostPreySize) * (1f - 0.8f * Clamp(distance / HuntRange, 0f, 1f));

        /// <summary>The hunters gather this long at the meeting place before they set out.</summary>
        public const int GatherTicks = TicksPerHour;

        /// <summary>A hunt is given up after this many hours without a kill; a kill is dressed in about this many ticks.</summary>
        public const int HuntHours = 4, DressTicks = 1200;

        /// <summary>The hunters stand by the kill while it is dressed, and a hunter goes after the beast this long at a time before looking again.</summary>
        public const int WaitTicks = 1400, ChaseTicks = 4 * TicksPerHour;

        /// <summary>
        /// The kill shared out: each group's part of <paramref name="total"/> by how many hunters it sent, the odd ones to the
        /// group listed first (the one whose shot brought it down). A group that sent nobody gets nothing.
        /// </summary>
        public static int[] Shares(int[] hunters, int total)
        {
            var parts = new int[hunters?.Length ?? 0];
            if (parts.Length == 0 || total <= 0) return parts;
            int all = 0;
            foreach (var h in hunters) all += Math.Max(0, h);
            if (all <= 0) return parts;
            int given = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = (int)Math.Floor((double)total * Math.Max(0, hunters[i]) / all);
                given += parts[i];
            }
            for (int i = 0; given < total; i = (i + 1) % parts.Length)
            {
                if (hunters[i] <= 0) continue;
                parts[i]++;
                given++;
            }
            return parts;
        }

        /// <summary>A visiting group's share laid at the kill is kept for one of their hunters to fetch this many hours, then let go (no longer forbidden).</summary>
        public const int ShareHours = 3;

        /// <summary>The colony's goodwill with each people whose hunt it joined, once the kill is shared.</summary>
        public const int TogetherGoodwill = 2;

        /// <summary>How much warmer a camp feels toward each colonist who hunted with them.</summary>
        public const int HuntWarmth = 2;

        // ---------------- A feast ----------------

        /// <summary>Only peoples this warm to each other (or groups of one people) make an evening a feast.</summary>
        public const int FeastGoodwill = 25;

        /// <summary>
        /// The chance an evening at a camp's fire becomes a feast (the hosts cook, the guests bring food, words or a song at
        /// the fire), by how warm the two peoples are and the "good events" setting; once a stay between two groups.
        /// </summary>
        public static float FeastChance(int goodwill, bool samePeople, bool hostCamp, float good)
        {
            if (!hostCamp) return 0f;
            int g = samePeople ? 100 : goodwill;
            if (g < FeastGoodwill) return 0f;
            float c = 0.3f + (g - FeastGoodwill) / 150f;
            return Clamp(Clamp(c, 0.3f, 0.75f) * Clamp(good, 0f, 2f), 0f, 0.9f);
        }

        /// <summary>A feast warms the two peoples more than a plain evening.</summary>
        public const int FeastRelation = 5;

        /// <summary>What is said at a feast by the hosts' ways (the game's tech level: 2 neolithic, 3 medieval): a song, a toast, a speech.</summary>
        public static string FeastWay(int techLevel)
        {
            if (techLevel <= 0) return "feastToast";
            if (techLevel <= 2) return "feastSong";
            return techLevel == 3 ? "feastToast" : "feastSpeech";
        }

        /// <summary>At most this many of the colony's people join a feast or go to a fair in an hour.</summary>
        public const int ColonistsJoin = 2;

        // ---------------- A fair day ----------------

        /// <summary>
        /// Enough for a fair: three groups or more with a trader among them, or two that both have one; groups at war with any
        /// of the others never hold one.
        /// </summary>
        public static bool FairCan(int groups, int traders) => groups >= 3 && traders >= 1 || groups >= 2 && traders >= 2;

        /// <summary>A fair is set up between eight and eleven in the morning, and closes at five in the afternoon.</summary>
        public static bool FairMorning(int hour) => hour >= 8 && hour < 11;

        public const int FairClose = 17;

        /// <summary>Days between two fairs on the colony's land.</summary>
        public const int FairGapDays = 7;

        /// <summary>
        /// The chance each morning hour that the groups hold a fair, by the "good events" setting and how many are about; rare,
        /// as the groups for one rarely meet.
        /// </summary>
        public static float FairChance(int groups, float good)
        {
            if (groups < 2) return 0f;
            float c = 0.12f * (1f + 0.25f * Clamp(groups - 3, 0, 4));
            return Clamp(c * Clamp(good, 0f, 2f), 0f, 0.5f);
        }

        /// <summary>The ticks from now to the fair's close (0 once it is past).</summary>
        public static int FairTicksLeft(int hour, int ticksIntoHour) => Math.Max(0, (FairClose - hour) * TicksPerHour - Math.Max(0, ticksIntoHour));

        /// <summary>At most this many of each group go over to the fair each hour, and wares a stall sets out.</summary>
        public const int FairGoers = 2, StallWares = 4;

        /// <summary>A fairgoer's while there, and a game's, in ticks.</summary>
        public const int VisitMin = 1200, VisitMax = 2000, GameMin = 1000, GameMax = 1800;

        /// <summary>A game between two fairgoers of different groups (rather than a look round the stalls).</summary>
        public const float GameChance = 0.3f;

        /// <summary>A fair warms every two peoples that held it together, and the colony's goodwill with each when its people went.</summary>
        public const int FairRelation = 2, FairGoodwill = 1;

        // ---------------- The hours of a guest's day (point 3) ----------------

        /// <summary>
        /// The share of a guest's waking idle time spent walking about: their own walks (doing <paramref name="walk"/>) and the
        /// game's aimless wander when an idle moment comes to nothing. Each look picks a doing by <paramref name="weights"/>
        /// with chance <paramref name="fill"/> and lasts its <paramref name="meanTicks"/>; a miss is <paramref name="missTicks"/>
        /// of wander. After a walk, for <paramref name="lateTicks"/>, a walk weighs <paramref name="lateFactor"/> as much (a walk
        /// now and then, not one after another).
        /// </summary>
        public static float WalkShare(float[] weights, float[] meanTicks, int walk, float fill, float missTicks, float lateFactor, float lateTicks)
        {
            if (weights == null || meanTicks == null || weights.Length != meanTicks.Length || weights.Length == 0) return 0f;
            fill = Clamp(fill, 0f, 1f);
            missTicks = Math.Max(0f, missTicks);
            float walkLen = walk >= 0 && walk < meanTicks.Length ? Math.Max(0f, meanTicks[walk]) : 0f;
            var (pWalk, otherTicks) = Look(weights, meanTicks, walk, 1f);
            // The walk's chance at one look, its other doings' time per look, and the wander per look.
            float pw = fill * pWalk;
            float nonWalk = fill * otherTicks + (1f - fill) * missTicks;
            float wander = (1f - fill) * missTicks;
            if (pw <= 0f) return nonWalk <= 0f ? 0f : wander / nonWalk;
            // Fresh: looks until a walk comes up, then the walk; then a while when a walk weighs less.
            float freshTime = nonWalk / pw + walkLen;
            float freshWalking = wander / pw + walkLen;
            float lateShare = PerLook(weights, meanTicks, walk, fill, missTicks, lateFactor);
            float late = Math.Max(0f, lateTicks);
            return (freshWalking + late * lateShare) / (freshTime + late);
        }

        /// <summary>The share of time walking or wandering if every look were alike, a walk weighing <paramref name="walkFactor"/> as much.</summary>
        public static float PerLook(float[] weights, float[] meanTicks, int walk, float fill, float missTicks, float walkFactor)
        {
            var (pWalk, otherTicks) = Look(weights, meanTicks, walk, walkFactor);
            float walkLen = walk >= 0 && walk < meanTicks.Length ? Math.Max(0f, meanTicks[walk]) : 0f;
            float walking = fill * pWalk * walkLen + (1f - fill) * missTicks;
            float all = fill * (pWalk * walkLen + otherTicks) + (1f - fill) * missTicks;
            return all <= 0f ? 0f : walking / all;
        }

        /// <summary>The chance a look comes to a walk, and the other doings' expected ticks per look.</summary>
        private static (float pWalk, float otherTicks) Look(float[] weights, float[] meanTicks, int walk, float walkFactor)
        {
            float sum = 0f;
            for (int i = 0; i < weights.Length; i++) sum += Math.Max(0f, weights[i]) * (i == walk ? Math.Max(0f, walkFactor) : 1f);
            if (sum <= 0f) return (0f, 0f);
            float other = 0f, pWalk = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                float w = Math.Max(0f, weights[i]) * (i == walk ? Math.Max(0f, walkFactor) : 1f) / sum;
                if (i == walk) pWalk = w;
                else other += w * Math.Max(0f, meanTicks[i]);
            }
            return (pWalk, other);
        }

        /// <summary>The most of a guest's waking idle time walking about, in a colony with things to do, and in a bare one.</summary>
        public const float MostWalkShare = 0.15f, MostWalkShareBare = 0.3f;

        // ---------------- Helpers ----------------

        private static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
