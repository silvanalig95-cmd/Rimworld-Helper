using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The weather page (the player, 3 December 2026: "a dedicated weather page with everything my colony knows about the
/// weather, with the history, stats etc"; Source/ColonyCouncil/UI/WeatherPage.cs, its model Weather/WeatherPageMath.cs):
/// a mode of the council window's Colony view, reached from the Overview's weather card, a page key, the search, the view's
/// tooltip, the council button's words and the Almanac; its model from a sample weather record (the month, its spells, the
/// seasons against the usual and the year before with the first snow, the records with their days, the disasters by year
/// with the work parties after them, the land's record over the years); what is newly kept (the days of the longest spells,
/// three years of disasters, the parties) and old saves; plain words, no god named, no countdowns, nothing the colony
/// couldn't know, built at most once a second.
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
        string page = Code("UI/WeatherPage.cs"), math = Code("Weather/WeatherPageMath.cs");

        // ================= The page exists and is easy to find =================

        C(PagesMath.PagesIn(RimfolkWindow.Council, "Colony").SequenceEqual(new[] { "Overview", "Calendar", "Chronicle", "Weather" }),
            "the Colony view's modes: overview, calendar, chronicle, weather");
        C(PagesMath.ModesOf(RimfolkWindow.Council, "Colony").Count <= PagesMath.MaxModes, "the Colony view keeps to five modes at most");
        C(PagesMath.Resolve("Weather") == "Weather" && PagesMath.Resolve("weather") == "Weather" && PagesMath.WindowOf("Weather") == RimfolkWindow.Council
          && PagesMath.SectionOf("Weather") == "Colony", "\"Weather\" is an address: the council window, the Colony view");
        C(PagesMath.ArticleOf("Weather") == "Council_Alm_C_Weather", "its \"?\" opens the Almanac's weather page");
        C(Code("UI/MainTabWindow_Council.cs").Contains("case \"Weather\": WeatherPage.Draw(content); break;")
          && Code("UI/MainTabWindow_Council.cs").Contains("case \"Weather\": return WeatherPage.Icon"), "the council window draws it, with its own icon");
        C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Icons", "Weather.png")) && page.Contains("\"ColonyCouncil/Icons/Weather\"")
          && File.ReadAllText(Path.Combine(root, "Tools", "make_icons.py")).Contains("(\"Weather\", g_weather)"), "its icon is drawn by the icon script and loaded by name");
        string overview = Code("UI/OverviewPanel.cs");
        C(overview.Contains("m.weather, \"CC_Overview_Weather\".Translate(), \"Weather\"") && overview.Contains("m.weather.Count > 0 || m.hasWeather"),
            "the Overview's weather card opens it, and shows on every home with weather of its own");
        var keyPages = Regex.Match(Code("UI/CouncilKeys.cs"), @"Pages = \{([^}]*)\}").Groups[1].Value.Split(',').Select(s => s.Trim().Trim('"')).ToList();
        C(keyPages.Contains("Weather") && keyPages.Last() == "Weather", "a page key of its own, added at the end");
        var bindings = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Council_KeyBindings.xml")).Root!.Elements("KeyBindingDef")
            .FirstOrDefault(e => e.Element("defName")?.Value == "Council_Key_Weather");
        C(bindings != null && bindings.Element("defaultKeyCodeA") == null, "its key binding, with no key until the player picks one");
        C(Code("UI/Search.cs").Contains("PagesMath.ViewsOf(w)") && Code("UI/Search.cs").Contains("PagesMath.ModesOf(w, view)"), "the search lists it with every view's modes");

        string keyedAll = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        var keyed = Regex.Matches(keyedAll, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>()
            .GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.First().Groups[2].Value);
        C(keyed.TryGetValue("CC_Tab_Weather", out var tab) && tab == "Weather", "its name on the mode's button");
        C(keyed.TryGetValue("CC_View_Tip_Colony", out var viewTip) && viewTip.Contains("weather"), "the Colony view's tooltip names it");
        var misc = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Council_Misc.xml")).Root!.Elements("MainButtonDef")
            .FirstOrDefault(e => e.Element("defName")?.Value == "Council_MainButton");
        C(misc?.Element("description")?.Value.Contains("the weather the colony has recorded") == true, "the council button's words name it");
        var almanac = Directory.GetFiles(Path.Combine(root, "Defs", "AlmanacArticleDefs"), "*.xml").Select(f => XDocument.Load(f).Root!).SelectMany(r => r.Elements()).ToList();
        XElement Article(string name) => almanac.FirstOrDefault(e => e.Element("defName")?.Value == name);
        var weatherArticle = Article("Council_Alm_C_Weather");
        C(weatherArticle != null && weatherArticle.Element("description")!.Value.Contains("Weather page of the council window's Colony view")
          && weatherArticle.Element("tip")!.Value.Contains("Weather page"), "the Almanac's weather page says where it is");
        C(Article("Council_Alm_StartHere")?.ToString().Contains("Colony (the overview, the calendar, the chronicle, the weather)") == true
          || almanac.Any(e => e.ToString().Contains("Colony (the overview, the calendar, the chronicle, the weather)")), "the Almanac's guide to the windows names it");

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
        C(!Regex.IsMatch(book + math, @"Scribe_Collections\.Look\(ref (parties|lastParties)"), "nothing new saved as a collection");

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
        foreach (var k in asked) C(mine.ContainsKey(k), "the word " + k + " is there");
        foreach (var k in mine.Keys.Where(k => k != "CC_Tab_Weather")) C(asked.Contains(k), "the word " + k + " is used");

        // ================= Built at most once a second, nothing per tick =================

        C(page.Contains("Time.realtimeSinceStartup - builtAt > 1f") && page.Contains("builtView != ColonyView.Version"), "the model is built at most once a second, and again when the colony in view changes");
        C(!Regex.IsMatch(page, @"\b(Tick|MapComponentTick|Sched\.)\b"), "nothing of it runs on the clock");
        C(page.Contains("Homes.IsHome(cur) ? cur : Homes.Seat"), "the colony in view's home, else the seat");
        C(page.Contains("WeatherBook.HasWeather(map)") && page.Contains("CC_WPage_NoWeather"), "a home with no weather of its own says so");
        return n;
    }
}
