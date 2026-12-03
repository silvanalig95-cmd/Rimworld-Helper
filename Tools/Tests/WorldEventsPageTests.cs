using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The World events page (the player, 3 December 2026: "i really can't seem to find where in the rimworld menus i see current
/// world events? ... when i click it on the right, i land on the map with something selected, but i don't actually see where
/// on the map it is either. there should be a dedicated world event part of the ui somewhere ... Showing what the world event
/// is about, what happened as a result of it etc"): a view of the region window of its own, reached from the lines above the
/// letters, History's strip, the search, the advisor, the region button's words and the Almanac; every world event's card with
/// its parts; what a running one keeps of what came of it and what an ended one keeps of how it ended (saved, old saves load);
/// "Show on the map" that brings the region map round to the place and marks it, or points to it from the map's edge when it is
/// past the map (the save's timber rafts of Itla Lodge, town t29, beyond the map's reach); plain words, no countdown, no god.
/// </summary>
public static class WorldEventsPageTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the World events page: " + what);
        }
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(f).Root!.Elements())
                keyed[e.Name.LocalName] = e.Value;
        bool Plain(string s) => !s.Contains("—") && !s.Contains("!");
        bool NoCountdown(string t) => !Regex.IsMatch(t, @"\{DAYS\}|\b(in|within) \d+ (days|hours)\b|(\d|\{\d\}) (days?|hours?) (left|more|to go)\b");
        bool NoGod(string t) => !Regex.IsMatch(t, @"\{GOD\}|\bgods?\b", RegexOptions.IgnoreCase);

        string panel = Code("World/WorldSituationsPanel.cs");
        string view = Code("UI/Region/WorldEventsView.cs");
        string situations = Code("World/WorldSituations.cs");
        string situation = Code("World/WorldSituation.cs");
        string mapView = Code("UI/RegionMapView.cs");

        // ================= A view of its own in the region window =================
        C(PagesMath.TryGet("Events", out var page) && page.window == RimfolkWindow.World && page.section == "Events" && PagesMath.ViewsOf(RimfolkWindow.World).Contains("Events"),
            "World events is a view of the region window, its address \"Events\"");
        C(Code("UI/Region/RegionView.cs").Contains("Events = \"Events\"") && Code("UI/MainTabWindow_World.cs").Contains("Own(RegionView.Events, Icons.WorldEvent ?? Icons.World, 35f, WorldEventsView.Draw)"),
            "its tab, with the world events' icon, between Here and away and the Gods' book");
        C(keyed.TryGetValue("CC_Tab_Events", out var tab) && tab == "World events", "its tab reads \"World events\"");
        C(PagesMath.ViewsOf(RimfolkWindow.World).Count <= PagesMath.MaxViewsOf(RimfolkWindow.World) && PagesMath.MaxViewsOf(RimfolkWindow.World) == 7,
            "seven views in the region window since the weather joined it, its tabs still showing their names (LayoutTests)");
        string article = PagesMath.ArticleOf("Events");
        C(article == "Council_Alm_C_WorldSituations" && File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_WorldSituations.xml")).Contains("<defName>" + article + "</defName>"),
            "its \"?\" opens the Almanac's page on world events");

        // ================= Every way there =================
        string corner = Code("UI/WorldEventsCorner.cs");
        C(corner.Contains("if (l.id > 0) WorldEventsView.Show(l.id);") && corner.Contains("else Pages.Open(RegionView.Events);") && !corner.Contains("Cards.ShowOnMap"),
            "a line above the letters opens the page at its world event (no more the region map with its place out of sight); \"and N more\" opens the page");
        C(keyed.TryGetValue("CC_WorldCorner_ClickPage", out var clickPage) && clickPage.Contains("World events page") && !keyed.ContainsKey("CC_WorldCorner_ClickPlace"),
            "the line's tooltip says where a click goes");
        string history = Code("UI/WorldPages.cs");
        C(history.Contains("WorldEventsView.Show(s.id);") && history.Contains("Pages.Open(RegionView.Events);") && history.Contains("\"CC_WHist_AllEvents\""),
            "History's strip: a click on a world event opens it on the page, and a link at its right opens the page");
        C(Code("Advisor/AdvisorSignals5.cs").Contains("s.page = \"Events\";"), "the advisor's warning of a world event leads to the page");
        C(Code("UI/Search.cs").Contains("foreach (var view in PagesMath.ViewsOf(w))"), "the search finds it among the views, by its name");
        var misc = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Council_Misc.xml")).Root!.Elements().First(e => (string)e.Element("defName") == "Rimfolk_WorldButton");
        C(((string)misc.Element("description")).Contains("world events running and over"), "the region button's words (on the bar and under More) name the world events");
        C(keyed.TryGetValue("CC_Win_What_World", out var what) && what.Contains("world events"), "the corner's icon for the region window names them");
        string guide = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Guide.xml"));
        C(guide.Contains("The region window has seven views") && guide.Contains("World events: each one running or over"), "Start here names the view");
        string alm = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_WorldSituations.xml"));
        C(alm.Contains("The region window's World events tab has a page of its own for them") && alm.Contains("Show on the map"), "the Almanac's page on world events says where they are");
        C(view.Contains("Nav.Filters(RegionView.Events,") && view.Contains("public static void Show(int situationId)") && view.Contains("scroll.y = Mathf.Max(0f, y - 6f);"),
            "shown at one world event, the page scrolls to its card and lights it; the way back keeps it");

        // ================= Every world event's card has its parts =================
        foreach (var part in new[] { "About", "ForColony", "Who", "Where", "Happened", "Open", "MayEnd", "Ended", "CameOf" })
        {
            C(panel.Contains("\"CC_WEv_" + part + "\""), $"a card has its part {part}");
            C(keyed.ContainsKey("CC_WEv_" + part), $"the part {part} has its heading");
        }
        int defs = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Defs", "WorldSituationDefs"), "*.xml"))
            foreach (var d in XDocument.Load(file).Root!.Elements().Where(e => e.Name.LocalName.EndsWith("WorldSituationDef")))
            {
                defs++;
                string name = (string)d.Element("defName") ?? "?";
                C(d.Element("label") != null && d.Element("texts")?.Elements().Any() == true, $"{name}: a name and the start letter's words (what it is about)");
                C(d.Element("summaries")?.Elements().Any() == true, $"{name}: what it means for the colony");
                var endings = d.Element("endings")?.Elements().ToList() ?? new List<XElement>();
                C(endings.Any(e => (string)e.Element("timeout") != "false" && (e.Element("titles")?.Elements().Any() == true || e.Element("chronicle") != null)),
                    $"{name}: an ending with words the card can show (how it may end, how it ended)");
                foreach (var o in d.Descendants("options").SelectMany(x => x.Elements()))
                    if (o.Element("label") == null) C(false, $"{name}: every answer has its words (what the colony answered)");
            }
        C(defs >= 120, $"every world event's def read ({defs})");

        // ================= What a world event keeps =================
        C(situation.Contains("public List<SituationStep> steps = new List<SituationStep>();") && situation.Contains("Scribe_Collections.Look(ref steps, \"steps\", LookMode.Deep);")
          && situation.Contains("Scribe_Values.Look(ref about, \"about\");") && situation.Contains("Scribe_Values.Look(ref stepsKept, \"stepsKept\");"),
            "a running one keeps its start letter's words and its steps (saved; an old save's have none)");
        C(situation.Contains("if (steps == null) steps = new List<SituationStep>();") && situation.Contains("for (int i = 0; i < deeds.Count; i++) deeds[i] = SituationContext.Filled(ctx, deeds[i]);"),
            "an old save loads: no steps, and a deed saved with its place unfilled (\"the timber rafts of {PLACE}\") is mended");
        C(situation.Contains("Scribe_Collections.Look(ref deeds, \"deeds\", LookMode.Value);") && situation.Contains("Scribe_Values.Look(ref endTitle, \"endTitle\");")
          && situation.Contains("Scribe_Values.Look(ref endText, \"endText\");") && situation.Contains("Scribe_Values.Look(ref moved, \"moved\");"),
            "an ended one keeps the colony's part, how it ended and what its ending changed");
        C(situations.Contains("stepsKept = true") && situations.Contains("s.about = text.NullOrEmpty() ? null : text;"), "a new one keeps its steps and its start letter's words");
        C(Regex.Matches(situations, @"s\.Step\(new SituationStep").Count == 3 && situations.Contains("answer = ctx.Format(o.label), text = WorldEventsMath.Short(told), byDefault = byDefault, risk = risk"),
            "each letter or message it sends and each answer the colony gives is kept, with what it changed");
        C(situations.Contains("deeds = s.deeds.Distinct().ToList(), endTitle = endTitle, endText = endText, moved = endMoved, placeName = s.ctx.placeName"),
            "its record when it ends keeps its words");
        // The save's letter: ", who poles the biggest raft" (the foreman brought to the gate after the letter was worded).
        int picked = situations.IndexOf("string titleLine = worker.Pick(beat.titles, s), textLine = worker.Pick(beat.texts, s);", StringComparison.Ordinal);
        int effects = situations.IndexOf("foreach (var g in gates) HappeningTracker.Safe(g, ctx);", StringComparison.Ordinal);
        int worded = situations.IndexOf("string text = Worded(textLine, ctx) ?? \"\";", StringComparison.Ordinal);
        C(picked > 0 && effects > picked && worded > effects, "a beat's letter is worded after its effects, so whoever it brings to the gate is named in it");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"World/WorldSituation.cs:steps\""), "the steps have a model in the save estimate");

        // ================= The rules =================
        var steps = new List<int>();
        for (int i = 0; i < WorldEventsMath.MaxSteps + 5; i++) WorldEventsMath.Keep(steps, i);
        C(steps.Count == WorldEventsMath.MaxSteps && steps[0] == 5 && steps.Last() == WorldEventsMath.MaxSteps + 4, "the newest steps are kept, the oldest let go");
        C(WorldEventsMath.Short("A short line.") == "A short line." && WorldEventsMath.Short(new string('a', 30) + ". " + new string('b', 400)) == new string('a', 30) + "."
          && WorldEventsMath.Short("One\n\nTwo") == "One Two", "a step keeps a short text whole, else its first sentence");
        C(WorldEventsMath.AboutFromLetter("They send timber.\n\nFor the colony: rafts may tie up.", "For the colony:") == "They send timber."
          && WorldEventsMath.AboutFromLetter("Only this.", "For the colony:") == "Only this." && WorldEventsMath.AboutFromLetter("", "x") == null,
            "what it is about, from the start letter without the colony's part");
        C(WorldEventsMath.DayOf(1453703) == 25 && WorldEventsMath.DaysSince(1833393, 1453703) == 6, "the save's rafts began on day 25, six days ago");
        C(WorldEventsMath.Lasting(0, false, true) == EventLasting.WaitsForErrand && WorldEventsMath.Lasting(60000 * 20, true, false) == EventLasting.NearEnd
          && WorldEventsMath.Lasting(30000, false, false) == EventLasting.NearEnd && WorldEventsMath.Lasting(60000 * 5, false, false) == EventLasting.SomeDays
          && WorldEventsMath.Lasting(60000 * 12, false, false) == EventLasting.AWhile, "how long it may still last, in words");
        C(WorldEventsMath.PartKey(0) == "None" && WorldEventsMath.PartKey(1) == "Once" && WorldEventsMath.PartKey(3) == "More", "the colony's part in words");
        C(WorldEventsMath.FillBasic("{NAME} reached {PLACE}.", "the rafts", "Itla Lodge", "the Lanterns") == "the rafts reached Itla Lodge."
          && WorldEventsMath.FillBasic("{X_nameDef} came home.", "a", "b", "c") == null, "an old record's ending line, only when the record has what it names");

        // How it may end: only endings the colony can know of (never one that needs a flag the event keeps to itself).
        var known = new HashSet<string> { "bought", "fed" };
        C(WorldEventsMath.EndingKnown(null, null, known, new HashSet<string>()), "an ending with no condition can be known");
        C(!WorldEventsMath.EndingKnown(new[] { "willBreak" }, null, known, new HashSet<string> { "willBreak", "bought" }), "an ending that needs a flag of the event's own is never told (the raft breaking)");
        C(WorldEventsMath.EndingKnown(new[] { "bought" }, null, known, new HashSet<string> { "bought" }) && !WorldEventsMath.EndingKnown(new[] { "bought" }, null, known, new HashSet<string>()),
            "an ending that needs an answer's flag, once the answer was given");
        C(!WorldEventsMath.EndingKnown(null, new[] { "fed" }, known, new HashSet<string> { "fed" }) && WorldEventsMath.EndingKnown(null, new[] { "willBreak" }, known, new HashSet<string> { "willBreak" }),
            "a forbidding answer flag counts; a forbidding flag of the event's own is never read");
        C(WorldEventsMath.EndingHelp(2, 999, 0) == 1 && WorldEventsMath.EndingHelp(-999, 999, 0) == 0 && WorldEventsMath.EndingHelp(-999, 0, 1) == -1, "an ending by the colony's part");
        var shown = WorldEventsMath.EndingsToShow(3, i => true, i => i == 0 ? 1 : 0, i => true);
        C(shown.SequenceEqual(new[] { 0, 1 }), "endings listed as time running out would try them, up to the first that comes as things stand");
        var rafts = Directory.GetFiles(Path.Combine(root, "Defs", "WorldSituationDefs"), "*.xml").SelectMany(f => XDocument.Load(f).Root!.Elements())
            .FirstOrDefault(e => (string)e.Element("defName") == "Rimfolk_WS_Rafts");
        C(rafts != null, "the save's world event, the timber rafts, is read");
        if (rafts != null)
        {
            var ends = rafts.Element("endings")!.Elements().ToList();
            var answerFlags = new HashSet<string>(rafts.Descendants("options").SelectMany(o => o.Elements()).SelectMany(o => o.Element("flags")?.Elements().Select(x => x.Value) ?? Enumerable.Empty<string>()));
            var flagsNow = new HashSet<string> { "bought", "willBreak" };
            List<string> L(XElement e, string name) => e.Element(name)?.Elements().Select(x => x.Value).ToList();
            var list = WorldEventsMath.EndingsToShow(ends.Count, i => WorldEventsMath.EndingKnown(L(ends[i], "requires"), L(ends[i], "forbids"), answerFlags, flagsNow),
                i => 0, i => true);
            C(list.Count == 1 && (string)ends[list[0]].Element("key") == "reached", "the rafts may end reaching their town; whether a raft breaks stays the event's own");
        }

        // ================= Where, and "Show on the map" =================
        C(WorldEventsMath.PlaceShow(false, false, false, false) == EventPlaceShow.None && WorldEventsMath.PlaceShow(true, false, true, true) == EventPlaceShow.Gone
          && WorldEventsMath.PlaceShow(true, true, false, false) == EventPlaceShow.Elsewhere && WorldEventsMath.PlaceShow(true, true, true, true) == EventPlaceShow.OnMap
          && WorldEventsMath.PlaceShow(true, true, true, false) == EventPlaceShow.Beyond, "a place: none, gone, on another layer, on the map, or past its edge");
        C(WorldEventsMath.CanShow(EventPlaceShow.OnMap) && WorldEventsMath.CanShow(EventPlaceShow.Beyond) && !WorldEventsMath.CanShow(EventPlaceShow.None)
          && !WorldEventsMath.CanShow(EventPlaceShow.Gone) && !WorldEventsMath.CanShow(EventPlaceShow.Elsewhere), "\"Show on the map\" only where the map can show it; words elsewhere");
        // The save: the rafts at Itla Lodge (t29), a town the region never kept in detail, past the map's reach.
        C(WorldEventsMath.PlaceShow(true, true, true, false) == EventPlaceShow.Beyond && WorldEventsMath.CanShow(EventPlaceShow.Beyond),
            "the save's Itla Lodge, past the map's reach: shown with an arrow at the map's edge and said in words");
        WorldEventsMath.EdgePoint(400, 300, 1000, 0, 24, out double ex, out double ey);
        C(Math.Abs(ex - 376) < 0.01 && Math.Abs(ey - 150) < 0.01, "an arrow for a place far east sits at the right edge, in from it");
        WorldEventsMath.EdgePoint(400, 300, -500, -500, 24, out ex, out ey);
        C(Math.Abs(ey - 24) < 0.01 && ex > 24 && ex < 200, "an arrow for a place to the north-west meets the top edge first");
        WorldEventsMath.EdgePoint(400, 300, 0, 0, 24, out ex, out ey);
        C(ex == 200 && ey == 150, "no direction: the middle");
        C(WorldEventsMath.ReachFor(42, 20, 60, 5) == 45 && WorldEventsMath.ReachFor(10, 20, 60, 5) == 20 && WorldEventsMath.ReachFor(84, 20, 60, 5) == -1,
            "a click on the arrow widens the map to show the place, where the map can reach that far");
        C(WorldEventsMath.Dir8(0, 10) == "N" && WorldEventsMath.Dir8(10, 0) == "E" && WorldEventsMath.Dir8(7, -7) == "SE" && WorldEventsMath.Dir8(-7, 7) == "NW" && WorldEventsMath.Dir8(0, -3) == "S",
            "which way a place lies, in the eight ways the world events' words have");
        foreach (var d in WorldEventsMath.Dirs) C(keyed.ContainsKey("CC_WS_Dir_" + d), $"the way {d} has its word");
        C(Code("UI/Cards/Cards.cs").Contains("RegionMapView.Focus(r, pulse);"), "\"Show\" brings the region map round to the place (every Show, not only the world events')");
        int focus = mapView.IndexOf("FocusNow(w, h);", StringComparison.Ordinal), clamp = mapView.IndexOf("view = Clamp(view, w, h, map.half, MostScale(w, h));", StringComparison.Ordinal);
        C(focus > 0 && clamp > focus && mapView.Contains("view = new View(map.cx[pickedTile], map.cy[pickedTile], Math.Max(view.scale, least * 2.0));"),
            "the map centres on the place and comes close enough to see it among its land");
        C(mapView.Contains("DrawPulse(w, h);") && mapView.Contains("UiKit.RingDraw(r.ExpandedBy(11f), UiKit.WithAlpha(UiKit.Gold, 0.9f));"),
            "rings pulse out from it a few seconds, and what is picked has a gold ring round its white one");
        int beyond = mapView.IndexOf("DrawBeyond(local, w, h);", StringComparison.Ordinal), input = mapView.IndexOf("Input(local, marks, w, h);", StringComparison.Ordinal);
        C(beyond > 0 && input > beyond && mapView.Contains("RegionMap.Where(map.layer, map.home, t, out beyondX, out beyondY)"),
            "a place past the map's edge: an arrow there with its name, which way and how far, its click before the map's own");
        C(Code("World/RegionMap.cs").Contains("public static bool Where(PlanetLayer layer, PlanetTile home, PlanetTile tile, out double x, out double y)"),
            "where any tile lies on the flat map, without drawing it");
        C(panel.Contains("Cards.ShowOnMap(c.place, UiKit.WorldColor);") && panel.Contains("if (WorldEventsMath.CanShow(c.show))"), "the card's button shows the place, pulsing in the world's colour");
        C(panel.Contains("c.waiting.OpenLetter();"), "a question waiting has its letter a click away");

        // ================= Its words =================
        var mine = keyed.Where(kv => kv.Key.StartsWith("CC_WEv_") || kv.Key.StartsWith("CC_Region_Beyond") || kv.Key == "CC_WorldCorner_ClickPage" || kv.Key == "CC_WorldCorner_ClickAll"
                                     || kv.Key.StartsWith("CC_WHist_AllEvents") || kv.Key == "CC_WHist_EventClick").ToList();
        C(mine.Count >= 60, $"the page's words are in the language files ({mine.Count})");
        foreach (var kv in mine)
        {
            C(Plain(kv.Value), $"{kv.Key}: plain (no dash, no exclamation)");
            C(NoCountdown(kv.Value), $"{kv.Key}: no countdown");
            C(NoGod(kv.Value), $"{kv.Key}: names no god");
        }
        foreach (Match m in Regex.Matches(panel + view, "\"(CC_[A-Za-z0-9_]+)\""))
            if (!m.Groups[1].Value.EndsWith("_")) C(keyed.ContainsKey(m.Groups[1].Value), $"{m.Groups[1].Value} is in the language files");
        foreach (var k in new[] { "None", "Once", "More" }) C(keyed.ContainsKey("CC_WEv_Part_" + k), $"the colony's part {k} has its words");
        foreach (EventLasting l in Enum.GetValues(typeof(EventLasting))) C(keyed.ContainsKey("CC_WEv_Last_" + l), $"how long it may last, {l}, has its words");
        C(!Regex.IsMatch(panel + view, @"\bGods\.|GodLore\.|GodBook\.|\.godName\b"), "the page names no god of its own (only the world events' own lines, as their letters did)");
        C(!panel.Contains("UiKit.Countdown("), "no countdown meter on a card");

        // ================= Cheap to draw =================
        C(panel.Contains("if (builtFor == Current.Game && now - builtAt < 1f && now >= builtAt) return;") && panel.Contains("if (Mathf.Abs(c.width - w) < 0.5f) return c.height;"),
            "the cards built at most once a second, measured again only when the width changes");
        C(view.Contains("if (y + h >= scroll.y && y <= scroll.y + sight)"), "only the cards in sight are drawn");
        return n;
    }
}
