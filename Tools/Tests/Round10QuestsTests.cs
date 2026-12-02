using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 10's quests at home and storylines (docs/content-round-10-quests.md): six single quests (an old fighter's
/// weapon mended, a shelter on their road, a seam in the colony's rock, a dish their old one remembers, a firebreak in the dry
/// months, their road cleared of snow) and two storylines (S13, the master's last work; S14, the deserter). Their rules, each
/// path of the storylines to an ending, the defs and words, what happens on the map (the game's own work, learning, ore,
/// cutting, snow-clearing, caravan, eating, joining), the review's rules kept (no part open for good, nothing waiting on a
/// pack, never a colonist taken from what the player set them to), Quiet Wonders first, plain words, the dev actions.
/// </summary>
public static class Round10QuestsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round 10 quests: " + what);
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
        List<string> Lis(XElement e, string name) => e?.Element(name)?.Elements("li").Select(x => x.Value).ToList() ?? new List<string>();
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        float F(string s) => s == null ? 0f : float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        string Strip(string t) => Regex.Replace(t ?? "", @"^\[[^\]]*\]\s*", "");
        bool Plain(string t) => !Strip(t).Contains('—') && !Strip(t).Contains('!');
        bool OneSentence(string t)
        {
            string b = Strip(t);
            return Regex.Matches(b, @"[.?]").Count == 1 && (b.EndsWith(".") || b.EndsWith("?"));
        }

        // ================= The quests' rules =================

        C(R10QMath.Kinds.Length == 6 && R10QMath.Kinds.Distinct().Count() == 6 && R10QMath.Kinds.All(k => k.StartsWith("r10q")), "six kinds of their own");
        C(R10QMath.BaseChance == HomeQuestsMath.BaseChance && R10QMath.RestDays == HomeQuestsMath.RestDays, "each a small share of the missions' one draw, the quests at home's own, not again for a season");
        C(R10QMath.Reward(R10QQuest.Mend, 0, false, 1f, 0f) == 110 && R10QMath.Reward(R10QQuest.Mend, 3, false, 1f, 1f) == 310 && R10QMath.Reward(R10QQuest.Seam, 1, false, 1f, 0.5f) == 0,
            "the pay by the asking people's age, as the quests at home have it; the seam pays in ore");
        C(R10QMath.Reward(R10QQuest.Shelter, 1, false, 5f, 1f) == R10QMath.Reward(R10QQuest.Shelter, 1, false, 2f, 1f) && R10QMath.Reward(R10QQuest.Dish, 1, false, 0f, 0f) >= 30,
            "the colony's wealth counts between 0.6 and 2, thirty at least");
        foreach (R10QQuest q in Enum.GetValues(typeof(R10QQuest)))
        {
            var days = Enumerable.Range(0, 100).Select(i => R10QMath.Days(q, i / 100f)).ToList();
            C(days.Min() >= 3 && days.Max() <= 9 && R10QMath.Goodwill(q) > 0 && R10QMath.Penalty(q) > 0, q + ": three to nine days, goodwill won and lost");
        }
        C(R10QMath.Worn(0f) == R10QMath.WornMin && Math.Abs(R10QMath.Worn(1f) - R10QMath.WornMax) < 0.0001f && R10QMath.WornMax < 0.5f, "the weapon comes in worn below half");
        C(Math.Abs(R10QMath.MendProgress(0.3f, 0.65f) - 0.5f) < 0.001f && R10QMath.MendProgress(0.3f, 1f) == 1f && R10QMath.MendProgress(1f, 1f) == 1f && R10QMath.MendProgress(0.4f, 0.4f) == 0f,
            "the mending counted from where it came in");
        C(R10QMath.MendOutcome(true, 1f, false) == MendEnd.Lost && R10QMath.MendOutcome(false, 1f, false) == MendEnd.Mended && R10QMath.MendOutcome(false, 0.4f, false) == MendEnd.Mending
          && R10QMath.MendOutcome(false, 0.5f, true) == MendEnd.Half && R10QMath.MendOutcome(false, 0.49f, true) == MendEnd.Unmended, "gone, whole, half or less when the days are up");
        C(R10QMath.MendPay(200, MendEnd.Mended) == 200 && R10QMath.MendPay(210, MendEnd.Half) == 110 && R10QMath.MendPay(200, MendEnd.Unmended) == 0, "all of it, half, or nothing");
        C(Math.Abs(R10QMath.MendPerTick(1f) * R10QMath.MendTicksWhole - 1f) < 0.0001f && R10QMath.MendPerTick(5f) == 2f / R10QMath.MendTicksWhole && R10QMath.MendPerTick(0f) == 1f / R10QMath.MendTicksWhole,
            "a whole weapon's mending in so many ticks, faster at a better bench, within reason");
        C((1f - R10QMath.WornMax) * R10QMath.MendTicksWhole >= 2500 * 1.9f && (1f - R10QMath.WornMin) * R10QMath.MendTicksWhole <= 2500 * 3f, "a worn weapon takes two to three hours at an ordinary bench");
        C(R10QMath.ShelterReady(true, 6, true, true) && !R10QMath.ShelterReady(false, 9, true, true) && !R10QMath.ShelterReady(true, 5, true, true) && !R10QMath.ShelterReady(true, 9, false, true)
          && !R10QMath.ShelterReady(true, 9, true, false), "a shelter: walled and roofed, six cells, a door, somewhere to sleep");
        C(R10QMath.SeamCells(600f, 40, 1.9f) == 8 && R10QMath.SeamCells(600f, 35, 10f) == 3 && R10QMath.SeamCells(99999f, 1, 1f) == 12, "three to twelve cells of ore, by its worth");
        C(R10QMath.SeamShare(8, 40) == 120 && R10QMath.SeamShare(0, 40) == 1 && R10QMath.SeamShare(8, 40) * 2 < 8 * 40, "their share half of an ordinary miner's yield, so the colony keeps more than half");
        C(R10QMath.SeamOutcome(120, 120, false) == SeamEnd.All && R10QMath.SeamOutcome(60, 120, true) == SeamEnd.Part && R10QMath.SeamOutcome(59, 120, true) == SeamEnd.None
          && R10QMath.SeamOutcome(10, 120, false) == SeamEnd.Digging && R10QMath.SeamOutcome(0, 120, true) == SeamEnd.None, "their share all there, half, or too little");
        C(R10QMath.DishPay(200, 9) == 200 && R10QMath.DishPay(200, 10) == 250 && R10QMath.DishFineCook == 10 && R10QMath.DishIngredients >= 10, "a quarter more from one of the colony's best cooks");
        C(R10QMath.DryMonths(true, false, false) && R10QMath.DryMonths(false, true, false) && R10QMath.DryMonths(false, false, true) && !R10QMath.DryMonths(false, false, false),
            "the dry months: summer, a dry season or a drought year");
        C(R10QMath.ClearOutcome(10, 100, false) == ClearEnd.Cleared && R10QMath.ClearOutcome(11, 100, false) == ClearEnd.Working && R10QMath.ClearOutcome(50, 100, true) == ClearEnd.Half
          && R10QMath.ClearOutcome(51, 100, true) == ClearEnd.Not && R10QMath.ClearOutcome(5, 0, false) == ClearEnd.Cleared, "nine in ten clear, half, or less");
        C(R10QMath.Snowed(5, 10) && !R10QMath.Snowed(4, 10) && !R10QMath.Snowed(0, 0) && R10QMath.DeepSnow > R10QMath.ClearSnow, "half the road under deep snow to ask");

        // ================= The storylines' rules =================

        C(StorylineMath.Kinds.Contains(MasterFlow.Key) && StorylineMath.Kinds.Contains(DeserterFlow.Key) && StorylineFlows.Of("master").Number == 13 && StorylineFlows.Of("deserter").Number == 14,
            "S13 and S14, found by the frame");
        foreach (var k in new[] { MasterFlow.Key, DeserterFlow.Key })
        {
            C(StorylineMath.Parts(k).Length >= 3, k + ": three parts or more");
            var reached = new HashSet<string>();
            foreach (var part in StorylineMath.Parts(k))
                foreach (var o in StorylineMath.Outcomes(k, part).Concat(new[] { StorylineMath.Declined, StorylineMath.Ended }))
                {
                    var s = StorylineMath.Next(k, part, o, 1, 0.5f);
                    if (s.ending != null) reached.Add(s.ending);
                }
            reached.Add(StorylineMath.Gone);
            reached.Add(StorylineMath.Faded);
            C(StorylineMath.Endings(k).All(reached.Contains), k + ": every ending can be reached (" + string.Join(", ", StorylineMath.Endings(k).Where(e => !reached.Contains(e))) + ")");
            C(StorylineMath.Next(k, StorylineMath.FirstPart(k), StorylineMath.Declined, 1, 0.5f).ending == "declined", k + ": the colony doing nothing ends it with a word");
        }
        // The master: taught or watched, the test; alone, home; the test good or fine, a season later the last visit.
        C(StorylineMath.Next("master", "stay", "taught", 1, 0.5f).part == "test" && StorylineMath.Next("master", "stay", "watched", 1, 0.5f).part == "test"
          && StorylineMath.Next("master", "stay", "alone", 1, 0.5f).ending == "parted" && StorylineMath.Next("master", "stay", "harmed", 1, 0.5f).ending == "harmed",
            "the master: someone learned, the test; nobody, home; harmed, it ends");
        var leg = StorylineMath.Next("master", "test", "fine", 1, 0.5f);
        C(leg.part == "legacy" && leg.quiet && leg.flag == "fine" && StorylineMath.Next("master", "test", "none", 1, 0.5f).ending == "parted"
          && StorylineMath.Next("master", "legacy", "heir", 1, 0.5f).ending == "heir" && StorylineMath.Next("master", "legacy", StorylineMath.Declined, 1, 0.5f).ending == "refused",
            "a piece seen, a season later the last visit; the heir, or turned away");
        C(MasterFlow.Teaching(6f) == "taught" && MasterFlow.Teaching(2f) == "watched" && MasterFlow.Teaching(1.9f) == "alone", "six hours to learn a good deal, two to have watched");
        C(MasterFlow.TestOutcome(4) == "fine" && MasterFlow.TestOutcome(3) == "good" && MasterFlow.TestOutcome(2) == "none" && MasterFlow.TestPay(400f, true) == 500 && MasterFlow.TestPay(400f, false) == 400,
            "excellent or better fine, good good; paid its worth, a quarter more for a fine one");
        // The deserter: handed over, found, refused, hidden, pardoned.
        C(StorylineMath.Next("deserter", "hide", "handed", 1, 0.5f).ending == "handedover" && StorylineMath.Next("deserter", "hide", "found", 1, 0.5f).ending == "taken"
          && StorylineMath.Next("deserter", "hide", "refused", 1, 0.5f).ending == "taken" && StorylineMath.Next("deserter", "hide", "hidden", 1, 0.5f).part == "fine"
          && StorylineMath.Next("deserter", "hide", "pardoned", 1, 0.5f).part == "oath", "handed over, found, refused, hidden or pardoned: each its own way on");
        C(StorylineMath.Next("deserter", "fine", "paid", 1, 0.5f).part == "oath" && StorylineMath.Next("deserter", "fine", "unpaid", 1, 0.5f).ending == "grudge"
          && StorylineMath.Next("deserter", "fine", StorylineMath.Declined, 1, 0.5f).ending == "grudge" && StorylineMath.Next("deserter", "oath", "joined", 1, 0.5f).ending == "joined"
          && StorylineMath.Next("deserter", "oath", StorylineMath.Declined, 1, 0.5f).ending == "wentaway", "the fine paid, the deserter back to join; refused, a grudge");
        C(DeserterFlow.FoundChance(0) == 0.55f && DeserterFlow.FoundChance(20) == 0.15f && DeserterFlow.FoundChance(10) < DeserterFlow.FoundChance(5), "a better speaker, less often found");
        C(DeserterFlow.PardonChance(20, 100) == 0.85f && DeserterFlow.PardonChance(0, -100) == 0.1f && DeserterFlow.PardonChance(10, 50) > DeserterFlow.PardonChance(10, 0),
            "a pardon likelier with a better speaker and better terms, never certain");
        C(DeserterFlow.Fine(200) == 300 && DeserterFlow.Fine(0) == 50 && DeserterFlow.Searchers(0f) == 2 && DeserterFlow.Searchers(0.99f) == 3, "the fine half as much again as the reward; two or three searchers");
        C(DeserterFlow.SearchersMaxDays < DeserterFlow.StayMinDays, "the searchers come while the deserter is still there");
        StorylineTests.PlayOut(C, "master", new[] { ("stay", "taught", 4f), ("test", "fine", 9f), ("legacy", "heir", 2f) }, "heir", 0.5f, 25f, 45f);
        StorylineTests.PlayOut(C, "master", new[] { ("stay", "alone", 4f) }, "parted", 0.5f, 4f, 8f);
        StorylineTests.PlayOut(C, "deserter", new[] { ("hide", "hidden", 4f), ("fine", "paid", 5f), ("oath", "joined", 1f) }, "joined", 0.5f, 12f, 26f);
        StorylineTests.PlayOut(C, "deserter", new[] { ("hide", "pardoned", 4f), ("oath", "joined", 1f) }, "joined", 0.5f, 7f, 14f);
        StorylineTests.PlayOut(C, "deserter", new[] { ("hide", "handed", 2f) }, "handedover", 0.5f, 1f, 4f);

        // ================= The quests' defs =================

        var file = XDocument.Load(Path.Combine(root, "Defs", "MissionDefs", "Rimfolk_Round10_Quests.xml"));
        var quests = file.Root!.Elements("IncidentDef").ToList();
        C(quests.Count == 6, $"six quests ({quests.Count})");
        string w1 = Code("Missions/Workers_MissionR10Q.cs"), w2 = Code("Missions/Workers_MissionR10Q2.cs"), shared = Code("Missions/R10QQuests.cs");
        string workers = w1 + w2;
        var outcomesOf = new Dictionary<string, (string[] done, string[] fail)>
        {
            ["HappeningWorker_MissionR10QMend"] = (new[] { "mended", "half" }, new[] { "unmended", "lost", "ended" }),
            ["HappeningWorker_MissionR10QShelter"] = (new[] { "built" }, new[] { "unbuilt", "ended" }),
            ["HappeningWorker_MissionR10QSeam"] = (new[] { "dug", "part" }, new[] { "undug", "ended" }),
            ["HappeningWorker_MissionR10QDish"] = (new[] { "eaten", "savoured", "sent" }, new[] { "unmade", "spoiled", "ended" }),
            ["HappeningWorker_MissionR10QFirebreak"] = (new[] { "cleared", "half" }, new[] { "uncut", "ended" }),
            ["HappeningWorker_MissionR10QSnowRoad"] = (new[] { "cleared", "paid", "half" }, new[] { "snowed", "ended" }),
        };
        var withReady = new[] { "HappeningWorker_MissionR10QMend", "HappeningWorker_MissionR10QShelter", "HappeningWorker_MissionR10QSeam", "HappeningWorker_MissionR10QDish" };
        var ages = new[] { "tribal", "medieval", "industrial", "spacer" };
        foreach (var d in quests)
        {
            string name = (string)d.Element("defName");
            string worker = ((string)d.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(outcomesOf.ContainsKey(worker) && workers.Contains("class " + worker + " : HappeningWorker_Mission"), $"{name}: its worker ({worker})");
            C(F((string)d.Element("baseChance")) == R10QMath.BaseChance && int.Parse((string)d.Element("minRefireDays")) == R10QMath.RestDays, $"{name}: a small share of the draw, not again for a season");
            C(shared.Contains("\"" + name + "\""), $"{name}: dev mode can offer it");
            var ext = d.Descendants("li").First(x => Cls(x) == "HappeningExtension");
            var who = d.Descendants("li").FirstOrDefault(x => Cls(x) == "MissionPeople");
            C(who != null && PeoplesMath.IsCalling((string)who.Element("prefers")) && who.Element("only") == null, $"{name}: any people at peace may ask, one of a fitting calling likelier");
            var text = d.Descendants("li").First(x => Cls(x) == "MissionText");
            var texts = Lis(ext, "texts");
            foreach (var age in ages)
            {
                bool lowtech = age == "tribal" || age == "medieval";
                C(texts.Any(t => Regex.IsMatch(t, @"^\[[^\]]*their:" + age + @"\b") || Regex.IsMatch(t, @"^\[[^\]]*their:" + (lowtech ? "lowtech" : "hightech") + @"\b")),
                    $"{name}: asked in a {age} people's own form");
            }
            C(texts.Any(t => Regex.IsMatch(t, @"^\[[^\]]*their:empire")) && texts.Where(t => Regex.IsMatch(t, @"^\[[^\]]*their:(spacer|hightech)")).All(t => t.Contains("!their:empire")),
                $"{name}: the Empire asks in its own way, and a spacer people's words are never the Empire's");
            var options = ext.Element("options")!.Elements("li").ToList();
            C(options.Count == 2 && (string)ext.Element("defaultOption") == "1", $"{name}: taken on or declined, declined unanswered");
            var terms = Lis(text, "terms");
            C(terms.Count > 0 && terms.All(t => t.Contains("{ITEM}") && t.Contains("{DAYS}") && Regex.IsMatch(t, @"\{FACTION\} will (think less|hold it|be disappointed)")
                                             && t.IndexOf("{ITEM}", StringComparison.Ordinal) < Regex.Match(t, @"\{FACTION\} will (think less|hold it|be disappointed)").Index),
                $"{name}: its terms say by when, what the colony gets, then what failing costs");
            var all = texts.Concat(terms).Concat(Lis(text, "accepted")).Concat(Lis(text, "ready")).Concat(Lis(text, "done")).Concat(Lis(text, "fail")).Concat(Lis(text, "cancelled"))
                .Concat(Lis(text, "reminder")).Concat(Lis(ext, "titles")).Concat(Lis(text, "doneTitles")).Concat(Lis(text, "failTitles"))
                .Concat(options.Select(o => (string)o.Element("outcome") ?? "")).Concat(options.Select(o => (string)o.Element("label") ?? "")).ToList();
            C(all.All(Plain), $"{name}: plain prose, no em dashes or exclamation marks");
            C(Lis(text, "accepted").Concat(Lis(text, "done")).Concat(Lis(text, "fail")).Concat(Lis(text, "cancelled")).Concat(Lis(text, "reminder")).Concat(Lis(text, "ready")).Concat(texts)
                .All(t => !t.Contains("{DAYS}")), $"{name}: no countdown outside the terms (the Quests tab shows the time)");
            var ends = Lis(text, "done").Concat(Lis(text, "fail")).ToList();
            var (done, fail) = outcomesOf.GetValueOrDefault(worker, (Array.Empty<string>(), Array.Empty<string>()));
            string code = Regex.Match(workers, @"class " + worker + @" [\s\S]*?(?=\n    // =====|\z)").Value;
            foreach (var o in done.Concat(fail))
            {
                C(ends.Any(t => t.StartsWith("[" + o + "]")), $"{name}: words for how it ended ({o})");
                C(code.Contains("\"" + o + "\""), $"{name}: the code ends it as {o}");
            }
            foreach (var o in done) C(Lis(text, "done").Where(t => t.StartsWith("[" + o + "]")).All(t => t.Contains("{ITEM}")), $"{name}: a done ending says what was paid ({o})");
            C(Lis(text, "cancelled").Count > 0 && Lis(text, "accepted").Count > 0 && Lis(text, "reminder").Count > 0 && (Lis(text, "ready").Count > 0 || !withReady.Contains(worker)),
                $"{name}: its taking on, its reminder, its moment on the map and its calling off");
            C(code.Contains("now >= m.deadline") || code.Contains("now < m.deadline"), $"{name}: it ends when its days are up, never open for good");
        }
        var kindsElsewhere = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).SelectMany(f => XDocument.Load(f).Descendants("kind")).Select(k => k.Value).ToList();
        C(!R10QMath.Kinds.Intersect(kindsElsewhere).Any(), "no mission elsewhere goes by one of their kinds");
        var allNames = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories)
            .SelectMany(f => XDocument.Load(f).Root!.Elements()).Select(d => (string)d.Element("defName")).Where(x => x != null).ToList();
        C(quests.All(d => allNames.Count(x => x == (string)d.Element("defName")) == 1), "every def name its own");

        // ================= What happens on the map =================

        C(!Regex.IsMatch(workers + shared, @"CaravansAt|MissionJourney|FormCaravan|CaravanMaker|SiteMaker"), "every quest plays out on the colony's own map");
        C(!Regex.IsMatch(workers + shared, @"\bTakeDamage\(|Harm\.Injure|LordJob_AssaultColony|Raids\.Send"), "nothing in the quests hurts anyone");
        // The weapon: the game's own work at a bench that makes weapons, its condition back as the work goes on, the game's learning.
        C(shared.Contains("w.HitPoints = Mathf.Min(w.MaxHitPoints, w.HitPoints + add);") && shared.Contains("pawn.skills?.Learn(SkillDefOf.Crafting, R10QMath.MendXpPerTick * delta);")
          && shared.Contains("p => p.IsWeapon") && shared.Contains("b.CurrentlyUsableForBills()"), "the weapon mended at a bench that makes weapons, worked, with the game's own learning");
        C(shared.Contains("ThingRoles.From(ThingRole.Blade, f, map, 0, Fits)") && shared.Contains("ThingRoles.From(ThingRole.Feast, f, map, 0,"), "the weapon and the dish from every enabled mod, by the asking people's ways");
        C(w1.Contains("private static void Unstick(Thing w)") && w1.Contains("Pawn_InventoryTracker inv") && w1.Contains("w.SetForbidden(true, false);"),
            "the weapon kept aside and never left in someone's hands or pack");
        C(w1.Contains("Couriers.CollectThings(map, new List<Thing> { w }, m.faction,") && w1.Contains("else if (now - m.lastLook > GenDate.TicksPerDay * 3 / 2) Done(m, map, true);"),
            "their people come for it, and it never waits on them for good");
        // The shelter: a real room of the colony's in the marked ground.
        C(w1.Contains("room.OpenRoofCount == 0 && !room.UsesOutdoorTemperature") && w1.Contains("t is Building_Door") && w1.Contains("room.ContainedBeds.Any()") && w1.Contains("room.Cells.All(rect.Contains)"),
            "the shelter is a room the colony built inside the marked ground: roofed, a door, a bed");
        C(w1.Contains("HomeQuests2.PayInPerson(m, map, here ? x : null, m.reward);") && w1.Contains("R10Q.Say(x, \"Rimfolk_Pool_R10Q_ShelterLooked\");"), "their surveyor walks through it and pays in person");
        // The seam: the game's own ore in the colony's rock, marked for its miners; their share taken from the stores.
        C(shared.Contains("d.building.isResourceRock && d.building.mineableThing != null") && shared.Contains("DesignationDefOf.Mine") && shared.Contains("GenSpawn.Spawn(ThingMaker.MakeThing(ore), c, map)"),
            "the seam is the game's own ore of any kind the loaded mods scatter in rock, marked for mining");
        C(shared.Contains("if (placed.Count <= 3 && !QWSweep.Stone(map, c, ore, 2, 0.5f)) FleckMaker.ThrowDustPuff("), "the rock opening on the seam: Quiet Wonders' chips, the game's dust kept");
        C(w1.Contains("StorylineRound3.Collect(map, m.faction, g.what, take, 0);"), "their carts take their share from the stores");
        // The dish: cooked at the colony's stove from its own raw food, eaten at the colony by the old one.
        C(shared.Contains("pawn.skills?.Learn(SkillDefOf.Cooking, R10QMath.DishXpPerTick * delta);") && w2.Contains("Missions.Take(map, \"rawfood\", R10QMath.DishIngredients)")
          && w2.Contains("Hosting.Eat(x, dish, m)") && w2.Contains("dish.SetForbidden(true, false);"), "the dish cooked from the colony's stores, kept aside, eaten by the old one at the colony");
        // The firebreak: the game's own cutting, never the colony's crops or an anima tree.
        C(w2.Contains("DesignationDefOf.CutPlant") && w2.Contains("is Zone_Growing") && w2.Contains("allowAutoCut") && w2.Contains("NewcomerBook.Of(map)?.tree != p"),
            "the strip's plants marked for the colony's cutters, never a crop in a growing zone, an anima tree or the tree not of this land");
        C(w2.Contains("LandClimate.SeasonNow(map).kind == SeasonKind.Dry") && w2.Contains("LandClimate.YearNow(map).kind == YearKind.Drought"), "the dry months read from the land's climate");
        C(w2.Contains("map.designationManager.RemoveDesignation(d)"), "over, what is left is no longer marked for cutting");
        // The road under snow: the game's own snow clearing, and their caravan along it.
        C(w2.Contains("map.areaManager.SnowOrSandClear") && w2.Contains("map.snowGrid.GetDepth(c)") && w2.Contains("IncidentDefOf.TraderCaravanArrival") && w2.Contains("parms.spawnCenter = RoadEnd(map, cells);"),
            "the road in the colony's own snow-clearing area, and their caravan comes along it to trade");
        // The colony's people only through their work: never one taken from what they were set to.
        foreach (var (job, giver, type) in new[] { ("Rimfolk_R10Q_Mend", "WorkGiver_R10QMend", "Smithing"), ("Rimfolk_R10Q_Cook", "WorkGiver_R10QCook", "Cooking"), ("Rimfolk_R10Q_Watch", "WorkGiver_R10QWatch", "Art") })
        {
            var misc = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_Round10_Quests_Jobs.xml")).Root!;
            var wg = misc.Elements("WorkGiverDef").FirstOrDefault(e => ((string)e.Element("giverClass") ?? "").EndsWith(giver));
            C(wg != null && (string)wg.Element("workType") == type && misc.Elements("JobDef").Any(e => (string)e.Element("defName") == job) && shared.Contains("public static JobDef " + job + ";"),
                $"{job}: the colony's {type.ToLowerInvariant()} work, its job and giver");
        }
        C(!Regex.IsMatch(workers, @"\.jobs\.(StartJob|TryTakeOrderedJob)\("), "no quest gives one of the colony's people a job of its own: only their work does");

        // ================= The storylines on the map =================

        string master = Code("Storylines/StorylineMaster.cs"), deserter = Code("Storylines/StorylineDeserter.cs");
        C(master.Contains("class R10QMasterRules : StorylineRules") && deserter.Contains("class R10QDeserterRules : StorylineRules"), "each its rules, found by its kind");
        C(master.Contains("pawn.skills?.Learn(SkillDefOf.Artistic") || shared.Contains("pawn.skills?.Learn(SkillDefOf.Artistic, MasterFlow.WatchXpPerTick * delta);"), "the colony's carvers learn beside the master, the game's own way");
        C(master.Contains("SetQuality(masterwork ? QualityCategory.Masterwork : QualityCategory.Excellent, ArtGenerationContext.Outsider)") && master.Contains("JustCreatedBy(master)")
          && master.Contains("MinifyUtility.MakeMinified(t)"), "the master's piece is a real work of art, the master's name on it, packed to carry");
        C(master.Contains("Couriers.CollectThings(map, new List<Thing> { piece }, s.giver, null)") && master.Contains("Couriers.Make(ThingDefOf.Silver, m.reward)"),
            "sent to their hall, their people carry it off; the pupil's piece is bought at its worth");
        C(master.Contains("By(inner?.TryGetComp<CompArt>(), pupil)") && master.Contains("MasterFlow.TestOutcome((int)q)"), "the pupil's piece is one with the pupil's name on it, judged by its quality");
        C(master.Contains("pupil.skills?.Learn(SkillDefOf.Artistic, HeirXp, true);") && master.Contains("Together.When("), "the master's last evening with the pupil happens when the two sit together");
        C(master.Contains("R10QDefOf.Rimfolk_R10Q_Carve") && master.Contains("if (!Hosting.Free(p)"), "the master carves only when free as the colony's guest");
        C(!Regex.IsMatch(master + deserter, @"\.Kill\(|TakeDamage\(|Harm\.Injure|LordJob_AssaultColony|Raids\.Send"), "nobody is hurt or killed in either storyline: no fight, so nothing for the harm budget");
        C(deserter.Contains("Rand.Chance(DeserterFlow.FoundChance(Social(m.a)))") && deserter.Contains("Rand.Chance(DeserterFlow.PardonChance(Social(speaker), goodwill))"),
            "found or pardoned at the chances the rules give");
        C(deserter.Contains("Together.When(\"r10q-deserter-\" + id, speaker, officer,") && deserter.Contains("s.Set(\"nospeaker\");"),
            "the plea is made when the speaker walks over to the officer in their free time; nobody coming, the officer takes their own");
        C(deserter.Contains("new LordJob_VisitOnErrand(s.giver, CampSite.ColonyCenter(map)") && deserter.Contains("Arrivals.SendAway(all)"), "the searchers walk round the colony, and leave with or without the deserter");
        C(deserter.Contains("Arrivals.Join(x, map, PeoplesD.GateSpot(map))") && deserter.Contains("StorylineRound3.Collect(map, s.giver, g.what, g.count, 0);"), "joined at the gate; the fine taken from the stores");
        C(deserter.Contains("HomeQuests2.PayInPerson(m, map, officer, s.amount);"), "handed over, the officer pays where they stand");
        C(deserter.Contains("speaker?.skills?.Learn(SkillDefOf.Social, DeserterFlow.PleaXp, true);") && DeserterFlow.PleaXp > 0f, "the speaker sent for their way with words learns from the talk");

        // ================= The storylines' defs and words =================

        var sdoc = XDocument.Load(Path.Combine(root, "Defs", "MissionDefs", "Rimfolk_Round10_Storylines.xml"));
        var sdefs = sdoc.Root!.Elements("IncidentDef").ToList();
        XElement Ext(XElement d, string cls) => d.Element("modExtensions")?.Elements("li").FirstOrDefault(li => Cls(li) == cls);
        void Card(string name, string story, string[] choices, string def)
        {
            var d = sdefs.FirstOrDefault(i => (string)i.Element("defName") == name);
            C(d != null && (string)Ext(d, "StorylineCard")?.Element("story") == story && (string)d.Element("baseChance") == "0" && (string)Ext(d, "HappeningExtension")?.Element("defaultOption") == def,
                name + ": a card of its storyline, never drawn on its own, answer " + def + " if none is given");
            var got = d?.Descendants("choice").Select(c => c.Value).ToList() ?? new List<string>();
            C(got.SequenceEqual(choices), name + ": its answers as the code reads them (" + string.Join(", ", got) + ")");
        }
        Card("Rimfolk_R10Q_MasterGift", "master", new[] { "keep", "send" }, "0");
        Card("Rimfolk_R10Q_DeserterSearchers", "deserter", new[] { "hand", "hide", "speak" }, "0");
        C(master.Contains("Card = \"Rimfolk_R10Q_MasterGift\"") && master.Contains("if (option == 1 && piece != null") && deserter.Contains("Card = \"Rimfolk_R10Q_DeserterSearchers\"")
          && deserter.Contains("case 1:") && deserter.Contains("case 2:"), "the code asks the cards by name and reads their answers by index");
        foreach (var (kind, code) in new[] { ("master", master), ("deserter", deserter) })
        {
            C(Regex.Matches(code, @"IStorylineDebugNow").Count >= 3, kind + ": every part's moment can be brought on now (dev mode)");
            foreach (var d in sdefs.Where(x => (string)Ext(x, "StorylinePart")?.Element("story") == kind))
            {
                string name = (string)d.Element("defName");
                var worker = ((string)d.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
                C(worker.StartsWith("HappeningWorker_R10Q") && code.Contains("class " + worker + " : "), name + ": its worker, round 10's own");
                var tags = Ext(d, "HappeningExtension")?.Element("lines")?.Elements("li").Select(l => Regex.Match(l.Value, @"^\[([^\]]*)\]").Groups[1].Value).ToList() ?? new List<string>();
                var body = Regex.Match(code, @"class " + worker + @" [\s\S]*?(?=\n    // =====|\z)").Value;
                foreach (Match said in Regex.Matches(body, @"Say\([^;]*?, m, ""(\w+)""\)"))
                    C(tags.Contains(said.Groups[1].Value), name + ": the line it says (" + said.Groups[1].Value + ") is on its own event");
                foreach (Match said in Regex.Matches(body, @"Say\([^;]*?\? ""(\w+)"" : ""(\w+)""\)"))
                    C(tags.Contains(said.Groups[1].Value) && tags.Contains(said.Groups[2].Value), name + ": the lines it says (" + said.Groups[1].Value + ", " + said.Groups[2].Value + ") are on its own event");
            }
        }
        var swords = sdoc.Descendants().Where(e => !e.HasElements).Select(e => Regex.Replace(e.Value, @"\[[^\]]*\]", "")).ToList();
        swords.AddRange(XDocument.Load(Path.Combine(root, "Defs", "StorylineDefs", "Rimfolk_Round10_Storylines.xml")).Descendants().Where(e => !e.HasElements).Select(e => Regex.Replace(e.Value, @"\[[^\]]*\]", "")));
        C(swords.Count > 100 && swords.All(w => !w.Contains('—') && !w.Contains('!')), "the storylines' words: no em dashes or exclamation marks");
        C(swords.All(w => !Regex.IsMatch(w, @"\bgods?\b|\bgoddess\b|favour", RegexOptions.IgnoreCase)), "nothing of the gods in either storyline");
        C(sdoc.Descendants("lines").SelectMany(l => l.Elements("li")).All(l => OneSentence(l.Value)), "every line said aloud one sentence");

        // ================= Words and lines =================

        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round10_Quests.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        string allCode = workers + shared + master + deserter;
        foreach (Match k in Regex.Matches(allCode, "\"(CC_R10Q_[A-Za-z0-9_]*[A-Za-z0-9])\""))
            C(keyed.ContainsKey(k.Groups[1].Value), $"{k.Groups[1].Value} is in the words");
        foreach (var pre in new[] { "CC_R10Q_Shelter_Word_", "CC_R10Q_Master_Block_", "CC_R10Q_Deserter_Force_" })
            foreach (var a in ages.Concat(new[] { "empire" }))
                C(keyed.ContainsKey(pre + a), $"{pre}{a}: every age's word, and the Empire's");
        C(keyed.Keys.All(k => k.StartsWith("CC_R10Q_")) && keyed.Values.All(v => Plain(v)), "the messages in plain words, all of them round 10's own keys");
        var pools = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Round10_Quests_Lines.xml")).Root!;
        C(pools.Descendants("li").All(l => OneSentence(l.Value) && Plain(l.Value)), "every line over a head one plain sentence");
        foreach (Match p in Regex.Matches(allCode, "\"(Rimfolk_Pool_R10Q_[A-Za-z]+)\""))
            C(pools.Elements().Any(e => (string)e.Element("defName") == p.Groups[1].Value), $"{p.Groups[1].Value} has its lines");
        C(pools.Elements().Where(e => ((string)e.Element("defName")).StartsWith("Rimfolk_Pool_R10Q_")).All(e => e.Descendants("li").All(l => !l.Value.Contains("{OTHER"))),
            "said to nobody in particular, so they name nobody");

        // ================= Quiet Wonders first =================

        var generic = new Regex(@"FleckMaker\.(ThrowDustPuff|ThrowDustPuffThick|ThrowMicroSparks|ThrowSmoke|WaterSplash|ThrowAirPuffUp|ThrowFireGlow|ThrowHeatGlow)\b");
        foreach (var f in new[] { "Missions/R10QQuests.cs", "Missions/Workers_MissionR10Q.cs", "Missions/Workers_MissionR10Q2.cs", "Storylines/StorylineMaster.cs", "Storylines/StorylineDeserter.cs" })
        {
            var lines = File.ReadAllLines(Path.Combine(src, f));
            for (int i = 0; i < lines.Length; i++)
            {
                if (!generic.IsMatch(lines[i])) continue;
                string near = string.Join("\n", lines.Skip(Math.Max(0, i - 3)).Take(Math.Min(4, i + 1)));
                C(Regex.IsMatch(near, @"!QW\w*\."), f + ":" + (i + 1) + ": Quiet Wonders tried first, the game's own effect kept as the fallback");
            }
        }
        C(shared.Contains("if (!QWSweep.Sparks(pawn.Map, at)) FleckMaker.ThrowMicroSparks(at, pawn.Map);") && shared.Contains("QWSweep.Wreck(pawn.Map, bench.Position, stuff, 0.3f)")
          && shared.Contains("QWSweep.Smoke(pawn.Map, stove.TrueCenter(), 0.35f)"), "sparks at the smithy, chips at the art bench, smoke off the pot: Quiet Wonders' own");

        // ================= The frame's seams =================

        C(Code("Missions/Missions.cs").Contains("Storylines.MissionEnded(m, state, outcome)") && !Code("Missions/Missions.cs").Contains("R10Q"), "nothing of the missions themselves changed for them");
        C(shared.Contains("\"Storylines: start the master's last work now\"") && shared.Contains("\"Storylines: start the deserter now\"") && shared.Contains("\"Round 10 quests: offer one now...\""),
            "the dev actions");
        C(!Regex.IsMatch(allCode, @"Scribe_Collections\.Look"), "nothing new saved: they keep what they need in the mission's and the storyline's own fields");
        var doc = Path.Combine(root, "docs", "content-round-10-quests.md");
        C(File.Exists(doc) && new[] { "weapon", "shelter", "seam", "dish", "firebreak", "snow", "master", "deserter" }.All(w => File.ReadAllText(doc).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0),
            "the notes name each quest and storyline");
        return n;
    }
}
