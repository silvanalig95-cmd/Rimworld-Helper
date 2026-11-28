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
    /// so both kinds come as asked (<see cref="StoryPaceMath.MixedMtb"/>).</item>
    /// </list>
    /// A part is a threat by its category (ThreatBig, ThreatSmall) or its event's; anything else counts as everyday.
    /// Parts of other shapes (diseases by the land, the ship parts, the intro) are left as they are.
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
        }

        private static readonly List<Part> parts = new List<Part>();
        /// <summary>The pool storytellers: their days between draws and each category's weight, with PokéWorld's own.</summary>
        private static readonly List<(StorytellerCompProperties_RandomMain props, float mtb, List<(IncidentCategoryEntry entry, float own, bool threat)> weights)> pools =
            new List<(StorytellerCompProperties_RandomMain, float, List<(IncidentCategoryEntry, float, bool)>)>();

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
                }
                foreach (var (props, mtb, weights) in pools)
                {
                    float total = weights.Sum(w => w.own), threat = weights.Where(w => w.threat).Sum(w => w.own);
                    props.mtbDays = StoryPaceMath.MixedMtb(mtb, total > 0f ? threat / total : 0f, ev, th);
                    foreach (var (entry, own, isThreat) in weights) entry.weight = StoryPaceMath.MixedWeight(own, isThreat, ev, th);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the storytellers' pace", e);
            }
        }

        /// <summary>A short line for the log and the debug page: how many parts are scaled, and by what.</summary>
        public static string Describe() =>
            parts.Count + " storyteller parts and " + pools.Count + " pools scaled: events x" + Events.ToString("0.00") + ", threats x" + Threats.ToString("0.00");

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
                parts.Add(new Part { holder = props, field = perYear, own = (float)perYear.GetValue(props), threat = threat, count = true });
            Range(props, AccessTools.Field(t, "numIncidentsRange"), threat);
        }

        private static void Range(object holder, FieldInfo f, bool threat)
        {
            if (f == null || f.FieldType != typeof(FloatRange)) return;
            var r = (FloatRange)f.GetValue(holder);
            if (r.max <= 0f) return;
            parts.Add(new Part { holder = holder, field = f, ownRange = r, threat = threat, range = true });
        }
    }
}
