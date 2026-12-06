using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The storytellers' pace (the player, 28 November 2026: "could you please just increase the general event density of
    /// the game (all storytellers) by a little bit?"). Every storyteller's parts, the game's, the mods' and Rimfolk's own
    /// ways, are read once at startup and their timing scaled by the settings eventDensity (everyday events: a quarter more
    /// often by default) and threatDensity (the threat cycles and threat draws: as the game has them by default), and put
    /// back when the settings change (<see cref="Apply"/>, from the settings window too):
    /// <list type="bullet">
    /// <item>a part that fires about every so many days (<c>mtbDays</c>: the game's misc events, single events, Rimfolk's
    /// named happenings, quests and omens) comes that much more often;</item>
    /// <item>a cycle's number of events (<c>numIncidentsRange</c>: the threat cycles, the threats generator's) and a yearly
    /// count (<c>baseIncidentsPerYear</c>: traders, visitors, allies) is that much more;</item>
    /// <item>a storyteller that draws everything from one pool (Randy) has its days between draws and its threat weights set
    /// so both kinds come as asked (<see cref="StoryPaceMath.MixedMtb"/>), and so has a way's named happenings
    /// (<see cref="StorytellerCompProperties_WayPicks"/>), whose strange threats (Old Powers') and troubles (Rise and Fall's)
    /// come by the threat density and the rest by the event density;</item>
    /// <item>a part whose count is made more keeps its fewest days between events while the larger count still fits its
    /// days by the game's own rule, else they come just close enough together that it does (<see cref="StoryPaceMath.Spacing"/>).</item>
    /// </list>
    /// A part is a threat by its category (ThreatBig, ThreatSmall) or its event's; anything else counts as everyday.
    /// Parts of other shapes (diseases and the events by the land, the ship parts, the intro) are left as they are.
    /// Which everyday events come, good or bad, is the settings "Good everyday events" and "Bad everyday events"
    /// (Story/EventSigns.cs); a way's named happenings take them here, their whole weight kept.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class StoryPace
    {
        public static float Events => StoryPaceMath.Clamp(ColonyCouncilMod.Settings?.eventDensity ?? StoryPaceMath.EventsDefault);
        public static float Threats => StoryPaceMath.Clamp(ColonyCouncilMod.Settings?.threatDensity ?? StoryPaceMath.ThreatsDefault);

        private sealed class Part
        {
            public object holder;
            public FieldInfo field;
            public float own;
            public bool threat, count, range;
            public FloatRange ownRange;
            /// <summary>For a count or a cycle: its holder's fewest days between events (minSpacingDays), or null, and its days on (a year for a count; 0 unknown).</summary>
            public FieldInfo spacing;
            public float ownSpacing, onDays;
        }

        private static readonly List<Part> parts = new List<Part>();
        /// <summary>The pool storytellers: their days between draws and each category's weight, with PokéWorld's own.</summary>
        private static readonly List<(StorytellerCompProperties_RandomMain props, float mtb, List<(IncidentCategoryEntry entry, float own, bool threat)> weights)> pools =
            new List<(StorytellerCompProperties_RandomMain, float, List<(IncidentCategoryEntry, float, bool)>)>();
        /// <summary>The ways' named happenings: their days between draws and each pick's weight, a threat by its event's category.</summary>
        private static readonly List<(StorytellerCompProperties_WayPicks props, float mtb, List<(WayPick pick, float own, bool threat)> picks)> wayPicks =
            new List<(StorytellerCompProperties_WayPicks, float, List<(WayPick, float, bool)>)>();

        private static bool read;

        static StoryPace()
        {
            LongEventHandler.ExecuteWhenFinished(Apply);
        }

        /// <summary>Every part's timing as the settings ask now. Never throws.</summary>
        public static void Apply()
        {
            try
            {
                if (!read)
                {
                    read = true;
                    Read();
                }
                float ev = Events, th = Threats;
                foreach (var p in parts)
                {
                    float f = p.threat ? th : ev;
                    if (p.range)
                    {
                        var r = new FloatRange(StoryPaceMath.Count(p.ownRange.min, f), StoryPaceMath.Count(p.ownRange.max, f));
                        p.field.SetValue(p.holder, r);
                    }
                    else p.field.SetValue(p.holder, p.count ? StoryPaceMath.Count(p.own, f) : StoryPaceMath.Mtb(p.own, f));
                    // A larger count that no longer fits the part's days by the game's own rule comes just close enough together that it does.
                    p.spacing?.SetValue(p.holder, StoryPaceMath.Spacing(p.ownSpacing, f, p.onDays, StoryPaceMath.Count(p.range ? p.ownRange.max : p.own, f)));
                }
                // A war's heart tilts a pool's choice a little toward its threats, and nothing else does (Story/Times/Times.cs).
                float tilt = Times.ThreatTilt;
                foreach (var (props, mtb, weights) in pools)
                {
                    float total = weights.Sum(w => w.own), threat = weights.Where(w => w.threat).Sum(w => w.own);
                    props.mtbDays = StoryPaceMath.MixedMtb(mtb, StoryPaceMath.ThreatShare(threat, total), ev, th);
                    foreach (var (entry, own, isThreat) in weights) entry.weight = StoryPaceMath.MixedWeight(own, isThreat, ev, th) * (isThreat ? tilt : 1f);
                }
                // A way's named happenings: its strange threats and troubles by the threat density, the rest by the event density.
                foreach (var (props, mtb, picks) in wayPicks)
                {
                    float total = picks.Sum(w => w.own), threat = picks.Where(w => w.threat).Sum(w => w.own);
                    props.mtbDays = StoryPaceMath.MixedMtb(mtb, StoryPaceMath.ThreatShare(threat, total), ev, th);
                    foreach (var (pick, own, isThreat) in picks) pick.weight = StoryPaceMath.MixedWeight(own, isThreat, ev, th);
                    // Its good and bad everyday happenings by their settings (Story/EventSigns.cs), their whole weight kept, so they
                    // come as often as before beside its threats and only their mix changes.
                    if (!EventSigns.Weighing) continue;
                    float n = 0f, g = 0f, b = 0f;
                    foreach (var (pick, _, isThreat) in picks)
                    {
                        if (isThreat) continue;
                        var sign = EventSigns.Sign(pick.incident);
                        if (sign == EventSign.Good) g += pick.weight;
                        else if (sign == EventSign.Bad) b += pick.weight;
                        else n += pick.weight;
                    }
                    float keep = EventPaceMath.Keep(n, g, b, EventSigns.Good, EventSigns.Bad);
                    foreach (var (pick, _, isThreat) in picks)
                        if (!isThreat) pick.weight *= EventSigns.Weight(pick.incident) * keep;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the storytellers' pace", e);
            }
        }

        // ---------------- What the settings give in a usual year ----------------

        /// <summary>The row the year's counts stand under: the last of the pace sliders (UI/PaceSettingsLook.cs draws them).</summary>
        public const string YearLineUnder = "badEvents";

        private static string yearWords;
        private static EventPaceMath.Year yearNow, yearGame;
        private static (float ev, float th, float good, float bad, float away, float g0, float b0, float before) yearKey;

        /// <summary>
        /// A usual year with the classic storyteller at the settings and as the game has it (everyday events, the good and bad
        /// among them, threats, the quests and those out on the world map), and the same in words for the tooltip; worked out
        /// again only when a setting moves. The good and bad as the game has them are read from the defs loaded
        /// (EventSigns.PoolShares), the quests out on the world map from the game's own quests in a game (else the player's
        /// measured share); with the deeper game hooks off, good, bad and the quests as the game has them. False when it can't
        /// be worked out.
        /// </summary>
        public static bool Year(out EventPaceMath.Year now, out EventPaceMath.Year game, out string words)
        {
            try
            {
                bool hooks = RimfolkPatches.On;
                float good = hooks ? EventSigns.Good : EventPaceMath.Default, bad = hooks ? EventSigns.Bad : EventPaceMath.Default;
                float away = hooks ? QuestPlaces.Share : QuestPlaceMath.MaxAwayShare;
                EventSigns.PoolShares(out float g0, out float b0);
                float before = QuestPlaces.AwayBeforeNow;
                var key = (Events, Threats, good, bad, away, g0, b0, before);
                if (yearWords == null || key != yearKey)
                {
                    yearKey = key;
                    yearNow = EventPaceMath.ClassicYear(Events, Threats, good, bad, g0, b0, before, away);
                    yearGame = EventPaceMath.GameYear(g0, b0, before);
                    yearWords = "CC_SetLine_PaceYear".Translate(
                        EventPaceMath.Shown(yearNow.everyday).Named("EVENTS"), EventPaceMath.Shown(yearNow.good).Named("GOOD"), EventPaceMath.Shown(yearNow.bad).Named("BAD"),
                        EventPaceMath.Shown(yearNow.threats).Named("THREATS"), EventPaceMath.Shown(yearNow.quests).Named("QUESTS"), EventPaceMath.Shown(yearNow.away).Named("AWAY"),
                        EventPaceMath.Shown(yearGame.everyday).Named("GAMEEVENTS"), EventPaceMath.Shown(yearGame.good).Named("GAMEGOOD"),
                        EventPaceMath.Shown(yearGame.bad).Named("GAMEBAD"), EventPaceMath.Shown(yearGame.threats).Named("GAMETHREATS"),
                        EventPaceMath.Shown(yearGame.quests).Named("GAMEQUESTS"), EventPaceMath.Shown(yearGame.away).Named("GAMEAWAY")).Resolve();
                }
                now = yearNow;
                game = yearGame;
                words = yearWords;
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the storytellers' pace: a usual year", e);
                now = game = default;
                words = null;
                return false;
            }
        }

        /// <summary>A short line for the log and the debug page: how many parts are scaled, and by what.</summary>
        public static string Describe() =>
            parts.Count + " storyteller parts, " + pools.Count + " pools and " + wayPicks.Count + " ways' named happenings scaled: events x" + Events.ToString("0.00")
            + ", threats x" + Threats.ToString("0.00");

        /// <summary>
        /// For the dev tools: every part of one storyteller, its own value and the value now (a threat's by the threat
        /// density, the rest by the event density), or that it is left as it is.
        /// </summary>
        public static string Report(StorytellerDef teller)
        {
            var sb = new System.Text.StringBuilder("[Rimfolk] the storyteller's pace: " + Describe() + ".\n");
            if (teller?.comps == null) return sb.Append("  No storyteller.").ToString();
            sb.AppendLine("  " + teller.label + " (" + teller.defName + "):");
            foreach (var props in teller.comps)
            {
                if (props == null) continue;
                string name = props.GetType().Name.Replace("StorytellerCompProperties_", "");
                bool any = false;
                object gen = (props as StorytellerCompProperties_ThreatsGenerator)?.parms;
                foreach (var p in parts)
                {
                    if (!ReferenceEquals(p.holder, props) && (gen == null || !ReferenceEquals(p.holder, gen))) continue;
                    any = true;
                    string what = p.range
                        ? "events in a cycle " + p.ownRange.min.ToString("0.##") + "~" + p.ownRange.max.ToString("0.##") + ", now " + (FloatRange)p.field.GetValue(p.holder)
                        : (p.count ? "a year " : "days between ") + p.own.ToString("0.##") + ", now " + ((float)p.field.GetValue(p.holder)).ToString("0.##");
                    if (p.spacing != null) what += "; days apart " + p.ownSpacing.ToString("0.##") + ", now " + ((float)p.spacing.GetValue(p.holder)).ToString("0.##");
                    sb.AppendLine("    " + name + (p.threat ? " (threats)" : "") + ": " + what);
                }
                foreach (var (main, mtb, weights) in pools)
                {
                    if (!ReferenceEquals(main, props)) continue;
                    any = true;
                    sb.AppendLine("    " + name + ": days between draws " + mtb.ToString("0.##") + ", now " + main.mtbDays.ToString("0.##") + "; "
                                  + string.Join(", ", weights.Select(w => w.entry.category?.defName + " " + w.own.ToString("0.##") + ", now " + w.entry.weight.ToString("0.##"))));
                }
                foreach (var (wp, mtb, picks) in wayPicks)
                {
                    if (!ReferenceEquals(wp, props)) continue;
                    any = true;
                    var threats = picks.Where(x => x.threat).Select(x => x.pick.incident?.defName).ToList();
                    sb.AppendLine("    " + name + ": days between " + mtb.ToString("0.##") + ", now " + wp.mtbDays.ToString("0.##") + "; threats among them: "
                                  + (threats.Count > 0 ? string.Join(", ", threats) : "none"));
                }
                if (!any) sb.AppendLine("    " + name + ": as it is");
            }
            return sb.ToString();
        }

        private static bool IsThreat(IncidentCategoryDef c) => c != null && (c == IncidentCategoryDefOf.ThreatBig || c == IncidentCategoryDefOf.ThreatSmall);

        /// <summary>A part's category: its own (a field or property named category, Category or IncidentCategory), else its event's.</summary>
        private static IncidentCategoryDef CategoryOf(object props)
        {
            var t = props.GetType();
            foreach (string name in new[] { "IncidentCategory", "Category" })
                if (AccessTools.Property(t, name)?.GetValue(props) is IncidentCategoryDef c) return c;
            if (AccessTools.Field(t, "category")?.GetValue(props) is IncidentCategoryDef cf) return cf;
            return (AccessTools.Field(t, "incident")?.GetValue(props) as IncidentDef)?.category;
        }

        private static void Read()
        {
            foreach (var teller in DefDatabase<StorytellerDef>.AllDefsListForReading)
            {
                if (teller?.comps == null) continue;
                foreach (var props in teller.comps)
                {
                    if (props == null) continue;
                    try
                    {
                        Take(props);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("the storytellers' pace: reading " + teller.defName + "'s " + props.GetType().Name, e);
                    }
                }
            }
            if (Prefs.DevMode) Log.Message("[Rimfolk] " + Describe() + ".");
        }

        private static void Take(StorytellerCompProperties props)
        {
            if (props is StorytellerCompProperties_RandomMain main)
            {
                if (main.categoryWeights == null || main.mtbDays <= 0f) return;
                pools.Add((main, main.mtbDays, main.categoryWeights.Where(w => w != null).Select(w => (w, w.weight, IsThreat(w.category))).ToList()));
                return;
            }
            // A way's named happenings: a pool of its own, each pick a threat or not by its event (Old Powers' strange threats).
            if (props is StorytellerCompProperties_WayPicks named)
            {
                if (named.picks == null || named.mtbDays <= 0f) return;
                wayPicks.Add((named, named.mtbDays, named.picks.Where(w => w != null).Select(w => (w, w.weight, IsThreat(w.incident?.category))).ToList()));
                return;
            }
            var t = props.GetType();
            bool threat = props is StorytellerCompProperties_ThreatsGenerator || IsThreat(CategoryOf(props));
            if (props is StorytellerCompProperties_ThreatsGenerator gen)
            {
                if (gen.parms != null) Range(gen.parms, AccessTools.Field(gen.parms.GetType(), "numIncidentsRange"), true);
                return;
            }
            var mtb = AccessTools.Field(t, "mtbDays");
            if (mtb != null && mtb.FieldType == typeof(float) && (float)mtb.GetValue(props) > 0f)
                parts.Add(new Part { holder = props, field = mtb, own = (float)mtb.GetValue(props), threat = threat });
            var perYear = AccessTools.Field(t, "baseIncidentsPerYear");
            if (perYear != null && perYear.FieldType == typeof(float) && (float)perYear.GetValue(props) > 0f)
                parts.Add(WithSpacing(new Part { holder = props, field = perYear, own = (float)perYear.GetValue(props), threat = threat, count = true }));
            Range(props, AccessTools.Field(t, "numIncidentsRange"), threat);
        }

        private static void Range(object holder, FieldInfo f, bool threat)
        {
            if (f == null || f.FieldType != typeof(FloatRange)) return;
            var r = (FloatRange)f.GetValue(holder);
            if (r.max <= 0f) return;
            parts.Add(WithSpacing(new Part { holder = holder, field = f, ownRange = r, threat = threat, range = true }));
        }

        /// <summary>
        /// A count's or a cycle's fewest days between its events (minSpacingDays) and the days they fall in (a cycle's onDays,
        /// a yearly count's year), read with it; none is left as it is.
        /// </summary>
        private static Part WithSpacing(Part p)
        {
            var t = p.holder.GetType();
            var f = AccessTools.Field(t, "minSpacingDays");
            if (f == null || f.FieldType != typeof(float)) return p;
            float own = (float)f.GetValue(p.holder);
            if (own <= 0f) return p;
            p.spacing = f;
            p.ownSpacing = own;
            var on = AccessTools.Field(t, "onDays");
            p.onDays = p.count ? StoryPaceMath.YearDays : on != null && on.FieldType == typeof(float) ? (float)on.GetValue(p.holder) : 0f;
            return p;
        }
    }
}
