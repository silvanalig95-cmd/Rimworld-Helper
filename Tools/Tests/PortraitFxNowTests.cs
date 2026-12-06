using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// "Effects showing now" (the player, 6 December 2026: "it would be good if I can in-game ... when I right-click an image
/// ... see which visual effects are currently active, so that I can say or see what is active or not, and can better give
/// feedback on the different options"). The pure rules: the switches' words and what each switches off, the rows read from
/// the effects' state with their versions, strengths and reasons, where the weathers and conditions come from (as the
/// effects read them), the words in the language file, and the seams in the game (the menu, the settings, the drawing's
/// switches, and the reading done only while the window is open).
/// </summary>
public static class PortraitFxNowTests
{
    private static PortraitFxNowRow Row(List<PortraitFxNowRow> rows, string key) => rows.FirstOrDefault(r => r.key == key);

    private static bool Says(PortraitFxNowRow r, string key, string a = null, string b = null) =>
        r != null && r.why.Any(w => w.key == key && (a == null || w.a == a) && (b == null || w.b == b));

    /// <summary>A state as the face engine leaves it: what the scene asks for, eased all the way.</summary>
    private static PortraitFxNowState State(PortraitFxScene s, bool onPerson = true)
    {
        var st = new PortraitFxNowState { scene = s, sceneDrawn = true, onPersonDrawn = onPerson, alive = true };
        var t = PortraitFxMath.Targets(s);
        Array.Copy(t, st.target, t.Length);
        Array.Copy(t, st.level, t.Length);
        for (int i = 0; i < PortraitFxMath.Count; i++) st.versions[i] = PortraitFxMath.Versions((PortraitFx)i);
        return st;
    }

    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "effects showing now: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.Exists(Path.Combine(src, rel)) ? File.ReadAllText(Path.Combine(src, rel)) : "";

        // ---------------- The switches ----------------
        var keys = PortraitFxNowMath.Keys;
        C(keys.Length == keys.Distinct().Count() && keys.All(k => k == k.ToLowerInvariant() && !k.Contains(',') && !k.Contains(' ')),
            "each switch has its own word, in small letters, with no comma or space");
        C(Enum.GetValues(typeof(PortraitFx)).Cast<PortraitFx>().All(fx => keys.Count(k => k == PortraitFxNowMath.Key(fx)) == 1),
            "every effect of the face engine has its switch, once");
        C(Enum.GetValues(typeof(PortraitEdgeFx)).Cast<PortraitEdgeFx>().All(e => keys.Contains(PortraitFxNowMath.EdgeKey(e))) && PortraitFxNowMath.EdgeCount == 10,
            "every edge of what they go through has its switch");
        C(new[] { "lamp", "shade", "corners", "haze" }.All(keys.Contains) && keys.Length == PortraitFxMath.Count + 4 + PortraitFxNowMath.EdgeCount,
            "the lamp's light, the dark where they stand, the corners and the haze have theirs too (53 in all)");
        var groups = keys.Select(PortraitFxNowMath.GroupOf).ToList();
        C(groups.Zip(groups.Skip(1), (a, b) => a <= b).All(x => x) && groups.First() == PortraitFxGroup.Weather && groups.Last() == PortraitFxGroup.Edges,
            "the switches in the window's order: the weather and sky, light and fire, on the person, what they go through");
        C(PortraitFxNowMath.GroupOf("lightning") == PortraitFxGroup.Weather && PortraitFxNowMath.GroupOf("haze") == PortraitFxGroup.Weather
          && PortraitFxNowMath.GroupOf("lamp") == PortraitFxGroup.Light && PortraitFxNowMath.GroupOf("motes") == PortraitFxGroup.Light
          && PortraitFxNowMath.GroupOf("asleep") == PortraitFxGroup.OnPerson && PortraitFxNowMath.GroupOf("painted:asleep") == PortraitFxGroup.Painted
          && PortraitFxNowMath.GroupOf("face:blink") == PortraitFxGroup.Painted, "each word in its part of the window");

