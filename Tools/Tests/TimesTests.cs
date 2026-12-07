using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The times, part 2: the engine (docs/the-times-proposals.md, A2 to A6; Source/ColonyCouncil/Story/Times/) and the eleven
/// times as data (Defs/TimesDefs/). An event's lean by its subjects and stage, within its bounds and the setting's share of
/// a draw (measured on a pool like the game's); the systems' levers, never above 1 on a hurt; a war's tilt only at its
/// heart; a stage that ends by what has happened, with a floor and a cap; the choice of the next time from the world, the
/// last time and the colony's leaning, a quiet one now and then and chance turning it; Rise and Fall's trouble as the
/// time; the eleven defs; the seams where the game and Rimfolk draw, each event leaned once; the settings, the words.
/// </summary>
public static class TimesTests
{
    /// <summary>The share of a typical draw that has nothing to do with the time, at each strength (worked out by <see cref="Run"/>, for its line).</summary>
    public static string Measured = "";

    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string source = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the times: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(source, rel));

        // ================= An event's lean =================

        var main = new List<TimeSubjectWeight> { new TimeSubjectWeight { subject = "weather", weight = 1f }, new TimeSubjectWeight { subject = "land", weight = 0.4f } };
        C(TimesMath.SubjectWeight(new[] { "weather" }, main) == 1f && Math.Abs(TimesMath.SubjectWeight(new[] { "land", "beasts" }, main) - 0.4f) < 1e-5f
          && TimesMath.SubjectWeight(new[] { "war" }, main) == 0f && TimesMath.SubjectWeight(null, main) == 0f,
            "an event belongs to a time by the strongest of its subjects the time has, else not at all");
        C(TimesMath.OfStage("heart", 1) && TimesMath.OfStage("any", 1) && TimesMath.OfStage(null, 1) && !TimesMath.OfStage("any", 0) && TimesMath.OfStage("early", 0)
          && !TimesMath.OfStage("after", 0) && TimesMath.OfStage("after", 2) && !TimesMath.OfStage("heart", -1),
            "an event is of the stage it names, and one of any stage is the heart's");
        C(TimesMath.Reach(1f, "heart", 1) == 1f && TimesMath.Reach(1f, "early", 1) == TimesMath.OtherReach && TimesMath.Reach(0.5f, "any", 1) == 0.5f
          && TimesMath.Reach(0f, "heart", 1) == 0f && TimesMath.Reach(1f, "heart", -1) == 0f,
            "the stage's own events take all of a draw's lean, the time's others about two fifths of it, nothing else any");
        C(Math.Abs(TimesMath.EventLean(2.5f, 1f) - 2.5f) < 1e-5f && Math.Abs(TimesMath.EventLean(2.5f, TimesMath.OtherReach) - 1.6f) < 1e-5f && TimesMath.EventLean(3f, 0f) == 1f,
            "about 2.5 times for the stage's own at a lean of 2.5, about 1.6 for the time's others");
        bool bounded = true;
        var rngB = new Random(3);
        for (int i = 0; i < 3000; i++)
        {
            var l = (TimesLean)(i % 4);
            float tb = (float)rngB.NextDouble() * 80f, tr = tb * (float)rngB.NextDouble(), other = (float)rngB.NextDouble() * 120f;
            float dl = TimesMath.DrawLean(tb, tr, other, l);
            float ev = TimesMath.EventLean(dl, (float)rngB.NextDouble());
            bounded &= dl >= 1f && dl <= TimesMath.MaxLean(l) + 1e-4f && ev >= 1f && ev <= TimesMath.MaxLean(l) + 1e-4f && !float.IsNaN(dl) && (l != TimesLean.Off || dl == 1f);
            float share = TimesMath.ThemedShare(tb + (dl - 1f) * tr, other), before = TimesMath.ThemedShare(tb, other);
            bounded &= share <= TimesMath.MostShare(before, l) + 1e-4f || share <= before + 1e-4f;
        }
        C(bounded, "a draw's lean never below 1 (nothing is pushed away) nor past its most, and never past the setting's share of the draw");
        C(TimesMath.DrawLean(0f, 0f, 50f, TimesLean.Strong) == 1f && TimesMath.DrawLean(10f, 10f, 90f, TimesLean.Off) == 1f
          && TimesMath.DrawLean(10f, 10f, 0f, TimesLean.Light) == 1f && TimesMath.DrawLean(10f, 5f, 90f, TimesLean.Light) >= TimesMath.MinLean(TimesLean.Light),
            "no lean with the setting off, none of the time's events in a draw, or a draw all theirs; else at least the least");
        C(TimesMath.Strength(TimesLean.Off) == 0f && TimesMath.Strength(TimesLean.Light) < TimesMath.Strength(TimesLean.Usual) && TimesMath.Strength(TimesLean.Usual) < TimesMath.Strength(TimesLean.Strong)
          && TimesMath.TargetShare(TimesLean.Light) < TimesMath.TargetShare(TimesLean.Usual) && TimesMath.TargetShare(TimesLean.Usual) < TimesMath.TargetShare(TimesLean.Strong)
          && Math.Abs(TimesMath.TargetShare(TimesLean.Light) - 1f / 3f) < 1e-5f && TimesMath.TargetShare(TimesLean.Usual) == 0.5f
          && TimesMath.MaxThemedShare(TimesLean.Light) < TimesMath.MaxThemedShare(TimesLean.Usual) && TimesMath.MaxThemedShare(TimesLean.Usual) < TimesMath.MaxThemedShare(TimesLean.Strong)
          && TimesMath.MaxThemedShare(TimesLean.Strong) < 1f && TimesMath.MaxThemedShare(TimesLean.Off) == 0f && TimesMath.MaxLean(TimesLean.Usual) == 3f,
            "off, light (a third), usual (half) and strong, each aiming at a larger share, never all of it; two to three times at most but strong");
        C(TimesMath.CapShare(10f, 10f, 90f, 0.4f) == 1f && TimesMath.CapShare(10f, 20f, 90f, 0.4f) == 1f && TimesMath.CapShare(50f, 100f, 50f, 0.4f) == 0f,
            "the cap keeps all of a lean that fits, none when the time already has its share, a part between");

        // The measure (the brief: the share with nothing to do with the times): a draw like the game's, a fifth of it the time's
        // own subject across its stages, a tenth a neighbour's at half, the time at its heart; and a narrow time and a wide one.
        float Unthemed(TimesLean l, float ownShare, float neighbourShare)
        {
            var pool = new List<(float w, float sw, string st)>();
            int total = 200;
            int own = (int)(total * ownShare), near = (int)(total * neighbourShare);
            for (int i = 0; i < own; i++) pool.Add((1f, 1f, i % 10 < 3 ? "early" : i % 10 < 7 ? "heart" : "after"));
            for (int i = 0; i < near; i++) pool.Add((1f, 0.5f, "any"));
            for (int i = own + near; i < total; i++) pool.Add((1f, 0f, null));
            float tb = 0f, tr = 0f, ot = 0f;
            foreach (var e in pool)
            {
                float r = TimesMath.Reach(e.sw, e.st, 1);
                if (r > 0f)
                {
                    tb += e.w;
                    tr += e.w * r;
                }
                else ot += e.w;
            }
            float lean = TimesMath.DrawLean(tb, tr, ot, l);
            float themed = 0f;
            foreach (var e in pool)
            {
                float r = TimesMath.Reach(e.sw, e.st, 1);
                if (r > 0f) themed += e.w * TimesMath.EventLean(lean, r);
            }
            return 1f - TimesMath.ThemedShare(themed, ot);
        }
        float uOff = Unthemed(TimesLean.Off, 0.2f, 0.1f), uLight = Unthemed(TimesLean.Light, 0.2f, 0.1f), uUsual = Unthemed(TimesLean.Usual, 0.2f, 0.1f),
            uStrong = Unthemed(TimesLean.Strong, 0.2f, 0.1f), uNarrow = Unthemed(TimesLean.Light, 0.08f, 0.04f), uWideLight = Unthemed(TimesLean.Light, 0.35f, 0.15f),
            uWide = Unthemed(TimesLean.Strong, 0.35f, 0.15f);
        Measured = $"the share of a draw with nothing to do with the time, at its heart: {uOff * 100f:0}% with the times off, {uLight * 100f:0}% light, {uUsual * 100f:0}% usual, {uStrong * 100f:0}% strong; "
                   + $"a narrow time (12% of the draw) light {uNarrow * 100f:0}%; a wide one (half the draw) light {uWideLight * 100f:0}%, strong {uWide * 100f:0}%";
        C(Math.Abs(uOff - 0.7f) < 0.01f && uLight < uOff && uUsual < uLight && uStrong < uUsual, "each strength leaves less of a draw to the rest: " + Measured);
        C(uLight >= 0.6f && uLight <= 0.7f, "light, the default: about a third of a typical draw from the time (the player, 6 December 2026)");
        C(uUsual >= 0.45f && uUsual <= 0.6f, "usual: about half still has nothing to do with the time (the proposal, A3)");
        C(uNarrow < 0.8f, "a narrow time (the weather, the old powers) leans as far as its bounds let it");
        C(uWideLight < 0.5f && uWideLight >= 0.5f - TimesMath.MinGain - 1e-3f, "a wide time (the peoples) that already has its share pushed only a little");
        C(uStrong >= 1f - TimesMath.MaxThemedShare(TimesLean.Strong) - 1e-3f && uWide >= 1f - TimesMath.MaxThemedShare(TimesLean.Strong) - 1e-3f,
            "strong, even for the widest time, never past its share");

        // ================= The systems on their own clock =================

        var raises = new List<TimeRaise>
        {
            new TimeRaise { key = StoryWaysMath.Traders, factor = 1.5f }, new TimeRaise { key = StoryWaysMath.Camps, factor = 0.8f, stage = "heart" },
            new TimeRaise { key = StoryWaysMath.Schemes, factor = 1.5f }, new TimeRaise { key = StoryWaysMath.RaidReasons, factor = 2f, stage = "heart" }
        };
        C(Math.Abs(TimesMath.SystemFactor(raises, StoryWaysMath.Traders, 0, 1f) - 1.5f) < 1e-5f && Math.Abs(TimesMath.SystemFactor(raises, StoryWaysMath.Traders, 0, 0.5f) - 1.25f) < 1e-5f
          && TimesMath.SystemFactor(raises, StoryWaysMath.Camps, 0, 1f) == 1f && Math.Abs(TimesMath.SystemFactor(raises, StoryWaysMath.Camps, 1, 1f) - 0.8f) < 1e-5f
          && TimesMath.SystemFactor(raises, StoryWaysMath.Visitors, 1, 1f) == 1f && TimesMath.SystemFactor(raises, StoryWaysMath.Traders, 1, 0f) == 1f,
            "a time's levers by stage and strength, 1 for those it does not touch or with the setting off");
        C(TimesMath.SystemFactor(raises, StoryWaysMath.Schemes, 1, 1.5f) <= 1f && TimesMath.SystemFactor(raises, StoryWaysMath.RaidReasons, 1, 1f) == 1f,
            "never above 1 on something that hurts; the raids' reasons are a share, not a lever");
        C(TimesMath.RaidShare(raises, 1, 1.5f) <= StoryWaysMath.MaxRaidReasons && TimesMath.RaidShare(raises, 0, 1f) == 0f && TimesMath.RaidShare(raises, 1, 0f) == 0f,
            "the raids' people aimed only in the heart, never every raid, who comes and never how many");
        bool tiltOk = true;
        foreach (float t in new[] { 0.5f, 1f, 1.2f, 2f })
        foreach (int s in new[] { -1, 0, 1, 2 })
        foreach (float st in new[] { 0f, 0.5f, 1f, 1.5f })
        {
            float v = TimesMath.ThreatTilt(t, s, st);
            tiltOk &= v >= 1f && v <= TimesMath.MaxThreatTilt && (s == 1 || v == 1f) && (st > 0f || v == 1f);
        }
        C(tiltOk && TimesMath.MaxThreatTilt <= 1.25f, "a storyteller's choice tilted toward threats only at a war's heart, a little (at most a quarter), nothing with the setting off");

        // ================= The stages =================

        var spec = new TimeStageSpec { minDays = 5f, maxDays = 10f, floorDays = 3f, capDays = 20f, quietDays = 6f, endsWhen = new List<string> { "truce", "conditionsOver", "quiet", "days" } };
        C(TimesMath.StageEnd(spec, 2f, 4f, 0, 0, 10f, new HashSet<string> { "truce" }) == null, "never over before its floor, whatever has happened");
        C(TimesMath.StageEnd(spec, 25f, 99f, 0, 0, 0f, null) == TimesMath.EndCap, "always over at its cap, so nothing hangs");
        C(TimesMath.StageEnd(spec, 4f, 9f, 0, 0, 1f, new HashSet<string> { "truce" }) == "truce", "over when its story ends (a truce)");
        C(TimesMath.StageEnd(spec, 4f, 9f, 0, 0, 1f, new HashSet<string> { "conditionsOver" }) == null && TimesMath.StageEnd(spec, 4f, 9f, 1, 0, 1f, new HashSet<string> { "conditionsOver" }) == "conditionsOver",
            "the weather passed only once it came");
        C(TimesMath.StageEnd(spec, 7f, 9f, 0, 0, 6f, null) == "quiet" && TimesMath.StageEnd(spec, 9f, 9f, 0, 0, 1f, null) == "days" && TimesMath.StageEnd(spec, 8f, 9f, 0, 0, 1f, null) == null,
            "the days are one end among the others, and a quiet spell another");
        var heartCame = new TimeStageSpec { floorDays = 1f, capDays = 10f, came = 2, endsWhen = new List<string> { "heartCame" } };
        C(TimesMath.StageEnd(heartCame, 2f, 0f, 1, 0, 0f, null) == null && TimesMath.StageEnd(heartCame, 2f, 0f, 2, 0, 0f, null) == "heartCame",
            "an early stage over once the heart's events came");
        var specs = new List<TimeStageSpec> { new TimeStageSpec { skip = true }, new TimeStageSpec(), new TimeStageSpec { skip = true } };
        C(TimesMath.NextStage(-1, specs) == 1 && TimesMath.NextStage(1, specs) == -1 && TimesMath.NextStage(-1, new List<TimeStageSpec> { new TimeStageSpec(), new TimeStageSpec(), new TimeStageSpec() }) == 0
          && TimesMath.NextStage(0, new List<TimeStageSpec> { new TimeStageSpec(), new TimeStageSpec(), new TimeStageSpec() }) == 1,
            "stages in order, one a time does not have skipped");
        C(TimesMath.MaxTimeDays >= 30f && TimesMath.MaxTimeDays <= 60f, "a whole time over by about a year at most");
        C(Math.Abs(TimesMath.StageDays(spec, 0f) - 5f) < 1e-5f && Math.Abs(TimesMath.StageDays(spec, 1f) - 10f) < 1e-5f, "its days rolled within its range");

        // ================= Choosing the next =================

        var c = new TimeChooser { situationKinds = new List<string> { "war" }, situation = 3f, grievance = 2f, seasons = new List<string> { "winter" }, season = 0.5f, colonyLean = "war", playerLean = new List<string> { "War" } };
        var empty = new TimesWorld();
        C(TimesMath.Reason(c, empty, null) == 0f && TimesMath.Score(c, 0f, 0f, TimesTheme.LetThemCome) == 0f, "never from nothing: no reason and no lead, no weight");
        var world = new TimesWorld { runningKinds = new List<string> { "war" }, grievance = 12f, quarter = 3 };
        world.leaning["war"] = 0.5f;
        float reason = TimesMath.Reason(c, world, null);
        C(reason > 3f + 0.5f, "a world event near the colony, a people's grievance, the season and the colony's leaning each a reason");
        C(TimesMath.Score(c, reason, 0f, TimesTheme.War) > TimesMath.Score(c, reason, 0f, TimesTheme.LetThemCome) && TimesMath.Score(c, reason, 1f, TimesTheme.LetThemCome) > TimesMath.Score(c, reason, 0f, TimesTheme.LetThemCome),
            "the setting's lean and the last time's lead weigh it more (A5, A6: both)");
        C(TimesMath.Reason(new TimeChooser { playerLean = new List<string> { "War" } }, new TimesWorld { theme = TimesTheme.War }, null) > 0f,
            "the setting's lean is a small reason of its own");
        var follows = new List<TimeFollow> { new TimeFollow { time = "plenty", weight = 1f, ending = "truce" }, new TimeFollow { time = "hardyears", weight = 0.8f } };
        C(TimesMath.Follow(follows, "plenty", "truce") == 1f && TimesMath.Follow(follows, "plenty", "beaten") == 0f && Math.Abs(TimesMath.Follow(follows, "hardyears", "beaten") - 0.8f) < 1e-5f,
            "what follows, by how the last one ended");
        var cands = new List<(string, float)> { ("war", 5f), ("sky", 1f), ("quiet", 100f) };
        C(TimesMath.Choose(cands, "sky", 0.1f, 0.9f, 0.5f) == "quiet" && TimesMath.Choose(cands, "quiet", 0.1f, 0.9f, 0.5f) == "war"
          && TimesMath.Choose(cands, "sky", 0.9f, 0.9f, 0.99f) == "war" && TimesMath.Choose(cands, "war", 0.9f, 0.9f, 0.5f) == "sky",
            "a quiet time now and then, never two running, never the same time twice running");
        C(TimesMath.Choose(new List<(string, float)> { ("war", 99f), ("sky", 0.01f) }, null, 0.9f, 0.05f, 0.9f) == "sky", "chance turns the choice now and then");
        C(TimesMath.Choose(new List<(string, float)>(), null, 0.9f, 0.9f, 0.5f) == "quiet" && TimesMath.Choose(new List<(string, float)>(), "quiet", 0.9f, 0.9f, 0.5f) == null,
            "with no reason anywhere a quiet time, then a breath");
        int picks = 0, quiets = 0;
        var rng = new Random(7);
        for (int i = 0; i < 4000; i++)
        {
            string k = TimesMath.Choose(cands, "sky", (float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
            if (k == "quiet") quiets++;
            else if (k == "war") picks++;
        }
        C(Math.Abs(quiets / 4000f - TimesMath.QuietChance) < 0.03f && picks == 4000 - quiets, "a quiet time about a quarter of the time, else the one with a reason");

        // ================= The colony's leaning and what came =================

        float lean = 0f;
        for (int d = 0; d < 15; d++) lean = TimesMath.LeanStep(lean, 1f);
        C(lean > 0.5f && lean < 0.7f && TimesMath.LeanStep(0.5f, 0f) < 0.5f && TimesMath.LeanStep(2f, 5f) <= 1f, "the colony's leaning follows what it does over a season, not a day");
        C(TimesMath.GodsNow(0, 0, 0) == 0f && TimesMath.GodsNow(6, 4, 2) > 0.5f && TimesMath.WarNow(30f, 0f) == 0.5f && TimesMath.TradeNow(0f) == 0f,
            "prayers and places for the gods, fights and grudges for war, trade for trade");
        var seen = new Dictionary<string, float>();
        TimesMath.Note(seen, new[] { "sky", "war" });
        TimesMath.Note(seen, new[] { "sky" });
        C(seen["sky"] == 2f && seen["war"] == 1f, "what came lately noted by its subjects");
        for (int d = 0; d < 60; d++) TimesMath.Fade(seen);
        C(seen.Count == 0, "and forgotten in a season or two");

        // ================= Rise and Fall =================

        C(TimesMath.ArcTime(StoryTrouble.War, false) == "war" && TimesMath.ArcTime(StoryTrouble.Sickness, false) == "sickness" && TimesMath.ArcTime(StoryTrouble.Hunger, false) == "hardyears"
          && TimesMath.ArcTime(StoryTrouble.Winter, false) == "weather" && TimesMath.ArcTime(StoryTrouble.Void, true) == "oldpowers" && TimesMath.ArcTime(StoryTrouble.Void, false) == "sky",
            "Rise and Fall's trouble is the time (the void's only where the strange can come)");
        C(TimesMath.ArcStage(ArcPhase.Growth) == -1 && TimesMath.ArcStage(ArcPhase.Omen) == 0 && TimesMath.ArcStage(ArcPhase.Trouble) == 1 && TimesMath.ArcStage(ArcPhase.Rebuild) == 2,
            "its omens early, its trouble the heart, its rebuilding after");

        // ================= The eleven times =================

        var doc = XDocument.Load(Path.Combine(root, "Defs", "TimesDefs", "Rimfolk_Times.xml"));
        var defs = doc.Root!.Elements("ColonyCouncil.TimesDef").ToList();
        var keys = defs.Select(d => (string)d.Element("key")).ToList();
        C(defs.Count == 11 && keys.Distinct().Count() == 11 && keys.ToHashSet().SetEquals(TimesMath.Keys), "eleven times, one of each key");
        var subjectsAll = new HashSet<string> { "gods", "faith", "war", "peoples", "trade", "sky", "weather", "land", "beasts", "hunger", "sickness", "past", "strange" };
        string esrc = Src("Story/Times/EventSubjects.cs");
        C(subjectsAll.All(s => esrc.Contains("\"" + s + "\"")), "the subjects are EventSubjects.All's");
        bool wordsOk = true, endsOk = true, raisesOk = true, followsOk = true, subjectsOk = true;
        foreach (var d in defs)
        {
            string key = (string)d.Element("key");
            foreach (var li in d.Element("subjects")?.Elements("li") ?? Enumerable.Empty<XElement>())
                subjectsOk &= subjectsAll.Contains((string)li.Element("subject")!);
            foreach (var st in new[] { "early", "heart", "after" })
            {
                var e = d.Element(st);
                if (e == null || (string?)e.Element("skip") == "true") continue;
                foreach (var end in e.Element("endsWhen")?.Elements("li") ?? Enumerable.Empty<XElement>())
                    endsOk &= TimesMath.IsEnd(end.Value);
                endsOk &= e.Element("endsWhen") != null;
            }
            foreach (var r in d.Element("raises")?.Elements("li") ?? Enumerable.Empty<XElement>())
            {
                string k = (string)r.Element("key")!;
                float f = float.Parse((string)r.Element("factor")!, System.Globalization.CultureInfo.InvariantCulture);
                raisesOk &= StoryWaysMath.Keys.Contains(k) && k != StoryWaysMath.Gods && (!StoryWaysMath.IsHarm(k) || f <= 1f) && f <= StoryWaysMath.MaxLever && f >= StoryWaysMath.Floor;
            }
            foreach (var f in d.Element("follows")?.Elements("li") ?? Enumerable.Empty<XElement>())
                followsOk &= TimesMath.Keys.Contains((string)f.Element("time")!) && (string)f.Element("time") != key;
            foreach (var line in new[] { "lineEarly", "lineHeart", "lineAfter" })
            {
                string? t = (string?)d.Element(line);
                if (t == null) continue;
                wordsOk &= !Regex.IsMatch(t, @"\bgods?\b|\d|!|\{GOD\}", RegexOptions.IgnoreCase) && t.TrimEnd().EndsWith(".") && t.Count(ch => ch == '.') == 1 && t.Length <= 80
                           && (t.Contains("{PEOPLE}") == (key == "war"));
            }
        }
        C(subjectsOk, "each time's subjects are of the event subjects");
        C(endsOk, "each stage ends by what has happened, the days one end among them");
        C(raisesOk, "the levers they raise are the ways' own, never above 1 on a hurt, never the gods' (their pacing is their own)");
        C(followsOk, "what follows is another time");
        C(wordsOk, "what people say: one plain sentence, no number, no god, the war's people named and only there");
        XElement Def(string key) => defs.First(d => (string)d.Element("key") == key);
        C(Regex.IsMatch((string)Def("signs").Element("lineHeart")!, @"\bsigns\b") && (string)Def("signs").Element("about") == "god" && Def("signs").Element("raises") == null
          && (string)Def("signs").Element("godHands") != null,
            "the signs: only \"people speak of signs\", a thin lean through the events, with the game's events a god is known to touch");
        C((string)Def("war").Element("about") == "people" && (string)Def("war").Element("threatTilt") == "1.2"
          && new[] { "truce", "beaten" }.All(e => Def("war").Element("heart")!.Element("endsWhen")!.Elements("li").Any(li => li.Value == e)),
            "a war about one people, its heart ending in a truce or a beaten people, a small tilt");
        C(Def("quiet").Element("early")?.Element("skip")?.Value == "true" && Def("quiet").Element("after")?.Element("skip")?.Value == "true" && Def("quiet").Element("subjects") == null,
            "a quiet time is all heart and leans no event");
        C(Def("oldpowers").Element("chosenBy")!.Element("mods")!.Elements("li").Select(x => x.Value).ToHashSet().SetEquals(new[] { "ludeon.rimworld.anomaly", "torann.arimworldofmagic" }),
            "the old powers only with Anomaly or A RimWorld of Magic");
        // The four the player cares about most (6 December 2026): each heart ends by its own story, not the days, and leads to more than one time.
        foreach (var (key, end) in new[] { ("weather", "conditionsOver"), ("oldpowers", "strangeCalm"), ("beasts", "beastsCalm"), ("sickness", "sickWell") })
        {
            var heart = Def(key).Element("heart")!.Element("endsWhen")!.Elements("li").Select(x => x.Value).ToList();
            C(heart.Contains(end) && !heart.Contains("days") && Def(key).Element("follows")!.Elements("li").Count() >= 3 && Def(key).Element("early") != null && Def(key).Element("after") != null,
                key + ": its heart ends when its story is told (" + end + "), and it leads on");
        }
        C((string)Def("peoples").Element("subjects")!.Element("li")!.Element("weight") == "0.6", "the peoples, the widest subject, leaned lightly");

        // ================= The seams =================

        string times = Src("Story/Times/Times.cs"), tracker = Src("Story/Times/TimesTracker.cs"), patches = Src("Story/Times/TimesPatches.cs");
        C(patches.Contains("[HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.BaseChanceThisGame), MethodType.Getter)]") && patches.Contains("if (__result <= 0f || !RimfolkPatches.On || !Times.On) return;"),
            "an event's lean where the storyteller draws it, the game's, the DLCs', the mods' and Rimfolk's alike; none on one that only comes through a chain");
        string happenings = Src("Happenings/Happenings.cs");
        C(happenings.Contains("w *= Times.EventLean(d);") && happenings.Contains("ours += Times.EventLean(d) * d.baseChance"),
            "Rimfolk's own timer leans them in its own draw, and the half-share cap weighs the lean");
        string direction = Src("Story/StoryDirection.cs");
        C(direction.Contains("float Factor(string key) => WayFactor(key);") && direction.Contains("float time = Times.SystemFactor(key);")
          && direction.Contains("if (key == StoryWaysMath.RaidReasons) return Math.Max(way, Times.RaidShare);"),
            "the systems on their own clock lean with the time; Rimfolk's events by their subjects only, so each is leaned once");
        C(Src("Story/StoryReasons.cs").Contains("Times.WarPeople(map, parms, __instance) ?? StoryReasons.Pick(map, parms, __instance)"), "a war's raids from its people, when they could come anyway");
        C(Src("Story/StoryPace.cs").Contains("* (isThreat ? tilt : 1f)") && tracker.Contains("StoryPace.Apply();"), "a pool storyteller's threats tilted only while the war's heart lasts");
        C(times.Contains("if (!On || UnderArc) return 1f;") && times.Contains("if (!On || UnderArc) return 0f;"), "under Rise and Fall the arc's own levers shape the systems: no double lean");
        C(Src("World/WorldSituations.cs").Contains("if (Sched.FirstHourOfDay(t)) TimesTracker.Daily(t);") && !Src("Lean/Sched.cs").Contains("Times"),
            "looked at once a day in the world events' hour, no pass of its own");
        C(tracker.Contains("public static TimesNow CurrentFor(Map map)"), "a read-only seam for the rest of Rimfolk (the gods' code among them)");
        foreach (var g in new[] { "Gods/GodWill.cs", "Gods/GodWillMath.cs", "Gods/Gods.cs" })
            C(!Src(g).Contains("Times."), g + " untouched: the gods' own pacing is theirs");
        C(times.Contains("SpaceOnly(def)") && tracker.Contains("Times.SpaceOnly(def)"), "the space above is never part of a time on the ground");
        C(!Regex.IsMatch(times + tracker + patches, @"\b(Tick|TickRare|TickLong|GameComponentTick)\s*\("), "no work on a tick of its own");
        foreach (var f in new[] { "current", "stage", "people", "god", "history", "seen", "leaning", "nextTick", "cameHeart" })
            C(tracker.Contains("ref " + f + ", \"" + f + "\""), "saved: " + f);

        // ================= The settings and words =================

        string settings = Src("CouncilSettings.cs");
        C(settings.Contains("public TimesLean timesLean = TimesLean.Light;") && settings.Contains("public TimesTheme timesTheme = TimesTheme.LetThemCome;"),
            "how strongly the times lean, light by default; the lean of this colony's times, let them come by default");
        var row = SettingsCatalog.Find("timesLean");
        var themeRow = SettingsCatalog.Find("timesTheme");
        C(row != null && row.options.SequenceEqual(new[] { "Off", "Light", "Usual", "Strong" }) && themeRow != null
          && themeRow.options.SequenceEqual(new[] { "LetThemCome", "Gods", "War", "Sky", "HardLands", "Trade" }) && themeRow.needs == "timesLean!=Off",
            "the two settings, the second under the first");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Times.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        C(keyed.ContainsKey("CC_Times_StripTip") && keyed.Values.All(v => !v.Contains('!') && !v.Contains('—')), "the words, plain, no exclamation mark, no em dash");
        C(!Regex.IsMatch(keyed["CC_TimesTheme_Gods"] + keyed["CC_SetNote_TimesTheme_Gods"], @"\bgods?\b", RegexOptions.IgnoreCase), "the setting names signs, not the gods");
        C(Src("UI/Region/WorldEventsView.cs").Contains("times = TimesShow.Now;") && Src("UI/Region/WorldEventsView.cs").Contains("TimesStrip.StripPill(ref x, r, times)"),
            "the time now as a pill in the World events strip, with its picture (the war's people by their icon)");

        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        return root!;
    }
}
