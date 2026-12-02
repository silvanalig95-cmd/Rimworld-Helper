using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The subject's memory (the second review of the council's questions and the events, docs/review-events-council-2.md):
    /// each question kept its own wait and each event its own, so two that tell much the same thing (two hunts in the cold
    /// months, the old tree by the house as a question and as an event) could come in the same week. Those that share a
    /// <see cref="DilemmaDef.cooldownGroup"/> or <see cref="HappeningExtension.cooldownGroup"/> share their wait: none comes
    /// while another of the group came within its own wait (a question's cooldownDays, an event's minRefireDays), read from
    /// what the colony already keeps (the council's last asking of each question, the map's last firing of each event).
    /// Nothing new is saved.
    /// </summary>
    public static class SubjectMemory
    {
        private static Dictionary<string, List<DilemmaDef>> questions;
        private static Dictionary<string, List<IncidentDef>> events;

        private static void Build()
        {
            if (questions != null) return;
            questions = new Dictionary<string, List<DilemmaDef>>();
            events = new Dictionary<string, List<IncidentDef>>();
            foreach (var d in DefDatabase<DilemmaDef>.AllDefsListForReading)
                if (!d.cooldownGroup.NullOrEmpty())
                    (questions.TryGetValue(d.cooldownGroup, out var l) ? l : questions[d.cooldownGroup] = new List<DilemmaDef>()).Add(d);
            foreach (var e in DefDatabase<IncidentDef>.AllDefsListForReading)
            {
                string g = e.GetModExtension<HappeningExtension>()?.cooldownGroup;
                if (!g.NullOrEmpty()) (events.TryGetValue(g, out var l) ? l : events[g] = new List<IncidentDef>()).Add(e);
            }
        }

        /// <summary>The last time another question or event of the group came to this colony (a tick), or -1.</summary>
        public static int Last(string group, DilemmaTracker tracker, Map map, DilemmaDef exceptQuestion, IncidentDef exceptEvent)
        {
            if (group.NullOrEmpty()) return -1;
            Build();
            int last = -1;
            if (tracker != null && questions.TryGetValue(group, out var qs))
                foreach (var q in qs)
                    if (q != exceptQuestion) last = SubjectMemoryMath.Later(last, tracker.LastAsked(q.defName));
            var fired = map?.StoryState?.lastFireTicks;
            if (fired != null && events.TryGetValue(group, out var es))
                foreach (var e in es)
                    if (e != exceptEvent && fired.TryGetValue(e, out int t)) last = SubjectMemoryMath.Later(last, t);
            return last;
        }

        /// <summary>A question of a group waits while another of it came to its colony within the question's own wait.</summary>
        public static bool QuestionWaits(DilemmaTracker tracker, DilemmaDef d, Map map)
        {
            if (d == null || d.cooldownGroup.NullOrEmpty() || Find.TickManager == null) return false;
            int last = Last(d.cooldownGroup, tracker, map, d, null);
            return SubjectMemoryMath.Waits(Find.TickManager.TicksGame, last, d.cooldownDays, GenDate.TicksPerDay);
        }

        /// <summary>An event of a group waits while another of it came to this home within the event's own wait (its refire days).</summary>
        public static bool EventWaits(IncidentDef def, HappeningExtension ext, Map map)
        {
            if (def == null || ext == null || ext.cooldownGroup.NullOrEmpty() || map == null || Find.TickManager == null) return false;
            int last = Last(ext.cooldownGroup, DilemmaTracker.For(map), map, null, def);
            return SubjectMemoryMath.Waits(Find.TickManager.TicksGame, last, def.minRefireDays, GenDate.TicksPerDay);
        }

        /// <summary>The questions and events of a group, by name (for the dev log and the tests' reading).</summary>
        public static IEnumerable<string> Members(string group)
        {
            Build();
            var q = questions.TryGetValue(group ?? "", out var qs) ? qs.Select(d => d.defName) : Enumerable.Empty<string>();
            var e = events.TryGetValue(group ?? "", out var es) ? es.Select(d => d.defName) : Enumerable.Empty<string>();
            return q.Concat(e);
        }
    }
}
