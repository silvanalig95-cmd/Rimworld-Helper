using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>One of a variant's own events, at the stage its cause brings it (the madness's first mad animal early, the pack at the heart).</summary>
    public class TimeVariantEvent
    {
        public string incident;
        /// <summary>early, heart or after: where the cause puts it, whatever its subjects' stage says.</summary>
        public string stage = TimesMath.Heart;
        /// <summary>How much it belongs to the variant (1 its own).</summary>
        public float weight = 1f;
    }

    /// <summary>
    /// One form of a time, by its cause (the player, 7 December 2026: "some kind of overarching explanation and meaning to all
    /// of these different events or times"): why it comes (a sickness among the animals, a hard winter starving the
    /// predators, a great beast driving the others out), what that makes lean and in what order through the stages (its own
    /// events at their stages, its subjects in place of the time's), how long its story runs, what is seen on the map as it
    /// begins, its picture, and what the world and the colony's own save give it as a reason (its signals, read from the
    /// game: a raid the colony beat, a caravan that came, the season and the land). Its words are keyed by the time and the
    /// variant (CC_Times_V_key_variant_part, Languages/English/Keyed/Rimfolk_Times_Stories.xml).
    /// </summary>
    public class TimeVariant
    {
        public string key;
        /// <summary>Its own weight in the choice: every variant can come, its reasons make it likelier.</summary>
        public float weight = 1f;
        public List<string> seasons = new List<string>();
        public float season = 1.5f;
        /// <summary>A hard season at home (deep cold, great heat) as a reason.</summary>
        public float hardSeason;
        /// <summary>Kinds of world event running near the colony that call this cause.</summary>
        public List<string> situationKinds = new List<string>();
        public float situation = 2f;
        /// <summary>What in the save gives this cause (TimesStoryMath.Signals), each a reason.</summary>
        public List<string> signals = new List<string>();
        public float signal = 3f;
        /// <summary>
        /// What must hold for it to come at all, the reason its words claim ("Winter came early and hard" in or right before
        /// winter, or when the weather's own record shows the frosts): any one entry, each entry one or more reasons joined
        /// by "+" that must all hold (TimesStoryMath.ReasonHolds). "none" for a cause whose words claim no reason; one with
        /// no entry never comes.
        /// </summary>
        public List<string> needs = new List<string>();
        /// <summary>Its subjects in place of the time's (empty: the time's own): a cause narrows what leans.</summary>
        public List<TimeSubjectWeight> subjects = new List<TimeSubjectWeight>();
        /// <summary>Its own events, each at the stage its cause brings it.</summary>
        public List<TimeVariantEvent> events = new List<TimeVariantEvent>();
        /// <summary>Its story's length against the time's own (its stages' days, caps and quiet spells), rolled once.</summary>
        public float lengthMin = 1f, lengthMax = 1f;
        /// <summary>The turning point comes with this many of the time's heart events (0: none, a quiet time).</summary>
        public int turnAt = 2;
        /// <summary>What is seen on the map as it begins (TimesStoryMath.SignKinds), or none.</summary>
        public string sign;
        /// <summary>What its cause names (TimesStoryMath.CauseKinds): a people, a town, a beast; or none.</summary>
        public string cause;
        /// <summary>Its picture (TimesStoryMath.PictureKinds): "wx:WxCold", "race:Thrumbo", "thing:Silver", "glyph:Star", "people", "beast"; empty for the time's.</summary>
        public string picture;
        /// <summary>The levers it raises beside the time's (the same key and stage: its own wins).</summary>
        public List<TimeRaise> raises = new List<TimeRaise>();
        /// <summary>Only with one of these mods or DLCs (package ids); empty for any game.</summary>
        public List<string> mods = new List<string>();
    }

    /// <summary>What happened while a time ran, read off the save when its story turns and ends (TimesTracker.Tally).</summary>
    public struct TimeTally
    {
        /// <summary>The colony's people who died of the time since it began (TimesStoryMath.DeathFits; every death in an older save's time).</summary>
        public int deaths;
        /// <summary>Raids on the colony since it began.</summary>
        public int raids;
        /// <summary>The time's people's goodwill against when it began (0 with no people).</summary>
        public int goodwill;
        /// <summary>The colony's people sick now, animals raging on its land now, strange things on it now.</summary>
        public int sick, raging, strange;
        /// <summary>Every home has food put by and no hunger runs in the region.</summary>
        public bool fed;
        /// <summary>Prayers and offerings since it began; the colony's good turns to the peoples; fair trades.</summary>
        public int answers, kind, traded;
    }

    /// <summary>
    /// The times' storylines (docs/the-times-proposals.md, "Built: variants, storylines, sequences"), with no game types so
    /// Tools/Tests reads them: a variant (a cause) chosen from what the save holds; its events in their cause's order; its
    /// story's length; the beats inside the stages (the opening names the cause, the turning point in the heart, the ending
    /// that can go more than one way), each read from what really happened; what one time leaves to the next; the
    /// favourites' further lean; the tags and keys of the words.
    /// </summary>
    public static class TimesStoryMath
    {
        // ================= What the save gives a cause =================

        /// <summary>
        /// The signals a cause can read (TimesCauses reads each from the game): the land and the season, the weather's own
        /// record (days of frost, a long rain, weeks with none), what came lately (the game's own record of when each event
        /// last came), the beasts on the colony's land, the peoples, the region's world events, the times before, the towns.
        /// </summary>
        public static readonly string[] Signals =
        {
            "cold", "hot", "cool", "dryLand", "wetLand", "frosts", "longRain", "dryWeeks",
            "blight", "fire", "flood", "herdsMoving", "skyLights", "mechs", "ruins", "dreams", "landSigns",
            "madAnimal", "greatBeast", "herdSick",
            "theirDead", "raidedUs", "near", "newLeader", "warAbroad", "caravan", "noTrade",
            "hunger", "sickRoads", "wells", "refugees", "comet", "wreck",
            "afterWar", "afterHard", "badRun",
            "townsRising", "townsFalling", "envoys"
        };

        public static bool IsSignal(string s) => s != null && Array.IndexOf(Signals, s) >= 0;

        /// <summary>What is seen on the map as a time begins: a dead wild animal, wild brush trampled flat, ash and smoke at the edge of the land.</summary>
        public static readonly string[] SignKinds = { "carcass", "trampled", "smoke" };

        /// <summary>What a cause names: its people, a trading people that came lately, the town a sickness is in, a neighbour's town, the great beast, a town rising or falling.</summary>
        public static readonly string[] CauseKinds = { "people", "trader", "sickTown", "neighbourTown", "greatBeast", "risingTown", "fallingTown" };

        /// <summary>The kinds of picture a variant may name (with its name after the colon where it has one).</summary>
        public static readonly string[] PictureKinds = { "wx", "race", "thing", "glyph", "people", "beast", "medicine" };

        public static bool PictureValid(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return true;
            int c = spec.IndexOf(':');
            string kind = c < 0 ? spec : spec.Substring(0, c);
            if (Array.IndexOf(PictureKinds, kind) < 0) return false;
            bool named = kind == "wx" || kind == "race" || kind == "thing" || kind == "glyph";
            return named ? c > 0 && c < spec.Length - 1 : c < 0;
        }

        /// <summary>
        /// A town a cause may name as rising (thriving or better) or falling (poor or worse), as the region shows its fortune
        /// (the same bounds as the signals townsRising and townsFalling): never a struggling town called rising.
        /// </summary>
        public static bool FortuneFits(bool rising, Fortune f) => rising ? f >= Fortune.Thriving : f <= Fortune.Poor;

        // ================= The reason a cause's words claim =================

        /// <summary>A cause whose words claim no reason (a quiet time; the restless dead, whose reason nobody can say).</summary>
        public const string NoReason = "none";

        /// <summary>One of the cause's own kinds of world event runs near the colony (its situationKinds).</summary>
        public const string OwnSituation = "situation";

        /// <summary>A kind of world event by name runs near the colony: event:rising.</summary>
        public const string EventPrefix = "event:";

        /// <summary>A season holds while it lasts and for this many days before it begins ("Winter came early": the last week of autumn).</summary>
        public const int SeasonAheadDays = 7;

        /// <summary>A reason a cause's condition can name: none, its own world events, a world event by kind, a season, a signal.</summary>
        public static bool ReasonValid(string reason) =>
            reason == NoReason || reason == OwnSituation || reason != null && reason.StartsWith(EventPrefix) && reason.Length > EventPrefix.Length
            || Array.IndexOf(TimesMath.Seasons, reason) >= 0 || IsSignal(reason);

        /// <summary>One entry of a cause's condition: one or more reasons joined by "+", "none" only on its own.</summary>
        public static bool NeedValid(string need)
        {
            if (string.IsNullOrEmpty(need)) return false;
            var parts = need.Split('+');
            foreach (var p in parts)
                if (!ReasonValid(p) || p == NoReason && parts.Length > 1)
                    return false;
            return true;
        }

        /// <summary>
        /// The reason a cause's words claim holds now (the player's rule: what the words say happens is what the player sees):
        /// one of its condition's entries holds in full. <paramref name="signals"/> are what the save gives
        /// (TimesCauses.Signals), <paramref name="seasons"/> the season now and the one about to begin (SeasonAheadDays),
        /// <paramref name="runningKinds"/> the kinds of world event running near the colony. A cause with no condition never
        /// comes; "none" always may.
        /// </summary>
        public static bool ReasonHolds(TimeVariant v, ICollection<string> signals, ICollection<string> seasons, ICollection<string> runningKinds)
        {
            if (v?.needs == null) return false;
            foreach (var need in v.needs)
            {
                if (!NeedValid(need)) continue;
                bool all = true;
                foreach (var p in need.Split('+'))
                    if (!Holds(p, v, signals, seasons, runningKinds))
                    {
                        all = false;
                        break;
                    }
                if (all) return true;
            }
            return false;
        }

        private static bool Holds(string reason, TimeVariant v, ICollection<string> signals, ICollection<string> seasons, ICollection<string> runningKinds)
        {
            if (reason == NoReason) return true;
            if (reason == OwnSituation)
            {
                if (v.situationKinds == null || runningKinds == null) return false;
                foreach (var k in v.situationKinds)
                    if (k != null && runningKinds.Contains(k))
                        return true;
                return false;
            }
            if (reason.StartsWith(EventPrefix)) return runningKinds != null && runningKinds.Contains(reason.Substring(EventPrefix.Length));
            if (Array.IndexOf(TimesMath.Seasons, reason) >= 0) return seasons != null && seasons.Contains(reason);
            return signals != null && signals.Contains(reason);
        }

        // ================= Choosing the cause =================

        /// <summary>A variant the last time's follows named (a long winter's beasts are the winter's) weighs this much more.</summary>
        public const float FollowVariantFactor = 4f;

        /// <summary>At most this many of a variant's signals count (a cause with many reasons is likely, not certain).</summary>
        public const int MaxSignals = 2;

        /// <summary>
        /// A variant's weight now: its own, and each reason the world and the save give it (the season, a hard season, a world
        /// event of its kind, its signals), more when the last time's follows named it. Never 0: every cause can come.
        /// </summary>
        public static float VariantScore(TimeVariant v, int quarter, bool hardSeason, ICollection<string> runningKinds, ICollection<string> signals, string followVariant)
        {
            if (v == null) return 0f;
            float s = Math.Max(0.05f, v.weight);
            if (v.seasons != null && v.seasons.Count > 0 && v.seasons.Contains(TimesMath.Seasons[StoryWaysMath.Mod(quarter, 4)])) s += v.season;
            if (hardSeason) s += v.hardSeason;
            if (v.situationKinds != null && runningKinds != null)
                foreach (var k in v.situationKinds)
                    if (k != null && runningKinds.Contains(k))
                    {
                        s += v.situation;
                        break;
                    }
            if (v.signals != null && signals != null)
            {
                int n = 0;
                foreach (var g in v.signals)
                    if (g != null && signals.Contains(g) && n < MaxSignals)
                    {
                        s += v.signal;
                        n++;
                    }
            }
            if (followVariant != null && followVariant == v.key) s *= FollowVariantFactor;
            return s;
        }

        /// <summary>One of the variants by weight (<paramref name="roll"/> 0 to 1); null for none (the time is then its plain form).</summary>
        public static string ChooseVariant(IList<(string key, float score)> scored, float roll)
        {
            if (scored == null || scored.Count == 0) return null;
            float total = 0f;
            foreach (var c in scored)
                if (c.key != null && c.score > 0f && !float.IsNaN(c.score))
                    total += c.score;
            if (total <= 0f) return null;
            float at = TimesMath.Clamp01(roll) * total;
            string last = null;
            foreach (var c in scored)
            {
                if (c.key == null || !(c.score > 0f)) continue;
                last = c.key;
                at -= c.score;
                if (at < 0f) return c.key;
            }
            return last;
        }

        /// <summary>A variant's story length against its time's, rolled once (<paramref name="roll"/> 0 to 1); 1 for none.</summary>
        public static float Length(TimeVariant v, float roll)
        {
            if (v == null) return 1f;
            float a = Math.Max(0.4f, Math.Min(2f, v.lengthMin)), b = Math.Max(a, Math.Min(2f, v.lengthMax));
            return a + (b - a) * TimesMath.Clamp01(roll);
        }

        /// <summary>A stage as a cause's length makes it: its days, cap and quiet spell longer or shorter, its floor kept.</summary>
        public static TimeStageSpec Scaled(TimeStageSpec s, float length)
        {
            if (s == null || Math.Abs(length - 1f) < 0.001f || length <= 0f) return s;
            return new TimeStageSpec
            {
                skip = s.skip, minDays = s.minDays * length, maxDays = s.maxDays * length, floorDays = s.floorDays,
                capDays = Math.Max(s.floorDays, s.capDays * length), quietDays = s.quietDays * length, came = s.came, endsWhen = s.endsWhen
            };
        }

        // ================= Its events in their order =================

        /// <summary>How much an event belongs to a variant by name (0 for one it does not name).</summary>
        public static float EventWeight(TimeVariant v, string incident)
        {
            if (v?.events == null || incident == null) return 0f;
            float w = 0f;
            foreach (var e in v.events)
                if (e != null && e.incident == incident)
                    w = Math.Max(w, TimesMath.Clamp01(e.weight));
            return w;
        }

        /// <summary>Where a variant's cause puts an event it names (its own order), or null for one it does not name.</summary>
        public static string EventStage(TimeVariant v, string incident)
        {
            if (v?.events == null || incident == null) return null;
            foreach (var e in v.events)
                if (e != null && e.incident == incident)
                    return string.IsNullOrEmpty(e.stage) ? TimesMath.Heart : e.stage;
            return null;
        }

        // ================= The favourites lean further =================

        /// <summary>
        /// The most the player's favourite times (the weather's year, the old powers, the beasts, sickness) may lean their
        /// own events, so a narrow time reaches about the share a wide one does (the player, 7 December 2026: "Yes, the four
        /// favourites lean further"); still never past the setting's share of a draw (TimesMath.MaxThemedShare).
        /// </summary>
        public static float MaxLeanFar(TimesLean l)
        {
            switch (l)
            {
                case TimesLean.Off: return 1f;
                case TimesLean.Light: return 6f;
                case TimesLean.Strong: return 8f;
                default: return 7f;
            }
        }

        /// <summary>The most any one event is leaned, whatever the time.</summary>
        public const float MaxEventLean = 8f;

        // ================= The turning point =================

        public const string Held = "held", Hurt = "hurt";

        /// <summary>Once its story has turned, the time's after events take this much of the heart's lean (from TimesMath.OtherReach): the story leans toward its end.</summary>
        public const float TurnedReach = 0.7f;

        /// <summary>Without its heart's events, the story turns by the days: this share of its heart's cap.</summary>
        public const float TurnByDaysShare = 0.4f;

        /// <summary>
        /// The turning point is due: the time's heart events reached its count (the event that marks it), a day into the
        /// heart at least; or the heart has run long enough without them. Never for a variant with no turn (a quiet time).
        /// </summary>
        public static bool TurnDue(int cameHeart, int turnAt, float daysInHeart, TimeStageSpec heart, float length)
        {
            if (turnAt <= 0 || heart == null) return false;
            daysInHeart = Math.Max(0f, float.IsNaN(daysInHeart) ? 0f : daysInHeart);
            if (cameHeart >= turnAt && daysInHeart >= 1f) return true;
            float byDays = Math.Max(heart.floorDays + 1f, TurnByDaysShare * heart.capDays * (length > 0f ? length : 1f));
            return daysInHeart >= byDays;
        }

        /// <summary>
        /// How the turning point went, by what happened: the colony held (its raids beaten, the sickness kept from its people,
        /// the beasts kept off, its stores held, the signs answered, its trade taken up) or it was hurt.
        /// </summary>
        public static string TurnOutcome(string key, TimeTally t)
        {
            bool hurt;
            switch (key)
            {
                case TimesMath.Sickness: hurt = t.deaths > 0 || t.sick >= 2; break;
                case TimesMath.Beasts: hurt = t.deaths > 0 || t.raging > 0; break;
                case TimesMath.Weather: hurt = t.deaths > 0 || !t.fed; break;
                case TimesMath.OldPowers: hurt = t.deaths > 0 || t.strange > 0; break;
                // Its words speak of the stores only ("the colony is going short too"): a death alone does not make it so.
                case TimesMath.HardYears: hurt = !t.fed; break;
                case TimesMath.Signs: hurt = t.answers < 1; break;
                case TimesMath.Plenty: hurt = t.traded < 1 && t.kind < 1; break;
                case TimesMath.Peoples: hurt = t.goodwill < 0 && t.kind < 1; break;
                case TimesMath.Quiet: hurt = false; break;
                default: hurt = t.deaths > 0; break;
            }
            return hurt ? Hurt : Held;
        }

        // ================= What happened since it began =================

        /// <summary>What the save held as a time began was kept (a count of 0 or more); not for a time from a save older than its story (-1).</summary>
        public static bool Kept(int at) => at >= 0;

        /// <summary>How many since a time began, from the count then and now: none when nothing was kept (an older save's time), never below 0.</summary>
        public static int Since(int at, int now) => Kept(at) ? Math.Max(0, now - at) : 0;

        /// <summary>
        /// A count of how a running time began, as loaded (-1 when the save had none): 0.449.0 wrote nothing for a count of 0,
        /// so a time with its story (<paramref name="storied"/>: its cause, or its other count kept) had 0; a time from a save
        /// before the stories kept nothing (-1).
        /// </summary>
        public static int LoadedAt(int at, bool storied) => at >= 0 ? at : storied ? 0 : -1;

        /// <summary>
        /// An older save's time, which kept nothing of how it began, is read from the load on while its heart is still to come
        /// or under way (early, heart); loaded past its heart, it tells no turning point and no ending it cannot know.
        /// </summary>
        public static bool TallyFromLoad(int stage) => stage == 0 || stage == 1;

        // ================= The time's own dead =================

        /// <summary>
        /// How one of the colony's people died (TimesTracker.DeathOf): killed by a people's fighters or their turrets, by an
        /// animal, a machine, something strange, by what fell from the sky; or of a sickness, hunger, the cold, the heat, a
        /// fire; or otherwise.
        /// </summary>
        public const string DeathPeople = "people", DeathAnimal = "animal", DeathMech = "mech", DeathStrange = "strange", DeathFalling = "falling",
            DeathSickness = "sickness", DeathHunger = "hunger", DeathCold = "cold", DeathHeat = "heat", DeathFire = "fire", DeathOther = "other";

        public static readonly string[] DeathKinds =
            { DeathPeople, DeathAnimal, DeathMech, DeathStrange, DeathFalling, DeathSickness, DeathHunger, DeathCold, DeathHeat, DeathFire, DeathOther };

        /// <summary>The colony's dead a running time keeps (who, when, how): more than enough for its turn and its ending, which ask only whether any of its own died.</summary>
        public const int MaxDeaths = 16;

        /// <summary>
        /// A death was the time's own, as its words have it ("paid for it in lives", "the beasts cost lives", "it took its
        /// toll", "what fell took people from us"): a war's by its people (their fighters, turrets or animals; with no people
        /// named, by any people's), the beasts' by a wild animal, a sickness's of a sickness, the weather's of the cold, the
        /// heat, hunger or a fire nobody set, the hard years' of hunger or the cold, the old powers' by something strange or a
        /// machine, the sky's by what fell or the machines that came down with it. <paramref name="killer"/> and
        /// <paramref name="people"/> are factions' load ids (-1 for none). The other times count no dead.
        /// </summary>
        public static bool DeathFits(string key, string how, int killer, int people)
        {
            switch (key)
            {
                case TimesMath.War: return killer >= 0 && (people >= 0 ? killer == people : how == DeathPeople);
                case TimesMath.Beasts: return how == DeathAnimal && killer < 0;
                case TimesMath.Sickness: return how == DeathSickness;
                case TimesMath.Weather: return how == DeathCold || how == DeathHeat || how == DeathHunger || how == DeathFire && killer < 0;
                case TimesMath.HardYears: return how == DeathHunger || how == DeathCold;
                case TimesMath.OldPowers: return how == DeathStrange || how == DeathMech;
                case TimesMath.Sky: return how == DeathFalling || how == DeathMech;
                default: return false;
            }
        }

        /// <summary>Which of the dead to let go when the log is full (<paramref name="fits"/>: each one's DeathFits, oldest first): the oldest not the time's own, else the oldest.</summary>
        public static int DropAt(IList<bool> fits)
        {
            if (fits == null) return 0;
            for (int i = 0; i < fits.Count; i++)
                if (!fits[i])
                    return i;
            return 0;
        }

        // ================= The ending =================

        /// <summary>The ways each time's story can end (the first a good one, as far as the colony is concerned).</summary>
        public static string[] EndingsOf(string key)
        {
            switch (key)
            {
                case TimesMath.War: return new[] { "peace", "beaten", "stopped", "feud" };
                case TimesMath.Sickness: return new[] { "burnedout", "scar" };
                case TimesMath.Beasts: return new[] { "movedon", "costly", "onestays" };
                case TimesMath.Weather: return new[] { "passed", "damage" };
                case TimesMath.OldPowers: return new[] { "silent", "mark" };
                case TimesMath.HardYears: return new[] { "eased", "lingers" };
                case TimesMath.Signs: return new[] { "answered", "faded" };
                case TimesMath.Sky: return new[] { "salvage", "scarred" };
                case TimesMath.Plenty: return new[] { "prosper", "passedby" };
                case TimesMath.Peoples: return new[] { "settled", "unsettled" };
                case TimesMath.Quiet: return new[] { "rested" };
                default: return new string[0];
            }
        }

        /// <summary>
        /// How the story ended, read from what happened (the player's brief: "the turning point and the ending read what
        /// actually happened on the map and in the world ... and choose accordingly"): <paramref name="heartEnding"/> is what
        /// ended its heart (a truce, a beaten people, the sick well, the cap), <paramref name="turn"/> how its turning point
        /// went (null when it had none), <paramref name="t"/> what happened in all. Always one of <see cref="EndingsOf"/>.
        /// </summary>
        public static string Ending(string key, string heartEnding, string turn, TimeTally t)
        {
            bool cap = heartEnding == TimesMath.EndCap;
            switch (key)
            {
                case TimesMath.War:
                    // A truce is peace, a beaten people beaten; the raids stopping is only that, held or not.
                    if (heartEnding == TimesMath.EndBeaten) return "beaten";
                    if (heartEnding == TimesMath.EndTruce) return "peace";
                    return turn != Hurt && t.deaths == 0 && !cap ? "stopped" : "feud";
                case TimesMath.Sickness:
                    return t.deaths == 0 && t.sick < 2 ? "burnedout" : "scar";
                case TimesMath.Beasts:
                    // One still raging on the colony's land stays in the story; else it ended with or without the colony's dead.
                    if (t.raging > 0) return "onestays";
                    return t.deaths > 0 ? "costly" : "movedon";
                case TimesMath.Weather:
                    return t.fed && t.deaths == 0 ? "passed" : "damage";
                case TimesMath.OldPowers:
                    return t.strange == 0 && t.deaths == 0 ? "silent" : "mark";
                case TimesMath.HardYears:
                    return heartEnding == TimesMath.EndFed || t.fed ? "eased" : "lingers";
                case TimesMath.Signs:
                    return t.answers >= 2 || turn == Held && t.answers >= 1 ? "answered" : "faded";
                case TimesMath.Sky:
                    return t.deaths == 0 ? "salvage" : "scarred";
                case TimesMath.Plenty:
                    return t.traded >= 1 || t.kind >= 2 || turn == Held ? "prosper" : "passedby";
                case TimesMath.Peoples:
                    return t.goodwill >= 0 || t.kind >= 1 ? "settled" : "unsettled";
                case TimesMath.Quiet:
                    return "rested";
                default:
                    var all = EndingsOf(key);
                    return all.Length > 0 ? all[0] : null;
            }
        }

        /// <summary>An ending that left the colony better off or at peace (what a good year may follow); the rest are hard ones.</summary>
        public static bool GoodEnding(string ending) =>
            ending == "peace" || ending == "beaten" || ending == "stopped" || ending == "burnedout" || ending == "movedon" || ending == "passed" || ending == "silent" || ending == "eased"
            || ending == "answered" || ending == "salvage" || ending == "prosper" || ending == "settled" || ending == "rested";

        // ================= One time to the next =================

        /// <summary>The times that are hard on the colony: a run of them asks for a quiet time after.</summary>
        public static bool Hard(string key) =>
            key == TimesMath.War || key == TimesMath.Sickness || key == TimesMath.HardYears || key == TimesMath.Beasts || key == TimesMath.Weather || key == TimesMath.OldPowers
            || key == TimesMath.Sky;

        /// <summary>The hard times in a row after one ends: one more for a hard one, back to none after anything else.</summary>
        public static int BadRun(int run, string key) => Hard(key) ? Math.Max(0, run) + 1 : 0;

        /// <summary>
        /// The chance a quiet time comes next: the usual quarter, more after a long run of hard times (the player's brief: "a
        /// quiet time after a long run of bad ones"), never certain.
        /// </summary>
        public static float QuietChance(int badRun) => Math.Min(0.6f, TimesMath.QuietChance + 0.15f * Math.Max(0, badRun - 1));

        /// <summary>A run this long gives the quiet time its "mending" cause.</summary>
        public const int MendingRun = 2;

        // ================= Tags and words =================

        /// <summary>A variant's tag for the talk: time:beasts:madness.</summary>
        public static string VariantTag(string key, string variant) => string.IsNullOrEmpty(key) || string.IsNullOrEmpty(variant) ? null : TimesShowMath.TagPrefix + key + ":" + variant;

        /// <summary>The story has turned (in its heart, after the turning point): time:war:turned.</summary>
        public static string TurnedTag(string key) => string.IsNullOrEmpty(key) ? null : TimesShowMath.TagPrefix + key + ":turned";

        /// <summary>How it ended (its after): time:war:end:feud.</summary>
        public static string EndingTag(string key, string ending) => string.IsNullOrEmpty(key) || string.IsNullOrEmpty(ending) ? null : TimesShowMath.TagPrefix + key + ":end:" + ending;

        /// <summary>A variant's tag cannot be read as a stage's or the turn's.</summary>
        public static bool VariantKeyValid(string v) =>
            !string.IsNullOrEmpty(v) && TimesMath.StageIndex(v) < 0 && v != "turned" && v != "end" && v != TimesMath.Any && v.IndexOf(':') < 0 && v.IndexOf(',') < 0;

        /// <summary>The parts of a variant's words: its name, why it came, its pill, the opening and the height, the turning point, how each stage's events follow from it.</summary>
        public static readonly string[] VariantParts = { "Name", "Why", "Pill", "Tell_early", "Tell_heart", "Turn", "Came_early", "Came_heart", "Came_after" };

        /// <summary>A variant with a sign on the map also says its opening without it, for when no fit place was found (the words never claim what the map does not show).</summary>
        public const string UnseenPart = "Tell_unseen";

        /// <summary>A variant's word: CC_Times_V_beasts_madness_Why.</summary>
        public static string VariantKey(string key, string variant, string part) => "CC_Times_V_" + key + "_" + variant + "_" + part;

        /// <summary>How each stage's events follow from the cause: Came_early, Came_heart, Came_after.</summary>
        public static string CamePart(int stage) => "Came_" + (TimesMath.StageName(stage) ?? TimesMath.Heart);

        /// <summary>The turning point of a time with no cause (an older save's): CC_Times_Turn_war.</summary>
        public static string PlainTurnKey(string key) => "CC_Times_Turn_" + key;

        /// <summary>How the turning point went: CC_Times_TurnHow_war_held.</summary>
        public static string TurnHowKey(string key, string outcome) => "CC_Times_TurnHow_" + key + "_" + (outcome == Hurt ? Hurt : Held);

        /// <summary>An ending's words: CC_Times_End_war_feud_Pill, _Tell.</summary>
        public static string EndingKey(string key, string ending, string part) => "CC_Times_End_" + key + "_" + ending + "_" + part;

        /// <summary>A word in the form of an age (tribal, medieval, industrial, spacer), where one is written: the base key's otherwise.</summary>
        public static string AgeKey(string baseKey, string age) => string.IsNullOrEmpty(age) ? baseKey : baseKey + "_" + age;

        /// <summary>Every word a time's storylines need, for the checks: each variant's parts, its turns, its endings.</summary>
        public static IEnumerable<string> StoryKeysFor(string key, IEnumerable<string> variants)
        {
            if (key != TimesMath.Quiet)
            {
                yield return PlainTurnKey(key);
                yield return TurnHowKey(key, Held);
                yield return TurnHowKey(key, Hurt);
                foreach (var e in EndingsOf(key))
                {
                    yield return EndingKey(key, e, "Pill");
                    yield return EndingKey(key, e, "Tell");
                }
            }
            if (variants == null) yield break;
            foreach (var v in variants)
                foreach (var p in VariantParts)
                {
                    // A quiet time is all heart: no early, no turn, no after.
                    if (key == TimesMath.Quiet && (p == "Tell_early" || p == "Turn" || p == "Came_early" || p == "Came_after")) continue;
                    yield return VariantKey(key, v, p);
                }
        }

        // ================= The timeline's marks =================

        /// <summary>A time linked to the one before it on the track (it came of it): the record's followed key is the previous time's.</summary>
        public static bool Linked(string followed, string previousKey) => !string.IsNullOrEmpty(followed) && followed == previousKey;
    }
}