        string off = PortraitFxNowMath.Switched("", "rain", false);
        C(off == "rain" && PortraitFxNowMath.IsOff(off, "rain"), "an effect switched off is written as its word");
        off = PortraitFxNowMath.Switched(off, "asleep", false);
        off = PortraitFxNowMath.Switched(off, "lamp", false);
        C(PortraitFxNowMath.OffKeys(off).SequenceEqual(new[] { "rain", "lamp", "asleep" }), "the words switched off kept in the window's order");
        off = PortraitFxNowMath.Switched(off, "rain", true);
        C(!PortraitFxNowMath.IsOff(off, "rain") && PortraitFxNowMath.IsOff(off, "lamp") && PortraitFxNowMath.IsOff(off, "asleep"), "switched on again, the others stay off");
        string later = PortraitFxNowMath.Switched("starfall", "snow", false);
        C(PortraitFxNowMath.IsOff(later, "starfall") && PortraitFxNowMath.IsOff(later, "snow") && PortraitFxNowMath.OffKeys(later).SequenceEqual(new[] { "snow" }),
            "a word a later Rimfolk wrote is kept, and left out of the window's list");
        C(PortraitFxNowMath.OffKeys("").Count == 0 && PortraitFxNowMath.OffKeys(null).Count == 0, "nothing switched off by default (an effect added later is drawn)");

        var scene = new bool[PortraitFxMath.Count];
        var edge = new bool[PortraitFxNowMath.EdgeCount];
        bool any = PortraitFxNowMath.Flags(" Rain, edgecold ,corners", scene, edge, out bool lamp, out bool shade, out bool corners, out bool haze);
        C(any && scene[(int)PortraitFx.Rain] && scene.Count(x => x) == 1 && edge[(int)PortraitEdgeFx.Cold] && edge.Count(x => x) == 1 && corners && !lamp && !shade && !haze,
            "the setting read into what the drawing switches off, whatever its spaces and letters");
        any = PortraitFxNowMath.Flags("", scene, edge, out lamp, out shade, out corners, out haze);
        C(!any && !scene.Any(x => x) && !edge.Any(x => x) && !lamp && !shade && !corners && !haze, "an empty setting switches nothing off");
        var lv = new PortraitEffectLevels { bleed = 0.6f, cold = 0.5f, stress = 0.4f, tired = 0.3f, asleep = 1f, sick = 0.5f };
        edge[(int)PortraitEdgeFx.Cold] = true;
        edge[(int)PortraitEdgeFx.Tired] = true;
        var masked = PortraitFxNowMath.MaskEdges(lv, edge);
        C(masked.cold == 0f && masked.tired == 0f && masked.bleed == 0.6f && masked.stress == 0.4f && masked.asleep == 1f && masked.sick == 0.5f,
            "the edges switched off at nothing, the rest as they were");
        C(Enum.GetValues(typeof(PortraitEdgeFx)).Cast<PortraitEdgeFx>().All(e =>
        {
            var one = new bool[PortraitFxNowMath.EdgeCount];
            one[(int)e] = true;
            var full = new PortraitEffectLevels { bleed = 1, hurt = 1, stress = 1, breaking = 1, cold = 1, heat = 1, tired = 1, high = 1, hunger = 1, dim = 1 };
            return PortraitFxNowMath.EdgeLevel(PortraitFxNowMath.MaskEdges(full, one), e) == 0f
                   && Enum.GetValues(typeof(PortraitEdgeFx)).Cast<PortraitEdgeFx>().Where(o => o != e).All(o => PortraitFxNowMath.EdgeLevel(PortraitFxNowMath.MaskEdges(full, one), o) == 1f);
        }), "each edge's switch takes that edge alone");

