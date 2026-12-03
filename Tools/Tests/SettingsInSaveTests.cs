using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Rimfolk's settings kept in each save (the player, 3 December 2026: "i'd rather have everything in the save ... so that i
/// can save my current run, and when i launch it on my other computer the next time, it uses the same settings right
/// away"): Source/ColonyCouncil/SettingsInSave.cs and SettingsInSaveMath.cs. Every setting saved under its own name, so the
/// copy can carry it by its field; what stays on this computer left out of the save and scribed only into the settings
/// file; the copy taking a setting the save left out as its default and keeping the one in force for a setting the save
/// never knew; a save without the copy changing nothing; the one-time merges of an older settings file never run on a
/// save's copy; the settings put in force before the colony is read and applied again once the load is done; the settings
/// window's line; the save size model.
/// </summary>
public static class SettingsInSaveTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "settings in the save: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string srcDir = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(srcDir, rel));
        string settings = Code("CouncilSettings.cs");

        // ================= The fields and their keys =================

        var fieldRx = new Regex(@"^\s*public\s+(?!static\b|const\b|override\b|void\b|class\b|enum\b)([\w\.<>]+)\s+(\w+)\s*(=(?!>)\s*([^;]+))?;", RegexOptions.Multiline);
        var fields = fieldRx.Matches(settings).Select(m => m.Groups[2].Value).ToList();
        C(fields.Count >= 400 && fields.Distinct().Count() == fields.Count, $"found CouncilSettings' fields ({fields.Count})");

        // The two parts of ExposeData: what a save carries, and ExposeLocal, what stays on this computer.
        int localAt = settings.IndexOf("private void ExposeLocal()", StringComparison.Ordinal);
        int exposeAt = settings.IndexOf("public override void ExposeData()", StringComparison.Ordinal);
        C(exposeAt > 0 && localAt > exposeAt, "ExposeData, then ExposeLocal after it");
        string BodyAt(int at)
        {
            int open = settings.IndexOf('{', at), depth = 0;
            for (int i = open; i < settings.Length; i++)
            {
                if (settings[i] == '{') depth++;
                else if (settings[i] == '}' && --depth == 0) return settings.Substring(open, i - open + 1);
            }
            return "";
        }
        string expose = exposeAt > 0 ? BodyAt(exposeAt) : "", local = localAt > 0 ? BodyAt(localAt) : "";
        var lookRx = new Regex(@"Scribe_(?:Values|Collections)\.Look\(ref (\w+), ""(\w+)""");
        var inExpose = lookRx.Matches(expose).Select(m => (field: m.Groups[1].Value, key: m.Groups[2].Value)).ToList();
        var inLocal = lookRx.Matches(local).Select(m => (field: m.Groups[1].Value, key: m.Groups[2].Value)).ToList();
        // Fields scribed by ExposeData itself (the old keys it reads once, like godRealness, are locals, not fields).
        var exposeFields = inExpose.Where(l => fields.Contains(l.field)).ToList();

        foreach (var f in fields)
        {
            var all = exposeFields.Concat(inLocal).Where(l => l.field == f).ToList();
            C(all.Count == 1, $"{f} is scribed once ({all.Count})");
            C(all.All(l => l.key == f), $"{f} is saved under its own name, so the save's copy carries it by its field");
        }
        C(!fields.Contains(SettingsInSaveMath.CarriedKey) && !fields.Contains(SettingsInSaveMath.Node),
            "no setting is named like the copy's list or node, so neither is taken for a setting");

        // ================= What stays on this computer =================

        var localNames = SettingsInSaveMath.Local.Keys.ToList();
        foreach (var f in localNames)
        {
            C(fields.Contains(f), $"{f}, kept on this computer, is a setting");
            C(!string.IsNullOrWhiteSpace(SettingsInSaveMath.Local[f]), $"{f} says why it stays on this computer");
        }
        C(localNames.OrderBy(x => x).SequenceEqual(inLocal.Select(l => l.field).OrderBy(x => x)),
            "ExposeLocal scribes exactly the settings kept on this computer");
        C(exposeFields.All(l => !SettingsInSaveMath.IsLocal(l.field)), "ExposeData itself scribes none of them, so none goes into a save");
        C(Regex.IsMatch(expose, @"if \(!SettingsInSave\.InGameSave\) ExposeLocal\(\);") && Regex.Matches(settings, @"ExposeLocal\(\)").Count == 2,
            "ExposeLocal runs only for the settings file, never for a game's save");
        // The player's three (3 December 2026): the portrait library's folder, the panels' places on the screen, the text size.
        C(SettingsInSaveMath.IsLocal("portraitFolder") && SettingsInSaveMath.IsLocal("hudPanels") && SettingsInSaveMath.IsLocal("almanacTextSize"),
            "the portrait library's folder, the panels' places and the text size stay on this computer");
        C(SettingsInSaveMath.IsLocal("windowPlaces") && SettingsInSaveMath.IsLocal("slowButtonsX") && SettingsInSaveMath.IsLocal("slowButtonsY")
          && SettingsInSaveMath.IsLocal("inspectPortraitSize") && SettingsInSaveMath.IsLocal("hudVersion"),
            "the rest of the screen's layout with them: the windows' places, the slow-time buttons', the large portrait's size, the panels' layout version");
        C(SettingsInSaveMath.IsLocal("savedRooms") && SettingsInSaveMath.IsLocal("lastSeenVersion") && SettingsInSaveMath.IsLocal("haulImported"),
            "the rooms saved to plan in any save, the update letter last shown here and the standalone hauling file read stay too");
        // The colony's own choices go with the save.
        foreach (var f in new[] { "stakes", "enableWishes", "eventDensity", "gods", "deepHooks", "buttonPosition", "barPutAway", "councilPageState", "portraitDelete", "hudShown" })
            C(fields.Contains(f) && !SettingsInSaveMath.IsLocal(f), $"{f} goes with the save");

        var carried = SettingsInSaveMath.Carried(fields);
        C(carried.Count == fields.Count - localNames.Count && carried.All(fields.Contains) && carried.All(f => !SettingsInSaveMath.IsLocal(f)),
            $"a save carries every other setting ({carried.Count} of {fields.Count})");
        C(carried.SequenceEqual(fields.Where(f => !localNames.Contains(f))), "in the fields' own order");

        // ================= The one-time merges and the copy =================

        foreach (var flag in new[] { "ordinaryMerged", "planningMerged" })
        {
            var line = settings.Split('\n').FirstOrDefault(l => l.Contains("LoadSaveMode.LoadingVars && !" + flag));
            C(line != null && line.Contains("!SettingsInSave.InGameSave"), $"the one-time merge behind {flag} never runs on a save's copy");
        }

        // ToCopy: what the save knew, less what stays on this computer.
        var now = new List<string> { "a", "b", "c", "portraitFolder" };
        C(SettingsInSaveMath.ToCopy(now, new[] { "a", "b", "portraitFolder" }, null).SequenceEqual(new[] { "a", "b" }),
            "a setting the save knew is copied, one it never knew (c, added since) keeps the value in force, one kept on this computer never comes from a save");
        C(SettingsInSaveMath.ToCopy(now, new[] { "a", "zzz" }, new[] { "a", "b", "c" }).SequenceEqual(new[] { "a" }),
            "the save's own list counts over what happens to be written in it, and a setting this Rimfolk lacks is let go");
        C(SettingsInSaveMath.ToCopy(now, null, new[] { "b", "carried" }).SequenceEqual(new[] { "b" }), "a copy without its list puts in force what is written in it");
        C(SettingsInSaveMath.ToCopy(now, null, null).Count == 0 && SettingsInSaveMath.ToCopy(null, new[] { "a" }, null).Count == 0, "with nothing to go by, nothing is copied");

        C(SettingsInSaveMath.Same(1f, 1.00001f) && !SettingsInSaveMath.Same(1f, 1.05f) && SettingsInSaveMath.Same(true, true) && !SettingsInSaveMath.Same(true, false)
          && SettingsInSaveMath.Same("x", "x") && !SettingsInSaveMath.Same("x", "") && SettingsInSaveMath.Same(new List<string> { "a" }, new List<string> { "a" })
          && !SettingsInSaveMath.Same(new List<string> { "a" }, new List<string> { "a", "b" }) && !SettingsInSaveMath.Same(null, new List<string>())
          && SettingsInSaveMath.Same(DayOfWeek.Monday, DayOfWeek.Monday) && !SettingsInSaveMath.Same(DayOfWeek.Monday, DayOfWeek.Friday) && SettingsInSaveMath.Same(3, 3),
            "values compared as settings: numbers to a hair, lists by their entries");

        // A round trip as the game's Scribe does it: a value at its default is left out of the save, and read back as the default.
        var defaults = new Dictionary<string, object> { ["on"] = true, ["rate"] = 1f, ["mode"] = DayOfWeek.Monday, ["list"] = new List<string>(), ["portraitFolder"] = "", ["newer"] = 5 };
        var source = new Dictionary<string, object> { ["on"] = true, ["rate"] = 1.35f, ["mode"] = DayOfWeek.Friday, ["list"] = new List<string> { "x" }, ["portraitFolder"] = "C:/pictures", ["newer"] = 5 };
        var older = new List<string> { "on", "rate", "mode", "list", "portraitFolder" };
        var writerCarried = SettingsInSaveMath.Carried(older);
        var written = writerCarried.Where(f => !SettingsInSaveMath.Same(source[f], defaults[f])).ToList();
        C(!written.Contains("on") && written.Contains("rate") && !written.Contains("portraitFolder") && writerCarried.Contains("on"),
            "the save holds only what differs from the default, its list names every setting it carries, and nothing kept on this computer");
        object Read(string f) => written.Contains(f) ? source[f] : defaults[f];
        var inForce = new Dictionary<string, object> { ["on"] = false, ["rate"] = 2f, ["mode"] = DayOfWeek.Monday, ["list"] = new List<string> { "y" }, ["portraitFolder"] = "D:/mine", ["newer"] = 9 };
        var readerCarried = SettingsInSaveMath.Carried(defaults.Keys);
        var changes = SettingsInSaveMath.Changes(readerCarried, writerCarried, written.Concat(new[] { "carried" }).ToList(), f => inForce[f], Read);
        foreach (var c in changes) inForce[c.Key] = c.Value;
        C((bool)inForce["on"] && (float)inForce["rate"] == 1.35f && (DayOfWeek)inForce["mode"] == DayOfWeek.Friday && ((List<string>)inForce["list"]).SequenceEqual(new[] { "x" }),
            "loading puts the save's every setting in force, one it left out at its default back to the default");
        C((string)inForce["portraitFolder"] == "D:/mine", "this computer's portrait folder stays");
        C((int)inForce["newer"] == 9, "a setting the save never knew (added to Rimfolk since) keeps the value in force");
        C(changes.Count == 4 && changes.All(c => c.Key != "portraitFolder" && c.Key != "newer"), $"only the settings that differ are set ({changes.Count})");
        var again = SettingsInSaveMath.Changes(readerCarried, writerCarried, written, f => inForce[f], Read);
        C(again.Count == 0, "loading the same save again changes nothing");

        // ================= The code that does it =================

        string inSave = Code("SettingsInSave.cs");
        C(Regex.Matches(inSave, @"Scribe_Collections\.Look\(ref carriedNames, ""(\w+)"", LookMode\.Value\)").Cast<Match>().Count(m => m.Groups[1].Value == SettingsInSaveMath.CarriedKey) == 2,
            "the list is written and read under its key");
        C(inSave.Contains("Scribe.EnterNode(SettingsInSaveMath.Node)") && Regex.Matches(inSave, @"Scribe\.ExitNode\(\);").Count == 2
          && Regex.Matches(inSave, @"finally\s*\{\s*InGameSave = false;\s*Scribe\.ExitNode\(\);").Count == 2,
            "both ways through the save's node, the flag cleared and the node left even on a fault");
        int readAt = inSave.IndexOf("private static void Read()", StringComparison.Ordinal);
        string read = readAt > 0 ? inSave.Substring(readAt, inSave.IndexOf("public static void Loaded()", StringComparison.Ordinal) - readAt) : "";
        int early = read.IndexOf("curXmlParent?[SettingsInSaveMath.Node] == null) return;", StringComparison.Ordinal);
        C(early > 0 && early < read.IndexOf("SetValue", StringComparison.Ordinal) && early < read.IndexOf("EnterNode", StringComparison.Ordinal),
            "a save from before, with no copy, changes nothing and reads nothing");
        C(read.Contains("new CouncilSettings()") && read.Contains("fromSave.ExposeData()"), "the save's copy is read into a fresh settings object");
        C(read.IndexOf("SettingsInSaveMath.Changes", StringComparison.Ordinal) < read.IndexOf("SetValue", StringComparison.Ordinal),
            "the changes are worked out before any is set");
        C(Regex.IsMatch(read, @"catch \(Exception e\)\s*\{\s*CouncilLog\.ErrorOnce\("), "a fault is logged once and the settings in force stay");
        C(!Regex.IsMatch(read, @"WriteSettings|\.Write\(\)"), "the settings file is never written while a save is read");
        C(Regex.IsMatch(inSave, @"LongEventHandler\.ExecuteWhenFinished\(AfterLoad\)") && Regex.IsMatch(inSave, @"WriteSettings\(\);[\s\S]*SettingsAccess\.AfterChange\(ids\)"),
            "once the load is done the settings file takes them and what is set up from them is applied again");
        C(inSave.Contains("BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly"), "the copy works from CouncilSettings' own fields");

        string comp = Code("CouncilGameComponent.cs");
        C(Regex.IsMatch(comp, @"public override void ExposeData\(\)\s*\{\s*base\.ExposeData\(\);\s*(//[^\n]*\n\s*)*SettingsInSave\.Expose\(\);"),
            "the Council component reads the settings first, before anything of the colony's");
        C(Regex.IsMatch(comp, @"public override void FinalizeInit\(\)\s*\{\s*base\.FinalizeInit\(\);\s*(//[^\n]*\n\s*)*SettingsInSave\.Loaded\(\);"),
            "and, once the save is read, has them written and applied");
        // What is set up from the settings at start-up is applied again on writing them, so nothing waits for a restart.
        string mod = Code("ColonyCouncilMod.cs");
        int writeAt = mod.IndexOf("public override void WriteSettings()", StringComparison.Ordinal);
        string write = writeAt > 0 ? mod.Substring(writeAt, mod.IndexOf("DoSettingsWindowContents", StringComparison.Ordinal) - writeAt) : "";
        foreach (var apply in new[] { "HappeningTracker.ApplyEventMode()", "PokeWorldSounds.Apply()", "PokeWorldShelves.Apply()", "PokeWorldWild.Apply()", "StoryPace.Apply()" })
            C(write.Contains(apply), $"writing the settings applies {apply} again");
        C(Code("UI/SettingsPresets.cs").Contains("CouncilStartup.ApplyButtonPosition(true)"), "the bottom bar's order is applied again by SettingsAccess.AfterChange");

        // ================= The settings window's line =================

        string window = Code("UI/SettingsWindow.cs");
        int drawAt = window.IndexOf("public static void Draw(CouncilSettings s, Rect inRect)", StringComparison.Ordinal);
        string draw = drawAt > 0 ? window.Substring(drawAt, window.IndexOf("private static void LeftColumn", StringComparison.Ordinal) - drawAt) : "";
        int lineAt = draw.IndexOf("inRect = SettingsInSave.DrawLine(inRect);", StringComparison.Ordinal);
        C(lineAt > 0 && lineAt < draw.IndexOf("SettingsLayoutMath.LeftWidth", StringComparison.Ordinal) && lineAt < draw.IndexOf("search.OnGUI", StringComparison.Ordinal),
            "the line is drawn at the top of the settings window, above the search box and the pages");
        C(SettingsInSaveMath.LineKey(true) != SettingsInSaveMath.LineKey(false) && SettingsInSaveMath.TipKey(true) != SettingsInSaveMath.TipKey(false),
            "a line of its own with a game loaded and at the main menu");
        C(inSave.Contains("Current.ProgramState == ProgramState.Playing && Current.Game != null") && inSave.Contains("UiKit.FactionChip(")
          && inSave.Contains("Faction.OfPlayerSilentFail") && inSave.Contains("UiKit.Pill(") && inSave.Contains("Icons.Colony"),
            "the colony's chip (its icon and name in its colour) before the line in a game, a pill with the colony glyph at the main menu");

        var lang = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_SettingsInSave.xml")).Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        foreach (var k in SettingsInSaveMath.Keys.Concat(new[] { SettingsInSaveMath.LineKey(true), SettingsInSaveMath.LineKey(false), SettingsInSaveMath.TipKey(true), SettingsInSaveMath.TipKey(false) }))
            C(lang.ContainsKey(k) && lang[k].Trim().Length > 0, $"{k} has its words");
        foreach (var kv in lang)
        {
            C(!kv.Value.Contains('\u2014') && !kv.Value.Contains('\u2013') && !kv.Value.Contains('!'), $"{kv.Key}: no dashes or exclamation marks");
            C(!Regex.IsMatch(kv.Value, @"\{\w+\}"), $"{kv.Key}: nothing to fill in");
        }
        foreach (var k in new[] { SettingsInSaveMath.LineKey(true), SettingsInSaveMath.LineKey(false) })
            if (lang.TryGetValue(k, out var line))
                C(line.EndsWith(".") && line.Count(ch => ch == '.') == 1 && line.Length <= 90, $"{k} is one plain line ({line.Length} characters)");
        C(lang.TryGetValue(SettingsInSaveMath.LineKey(true), out var colonyLine) && colonyLine.Contains("this colony's own") && colonyLine.Contains("save"),
            "with a game loaded: this colony's own, kept in its save");
        C(lang.TryGetValue(SettingsInSaveMath.LineKey(false), out var menuLine) && menuLine.Contains("starting point for new games") && menuLine.Contains("loaded save uses its own"),
            "at the main menu: the starting point for new games, a loaded save using its own");
        C(lang.TryGetValue(SettingsInSaveMath.LocalTipKey, out var localTip) && new[] { "panels", "windows", "text size", "portrait library's folder", "rooms" }.All(localTip.Contains),
            "the tooltip names what stays on this computer");

        // ================= The save's size =================

        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(estimate.Contains("\"SettingsInSave.cs:carriedNames\": (\"fixed\""), "the copy's list has a model in the save size estimate");
        foreach (var f in new[] { "planMaterials", "barPutAway", "councilPageState" })
            C(estimate.Contains($"\"CouncilSettings.cs:{f}\": (\"fixed\""), $"{f}, now in the save too, is counted in it");
        foreach (var f in new[] { "savedRooms", "windowPlaces", "hudPanels" })
            C(estimate.Contains($"\"CouncilSettings.cs:{f}\": (\"settings\""), $"{f}, kept on this computer, is not");
        return n;
    }
}
