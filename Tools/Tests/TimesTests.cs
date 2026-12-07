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
/// The stories (docs/the-times-proposals.md, "Built: variants, storylines, sequences"; TimesStoryMath.cs): each time's causes
/// as data, each reachable and the likeliest with its own reasons; their events in their order; the turning point; every
/// storyline ending in one of its endings, each reachable; one time to the next weighted, never forced; the favourites'
/// further lean within the setting's share, measured; what is saved.
/// </summary>
public static class TimesTests
{
    /// <summary>The share of a typical draw that has nothing to do with the time, at each strength (worked out by <see cref="Run"/>, for its line).</summary>
    public static string Measured = "";

    /// <summary>The favourites' further lean, measured the same way (worked out by <see cref="Run"/>, for its line).</summary>
    public static string StoryMeasured = "";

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
        float Unthemed(TimesLean l, float ownShare, float neighbourShare, bool far = false)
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
            float lean = TimesMath.DrawLean(tb, tr, ot, l, far);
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

        // ================= The stories: causes, turns, endings, one time to the next =================

        var ci = System.Globalization.CultureInfo.InvariantCulture;
        TimeVariant VariantOf(XElement li)
        {
            float F(string name, float dflt) => li.Element(name) == null ? dflt : float.Parse(li.Element(name)!.Value, ci);
            List<string> L(string name) => li.Element(name)?.Elements("li").Select(x => x.Value).ToList() ?? new List<string>();
            return new TimeVariant
            {
                key = (string)li.Element("key")!, weight = F("weight", 1f), seasons = L("seasons"), season = F("season", 1.5f), hardSeason = F("hardSeason", 0f),
                situationKinds = L("situationKinds"), situation = F("situation", 2f), signals = L("signals"), signal = F("signal", 3f), needs = L("needs"),
                subjects = li.Element("subjects")?.Elements("li").Select(x => new TimeSubjectWeight { subject = (string)x.Element("subject")!, weight = float.Parse((string)x.Element("weight")!, ci) }).ToList()
                           ?? new List<TimeSubjectWeight>(),
                events = li.Element("events")?.Elements("li").Select(x => new TimeVariantEvent
                {
                    incident = (string)x.Element("incident")!, stage = (string?)x.Element("stage") ?? TimesMath.Heart,
                    weight = x.Element("weight") == null ? 1f : float.Parse((string)x.Element("weight")!, ci)
                }).ToList() ?? new List<TimeVariantEvent>(),
                lengthMin = F("lengthMin", 1f), lengthMax = F("lengthMax", 1f), turnAt = (int)F("turnAt", 2f),
                sign = (string?)li.Element("sign"), cause = (string?)li.Element("cause"), picture = (string?)li.Element("picture"), mods = L("mods")
            };
        }
        List<TimeFollow> FollowsOf(XElement d) => d.Element("follows")?.Elements("li").Select(x => new TimeFollow
        {
            time = (string)x.Element("time")!, weight = float.Parse((string)x.Element("weight")!, ci), ending = (string?)x.Element("ending"),
            fromVariant = (string?)x.Element("fromVariant"), variant = (string?)x.Element("variant")
        }).ToList() ?? new List<TimeFollow>();
        var variantsOf = defs.ToDictionary(d => (string)d.Element("key")!, d => d.Element("variants")?.Elements("li").Select(VariantOf).ToList() ?? new List<TimeVariant>());

        // Its causes, as data.
        C(variantsOf.All(kv => kv.Value.Count >= (kv.Key == TimesMath.Quiet ? 2 : 3)) && variantsOf.Values.Sum(v => v.Count) >= 36,
            "every time has its causes, three or more (a quiet time two): " + string.Join(", ", variantsOf.Select(kv => kv.Key + " " + kv.Value.Count)));
        bool causesOk = true;
        var causeWhy = new List<string>();
        foreach (var kv in variantsOf)
            foreach (var v in kv.Value)
            {
                bool ok = TimesStoryMath.VariantKeyValid(v.key) && kv.Value.Count(x => x.key == v.key) == 1
                          && v.signals.All(TimesStoryMath.IsSignal) && (v.sign == null || TimesStoryMath.SignKinds.Contains(v.sign))
                          && (v.cause == null || TimesStoryMath.CauseKinds.Contains(v.cause)) && TimesStoryMath.PictureValid(v.picture)
                          && v.seasons.All(TimesMath.Seasons.Contains) && v.subjects.All(s => subjectsAll.Contains(s.subject))
                          && v.events.All(e => !string.IsNullOrEmpty(e.incident) && TimesMath.Stages.Contains(e.stage) && e.weight > 0f && e.weight <= 1f)
                          && v.lengthMin >= 0.4f && v.lengthMax <= 2f && v.lengthMin <= v.lengthMax
                          && (kv.Key == TimesMath.Quiet ? v.turnAt == 0 && v.events.Count == 0 && v.sign == null : v.turnAt >= 1);
                if (!ok) causeWhy.Add(kv.Key + ":" + v.key);
                causesOk &= ok;
            }
        C(causesOk, "each cause: its own key, its reasons from the save, its sign, what it names, its picture, its events at their stages, its length, a turn (a quiet time none): "
                    + string.Join(", ", causeWhy));
        var unordered = variantsOf.Where(kv => kv.Key != TimesMath.Quiet).SelectMany(kv => kv.Value.Where(v => v.events.Count < 2 || v.events.Select(e => e.stage).Distinct().Count() < 2).Select(v => kv.Key + ":" + v.key)).ToList();
        C(unordered.Count == 0, "every cause orders its own events across its stages (what comes first and what follows from it): " + string.Join(", ", unordered));
        C(variantsOf.Values.SelectMany(v => v).Count(v => v.sign != null) >= 5 && variantsOf[TimesMath.Beasts].Count(v => v.sign != null) >= 3,
            "causes with a sign on the map as they begin (a dead animal, trampled brush, smoke), most of them the beasts'");