        // ---------------- The rows: Yun asleep in a lamplit bedroom with malaria ----------------
        var bedroom = new PortraitFxScene { room = true, open = false, sun = 0f, hour = 23.5f, lamp = 0.7f, sick = 0.4f, asleep = 1f, conditions = new HashSet<string>() };
        var yun = State(bedroom);
        yun.lamp = yun.lampWant = 0.7f;
        yun.lampLabel = "standing lamp";
        yun.glow = 0.4f;
        yun.shade = yun.shadeWant = 0.5f;
        yun.cornersWant = 0.2f;
        yun.corners = 0f;
        yun.sickLabel = "malaria";
        yun.sickStage = "minor";
        yun.sickLook = PortraitEffectsMath.SickBoth;
        var rows = PortraitFxNowMath.Rows(yun, "corners");
        C(rows.Select(r => r.key).SequenceEqual(new[] { "lamp", "motes", "shade", "corners", "sick", "asleep" }),
            "asleep in a lamplit room: the lamp, dust in its light, the dark, the corners, the illness and sleep, in the window's order");
        C(Says(Row(rows, "sick"), "CC_FxNow_Why_NamedStage", "malaria", "minor") && Says(Row(rows, "sick"), "CC_FxNow_Why_ShowsAs_3"),
            "the illness by the game's name and stage, and how it shows (malaria, minor; fever and chills by turns)");
        C(Says(Row(rows, "asleep"), "CC_FxNow_Why_Asleep") && Row(rows, "asleep").version == -1 && Row(rows, "sick").version >= 0,
            "sleep drawn one way, without a version; the illness with its version");
        C(Says(Row(rows, "lamp"), "CC_FxNow_Why_Lit", "standing lamp") && Says(Row(rows, "lamp"), "CC_FxNow_Why_InRoom"), "the lamp by its name, in the same room");
        C(Says(Row(rows, "motes"), "CC_FxNow_Why_InLamplight"), "the dust in the lamp's light");
        C(Says(Row(rows, "shade"), "CC_FxNow_Why_LightAt", "0.4"), "the dark where they stand, by the light there");
        var cornersRow = Row(rows, "corners");
        C(cornersRow.off && cornersRow.strength == 0f && Math.Abs(cornersRow.heading - 0.2f) < 0.001f,
            "switched off: drawn at nothing, with how strong it would be");
        C(Row(rows, "lamp").group == PortraitFxGroup.Light && Row(rows, "sick").group == PortraitFxGroup.OnPerson, "each row in its part");
        yun.corners = 0.2f;
        var allOn = PortraitFxNowMath.Rows(yun, "");
        C(allOn.Count(r => r.off) == 0 && Row(allOn, "corners") != null && Math.Abs(Row(allOn, "corners").strength - 0.2f) < 0.001f
          && Says(Row(allOn, "corners"), "CC_FxNow_Why_Always"), "with nothing switched off, no row is off; the corners drawn as with the backdrop alive");
        yun.cornersWant = yun.corners = 0f;
        C(!PortraitFxNowMath.Rows(yun, "corners").Exists(r => r.key == "corners"), "an effect at nothing, and not heading anywhere, shows no row, off or not");
        var noPainted = PortraitFxNowMath.Rows(State(bedroom, false), "");
        C(!noPainted.Exists(r => r.key == "sick" || r.key == "asleep") && noPainted.Exists(r => r.key == "motes"),
            "the effects on the person only where a painted picture was drawn with them");
        var noBackdrop = State(bedroom);
        noBackdrop.sceneDrawn = false;
        C(PortraitFxNowMath.Rows(noBackdrop, "").Count == 0, "no row of the scene where the portrait was drawn without a backdrop");

        // Painted versions shown.
        yun.paintedCondition = "asleep";
        yun.paintedFace = "blink";
        rows = PortraitFxNowMath.Rows(yun, "");
        C(rows[rows.Count - 2].key == "painted:asleep" && rows[rows.Count - 1].key == "face:blink" && rows[rows.Count - 1].Painted
          && Says(rows[rows.Count - 2], "CC_PortraitAbout_CondWhen_asleep") && Says(rows[rows.Count - 1], "CC_PortraitAbout_FaceWhen_blink"),
            "a painted condition and expression shown, last, with when each shows");

