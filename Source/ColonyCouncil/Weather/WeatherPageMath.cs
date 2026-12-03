using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>What the weather page reads from a home's weather record (Weather/WeatherBook.cs), as plain values.</summary>
    public sealed class WeatherPageInput
    {
        /// <summary>The finished days kept (a month, oldest first), and today so far (null before the first look).</summary>
        public List<WeatherDay> days = new List<WeatherDay>();
        public WeatherDay today;
        /// <summary>The finished seasons kept (three years, oldest first), and the season going on (null before the first look).</summary>
        public List<WeatherQuarter> quarters = new List<WeatherQuarter>();
        public WeatherQuarter current;
        public WeatherRecords records = new WeatherRecords();
        /// <summary>The disasters and the work parties after them by year ("year:kind=n|..."), and the last party of each kind ("kind@day@name;...").</summary>
        public string disasters = "", parties = "", lastParties = "";
        /// <summary>The local year now.</summary>
        public int year;
        /// <summary>The year of the last first snow, and its day of the year (-1 when it wasn't watched long enough before).</summary>
        public int firstSnowYear = -1, firstSnowDoy = -1;
        /// <summary>The land's record: one short line a year (ClimateYear.Pack), as the land's climate keeps it.</summary>
        public List<string> climateYears = new List<string>();
        /// <summary>The disasters going on at the record's last look (AfterStormMath's kinds).</summary>
        public List<string> disastersNow = new List<string>();
    }

    /// <summary>A run of days in the month: rain on each of them, or nothing falling.</summary>
    public sealed class WeatherSpell
    {
        public bool wet;
        /// <summary>Its first and last day (WeatherDay.day), and how many days.</summary>
        public int from, to, days;
        /// <summary>It runs on into today.</summary>
        public bool going;
    }

    /// <summary>One season as the page shows it: against the land's usual and against the same season a year before.</summary>
    public sealed class WeatherSeasonRow
    {
        public WeatherQuarter q;
        /// <summary>The season going on, so far.</summary>
        public bool now;
        /// <summary>How much warmer than usual here it was (°C, colder below 0); only with <see cref="hasUsual"/>.</summary>
        public float vsUsual;
        public bool hasUsual;
        /// <summary>The same season a year before, and how this one compares (WeatherMath.Compare), with its mean's difference.</summary>
        public WeatherQuarter before;
        public WeatherChange change;
        public float by, meanVsBefore;
        /// <summary>The name it is remembered by, as a kind (WeatherMath.NameOf), or null.</summary>
        public string name;
    }

    /// <summary>One year of the seasons kept: its seasons newest first, and its first snow.</summary>
    public sealed class WeatherYearRow
    {
        public int year;
        public List<WeatherSeasonRow> seasons = new List<WeatherSeasonRow>();
        /// <summary>The day of the year the first snow came (0 to 59), or -1.</summary>
        public int firstSnow = -1;
        /// <summary>A year gone by whose seasons the record saw for <see cref="WeatherPageMath.SnowSeenDays"/> days or more, with no snow in any of them.</summary>
        public bool noSnow;
    }

    /// <summary>One of the four records: the coldest, the hottest, the longest rain, the longest dry spell.</summary>
    public sealed class WeatherRecordRow
    {
        public WeatherRecordKind kind;
        public float temp;
        public int days;
        /// <summary>The day it was set (WeatherDay.day), or -1 when it was set before the day was kept.</summary>
        public int day = -1;
        /// <summary>A spell that holds the record and runs on into today.</summary>
        public bool going;
    }

    /// <summary>One kind of disaster over the years kept, with the work parties after it.</summary>
    public sealed class WeatherDisasterRow
    {
        public string kind;
        /// <summary>The years kept, oldest first, and how many came and how many work parties did their work in each.</summary>
        public int[] years, counts, parties;
        public int total, partiesTotal;
        /// <summary>Going on now.</summary>
        public bool now;
        /// <summary>The last work party: who led it and the day (WeatherDay.day), or null and -1.</summary>
        public string lastLeader;
        public int lastDay = -1;
    }

    /// <summary>Everything the weather page shows, worked out from the record (WeatherPageMath.Build).</summary>
    public sealed class WeatherPageModel
    {
        // Now.
        public WeatherDay today;
        /// <summary>Days running of rain, of nothing falling and of snow, today in (WeatherMath.RunsWithToday).</summary>
        public int wetRun, dryRun, snowRun;
        /// <summary>Snow lies on most of the open land today.</summary>
        public bool snowLies;

        // The month.
        /// <summary>The days kept and today, oldest first.</summary>
        public List<WeatherDay> month = new List<WeatherDay>();
        /// <summary>Of the finished days: with rain, with snow, with a storm, with fog, with nothing falling, below freezing all day.</summary>
        public int finished, wet, snow, storm, fog, dry, frozen;
        /// <summary>The coldest and the warmest day of the month (by their low and high), or null.</summary>
        public WeatherDay coldDay, warmDay;
        /// <summary>The wet spells (two days or more) and dry spells (four days or more) of the month, newest first.</summary>
        public List<WeatherSpell> spells = new List<WeatherSpell>();

        // The seasons, by year, newest first.
        public List<WeatherYearRow> years = new List<WeatherYearRow>();

        // Records.
        public List<WeatherRecordRow> records = new List<WeatherRecordRow>();
        /// <summary>The first day the record looked at (WeatherDay.day), or -1.</summary>
        public int since = -1;

        // Disasters.
        public List<WeatherDisasterRow> disasters = new List<WeatherDisasterRow>();

        // The climate over the years.
        /// <summary>The land's record, newest first.</summary>
        public List<ClimateYear> climate = new List<ClimateYear>();
        /// <summary>What the record shows since the colony came (ClimateMath.Trends), strongest first.</summary>
        public List<(TrendKind kind, float by)> trends = new List<(TrendKind, float)>();
        /// <summary>The last few years' winters and summers against the land's usual (°C, on average), and how many years that is (0 for none).</summary>
        public float recentWinter, recentSummer;
        public int recentYears;
    }

    /// <summary>
    /// The weather page's model (UI/WeatherPage.cs: the region window's Weather view): everything the colony's own weather record holds about
    /// one home, put in the page's order. Now: today so far and the spells running; the month day by day, with its counts,
    /// its coldest and warmest day and its wet and dry spells; the seasons kept, each against the land's usual and the same
    /// season a year before, with their names, grouped by year with the year's first snow; the four records with when they
    /// were set; the disasters by year with the work parties after them; the land's record over the years with what it
    /// shows. Only what the colony recorded since it came: nothing of the game's own forecast or the climate's hidden
    /// character. Pure, with no game types, so Tools/Tests checks it.
    /// </summary>
    public static class WeatherPageMath
    {
        /// <summary>A wet spell is this many days of rain running or more, a dry spell this many days with nothing falling.</summary>
        public const int WetSpellDays = 2, DrySpellDays = 4;

        /// <summary>A season's mean this close to the land's usual (°C) reads as usual.</summary>
        public const float AboutUsual = 1f;

        /// <summary>The last years' winters or summers this far from the land's usual on average (°C) are worth a line.</summary>
        public const float RecentWorth = 1f;

        /// <summary>The years the last winters and summers are read over.</summary>
        public const int RecentYears = 3;

        /// <summary>The record has seen at least this many days of a year's snowy half before "no snow fell" is said of it.</summary>
        public const int SnowSeenDays = 30;

        public static WeatherPageModel Build(WeatherPageInput input)
        {
            var m = new WeatherPageModel();
            if (input == null) return m;
            var days = (input.days ?? new List<WeatherDay>()).Where(d => d != null && d.Counted).OrderBy(d => d.day).ToList();
            var today = input.today != null && input.today.Counted ? input.today : null;
            m.today = today;

            // Now: the runs with today in, the snow lying.
            WeatherMath.RunsWithToday(days, today, out m.wetRun, out m.dryRun, out m.snowRun);
            m.snowLies = today != null && today.Covered;

            // The month.
            m.month.AddRange(days);
            if (today != null && (days.Count == 0 || days[days.Count - 1].day != today.day)) m.month.Add(today);
            m.finished = days.Count;
            foreach (var d in days)
            {
                if (d.Wet) m.wet++;
                if (d.Snowy) m.snow++;
                if (d.storm > 0) m.storm++;
                if (d.fog > 0) m.fog++;
                if (d.Dry) m.dry++;
                if (d.Frozen) m.frozen++;
                if (m.coldDay == null || d.min < m.coldDay.min) m.coldDay = d;
                if (m.warmDay == null || d.max > m.warmDay.max) m.warmDay = d;
            }
            m.spells = Spells(days, m.wetRun, m.dryRun);

            // The seasons, by year.
            m.years = Years(input);

            // The records.
            var r = input.records ?? new WeatherRecords();
            m.since = r.since;
            if (r.coldest < 900f) m.records.Add(new WeatherRecordRow { kind = WeatherRecordKind.Coldest, temp = r.coldest, day = r.coldestDay });
            if (r.hottest > -900f) m.records.Add(new WeatherRecordRow { kind = WeatherRecordKind.Hottest, temp = r.hottest, day = r.hottestDay });
            if (r.longestWet > 0)
                m.records.Add(new WeatherRecordRow { kind = WeatherRecordKind.LongestWet, days = r.longestWet, day = r.wetDay, going = r.wetHeld && m.wetRun >= r.longestWet });
            if (r.longestDry > 0)
                m.records.Add(new WeatherRecordRow { kind = WeatherRecordKind.LongestDry, days = r.longestDry, day = r.dryDay, going = r.dryHeld && m.dryRun >= r.longestDry });

            // The disasters.
            m.disasters = Disasters(input.disasters, input.parties, input.lastParties, input.year, input.disastersNow);

            // The climate over the years.
            var years = (input.climateYears ?? new List<string>()).Select(ClimateYear.Unpack).Where(y => y != null)
                .GroupBy(y => y.year).Select(g => g.Last()).OrderByDescending(y => y.year).ToList();
            m.climate = years;
            m.trends = ClimateMath.Trends(years);
            var recent = years.Where(y => y.days >= 30).Take(RecentYears).ToList();
            if (recent.Count >= 2)
            {
                m.recentYears = recent.Count;
                m.recentWinter = recent.Average(y => y.winter);
                m.recentSummer = recent.Average(y => y.summer);
            }
            return m;
        }

        /// <summary>
        /// The wet and dry spells among the finished days (oldest first), newest first: rain on <see cref="WetSpellDays"/> days
        /// running or more, nothing falling on <see cref="DrySpellDays"/> or more. The newest runs on into today unless today
        /// has broken it (the runs with today in, WeatherMath.RunsWithToday).
        /// </summary>
        public static List<WeatherSpell> Spells(IList<WeatherDay> days, int wetRun, int dryRun)
        {
            var list = new List<WeatherSpell>();
            if (days == null || days.Count == 0) return list;
            void Runs(bool wet)
            {
                int start = -1;
                for (int i = 0; i <= days.Count; i++)
                {
                    bool has = i < days.Count && (wet ? days[i].Wet : days[i].Dry);
                    // Days not kept in between (the record wasn't looking) break a run.
                    if (has && start >= 0 && days[i].day != days[i - 1].day + 1)
                    {
                        Close(wet, start, i - 1);
                        start = -1;
                    }
                    if (has && start < 0) start = i;
                    if (!has && start >= 0)
                    {
                        Close(wet, start, i - 1);
                        start = -1;
                    }
                }
            }
            void Close(bool wet, int a, int b)
            {
                int n = b - a + 1;
                if (n < (wet ? WetSpellDays : DrySpellDays)) return;
                // The newest runs on while today hasn't broken it (the run with today in is as long or longer); it is then as
                // long as that run.
                int run = wet ? wetRun : dryRun;
                bool going = b == days.Count - 1 && run >= n;
                list.Add(new WeatherSpell { wet = wet, from = days[a].day, to = days[b].day, days = going ? run : n, going = going });
            }
            Runs(true);
            Runs(false);
            return list.OrderByDescending(s => s.to).ThenByDescending(s => s.days).ToList();
        }

        /// <summary>The seasons kept, by year (newest first, each year's seasons newest first), each with its comparisons and the year's first snow.</summary>
        public static List<WeatherYearRow> Years(WeatherPageInput input)
        {
            var all = (input.quarters ?? new List<WeatherQuarter>()).Where(q => q != null && q.days > 0).OrderBy(q => q.year * 4 + q.quadrum).ToList();
            var rows = new List<WeatherSeasonRow>();
            foreach (var q in all) rows.Add(Season(q, all, false));
            var cur = input.current;
            if (cur != null && cur.days > 0 && !all.Any(q => q.year == cur.year && q.quadrum == cur.quadrum)) rows.Add(Season(cur, all, true));
            var climate = (input.climateYears ?? new List<string>()).Select(ClimateYear.Unpack).Where(y => y != null).ToList();
            var years = new List<WeatherYearRow>();
            foreach (var g in rows.GroupBy(s => s.q.year).OrderByDescending(g => g.Key))
            {
                var y = new WeatherYearRow { year = g.Key, seasons = g.OrderByDescending(s => s.q.quadrum).ToList() };
                if (input.firstSnowYear == y.year && input.firstSnowDoy >= 0) y.firstSnow = input.firstSnowDoy;
                else
                {
                    var c = climate.LastOrDefault(x => x.year == y.year && x.firstSnow >= 0);
                    if (c != null) y.firstSnow = c.firstSnow;
                }
                // No snow at all in a year gone by whose seasons the record saw enough of (the year going on says nothing yet).
                if (y.firstSnow < 0 && input.firstSnowYear != y.year && y.year != input.year)
                    y.noSnow = g.Sum(s => s.q.days) >= SnowSeenDays && g.All(s => s.q.snowDays == 0);
                years.Add(y);
            }
            return years;
        }

        private static WeatherSeasonRow Season(WeatherQuarter q, IList<WeatherQuarter> kept, bool now)
        {
            var row = new WeatherSeasonRow { q = q, now = now, name = q.name };
            row.hasUsual = q.days > 0;
            row.vsUsual = q.Anomaly;
            row.before = WeatherMath.YearBefore(kept, q);
            if (row.before != null && row.before.days > 0)
            {
                row.meanVsBefore = q.Mean - row.before.Mean;
                row.change = now ? WeatherChange.Same : WeatherMath.Compare(q, row.before, out row.by);
            }
            return row;
        }

        /// <summary>A season's mean against the land's usual, as a word's key part: "warmer", "colder" or "usual" (within <see cref="AboutUsual"/>).</summary>
        public static string UsualWord(float vsUsual) => vsUsual >= AboutUsual ? "warmer" : vsUsual <= -AboutUsual ? "colder" : "usual";

        /// <summary>
        /// The disasters over the <see cref="AfterStormMath.KeptYears"/> years to <paramref name="year"/>, in the annals' order:
        /// each kind that came or is going on now, with the work parties after it. <paramref name="now"/> may be null.
        /// </summary>
        public static List<WeatherDisasterRow> Disasters(string disasters, string parties, string lastParties, int year, ICollection<string> now)
        {
            var list = new List<WeatherDisasterRow>();
            var last = AfterStormMath.UnpackLast(lastParties);
            int n = AfterStormMath.KeptYears;
            var countsBy = new Dictionary<string, int>[n];
            var partiesBy = new Dictionary<string, int>[n];
            for (int i = 0; i < n; i++)
            {
                countsBy[i] = AfterStormMath.CountsFor(disasters, year - n + 1 + i);
                partiesBy[i] = AfterStormMath.CountsFor(parties, year - n + 1 + i);
            }
            foreach (var kind in AfterStormMath.Kinds)
            {
                var row = new WeatherDisasterRow { kind = kind, years = new int[n], counts = new int[n], parties = new int[n], now = now != null && now.Contains(kind) };
                for (int i = 0; i < n; i++)
                {
                    row.years[i] = year - n + 1 + i;
                    row.counts[i] = countsBy[i].TryGetValue(kind, out int c) ? c : 0;
                    row.parties[i] = partiesBy[i].TryGetValue(kind, out int p) ? p : 0;
                }
                row.total = row.counts.Sum();
                row.partiesTotal = row.parties.Sum();
                foreach (var x in last)
                    if (x.kind == kind)
                    {
                        row.lastLeader = string.IsNullOrEmpty(x.leader) ? null : x.leader;
                        row.lastDay = x.day;
                    }
                if (row.total > 0 || row.now || row.partiesTotal > 0) list.Add(row);
            }
            return list;
        }

        /// <summary>A day index (WeatherDay.day) as its year and day of the year.</summary>
        public static void Split(int day, out int year, out int dayOfYear)
        {
            year = day >= 0 ? day / WeatherMath.YearDays : 0;
            dayOfYear = day >= 0 ? day % WeatherMath.YearDays : 0;
        }

        /// <summary>A day's weather in short, as a key part for its words: "storm", "snow", "rain", "fog", "some" (a little rain or snow) or "dry".</summary>
        public static string DayWord(WeatherDay d)
        {
            if (d == null || !d.Counted) return "dry";
            if (d.storm >= 2) return "storm";
            if (d.Snowy) return "snow";
            if (d.Wet) return "rain";
            if (d.fog >= 3) return "fog";
            if (!d.Dry) return "some";
            return "dry";
        }

        /// <summary>
        /// The hours of the weather now as the page says them, rounded to what a person would say: under an hour none
        /// (it has just begun), hours up to a day, half days after.
        /// </summary>
        public static float HeldHours(int ticks, int ticksPerHour = 2500)
        {
            if (ticks < ticksPerHour) return 0f;
            float h = ticks / (float)ticksPerHour;
            return h < 24f ? (float)Math.Floor(h) : (float)Math.Floor(h / 12f) * 12f;
        }
    }
}
