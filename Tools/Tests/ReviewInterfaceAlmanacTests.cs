using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the interface, the Almanac and the advisor of 2 December 2026 (docs/review-interface-almanac.md), each
/// finding kept fixed: every setting is read by the mod (the six old keys kept for loading excepted) and has a tooltip of
/// its own; a row is indented only under a switch under its own heading; the quick setups reach the land, the wild, the
/// personal touches and the switches that need only the deeper game hooks, as their tooltips say; every Almanac page
/// named in the code or the defs exists; no Almanac page names a settings page or a window's page that is gone, and every
/// setting it quotes by its page is a setting of that name; the region window's seven views are on "Start here", whose
/// points are short enough to read; the advice for deep snow reads Rimfolk's own weather page, and no advice leads to a
/// page shown only with a mod or DLC its worker doesn't need; the letter after an update names every update missed since
/// the version last seen; every window of a plain size fits a 1280 by 720 screen; the colony news dialog translates its
/// words once, not on every frame.
/// </summary>
public static class ReviewInterfaceAlmanacTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the interface and the Almanac: " + what);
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
        string NoComments(string text) => Regex.Replace(text, @"//[^\n]*", "");
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        var keyed = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var el in XDocument.Load(file).Root!.Elements())
                keyed[el.Name.LocalName] = el.Value;

        // ================= Settings: each one read, each one explained =================

        string settingsSrc = Code("CouncilSettings.cs");
        var fields = Regex.Matches(settingsSrc, @"^\s*public\s+(?!static\b|const\b|override\b|void\b|class\b|enum\b)[\w\.<>]+\s+(\w+)\s*(?:=(?!>)\s*[^;]+)?;", RegexOptions.Multiline)
            .Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        C(fields.Count >= 400, $"found the settings' fields ({fields.Count})");

        // Every place in the mod that reads a member by name (".field", nameof, or a quoted name), outside the settings
        // themselves, their window and their catalogue.
        var settingsFiles = new HashSet<string> { "CouncilSettings.cs", "SettingsCatalog.cs", "SettingsPresets.cs", "SettingsWindow.cs" };
        var read = new HashSet<string>();
        var tokenRx = new Regex(@"\.\s*([A-Za-z_]\w*)\b|nameof\(\s*(?:\w+\.)*(\w+)\)|""([A-Za-z_]\w*)""");
        foreach (var file in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            if (settingsFiles.Contains(Path.GetFileName(file)) || file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)) continue;
            foreach (Match m in tokenRx.Matches(NoComments(File.ReadAllText(file))))
                read.Add(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value);
        }
        // CouncilSettings' own properties read some fields for everyone else (PenaltyScale reads penaltyFactor).
        var properties = Regex.Matches(NoComments(settingsSrc), @"public\s+[\w<>]+\s+\w+\s*=>[^;]+;").Cast<Match>().Select(m => m.Value).ToList();
        // The old keys kept only so older settings files load: each is read into its new setting once.
        var oldKeys = new HashSet<string> { "ordinaryMerged", "showImpact", "impactShows", "speechText", "roomsButton", "planningMerged" };
        foreach (var f in oldKeys) C(SettingsCatalog.NotDrawn.ContainsKey(f), $"{f}, an old key kept for loading, is listed as not a setting");
        foreach (var f in fields)
        {
            if (oldKeys.Contains(f)) continue;
            bool byProperty = properties.Any(p => Regex.IsMatch(p, @"\b" + f + @"\b"));
            C(read.Contains(f) || byProperty, $"the setting {f} is read somewhere in the mod, not only by the settings window");
        }

        // Every row that is a setting has a tooltip of its own that says what it does: switches, sliders, choices, lists.
        foreach (var e in SettingsCatalog.All.Where(e => e.IsField && e.kind != SettingKind.Action))
        {
            bool has = e.tip != null && keyed.TryGetValue(e.tip, out var tip) && tip.Trim().Length >= 30;
            C(has, $"{e.id}: a tooltip of its own ({e.tip})");
            if (has)
            {
                string t = keyed[e.tip];
                C(!t.Contains('!') && !t.Contains('—'), $"{e.id}: its tooltip in plain words, no exclamation mark or em dash");
            }
        }
        // The sixteen sliders that had only "Default: ..." as their tooltip.
        foreach (var id in new[] { "daysBetweenWishes", "maxOpenWishes", "daysBetweenDilemmas", "daysBetweenMeetings", "daysBetweenPersonalTouches", "penaltyFactor",
                     "rewardFactor", "wishDurationFactor", "ambitionDeadlineFactor", "linkPreviewDelay", "hudFoodWarnDays", "hudFoodBadDays", "hoverDelay", "hoverLines",
                     "hoverScale", "hoverOpacity" })
        {
            var e = SettingsCatalog.Find(id);
            C(e != null && e.kind == SettingKind.Slider && keyed.ContainsKey(e.label + "_Tip"), $"the slider {id} has its own tooltip");
        }

        // A row is drawn indented only under a switch under its own heading: one whose switch is elsewhere (the deeper game
        // hooks at the page's foot, the world's memory in another section) stands alone instead of seeming to hang under
        // the row above it.
        foreach (var id in new[] { "medicineByNeed", "landSickness", "landNewcomers", "wildNumbers", "diplomacyRansom", "diplomacyFavours", "crowdedSickness", "autoLamps",
                     "tradeWindow", "shelfReserves", "dynamicWeather", "diplomacyNature" })
            C(SettingsCatalog.Find(id) is { Indented: false }, $"{id} stands alone, its switch being under another heading");
        foreach (var id in new[] { "diplomacyFealty", "truceRaids", "autoBillMeals", "camps", "eventWishes", "haulPlants", "post" })
            C(SettingsCatalog.Find(id) is { Indented: true }, $"{id} hangs under its switch, under the same heading");
        // A label that goes on from the row above ("... and ...") belongs under a switch it can be read with, never the hooks.
        foreach (var e in SettingsCatalog.All.Where(e => e.label != null && keyed.TryGetValue(e.label, out var l) && (l.StartsWith("...") || l.StartsWith("…"))))
            C(e.Parent != null && e.Parent != "deepHooks", $"{e.id}: a label going on from another row reads with a switch, not the deeper game hooks");
        C(keyed.TryGetValue("CC_Settings_LetterNotes", out var ln) && !ln.StartsWith("..."), "the letters' notes have a label of their own");

        // The quick setups (What's on): the land, the wild and the personal touches are parts of the colony's world, so
        // Council only and Advisor only switch them off and Everything on switches them on, as their tooltips say.
        foreach (var s in new[] { "CC_SetSec_Land", "CC_SetSec_Wild", "CC_Settings_Touches" })
            C(SettingsCatalog.SystemSections.Contains(s), $"the quick setups reach the section {s}");
        string Value(string preset, string field) => SettingsCatalog.Preset(preset)?.values.FirstOrDefault(v => v.field == field).value;
        foreach (var f in new[] { "landRecovers", "landSickness", "landWater", "landNewcomers", "strangeTrees", "wildWeather", "wildNumbers", "wildMigrations", "wildPredators",
                     "enablePersonalTouches" })
        {
            C(Value("everything", f) == "true", $"Everything on switches {f} on");
            C(Value("councilOnly", f) == "false", $"Council only switches {f} off");
            C(Value("advisorOnly", f) == "false", $"Advisor only switches {f} off");
            C(Value("storyRich", f) == "true", $"Story-rich keeps {f} on");
        }
        // A part's switch that needs only the deeper game hooks is set by the setups too (the hooks are none of theirs to
        // turn off, so it would otherwise stay on in Council only); one under another part's switch keeps its value.
        foreach (var f in new[] { "medicineByNeed", "restByNeed", "bodyWhenItDies", "radioConsole", "smallTownMaps", "visitorsIdle" })
        {
            C(Value("councilOnly", f) == "false" && Value("advisorOnly", f) == "false", $"Council only and Advisor only switch {f} off");
            C(Value("everything", f) == "true", $"Everything on switches {f} on");
        }
        foreach (var f in new[] { "diplomacyRansom", "diplomacyFealty", "camps", "post" })
            C(Value("councilOnly", f) == null && Value("everything", f) == "true", $"{f}, under another part's switch, keeps its value in Council only");
        // The tools stay the player's own: no quick setup touches journeys, many colonies, the weather or the stores.
        foreach (var f in new[] { "journeys", "freshStarts", "dynamicWeather", "shelfReserves", "autoBills", "tradeWindow" })
            C(Value("everything", f) == null && Value("councilOnly", f) == null && Value("advisorOnly", f) == null, $"no quick setup touches the tool {f}");
        foreach (var k in new[] { "CC_Preset_Everything_TipWhole", "CC_Preset_Core_TipWhole" })
            C(keyed.TryGetValue(k, out var t) && t.Contains("the land") && t.Contains("the wild") && t.Contains("personal touches") && t.Contains("the gods"),
                $"{k} names the land, the wild, the personal touches and the gods");

        // ================= The Almanac: links that lead somewhere, pages that say what is =================

        var pages = new Dictionary<string, XElement>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Defs", "AlmanacArticleDefs"), "*.xml"))
            foreach (var el in XDocument.Load(file).Root!.Elements())
            {
                string dn = el.Element("defName")?.Value;
                if (dn != null) pages[dn] = el;
            }
        C(pages.Count >= 450, $"found the Almanac's pages ({pages.Count})");

        // Every page name the code or the defs use (a view's "?", "read more", the welcome letter, the advice) exists:
        // the game looks them up quietly, so a wrong name only shows as a button that leads nowhere.
        var nameRx = new Regex(@"\b((?:Council_Alm|Rimfolk_Alm)[A-Za-z0-9_]*[A-Za-z0-9])\b");
        int named = 0;
        foreach (var dir in new[] { src, Path.Combine(root, "Defs"), Path.Combine(root, "Patches") })
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
            {
                if (!(file.EndsWith(".cs") || file.EndsWith(".xml")) || file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)) continue;
                foreach (Match m in nameRx.Matches(File.ReadAllText(file)))
                {
                    named++;
                    string name = m.Groups[1].Value;
                    if (!pages.ContainsKey(name)) C(false, $"{Path.GetFileName(file)} names the Almanac page {name}, which exists");
                }
            }
        }
        C(named >= 2000, $"read every Almanac page name in the code and the defs ({named})");

        // The page's text, without the What's new page (it keeps every round as it was written).
        string Text(XElement page) => string.Join("\n", page.DescendantNodes().OfType<XText>().Select(t => t.Value));
        var current = pages.Where(p => p.Key != "Council_Alm_WhatsNew").ToDictionary(p => p.Key, p => Text(p.Value));

        // Settings pages and windows' pages that are gone (the seven settings pages before the five, 6 November 2026; the
        // region window's pages before its views) are not named.
        var gone = new[]
        {
            "(People, under", "first settings page", "Heart and health page", "on the settings page)", "Interface page", "(Building, ", "section \"Diplomacy\"",
            "\"how often moments come up\"", "\"Pets as companions\" (People)", "Neighbours page", "Neighbors page", "card on the World page", "region window has four views",
            "Peoples, Here and away, and History"
        };
        foreach (var g in gone)
        {
            var on = current.Where(p => p.Value.Contains(g)).Select(p => p.Key).ToList();
            C(on.Count == 0, $"no Almanac page names \"{g}\", which is gone ({string.Join(", ", on)})");
        }

        // A setting quoted with its page ("X" (What's on ...), "X" on the How hard page) is a setting, or a heading, of that
        // name: the row's label without its value, or the start of it.
        var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in SettingsCatalog.All)
        {
            if (e.label != null && keyed.TryGetValue(e.label, out var l)) labels.Add(Regex.Replace(l.Replace("{0}", "").Trim().TrimEnd(':').Trim(), @"^(\.\.\.|…)\s*", ""));
            if (e.section != null && keyed.TryGetValue(e.section, out var s)) labels.Add(s);
        }
        string pagesAlt = string.Join("|", new[] { "What's on", "How much happens", "How hard", "How you're told", "Your other mods" }.Select(Regex.Escape));
        var quotedRx = new Regex("\"([^\"]{3,90})\"\\s*(?:\\((?:on the )?(?:" + pagesAlt + ")|on the (?:" + pagesAlt + ") page)");
        int quoted = 0;
        foreach (var p in current)
            foreach (Match m in quotedRx.Matches(p.Value))
            {
                quoted++;
                string q = m.Groups[1].Value.Trim();
                C(labels.Contains(q) || labels.Any(l => l.StartsWith(q, StringComparison.OrdinalIgnoreCase)), $"{p.Key} quotes the setting \"{q}\", a setting of that name");
            }
        C(quoted >= 20, $"read the settings the Almanac quotes with their page ({quoted})");

        // Start here: the region window's seven views, the weather, World events and the Gods' book among them, and points short enough to read.
        var start = pages.TryGetValue("Council_Alm_StartHere", out var sh) ? sh : null;
        C(start != null, "the Start here page is there");
        if (start != null)
        {
            string all = Text(start);
            C(all.Contains("The region window has seven views") && all.Contains("Gods' book") && all.Contains("the colony's own book of the gods") && all.Contains("World events:")
              && all.Contains("Weather: the weather the colony has recorded") && all.Contains("The region window's Weather view"),
                "Start here names the region window's seven views, the weather, World events and the Gods' book among them");
            var headings = start.Descendants("heading").Select(h => h.Value).ToList();
            C(headings.Contains("The windows themselves") && headings.Contains("Portraits"), "Start here keeps the windows' look and the portraits in sections of their own");
            C(Words(start.Element("description")?.Value) <= 250, $"Start here's opening is short ({Words(start.Element("description")?.Value)} words)");
            foreach (var li in start.Descendants("points").SelectMany(ps => ps.Elements("li")))
                C(Words(li.Value) <= 250, $"each point on Start here is short enough to read ({Words(li.Value)} words: {Shorten(li.Value)})");
        }
        C(Code("UI/PagesMath.cs").Contains("new Page(\"Gods\", RimfolkWindow.World, \"Gods\")") && keyed.TryGetValue("CC_Tab_Gods", out var gb) && gb == "Gods' book",
            "the region window's Gods' book is the view Start here names");

        // ================= The advisor's "read more" =================

        var advice = new List<XElement>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Defs", "AdvisorSignalDefs"), "*.xml"))
            advice.AddRange(XDocument.Load(file).Root!.Elements().Where(e => e.Name.LocalName.EndsWith("AdvisorSignalDef")));
        C(advice.Count >= 60, $"found the advice ({advice.Count})");
        // A page shown only with a mod or a DLC is read more only by advice that comes only with it.
        var gated = new Dictionary<string, string>
        {
            ["ColonyCouncil.AdvisorWorker_Firebreak"] = "Seasonal Weather's wildfires (WeatherDisasters.Active)",
            ["ColonyCouncil.AdvisorWorker_Toilets"] = "Dubs Bad Hygiene's bladder need",
            ["ColonyCouncil.AdvisorWorker_Washing"] = "Dubs Bad Hygiene's hygiene need",
            ["ColonyCouncil.AdvisorWorker_WaterSickness"] = "Dubs Bad Hygiene's water sicknesses",
            ["ColonyCouncil.AdvisorWorker_NobleBedroom"] = "Royalty's titles (ModsConfig.RoyaltyActive)",
            ["ColonyCouncil.AdvisorWorker_FaithSplit"] = "Ideology's faiths (Faiths.On)",
            ["ColonyCouncil.AdvisorWorker_NoGuide"] = "Ideology's faiths (Faiths.On)"
        };
        foreach (var a in advice)
        {
            string dn = a.Element("defName")?.Value, art = a.Element("article")?.Value, worker = a.Element("workerClass")?.Value;
            if (art == null) continue;
            C(pages.ContainsKey(art), $"{dn} reads more on {art}, a page");
            if (!pages.TryGetValue(art, out var page)) continue;
            bool onlySome = page.Element("mods") != null || !string.IsNullOrEmpty(page.Element("dlc")?.Value);
            if (onlySome) C(worker != null && gated.ContainsKey(worker), $"{dn} reads more on {art}, shown only with a mod or DLC: its advice comes only with it");
        }
        var snow = advice.FirstOrDefault(a => a.Element("defName")?.Value == "Rimfolk_Adv_SnowPaths");
        C(snow?.Element("article")?.Value == "Council_Alm_C_Weather", "the advice for deep snow reads more on Rimfolk's weather page, shown in every game");
        C(pages.TryGetValue("Council_Alm_C_Weather", out var weather) && Text(weather).Contains("Deep snow at home") && Text(weather).Contains("Mark the paths"),
            "the weather page says when the advice for deep snow comes and what its button does");
        string y4 = Code("Dilemmas/YearFourMath.cs");
        C(Regex.IsMatch(y4, @"SnowShare\s*=\s*0\.3f") && Regex.IsMatch(y4, @"SnowAreaSmall\s*=\s*20") && Regex.IsMatch(y4, @"SnowMelts\s*=\s*5f") && Regex.IsMatch(y4, @"SnowCellsMost\s*=\s*400"),
            "the weather page's numbers for deep snow are the code's (three tenths, 20 cells, 5 °C, 400 cells)");

        // ================= The letter after an update =================

        C(WhatsNewMath.Compare("0.360.0", "0.359.0") > 0 && WhatsNewMath.Compare("0.359.0", "0.360.0") < 0 && WhatsNewMath.Compare("0.360.0", "0.360.0") == 0,
            "versions compare by their numbers");
        C(WhatsNewMath.Compare("0.360.0", "0.36.0") > 0 && WhatsNewMath.Compare("0.360.1", "0.360.0") > 0 && WhatsNewMath.Compare("1.0", "0.999.9") > 0,
            "each part of a version compares as a number, not as text");
        C(WhatsNewMath.Compare("", "0.360.0") == null && WhatsNewMath.Compare("0.36x", "0.360.0") == null && WhatsNewMath.Compare(null, null) == null,
            "something that isn't a version compares as nothing");
        var versions = new List<string> { "0.360.0", "0.359.0", "0.358.0", "0.357.0", "", "" };
        C(WhatsNewMath.MissedBesidesNewest(versions, "0.357.0").SequenceEqual(new[] { 1, 2 }), "after three updates, the letter names the two besides the newest");
        C(WhatsNewMath.MissedBesidesNewest(versions, "0.359.0").Count == 0, "after one update, it names none besides the newest");
        C(WhatsNewMath.MissedBesidesNewest(versions, "0.360.0").Count == 0 && WhatsNewMath.MissedBesidesNewest(versions, "0.361.0").Count == 0,
            "the same version, or a newer one (back to an older Rimfolk), names none");
        C(WhatsNewMath.MissedBesidesNewest(versions, "").Count == 0 && WhatsNewMath.MissedBesidesNewest(versions, null).Count == 0,
            "with no version seen before, it names none");
        C(WhatsNewMath.MissedBesidesNewest(versions, "0.100.0").SequenceEqual(new[] { 1, 2, 3 }), "it stops at the first round without a version");
        C(WhatsNewMath.MissedBesidesNewest(new List<string> { "0.360.0", "0.358.5", "0.358.0" }, "0.358.2").SequenceEqual(new[] { 1 }),
            "a version seen that no round has (a fix between rounds) still counts what came after it");
        C(WhatsNewMath.Named(3) == 3 && WhatsNewMath.Named(WhatsNewMath.MostNamed + 5) == WhatsNewMath.MostNamed && WhatsNewMath.Named(-1) == 0,
            "at most a few are named, the rest counted");
        C(WhatsNewMath.MostNamed >= 5 && WhatsNewMath.MostNamed <= 12, $"the letter names a handful at most ({WhatsNewMath.MostNamed})");
        string whatsNew = NoComments(Code("UI/WhatsNew.cs"));
        string tick = Between(whatsNew, "public override void GameComponentTick()", "/// <summary>The update letter");
        int seenAt = tick.IndexOf("lastSeenVersion", StringComparison.Ordinal), markAt = tick.IndexOf("WhatsNew.MarkSeen()", StringComparison.Ordinal);
        C(seenAt >= 0 && markAt > seenAt && tick.Contains("WhatsNew.Send(seen)"), "the letter is given the version seen before, read before it is marked seen");
        C(whatsNew.Contains("WhatsNewMath.MissedBesidesNewest(") && whatsNew.Contains("\"CC_WhatsNew_AlsoSince\"") && whatsNew.Contains("\"CC_WhatsNew_AndMore\""),
            "the letter names the other updates missed, and counts the rest");
        C(keyed.TryGetValue("CC_WhatsNew_AlsoSince", out var also) && also.Contains("{SEEN}") && keyed.TryGetValue("CC_WhatsNew_AndMore", out var more) && more.Contains("{COUNT}"),
            "the letter's new lines have their words");
        C(keyed.TryGetValue("CC_Settings_WhatsNewLetter_Tip", out var wt) && wt.Contains("other updates since you last played"), "the letter's setting says it names the updates missed");

        // ================= Windows within a 1280 by 720 screen =================

        // A window's own size, where it is a plain number, fits a 1280 by 720 screen at interface scale 1 with room for
        // the bottom bar (the frame keeps a moving window on the screen, but not with Rimfolk's moving windows off); a
        // taller or wider one is held to the screen with Mathf.Min, as most are.
        var sizeRx = new Regex(@"InitialSize\s*=>\s*new Vector2\(\s*([0-9.]+)f\s*,\s*([0-9.]+)f\s*\)");
        int sized = 0;
        foreach (var file in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in sizeRx.Matches(File.ReadAllText(file)))
            {
                sized++;
                float w = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                float h = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                C(w <= 1260f && h <= 680f, $"{Path.GetFileName(file)}: a window of {w} by {h} fits a 1280 by 720 screen");
            }
        C(sized >= 5, $"read the windows' plain sizes ({sized})");
        C(Code("Colonies/NewcomersWindow.cs").Contains("Mathf.Min(790f, UI.screenHeight - 40f)") && Code("World/NeighboursPanel.cs").Contains("Mathf.Min(860f, UI.screenHeight - 40f)")
          && Code("Camps/CampUI.cs").Contains("Mathf.Min(720f, UI.screenHeight - 40f)"), "the newcomers', the letter's and the camp's windows are held to the screen");

        // ================= The colony news dialog: its words translated once =================

        string news = Code("UI/News.cs");
        string dialog = Between(news, "public class Dialog_News", "private static Color Tint(");
        string drawing = Between(dialog, "protected override void DoFramedContents(", "private static Color Tint(");
        C(dialog.Length > 0 && drawing.Length > 0, "found the colony news dialog's drawing");
        C(!Regex.IsMatch(drawing, @"""\w+""\.Translate\(\)"), "the colony news dialog translates no fixed words while it draws");
        C(Regex.IsMatch(dialog, @"intro = ""CC_News_Intro""\.Translate\(\)") && Regex.IsMatch(dialog, @"goLabel = ""CC_News_Go""\.Translate\(\)"),
            "its words are translated when it opens");

        return n;
    }

    private static int Words(string text) => string.IsNullOrWhiteSpace(text) ? 0 : text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static string Shorten(string text) => text.Length <= 50 ? text : text.Substring(0, 50) + "...";
}