        // ---------------- Mara outdoors at dusk in the rain, lightning ----------------
        var dusk = new PortraitFxScene { open = true, weather = "Rain", rain = 1.2f, wind = 0.8f, sun = 0.3f, hour = 18.6667f, temp = 12f, conditions = new HashSet<string>() };
        var mara = State(dusk);
        mara.version[(int)PortraitFx.Rain] = 2;
        mara.weatherLabel = "rain";
        mara.flash = mara.flashWant = 0.8f;
        mara.flashVersion = 4;
        rows = PortraitFxNowMath.Rows(mara, "");
        var rain = Row(rows, "rain");
        C(rain != null && rain.version == 2 && rain.versions == 6 && PortraitFxNowMath.ShownVersion(rain.version) == 3 && !rain.wonder,
            "the rain's version as the player counts them (3 of 6)");
        C(Says(rain, "CC_FxNow_Why_Weather", "rain") && Says(rain, "CC_FxNow_Why_RainRate", "1.2"), "the rain by the weather's name and its rate");
        var flash = Row(rows, "lightning");
        C(flash != null && flash.version == 4 && flash.versions == 6 && Says(flash, "CC_FxNow_Why_Flash"), "a lightning flash with its version");
        C(Row(rows, "wet") != null && Says(Row(rows, "wet"), "CC_FxNow_Why_OutInRain"), "wet from being out in the rain");
        var low = Row(rows, "lowsun");
        C(low == null || Says(low, "CC_FxNow_Why_Dusk") && Says(low, "CC_FxNow_Why_Hour", "18:40"), "the low sun at dusk, by the hour");
        mara.flash = 0f;
        rows = PortraitFxNowMath.Rows(mara, "lightning");
        C(Row(rows, "lightning").off && Row(rows, "lightning").strength == 0f && Row(rows, "lightning").heading > 0.7f, "lightning switched off: not drawn, what it would be shown");
        rows = PortraitFxNowMath.Rows(mara, "rain");
        C(Row(rows, "rain").off && Row(rows, "rain").strength == 0f && Row(rows, "rain").heading > 0.5f, "rain switched off: not drawn, what it would be shown");

        // A Quiet Wonders version.
        var autumn = new PortraitFxScene { open = true, weather = "Clear", sun = 1f, hour = 12f, season = 2, trees = 4, temp = 10f, conditions = new HashSet<string>() };
        var leaves = State(autumn);
        leaves.versions[(int)PortraitFx.Leaves] = PortraitFxMath.Versions(PortraitFx.Leaves) + 1;
        leaves.version[(int)PortraitFx.Leaves] = PortraitFxMath.Versions(PortraitFx.Leaves);
        var leafRow = Row(PortraitFxNowMath.Rows(leaves, ""), "leaves");
        C(leafRow != null && leafRow.wonder && leafRow.versions == 9 && Says(leafRow, "CC_FxNow_Why_Autumn", "4"), "falling leaves in Quiet Wonders' own version, in autumn by the trees near");

        // Conditions by name.
        var fallout = new PortraitFxScene { open = true, weather = "Clear", sun = 1f, hour = 12f, conditions = new HashSet<string> { "ToxicFallout" } };
        var tox = State(fallout);
        tox.conditions["ToxicFallout"] = "toxic fallout";
        C(Says(Row(PortraitFxNowMath.Rows(tox, ""), "toxic"), "CC_FxNow_Why_Condition", "toxic fallout"), "a game condition by its own name");

