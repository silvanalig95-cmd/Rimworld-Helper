using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of a new player's first days of 2 December 2026 (docs/review-first-days.md), each finding kept fixed: someone
/// who has never seen Rimfolk on their computer and loads a save that already had it gets the welcome letter, not "updated
/// since you last played" with the newest round; the update letter is no question to keep the next one waiting; "Start here"
/// and the welcome letter say when the first wishes, meeting, dilemmas, events, election and camps come, by the same days
/// the code waits; both say the panels stand in for the game's alert list and resource list, as the settings ship; the
/// portrait library is said to be optional and not part of Rimfolk, wherever a new player meets it; and the settings rows
/// that read oddly to a newcomer say what they are about.
/// </summary>
public static class ReviewFirstDaysTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the first days: " + what);
        }

        // ================= The letter on loading a save =================

        C(WhatsNewMath.OnLoad("0.382.0", "0.382.0", true, true) == WhatsNewOnLoad.Nothing, "the version seen is the one running: nothing");
        C(WhatsNewMath.OnLoad("", "0.381.0", true, true) == WhatsNewOnLoad.Nothing, "no version from the game: nothing");
        C(WhatsNewMath.OnLoad("0.382.0", "0.381.0", true, true) == WhatsNewOnLoad.Update, "an update since the version seen: the update letter");
        C(WhatsNewMath.OnLoad("0.382.0", "", true, true) == WhatsNewOnLoad.Welcome, "no version ever seen here, a save that had Rimfolk: the welcome letter");
        C(WhatsNewMath.OnLoad("0.382.0", null, true, true) == WhatsNewOnLoad.Welcome, "no version ever seen (null): the welcome letter");
        C(WhatsNewMath.OnLoad("0.382.0", "  ", true, true) == WhatsNewOnLoad.Welcome, "a blank version seen counts as none");
        C(WhatsNewMath.OnLoad("0.382.0", "", false, true) == WhatsNewOnLoad.MarkSeen, "a save Rimfolk was just added to: its own welcome letter comes, so only marked seen");
        C(WhatsNewMath.OnLoad("0.382.0", "0.381.0", false, true) == WhatsNewOnLoad.MarkSeen, "an update on a save Rimfolk was just added to: only marked seen");
        C(WhatsNewMath.OnLoad("0.382.0", "0.381.0", true, false) == WhatsNewOnLoad.MarkSeen, "the letter switched off: only marked seen");
        C(WhatsNewMath.OnLoad("0.382.0", "", true, false) == WhatsNewOnLoad.MarkSeen, "the letter switched off, no version seen: only marked seen");

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));

        string whatsNew = Code(Path.Combine("UI", "WhatsNew.cs"));
        C(whatsNew.Contains("WhatsNewMath.OnLoad(WhatsNew.Version, s?.lastSeenVersion"), "the letter on loading is decided by WhatsNewMath.OnLoad");
        C(Regex.IsMatch(whatsNew, @"if \(welcomeInstead\) WelcomeLetter\.Send\(\);\s*else WhatsNew\.Send\(seen\);"), "the welcome letter is sent instead of the update letter when due");
        C(Code(Path.Combine("Lean", "LetterGap.cs")).Contains("!(l is ChoiceLetter_WhatsNew)"), "the update letter is no question: the next one doesn't wait half a day for it");

        // ================= Start here and the welcome letter: the first days by the code's own numbers =================

        var keyed = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var el in XDocument.Load(file).Root!.Elements())
                keyed[el.Name.LocalName] = el.Value;
        string welcome = keyed.TryGetValue("CC_Welcome_Text", out var w) ? w : "";

        var guide = XDocument.Load(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Guide.xml"));
        var start = guide.Root!.Elements().FirstOrDefault(e => e.Element("defName")?.Value == "Council_Alm_StartHere");
        C(start != null, "found Start here");
        if (start == null) return n;
        var firstDays = start.Element("sections")?.Elements().FirstOrDefault(s => s.Element("heading")?.Value == "Your first days");
        var points = firstDays?.Element("points")?.Elements().Select(e => e.Value).ToList() ?? new List<string>();
        string quiet = points.FirstOrDefault(p => p.StartsWith("A new colony starts quietly")) ?? "";
        C(quiet.Length > 0, "Start here's first days open with when things begin");
        C(points.Count > 0 && points[0] == quiet, "... as its first point");

        int Num(string rel, string pattern, string what)
        {
            var m = Regex.Match(Code(rel), pattern);
            C(m.Success, "found " + what + " in " + rel);
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }
        string[] words = { "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
        string Word(int d) => d >= 0 && d < words.Length ? words[d] : d.ToString();

        int wishDays = Num("CouncilGameComponent.cs", @"TicksGame < GenDate\.TicksPerDay \* (\d+)\) return null;", "the wishes' first days");
        int meetDays = Num(Path.Combine("Ambitions", "Ambitions.cs"), @"Mathf\.Min\((\d+)f, Settings\.daysBetweenMeetings\)", "the first meeting's days");
        int dilemmaDays = Num(Path.Combine("Dilemmas", "Dilemmas.cs"), @"if \(now < GenDate\.TicksPerDay \* (\d+)\) return;", "the dilemmas' first days");
        int electionDays = Num(Path.Combine("Offices", "Offices.cs"), @"TicksGame >= GenDate\.TicksPerDay \* (\d+)\)", "the first election's days");
        int campDays = Num(Path.Combine("Camps", "CampTracker.cs"), @"GenDate\.DaysPassed < (\d+)\) return \(""early""", "the camps' first days");
        int landingDays = Num(Path.Combine("Colonies", "LandingMath.cs"), @"OfferDays = (\d+);", "the days another landing site is offered");

        C(quiet.Contains("first wishes come after " + Word(wishDays) + " days"), $"Start here: the first wishes after {wishDays} days, as the code waits");
        C(quiet.Contains("first meets on an evening after about " + Word(meetDays)), $"Start here: the first meeting after about {meetDays} days");
        C(quiet.Contains("come after about " + Word(dilemmaDays)), $"Start here: the first dilemmas after about {dilemmaDays} days");
        C(quiet.Contains("first election after " + Word(electionDays)), $"Start here: the first election after {electionDays} days");
        C(campDays == 20 && quiet.Contains("from about the twentieth day"), "Start here: camps from about the twentieth day, as the camps wait");
        C(quiet.Contains("For " + Word(landingDays) + " days after landing") && quiet.Contains("\"" + keyed.GetValueOrDefault("CC_Landing_Menu", "?") + "\""),
            "Start here names the menu's other landing site by its label and its days");
        C(welcome.Contains("the first wishes come after " + Word(wishDays) + " days") && welcome.Contains("council first meets after about " + Word(meetDays)),
            "the welcome letter: the first wishes and the first meeting by the code's days");
        C(welcome.Contains("In a new colony"), "the welcome letter says the quiet start is a new colony's (a save Rimfolk is added to is past it)");

        // Rimfolk's own events the storyteller draws: none before the fourth day, so "about five" holds.
        int earliest = EarliestDrawnEvent(root);
        C(earliest >= 4 && earliest <= 6, $"Rimfolk's earliest drawn event comes from day {earliest}, about the fifth");

        // ================= The panels that stand in for the game's lists =================

        string settings = Code("CouncilSettings.cs");
        C(settings.Contains("public bool hudHideGameAlerts = true;") && settings.Contains("public bool hudHideGameResources = true;"),
            "the game's alert list and resource list step aside for the panels as shipped (what the texts say)");
        string panels = points.FirstOrDefault(p => p.StartsWith("The panels on the map are Rimfolk's")) ?? "";
        C(panels.Contains("The Alerts panel stands in for the game's alert list") && panels.Contains("Inventory panel for its resource list"),
            "Start here: the Alerts and Inventory panels stand in for the game's lists");
        C(panels.Contains("on-screen panels"), "Start here leads to the panels' own page");
        C(welcome.Contains("Alerts and Inventory panels stand in for the game's alert list and resource list"), "the welcome letter says so too");
        string layout = Code(Path.Combine("Hud", "HudLayout.cs"));
        C(Regex.Matches(layout, @"st\.on = false;").Count == 1 && Regex.IsMatch(layout, @"case Following:[^}]*st\.on = false;"),
            "every panel but Following is on as shipped (the eight Start here names)");

        // ================= The portrait library: optional, not part of Rimfolk =================

        var portraits = start.Element("sections")?.Elements().FirstOrDefault(s => s.Element("heading")?.Value == "Portraits");
        string portraitText = portraits?.Value ?? "";
        C(portraitText.Contains("Painted pictures are optional and not part of Rimfolk"), "Start here: the painted pictures are optional and not part of Rimfolk");
        C(!portraitText.Contains("portrait scripts") && !portraitText.Contains("Rimfolk's portrait library"),
            "Start here names no portrait scripts and no library of Rimfolk's own");
        C(keyed.GetValueOrDefault("CC_SetNote_PortraitLibrary", "").Contains("Rimfolk comes without pictures"), "the library's line in the settings: Rimfolk comes without pictures");
        C(keyed.GetValueOrDefault("CC_Settings_PortraitLibrary_Tip", "").Contains("Rimfolk comes without pictures")
          && !keyed.GetValueOrDefault("CC_Settings_PortraitLibrary_Tip", "").Contains("the player's own pack"), "the library's tooltip: no pack of one player's own");
        C(keyed.GetValueOrDefault("CC_SetNote_PortraitFolder", "").StartsWith("Optional"), "the library folder's line says it is optional");
        C(!keyed.GetValueOrDefault("CC_Settings_PortraitFolder_Tip", "").Contains("next batches"), "the folder's tooltip names no batches of one player's own");

        // ================= Settings rows a newcomer can read =================

        C(keyed.GetValueOrDefault("CC_Settings_OutsiderChatterFrequency", "") == "How often colonists talk with outsiders by themselves",
            "the outsiders' chatter slider says who talks with whom");
        C(!keyed.GetValueOrDefault("CC_SetNote_HudClassic", "").Contains("backup"), "the classic panels' line says what they look like, not whose backup they are");
        return n;
    }

    /// <summary>The earliest day any of Rimfolk's incidents with a chance of their own can be drawn (parents' values inherited).</summary>
    private static int EarliestDrawnEvent(string root)
    {
        var named = new Dictionary<string, XElement>();
        var defs = new List<XElement>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(file);
            }
            catch (Exception)
            {
                continue;
            }
            foreach (var el in doc.Root!.Elements().Where(e => e.Name.LocalName == "IncidentDef"))
            {
                string name = (string)el.Attribute("Name");
                if (name != null) named[name] = el;
                defs.Add(el);
            }
        }
        string Get(XElement el, string tag)
        {
            for (int depth = 0; el != null && depth < 10; depth++)
            {
                var v = el.Element(tag)?.Value;
                if (v != null) return v;
                string parent = (string)el.Attribute("ParentName");
                el = parent != null && named.TryGetValue(parent, out var p) ? p : null;
            }
            return null;
        }
        int earliest = int.MaxValue;
        foreach (var el in defs)
        {
            if ((string)el.Attribute("Abstract") == "True") continue;
            float chance = float.TryParse(Get(el, "baseChance"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var c) ? c : 0f;
            if (chance <= 0f) continue;
            int day = (int)(float.TryParse(Get(el, "earliestDay"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0f);
            earliest = Math.Min(earliest, day);
        }
        return earliest == int.MaxValue ? -1 : earliest;
    }
}
