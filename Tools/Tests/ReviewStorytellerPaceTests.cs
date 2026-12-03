using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of Rimfolk's storyteller layer and its pace (docs/review-storyteller-pace.md): the event and threat densities,
/// the ways' levers and named happenings, the danger reading, and how Rimfolk's own events and questions are spaced against
/// the storyteller's. The faults found, each kept fixed: a way's named happenings that are threats (Old Powers' strange
/// threats, Rise and Fall's troubles) came by the event density, so Old Powers' big threats at the default pace rose above
/// the classic storyteller's; a part whose count the densities raise keeps the game's own spacing rule; a high danger
/// rating from hostiles that keep away reads as none; Rimfolk's events drawn by the storyteller and the council's questions
/// wait out a fight at the colony, as Rimfolk's own timer always did. The measured pace at the defaults is kept under its
/// caps.
/// </summary>
public static class ReviewStorytellerPaceTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the storyteller's pace: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        float ev = StoryPaceMath.EventsDefault, th = StoryPaceMath.ThreatsDefault;

        // ================= A way's named happenings: its threats by the threat density =================

        // The game's threat events the ways name by hand, as the storytellers' simulator reads them.
        string sim = File.ReadAllText(Path.Combine(root, "Tools", "Balance", "StorytellerSim.cs"));
        var threats = new HashSet<string>(Regex.Matches(sim, "\\[\"(\\w+)\"\\] = \"Threat(?:Big|Small)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        C(threats.Contains("Infestation") && threats.Contains("AnimalInsanityMass") && threats.Contains("UnnaturalDarkness"), "the ways' threat events are known by name");
        var doc = XDocument.Load(Path.Combine(root, "Defs", "StorytellerDefs", "Rimfolk_Storytellers.xml"));
        int pools = 0, withThreats = 0;
        bool exact = true, beforeAbove = true;
        foreach (var d in doc.Root!.Elements("StorytellerDef"))
            foreach (var c in d.Element("comps")!.Elements("li").Where(li => (li.Attribute("Class")?.Value ?? "").EndsWith("WayPicks")))
            {
                pools++;
                float mtb = float.Parse(c.Element("mtbDays")!.Value, CultureInfo.InvariantCulture);
                var picks = c.Element("picks")!.Elements("li").Select(p => (name: p.Element("incident")!.Value,
                    w: float.Parse(p.Element("weight")?.Value ?? "1", CultureInfo.InvariantCulture))).ToList();
                float all = picks.Sum(p => p.w), threat = picks.Where(p => threats.Contains(p.name)).Sum(p => p.w);
                if (threat <= 0f) continue;
                withThreats++;
                // As StoryPace now scales it: each pick's rate a day, against its own as written.
                float mtbNow = StoryPaceMath.MixedMtb(mtb, StoryPaceMath.ThreatShare(threat, all), ev, th);
                float allNow = picks.Sum(p => StoryPaceMath.MixedWeight(p.w, threats.Contains(p.name), ev, th));
                foreach (var p in picks)
                {
                    float own = p.w / all / mtb;
                    float now = StoryPaceMath.MixedWeight(p.w, threats.Contains(p.name), ev, th) / allNow / mtbNow;
                    float want = threats.Contains(p.name) ? th : ev;
                    if (Math.Abs(now / own - want) > 1e-3f) exact = false;
                    // Before the review every pick came by the event density alone.
                    float before = p.w / all / StoryPaceMath.Mtb(mtb, ev);
                    if (threats.Contains(p.name) && before / own < 1.2f) beforeAbove = false;
                }
            }
        C(pools >= 9 && withThreats >= 2, "the ways' named happenings read, Old Powers' strange threats and Rise and Fall's troubles among them (" + pools + ", " + withThreats + " with threats)");
        C(exact, "at the default pace each of a way's strange threats comes as the threat density says (as the game has it) and the rest a quarter more often");
        C(beforeAbove, "before, they came a quarter more often with the everyday events");
        string pace = Code("Story/StoryPace.cs");
        C(pace.Contains("props is StorytellerCompProperties_WayPicks named") && pace.Contains("IsThreat(w.incident?.category)")
          && pace.Contains("foreach (var (props, mtb, picks) in wayPicks)") && pace.Contains("pick.weight = StoryPaceMath.MixedWeight(own, isThreat, ev, th);"),
            "StoryPace reads a way's named happenings as a pool of its own, each a threat or not by its event, before the parts with days between");
        C(pace.IndexOf("props is StorytellerCompProperties_WayPicks named", StringComparison.Ordinal) < pace.IndexOf("var mtb = AccessTools.Field(t, \"mtbDays\");", StringComparison.Ordinal),
            "so its days between are never scaled twice");

        // ================= The spacing that lets a larger count fit =================

        // The classic big-threat cycle (4.6 days on, 1.9 apart, one or two): the game's own rule broke above a twelfth more.
        foreach (float f in new[] { 1.25f, 1.5f, 2f })
        {
            float max = StoryPaceMath.Count(2f, f), now = StoryPaceMath.Spacing(1.9f, f, 4.6f, max);
            C(!StoryPaceMath.SpacingFits(4.6f, 1.9f, max) && StoryPaceMath.SpacingFits(4.6f, now, max) && now >= 1.9f / f - 1e-4f && now < 1.9f,
                "the classic big threats at threats x" + f + ": as written they no longer fit their days; brought just close enough together they do (" + now.ToString("0.00") + " days)");
        }
        C(StoryPaceMath.SpacingFits(4.6f, 1.9f, 2f) && StoryPaceMath.Spacing(1.9f, 1f, 4.6f, 2f) == 1.9f, "as the game has them they fit, and keep their spacing");
        // The classic traders (five a year, six days apart): at the default pace they still fit and keep their six days; twice as many come closer.
        C(StoryPaceMath.Spacing(6f, ev, StoryPaceMath.YearDays, StoryPaceMath.Count(5f, ev)) == 6f, "the traders at the default pace keep their six days apart");
        C(Math.Abs(StoryPaceMath.Spacing(6f, 2f, StoryPaceMath.YearDays, 10f) - 5.4f) < 1e-4f, "ten a year come five and a half days apart");
        C(StoryPaceMath.Spacing(1.9f, 0.5f, 4.6f, 1f) == 1.9f && StoryPaceMath.Spacing(0f, 2f, 4.6f, 4f) == 0f && StoryPaceMath.Spacing(6f, 2f, 0f, 10f) == 3f,
            "never further apart when the count is lowered, none left as none, unknown days by the factor");
        C(pace.Contains("p.spacing?.SetValue(p.holder, StoryPaceMath.Spacing(p.ownSpacing, f, p.onDays, StoryPaceMath.Count(p.range ? p.ownRange.max : p.own, f)));")
          && pace.Contains("AccessTools.Field(t, \"minSpacingDays\")") && pace.Contains("p.onDays = p.count ? StoryPaceMath.YearDays")
          && pace.Contains("parts.Add(WithSpacing(new Part { holder = holder, field = f, ownRange = r, threat = threat, range = true }));")
          && pace.Contains("parts.Add(WithSpacing(new Part { holder = props, field = perYear"),
            "a cycle's and a yearly count's spacing and days read once with them and set from their own each time");
        C(StoryPaceMath.ThreatShare(2f, 9.22f) > 0.21f && StoryPaceMath.ThreatShare(1f, 0f) == 0f && StoryPaceMath.ThreatShare(float.NaN, 3f) == 0f, "a pool's share of threats");

        // ================= The danger that keeps away =================

        C(MapFactsMath.Danger(2, false) == 0 && MapFactsMath.Danger(1, false) == 0 && MapFactsMath.Danger(2, true) == 2 && MapFactsMath.Danger(1, true) == 1
          && MapFactsMath.Danger(0, true) == 0, "the game's rating while something comes for the colony; none, high or low, while the only hostiles keep away");
        string facts = Code("Lean/MapFacts.cs");
        C(facts.Contains("bool threat = r == StoryDanger.High ? Of(map).ThreatWithin(MapFactsMath.HighRecheckTicks) : ThreatOn(map);")
          && facts.Contains("if (!threat && threatAt != Fresh.Never && (now < threatAt || now - threatAt >= ticks)) threatAt = Fresh.Never;")
          && MapFactsMath.HighRecheckTicks <= 101,
            "a high rating looks at the threat again when its 'no' is older than the game's own rating, so a raid that has just come counts at once");

        // ================= Rimfolk's events and questions wait out a fight =================

        string worker = Code("Happenings/IncidentWorker_Happening.cs");
        C(worker.Contains("if (HappeningTracker.WaitingAt(target as Map) || !ComesInAFight && MapFacts.ThreatOn(target as Map)) return 0f;")
          && worker.Contains("protected virtual bool ComesInAFight => false;"),
            "an event the storyteller draws is never drawn on top of a fight at the colony (its slot goes to one of the game's)");
        C(Code("Camps/WarCamp.cs").Contains("protected override bool ComesInAFight => true;"), "but help in a fight, which comes for the fight, still may be");
        string happenings = Code("Happenings/Happenings.cs");
        C(happenings.Contains("if (waiting || MapFacts.ThreatOn(map))"), "as Rimfolk's own timer waits");
        string dilemmas = Code("Dilemmas/Dilemmas.cs");
        int gate = dilemmas.IndexOf("if (MapFacts.ThreatOn(HomeMap))", StringComparison.Ordinal);
        C(gate > 0 && gate < dilemmas.IndexOf("// The aftermath of a raid on this colony's own home", StringComparison.Ordinal)
          && dilemmas.Contains("EventRecord.Held(EventRecordMath.HeldAskFight);"),
            "the council's questions wait for a fight at the colony to end, the raid's aftermath included, and the record says so");
        string record = Code("Story/EventRecord.cs");
        C(record.Contains("else if (MapFacts.ThreatOn(map)) Held(EventRecordMath.HeldDrawFight);"), "the record says when the storyteller drew an everyday event during a fight");
        C(EventRecordMath.HeldReasons.Contains(EventRecordMath.HeldDrawFight) && EventRecordMath.HeldReasons.Contains(EventRecordMath.HeldAskFight)
          && EventRecordMath.HeldReasons.Distinct().Count() == EventRecordMath.HeldReasons.Length, "the two new reasons in the record");
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_EventRecord.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        C(keyed.TryGetValue("CC_Record_Held_drawfight", out var df) && df.Contains("{COUNT}") && df.Contains("fight")
          && keyed.TryGetValue("CC_Record_Held_askfight", out var af) && af.Contains("{COUNT}") && af.Contains("council's questions"), "their words");
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council.xml"));
        C(almanac.Contains("none while a question of Rimfolk's is not answered or a fight is on at the colony. The council's questions also wait for a fight to end."),
            "the Almanac says so");

        C(Code("UI/EventRecordPanel.cs").Contains("\"CC_Record_How_Pace\".Translate(StoryPace.Events.ToStringPercent().Named(\"EVENTS\"), StoryPace.Threats.ToStringPercent().Named(\"THREATS\"))")
          && keyed.TryGetValue("CC_Record_How_Pace", out var how) && how.Contains("{EVENTS}") && how.Contains("{THREATS}"),
            "the events record says the storyteller's pace as the settings have it");

        // ================= The dev action =================

        string debug = Code("Story/StoryWaysDebug.cs");
        C(debug.Contains("\"Storyteller's pace: every part now (log)\"") && debug.Contains("StoryPace.Report(Find.Storyteller?.def)") && pace.Contains("public static string Report(StorytellerDef teller)"),
            "a dev action lists the storyteller's parts, their own pace and the pace now");

        // ================= The measured pace at the defaults (Tools/Balance/story_pace.py) =================

        C(ev == 1.35f && th == 1f, "the densities' defaults as the player asked: everyday events about a third more often, threats as the game has them");
        // The classic storyteller's letters a day at the default pace: threats, its everyday pool, traders, visitors, quests, sickness.
        float big = 60f / 10.6f * 1.5f * th, small = 60f / 10.6f * 0.6f * 0.8f * th, misc = 60f / StoryPaceMath.Mtb(4.8f, ev);
        float traders = StoryPaceMath.Count(5f, ev), visitors = StoryPaceMath.Count(4f, ev), quests = 60f / 12f * 2f * ev, sick = 1f;
        float maxShare = float.Parse(Regex.Match(happenings, @"ThreatSmall \? [\d.]+f : ([\d.]+)f;").Groups[1].Value, CultureInfo.InvariantCulture);
        float rimEvents = misc / 60f * maxShare;
        float storyteller = (big + small + misc + traders + visitors + quests + sick) / 60f - rimEvents;
        C(maxShare == 0.5f, "Rimfolk's events are at most half the storyteller's everyday pool");
        C(storyteller < 1.0f && rimEvents < 0.15f, "the storyteller's own letters at the default pace under one a day (" + storyteller.ToString("0.00") + "), Rimfolk's events drawn among them at most one in a week (" + rimEvents.ToString("0.00") + ")");
        var report = Regex.Match(File.ReadAllText(Path.Combine(root, "docs", "balance-report.md")),
            @"\*\*6 colonists, average play\*\*: ([\d.]+) questions, ([\d.]+) wishes voiced, ([\d.]+) letters");
        C(report.Success, "the balance report's day is there to read");
        if (report.Success)
        {
            float q = float.Parse(report.Groups[1].Value, CultureInfo.InvariantCulture), w = float.Parse(report.Groups[2].Value, CultureInfo.InvariantCulture),
                l = float.Parse(report.Groups[3].Value, CultureInfo.InvariantCulture);
            C(q <= 0.6f, "the council's questions about one in two days or fewer (" + q.ToString("0.00") + ")");
            C(w + l <= 1.0f, "wishes and letters that only tell about one a day or fewer (" + (w + l).ToString("0.00") + ")");
            // The rest as the player's save had them: the evening's news, camps, world events, the gods' cards, the game's own other letters.
            float rimfolk = rimEvents + q + w + l + 0.17f + 0.04f + 0.06f + 0.05f, all = storyteller + rimfolk + 0.74f;
            C(all <= 3.5f, "every letter together about three a day at the defaults (" + all.ToString("0.00") + "), a few, not more");
            C(rimfolk / all <= 0.6f, "Rimfolk's share of them " + (rimfolk / all).ToString("0%"));
        }
        C(int.Parse(Regex.Match(Code("Lean/LetterGap.cs"), @"public const int Hours = (\d+);").Groups[1].Value) >= 12, "Rimfolk's questions that can wait half a day apart at least");
        C(Code("CouncilSettings.cs").Contains("public float daysBetweenDilemmas = 10f;"), "the council's own questions about every ten days by default");
        C(File.Exists(Path.Combine(root, "Tools", "Balance", "story_pace.py")) && File.ReadAllText(Path.Combine(root, "docs", "review-storyteller-pace.md")).Contains("python3 Tools/Balance/story_pace.py"),
            "the estimator and its notes");
        return n;
    }
}
