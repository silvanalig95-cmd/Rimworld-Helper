using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The performance review of 2 December 2026 (docs/perf-audit.md, written by Tools/perf_audit.py): the static audit taught
/// what the mod has grown since 15 November, and the waste it and a read of the hot code found, each kept fixed. Quiet
/// Wonders' effects (and the game's own in their place) are not made out of the camera's view; its spawn is called
/// directly, without an array of boxed arguments for each effect; the gear and guest tabs read the game's hidden getters
/// through direct calls, not a reflected call per row per frame; the base overlay hands on the same highlights each frame
/// instead of new ones; the map's highlights come back in a kept list; the selected defense line's name is worked out when
/// something changes, not on every GUI event; the camp's dialog works its asks out once a second and after a click, not on
/// every GUI event (the game is paused meanwhile). The audit's numbers kept with the page are the rest of the test: its
/// total and its top entries stay under their caps, and the rows fixed here carry no reflection. The second review's own
/// checks follow (<see cref="Second"/>).
/// </summary>
public static class ReviewPerformanceTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of performance: " + what);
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

        // ================= Effects out of the camera's view =================

        // The view check itself: the view's corners count, a margin of cells past them too, nothing farther.
        int m = QuietWondersFxMath.ViewMargin;
        C(m >= 3 && m <= 10, "an effect a few cells past the view's edge is still made, so one drifting in shows (" + m + " cells)");
        C(QuietWondersFxMath.InView(50, 40, 20, 10, 80, 60) && QuietWondersFxMath.InView(20, 10, 20, 10, 80, 60) && QuietWondersFxMath.InView(80, 60, 20, 10, 80, 60),
            "a cell in the view, and its corners, are in view");
        C(QuietWondersFxMath.InView(20 - m, 10 - m, 20, 10, 80, 60) && QuietWondersFxMath.InView(80 + m, 60 + m, 20, 10, 80, 60),
            "the margin's last cells past the corners are still in view");
        C(!QuietWondersFxMath.InView(20 - m - 1, 30, 20, 10, 80, 60) && !QuietWondersFxMath.InView(50, 60 + m + 1, 20, 10, 80, 60) && !QuietWondersFxMath.InView(200, 200, 20, 10, 80, 60),
            "a cell beyond the margin, on any side, is out of view");

        // Only a brief effect is left unmade out of view: one over before anyone could look there. A lasting one (Quiet Wonders'
        // mist lies twelve to twenty seconds) is made wherever it is, so whoever jumps to an event sees what its words say.
        float most = QuietWondersFxMath.BriefSeconds;
        C(most >= 2f && most <= 4f, "brief: over within a few seconds (" + most + ")");
        bool BriefPreset(string name) => QuietWondersFxMath.Presets.TryGetValue(name, out var p) && QuietWondersFxMath.Brief(p.h1, p.life1, p.rest1);
        C(!BriefPreset("QW_Mist") && QuietWondersFxMath.Presets.Count(kv => !QuietWondersFxMath.Brief(kv.Value.h1, kv.Value.life1, kv.Value.rest1)) > 0,
            "the mist, and every other lasting effect, is still made out of view");
        C(QuietWondersFxMath.Brief(0.1f, 1f, 0f) && QuietWondersFxMath.Brief(0f, most, 0f) && !QuietWondersFxMath.Brief(0.1f, most, 0f) && !QuietWondersFxMath.Brief(0f, 1f, most),
            "its rise, its life and the time it lies where it lands all count");
        var sparedOutOfView = new[] { "QW_RunDust", "QW_BuildDust", "QW_Spark", "QW_Ember", "QW_Glint", "QW_Splash", "QW_Steam", "QW_Glow", "QW_Sparkle" };
        var madeAnyway = new[] { "QW_Mist", "QW_Smoke", "QW_SmokeThread", "QW_Vapor", "QW_Wisp", "QW_Memory", "QW_Firefly" };
        C(sparedOutOfView.All(BriefPreset), "the work's dust, sparks, embers, glints, splashes, steam and glows are brief: not made out of view");
        C(madeAnyway.All(x => QuietWondersFxMath.Presets.ContainsKey(x) && !BriefPreset(x)), "the mist, smoke, vapour, wisps, memory lights and fireflies last: made wherever they are");

        // The shared helper: the map not looked at still answers false (the caller's own effect, which the game doesn't make
        // there either); a brief effect out of the view on the map looked at is not made and the answer is true, so the
        // caller's own isn't made in its place; without Quiet Wonders or with its setting off, false as before.
        string fx = Code("Integrations/QuietWondersFx.cs");
        string show = Between(fx, "public static bool ShowWith(", "public static int Scatter(");
        int motes = show.IndexOf("!at.ShouldSpawnMotesAt(map)) return false;", StringComparison.Ordinal);
        int seen = show.IndexOf("if (QuietWondersFxMath.Brief(p.h1, p.life1, p.rest1) && !OnScreen(map, at)) return true;", StringComparison.Ordinal);
        int made = show.IndexOf("spawnCall(map, def, at", StringComparison.Ordinal);
        C(motes > 0 && seen > motes && made > seen, "ShowWith: the map looked at first (false), then a brief effect out of view (true, nothing made), then the effect");
        C(show.IndexOf("var def = Fleck(", StringComparison.Ordinal) is int d && d >= 0 && d < seen, "with Quiet Wonders off (no effect by that name) the answer is false before any view is read");
        string onScreen = Between(fx, "public static bool OnScreen(", "\n        }\n");
        C(onScreen.Contains("map != Find.CurrentMap || Find.CameraDriver == null) return true;") && onScreen.Contains("WorldRendererUtility.WorldRendered) return false;")
          && onScreen.Contains("QuietWondersFxMath.InView(") && onScreen.Contains("CurrentViewRect") && onScreen.Contains("catch") && onScreen.Contains("return true;"),
            "the view: the world map shown is out of view; a view that can't be read lets the effect be made, as before");

        // Its spawn called directly: no array of twelve boxed arguments for each effect, the reflected call kept for a spawn
        // that returns something.
        C(fx.Contains("spawn.ReturnType == typeof(void)") && fx.Contains("Delegate.CreateDelegate(") && show.Contains("if (spawnCall != null)") && show.Contains("else if (spawn != null)")
          && show.Contains("spawnCall = null;"), "Quiet Wonders' spawn as a direct call when it returns nothing, the reflected call otherwise, both dropped after an error");
        string land = Code("Nature/QWLand.cs");
        string raw = Between(land, "private static bool Raw(", "private static bool Made(");
        C(raw.Contains("!at.ShouldSpawnMotesAt(map)) return false;") && raw.Contains("if (QuietWondersFxMath.Brief(height, life, rest) && !QuietWondersFx.OnScreen(map, at)) return true;")
          && raw.Contains("spawnCall(map, def, at") && raw.IndexOf("ShouldSpawnMotesAt", StringComparison.Ordinal) < raw.IndexOf("OnScreen", StringComparison.Ordinal),
            "the land's own way of making an effect keeps the same rule (brief and out of view) and the same direct call");

        // The sweep's helpers: out of the view they answer true (nothing made, nothing for the caller to make there); with
        // Quiet Wonders off, or on another map, false as before, so the caller's own effect shows as it always did. Its smoke
        // and its burning keep answering false out of view: the game's smoke in their place lingers, and is still made.
        string sweep = Code("Integrations/QWSweep.cs"), creatures = Code("Integrations/QWSweepCreatures.cs");
        C(sweep.Contains("internal static bool Unseen(Map map) => QuietWondersFx.On && map != null && map == Find.CurrentMap;"),
            "the sweep's answer for an unseen point: true only with Quiet Wonders on and the map the one looked at");
        var falseAfterView = new Regex(@"public static bool (\w+)\([^)]*\)\s*\{\s*(//[^\n]*\n\s*)?if \(!(QWSweep\.)?InView\([^;]*\)\)\s*return false;");
        var stillFalse = falseAfterView.Matches(sweep + creatures).Cast<Match>().Select(x => x.Groups[1].Value).OrderBy(x => x).ToList();
        C(stillFalse.SequenceEqual(new[] { "Burn", "Smoke" }), "only the smoke and the burning answer false out of view, so the game's lingering smoke is still made there (" + string.Join(", ", stillFalse) + ")");
        C(Regex.IsMatch(Between(sweep, "public static bool Smoke(", "\n        }\n"), @"lingers") && Regex.IsMatch(Between(sweep, "public static bool Burn(", "\n        }\n"), @"lingers"),
            "each says why");
        int unseenSites = Regex.Matches(sweep + creatures, @"return (QWSweep\.)?Unseen\(map\);|: Unseen\(map\);").Count;
        C(unseenSites >= 26, "every other helper of the sweep that the game's own brief effect falls back on answers Unseen out of view (" + unseenSites + ")");
        C(Regex.IsMatch(sweep, @"if \(tree == null \|\| !tree\.Spawned \|\| Bare\(tree\)\) return false;\s*if \(!InView\(map, tree\.Position\)\) return Unseen\(map\);")
          && Regex.IsMatch(creatures, @"if \(mon == null\) return false;\s*if \(!QWSweep\.InView\(map, mon\.DrawPos\)\) return QWSweep\.Unseen\(map\);"),
            "a missing tree or Pokémon still answers false (nothing to show anywhere); only the view's answer changed");

        // ================= The game's hidden getters, called directly =================

        string getters = Code("Lean/GameGetters.cs");
        C(Regex.Matches(getters, @"AccessTools\.MethodDelegate<T>\(getter\)").Count == 1 && getters.Contains("\"SelPawnForGear\"") && getters.Contains("\"SelPawn\"") && getters.Contains("\"PaneTopY\""),
            "the gear tab's colonist, a tab's pawn and the pane's top are made into direct calls once");
        var tabFiles = new[] { "Weapons/WeaponGearTab.cs", "Weapons/WeaponPickUi.cs", "Apparel/ApparelGearTab.cs", "Apparel/ApparelPickUi.cs", "Integrations/GuestCheck.cs" };
        foreach (var f in tabFiles)
        {
            string text = Code(f);
            C(!Regex.IsMatch(text, @"\.Invoke\(\s*(__instance|tab)\s*,\s*null\s*\)") && !text.Contains("\"SelPawnForGear\"") && !text.Contains("PropertyGetter(typeof(ITab), \"SelPawn\")"),
                f + ": no reflected getter called per row or per frame");
            C(text.Contains("GameGetters."), f + ": the direct getter in its place");
        }

        // ================= Nothing new each frame on the map's overlays =================

        string baseReview = Code("Building/BaseReview.cs");
        string draw = Between(baseReview, "public static void Draw(Map map)", "public static void Forget()");
        C(draw.Contains("made.TryGetValue(f, out var h) && h.map == map && h.bright == bright") && draw.Contains("MapHighlights.Add(h);") && draw.Contains("h = Make(map, f, bright);"),
            "the base overlay hands on the highlight it made for a finding while it is drawn the same way");
        C(draw.Contains("if (!ReferenceEquals(findings, madeFor)) Forget();") && Regex.IsMatch(draw, @"if \(map == null \|\| !Showing\)\s*\{\s*Forget\(\);"),
            "the kept highlights are let go when the review's list is worked out again, on another map, and whenever the overlay isn't shown (nothing held of a map gone)");
        C(Between(baseReview, "public static void Highlight(", "private static MapHighlight Make(").Contains("var h = Make(map, f, bright);"),
            "a page's own highlight of a finding is made as before, through the same maker");

        string highlights = Code("UI/MapHighlights.cs");
        string current = Between(highlights, "public static List<MapHighlight> Current(Map map)", "\n        }\n");
        C(current.Length > 0 && !current.Contains("yield return") && current.Contains("current.Clear();") && current.Contains("if (all.Count == 0) return current;"),
            "the highlights now on the map come back in a kept list, nothing made when there are none");

        string overlay = Code("Defense/DefenseOverlay.cs");
        string gui = Between(overlay, "public override void MapComponentOnGUI()", "private int LinesStamp()");
        C(gui.Contains("namedText = DefenseLineReview.NameOf(selectedLine, map);") && gui.Contains("namedLine != selectedLine || namedWith != drawn || namedLines != labelsLines")
          && !Regex.IsMatch(gui, @"DrawThingLabel\([^;]*DefenseLineReview\.NameOf"),
            "the selected defense line's name is worked out when the line, the lines or the survey change, not on every GUI event");

        // ================= The camp's dialog: its asks worked out once a second, not every GUI event =================

        string campUi = Code("Camps/CampUI.cs");
        string dialog = Between(campUi, "public class Dialog_Camp", "private string NotEnough(");
        string frame = Between(dialog, "protected override void DoFramedContents(", "private string NotEnough(");
        C(dialog.Contains("forcePause = true;"), "the game is paused while a camp is talked to, so only a click in the dialog changes what its rows show");
        C(!frame.Contains("camp.AskBlocked(") && !frame.Contains("CampAnswers.Silver(") && frame.Contains("LookAgain();") && frame.Contains("int silver = silverNow;")
          && frame.Contains("foreach (var row in askRows)") && frame.Contains("reply = camp.DoAsk(row.ask);"),
            "the asks' rows and the silver at hand are drawn from what was worked out, not asked of the map on every GUI event");
        string again = Between(campUi, "private void LookAgain()", "private static void Check(");
        C(again.Contains("if (!stale && now - lookedAt < 1f && now >= lookedAt) return;") && again.Contains("silverNow = CampAnswers.Silver(camp.map);")
          && again.Contains("string why = camp.AskBlocked(a);") && again.Contains("askRows.Clear();"),
            "they are worked out again once a real second, and at once after a click");
        C(Between(campUi, "private bool Button(ref float y", "\n        }\n").Contains("if (clicked) stale = true;"), "any click on one of the dialog's acts has them worked out again for the next frame");
        C(Code("Camps/CampAsks.cs").Contains("if (AskBlocked(a) != null) return null;"), "an ask clicked is checked again as it is made, so a row a second old can never make one that can't be made");

        // ================= The audit: taught, and its numbers =================

        string audit = File.ReadAllText(Path.Combine(root, "Tools", "perf_audit.py"));
        foreach (var taught in new[]
                 {
                     "\"Pawn_HealthTracker.HealthTickInterval\": PAWN_TICKS", "\"PawnRenderer.GetDrawParms\": FRAMES_PER_HOUR * ON_SCREEN", "\"Reachability.CanReach\"",
                     "\"WorkGiver_Scanner.GetPriority\"", "\"StoreUtility.IsInValidBestStorage\"", "\"ITab_Pawn_Gear.DrawThingRow\"", "\"*.CompTick\"",
                     "(\"effect\", 1.0,", "(\"reflection\", 5.0,", "\"TickRare\":", "\"HasJobOnThing\":", "\"GetGizmos\":", "def once_after(", "def change_gate(", "def takes(",
                     "Sched\\.Mod", "\"in the camera's view\"", "KEPT_START", "TargetMethod()/TargetMethods()"
                 })
            C(audit.Contains(taught), "the audit knows " + taught);

        string page = File.ReadAllText(Path.Combine(root, "docs", "perf-audit.md"));
        C(page.Contains("<!-- kept: written by hand, kept as it is by each run -->") && page.Contains("<!-- /kept -->"), "the page keeps the review's own notes between its markers");
        string notes = Between(page, "<!-- kept: written by hand", "<!-- /kept -->");
        foreach (var part in new[] { "RAS", "RSB", "AilmentTracker", "Saint", "Not tried in the game", "15 November", "Before", "After" })
            C(notes.Contains(part), "the review's notes name " + part);

        string keptPath = Path.Combine(root, "docs", "perf-audit.json");
        C(File.Exists(keptPath), "the audit's top numbers are kept beside the page (docs/perf-audit.json)");
        if (File.Exists(keptPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(keptPath));
            var top = doc.RootElement;
            double total = top.GetProperty("total").GetDouble();
            var rows = top.GetProperty("rows").EnumerateArray().ToList();
            C(total > 0 && total < 2.5e9, "the audit's estimated total stays under 2.5 billion units an hour (" + total.ToString("N0") + ")");
            C(rows.Count >= 40 && rows.All(r => r.GetProperty("cost").GetDouble() < 4e8), "no entry point above 400 million units an hour (the top: " + (rows.Count > 0 ? rows[0].GetProperty("name").GetString() : "none") + ")");
            double Of(string name) => rows.Where(r => r.GetProperty("name").GetString() == name)
                .Select(r => r.GetProperty("cats").TryGetProperty("reflection", out var v) ? v.GetDouble() : 0.0).DefaultIfEmpty(0.0).Max();
            foreach (var row in new[] { "Patch_WeaponGearRow.Postfix", "Patch_ApparelGearRow.Postfix" })
                C(Of(row) == 0.0, row + " (the gear tab's rows, every frame) carries no reflection in the audit");
            C(rows.Where(r => r.GetProperty("name").GetString().StartsWith("AilmentTracker.GameComponentTick", StringComparison.Ordinal)).All(r => r.GetProperty("cost").GetDouble() < 1e8),
                "the old top entry (the ailments' slice, 4.2 billion units an hour on 15 November) stays under 100 million");
        }

        Second(C, root, Code, Between, audit, page);
        return n;
    }

    /// <summary>
    /// The second review (docs/review-performance-2.md), after content rounds 11 and 12: the colony's people at home worked
    /// out once for a moment and shared by the council's questions and Rimfolk's events (each asked it for every one of their
    /// hundreds of kinds); the rich ground's search over the ground within reach of the fields, not the whole map; the dark
    /// doors looked at only in winter; the round 10 quests' marked ground drawn only for the stage it was marked for; the
    /// audit taught the def lists' real sizes, the workers they call and the passes that do most on one tick.
    /// </summary>
    private static void Second(Action<bool, string> C, string root, Func<string, string> Code, Func<string, string, string, string> Between, string audit, string page)
    {
        // ================= The colony's people for a moment, shared =================

        const int never = Fresh.Never;
        C(!MapFactsMath.SameMoment(never, 5, 12, 0, 5, 12), "people never worked out are worked out when first asked");
        C(MapFactsMath.SameMoment(1000, 7, 12, 1000, 7, 12), "asked again in the same tick and frame with nobody come or gone: the same list");
        C(!MapFactsMath.SameMoment(1000, 7, 12, 1001, 7, 12) && !MapFactsMath.SameMoment(1000, 7, 12, 1000, 8, 12),
            "the next tick, or the next frame of a paused game (whose tick stands still), works them out again");
        C(!MapFactsMath.SameMoment(1000, 7, 12, 1000, 7, 13) && !MapFactsMath.SameMoment(1000, 7, 12, 1000, 7, 11),
            "someone joining or leaving in that very moment has them worked out again at once");

        string facts = Code("Lean/MapFacts.cs");
        C(facts.Contains("public static List<Pawn> ResidentsOf(Map map) => map == null ? new List<Pawn>() : new List<Pawn>(Of(map).ResidentsNow());")
          && facts.Contains("public static List<Pawn> PeopleOf(Map map) => map == null ? new List<Pawn>() : new List<Pawn>(Of(map).PeopleNow());"),
            "every caller gets its own copy of the shared list, to keep or change as before");
        string residentsNow = Between(facts, "private List<Pawn> ResidentsNow()", "private List<Pawn> PeopleNow()");
        C(residentsNow.Contains("MapFactsMath.SameMoment(residentsAt, residentsFrame, residentsCount, now, frame, count)) return residents;")
          && residentsNow.Contains("if (!all[i].IsQuestLodger())") && residentsNow.Contains("RealTime.frameCount"),
            "the free colonists less the quest lodgers (the game's check goes through its quests for each), once a moment");
        C(Between(facts, "private List<Pawn> PeopleNow()", "// ---------------- The colony").Contains("if (People.HasInnerLife(from[i]) && !People.SettingOut(from[i]))"),
            "those with an inner life, from the same list (less anyone walking out to set off: the review of casting)");

        string lodger = Between(facts, "public static bool QuestLodger(Pawn p)", "private List<Pawn> ResidentsNow()");
        C(lodger.Contains("if (free == null || !free.Contains(p)) return p.IsQuestLodger();") && lodger.Contains("return !Of(map).ResidentsNow().Contains(p);"),
            "a free colonist at home is a quest lodger when the shared list leaves them out; anyone else is asked of the game as before");
        C(Code("Dilemmas/Dilemmas.cs").Contains("p.InMentalState || MapFacts.QuestLodger(p)) return false;"),
            "the council's roles (asked of every colonist for each question) read it from there");

        string happening = Code("Happenings/IncidentWorker_Happening.cs");
        C(happening.Contains("public static List<Pawn> Colonists(Map map) => MapFacts.PeopleOf(map);"),
            "Rimfolk's events' colonists (asked by each of the hundreds of events as the storyteller draws) come from the shared list");
        string dilemmas = Code("Dilemmas/Dilemmas.cs");
        C(Between(dilemmas, "public virtual bool TryCast(Map map, out DilemmaContext ctx)", "public virtual void AddTags(").Contains("var pawns = MapFacts.PeopleOf(map);"),
            "the council's questions' own way of finding their people (most of the 381 questions) reads the shared list (of those with an inner life since the review of casting)");
        // (The question's context keeps its own lazy list for the answer's effects, as before: DilemmaContext.Colonists.)
        var old = new Regex(@"\bmap\??\.mapPawns\.FreeColonistsSpawned\.Where\(([a-z]) => !\1\.IsQuestLodger\(\)(\)\.ToList|\s*&&)");
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        var left = Directory.GetFiles(Path.Combine(src, "Dilemmas"), "*.cs").Where(f => old.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToList();
        C(left.Count == 0, "no council question works the quest lodgers out again for itself (" + string.Join(", ", left) + ")");
        int shared = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Sum(f => Regex.Matches(File.ReadAllText(f), @"MapFacts\.(ResidentsOf|PeopleOf)\(map\)").Count);
        C(shared >= 40, "the questions' and the checks' colonist filters read the shared list (" + shared + ")");

        // ================= The round 11 and 12 checks that walked the map =================

        string r11 = Code("Dilemmas/DilemmaWorkers_Round11Council.cs");
        string richStart = Between(r11, "public static IntVec3 RichStart(Map map)", "public static List<IntVec3> NearGround(");
        C(!richStart.Contains("map.AllCells") && richStart.Contains("CellRect.CenteredOn(mid, reach).ClipInsideMap(map)") && richStart.Contains("c.InHorDistOf(mid, R11CMath.RichReach)")
          && richStart.Contains("RichPiece(map, c, R11CMath.RichFrom, fields, trees)"),
            "the rich ground: only the square within reach of the fields is looked at, the fields' soil read once for every try");
        string piece = Between(r11, "public static List<IntVec3> RichPiece(Map map, IntVec3 from, int max)", "private static List<IntVec3> RichPiece(");
        C(piece.Contains("float fields = FieldsFertility(map);") && piece.Contains("bool trees = R8E.TreesAllowed(map);") && piece.Contains("return RichPiece(map, from, max, fields, trees);"),
            "the field's own piece of rich ground, asked by its answer, is found as before");

        string r12 = Code("Happenings/Round12GapsEvents.cs");
        string dark = Between(r12, "private static bool DarkGateNow(Map map, out R12GFound found)", "// ---------------- E8");
        int winterAt = dark.IndexOf("if (!winter) return false;", StringComparison.Ordinal), doorsAt = dark.IndexOf("var dark = DarkDoors(map);", StringComparison.Ordinal);
        C(winterAt > 0 && doorsAt > winterAt && dark.Contains("R12GMath.DarkDoors(winter, dark.Count)"),
            "the dark doors (each outer door against every building for a light) are looked at only in winter, when the event can come");

        string r10q = Code("Missions/R10QQuests.cs");
        string overlay = Between(r10q, "public override void MapComponentUpdate()", "catch (Exception e)");
        C(overlay.Contains("if (cellsFor == m.id && cellsStage == m.stage && cells != null)") && overlay.Contains("cellsStage = m.stage;"),
            "a round 10 quest's ground is kept for the stage it was marked for: the shelter's plot isn't drawn once it is built");

        // ================= The audit, taught again =================

        foreach (var taught in new[]
                 {
                     "def count_defs(", "def known_def_counts(", "MOD_DEFS", "def origin(", "def flat_calls(", "WORK_SKIPPED", "EVENT_DRAWS", "BURSTS = ",
                     "gm = re.match(r\"DefDatabase<(\\w+)>$\", part)", "an.methods_in(m.cls, \"ShouldSkip\", False)"
                 })
            C(audit.Contains(taught), "the audit knows " + taught);
        C(page.Contains("## The longest single runs (top "), "the page shows the passes that do the most on one tick");
        C(Regex.IsMatch(page, @"defs as many as its Defs folder holds of the kind \(.*DilemmaDef [\d,]+"), "the page names the def lists' sizes it read");
        string keptPath = Path.Combine(root, "docs", "perf-audit.json");
        if (File.Exists(keptPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(keptPath));
            var top = doc.RootElement;
            C(top.TryGetProperty("bursts", out var bursts) && bursts.GetArrayLength() > 0, "the longest single runs are kept with the numbers");
            var rows = top.GetProperty("rows").EnumerateArray().ToList();
            C(!rows.Any(r => r.GetProperty("name").GetString() == "WorkGiver_R10QWatch.HasJobOnThing" && r.GetProperty("cost").GetDouble() > 5e6),
                "a quest's work giver is weighed by the searches its ShouldSkip lets through (it read 19 million units an hour before)");
        }
        string notes = File.Exists(Path.Combine(root, "docs", "review-performance-2.md")) ? File.ReadAllText(Path.Combine(root, "docs", "review-performance-2.md")) : "";
        foreach (var part in new[] { "Before", "After", "MapFacts", "RichStart", "Not tried in the game" })
            C(notes.Contains(part), "the second review's notes name " + part);
    }
}
