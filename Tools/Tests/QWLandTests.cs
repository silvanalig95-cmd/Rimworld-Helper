using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Quiet Wonders' effects and sounds in the land's and the weather's moments (Source/ColonyCouncil/Nature/QWLand.cs,
/// QWLandMath.cs; the player's picks of 29 November 2026): every effect and sound named is Quiet Wonders' own in the
/// player's catalogue, the presets are sane, the sums for a flight, a hop, a leap and a wave, each place keeps the game's own
/// effect for when Quiet Wonders is off, nothing new is shown without it, no god is shown, no text is added, and the
/// effects keep to the map in view and to small numbers.
/// </summary>
public static class QWLandTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders on the land: " + what);
        }

        // ---------------- Every name is its own, in the player's catalogue ----------------
        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        var sounds = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "SoundDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in QWLandMath.Effects) C(flecks.Contains(name), name + " is one of its effects, active in the player's mods");
        foreach (var s in QWLandMath.SoundsUsed) C(sounds.Contains(s) && QuietWondersFxMath.Sounds.Contains(s), s + " is one of its eight sounds");
        C(QWLandMath.SoundsUsed.Length == 7 && !QWLandMath.SoundsUsed.Contains("QW_EaveDrip"), "seven of its eight sounds where they fit (the dripping eaves are its own, after rain)");
        foreach (var kv in QWLandMath.Made)
        {
            var p = kv.Value.preset;
            C(QWLandMath.Effects.Contains(kv.Value.effect) && p.h0 <= p.h1 && p.life0 <= p.life1 && p.life0 > 0f && p.s0 <= p.s1 && p.s0 > 0f && p.a > 0f && p.a <= 1f && p.up0 <= p.up1,
                kv.Key + " is made of one of its effects, its ranges low to high, and it lives and shows");
        }

        // ---------------- The sums, as Quiet Wonders works them out ----------------
        C(QWLandMath.FishName(0.8f) == "QW_FishJump" && QWLandMath.FishName(-0.6f) == "QW_FishJumpL", "a fish leaping right is drawn facing right, one leaping left facing left");
        C(Near(QWLandMath.FlightLife(12f, 4f, 0.2f, 0.3f, 0.5f), 2.4f) && Near(QWLandMath.FlightLife(0.5f, 4f, 0f, 0.3f, 0.5f), 0.3f),
            "a bird's life is its flight at its pace and its wait, less its fading, never under 0.3 seconds");
        C(Near(QWLandMath.FrogFlight(4.5f), 1f) && QWLandMath.FrogFlight(0f) > 0f, "a frog's hop lasts 2·speed/9 seconds (a second at 4.5), and never nothing");
        C(Near(QWLandMath.FacingDegrees(1f, 0f), 90f) && Near(QWLandMath.FacingDegrees(0f, 1f), 0f) && Near(QWLandMath.FacingDegrees(-1f, 0f), -90f),
            "a frog faces the way it hops (90° less its heading)");
        C(Near(QWLandMath.ShoreDegrees(0f, 1f), 0f) && Near(QWLandMath.ShoreDegrees(1f, 0f), 90f), "a wave's foam lies along the shore");
        QWLandMath.NearestEdge(2, 50, 100, 100, out int ex, out int ez);
        QWLandMath.NearestEdge(50, 97, 100, 100, out int nx, out int nz);
        QWLandMath.NearestEdge(98, 40, 100, 100, out int wx, out int wz);
        C(ex == -1 && ez == 0 && nx == 0 && nz == 1 && wx == 1 && wz == 0, "birds leaving fly toward the nearest edge");
        C(QWLandMath.ChipsEach(1) == QWLandMath.ChipsMost && QWLandMath.ChipsEach(20) == 3 && QWLandMath.ChipsEach(100) == QWLandMath.ChipsLeast
          && QWLandMath.ChipsEach(24) * 24 <= QWLandMath.ChipsPerMark, "a mark's chips are shared out over its cells (a landslide's twenty-four cells throw sixty at most)");
        C(QWLandMath.FlockSize(1) == 3 && QWLandMath.FlockSize(5) == 5 && QWLandMath.FlockSize(40) == 7, "a flock is three to seven birds");
        C(QWLandMath.HerdBirdsSeason(0) && QWLandMath.HerdBirdsSeason(2) && !QWLandMath.HerdBirdsSeason(1) && !QWLandMath.HerdBirdsSeason(3),
            "birds fly over a herd crossing in spring and fall only");
        QWLandMath.ChipTone(0f, 0f, 0f, out float cr, out float cg, out float cb);
        QWLandMath.DustTone(1f, 1f, 1f, out float dr, out _, out _);
        C(Near(cr, 0.258f) && Near(cg, 0.252f) && Near(cb, 0.24f) && Near(dr, 0.91f) && QWLandMath.NearWhite(0.99f, 0.98f, 0.99f) && !QWLandMath.NearWhite(0.6f, 0.6f, 0.6f),
            "a chip is its rock's colour lightened a third of the way, its dust almost half (Quiet Wonders' mining)");
        C(QWLandMath.ChipsPerMark <= 70 && QWLandMath.AshFlakesMost <= 10 && QWLandMath.EmbersMost <= 4 && QWLandMath.SeedsAtStage <= 8 && QWLandMath.HerdBirdsChance <= 0.15f
          && QWLandMath.MistChance <= 0.2f && QWLandMath.FrogsOut <= 4 && QWLandMath.StrandedFish <= 5, "small numbers each time (no more chips than Quiet Wonders' own mining keeps)");

        // ---------------- Each place keeps the game's own effect for when it is off ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var places = new (string file, string pattern, string what)[]
        {
            ("Nature/GroundMarks.cs", @"if \(!QWLand\.RockFall\(map, c, rockDef, QWLandMath\.ChipsEach\(cells\.Count\)\)\) Dust\(map, c\);", "a cave opening: chips, else the game's dust"),
            ("Nature/GroundMarks.cs", @"if \(i % 2 == 0 && !QWLand\.RockFall\([^;]*\)\) Dust\(map, c\);", "a scree slope: chips, else the game's dust"),
            ("Nature/GroundMarks.cs", @"if \(!QWLand\.RockFall\(map, c, landRock, [^;]*\)\) Dust\(map, c, 1\.2f\);", "a fissure: chips, else the game's dust"),
            ("Nature/GroundMarks.cs", @"if \(!QWLand\.Welling\(map, c, warm\)\) FleckMaker\.WaterSplash\(", "a spring: water welling and steam, else the game's splash"),
            ("Nature/GroundMarks.cs", @"if \(!QWLand\.RockFall\(map, c, rockDef, QWLandMath\.ChipsEach\(cells\.Count\), 1\.3f\)\) Dust\(map, c, 2f\);", "a landslide: chips, else the game's dust"),
            ("Nature/GroundMarks.cs", @"if \(Rand\.Chance\(0\.3f\) && !QWLand\.Crumbs\(map, c, 0\)\) Dust\(map, c, 1f\);", "a sinkhole's sign: crumbs, else the game's dust"),
            ("Nature/GroundMarks.cs", @"if \(!QWLand\.GivesWay\(map, c, t != mud\)\)\s*\{\s*Dust\(map, c, 1\.4f\);\s*if \(t != mud\) FleckMaker\.WaterSplash\(", "a sinkhole opening: earth falling in, else the game's dust and splash"),
            ("Nature/GroundWaking.cs", @"if \(!QWLand\.RockFall\(map, below, [^;]*\)\)\s*FleckMaker\.ThrowDustPuffThick\(below", "a tremor at the rock faces: chips, else the game's dust"),
            ("Nature/GroundWaking.cs", @"if \(!QWLand\.RockFall\(map, p\.Position, null, 3, 0\.8f\)\) FleckMaker\.ThrowDustPuffThick\(p\.DrawPos", "a stone striking someone: chips, else the game's dust"),
            ("Nature/GroundWaking.cs", @"if \(!QWLand\.Steam\(map, vent\.DrawPos, 1\.2f\)\)\s*for \(int k = 0; k < 4; k\+\+\) FleckMaker\.ThrowSmoke\(vent\.DrawPos", "a new vent: steam, else the game's smoke"),
            ("Happenings/Workers_Round2.cs", @"!QWLand\.FishLeap\(map, c\)\) FleckMaker\.WaterSplash\(", "the fish running: a fish leaping, else the game's splash"),
            ("Happenings/Workers_Round2.cs", @"if \(!QWLand\.MarshBubbles\(ctx\.map, x\.Position\)\) FleckMaker\.ThrowDustPuff\(", "stuck in the bog: bubbles, else the game's puff"),
            ("Happenings/Workers_Round2.cs", @"if \(Rand\.Chance\(0\.25f\) && !QWLand\.Wading\(map, x\.Position\)\) FleckMaker\.ThrowDustPuff\(", "pulled out of the bog: mud splashing, else the game's puff"),
            ("Happenings/Workers_Round3.cs", @"if \(!QWLand\.OutOfWater\(map, c\)\) FleckMaker\.WaterSplash\(", "the seals hauled out: their splash on the water, else the game's splash"),
            ("Happenings/Workers_Round4.cs", @"if \(!QWLand\.Surf\(map, c, 1\.2f\)\) FleckMaker\.WaterSplash\(", "the storm's leavings on the shore: a wave, else the game's splash"),
            ("Happenings/Workers_Round4.cs", @"if \(!QWLand\.Surf\(map, t\.Position, 1\.4f\)\) FleckMaker\.WaterSplash\(", "the sea taking them back: a wave, else the game's splash")
        };
        foreach (var p in places) C(Regex.IsMatch(Code(p.file), p.pattern), p.what + " (" + p.file + ")");
        // No game effect in these files is shown only with Quiet Wonders: wherever both are on a line, the game's is the fallback.
        foreach (var file in new[] { "Nature/GroundMarks.cs", "Nature/GroundWaking.cs", "Happenings/Workers_Round2.cs", "Happenings/Workers_Round3.cs", "Happenings/Workers_Round4.cs" })
        {
            var mixed = Code(file).Split('\n').Where(l => l.Contains("QWLand.") && l.Contains("FleckMaker.")).ToList();
            C(mixed.All(l => Regex.IsMatch(l, @"!QWLand\.\w+\(.*\)\)\s*(FleckMaker|Dust)")), file + ": the game's own effect is shown whenever Quiet Wonders' isn't");
        }
        C(Code("Nature/GroundWaking.cs").Contains("FleckMaker.ThrowSmoke(g.wakeFrom.ToVector3Shifted()"), "the smoke over a waking mountain is the game's, as before, with Quiet Wonders or without");

        // ---------------- Without it, nothing new; no god; no words ----------------
        string land = Code("Nature/QWLand.cs"), math = Code("Nature/QWLandMath.cs");
        C(!Regex.IsMatch(land, @"FleckMaker\.|MoteMaker\.|PlayOneShot|SoundDefOf\.|DefDatabase<FleckDef>|DefDatabase<SoundDef>"),
            "it never shows the game's own effects or sounds by itself, and finds Quiet Wonders' only through the shared helper (nothing new without it or with the setting off)");
        C(land.Contains("var def = QuietWondersFx.Fleck(name);") && land.Contains("!at.ShouldSpawnMotesAt(map)") && land.Contains("private static bool On => QuietWondersFx.On;"),
            "each effect by name through the shared helper (off with the setting), only on the map in view");
        var helpers = Regex.Matches(land, @"internal static (bool|int|void) (\w+)\(Map map[^\n]*\n\s*\{\s*\n\s*if \(!On").Cast<Match>().Select(m => m.Groups[2].Value).ToHashSet();
        foreach (var h in new[] { "RockFall", "Crumbs", "FishLeap", "Frogs", "MarshBubbles", "Wading", "Welling", "Steam", "Surf", "OutOfWater", "CaveDrip", "Embers", "AshFall", "Flock", "BirdsLeave", "BirdsArrive", "HerdBirds", "BirdsComeBack", "StrandedFish" })
            C(helpers.Contains(h), h + " does nothing without Quiet Wonders");
        C(land.Contains("Find.CurrentMap != map") && land.Contains("CurrentViewRect") && Regex.IsMatch(land, @"HerdBirds\(Map map[^\n]*\n\s*\{\s*\n\s*if \(!On \|\| map == null \|\| Find\.CurrentMap != map"),
            "the ash and the herds' birds only on the map being looked at, the ash only over the land in view");
        C(!Regex.IsMatch(land + math, @"QuietWondersFx\.Domain\(|Gods\.|GodLore|GodHands"), "no god is shown: none of the gods' domains, nothing of the gods");
        C(!Regex.IsMatch(land + math, @"\.Translate\(|Speech\.|Tell\.|Letter"), "no words added: it only shows and sounds");

        // ---------------- The two events told from data ----------------
        string landEvents = File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Council_Events_Land.xml"));
        string pondEvents = File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round8_Events.xml"));
        C(Regex.IsMatch(landEvents, @"<defName>Council_Evt_BirdsReturn</defName>(?:(?!</IncidentDef>).)*DilemmaEffect_LandSight""><sight>birdsBack</sight>", RegexOptions.Singleline),
            "the birds coming back in spring fly in over the colony as it is told");
        C(Regex.IsMatch(pondEvents, @"<defName>Rimfolk_Evt_R8E_PondDrawnBack</defName>(?:(?!</IncidentDef>).)*DilemmaEffect_LandSight""><sight>strandedFish</sight>", RegexOptions.Singleline),
            "the fish crowded into a pond drawn back leap in what is left of it as it is told");
        C(land.Contains("case \"birdsBack\":") && land.Contains("case \"strandedFish\":") && land.Contains("if (map == null || !QuietWondersFx.On) return;"),
            "each sight is known, and nothing is shown without Quiet Wonders");

        // ---------------- The places, and the notes ----------------
        C(Code("Nature/LandRegrowth.cs").Contains("QWLand.Seeds(map,") && Code("Nature/LandWater.cs").Contains("QWLand.Frogs(map, at, QWLandMath.FrogsOut);")
          && Code("Nature/WildMigrations.cs").Contains("QWLand.BirdsLeave(map,") && Code("Nature/WildMigrations.cs").Contains("QWLand.BirdsArrive(map,")
          && Code("Beasts/GreatHerds.cs").Contains("QWLand.HerdBirds(map, herd);") && Code("Nature/GroundWaking.cs").Contains("QWLand.AshFall(map,")
          && Code("Nature/GroundWaking.cs").Contains("QWLand.Embers(map, g.wakeFrom,") && Code("Happenings/Workers_Round2.cs").Contains("QWLand.Mist(")
          && Code("Happenings/Workers_Storyteller_Land.cs").Contains("QWLand.RockFall(map, c, hill, each);") && Code("Happenings/Workers_Storyteller_Land.cs").Contains("QWLand.Steam(ctx.map,"),
            "seeds where the land grows back, frogs at the risen pond, birds leaving and coming back and over the herds, embers and ash, mist, the rockslide's chips, the new vent's steam");
        string doc = Path.Combine(root, "docs", "quiet-wonders-land.md");
        C(File.Exists(doc) && new[] { "GroundMarks.cs", "GroundWaking.cs", "LandRegrowth.cs", "LandWater.cs", "WildMigrations.cs", "GreatHerds.cs", "Workers_Round2.cs", "Workers_Round3.cs",
              "Workers_Round4.cs", "Workers_Storyteller_Land.cs", "Council_Events_Land.xml", "Rimfolk_Round8_Events.xml" }.All(f => File.ReadAllText(doc).Contains(f)),
            "docs/quiet-wonders-land.md names every place changed");
        return n;
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
