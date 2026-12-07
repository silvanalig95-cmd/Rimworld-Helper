using System;

namespace ColonyCouncil
{
    /// <summary>What passes between two groups staying on the colony's land at the same time (Camps/NpcMeet.cs).</summary>
    public enum MeetKind
    {
        None,
        /// <summary>One or two of one group walk over to the other's fire and talk a while; news passes both ways.</summary>
        Call,
        /// <summary>One of them buys from the other's trader: the goods and the silver change hands.</summary>
        Trade,
        /// <summary>Most of one group spend the evening at the other's fire, eating there when the hosts have food to share.</summary>
        Evening,
        /// <summary>One of them goes over to the other's fire and words fly; a fist fight only at the game's own chance.</summary>
        Quarrel,
        /// <summary>One group's animals graze by the other's fire, and one of the other comes over to complain.</summary>
        Grazing,
        /// <summary>A call at a camp, after which the camp misses something: taken by the caller, or by one of its own.</summary>
        Theft,
        /// <summary>Two peoples at war: their fighters face each other between their fires.</summary>
        Standoff,
        /// <summary>Hunters of two groups go after bigger game together, the colony asked to send its own; the kill shared out (NpcMeetHunt.cs).</summary>
        Hunt,
        /// <summary>A fair day: several groups set out goods side by side, play and talk, and eat together after (NpcMeetFair.cs).</summary>
        Fair,
    }

    /// <summary>Where a standoff between two peoples at war stands.</summary>
    public enum StandStage
    {
        Facing,
        Calming,
        Clash,
        Over
    }

    /// <summary>How the colony judged a theft one group laid on another.</summary>
    public enum TheftJudgement
    {
        None,
        Accuser,
        Accused,
        Out
    }

    /// <summary>What the rules need to know of two groups for one hour: the one that would go over, and the one visited.</summary>
    public struct MeetFacts
    {
        public bool atWar, samePeople, night, evening;
        /// <summary>The two peoples' goodwill toward each other (the game's relations, -100 to 100).</summary>
        public int goodwill;
        /// <summary>The visited group has a fire of its own, and is a camp with goods lying at it.</summary>
        public bool hostFire, hostCamp, hostGoods;
        /// <summary>The visited group has a trader, and the visiting one has the silver to buy with.</summary>
        public bool trade;
        /// <summary>The visiting group has animals that graze.</summary>
        public bool animals;
        /// <summary>The visiting group's mood with their stay (0 to 1; below 0 not known).</summary>
        public float mood;
        /// <summary>The share of the visiting group who are abrasive, and who are greedy.</summary>
        public float abrasive, greedy;
        /// <summary>A theft was laid between these two already this stay.</summary>
        public bool theftDone;
        /// <summary>Both have a hunter free, there is bigger game about, it is the hour for it, and they have not hunted together this stay.</summary>
        public bool hunt;
    }

    /// <summary>
    /// The rules for groups meeting each other on the colony's land (NPC mind 5): how often two groups do something
    /// together, what it is (good things weighted by the "good events" setting, bad ones by "bad events"), how a standoff
    /// between peoples at war goes, what a theft and the colony's judgement of it come to, and how each moves the two
    /// peoples' goodwill toward each other and the colony's with them. Pure (no game types), so Tools/Tests checks it.
    /// </summary>
    public static class NpcMeetMath
    {
        // ---------------- How often ----------------

        /// <summary>The chance each hour that two groups who have settled in do something together, for one full weight.</summary>
        public const float PairChance = 0.1f;

        /// <summary>The most the weights add to the hour's chance.</summary>
        public const float MaxWeight = 1.5f;

        /// <summary>Hours between two moments of the same two groups, and between two new moments on one map.</summary>
        public const int PairGapHours = 8, MapGapHours = 2;

        /// <summary>A group's first hours at its stay are its own.</summary>
        public const int SettleHours = 2;

        /// <summary>Nothing new starts at night (from 22 to 6), and the evening is from 17 to 21.</summary>
        public static bool Night(int hour) => hour < 6 || hour >= 22;

        public static bool Evening(int hour) => hour >= 17 && hour < 21;

        /// <summary>The kinds two groups at peace may share, in the order they are weighed.</summary>
        public static readonly MeetKind[] PeaceKinds = { MeetKind.Call, MeetKind.Trade, MeetKind.Evening, MeetKind.Quarrel, MeetKind.Grazing, MeetKind.Theft, MeetKind.Hunt };