        // A cause comes only when the reason its words claim holds (the player's rule: what the words say happens is what the
        // player sees): every cause has its condition, so a new one can't be added without one; "none" only where the words
        // claim no reason.
        var noReason = variantsOf.SelectMany(kv => kv.Value.Where(v => v.needs.Contains(TimesStoryMath.NoReason)).Select(v => kv.Key + ":" + v.key)).OrderBy(x => x).ToList();
        var noCondition = variantsOf.SelectMany(kv => kv.Value.Where(v => v.needs.Count == 0 || !v.needs.All(TimesStoryMath.NeedValid)
                                                                           || v.needs.Any(nd => nd.Split('+').Contains(TimesStoryMath.OwnSituation)) && v.situationKinds.Count == 0)
                                                                .Select(v => kv.Key + ":" + v.key)).ToList();
        C(noCondition.Count == 0 && noReason.SequenceEqual(new[] { "oldpowers:dead", "quiet:still" }),
            "every cause has its condition, the reason its words claim (none only for the quiet time and the restless dead, whose words claim none): "
            + string.Join(", ", noCondition.Concat(noReason)));
        C(TimesStoryMath.NeedValid("winter+cold") && TimesStoryMath.NeedValid("event:rising") && TimesStoryMath.NeedValid("situation") && TimesStoryMath.NeedValid("none")
          && !TimesStoryMath.NeedValid("none+cold") && !TimesStoryMath.NeedValid("event:") && !TimesStoryMath.NeedValid("snowstorm") && !TimesStoryMath.NeedValid("")
          && !TimesStoryMath.NeedValid("cold+") && !TimesStoryMath.NeedValid(null!),
            "a condition names only reasons the save can give: a signal, a season, a world event, its own world events, or none");
        (HashSet<string> sig, HashSet<string> sea, HashSet<string> kinds) HeldFor(TimeVariant v, string need)
        {
            var sig = new HashSet<string>();
            var sea = new HashSet<string>();
            var kinds = new HashSet<string>();
            foreach (var p in need.Split('+'))
            {
                if (p == TimesStoryMath.OwnSituation) kinds.Add(v.situationKinds[0]);
                else if (p.StartsWith(TimesStoryMath.EventPrefix)) kinds.Add(p.Substring(TimesStoryMath.EventPrefix.Length));
                else if (TimesMath.Seasons.Contains(p)) sea.Add(p);
                else if (p != TimesStoryMath.NoReason) sig.Add(p);
            }
            return (sig, sea, kinds);
        }
        var nothing = new HashSet<string>();
        bool holdsWhenHeld = true, never = true, reach = true;
        var unreachable = new List<string>();
        foreach (var kv in variantsOf)
            foreach (var v in kv.Value)
            {
                never &= TimesStoryMath.ReasonHolds(v, nothing, nothing, nothing) == v.needs.Contains(TimesStoryMath.NoReason);
                foreach (var need in v.needs)
                {
                    var (sig, sea, kinds) = HeldFor(v, need);
                    holdsWhenHeld &= TimesStoryMath.ReasonHolds(v, sig, sea, kinds);
                    // Reachable among the causes of its time whose reasons hold with it.
                    var scored = kv.Value.Where(x => TimesStoryMath.ReasonHolds(x, sig, sea, kinds)).Select(x => (x.key, TimesStoryMath.VariantScore(x, 0, false, kinds, sig, null))).ToList();
                    var got = new HashSet<string>();
                    for (int i = 0; i <= 1000; i++) got.Add(TimesStoryMath.ChooseVariant(scored, i / 1000f));
                    if (!got.Contains(v.key))
                    {
                        reach = false;
                        unreachable.Add(kv.Key + ":" + v.key + " (" + need + ")");
                    }
                }
            }
        C(holdsWhenHeld && never, "a cause comes when its reason holds, and with no reason in the save never (but one whose words claim none)");
        C(reach, "every cause can come when its reason holds: " + string.Join(", ", unreachable));
        var wWinter = variantsOf[TimesMath.Weather].First(v => v.key == "winter");
        var bWinter = variantsOf[TimesMath.Beasts].First(v => v.key == "winter");
        var pHarvest = variantsOf[TimesMath.Plenty].First(v => v.key == "harvest");
        var qMend = variantsOf[TimesMath.Quiet].First(v => v.key == "mending");
        var hAfter = variantsOf[TimesMath.HardYears].First(v => v.key == "aftermath");
        HashSet<string> Of(params string[] xs) => new HashSet<string>(xs);
        C(!TimesStoryMath.ReasonHolds(wWinter, Of("cold"), Of("summer"), nothing) && TimesStoryMath.ReasonHolds(wWinter, Of("cold"), Of("autumn", "winter"), nothing)
          && TimesStoryMath.ReasonHolds(wWinter, Of("frosts"), Of("autumn"), nothing) && !TimesStoryMath.ReasonHolds(wWinter, nothing, Of("winter"), nothing)
          && TimesStoryMath.ReasonHolds(wWinter, nothing, Of("winter"), Of("ice")) && !TimesStoryMath.ReasonHolds(wWinter, nothing, Of("summer"), Of("ice"))
          && !TimesStoryMath.ReasonHolds(bWinter, Of("cold", "frosts"), Of("summer"), nothing),
            "winter came early and hard only in winter or the week before it, or with the weather's own record of frost; never in summer");
        C(!TimesStoryMath.ReasonHolds(pHarvest, nothing, Of("summer"), Of("harvest")) && TimesStoryMath.ReasonHolds(pHarvest, Of("afterHard"), Of("summer"), nothing)
          && !TimesStoryMath.ReasonHolds(pHarvest, Of("afterHard"), Of("winter"), nothing) && TimesStoryMath.ReasonHolds(pHarvest, Of("afterHard"), Of("winter"), Of("harvest"))
          && !TimesStoryMath.ReasonHolds(qMend, nothing, nothing, nothing) && TimesStoryMath.ReasonHolds(qMend, Of("badRun"), nothing, nothing)
          && !TimesStoryMath.ReasonHolds(hAfter, Of("theirDead"), nothing, nothing) && TimesStoryMath.ReasonHolds(hAfter, Of("afterWar"), nothing, nothing),
            "after the hard times only after a hard time, a time to mend only after a run of them, the hard years after the war only after one");
        C(!TimesStoryMath.ReasonHolds(new TimeVariant(), Of("cold"), Of("winter"), Of("ice")) && !TimesStoryMath.ReasonHolds(null, nothing, nothing, nothing)
          && variantsOf.Where(kv => kv.Value.All(v => !v.needs.Contains(TimesStoryMath.NoReason))).All(kv => kv.Value.All(v => !TimesStoryMath.ReasonHolds(v, nothing, nothing, nothing)))
          && TimesStoryMath.ChooseVariant(new List<(string, float)>(), 0.5f) == null
          && tracker.Contains("TimesStoryMath.ReasonHolds(v, signals, seasons, kinds)") && tracker.Contains("var seasons = TimesCauses.Seasons(home);"),
            "a time with no cause whose reason holds is its plain form; a cause with no condition never comes");

