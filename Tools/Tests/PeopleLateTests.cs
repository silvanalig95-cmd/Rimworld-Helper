using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// What follows the peoples' visits, later (docs/content-B1-proposals.md, proposals 10 to 13): the onlookers at the peoples'
/// work (Peoples/After/PeopleOnlookMath.cs, PeopleOnlook.cs): every job watched is a real job whose driver tells the
/// onlookers, each work's words and lines, how long and how often they watch, who learns, and the small risk.
/// </summary>
public static class PeopleLateTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "what follows the peoples' visits, later: " + what);
        }

        var defs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => XDocument.Load(f).Root!).ToList();
        var jobs = defs.SelectMany(d => d.Elements("JobDef")).Where(j => j.Element("defName") != null).GroupBy(j => j.Element("defName")!.Value).ToDictionary(g => g.Key, g => g.First());
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        var code = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).ToDictionary(f => f, f => File.ReadAllText(f));
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(f).Root!.Elements())
                keyed[e.Name.LocalName] = e.Value;
        var pools = new Dictionary<string, List<string>>();
        foreach (var el in defs.SelectMany(d => d.Elements("ColonyCouncil.FlavorPoolDef")))
        {
            string name = el.Element("defName")!.Value;
            if (!pools.TryGetValue(name, out var l)) pools[name] = l = new List<string>();
            l.AddRange(el.Element("lines")?.Descendants("li").Select(li => li.Value) ?? Enumerable.Empty<string>());
        }
        bool Tagged(string pool, params string[] tags) =>
            pools.TryGetValue(pool, out var ls) && ls.Any(l => l.StartsWith("[") && tags.All(t => l.Substring(1, l.IndexOf(']') - 1).Split(',').Contains(t)));

        // ================= Proposal 10: onlookers at the peoples' work =================

        var work = PeopleOnlookMath.Work;
        C(work.Count >= 30, $"the peoples' work worth watching ({work.Count} jobs)");
        string[] skills = { "Crafting", "Cooking", "Construction", "Mining", "Medicine", "Plants" };
        foreach (var kv in work)
        {
            C(jobs.TryGetValue(kv.Key, out var j), $"{kv.Key} is a job of the mod");
            if (j == null) continue;
            string driver = j.Element("driverClass")?.Value.Replace("ColonyCouncil.", "") ?? "";
            var file = code.FirstOrDefault(f => Regex.IsMatch(f.Value, @"\bclass " + Regex.Escape(driver) + @"\b"));
            bool tells = false;
            if (file.Value != null)
            {
                int at = Regex.Match(file.Value, @"\bclass " + Regex.Escape(driver) + @"\b").Index;
                int toils = file.Value.IndexOf("MakeNewToils()", at, StringComparison.Ordinal);
                tells = toils > 0 && file.Value.IndexOf("PeopleOnlook.Began(pawn, job);", toils, StringComparison.Ordinal) is int b && b > 0 && b - toils < 400;
            }
            C(tells, $"{kv.Key}'s driver ({driver}) tells the onlookers when it starts");
            C(PeopleOnlookMath.Topics.Contains(kv.Value.topic) && skills.Contains(kv.Value.skill), $"{kv.Key} is a known work ({kv.Value.topic}) with a real skill ({kv.Value.skill})");
            C(kv.Value.hurt == null || kv.Value.hurt == "burn" && kv.Value.topic == PeopleOnlookMath.Wreck || kv.Value.hurt == "bruise" && kv.Value.topic == PeopleOnlookMath.Skin,
                $"{kv.Key}: a risk only at a wreck (a spark) or a skinning (a rolled carcass)");
        }
        C(PeopleOnlookMath.Of("Rimfolk_PeoplesD_Strip")?.hurt == "burn" && PeopleOnlookMath.Of("Rimfolk_PeoplesD_Skin")?.hurt == "bruise" && PeopleOnlookMath.Of("Rimfolk_PEv3_LayRoad")?.hurt == null
          && PeopleOnlookMath.Of("Rimfolk_PeoplesB_Sing") == null && PeopleOnlookMath.Of(null) == null, "the Wheel's strip and the Wardens' skinning carry the risk, a road none, other jobs are not watched");
        foreach (var t in PeopleOnlookMath.Topics)
        {
            C(PeopleOnlookMath.Work.Values.Any(w => w.topic == t), $"the work '{t}' has a job");
            C(keyed.TryGetValue("CC_Onlook_Doing_" + t, out var doing) && doing.Contains("{WORKER}") && doing.EndsWith("."), $"the work '{t}' has its Doing line naming the worker");
            C(keyed.ContainsKey("CC_Onlook_Note_" + t), $"the work '{t}' has its note for the outsiders' book");
            foreach (var who in new[] { "watch", "child", "worker" })
                C(Tagged(PeopleOnlook_Pool, who, t), $"Rimfolk_Pool_Onlook has a line for [{who},{t}]");
        }
        C(keyed.TryGetValue("CC_Onlook_Hurt_burn", out var burn) && burn.Contains("{PAWN}") && burn.Contains("{WORKER}") && burn.Contains("{PART}")
          && keyed.TryGetValue("CC_Onlook_Hurt_bruise", out var bruise) && bruise.Contains("{PAWN}") && bruise.Contains("{WORKER}") && bruise.Contains("{PART}"),
            "the burn's and the bruise's messages name the onlooker, the worker and where it landed");
        C(jobs.TryGetValue("Rimfolk_After_Onlook", out var onlook) && onlook.Element("driverClass")?.Value == "ColonyCouncil.JobDriver_AfterWatch"
          && onlook.Element("joyKind")?.Value == "Social" && onlook.Element("casualInterruptible")?.Value == "true", "the watch is the moments' own driver, recreation, put down for anything");

        // How long and how often.
        C(PeopleOnlookMath.WatchTicks(false, 0f) == 800 && PeopleOnlookMath.WatchTicks(false, 1f) == 1700 && PeopleOnlookMath.WatchTicks(false, float.NaN) == 1250,
            "a grown-up watches a third of an hour to about two thirds");
        C(PeopleOnlookMath.WatchTicks(true, 0.5f) > PeopleOnlookMath.WatchTicks(false, 0.5f) && PeopleOnlookMath.WatchTicks(true, 1f) <= 2 * PeopleOnlookMath.HourTicks, "a child watches longest, within the hour");
        C(PeopleOnlookMath.MinTicks < PeopleOnlookMath.WatchTicks(false, 0f) && PeopleOnlookMath.HurtAfterTicks < PeopleOnlookMath.MinTicks, "the risk comes, if at all, before anyone may leave");
        C(PeopleOnlookMath.ComeChance > 0f && PeopleOnlookMath.ComeChance <= 0.5f && PeopleOnlookMath.GapHours >= 6 && PeopleOnlookMath.MaxGrown == 2 && PeopleOnlookMath.MaxChildren == 1,
            "half the time at most, one look in eight hours for a people on a map, two grown-ups and a child");
        C(PeopleOnlookMath.Learns(false, 3, false) && PeopleOnlookMath.Learns(false, 0, true) && !PeopleOnlookMath.Learns(false, 2, false) && !PeopleOnlookMath.Learns(true, 10, true),
            "one who knows the trade or has a passion for it learns; one who can't do it never");
        C(Math.Abs(PeopleOnlookMath.HurtChance("burn") - 1f / 30f) < 1e-6 && Math.Abs(PeopleOnlookMath.HurtChance("bruise") - 1f / 30f) < 1e-6 && PeopleOnlookMath.HurtChance(null) == 0f,
            "the player's answer: a burn or a bruise about one watch in thirty there, none elsewhere");
        C(PeopleOnlookMath.HurtLow > 0f && PeopleOnlookMath.HurtHigh <= 5f, "small hurts only");
        C(HarmKinds.Onlook.system == "peoples" && !HarmKinds.Onlook.founding && HarmKinds.Onlook.weight < 0.01f, "the risk is a kind of the shared harm budget");
        string ol = code.First(f => f.Key.EndsWith("PeopleOnlook.cs")).Value;
        C(ol.Contains("Harm.Roll(p, HarmKinds.Onlook, chance)") && ol.Contains("Harm.Injure(p, burn ? HurtKind.Burn : HurtKind.Bruise") && ol.Contains("Notify.Message("),
            "a hurt only by the harm budget's roll, the game's own wound, shown with a message");
        C(ol.Contains("Outsiders.Remember(p, worker, OutsiderAct.Chat") && ol.Contains("Speech.Say(worker, line, p)"), "the worker's word is said to the one watching, and the two are remembered as having talked");
        C(ol.Contains("Scribe.mode != LoadSaveMode.Inactive"), "a job loaded with the game draws nobody");
        string signs = code.First(f => f.Key.EndsWith("PeopleSigns.cs")).Value;
        C(signs.Contains("PeopleOnlook.Tick(now);") && signs.Contains("PeopleOnlook.Forget();"), "the onlookers ride the moments' pass and are forgotten with them");

        // ================= Proposal 11: when one of ours dies =================

        C(PeopleLateMath.Closeness(true, true, 100) == 3 && PeopleLateMath.Closeness(false, true, -50) == 2 && PeopleLateMath.Closeness(false, false, 20) == 1
          && PeopleLateMath.Closeness(false, false, 19) == 0, "the closest: a partner, then kin, then a friend; a mere acquaintance says nothing");
        C(PeopleLateMath.ClosestTag(3) == "partner" && PeopleLateMath.ClosestTag(2) == "kin" && PeopleLateMath.ClosestTag(1) == "friend" && PeopleLateMath.ClosestTag(0) == null,
            "the closest's line by how close they were");
        foreach (var tag in new[] { "partner", "kin", "friend" })
            C(Tagged("Rimfolk_Pool_MournClosest", tag) && pools["Rimfolk_Pool_MournClosest"].Where(l => l.StartsWith("[" + tag + "]")).All(l => l.Contains("{DEAD}")),
                $"the closest's lines for a {tag}, each naming the dead");
        C(pools.TryGetValue("Rimfolk_Pool_MournSecond", out var second) && second.Count >= 6 && second.All(l => l.StartsWith("[second]") && l.Contains("{FACTION}") && l.Contains("{DEAD}")),
            "a second people's line names the first people and the dead");
        foreach (var ev in new[] { "BellFuneral", "BannerRoll", "MossGraveTree", "WardensLantern" })
        {
            var a0 = PeopleAfterMath.For(PeopleAfterMath.Prefix + ev, 0);
            var a1 = PeopleAfterMath.For(PeopleAfterMath.Prefix + ev, 1);
            var a2 = PeopleAfterMath.For(PeopleAfterMath.Prefix + ev, 2);
            C(a0?.deed == PeopleAfterMath.SharedGrief && a1?.deed == PeopleAfterMath.SharedGrief && a2 != null && a2.cold, $"{ev}: the people note the grief shared, named for the dead; a refusal stays cold");
        }
        C(PeopleAfterMath.NamesDead(PeopleAfterMath.SharedGrief) && !PeopleAfterMath.NamesVisitor(PeopleAfterMath.SharedGrief) && PeopleAfterMath.WeightOf(PeopleAfterMath.SharedGrief) <= PeopleAfterMath.MaxGateWeight,
            "the grief shared names the dead, not the visitor, under a debt's size");
        foreach (var k in new[] { "sharedGrief", "felledGraveTree" })
            C(keyed.ContainsKey("CC_Memory_Deed_" + k) && keyed.ContainsKey("CC_Memory_Deed_" + k + "_Name") && keyed.ContainsKey("CC_Memory_Deed_" + k + "_Many"), $"the deed '{k}' has its words");
        string fm = code.First(f => f.Key.EndsWith(Path.Combine("World", "FactionMemory.cs"))).Value;
        C(fm.Contains("[\"sharedGrief\"] = K(DeedSide.Favor, 4)") && fm.Contains("[\"felledGraveTree\"] = K(DeedSide.Wrong, 4"), "the grief shared a small favour, the felled tree a small wrong");
        C(PeopleLateMath.SecondWithinDays >= 15 && PeopleLateMath.SecondAfterTicks < PeopleLateMath.HourTicks && PeopleLateMath.MournedAgainHours >= 6 && PeopleLateMath.CandleHours >= 12,
            "a second people within the season or two, said soon after; one funeral shown once; the candle through the night");
        var trees = new List<string>();
        for (int i = 0; i < 20; i++) PeopleLateMath.KeepTree(trees, PeopleLateMath.TreeEntry(100 + i, 500 + i, "Bo|b", 7));
        PeopleLateMath.KeepTree(trees, PeopleLateMath.TreeEntry(119, 600, "Ann", 8));
        C(trees.Count == PeopleLateMath.MaxDeadTrees && PeopleLateMath.TreeOf(trees, 100) == null && PeopleLateMath.TreeOf(trees, 119) == trees.Last()
          && PeopleLateMath.ParseTree(trees.Last(), out int tid, out int did, out string dn, out int fid) && tid == 119 && did == 600 && dn == "Ann" && fid == 8
          && PeopleLateMath.ParseTree(trees[0], out _, out _, out string dn2, out _) && dn2 == "Bo/b" && !PeopleLateMath.ParseTree("x|1", out _, out _, out _, out _),
            "the dead's trees kept by id, the newest twelve, the same tree replaced, a name with a bar made safe");
        string mourn = code.First(f => f.Key.EndsWith("PeopleMourn.cs")).Value;
        C(mourn.Contains("if (!QWPeople.RememberedIn(map, at, color) && lightsHere) FleckMaker.ThrowLightningGlow") && mourn.Contains("VisualTouches.Candle(map, g.Position")
          && mourn.Contains("AnimalBonds.ComeToGrave(dead, g)"), "at the grave: lights in the dead's colour (the game's glow without Quiet Wonders), a candle from dusk, the bonded animal");
        C(mourn.Contains("typeof(Designator_PlantsCut)") && mourn.Contains("typeof(Designator_PlantsHarvestWood)") && mourn.Contains("Dialog_MessageBox.CreateConfirmation")
          && mourn.Contains("typeof(Plant), nameof(Plant.GetInspectString)") && mourn.Contains("typeof(Plant), nameof(Plant.PlantCollected)"),
            "the dead's tree: its inspect line, a cut or chop order asks first, its felling noticed");
        C(mourn.Contains("FactionMemory.Note(f, FelledKind, deadName, PeopleLateMath.FelledWeight)") && mourn.Contains("CouncilGameComponent.GiveThought(p, thought)") && mourn.Contains("Notify.Message("),
            "felling it: the Mossborn remember, the dead's friends feel it, a message says so");
        C(code.First(f => f.Key.EndsWith("PlayGroups.cs")).Value.Contains("PeopleMourn.AtVigil(p)") && signs.Split("PeopleMourn.AtGrave(map, m.cell);").Length == 4
          && code.First(f => f.Key.EndsWith(Path.Combine("Peoples", "PeoplesE.cs"))).Value.Contains("PeopleMourn.TreePlanted(p, by);")
          && code.First(f => f.Key.EndsWith(Path.Combine("After", "PeopleAfter.cs"))).Value.Contains("PeopleMourn.Second(hc)"),
            "the hooks: the vigil, the bell, the Roll and the tree at a grave, the tree planted, the answer");
        C(keyed.TryGetValue("CC_Mourn_CutAsk", out var ask) && ask.Contains("{FACTION}") && ask.Contains("{DEAD}") && keyed.ContainsKey("CC_Mourn_TreeInspect") && keyed.ContainsKey("CC_Mourn_TreeFelled"),
            "the tree's words");
        C(defs.SelectMany(d => d.Elements("ThoughtDef")).Any(t => t.Element("defName")?.Value == "Rimfolk_Mourn_TreeFelled"), "the thought of the dead's friends");

        return n;
    }

    private const string PeopleOnlook_Pool = "Rimfolk_Pool_Onlook";

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