        /// <summary>A good thing between them (weighted by the "good events" setting); the rest are bad ones.</summary>
        public static bool Good(MeetKind k) => k == MeetKind.Call || k == MeetKind.Trade || k == MeetKind.Evening || k == MeetKind.Hunt;

        /// <summary>Below this mood a group is sour and quarrels more.</summary>
        public const float SourBelow = 0.35f;

        /// <summary>
        /// How likely this kind is between them now, before the hour's chance: a call and an evening by how warm the two
        /// peoples are to each other, a trade only with a trader and the silver for it, an evening only at a fire in the
        /// evening between peoples not ill disposed, a quarrel by the abrasive among them, a sour mood and bad blood, a
        /// grazing quarrel only with animals, a theft only at a camp with its goods about and by the greedy, once a stay, a
        /// hunt together only with hunters on both sides and game about, between peoples not ill disposed, once a stay.
        /// Peoples at war share nothing (their standoff is its own, <see cref="StandoffChance"/>); nothing new at night.
        /// </summary>
        public static float Weight(MeetKind k, MeetFacts f, float good, float bad)
        {
            if (f.atWar || f.night) return 0f;
            good = Clamp(good, 0f, 2f);
            bad = Clamp(bad, 0f, 2f);
            int goodwill = f.samePeople ? 100 : f.goodwill;
            float warmth = Clamp(0.6f + goodwill / 100f, 0.2f, 1.6f);
            bool sourMood = f.mood >= 0f && f.mood < SourBelow;
            float sour = 1f + (sourMood ? 1f : 0f) + (goodwill < 0 ? 1f : 0f);
            switch (k)
            {
                case MeetKind.Call:
                    return warmth * good;
                case MeetKind.Trade:
                    return f.trade ? 0.7f * good : 0f;
                case MeetKind.Evening:
                    return f.evening && f.hostFire && goodwill >= 0 && !sourMood ? 1.2f * warmth * good : 0f;
                case MeetKind.Quarrel:
                    return 0.3f * (1f + 2f * Clamp(f.abrasive, 0f, 1f)) * sour * bad;
                case MeetKind.Grazing:
                    return f.animals ? 0.3f * sour * bad : 0f;
                case MeetKind.Theft:
                    return f.hostCamp && f.hostGoods && !f.theftDone && !f.samePeople ? 0.15f * (1f + 3f * Clamp(f.greedy, 0f, 1f)) * bad : 0f;
                case MeetKind.Hunt:
                    return f.hunt && goodwill >= 0 && !sourMood ? 0.5f * warmth * good : 0f;
                default:
                    return 0f;
            }
        }

        public static float TotalWeight(MeetFacts f, float good, float bad)
        {
            float sum = 0f;
            foreach (var k in PeaceKinds) sum += Weight(k, f, good, bad);
            return sum;
        }

        /// <summary>The chance two groups do something together this hour, from their kinds' weights.</summary>
        public static float HourChance(float totalWeight) => PairChance * Clamp(totalWeight, 0f, MaxWeight);

        /// <summary>Which kind it is, by weight (<paramref name="roll"/> from 0 to 1); None with nothing to weigh.</summary>
        public static MeetKind Pick(MeetFacts f, float good, float bad, float roll)
        {
            float total = TotalWeight(f, good, bad);
            if (total <= 0f) return MeetKind.None;
            float at = Clamp(roll, 0f, 0.9999f) * total;
            foreach (var k in PeaceKinds)
            {
                float w = Weight(k, f, good, bad);
                if (w <= 0f) continue;
                if (at < w) return k;
                at -= w;
            }
            return MeetKind.None;
        }

        // ---------------- How long ----------------

        /// <summary>Ticks each part lasts once they are there: a call, an evening, a purchase, a quarrel, a complaint, an accusation, a colonist's talk at a standoff.</summary>
        public const int CallTicks = 1800, EveningTicks = 3600, BuyTicks = 700, QuarrelTicks = 600, ComplainTicks = 500, AccuseTicks = 600, CalmTicks = 1200;

        /// <summary>A standoff's line is held this long at a time, given again each hour while it lasts.</summary>
        public const int StandTicks = 2500 * 2;

        /// <summary>At most this many of a group go to an evening at another's fire.</summary>
        public const int EveningGuests = 5;

        // ---------------- Trade ----------------

