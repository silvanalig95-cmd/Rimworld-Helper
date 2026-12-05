using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ColonyCouncil;

/// <summary>
/// The player's four PokéWorld picks (28 November 2026; Source/ColonyCouncil/Integrations/PokeWorldWildMath.cs,
/// PokeWorldWild.cs, PokeWorldTaming.cs, PokeWorldVisits.cs): later stages weighed up in the lands (PokéWorld's own numbers
/// for three lines of the boreal forest), taming by rarity, the quests' counts halved, the legendary visits' timing and
/// fit; and the seams (found by name and soft, the settings, the words, the scheduler).
/// </summary>
public static class PokeWorldPicksTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "PokéWorld's picks: " + what);
        }
        bool Near(float a, float b) => Math.Abs(a - b) < 1e-4f;

        // ================= More later stages =================

        var into = new Dictionary<string, List<string>>
        {
            ["Caterpie"] = new List<string> { "Metapod" }, ["Metapod"] = new List<string> { "Butterfree" }, ["Butterfree"] = new List<string>(),
            ["Pidgey"] = new List<string> { "Pidgeotto" }, ["Pidgeotto"] = new List<string> { "Pidgeot" }, ["Pidgeot"] = new List<string>(),
            ["Eevee"] = new List<string> { "Vaporeon", "Jolteon", "Flareon" }, ["Vaporeon"] = new List<string>(), ["Jolteon"] = new List<string>(), ["Flareon"] = new List<string>(),
            ["Loop"] = new List<string> { "Loop" }, ["A"] = new List<string> { "B" }, ["B"] = new List<string> { "A" }
        };
        var stages = PokeWorldWildMath.Stages(into);
        C(stages["Caterpie"] == 0 && stages["Metapod"] == 1 && stages["Butterfree"] == 2, "a line's stages: first 0, middle 1, final 2");
        C(stages["Eevee"] == 0 && stages["Vaporeon"] == 1 && stages["Flareon"] == 1, "a branching line: each branch a stage after its first");
        C(stages["Loop"] == 0 && stages.ContainsKey("A") && stages.ContainsKey("B"), "a species evolving into itself, or a loop, doesn't hang");

        // PokéWorld's own weights in the boreal forest (its Patch_BiomeWildAnimals.xml).
        PokeWorldWildMath.Listed L(string name, int line, float own) =>
            new PokeWorldWildMath.Listed { name = name, line = line, own = own, stage = stages[name], final = into[name].Count == 0 };
        var forest = PokeWorldWildMath.LandWeights(new[]
        {
            L("Caterpie", 4, 0.25f), L("Metapod", 4, 0.0625f), L("Butterfree", 4, 0.0156f),
            L("Pidgey", 6, 0.25f), L("Pidgeotto", 6, 0.0312f), L("Pidgeot", 6, 0.0078f),
            L("Eevee", 51, 0.1f), L("Vaporeon", 51, 0.002f), L("Jolteon", 51, 0.002f), L("Flareon", 51, 0.05f)
        });
        C(Near(forest["Caterpie"], 0.25f) && Near(forest["Pidgey"], 0.25f), "the first stages as PokéWorld has them");
        // The player, 5 December 2026: five first stages to three second to one third.
        C(Near(forest["Metapod"], 0.15f) && Near(forest["Pidgeotto"], 0.15f), "a second stage three fifths of its first (Metapod 1 in 4 before, Pidgeotto 1 in 8)");
        C(Near(forest["Butterfree"], 0.05f) && Near(forest["Pidgeot"], 0.05f), "a third stage a fifth of its first (Butterfree 1 in 16 before, Pidgeot 1 in 32)");
        C(Near(forest["Caterpie"] / forest["Butterfree"], 5f) && Near(forest["Metapod"] / forest["Butterfree"], 3f), "a three-stage line comes five to three to one");
        C(Near(forest["Vaporeon"], 0.1f * 0.6f / 3f) && Near(forest["Flareon"], 0.05f), "the branches share the second stage's three fifths; one weighed higher by PokéWorld keeps its own");
        float before = 0.0156f + 0.0078f, after = forest["Butterfree"] + forest["Pidgeot"];
        C(after / before > 4f, $"these two lines' final forms come about {after / before:0} times as often as PokéWorld has them");
        var pair = PokeWorldWildMath.LandWeights(new[] { new PokeWorldWildMath.Listed { name = "Blitzle", line = 239, own = 0.25f, stage = 0, final = false },
            new PokeWorldWildMath.Listed { name = "Zebstrika", line = 239, own = 0.0156f, stage = 1, final = true } });
        C(Near(pair["Zebstrika"], 0.15f), "a two-stage line's final form is its second stage: three fifths of its first");
        var solo = PokeWorldWildMath.LandWeights(new[] { new PokeWorldWildMath.Listed { name = "Tauros", line = 0, own = 0.3f, stage = 0, final = true },
            new PokeWorldWildMath.Listed { name = "Raticate", line = 9, own = 0.03f, stage = 1, final = true } });
        C(Near(solo["Tauros"], 0.3f) && Near(solo["Raticate"], 0.03f), "a species alone, or a later stage without its first in the land, stays as it is");
        C(PokeWorldWildMath.StageWeight(0.5f, 0.25f, 2, 1) == 0.5f && PokeWorldWildMath.StageWeight(0.01f, 0f, 2, 1) == 0.01f
          && PokeWorldWildMath.StageWeight(0.01f, float.NaN, 1, 1) == 0.01f, "never lowered; nothing raised against a first of no weight");

        // ================= Taming, hard by rarity =================

        C(PokeWorldWildMath.TamingWildness(3, false, 0.3f) == 0.3f && PokeWorldWildMath.TamingWildness(1, false, 0.1f) == 0.1f,
            "a common one (rarity up to 3, first stages) tames as its own wildness, like an ordinary animal");
        C(PokeWorldWildMath.TamingWildness(5, false, 0.5f) == PokeWorldWildMath.RareWildness && PokeWorldWildMath.TamingWildness(7, false, 0.7f) == PokeWorldWildMath.VeryRareWildness,
            "rarity 4 to 6 at least 0.75, 7 to 9 at least 0.9 (Charizard, rarity 7, as wild as 0.9)");
        C(PokeWorldWildMath.TamingWildness(9, false, 0.95f) == 0.95f, "a wilder one keeps its own");
        C(PokeWorldWildMath.TamingWildness(10, true, 1f) == PokeWorldWildMath.LegendWildness && PokeWorldWildMath.LegendWildness < 1f && PokeWorldWildMath.LegendWildness >= 0.98f,
            "a legendary at the thrumbo's wildness: barely, never not at all");
        C(PokeWorldWildMath.LegendDefWildness(1f) == PokeWorldWildMath.LegendWildness && PokeWorldWildMath.LegendDefWildness(0.9f) == 0.9f, "a legendary's own wildness lowered just under 1, never raised");
        // The game's curve of the tame chance (wildness 1: none, 0.5: full, 0: twice), for how much harder.
        float Chance(float w) => w >= 1f ? 0f : w >= 0.5f ? (1f - w) / 0.5f : 1f + (0.5f - w) / 0.5f;
        C(Chance(PokeWorldWildMath.TamingWildness(3, false, 0.3f)) / Chance(PokeWorldWildMath.TamingWildness(7, false, 0.7f)) >= 6f,
            "Charmander tames about seven times as readily as Charizard");
        C(Chance(PokeWorldWildMath.TamingWildness(10, true, 1f)) > 0f && Chance(PokeWorldWildMath.TamingWildness(10, true, 1f)) < 0.05f, "a legendary's factor is a few hundredths");

        // ================= Easier legendary quests =================

        C(PokeWorldWildMath.Half(73) == 37 && PokeWorldWildMath.Half(50) == 25 && PokeWorldWildMath.Half(3) == 2 && PokeWorldWildMath.Half(1) == 1, "half the counts, rounded up");
        C(PokeWorldWildMath.Half(0) == 0 && PokeWorldWildMath.Half(-1) == -1, "nothing asked and \"not asked\" stay");
        C(PokeWorldWildMath.HalfOfList(-1, 6) == 3 && PokeWorldWildMath.HalfOfList(3, 6) == 2 && PokeWorldWildMath.HalfOfList(-1, 0) == -1, "\"all of the list\" becomes half the list");

        // ================= Rare legendary visits =================

        int Y = PokeWorldWildMath.YearTicks;
        C(!PokeWorldWildMath.VisitDue(Y - 1, -1) && PokeWorldWildMath.VisitDue(Y, -1), "the first not before a year of the game");
        C(!PokeWorldWildMath.VisitDue(Y + 1000, 1000 + 1) && PokeWorldWildMath.VisitDue(2 * Y + 1000, Y + 1000), "a year at least between two");
        double meanDays = 60 + 1 / PokeWorldWildMath.DailyChance;
        C(meanDays >= 120 && meanDays <= 240, $"about every {meanDays / 60:0.0} years on average (a year, then one in 120 a day)");
        C(PokeWorldWildMath.StayMinTicks == 2 * PokeWorldWildMath.DayTicks && PokeWorldWildMath.StayMaxTicks == 4 * PokeWorldWildMath.DayTicks, "two to four days on the land");
        var cold = new PokeWorldWildMath.Land { cold = true, hills = true };
        var desert = new PokeWorldWildMath.Land { hot = true, dry = true };
        C(PokeWorldWildMath.VisitWeight(new[] { "Ice", "Flying" }, cold) == 7f && PokeWorldWildMath.VisitWeight(new[] { "Ice", "Flying" }, desert) == 1f,
            "Articuno fits cold hills (7), not the desert (1)");
        C(PokeWorldWildMath.VisitWeight(new[] { "PW_Fire", "Flying" }, desert) == 4f && PokeWorldWildMath.VisitWeight(new[] { "Psychic" }, cold) == 1f,
            "Moltres fits the desert; a psychic one fits anywhere alike");
        C(PokeWorldWildMath.VisitWeight(null, cold) == 1f && PokeWorldWildMath.VisitWeight(new[] { "Ice", "Ice" }, cold) == 4f, "unread or repeated types counted once");

        // ================= The seams =================

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { src }.Concat(parts).ToArray()));
        string wild = Read("Integrations", "PokeWorldWild.cs"), tame = Read("Integrations", "PokeWorldTaming.cs"), visits = Read("Integrations", "PokeWorldVisits.cs");
        C(wild.Contains("\"PokeWorld.QuestConditionDef\"") && wild.Contains("\"generationsRequirements\"") && wild.Contains("\"requiredCaughtMinCount\""),
            "the quests' conditions read by name");
        C(wild.Contains("BiomeAnimalsMend.ClearCaches(land)") && wild.Contains("BiomeAnimals.Forget(land)"), "a land's cached animals built again after its weights change");
        C(wild.Contains("LaterStages ? kv.Value.raised : kv.Value.own") && wild.Contains("EasierQuests ? c.half : c.own") && wild.Contains("Taming ? PokeWorldWildMath.LegendDefWildness(w.own) : w.own"),
            "each change undone with its setting");
        C(Read("ColonyCouncilMod.cs").Contains("PokeWorldWild.Apply();") && wild.Contains("LongEventHandler.ExecuteWhenFinished(Apply)"), "applied at startup and from the settings window");
        C(tame.Contains("[HarmonyPriority(Priority.First)]") && tame.Contains("[HarmonyPriority(Priority.Last)]") && tame.Contains("PokeWorldTaming.canTameBefore && PokeWorldTaming.On"),
            "the game's own answer read before PokéWorld's no, and given back after, only for Pokémon");
        C(tame.Contains("\"TameChanceFactorCurve_Wildness\"") && tame.Contains("public static Exception Finalizer(") && tame.Contains("PokeWorldTaming.Release();"),
            "the game's tame curve held for the one attempt and always put back");
        C(tame.Contains("TrainableDefOf.Obedience") && tame.Contains("CanAssignToTrain(obedience).Accepted"), "a tamed one learns obedience, as a caught one");
        C(tame.Contains("public static bool Prepare() => PokeWorldLink.Active") && tame.Contains("RimfolkPatches.On &&"), "no patch without PokéWorld; off with the deeper hooks");
        C(visits.Contains("PokeWorldLink.PokemonShare() != 0f") && visits.Contains("SeasonAndOutdoorTemperatureAcceptableFor(race)") && visits.Contains("exitMapAfterTick"),
            "visits only while PokéWorld lets wild Pokémon in, of a legendary that can stand the land now, and it leaves");
        C(visits.Contains("Scribe_References.Look(ref visitor, \"visitor\")") && visits.Contains("Scribe_Values.Look(ref lastVisit, \"lastVisit\", -1)"), "the last visit and the visitor kept in the save");
        C(Sched.RareOffsets.Contains(Sched.RarePokeVisits) && visits.Contains("Sched.RarePokeVisits"), "a tick of its own in the scheduler");
        C(!visits.Contains("god") && !visits.Contains("God"), "the visit names no god (the colony's own readings do that, unseen)");
        string settings = Read("CouncilSettings.cs"), catalog = Read("UI", "SettingsCatalog.cs");
        string keyed = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        foreach (var (field, key) in new[] { ("pokemonLaterStages", "PokemonLaterStages"), ("pokemonLegendVisits", "PokemonLegendVisits"), ("pokemonEasierQuests", "PokemonEasierQuests"), ("pokemonTaming", "PokemonTaming") })
        {
            C(settings.Contains("public bool " + field + " = true;") && settings.Contains("Scribe_Values.Look(ref " + field + ", \"" + field + "\", true);")
              && catalog.Contains("Toggle(\"" + field + "\", \"CC_Settings_" + key + "\", \"CC_SetNote_" + key + "\""), field + ": a setting, on, saved, under PokéWorld");
            C(new[] { "CC_Settings_" + key, "CC_Settings_" + key + "_Tip", "CC_SetNote_" + key }.All(k => keyed.Contains("<" + k + ">")), field + ": its words");
        }
        C(new[] { "CC_PW_Visit_Label", "CC_PW_Visit_Text", "CC_PW_Visit_Left" }.All(k => keyed.Contains("<" + k + ">")), "the visit's letter and message");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
