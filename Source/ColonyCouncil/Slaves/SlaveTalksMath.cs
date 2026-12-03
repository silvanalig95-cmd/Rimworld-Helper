using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How one talk with the slave went, as the lines show it.</summary>
    public enum SlaveTalkTone : byte
    {
        Bad,
        Mixed,
        Good
    }

    /// <summary>How the talks stand, in words on the slave's inspect line, the slave tab and the card.</summary>
    public enum SlaveTalkState : byte
    {
        NotBegun,
        GoingBadly,
        Unsure,
        Listening,
        ComingRound,
        AsksToStay,
        AsksToGoHome
    }

    /// <summary>Where the talks come to after a talk: on, won over (the slave asks to stay free), or failed (the slave asks to go home).</summary>
    public enum SlaveTalkEnd : byte
    {
        None,
        Won,
        Failed
    }

    /// <summary>What moves the measure, each named in words where the talks are shown (what helps, what holds them back).</summary>
    public enum SlaveTalkPart : byte
    {
        Skill,
        Mood,
        Warden,
        Colony,
        Time,
        Kin,
        Hostile,
        Goodwill,
        NoHome,
        Traits
    }

    /// <summary>What a talk is worked out from, read from the game when the warden and the slave sit down.</summary>
    public struct SlaveTalkInput
    {
        /// <summary>The warden's Social skill, 0 to 20.</summary>
        public int social;
        /// <summary>The slave's mood, 0 to 1.</summary>
        public float mood;
        /// <summary>The slave's opinion of the warden, -100 to 100.</summary>
        public float opinionOfWarden;
        /// <summary>The slave's opinion of the colony's free people on the map, on average, -100 to 100.</summary>
        public float opinionOfColony;
        /// <summary>Days with the colony (the game's time-as-colonist record, which a slave's days count in).</summary>
        public float days;
        /// <summary>The slave still has a people to go back to (their home faction, not the colony's, not defeated).</summary>
        public bool hasHome;
        /// <summary>That people's goodwill with the colony, -100 to 100.</summary>
        public int goodwill;
        /// <summary>That people is at war with the colony.</summary>
        public bool hostile;
        /// <summary>Living kin among that people (blood family, a spouse, a fiancé or a lover).</summary>
        public int kin;
        /// <summary>The slave's traits, summed with <see cref="SlaveTalksMath.TraitPart"/>.</summary>
        public float traits;
        /// <summary>The day's chance, 0 to 1 (half: no spread).</summary>
        public float noise;
    }

    /// <summary>
    /// Talks that win a slave over (Slaves/SlaveTalks.cs; the player, 3 December 2026: "there should also be some option
    /// where I can convince the slave to become just a free pawn in my colony"). Pure, no game types: the measure's step
    /// from what the game says of the warden and the slave, where the talks end, the words for how they stand, the
    /// suppression they ease and the rebellion a refusal makes likelier. Tools/Tests (SlaveTalksTests) checks it.
    /// <para>
    /// The measure ("won over") starts at 0 and moves once a talk, about once a day. A fair warden (Social 8) with a
    /// slave in a middling mood (50%) and no ties pulling them home wins them over in about twelve talks; a skilled one
    /// in eight to ten; a slave of a people at war with the colony, or in a low mood, takes the full
    /// <see cref="MaxTalks"/>, and with kin among that people as well the talks fail. At <see cref="WonAt"/> the slave
    /// asks to stay free; at <see cref="FailAt"/>, or with the talks still short of <see cref="StallWon"/> after
    /// <see cref="MaxTalks"/>, they ask to go home.
    /// </para>
    /// </summary>
    public static class SlaveTalksMath
    {
        // ---------------- The measure and its ends ----------------

        /// <summary>Where the talks start.</summary>
        public const float Start = 0f;
        /// <summary>The slave asks to stay free at this (after <see cref="MinTalks"/>).</summary>
        public const float WonAt = 1f;
        /// <summary>The slave asks to go home at this (after <see cref="MinTalks"/>).</summary>
        public const float FailAt = -0.6f;
        /// <summary>The measure is held between these.</summary>
        public const float Floor = -1f, Ceiling = 1.2f;
        /// <summary>No end before this many talks: a slave isn't won over, or lost, in a day or two.</summary>
        public const int MinTalks = 5;
        /// <summary>After this many talks (a season and a half of days) the talks end either way: won at <see cref="StallWon"/> or more, else failed.</summary>
        public const int MaxTalks = 24;
        public const float StallWon = 0.6f;

        // ---------------- When ----------------

        /// <summary>About once a day: a talk once this long after the last.</summary>
        public const int TalkGapTicks = 48000;
        /// <summary>The game's own least time between two suppressions of a slave (Pawn_GuestTracker.MinSlaveSuppressionIntervalTicks).</summary>
        public const int SuppressGapTicks = 60000;
        /// <summary>An ask unanswered and no longer in the letter stack is let go after this, and asked again at the next talk.</summary>
        public const int AskLapseTicks = 60000;
        /// <summary>A pause in the talks: after this many days without a talk, the measure fades towards nothing by <see cref="FadePerDay"/> a day.</summary>
        public const float FadeAfterDays = 3f, FadePerDay = 0.03f;

        // ---------------- The step ----------------

        /// <summary>What the warden brings to each talk, times <see cref="SkillFactor"/>.</summary>
        public const float BaseStep = 0.05f;
        /// <summary>One talk moves the measure at most this much either way.</summary>
        public const float StepMin = -0.2f, StepMax = 0.25f;
        /// <summary>The mood that neither helps nor hinders, and how much the mood counts.</summary>
        public const float MoodMiddle = 0.35f, MoodWeight = 0.2f;
        /// <summary>A hundred points of opinion of the warden, or of the colony's people, moves a talk this much.</summary>
        public const float WardenWeight = 0.05f, ColonyWeight = 0.05f;
        /// <summary>A slave taken only lately holds out (<see cref="FreshDays"/>, <see cref="FreshPart"/>); days with the colony help, up to <see cref="SettledPart"/> at <see cref="SettledDays"/>.</summary>
        public const float FreshDays = 3f, FreshPart = -0.02f, SettledDays = 60f, SettledPart = 0.03f;
        /// <summary>A hundred points of the home people's goodwill moves a talk this much; their being at war, and each kin there (at most <see cref="KinMost"/>), hold the slave back.</summary>
        public const float GoodwillWeight = 0.025f, HostilePart = -0.03f, KinPart = -0.02f;
        public const int KinMost = 3;
        /// <summary>No people to go back to: nothing pulls them away.</summary>
        public const float NoHomePart = 0.03f;
        /// <summary>The traits together count at most this much either way.</summary>
        public const float TraitsMost = 0.05f;
        /// <summary>The day's chance spreads a talk by up to half this either way.</summary>
        public const float Spread = 0.06f;

        /// <summary>The warden's Social skill as a factor on <see cref="BaseStep"/>: 0.4 at none, about 1 at 8, 2 at 20.</summary>
        public static float SkillFactor(int social) => Clamp(0.4f + 0.08f * Clamp(social, 0, 20), 0.4f, 2f);

        public static float MoodPart(float mood) => (Clamp01(mood) - MoodMiddle) * MoodWeight;

        public static float WardenPart(float opinion) => Clamp(opinion, -100f, 100f) / 100f * WardenWeight;

        public static float ColonyPart(float opinion) => Clamp(opinion, -100f, 100f) / 100f * ColonyWeight;

        /// <summary>Days with the colony: a slave taken in the last three days holds out; from then on it helps more, up to two months.</summary>
        public static float TimePart(float days)
        {
            if (days < FreshDays) return FreshPart;
            return Clamp01((days - FreshDays) / (SettledDays - FreshDays)) * SettledPart;
        }

        /// <summary>Ties to the home people: none (no people to go back to) helps; their goodwill, their being at war and kin there.</summary>
        public static float HomePart(bool hasHome, int goodwill, bool hostile, int kin)
        {
            if (!hasHome) return NoHomePart;
            return GoodwillPart(goodwill) + (hostile ? HostilePart : 0f) + KinOf(kin);
        }

        public static float GoodwillPart(int goodwill) => Clamp(goodwill, -100, 100) / 100f * GoodwillWeight;

        public static float KinOf(int kin) => Math.Min(Math.Max(kin, 0), KinMost) * KinPart;

        /// <summary>
        /// One trait's part, by the game's def name and degree: kind people take a kind word well, the greedy see a free
        /// colonist's share, the abrasive and the steady-nerved hold out, the nervous give way a little. Others count nothing.
        /// </summary>
        public static float TraitPart(string defName, int degree)
        {
            switch (defName)
            {
                case "Kind": return 0.02f;
                case "Greedy": return 0.01f;
                case "Abrasive": return -0.015f;
                case "Nerves": return degree >= 2 ? -0.025f : degree == 1 ? -0.012f : degree == -1 ? 0.01f : 0f;
                default: return 0f;
            }
        }

        /// <summary>The traits taken together, held to <see cref="TraitsMost"/> either way.</summary>
        public static float Traits(IEnumerable<(string defName, int degree)> traits)
        {
            float sum = 0f;
            if (traits != null)
                foreach (var (d, g) in traits)
                    sum += TraitPart(d, g);
            return Clamp(sum, -TraitsMost, TraitsMost);
        }

        /// <summary>Each part of one talk's step, before the day's chance (what the talks are shown to rest on).</summary>
        public static List<(SlaveTalkPart part, float value)> Parts(SlaveTalkInput i)
        {
            var list = new List<(SlaveTalkPart, float)>
            {
                (SlaveTalkPart.Skill, BaseStep * SkillFactor(i.social)),
                (SlaveTalkPart.Mood, MoodPart(i.mood)),
                (SlaveTalkPart.Warden, WardenPart(i.opinionOfWarden)),
                (SlaveTalkPart.Colony, ColonyPart(i.opinionOfColony)),
                (SlaveTalkPart.Time, TimePart(i.days)),
                (SlaveTalkPart.Traits, Clamp(i.traits, -TraitsMost, TraitsMost))
            };
            if (!i.hasHome) list.Add((SlaveTalkPart.NoHome, NoHomePart));
            else
            {
                list.Add((SlaveTalkPart.Goodwill, GoodwillPart(i.goodwill)));
                if (i.hostile) list.Add((SlaveTalkPart.Hostile, HostilePart));
                if (i.kin > 0) list.Add((SlaveTalkPart.Kin, KinOf(i.kin)));
            }
            return list;
        }

        /// <summary>One talk's step: its parts, and the day's chance, held between <see cref="StepMin"/> and <see cref="StepMax"/>.</summary>
        public static float Step(SlaveTalkInput i)
        {
            float sum = 0f;
            foreach (var (_, v) in Parts(i)) sum += v;
            sum += (Clamp01(i.noise) - 0.5f) * Spread;
            return Clamp(sum, StepMin, StepMax);
        }

        /// <summary>
        /// The part that helps most, or (with <paramref name="helps"/> false) holds them back most, worth naming: its
        /// value at least <paramref name="least"/> either way. The warden's skill helps only when it's above a fair one
        /// (Social 10), and holds back only when it's poor (below 4); null when nothing stands out.
        /// </summary>
        public static SlaveTalkPart? Strongest(IList<(SlaveTalkPart part, float value)> parts, bool helps, float least = 0.012f)
        {
            SlaveTalkPart? best = null;
            float bestValue = 0f;
            if (parts == null) return null;
            foreach (var (p, raw) in parts)
            {
                float v = raw;
                // The warden's skill is always some help: only what it brings beyond, or short of, a fair warden counts.
                if (p == SlaveTalkPart.Skill) v = raw - BaseStep * SkillFactor(10);
                if (p == SlaveTalkPart.Skill && !helps) v = raw - BaseStep * SkillFactor(4);
                float signed = helps ? v : -v;
                if (signed >= least && signed > bestValue)
                {
                    bestValue = signed;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>How a talk went, as the lines show it: well from a step of <see cref="GoodTalk"/>, badly below nothing.</summary>
        public const float GoodTalk = 0.06f;

        public static SlaveTalkTone Tone(float step) => step >= GoodTalk ? SlaveTalkTone.Good : step < 0f ? SlaveTalkTone.Bad : SlaveTalkTone.Mixed;

        /// <summary>After a pause of more than <see cref="FadeAfterDays"/>, the measure fades towards nothing for each day beyond it.</summary>
        public static float Faded(float measure, float daysSinceLast)
        {
            if (daysSinceLast <= FadeAfterDays) return measure;
            float by = (daysSinceLast - FadeAfterDays) * FadePerDay;
            if (measure > 0f) return Math.Max(0f, measure - by);
            if (measure < 0f) return Math.Min(0f, measure + by);
            return measure;
        }

        /// <summary>The measure after a talk, held between <see cref="Floor"/> and <see cref="Ceiling"/>.</summary>
        public static float After(float measure, float step) => Clamp(measure + step, Floor, Ceiling);

        /// <summary>Where the talks are after <paramref name="talks"/> talks with the measure at <paramref name="measure"/>.</summary>
        public static SlaveTalkEnd Outcome(float measure, int talks)
        {
            if (talks < MinTalks) return SlaveTalkEnd.None;
            if (measure >= WonAt) return SlaveTalkEnd.Won;
            if (measure <= FailAt) return SlaveTalkEnd.Failed;
            if (talks >= MaxTalks) return measure >= StallWon ? SlaveTalkEnd.Won : SlaveTalkEnd.Failed;
            return SlaveTalkEnd.None;
        }

        /// <summary>The bands of the measure in words: going badly up to this, unsure up to the next, listening, then coming round.</summary>
        public const float BadlyBelow = -0.3f, ListeningFrom = 0.25f, ComingRoundFrom = 0.6f;

        /// <summary>How the talks stand: an ask waiting first (1 to stay, 2 to go home), then none yet, then the measure's band.</summary>
        public static SlaveTalkState State(float measure, int talks, int asked)
        {
            if (asked == 1) return SlaveTalkState.AsksToStay;
            if (asked == 2) return SlaveTalkState.AsksToGoHome;
            if (talks <= 0) return SlaveTalkState.NotBegun;
            if (measure <= BadlyBelow) return SlaveTalkState.GoingBadly;
            if (measure < ListeningFrom) return SlaveTalkState.Unsure;
            if (measure < ComingRoundFrom) return SlaveTalkState.Listening;
            return SlaveTalkState.ComingRound;
        }

        /// <summary>The language key of a state's word (CC_SlvT_State_...).</summary>
        public static string StateKey(SlaveTalkState s) => "CC_SlvT_State_" + s;

        /// <summary>A state's colour by meaning (UiKit): 1 good, 0 plain, -1 bad, 2 information.</summary>
        public static int StateSign(SlaveTalkState s)
        {
            switch (s)
            {
                case SlaveTalkState.GoingBadly:
                case SlaveTalkState.AsksToGoHome:
                    return -1;
                case SlaveTalkState.Listening:
                    return 2;
                case SlaveTalkState.ComingRound:
                case SlaveTalkState.AsksToStay:
                    return 1;
                default:
                    return 0;
            }
        }

        // ---------------- Suppression eased ----------------

        /// <summary>
        /// While the talks go well the slave needs less suppressing: their suppression falls this much more slowly a day
        /// (a stage of the hediff Rimfolk_SlaveTalksEasing, on the game's own stat SlaveSuppressionFallRate, which falls
        /// 20% a day above 30% suppression). Listening, a little; coming round or asking to stay, a little more; else none.
        /// </summary>
        public const float EaseListening = 0.03f, EaseComingRound = 0.05f;

        /// <summary>The easing's stage by the state: 0 none, 1 listening, 2 coming round (and asking to stay).</summary>
        public static int EaseStage(SlaveTalkState s) =>
            s == SlaveTalkState.Listening ? 1 : s == SlaveTalkState.ComingRound || s == SlaveTalkState.AsksToStay ? 2 : 0;

        /// <summary>The easing lasts this long after the last talk that kept it (the talks pausing let it go).</summary>
        public const int EaseTicks = 150000;

        // ---------------- A refusal ----------------

        /// <summary>
        /// A slave won over and kept a slave all the same is this many times as likely to rebel, while their memory of
        /// it lasts (on the game's own rebellion chance, SlaveRebellionUtility.InitiateSlaveRebellionMtbDays: its mean time
        /// divided by this). The game's own factors run from 1.7 (a room at the map's edge) to 20 (no free colonist home);
        /// their low mood counts on top, by the game's own mood factor.
        /// </summary>
        public const float KeptRebellionFactor = 1.5f;

        /// <summary>A rebellion's mean time in days with the factor: the game's "won't rebel" (below 0) and nothing kept as they are.</summary>
        public static float RebellionMtb(float mtbDays, bool kept) => kept && mtbDays > 0f ? mtbDays / KeptRebellionFactor : mtbDays;

        // ---------------- The talk ----------------

        /// <summary>A talk holds the two at least this long, at most this long (in ticks), its lines said and read in turn.</summary>
        public const int TalkTicksMin = 600, TalkTicksMax = 1800;

        /// <summary>A visit only to suppress (no talk due): the warden's word and the game's own suppression, after this pause.</summary>
        public const int SuppressPauseTicks = 240;

        /// <summary>How long the two stay together: what the lines take, held between <see cref="TalkTicksMin"/> and <see cref="TalkTicksMax"/>.</summary>
        public static int TalkTicks(int linesTicks) => Math.Min(TalkTicksMax, Math.Max(TalkTicksMin, linesTicks));

        /// <summary>
        /// What the slave's last word is about (the talks not ending there: an ask takes its place): on a good talk what
        /// helps most; on a bad one what holds them back most; on a middling one what holds them back, else what helps.
        /// Null: a word by how the talk went.
        /// </summary>
        public static (SlaveTalkPart part, bool helps)? LastWordAbout(IList<(SlaveTalkPart part, float value)> parts, SlaveTalkTone tone)
        {
            var help = Strongest(parts, true);
            var hold = Strongest(parts, false);
            if (tone == SlaveTalkTone.Good) return help.HasValue ? (help.Value, true) : ((SlaveTalkPart, bool)?)null;
            if (hold.HasValue) return (hold.Value, false);
            if (tone == SlaveTalkTone.Mixed && help.HasValue) return (help.Value, true);
            return null;
        }

        /// <summary>The most records kept: the slaves in talks, or talked with lately (the oldest let go first).</summary>
        public const int MaxRecords = 40;

        /// <summary>A talk is due: the slave not waiting on an answer, and none yet or the last at least <see cref="TalkGapTicks"/> ago.</summary>
        public static bool TalkDue(int talks, int lastTalkTick, int asked, int now) => asked == 0 && (talks <= 0 || now - lastTalkTick >= TalkGapTicks);

        /// <summary>Suppression is due as the game has it: low enough to be suppressed, and a day since the last.</summary>
        public static bool SuppressDue(bool canBeSuppressed, int lastSuppressedTick, int now) => canBeSuppressed && now - lastSuppressedTick >= SuppressGapTicks;

        /// <summary>An ask no longer waiting in the letter stack is let go after <see cref="AskLapseTicks"/>.</summary>
        public static bool AskLapsed(int asked, int askedTick, bool letterWaiting, int now) => asked != 0 && !letterWaiting && now - askedTick >= AskLapseTicks;

        // ---------------- A typical run ----------------

        /// <summary>
        /// How many talks it takes to reach an end with every talk the same (the day's chance at its middle), or
        /// <see cref="MaxTalks"/> when the talks run out first; <paramref name="end"/> says which end.
        /// </summary>
        public static int TalksToEnd(SlaveTalkInput i, out SlaveTalkEnd end)
        {
            i.noise = 0.5f;
            float step = Step(i), m = Start;
            for (int n = 1; n <= MaxTalks; n++)
            {
                m = After(m, step);
                end = Outcome(m, n);
                if (end != SlaveTalkEnd.None) return n;
            }
            end = SlaveTalkEnd.None;
            return MaxTalks;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
