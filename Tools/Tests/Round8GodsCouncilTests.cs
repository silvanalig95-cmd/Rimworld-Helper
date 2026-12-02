using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The content round 8's gods and council (docs/content-round-8-gods-council.md): eight happenings of the gods, five on the land
/// and three between two of the colony's people, and ten council questions. The rules without game types
/// (Gods/OnMap/Round8GodsCouncilMath.cs); the eight after every older happening, each its own god's, on the gods' pace, in the
/// frame's hour and steps, its card named only where the colony is sure, its words unnamed and its book line, a dev action
/// each, saved small, nobody hurt; the ten questions with their workers, answers that play out on the map, their age and
/// land forms, no countdown, no god named, no saved collection; the mods' defs by name from the player's active mods.
/// </summary>
public static class Round8GodsCouncilTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 8, gods and council: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        string Tags(string l) => Regex.Match(l, @"^\[([^\]]*)\]").Groups[1].Value;
        string Bare(string l) => Regex.Replace(l, @"^\[[^\]]*\]\s*", "");
        HashSet<string> Ph(string s) => new HashSet<string>(Regex.Matches(s ?? "", @"\{([A-Z_a-z0-9]+)\}").Cast<Match>().Select(m => m.Groups[1].Value));
        var T = GodPaceMath.Trigger.None;
        var O = GodPaceMath.Trigger.Ordinary;
        var S = GodPaceMath.Trigger.Strong;
        var godNames = new[] { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Tamiu", "Mog", "Helios", "Selene", "Murmur", "Revel", "Hush", "Ducat", "Undertow" };
        string keyedAll = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        var keyed = Regex.Matches(keyedAll, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>()
            .GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.First().Groups[2].Value);
        string mine = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round8_GodsCouncil.xml"));
        var mineKeys = Regex.Matches(mine, @"^\s*<([A-Za-z0-9_]+)>(.*?)</\1>\s*$", RegexOptions.Multiline).Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

        // ================= The eight, in the shared list =================

        var all = OwnHappeningsMath.All;
        var land = OwnHappeningsMath.Round8Land;
        var between = OwnHappeningsMath.Round8Between;
        var eight = land.Concat(between).ToList();
        C(eight.Count == 8 && eight.Distinct().Count() == 8 && eight.Select(h => (int)h).OrderBy(i => i).SequenceEqual(Enumerable.Range((int)OwnHappeningsMath.FirstRound8, 8))
          && (int)OwnHappeningsMath.FirstRound9 == (int)OwnHappeningsMath.FirstRound8 + 8,
            "eight, added after every older one and before the content round 9's, so a save's list of when each last came keeps its order");
        C(OwnHappeningsMath.FirstRound8 == OwnHappening.MurmurFishRain && (int)OwnHappening.MurmurFishRain == (int)OwnHappening.CirrusGlory + 1,
            "added straight after the content round 3's six");
        C(eight.All(OwnHappeningsMath.IsRound8) && !OwnHappeningsMath.IsRound8(OwnHappening.CirrusGlory) && !eight.Any(OwnHappeningsMath.IsLand3) && OwnHappeningsMath.IsLand3(OwnHappening.CirrusGlory),
            "none of them taken for the content round 3's");
        C(land.All(OwnHappeningsMath.IsRound8Land) && !land.Any(OwnHappeningsMath.IsBetween) && between.All(OwnHappeningsMath.IsBetween) && !between.Any(OwnHappeningsMath.IsRound8Land),
            "five on the land, three between two of the colony's people (the frame's pace, cards, book and outcomes)");
        C(eight.Select(OwnHappeningsMath.GodOf).SequenceEqual(new[] { "Murmur", "Mog", "Hush", "Hollin", "Ducat", "Ducat", "Undertow", "Mog" }) && !eight.Any(OwnHappeningsMath.OfAnyGod),
            "each its own god's: the rain toad, the great cat, the Long White, the Rootmother, the Restless Gold, the Hunger");
        C(all.Select(OwnHappeningsMath.Name).Distinct().Count() == all.Length, "each its own name among all the gods' happenings");
        foreach (var g in new[] { "Murmur", "Mog", "Hush", "Hollin", "Ducat", "Undertow" })
            C(OwnHappeningsMath.Of(g).Count(h => !OwnHappeningsMath.IsBetween(h)) <= 5, g + ": five on the land at most");

        // ================= The pace =================

        foreach (var h in eight)
        {
            var p = OwnHappeningsMath.PaceOf(h);
            C(p == OwnHappeningsMath.Round8PaceOf(h) && p.gap >= 12f && p.mean > 0f && p.ramp > 0f, h + ": its own pace, far apart (a gap of " + p.gap + " days)");
            if (OwnHappeningsMath.IsBetween(h)) C(OwnHappeningsMath.BetweenPaceOf(h) == p, h + ": the frame of the gods between them reads the same pace");
            C(OwnHappeningsMath.DayChance(h, 999f, T, 1f) == 0f, h + ": nothing at all without a reason, however long since and however near its god");
            C(OwnHappeningsMath.DayChance(h, p.gap - 0.5f, S, 1f) == 0f, h + ": never within its gap");
            float first = OwnHappeningsMath.DayChance(h, p.gap, O, 0f), later = OwnHappeningsMath.DayChance(h, p.gap + p.ramp, O, 0f);
            C(first > 0f && first < later && OwnHappeningsMath.DayChance(h, p.gap + p.ramp, S, 0f) > later && OwnHappeningsMath.DayChance(h, p.gap + p.ramp, O, 1f) > later,
                h + ": least likely right after its gap, more over its ramp, a little more for a strong reason or a near god");
        }

        // ================= What calls each =================

        C(OwnHappeningsMath.FishRainTrigger(true, false, 22f, true, false) == O && OwnHappeningsMath.FishRainTrigger(true, true, 22f, true, false) == S
          && OwnHappeningsMath.FishRainTrigger(true, true, 22f, false, true) == O && OwnHappeningsMath.FishRainTrigger(true, false, 22f, false, true) == T
          && OwnHappeningsMath.FishRainTrigger(true, true, 22f, false, false) == T && OwnHappeningsMath.FishRainTrigger(false, true, 22f, true, true) == T
          && OwnHappeningsMath.FishRainTrigger(true, true, 5f, true, true) == T && OwnHappeningsMath.FishRainTrigger(true, true, float.NaN, true, true) == T,
            "the fish in the rain: a warm rain on wet land, strongly a storm; by the water only a storm; never in the cold or dry");
        C(OwnHappeningsMath.FishSpotsMin >= 2 && OwnHappeningsMath.FishSpotsMax <= 6 && OwnHappeningsMath.FishStackMax <= 8, "a few handfuls of fish, not a catch");
        C(OwnHappeningsMath.GraveWatchTrigger(true, false, true) == O && OwnHappeningsMath.GraveWatchTrigger(false, true, true) == S && OwnHappeningsMath.GraveWatchTrigger(true, true, false) == T
          && OwnHappeningsMath.GraveWatchTrigger(false, false, true) == T && OwnHappeningsMath.GraveWatchHour(22) && OwnHappeningsMath.GraveWatchHour(3) && !OwnHappeningsMath.GraveWatchHour(12),
            "the cat on the graves: a beast of prey near the dead at night, with a cat to go; strongly where one of the colony lies unburied");
        C(OwnHappeningsMath.WindbreakTrigger(-12f, 0.3f, true, false) == O && OwnHappeningsMath.WindbreakTrigger(-25f, 0.3f, true, false) == S
          && OwnHappeningsMath.WindbreakTrigger(-12f, 0.3f, true, true) == S && OwnHappeningsMath.WindbreakTrigger(-12f, 0.1f, true, true) == T
          && OwnHappeningsMath.WindbreakTrigger(-2f, 0.5f, true, true) == T && OwnHappeningsMath.WindbreakTrigger(-12f, 0.5f, false, true) == T,
            "the snow banked up: out of doors in the hard cold with the cold well into them; strongly in bitter cold, or for a believer or one of the old");
        C(OwnHappeningsMath.WindbreakSeverity(0.6f) < 0.3f && OwnHappeningsMath.WindbreakSeverity(0.6f) > 0f && OwnHappeningsMath.WindbreakSeverity(0.03f) == 0.03f
          && OwnHappeningsMath.WindbreakSeverity(0f) == 0f && OwnHappeningsMath.WindbreakSeverity(float.NaN) == 0f, "the cold eased to a third, never made worse");
        C(OwnHappeningsMath.CleanGroundTrigger(true, true, 10, 0) == O && OwnHappeningsMath.CleanGroundTrigger(true, true, 10, 2) == S && OwnHappeningsMath.CleanGroundTrigger(false, true, 10, 2) == T
          && OwnHappeningsMath.CleanGroundTrigger(true, false, 10, 2) == T && OwnHappeningsMath.CleanGroundTrigger(true, true, OwnHappeningsMath.CleanPollutedFrom - 1, 2) == T,
            "the clean ground: poisoned ground round a tree in the growing season (Biotech's pollution), strongly where two hold the Rootmother");
        C(OwnHappeningsMath.CleanCells(100) == OwnHappeningsMath.CleanMost && OwnHappeningsMath.CleanCells(5) == 5 && OwnHappeningsMath.CleanCells(-1) == 0 && OwnHappeningsMath.CleanMost <= 30,
            "a ring of ground round the tree, a few dozen cells at most");
        C(OwnHappeningsMath.LostCaravanTrigger(true, 0, 1.5f, true) == S && OwnHappeningsMath.LostCaravanTrigger(false, OwnHappeningsMath.CaravanDryDays, 1.5f, true) == O
          && OwnHappeningsMath.LostCaravanTrigger(false, 2, 1.5f, true) == T && OwnHappeningsMath.LostCaravanTrigger(true, 0, 0.5f, true) == T && OwnHappeningsMath.LostCaravanTrigger(true, 0, 1.5f, false) == T,
            "the lost caravan: a windy day in a desert, or a land long dry, with open ground out past the colony");
        C(OwnHappeningsMath.CaravanCount(1f, 3, 500) * 1f <= OwnHappeningsMath.CaravanWorth / 3f + 1f && OwnHappeningsMath.CaravanCount(1000f, 3, 10) == 1 && OwnHappeningsMath.CaravanCount(1f, 3, 25) == 25
          && OwnHappeningsMath.CaravanCount(0f, 3, 10) == 0, "its goods modest: about a third of the packs' worth each, one at least, never past a stack");
        C(OwnHappeningsMath.RepaidTrigger(true, true, true, false) == O && OwnHappeningsMath.RepaidTrigger(true, true, true, true) == S && OwnHappeningsMath.RepaidTrigger(false, true, true, true) == T
          && OwnHappeningsMath.RepaidTrigger(true, false, true, true) == T && OwnHappeningsMath.RepaidTrigger(true, true, false, true) == T,
            "a good turn repaid: one carried out of a fight lately, both free, a meal in the stores; strongly a fine one");
        C(OwnHappeningsMath.HungerTrigger(2f, 0.2f, true, true) == O && OwnHappeningsMath.HungerTrigger(0.5f, 0.2f, true, true) == S && OwnHappeningsMath.HungerTrigger(5f, 0.4f, true, true) == T
          && OwnHappeningsMath.HungerTrigger(2f, 0.05f, true, true) == T && OwnHappeningsMath.HungerTrigger(2f, 0.2f, false, true) == T && OwnHappeningsMath.HungerTrigger(2f, 0.2f, true, false) == T
          && OwnHappeningsMath.HungerHour(23) && OwnHappeningsMath.HungerHour(1) && !OwnHappeningsMath.HungerHour(12),
            "fed in the night: a hungry time, one going hungry, a meal left and another to carry it; strongly with the stores nearly bare");
        C(OwnHappeningsMath.MouserTrigger(true, false, true, true) == O && OwnHappeningsMath.MouserTrigger(true, true, true, true) == S && OwnHappeningsMath.MouserTrigger(false, true, true, true) == T
          && OwnHappeningsMath.MouserTrigger(true, true, false, true) == T && OwnHappeningsMath.MouserTrigger(true, true, true, false) == T && OwnHappeningsMath.MouserBodyMax <= 0.5f,
            "the cat in the stores: small vermin on the colony's ground, a cat and two to look; strongly in the stores");

        // ================= On the map, in the frame =================

        string landCode = Code("Gods/OnMap/OwnRound8.cs"), betweenCode = Code("Gods/OnMap/Between/BetweenRound8.cs"), seven = Code("Gods/OnMap/OwnSeven.cs"),
            frame = Code("Gods/OnMap/OwnHappenings.cs"), betweenFrame = Code("Gods/OnMap/Between/Between.cs"), touch = Code("Gods/Touch/GodTouchMath.cs");
        C(seven.Contains("R8GLand.Hourly(b, map, now)") && seven.Contains("R8GLand.Step(b, now)") && frame.Contains("ExposeRound8();"), "looked at in the gods' hour and steps, saved with the gods' book");
        foreach (var h in land)
            C(Regex.IsMatch(landCode, @"OwnHappenings\.Came\(b, OwnHappening\." + h + @"\b"), h + ": comes in the code and is noted when it does");
        C(Regex.Matches(landCode, @"OwnHappenings\.Calls\(b, OwnHappening\.").Count == 5 && landCode.Contains("!OwnHappenings.Quiet(map)"),
            "only where its god acts at the home, on the gods' pace, and never in a fight");
        foreach (var h in between)
            C(Regex.IsMatch(betweenCode, @"public class " + h + @" : BetweenKind") && betweenFrame.Contains("new " + h + "()") && Regex.IsMatch(betweenCode, @"OwnHappenings\.Calls\(b, H, t, g, map, now\)"),
                h + ": its own kind in the frame's list, on the gods' pace");
        C(!Regex.IsMatch(landCode + betweenCode, @"Harm\.|HarmKinds|TakeDamage|DamageInfo|\.Kill\(|StartSocialFight|Messages\.Message"), "nobody is hurt; the map's code speaks through the teller and the frame only");
        C(landCode.Contains("map.snowGrid.AddDepth(c, OwnHappeningsMath.WindbreakSnow)") && landCode.Contains("cold.Severity = OwnHappeningsMath.WindbreakSeverity(cold.Severity)"),
            "the snow banked up round them, the cold in them eased");
        C(landCode.Contains("GenPlace.TryPlaceThing(fish, c, map, ThingPlaceMode.Near)") && landCode.Contains("FleckMaker.WaterSplash"), "the fish lie on the ground, splashing, for the haulers");
        C(landCode.Contains("beast.mindState.exitMapAfterTick = now") && landCode.Contains("OwnHappenings.StrayCat(map, seat)") && landCode.Contains("OwnHappenings.SendOff(s.cat"),
            "the cat sits on the grave, the beast goes off the land, a stray goes back the way it came");
        C(landCode.Contains("map.pollutionGrid.SetPolluted(c, false)") && landCode.Contains("ModsConfig.BiotechActive") && landCode.Contains("GenSpawn.Spawn(plant, c, map)"),
            "the poison taken off the ground (Biotech's own pollution), grass coming up on it");
        C(landCode.Contains("GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near)") && landCode.Contains("FarAge()") && landCode.Contains("map.areaManager.Home[c]"),
            "the caravan's goods by a far people's age, out past the colony's home ground");
        C(betweenCode.Contains("return OwnHappenings.Job(p, j);") && betweenCode.Contains("JobDefOf.Ingest") && betweenCode.Contains("OwnHappenings.Carry(carried, meal, beside, 1)")
          && betweenCode.Contains("OwnHappenings.Carry(giver, meal, beside, 1)"), "the meal carried by hand and eaten there, never by one the player holds");
        C(betweenCode.Contains("JobDefOf.PredatorHunt") && betweenCode.Contains("OwnBetween.Send(s.a, map, s.at") && betweenCode.Contains("OwnBetween.Send(s.b, map, s.at"),
            "the cat's own hunt, and the two walk over to look");
        C(touch.Contains("\"CC_GodR8_Saw_\"") && GodTouchMath.InOwnEffectKeys("CC_GodR8_Saw_FishRain") && GodTouchMath.HasOwnEffect("CC_GodR8_Saw_LostCaravan")
          && GodTouchMath.InOwnEffectKeys("CC_GodB_Saw_DucatRepaid"), "each brings its own on the map, so nothing of the gods' touch comes on top");
        C(!landCode.Contains("Scribe_Collections") && !betweenCode.Contains("Scribe_Collections") && !Regex.IsMatch(landCode + betweenCode, @"Sched\.(Rare|Hourly|Every|Slice)"),
            "saved small (a few references and numbers), no Sched slot of its own");

        // Dev actions: the five on the land in their own file, the three between in the frame's.
        string dbg = Code("Gods/OwnRound8Debug.cs"), dbgBetween = Code("Gods/OwnBetweenDebug.cs");
        foreach (var h in land)
        {
            string god = OwnHappeningsMath.GodOf(h) == "Mog" ? "Tamiu" : OwnHappeningsMath.GodOf(h);
            C(Regex.IsMatch(dbg, @"DebugAction\(""Rimfolk"", ""Gods: " + god + @"'s [^""]+ now""") && dbg.Contains("OwnHappening." + h), h + ": a dev action brings it now");
        }
        foreach (var h in between)
            C(dbgBetween.Contains("Fire(OwnHappening." + h + ")"), h + ": a dev action brings it now");

        // ================= The unseen gods: their words =================

        foreach (var w in new[] { "FishRain", "GraveWatch", "Windbreak", "CleanGround", "LostCaravan" })
        {
            C(mineKeys.TryGetValue("CC_GodR8_" + w + "_Title", out var title) && !title.Contains("{GOD}") && mineKeys.TryGetValue("CC_GodR8_" + w + "_TitleNamed", out var named) && named.Contains("{GOD}"),
                w + ": a title, and a named one with the colony's name");
            C(new[] { "_Text", "_Text_2", "_Text_3" }.All(s => mineKeys.TryGetValue("CC_GodR8_" + w + s, out var t) && !t.Contains("{GOD}") && !godNames.Any(g => Regex.IsMatch(t, @"\b" + g + @"\b"))
                                                              && Ph(t).SetEquals(Ph(mineKeys["CC_GodR8_" + w + "_Text"]))),
                w + ": its card in three wordings with the same placeholders, never naming a god");
            C(landCode.Contains("\"CC_GodR8_" + w + "_Title\", \"CC_GodR8_" + w + "_TitleNamed\""), w + ": its card titled by the frame (Gods.CardName decides the name)");
            C(mineKeys.TryGetValue("CC_GodR8_Saw_" + w, out var saw) && saw.Contains("{WHO}") && saw.Contains("{HOME}") && !saw.Contains("{GOD}") && landCode.Contains("\"CC_GodR8_Saw_" + w + "\""),
                w + ": the book keeps it in its witness's words");
        }
        foreach (var h in between)
        {
            C(mineKeys.ContainsKey("CC_GodB_Saw_" + h) && mineKeys["CC_GodB_Saw_" + h].Contains("{HOME}") && mineKeys.ContainsKey("CC_GodB_" + h + "_What"), h + ": the book's line and what it was");
            C(new[] { "_Text_2", "_Text_3" }.All(s => mineKeys.TryGetValue("CC_GodB_" + h + s, out var t) && Ph(t).SetEquals(Ph(mineKeys["CC_GodB_" + h + "_Text"])) && !t.Contains("{GOD}")),
                h + ": its card in three wordings, never naming the god");
        }
        C(mineKeys.Where(kv => kv.Key.Contains("Undertow")).All(kv => !kv.Value.Contains("{GOD}") && !kv.Value.Contains("Undertow")), "the Hunger never named");
        C(mineKeys.Values.All(v => !v.Contains('!') && !v.Contains('—')) && !Regex.IsMatch(string.Join(" ", mineKeys.Values), @"\bin \d+ (days|hours)\b|\btomorrow\b"),
            "plain words: no exclamations, no em dashes, no countdowns");

        var gods8 = XDocument.Load(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Round8_Gods.xml")).Root!.Elements().Where(e => e.Name.LocalName == "ColonyCouncil.FlavorExtensionDef").ToList();
        var landSaid = gods8.FirstOrDefault(e => e.Element("pool")?.Value == "Rimfolk_Pool_GodOwnSaid")?.Descendants("li").Select(l => l.Value).ToList() ?? new List<string>();
        var betweenSaid = gods8.FirstOrDefault(e => e.Element("pool")?.Value == "Rimfolk_Pool_GodBetween_Say")?.Descendants("li").Select(l => l.Value).ToList() ?? new List<string>();
        foreach (var tag in new[] { "r8fishrain", "r8gravewatch", "r8windbreak", "r8cleanground", "r8lostcaravan" })
        {
            C(landSaid.Count(l => Tags(l) == tag) >= 2 && landSaid.Any(l => Tags(l).StartsWith(tag + ",doubt")), tag + ": what a believer says, and what a doubter says");
            C(Regex.IsMatch(landCode, @"""" + tag + @""""), tag + ": said in the code");
        }
        C(landSaid.Any(l => Tags(l).Contains("!lowtech")) && landSaid.Any(l => Regex.IsMatch(Tags(l), @"(^|,)lowtech")), "a doubter's word for each age: before electricity and after");
        C(landSaid.Concat(betweenSaid).All(l => !godNames.Any(g => Regex.IsMatch(Bare(l), @"\b" + g + @"\b")) && Regex.Matches(Bare(l).TrimEnd('.', '?'), @"[.?!]\s").Count == 0 && !Bare(l).Contains('!')
                                                 && Bare(l).Length <= 90),
            "their words never name a god, one sentence each");
        C(landSaid.All(l => !l.Contains("{GOD}")) && betweenSaid.All(l => l.Contains("{GOD}") == Tags(l).Split(',').Contains("named")) && betweenSaid.All(l => !(Tags(l).StartsWith("undertow") && l.Contains("{GOD}"))),
            "on the land their own guess, unnamed; between them the god named only on lines for when the colony is sure, never the Hunger");
        foreach (var part in new[] { "ducatrepaid_give", "ducatrepaid_take", "undertowhunger_bring", "undertowhunger_thanks", "mogmouser_earned", "mogmouser_grumble" })
            C(betweenSaid.Count(l => Tags(l) == part) >= 2 && Regex.IsMatch(betweenCode, @"""" + part.Split('_')[1] + @""""), part + ": lines for its part, and said in the code");

        // ================= The council's questions =================

        var council = XDocument.Load(Path.Combine(root, "Defs", "DilemmaDefs", "Rimfolk_Round8_Council.xml")).Root!;
        var dlms = council.Elements("ColonyCouncil.DilemmaDef").ToList();
        var thoughts = new HashSet<string>(council.Elements("ThoughtDef").Select(t => (string)t.Element("defName")));
        string workers = Code("Dilemmas/DilemmaWorkers_Round8.cs");
        var expected = new[] { "RoughWater", "ColdTravellers", "FurInHeat", "DampFloor", "TheirFire", "HardWinter", "Casket", "PowerShort", "DarkRoom", "NewcomerWays" };
        C(dlms.Count == 10 && dlms.Select(d => (string)d.Element("defName")).SequenceEqual(expected.Select(e => "Rimfolk_DlmR8_" + e)), "ten questions");
        foreach (var d in dlms)
        {
            string name = (string)d.Element("defName");
            string worker = ((string)d.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            var opts = d.Element("options")!.Elements("li").ToList();
            var texts = d.Element("texts")!.Elements("li").Select(l => l.Value).ToList();
            C(Regex.IsMatch(workers, @"public class " + worker + @" : DilemmaWorker"), name + ": its own worker");
            C(opts.Count == 3 && int.Parse((string)d.Element("defaultOption")) == 2 && texts.Count >= 3, name + ": three answers, the plain one the default, three openings or more");
            C(texts.Concat(opts.SelectMany(o => new[] { (string)o.Element("label"), (string)o.Element("outcome") })).All(t => !Bare(t).Contains('!') && !t.Contains('—') && !t.Contains("{GOD}")
                                                                                                                   && !godNames.Any(g => Regex.IsMatch(t, @"\b" + g + @"\b"))),
                name + ": no exclamations, no em dashes, no god named");
            C(opts.Take(2).All(o => o.Element("effects")!.Elements("li").Any(e => Cls(e) != "DilemmaEffect_Thought" && Cls(e) != "DilemmaEffect_Trust")),
                name + ": both its doing answers do something on the map, not only a mood");
            foreach (var t in opts.SelectMany(o => o.Descendants("thought")).Select(t => t.Value))
                C(thoughts.Contains(t), name + ": its memory " + t);
        }
        foreach (var t in council.Elements("ThoughtDef"))
        {
            float mood = float.Parse(t.Descendants("baseMoodEffect").First().Value, System.Globalization.CultureInfo.InvariantCulture);
            C(Math.Abs(mood) <= 4f && mood != 0f && t.Element("durationDays") != null, (string)t.Element("defName") + ": a small memory of the council's answer");
        }
        var allTexts = dlms.SelectMany(d => d.Element("texts")!.Elements("li").Select(l => l.Value)).ToList();
        C(allTexts.Count(t => Tags(t).Contains("land:")) >= 4 && new[] { "land:coast", "land:desert", "land:jungle", "land:swamp" }.All(l => allTexts.Any(t => Tags(t) == l)),
            "the lands the council had least of: the coast, the desert, the jungle and the marsh");
        C(new[] { "theirTribal", "theirMedieval", "theirIndustrial", "theirSpacer", "theirLowtech", "theirHightech" }.All(l => allTexts.Any(t => Tags(t) == l))
          && new[] { "lowtech", "!lowtech", "industrial", "spacer" }.All(l => allTexts.Any(t => Tags(t) == l)),
            "every age: the colony's own means and the other people's ways");
        C(dlms.Any(d => d.Element("seasons")?.Elements("li").Any(l => l.Value == "Fall") == true) && workers.Contains("Season.Winter") && workers.Contains("HeatFrom"),
            "the seasons: the autumn's question, the winter's long nights, the summer's heat");
        foreach (var key in Regex.Matches(workers, @"""(CC_R8G_[A-Za-z_]*[A-Za-z])""").Cast<Match>().Select(m => m.Groups[1].Value).Distinct())
            C(mineKeys.ContainsKey(key), $"its words: {key}");
        C(!Regex.IsMatch(workers, @"Harm\.|HarmKinds|Scribe_Collections|Sched\.(Rare|Hourly|Every|Slice)"), "no hurt, no saved collection, no Sched slot");
        C(workers.Contains("by.Drafted || (by.CurJob?.playerForced ?? false)") && workers.Contains("FlickUtility.UpdateFlickDesignation(t)") && workers.Contains("GenConstruct.PlaceBlueprintForBuild(floor, c, map")
          && workers.Contains("OnMapRooms.FreeCorner(room, map, def, Rot4.North)") && workers.Contains("log.SplitOff(n).Destroy()"),
            "the answers on the map: the casket never takes one the player holds, the lights switched off by hand, the floors marked for the builders, a light built in the room, the fire's wood from the stores");
        string audit = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        foreach (var e in new[] { "R8GVisitorFire", "R8GFloor", "R8GCasket", "R8GLightsOut", "R8GLamp" })
            C(audit.Contains("\"DilemmaEffect_" + e + "\""), e + ": the play-out audit knows it");

        // The council's own rules.
        C(R8GCouncilMath.RoughWater(true, true, true, 0f, 3f) && R8GCouncilMath.RoughWater(true, true, false, 2f, 3f) && !R8GCouncilMath.RoughWater(true, true, false, 0.5f, 3f)
          && !R8GCouncilMath.RoughWater(false, true, true, 2f, 3f) && !R8GCouncilMath.RoughWater(true, false, true, 2f, 3f) && !R8GCouncilMath.RoughWater(true, true, true, 2f, 20f),
            "the water too rough: a fishing ground, rain or snow with a storm or a strong wind, and the stores short");
        C(R8GCouncilMath.TravellersChilled(-12f, true) && !R8GCouncilMath.TravellersChilled(-12f, false) && R8GCouncilMath.TravellersChilled(-20f, false) && !R8GCouncilMath.TravellersChilled(-5f, true),
            "travellers in the cold: hard cold with one of them chilled, or bitter cold");
        C(R8GCouncilMath.TooHot(34f, 16f, 0.4f) && !R8GCouncilMath.TooHot(26f, 12f, 0.4f) && !R8GCouncilMath.TooHot(34f, 26f, 0.4f) && !R8GCouncilMath.TooHot(34f, 16f, 0.9f)
          && R8GCouncilMath.Cooler(30f, 25f) && !R8GCouncilMath.Cooler(30f, 29f), "made for the cold: a hot day well past their comfort, low in mood; a cooler room to trade for");
        C(R8GCouncilMath.Damp(true, 0, 20f) && R8GCouncilMath.Damp(false, 5, 20f) && !R8GCouncilMath.Damp(false, 2, 20f) && !R8GCouncilMath.Damp(true, 9, 5f) && R8GCouncilMath.FloorOneRoom < R8GCouncilMath.FloorAllRooms,
            "the damp floors: wet land or a wet run, in the warm; one room, or every room, a few dozen cells");
        C(R8GCouncilMath.OtherAge(0, 2) && !R8GCouncilMath.OtherAge(1, 1) && !R8GCouncilMath.OtherAge(-1, 1), "their fire: a people of another age than the colony's");
        C(R8GCouncilMath.Remembered(true, true, true, true) && !R8GCouncilMath.Remembered(false, true, true, true) && !R8GCouncilMath.Remembered(true, false, true, true)
          && !R8GCouncilMath.Remembered(true, true, false, true) && !R8GCouncilMath.Remembered(true, true, true, false), "the winter remembered: autumn, a hard winter on record, one who was there and one who wasn't");
        C(R8GCouncilMath.Losing(0.6f, 0.3f) && !R8GCouncilMath.Losing(0.6f, 0.55f) && !R8GCouncilMath.Losing(0.3f, 0f), "the casket: an illness far on, the body well behind it");
        C(R8GCouncilMath.PowerShort(100f, 1000f, -50f, 5) && !R8GCouncilMath.PowerShort(500f, 1000f, -50f, 5) && !R8GCouncilMath.PowerShort(100f, 1000f, 50f, 5)
          && !R8GCouncilMath.PowerShort(100f, 1000f, -50f, 2) && !R8GCouncilMath.PowerShort(0f, 0f, -50f, 5), "short of power: the batteries low and running down, lights left on");
        C(R8GCouncilMath.DarkFear(true, false, true, 0.4f) && !R8GCouncilMath.DarkFear(false, false, true, 0.4f) && !R8GCouncilMath.DarkFear(true, true, true, 0.4f)
          && !R8GCouncilMath.DarkFear(true, false, false, 0.4f) && !R8GCouncilMath.DarkFear(true, false, true, 0.9f), "afraid of the dark: a child, no light, the long nights, low in mood");
        C(R8GCouncilMath.OtherWays(5f, 0, 2) && !R8GCouncilMath.OtherWays(40f, 0, 2) && !R8GCouncilMath.OtherWays(5f, 2, 2) && !R8GCouncilMath.OtherWays(5f, -1, 2),
            "the newcomer's ways: come lately from a people of another age");

        // ================= The mods, by name, from the player's active mods =================

        var defsTsv = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var c = line.Split('\t');
                if (c.Length > 3 && c[3] == "yes") defsTsv.Add(c[0] + ":" + c[1]);
            }
        }
        foreach (var d in new[] { "VCEF_RawTrout", "VCEF_RawPerch", "Fish_Bass", "Fish_Cod", "Pemmican", "MedicineHerbal", "Cloth", "MedicineIndustrial", "ComponentIndustrial", "Chocolate",
                     "TorchLamp", "StandingLamp", "Plant_Grass" })
            C(defsTsv.Contains("ThingDef:" + d) && (landCode + workers).Contains("\"" + d + "\""), $"{d}: the game's or an active mod's, by name in code");
        C(defsTsv.Contains("TerrainDef:WoodPlankFloor") && defsTsv.Contains("ThoughtDef:RescuedMe") && workers.Contains("\"WoodPlankFloor\"") && betweenCode.Contains("\"RescuedMe\""),
            "the game's own wooden floor and its memory of being carried out of a fight");
        return n;
    }
}