        // The likeliest when its own reasons are there.
        bool likeliest = true;
        var notLikeliest = new List<string>();
        foreach (var kv in variantsOf)
        {
            var vs = kv.Value;
            foreach (var v in vs)
            {
                int quarter = v.seasons.Count > 0 ? Array.IndexOf(TimesMath.Seasons, v.seasons[0]) : 0;
                var scores = vs.Select(x => (x.key, TimesStoryMath.VariantScore(x, quarter, v.hardSeason > 0f, v.situationKinds, v.signals, null))).ToList();
                float mine = scores.First(x => x.key == v.key).Item2;
                if (scores.Any(x => x.key != v.key && x.Item2 > mine + 1e-4f))
                {
                    likeliest = false;
                    notLikeliest.Add(kv.Key + ":" + v.key);
                }
            }
        }
        C(likeliest, "each cause is the likeliest of its time when its own reasons are in the save: " + string.Join(", ", notLikeliest));
        var mad = variantsOf[TimesMath.Beasts].First(v => v.key == "madness");
        C(TimesStoryMath.VariantScore(mad, 0, false, null, new[] { "madAnimal", "herdSick", "cold" }, null) == mad.weight + TimesStoryMath.MaxSignals * mad.signal
          && TimesStoryMath.VariantScore(mad, 0, false, null, null, "madness") == TimesStoryMath.FollowVariantFactor * mad.weight
          && TimesStoryMath.VariantScore(new TimeVariant { weight = 0f }, 0, false, null, null, null) > 0f && TimesStoryMath.VariantScore(null, 0, false, null, null, null) == 0f,
            "a cause's reasons: its signals (two at most), more when the last time named it; never nothing");
        C(TimesStoryMath.ChooseVariant(new List<(string, float)>(), 0.5f) == null && TimesStoryMath.ChooseVariant(new List<(string, float)> { ("a", 0f) }, 0.5f) == null
          && TimesStoryMath.ChooseVariant(new List<(string, float)> { ("a", 1f), ("b", 3f) }, 0.1f) == "a" && TimesStoryMath.ChooseVariant(new List<(string, float)> { ("a", 1f), ("b", 3f) }, 0.9f) == "b",
            "a cause by weight, none from nothing");

        // Its events in its order, and its length.
        C(TimesStoryMath.EventStage(mad, mad.events[0].incident) == mad.events[0].stage && TimesStoryMath.EventWeight(mad, mad.events[0].incident) > 0f
          && TimesStoryMath.EventStage(mad, "NoSuchIncident") == null && TimesStoryMath.EventWeight(mad, "NoSuchIncident") == 0f && TimesStoryMath.EventWeight(null, "x") == 0f,
            "a cause puts its own events at its own stages, and leaves the rest to the time's subjects");
        bool lengthOk = true;
        foreach (var v in variantsOf.Values.SelectMany(x => x))
            foreach (float r in new[] { 0f, 0.5f, 1f })
            {
                float len = TimesStoryMath.Length(v, r);
                lengthOk &= len >= v.lengthMin - 1e-4f && len <= v.lengthMax + 1e-4f;
            }
        var scaled = TimesStoryMath.Scaled(spec, 1.5f);
        C(lengthOk && TimesStoryMath.Length(null, 0.5f) == 1f && scaled.floorDays == spec.floorDays && Math.Abs(scaled.capDays - spec.capDays * 1.5f) < 1e-4f
          && Math.Abs(scaled.maxDays - spec.maxDays * 1.5f) < 1e-4f && ReferenceEquals(TimesStoryMath.Scaled(spec, 1f), spec),
            "a story's length within its cause's, its stages' days and caps by it, its floor kept");
        C(TimesMath.Reach(1f, "after", 1, true) == TimesStoryMath.TurnedReach && TimesMath.Reach(1f, "after", 1, false) == TimesMath.OtherReach
          && TimesMath.Reach(1f, "early", 1, true) == TimesMath.OtherReach && TimesStoryMath.TurnedReach > TimesMath.OtherReach && TimesStoryMath.TurnedReach < 1f,
            "once its story turned, its after's events come on more (the truce, the mourners, the salvage buyers)");
        C(TimesMath.EventLean(100f, 1f) <= TimesStoryMath.MaxEventLean, "no event leaned past its most, whatever the draw");

