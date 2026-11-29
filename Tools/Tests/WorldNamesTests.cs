using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// World events' names with placeholders of their own (the player, 29 November 2026, a letter titled "The timber rafts of
/// {PLACE}"): filled in when the event starts, when a save is read back, and when {NAME} is filled.
/// </summary>
public static class WorldNamesTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "world event names: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil", "World");
        string start = File.ReadAllText(Path.Combine(src, "WorldSituations.cs"));
        string ctx = File.ReadAllText(Path.Combine(src, "WorldSituation.cs"));
        C(Regex.IsMatch(start, @"s\.ctx\.name = SituationContext\.Filled\(s\.ctx, s\.ctx\.name\);\s*string label = worker\.Line\(def\.titles, s\)"),
            "filled in at the start, before the first letter's title");
        C(ctx.Contains("if (Scribe.mode == LoadSaveMode.PostLoadInit) name = Filled(this, name);"), "a name saved unfilled is mended when the save is read");
        C(ctx.Contains("n = n.Formatted(args.ToArray()).Resolve();") && ctx.Contains("args.Add(n.Named(\"NAME\"));"), "and filled whenever {NAME} is");
        // Every placeholder in a name is one the world event's context fills.
        var known = new[] { "PLACE", "FACTION", "ENEMY", "A", "X", "OTHER", "TITLE" };
        int names = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs", "WorldSituationDefs"), "*.xml"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"<names>(.*?)</names>", RegexOptions.Singleline))
                foreach (Match li in Regex.Matches(m.Groups[1].Value, @"<li>([^<]*)</li>"))
                {
                    var holes = Regex.Matches(li.Groups[1].Value, @"\{(\w+)\}").Select(x => x.Groups[1].Value).ToList();
                    if (holes.Count == 0) continue;
                    names++;
                    C(holes.All(known.Contains) && !holes.Contains("NAME"), $"{Path.GetFileName(f)}: \"{li.Groups[1].Value}\" uses only what the context fills");
                }
        C(names >= 29, $"the names with a place in them are checked ({names})");
        return n;
    }
}