        /// <summary>The least silver a buyer needs, and the most one purchase costs.</summary>
        public const int LeastSilver = 20, MostSpent = 150;

        /// <summary>How many of a thing worth <paramref name="unit"/> each the buyer takes with <paramref name="silver"/> (at most <paramref name="stack"/>; 0: they can't afford one).</summary>
        public static int CountFor(float unit, int stack, int silver)
        {
            if (unit <= 0f || stack <= 0 || silver <= 0) return 0;
            int spend = Math.Min(silver, MostSpent);
            int n = (int)Math.Floor(spend / unit);
            return Math.Max(0, Math.Min(stack, n));
        }

        /// <summary>The price in silver: the things' worth, rounded up, at least one.</summary>
        public static int Price(float unit, int count) => Math.Max(1, (int)Math.Ceiling(unit * count));

        // ---------------- Sickness ----------------

        /// <summary>The chance a catching sickness passes in a call, from the sick one to the one they talked with.</summary>
        public static float CatchChance(bool serious) => serious ? 0.12f : 0.25f;

        // ---------------- News ----------------

        /// <summary>News one group holds from another is kept this many days, at most this many pieces in all.</summary>
        public const int NewsDays = 3, MaxNews = 30;

        public static bool NewsFresh(int heard, int now) => now - heard < NewsDays * 60000;

        // ---------------- The book ----------------

        /// <summary>The most pairs, and the most standoffs and thefts under way, kept at once.</summary>
        public const int MaxPairs = 60, MaxMeetings = 12;

        // ---------------- Standoffs ----------------

        /// <summary>
        /// The chance each hour that two peoples at war, both settled on the land, face each other between their fires, by
        /// the "bad events" setting; once a stay.
        /// </summary>
        public static float StandoffChance(float bad) => Clamp(0.3f * Clamp(bad, 0f, 2f), 0f, 0.9f);

        /// <summary>The hours a standoff holds before it breaks, if nobody steps in (2 to 4).</summary>
        public static int FaceHours(int roll) => 2 + Math.Abs(roll) % 3;

        /// <summary>The hours a clash may run before both sides draw back.</summary>
        public const int ClashHours = 4;

        /// <summary>
        /// A blow between two groups at war that starts a fight of their own: struck within the last hour, and after the last
        /// fight between them ended (<paramref name="lastEnded"/>), so the blows of a fight just drawn or won never start the
        /// next one.
        /// </summary>
        public static bool FreshBlow(int struckAt, int now, int lastEnded) => struckAt >= now - 2500 && struckAt > lastEnded;

        /// <summary>
        /// How many of a group's fighters go out to a fight: all of them while someone else of the group stays with it, else
        /// all but one, so the group itself (a camp, the visitors' own group) is never left with nobody and ended under them.
        /// </summary>
        public static int FightersOut(int fighters, int othersStaying) => othersStaying > 0 ? Math.Max(0, fighters) : Math.Max(0, fighters - 1);

        /// <summary>At most this many of each side stand in the line.</summary>
        public const int MostFighters = 6;

        /// <summary>The two lines stand this far from the middle, each on its own side.</summary>
        public const int LineGap = 6;

        /// <summary>Too close for two lines, or too far apart to bother.</summary>
        public const int LeastApart = 24, MostApart = 150;

        /// <summary>
        /// One fighter's weight in a line: armed (a gun or a bow more than a blade) or not, their best fighting skill, their
        /// health.
        /// </summary>
        public static float Strength(bool armed, bool ranged, int skill, float health) =>
            (armed ? ranged ? 1f : 0.8f : 0.3f) * (0.6f + 0.04f * Clamp(skill, 0, 20)) * Clamp(health, 0f, 1f);

        /// <summary>
        /// The chance the weaker side backs down when the standoff breaks: likelier the weaker it is, less likely the more
        /// abrasive its people. With no strength at all they always do.
        /// </summary>
        public static float BackDownChance(float own, float other, float abrasive)
        {
            if (own <= 0f) return 1f;
            if (other <= 0f) return 0f;
            float ratio = own / other;
            float c = ratio < 0.6f ? 0.7f : ratio < 0.9f ? 0.45f : 0.25f;
            c *= 1f - 0.5f * Clamp(abrasive, 0f, 1f);
            return Clamp(c, 0.05f, 0.9f);
        }

