using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Quiet Wonders' effects in the rest of Rimfolk's occurrences (Source/ColonyCouncil/Integrations/QWSweepMath.cs, QWSweep.cs,
/// QWSweepCreatures.cs; the player, 2 December 2026: "are quiet wonders also considered for all kinsd of occurences besides
/// gods? perhaps they also fit elsewhere"): every effect and sound named is Quiet Wonders' own in the player's catalogue, each
/// Pokémon type has its own, the few made otherwise are sane, and for the explicit list of places changed, each keeps the
/// game's own effect as the fallback (or shows nothing new without Quiet Wonders where it had none), the sweep leaves none of
/// the game's generic effects in its folders unlooked at but the ones kept on purpose, and the notes name every place.
/// </summary>
public static class QWSweepTests
{
    /// <summary>
    /// The places changed, file by file: how many calls keep the game's own effect as the fallback (the call first, the
    /// game's after it when nothing showed), and how many show only with Quiet Wonders (nothing showed there before).
    /// </summary>
    public static readonly Dictionary<string, (int fallback, int added)> Places = new Dictionary<string, (int, int)>
    {
        ["Beasts/GreatHerds.cs"] = (1, 0),
        ["Happenings/Dangers.cs"] = (13, 0),
        ["Happenings/Workers_Round2.cs"] = (4, 0),
        ["Happenings/Workers_Round3.cs"] = (4, 0),
        ["Happenings/Workers_Round4.cs"] = (3, 0),
        ["Happenings/Workers_Variety3.cs"] = (1, 0),
        ["Integrations/MagicFamiliars.cs"] = (4, 0),
        ["Integrations/PokeWorldTypes.cs"] = (7, 0),
        ["Integrations/PokeWorldVisits.cs"] = (0, 2),
        ["OldPowers/OldPowersFinds.cs"] = (2, 0),
        ["Peoples/Events/HuntOrTame.cs"] = (1, 0),
        ["Peoples/Events/LatticeMechlink.cs"] = (1, 0),
        ["Peoples/Events/MossSeed.cs"] = (1, 0),
        ["Peoples/Events/PeopleWorkOn.cs"] = (3, 0),
        ["Peoples/Events2/EnclavePad.cs"] = (1, 0),
        ["Peoples/Events2/RiverCrossing.cs"] = (2, 0),
        ["Peoples/Events3/DroveCrossing.cs"] = (1, 0),
        ["Peoples/Events3/OldShrine.cs"] = (1, 0),
        ["Peoples/Events3/RoadGang.cs"] = (2, 0),
        ["Peoples/Events3/SpringCalving.cs"] = (2, 0),
        ["Peoples/Events4/BoatBuilders.cs"] = (2, 0),
        ["Peoples/Events4/BrokerPod.cs"] = (1, 0),
        ["Peoples/Events4/FouledWater.cs"] = (1, 0),
        ["Peoples/Events4/KnotLanterns.cs"] = (1, 0),
        ["Peoples/Events4/PeopleEvents4.cs"] = (4, 0),
        ["Peoples/Events5/GraveGarden.cs"] = (1, 0),
        ["Peoples/Events5/PeopleEvents5.cs"] = (4, 0),
        ["Peoples/Events5/WagonOfOurOwn.cs"] = (1, 0),
        ["Peoples/Events6/OldWoodSeeds.cs"] = (1, 0),
        ["Peoples/Events6/PeopleEvents6.cs"] = (8, 0),
        ["Peoples/Events6/StormTower.cs"] = (1, 0),
        ["Peoples/Events7/LineCrew.cs"] = (2, 0),
        ["Peoples/Events7/OilInGround.cs"] = (2, 0),
        ["Peoples/Events7/PeopleEvents7.cs"] = (5, 0),
        ["Peoples/Events7/WorkThatStays.cs"] = (3, 0),
        ["Peoples/Events8/PeopleEvents8.cs"] = (2, 0),
        ["Peoples/Events9/FeralMech.cs"] = (1, 0),
        ["Peoples/Events9/LatticeLinked.cs"] = (1, 0),
        ["Peoples/Events9/PeopleEvents9.cs"] = (2, 0),
        ["Peoples/PeoplesD.cs"] = (2, 0),
        ["Peoples/PeoplesD2.cs"] = (1, 0),
        ["Peoples/PeoplesE.cs"] = (5, 0),
        ["Peoples/PeoplesF.cs"] = (6, 0),
        ["Peoples/PeoplesF2.cs"] = (1, 0),
        ["Peoples/PeoplesG.cs"] = (4, 0),
        ["PlayOut/OnMapPlays.cs"] = (1, 0),
        ["PlayOut/OnMapThings.cs"] = (1, 0),
        ["PlayOut/OnMapTimed.cs"] = (3, 0),
        ["PlayOut/PlayDead.cs"] = (1, 0),
        ["PlayOut/PlayFire.cs"] = (2, 0),
        ["PlayOut/PlaySmash.cs"] = (0, 1),
        ["Storylines/StorylineGrave.cs"] = (0, 2),
        ["Touches/VisualTouches.cs"] = (0, 1)
    };

    /// <summary>The folders swept: the storyteller's events, the play-outs, the answers, the peoples, the old powers, the storylines, the arcs, the beasts.</summary>
    private static readonly string[] Folders = { "Happenings", "PlayOut", "Dilemmas", "Peoples", "OldPowers", "Storylines", "Arcs", "Beasts" };

    /// <summary>
    /// The game's effects in those folders left as they were on purpose: the light and heat of a fire itself (Quiet Wonders
    /// has none; its embers and smoke show beside them: a stash burned, the pyre, a torch held to something) and the glow over
    /// a people's old shrine as it is raised (nothing of Quiet Wonders' fits there without reading as a god's sign).
    /// </summary>
    private static readonly string[] Kept =
    {
        "FleckMaker.ThrowLightningGlow(shrine.DrawPos, map, 1.5f);",
        "FleckMaker.ThrowFireGlow(v, map, 1f);",
        "if (Rand.Chance(0.6f)) FleckMaker.ThrowFireGlow(v, map, Rand.Range(1.1f, 1.8f));",
        "if (Rand.Chance(0.1f)) FleckMaker.ThrowHeatGlow(c.Position, map, 1.4f);",
        "FleckMaker.ThrowFireGlow(at.ToVector3Shifted(), map, 0.6f);"
    };

    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders' sweep of Rimfolk's other occurrences: " + what);
        }

        // ---------------- Every name in the player's catalogue ----------------
        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        var sounds = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "SoundDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in QWSweepMath.All) C(flecks.Contains(QuietWondersFxMath.DefOf(name)), name + " is one of its effects, active in the player's mods");
        foreach (var s in new[] { QWSweepMath.RockSound, QWSweepMath.GritSound }) C(sounds.Contains(s), s + " is one of its sounds");
        C(QWSweepMath.Chips.All(QWSweepMath.All.Contains), "each rock chip is in the list checked");
        C(!QWSweepMath.All.Any(QuietWondersFxMath.WaterOnly.Contains), "none of them floats on water only (each shows on land)");

        // ---------------- Each Pokémon type's own ----------------
        foreach (var t in QWSweepMath.Types)
        {
            string e = QWSweepMath.TypeEffect(t);
            C(QWSweepMath.All.Contains(e) && QWSweepMath.TypeEffect("PW_" + t) == e, t + " shows " + e + ", one of the effects checked, by its bare name or PokéWorld's");
        }
        C(QWSweepMath.TypeEffect("Fire") == QWSweepMath.Ember && QWSweepMath.TypeEffect("Ice") == QWSweepMath.SnowPuff && QWSweepMath.TypeEffect("Electric") == QWSweepMath.Spark
          && QWSweepMath.TypeEffect("Water") == QWSweepMath.Drip && QWSweepMath.TypeEffect("Grass") == QWSweepMath.Leaf, "fire shows embers, ice snow, electric sparks, water drips, grass leaves");
        C(QWSweepMath.TypeEffect(null) == QWSweepMath.Kick && QWSweepMath.TypeEffect("Normal") == QWSweepMath.Kick, "a type it has nothing for (or none) kicks up dust");
        C(QWSweepMath.Types.Select(QWSweepMath.TypeEffect).Distinct().Count() >= 10, "the types show a good many different effects");

        // ---------------- The few made otherwise, how many, the small rules ----------------
        foreach (var (name, p) in new[] { ("Trickle", QWSweepMath.Trickle), ("TreeLeaf", QWSweepMath.TreeLeaf), ("Passing", QWSweepMath.Passing) })
            C(p.h0 <= p.h1 && p.life0 <= p.life1 && p.life0 > 0f && p.s0 <= p.s1 && p.s0 > 0f && p.a > 0f && p.a <= 1f && p.up0 <= p.up1 && p.rest0 <= p.rest1,
                name + ": its ranges run low to high, it lives and shows");
        C(QWSweepMath.Trickle.h0 > QuietWondersFxMath.Presets["QW_Crumb"].h1, "grit trickles down from higher than a crumb off the ground");
        C(QWSweepMath.TreeLeaf.h0 > QuietWondersFxMath.Presets["QW_Leaf"].h0 && QWSweepMath.TreeLeaf.up1 < 0f && QWSweepMath.TreeLeaf.rest1 > 0f,
            "a leaf off a tree comes down from a crown's height and lies a moment");
        C(QWSweepMath.PassingSpeed(0f) == 0f && QWSweepMath.PassingSpeed(3.8f) > 1.9f && QWSweepMath.PassingSpeed(3.8f) * QWSweepMath.Passing.life0 <= 3.8f + 0.01f,
            "the light passing between a mage and an animal goes their way and no farther than the one it goes to in its life");
        var counts = new[]
        {
            QWSweepMath.SparksWork, QWSweepMath.SparksCut, QWSweepMath.SparksScrap, QWSweepMath.EmbersBurnt, QWSweepMath.EmbersLit, QWSweepMath.ChipsRockfall, QWSweepMath.ChipsDen,
            QWSweepMath.ChipsTornDown, QWSweepMath.ChipsChisel, QWSweepMath.ChipsWork, QWSweepMath.LeavesFelled, QWSweepMath.LeavesShaken, QWSweepMath.LaunchSplashes,
            QWSweepMath.GraveFound, QWSweepMath.GraveMourned, QWSweepMath.FamiliarBound, QWSweepMath.FamiliarLost, QWSweepMath.LegendArrives, QWSweepMath.LegendStays
        };
        C(counts.All(c => c >= 1 && c <= 10), "every moment shows a handful at most (" + string.Join(", ", counts) + ")");
        C(QWSweepMath.HerdDustChance(true) > QWSweepMath.HerdDustChance(false) && QWSweepMath.HerdDustChance(false) > 0f && QWSweepMath.HerdDustChance(true) <= 1f,
            "a stampede raises more dust than a herd walking");
        C(QWSweepMath.MostHerdDust <= 4 && QWSweepMath.HerdAtLeast >= 4, "a few puffs a look behind the herds, four head at least to count as one");
        C(QWSweepMath.LegendChance > 0f && QWSweepMath.LegendChance < 1f && QWSweepMath.LegendStays <= QWSweepMath.LegendArrives, "a legendary visitor's own now and then, more as it comes");

        // ---------------- The places: the game's own kept as the fallback ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        var call = new Regex(@"(!?)QWSweep(?:Creatures)?\.(?!RockNear\b|InView\b)([A-Z]\w*)\(");
        int fallbacks = 0, added = 0;
        foreach (var kv in Places)
        {
            string text = Code(kv.Key);
            var calls = call.Matches(text).Cast<Match>().ToList();
            var guarded = calls.Where(m => m.Groups[1].Value == "!").ToList();
            C(guarded.Count == kv.Value.fallback && calls.Count - guarded.Count == kv.Value.added,
                kv.Key + ": " + kv.Value.fallback + " places keep the game's own effect, " + kv.Value.added + " show only with Quiet Wonders (found " + guarded.Count + " and " + (calls.Count - guarded.Count) + ")");
            foreach (var m in guarded)
            {
                // The game's own effect comes right after the call (on its line, or in the block under it), before any other Quiet Wonders call.
                string after = text.Substring(m.Index + m.Length, Math.Min(400, text.Length - m.Index - m.Length));
                var next = call.Match(after);
                if (next.Success) after = after.Substring(0, next.Index);
                bool own = after.Contains("FleckMaker.") || after.Contains("AnimalPowers.Glow(");
                int line = text.Take(m.Index).Count(ch => ch == '\n') + 1;
                C(own, kv.Key + ":" + line + " (" + m.Groups[2].Value + "): the game's own effect when Quiet Wonders showed nothing");
            }
            fallbacks += guarded.Count;
            added += calls.Count - guarded.Count;
        }
        C(fallbacks == 124 && added == 6, "the sweep's places: " + fallbacks + " with the game's own kept, " + added + " new with Quiet Wonders only");

        // The added ones, each where it belongs.
        C(Code("Integrations/PokeWorldVisits.cs").Contains("QWSweepCreatures.Legendary(p, true);") && Code("Integrations/PokeWorldVisits.cs").Contains("QWSweepCreatures.Legendary(v, false);"),
            "a legendary visitor: its type's own as it comes, and now and then while it stays");
        C(Regex.Matches(string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText)), Regex.Escape("QWSweepCreatures.Pulse(")).Count == 1
          && Code("Touches/VisualTouches.cs").Contains("QWSweepCreatures.Pulse(map, view, pulses);"),
            "the herds' dust runs on the touches' look alone (twice a second at most, in view), never each tick");
        string grave = Code("Storylines/StorylineGrave.cs");
        C(grave.Contains("QWSweep.Remembered(map, t.TrueCenter(), QWSweepMath.GraveFound);") && grave.Contains("QWSweep.Remembered(map, marker.TrueCenter(), QWSweepMath.GraveMourned);"),
            "the founder's grave: memory lights as it is marked and when the mourners stand at it");
        C(Code("PlayOut/PlaySmash.cs").Contains("QWSweep.Wreck(map, piece.Position, piece.Stuff, 1.2f);"), "a likeness smashed: pieces of it flying, in its stuff's colour");
        C(Code("Beasts/GreatHerds.cs").Contains("if (!QWSweep.Uprooted(map, c)) FleckMaker.ThrowDustPuff(c, map, 0.6f);"),
            "a crop flattened in a stampede is shown where it happens (the words say so): earth and a leaf, else the game's dust");

        // ---------------- The sweep is whole: no generic effect left unlooked at ----------------
        var generic = new Regex(@"FleckMaker\.(ThrowDustPuff|ThrowDustPuffThick|ThrowMicroSparks|ThrowSmoke|WaterSplash|ThrowAirPuffUp|ThrowLightningGlow|ThrowFireGlow|ThrowHeatGlow)\b|AnimalPowers\.Glow\(");
        var files = Folders.SelectMany(d => Directory.GetFiles(Path.Combine(src, d), "*.cs", SearchOption.AllDirectories))
            .Concat(Directory.GetFiles(Path.Combine(src, "Integrations"), "PokeWorld*.cs")).Concat(Directory.GetFiles(Path.Combine(src, "Integrations"), "Magic*.cs"));
        var left = new List<string>();
        foreach (var f in files)
        {
            var lines = File.ReadAllLines(f);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!generic.IsMatch(lines[i]) || lines[i].Contains("static void Glow")) continue;
                string near = string.Join("\n", lines.Skip(Math.Max(0, i - 3)).Take(Math.Min(4, i + 1)));
                // Quiet Wonders tried first: through the sweep's, the land's or another part's helper, or the shared one with its count.
                if (Kept.Contains(lines[i].Trim()) || Regex.IsMatch(near, @"!QW\w*\.|QuietWondersFx\.(Show|ShowWith|Scatter|ScatterAny|Domain)\(")) continue;
                left.Add(Path.GetRelativePath(src, f).Replace('\\', '/') + ":" + (i + 1));
            }
        }
        C(left.Count == 0, "every one of the game's dust puffs, sparks, smoke, splashes and glows in the swept folders now tries Quiet Wonders' first, but the ones kept on purpose" +
                           (left.Count == 0 ? "" : " (left: " + string.Join(", ", left.Take(8)) + ")"));
        var marks = files.SelectMany(File.ReadAllLines).Where(l => l.Contains("ThrowMetaIcon")).ToList();
        C(marks.Count > 0 && marks.All(l => !l.Contains("QWSweep")), "the game's marks over someone's head (ThrowMetaIcon) are left as they are: they are the game's own language");

        // ---------------- Their own rules ----------------
        string sweep = Code("Integrations/QWSweep.cs"), creatures = Code("Integrations/QWSweepCreatures.cs"), math = Code("Integrations/QWSweepMath.cs");
        C(!sweep.Contains("\"QW_") && !creatures.Contains("\"QW_"), "every effect is named through QWSweepMath (or the land's and the camps' tables), so each is checked against the catalogue");
        C(!sweep.Contains("FleckMaker") && !creatures.Contains("FleckMaker") && !sweep.Contains("AnimalPowers.Glow") && !creatures.Contains("AnimalPowers.Glow"),
            "the game's own effect stays with each caller, so nothing changes without Quiet Wonders");
        C(!Regex.IsMatch(sweep + creatures + math, @"\.Translate\(|Speech\.|Tell\.|News\.|Letter"), "no words: effects only");
        C(!Regex.IsMatch(sweep + creatures + math, @"\bGods?\.|GodDef|Worship|QuietWondersFx\.Domain|QuietWondersFxMath\.Domain"), "nothing of the gods (the gods are unseen; none of their domains)");
        C(!Regex.IsMatch(sweep + creatures, @"Harm\.|TakeDamage|AddHediff"), "nobody hurt by an effect");
        foreach (var m in Regex.Matches(sweep + creatures, @"public static (void|bool|int) (\w+)\(").Cast<Match>())
        {
            string all = sweep + creatures;
            string body = all.Substring(m.Index, Math.Min(2400, all.Length - m.Index));
            int end = body.IndexOf("\n        }", StringComparison.Ordinal);
            if (end > 0) body = body.Substring(0, end);
            bool seen = Regex.IsMatch(body, @"InView\(|view\.Contains\(|=> InView|QWSweep\.(Sparks|Stone|Dust|Soil)\(|\b(Sparks|Stone|Dust|Soil)\(map");
            C(seen, m.Groups[2].Value + ": only where the camera looks, with Quiet Wonders on");
        }
        C(sweep.Contains("map != Find.CurrentMap") && sweep.Contains("CurrentViewRect") && sweep.Contains("QuietWondersFx.On") && sweep.Contains("WorldRendered"),
            "in view: the map being looked at, the camera's view, the setting on, the world not shown");
        C(creatures.Contains("pulses % 2 != 0") && creatures.Contains("made < QWSweepMath.MostHerdDust") && creatures.Contains("VisualTouches.Dusty(map, p.Position)") && creatures.Contains("VisualTouches.Wet(map)"),
            "the herds' dust: every other look, a few at most, only on dry ground and not in the rain");

        // ---------------- The notes ----------------
        string notesPath = Path.Combine(root, "docs", "quiet-wonders-sweep.md");
        C(File.Exists(notesPath), "the notes are written (docs/quiet-wonders-sweep.md)");
        if (File.Exists(notesPath))
        {
            string notes = File.ReadAllText(notesPath);
            foreach (var f in Places.Keys) C(notes.Contains(f), "the notes name " + f);
            C(notes.Contains("Not tried in the game"), "the notes say what wasn't tried in the game");
        }
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
