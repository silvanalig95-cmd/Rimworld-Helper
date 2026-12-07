using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The work the colony's own people do for another people (Services/Lend*.cs; docs/hired-work.md, "The colony's people
    /// for hire"). All but mending are done away, at the asker's town; mending a camp's gear is done on the colony's map.
    /// Saved by number: new ones go at the end.
    /// </summary>
    public enum LendWork : byte
    {
        /// <summary>Tending the sick and hurt in their town (Medicine).</summary>
        Doctor,
        /// <summary>Raising or mending their buildings (Construction).</summary>
        Builder,
        /// <summary>At their forge or workshop (Crafting).</summary>
        Smith,
        /// <summary>Teaching their young or their craftsmen (Intellectual).</summary>
        Teacher,
        /// <summary>Hunting for their town's pot before a lean time (Shooting).</summary>
        Hunters,
        /// <summary>Guarding one of their caravans on the road (Shooting or Melee).</summary>
        CaravanGuard,
        /// <summary>Bringing their harvest in (Plants).</summary>
        Harvest,
        /// <summary>Fighting beside them in a war with another people (Shooting or Melee).</summary>
        Fighters,
        /// <summary>Mending a visiting camp's worn clothes and gear, on the colony's own map (Crafting).</summary>
        Mend
    }

    /// <summary>How dangerous a piece of work is, as the letter and the board say it. Saved by number.</summary>
    public enum LendDanger : byte
    {
        Little,
        Some,
        Real
    }

    /// <summary>What the colony's people asked for their work in a posting, against what is fair. Saved by number.</summary>
    public enum LendAsking : byte
    {
        Less,
        Fair,
        Dear
    }

    /// <summary>
    /// The rules of the colony's people hired out (Services/Lend*.cs): which skill each work wants and how good a hand the
    /// asker hopes for by their age, the days, the wage a day by the asker's age and the hand's skill and the danger, how
    /// often a people asks and whom, how likely a posting is answered, how the work turns out, what a stint teaches, what an
    /// early recall still pays, the odds of a hurt or a keepsake, and the colony's name for each work (a score kept by
    /// people and kind, shown only in words). Pure: Tools/Tests/ContractorsTests.cs checks it.
    /// </summary>
    public static class LendMath
    {
        public const int DayTicks = 60000, HourTicks = 2500;

        /// <summary>The kinds, in their saved order.</summary>
        public static readonly LendWork[] All =
            { LendWork.Doctor, LendWork.Builder, LendWork.Smith, LendWork.Teacher, LendWork.Hunters, LendWork.CaravanGuard, LendWork.Harvest, LendWork.Fighters, LendWork.Mend };

        /// <summary>Done on the colony's own map (mending a camp's gear); every other kind is done away.</summary>
        public static bool Here(LendWork k) => k == LendWork.Mend;

        /// <summary>The skill the work wants, by the game's own SkillDef name.</summary>
        public static string Skill(LendWork k)
        {
            switch (k)
            {
                case LendWork.Doctor: return "Medicine";
                case LendWork.Builder: return "Construction";
                case LendWork.Smith:
                case LendWork.Mend: return "Crafting";
                case LendWork.Teacher: return "Intellectual";
                case LendWork.Harvest: return "Plants";
                default: return "Shooting";
            }
        }

        /// <summary>A second skill that does as well (a guard or a fighter good with a blade), or null.</summary>
        public static string OrSkill(LendWork k) => k == LendWork.CaravanGuard || k == LendWork.Fighters ? "Melee" : null;

        public static LendDanger Danger(LendWork k)
        {
            switch (k)
            {
                case LendWork.Fighters:
                case LendWork.CaravanGuard: return LendDanger.Real;
                case LendWork.Doctor:
                case LendWork.Builder:
                case LendWork.Smith:
                case LendWork.Hunters: return LendDanger.Some;
                default: return LendDanger.Little;
            }
        }

        /// <summary>How many of the colony's people an ask wants: one doctor or teacher or mender, two or three for the rest.</summary>
        public static int Wanted(LendWork k, float roll)
        {
            if (k == LendWork.Doctor || k == LendWork.Teacher || k == LendWork.Mend || k == LendWork.Smith) return 1;
            float r = float.IsNaN(roll) ? 0.5f : roll;
            return k == LendWork.Fighters ? (r < 0.5f ? 2 : 3) : r < 0.6f ? 2 : 3;
        }

        /// <summary>The most the colony may send for one piece of work.</summary>
        public const int MostSent = 3;

        /// <summary>Able grown hands that must stay at home besides those who go.</summary>
        public const int KeepHome = 3;

        /// <summary>The colony may send so many: it keeps <see cref="KeepHome"/> able grown hands at home.</summary>
        public static bool KeepsHands(int able, int going) => going > 0 && able - going >= KeepHome;

        /// <summary>The days an ask is for, by its kind: a short errand for hunters, a week for builders.</summary>
        public static int AskDays(LendWork k, float roll)
        {
            float r = float.IsNaN(roll) ? 0.5f : roll;
            int least, most;
            switch (k)
            {
                case LendWork.Builder: least = 5; most = 8; break;
                case LendWork.Teacher: least = 4; most = 6; break;
                case LendWork.Hunters: least = 2; most = 4; break;
                case LendWork.Mend: least = 1; most = 1; break;
                case LendWork.Fighters: least = 3; most = 5; break;
                default: least = 3; most = 6; break;
            }
            return least + (int)(Clamp(r, 0f, 0.999f) * (most - least + 1));
        }

        /// <summary>The days the colony may offer its people for, in a posting.</summary>
        public static readonly int[] PostDays = { 3, 5, 7 };

        /// <summary>The skill an asker hopes for, by their age: a spacer town's clinic wants more than a tribe's.</summary>
        public static readonly int[] HopedByAge = { 5, 6, 8, 10 };

        public static int Hoped(int age) => HopedByAge[Clamp(age, 0, HopedByAge.Length - 1)];

        /// <summary>The skill the work is judged against: the ask's own, or for a posting (none set) what the answering people hope for.</summary>
        public static int HopedFor(int hoped, int age) => hoped > 0 ? hoped : Hoped(age);

        /// <summary>A good enough hand to put forward: at least this level in the skill.</summary>
        public const int LeastSkill = 4;

        // ================= Pay =================

        /// <summary>A hand's day by the asker's age, at skill 10 with little danger: a little less than the colony pays a hired hand.</summary>
        public static readonly float[] DayWageByAge = { 6f, 9f, 14f, 20f };

        /// <summary>A day's wage of one of the colony's people: by the asker's age, their skill (a twentieth a level from 10), the danger.</summary>
        public static float DayWage(int age, int skill, LendDanger danger)
        {
            float wage = DayWageByAge[Clamp(age, 0, DayWageByAge.Length - 1)];
            float bySkill = Clamp(1f + (skill - 10) * 0.05f, 0.6f, 1.6f);
            float byDanger = danger == LendDanger.Real ? 1.6f : danger == LendDanger.Some ? 1.15f : 1f;
            return wage * bySkill * byDanger;
        }

        /// <summary>The price for so many days of so many hands (their skills), to the nearest five, ten at least.</summary>
        public static int Price(int age, int[] skills, LendDanger danger, int days)
        {
            if (skills == null || skills.Length == 0 || days <= 0) return 0;
            float sum = 0f;
            foreach (int s in skills) sum += DayWage(age, s, danger);
            return Math.Max(10, (int)Math.Round(sum * days / 5f) * 5);
        }

        /// <summary>What the colony asks against the fair price in a posting.</summary>
        public static float AskingFactor(LendAsking a) => a == LendAsking.Less ? 0.8f : a == LendAsking.Dear ? 1.35f : 1f;

        /// <summary>How the asking moves a people's chance to answer a posting: likelier for less, much less likely when dear.</summary>
        public static float AskingChance(LendAsking a) => a == LendAsking.Less ? 1.3f : a == LendAsking.Dear ? 0.55f : 1f;

        /// <summary>What a people offers for a posting: the asking, a little under or over by their own reckoning.</summary>
        public static int Offered(int asking, float roll)
        {
            float r = float.IsNaN(roll) ? 0.5f : Clamp(roll, 0f, 1f);
            return Math.Max(10, (int)Math.Round(asking * (0.9f + 0.2f * r) / 5f) * 5);
        }

        /// <summary>Goods instead of silver, so many of a good of this worth for a price.</summary>
        public static int GoodsCount(int silver, float worth) => worth <= 0.01f ? 0 : Math.Max(1, (int)Math.Ceiling(silver * 1.1f / worth));

        /// <summary>What the work is paid when it turns out good, fair or poor: a little more for good work, a quarter less for poor.</summary>
        public static float PayFor(int outcome) => outcome >= 2 ? 1.1f : outcome <= 0 ? 0.75f : 1f;

        /// <summary>
        /// Called back before their days were done: what they still get of their share, by the days they served there (a
        /// broken word pays less than the days do), nothing before the first day.
        /// </summary>
        public static float EarlyShare(float served, float days)
        {
            if (days <= 0f || float.IsNaN(served) || served < 1f) return 0f;
            return Clamp(served / days, 0f, 1f) * 0.75f;
        }

        // ================= How it turns out =================

        /// <summary>
        /// How the work turns out for one of them: 2 good, 1 fair, 0 poor; by their skill against what the asker hoped for.
        /// Two levels over is good more often than not; four under is poor one time in two.
        /// </summary>
        public static int Outcome(int skill, int hoped, float roll)
        {
            float r = float.IsNaN(roll) ? 0.5f : Clamp(roll, 0f, 0.999f);
            if (r < PoorChance(skill, hoped)) return 0;
            return r < 1f - GoodChance(skill, hoped) ? 1 : 2;
        }

        /// <summary>The chance of good work by the skill against the hoped (<see cref="Outcome"/>), for the picker's word.</summary>
        public static float GoodChance(int skill, int hoped) => Clamp(0.35f + 0.08f * (skill - hoped), 0.05f, 0.9f);

        /// <summary>The chance of poor work by the skill against the hoped (<see cref="Outcome"/>).</summary>
        public static float PoorChance(int skill, int hoped) => Clamp(0.12f - 0.08f * (skill - hoped), 0.02f, 0.6f);

        /// <summary>The picker's word for one put forward: 2 likely good work, 1 fair, 0 may fall short.</summary>
        public static int Likely(int skill, int hoped) => GoodChance(skill, hoped) >= 0.5f ? 2 : PoorChance(skill, hoped) >= 0.25f ? 0 : 1;

        /// <summary>The work as a whole: the mean of each one's, rounded down to fair when it is mixed.</summary>
        public static int Overall(int[] outcomes)
        {
            if (outcomes == null || outcomes.Length == 0) return 1;
            float sum = 0f;
            foreach (int o in outcomes) sum += o;
            float mean = sum / outcomes.Length;
            return mean >= 1.6f ? 2 : mean < 0.6f ? 0 : 1;
        }

        /// <summary>Experience a day at the work (the game's own learning, the hand's liking for the skill on top): about a level's worth over a week for a middling hand.</summary>
        public const float XpPerDay = 1200f;

        public static float Xp(float days) => float.IsNaN(days) || days <= 0f ? 0f : days * XpPerDay;

        /// <summary>
        /// The odds of a hurt or an illness over a stint, before the harm budget (Harm.Chance): by the danger, and a little more
        /// for a long stint. A war's fighters most often come home with something.
        /// </summary>
        public static float HarmChance(LendDanger danger, float days)
        {
            float d = float.IsNaN(days) ? 3f : days;
            float baseChance = danger == LendDanger.Real ? 0.3f : danger == LendDanger.Some ? 0.1f : 0.04f;
            return baseChance * Clamp(d / 5f, 0.6f, 1.4f);
        }

        /// <summary>A keepsake from the town when they come home: one time in four after good work, now and then otherwise, never after a broken word.</summary>
        public static float KeepsakeChance(int outcome, bool broken) => broken ? 0f : outcome >= 2 ? 0.25f : outcome == 1 ? 0.08f : 0f;

        /// <summary>Goodwill with the people when the work is over: by how it went, less for a word broken.</summary>
        public static int Goodwill(int outcome, bool broken) => broken ? -6 : outcome >= 2 ? 6 : outcome == 1 ? 3 : 0;

        /// <summary>The town's fortune moved by good work done there (points of prosperity), nothing otherwise.</summary>
        public static float FortuneMove(int outcome, bool broken) => broken ? 0f : outcome >= 2 ? 2f : outcome == 1 ? 1f : 0f;

        // ================= Asks =================

        /// <summary>The first ask comes no sooner than this many days into the game.</summary>
        public const int FirstAskDay = 10;

        /// <summary>Days between one ask and the next at the least.</summary>
        public const float AskGapDays = 6f;

        /// <summary>The usual days between asks, about as often as one of the game's own small quests.</summary>
        public const float AskMtbDays = 14f;

        /// <summary>The farthest a town may be, in days on the road, for its people to ask for the colony's people or answer its offer.</summary>
        public const float MaxRoadDays = 6f;

        /// <summary>The most names kept (people by kind of work); the faintest go first.</summary>
        public const int MaxNames = 120;

        /// <summary>
        /// The days between asks: the usual, sooner the better the colony's name (all its scores together), later the worse;
        /// the event and good-event sliders (StoryPace.Events, EventSigns.Good) divide it.
        /// </summary>
        public static float MtbDays(float nameSum, float events, float good)
        {
            // The sliders at nothing: no asks at all.
            if (!float.IsNaN(events) && events <= 0f || !float.IsNaN(good) && good <= 0f) return float.PositiveInfinity;
            float byName = Clamp(1f + 0.08f * (float.IsNaN(nameSum) ? 0f : nameSum), 0.5f, 1.8f);
            float f = Clamp(float.IsNaN(events) ? 1f : events, 0.1f, 3f) * Clamp(float.IsNaN(good) ? 1f : good, 0.1f, 3f) * byName;
            return AskMtbDays / f;
        }

        /// <summary>The chance of an ask on a given day, from its days between.</summary>
        public static float DailyChance(float mtbDays) => mtbDays <= 0f || float.IsNaN(mtbDays) || float.IsInfinity(mtbDays) ? 0f : 1f - (float)Math.Exp(-1.0 / mtbDays);

        /// <summary>
        /// How much a people would want each kind now: what they need (sickness in their town, a lean time, the harvest, a
        /// war), whether the colony has a hand for it (its best in the skill), and the colony's name for that work with them.
        /// </summary>
        public static float KindWeight(float need, int best, float name)
        {
            if (need <= 0f || best < LeastSkill) return 0f;
            float byBest = Clamp(best / 10f, 0.4f, 1.8f);
            float byName = Clamp(1f + 0.15f * (float.IsNaN(name) ? 0f : name), 0.3f, 2f);
            return need * byBest * byName;
        }

        // ================= Postings =================

        /// <summary>
        /// A people's chance to answer a posting: by their goodwill (none below -20), the road to their nearest town, the
        /// colony's name for the work with them, whether they need it, and the asking.
        /// </summary>
        public static float AnswerChance(int goodwill, float tiles, float name, float need, LendAsking asking)
        {
            if (goodwill < -20) return 0f;
            float byGoodwill = Clamp(0.5f + goodwill / 200f, 0.3f, 1f);
            float t = float.IsNaN(tiles) ? 20f : tiles;
            float byRoad = t <= 10f ? 1f : t >= 40f ? 0.35f : 1f - (t - 10f) / 30f * 0.65f;
            float byName = Clamp(1f + 0.12f * (float.IsNaN(name) ? 0f : name), 0.3f, 1.8f);
            float byNeed = Clamp(0.4f + 0.3f * Math.Max(0f, need), 0.4f, 1.3f);
            return Clamp(0.45f * byGoodwill * byRoad * byName * byNeed * AskingChance(asking), 0f, 0.9f);
        }

        // ================= The colony's name =================

        /// <summary>The bounds of a name for one kind of work with one people.</summary>
        public const float NameLow = -6f, NameHigh = 8f;

        /// <summary>A name after a piece of work: good work raises it, poor work and a broken word lower it more.</summary>
        public static float NameAfter(float score, int outcome, bool broken)
        {
            float d = broken ? -2f : outcome >= 2 ? 1f : outcome == 1 ? 0.4f : -1.2f;
            return Clamp((float.IsNaN(score) ? 0f : score) + d, NameLow, NameHigh);
        }

        /// <summary>A tend for a camp's hurt (CampDoctor) counts this much toward the colony's name for doctors with their people.</summary>
        public const float TendCounts = 0.15f;

        /// <summary>A name fades toward nothing, a point in thirty days.</summary>
        public static float Decay(float score, float days)
        {
            if (float.IsNaN(score)) return 0f;
            float d = Math.Max(0f, float.IsNaN(days) ? 0f : days) / 30f;
            return score > 0f ? Math.Max(0f, score - d) : Math.Min(0f, score + d);
        }

        /// <summary>What other peoples hear of the colony's work with one people: a share of it.</summary>
        public const float HeardShare = 0.3f;

        /// <summary>The name a people knows: their own, and a share of what others say, within bounds.</summary>
        public static float Known(float own, float others) => Clamp((float.IsNaN(own) ? 0f : own) + HeardShare * (float.IsNaN(others) ? 0f : others), NameLow, NameHigh);

        /// <summary>The name in words: -2 poor, -1 uneven, 0 not known, 1 good, 2 fine. Never shown as a number.</summary>
        public static int Band(float score) => float.IsNaN(score) ? 0 : score <= -3f ? -2 : score <= -0.8f ? -1 : score >= 4f ? 2 : score >= 0.8f ? 1 : 0;

        // ================= Mending =================

        /// <summary>A piece is worn enough to mend below this share of its hit points.</summary>
        public const float MendBelow = 0.7f;

        /// <summary>The ticks to mend one piece, quicker for a better hand: about half an hour of the game at 10.</summary>
        public static int MendTicks(int skill) => Math.Max(500, 1800 - 60 * Clamp(skill, 0, 20));

        /// <summary>The share of its hit points a piece is mended to: most of the way, all of it for a master.</summary>
        public static float MendTo(int skill) => Clamp(0.75f + 0.0125f * Clamp(skill, 0, 20), 0.75f, 1f);

        /// <summary>What a camp pays for one piece mended: a share of its worth, a silver at least.</summary>
        public static int MendFee(float worth, float mended) => Math.Max(1, (int)Math.Round(Math.Max(0f, worth) * Clamp(mended, 0f, 1f) * 0.4f));

        /// <summary>The most pieces one ask is for.</summary>
        public const int MendMost = 8;

        // ================= Helpers =================

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