        // What they go through.
        var hurt = new PortraitFxNowState { edgesDrawn = true };
        hurt.condition.bleed = 0.5f;
        hurt.condition.health = 0.6f;
        hurt.condition.pain = 0.3f;
        hurt.condition.rest = 0.1f;
        hurt.condition.mood = 0.2f;
        hurt.condition.minor = 0.35f;
        hurt.edges = hurt.edgesWant = new PortraitEffectLevels { bleed = 0.6f, hurt = 0.4f, tired = 0.6f, stress = 0.5f };
        hurt.bloodLabel = "blood loss";
        hurt.bloodStage = "minor";
        rows = PortraitFxNowMath.Rows(hurt, "edgetired");
        C(rows.Select(r => r.key).SequenceEqual(new[] { "edgebleed", "edgehurt", "edgestress", "edgetired" }) && rows.All(r => r.group == PortraitFxGroup.Edges),
            "the edges drawn, in the window's order");
        C(Says(Row(rows, "edgebleed"), "CC_FxNow_Why_Bleeding", "50%") && Says(Row(rows, "edgebleed"), "CC_FxNow_Why_NamedStage", "blood loss", "minor"),
            "bleeding by the game's rate a day, and the blood lost by its name");
        C(Says(Row(rows, "edgehurt"), "CC_FxNow_Why_Pain", "30%") && Says(Row(rows, "edgehurt"), "CC_FxNow_Why_Health", "60%"), "hurt by pain and health");
        C(Says(Row(rows, "edgestress"), "CC_FxNow_Why_Mood", "20%", "35%"), "near a break by the mood and where a break starts");
        C(Row(rows, "edgetired").off && Says(Row(rows, "edgetired"), "CC_FxNow_Why_Rest", "10%"), "tired, switched off, by the rest left");
        hurt.edgesDrawn = false;
        C(PortraitFxNowMath.Rows(hurt, "").Count == 0, "no edge where the edges are not drawn (the setting off, or not read a moment ago)");