        // The turning point.
        var heartSpec = new TimeStageSpec { floorDays = 3f, capDays = 25f };
        C(!TimesStoryMath.TurnDue(2, 2, 0.5f, heartSpec, 1f) && TimesStoryMath.TurnDue(2, 2, 1.5f, heartSpec, 1f) && !TimesStoryMath.TurnDue(1, 2, 5f, heartSpec, 1f)
          && TimesStoryMath.TurnDue(0, 2, 10f, heartSpec, 1f) && !TimesStoryMath.TurnDue(9, 0, 30f, heartSpec, 1f) && !TimesStoryMath.TurnDue(9, 2, 30f, null, 1f)
          && !TimesStoryMath.TurnDue(0, 2, 10f, heartSpec, 1.5f) && !TimesStoryMath.TurnDue(2, 2, float.NaN, heartSpec, 1f),
            "the turning point with the heart's events (a day in at least), else by the days, longer for a longer story; never for a quiet time");
        bool turnOk = true;
        foreach (var k in TimesMath.Keys)
        {
            turnOk &= TimesStoryMath.TurnOutcome(k, new TimeTally { fed = true, answers = 2, traded = 1 }) == TimesStoryMath.Held;
            if (k != TimesMath.Quiet && k != TimesMath.Signs && k != TimesMath.Plenty && k != TimesMath.Peoples && k != TimesMath.HardYears)
                turnOk &= TimesStoryMath.TurnOutcome(k, new TimeTally { deaths = 1, fed = true, answers = 2, traded = 1 }) == TimesStoryMath.Hurt;
        }
        C(turnOk && TimesStoryMath.TurnOutcome(TimesMath.Sickness, new TimeTally { sick = 2 }) == TimesStoryMath.Hurt
          && TimesStoryMath.TurnOutcome(TimesMath.Beasts, new TimeTally { raging = 1 }) == TimesStoryMath.Hurt && TimesStoryMath.TurnOutcome(TimesMath.Signs, new TimeTally()) == TimesStoryMath.Hurt,
            "how the turn went, read from what happened: the colony held, or a death, the sick, the beasts on its land, the signs unanswered");
        // The hard years' turn speaks of the stores only ("the colony is going short too"): short of food is hurt, a death with
        // the stores full is not.
        C(TimesStoryMath.TurnOutcome(TimesMath.HardYears, new TimeTally { deaths = 1, fed = true }) == TimesStoryMath.Held
          && TimesStoryMath.TurnOutcome(TimesMath.HardYears, new TimeTally { fed = false }) == TimesStoryMath.Hurt,
            "the hard years' turn reads the stores, as its words do");
        // An older save's time (nothing kept of how it began, -1) reads none of the colony's dead before it; read from the load
        // on in its early stage or its heart, no story at all once past its heart.
        C(!TimesStoryMath.Kept(-1) && TimesStoryMath.Kept(0) && TimesStoryMath.Since(-1, 5) == 0 && TimesStoryMath.Since(3, 5) == 2 && TimesStoryMath.Since(5, 3) == 0
          && TimesStoryMath.TallyFromLoad(0) && TimesStoryMath.TallyFromLoad(1) && !TimesStoryMath.TallyFromLoad(2) && !TimesStoryMath.TallyFromLoad(-1)
          && TimesStoryMath.LoadedAt(3, false) == 3 && TimesStoryMath.LoadedAt(-1, true) == 0 && TimesStoryMath.LoadedAt(-1, false) == -1 && TimesStoryMath.LoadedAt(0, false) == 0,
            "an older save's time never counts the colony's dead from before it as its own");
        // The time's own dead: each time counts only the deaths its words speak of (the war's people, the beasts, the
        // sickness, the cold and hunger, what fell); the rest count none.
        string W = TimesMath.War;
        C(TimesStoryMath.DeathFits(W, TimesStoryMath.DeathPeople, 7, 7) && TimesStoryMath.DeathFits(W, TimesStoryMath.DeathAnimal, 7, 7) && !TimesStoryMath.DeathFits(W, TimesStoryMath.DeathPeople, 8, 7)
          && TimesStoryMath.DeathFits(W, TimesStoryMath.DeathPeople, 8, -1) && !TimesStoryMath.DeathFits(W, TimesStoryMath.DeathAnimal, -1, 7) && !TimesStoryMath.DeathFits(W, TimesStoryMath.DeathSickness, -1, 7)
          && !TimesStoryMath.DeathFits(W, TimesStoryMath.DeathAnimal, 8, -1),
            "a war's dead are those its people killed (any people's when it names none), never a death of sickness or a wild animal");
        C(TimesStoryMath.DeathFits(TimesMath.Beasts, TimesStoryMath.DeathAnimal, -1, -1) && !TimesStoryMath.DeathFits(TimesMath.Beasts, TimesStoryMath.DeathAnimal, 7, -1)
          && !TimesStoryMath.DeathFits(TimesMath.Beasts, TimesStoryMath.DeathPeople, 7, -1) && !TimesStoryMath.DeathFits(TimesMath.Beasts, TimesStoryMath.DeathSickness, -1, -1)
          && TimesStoryMath.DeathFits(TimesMath.Sickness, TimesStoryMath.DeathSickness, -1, -1) && !TimesStoryMath.DeathFits(TimesMath.Sickness, TimesStoryMath.DeathPeople, 7, 7)
          && TimesStoryMath.DeathFits(TimesMath.Weather, TimesStoryMath.DeathCold, -1, -1) && TimesStoryMath.DeathFits(TimesMath.Weather, TimesStoryMath.DeathHeat, -1, -1)
          && TimesStoryMath.DeathFits(TimesMath.Weather, TimesStoryMath.DeathFire, -1, -1) && !TimesStoryMath.DeathFits(TimesMath.Weather, TimesStoryMath.DeathFire, 7, -1)
          && TimesStoryMath.DeathFits(TimesMath.HardYears, TimesStoryMath.DeathHunger, -1, -1) && !TimesStoryMath.DeathFits(TimesMath.HardYears, TimesStoryMath.DeathAnimal, -1, -1)
          && TimesStoryMath.DeathFits(TimesMath.OldPowers, TimesStoryMath.DeathStrange, -1, -1) && TimesStoryMath.DeathFits(TimesMath.OldPowers, TimesStoryMath.DeathMech, 3, -1)
          && TimesStoryMath.DeathFits(TimesMath.Sky, TimesStoryMath.DeathFalling, -1, -1) && TimesStoryMath.DeathFits(TimesMath.Sky, TimesStoryMath.DeathMech, 3, -1)
          && !TimesStoryMath.DeathFits(TimesMath.Sky, TimesStoryMath.DeathPeople, 7, -1),
            "the beasts' dead by a wild animal, a sickness's of it, the weather's of cold, heat, hunger or a fire nobody set, the old powers' by the strange, the sky's by what fell");
        C(new[] { TimesMath.Signs, TimesMath.Plenty, TimesMath.Peoples, TimesMath.Quiet, null }.All(k => TimesStoryMath.DeathKinds.All(h => !TimesStoryMath.DeathFits(k!, h, 7, 7)))
          && TimesMath.Keys.All(k => !TimesStoryMath.DeathFits(k, TimesStoryMath.DeathOther, -1, -1)) && TimesStoryMath.DeathKinds.Distinct().Count() == TimesStoryMath.DeathKinds.Length,
            "the times whose words speak of no dead count none, and a death of no known kind and no people is no time's");
        C(TimesStoryMath.DropAt(new[] { true, false, true }) == 1 && TimesStoryMath.DropAt(new[] { true, true }) == 0 && TimesStoryMath.DropAt(new bool[0]) == 0 && TimesStoryMath.DropAt(null!) == 0
          && TimesStoryMath.MaxDeaths >= 8 && TimesStoryMath.MaxDeaths <= 32,
            "the log of the dead kept small, the oldest not the time's own let go first");
        C(tracker.Contains("t.deaths = deathLogged ? OwnDeaths() : TimesStoryMath.Since(deathsAt, rec?.colonistsKilled ?? 0);")
          && tracker.Contains("Scribe_Collections.Look(ref deathLog, \"deathLog\", LookMode.Deep);") && tracker.Contains("Scribe_Values.Look(ref deathLogged, \"deathLogged\");")
          && Regex.Matches(tracker, @"deathLog\.Clear\(\);").Count >= 3 && patches.Contains("public static class Patch_Times_Death") && patches.Contains("|| !__instance.IsColonist) return;")
          && patches.Contains("if (__state == null || __instance == null || !__instance.Dead) return;"),
            "the dead kept with the time and let go as it ends; an older save's time counts every death from how it began; kept only once really dead");
        // A cause names a town as rising or falling only as the region shows it (the same bounds as townsRising, townsFalling).
        C(TimesStoryMath.FortuneFits(true, Fortune.Thriving) && TimesStoryMath.FortuneFits(true, Fortune.Flourishing) && !TimesStoryMath.FortuneFits(true, Fortune.Steady)
          && !TimesStoryMath.FortuneFits(true, Fortune.Struggling) && TimesStoryMath.FortuneFits(false, Fortune.Poor) && TimesStoryMath.FortuneFits(false, Fortune.Struggling)
          && !TimesStoryMath.FortuneFits(false, Fortune.Steady) && !TimesStoryMath.FortuneFits(false, Fortune.Flourishing),
            "the rise of a town only names one thriving, the fall one poor; never a struggling town called rising");

