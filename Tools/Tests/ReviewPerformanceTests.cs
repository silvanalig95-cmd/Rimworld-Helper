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
/// total and its top entries stay under their caps, and the rows fixed here carry no reflection.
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
        return n;
    }
}
