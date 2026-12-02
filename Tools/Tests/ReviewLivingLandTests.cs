using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the living land (docs/review-living-land.md; 2 December 2026): the faults found in the ground, the climate,
/// the land, the wild, the newcomers and the ties, each kept fixed, and Quiet Wonders' effects added where the land showed
/// something without them. The wild follows what the land's spawner really brings (PokéWorld's slider first, as its spawner
/// picks), and lets go of the kinds it followed only for being common; a beast new to the land is new to all of the map's
/// lands; a world event set at one home is that home's; the water's remembered bodies are let go; a hungry hunter come in from
/// beyond the land leaves again after a load; a winter rite's answer can ease the land's own hard cold; the wild running, the
/// plants sickening and withering, the torch, the tending and the sowing show with Quiet Wonders. The player's own save is the
/// data where it helps: the wild's book it holds, its season, its land's three biomes.
/// </summary>
public static class ReviewLivingLandTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the living land: " + what);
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
        bool Near(float a, float b, float eps = 1e-4f) => Math.Abs(a - b) < eps;

        // ================= The wild follows what the land's spawner brings =================

        // The player's save (29 November 2026): the wild's book of their rainforest followed fourteen kinds, ten of them
        // Pokémon never seen on the land (the first ten by name of PokéWorld's hundreds, all at one weight), and only four of the
        // land's own animals.
        string[] saved =
        {
            "PW_Bellsprout|0|1|1|0|0|0|0|0", "PW_Blipbug|0|1|1|0|0|0|0|0", "PW_Bounsweet|0|1|1|0|0|0|0|0", "PW_Burmy|0|1|1|0|0|0|0|0", "PW_Caterpie|0|1|1|0|0|0|0|0",
            "PW_Cherubi|0|1|1|0|0|0|0|0", "PW_Cutiefly|0|1|1|0|0|0|0|0", "PW_Dewpider|0|1|1|0|0|0|0|0", "PW_Ekans|2|1|1|0|0|0|0|0", "PW_Foongus|0|1|1|0|0|0|0|0",
            "AEXP_Lemur|0|1|1|0|0|0|1|0", "RG_TerrorBird|4|1|1|1|0|0|1|0", "Elephant|1|1|1|0|0|0|1|0", "Minmi|1|1|1|0|0|0|1|0"
        };
        var kinds = saved.Select(WildMath.Unpack).ToList();
        C(kinds.All(k => k != null) && kinds.Count(k => k.def.StartsWith("PW_")) == 10 && kinds.Count(k => k.seen) == 4, "the save's wild book read back: ten Pokémon never seen, four kinds of the land seen");

        // The shares: 300 Pokémon at weight 1 each against ten of the land's own at 0.3, PokéWorld's slider at one in eight.
        float pokemonSum = 300f, otherSum = 3f;
        float aPokemon = WildMath.SpawnShare(1f, true, 0.125f, pokemonSum, otherSum), aLemur = WildMath.SpawnShare(0.3f, false, 0.125f, pokemonSum, otherSum);
        C(Near(aPokemon, 0.125f / 300f) && Near(aLemur, 0.3f / 3f * 0.875f) && aLemur > aPokemon * 100f,
            "with the slider at one in eight, one Pokémon of three hundred comes far more seldom than one of the land's own (its side's share over its side's whole)");
        C(WildMath.SpawnShare(1f, true, 0f, pokemonSum, otherSum) == 0f && Near(WildMath.SpawnShare(0.3f, false, 0f, pokemonSum, otherSum), 0.1f),
            "with the slider at none, no Pokémon at all");
        C(Near(WildMath.SpawnShare(1f, true, -1f, pokemonSum, otherSum), WildMath.UnreadShare / 300f) && WildMath.UnreadShare == 0.5f,
            "a slider that can't be read counts as half, favouring neither");
        C(Near(WildMath.SpawnShare(2f, false, -1f, 0f, 10f), 0.2f) && Near(WildMath.SpawnShare(2f, false, 0.7f, 0f, 10f), 0.2f),
            "without PokéWorld (or no Pokémon in the land) the shares are the land's weights over their whole, whatever the slider");
        C(Near(WildMath.SpawnShare(2f, true, 0.1f, 10f, 0f), 0.2f), "a land of nothing but Pokémon gives them all of it, as its spawner falls back");
        C(WildMath.SpawnShare(0f, false, 0.5f, 1f, 1f) == 0f && WildMath.SpawnShare(float.NaN, false, 0.5f, 1f, 1f) == 0f && WildMath.SpawnShare(1f, false, float.NaN, 1f, 1f) > 0f,
            "nothing for no weight, and a broken number read safely");
        float total = 0f;
        for (int i = 0; i < 300; i++) total += WildMath.SpawnShare(1f, true, 0.4f, pokemonSum, otherSum);
        for (int i = 0; i < 10; i++) total += WildMath.SpawnShare(0.3f, false, 0.4f, pokemonSum, otherSum);
        C(Near(total, 1f, 1e-3f), "the shares of a land add up to the whole spawner");

        // Let go: the save's ten Pokémon, never seen and none taken, aren't among the land's commonest now; the four seen stay.
        var common = new HashSet<string> { "AEXP_Lemur", "Elephant", "AEXP_Jaguar", "Gorilla" };
        var kept = kinds.Where(k => !WildMath.LetGo(k, common.Contains(k.def))).Select(k => k.def).ToList();
        C(kept.Count == 4 && kept.All(d => !d.StartsWith("PW_")), "the save's book let go of the ten Pokémon and kept the four kinds seen on the land");
        C(!WildMath.LetGo(new WildKind { def = "Deer", seen = false }, true) && !WildMath.LetGo(new WildKind { def = "Deer", taken = 1 }, false)
          && !WildMath.LetGo(new WildKind { def = "Deer", takenBefore = 2 }, false) && !WildMath.LetGo(new WildKind { def = "Deer", seen = true }, false) && !WildMath.LetGo(null, false),
            "a kind still common, taken lately or seen is never let go");
        C(WildMath.CommonKinds == 10 && WildMath.CommonKinds + 4 <= WildMath.MaxKinds, "the ten commonest and the four most seen still fit the book");

        var numbers = Code("Nature/WildNumbers.cs");
        var track = Between(numbers, "private static void Track(", "private static bool OnMap(");
        C(track.Contains("WildLife.Shares(weights)") && track.Contains("Take(WildMath.CommonKinds)") && track.Contains("WildMath.LetGo(k, names.Contains(k.def)) && !OnMap(k, counts)")
          && track.IndexOf("RemoveAll", StringComparison.Ordinal) < track.IndexOf("b.Follow(k)", StringComparison.Ordinal),
            "the wild's day follows the land's commonest by the spawner's shares, letting go first of those followed only for being common");
        var life = Code("Nature/WildBook.cs");
        var landKinds = Between(life, "public static List<(PawnKindDef kind, float weight)> LandKinds(", "public static Dictionary<PawnKindDef, float> Shares(");
        C(landKinds.Contains("foreach (var kv in Shares(raw))") && landKinds.Contains("w *= wk.number"),
            "every arrival of the wild (spring's small game, the grazers in deep snow, hunters on a trail, scavengers, the hungry hunter, the birds back) is picked by the same shares");
        var shares = Between(life, "public static Dictionary<PawnKindDef, float> Shares(", "/// <summary>The middle of the colony");
        C(shares.Contains("PokeWorldLink.IsPokemon(k)") && shares.Contains("PokeWorldLink.PokemonShare()") && shares.Contains("WildMath.SpawnShare(w, p, share, pokemonSum, otherSum)"),
            "the shares read PokéWorld's slider live, softly, through the one link Rimfolk has to it");
        C(Between(Code("Nature/NewcomerLands.cs"), "public static PawnKindDef PickAnimal(", "public static (ThingDef tree, BiomeDef from) PickTree(").Contains("WildLife.Shares("),
            "a newcomer animal from other lands is picked by the same shares");

        // ================= A beast new to the land is new to every one of the map's lands =================

        var newBeast = Between(Code("Nature/TiesLand.cs"), "public static Pawn NewBeast(Map map)", "public static string CantTame(");
        C(newBeast.Contains("GreatHerds.LandAnimals(map)") && newBeast.Contains("own.Contains(a.def)") && !newBeast.Contains("map.Biome)"),
            "a beast is new only if none of the map's lands has its kind (biome transitions: the swamp's and the grassland's animals are the land's own too)");
        var herdsLand = Between(Code("Beasts/GreatHerds.cs"), "public static HashSet<PawnKindDef> LandAnimals(Map map)", "public static bool HerdKind(");
        C(herdsLand.Contains("foreach (var b in map.Biomes)") && herdsLand.Contains("BiomeAnimals.LivesIn(b, k)"), "the map's lands are all of its biomes, each read without throwing");

        // ================= A world event at one home is that home's =================

        var wet = Code("Nature/LandWet.cs");
        C(wet.Contains("public static bool Running(string defName, Map map = null)") && wet.Contains("(map == null || s.ctx?.map == null || s.ctx.map == map)")
          && wet.Contains("Running(\"Council_WS_Drought\", map)") && wet.Contains("Running(\"Council_WS_Flood\", map)"),
            "a drought or floods set at another home don't dry or flood this one's water (as the climate's own reading of them)");
        C(Code("Nature/WildHunt.cs").Contains("LandWet.Running(\"Council_WS_HardWinter\", map)") && Code("Nature/LandSickness.cs").Contains("LandWet.Running(\"Rimfolk_WS_Blight\", map)"),
            "the hard winter's hungry hunters and the blight's sicknesses are the home's own too");
        C(Between(Code("Weather/LandClimate.cs"), "private static float WorldTemp(", "// ---------------- Once an hour").Contains("s.ctx?.map != null && s.ctx.map != map"),
            "the same rule the climate already kept");

        // ================= The water's remembered bodies are let go =================

        C(LandMath.TooManyBodies(30, 10) && !LandMath.TooManyBodies(28, 10) && !LandMath.TooManyBodies(8, 0) && LandMath.TooManyBodies(9, 0),
            "the water's bodies are pruned once it remembers more than twice the map's own and a few");
        var water = Code("Nature/LandWater.cs");
        C(water.Contains("if (LandMath.TooManyBodies(bodyCells.Count + bodyOff.Count, bodies.Count)) Prune(bodies);")
          && Between(water, "private static void Prune(", "private static IntVec3[] CellsOf(").Contains("bodyCells.Remove(x)"),
            "those no map has any more are forgotten, with their cells (Odyssey makes its bodies anew as the edge moves)");

        // ================= The hungry hunter from beyond the land leaves =================

        var dusk = Between(Code("Nature/WildHunt.cs"), "internal static string Dusk(", "internal static string BoldHour(");
        C(dusk.Contains("wolf.mindState.exitMapAfterTick = now + WildMath.BoldStayHours * WildMath.HourTicks;") && WildMath.BoldStayHours >= 12 && WildMath.BoldStayHours <= 24,
            "one come in from beyond the land leaves after its night even if the game was saved and loaded between (its watch isn't saved), never left by the colony outside the harm budget");

        // ================= A winter rite's answer can ease the land's own cold =================

        C(Near(TiesMath.EasedCold(-6f), -3f) && Near(TiesMath.EasedCold(-1f), -0.5f) && TiesMath.EasedCold(-0.5f) == -0.5f && TiesMath.EasedCold(2f) == 2f,
            "half the climate's cold push eased at first light; nothing to ease in a mild or warm push");
        var answer = Between(Code("Nature/TiesSeasons.cs"), "private static void Answer(", "private static bool Rain(");
        C(answer.Contains("else if (ColdBroken(map)) came = true;") && answer.Contains("came = LandClimate.EaseCold(map);") && answer.Contains("told = \"coldeased\";"),
            "a cold snap of the game's is broken where one is on, else the land's own hard cold is eased");
        var ease = Between(Code("Weather/LandClimate.cs"), "public static bool EaseCold(Map map)", "/// <summary>The season's lean on the weather now");
        C(ease.Contains("TiesMath.EasedCold(st.climate)") && ease.Contains("st.climate = eased;") && ease.Contains("!Works(map)"),
            "the climate's push itself is eased, and the season's cold comes back in over the day as it always eases");
        var ties = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Ties.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        C(ties.TryGetValue("CC_Ties_Dawn_coldeased", out var eased) && !eased.Contains("{GOD") && !eased.Contains("—") && !eased.Contains("!") && eased.Contains("first light"),
            "the message says the cold eased at first light, names no god and says no why");

        // ================= Quiet Wonders where the land shows something =================

        foreach (var name in new[] { QWLandMath.RunDust, QWLandMath.SnowPuff, QWLandMath.Leaf, QWLandMath.Dust, QWLandMath.SmokeThread, QWLandMath.Ember, QWLandMath.Drip, QWLandMath.Seed })
            C(QWLandMath.Effects.Contains(name) && QuietWondersFxMath.Presets.ContainsKey(name), name + " is one of the land's effects, made as the shared table makes it");
        QWLandMath.WitherTone(QWLandMath.WitherRust, out float rr, out float rg, out _);
        QWLandMath.WitherTone(QWLandMath.WitherRot, out float gr, out float gg, out _);
        QWLandMath.WitherTone(99, out float dr, out _, out _);
        QWLandMath.WitherTone(QWLandMath.WitherDry, out float sr, out _, out _);
        C(rr > rg + 0.3f && Math.Abs(gr - gg) < 0.1f && dr == sr, "a rust's spores orange, a rot's mould grey, anything else the straw of a dry land");
        C(QWLandMath.WitherOfSickness(0) == QWLandMath.WitherWilt && QWLandMath.WitherOfSickness(1) == QWLandMath.WitherRust && QWLandMath.WitherOfSickness(2) == QWLandMath.WitherRot,
            "the wilt, the rust and the rot each in their own colour (LandSickKind's order)");
        C(QWLandMath.LeavesFalling <= 4 && QWLandMath.SporeMotes <= 5 && QWLandMath.SeedsWhereNew <= 6 && QWLandMath.SnowPuffFrom > 0f, "small numbers each time");

        var land = Code("Nature/QWLand.cs");
        foreach (var h in new[] { "Running", "Withering", "Torch", "Watering" })
            C(Regex.IsMatch(land, @"internal static (bool|int|void) " + h + @"\(Map map[^\n]*\n\s*\{\s*\n\s*if \(!On"), h + " does nothing without Quiet Wonders");
        C(!Regex.IsMatch(land, @"FleckMaker\.|MoteMaker\."), "the land's helpers never show the game's own effects themselves");
        var places = new (string file, string pattern, string what)[]
        {
            ("Nature/WildMigrations.cs", @"p\.jobs\.StartJob\(job, JobCondition\.InterruptForced, null, false, true\);\s*//[^\n]*\n\s*QWLand\.Running\(map, p\);", "animals running from a fire kick up dust"),
            ("Nature/WildWeather.cs", @"JobDefOf\.Goto, cell\), JobCondition\.InterruptForced, null, false, true\);\s*//[^\n]*\n\s*QWLand\.Running\(map, p\);", "grazers setting off through deep snow kick it up"),
            ("Nature/WildWeather.cs", @"foreach \(var p in came\)\s*QWLand\.Running\(map, p\);", "the small game of a mild winter's spring coming onto the land"),
            ("Nature/WildWeather.cs", @"QWLand\.Withering\(map, p, QWLandMath\.WitherDry\);\s*p\.MakeLeafless\(", "a brown land's plants withering, shown before a grass made bare is gone"),
            ("Nature/WildHunt.cs", @"QWLand\.Running\(map, h\);", "hunters coming in on a herd's trail"),
            ("Nature/NewcomerArrivals.cs", @"list\.Add\(p\);\s*//[^\n]*\n\s*QWLand\.Running\(map, p\);", "newcomer animals coming onto the land"),
            ("Nature/NewcomerArrivals.cs", @"QWLand\.Seeds\(map, set\[0\]\.Position, QWLandMath\.SeedsWhereNew, 2f\);", "seeds over a plant newcomer's first patch"),
            ("Nature/LandSickness.cs", @"QWLand\.Withering\(map, p, QWLandMath\.WitherOfSickness\(\(int\)o\.kind\)\);\s*if \(!p\.Blighted\) p\.CropBlighted\(\);", "a plant falling sick, in its sickness's colour"),
            ("Nature/LandSickness.cs", @"if \(QWLand\.Torch\(pawn\.Map, at\)\) return;\s*FleckMaker\.ThrowFireGlow\(at\.ToVector3Shifted\(\), pawn\.Map, 0\.6f\);\s*FleckMaker\.ThrowSmoke\(", "the torch at the sick plants: embers and smoke, else the game's glow and smoke as before"),
            ("Nature/StrangeTreeCouncil.cs", @"!QWLand\.Watering\(pawn\.Map, at\)\) FleckMaker\.ThrowDustPuff\(at\.ToVector3Shifted\(\), pawn\.Map, 0\.6f\);", "the tree from far away watered as it is tended, else the game's dust as before"),
            ("Nature/StrangeTree.cs", @"if \(young != null\) QWLand\.Seeds\(map, c, QWLandMath\.SeedsWhereNew / 2, 0\.8f\);", "seed scattered round each of its young"),
            ("Nature/TiesCouncil.cs", @"if \(n > 0 && c\.spot\.IsValid\) QWLand\.Seeds\(c\.map, c\.spot, QWLandMath\.SeedsWhereNew, LandMath\.Block / 3f\);", "seed blowing over the worn pasture sown again")
        };
        foreach (var p in places) C(Regex.IsMatch(Code(p.file), p.pattern), p.what + " (" + p.file + ")");
        C(Code("Nature/GroundWaking.cs").Contains("FleckMaker.ThrowSmoke(g.wakeFrom.ToVector3Shifted()"), "the smoke over a waking mountain stays the game's, as the land's effects keep it");

        // ================= The save's other books, read as the code reads them =================

        C(TiesMath.SeasonKey(5500, 1) == 22001 && GroundMath.SeasonKey(5500, 0) == 22000, "the save's seasons (the climate's and the wild's 22001, the ground's last seen 22000) are year × 4 + quadrum");
        var patch = LandMath.UnpackPatch("1,137,103,155,114,30,30,330010,330024,0,0,Plant_TreeCecropia,0");
        C(patch != null && patch.cause == LandCause.Felled && patch.Counts && patch.Wood && patch.growDays == 0 && patch.Width == 19,
            "the save's felled wood counts, and starts over while the colony still fells in it (thirty cecropias over two weeks)");
        C(Code("Nature/LandBook.cs").Contains("if (p.Counts) LandMath.StartOver(p);"), "felled again while coming back, a wood starts over: the save's patch at no growing days is that, not a fault");

        // ================= The notes =================

        string doc = Path.Combine(root, "docs", "review-living-land.md");
        string text = File.Exists(doc) ? File.ReadAllText(doc) : "";
        C(text.Contains("## What was checked") && text.Contains("## What was found and changed") && text.Contains("## What was left") && text.Contains("ReviewLivingLandTests"),
            "docs/review-living-land.md says what was checked, found, changed and left");
        string qw = File.ReadAllText(Path.Combine(root, "docs", "quiet-wonders-land.md"));
        C(new[] { "WildWeather.cs", "WildHunt.cs", "NewcomerArrivals.cs", "LandSickness.cs", "StrangeTreeCouncil.cs", "StrangeTree.cs", "TiesCouncil.cs" }.All(qw.Contains),
            "docs/quiet-wonders-land.md names every place added");
        return n;
    }
}
