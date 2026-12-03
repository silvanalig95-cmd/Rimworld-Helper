using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Hired help in the council window and the settings gear in every window (the player, 3 December 2026: "the hired help
/// doesn't make sense under the defense menu, since it doesn't just include defensive options"; "i know we added quicker
/// shortcuts to the rimfolk settings somewhere, but i can't find them"). Hired help is the council window's fifth view
/// with its address, "?" and Almanac page kept; the council's five tabs show their names at the window's least width in
/// both looks, and with a larger text; the defense window is its one view again, with a card that opens Hired help; every
/// view's header in the four windows has a gear beside its "?" that opens Rimfolk's settings at the part about the page,
/// or at the top, its picture the game's gear with Rimfolk's own as the fallback.
/// </summary>
public static class HiredMoveTests
{
    /// <summary>
    /// The council's tab labels at the Small font, about: "This week (12)" with a count of what waits, "People",
    /// "Council (4)" with petitions and wishes, "Colony", "Hired help".
    /// </summary>
    private static readonly float[] CouncilNames = { 90f, 44f, 72f, 44f, 64f };

    /// <summary>The largest text the player can choose (AlmanacLayoutMath.Scale, Larger): the tabs measured with it too, as a margin.</summary>
    private const float LargerText = 1.32f;

    /// <summary>The gap between Rimfolk's own tabs (WindowTabs.OwnTabGap), and the least a tab shrinks to (OwnTabLeast).</summary>
    private const float OwnTabGap = 4f, OwnTabLeast = 44f;

    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "hired help moved, the gear: " + what);
        }
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        bool Same(IEnumerable<string> a, params string[] b) => a.SequenceEqual(b);

        // ================= Hired help: the council window's fifth view =================

        C(Same(PagesMath.CouncilSections, "Week", "People", "Council", "Colony", "Hired") && Same(PagesMath.ViewsOf(RimfolkWindow.Council), "Week", "People", "Council", "Colony", "Hired"),
            "the council window's five views: This week, People, Council, Colony, Hired help");
        C(PagesMath.ViewsOf(RimfolkWindow.Council).Count <= PagesMath.MaxViews && PagesMath.MaxViews == 5, "five views, the most a window has (the region's seven aside)");
        var hired = PagesMath.All.Single(p => p.name == "Hired");
        C(hired.window == RimfolkWindow.Council && hired.section == "Hired" && Same(PagesMath.PagesIn(RimfolkWindow.Council, "Hired"), "Hired"),
            "the page Hired is in the council window, a view of its own without modes");
        C(PagesMath.WindowOf("Hired") == RimfolkWindow.Council && PagesMath.Resolve("hired") == "Hired" && PagesMath.IsPage("Hired"), "its address is kept: \"Hired\", in any case");
        C(PagesMath.IsView("Hired", out var vw, out var vv) && vw == RimfolkWindow.Council && vv == "Hired", "Hired is the council's view by name");
        C(PagesMath.ArticleOf("Hired") == "Council_Alm_C_Diplomacy", "its \"?\" still opens the diplomacy article, on bounties and hired help");
        C(!PagesMath.Moved.ContainsKey("Hired"), "the address is the page's own, not an old name leading elsewhere");
        string council = Code("UI/MainTabWindow_Council.cs");
        C(council.Contains("case \"Hired\": HiredBoard.Draw(content, map); break;"), "the council window draws the board");
        C(Regex.Matches(council, @"case ""Hired"": return HiredUi\.BoardIcon;").Count == 2, "its tab and its header carry the board's icon");
        C(council.Contains("Nav.Observe(RimfolkWindow.Council, page"), "back and forward keep its place in the council window");
        string pages = Code("UI/Pages.cs");
        C(!pages.Contains("MainTabWindow_Defenses.Select("), "the defense window takes no page to select: it has the one");
        var keyed = Keyed(root, "Rimfolk_HiredMove.xml");
        var hiredKeys = Keyed(root, "Rimfolk_Hired.xml");
        C(keyed.ContainsKey("CC_View_Tip_Hired") && !hiredKeys.ContainsKey("CC_Tab_Hired_Tip") && hiredKeys["CC_Tab_Hired"] == "Hired help",
            "its tab is named Hired help, its tooltip the council's view tip; the defense tab's tooltip is gone");
        C(hiredKeys["CC_Hire_Deal_OnBoard"].Contains("council window's Hired help"), "a letter's \"hire guards\" points to the council window now");
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Diplomacy.xml"))
                         + File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Guide.xml"));
        C(almanac.Contains("The council window's fifth view, Hired help") && almanac.Contains("The council window's five views") && !almanac.Contains("The Defense window's second view"),
            "the Almanac says where Hired help is");
        C(File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Council_Misc.xml")).Contains("The colony's own life in five views"), "the council button's description counts five views");

        // ================= The council's five tabs fit =================

        // Rimfolk's own look: the window in its frame, the tabs along the body's top inside its rounded corners
        // (WindowTabs.DrawOwn). Each tab shows its name: with its icon where all fit, else the words alone (SkinMath.WordsOnly).
        float least = FramedWindowsMath.Keys.Single(k => k.key == FramedWindowsMath.Council).leastW;
        C(least == 680f, $"the council window's least width is 680 ({least:0})");
        foreach (float w in new[] { least, 720f, 1010f, 1280f, 1766f })
            foreach (float scale in new[] { 1f, LargerText })
            {
                float room = WindowFrameMath.BodyWidth(w, true) - 2f * SkinMath.RadiusCard;
                var natural = CouncilNames.Select(l => SkinMath.TabWidth(l * scale, true)).ToArray();
                var words = CouncilNames.Select(l => SkinMath.TabWidth(l * scale, false)).ToArray();
                bool withIcons = SkinMath.RowWidth(natural, 5, OwnTabGap) <= room;
                bool wordsOnly = SkinMath.WordsOnly(natural, words, 5, room, OwnTabGap);
                C(withIcons || wordsOnly, $"own look at {w:0} wide, text at {scale:0.00}: the five tabs show their names ({SkinMath.RowWidth(natural, 5, OwnTabGap):0} with icons, {SkinMath.RowWidth(words, 5, OwnTabGap):0} words alone, of {room:0})");
                if (scale == 1f) C(withIcons, $"own look at {w:0} wide: each tab its icon and its name");
                var tx = new float[5];
                var tw = new float[5];
                float used = SkinMath.Tabs(wordsOnly ? words : natural, 5, room, OwnTabGap, OwnTabLeast, tx, tw);
                C(used <= room + 0.5f && tw.All(t => t >= OwnTabLeast - 0.01f), $"own look at {w:0} wide, text at {scale:0.00}: the row stays inside the panel ({used:0} of {room:0})");
            }

        // The game's look: the window in its frame (the corner in the title bar, the tabs the body's width) at its least,
        // and the docked tab window beside the corner on the screens the game runs on.
        foreach (float w in new[] { least, 720f, 1010f })
        {
            float tab = WindowLayoutMath.TabWidth(WindowFrameMath.BodyWidth(w, false), 5);
            foreach (float scale in new[] { 1f, LargerText })
                C(CouncilNames.All(l => WindowLayoutMath.NameFits(tab, l * scale) || WindowLayoutMath.NameAloneFits(tab, l * scale)),
                    $"game's look in its frame at {w:0} wide, text at {scale:0.00}: the five tabs show their names ({tab:0} each)");
            if (w >= 1010f) C(CouncilNames.All(l => WindowLayoutMath.NameFits(tab, l)), $"game's look in its frame at {w:0}: each tab its icon and its name");
        }
        float corner = WindowLayoutMath.CornerWidth();
        foreach (var (pw, ph) in new[] { (1280f, 720f), (1366f, 768f), (1920f, 1080f), (2560f, 1440f), (3840f, 2160f) })
            foreach (bool large in new[] { false, true })
            {
                WindowLayoutMath.Size(pw, ph, large, out float w, out _);
                float tab = WindowLayoutMath.TabWidth(WindowLayoutMath.TabsRoom(w, corner), 5);
                C(CouncilNames.All(l => WindowLayoutMath.NameFits(tab, l)), $"game's look docked on {pw}x{ph}{(large ? ", large" : "")}: each tab its icon and its name ({tab:0} each)");
                C(CouncilNames.All(l => WindowLayoutMath.NameFits(tab, l * LargerText) || WindowLayoutMath.NameAloneFits(tab, l * LargerText)),
                    $"game's look docked on {pw}x{ph}{(large ? ", large" : "")}, larger text: the names still show");
            }

        // ================= The defense window: one view, and a card to Hired help =================

        C(Same(PagesMath.PagesIn(RimfolkWindow.Defense), "Defenses") && Same(PagesMath.ViewsOf(RimfolkWindow.Defense), "Defense") && !PagesMath.HasViews(RimfolkWindow.Defense),
            "the defense window has the one view, Defenses");
        string defense = Code("UI/MainTabWindow_Defenses.cs");
        C(!defense.Contains("HiredBoard") && !defense.Contains("\"Hired\"") && Regex.Matches(defense, @"tabs\.Add\(").Count == 1,
            "it draws one tab, as the windows with one view do, and no board");
        C(defense.Contains("Nav.Observe(RimfolkWindow.Defense, \"Defenses\", Drawer.Current(RimfolkWindow.Defense))") && defense.Contains("ViewHead.Draw("),
            "its page keeps its header and its place in back and forward");
        string panel = Code("UI/DefensePanel.cs");
        int enemies = panel.IndexOf("y = BountyPanels.DefenseSection(", StringComparison.Ordinal), card = panel.IndexOf("y = HiredCard(", StringComparison.Ordinal),
            fight = panel.IndexOf("y = Fight(m,", StringComparison.Ordinal);
        C(enemies > 0 && card > enemies && fight > card, "the card sits under the enemies on the land, above who fights");
        string hiredCard = Method(panel, "private static float HiredCard(");
        C(hiredCard.Contains("Pages.Open(\"Hired\")") && hiredCard.Contains("UiKit.ActButton("), "its button opens Hired help in the council window");
        C(hiredCard.Contains("HiredUi.BoardIcon") && hiredCard.Contains("HiredUi.KindIcon(") && panel.Contains("HiredKinds = { HiredWork.Guards, HiredWork.Escort, HiredWork.Bounty }"),
            "the board's icon and the three kinds by their own icons");
        C(hiredCard.Contains("c.Live") && hiredCard.Contains("c.home != map"), "what is under way counted at this home only");
        C(Regex.Matches(hiredCard, @"\?\?= ""CC_DefHired_").Count == 4 && hiredCard.Contains("hiredLiveFor != all"), "its words made once, the count's line when the count changes");
        foreach (var k in Regex.Matches(hiredCard, "\"(CC_DefHired_[A-Za-z]+)\"").Select(m => m.Groups[1].Value).Distinct())
            C(keyed.ContainsKey(k), "a word for " + k);
        C(keyed["CC_DefHired_Title"] == "Guards, escorts and bounties" && keyed["CC_DefHired_Open"] == "Hired help" && keyed["CC_DefHired_Live"].Contains("{COUNT}"),
            "the card's title, its count and its button in plain words");
        foreach (var k in new[] { "Guards", "Escort", "Bounty" }) C(hiredKeys.ContainsKey("CC_Hire_Ask_" + k), "each kind's tooltip is its tile's name: " + k);

        // ================= The settings gear =================

        var sections = new HashSet<string>(SettingsCatalog.All.Select(e => e.section).Where(s => s != null));
        C(PagesMath.SettingsTop == SettingsCatalog.All[0].section, $"the top of the settings is their first part ({PagesMath.SettingsTop})");
        foreach (var p in PagesMath.All)
        {
            string s = PagesMath.SettingsOf(p.name);
            C(s != null && sections.Contains(s), $"the gear on {p.name} opens a part of the settings that exists ({s})");
        }
        foreach (RimfolkWindow w in new[] { RimfolkWindow.Council, RimfolkWindow.World, RimfolkWindow.Defense, RimfolkWindow.Planning })
            C(sections.Contains(PagesMath.WindowSettings(w)), $"the {w} window's own part of the settings exists ({PagesMath.WindowSettings(w)})");
        C(PagesMath.SettingsOf("Defenses") == "CC_SetSec_Defense" && PagesMath.SettingsOf("Weather") == "CC_SetSec_Weather" && PagesMath.SettingsOf("Gods") == "CC_SetSec_Gods"
          && PagesMath.SettingsOf("Map") == "CC_SetSec_Region" && PagesMath.SettingsOf("Rooms") == "CC_SetSec_Planner" && PagesMath.SettingsOf("Table") == "CC_SetSec_Lives",
            "each page at the part about it: the defense, the weather, the gods, the region, the room planner, people's lives");
        C(PagesMath.SettingsOf("Hired") == PagesMath.SettingsTop && PagesMath.SettingsOf("Nowhere") == PagesMath.SettingsTop && PagesMath.SettingsOf(null) == PagesMath.SettingsTop
          && PagesMath.SettingsOf("Almanac") == PagesMath.SettingsTop, "where no part fits (Hired help, an unknown page, the Almanac), the top");
        C(PagesMath.SettingsOf("roster") == PagesMath.SettingsOf("Table") && PagesMath.SettingsOf("World") == PagesMath.SettingsOf("Map"), "an old name's gear is its page's");

        // Every window's views carry the gear.
        C(council.Contains("h.settings = PagesMath.SettingsOf(page);"), "the council window's views carry the gear");
        C(Code("UI/MainTabWindow_Planning.cs").Contains("h.settings = PagesMath.SettingsOf(page);"), "the planning window's views carry the gear");
        C(defense.Contains("settings = PagesMath.SettingsOf(Page0)"), "the defense window's view carries the gear");
        foreach (var (file, view) in new[] { ("UI/WeatherPage.cs", "Weather"), ("UI/Region/PeoplesView.cs", "Peoples"), ("UI/Region/HereAndAwayView.cs", "HereAndAway"),
                     ("UI/Region/WorldEventsView.cs", "Events"), ("Gods/GodLorePage.cs", "Gods"), ("UI/WorldPages.cs", "History") })
            C(Code(file).Contains($"settings = PagesMath.SettingsOf(RegionView.{view})"), $"the region window's {view} view carries the gear");
        string map = Code("UI/Region/MapView.cs");
        int help = map.IndexOf("UiKit.HelpButton(", StringComparison.Ordinal), gear = map.IndexOf("UiKit.SettingsButton(", StringComparison.Ordinal);
        C(help > 0 && gear > help && map.Contains("PagesMath.SettingsOf(RegionView.Map)"), "the map's row of lenses has the gear left of its \"?\"");
        // Any header that draws a "?" has the gear beside it: none made without one.
        foreach (var f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            string code = File.ReadAllText(f);
            foreach (Match m in Regex.Matches(code, @"new ViewHeadModel \{[^}]*article = [^}]*\}"))
                C(m.Value.Contains("settings = "), $"{Path.GetFileName(f)}: a header with its \"?\" has its gear");
        }

        // Drawn beside the "?", as large, lit the same, in both looks.
        string views = Code("UI/UiKitViews.cs");
        string button = Method(views, "public static void SettingsButton("), helpButton = Method(views, "public static void HelpButton(");
        foreach (var part in new[] { "RoundBox(r, over ? RaisedHover : Raised, over ? WithAlpha(Accent, 0.7f) : Edge, SkinMath.RadiusCard)",
                     "Widgets.DrawBoxSolidWithOutline(r, over ? CardHover : CardFill, over ? WithAlpha(Gold, 0.7f) : CardBorder)" })
            C(button.Contains(part) && helpButton.Contains(part), "the gear's box is the \"?\"'s: " + part.Substring(0, 24));
        C(button.Contains("SettingsWindow.Open(key)") && button.Contains("TooltipHandler.TipRegion(") && button.Contains("SoundDefOf.Click"), "a click opens the settings at its part; a tooltip; the click's sound");
        C(views.Contains("SettingsButton(new Rect(gearAt, rect.y + 6f, ViewHeadMath.Help, ViewHeadMath.Help), settings)"), "in the header, as large as the \"?\"");
        C(keyed["CC_Gear_Tip"].Contains("{PART}") && keyed.ContainsKey("CC_Gear_TipTop"), "its tooltip names the part, or says the top");

        // Its picture: the game's own gear, loaded softly once; Rimfolk's glyph where the game has none.
        string kit = Code("UI/UiKit.cs");
        C(kit.Contains("ContentFinder<Texture2D>.Get(\"UI/Buttons/OpenInspectSettings\", false)") && kit.Contains("public static readonly Texture2D GameGear"),
            "the game's gear, loaded softly in a static field");
        C(kit.Contains("public static readonly Texture2D OwnGear = Load(\"Settings\")") && kit.Contains("public static Texture2D Gear => GameGear ?? OwnGear;"),
            "Rimfolk's own gear as the fallback");
        int icons = kit.IndexOf("public static class Icons", StringComparison.Ordinal);
        C(icons > 0 && kit.LastIndexOf("[StaticConstructorOnStartup]", icons, StringComparison.Ordinal) > kit.LastIndexOf("}", icons, StringComparison.Ordinal),
            "the icons are loaded on the game's start");
        C(File.Exists(Path.Combine(root, "Textures", "ColonyCouncil", "Icons", "Settings.png")) && File.ReadAllText(Path.Combine(root, "Tools", "make_icons.py")).Contains("(\"Settings\", g_settings)"),
            "Rimfolk's gear is drawn by the icon script");
        C(button.Contains("Icons.Gear") && button.Contains("LabelFit(r, \"*\""), "with neither picture, a mark in its place");

        // The gear's place: left of the "?", the stat ending before it, dropped where the header has no room for both.
        float hx = ViewHeadMath.HelpX(600f, 0f, ViewHeadMath.IconSpace, true, out float gx, out float right);
        C(Math.Abs(gx + ViewHeadMath.Help + ViewHeadMath.GearGap - hx) < 0.01f && right <= gx - ViewHeadMath.HelpGap + 0.01f && hx + ViewHeadMath.Help <= 600.01f,
            $"the gear left of the \"?\", the stat ending before the gear ({gx:0}, {hx:0}, {right:0})");
        ViewHeadMath.HelpX(600f, 0f, ViewHeadMath.IconSpace, out float plain);
        C(Math.Abs(plain - (hx - ViewHeadMath.HelpGap)) < 0.01f, "without the gear, as before");
        ViewHeadMath.HelpX(80f, 0f, ViewHeadMath.IconSpace, true, out float narrowGear, out _);
        C(narrowGear < 0f, "a header too narrow for both keeps the \"?\" and drops the gear");
        float rx = ViewHeadMath.HelpX(600f, 120f, ViewHeadMath.IconSpace, true, out float gx2, out _);
        C(rx + ViewHeadMath.Help <= 480.01f && gx2 >= ViewHeadMath.IconSpace, "beside a page's own controls on the right, both stay left of them");

        // The shortcuts that were there stay.
        C(File.ReadAllText(Path.Combine(src, "UI", "SettingsWindow.cs")).Contains("public static void Open(string section = null)"), "the settings still open from the panels, the portraits and the key");
        return n;
    }

    /// <summary>A method's text, from its signature to the next method's (or the class's end).</summary>
    private static string Method(string code, string signature)
    {
        int at = code.IndexOf(signature, StringComparison.Ordinal);
        if (at < 0) return "";
        int next = Regex.Match(code.Substring(at + signature.Length), @"\n        (public|private|internal) ").Index;
        return next > 0 ? code.Substring(at, signature.Length + next) : code.Substring(at);
    }

    private static Dictionary<string, string> Keyed(string root, string file) =>
        XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", file)).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
