using System;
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
        /// <summary>
        /// One of the player's favourite times (the weather's year, the old powers, the beasts, sickness): few events of their
        /// own, so they lean further (TimesStoryMath.MaxLeanFar), still within the setting's share of a draw.
        /// </summary>
        public bool leanFar;
        /// <summary>
        /// Its forms, each by its cause (TimeVariant): why it comes, which events lean and in what order, how long its story
        /// runs, what is seen on the map as it begins. One is chosen as it begins, from what the save holds; a time from an
        /// older save has none and is its plain form.
        /// </summary>
        public List<TimeVariant> variants = new List<TimeVariant>();

        [Unsaved] private TimeStageSpec[] stages;

        public IList<TimeStageSpec> StageSpecs => stages ??= new[] { early, heart, after };

        public TimeStageSpec Spec(int stage) => stage >= 0 && stage < 3 ? StageSpecs[stage] : null;

        /// <summary>One of its forms by its key, or null (its plain form).</summary>
        public TimeVariant Variant(string variantKey)
        {
            if (variantKey == null || variants == null) return null;
            foreach (var v in variants)
                if (v != null && v.key == variantKey)
                    return v;
            return null;
        }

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
            foreach (var f in follows ?? new List<TimeFollow>())
            {
                if (f == null) continue;
                var next = f.time == null ? null : ByKey(f.time);
                if (!f.variant.NullOrEmpty() && next != null && next.Variant(f.variant) == null)
                    yield return "a follow names a cause the next time does not have: " + f.time + " " + f.variant;
                if (!f.fromVariant.NullOrEmpty() && Variant(f.fromVariant) == null) yield return "a follow after a cause this time does not have: " + f.fromVariant;
                if (!f.ending.NullOrEmpty() && !TimesMath.IsEnd(f.ending) && Array.IndexOf(TimesStoryMath.EndingsOf(key), f.ending) < 0)
                    yield return "a follow after an ending this time does not have: " + f.ending;
            }
            var seenVariants = new HashSet<string>();
            foreach (var v in variants ?? new List<TimeVariant>())
            {
                if (v == null) continue;
                if (!TimesStoryMath.VariantKeyValid(v.key)) yield return "a cause needs a key that is not a stage's: " + v.key;
                else if (!seenVariants.Add(v.key)) yield return "two causes with one key: " + v.key;
                foreach (var g in v.signals ?? new List<string>())
                    if (!TimesStoryMath.IsSignal(g))
                        yield return "a cause reads an unknown signal: " + g;
                if (v.needs == null || v.needs.Count == 0) yield return "a cause needs its condition (needs), the reason its words claim, or none: " + v.key;
                foreach (var need in v.needs ?? new List<string>())
                {
                    if (!TimesStoryMath.NeedValid(need)) yield return "a cause's condition names an unknown reason: " + need;
                    else if (Array.IndexOf(need.Split('+'), TimesStoryMath.OwnSituation) >= 0 && (v.situationKinds == null || v.situationKinds.Count == 0))
                        yield return "a cause's condition names its own world events, and it has none: " + v.key;
                }
                foreach (var e in v.events ?? new List<TimeVariantEvent>())
                    if (e?.incident == null || TimesMath.StageIndex(e.stage) < 0)
                        yield return "a cause's event needs a name and a stage: " + e?.incident;
                foreach (var sw in v.subjects ?? new List<TimeSubjectWeight>())
                    if (sw?.subject == null || !EventSubjects.All.Contains(sw.subject))
                        yield return "a cause's subject that isn't one of EventSubjects.All: " + sw?.subject;
                foreach (var r in v.raises ?? new List<TimeRaise>())
                    if (r?.key == null || !StoryWaysMath.IsKey(r.key) || StoryWaysMath.IsHarm(r.key) && r.factor > 1f)
                        yield return "a cause's raise of no lever, or above 1 on a hurt: " + r?.key;
                if (v.lengthMin <= 0f || v.lengthMax < v.lengthMin) yield return "a cause's length runs backwards: " + v.key;
                if (!v.sign.NullOrEmpty() && Array.IndexOf(TimesStoryMath.SignKinds, v.sign) < 0) yield return "a cause's sign is unknown: " + v.sign;
                if (!v.cause.NullOrEmpty() && Array.IndexOf(TimesStoryMath.CauseKinds, v.cause) < 0) yield return "a cause names an unknown kind: " + v.cause;
                if (!TimesStoryMath.PictureValid(v.picture)) yield return "a cause's picture is unknown: " + v.picture;
            }
            if (godHands < 0f || godHands > 1f) yield return "godHands is 0 to 1";
            if (threatTilt < 1f || threatTilt > TimesMath.MaxThreatTilt) yield return "the threats' tilt is 1 to " + TimesMath.MaxThreatTilt;
        }
    }
}
