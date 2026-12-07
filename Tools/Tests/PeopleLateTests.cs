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

        // ================= Proposal 12: the same face comes back =================

        C(RegularMath.KeepMax == RegularMath.RoadMax + RegularMath.FaceMax && RegularMath.RoadMax == 5 && RegularMath.FaceMax == 4,
            "five regulars on the road and four peoples' known faces, kept in the regulars' own list");
        C(RegularMath.FaceFadeDays > RegularMath.FadeDays && RegularMath.FaceForgetBond < RegularMath.Warm, "a known face is kept longer than the road's, and let go after cold answers");
        int casts = PeopleAfterMath.Answers.Keys.Count(k => PeopleLateMath.CastsFace(PeopleAfterMath.Prefix + k));
        C(casts == PeopleAfterMath.Answers.Count - PeopleLateMath.NoFace.Count && PeopleLateMath.NoFace.All(PeopleAfterMath.Answers.ContainsKey),
            $"the touchpoints and callers that may cast a known face ({casts}), all but those whose visitor is not come to visit");
        C(!PeopleLateMath.CastsFace(PeopleAfterMath.Prefix + "BannerDeserter") && !PeopleLateMath.CastsFace(PeopleAfterMath.Prefix + "FleetSleeper") && PeopleLateMath.CastsFace(PeopleAfterMath.Prefix + "BellFuneral")
          && !PeopleLateMath.CastsFace("Council_Evt_RegularBack") && !PeopleLateMath.CastsFace(null), "never a deserter or a sleeper; never an event of another kind");
        C(PeopleLateMath.FaceFits(true, false, false, false, true, true) && !PeopleLateMath.FaceFits(false, false, false, false, true, true) && !PeopleLateMath.FaceFits(true, true, false, false, true, true)
          && !PeopleLateMath.FaceFits(true, false, true, false, true, true) && !PeopleLateMath.FaceFits(true, false, false, true, true, true) && !PeopleLateMath.FaceFits(true, false, false, false, false, true)
          && !PeopleLateMath.FaceFits(true, false, false, false, true, false), "only when the kind, the age and the sex fit, never as a child or someone's kin");
        C(PeopleLateMath.FaceChance > 0f && PeopleLateMath.FaceChance <= 0.5f && PeopleLateMath.FaceGapDays >= 7f, "half the time at most, and not within days of their last visit");
        C(PeopleLateMath.ArriveTag(true, true, true) == "ask" && PeopleLateMath.ArriveTag(true, true, false) == "askAway" && PeopleLateMath.ArriveTag(true, false, false) == "askDead"
          && PeopleLateMath.ArriveTag(false, false, false) == "back", "what they say by the friend they knew: here, away, dead, none");
        foreach (var tag in new[] { "greet", "ask", "askAway", "askDead", "back", "died", "diedFriend" })
            C(Tagged("Rimfolk_Pool_FaceBack", tag), $"Rimfolk_Pool_FaceBack has lines for [{tag}]");
        C(pools["Rimfolk_Pool_FaceBack"].Where(l => l.StartsWith("[greet]")).All(l => l.Contains("{NAME}")) && pools["Rimfolk_Pool_FaceBack"].Where(l => l.StartsWith("[ask")).All(l => l.Contains("{FRIEND}"))
          && pools["Rimfolk_Pool_FaceBack"].Where(l => l.StartsWith("[died")).All(l => l.Contains("{NAME}")), "greeted by name, the friend asked after by name, the dead named");
        var deaths = new List<string>();
        for (int i = 0; i < 9; i++) PeopleLateMath.KeepDeath(deaths, PeopleLateMath.DeathEntry(i, "N" + i, i % 2 == 0 ? "F" : null, 100 + i));
        PeopleLateMath.KeepDeath(deaths, PeopleLateMath.DeathEntry(8, "N8", "G", 999));
        C(deaths.Count == PeopleLateMath.MaxFaceDeaths && PeopleLateMath.ParseDeath(deaths.Last(), out int dfid, out string dname, out string dfriend, out int dtick) && dfid == 8 && dname == "N8" && dfriend == "F" && dtick == 108,
            "a face's death kept once, the newest few");
        string faces = code.First(f => f.Key.EndsWith("PeopleFaces.cs")).Value;
        string regs = code.First(f => f.Key.EndsWith(Path.Combine("Happenings", "Regulars.cs"))).Value;
        string helpers = code.First(f => f.Key.EndsWith("HappeningHelpers.cs")).Value;
        string inc = code.First(f => f.Key.EndsWith("IncidentWorker_Happening.cs")).Value;
        C(helpers.Contains("var face = PeopleFaces.Take(kind, faction, age, gender, lastName, child, kinOf);") && helpers.Contains("Regulars.Of(p) != null) return;"),
            "the person an event makes may be the known face; a regular or a face is never discarded or let go");
        C(inc.Contains("using (var offer = PeopleFaces.Casting(def, map))") && inc.Contains("offer.Off();") && inc.Contains("PeopleFaces.Came(face, ctx);"),
            "cast again without them when they didn't end up the visitor; greeted once the letter is sent");
        C(regs.Contains("r.kind == RegularMath.Face || !r.Alive") && regs.Contains("PeopleFaces.Died(r)") && regs.Contains("PeopleFaces.LineOf(r)") && regs.Contains("road.Count > RegularMath.RoadMax"),
            "a face never comes back by the road's own event, is named on the World page, and their death is told");
        C(code.First(f => f.Key.EndsWith("Workers_Visitors2.cs")).Value.Contains("r.kind != RegularMath.Face && r.Alive"), "the road regulars' life events leave the faces be");
        C(faces.Contains("Together.When(\"face|\" + r.id, friend, x, () => Greet(r, friend), PeopleLateMath.GreetHours, PeopleLateMath.GreetSeekHours)")
          && faces.Contains("CouncilGameComponent.GiveThought(friend, def, x)") && faces.Contains("Peoples.IsOurs(x.Faction)"),
            "the friend greets them when the two are together, walking over if need be, with a small good feeling; only the peoples' visitors become faces");
        C(code.First(f => f.Key.EndsWith(Path.Combine("Outsiders", "Outsiders.cs"))).Value.Contains("if (warmth > 0f) PeopleFaces.Talked(c, x);")
          && code.First(f => f.Key.EndsWith(Path.Combine("After", "PeopleAfter.cs"))).Value.Contains("PeopleFaces.Note(x, Ours(who) ? who : hc.a, true);"),
            "a warm answer, a talk at their work or a warm chat makes them a known face");
        C(keyed.ContainsKey("CC_Face_One") && keyed.ContainsKey("CC_Face_OneAlone") && keyed.ContainsKey("CC_Face_DiedTold") && keyed.ContainsKey("CC_Regular_Kind_face"), "the faces' words");
        C(defs.SelectMany(d => d.Elements("ThoughtDef")).Any(t => t.Element("defName")?.Value == "Rimfolk_Face_Back"), "the friend's small good feeling");

        // ================= Proposal 13: their gifts carried through life =================

        var gift = new PeopleLateMath.GiftCarried { kind = "orderLimb", group = PeopleLateMath.Body, colonist = 42, faction = 7, label = "peg|leg", said = "the peg leg",
            story = "a peg leg", def = "PegLeg", since = 1000 };
        var back = PeopleLateMath.ParseGift(PeopleLateMath.GiftEntry(gift));
        C(back != null && back.kind == "orderLimb" && back.group == PeopleLateMath.Body && back.colonist == 42 && back.faction == 7 && back.label == "peg/leg" && back.said == "the peg leg"
          && back.story == "a peg leg" && back.def == "PegLeg" && back.thing == -1 && back.since == 1000 && back.asked == -1 && back.state == PeopleLateMath.Carried,
            "a gift carried kept and read back (a bar in a name made safe)");
        // An entry of 0.452.0 (twelve parts, no how-lost) still reads; a beast lost then had died.
        string oldEntry = string.Join("|", PeopleLateMath.GiftEntry(new PeopleLateMath.GiftCarried { kind = "k", group = PeopleLateMath.Beast, colonist = 3, thing = 8, state = PeopleLateMath.LostUntold })
            .Split('|').Take(12));
        var oldGift = PeopleLateMath.ParseGift(oldEntry);
        var soldGift = PeopleLateMath.ParseGift(PeopleLateMath.GiftEntry(new PeopleLateMath.GiftCarried { kind = "k", group = PeopleLateMath.Beast, colonist = 3, thing = 8, state = PeopleLateMath.LostUntold, lost = PeopleLateMath.LostSold }));
        C(oldGift != null && oldGift.lost == null && PeopleLateMath.HowLost(oldGift) == PeopleLateMath.LostDied && soldGift?.lost == PeopleLateMath.LostSold
          && PeopleLateMath.HowLost(soldGift) == PeopleLateMath.LostSold && back.lost == null && PeopleLateMath.HowLost(back) == null,
            "how a beast was lost kept with it; an older entry reads as before (a lost beast had died); a part has no how");
        C(PeopleLateMath.BeastLoss(true, false, true, true) == null && PeopleLateMath.BeastLoss(true, true, true, true) == PeopleLateMath.LostDied
          && PeopleLateMath.BeastLoss(true, false, false, false) == PeopleLateMath.LostLetGo && PeopleLateMath.BeastLoss(true, false, true, false) == PeopleLateMath.LostLetGo
          && PeopleLateMath.BeastLoss(false, false, false, false) == PeopleLateMath.LostLetGo && PeopleLateMath.BeastLoss(true, true, false, false) == PeopleLateMath.LostDied,
            "a beast still the colony's and with it is kept; dead, it died; wild, another people's, left behind or gone from the world, it was let go");
        C(PeopleLateMath.LostTag(PeopleLateMath.Beast, true, PeopleLateMath.LostSold) == "lostBeastSold" && PeopleLateMath.LostTag(PeopleLateMath.Beast, false, PeopleLateMath.LostLetGo) == "lostOfBeastLetGo"
          && PeopleLateMath.LostTag(PeopleLateMath.Beast, true, PeopleLateMath.LostDied) == "lostBeast" && PeopleLateMath.LostTag(PeopleLateMath.Body, true, PeopleLateMath.LostSold) == "lost"
          && PeopleLateMath.LostToldKey(PeopleLateMath.Beast, PeopleLateMath.LostSold) == "CC_Carried_LostToldBeastSold" && PeopleLateMath.LostToldKey(PeopleLateMath.Tree, null) == "CC_Carried_LostTold"
          && PeopleLateMath.StoryLostKey(PeopleLateMath.Beast, PeopleLateMath.LostLetGo) == "CC_Carried_StoryLetGo" && PeopleLateMath.StoryLostKey(PeopleLateMath.Beast, PeopleLateMath.LostDied) == "CC_Carried_StoryDied"
          && PeopleLateMath.StoryLostKey(PeopleLateMath.Body, null) == "CC_Carried_StoryLost",
            "the line, the message and the Story tab say how the beast was lost: died, sold or let go");
        C(PeopleLateMath.DeathToTell(PeopleLateMath.DiedAway, true) && !PeopleLateMath.DeathToTell(PeopleLateMath.DiedAtColony, false)
          && PeopleLateMath.DeathToTell(PeopleLateMath.DiedUnknown, false) && !PeopleLateMath.DeathToTell(PeopleLateMath.DiedUnknown, true),
            "a known face's death told only when it was away; at the colony (even with the body gone) the colony saw it");
        C(PeopleLateMath.ParseGift("x|y") == null && PeopleLateMath.ParseGift(null) == null
          && PeopleLateMath.ParseGift(PeopleLateMath.GiftEntry(new PeopleLateMath.GiftCarried { kind = "k", group = "nothing", colonist = 1 })) == null, "a broken entry or an unknown group is not read");
        var carried = new List<string>();
        for (int i = 0; i < PeopleLateMath.MaxCarried + 5; i++)
            PeopleLateMath.KeepGift(carried, new PeopleLateMath.GiftCarried { kind = "k", group = PeopleLateMath.Beast, colonist = i, faction = 1, said = "s", story = "s", label = "l", thing = 100 + i });
        PeopleLateMath.KeepGift(carried, new PeopleLateMath.GiftCarried { kind = "k", group = PeopleLateMath.Beast, colonist = PeopleLateMath.MaxCarried + 4, faction = 2, said = "s", story = "s", label = "l", thing = 9 });
        C(carried.Count == PeopleLateMath.MaxCarried && PeopleLateMath.ParseGift(carried.Last()).faction == 2 && carried.Count(e => PeopleLateMath.ParseGift(e).colonist == PeopleLateMath.MaxCarried + 4) == 1,
            "a colonist's gift of each kind once, the newest kept");
        var put = PeopleLateMath.ParseGift(carried.Last());
        put.state = PeopleLateMath.LostTold;
        C(PeopleLateMath.PutGift(carried, put) && PeopleLateMath.ParseGift(carried.Last()).state == PeopleLateMath.LostTold
          && !PeopleLateMath.PutGift(carried, new PeopleLateMath.GiftCarried { kind = "other", colonist = 1 }), "a gift written back in its place, never one no longer kept");
        int day = PeopleLateMath.DayTicks;
        C(!PeopleLateMath.MayAsk(day, 0, -1) && PeopleLateMath.MayAsk(3 * day, 0, -1) && !PeopleLateMath.MayAsk(30 * day, 0, 3 * day) && PeopleLateMath.MayAsk(70 * day, 0, 3 * day),
            "asked at their next visit, not the one that gave it; then at most once a year");
        C(PeopleLateMath.AskTag(PeopleLateMath.Body) == "askBody" && PeopleLateMath.AskTag(PeopleLateMath.GeneOut) == "askGeneOut"
          && PeopleLateMath.AnswerTag(PeopleLateMath.Beast, 0.9f) == "beastGood" && PeopleLateMath.AnswerTag(PeopleLateMath.Tree, 0.5f) == "giftFair" && PeopleLateMath.AnswerTag(PeopleLateMath.Xeno, 0.1f) == "giftPoor"
          && PeopleLateMath.LostTag(PeopleLateMath.Beast, true) == "lostBeast" && PeopleLateMath.LostTag(PeopleLateMath.Body, false) == "lostOf", "the lines by what the gift is and the colonist's mood");
        C(PeopleLateMath.Losable(PeopleLateMath.Body, -1, "PegLeg") && PeopleLateMath.Losable(PeopleLateMath.Beast, 5, null) && PeopleLateMath.Losable(PeopleLateMath.Tree, 5, "Plant_TreeGauranlen")
          && !PeopleLateMath.Losable(PeopleLateMath.Tree, -1, null) && !PeopleLateMath.Losable(PeopleLateMath.GeneOut, -1, "x") && !PeopleLateMath.Losable(PeopleLateMath.Xeno, -1, "x"),
            "a part, a beast or a tree can be lost; genes and a healroot patch can't");
        var giftTags = PeopleLateMath.Groups.Select(PeopleLateMath.AskTag)
            .Concat(new[] { "giftGood", "giftFair", "giftPoor", "beastGood", "beastFair", "beastPoor", "lost", "lostBeast", "lostOf", "lostOfBeast",
                "lostBeastSold", "lostOfBeastSold", "lostBeastLetGo", "lostOfBeastLetGo" });
        foreach (var tag in giftTags)
            C(Tagged("Rimfolk_Pool_GiftCarried", tag), $"Rimfolk_Pool_GiftCarried has lines for [{tag}]");
        var giftLines = pools["Rimfolk_Pool_GiftCarried"];
        C(giftLines.All(l => l.StartsWith("[") && l.IndexOf(']') > 0) && giftLines.All(l => !l.Substring(l.IndexOf(']') + 1).TrimStart().StartsWith("{THING}")),
            "every line tagged, and none opens with the gift (it may start with \"the\")");
        C(giftLines.Where(l => l.StartsWith("[ask")).All(l => l.Contains("{FRIEND}")) && giftLines.Where(l => l.StartsWith("[lost")).All(l => l.Contains("{THING}") && l.Contains("{FRIEND}")),
            "the colonist asked by name; the lost gift and its colonist named");
        string carriedCode = code.First(f => f.Key.EndsWith("PeopleCarried.cs")).Value;
        foreach (var (file, call) in new[]
                 {
                     ("OrderLimb.cs", "PeopleCarried.Body(OrderLimb.GiftKind"), ("EnclaveBody.cs", "PeopleCarried.Body(EnclaveBody.GiftKind"), ("LastPart.cs", "PeopleCarried.Body(GiftKind"),
                     ("LatticeMechlink.cs", "PeopleCarried.Body(GiftKind"), ("LatticeLinked.cs", "PeopleCarried.Body(GiftKind"), ("HerdersBeast.cs", "PeopleCarried.Beast(GiftKind"),
                     ("MossSeed.cs", "PeopleCarried.Tree(GiftKind"), ("GeneTakenOut.cs", "PeopleCarried.GeneOut(GiftKind"), ("WholeXenogerm.cs", "PeopleCarried.Xeno(GiftKind")
                 })
            C(code.First(f => f.Key.EndsWith(Path.DirectorySeparatorChar + file)).Value.Contains(call), $"{file} keeps its gift as carried");
        C(carriedCode.Contains("Together.When(key, c, x, () => Ask(gift, c, x), AskHours, AskSeekHours)") && carriedCode.Contains("if (had != null && LostNow(g, had, out string how, () => everyone ??= PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead))")
          && carriedCode.Contains("Together.WhenInCompany(key, x, with => Lost(gift, c, x, false, with), AskHours)") && carriedCode.Contains("bool here = c.Spawned && c.Map == map;"),
            "asked with the two together, the colonist on the visitor's map; a loss heard of at their next visit, told to the colonist or whoever is beside them");
        C(carriedCode.Contains("[HarmonyPatch(typeof(Pawn), nameof(Pawn.PreTraded))]") && carriedCode.Contains("PeopleCarried.Sold(__instance);")
          && carriedCode.Contains("TradeSession.Active && TradeSession.giftMode") && carriedCode.Contains("g.lost = PeopleLateMath.LostSold;"),
            "a beast sold to a trader or a town noted as sold (a gift in the trade window's gift mode is not a sale)");
        C(faces.Contains("[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]") && faces.Contains("PeopleFaces.Dying(__instance);")
          && faces.Contains("PeopleLateMath.DeathToTell(r.diedWhere,") && code.First(f => f.Key.EndsWith(Path.DirectorySeparatorChar + "Regulars.cs")).Value.Contains("Scribe_Values.Look(ref diedWhere, \"diedWhere\");"),
            "where a known face died noted as they die, and saved");
        C(carriedCode.Contains("OutsiderTalk.Play(c, x, new List<(bool, string)>") && faces.Contains("OutsiderTalk.Play(friend, x, new List<(bool, string)>")
          && !carriedCode.Contains("Speech.Say(c, answer") && !carriedCode.Contains("Speech.Say(x, ask") && !faces.Contains("Speech.Say(friend, greet") && !faces.Contains("Speech.Say(x, ask"),
            "a question and its answer, a greeting and its question, said in turn (the second once the first is read), never both at once");
        string onlookCode = code.First(f => f.Key.EndsWith("PeopleOnlook.cs")).Value;
        C(onlookCode.Contains("stood >= w.wordAfter") && onlookCode.Contains("OutsiderTalkMath.LineGap(line.Length)") && PeopleOnlookMath.WordAfterTicks > 0
          && PeopleOnlookMath.WordAfterTicks < PeopleOnlookMath.HurtAfterTicks, "the worker's word only once the watcher's own line has been read");
        C(code.First(f => f.Key.EndsWith(Path.Combine("After", "PeopleAfter.cs"))).Value.Contains("PeopleCarried.Hourly(now);")
          && code.First(f => f.Key.EndsWith("ITab_Pawn_Story.cs")).Value.Contains("foreach (var gift in PeopleCarried.Of(p))"), "looked at each hour; shown in the Story tab");
        foreach (var key in new[] { "CC_Carried_BeastNamed", "CC_Carried_Patch", "CC_Carried_Gene", "CC_Carried_GeneOutTag", "CC_Carried_XenoTag", "CC_Carried_StoryLost", "CC_Carried_StoryDied",
                     "CC_Carried_StorySold", "CC_Carried_StoryLetGo", "CC_Carried_LostTold", "CC_Carried_LostToldBeast", "CC_Carried_LostToldBeastSold", "CC_Carried_LostToldBeastLetGo" }.Concat(PeopleLateMath.Groups.Select(gr => "CC_Carried_Story_" + gr)))
            C(keyed.ContainsKey(key), $"the gifts' words: {key}");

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
