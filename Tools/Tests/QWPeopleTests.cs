using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Quiet Wonders' effects at people's moments, the camps and the visitors (Source/ColonyCouncil/Integrations/QWPMath.cs,
/// QWPeople.cs, QWPCamps.cs; the player, 29 November 2026): every effect and sound named is Quiet Wonders' own in the
/// player's catalogue, the few made otherwise are sane, the small rules, and each place keeps the game's own effect as the
/// fallback where it had one (or shows nothing new without Quiet Wonders where it had none).
/// </summary>
public static class QWPeopleTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders at people's moments and the camps: " + what);
        }
        // The player's catalogue: every def of their mods, by type, name, mod and whether it is active.
        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        var sounds = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "SoundDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in QWPMath.All) C(flecks.Contains(name), name + " is one of its effects, active in the player's mods");
        C(QWPMath.RockChips.All(QWPMath.All.Contains), "each rock chip is in the list checked");
        C(sounds.Contains(QWPMath.FishSound), QWPMath.FishSound + " is one of its sounds");
        // Its petal floats on water only (kind Float: on dry ground it is gone at once): the wedding's petals are its falling leaf.
        C(QWPMath.WeddingPetal != "QW_Petal" && QWPMath.WeddingPetal == "QW_Leaf", "the wedding's petals are its falling leaf, never its petal that only floats on water");

        // The few made otherwise than its table has them.
        foreach (var (name, p) in new[] { ("Petal", QWPMath.Petal), ("Chip", QWPMath.Chip), ("RoadDust", QWPMath.RoadDust), ("BedWisp", QWPMath.BedWisp) })
            C(p.h0 <= p.h1 && p.life0 <= p.life1 && p.life0 > 0f && p.s0 <= p.s1 && p.s0 > 0f && p.a > 0f && p.a <= 1f && p.up0 <= p.up1,
                name + ": its ranges run low to high, it lives and shows");
        C(QWPMath.Chip.orbit > 0f, "a rock chip hops up out of the hole (its mining's own way: the orbit is the throw)");
        C(QWPMath.Petal.h0 > QuietWondersFxMath.Presets["QW_Leaf"].h0 && QWPMath.Petal.s1 < QuietWondersFxMath.Presets["QW_Leaf"].s0,
            "a petal starts higher than a falling leaf and is smaller");
        C(QWPMath.BedWisp.life0 >= QuietWondersFxMath.Presets["QW_Wisp"].life1, "the wisp over a bed stays longer than one over the marsh");

        // The small rules.
        C(QWPMath.EmberChance(true) > QWPMath.EmberChance(false) && QWPMath.EmberChance(false) > 0f && QWPMath.EmberChance(true) <= 1f,
            "embers over a fire by day and more after dark");
        C(QWPMath.Caravan(true, 0, 1) && QWPMath.Caravan(false, 4, 1) && QWPMath.Caravan(false, 0, 3) && !QWPMath.Caravan(false, 0, 1) && !QWPMath.Caravan(false, 0, 2),
            "a visit is a caravan with a pack animal, a herd or three people or more; a rider alone or a couple are not");
        C(QWPMath.CourierCaravan(true, 0) && QWPMath.CourierCaravan(false, 1) && !QWPMath.CourierCaravan(false, 0), "couriers raise dust with a pack animal or on their beasts");
        var counts = new[] { QWPMath.InspiredSparkles, QWPMath.GrantedSparkles, QWPMath.InspiredGrantedSparkles, QWPMath.DreamWisps, QWPMath.PetalsEach, QWPMath.FarewellLights,
            QWPMath.PartingLights, QWPMath.LastSleepLights, QWPMath.HaulSplashes, QWPMath.WellSplashes, QWPMath.SnowFigurePuffs, QWPMath.StoneDust };
        C(counts.All(c => c >= 1 && c <= 10), "every moment shows a handful at most (" + string.Join(", ", counts) + ")");
        C(QWPMath.InspiredGrantedSparkles > QWPMath.GrantedSparkles && QWPMath.GrantedSparkles > QWPMath.InspiredSparkles, "more sparkles for a wish granted, more still when it inspired them");
        C(QWPMath.MostDust <= 4 && QWPMath.MostWork <= 4, "a few puffs a look for the caravans and for each camp's work");
        C(QWPMath.TorchGlowAlpha < QWPMath.CandleGlowAlpha && QWPMath.CandleGlowAlpha < 0.45f && QWPMath.TorchGlowAlpha > 0f,
            "its candle and torch glow fainter than the game's (0.45), as two or three of its longer glows overlap");

        // The seams: each place keeps the game's own effect as the fallback where it had one.
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string people = Code("Integrations/QWPeople.cs"), camps = Code("Integrations/QWPCamps.cs"), math = Code("Integrations/QWPMath.cs");
        string touches = Code("Touches/VisualTouches.cs"), events = Code("Immersion/EventTouches.cs"), glows = Code("Immersion/Glows.cs");
        bool Before(string text, string first, string then) => text.Contains(first) && text.Contains(then) && text.IndexOf(first, StringComparison.Ordinal) < text.IndexOf(then, text.IndexOf(first, StringComparison.Ordinal), StringComparison.Ordinal);
        C(Before(touches, "if (QWPCamps.FireSmoke(fire, map, top, dark)) return true;", "FleckMaker.ThrowSmoke(top, map, Rand.Range(0.45f, 0.7f));")
          && touches.Contains("if (dark && Rand.Chance(0.5f)) FleckMaker.ThrowMicroSparks(fire.DrawPos, map);"),
            "a camp's and a gathering's fire: Quiet Wonders' thread of smoke and embers, else the game's smoke and sparks");
        C(Regex.Matches(touches, Regex.Escape("if (!QWPCamps.Dust(map, p)) FleckMaker.ThrowDustPuffThick(")).Count == 2, "a warlord's band walking in: Quiet Wonders' dust, else the game's");
        C(events.Contains("if (!QWPCamps.Dust(map, p)) FleckMaker.ThrowDustPuffThick("), "a camp walking in: Quiet Wonders' dust, else the game's");
        C(Before(glows, "if (QWPeople.Candle(map, at, CandleColor)) return;", "FleckDefOf.FireGlow, Rand.Range(0.75f, 0.95f)"), "the candle at a grave: Quiet Wonders' glow, else the game's");
        C(glows.Contains("!QWPeople.Candle(map, at, CandleColor, true)") && glows.Contains("FleckDefOf.FireGlow, Rand.Range(1.1f, 1.35f)")
          && glows.Contains("if (!QuietWondersFx.Show(map, QWPMath.SmokeThread, smoke, null, Rand.Range(0.8f, 1f))) FleckMaker.ThrowSmoke(smoke"),
            "a torch: Quiet Wonders' glow and smoke, else the game's");
        C(Before(glows, "if (QWPeople.Cup(map, at, CupGlint)) continue;", "FleckDefOf.LightningGlow"), "the cups at a toast: Quiet Wonders' glint, else the game's");
        C(glows.Contains("if (dark) CandleAt(e.cell, map);") && !glows.Contains("QWPeople.Remembered(map, e.cell)") && people.Contains("GetFirstThing<Building_Grave>(map)"),
            "a memory light now and then over a grave someone remembers at, day or night, never at a sickbed; the candle still only after dark");
        string r8 = Code("Camps/CampRound8.cs"), r4 = Code("Camps/CampRound4.cs"), r2 = Code("Camps/CampRound2.cs");
        C(r8.Contains("if (QWPCamps.SplashBurst(map, at, haul) == 0) FleckMaker.WaterSplash(") && r8.Contains("R8CCamps.Splash(map, st.sea, true)") && r8.Contains("R8CCamps.Splash(map, st.site)")
          && !r8.Contains("GetNamedSilentFail(\"QW_Splash\")"),
            "the seiners' haul and the well's water: Quiet Wonders' splashes (the fish's sound at the haul), else the game's; never its splash with its setting off");
        C(r8.Contains("CampRound2.Work(DigJob, stand, new LocalTargetInfo(pit))"), "a trial pit is dug from beside it, so the spade's dirt shows at the pit, not at the fire");
        C(r4.Contains("if (QWPCamps.SnowBurst(map, at.ToVector3Shifted()) == 0) FleckMaker.ThrowDustPuffThick(at.ToVector3Shifted(), map, 1.6f, Color.white);"),
            "a snow figure: Quiet Wonders' snow puffs, else the game's white puff");
        C(r2.Contains("if (QWPCamps.StoneBurst(map, st.site) == 0) FleckMaker.ThrowDustPuff(st.site, map, 1.5f);"), "a carved stone set up: Quiet Wonders' dust and chips, else the game's puff");
        C(Regex.Matches(string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText)), Regex.Escape("QWPCamps.Pulse(")).Count == 1
          && touches.Contains("QWPCamps.Pulse(map, view, pulses);"),
            "the camps' work and the caravans' dust run on the touches' look alone (twice a second at most, in view), never each tick");
        C(camps.Contains("made >= QWPMath.MostWork") && camps.Contains("made < QWPMath.MostDust") && camps.Contains("CampWorker_R8CSnowCrew.Clear") && camps.Contains("\"Rimfolk_R8C_CampNet\"")
          && camps.Contains("CampWorker_R8CWellDiggers.DigJob"), "the snow crew's shovels, the seiners' net and the well-diggers' spades, a few a look");

        // Inspirations Rimfolk gives (not the gods': their part is the gods'): each start that took shows the sparkle.
        foreach (var f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(src, f).Replace('\\', '/');
            if (rel.StartsWith("Gods/", StringComparison.Ordinal)) continue;
            string text = File.ReadAllText(f);
            int starts = Regex.Matches(text, @"\.TryStartInspiration\(").Count;
            if (starts == 0) continue;
            if (rel == "CouncilDynamics.cs")
                C(text.Contains("QWPeople.Granted(who, inspired != null);"), "a wish granted: sparkles round them, more when it inspired them (" + rel + ")");
            else
                C(Regex.Matches(text, Regex.Escape("QWPeople.Inspired(")).Count >= starts, "every inspiration Rimfolk gives shows the sparkle (" + rel + ")");
        }
        C(Code("Dreams/Dreams.cs").Contains("QWPeople.DreamCameTrue(p, o.def.omen.good);") && people.Contains("p.ownership?.OwnedBed"), "a dream come true: a wisp over the dreamer's bed");
        string wedding = Code("Patches/Patch_WorldEvents.cs");
        C(Before(wedding, "VisualTouches.Wedding(firstPawn, secondPawn);", "QWPeople.Wedding(firstPawn, secondPawn);"), "a wedding: the hearts kept, and petals coming down over the couple");
        C(Before(Code("Happenings/HappeningEffects_Leave.cs"), "QWPeople.Farewell(p);", "PawnBanishUtility.Banish(p, false);"), "someone leaving for good: memory lights where they set off");
        C(Code("Colonies/HandOvers.cs").Contains("QWPeople.Parting(a, b);"), "a hand-over's farewells: memory lights between the two");
        C(Before(Code("Health/LastSeason.cs"), "QWPeople.LastSleep(p);", "p.Kill(null, h);"), "the end of a long life: memory lights over the bed as they die in their sleep");

        // Their own rules: names only through the pure part (checked above), the setting first, no text, no god, no fallback of their own.
        C(!people.Contains("\"QW_") && !camps.Contains("\"QW_"), "every effect is named through QWPMath, so each is checked against the catalogue");
        C(!people.Contains("FleckMaker") && !camps.Contains("FleckMaker"), "the game's own effect stays with each caller, so nothing changes without Quiet Wonders");
        C(!people.Contains(".Translate(") && !camps.Contains(".Translate(") && !people.Contains("Speech.") && !camps.Contains("Speech.") && !math.Contains(".Translate("),
            "no text: effects only");
        C(!Regex.IsMatch(people + camps + math, @"\bGods?\.|GodDef|Worship"), "nothing of the gods (the gods are unseen; their part is theirs)");
        foreach (var m in Regex.Matches(people + camps, @"public static (void|bool|int) (\w+)\(").Cast<Match>())
        {
            string name = m.Groups[2].Value;
            int at = m.Index;
            string body = (people + camps).Substring(at, Math.Min(600, (people + camps).Length - at));
            C(body.Contains("QuietWondersFx.On") || body.Contains("QuietWondersFx.Show(") || body.Contains("QuietWondersFx.ShowWith("),
                name + ": nothing without Quiet Wonders or with its setting off");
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