        // Every storyline ends, each of its endings reachable, read from what happened.
        var rngE = new Random(11);
        string[] heartEnds = { TimesMath.EndCap, TimesMath.EndTruce, TimesMath.EndBeaten, TimesMath.EndFed, "quiet", "days", null };
        string[] turns = { TimesStoryMath.Held, TimesStoryMath.Hurt, null };
        bool endsAlways = true, endsAll = true;
        var unreached = new List<string>();
        foreach (var k in TimesMath.Keys)
        {
            var reached = new HashSet<string>();
            for (int i = 0; i < 3000; i++)
            {
                var tally = new TimeTally
                {
                    deaths = rngE.Next(0, 3), raids = rngE.Next(0, 4), goodwill = rngE.Next(-20, 21), sick = rngE.Next(0, 4), raging = rngE.Next(0, 3), strange = rngE.Next(0, 3),
                    fed = rngE.Next(2) == 0, answers = rngE.Next(0, 4), kind = rngE.Next(0, 4), traded = rngE.Next(0, 3)
                };
                string e = TimesStoryMath.Ending(k, heartEnds[rngE.Next(heartEnds.Length)], turns[rngE.Next(turns.Length)], tally);
                endsAlways &= e != null && TimesStoryMath.EndingsOf(k).Contains(e);
                reached.Add(e!);
            }
            var missing = TimesStoryMath.EndingsOf(k).Where(x => !reached.Contains(x)).ToList();
            if (missing.Count > 0) unreached.Add(k + ":" + string.Join("/", missing));
            endsAll &= missing.Count == 0 && TimesStoryMath.EndingsOf(k).Length >= (k == TimesMath.Quiet ? 1 : 2) && TimesStoryMath.GoodEnding(TimesStoryMath.EndingsOf(k)[0]);
        }
        C(endsAlways, "every story ends, in one of its own endings, whatever happened");
        C(endsAll, "each ending can come, the first a good one, the rest the hard ones: " + string.Join(", ", unreached));
        C(TimesStoryMath.Ending(TimesMath.War, TimesMath.EndTruce, null, new TimeTally()) == "peace" && TimesStoryMath.Ending(TimesMath.War, TimesMath.EndBeaten, null, new TimeTally { deaths = 2 }) == "beaten"
          && TimesStoryMath.Ending(TimesMath.War, "quiet", TimesStoryMath.Held, new TimeTally()) == "stopped" && TimesStoryMath.Ending(TimesMath.War, "quiet", TimesStoryMath.Held, new TimeTally { deaths = 1 }) == "feud"
          && TimesStoryMath.Ending(TimesMath.War, TimesMath.EndCap, TimesStoryMath.Held, new TimeTally()) == "feud",
            "a war: peace only with a truce, beaten only when beaten, the raids stopped when no one died, else a feud");
        C(TimesStoryMath.Ending(TimesMath.Sickness, TimesMath.EndCap, null, new TimeTally()) == "burnedout" && TimesStoryMath.Ending(TimesMath.Sickness, null, null, new TimeTally { deaths = 1 }) == "scar"
          && TimesStoryMath.Ending(TimesMath.Beasts, null, null, new TimeTally { raging = 1 }) == "onestays" && TimesStoryMath.Ending(TimesMath.Beasts, null, null, new TimeTally { deaths = 1 }) == "costly"
          && TimesStoryMath.Ending(TimesMath.Beasts, TimesMath.EndCap, null, new TimeTally()) == "movedon" && TimesStoryMath.Ending(TimesMath.Weather, null, null, new TimeTally { fed = false }) == "damage"
          && TimesStoryMath.Ending(TimesMath.OldPowers, null, null, new TimeTally { strange = 1 }) == "mark",
            "the favourites' endings say what the map showed: no one dead, a beast still on the land, the stores short, a strange thing still there");
        C(!TimesStoryMath.GoodEnding("feud") && !TimesStoryMath.GoodEnding("scar") && !TimesStoryMath.GoodEnding("onestays") && TimesStoryMath.GoodEnding("stopped"), "the hard endings are not good ones");

