using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The weather page (the player, 3 December 2026: "a dedicated weather page with everything my colony knows about the
/// weather, with the history, stats etc", then "this would fit better as a tab under the region menu ... really think how to
/// best visually represent all the information in the weather"; Source/ColonyCouncil/UI/WeatherPage.cs, its marks
/// UI/WeatherCharts.cs, its model Weather/WeatherPageMath.cs and the pictures' rules Weather/WeatherChartMath.cs): the region
/// window's Weather view, beside the map, its old address, key, search entry and "?" leading there, the council window's
/// Colony view back to three modes; its model from a sample weather record (the month, its spells, the seasons against the
/// usual and the year before with the first snow, the records with their days, the disasters by year with the work parties
/// after them, the land's record over the years); the pictures' pure parts (the temperature scale and the weather's colours,
/// the charts' ranges and ticks in the player's unit, the day's light, the wind, a day's hours stacked, the year picture's
/// strips, cells and columns, the chips' rules); what is newly kept (the days of the longest spells, three years of
/// disasters, the parties, the year picture's days) and old saves; plain words, no god named, no countdowns, nothing the
/// colony couldn't know, built at most once a second, drawn only when painted.
/// </summary>
public static class WeatherPageTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the weather page: " + what);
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
        string charts = Code("UI/WeatherCharts.cs");
        string page = Code("UI/WeatherPage.cs") + charts, math = Code("Weather/WeatherPageMath.cs") + Code("Weather/WeatherChartMath.cs");

        // ================= A tab of the region window, easy to find =================

        C(PagesMath.ViewsOf(RimfolkWindow.World).SequenceEqual(new[] { "Map", "Weather", "Peoples", "HereAndAway", "Events", "Gods", "WorldHistory" }),
            "the region window's views: the map, then the weather beside it, then the rest as they were");
        C(PagesMath.TryGet("Weather", out var weatherPage) && weatherPage.window == RimfolkWindow.World && weatherPage.section == "Weather"
          && PagesMath.ModesOf(RimfolkWindow.World, "Weather").SequenceEqual(new[] { "Weather" }), "the Weather view is one page of its own");
        C(PagesMath.ViewsOf(RimfolkWindow.World).Count == PagesMath.MaxRegionViews && PagesMath.MaxRegionViews == 7, "seven views in the region window");
        C(PagesMath.PagesIn(RimfolkWindow.Council, "Colony").SequenceEqual(new[] { "Overview", "Calendar", "Chronicle" }), "the Colony view back to overview, calendar, chronicle");
        C(PagesMath.Resolve("Weather") == "Weather" && PagesMath.Resolve("weather") == "Weather" && PagesMath.WindowOf("Weather") == RimfolkWindow.World
          && PagesMath.SectionOf("Weather") == "Weather", "the old address \"Weather\" opens the region window on it");
        C(PagesMath.ArticleOf("Weather") == "Council_Alm_C_Weather" && page.Contains("PagesMath.ArticleOf(RegionView.Weather)"), "its \"?\" opens the Almanac's weather page");
        C(Code("UI/Region/RegionView.cs").Contains("Weather = \"Weather\"")
          && Code("UI/MainTabWindow_World.cs").Contains("Own(RegionView.Weather, WeatherPage.Icon ?? Icons.World, 10f, WeatherPage.Draw)"),
            "the region window draws it, with its own icon, right after the map");
        C(!Code("UI/MainTabWindow_Council.cs").Contains("WeatherPage."), "the council window no longer draws it");
        C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Icons", "Weather.png")) && page.Contains("\"ColonyCouncil/Icons/Weather\"")
          && File.ReadAllText(Path.Combine(root, "Tools", "make_icons.py")).Contains("(\"Weather\", g_weather)"), "its icon is drawn by the icon script and loaded by name");
        string overview = Code("UI/OverviewPanel.cs");
        C(overview.Contains("m.weather, \"CC_Overview_Weather\".Translate(), \"Weather\"") && overview.Contains("m.weather.Count > 0 || m.hasWeather"),
            "the Overview's weather card opens it, and shows on every home with weather of its own");
        var keyPages = Regex.Match(Code("UI/CouncilKeys.cs"), @"Pages = \{([^}]*)\}").Groups[1].Value.Split(',').Select(s => s.Trim().Trim('"')).ToList();
        C(keyPages.Contains("Weather") && keyPages.Last() == "Weather", "a page key of its own, added at the end");
        var bindings = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Council_KeyBindings.xml")).Root!.Elements("KeyBindingDef")
            .FirstOrDefault(e => e.Element("defName")?.Value == "Council_Key_Weather");
        C(bindings != null && bindings.Element("defaultKeyCodeA") == null && bindings.Element("label")?.Value == "region: the weather",
            "its key binding, the same one, named for the region window, with no key until the player picks one");
        C(Code("UI/Search.cs").Contains("PagesMath.ViewsOf(w)") && Code("UI/Search.cs").Contains("PagesMath.ModesOf(w, view)"), "the search lists it with every view's modes");

        string keyedAll = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        var keyed = Regex.Matches(keyedAll, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>()
            .GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.First().Groups[2].Value);
        C(keyed.TryGetValue("CC_Tab_Weather", out var tab) && tab == "Weather", "its name on its tab");
        C(keyed.TryGetValue("CC_View_Tip_Colony", out var viewTip) && !viewTip.Contains("weather"), "the Colony view's tooltip no longer names it");
        C(keyed.TryGetValue("CC_Win_What_World", out var whatWorld) && whatWorld.Contains("the weather"), "the region window's icon in the corner names it");
        var buttons = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Council_Misc.xml")).Root!.Elements("MainButtonDef").ToList();
        C(buttons.FirstOrDefault(e => e.Element("defName")?.Value == "Council_MainButton")?.Element("description")?.Value.Contains("weather") == false,
            "the council button's words no longer name it");
        C(buttons.FirstOrDefault(e => e.Element("defName")?.Value == "Rimfolk_WorldButton")?.Element("description")?.Value.Contains("the weather the colony has recorded") == true,
            "the region button's words name it");
        var almanac = Directory.GetFiles(Path.Combine(root, "Defs", "AlmanacArticleDefs"), "*.xml").Select(f => XDocument.Load(f).Root!).SelectMany(r => r.Elements()).ToList();
        XElement Article(string name) => almanac.FirstOrDefault(e => e.Element("defName")?.Value == name);
        var weatherArticle = Article("Council_Alm_C_Weather");
        C(weatherArticle != null && weatherArticle.Element("description")!.Value.Contains("region window's Weather tab")
          && weatherArticle.Element("tip")!.Value.Contains("region window's Weather tab") && !weatherArticle.ToString().Contains("Colony view"),
            "the Almanac's weather page says where it is now");
        string guideText = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Guide.xml"));
        C(guideText.Contains("Colony (the overview, the calendar, the chronicle) and Hired help") && guideText.Contains("The region window has seven views")
          && guideText.Contains("The region window's Weather view"), "the Almanac's guide to the windows names it in the region window");

        // ================= The model, from a sample record =================

        const int Y = 5502;
        int D(int year, int doy) => year * WeatherMath.YearDays + doy;
        WeatherDay Day(int doy, int rain = 0, int snow = 0, int storm = 0, int fog = 0, float min = 8f, float max = 18f, float usual = 12f, int cover = 0)
        {
            var d = new WeatherDay { day = D(Y, doy), year = Y, quadrum = doy / WeatherMath.QuarterDays, dayOfYear = doy, expected = usual };
            for (int h = 0; h < 24; h++)
                WeatherMath.AddHour(d, h < rain, h < snow, h < storm, h < fog, h == 4 ? min : h == 15 ? max : (min + max) / 2f, h < cover);
            return d;
        }
        // Thirty days, doy 15 to 44: three wet days, seven dry, a snowy day with snow lying, two stormy wet days, fog, the
        // rest dry, a cold night on doy 25 and a hot day on doy 40.
        var days = new List<WeatherDay>();
        for (int doy = 15; doy < 45; doy++)
        {
            if (doy < 18) days.Add(Day(doy, rain: 6));
            else if (doy < 25) days.Add(Day(doy));
            else if (doy == 25) days.Add(Day(doy, snow: 5, min: -6f, max: 1f, cover: 20));
            else if (doy < 28) days.Add(Day(doy, rain: 8, storm: 3));
            else if (doy == 28) days.Add(Day(doy, fog: 5));
            else if (doy == 40) days.Add(Day(doy, min: 15f, max: 33f));
            else days.Add(Day(doy));
        }
        var today = Day(45);
        today.hours = 10;
        var q = new List<WeatherQuarter>();
        WeatherQuarter Q(int year, int quadrum, int season, float mean, float usual, int wet, int snow, int storm, string name = null, int days15 = 15) =>
            new WeatherQuarter
            {
                year = year, quadrum = quadrum, season = season, days = days15, wetDays = wet, snowDays = snow, stormHours = storm, coldest = mean - 10f, hottest = mean + 10f,
                meanSum = mean * days15, expectedSum = usual * days15, name = name, counted = true
            };
        // 5500 and 5501 whole, 5502's spring; the summer going on. 5501's fall 4 °C colder than 5500's; 5501's winter named.
        q.Add(Q(5500, 0, 1, 10f, 10f, 4, 0, 6));
        q.Add(Q(5500, 1, 2, 22f, 21f, 3, 0, 10));
        q.Add(Q(5500, 2, 3, 11f, 10f, 5, 0, 4));
        q.Add(Q(5500, 3, 4, -6f, -5f, 1, 0, 0));
        q.Add(Q(5501, 0, 1, 9f, 10f, 4, 0, 6));
        q.Add(Q(5501, 1, 2, 23f, 21f, 4, 0, 10));
        q.Add(Q(5501, 2, 3, 7f, 10f, 5, 2, 4));
        q.Add(Q(5501, 3, 4, -12f, -5f, 1, 9, 0, "cold"));
        q.Add(Q(5502, 0, 1, 12f, 10f, 9, 0, 6));
        var cur = Q(5502, 1, 2, 24f, 21f, 3, 0, 0, null, 15);
        cur.days = 0;
        // Its days so far are added as the record adds them.
        foreach (var d in days.Where(x => x.quadrum == 1)) cur.days++;
        cur.meanSum = 24f * cur.days;
        cur.expectedSum = 21f * cur.days;
        var rec = new WeatherRecords { coldest = -20f, coldestDay = D(5501, 52), hottest = 33f, hottestDay = D(Y, 40), longestWet = 5, wetDay = D(5501, 20), longestDry = 9, dryDay = -1, since = D(5500, 3) };
        string disasters = "";
        disasters = AfterStormMath.Count(disasters, 5500, "quake", AfterStormMath.KeptYears);
        disasters = AfterStormMath.Count(disasters, 5501, "hail", AfterStormMath.KeptYears);
        disasters = AfterStormMath.Count(disasters, 5502, "quake", AfterStormMath.KeptYears);
        disasters = AfterStormMath.Count(disasters, 5502, "quake", AfterStormMath.KeptYears);
        string parties = AfterStormMath.Count("", 5502, "quake", AfterStormMath.KeptYears);
        string last = AfterStormMath.Last("", "quake", D(Y, 30), "Hector");
        var climate = new List<string>
        {
            new ClimateYear { year = 5497, winter = 1f, summer = 0f, wetDays = 20, days = 60, growDays = 40, cover = 5, firstSnow = 50 }.Pack(),
            new ClimateYear { year = 5498, winter = 0.5f, summer = 0f, wetDays = 20, days = 60, growDays = 40, cover = 5, firstSnow = 49 }.Pack(),
            new ClimateYear { year = 5499, winter = -0.5f, summer = 0f, wetDays = 20, days = 60, growDays = 40, cover = 5, firstSnow = 50 }.Pack(),
            new ClimateYear { year = 5500, winter = -1f, summer = 1f, wetDays = 20, days = 60, growDays = 40, cover = 5, firstSnow = -1 }.Pack(),
            new ClimateYear { year = 5501, winter = -7f, summer = 2f, wetDays = 20, days = 60, growDays = 38, cover = 12, firstSnow = 41 }.Pack()
        };
        var input = new WeatherPageInput
        {
            days = days, today = today, quarters = q, current = cur, records = rec, disasters = disasters, parties = parties, lastParties = last, year = Y,
            firstSnowYear = Y, firstSnowDoy = 25, climateYears = climate, disastersNow = new List<string> { "hail" }
        };
        var m = WeatherPageMath.Build(input);

        // Now.
        C(m.today == today && m.dryRun >= 2 && m.wetRun == 0, "now: today so far, and the days running with nothing falling");
        var wetNow = WeatherPageMath.Build(new WeatherPageInput { days = days.Take(3).ToList(), today = null });
        C(wetNow.wetRun == 3 && wetNow.dryRun == 0, "now: three days of rain running");
        C(WeatherPageMath.HeldHours(0) == 0f && WeatherPageMath.HeldHours(2499) == 0f && WeatherPageMath.HeldHours(2500 * 5 + 10) == 5f
          && WeatherPageMath.HeldHours(2500 * 30) == 24f && WeatherPageMath.HeldHours(2500 * 40) == 36f, "how long the weather has held, as a person says it (hours, then half days)");

        // The month.
        C(m.month.Count == 31 && m.month.Last() == today && m.month.First().dayOfYear == 15, "the month: thirty days and today, oldest first");
        C(m.finished == 30 && m.wet == 5 && m.snow == 1 && m.storm == 2 && m.fog == 1 && m.dry == 30 - 5 - 1, "the month's counts: rain, snow, storms, fog, dry days");
        C(m.coldDay?.dayOfYear == 25 && m.warmDay?.dayOfYear == 40, "the month's coldest night and warmest day");
        var wetSpells = m.spells.Where(s => s.wet).ToList();
        var drySpells = m.spells.Where(s => !s.wet).ToList();
        C(wetSpells.Count == 2 && wetSpells.Any(s => s.days == 3 && s.from == D(Y, 15) && s.to == D(Y, 17)) && wetSpells.Any(s => s.days == 2 && s.from == D(Y, 26)),
            "the wet spells: three days, and the two stormy days");
        C(drySpells.Any(s => s.days == 7 && s.from == D(Y, 18)) && drySpells.Any(s => s.going && s.to == D(Y, 44)) && m.spells.First().to == D(Y, 44),
            "the dry spells, newest first, the last running on into today");
        C(!drySpells.Any(s => s.days < WeatherPageMath.DrySpellDays) && !wetSpells.Any(s => s.days < WeatherPageMath.WetSpellDays), "no spell shorter than counts");
        var gap = new List<WeatherDay> { Day(10, rain: 6), Day(11, rain: 6), Day(14, rain: 6), Day(15, rain: 6) };
        C(WeatherPageMath.Spells(gap, 0, 0).Count == 2, "days the record didn't see break a spell");
        C(WeatherPageMath.DayWord(days[0]) == "rain" && WeatherPageMath.DayWord(days[10]) == "snow" && WeatherPageMath.DayWord(days[11]) == "storm"
          && WeatherPageMath.DayWord(days[13]) == "fog" && WeatherPageMath.DayWord(days[5]) == "dry", "each day's weather in a word");

        // The seasons.
        C(m.years.Select(y => y.year).SequenceEqual(new[] { 5502, 5501, 5500 }), "the seasons by year, newest first");
        var y02 = m.years[0];
        C(y02.seasons.Count == 2 && y02.seasons[0].now && y02.seasons[0].q == cur && !y02.seasons[1].now, "this year: the season going on first, so far, then spring");
        C(y02.firstSnow == 25, "this year's first snow, from the record");
        var y01 = m.years[1];
        C(y01.firstSnow == 41 && y01.seasons.Count == 4, "last year's first snow, from the land's record");
        var winter01 = y01.seasons.First(s => s.q.quadrum == 3);
        C(winter01.name == "cold" && winter01.hasUsual && Math.Abs(winter01.vsUsual - -7f) < 0.01f && WeatherPageMath.UsualWord(winter01.vsUsual) == "colder",
            "a season remembered by name, 7 °C colder than usual here");
        var fall01 = y01.seasons.First(s => s.q.quadrum == 2);
        C(fall01.before != null && fall01.before.year == 5500 && fall01.change == WeatherChange.Colder && Math.Abs(fall01.by - 4f) < 0.01f,
            "a season against the same season the year before: 4 °C colder");
        C(m.years[2].seasons.All(s => s.before == null), "the first year has nothing to set its seasons against");
        C(y02.seasons[0].change == WeatherChange.Same && Math.Abs(y02.seasons[0].meanVsBefore - 1f) < 0.01f, "the season going on is set against last year's so far, by its mean");
        C(m.years[2].noSnow && m.years[2].firstSnow < 0, "a year whose seasons saw no snow says so");
        var snowless = WeatherPageMath.Build(new WeatherPageInput { year = 5503, quarters = new List<WeatherQuarter> { Q(5502, 0, 1, 20f, 20f, 3, 0, 0, null, 15), Q(5502, 1, 2, 25f, 25f, 3, 0, 0, null, 15), Q(5503, 0, 1, 20f, 20f, 3, 0, 0, null, 15), Q(5503, 1, 2, 25f, 25f, 3, 0, 0, null, 15) } });
        C(snowless.years.Single(x => x.year == 5502).noSnow && !snowless.years.Single(x => x.year == 5503).noSnow, "the year going on is never said to have had no snow");
        C(WeatherPageMath.UsualWord(0.5f) == "usual" && WeatherPageMath.UsualWord(-0.9f) == "usual" && WeatherPageMath.UsualWord(1.2f) == "warmer", "within a degree is as usual");

        // The records.
        var cold = m.records.FirstOrDefault(r => r.kind == WeatherRecordKind.Coldest);
        var dry = m.records.FirstOrDefault(r => r.kind == WeatherRecordKind.LongestDry);
        var wet = m.records.FirstOrDefault(r => r.kind == WeatherRecordKind.LongestWet);
        C(m.records.Count == 4 && cold?.temp == -20f && cold.day == D(5501, 52) && m.records.First(r => r.kind == WeatherRecordKind.Hottest).day == D(Y, 40),
            "the records: the coldest and the hottest, each with its day");
        C(wet?.days == 5 && wet.day == D(5501, 20) && dry?.days == 9 && dry.day == -1, "the longest spells: one with its day, one set before days were kept");
        C(m.since == D(5500, 3), "the day the record began");
        var held = WeatherPageMath.Build(new WeatherPageInput { days = days.Skip(3).Take(7).ToList(), records = new WeatherRecords { longestDry = 7, dryHeld = true, since = D(Y, 1) } });
        C(held.records.Single(r => r.kind == WeatherRecordKind.LongestDry).going, "a dry spell holding the record and running on is still going");

        // The disasters.
        C(m.disasters.Select(x => x.kind).SequenceEqual(new[] { "quake", "hail" }), "the disasters that came, in the annals' order");
        var quake = m.disasters[0];
        C(quake.years.SequenceEqual(new[] { 5500, 5501, 5502 }) && quake.counts.SequenceEqual(new[] { 1, 0, 2 }) && quake.total == 3, "each kind by year, three years kept");
        C(quake.partiesTotal == 1 && quake.parties[2] == 1 && quake.lastLeader == "Hector" && quake.lastDay == D(Y, 30), "the work parties after it, and who led the last");
        C(m.disasters[1].now && !quake.now && m.disasters[1].partiesTotal == 0, "hail going on now, no party yet");
        C(WeatherPageMath.Disasters("", "", "", Y, null).Count == 0, "no disaster, no row");

        // The climate over the years.
        C(m.climate.Count == 5 && m.climate[0].year == 5501, "the land's record, newest first");
        C(m.trends.Any(t => t.kind == TrendKind.WinterHarsher), "what the record shows: the winters harsher than when the colony came");
        C(m.recentYears == 3 && m.recentWinter < -2f && m.recentSummer > 0f, "the last three winters and summers against the land's usual");

        // An empty record says nothing and doesn't throw.
        var empty = WeatherPageMath.Build(new WeatherPageInput());
        C(empty.month.Count == 0 && empty.years.Count == 0 && empty.records.Count == 0 && empty.disasters.Count == 0 && empty.climate.Count == 0,
            "an empty record makes an empty page");
        C(WeatherPageMath.Build(null) != null, "no record at all is no fault");

        // ================= The pictures in numbers (WeatherChartMath) =================

        // The temperature scale: cold to hot, a grey middle, blue arms into the cold and a warm arm through orange to red,
        // each stop legible on a card and further from the middle than the one before.
        var stops = WeatherChartMath.TempStops;
        var rgbs = WeatherChartMath.TempStopRgb;
        C(stops.Length == rgbs.Length && stops.Length >= 5 && stops.Zip(stops.Skip(1), (a, b) => b > a).All(x => x), "the scale's stops run cold to hot, one colour each");
        int mid = Array.IndexOf(stops, WeatherChartMath.Mild);
        int R(uint c) => (int)((c >> 16) & 0xff);
        int G(uint c) => (int)((c >> 8) & 0xff);
        int B(uint c) => (int)(c & 0xff);
        double Dist(uint a, uint b) => Math.Sqrt(Math.Pow(R(a) - R(b), 2) + Math.Pow(G(a) - G(b), 2) + Math.Pow(B(a) - B(b), 2));
        C(mid > 0 && mid < stops.Length - 1 && Math.Abs(R(rgbs[mid]) - B(rgbs[mid])) < 20 && Math.Abs(R(rgbs[mid]) - G(rgbs[mid])) < 20, "the middle is a grey at a mild temperature");
        C(Enumerable.Range(0, mid).All(i => B(rgbs[i]) > R(rgbs[i])) && Enumerable.Range(mid + 1, stops.Length - mid - 1).All(i => R(rgbs[i]) > B(rgbs[i])),
            "blue on the cold side, warm colours on the hot side");
        C(Enumerable.Range(0, mid).All(i => Dist(rgbs[i], rgbs[mid]) > Dist(rgbs[i + 1], rgbs[mid]) - 0.01)
          && Enumerable.Range(mid + 1, stops.Length - mid - 1).All(i => Dist(rgbs[i], rgbs[mid]) > Dist(rgbs[i - 1], rgbs[mid]) - 0.01),
            "each step away from the middle further from it, both ways");
        C(rgbs.All(c => SkinMath.Contrast(c, SkinMath.Raised) >= 3.0), "every stop at least 3:1 against a card");
        C(stops.Select((t, i) => WeatherChartMath.TempRgb(t) == rgbs[i]).All(x => x), "a stop's temperature is its colour");
        C(WeatherChartMath.TempRgb(-80f) == rgbs[0] && WeatherChartMath.TempRgb(90f) == rgbs[rgbs.Length - 1] && WeatherChartMath.TempRgb(float.NaN) == rgbs[0], "past the ends the end colours hold");
        C(WeatherChartMath.Blend(0x000000, 0xffffff, 0.5f) == 0x808080 && WeatherChartMath.Blend(0x102030, 0x405060, 0f) == 0x102030 && WeatherChartMath.Blend(0x102030, 0x405060, 2f) == 0x405060,
            "colours blend channel by channel");
        WeatherChartMath.TempStop(5f, out int si, out float sf);
        C(stops[si] <= 5f && stops[si + 1] > 5f && sf > 0f && sf < 1f, "a temperature between two stops blends them");
        C(WeatherChartMath.TexAt(WeatherChartMath.TexMin - 10f) == 0f && WeatherChartMath.TexAt(WeatherChartMath.TexMax + 10f) == 1f
          && Math.Abs(WeatherChartMath.TexAt((WeatherChartMath.TexMin + WeatherChartMath.TexMax) / 2f) - 0.5f) < 0.001f, "the scale's textures cover its span, clamped");
        foreach (var (name, c) in new[] { ("rain", WeatherChartMath.RainRgb), ("snow", WeatherChartMath.SnowRgb), ("storm", WeatherChartMath.StormRgb) })
            C(SkinMath.Contrast(c, SkinMath.Raised) >= 3.0, $"{name}'s colour at least 3:1 against a card");
        C(Dist(WeatherChartMath.RainRgb, WeatherChartMath.StormRgb) > 120 && Dist(WeatherChartMath.RainRgb, WeatherChartMath.SnowRgb) > 120
          && Dist(WeatherChartMath.StormRgb, WeatherChartMath.SnowRgb) > 120, "rain, snow and storm far apart");
        string kitText = Code("UI/UiKit.cs");
        int tokOpen = kitText.IndexOf("// ---------------- Tokens ----------------", StringComparison.Ordinal), tokShut = kitText.IndexOf("// ---------------- End of the tokens ----------------", StringComparison.Ordinal);
        string tokens = tokOpen > 0 && tokShut > tokOpen ? kitText.Substring(tokOpen, tokShut - tokOpen) : "";
        C(tokens.Contains("TempScale = Array.ConvertAll(WeatherChartMath.TempStopRgb") && tokens.Contains("WxRain = Hex(WeatherChartMath.RainRgb)"),
            "the scale and the weather's colours are tokens in UiKit's one block");
        C(!Regex.IsMatch(Regex.Replace(page, @"//[^\n]*", ""), @"new Color\("), "the page and its marks make no colour of their own");

        // The charts' ranges and ticks: whole steps with room, a quiet month still readable, clean in the player's unit.
        WeatherChartMath.Range(3f, 11f, 5f, 15f, out float ra, out float rb);
        C(ra <= 3f && rb >= 11f && rb - ra >= 15f && ra % 5f == 0f && rb % 5f == 0f, $"a range covers its temperatures in whole steps ({ra}..{rb})");
        WeatherChartMath.Range(float.NaN, 4f, 5f, 15f, out float na, out float nb);
        C(nb - na == 15f, "an unknown range is a plain one");
        C(WeatherChartMath.NiceStep(40f, 4) == 10f && WeatherChartMath.NiceStep(7f, 4) == 2f && WeatherChartMath.NiceStep(120f, 5) == 50f, "clean steps: 1, 2, 5, 10...");
        var tk = new float[16];
        int tn = WeatherChartMath.Ticks(-12f, 27f, 4, tk);
        C(tn == 4 && tk.Take(tn).SequenceEqual(new[] { -10f, 0f, 10f, 20f }), "ticks at a clean step inside the range");
        tn = WeatherChartMath.UnitTicks(-12f, 27f, 4, 1, tk);
        C(tn >= 3 && tk.Take(tn).All(c => Math.Abs(WeatherChartMath.ToUnit(c, 1) / 20f - Math.Round(WeatherChartMath.ToUnit(c, 1) / 20f)) < 0.001f),
            "in Fahrenheit the ticks fall on clean Fahrenheit numbers");
        C(Math.Abs(WeatherChartMath.ToUnit(100f, 1) - 212f) < 0.01f && Math.Abs(WeatherChartMath.FromUnit(32f, 1)) < 0.01f && Math.Abs(WeatherChartMath.ToUnit(0f, 2) - 273.15f) < 0.01f
          && Math.Abs(WeatherChartMath.FromUnit(WeatherChartMath.ToUnit(-7.5f, 2), 2) + 7.5f) < 0.01f, "the player's unit and back");
        C(WeatherChartMath.Place(0f, -10f, 10f, 100f, 0f) == 50f && WeatherChartMath.Place(99f, -10f, 10f, 100f, 0f) == 0f && WeatherChartMath.Place(1f, 5f, 5f, 7f, 9f) == 7f,
            "a value's place along a drawn span, clamped");
        C(WeatherChartMath.Diverge(4f, 8f) == 0.5f && WeatherChartMath.Diverge(-20f, 8f) == -1f && WeatherChartMath.Diverge(3f, 0f) == 0f, "a bar from its middle, at most its half each way");
        C(WeatherChartMath.AroundZero(new[] { -3.2f, 1f, float.NaN }, 2f) == 4f && WeatherChartMath.AroundZero(null, 2f) == 2f, "a range around zero that holds every value");

        // The day's light from the sun's glow every half hour.
        var glow = new float[WeatherChartMath.LightSamples];
        for (int i = 0; i < glow.Length; i++) glow[i] = i >= 12 && i < 36 ? 1f : i >= 10 && i < 38 ? 0.3f : 0f;
        var light = WeatherChartMath.LightOf(glow);
        C(light.rise == 12 && light.set == 35 && light.dawn == 10 && light.dusk == 37 && Math.Abs(light.hours - 12f) < 0.01f && !light.allDay,
            "daylight from six to six, twilight either side, twelve hours");
        C(WeatherChartMath.LightOf(Enumerable.Repeat(0.9f, WeatherChartMath.LightSamples).ToList()).allDay && WeatherChartMath.LightOf(new float[WeatherChartMath.LightSamples]).rise < 0,
            "the sun up all day, or not up at all");
        C(WeatherChartMath.HourOf(13) == 6.5f, "a half hour's place in the day");

        // The wind as the turbines feel it.
        C(WeatherChartMath.TurbineShare(0.75f) == 0.5f && WeatherChartMath.TurbineShare(3f) == 1f && WeatherChartMath.TurbineShare(-1f) == 0f, "the turbines' share of their most");
        C(WeatherChartMath.WindWord(0.1f) == "calm" && WeatherChartMath.WindWord(0.5f) == "light" && WeatherChartMath.WindWord(1f) == "fresh" && WeatherChartMath.WindWord(1.6f) == "strong",
            "the wind in a word");

        // A day's hours stacked: storm, then the rest of the rain, then snow, then fog, never more than the day.
        var stormy = Day(30, rain: 8, storm: 3);
        WeatherChartMath.Stack(stormy, out int st, out int rn, out int sn, out int fg);
        C(st == 3 && rn == 5 && sn == 0 && fg == 0, "a stormy wet day: the storm's hours out of the rain's");
        var mixed = Day(31, rain: 0, snow: 5, fog: 4, cover: 20);
        WeatherChartMath.Stack(mixed, out st, out rn, out sn, out fg);
        C(st == 0 && rn == 0 && sn == 5 && fg == 4, "snow and fog");
        var full = new WeatherDay { hours = 10, rain = 9, snow = 0, storm = 9, fog = 9 };
        WeatherChartMath.Stack(full, out st, out rn, out sn, out fg);
        C(st + rn + sn + fg <= 10 && st == 9 && rn == 0, "never more than the hours looked at");
        var dryStorm = new WeatherDay { hours = 24, storm = 4 };
        WeatherChartMath.Stack(dryStorm, out st, out rn, out _, out _);
        C(st == 4 && rn == 0, "a dry storm shows as its storm");

        // The year picture's strips: a day in, kept as a short line and back, ten years kept.
        var strips = new List<WeatherYearStrip>();
        foreach (var x in days) WeatherChartMath.Note(strips, x);
        var strip = WeatherChartMath.StripFor(strips, Y, false);
        C(strips.Count == 1 && strip != null && strip.Seen(15) && !strip.Seen(14) && strip.lo[25] == -6 && strip.hi[25] == 1 && WeatherChartMath.WordOf(strip.word[25]) == "snow"
          && WeatherChartMath.WordOf(strip.word[26]) == "storm", "each finished day into its year's strip: low, high and its weather");
        WeatherChartMath.NoteDisaster(strips, Y, 30, "quake");
        WeatherChartMath.NoteDisaster(strips, Y, 31, "nonsense");
        C(strip!.disasters.Count == 1 && strip.disasters[0] == ("quake", 30), "a disaster kept by its day; no kind that isn't one");
        var back2 = WeatherYearStrip.Unpack(strip.Pack());
        C(back2 != null && back2.year == Y && Enumerable.Range(0, WeatherMath.YearDays).All(i => back2.Seen(i) == strip.Seen(i) && (!strip.Seen(i) || back2.lo[i] == strip.lo[i] && back2.hi[i] == strip.hi[i]
          && back2.word[i] == strip.word[i])) && back2.disasters.SequenceEqual(strip.disasters), "a strip kept as a short line reads back the same");
        C(WeatherYearStrip.Unpack("garbage") == null && WeatherYearStrip.Unpack("5502|1:2|dd") == null && WeatherYearStrip.Unpack(null) == null, "a damaged line is let go");
        for (int yy = 5490; yy < 5503; yy++) WeatherChartMath.StripFor(strips, yy, true);
        C(strips.Count == WeatherChartMath.StripYears && strips.First().year == 5502 - WeatherChartMath.StripYears + 1 && strips.Last().year == 5502
          && WeatherChartMath.StripFor(strips, 5480, true) == null, $"the newest {WeatherChartMath.StripYears} years kept, an older one not made");
        C(WeatherChartMath.Growing(strip, 15) && !WeatherChartMath.Growing(strip, 25) && !WeatherChartMath.Growing(strip, 5), "a day warm enough for crops by its mean");
        WeatherChartMath.Counts(strip, out int seenDays, out int growDays, out int wetDays, out int snowDays);
        C(seenDays == 30 && wetDays == 5 && snowDays == 1 && growDays == 29, "a strip's days seen, warm enough, wet and snowy");
        C(float.IsNaN(WeatherChartMath.TwelfthMean(strip, 0)) && Math.Abs(WeatherChartMath.TwelfthMean(strip, 3) - 13f) < 0.01f, "every five days' mean, none with too few seen");
        foreach (char ch in "dmrstf") C(WeatherChartMath.LetterOf(WeatherChartMath.WordOf(ch)) == ch, $"the day's letter {ch} and its word");
        C(WeatherChartMath.LetterOf("nonsense") == WeatherChartMath.Unseen && WeatherChartMath.WordOf('x') == null, "no letter for no word");

        // The year picture's columns: a day's place and back, the gaps between the quadrums empty.
        float cellW = WeatherChartMath.CellFor(600f, 16f);
        C(cellW <= 16f && WeatherChartMath.StripWidth(cellW) <= 600.01f && WeatherChartMath.CellFor(5000f, 16f) == 16f, "sixty columns and the gaps fit the width, no cell wider than asked");
        C(Enumerable.Range(0, WeatherMath.YearDays).All(doy => WeatherChartMath.DayAt(WeatherChartMath.ColumnX(doy, 40f, cellW) + cellW / 2f, 40f, cellW) == doy),
            "every day's column leads back to its day");
        C(WeatherChartMath.DayAt(WeatherChartMath.ColumnX(14, 40f, cellW) + cellW * 1.1f, 40f, cellW) == -1 && WeatherChartMath.DayAt(10f, 40f, cellW) == -1,
            "the gap after a quadrum and the space before the picture are no day");
        C(WeatherChartMath.ColumnX(15, 0f, 10f) - WeatherChartMath.ColumnX(14, 0f, 10f) > 10f, "a gap before each quadrum");
        var twelfths = Enumerable.Range(0, 12).Select(t => (float)t).ToList();
        C(Math.Abs(WeatherChartMath.UsualOn(twelfths, WeatherChartMath.TwelfthMiddle(4)) - 4f) < 0.01f && Math.Abs(WeatherChartMath.UsualOn(twelfths, 60f + 2.5f) - 0f) < 0.01f
          && Math.Abs(WeatherChartMath.UsualOn(twelfths, 0f) - 5.5f) < 0.01f, "the usual between the twelfths' middles, round the year's end");

        // What the weather means now: the chips' rules.
        List<WeatherEffectKind> Kinds(WeatherEffectsInput e) => WeatherChartMath.Effects(e).Select(x => x.kind).ToList();
        var mild = new WeatherEffectsInput { temp = 20f, fields = true, cropFactor = 1f };
        C(Kinds(mild).SequenceEqual(new[] { WeatherEffectKind.CropsGrow }) && WeatherChartMath.Effects(mild)[0].level == WeatherEffectLevel.Good, "a mild day: the crops grow, nothing else");
        C(Kinds(new WeatherEffectsInput { temp = 20f, fields = false }).Count == 0, "no fields, no word on the crops");
        C(Kinds(new WeatherEffectsInput { temp = 3f, fields = true, cropFactor = 0.5f }).SequenceEqual(new[] { WeatherEffectKind.CropsSlow }), "a cool day: the crops grow slowly");
        C(Kinds(new WeatherEffectsInput { temp = -4f, fields = true, cropFactor = 0f }).SequenceEqual(new[] { WeatherEffectKind.CropsCold }), "below their least, too cold to grow");
        C(Kinds(new WeatherEffectsInput { temp = 60f, fields = true, cropFactor = 0f }).SequenceEqual(new[] { WeatherEffectKind.CropsHot }), "above their most, too hot");
        var frost = WeatherChartMath.Effects(new WeatherEffectsInput { temp = -12f, fields = true, cropFactor = 0f });
        C(frost.Count == 1 && frost[0].kind == WeatherEffectKind.Frost && frost[0].level == WeatherEffectLevel.Danger && WeatherChartMath.KeyOf(frost[0]) == "Frost",
            "a frost that strips plants, harm to the fields (the game's leafless offset)");
        C(WeatherChartMath.KeyOf(WeatherChartMath.Effects(new WeatherEffectsInput { temp = -20f })[0]) == "FrostAll"
          && WeatherChartMath.Effects(new WeatherEffectsInput { temp = -20f })[0].level == WeatherEffectLevel.Soon, "a hard frost kills every crop; without fields it is a warning");
        var storm2 = WeatherChartMath.Effects(new WeatherEffectsInput
        {
            temp = 8f, rainRate = 1f, mood = true, moodOffset = -3f, accuracy = 0.8f, moveFactor = 0.9f, tooCold = 2, solar = true, skyGlow = 0.2f, turbines = true, wind = 1.6f,
            conditions = new List<string> { "ColdSnap" }, disasters = new List<string> { "hail" }
        });
        C(storm2.First().level == WeatherEffectLevel.Danger && storm2.Last().level == WeatherEffectLevel.Good
          && storm2.Zip(storm2.Skip(1), (a, b) => a.level <= b.level).All(x => x), "worst first");
        C(storm2.Any(x => x.kind == WeatherEffectKind.TooCold && x.value == 2f && x.level == WeatherEffectLevel.Danger) && storm2.Any(x => x.kind == WeatherEffectKind.Disaster && x.what == "hail")
          && storm2.Any(x => x.kind == WeatherEffectKind.Condition && x.what == "ColdSnap" && x.level == WeatherEffectLevel.Soon), "people too cold as dressed, hail, a cold snap");
        C(storm2.Any(x => x.kind == WeatherEffectKind.Mood && x.level == WeatherEffectLevel.Soon) && storm2.Any(x => x.kind == WeatherEffectKind.Aim && Math.Abs(x.value - 0.8f) < 0.001f)
          && storm2.Any(x => x.kind == WeatherEffectKind.SlowWalk && WeatherChartMath.KeyOf(x) == "SlowWalk") && storm2.Any(x => x.kind == WeatherEffectKind.FiresOut && WeatherChartMath.KeyOf(x) == "FiresOut"),
            "the rain's mood, shooting harder, walking slower, fires put out");
        C(storm2.Any(x => x.kind == WeatherEffectKind.Solar && WeatherChartMath.KeyOf(x) == "SolarLittle") && storm2.Any(x => x.kind == WeatherEffectKind.Wind && WeatherChartMath.KeyOf(x) == "WindFull"),
            "solar panels give little under the clouds, the turbines turn at their most in the wind");
        C(Kinds(new WeatherEffectsInput { temp = 0f, rainRate = 1f, snowRate = 0.5f }).Contains(WeatherEffectKind.FiresOut)
          && WeatherChartMath.KeyOf(WeatherChartMath.Effects(new WeatherEffectsInput { temp = 0f, rainRate = 1f, snowRate = 0.5f }).First(x => x.kind == WeatherEffectKind.FiresOut)) == "FiresOutSnow",
            "snow puts out fires too (the game's snows have a rain rate)");
        C(WeatherChartMath.KeyOf(WeatherChartMath.Effects(new WeatherEffectsInput { temp = 0f, snowWalkTicks = 4 }).First(x => x.kind == WeatherEffectKind.SlowWalk)) == "SlowWalkSnow",
            "snow lying slows walking");
        C(Kinds(new WeatherEffectsInput { temp = 10f, solar = true, skyGlow = 0.5f }).Contains(WeatherEffectKind.Solar)
          && WeatherChartMath.Effects(new WeatherEffectsInput { temp = 10f, solar = true, skyGlow = 0.5f })[0].level == WeatherEffectLevel.Neutral, "solar panels dimmed");
        C(Kinds(new WeatherEffectsInput { temp = 10f }).Count == 0 && WeatherChartMath.Effects(null).Count == 0, "nothing to say, no chip");

        // ================= What is newly kept, and old saves =================

        var r2 = new WeatherRecords();
        var spell = new List<WeatherDay>();
        for (int i = 0; i < 3; i++) spell.Add(Day(i, rain: 6));
        foreach (var x in spell.Select((d, i) => spell.Take(i + 1).ToList())) WeatherMath.SpellRecord(r2, x);
        C(r2.longestWet == 3 && r2.wetDay == D(Y, 2), "the longest rain keeps the day it reached its length");
        var dryDays = new List<WeatherDay>();
        for (int i = 0; i < 5; i++) dryDays.Add(Day(i));
        WeatherMath.SpellRecord(r2, dryDays);
        C(r2.longestDry == 5 && r2.dryDay == D(Y, 4), "the longest dry spell too");
        var back = WeatherMath.UnpackRecords(WeatherMath.Pack(r2));
        C(back != null && back.wetDay == r2.wetDay && back.dryDay == r2.dryDay && back.longestWet == 3, "kept in the record's short line");
        var old = WeatherMath.UnpackRecords("16.7,55,330003,330008,3,8,330000,0,0");
        C(old != null && old.wetDay == -1 && old.dryDay == -1 && old.longestDry == 8, "an older save's line loads, the days unknown");
        string three = AfterStormMath.Count(AfterStormMath.Count(AfterStormMath.Count("", 5500, "quake", 3), 5501, "quake", 3), 5502, "flood", 3);
        C(AfterStormMath.CountsFor(three, 5500).Count == 1 && AfterStormMath.Count(three, 5503, "hail", 3).Split('|').Length == 3
          && AfterStormMath.CountsFor(AfterStormMath.Count(three, 5503, "hail", 3), 5500).Count == 0, "three years of disasters kept, the oldest let go");
        string two = AfterStormMath.Count(AfterStormMath.Count("", 5, "quake"), 7, "hail");
        C(AfterStormMath.CountsFor(two, 5).Count == 0, "the default still keeps two (as the annals had it)");
        string lasts = AfterStormMath.Last(AfterStormMath.Last("", "flood", 10, "Ann;a@b"), "quake", 12, "Bo");
        lasts = AfterStormMath.Last(lasts, "flood", 20, "Cy");
        var lastList = AfterStormMath.UnpackLast(lasts);
        C(lastList.Count == 2 && lastList[0].kind == "quake" && lastList.Single(x => x.kind == "flood").leader == "Cy" && lastList.Single(x => x.kind == "flood").day == 20,
            "the last party of each kind takes the place of the one before");
        C(AfterStormMath.UnpackLast(AfterStormMath.Last("", "hail", 3, "Ann;a@b")).Single().leader == "Ann a b", "a name with the line's separators is kept safely");
        C(AfterStormMath.UnpackLast("nonsense;quake@x@Bo;hail@4").Count == 0, "a damaged line reads as nothing");
        string book = Code("Weather/WeatherBook.cs");
        C(book.Contains("Scribe_Values.Look(ref parties, \"parties\", \"\");") && book.Contains("Scribe_Values.Look(ref lastParties, \"lastParties\", \"\");")
          && book.Contains("parties ??= \"\";") && book.Contains("lastParties ??= \"\";"), "the parties kept as short lines, an old save's empty");
        C(book.Contains("AfterStormMath.Count(disasters, year, kind, AfterStormMath.KeptYears)"), "the disasters kept three years");
        C(Code("Weather/AfterStorm.cs").Contains("WeatherBook.Of(p.map)?.PartyDone(kind, lead.LabelShort);"), "a party that did its work is kept for the page");
        C(!Regex.IsMatch(book + math, @"Scribe_Collections\.Look\(ref (parties|lastParties)"), "the parties kept as short lines, not a collection");
        C(book.Contains("Scribe_Collections.Look(ref yearDays, \"yearDays\", LookMode.Value);") && book.Contains("yearDays = stripList.Select(s => s.Pack()).ToList();")
          && book.Contains("WeatherChartMath.Note(stripList, d);") && book.Contains("WeatherChartMath.NoteDisaster(stripList, year, GenLocalDate.DayOfYear(map), kind);"),
            "the year picture's days kept, a short line a year, each finished day and each disaster's day noted");
        C(book.Contains("foreach (var d in dayList)") && book.Contains("WeatherChartMath.StripFor(stripList, d.year, false)?.Seen(d.dayOfYear)"),
            "an older save's month of days goes into the year picture at once");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"Weather/WeatherBook.cs:yearDays\""), "the year picture's lines have a model in the save estimate");

        // ================= What the colony knows, and only that =================

        // No god behind the weather, no forecast the game holds, no hidden character of the land's climate.
        var gods = XDocument.Load(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Gods.xml")).Root!.Elements("ColonyCouncil.GodDef")
            .Select(e => e.Element("label")?.Value).Where(s => !string.IsNullOrEmpty(s)).ToList();
        C(gods.Count >= 10, "found the gods' names (" + gods.Count + ")");
        var forbiddenGod = new Regex(@"\{GOD\}|\bgods?\b|\bdivine\b|\b(" + string.Join("|", gods.Select(Regex.Escape)) + @"|Mog)\b", RegexOptions.IgnoreCase);
        var countdown = new Regex(@"\b(days left|hours left|left until|in \d+ days|in \{\d\} days|\{\d\} days left|by nightfall|until it ends|ends in|remaining)\b", RegexOptions.IgnoreCase);
        var mine = keyed.Where(kv => kv.Key.StartsWith("CC_WPage_") || kv.Key == "CC_Tab_Weather").ToDictionary(kv => kv.Key, kv => kv.Value);
        C(mine.Count >= 100, "found the page's words (" + mine.Count + ")");
        foreach (var kv in mine)
        {
            C(!forbiddenGod.IsMatch(kv.Value), kv.Key + ": no god named");
            C(!countdown.IsMatch(kv.Value), kv.Key + ": no countdown");
            C(kv.Value.IndexOf('—') < 0 && kv.Value.IndexOf('–') < 0 && !kv.Value.Contains("!"), kv.Key + ": no dashes or exclamation marks");
            C(!Regex.IsMatch(kv.Value, @"\b(thee|thou|hath|doth|ye|lo|behold|yonder|verily|alas)\b", RegexOptions.IgnoreCase), kv.Key + ": plain words, no old turns");
            // A sentence for a line ends with a full stop; a word on a button or a heading has none.
            C(!kv.Value.EndsWith(" ") && !kv.Value.StartsWith(" "), kv.Key + ": no loose spaces");
        }
        C(!Regex.IsMatch(page + math, @"\b(Gods?|SeasonGods|GodLore|GodDef|Belief|SignOfGods|RareGod)\b"), "the page's code reads nothing of the gods");
        C(!Regex.IsMatch(page + math, @"\b(Foreseen|Held|SeasonNow|SeasonAt|YearNow|DriftNow|ExtremeNow|ClimateDrift|weatherDecider|SeasonOf)\b"),
            "the page reads nothing the colony couldn't know: no forecast held, no season's character, no drift");
        C(page.Contains("WeatherDynamics.ForecastLine(book)") && page.Contains("LandClimate.SaidLine(map, book)"), "what its weather reader said shows as their word");
        C(page.Contains("Conditions = { \"HeatWave\", \"ColdSnap\", \"VolcanicWinter\", \"ToxicFallout\" }"), "the game's conditions shown are only the weather's, never another (a god's presence among them)");

        // Every key the page asks for is there, and every word of the page's file is asked for.
        var asked = new HashSet<string>(Regex.Matches(page, "\"(CC_WPage_[A-Za-z0-9_]+)\"").Cast<Match>().Select(x => x.Groups[1].Value).Where(k => !k.EndsWith("_")));
        foreach (var w in new[] { "storm", "snow", "rain", "fog", "some", "dry" }) asked.Add("CC_WPage_Day_" + w);
        foreach (var k in AfterStormMath.Kinds)
        {
            asked.Add("CC_WPage_On_" + k);
            asked.Add("CC_WPage_Dis_Name_" + k);
            asked.Add("CC_WPage_After_" + k);
            asked.Add("CC_WPage_Fx_Disaster_" + k);
        }
        foreach (var w in new[] { "rain", "snow", "storm", "fog", "dry", "frozen" }) asked.Add("CC_WPage_Cnt_" + w);
        foreach (var w in new[] { "warmer", "colder", "usual" }) asked.Add("CC_WPage_Delta_" + w);
        foreach (var c in new[] { "HeatWave", "ColdSnap", "VolcanicWinter", "ToxicFallout" }) asked.Add("CC_WPage_FxTip_" + c);
        // Every chip's words, by the keys its rules give (WeatherChartMath.KeyOf), from every way each chip can read.
        foreach (var fx in new[]
                 {
                     new WeatherEffectsInput { temp = -30f, fields = true }, new WeatherEffectsInput { temp = -12f, fields = true }, new WeatherEffectsInput { temp = 20f, fields = true },
                     new WeatherEffectsInput { temp = 3f, fields = true, cropFactor = 0.4f }, new WeatherEffectsInput { temp = -3f, fields = true, cropFactor = 0f },
                     new WeatherEffectsInput { temp = 60f, fields = true, cropFactor = 0f },
                     new WeatherEffectsInput { temp = 10f, tooCold = 1, tooHot = 1, snowWalkTicks = 4, rainRate = 1f, solar = true, skyGlow = 1f, turbines = true, wind = 2f },
                     new WeatherEffectsInput { temp = 10f, moveFactor = 0.5f, rainRate = 1f, snowRate = 1f, solar = true, skyGlow = 0.5f, turbines = true, wind = 0.6f, accuracy = 0.5f, mood = true },
                     new WeatherEffectsInput { temp = 10f, solar = true, skyGlow = 0f, turbines = true, wind = 0f }
                 }.SelectMany(WeatherChartMath.Effects))
        {
            string key = WeatherChartMath.KeyOf(fx);
            if (fx.kind == WeatherEffectKind.Condition || fx.kind == WeatherEffectKind.Disaster) continue;
            asked.Add("CC_WPage_Fx_" + key);
            if (fx.kind != WeatherEffectKind.Frost && fx.kind != WeatherEffectKind.Solar && fx.kind != WeatherEffectKind.Wind && fx.kind != WeatherEffectKind.Mood && fx.kind != WeatherEffectKind.Aim)
                asked.Add("CC_WPage_FxTip_" + key);
        }
        foreach (var c in new[] { "None", "Dusting", "Thin", "Medium", "Thick" }) asked.Add("CC_WPage_Snow_" + c);
        foreach (var w in new[] { "calm", "light", "fresh", "strong" }) asked.Add("CC_WPage_Wind_" + w);
        for (int i = 0; i < 3; i++)
        {
            asked.Add("CC_WPage_Spark_" + i);
            asked.Add("CC_WPage_Twelfth_" + i);
        }
        foreach (var h in new[] { "rain", "snow", "storm", "fog" })
        {
            asked.Add("CC_WPage_Hours_" + h);
            asked.Add("CC_WPage_Hours_" + h + "_One");
        }
        foreach (var w in new[] { "warmer", "colder", "usual" })
        {
            asked.Add("CC_WPage_SeasonMean_" + w);
            asked.Add("CC_WPage_VsSoFar_" + w);
        }
        foreach (var c in new[] { "Colder", "Warmer", "Wetter", "Drier", "Stormier", "Same", "None" }) asked.Add("CC_WPage_Vs_" + c);
        foreach (var k in new[] { "CC_WPage_SpellWetGoing", "CC_WPage_SpellDryGoing", "CC_WPage_Clim_WinterColder", "CC_WPage_Clim_WinterMilder", "CC_WPage_Clim_SummerCooler", "CC_WPage_Clim_SummerHotter" })
            asked.Add(k);
        foreach (var k in new[] { "Snow_None" }) asked.Add("CC_WPage_" + k);
        foreach (var k in asked) C(mine.ContainsKey(k), "the word " + k + " is there");
        foreach (var k in mine.Keys.Where(k => k != "CC_Tab_Weather")) C(asked.Contains(k), "the word " + k + " is used");

        // ================= Built at most once a second, nothing per tick =================

        C(page.Contains("Time.realtimeSinceStartup - builtAt > 1f") && page.Contains("builtView != ColonyView.Version"), "the model is built at most once a second, and again when the colony in view changes");
        C(!Regex.IsMatch(page, @"\b(Tick|MapComponentTick|Sched\.)\b"), "nothing of it runs on the clock");
        C(page.Contains("Homes.IsHome(cur) ? cur : Homes.Seat"), "the colony in view's home, else the seat");
        C(page.Contains("builtPick != picked") && page.Contains("Homes.All.Where(WeatherBook.HasWeather)") && page.Contains("UiKit.FilterChip("),
            "with more than one home, a chip for each picks the home shown, built again at once");
        C(page.Contains("WeatherBook.HasWeather(map)") && page.Contains("CC_WPage_NoWeather"), "a home with no weather of its own says so");
        C(Regex.Matches(charts, @"new Texture2D\(").Count == 2 && charts.Contains("tempV ??= TempTexture(true)") && charts.Contains("tempH ??= TempTexture(false)") && charts.Contains("hatch ??= Hatch()"),
            "the scale's textures and the hatch are made once");
        C(!Regex.IsMatch(Code("UI/WeatherPage.cs"), @"new Texture2D\("), "the page makes no texture");
        C(page.Contains("if (Event.current.type == EventType.Repaint)") && charts.Contains("private static bool Painting => Event.current.type == EventType.Repaint;"),
            "the charts' marks are drawn only when the frame is painted");
        C(page.Contains("tipModel != m || tipRow != hoverRow || tipDay != hoverDay") && page.Contains("InSight("),
            "a day of the year picture says itself only when hovered, and only what is in sight is drawn");
        C(Code("UI/WeatherPage.cs").Contains("SafeTemperatureRange()") && Code("UI/WeatherPage.cs").Contains("PlantUtility.GrowthRateFactorFor_Temperature(crop, outside)")
          && Code("UI/WeatherPage.cs").Contains("CompPowerPlantSolar") && Code("UI/WeatherPage.cs").Contains("CompPowerPlantWind"),
            "the chips read the game's own measures: people's safe temperatures as dressed, the crop's growth, the colony's panels and turbines");
        return n;
    }
}
