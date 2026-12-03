using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The weather's chances as the player chose them (3 December 2026, "Both more often"): Rimfolk's hail about as often as the
/// game's flashstorm (its base chance 4, from 0.8, when it came once in 50 to 100 years), and the three turns of a season, an
/// early spring, a winter without snow and the cold come early, about one year in six at the usual strength (from about one
/// in ten), each event coming with its season in most of the years its season does, instead of once in many years from the
/// draw of several hundred. The hail's letters say what it does: a stone may bruise someone out in it.
/// </summary>
public static class WeatherChancesTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "weather chances: " + what);
        }

        // ---------------- The turns of the seasons ----------------

        C(ClimateMath.Turn(1, false) == SeasonKind.Warm && ClimateMath.Turn(1, true) == SeasonKind.Warm && ClimateMath.Turn(3, false) == SeasonKind.Cold
          && ClimateMath.Turn(4, true) == SeasonKind.Snowless && ClimateMath.Turn(4, false) == SeasonKind.Ordinary && ClimateMath.Turn(2, false) == SeasonKind.Ordinary,
            "each season's turn: a warm spring, a cold fall, a winter short of snow where snow lies; none for summer or a winter without snow");
        C(ClimateMath.TurnLean(2, false) == 0f && ClimateMath.TurnLean(4, false) == 0f && ClimateMath.TurnLean(1, false) > 0f && ClimateMath.TurnLean(3, true) > 0f
          && ClimateMath.TurnLean(4, true) > 0f && ClimateMath.TurnLean(1, false) < 0.3f, "a lean only where there is a turn, and small");

        var lands = Lands();
        var at = new Dictionary<ClimateStrength, (float early, float snowless, float cold)>();
        bool deterministic = true, offNone = true;
        foreach (var s in new[] { ClimateStrength.Off, ClimateStrength.Gentle, ClimateStrength.Usual, ClimateStrength.Dramatic })
        {
            int springs = 0, early = 0, snowWinters = 0, snowless = 0, falls = 0, cold = 0;
            for (int t = 0; t < 400; t++)
            {
                var (name, l) = lands[t % lands.Count];
                int seed = (name.Length * 7919 + t * 104729) & 0xFFFF;
                for (int y = 5500; y < 5550; y++)
                    for (int q = 0; q < 4; q++)
                    {
                        var c = ClimateMath.Core(seed, y, q, q == 0 ? 4 : q, l, s);
                        if (t < 3 && y < 5505)
                        {
                            var again = ClimateMath.Core(seed, y, q, q == 0 ? 4 : q, l, s);
                            if (again.kind != c.kind || again.temp != c.temp) deterministic = false;
                        }
                        if (c.role == 1)
                        {
                            springs++;
                            if (R8EMath.EarlySpring(c.role, c.kind)) early++;
                        }
                        if (c.role == 4 && c.snowSeason)
                        {
                            snowWinters++;
                            if (R8EMath.SnowlessWinter(c.role, c.kind, c.snowSeason)) snowless++;
                        }
                        if (c.role == 3)
                        {
                            falls++;
                            if (R9WMath.EarlyColdNow(c.role, c.kind, c.yearKind)) cold++;
                        }
                    }
            }
            at[s] = (early / (float)Math.Max(1, springs), snowless / (float)Math.Max(1, snowWinters), cold / (float)Math.Max(1, falls));
            if (s == ClimateStrength.Off && (early + snowless + cold) > 0) offNone = false;
        }
        var u = at[ClimateStrength.Usual];
        string Show(ClimateStrength s) => $"early spring {at[s].early:P1}, winter without snow {at[s].snowless:P1}, cold come early {at[s].cold:P1}";
        bool AboutOneInSix(float f) => f >= 0.145f && f <= 0.195f;
        C(AboutOneInSix(u.early) && AboutOneInSix(u.snowless) && AboutOneInSix(u.cold), $"about one year in six at the usual strength ({Show(ClimateStrength.Usual)})");
        var g = at[ClimateStrength.Gentle];
        var d = at[ClimateStrength.Dramatic];
        C(g.early < u.early && g.snowless < u.snowless && g.cold < u.cold && g.early >= 0.07f, $"rarer when the climate is gentle ({Show(ClimateStrength.Gentle)})");
        C(d.early > u.early && d.snowless > u.snowless && d.cold > u.cold && d.early <= 0.3f, $"more often when it is dramatic ({Show(ClimateStrength.Dramatic)})");
        C(offNone, "none with the land's climate off");
        C(deterministic, "the same land and year always give the same season");

        // ---------------- The events come with their season ----------------

        C(EventRecordMath.WithSeasonBy(0) == 0f && EventRecordMath.WithSeasonBy(5) >= 0.85f && EventRecordMath.WithSeasonBy(14) >= 0.99f && EventRecordMath.WithSeasonBy(1) <= 0.5f,
            $"an event with its season comes in its first days most of the time ({EventRecordMath.WithSeasonBy(3):P0} by the third day, {EventRecordMath.WithSeasonBy(7):P0} by the seventh)");
        C(EventRecordMath.WithSeasonHour >= 6 && EventRecordMath.WithSeasonHour <= 12, "looked at once a day, in the morning");

        var events = new[]
        {
            ("Defs/IncidentDefs/Rimfolk_Round8_Events.xml", "Rimfolk_Evt_R8E_EarlySpring"),
            ("Defs/IncidentDefs/Rimfolk_Round8_Events.xml", "Rimfolk_Evt_R8E_SnowlessWinter"),
            ("Defs/IncidentDefs/Rimfolk_Round9_Events_World.xml", "Rimfolk_Evt_R9W_EarlyCold")
        };
        int marked = 0;
        foreach (var (file, def) in events)
        {
            var el = Def(root, file, def);
            if (el == null) continue;
            var ext = el.Descendants("li").FirstOrDefault(li => (string)li.Attribute("Class") == "ColonyCouncil.HappeningExtension");
            if ((string)ext?.Element("withSeason") == "true" && float.Parse((string)el.Element("baseChance") ?? "0", System.Globalization.CultureInfo.InvariantCulture) > 0f) marked++;
        }
        C(marked == 3, $"the early spring, the winter without snow and the cold come early come with their season ({marked} of 3)");
        int others = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Sum(f => Regex.Matches(File.ReadAllText(f), "<withSeason>true</withSeason>").Count);
        C(others == 3, $"and no other event ({others} marked)");

        string happenings = File.ReadAllText(Path.Combine(src, "Happenings", "Happenings.cs"));
        int hourly = happenings.IndexOf("public void Hourly(CouncilGameComponent comp)", StringComparison.Ordinal);
        int worldOff = happenings.IndexOf("if (!S.worldEvents) return;", hourly, StringComparison.Ordinal);
        int seasonCall = happenings.IndexOf("Safe(\"season events\", SeasonEvents);", hourly, StringComparison.Ordinal);
        int ownTimer = happenings.IndexOf("if (!OwnTimerRuns)", hourly, StringComparison.Ordinal);
        C(hourly > 0 && worldOff > hourly && seasonCall > worldOff && ownTimer > seasonCall,
            "looked at every hour with world events on, whether the storyteller or Rimfolk's own timer draws the rest");
        string body = Between(happenings, "public static void SeasonEvents()", "public static bool Waiting =>");
        C(body.Contains("WaitingAt(map)") && body.Contains("MapFacts.ThreatOn(map)") && body.Contains("CanFireNow(parms)") && body.Contains("TargetAllowed(map)"),
            "not on top of a fight, nor while an event waits for its answer, and only when it can come (its season's turn, what it needs, its wait since last time)");
        C(body.Contains("EventSigns.Weight(d)") && body.Contains("WithSeasonHour") && body.Contains("InVacuum(map)") && body.Contains("return;"),
            "at the good and bad events' settings, once a day, never in space, one a day at most");
        C(happenings.Contains("public bool withSeason;"), "the flag on the event's extension");

        // ---------------- The hail ----------------

        var hail = Def(root, "Defs/IncidentDefs/Council_Events_Nature.xml", "Council_Evt_Hail");
        float hailChance = hail == null ? 0f : float.Parse((string)hail.Element("baseChance") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        C(hailChance >= 3.5f && hailChance <= 4.5f, $"the hail's base chance about 4, as often as the game's flashstorm ({hailChance})");
        var hailTexts = new List<string>();
        if (hail != null) hailTexts.AddRange(hail.Descendants("texts").Elements("li").Select(e => e.Value));
        var variants = Def(root, "Defs/IncidentDefs/Council_Events_Challenges_Variants.xml", "Council_Var_Evt_Hail");
        if (variants != null) hailTexts.AddRange(variants.Descendants("texts").Elements("li").Select(e => e.Value));
        C(hailTexts.Count >= 5 && !hailTexts.Any(t => Regex.IsMatch(t, "won't hurt anyone|will not hurt anyone|harmless", RegexOptions.IgnoreCase)),
            "no hail letter says it hurts nobody: a stone may bruise someone out in it (Harm/Mishaps.cs)");
        C(hailTexts.Count(t => Regex.IsMatch(t, "bruise", RegexOptions.IgnoreCase)) >= 4, "and most say so");

        // ---------------- The Almanac ----------------

        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council_Weather.xml"));
        C(almanac.Contains("about one spring in six") && almanac.Contains("about one fall in six") && almanac.Contains("about one winter in six"),
            "the Almanac's climate page says how often each turn comes");
        return n;
    }

    private static XElement Def(string root, string file, string defName)
    {
        var doc = XDocument.Load(Path.Combine(root, file));
        return doc.Root?.Elements().FirstOrDefault(e => (string)e.Element("defName") == defName);
    }

    private static string Between(string s, string from, string to)
    {
        int a = s.IndexOf(from, StringComparison.Ordinal);
        if (a < 0) return "";
        int b = s.IndexOf(to, a, StringComparison.Ordinal);
        return b < 0 ? s.Substring(a) : s.Substring(a, b - a);
    }

    /// <summary>Lands like the climate tests' (LivingClimateTests.Lands), cold and warm, wet and dry.</summary>
    private static List<(string name, ClimateLand l)> Lands()
    {
        ClimateLand Land(float rainfall, float coldest, float warmest, float wetShare, bool water, bool hasSnow)
        {
            float mid = (coldest + warmest) / 2f, amp = (warmest - coldest) / 2f;
            return new ClimateLand
            {
                b = new BiomeWeather { rainfall = rainfall, coldest = coldest, warmest = warmest, wetShare = wetShare, water = water },
                q0 = mid - amp * 0.85f, q1 = mid + amp * 0.1f, q2 = mid + amp * 0.85f, q3 = mid - amp * 0.05f,
                hasSnow = hasSnow
            };
        }
        return new List<(string, ClimateLand)>
        {
            ("temperate", Land(1200f, -8f, 24f, 0.2f, false, true)),
            ("temperate by water", Land(1600f, -2f, 22f, 0.25f, true, true)),
            ("boreal", Land(700f, -25f, 16f, 0.15f, false, true)),
            ("tundra", Land(300f, -35f, 8f, 0.1f, false, true)),
            ("desert", Land(200f, 10f, 40f, 0.05f, false, false)),
            ("tropical", Land(3500f, 22f, 32f, 0.4f, true, false)),
            ("arid shrubland", Land(500f, 5f, 34f, 0.08f, false, false)),
            ("grassland", Land(800f, -4f, 28f, 0.15f, false, true)),
            ("swamp", Land(2000f, 2f, 28f, 0.35f, true, true))
        };
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
