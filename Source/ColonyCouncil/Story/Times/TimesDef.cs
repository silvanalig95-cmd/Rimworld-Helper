using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// One of the times (docs/the-times-proposals.md, part B): a longer stretch with a direction, "a time of" something, made
    /// only of events that already exist, connected by their subjects (EventSubjects) and their stage. It names its subjects
    /// and how much each belongs; its three stages and what ends each (TimeStageSpec: by what has happened, the days one input
    /// among them); what can choose it (TimeChooser); which times may follow it (A5); the levers of the systems on their own
    /// clock it raises (StoryDirection.Factor); a war's small tilt of a storyteller's choice toward threats. Its lines are what
    /// people across the region say while it runs, one for each stage, in plain words ({PEOPLE} for the people it is about).
    /// </summary>
    public class TimesDef : Def
    {
        /// <summary>Its short key (TimesMath.Keys): what follows name it by.</summary>
        public string key;
        /// <summary>What it is about beside its subjects: TimesMath.AboutPeople, AboutGod, or nothing.</summary>
        public string about;
        [MustTranslate] public string lineEarly;
        [MustTranslate] public string lineHeart;
        [MustTranslate] public string lineAfter;
        public List<TimeSubjectWeight> subjects = new List<TimeSubjectWeight>();
        public TimeStageSpec early = new TimeStageSpec();
        public TimeStageSpec heart = new TimeStageSpec();
        public TimeStageSpec after = new TimeStageSpec();
        public TimeChooser chosenBy = new TimeChooser();
        public List<TimeFollow> follows = new List<TimeFollow>();
        public List<TimeRaise> raises = new List<TimeRaise>();
        /// <summary>
        /// For a time of signs: how much the game's events a god is known to touch belong to it (GodHandsMath.ByDef, read
        /// only), its own god's; another god's half of it. 0 for the other times.
        /// </summary>
        public float godHands;
        /// <summary>Its heart's tilt of a storyteller's category choice toward threats (a war's only; 1 for none).</summary>
        public float threatTilt = 1f;

        [Unsaved] private TimeStageSpec[] stages;

        public IList<TimeStageSpec> StageSpecs => stages ??= new[] { early, heart, after };

        public TimeStageSpec Spec(int stage) => stage >= 0 && stage < 3 ? StageSpecs[stage] : null;

        /// <summary>What people say in a stage, with the people it is about named.</summary>
        public string Line(int stage, string people)
        {
            string line = stage == 0 ? lineEarly : stage == 2 ? lineAfter : lineHeart;
            if (line.NullOrEmpty()) line = lineHeart;
            if (line == null) return null;
            if (line.Contains("{PEOPLE}")) line = line.Replace("{PEOPLE}", people ?? "CC_Times_SomePeople".Translate().Resolve());
            return line.CapitalizeFirst();
        }

        public static TimesDef ByKey(string key)
        {
            if (key == null) return null;
            foreach (var d in DefDatabase<TimesDef>.AllDefsListForReading)
                if (d.key == key)
                    return d;
            return null;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (key.NullOrEmpty() || !TimesMath.Keys.Contains(key)) yield return "a time needs one of the keys " + string.Join(", ", TimesMath.Keys);
            if (lineHeart.NullOrEmpty()) yield return "a time needs at least its heart's line";
            if (heart == null || heart.skip) yield return "a time always has a heart";
            foreach (var s in subjects ?? new List<TimeSubjectWeight>())
                if (s?.subject == null || !EventSubjects.All.Contains(s.subject))
                    yield return "a subject that isn't one of EventSubjects.All: " + s?.subject;
            foreach (var spec in StageSpecs)
            {
                if (spec == null) continue;
                if (spec.minDays > spec.maxDays) yield return "a stage's days run backwards";
                if (spec.floorDays > spec.capDays) yield return "a stage's floor is past its cap";
                foreach (var e in spec.endsWhen ?? new List<string>())
                    if (!TimesMath.IsEnd(e))
                        yield return "a stage ends by something unknown: " + e;
            }
            foreach (var r in raises ?? new List<TimeRaise>())
            {
                if (r?.key == null || !StoryWaysMath.IsKey(r.key)) yield return "a raise of no lever: " + r?.key;
                else if (StoryWaysMath.IsHarm(r.key) && r.factor > 1f) yield return "a time never raises something that hurts: " + r.key;
                if (r != null && !r.stage.NullOrEmpty() && TimesMath.StageIndex(r.stage) < 0) yield return "a raise in no stage: " + r.stage;
            }
            foreach (var f in follows ?? new List<TimeFollow>())
                if (f?.time == null || !TimesMath.Keys.Contains(f.time))
                    yield return "a time follows by no key: " + f?.time;
            if (godHands < 0f || godHands > 1f) yield return "godHands is 0 to 1";
            if (threatTilt < 1f || threatTilt > TimesMath.MaxThreatTilt) yield return "the threats' tilt is 1 to " + TimesMath.MaxThreatTilt;
        }
    }
}