        // One time to the next: weighted, never forced.
        var followsOf = defs.ToDictionary(d => (string)d.Element("key")!, FollowsOf);
        bool followsValid = true;
        var followWhy = new List<string>();
        foreach (var kv in followsOf)
            foreach (var f in kv.Value)
            {
                bool ok = (f.variant == null || variantsOf[f.time].Any(v => v.key == f.variant)) && (f.fromVariant == null || variantsOf[kv.Key].Any(v => v.key == f.fromVariant))
                          && (f.ending == null || TimesStoryMath.EndingsOf(kv.Key).Contains(f.ending) || TimesMath.IsEnd(f.ending)) && f.weight > 0f && f.weight <= 2f;
                if (!ok) followWhy.Add(kv.Key + ">" + f.time + ":" + f.variant);
                followsValid &= ok;
            }
        C(followsValid, "each follow names a cause the next time has, after a cause or an ending this one has: " + string.Join(", ", followWhy));
        var wf = followsOf[TimesMath.Weather];
        C(TimesMath.FollowVariant(wf, TimesMath.Beasts, null, null, "winter") == "winter" && TimesMath.FollowVariant(wf, TimesMath.Beasts, null, null, "drought") == "fire"
          && TimesMath.FollowVariant(wf, TimesMath.Beasts, null, null, "storms") == null && TimesMath.Follow(wf, TimesMath.Beasts, null, null, "winter") > TimesMath.Follow(wf, TimesMath.Beasts, null, null, "storms"),
            "a long winter leads to the starving beasts, a drought to the beasts the fire drove out; a storm to neither");
        C(TimesMath.FollowVariant(followsOf[TimesMath.HardYears], TimesMath.War, null, null, "harvest") == "famine"
          && TimesMath.FollowVariant(followsOf[TimesMath.HardYears], TimesMath.Sickness, null, "lingers", "harvest") == "refugees"
          && TimesMath.FollowVariant(followsOf[TimesMath.HardYears], TimesMath.Sickness, null, "eased", "harvest") == null,
            "a hard year leads to a war over food, or to the refugees' sickness when the hunger lingered");
        C(TimesMath.FollowVariant(followsOf[TimesMath.War], TimesMath.HardYears, null, "feud", "border") == "aftermath"
          && TimesMath.FollowVariant(followsOf[TimesMath.War], TimesMath.Peoples, null, "beaten", "border") == "falling"
          && TimesMath.FollowVariant(followsOf[TimesMath.War], TimesMath.Sickness, null, "feud", "border") == "refugees",
            "a war leads to hard years or the refugees");
        C(TimesMath.FollowVariant(followsOf[TimesMath.OldPowers], TimesMath.Signs, null, null, "ruins") == "dreams"
          && TimesMath.Follow(followsOf[TimesMath.OldPowers], TimesMath.Signs, null, null, "ruins") >= 1.5f,
            "signs after the ruins wake");
        bool GoodEnd(string e) => TimesStoryMath.GoodEnding(e) || e == TimesMath.EndTruce || e == TimesMath.EndBeaten || e == TimesMath.EndSickWell || e == TimesMath.EndFed
                                  || e == TimesMath.EndConditionsOver || e == TimesMath.EndBeastsCalm || e == TimesMath.EndStrangeCalm;
        bool plentyAfterGood = followsOf.Where(kv => TimesStoryMath.Hard(kv.Key)).Count(kv => kv.Value.Any(f => f.time == TimesMath.Plenty && f.ending != null && TimesStoryMath.GoodEnding(f.ending))) >= 5
                               && followsOf.Where(kv => TimesStoryMath.Hard(kv.Key)).All(kv => kv.Value.Where(f => f.time == TimesMath.Plenty && f.ending != null).All(f => GoodEnd(f.ending)));
        C(plentyAfterGood, "plenty after a hard time that ended well, never one that ended badly");
        C(TimesStoryMath.BadRun(2, TimesMath.War) == 3 && TimesStoryMath.BadRun(3, TimesMath.Plenty) == 0 && TimesStoryMath.BadRun(-1, TimesMath.Sky) == 1
          && TimesStoryMath.QuietChance(0) == TimesMath.QuietChance && TimesStoryMath.QuietChance(1) == TimesMath.QuietChance && TimesStoryMath.QuietChance(3) > TimesStoryMath.QuietChance(2)
          && TimesStoryMath.QuietChance(99) <= 0.6f && TimesStoryMath.MendingRun >= 2
          && variantsOf[TimesMath.Quiet].Any(v => v.signals.Contains("badRun")),
            "a quiet time likelier after a long run of hard ones (a time to mend), never certain");
        // Weighted, not forced: a followed time is chosen more often, not always; a follow alone is a reason; the rest still come.
        var cw = new TimeChooser { weight = 1f };
        float followW = TimesMath.Follow(wf, TimesMath.Beasts, null, null, "winter");
        var withFollow = new List<(string, float)> { ("beasts", TimesMath.Score(cw, 1f, followW, TimesTheme.LetThemCome)), ("sickness", TimesMath.Score(cw, 1f, 0f, TimesTheme.LetThemCome)), ("war", TimesMath.Score(cw, 1f, 0f, TimesTheme.LetThemCome)) };
        var noFollow = new List<(string, float)> { ("beasts", TimesMath.Score(cw, 1f, 0f, TimesTheme.LetThemCome)), ("sickness", TimesMath.Score(cw, 1f, 0f, TimesTheme.LetThemCome)), ("war", TimesMath.Score(cw, 1f, 0f, TimesTheme.LetThemCome)) };
        int bF = 0, bN = 0, others = 0, quietAfterRun = 0;
        var rngF = new Random(5);
        for (int i = 0; i < 6000; i++)
        {
            float q = (float)rngF.NextDouble(), t = (float)rngF.NextDouble(), p = (float)rngF.NextDouble();
            string a = TimesMath.Choose(withFollow, "weather", q, t, p, TimesStoryMath.QuietChance(0)), b = TimesMath.Choose(noFollow, "weather", q, t, p, TimesStoryMath.QuietChance(0));
            if (a == "beasts") bF++;
            else if (a != TimesMath.Quiet) others++;
            if (b == "beasts") bN++;
            if (TimesMath.Choose(noFollow, "war", q, t, p, TimesStoryMath.QuietChance(4)) == TimesMath.Quiet) quietAfterRun++;
        }
        float shareF = bF / 6000f, shareN = bN / 6000f;
        C(shareF > shareN * 1.3f && shareF < 0.75f && others > 600 && TimesMath.Score(cw, 0f, followW, TimesTheme.LetThemCome) > 0f && TimesMath.Score(cw, 0f, 0f, TimesTheme.LetThemCome) == 0f,
            $"a winter's beasts weighted, not forced: {shareN * 100f:0}% of choices without the follow, {shareF * 100f:0}% with it, the others still come");
        C(Math.Abs(quietAfterRun / 6000f - TimesStoryMath.QuietChance(4)) < 0.03f, $"after four hard times a quiet one about {TimesStoryMath.QuietChance(4) * 100f:0}% of the time");
        C(TimesStoryMath.Linked("war", "war") && !TimesStoryMath.Linked(null, "war") && !TimesStoryMath.Linked("war", "sky"), "the track links a time to the one it came of");

