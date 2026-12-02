using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the everyday ailments, setbacks and pressures (docs/review-ailments-setbacks.md): the faults found, each
/// kept fixed, and the rates. An everyday ailment with a message waits a season after the last one (a cold going round and
/// what passes between roommates never do); one cause brings one ailment a day; the notes on a hediff are kept for the
/// colony's people anywhere; nothing of the land reaches someone sealed in a suit out in the vacuum; a case caught from a
/// roommate says so; a nuisance never comes on top of the ailment of the same cause; the setbacks' records never keep a pawn
/// let go; the words say what the ailments do; the measured rates stay near the game's own.
/// </summary>
public static class ReviewAilmentsSetbacksTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the ailments, setbacks and pressures: " + what);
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
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        var docs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f)).ToList();
        IEnumerable<XElement> All(string type) =>
            docs.SelectMany(d => d.Root!.Elements()).Where(e => (e.Name.LocalName == type || e.Name.LocalName == "ColonyCouncil." + type) && (string)e.Attribute("Abstract") != "True");
        XElement Def(string type, string name) => All(type).FirstOrDefault(e => (string)e.Element("defName") == name);
        XElement AilOf(XElement d) => d?.Element("comps")?.Elements().FirstOrDefault(li => ((string)li.Attribute("Class") ?? "").EndsWith("HediffCompProperties_Ailment"));
        bool Flag(XElement comp, string name) => (string)comp?.Element(name) == "true";

        var tracker = Code("Ailments/AilmentTracker.cs");

        // ---- 1. A season between everyday ailments with a message ----
        C(AilmentMath.EverydayGapDays == 15f, "an everyday ailment with a message waits a season (15 days) after the last");
        C(AilmentMath.Spaced(false, false, false) && !AilmentMath.Spaced(true, false, false) && !AilmentMath.Spaced(false, true, false) && !AilmentMath.Spaced(false, false, true),
            "only everyday ailments with a message keep the gap: not the serious, the quiet or what an illness leaves behind");
        const int Day = 60000;
        C(AilmentMath.Rested(-1, 10 * Day, Day) && AilmentMath.Rested(int.MinValue, 10 * Day, Day), "with none before, nothing waits");
        C(!AilmentMath.Rested(Day, 15 * Day, Day) && AilmentMath.Rested(Day, 16 * Day, Day), "the gap is fifteen days from the last one's start");
        C(AilmentMath.Rested(20 * Day, 10 * Day, Day), "a time from a save played on never holds anyone back");
        // One colonist with a cause every day: never more than four in a 60-day year, and far fewer than every day.
        var rng = new Random(7);
        int most = 0, sum = 0;
        for (int run = 0; run < 400; run++)
        {
            int last = -1, got = 0;
            for (int d = 0; d < 60; d++)
                if (rng.NextDouble() < 0.08 && AilmentMath.Rested(last, d * Day, Day))
                {
                    last = d * Day;
                    got++;
                }
            most = Math.Max(most, got);
            sum += got;
        }
        C(most <= 4 && sum / 400.0 < 60 * 0.08, $"a colonist with a cause every day gets at most four a year ({most}), {sum / 400.0:0.0} on average against {60 * 0.08:0.0} without");
        var canGet = Between(tracker, "private bool CanGet(", "/// <summary>\n        /// They carry");
        C(canGet.Contains("if (!spreading && AilmentMath.Spaced(info.serious, info.quiet, info.lingering) && !Rested(p, now)) return false;"),
            "the tracker asks the gap for everything from their day, never for what passes between roommates");
        var remember = Between(tracker, "private void Remember(", "public bool HadBefore(");
        C(remember.Contains("AilmentMath.Spaced(info.serious, info.quiet, info.lingering)) last[SpacedKey(p)] = now;"),
            "the gap starts with any everyday ailment with a message, however it came (caught, a hurt of the harm service's)");
        C(tracker.Contains("private static string SpacedKey(Pawn p) => p.ThingID + \"|spaced\";"), "the gap is a key of the tracker's own saved record, nothing new saved");
        var notifyCaught = Between(tracker, "public void Notify_Caught(", "/// <summary>\n        /// The first time an illness shows");
        C(notifyCaught.Contains("Remember(p, h.def, now);"), "a case caught or given by another system starts the gap");

        // ---- 2. One cause, one ailment a day ----
        var hour = Between(tracker, "private void Hour(", "/// <summary>The day's note");
        C(hour.Contains("if (d.rolled.Contains(gave)) continue;") && hour.Contains("if (Give(p, def, info, false)) d.rolled.Add(gave);"),
            "a counted cause that brought an ailment today rolls no other that day");
        C(tracker.Contains("private bool Give(Pawn p, HediffDef def, HediffCompProperties_Ailment info, bool spreading)") && tracker.Contains("if (h == null) return false;"),
            "giving says whether it took (the harm service's cap can hold it back)");

        // ---- 3. The notes are kept for the colony's people anywhere ----
        var prune = Between(tracker, "private void Prune()", "/// <summary>\n        /// The colony's people anywhere");
        C(prune.Contains("foreach (var p in OursAnywhere())") && prune.Contains("announced.RemoveWhere(id => !live.Contains(id));") && prune.Contains("woundsRolled.RemoveWhere(id => !live.Contains(id));"),
            "the daily clean-up keeps the notes of every hediff the colony's people have, wherever they are");
        var anywhere = Between(tracker, "private static List<Pawn> OursAnywhere()", "public override void ExposeData()");
        C(anywhere.Contains("PawnsFinder.AllMapsWorldAndTemporary_Alive") && anywhere.Contains("People.OffMapColonists()") && anywhere.Contains("People.StillOurs(p)")
          && anywhere.Contains("AllMapsCaravansAndTravellingTransporters_Alive_Colonists"),
            "anywhere is the maps, caravans and transporters, the world (a journey, a stay away) and the outposts");

        // ---- 4. Sealed in a suit out in the vacuum ----
        var checks = Code("Ailments/AilmentChecks.cs");
        var sample = Between(checks, "public static long Sample(", "/// <summary>\n        /// Biotech: polluted");
        C(sample.Contains("bool sealedIn = outdoors && MapFacts.InVacuum(map);"), "out in the vacuum of a map in orbit they are sealed in");
        C(sample.Contains("if (!sealedIn && BodyMath.Sweltering(") && sample.Contains("if (outdoors && !sealedIn)"),
            "the land's heat, cold, sun, ground, ash and air never reach someone sealed in");
        C(sample.Contains("if (InSpace(map)) mask |= Bit(AilmentTrigger.InSpace);"), "orbit sickness stays");
        C(tracker.Contains("if (!map.IsPlayerHome || map.Biome == null || map.Biome.inVacuum) continue;"), "nothing goes round a home in the vacuum");

        // ---- 5. A case caught from a roommate says so ----
        C(tracker.Contains("bool again = false, bool spread = false)") && tracker.Contains("again ? \"again\" : null, spread ? \"spread\" : null);")
          && tracker.Contains("if (h.Visible) Shown(p, h, info, again, spreading);"), "a spread case's message is picked with the spread tag");
        var defsCode = Code("Ailments/AilmentDefs.cs");
        C(defsCode.Contains("string plain = first != null ? Flavor.Strip(first) : null;") && defsCode.Contains("return Flavor.PickFresh(all, tags, more) ?? plain;"),
            "a first line's own tag is never shown");
        var spread = new HashSet<string> { "spread" };
        var none = new HashSet<string>();
        foreach (var d in All("HediffDef"))
        {
            var comp = AilOf(d);
            if (comp == null || Flag(comp, "serious")) continue;
            if (!float.TryParse((string)comp.Element("spreadPerHour") ?? "0", NumberStyles.Float, CultureInfo.InvariantCulture, out float sp) || sp <= 0f) continue;
            string name = (string)d.Element("defName");
            var lines = new List<string> { (string)comp.Element("gotText") };
            lines.AddRange(comp.Element("gotTexts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>());
            lines = lines.Where(l => !string.IsNullOrEmpty(l)).ToList();
            var fitSpread = lines.Where(l => LineTags.Match(LineTags.Of(l), spread) >= 0).ToList();
            var fitPlain = lines.Where(l => LineTags.Match(LineTags.Of(l), none) >= 0).ToList();
            C(fitSpread.Any(l => l.StartsWith("[spread]", StringComparison.Ordinal)), $"{name} spreads between roommates and has a line for it");
            C(!fitSpread.Any(l => l.Contains("from the animals")), $"{name}: no line for a spread case names the animals");
            C(fitPlain.Count > 0 && !fitPlain.Any(l => l.StartsWith("[spread]", StringComparison.Ordinal)), $"{name}: a case of their own never says it was caught from a roommate");
        }

        // ---- 6. A nuisance never on top of its own ailment ----
        var nuisances = Code("Strangers/Nuisances.cs");
        foreach (var (kind, cause) in new[] { ("SmokyRoom", "SmokyRoom"), ("Insects", "Insects"), ("HardBed", "HardBed") })
            C(nuisances.Contains($"case NuisanceCheck.{kind}: return AilmentTracker.CarriesFrom(p, AilmentTrigger.{cause}) ? null :"),
                $"the {kind} nuisance passes over someone carrying the ailment it brings");
        var carries = Between(tracker, "public static bool CarriesFrom(", "/// <summary>The key in");
        C(carries.Contains("InfoOf(hs[i]?.def)?.HasCause(t)"), "carrying is any of Rimfolk's ailments that comes from that cause");
        foreach (var (trigger, ailment) in new[] { ("SmokyRoom", "Council_Ail_SmokeCough"), ("Insects", "Council_Ail_InsectBites"), ("HardBed", "Council_Ail_StiffNeck") })
        {
            var causes = AilOf(Def("HediffDef", ailment))?.Element("causes")?.Elements("li").Select(li => (string)li.Element("trigger")).ToList() ?? new List<string>();
            C(causes.Contains(trigger), $"{ailment} comes from {trigger}, as the nuisance's cause");
        }

        // ---- 7. The setbacks' records never keep a pawn let go ----
        var setbacks = Code("Setbacks/SetbackTracker.cs");
        var records = Between(setbacks, "private void PruneRecords(", "// ---------------- Saving");
        C(records.Contains("!People.StillOurs(r.builder)") && records.Contains("!People.StillOurs(r.sowers[i])"), "builders and sowers no longer the colony's drop out");
        var expose = Between(setbacks, "public override void ExposeData()", "Scribe_Collections.Look(ref built");
        C(expose.Contains("if (Scribe.mode == LoadSaveMode.Saving) PruneRecords(Now);"), "the same pruning runs before every save");
        C(Between(setbacks, "private void Prune()", "/// <summary>").Contains("PruneRecords(now);"), "and once a day");

        // ---- The words say what the ailments do ----
        string Desc(string name) => (string)Def("HediffDef", name)?.Element("description") ?? "";
        C(!Desc("Council_Ail_ColdSore").Contains("passes to others") && AilOf(Def("HediffDef", "Council_Ail_ColdSore"))?.Element("spreadPerHour") == null,
            "a cold sore never passes on, and its description doesn't say it does");
        C(!Desc("Council_Ail_Dreamfever").Contains("sleep near each other") && Desc("Council_Ail_Dreamfever").Contains("come down with at once"),
            "dreamfever comes to several at once, as its description says");
        var dreamIncident = All("IncidentDef").FirstOrDefault(e => (string)e.Element("diseaseIncident") == "Council_Ail_Dreamfever");
        string after = dreamIncident?.Descendants("letterAfter").FirstOrDefault()?.Value ?? "";
        C(after.Length > 0 && !after.Contains("sleep close together"), "dreamfever's letter doesn't claim it spreads by who sleeps where");
        foreach (var d in All("HediffDef"))
        {
            var comp = AilOf(d);
            if (comp == null) continue;
            string name = (string)d.Element("defName");
            if (comp.Element("spreadPerHour") == null && !Flag(comp, "serious"))
                C(!Desc(name).Contains("passes to whoever sleeps"), $"{name} doesn't claim to pass between roommates");
            if (!Flag(comp, "serious")) C(d.Element("lethalSeverity") == null, $"{name} is everyday and can't kill");
        }
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Ailments.xml"));
        C(almanac.Contains("spared another from their day for a season (15 days)") && almanac.Contains("One cause brings one ailment a day at most"),
            "the Almanac's ailments page says the season's gap and one ailment a cause a day");
        C(File.ReadAllText(Path.Combine(root, "README.md")).Contains("spared another from their day for a season (15 days)"), "the README says it too");

        // ---- The rates (docs/review-ailments-setbacks.md, measured with the colony-year simulator) ----
        var balance = Path.Combine(root, "Tools", "Balance");
        C(File.Exists(Path.Combine(balance, "AilmentRates.cs")) && File.ReadAllText(Path.Combine(balance, "Program.cs")).Contains("AilmentRates.Run(args);"),
            "the simulator measures the ailments a colonist-year (--ailments)");
        var sim = File.ReadAllText(Path.Combine(balance, "Sim.cs"));
        C(sim.Contains("AilmentMath.Rested(sp, hour, 24, GapDays)") && sim.Contains("if (AilmentMath.Spaced(a.serious, a.quiet, a.lingering)) c.ailLast[SpacedKey] = hour;")
          && sim.Contains("if (CanGet(c, a, serious, true))"), "the simulator plays the season's gap as the game does, a cold going round exempt");
        string review = File.ReadAllText(Path.Combine(root, "docs", "review-ailments-setbacks.md"));
        var rows = new Dictionary<string, double[]>();
        foreach (var line in review.Split('\n'))
        {
            var cells = line.Split('|').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (cells.Length != 8 || !(cells[0] == "well run" || cells[0] == "average" || cells[0] == "neglectful")) continue;
            var nums = cells.Skip(1).Select(x => double.TryParse(x.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : double.NaN).ToArray();
            rows[cells[0]] = nums;
        }
        C(rows.Count == 3 && rows.Values.All(r => r.All(v => !double.IsNaN(v))), "the review's table of rates reads");
        if (rows.Count == 3)
        {
            foreach (var kv in rows)
            {
                var r = kv.Value;
                // 0 with a message before, 1 after, 2 in all before, 3 in all after, 4 the game's own, 5 time before, 6 time after
                C(r[1] < r[0] && r[3] < r[2] && r[6] <= r[5], $"{kv.Key}: fewer after than before ({r[0]:0.00} to {r[1]:0.00} with a message)");
                C(Math.Abs(r[2] - r[0] - (r[3] - r[1])) < 0.1, $"{kv.Key}: 'in all' adds the same harm budget before and after");
            }
            var avg = rows["average"];
            C(avg[3] <= 2.1 * avg[4], $"an average colony: Rimfolk's in all at most about twice the game's own ({avg[3]:0.00} against {avg[4]:0.00}), where it was {avg[2] / avg[4]:0.0} times");
            C(rows["neglectful"][3] <= rows["neglectful"][4], "a neglected colony: Rimfolk's in all no more than the game's own there");
            C(avg[6] <= 15 && rows["well run"][6] <= 10, "time with an everyday ailment within the player's target (10 to 15% in a reasonable colony)");
            C(avg[1] <= 1.6, $"an average colonist's everyday ailments with a message: at most about one and a half a year ({avg[1]:0.00})");
        }
        return n;
    }
}
