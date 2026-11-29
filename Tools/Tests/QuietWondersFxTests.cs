using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// Quiet Wonders' effects lent to Rimfolk (Source/ColonyCouncil/Integrations/QuietWondersFx.cs, QuietWondersFxMath.cs; the
/// player's rule of 29 November 2026): every effect and sound named is Quiet Wonders' own in the player's catalogue, each
/// god's domain has its effects, the presets are sane, and the seams (by name, through its own spawn, an answer for the
/// caller's fallback, the setting).
/// </summary>
public static class QuietWondersFxTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders' effects: " + what);
        }
        // The player's catalogue: every def of their mods, by type, name, mod and whether it is active.
        var rows = new System.Collections.Generic.List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var qwFlecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        var qwSounds = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "SoundDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        C(qwFlecks.Count >= 60 && qwSounds.Count == 8, $"Quiet Wonders is active in the player's mods ({qwFlecks.Count} effects, {qwSounds.Count} sounds)");
        foreach (var name in QuietWondersFxMath.Presets.Keys)
            C(qwFlecks.Contains(QuietWondersFxMath.DefOf(name)), name + " is one of its effects" + (name != QuietWondersFxMath.DefOf(name) ? " (" + QuietWondersFxMath.DefOf(name) + ")" : ""));
        C(QuietWondersFxMath.Domains.All(d => QuietWondersFxMath.Domain(d).All(x => !QuietWondersFxMath.WaterOnly.Contains(x))),
            "no domain shows an effect that only floats on water (Quiet Wonders' petal ends at once on land)");
        C(QuietWondersFxMath.Presets["QW_Leaf"].rest1 > 0f && QuietWondersFxMath.Presets["PetalFall"].rest1 > 0f && QuietWondersFxMath.Presets["QW_RockChip"].rest1 > 0f
          && QuietWondersFxMath.Presets["QW_RockChip"].orbit > 0f, "what falls or is thrown lies a while where it lands (and a chip is thrown up)");
        foreach (var d in QuietWondersFxMath.Domains)
        {
            var list = QuietWondersFxMath.Domain(d);
            C(list.Count >= 2 && list.All(x => QuietWondersFxMath.Presets.ContainsKey(x)), $"the {d} domain has its own effects, each in the table ({string.Join(", ", list)})");
        }
        C(QuietWondersFxMath.Domain("Nowhere").Count == 0, "an unknown domain has none (the game's own effects then)");
        foreach (var s in QuietWondersFxMath.Sounds) C(qwSounds.Contains(s), s + " is one of its sounds");
        foreach (var kv in QuietWondersFxMath.Presets)
        {
            var p = kv.Value;
            C(p.h0 <= p.h1 && p.life0 <= p.life1 && p.life0 > 0f && p.s0 <= p.s1 && p.s0 > 0f && p.a > 0f && p.a <= 1f && p.up0 <= p.up1,
                kv.Key + ": its ranges run low to high, it lives and shows");
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string code = File.ReadAllText(Path.Combine(src, "Integrations", "QuietWondersFx.cs"));
        C(code.Contains("\"QuietWonders.QWSpawn\"") && code.Contains("\"QuietWonders.QWFleckSystem\"") && code.Contains("map.flecks.CreateFleck(new FleckCreationData")
          && code.Contains("GetNamedSilentFail(name)"), "found by name, made through its own spawn where found, else the game's own call");
        C(code.Contains("QuietWondersFxMath.WaterOnly.Contains(name)") && code.Contains("IsWater"), "one that floats on water shows only on water, else the caller's own effect");
        C(code.Contains("public static bool Show(") && code.Contains("public static bool Play(") && code.Contains("return false;"),
            "every call answers whether it showed anything, so the caller shows the game's own effect when it didn't");
        string settings = File.ReadAllText(Path.Combine(src, "CouncilSettings.cs")), catalog = File.ReadAllText(Path.Combine(src, "UI", "SettingsCatalog.cs"));
        C(settings.Contains("public bool quietWondersFx = true;") && settings.Contains("Scribe_Values.Look(ref quietWondersFx, \"quietWondersFx\", true);")
          && catalog.Contains("Mod(Toggle(\"quietWondersFx\", \"CC_Settings_QWFx\", \"CC_SetNote_QWFx\"), QuietWondersId)"), "a setting under Quiet Wonders, on by default");
        C(File.ReadAllText(Path.Combine(root, "CLAUDE.md")).Contains("Quiet Wonders' effects (the player's rule since 29 November 2026"), "the player's standing rule in CLAUDE.md");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
