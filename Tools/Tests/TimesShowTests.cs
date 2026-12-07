using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The times, part C: how the player sees them (docs/the-times-proposals.md, C1 to C3; Story/Times/TimesShowMath.cs,
/// TimesShow.cs, UI/Region/TimesStrip.cs). The tags the talk reads; the words for each time and stage, plain, in people's
/// words, a time of signs never naming a god; when a stage's beginning is told; what a time keeps of the events that came;
/// its stretches by stage, an older save's undivided; the seasons; the History page's timeline laid out; the weather's
/// glyphs; the colonists', the visitors' and the letters' lines for every time; and the seams where it is shown. The
/// stories: each cause's words, its turning point's and endings', a war's in every age's form, the opening that names what
/// the map shows and the one for when it shows nothing; the colonists' and visitors' talk of them; the beats shown on the
/// History card, the track, the Chronicle.
/// </summary>
public static class TimesShowTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string source = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the times shown: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(source, rel));
        const int Day = TimesShowMath.TicksPerDay;

        // ================= The tags =================

        C(TimesShowMath.Tag("war") == "time:war" && TimesShowMath.StageTag("war", 1) == "time:war:heart" && TimesShowMath.StageTag("war", -1) == null
          && TimesShowMath.Tags("sickness", 0).SequenceEqual(new[] { "time:sickness", "time:sickness:early" }) && TimesShowMath.Tags(null, 1).Length == 0,
            "a time's tag and its stage's, both given to the talk");
        var all = TimesShowMath.AllTags.ToList();
        C(all.Count == all.Distinct().Count() && all.Count == (TimesMath.Keys.Length - 1) * 4 + 2 + 1 && all.Contains("time:quiet:heart") && !all.Contains("time:quiet:early")
          && all.Contains(TimesShowMath.TheirsTag), $"every time and stage has its tag, a quiet time only its heart ({all.Count})");

        // ================= When a stage is told =================

        C(TimesShowMath.Tell(-1, 0) == TimesTell.Message && TimesShowMath.Tell(-1, 1) == TimesTell.Message && TimesShowMath.Tell(0, 1) == TimesTell.Message,
            "a time's beginning and its turn to the height are a message");
        C(TimesShowMath.Tell(1, 2) == TimesTell.Message && TimesShowMath.Tell(-1, 2) == TimesTell.Message,
            "its after a short message of its own, with how its story ended (the player, 7 December 2026)");
        C(TimesShowMath.Tell(1, 1) == TimesTell.None && TimesShowMath.Tell(2, 1) == TimesTell.None && TimesShowMath.Tell(1, 0) == TimesTell.None && TimesShowMath.Tell(0, -1) == TimesTell.None,
            "nothing for the same stage again or a step back");

        // ================= The words =================

        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Times.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        foreach (var k in TimesMath.Keys)
        {
            var keys = TimesShowMath.KeysFor(k).ToList();
            C(keys.All(keyed.ContainsKey), k + ": its name, year words, pill and what people say at each stage (" + string.Join(", ", keys.Where(x => !keyed.ContainsKey(x))) + ")");
            foreach (int s in TimesShowMath.StagesOf(k))
            {
                string tell = keyed.TryGetValue(TimesShowMath.TellKey(k, s), out var t) ? t : "";
                C(Regex.IsMatch(tell, @"\b(people|talk|travell?ers|news)\b", RegexOptions.IgnoreCase) && !Regex.IsMatch(tell, @"\d"),
                    $"{k} {s}: told in people's words, no count or clock ('{tell}')");
                string pill = keyed.TryGetValue(TimesShowMath.PillKey(k, s), out var p) ? p : "";
                C(pill.Replace("{PEOPLE}", "").Length <= 26, $"{k} {s}: a short pill ('{pill}')");
            }
            if (k == TimesMath.War)
                C(keys.All(x => keyed.TryGetValue(x, out var v) && v.Contains("{PEOPLE}")), "a war's words name its people");
        }
        C(TimesShowMath.PillKey("quiet", 0) == "CC_Times_Pill_quiet_heart" && TimesShowMath.TellKey("quiet", 2) == "CC_Times_Tell_quiet_heart", "a quiet time reads as its heart at any stage");
        C(keyed.Where(kv => kv.Key.Contains("_signs")).All(kv => !Regex.IsMatch(kv.Value, @"\bgods?\b", RegexOptions.IgnoreCase)) && keyed["CC_Times_Pill_signs_heart"] == "People speak of signs",
            "a time of signs is only what people say, never a god");
        C(keyed.Values.All(v => !v.Contains('!') && !v.Contains('—')), "plain words, no exclamation mark, no em dash");
        foreach (var k in new[] { "CC_Settings_TimesSay", "CC_Settings_TimesSay_Tip", "CC_SetNote_TimesSay", "CC_Times_Title", "CC_Times_None", "CC_Times_Span", "CC_Times_SpanNow",
                     "CC_Times_StageDays", "CC_Times_Days", "CC_Times_OneDay", "CC_Times_Season", "CC_Times_PillClick", "CC_Times_Came_Plain", "CC_Times_Came_Signs", "CC_Year_TimesSpoke",
                     "CC_Year_TimesNow", "CC_Times_NowMark", "CC_Times_Now_Sick", "CC_Times_Now_NoneSick", "CC_Times_Now_Beasts", "CC_Times_Now_Weather", "CC_Times_Now_Strange" })
            C(keyed.ContainsKey(k), "the word " + k);
        foreach (int s in new[] { -1, 0, 1, 2 }) C(keyed.ContainsKey(TimesShowMath.StageWordKey(s)), "a stage's word: " + TimesShowMath.StageWordKey(s));

        // ================= The talk =================

        C(TimesShowMath.SayChance("war", 1) > TimesShowMath.SayChance("war", 2) && TimesShowMath.SayChance("quiet", 1) < TimesShowMath.SayChance("war", 0)
          && TimesShowMath.SayChance("war", -1) == 0f && TimesShowMath.SayChance("war", 1) <= 0.5f && TimesShowMath.SayWeight < 1f,
            "the colonists bring up the time now and then, most at its height, a quiet time least");

        // ================= What came =================

        var came = new List<string>();
        C(TimesShowMath.Keep(came, 10, 1, "RaidEnemy") && !TimesShowMath.Keep(came, 20, 1, "RaidEnemy") && TimesShowMath.Keep(came, 30, 0, "RaidEnemy")
          && TimesShowMath.Keep(came, 40, 1, "ManhunterPack") && !TimesShowMath.Keep(came, 50, 1, "Infestation"),
            "the same event once a stage, two of a stage at most");
        TimesShowMath.Keep(came, 60, 2, "TraderCaravanArrival");
        TimesShowMath.Keep(came, 70, 2, "VisitorGroup");
        TimesShowMath.Keep(came, 80, 0, "ColdSnap");
        C(came.Count == TimesShowMath.MaxCame && !TimesShowMath.Keep(came, 90, 2, "Eclipse") && !TimesShowMath.Keep(came, 90, 1, "") && !TimesShowMath.Keep(null, 1, 1, "x"),
            "six kept at most, none without a name");
        C(TimesShowMath.DecodeCame(TimesShowMath.EncodeCame(123456, 2, "Flashstorm"), out var one) && one.tick == 123456 && one.stage == 2 && one.defName == "Flashstorm"
          && !TimesShowMath.DecodeCame("x|y", out _) && !TimesShowMath.DecodeCame("1|2|", out _) && !TimesShowMath.DecodeCame(null, out _), "a kept event round trips, a broken one reads as none");
        var beneath = TimesShowMath.Beneath(came, 3);
        C(beneath.Count == 3 && beneath.Count(c => c.stage == 1) == 2 && beneath.Select(c => c.tick).SequenceEqual(beneath.Select(c => c.tick).OrderBy(t => t)),
            "beneath a time: its height's first, shown by when they came");
        C(TimesShowMath.Beneath(null, 3).Count == 0 && TimesShowMath.Beneath(came, 10).Count == came.Count, "all of them when there is room, none when nothing came");

        // ================= Its stretches =================

        var marks = new List<int>();
        TimesShowMath.Mark(marks, 0, 0);
        TimesShowMath.Mark(marks, 0, 5 * Day);
        TimesShowMath.Mark(marks, 1, 10 * Day);
        TimesShowMath.Mark(marks, 2, 30 * Day);
        C(marks.SequenceEqual(new[] { 0, 0, 1, 10 * Day, 2, 30 * Day }), "a stage marked once as it begins");
        var st = TimesShowMath.Stretches(marks, 0, 40 * Day);
        C(st.Count == 3 && st[0].stage == 0 && st[0].Ticks == 10 * Day && st[1].stage == 1 && st[1].Ticks == 20 * Day && st[2].stage == 2 && st[2].Ticks == 10 * Day
          && TimesShowMath.TicksAt(st, 1) == 20 * Day, "its stretches by stage, end to end");
        var old = TimesShowMath.Stretches(new List<int>(), 0, 30 * Day);
        C(old.Count == 1 && old[0].stage == -1 && old[0].Ticks == 30 * Day && TimesShowMath.Stretches(null, 5, 5).Count == 1, "an older save's time is one stretch of no known stage");
        var later = TimesShowMath.Stretches(new List<int> { 2, 20 * Day }, 0, 30 * Day);
        C(later.Count == 2 && later[0].stage == -1 && later[0].Ticks == 20 * Day && later[1].stage == 2, "a time begun before the marks were kept: its start unknown, then what was marked");
        var atHeart = TimesShowMath.Stretches(new List<int> { 1, 0, 2, 15 * Day }, 0, 15 * Day);
        C(atHeart.Count == 1 && atHeart[0].stage == 1, "a stage of no length is left out (the time ended as its after began)");
        var many = new List<int>();
        for (int i = 0; i < 20; i++) TimesShowMath.Mark(many, i % 2, i * Day);
        C(many.Count <= 16 && many[many.Count - 1] == 19 * Day, "an arc turning back and forth keeps its last marks only");

        C(TimesShowMath.StageWithin(st, 15 * Day, 25 * Day) == 1 && TimesShowMath.StageWithin(st, 0, 5 * Day) == 0 && TimesShowMath.StageWithin(st, 50 * Day, 60 * Day) == -2
          && TimesShowMath.StageWithin(st, 9 * Day, 10 * Day + Day / 2) == 0 && TimesShowMath.StageWithin(old, 0, Day) == -1,
            "a season shows the time at its height when it was there a day or more, else the stage it showed most, else none");

        // ================= Seasons =================

        C(TimesShowMath.SeasonIndex(0) == 0 && TimesShowMath.SeasonIndex(TimesShowMath.TicksPerQuadrum - 1) == 0 && TimesShowMath.SeasonIndex(TimesShowMath.TicksPerQuadrum) == 1
          && TimesShowMath.SeasonIndex(-1) == -1 && TimesShowMath.SeasonStart(3) == 3L * TimesShowMath.TicksPerQuadrum, "a season is fifteen days of the calendar");
        long offset = 7 * Day;
        var sm = TimesShowMath.SeasonMarks(0, 120 * Day, offset);
        C(sm.Count == 8 && sm.All(t => (t + offset) % TimesShowMath.TicksPerQuadrum == 0) && sm[0] == 8 * Day && TimesShowMath.SeasonMarks(5, 5, 0).Count == 0,
            "the seasons' turns between two ticks, by the home's calendar");

        // ================= The timeline =================

        C(TimesShowMath.WindowFrom(200 * Day, 150 * Day) == 150 * Day && TimesShowMath.WindowFrom(200 * Day, 10 * Day) == 80 * Day && TimesShowMath.WindowFrom(200 * Day, -1) == 80 * Day,
            "the timeline looks back two years, or to the first time kept");
        var spans = new List<(int start, int end)> { (0, 10 * Day), (11 * Day, 11 * Day + 100), (12 * Day, 40 * Day), (41 * Day, 60 * Day) };
        var bars = TimesShowMath.Bars(spans, 0, 60 * Day, 600f);
        bool apart = true, inside = true, wide = true;
        for (int i = 0; i < bars.Count; i++)
        {
            inside &= bars[i].x >= -0.01f && bars[i].x + bars[i].w <= 600.01f;
            wide &= bars[i].w >= TimesShowMath.MinBar - 0.01f;
            if (i > 0) apart &= bars[i].x >= bars[i - 1].x + bars[i - 1].w + TimesShowMath.BarGap - 0.01f;
        }
        C(bars.Count == 4 && apart && inside && wide && Math.Abs(bars[0].w - 100f) < 0.5f, "each time a bar by the clock, at least its least width, never over the next, all inside");
        var crowd = Enumerable.Range(0, 30).Select(i => (i * Day, i * Day + 100)).ToList();
        var squeezed = TimesShowMath.Bars(crowd, 0, 30 * Day, 200f);
        C(squeezed.Count == 30 && squeezed.All(b => b.x >= -0.01f && b.x + b.w <= 200.01f && b.w > 0f)
          && squeezed.Zip(squeezed.Skip(1), (a, b) => b.x >= a.x + a.w - 0.01f).All(x => x), "too many for the room: all made narrower alike, still in order");
        C(TimesShowMath.Bars(null, 0, 10, 100f).Count == 0 && TimesShowMath.Bars(spans, 0, 60 * Day, 0f).Count == 0, "nothing to lay out, nothing laid out");
        var seg = TimesShowMath.Segments(st, 10f, 200f);
        C(seg.Count == 3 && Math.Abs(seg.Sum(x => x.w) - 200f) < 0.5f && Math.Abs(seg[1].w - 100f) < 0.5f && seg[0].x == 10f && seg[1].x > seg[0].x,
            "a bar's stages by their share of the time");
        var tiny = TimesShowMath.Segments(new List<TimeStretch> { new TimeStretch(0, 0, 1), new TimeStretch(1, 1, 1000 * Day) }, 0f, 100f);
        C(tiny[0].w >= TimesShowMath.MinSegment - 0.01f && Math.Abs(tiny.Sum(x => x.w) - 100f) < 0.5f, "a short stage still shows, the bar keeps its width");
        C(TimesShowMath.Days(Day * 3 / 2) == 2 && TimesShowMath.Days(10) == 1 && TimesShowMath.Days(20 * Day) == 20, "days, at least one");

        // ================= Pictures =================

        C(TimesShowMath.WeatherGlyph("ColdSnap") == "WxCold" && TimesShowMath.WeatherGlyph("HeatWave") == "WxHeat" && TimesShowMath.WeatherGlyph("Drought") == "WxNoRain"
          && TimesShowMath.WeatherGlyph("Flashstorm") == "WxStorm" && TimesShowMath.WeatherGlyph("ToxicFallout") == "WxFog" && TimesShowMath.WeatherGlyph("SolarFlare") == "WxSolar"
          && TimesShowMath.WeatherGlyph("Eclipse") == "WxMoon" && TimesShowMath.WeatherGlyph("Aurora") == null && TimesShowMath.WeatherGlyph(null) == null,
            "the weather's own glyph by the words in a condition's name, any mod's alike");
        C(TimesShowMath.SeasonGlyph(3, false) == "WxCold" && TimesShowMath.SeasonGlyph(1, false) == "WxHeat" && TimesShowMath.SeasonGlyph(1, true) == "WxCold",
            "with no weather yet, the season's: winter's cold, summer's heat, the south turned round");
        var glyphs = Directory.GetFiles(Path.Combine(root, "Textures", "ColonyCouncil", "Icons"), "Wx*.png").Select(Path.GetFileNameWithoutExtension).ToHashSet();
        foreach (var g in new[] { "ColdSnap", "HeatWave", "Drought", "Flood", "Tornado", "Hail", "Flashstorm", "Gale", "Fog", "SolarFlare", "Eclipse", "Earthquake" })
            C(glyphs.Contains(TimesShowMath.WeatherGlyph(g)!), g + ": its glyph is one of the weather's icons");
        var pictures = TimesMath.Keys.Select(TimesShowMath.PictureOf).ToList();
        C(pictures.Distinct().Count() == TimesMath.Keys.Length, "each time its own picture");
        foreach (var name in new[] { "DayOff", "WevStrife", "WevAffairs", "WxFlash", "WxSteps", "WxMoon", "CatAnomaly", "Calendar" })
            C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Icons", name + ".png")), "the glyph " + name + " exists");
        C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Symbols", "Star.png")), "the star for what people take for signs");

        // ================= The colonists' lines =================

        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Times_Say.xml")).Descendants("ColonyCouncil.FlavorPoolDef")
            .Single(d => d.Element("defName")?.Value == TimesShowSay);
        var plain = pool.Element("lines")!.Element("plain")!.Elements("li").Select(e => e.Value).ToList();
        var every = pool.Element("lines")!.Elements().SelectMany(t => t.Elements("li")).Select(e => e.Value).ToList();
        foreach (var k in TimesMath.Keys)
            foreach (int s in TimesShowMath.StagesOf(k))
            {
                var has = new HashSet<string>(TimesShowMath.Tags(k, s));
                int fit = plain.Count(l => TagsOf(l).All(t => has.Contains(t)) && TagsOf(l).Count > 0);
                C(fit >= 1, $"{k} {s}: a plain line the colonists can always say ({fit})");
            }
        foreach (var k in new[] { TimesMath.Weather, TimesMath.OldPowers, TimesMath.Beasts, TimesMath.Sickness })
            C(every.Count(l => TagsOf(l).Any(t => t == "time:" + k || t.StartsWith("time:" + k + ":"))) >= 10, k + ": the player's favourite times have the most to say");
        C(every.All(l => TagsOf(l).Where(t => t.StartsWith("time:")).All(all.Contains)), "every line names a time and stage that exist");
        C(every.Where(l => TagsOf(l).Any(t => t.StartsWith("time:signs"))).All(l => !Regex.IsMatch(l, @"\bgods?\b", RegexOptions.IgnoreCase)), "the colonists' talk of signs names no god");
        C(every.All(l => !l.Contains("{") || Regex.Matches(l, @"\{(\w+)\}").Select(m => m.Groups[1].Value).All(h => h == "PEOPLE")), "only the people a time is about is filled in");

        // ================= The visitors' and the letters' =================

        var talks = XDocument.Load(Path.Combine(root, "Defs", "OutsiderTalkDefs", "Rimfolk_OutsiderTalks_Times.xml")).Descendants("ColonyCouncil.OutsiderTalkDef").ToList();
        foreach (var k in TimesMath.Keys)
        {
            var whens = talks.Select(t => t.Element("when")?.Value ?? "").ToList();
            C(whens.Any(w => w.Split(',').Any(t => t == "time:" + k || t.StartsWith("time:" + k + ":"))), k + ": visitors and traders bring news of it");
        }
        foreach (var k in new[] { TimesMath.Weather, TimesMath.OldPowers, TimesMath.Beasts, TimesMath.Sickness })
            foreach (var s in new[] { "early", "heart", "after" })
                C(talks.Any(t => (t.Element("when")?.Value ?? "").Split(',').Contains("time:" + k + ":" + s)), $"{k}: visitors' talk at its {s}");
        string aside = File.ReadAllText(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Letters_Aside.xml"));
        foreach (var k in new[] { TimesMath.Weather, TimesMath.OldPowers, TimesMath.Beasts, TimesMath.Sickness })
            C(Regex.Matches(aside, @"time:" + k + @"\b").Count >= 3, k + ": letters mention it at its stages");

        // ================= The seams =================

        string tracker = Src("Story/Times/TimesTracker.cs"), show = Src("Story/Times/TimesShow.cs");
        foreach (var f in new[] { "marks", "came", "picture" })
            C(tracker.Contains("ref " + f + ", \"" + f + "\"") && Regex.Matches(tracker, "ref " + f + ", \"" + f + "\"").Count == 2, "saved with the time and with each one past: " + f);
        C(tracker.Contains("TimesShow.Turned(this, from, at);") && tracker.Contains("TimesShowMath.Mark(marks, at, now);") && tracker.Contains("TimesShow.Came(t, def, map, t.lastOwnTick);"),
            "a stage's beginning told and marked, the time's own events kept");
        C(tracker.Contains("public const int MaxHistory = 24;"), "two dozen times kept for the timeline");
        C(show.Contains("Tell.Message(NewsKind.World, Importance.Notable") && !show.Contains("Tell.Minor(") && show.Contains("public static bool Says => Times.On && (S?.timesSay ?? true);"),
            "the messages, the after's too, behind the setting");
        C(!Regex.IsMatch(show + Src("UI/Region/TimesStrip.cs"), @"\b(Gods|GodBook|GodWill|God)\.") , "the gods unseen: nothing of theirs is read for the showing");
        C(Src("CouncilSettings.cs").Contains("public bool timesSay = true;") && Src("CouncilSettings.cs").Contains("Scribe_Values.Look(ref timesSay, \"timesSay\", true);"),
            "the setting, on by default");
        var row = SettingsCatalog.Find("timesSay");
        C(row != null && row.needs == "timesLean!=Off", "the setting sits under how strongly the times lean");
        C(Src("Immersion/StateSpeech.cs").Contains("Try(() => TimesTalk(map), \"times\");") && Src("Text/Facts/FactsWorld.cs").Contains("TimesTold(f, p);")
          && Src("World/YearLetter.cs").Contains("Para(TimesShow.YearLines(sinceTick));"), "the colonists' talk, the visitors' and letters' facts, the year letter");
        C(Src("UI/WorldPages.cs").Contains("TimesStrip.Section(0f, ry, w, timesFolds") && Src("UI/WorldPages.cs").Contains("var time = TimesShow.Now;")
          && Src("UI/ChroniclePanel.cs").Contains("TimesShow.OfSeason(season, offset)"), "the History page's strip and timeline, the Chronicle's seasons");
        C(!Regex.IsMatch(show + Src("Story/Times/TimesShowMath.cs"), @"\b(Tick|TickRare|TickLong|GameComponentTick)\s*\("), "no work on a tick of its own");


        // ================= The stories' words (a trial of the flavour style, in files of their own) =================

        var stories = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Times_Stories.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var timesDefs = XDocument.Load(Path.Combine(root, "Defs", "TimesDefs", "Rimfolk_Times.xml")).Root!.Elements("ColonyCouncil.TimesDef").ToList();
        var causes = timesDefs.ToDictionary(d => (string)d.Element("key")!, d => d.Element("variants")?.Elements("li").ToList() ?? new List<XElement>());
        string VKey(XElement li) => (string)li.Element("key")!;
        foreach (var kv in causes)
        {
            var need = TimesStoryMath.StoryKeysFor(kv.Key, kv.Value.Select(VKey)).ToList();
            need.AddRange(kv.Value.Where(li => li.Element("sign") != null).Select(li => TimesStoryMath.VariantKey(kv.Key, VKey(li), TimesStoryMath.UnseenPart)));
            var miss = need.Where(x => !stories.ContainsKey(x)).ToList();
            C(miss.Count == 0, $"{kv.Key}: each cause's name, why, pill, opening, height, turn and how its events follow, the turning point and the endings ({string.Join(", ", miss.Take(6))})");
        }
        C(stories.Keys.Where(k => k.StartsWith("CC_Times_V_")).All(k => causes.Any(kv => kv.Value.Any(li => k.StartsWith(TimesStoryMath.VariantKey(kv.Key, VKey(li), ""))))),
            "no words for a cause that does not exist");
        foreach (var k in new[] { "CC_Times_Card_Why", "CC_Times_Card_CameOf", "CC_Times_Card_Turn", "CC_Times_Card_End", "CC_Times_Why", "CC_Times_CameOf", "CC_Times_TurnLine", "CC_Times_EndLine", "CC_Times_Cause_none" })
            C(stories.ContainsKey(k), "the word " + k);
        C(TimesStoryMath.CauseKinds.All(k => stories.ContainsKey("CC_Times_Cause_" + k)), "each kind of cause has its words when the save gave no name");
        C(stories.Values.All(v => !v.Contains('!') && !v.Contains('—')), "the stories' words: no exclamation mark, no em dash");
        C(stories.Where(kv => kv.Key.EndsWith("_Pill")).All(kv => kv.Value.Contains("{") || kv.Value.Length <= 26), "each cause's and ending's pill short");
        C(stories.Where(kv => !kv.Key.StartsWith("CC_Times_Card_")).All(kv => !Regex.IsMatch(kv.Value, @"\d")), "no count or clock in a story's words");
        C(stories.Where(kv => kv.Key.Contains("_signs_")).All(kv => !Regex.IsMatch(kv.Value, @"\bgods?\b", RegexOptions.IgnoreCase)), "a time of signs' causes are what people saw and believe, never a god");
        C(stories.Values.All(v => Regex.Matches(v, @"\{(\w+)\}").Select(m => m.Groups[1].Value).All(h => new[] { "PEOPLE", "CAUSE", "ACAUSE", "WHY", "TIME", "TURN", "END" }.Contains(h))),
            "only the people, the cause and the story's rows are filled in");
        C(stories.Where(kv => kv.Key.StartsWith("CC_Times_V_war_") && !kv.Key.EndsWith("_Came_early") && !kv.Key.EndsWith("_Came_heart") && !kv.Key.EndsWith("_Came_after")
                              && !kv.Key.EndsWith("_Pill")).All(kv => kv.Value.Contains("{PEOPLE}")),
            "a war's causes name its people");
        foreach (var w in causes[TimesMath.War].Select(VKey))
            foreach (var part in new[] { "Tell_early", "Tell_heart" })
                foreach (var age in new[] { "tribal", "industrial" })
                    C(stories.ContainsKey(TimesStoryMath.AgeKey(TimesStoryMath.VariantKey(TimesMath.War, w, part), age)), $"a war's {w} {part} in a {age} people's form (every age)");
        foreach (var kv in causes)
            foreach (var li in kv.Value.Where(li => li.Element("sign") != null))
            {
                string v = VKey(li);
                string opening = stories[TimesStoryMath.VariantKey(kv.Key, v, "Tell_early")], unseen = stories[TimesStoryMath.VariantKey(kv.Key, v, TimesStoryMath.UnseenPart)];
                C(Regex.IsMatch(opening, @"\b(found|[Ss]moke|ash|trampled)\b") && !Regex.IsMatch(unseen, @"\b(found|[Ss]moke|ash|trampled)\b"),
                    $"{kv.Key} {v}: its opening says what is seen on the map, and the one for when no place was found does not");
            }
        C(causes.SelectMany(kv => kv.Value.Where(li => (string?)li.Element("sign") == "carcass").Select(li => stories[TimesStoryMath.VariantKey(kv.Key, VKey(li), "Tell_early")])).All(t => t.Contains("{CAUSE}"))
          && Src("Story/Times/TimesTracker.cs").Contains("cause ??= race.label;"),
            "a dead animal's opening names the animal that lies there");

        // ================= The colonists' talk of the stories =================

        var spool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Times_Stories_Say.xml")).Descendants("ColonyCouncil.FlavorPoolDef").Single(d => d.Element("defName")?.Value == StoriesSay);
        var storyLines = spool.Element("lines")!.Elements().SelectMany(t => t.Elements("li")).Select(e => e.Value).ToList();
        var storyTags = new HashSet<string>(TimesShowMath.AllTags);
        foreach (var kv in causes)
        {
            foreach (var li in kv.Value) storyTags.Add(TimesStoryMath.VariantTag(kv.Key, VKey(li))!);
            if (kv.Key == TimesMath.Quiet) continue;
            storyTags.Add(TimesStoryMath.TurnedTag(kv.Key)!);
            foreach (var e in TimesStoryMath.EndingsOf(kv.Key)) storyTags.Add(TimesStoryMath.EndingTag(kv.Key, e)!);
        }
        List<string[]> Alts(string line) => TagsOf(line).Select(t => t.Split('|')).ToList();
        bool Fits(string line, string[] ctx) => Alts(line).All(a => a.Any(ctx.Contains));
        bool StoryOwn(string t) => t.Split(':').Length >= 3 && !TimesMath.Stages.Contains(t.Split(':')[2]);
        C(Src("Story/Times/TimesShow.cs").Contains("StoryPool = \"" + StoriesSay + "\""), "the stories' talk has a pool of its own");
        C(storyLines.Count >= 120 && storyLines.All(l => Alts(l).Count > 0 && Alts(l).All(a => a.All(storyTags.Contains))), $"every story line names a cause, turn or ending (and a stage) that exists ({storyLines.Count})");
        C(storyLines.All(l => Alts(l).Any(a => a.All(StoryOwn))), "every story line is about a cause, a turn or an ending, not only a stage");
        var gaps = new List<string>();
        foreach (var kv in causes)
            foreach (var li in kv.Value)
            {
                string v = TimesStoryMath.VariantTag(kv.Key, VKey(li))!;
                foreach (int s in TimesShowMath.StagesOf(kv.Key))
                    if (!storyLines.Any(l => Fits(l, TimesShowMath.Tags(kv.Key, s).Append(v).ToArray()))) gaps.Add(v + "@" + s);
            }
        foreach (var k in TimesMath.Keys.Where(k => k != TimesMath.Quiet))
        {
            string t = TimesStoryMath.TurnedTag(k)!;
            if (!storyLines.Any(l => TagsOf(l).Contains(t) && Fits(l, TimesShowMath.Tags(k, 1).Append(t).ToArray()))) gaps.Add(t);
            foreach (var e in TimesStoryMath.EndingsOf(k))
                if (!storyLines.Any(l => TagsOf(l).Contains(TimesStoryMath.EndingTag(k, e)!))) gaps.Add(k + " " + e);
        }
        C(gaps.Count == 0, "the colonists have a line for every cause at every stage, every turning point and every ending: " + string.Join(", ", gaps));
        C(storyLines.All(l => Regex.Matches(l, @"\{(\w+)\}").Select(m => m.Groups[1].Value).All(h => h == "PEOPLE" || h == "CAUSE")), "only the people and the cause are filled in");
        var namesCause = new HashSet<string>(causes.SelectMany(kv => kv.Value.Where(li => li.Element("cause") != null && (string?)li.Element("cause") != "people")
            .Select(li => TimesStoryMath.VariantTag(kv.Key, VKey(li))!)));
        C(storyLines.Where(l => l.Contains("{CAUSE}")).All(l => TagsOf(l).Any(namesCause.Contains)), "{CAUSE} only in the lines of a cause that always names one (a town, the great beast)");
        C(storyLines.Where(l => TagsOf(l).Any(t => t.StartsWith("time:signs"))).All(l => !Regex.IsMatch(l, @"\bgods?\b", RegexOptions.IgnoreCase)), "the talk of signs names no god");
        C(Src("Immersion/StateSpeech.cs").Contains("TimesShow.StoryPool") && Src("Immersion/StateSpeech.cs").Contains("said.args.Add((TimesShow.CauseNow() ?? \"\").Named(\"CAUSE\"));"),
            "the stories' own lines first where one fits, with the cause filled in");
        var storyTalks = XDocument.Load(Path.Combine(root, "Defs", "OutsiderTalkDefs", "Rimfolk_OutsiderTalks_Times_Stories.xml")).Descendants("ColonyCouncil.OutsiderTalkDef").ToList();
        foreach (var k in new[] { TimesMath.Weather, TimesMath.OldPowers, TimesMath.Beasts, TimesMath.Sickness })
            C(storyTalks.Count(t => (t.Element("when")?.Value ?? "").Split(',').Any(w => w.StartsWith("time:" + k + ":") && storyTags.Contains(w) && StoryOwn(w))) >= 2,
                k + ": visitors bring news of its causes");
        C(Src("Text/Facts/FactsWorld.cs").Contains("foreach (var t in TimesShow.ToldStory()) f.Tag(t, h + 0.5f);") && Src("Text/Facts/FactsWorld.cs").Contains("f.Value(\"TIMECAUSE\", cause);"),
            "the visitors' and letters' facts know the cause");

        // ================= The beats shown =================

        string strip = Src("UI/Region/TimesStrip.cs");
        C(show.Contains("public static void TurnCame(") && show.Contains("public static void Ended(") && show.Contains("AddChronicle(new ChronicleEntry(ChronicleKind.World"),
            "each beat (the opening, the turning point, the ending) a short message and a Chronicle line");
        C(tracker.Contains("TimesShow.TurnCame(this);") && tracker.Contains("TimesShow.Ended(this);") && tracker.Contains("TimesSigns.Show("), "the tracker tells its turn and ending, and shows its sign as it begins");
        C(show.Contains("\"CC_Times_Why\"") && show.Contains("\"CC_Times_CameOf\"") && show.Contains("\"CC_Times_TurnLine\"") && show.Contains("\"CC_Times_EndLine\""),
            "the tooltip's Why, Came of, Turning point, How it ended");
        C(strip.Contains("\"CC_Times_Card_Why\"") && strip.Contains("\"CC_Times_Card_CameOf\"") && strip.Contains("\"CC_Times_Card_Turn\"") && strip.Contains("\"CC_Times_Card_End\"")
          && strip.Contains("HowItFollows("), "the History card's rows, and each event under it with how it follows from the cause");
        C(strip.Contains("TurnMark(") && strip.Contains("TimesStoryMath.Linked("), "the track marks a story's turning point on its bar and links a time to the one it came of");
        string chron = Src("UI/ChroniclePanel.cs");
        C(chron.Contains("TimesStrip.SeasonHead(new Rect(0f, y, width, TimesStrip.SeasonHeadH), season, times);") && !chron.Contains("if (times.Count > 0)"),
            "every Chronicle season has its heading row, its times as pills where it had any");

        return n;
    }

    private const string TimesShowSay = "Rimfolk_Pool_SayTimes";

    /// <summary>The colonists' talk of the times' stories (Defs/FlavorPoolDefs/Rimfolk_Times_Stories_Say.xml).</summary>
    private const string StoriesSay = "Rimfolk_Pool_SayTimesStories";

    private static List<string> TagsOf(string line)
    {
        var m = Regex.Match(line ?? "", @"^\[([^\]]*)\]");
        return m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Trim()).Where(t => t.Length > 0).ToList() : new List<string>();
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        return root!;
    }
}