        // ---------------- Where the weathers and conditions come from ----------------
        foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx)))
        {
            PortraitFxNowMath.Sources(fx, out var weathers, out var conds);
            bool night = fx == PortraitFx.Fireflies || fx == PortraitFx.Aurora;
            foreach (var w in weathers)
            {
                var s = new PortraitFxScene { open = true, weather = "X" + w, rain = w.Contains("rain") ? 1f : 0f, sun = night ? 0f : 1f, hour = night ? 1f : 12f, temp = 20f, conditions = new HashSet<string>() };
                C(PortraitFxMath.Targets(s)[(int)fx] > 0f, "the weather " + w + " brings " + fx + " as the window says");
            }
            foreach (var c in conds)
            {
                var s = new PortraitFxScene { open = true, weather = "Clear", sun = night ? 0f : 1f, hour = night ? 1f : 12f, temp = 20f, season = 1, conditions = new HashSet<string> { c } };
                C(PortraitFxMath.Targets(s)[(int)fx] > 0f, "the condition " + c + " brings " + fx + " as the window says");
            }
        }
        string fxMath = Read("UI/Faces/PortraitFxMath.cs");
        var allConds = new HashSet<string>();
        foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx)))
        {
            PortraitFxNowMath.Sources(fx, out _, out var conds);
            allConds.UnionWith(conds);
        }
        var named = new HashSet<string>();
        foreach (Match m in Regex.Matches(fxMath, @"Cond\(([^)]*)\)"))
        foreach (Match q in Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\""))
            named.Add(q.Groups[1].Value);
        C(named.Count >= 20 && named.All(allConds.Contains), "every game condition the effects read is named in the window's reasons (" + string.Join(", ", named.Where(x => !allConds.Contains(x))) + ")");

        // ---------------- Numbers and looks ----------------
        C(PortraitFxNowMath.Hour(18.6667f) == "18:40" && PortraitFxNowMath.Hour(0f) == "00:00" && PortraitFxNowMath.Hour(23.999f) == "23:59", "the hour as a clock shows it");
        C(PortraitFxNowMath.Num(0.61f) == "0.6" && PortraitFxNowMath.Pct(0.355f) == "36%" && PortraitFxNowMath.Num(float.NaN) == "0.0", "strengths and shares written plainly");
        C(PortraitFxNowMath.MoonKey(1f) == "CC_FxNow_Why_MoonFull" && PortraitFxNowMath.MoonKey(0.7f) == "CC_FxNow_Why_MoonHalf" && PortraitFxNowMath.MoonKey(0.4f) == "CC_FxNow_Why_MoonThin",
            "the moon by its face (as the gods' signs read it)");
        PortraitFxNowMath.Swatch("zzz", out byte dr, out byte dg, out byte db);
        C(keys.All(k =>
        {
            PortraitFxNowMath.Swatch(k, out byte r, out byte g, out byte b);
            return r != dr || g != dg || b != db;
        }), "every effect has its own colour");
        C(keys.All(k =>
        {
            PortraitFxNowMath.Swatch(k, out byte r, out byte g, out byte b);
            PortraitFxNowMath.Readable(r, g, b, 0.45f, out byte rr, out byte rg, out byte rb);
            return PortraitFxNowMath.Lightness(rr, rg, rb) >= 0.44f && (PortraitFxNowMath.Lightness(r, g, b) < 0.45f || rr == r && rg == g && rb == b);
        }), "every bar light enough to read on the window's dark ground, a light one as it is");
        string icons = Path.Combine(root, "Textures", "ColonyCouncil", "Icons");
        var glyphs = keys.Select(PortraitFxNowMath.Glyph).Where(g => g != null).Distinct().ToList();
        C(glyphs.Count >= 15 && glyphs.All(g => File.Exists(Path.Combine(icons, g + ".png"))), "every glyph is one of Rimfolk's icons");
        C(keys.Count(k => PortraitFxNowMath.Glyph(k) == null) <= 8, "most effects show a glyph, the rest a disc of their colour");

        // ---------------- The words ----------------
        string keyed = Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_PortraitFxNow.xml");
        var words = File.Exists(keyed) ? XDocument.Load(keyed).Root.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value) : new Dictionary<string, string>();
        string allKeyed = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        bool Has(string k) => words.ContainsKey(k) || allKeyed.Contains("<" + k + ">");
        C(keys.All(k => Has(PortraitFxNowMath.NameKey(k)) && Has(PortraitFxNowMath.WhatKey(k))), "every effect has its name and what it draws");
        C(Enum.GetValues(typeof(PortraitFxGroup)).Cast<PortraitFxGroup>().All(g => Has(PortraitFxNowMath.GroupKey(g))), "every part of the window has its heading");
        string math = Read("UI/Faces/PortraitFxNowMath.cs"), window = Read("UI/Faces/PortraitFxNow.cs");
        var used = Regex.Matches(math + window, "\"(CC_FxNow_[A-Za-z_0-9]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        var missing = used.Where(k => !k.EndsWith("_") && !Has(k)).ToList();
        C(used.Count > 40 && missing.Count == 0, "every word the window and its rules use is in the language file (" + string.Join(", ", missing) + ")");
        C(Enumerable.Range(0, 4).All(i => Has("CC_FxNow_Why_ShowsAs_" + i)) && new[] { "On", "Coming", "Going", "Gone", "Off" }.All(w => Has("CC_FxNow_Pill_" + w) && Has("CC_FxNow_PillTip_" + w)),
            "the illness's looks and the pills' words");
        C(words.Count > 150 && words.Values.All(v => !v.Contains('!') && !v.Contains('—')), "plain words, no exclamation marks or em dashes");
        C(words.Where(kv => kv.Key.StartsWith("CC_FxNow_Why_")).All(kv => kv.Value.Length > 0 && !char.IsUpper(kv.Value[0]) && !kv.Value.EndsWith(".")),
            "each reason a short part in small letters, joined with the others");
        C(words.Where(kv => kv.Key.StartsWith("CC_FxNow_What_")).All(kv => kv.Value.EndsWith(".")), "each effect's description a sentence");

        // ---------------- The seams ----------------
        string inspect = Read("UI/Faces/InspectPortrait.cs");
        C(Regex.Matches(inspect, Regex.Escape("\"CC_FxNow_Menu\".Translate().Resolve(), () => Window_PortraitFxNow.Open()")).Count == 2
          && inspect.Contains("public static Pawn ShownPawn"), "in the large portrait's right-click menu, a person's and a creature's");
        string catalog = Read("UI/SettingsCatalog.cs"), settingsWindow = Read("UI/SettingsWindow.cs");
        C(catalog.Contains("Action(\"portraitFxNow\"") && catalog.Contains("fxNow.covers = new[] { \"portraitFxOff\" };") && settingsWindow.Contains("case \"portraitFxNow\":")
          && settingsWindow.Contains("Window_PortraitFxNow.Open();"), "in the settings' Portraits section too, covering the setting it keeps");
        int portraits = catalog.IndexOf("Section(\"CC_SetSec_Portraits\")", StringComparison.Ordinal), panels = catalog.IndexOf("Section(\"CC_SetSec_Panels\")", StringComparison.Ordinal);
        int row = catalog.IndexOf("Action(\"portraitFxNow\"", StringComparison.Ordinal);
        C(portraits > 0 && row > portraits && row < panels, "the settings' button in the Portraits section");
        string councilSettings = Read("CouncilSettings.cs");
        C(councilSettings.Contains("public string portraitFxOff = \"\";") && councilSettings.Contains("Scribe_Values.Look(ref portraitFxOff, \"portraitFxOff\", \"\");"),
            "the switches kept in the settings, and so in the save");
        C(Read("UI/FramedWindowsMath.cs").Contains("new FrameKey(\"PortraitFxNow\""), "the window in Rimfolk's frame");
        string effects = Read("UI/Faces/PortraitEffects.cs");
        int mask = effects.IndexOf("e = PortraitFxOff.Edges(e);", StringComparison.Ordinal);
        C(mask > 0 && mask < effects.IndexOf("if (!e.Any) return;", StringComparison.Ordinal) && effects.Contains("PortraitFxOff.Edges(LevelsOf(p))"),
            "the edges switched off before they are drawn, and their tremble with them");
        string fxSrc = Read("UI/Faces/FaceEngineFx.cs"), near = Read("UI/Faces/FaceEngineFxNear.cs"), aliveSrc = Read("UI/Faces/FaceEngineAlive.cs");
        C(Regex.Matches(fxSrc, Regex.Escape("off[i] ? 0f : v.target[i]")).Count == 2 && fxSrc.Contains("if (PortraitFxOff.Corners) corners = 0f;")
          && fxSrc.Contains("PortraitFxOff.Scene(PortraitFx.Lightning) ? 0f : FxFlashSeen(v)"), "an effect switched off goes as its weather would end (eased), the corners and the lightning too");
        C(near.Contains("BackdropAliveOn && !PortraitFxOff.Shade ? PortraitFxMath.Shade(n.glow)") && near.Contains("BackdropAliveOn && !PortraitFxOff.Lamp ? n.lampTo"),
            "the dark where they stand and the lamp's light switched off as they ease");
        C(aliveSrc.Contains("if (aliveHaze < 0.01f || PortraitFxOff.Haze) return;"), "the haze switched off");
        var callers = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => File.ReadAllText(f).Contains("FxNowOf(")).Select(Path.GetFileName).OrderBy(x => x).ToList();
        var nowOf = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => File.ReadAllText(f).Contains("PortraitEffects.NowOf(")).Select(Path.GetFileName).ToList();
        C(callers.SequenceEqual(new[] { "FaceEngineFxNow.cs", "PortraitFxNow.cs" }) && nowOf.SequenceEqual(new[] { "PortraitFxNow.cs" }),
            "the effects read for the window only by the window, while it is open");
        C(window.Contains("Event.current.type == EventType.Layout && Time.realtimeSinceStartup >= builtAt + PortraitFxNowMath.ReadEvery") && PortraitFxNowMath.ReadEvery >= 0.2f,
            "read a few times a second, not each frame");
        string gather = Read("UI/Faces/FaceEngineFxNow.cs");
        C(!gather.Contains("FxStep(") && !gather.Contains("FxRead(") && !gather.Contains("ConditionOf("), "reading for the window steps or reads nothing the drawing does");
        C(new[] { gather, window, math }.All(s => !s.Contains("new Color(") && !s.Contains("Rand.")), "colours from the effects' own paint and Rimfolk's tokens");
        return n;
    }
}
