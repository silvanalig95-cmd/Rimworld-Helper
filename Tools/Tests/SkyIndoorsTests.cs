using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// Dynamic Atmosphere's sky kept out of roofed rooms (Source/ColonyCouncil/Integrations/SkyIndoors.cs, SkyIndoorsMath.cs):
/// which of its materials are the sky's, the open cells as runs along each row, the whole-map plane's texture coordinates
/// kept, the mesh's index size; and the seams (found by name and soft, its own drawing left when anything differs, the
/// setting and its words, the roof patch).
/// </summary>
public static class SkyIndoorsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the sky over roofed rooms: " + what);
        }

        // ================= Which layers =================

        C(SkyIndoorsMath.SkyMaterial("DA_MapCloudShadow") && SkyIndoorsMath.SkyMaterial("DA_MapHaze")
          && SkyIndoorsMath.SkyMaterial("DA_MapEvent0") && SkyIndoorsMath.SkyMaterial("DA_MapEventAdd3"),
            "the cloud shadows, the haze and the event tints are the sky's");
        C(!SkyIndoorsMath.SkyMaterial("DA_MapPrecip0") && !SkyIndoorsMath.SkyMaterial("DA_MapRipples") && !SkyIndoorsMath.SkyMaterial("")
          && !SkyIndoorsMath.SkyMaterial(null), "rain and ripples are left to the mod, which keeps them from under roofs itself");

        // ================= The open cells as runs =================

        bool[] Grid(params string[] rows)
        {
            int w = rows[0].Length;
            var g = new bool[w * rows.Length];
            for (int z = 0; z < rows.Length; z++)
                for (int x = 0; x < w; x++)
                    g[z * w + x] = rows[z][x] == '.';
            return g;
        }

        var open = SkyIndoorsMath.Runs(Grid("....", "....", "...."), 4, 3);
        C(open.Count == 3 && open.All(r => r.x0 == 0 && r.x1 == 3), "a map with no roofs is one run a row, the whole width");
        var house = SkyIndoorsMath.Runs(Grid("......", ".##...", ".##..#"), 6, 3);
        C(house.Count == 5 && house[0].x0 == 0 && house[0].x1 == 5 && house[1].x0 == 0 && house[1].x1 == 0 && house[2].x0 == 3 && house[2].x1 == 5
          && house[3].z == 2 && house[4].x0 == 3 && house[4].x1 == 4, "roofed cells split a row into the runs either side of them");
        C(SkyIndoorsMath.Runs(Grid("##", "##"), 2, 2).Count == 0, "all roofed: no runs, nothing of the sky drawn");
        C(SkyIndoorsMath.Runs(null, 3, 3).Count == 0 && SkyIndoorsMath.Runs(new bool[2], 3, 3).Count == 0, "a grid too short reads as no runs");
        var every = SkyIndoorsMath.Runs(Grid(".#.#.#", "#.#.#."), 6, 2);
        C(every.Count == 6 && every.All(r => r.x0 == r.x1), "a chequer of roofs: a run for each open cell");
        C(SkyIndoorsMath.Vertices(250 * 125) > SkyIndoorsMath.MaxVertices16 && SkyIndoorsMath.Vertices(1000) < SkyIndoorsMath.MaxVertices16,
            "a mesh past 65,000 vertices takes 32-bit indices; a map's usual few hundred runs don't need them");

        // ================= The soft edge =================
        // The player: "the transition from roofs should be smoothed out quite a bit further, over a longer length".

        var (shortIn, shortOut) = SkyIndoorsMath.Lengths(SkyEdge.Short);
        var (longIn, longOut) = SkyIndoorsMath.Lengths(SkyEdge.Long);
        var (veryIn, veryOut) = SkyIndoorsMath.Lengths(SkyEdge.VeryLong);
        C(Math.Abs(shortIn + shortOut - 1.5f) < 1e-5 && Math.Abs(longIn + longOut - 4f) < 1e-5 && Math.Abs(veryIn + veryOut - 7f) < 1e-5,
            "the fade a cell and a half, four cells or seven in all");
        C(longIn <= 0.5f && veryIn <= 0.5f && shortIn < 0.5f, "never more than half a cell of it under a roof (on its wall, as a rule)");
        C(SkyIndoorsMath.Ease(0f) == 0f && SkyIndoorsMath.Ease(1f) == 1f && Math.Abs(SkyIndoorsMath.Ease(0.5f) - 0.5f) < 1e-6
          && SkyIndoorsMath.Ease(0.05f) < 0.05f && SkyIndoorsMath.Ease(0.95f) > 0.95f, "eased: slow out of nothing and slow into full, so neither end shows a line");
        bool rising = true;
        for (int k = 1; k <= 100; k++) rising &= SkyIndoorsMath.Ease(k / 100f) >= SkyIndoorsMath.Ease((k - 1) / 100f);
        C(rising, "the ease never turns back");
        C(SkyIndoorsMath.Fade(-longIn, longIn, longOut) == 0f && SkyIndoorsMath.Fade(longOut, longIn, longOut) == 1f && SkyIndoorsMath.Fade(-3f, longIn, longOut) == 0f
          && SkyIndoorsMath.Fade(9f, longIn, longOut) == 1f, "nothing past half a cell under a roof, full past the fade outside");
        C(SkyIndoorsMath.Fade(1.5f, longIn, longOut) > 0.4f && SkyIndoorsMath.Fade(1.5f, longIn, longOut) < 0.6f, "about half way two cells from the start of the long fade");
        C(SkyIndoorsMath.Level(0f) == 0 && SkyIndoorsMath.Level(1f) == SkyIndoorsMath.Levels && SkyIndoorsMath.Level(0.5f) == SkyIndoorsMath.Levels / 2
          && SkyIndoorsMath.Share(SkyIndoorsMath.Levels) == 1f && SkyIndoorsMath.Share(0) == 0f && SkyIndoorsMath.Levels >= 24, "24 steps, the last the layer as the mod draws it");

        var room = Grid("....................", "....................", "....................", "....................", "....................",
                        "....................", "....................", "....................", "........####........", "........####........",
                        "........####........", "........####........", "....................", "....................", "....................",
                        "....................", "....................", "....................", "....................", "....................");
        var field = new SkyIndoorsMath.Field(room, 20, 20);
        C(field.Signed(10f, 10f) < -1.9f && Math.Abs(field.Signed(5.5f, 10f) - 2.5f) < 1e-4 && Math.Abs(field.Signed(7f, 7f) - (float)Math.Sqrt(2)) < 1e-4,
            "the distance to a roof: negative under it, positive outside, round past its corners");
        C(Math.Abs(field.Signed(0.5f, 0.5f) - (float)Math.Sqrt(7.5 * 7.5 + 7.5 * 7.5)) < 1e-3, "far out, still the true distance (no cap)");
        var edgeRoof = Grid("##..", "##..", "....");
        var edgeField = new SkyIndoorsMath.Field(edgeRoof, 4, 3);
        C(Math.Abs(edgeField.Signed(0.5f, 0.5f) + 0.5f) < 1e-4, "past the map's edge counts as open");
        // Checked against every cell of the other kind, on grids of random buildings.
        var rnd = new Random(7);
        float worst = 0f;
        for (int g = 0; g < 12; g++)
        {
            int W = 24, H = 24;
            var o = Enumerable.Repeat(true, W * H).ToArray();
            for (int b = 0; b < 5; b++)
            {
                int x0 = rnd.Next(W - 6), z0 = rnd.Next(H - 6), bw = rnd.Next(1, 7), bh = rnd.Next(1, 7);
                for (int z = z0; z < z0 + bh; z++)
                    for (int x = x0; x < x0 + bw; x++) o[z * W + x] = false;
            }
            var f = new SkyIndoorsMath.Field(o, W, H);
            for (int k = 0; k < 150; k++)
            {
                float px = (float)rnd.NextDouble() * W, pz = (float)rnd.NextDouble() * H;
                bool here = o[(int)pz * W + (int)px];
                float best = here ? float.MaxValue : Math.Min(Math.Min(px, W - px), Math.Min(pz, H - pz));
                for (int z = 0; z < H; z++)
                    for (int x = 0; x < W; x++)
                    {
                        if (o[z * W + x] == here) continue;
                        float dx = Math.Max(Math.Max(x - px, 0f), px - (x + 1)), dz = Math.Max(Math.Max(z - pz, 0f), pz - (z + 1));
                        best = Math.Min(best, (float)Math.Sqrt(dx * dx + dz * dz));
                    }
                if (best == float.MaxValue) continue;
                worst = Math.Max(worst, Math.Abs(f.Signed(px, pz) - (here ? best : -best)));
            }
        }
        C(worst < 0.01f, $"the distance as a full search finds it, on random buildings (worst {worst:0.000} cells)");

        var pieces = SkyIndoorsMath.Pieces(room, 20, 20, longIn, longOut);
        bool Covered(float x, float z, out int level)
        {
            foreach (var p in pieces)
                if (x >= p.x0 && x < p.x1 && z >= p.z0 && z < p.z1)
                {
                    level = p.level;
                    return true;
                }
            level = 0;
            return false;
        }
        C(!Covered(10f, 10f, out _) && !Covered(9.4f, 9.4f, out _), "nothing of the sky under the roof past the fade");
        C(Covered(0.1f, 0.1f, out int far) && far == SkyIndoorsMath.Levels && Covered(19.9f, 19.9f, out int far2) && far2 == SkyIndoorsMath.Levels, "the open far from the roof at full strength");
        var steps = new List<int>();
        for (float x = 7.9f; x >= 2.9f; x -= 0.25f)
        {
            Covered(x, 10.1f, out int l);
            steps.Add(l);
        }
        bool up = true;
        for (int k = 1; k < steps.Count; k++) up &= steps[k] >= steps[k - 1];
        C(up && steps[0] > 0 && steps[0] < SkyIndoorsMath.Levels / 4 && steps.Last() == SkyIndoorsMath.Levels && steps.Distinct().Count() >= 10,
            $"stepping up from the roof's edge to full over four cells, in many small steps ({string.Join(" ", steps)})");
        C(pieces.All(p => p.x1 > p.x0 && p.z1 > p.z0 && p.level > 0 && p.level <= SkyIndoorsMath.Levels), "every piece has a size and a step");
        C(pieces.Any(p => p.z1 - p.z0 > 0.3f && p.level < SkyIndoorsMath.Levels), "equal runs one above another joined into one piece");
        var bare = SkyIndoorsMath.Pieces(Grid("....", "....", "...."), 4, 3, longIn, longOut);
        C(bare.Count == 1 && bare[0].x0 == 0f && bare[0].x1 == 4f && bare[0].z0 == 0f && bare[0].z1 == 3f && bare[0].level == SkyIndoorsMath.Levels,
            "no roof: the whole map one piece at full strength");
        var veryPieces = SkyIndoorsMath.Pieces(room, 20, 20, veryIn, veryOut);
        C(veryPieces.Count > 0 && !veryPieces.Any(p => p.level == SkyIndoorsMath.Levels && p.x0 >= 2f && p.x0 < 7f && p.z0 >= 9f && p.z0 < 11f),
            "the very long fade isn't full yet five cells out");

        // ================= The plane's texture coordinates =================

        C(Math.Abs(SkyIndoorsMath.PlaneUv(125.5f, 125.5f) - 100f) < 1e-4 && Math.Abs(SkyIndoorsMath.PlaneUv(135.5f, 125.5f) - 101f) < 1e-4
          && Math.Abs(SkyIndoorsMath.PlaneUv(-874.5f, 125.5f)) < 1e-3, "the open-sky mesh gives each point the whole-map plane's coordinate (0 to 200 across 2000 cells round the centre)");
        C(SkyIndoorsMath.RebuildEvery == 0.5f, "built again at most twice a second, as the mod's own roof mask");

        // ================= The seams =================

        string code = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Integrations", "SkyIndoors.cs"));
        C(code.Contains("\"DynamicAtmosphere.MapComponent_Atmosphere\"") && code.Contains("\"DrawQuad\"") && code.Contains("GenTypes.GetTypeInAnyAssembly")
          && code.Contains("public static bool Prepare() => SkyIndoors.Target() != null"), "found by name; without the mod no patch is made");
        C(code.Contains("if (!RimfolkPatches.On) return true;") && code.Contains("if (!SkyIndoors.On) return true;") && code.Contains("return !SkyIndoors.Draw(mat, center, altitude);"),
            "its own drawing stands with the setting or the deeper hooks off, or whenever Rimfolk doesn't draw");
        C(code.Contains("failed = true;") && code.Contains("CouncilLog.ErrorOnce"), "an error draws as the mod does from then on, logged once");
        C(code.Contains("!roofs.Roofed(i) && !fog.IsFogged(i)"), "open means not roofed and not fogged, as the mod's own roof mask reads it");
        C(code.Contains("[HarmonyPatch(typeof(RoofGrid), nameof(RoofGrid.SetRoof))]") && code.Contains("CellFogChanged") && code.Contains("MapFogged"),
            "a roof or the fog changing builds the mesh again");
        C(!code.Contains("Messages.Message"), "no messages");
        string settings = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "CouncilSettings.cs"));
        string catalog = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "SettingsCatalog.cs"));
        C(settings.Contains("public bool skyIndoorsClear = true;") && settings.Contains("Scribe_Values.Look(ref skyIndoorsClear, \"skyIndoorsClear\", true);")
          && catalog.Contains("Mod(Toggle(\"skyIndoorsClear\", \"CC_Settings_SkyIndoors\", \"CC_SetNote_SkyIndoors\", \"deepHooks\"), DynamicAtmosphereId)")
          && catalog.Contains("DynamicAtmosphereId = \"astryl.dynamicatmosphere\""), "a setting, on by default, on the other mods' page under Dynamic Atmosphere");
        C(settings.Contains("public SkyEdge skyIndoorsEdge = SkyEdge.Long;") && settings.Contains("Scribe_Values.Look(ref skyIndoorsEdge, \"skyIndoorsEdge\", SkyEdge.Long);")
          && catalog.Contains("Choice(\"skyIndoorsEdge\"") && code.Contains("SkyIndoorsMath.Lengths(Edge)") && code.Contains("s.edge != Edge"),
            "the fade's length a setting (long by default), the mesh built again when it changes");
        string keyed = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        C(new[] { "Short", "Long", "VeryLong" }.All(o => keyed.Contains("<CC_SkyIndoorsEdge_" + o + ">") && keyed.Contains("<CC_SkyIndoorsEdge_" + o + "_Tip>")
          && keyed.Contains("<CC_SetNote_SkyIndoorsEdge_" + o + ">")) && keyed.Contains("<CC_Settings_SkyIndoorsEdge_Tip>"), "the fade's lengths named");
        C(new[] { "CC_Settings_SkyIndoors", "CC_Settings_SkyIndoors_Tip", "CC_SetNote_SkyIndoors", "CC_SetSec_Mod_DynamicAtmosphere" }.All(k => keyed.Contains("<" + k + ">")),
            "its words are there");
        // The player, 5 December 2026: "these dark clouds are super dark and always make it look like night ... maybe these
        // clouds make them a little bit less dark".
        C(SkyIndoorsMath.CloudShare(SkyClouds.AsItDraws) == 1f && SkyIndoorsMath.CloudShare(SkyClouds.ALittleLighter) == 0.7f
          && SkyIndoorsMath.CloudShare(SkyClouds.Lighter) == 0.5f && SkyIndoorsMath.CloudShare(SkyClouds.MuchLighter) == 0.3f, "the cloud shadows at all, 70%, half or 30% of its strength");
        C(settings.Contains("public SkyClouds skyClouds = SkyClouds.ALittleLighter;") && settings.Contains("Scribe_Values.Look(ref skyClouds, \"skyClouds\", SkyClouds.ALittleLighter);")
          && catalog.Contains("Choice(\"skyClouds\"") && catalog.Contains("\"AsItDraws\", \"ALittleLighter\", \"Lighter\", \"MuchLighter\""),
            "a setting under Dynamic Atmosphere, a little lighter by default");
        C(code.Contains("SkyIndoors.Lighten(mat);") && code.Contains("mat.name != SkyIndoorsMath.ShadowMaterial") && code.Contains("mat.SetFloat(StrengthId, mat.GetFloat(StrengthId) * share)")
          && code.IndexOf("SkyIndoors.Lighten(mat);", StringComparison.Ordinal) < code.IndexOf("if (!SkyIndoors.On) return true;", StringComparison.Ordinal),
            "only its cloud shadows, at the share of the strength it set this frame, whether or not the sky is kept out of rooms");
        C(new[] { "AsItDraws", "ALittleLighter", "Lighter", "MuchLighter" }.All(o => keyed.Contains("<CC_SkyClouds_" + o + ">") && keyed.Contains("<CC_SkyClouds_" + o + "_Tip>")
          && keyed.Contains("<CC_SetNote_SkyClouds_" + o + ">")) && keyed.Contains("<CC_Settings_SkyClouds_Tip>"), "the darkness's choices named");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