        // The favourites lean further (the player, 7 December 2026), measured on a draw like the game's, within the setting's share.
        float uNarrowFar = Unthemed(TimesLean.Light, 0.08f, 0.04f, true), uTypFar = Unthemed(TimesLean.Light, 0.2f, 0.1f, true), uWideFar = Unthemed(TimesLean.Strong, 0.35f, 0.15f, true);
        StoryMeasured = $"a narrow favourite (12% of the draw) at light: {(1f - uNarrow) * 100f:0}% of the draw from the time before, {(1f - uNarrowFar) * 100f:0}% now "
                        + $"(a typical time {(1f - uLight) * 100f:0}%; the most light allows {TimesMath.MaxThemedShare(TimesLean.Light) * 100f:0}%)";
        C(1f - uNarrowFar >= TimesMath.TargetShare(TimesLean.Light) - 0.04f && 1f - uNarrowFar <= TimesMath.MaxThemedShare(TimesLean.Light) + 1e-3f && uNarrowFar < uNarrow,
            "a narrow favourite reaches about a typical time's share at light, never past the setting's: " + StoryMeasured);
        C(Math.Abs(uTypFar - uLight) < 0.02f && uWideFar >= 1f - TimesMath.MaxThemedShare(TimesLean.Strong) - 1e-3f, "a time that already has its share leans no further for being a favourite");
        bool farBounded = true;
        var rngL = new Random(9);
        for (int i = 0; i < 3000; i++)
        {
            var l = (TimesLean)(i % 4);
            float tb = (float)rngL.NextDouble() * 80f, tr = tb * (float)rngL.NextDouble(), other = (float)rngL.NextDouble() * 120f;
            float dl = TimesMath.DrawLean(tb, tr, other, l, true);
            farBounded &= dl >= 1f && dl <= TimesStoryMath.MaxLeanFar(l) + 1e-4f && (l != TimesLean.Off || dl == 1f) && !float.IsNaN(dl);
            float share = TimesMath.ThemedShare(tb + (dl - 1f) * tr, other), before = TimesMath.ThemedShare(tb, other);
            farBounded &= share <= TimesMath.MostShare(before, l) + 1e-4f || share <= before + 1e-4f;
        }
        C(farBounded && TimesStoryMath.MaxLeanFar(TimesLean.Light) > TimesMath.MaxLean(TimesLean.Light) && TimesStoryMath.MaxLeanFar(TimesLean.Off) == 1f,
            "the favourites' further lean never below 1, never past its most or the setting's share of a draw");
        C(new[] { "weather", "oldpowers", "beasts", "sickness" }.All(k => (string?)Def(k).Element("leanFar") == "true") && defs.Count(d => (string?)d.Element("leanFar") == "true") == 4,
            "the four favourites, and only they, lean further");

