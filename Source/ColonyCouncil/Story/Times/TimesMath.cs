using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>How strongly the times lean what comes (the setting "How strongly the times lean"; light by default, the player's pick of 6 December 2026).</summary>
    public enum TimesLean
    {
        Off,
        Light,
        Usual,
        Strong
    }

    /// <summary>The setting "Lean of this colony's times": let them come as the world gives them, or toward one kind of time for the whole run.</summary>
    public enum TimesTheme
    {
        LetThemCome,
        Gods,
        War,
        Sky,
        HardLands,
        Trade
    }

    /// <summary>
    /// One stage of a time (early, heart, after) and what ends it (the player, 6 December 2026: "as long as its story takes"):
    /// it is never over before <see cref="floorDays"/> and always over by <see cref="capDays"/>; between them it ends when
    /// one of <see cref="endsWhen"/> holds (TimesMath's condition keys). The days (<see cref="minDays"/> to
    /// <see cref="maxDays"/>) are one of those conditions, never the clock.
    /// </summary>
    public class TimeStageSpec
    {
        /// <summary>A stage this time does not have (a quiet time is all heart).</summary>
        public bool skip;
        public float minDays = 3f, maxDays = 6f;
        public float floorDays = 2f;
        public float capDays = 30f;
        /// <summary>For "quiet": days with none of the time's own events.</summary>
        public float quietDays = 7f;
        /// <summary>For "heartCame" and "afterCame": how many of the time's own events of that stage.</summary>
        public int came = 1;
        public List<string> endsWhen = new List<string>();
    }

    /// <summary>One of a time's subjects (EventSubjects.All) and how much it belongs to the time (1 its own, less a neighbour's).</summary>
    public class TimeSubjectWeight
    {
        public string subject;
        public float weight = 1f;
    }

    /// <summary>
    /// A time that may follow this one (A5), and how much more likely: only after it ended this way, when <see cref="ending"/>
    /// is set (what ended its heart, a truce or a beaten people, or how its story ended, TimesStoryMath.EndingsOf); only after
    /// this cause of it, when <see cref="fromVariant"/> is; and with this cause for the next, when <see cref="variant"/> is
    /// (a long winter brings the beasts that the winter starves). Softly: it weighs the next, never picks it.
    /// </summary>
    public class TimeFollow
    {
        public string time;
        public float weight = 1f;
        public string ending;
        public string fromVariant;
        public string variant;
    }

    /// <summary>A lever of the systems on their own clock (StoryWaysMath's keys) the time raises, in one stage or all.</summary>
    public class TimeRaise
    {
        public string key;
        public float factor = 1f;
        /// <summary>early, heart or after; empty for every stage.</summary>
        public string stage;
    }

    /// <summary>What can choose a time: what the world holds now and what the colony has done, each with its weight.</summary>
    public class TimeChooser
    {
        /// <summary>Its weight once it has a reason at all (a time never comes from nothing).</summary>
        public float weight = 0.3f;
        /// <summary>Kinds of world situation (WorldSituationDef.kind) running near the colony that call it.</summary>
        public List<string> situationKinds = new List<string>();
        public float situation = 3f;
        /// <summary>The people with the most grievance against the colony (StoryReasons).</summary>
        public float grievance;
        /// <summary>The god whose will is highest (GodWill), as the world reads it.</summary>
        public float godWill;
        /// <summary>The seasons that call it (spring, summer, autumn, winter).</summary>
        public List<string> seasons = new List<string>();
        public float season;
        /// <summary>A hard season at home: deep cold or great heat.</summary>
        public float hardSeason;
        /// <summary>The towns' fortunes: many low, many high, many at either end.</summary>
        public float fortunesLow, fortunesHigh, fortunesSwing;
        /// <summary>The colony's deeds as the peoples remember them (StoryDirection.Deeds), kind or cruel.</summary>
        public float deedsKind, deedsCruel;
        /// <summary>The time's own subjects in what came lately.</summary>
        public float seen = 1f;
        /// <summary>The colony's own leaning (gods, war, trade) and its weight.</summary>
        public string colonyLean;
        public float leaning = 1.5f;
        /// <summary>The setting "Lean of this colony's times" values that favour it.</summary>
        public List<string> playerLean = new List<string>();
        /// <summary>Only with one of these mods or DLCs (package ids); empty for any game.</summary>
        public List<string> mods = new List<string>();
    }

    /// <summary>What the world holds when a time is chosen, read once by TimesTracker.</summary>
    public class TimesWorld
    {
        public List<string> runningKinds = new List<string>();
        /// <summary>The most reason any hostile people has to come (StoryReasons.Reason).</summary>
        public float grievance;
        /// <summary>The highest god's will, 0 (as little as can be) to 1 (as much).</summary>
        public float godWill;
        public int quarter;
        public bool hardSeason;
        /// <summary>Shares of the towns in detail low (struggling, poor), high (thriving, flourishing) and at either end.</summary>
        public float fortunesLow, fortunesHigh, fortunesSwing;
        /// <summary>-1 cruel to 1 kind.</summary>
        public float deeds;
        public Dictionary<string, float> seen = new Dictionary<string, float>();
        /// <summary>The colony's leaning, 0 to 1 each: gods, war, trade.</summary>
        public Dictionary<string, float> leaning = new Dictionary<string, float>();
        public TimesTheme theme = TimesTheme.LetThemCome;
    }

    /// <summary>
    /// The arithmetic of the times (docs/the-times-proposals.md, A2 to A6), with no game types so Tools/Tests reads it: an
    /// event's lean by its subjects and stage, the cap that keeps the times to their share of what comes, the levers of the
    /// systems on their own clock, the stages' ends, choosing the next time, and the colony's leaning.
    /// </summary>
    public static class TimesMath
    {
        // ================= The stages =================

        public const string Early = "early", Heart = "heart", After = "after", Any = "any";
        public static readonly string[] Stages = { Early, Heart, After };

        public static int StageIndex(string s) => s == Early ? 0 : s == Heart ? 1 : s == After ? 2 : -1;

        public static string StageName(int i) => i >= 0 && i < Stages.Length ? Stages[i] : null;

        // ================= The times =================

        public const string Signs = "signs", War = "war", Sky = "sky", HardYears = "hardyears", Sickness = "sickness", Beasts = "beasts", Plenty = "plenty",
            Peoples = "peoples", Weather = "weather", OldPowers = "oldpowers", Quiet = "quiet";

        public static readonly string[] Keys = { Signs, War, Sky, HardYears, Sickness, Beasts, Plenty, Peoples, Weather, OldPowers, Quiet };

        /// <summary>What a time is about, beside its subjects: one people (a war), one god (the signs), or nothing in particular.</summary>
        public const string AboutPeople = "people", AboutGod = "god";

        // ================= The lean on an event =================
        //
        // Each draw (a category's events, as the storyteller weighs them) is aimed at the setting's share for the time's
        // events: one lean for the draw, found so they come to about that share (TargetShare), never less than MinLean nor
        // more than MaxLean, never past MaxThemedShare. Each event takes it by its reach: all of it for the stage's own,
        // OtherReach of it for the time's others, less for a neighbour's subject. So a narrow time (the weather, the old
        // powers) leans as far as the bounds let it, a wide one (the peoples, a third of all events) only a little.

        /// <summary>The time's other stages' events take this much of the draw's lean (1.6 times against the stage's 2.5).</summary>
        public const float OtherReach = 0.4f;

        /// <summary>The setting's strength on the systems on their own clock: off nothing, light half, usual all, strong half as much again.</summary>
        public static float Strength(TimesLean l)
        {
            switch (l)
            {
                case TimesLean.Off: return 0f;
                case TimesLean.Light: return 0.5f;
                case TimesLean.Strong: return 1.5f;
                default: return 1f;
            }
        }

        /// <summary>
        /// The share of a draw the time's events are aimed at, by the setting: about a third light (the player, 6 December
        /// 2026: "about a third of events from the times" by default), about half usual (the proposal, A3), most strong.
        /// </summary>
        public static float TargetShare(TimesLean l)
        {
            switch (l)
            {
                case TimesLean.Off: return 0f;
                case TimesLean.Light: return 1f / 3f;
                case TimesLean.Strong: return 0.65f;
                default: return 0.5f;
            }
        }

        /// <summary>The least a time leans its own events (a wide time's that already has its share still shows a little).</summary>
        public static float MinLean(TimesLean l)
        {
            switch (l)
            {
                case TimesLean.Off: return 1f;
                case TimesLean.Light: return 1.3f;
                case TimesLean.Strong: return 2f;
                default: return 1.6f;
            }
        }

        /// <summary>The most: no event comes more than this much more often (two to three times, the proposal; four when strong).</summary>
        public static float MaxLean(TimesLean l) => l == TimesLean.Off ? 1f : l == TimesLean.Strong ? 4f : 3f;

        /// <summary>The time's events never take more than this share of a draw (beyond what they had without any lean).</summary>
        public static float MaxThemedShare(TimesLean l)
        {
            switch (l)
            {
                case TimesLean.Off: return 0f;
                case TimesLean.Light: return 0.4f;
                case TimesLean.Strong: return 0.7f;
                default: return 0.55f;
            }
        }

        /// <summary>How much an event belongs to a time: the strongest weight among its subjects the time has, 0 for none.</summary>
        public static float SubjectWeight(IList<string> eventSubjects, IList<TimeSubjectWeight> timeSubjects)
        {
            if (eventSubjects == null || timeSubjects == null) return 0f;
            float w = 0f;
            foreach (var s in eventSubjects)
            {
                if (s == null) continue;
                foreach (var t in timeSubjects)
                    if (t != null && t.subject == s) w = Math.Max(w, Clamp01(t.weight));
            }
            return w;
        }

        /// <summary>
        /// An event is of the stage the time is in: its own stage, or any stage while the time is at its heart (an event that
        /// fits any stage is the thing itself).
        /// </summary>
        public static bool OfStage(string eventStage, int stage)
        {
            if (stage < 0 || stage >= Stages.Length) return false;
            if (eventStage == Stages[stage]) return true;
            return stage == 1 && (string.IsNullOrEmpty(eventStage) || eventStage == Any);
        }

        /// <summary>
        /// How much of a draw's lean an event takes: by how much it belongs, all of it in its own stage, OtherReach in another;
        /// 0 for none. Once the story has turned (<paramref name="turned"/>, in its heart), its after's events take more of it
        /// (TimesStoryMath.TurnedReach): the truce, the mourners, the salvage buyers come on as the story leans to its end.
        /// </summary>
        public static float Reach(float subjectWeight, string eventStage, int stage, bool turned = false)
        {
            if (Nan(subjectWeight) <= 0f || stage < 0) return 0f;
            float r = OfStage(eventStage, stage) ? 1f : turned && stage == 1 && eventStage == After ? TimesStoryMath.TurnedReach : OtherReach;
            return Clamp01(subjectWeight) * r;
        }

        /// <summary>The most a draw leans, by the setting; further for the player's favourite times (<paramref name="far"/>, TimesStoryMath.MaxLeanFar).</summary>
        public static float MaxLeanFor(TimesLean l, bool far) => far ? TimesStoryMath.MaxLeanFar(l) : MaxLean(l);

        /// <summary>
        /// One draw's lean: the time's events (<paramref name="themedBase"/> their weight, <paramref name="themedReach"/> their
        /// weight by their reach) brought to about the setting's share against the rest (<paramref name="other"/>), within
        /// MinLean and MaxLean, and then never past MaxThemedShare. 1 with the setting off or none of the time's events in it.
        /// </summary>
        public static float DrawLean(float themedBase, float themedReach, float other, TimesLean l) => DrawLean(themedBase, themedReach, other, l, false);

        /// <summary>One draw's lean, for a time that leans further when <paramref name="far"/> (the weather's year, the old powers, the beasts, sickness).</summary>
        public static float DrawLean(float themedBase, float themedReach, float other, TimesLean l, bool far)
        {
            themedBase = Math.Max(0f, Nan(themedBase));
            themedReach = Math.Max(0f, Nan(themedReach));
            other = Math.Max(0f, Nan(other));
            if (l == TimesLean.Off || themedBase <= 0f || themedReach <= 0f) return 1f;
            float t = TargetShare(l);
            float lean = other <= 0f ? MinLean(l) : 1f + (t / (1f - t) * other - themedBase) / themedReach;
            lean = Math.Max(MinLean(l), Math.Min(MaxLeanFor(l, far), Nan(lean, 1f)));
            float k = CapShare(themedBase, themedBase + (lean - 1f) * themedReach, other, MostShare(ThemedShare(themedBase, other), l));
            return 1f + (lean - 1f) * k;
        }

        /// <summary>A wide time that already has the setting's share without any lean may still gain this much of a draw (a light push).</summary>
        public const float MinGain = 0.05f;

        /// <summary>The most of a draw the time's events may take: the setting's share, or a little more than they had for a wide time.</summary>
        public static float MostShare(float baseShare, TimesLean l) => l == TimesLean.Off ? 0f : Math.Min(0.95f, Math.Max(MaxThemedShare(l), Clamp01(baseShare) + MinGain));

        /// <summary>An event's lean in a draw: its reach of the draw's lean (1 for one with nothing to do with the time).</summary>
        public static float EventLean(float drawLean, float reach) =>
            Math.Max(1f, Math.Min(TimesStoryMath.MaxEventLean, 1f + (Math.Max(1f, Nan(drawLean, 1f)) - 1f) * Clamp01(reach)));

        /// <summary>
        /// The share of the lean that stays in one draw so the time's events keep to <paramref name="max"/> of it: 1 for all of
        /// it, 0 when they already have that share without any lean. <paramref name="themedBase"/> is their weight unleaned,
        /// <paramref name="themedLeaned"/> leaned, <paramref name="other"/> everything else's.
        /// </summary>
        public static float CapShare(float themedBase, float themedLeaned, float other, float max)
        {
            themedBase = Math.Max(0f, Nan(themedBase));
            themedLeaned = Math.Max(0f, Nan(themedLeaned));
            other = Math.Max(0f, Nan(other));
            if (themedLeaned <= themedBase) return 1f;
            if (max <= 0f) return 0f;
            if (max >= 1f) return 1f;
            float allowed = max * other / (1f - max);
            if (themedLeaned <= allowed) return 1f;
            if (themedBase >= allowed) return 0f;
            return Clamp01((allowed - themedBase) / (themedLeaned - themedBase));
        }

        /// <summary>The share of one draw that belongs to the time: its events' weight against the whole.</summary>
        public static float ThemedShare(float themed, float other)
        {
            float all = Math.Max(0f, themed) + Math.Max(0f, other);
            return all <= 0f ? 0f : Math.Max(0f, themed) / all;
        }

        // ================= The systems on their own clock =================

        /// <summary>
        /// A time's factor on one of StoryWaysMath's levers now: its raise for this stage (or every stage) by the setting's
        /// strength, within the ways' bounds; never above 1 on something that hurts; 1 for one it does not raise.
        /// </summary>
        public static float SystemFactor(IList<TimeRaise> raises, string key, int stage, float strength)
        {
            if (raises == null || key == null || stage < 0 || Nan(strength) <= 0f || key == StoryWaysMath.RaidReasons) return 1f;
            string now = StageName(stage);
            float f = 1f;
            foreach (var r in raises)
                if (r != null && r.key == key && (string.IsNullOrEmpty(r.stage) || r.stage == now))
                    f = r.factor;
            float v = 1f + (Nan(f, 1f) - 1f) * strength;
            if (StoryWaysMath.IsHarm(key)) v = Math.Min(1f, v);
            return Math.Max(StoryWaysMath.Floor, Math.Min(StoryWaysMath.MaxLever, v));
        }

        /// <summary>The share of the raids sent without a people named that a time aims at the people with the most reason (who comes, never how many).</summary>
        public static float RaidShare(IList<TimeRaise> raises, int stage, float strength)
        {
            if (raises == null || stage < 0 || Nan(strength) <= 0f) return 0f;
            string now = StageName(stage);
            float share = 0f;
            foreach (var r in raises)
                if (r != null && r.key == StoryWaysMath.RaidReasons && (string.IsNullOrEmpty(r.stage) || r.stage == now))
                    share = Math.Max(share, Nan(r.factor));
            return Math.Max(0f, Math.Min(StoryWaysMath.MaxRaidReasons, share * Math.Min(1f, strength)));
        }

        /// <summary>The most a time may tilt a storyteller's choice toward threats (a war's heart, and only that).</summary>
        public const float MaxThreatTilt = 1.25f;

        /// <summary>A war's tilt of the storyteller's category choice toward threats in its heart, by the strength (never past MaxThreatTilt).</summary>
        public static float ThreatTilt(float tilt, int stage, float strength)
        {
            if (stage != 1 || Nan(strength) <= 0f) return 1f;
            float t = Math.Max(1f, Math.Min(MaxThreatTilt, Nan(tilt, 1f)));
            return 1f + (t - 1f) * Math.Min(1f, strength);
        }

        // ================= The stages' ends =================

        /// <summary>Ends a stage: its days (one input, not the clock).</summary>
        public const string EndDays = "days";
        /// <summary>Ends a stage: the time's own events of its heart (or any stage) came.</summary>
        public const string EndHeartCame = "heartCame";
        /// <summary>Ends a stage: the time's own events of its after came.</summary>
        public const string EndAfterCame = "afterCame";
        /// <summary>Ends a stage: none of the time's own events for its quiet days.</summary>
        public const string EndQuiet = "quiet";
        /// <summary>Ends a stage: the time's people is at peace with the colony (a truce, or no longer hostile).</summary>
        public const string EndTruce = "truce";
        /// <summary>Ends a stage: the time's people is beaten (defeated, or no town left).</summary>
        public const string EndBeaten = "beaten";
        /// <summary>Ends a stage: the world situation that called the time is over.</summary>
        public const string EndSituation = "situationEnded";
        /// <summary>Ends a stage: the god of the time no longer wants much to do with the colony, as the world reads it.</summary>
        public const string EndWillFaded = "willFaded";
        /// <summary>Ends a stage: the season it began in has turned.</summary>
        public const string EndSeasonTurned = "seasonTurned";
        /// <summary>Ends a stage: someone of the colony was sick in it, and nobody is now (well or dead).</summary>
        public const string EndSickWell = "sickWell";
        /// <summary>Ends a stage: the thing came, and nothing passing holds the land now (no cold snap, heat wave, storm or fallout).</summary>
        public const string EndConditionsOver = "conditionsOver";
        /// <summary>Ends a stage: the beasts came, and none rages on the colony's land now.</summary>
        public const string EndBeastsCalm = "beastsCalm";
        /// <summary>Ends a stage: the strange things came, and none walks the land and nothing strange holds it now.</summary>
        public const string EndStrangeCalm = "strangeCalm";
        /// <summary>Ends a stage: no hunger of the region runs now and the colony has food put by.</summary>
        public const string EndFed = "fed";

        public static readonly string[] Ends =
        {
            EndDays, EndHeartCame, EndAfterCame, EndQuiet, EndTruce, EndBeaten, EndSituation, EndWillFaded, EndSeasonTurned, EndSickWell, EndConditionsOver,
            EndBeastsCalm, EndStrangeCalm, EndFed
        };

        /// <summary>Ends read off the world by the game's side (TimesTracker); the rest are counted here.</summary>
        public static readonly string[] WorldEnds = { EndTruce, EndBeaten, EndSituation, EndWillFaded, EndSeasonTurned, EndSickWell, EndConditionsOver, EndBeastsCalm, EndStrangeCalm, EndFed };

        /// <summary>The ends that mean the thing has passed, so they hold only once it came.</summary>
        public static readonly string[] AfterItCame = { EndConditionsOver, EndBeastsCalm, EndStrangeCalm };

        public static bool IsEnd(string key) => Array.IndexOf(Ends, key) >= 0;

        /// <summary>A safety cap on a whole time: about a year (the player: "as long as its story takes", nothing hanging forever).</summary>
        public const float MaxTimeDays = 60f;

        /// <summary>The time's own events count toward its story from this much belonging (its own subjects, not a neighbour's).</summary>
        public const float StoryWeight = 0.5f;

        /// <summary>The days of a stage, rolled once as it begins (<paramref name="roll"/> 0 to 1).</summary>
        public static float StageDays(TimeStageSpec s, float roll)
        {
            if (s == null) return 0f;
            float a = Math.Max(0f, s.minDays), b = Math.Max(a, s.maxDays);
            return a + (b - a) * Clamp01(roll);
        }

        /// <summary>The next stage a time has after <paramref name="stage"/> (-1 to begin), or -1 when it has none: the time is over.</summary>
        public static int NextStage(int stage, IList<TimeStageSpec> specs)
        {
            if (specs == null) return -1;
            for (int i = Math.Max(-1, stage) + 1; i < Math.Min(3, specs.Count); i++)
                if (specs[i] != null && !specs[i].skip)
                    return i;
            return -1;
        }

        /// <summary>The ending of a stage that reached its safety cap.</summary>
        public const string EndCap = "cap";

        /// <summary>
        /// What ends the stage now, or null while it runs: never before its floor, always at its cap (<see cref="EndCap"/>),
        /// and between them as soon as one of its ends holds (the first in its list). <paramref name="cameHeart"/> and
        /// <paramref name="cameAfter"/> count the time's own events of those stages in it, <paramref name="quietDays"/> the
        /// days since the last of them (or since it began), <paramref name="worldTrue"/> the world's ends that hold now.
        /// </summary>
        public static string StageEnd(TimeStageSpec s, float daysIn, float rolledDays, int cameHeart, int cameAfter, float quietDays, ICollection<string> worldTrue)
        {
            if (s == null) return EndCap;
            daysIn = Nan(daysIn);
            if (daysIn >= Math.Max(s.floorDays, s.capDays)) return EndCap;
            if (daysIn < s.floorDays || s.endsWhen == null) return null;
            int need = Math.Max(1, s.came);
            foreach (var e in s.endsWhen)
            {
                switch (e)
                {
                    case EndDays:
                        if (daysIn >= rolledDays) return e;
                        break;
                    case EndHeartCame:
                        if (cameHeart >= need) return e;
                        break;
                    case EndAfterCame:
                        if (cameAfter >= need) return e;
                        break;
                    case EndQuiet:
                        if (Nan(quietDays) >= Math.Max(1f, s.quietDays)) return e;
                        break;
                    default:
                        if (worldTrue == null || !worldTrue.Contains(e)) break;
                        if (Array.IndexOf(AfterItCame, e) >= 0 && cameHeart <= 0) break;
                        return e;
                }
            }
            return null;
        }

        public static bool StageOver(TimeStageSpec s, float daysIn, float rolledDays, int cameHeart, int cameAfter, float quietDays, ICollection<string> worldTrue) =>
            StageEnd(s, daysIn, rolledDays, cameHeart, cameAfter, quietDays, worldTrue) != null;

        // ================= Choosing the next time =================

        /// <summary>After a time, a quiet time comes this often.</summary>
        public const float QuietChance = 0.25f;
        /// <summary>This often chance turns the choice: any time with a reason, whatever its weight.</summary>
        public const float TurnChance = 0.15f;
        /// <summary>The setting's lean: a time it favours weighs this much more, and has a small reason of its own.</summary>
        public const float PlayerLeanFactor = 3f, PlayerLeanReason = 0.5f;
        /// <summary>Days with no time between two (a breath), at least and at most.</summary>
        public const float GapMin = 1f, GapMax = 4f;
        /// <summary>The first time comes once the colony has found its feet.</summary>
        public const float FirstDay = 12f;

        public static readonly string[] Seasons = { "spring", "summer", "autumn", "winter" };

        /// <summary>x / (x + half): 0 for nothing, a half at <paramref name="half"/>, toward 1 beyond.</summary>
        public static float Norm(float x, float half)
        {
            x = Nan(x);
            if (x <= 0f || half <= 0f) return 0f;
            return x / (x + half);
        }

        /// <summary>A people's grievance as a reason: none below the floor the raids' reasons need.</summary>
        public static float GrievanceSignal(float grievance) => grievance < StoryWaysMath.GrievanceFloor ? 0f : Norm(grievance, 6f);

        /// <summary>A god's will (GodWillMath's scale, from its least to its most) as a reason: none in the lower part of it.</summary>
        public static float WillSignal(float will01) => Clamp01((Nan(will01) - 0.4f) / 0.6f);

        /// <summary>The time's own subjects in what came lately, as a reason.</summary>
        public static float SeenSignal(IDictionary<string, float> seen, IList<TimeSubjectWeight> subjects)
        {
            if (seen == null || subjects == null) return 0f;
            float s = 0f;
            foreach (var t in subjects)
                if (t?.subject != null && seen.TryGetValue(t.subject, out float n))
                    s += Clamp01(t.weight) * Math.Max(0f, n);
            return Norm(s, 3f);
        }

        /// <summary>How much reason the world gives a time now: each of what can choose it by its weight (0 for none).</summary>
        public static float Reason(TimeChooser c, TimesWorld w, IList<TimeSubjectWeight> subjects)
        {
            if (c == null || w == null) return 0f;
            float r = 0f;
            if (c.situationKinds != null && w.runningKinds != null)
                foreach (var k in c.situationKinds)
                    if (k != null && w.runningKinds.Contains(k))
                    {
                        r += c.situation;
                        break;
                    }
            r += c.grievance * GrievanceSignal(w.grievance);
            r += c.godWill * WillSignal(w.godWill);
            if (c.season > 0f && c.seasons != null && c.seasons.Contains(Seasons[StoryWaysMath.Mod(w.quarter, 4)])) r += c.season;
            if (w.hardSeason) r += c.hardSeason;
            r += c.fortunesLow * Clamp01(w.fortunesLow) + c.fortunesHigh * Clamp01(w.fortunesHigh) + c.fortunesSwing * Clamp01(w.fortunesSwing);
            r += c.deedsKind * Math.Max(0f, Nan(w.deeds)) + c.deedsCruel * Math.Max(0f, -Nan(w.deeds));
            r += c.seen * SeenSignal(w.seen, subjects);
            if (!string.IsNullOrEmpty(c.colonyLean) && w.leaning != null && w.leaning.TryGetValue(c.colonyLean, out float lean)) r += c.leaning * Clamp01(lean);
            if (Leaned(c, w.theme)) r += PlayerLeanReason;
            return Math.Max(0f, r);
        }

        /// <summary>The setting "Lean of this colony's times" favours this time.</summary>
        public static bool Leaned(TimeChooser c, TimesTheme theme) =>
            c?.playerLean != null && theme != TimesTheme.LetThemCome && c.playerLean.Contains(theme.ToString());

        /// <summary>How much more the time that just ended calls this one (A5): its follows' weight for it, by how it ended.</summary>
        public static float Follow(IList<TimeFollow> follows, string key, string ending) => Follow(follows, key, ending, null, null);

        /// <summary>
        /// How much more the time that just ended calls this one: its follows' weight for it, by what ended its heart
        /// (<paramref name="ending"/>), how its story ended (<paramref name="outcome"/>) and its cause (<paramref name="lastVariant"/>).
        /// </summary>
        public static float Follow(IList<TimeFollow> follows, string key, string ending, string outcome, string lastVariant)
        {
            if (follows == null || key == null) return 0f;
            float f = 0f;
            foreach (var x in follows)
                if (Fits(x, key, ending, outcome, lastVariant))
                    f = Math.Max(f, Math.Max(0f, x.weight));
            return f;
        }

        /// <summary>The cause the last time's follows give the next one (the strongest that names one), or null.</summary>
        public static string FollowVariant(IList<TimeFollow> follows, string key, string ending, string outcome, string lastVariant)
        {
            if (follows == null || key == null) return null;
            string v = null;
            float best = 0f;
            foreach (var x in follows)
                if (!string.IsNullOrEmpty(x?.variant) && Fits(x, key, ending, outcome, lastVariant) && x.weight > best)
                {
                    best = x.weight;
                    v = x.variant;
                }
            return v;
        }

        private static bool Fits(TimeFollow x, string key, string ending, string outcome, string lastVariant) =>
            x != null && x.time == key && (string.IsNullOrEmpty(x.ending) || x.ending == ending || x.ending == outcome)
            && (string.IsNullOrEmpty(x.fromVariant) || x.fromVariant == lastVariant);

        /// <summary>A time's weight in the choice: nothing without a reason or a lead from the last; else its own weight and its reasons, the last one's lead, the setting's lean.</summary>
        public static float Score(TimeChooser c, float reason, float follow, TimesTheme theme)
        {
            if (c == null || reason <= 0f && follow <= 0f) return 0f;
            float s = (Math.Max(0f, c.weight) + Math.Max(0f, reason)) * (1f + Math.Max(0f, follow));
            if (Leaned(c, theme)) s *= PlayerLeanFactor;
            return s;
        }

        /// <summary>
        /// The next time: now and then a quiet one (never two running); else by weight among those with a reason, chance now and
        /// then picking any of them whatever its weight; a quiet one when none has a reason. The rolls are 0 to 1.
        /// </summary>
        public static string Choose(IList<(string key, float score)> candidates, string last, float quietRoll, float turnRoll, float pickRoll) =>
            Choose(candidates, last, quietRoll, turnRoll, pickRoll, QuietChance);

        /// <summary>The next time, a quiet one coming at <paramref name="quietChance"/> (more after a long run of hard ones, TimesStoryMath.QuietChance).</summary>
        public static string Choose(IList<(string key, float score)> candidates, string last, float quietRoll, float turnRoll, float pickRoll, float quietChance)
        {
            bool lastQuiet = last == Quiet;
            if (!lastQuiet && quietRoll < quietChance) return Quiet;
            var may = new List<(string key, float score)>();
            if (candidates != null)
                foreach (var c in candidates)
                    if (c.key != null && c.key != last && c.key != Quiet && c.score > 0f && !float.IsNaN(c.score))
                        may.Add(c);
            if (may.Count == 0) return lastQuiet ? null : Quiet;
            if (turnRoll < TurnChance) return may[Math.Min(may.Count - 1, (int)(Clamp01(pickRoll) * may.Count))].key;
            float total = 0f;
            foreach (var c in may) total += c.score;
            float at = Clamp01(pickRoll) * total;
            foreach (var c in may)
            {
                at -= c.score;
                if (at < 0f) return c.key;
            }
            return may[may.Count - 1].key;
        }

        // ================= Rise and Fall =================

        /// <summary>The time Rise and Fall's trouble makes (the old powers only where they can come, else the sky).</summary>
        public static string ArcTime(StoryTrouble t, bool strange)
        {
            switch (t)
            {
                case StoryTrouble.War: return War;
                case StoryTrouble.Sickness: return Sickness;
                case StoryTrouble.Hunger: return HardYears;
                case StoryTrouble.Winter: return Weather;
                default: return strange ? OldPowers : Sky;
            }
        }

        /// <summary>The arc's phase as a time's stage: its omens early, its trouble the heart, its rebuilding after; -1 in the year of growth.</summary>
        public static int ArcStage(ArcPhase p)
        {
            switch (p)
            {
                case ArcPhase.Omen: return 0;
                case ArcPhase.Trouble: return 1;
                case ArcPhase.Rebuild: return 2;
                default: return -1;
            }
        }

        // ================= What the colony does =================

        /// <summary>How fast the colony's leaning follows what it does: a little each day, so a season's habits show.</summary>
        public const float LeanRate = 0.06f;

        public static float LeanStep(float old, float now) => Clamp01(Nan(old) + (Clamp01(now) - Nan(old)) * LeanRate);

        /// <summary>The gods now: their places at the homes, and the prayers and offerings lately.</summary>
        public static float GodsNow(int places, int prayers, int offerings) => Norm(Math.Max(0, places) + 0.5f * (Math.Max(0, prayers) + Math.Max(0, offerings)), 6f);

        /// <summary>Fights and grudges now: the wrongs the colony did the peoples and the wrongs it holds against them, as they are remembered.</summary>
        public static float WarNow(float wrongs, float grudges) => Norm(Math.Max(0f, Nan(wrongs)) + Math.Max(0f, Nan(grudges)), 30f);

        /// <summary>Trade now: the fair trades the peoples remember.</summary>
        public static float TradeNow(float traded) => Norm(traded, 10f);

        /// <summary>What came lately fades by this much a day.</summary>
        public const float SeenFade = 0.9f;

        public static void Fade(IDictionary<string, float> seen)
        {
            if (seen == null) return;
            var keys = new List<string>(seen.Keys);
            foreach (var k in keys)
            {
                float v = seen[k] * SeenFade;
                if (v < 0.05f) seen.Remove(k);
                else seen[k] = v;
            }
        }

        public static void Note(IDictionary<string, float> seen, IList<string> subjects)
        {
            if (seen == null || subjects == null) return;
            foreach (var s in subjects)
                if (!string.IsNullOrEmpty(s))
                    seen[s] = (seen.TryGetValue(s, out float n) ? n : 0f) + 1f;
        }

        // ================= Small helpers =================

        public static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));

        private static float Nan(float v, float fallback = 0f) => float.IsNaN(v) || float.IsInfinity(v) ? fallback : v;
    }
}
