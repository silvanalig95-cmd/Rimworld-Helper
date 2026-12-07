using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The times in force (docs/the-times-proposals.md, A3): what the current time does to what comes. Read where the game
    /// and Rimfolk already draw, never on a tick of its own:
    /// <list type="bullet">
    /// <item>an event's chance (<see cref="EventLean"/>): the game's, every DLC's and mod's events through
    /// IncidentWorker.BaseChanceThisGame (Patch_Times_EventLean), Rimfolk's own there too when the storyteller draws them
    /// (their own chance builds on that one) and in HappeningTracker's own draw when Rimfolk's timer brings them, so each is
    /// leaned once whichever brings it; within one draw the time's events never take more than the setting's share of it;</item>
    /// <item>the systems on their own clock (camps, missions, letters, feasts...): StoryDirection.Factor, by the time's raises
    /// (<see cref="SystemFactor"/>), and the raids' people in a war's heart (<see cref="RaidShare"/>);</item>
    /// <item>a pool storyteller's choice between threats and the rest, tilted a little in a war's heart and only then
    /// (<see cref="ThreatTilt"/>, StoryPace).</item>
    /// </list>
    /// Under Rise and Fall the arc's trouble chooses the time (TimesTracker) and its own levers already shape the systems, so
    /// only the events' lean applies then. Nothing leans with the setting off, and nothing at all with no subjects loaded.
    /// </summary>
    public static class Times
    {
        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public static TimesLean Level => S?.timesLean ?? TimesLean.Light;

        public static TimesTheme Theme => S?.timesTheme ?? TimesTheme.LetThemCome;

        public static bool On => Level != TimesLean.Off;

        public static float Strength => TimesMath.Strength(Level);

        /// <summary>Rise and Fall leans the game: its arc's trouble is the time, its own levers the systems'.</summary>
        public static bool UnderArc => Current.Game != null && StoryDirection.Way == StoryWay.RiseAndFall;

        /// <summary>The cause of the time running (its variant), or null for its plain form (an older save's time).</summary>
        public static TimeVariant Variant
        {
            get
            {
                var t = TimesTracker.Instance;
                return t?.variant == null ? null : t.Def?.Variant(t.variant);
            }
        }

        /// <summary>The time's story has turned (its turning point came) and it is still at its heart.</summary>
        public static bool StoryTurned
        {
            get
            {
                var t = TimesTracker.Instance;
                return t != null && t.stage == 1 && t.turnTick >= 0;
            }
        }

        /// <summary>The time running and its stage, or null and -1.</summary>
        public static TimesDef Now(out int stage)
        {
            stage = -1;
            if (!On) return null;
            var t = TimesTracker.Instance;
            var d = t?.Def;
            if (d == null || t.stage < 0) return null;
            stage = t.stage;
            return d;
        }

        // ================= An event's chance =================

        private static readonly Dictionary<IncidentDef, float> leans = new Dictionary<IncidentDef, float>();
        private static readonly Dictionary<IncidentCategoryDef, float> draws = new Dictionary<IncidentCategoryDef, float>();
        private static (Game game, int version, TimesLean level, bool arc) leansFor;

        /// <summary>
        /// An event's lean now: 1 with no time, for an event with nothing to do with it, or with no subjects loaded; else its
        /// reach (its subjects and stage) of its draw's lean (TimesMath.DrawLean: its category's events brought to about the
        /// setting's share). Worked out once for each event while the time and its stage stand.
        /// </summary>
        public static float EventLean(IncidentDef def)
        {
            if (def == null) return 1f;
            var d = Now(out int stage);
            if (d == null) return 1f;
            var key = (Current.Game, TimesTracker.Version, Level, UnderArc);
            if (key != leansFor)
            {
                leansFor = key;
                leans.Clear();
                draws.Clear();
            }
            if (leans.TryGetValue(def, out float v)) return v;
            var cause = Variant;
            bool turned = StoryTurned;
            float reach = Reach(def, d, stage, cause, turned);
            v = reach <= 0f ? 1f : TimesMath.EventLean(Draw(def.category, d, stage, cause, turned), reach);
            leans[def] = v;
            return v;
        }

        /// <summary>
        /// How much of its draw's lean an event takes (0 for one with nothing to do with the time, or only of the space above):
        /// by the time's cause, which names its own events and their order, and once the story has turned, its after more.
        /// </summary>
        private static float Reach(IncidentDef def, TimesDef d, int stage, TimeVariant cause, bool turned)
        {
            if (SpaceOnly(def)) return 0f;
            float w = Belongs(def, d, TimesTracker.Instance?.god, cause);
            return w <= 0f ? 0f : TimesMath.Reach(w, StageOf(def, cause), stage, turned);
        }

        /// <summary>
        /// How much an event belongs to a time: the strongest weight among its subjects the time has; for a time of signs also
        /// the game's events a god is known to touch (GodHandsMath.ByDef, read only), the time's own god's at the time's
        /// godHands, another god's at half of it.
        /// </summary>
        public static float Belongs(IncidentDef def, TimesDef d, string god, TimeVariant cause = null)
        {
            if (def == null || d == null) return 0f;
            var e = EventSubjects.Of(def);
            // A cause narrows the time's subjects (its own in their place) and names its own events at full weight.
            var subjects = cause?.subjects != null && cause.subjects.Count > 0 ? cause.subjects : d.subjects;
            float w = e?.subjects == null ? 0f : TimesMath.SubjectWeight(e.subjects, subjects);
            if (cause != null) w = Math.Max(w, TimesStoryMath.EventWeight(cause, def.defName));
            if (d.godHands > 0f && GodHandsMath.ByDef.TryGetValue(def.defName, out var h) && h.Valid)
            {
                bool own = god != null && (Gods.ByKey(h.god)?.Key == god || h.with != null && Gods.ByKey(h.with)?.Key == god);
                w = Math.Max(w, own ? d.godHands : d.godHands * 0.5f);
            }
            return w;
        }

        /// <summary>
        /// Where an event falls in a time: where the time's cause puts it (its own order: the first mad animal early, the pack
        /// at the heart), else its subjects' stage, else for a god's hand a sign early and a gift or a wrath at the heart.
        /// </summary>
        public static string StageOf(IncidentDef def, TimeVariant cause = null)
        {
            string own = def == null ? null : TimesStoryMath.EventStage(cause, def.defName);
            if (own != null) return own;
            var e = EventSubjects.Of(def);
            if (e != null) return e.stage;
            return GodHandsMath.ByDef.TryGetValue(def.defName, out var h) && h.Valid && h.kind == HandKind.Sign ? TimesMath.Early : TimesMath.Heart;
        }

        /// <summary>An event only of the space above (Odyssey's and the gravship mods'): never part of a time on the ground.</summary>
        public static bool SpaceOnly(IncidentDef def)
        {
            var tags = def?.targetTags;
            if (tags == null || tags.Count == 0) return false;
            foreach (var t in tags)
                if (t?.defName == null || t.defName.IndexOf("Space", StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            return true;
        }

        /// <summary>An event's own chance as the game sets it (Royalty's own where it has one).</summary>
        private static float BaseOf(IncidentDef d) => d.baseChanceWithRoyalty >= 0f && ModsConfig.RoyaltyActive ? d.baseChanceWithRoyalty : d.baseChance;

        /// <summary>
        /// One draw's lean (a category's events, as the storyteller weighs them): the time's events in it brought to about the
        /// setting's share, within its bounds (TimesMath.DrawLean), from the events' own chances; worked out once a time and
        /// stage. An event that only comes through a chain (no chance of its own) counts for nothing here.
        /// </summary>
        private static float Draw(IncidentCategoryDef cat, TimesDef d, int stage, TimeVariant cause, bool turned)
        {
            if (cat == null) return 1f;
            if (draws.TryGetValue(cat, out float lean)) return lean;
            lean = 1f;
            try
            {
                float themedBase = 0f, themedReach = 0f, other = 0f;
                foreach (var x in DefDatabase<IncidentDef>.AllDefsListForReading)
                {
                    if (x?.category != cat) continue;
                    float w = BaseOf(x);
                    if (w <= 0f || x.GetModExtension<HappeningExtension>()?.retired == true) continue;
                    float r = Reach(x, d, stage, cause, turned);
                    if (r > 0f)
                    {
                        themedBase += w;
                        themedReach += w * r;
                    }
                    else other += w;
                }
                lean = TimesMath.DrawLean(themedBase, themedReach, other, Level, d.leanFar);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: the share of a draw", e);
            }
            draws[cat] = lean;
            return lean;
        }

        // ================= The systems on their own clock =================

        /// <summary>The current time's factor on one of StoryWaysMath's levers (1 for none, under Rise and Fall, or off).</summary>
        public static float SystemFactor(string key)
        {
            if (!On || UnderArc) return 1f;
            var d = Now(out int stage);
            return d == null ? 1f : TimesMath.SystemFactor(Raises(d), key, stage, Strength);
        }

        private static readonly List<TimeRaise> raisesNow = new List<TimeRaise>();
        private static (TimesDef def, string cause) raisesFor;

        /// <summary>The time's levers with its cause's after them (the same lever and stage: the cause's wins).</summary>
        private static IList<TimeRaise> Raises(TimesDef d)
        {
            var cause = Variant;
            if (cause?.raises == null || cause.raises.Count == 0) return d.raises;
            if (raisesFor.def != d || raisesFor.cause != cause.key)
            {
                raisesNow.Clear();
                if (d.raises != null) raisesNow.AddRange(d.raises);
                raisesNow.AddRange(cause.raises);
                raisesFor = (d, cause.key);
            }
            return raisesNow;
        }

        /// <summary>The share of the raids sent without a people named that the current time aims at the people with the most reason.</summary>
        public static float RaidShare
        {
            get
            {
                if (!On || UnderArc) return 0f;
                var d = Now(out int stage);
                return d == null ? 0f : TimesMath.RaidShare(Raises(d), stage, Strength);
            }
        }

        /// <summary>
        /// The people of a war in its heart, for a raid sent without a people named that the war aims (StoryReasons' patch):
        /// only when it could have come anyway (it can raid this home, the raid's points can make its group, the raid's worker
        /// takes it); null otherwise, and the people with the most reason come as before.
        /// </summary>
        public static Faction WarPeople(Map home, IncidentParms parms, IncidentWorker_RaidEnemy worker)
        {
            if (RaidShare <= 0f || home == null || parms == null) return null;
            var f = TimesTracker.Instance?.people;
            if (f == null || f.defeated || !Raids.CanRaid(f, home)) return null;
            if (parms.points < f.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat, null)) return null;
            return worker == null || worker.FactionCanBeGroupSource(f, parms, false) ? f : null;
        }

        /// <summary>A pool storyteller's threat categories' weight now: a war's heart tilts it a little, and nothing else does.</summary>
        public static float ThreatTilt
        {
            get
            {
                try
                {
                    if (Current.Game == null || !On || UnderArc) return 1f;
                    var d = Now(out int stage);
                    return d == null ? 1f : TimesMath.ThreatTilt(d.threatTilt, stage, Strength);
                }
                catch
                {
                    return 1f;
                }
            }
        }

        // ================= Words =================

        /// <summary>What people across the region say these days (the World events strip), with the people it is about; null with no time.</summary>
        public static string Line(out Faction people)
        {
            people = null;
            var d = Now(out int stage);
            if (d == null) return null;
            people = TimesTracker.Instance?.people;
            return d.Line(stage, people?.Name);
        }

        /// <summary>For the dev tools: the time, its stage, what chose it, the colony's leaning, the history, and what it leans now.</summary>
        public static string Describe()
        {
            var t = TimesTracker.Instance;
            var sb = new System.Text.StringBuilder("[Rimfolk] the times: " + Level + ", the colony's lean " + Theme + (UnderArc ? ", under Rise and Fall's arc" : "") + ".\n");
            if (t == null) return sb.Append("  No game.").ToString();
            sb.Append(t.Describe());
            var d = Now(out int stage);
            if (d != null)
            {
                sb.AppendLine("  Levers now: " + string.Join(", ", Array.ConvertAll(StoryWaysMath.Keys, k => k + " " + SystemFactor(k).ToString("0.00")))
                              + "; raids aimed " + RaidShare.ToString("0.00") + "; threats tilted " + ThreatTilt.ToString("0.00") + ".");
                int themed = 0, all = 0;
                foreach (var x in DefDatabase<IncidentDef>.AllDefsListForReading)
                {
                    if (BaseOf(x) <= 0f) continue;
                    all++;
                    if (EventLean(x) > 1f) themed++;
                }
                sb.AppendLine("  Events leaned now: " + themed + " of " + all + " that can come by chance" + (EventSubjects.Of("RaidEnemy") == null && themed == 0 ? " (no subjects loaded)" : "") + ".");
            }
            return sb.ToString();
        }
    }
}