        // Its words' keys and tags.
        C(TimesStoryMath.VariantKey("beasts", "madness", "Why") == "CC_Times_V_beasts_madness_Why" && TimesStoryMath.CamePart(1) == "Came_heart" && TimesStoryMath.CamePart(-1) == "Came_heart"
          && TimesStoryMath.TurnHowKey("war", TimesStoryMath.Hurt) == "CC_Times_TurnHow_war_hurt" && TimesStoryMath.EndingKey("war", "feud", "Pill") == "CC_Times_End_war_feud_Pill"
          && TimesStoryMath.AgeKey("x", "tribal") == "x_tribal" && TimesStoryMath.AgeKey("x", null) == "x",
            "its words' keys by the time, the cause and the part");
        C(TimesStoryMath.VariantTag("beasts", "madness") == "time:beasts:madness" && TimesStoryMath.TurnedTag("war") == "time:war:turned" && TimesStoryMath.EndingTag("war", "feud") == "time:war:end:feud"
          && TimesStoryMath.VariantTag("war", null) == null && !TimesStoryMath.VariantKeyValid("heart") && !TimesStoryMath.VariantKeyValid("end") && TimesStoryMath.VariantKeyValid("madness"),
            "its talk's tags, a cause never named like a stage");
        C(TimesStoryMath.StoryKeysFor(TimesMath.Quiet, new[] { "still" }).All(k => !k.Contains("Tell_early") && !k.Contains("_Turn") && !k.Contains("Came_after"))
          && TimesStoryMath.StoryKeysFor(TimesMath.War, new[] { "border" }).Contains("CC_Times_End_war_stopped_Tell"),
            "a quiet time is all heart: no opening, turn or ending of its own");

        // Saved, and an older save loads as the plain form.
        foreach (var f in new[] { "variant", "cause", "followed", "turn", "outcome", "turnTick" })
            C(Regex.Matches(tracker, "ref " + f + ", \"" + f + "\"").Count == 2, "saved with the time and with each one past: " + f);
        foreach (var f in new[] { "length", "deathsAt", "raidsAt", "goodwillAt", "badRun", "lastVariant", "lastOutcome" })
            C(tracker.Contains("ref " + f + ", \"" + f + "\""), "saved: " + f);
        C(tracker.Contains("Scribe_Values.Look(ref length, \"length\", 1f);") && tracker.Contains("Scribe_Values.Look(ref turnTick, \"turnTick\", -1);"),
            "an older save: a time of the plain length with no turn yet");
        C(Src("Story/Times/TimesSigns.cs").Contains("QuietWondersFx") && !Regex.IsMatch(Src("Story/Times/TimesSigns.cs") + Src("Story/Times/TimesCauses.cs"), @"\b(Tick|TickRare|TickLong|GameComponentTick)\s*\("),
            "the signs on the map with Quiet Wonders' effects (the game's own without it), and no work on a tick");
        C(!Regex.IsMatch(Src("Story/Times/TimesSigns.cs"), @"\b(Gods|GodBook|GodWill|God)\."), "a sign on the map is the land's, never a god's");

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
