using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of hired guards and escorts (Services/Guards.cs, Services/Escorts.cs; docs/hired-work.md): what they cost
    /// by their people's age and how they live, how many the colony may ask for and a people can spare, how often the right
    /// people are found, when wages fall due, their spirits and what they make of renewing or staying on, what is owed as a
    /// contract ends, and how rarely one of them asks to stay with the colony. Every number is a knob in ServiceMath's
    /// block. Pure: Tools/Tests/HiredDefenceTests.cs checks it.
    /// </summary>
    public static class HiredMath
    {
        /// <summary>A season in days (the game's quadrum).</summary>
        public const int SeasonDays = 15;

        // ================= The wage =================

        /// <summary>One fighter's wage a day by their people's age (0 tribal to 3 spacer; out of range read as the nearest).</summary>
        public static float DayWageEach(int age) => ServiceMath.GuardDayWageByAge[ServiceMath.Clamp(age, 0, ServiceMath.GuardDayWageByAge.Length - 1)];

        /// <summary>
        /// The band's fair wage a day as guards: each fighter's by their age, more in a camp of their own (they feed themselves),
        /// more from mercenaries; a whole silver at least.
        /// </summary>
        public static int GuardDayWage(int fighters, int age, GuardLiving living, bool mercenaries)
        {
            float v = Math.Max(1, fighters) * DayWageEach(age) * (living == GuardLiving.Camp ? ServiceMath.CampExtra : 1f) * (mercenaries ? ServiceMath.MercenaryWage : 1f);
            return Math.Max(1, (int)Math.Round(v));
        }

        /// <summary>The band's fair wage a day as escorts: a guard's for the road's risk, never their camp (they carry their own food).</summary>
        public static int EscortDayWage(int fighters, int age, bool mercenaries) =>
            Math.Max(1, (int)Math.Round(Math.Max(1, fighters) * DayWageEach(age) * ServiceMath.EscortFactor * (mercenaries ? ServiceMath.MercenaryWage : 1f)));

        /// <summary>What a day's wage comes to per payment: by the day it is a day's; by the season, fifteen days less the discount, to tens.</summary>
        public static int Period(int dayWage, ServicePayWhen when) =>
            when == ServicePayWhen.PerSeason ? ServiceMath.Round10(Math.Max(0, dayWage) * SeasonDays * ServiceMath.SeasonDiscount) : Math.Max(0, dayWage);

        /// <summary>A day's wage from what a payment comes to (the inverse of <see cref="Period"/>), for what is owed by the day.</summary>
        public static int DayOf(int period, ServicePayWhen when) =>
            when == ServicePayWhen.PerSeason ? Math.Max(1, (int)Math.Round(Math.Max(0, period) / (SeasonDays * ServiceMath.SeasonDiscount))) : Math.Max(0, period);

        /// <summary>
        /// Their asking a payment against what the colony offered, by why they take it (ServiceMath.AskFactor), give or take a
        /// tenth, now and then dear; by the day to whole silver, by the season to tens.
        /// </summary>
        public static int Asking(int offered, TakerWhy why, float roll, bool dear, ServicePayWhen when)
        {
            float r = float.IsNaN(roll) ? 0.5f : ServiceMath.Clamp(roll, 0f, 1f);
            float v = Math.Max(0, offered) * ServiceMath.AskFactor(why) * (0.9f + r * 0.2f);
            if (dear) v *= ServiceMath.DearFactor;
            return when == ServicePayWhen.PerSeason ? ServiceMath.Round10(v) : Math.Max(1, (int)Math.Round(v));
        }

        /// <summary>Renewed by guards in good spirits: a little less than before; otherwise the same.</summary>
        public static int Renewed(int wage, float morale) => morale >= 70f ? Math.Max(1, (int)Math.Round(wage * ServiceMath.RenewDiscount)) : wage;

        // ================= How many =================

        /// <summary>How many fighters the colony may ask for, by its home's wealth: two, one more for each step of wealth, six at most.</summary>
        public static int AskMost(float wealth)
        {
            if (float.IsNaN(wealth) || wealth < 0f) wealth = 0f;
            return ServiceMath.Clamp(ServiceMath.GuardsLeast + (int)(wealth / ServiceMath.WealthPerGuard), ServiceMath.GuardsLeast, ServiceMath.GuardsMost);
        }

        /// <summary>How many a people can spare by its towns: a small people few.</summary>
        public static int SendMost(int towns) => towns <= 1 ? ServiceMath.OneTownSends : towns <= 3 ? ServiceMath.FewTownsSends : ServiceMath.GuardsMost;

        /// <summary>How many they send: what was asked as far as they can spare, now and then one fewer, never fewer than two (or one, if one was asked).</summary>
        public static int Sends(int asked, int towns, float roll)
        {
            int n = Math.Min(Math.Max(1, asked), SendMost(towns));
            if (!float.IsNaN(roll) && roll < ServiceMath.FewerChance) n--;
            return Math.Max(Math.Min(2, Math.Max(1, asked)), n);
        }

        // ================= Who answers =================

        /// <summary>The chance an answer comes for guards or escorts: a bounty's (ServiceMath.AnswerChance) less for the longer ask.</summary>
        public static float FindChance(float answer, HiredWork kind, bool openEnded)
        {
            if (float.IsNaN(answer) || answer <= 0f) return 0f;
            float f = kind == HiredWork.Escort ? ServiceMath.EscortFind : kind == HiredWork.Guards ? ServiceMath.GuardFind * (openEnded ? ServiceMath.OpenEndedFind : 1f) : 1f;
            return ServiceMath.Clamp(answer * f, 0f, 0.9f);
        }

        // ================= Time and pay =================

        /// <summary>Ticks between payments: a few days by the day, a season by the season.</summary>
        public static int PayTicks(ServicePayWhen when) => (when == ServicePayWhen.PerSeason ? SeasonDays : ServiceMath.PayEveryDays) * ServiceMath.DayTicks;

        /// <summary>Days served since the last settling (whole days, rounded up, one at least once any time has passed).</summary>
        public static int DaysOwed(int since, int now)
        {
            if (since < 0 || now <= since) return 0;
            return Math.Max(1, (int)Math.Ceiling((now - since) / (double)ServiceMath.DayTicks - 0.05));
        }

        /// <summary>A payment the stores can't make, missed this long ago: they go.</summary>
        public static bool UnpaidTooLong(int missedAt, int now) => missedAt >= 0 && now - missedAt >= ServiceMath.UnpaidGraceHours * ServiceMath.HourTicks;

        /// <summary>The term is over (an open-ended contract has none).</summary>
        public static bool TermOver(int termEnd, int now) => termEnd >= 0 && now >= termEnd;

        /// <summary>How far a season's term has gone, in words for the board (keys CC_Hire_Term_*): early, half, late; never a count of days.</summary>
        public static string TermWord(int start, int termEnd, int now)
        {
            if (termEnd < 0 || start < 0 || termEnd <= start) return "open";
            float done = (now - start) / (float)(termEnd - start);
            return done < 0.34f ? "early" : done < 0.75f ? "half" : "late";
        }

        // ================= Their spirits =================

        /// <summary>Their spirits after a day: housed or sleeping rough, fed or hungry, kept within 0 to 100.</summary>
        public static float Day(float morale, bool housed, bool rough, bool fed, bool hungry)
        {
            float d = 0f;
            if (rough) d += ServiceMath.MoraleRough;
            else if (housed) d += ServiceMath.MoraleHoused;
            if (hungry) d += ServiceMath.MoraleHungry;
            else if (fed) d += ServiceMath.MoraleFed;
            return Morale(morale, d);
        }

        /// <summary>Their spirits moved by so much, kept within 0 to 100.</summary>
        public static float Morale(float morale, float delta) => ServiceMath.Clamp((float.IsNaN(morale) ? ServiceMath.MoraleStart : morale) + (float.IsNaN(delta) ? 0f : delta), 0f, 100f);

        /// <summary>Their spirits in words (keys CC_Hire_Morale_*): good, content, grumbling, sour.</summary>
        public static string MoraleWord(float morale) => morale >= 70f ? "good" : morale >= ServiceMath.RenewAt ? "content" : morale >= ServiceMath.QuitBelow ? "grumbling" : "sour";

        /// <summary>They would stay another season.</summary>
        public static bool Renews(float morale) => !float.IsNaN(morale) && morale >= ServiceMath.RenewAt;

        /// <summary>They would rather go (an open-ended watch ends at the season's turn).</summary>
        public static bool Quits(float morale) => float.IsNaN(morale) || morale < ServiceMath.QuitBelow;

        /// <summary>They have lost too many of their own to go on.</summary>
        public static bool TooManyLost(int came, int fell) => came > 0 && fell > 0 && fell >= Math.Max(1, (int)Math.Ceiling(came * ServiceMath.LosesTooMany));

        /// <summary>
        /// How many of them fell: those serving less those alive (a fallen one's record may be let go with their body), never
        /// fewer than counted. One who joined the colony is no longer serving, so is never counted fallen.
        /// </summary>
        public static int Fell(int fellSeen, int serving, int alive) => Math.Max(Math.Max(0, fellSeen), serving - Math.Max(0, alive));

        /// <summary>Those serving once one of them has joined the colony (Guards.TakeIn): one fewer, none when the last joins.</summary>
        public static int ServingAfterJoin(int serving) => Math.Max(0, serving - 1);

        /// <summary>Those who came: those serving and those who joined the colony (the guards' end letter's "came").</summary>
        public static int Came(int serving, int joined) => Math.Max(0, serving) + Math.Max(0, joined);

        // ================= A hopeless fight =================

        /// <summary>Against this many times their side's strength, going out to fight is hopeless: they hold their post instead.</summary>
        public const float HopelessRatio = 3f;

        /// <summary>The attackers are far stronger than the guards and the colony's own fighters together.</summary>
        public static bool Hopeless(float enemyPoints, float ourPoints) =>
            !float.IsNaN(enemyPoints) && enemyPoints > 0f && enemyPoints > HopelessRatio * Math.Max(1f, float.IsNaN(ourPoints) ? 0f : ourPoints);

        // ================= How it ends =================

        /// <summary>Their people's goodwill as it ends: kept, a little; ended by the colony and paid, a little less; unpaid, less; turned on, much less.</summary>
        public static int Goodwill(HireEnd end, bool paidInFull)
        {
            switch (end)
            {
                case HireEnd.Kept: return paidInFull ? 4 : -8;
                case HireEnd.Dismissed: return paidInFull ? 2 : -8;
                case HireEnd.Unpaid: return -8;
                case HireEnd.Betrayed: return -25;
                default: return paidInFull ? 0 : -8;
            }
        }

        /// <summary>
        /// The share of escorts' earned wages owed as it ends: all of it back with the caravan; half when the caravan was lost;
        /// for the fallen alone a part (BountyMath's share a fallen fighter, half at most) when none of them came back; nothing
        /// else. The fee each is owed whenever they came.
        /// </summary>
        public static float EscortShare(HireEnd end, int fell)
        {
            switch (end)
            {
                case HireEnd.Kept: return 1f;
                case HireEnd.CaravanLost: return 0.5f;
                case HireEnd.Gone: return fell <= 0 ? 0f : Math.Min(BountyMath.FallenShareMost, BountyMath.FallenShareEach * fell);
                default: return 0f;
            }
        }

        /// <summary>
        /// What escorts are owed as it ends, in the contract's coin: their share of the days away's wages, and in silver their
        /// fee each for coming (goods are owed by the day alone); silver to tens, goods rounded up, nothing when nothing is due.
        /// </summary>
        public static int EscortOwed(HireEnd end, int came, int fell, int dayWage, int days, bool silver)
        {
            if (end == HireEnd.Betrayed) return 0;
            float fee = silver ? Math.Max(0, came) * ServiceMath.FeeEach : 0f;
            float v = fee + Math.Max(0, dayWage) * Math.Max(0, days) * EscortShare(end, fell);
            if (v <= 0f) return 0;
            return silver ? ServiceMath.Round10(v) : (int)Math.Ceiling(v);
        }

        // ================= Staying with the colony =================

        /// <summary>
        /// One of them may ask to stay: after long service, in good spirits, with a circumstance worth a story, never asked before
        /// on this contract, and none at the colony for a long while. The weekly roll is <see cref="JoinRoll"/>.
        /// </summary>
        public static bool MayAskToStay(float daysServed, float morale, bool circumstance, bool askedBefore, int colonyLast, int now, float afterDays = ServiceMath.JoinAfterDays)
        {
            if (askedBefore || !circumstance || float.IsNaN(daysServed) || daysServed < afterDays || float.IsNaN(morale) || morale < ServiceMath.JoinMorale) return false;
            return colonyLast < 0 || now - colonyLast >= (int)(ServiceMath.JoinGapDays * ServiceMath.DayTicks);
        }

        public static bool JoinRoll(float roll) => !float.IsNaN(roll) && roll < ServiceMath.JoinWeekly;

        /// <summary>A bond worth staying for: this opinion of one of the colony, or more.</summary>
        public static bool Bond(int opinion) => opinion >= ServiceMath.JoinBond;
    }
}
