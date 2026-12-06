using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// One event's subjects and where it falls in a stretch of the times (docs/the-times-proposals.md, A1): the event by
    /// its IncidentDef's name (Rimfolk's, the game's, a DLC's or a mod's; a name not loaded is simply never met).
    /// </summary>
    public class EventSubjectEntry
    {
        public string incident;
        public List<string> subjects = new List<string>();
        /// <summary>early (signs and rumours), heart (the thing itself), after (what follows it), or any.</summary>
        public string stage = "any";
    }

    /// <summary>A list of events and their subjects; several defs each carry part of the list (by source).</summary>
    public class EventSubjectsDef : Def
    {
        public List<EventSubjectEntry> events = new List<EventSubjectEntry>();
    }

    /// <summary>An event's subjects and stage, from every <see cref="EventSubjectsDef"/>, looked up once.</summary>
    public static class EventSubjects
    {
        public static readonly string[] All =
            { "gods", "faith", "war", "peoples", "trade", "sky", "weather", "land", "beasts", "hunger", "sickness", "past", "strange" };

        public static readonly string[] Stages = { "early", "heart", "after", "any" };

        private static Dictionary<string, EventSubjectEntry> byName;

        public static EventSubjectEntry Of(string incident)
        {
            if (incident == null) return null;
            if (byName == null)
            {
                byName = new Dictionary<string, EventSubjectEntry>();
                foreach (var d in DefDatabase<EventSubjectsDef>.AllDefsListForReading)
                    if (d?.events != null)
                        foreach (var e in d.events)
                            if (e?.incident != null && !byName.ContainsKey(e.incident)) byName[e.incident] = e;
            }
            return byName.TryGetValue(incident, out var found) ? found : null;
        }

        public static EventSubjectEntry Of(IncidentDef def) => def == null ? null : Of(def.defName);

        public static bool Has(IncidentDef def, string subject)
        {
            var e = Of(def);
            return e != null && subject != null && e.subjects.Contains(subject);
        }
    }
}