        /// <summary>
        /// The chance a colonist talks both sides down: by their social skill and how both peoples stand with the colony,
        /// less with the abrasive among the fighters.
        /// </summary>
        public static float CalmChance(int social, int goodwillA, int goodwillB, float abrasive)
        {
            float c = 0.2f + 0.035f * Clamp(social, 0, 20) + (Clamp(goodwillA, -100, 100) + Clamp(goodwillB, -100, 100)) / 400f - 0.25f * Clamp(abrasive, 0f, 1f);
            return Clamp(c, 0.05f, 0.95f);
        }

        // ---------------- What it does to the peoples ----------------

        /// <summary>The two peoples' goodwill toward each other after each kind (a theft's by the judgement, <see cref="Judged"/>).</summary>
        public static int Relation(MeetKind k)
        {
            switch (k)
            {
                case MeetKind.Call: return 1;
                case MeetKind.Trade: return 1;
                case MeetKind.Evening: return 3;
                case MeetKind.Quarrel: return -2;
                case MeetKind.Grazing: return -2;
                case MeetKind.Hunt: return 3;
                case MeetKind.Fair: return NpcTogetherMath.FairRelation;
                default: return 0;
            }
        }

        /// <summary>A standoff talked down, one side backing down, a clash (between them); and each people's thanks to the colony for calming it.</summary>
        public const int CalmRelation = 4, BackDownRelation = -2, ClashRelation = -6, CalmGoodwill = 4;

        // ---------------- Thefts ----------------

        /// <summary>The caller really took it (seven times in ten); else one of the camp's own picked it up and told nobody.</summary>
        public static bool TheftTrue(int roll) => Math.Abs(roll) % 100 < 70;

        /// <summary>The hours before the camp misses it and goes over to accuse the callers' group (2 to 5).</summary>
        public static int NoticeHours(int roll) => 2 + Math.Abs(roll) % 4;

        /// <summary>
        /// What the colony's judgement does: the accusers' goodwill with the colony, the accused's, and the two peoples'
        /// toward each other. Siding with whoever was right is thanked; siding wrongly is resented; staying out leaves them
        /// sourer with each other.
        /// </summary>
        public static (int accuser, int accused, int between) Judged(TheftJudgement j, bool truly)
        {
            switch (j)
            {
                case TheftJudgement.Accuser: return truly ? (4, -2, -2) : (-1, -5, -3);
                case TheftJudgement.Accused: return truly ? (-5, 2, -4) : (0, 4, 1);
                case TheftJudgement.Out: return truly ? (-1, 0, -3) : (0, 0, -1);
                default: return (0, 0, 0);
            }
        }

        /// <summary>
        /// The thing goes back to the camp: the thief hands it back when the colony sided with the camp; when it was one of
        /// the camp's own, it turns up whatever the colony said.
        /// </summary>
        public static bool GoesBack(TheftJudgement j, bool truly) => !truly || j == TheftJudgement.Accuser;

        /// <summary>
        /// The colony judged rightly (the player's answer, 6 December 2026, "Yes, a small gift"): with the camp when the caller
        /// took it, with the accused when it was one of the camp's own. The wronged group then thanks the colony with a small
        /// gift as well as the goodwill.
        /// </summary>
        public static bool JudgedRightly(TheftJudgement j, bool truly) => truly ? j == TheftJudgement.Accuser : j == TheftJudgement.Accused;

        /// <summary>The wronged group who thanks the colony: the camp (true) when the caller took it, else the accused's group.</summary>
        public static bool CampThanks(bool truly) => truly;

        /// <summary>The small gift's worth in silver by the giver's means: a tribe's least, a spacer people's most; small beside a raid's thanks.</summary>
        public static int ThanksWorth(WorldAge age)
        {
            switch (age)
            {
                case WorldAge.Tribal: return 20;
                case WorldAge.Medieval: return 30;
                case WorldAge.Industrial: return 40;
                default: return 60;
            }
        }

        /// <summary>How long the giver stays by the colonist, in ticks, handing it over and saying their thanks.</summary>
        public const int ThanksTicks = 300;

        // ---------------- Warring peoples camping side by side ----------------

        /// <summary>A number from 0 to 1 from three numbers, the same each time (a day's roll for a people on a map).</summary>
        public static float Roll01(int a, int b, int c)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h = (h ^ (uint)c) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h % 10000u) / 10000f;
            }
        }

        // ---------------- Helpers ----------------

        private static float Clamp(float v, float lo, float hi) => float.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v;

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
