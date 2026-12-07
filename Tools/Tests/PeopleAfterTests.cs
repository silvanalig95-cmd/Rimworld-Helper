using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// What follows the peoples' visits (Peoples/After/PeopleAfterMath.cs, PeopleAfter.cs, PeopleSigns.cs;
/// docs/content-B1-proposals.md, proposals 5 to 9): every answer of the touchpoints at the gate and the callers in the
/// table, read against the defs (each refusal a light note, every lesson and every grave a beat, no memory given twice);
/// the deeds small and the refusal's note forgotten within the year; the colony's memories, journal lines and chronicle;
/// the words for when; the order's book; the moments shown and who looks up; the hooks, the words and the save.
/// </summary>
public static class PeopleAfterTests
{
    private static readonly string[] Files =
    {
        "Rimfolk_Events_PeoplesD.xml", "Rimfolk_Events_PeoplesE.xml", "Rimfolk_Events_PeoplesF.xml", "Rimfolk_Events_PeoplesG.xml",
        "Rimfolk_Events_Peoples.xml", "Rimfolk_Events_PeoplesC.xml", "Rimfolk_Events_PeoplesLore.xml"
    };

    /// <summary>Counted for the report: answers noting a deed, refusals, beats with a memory, journal lines, chronicle lines, moments shown.</summary>
    public static string Counted = "";

    private sealed class Opt
    {
        public string ev;
        public int i;
        public List<XElement> effects;
        public string label;
    }

    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "what follows the peoples' visits: " + what);
        }

        // ================= Every answer, read against the defs =================

        var events = new Dictionary<string, XElement>();
        foreach (var f in Files)
            foreach (var d in XDocument.Load(Path.Combine(root, "Defs", "IncidentDefs", f)).Root!.Elements("IncidentDef"))
            {
                string dn = d.Element("defName")?.Value ?? "";
                var ext = d.Descendants("li").FirstOrDefault(l => ((string)l.Attribute("Class") ?? "").EndsWith("HappeningExtension"));
                if (dn.StartsWith(PeopleAfterMath.Prefix) && ext?.Element("options") != null) events[dn.Substring(PeopleAfterMath.Prefix.Length)] = ext;
            }
        C(events.Count == 60, $"the 49 touchpoints and the 11 callers and lore events read from their defs ({events.Count})");
        C(events.Keys.All(PeopleAfterMath.Answers.ContainsKey) && PeopleAfterMath.Answers.Keys.All(events.ContainsKey), "every one in the table, and nothing else");
        var opts = new List<Opt>();
        foreach (var kv in events)
        {
            var options = kv.Value.Element("options")!.Elements("li").ToList();
            C(PeopleAfterMath.Answers[kv.Key].Length == options.Count, $"{kv.Key}: every answer in the table ({options.Count})");
            for (int i = 0; i < options.Count; i++)
                opts.Add(new Opt { ev = kv.Key, i = i, label = options[i].Element("label")?.Value ?? "", effects = options[i].Element("effects")?.Elements("li").ToList() ?? new List<XElement>() });
        }
        bool parsed = true;
        try
        {
            foreach (var o in opts) parsed &= PeopleAfterMath.For(PeopleAfterMath.Prefix + o.ev, o.i) != null;
        }
        catch (ArgumentException)
        {
            parsed = false;
        }
        C(parsed && PeopleAfterMath.For("Rimfolk_Evt_Nothing", 0) == null && PeopleAfterMath.For(PeopleAfterMath.Prefix + "WardensHunt", 3) == null, "every answer's words read, nothing for an answer not there");

        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.DilemmaEffect_", "");
        AfterAnswer A(Opt o) => PeopleAfterMath.For(PeopleAfterMath.Prefix + o.ev, o.i)!;
        int Goodwill(Opt o) => o.effects.Where(e => Cls(e) == "EventGoodwill").Sum(e => int.Parse(e.Element("amount")?.Value ?? "0"));

        // A refusal: sent away with no thanks of theirs. The deserter and the lost mech are their own (see the table).
        var notCold = new HashSet<string> { "BannerDeserter 2", "LatticeLostMech 2" };
        foreach (var o in opts.Where(o => o.effects.Any(e => Cls(e) == "SendAway") && Goodwill(o) <= 0 && !notCold.Contains(o.ev + " " + o.i)))
            C(A(o).cold, $"{o.ev} {o.i} ('{o.label}') is a refusal, remembered lightly");
        foreach (var o in opts.Where(o => A(o).cold))
            C(o.effects.Count == 0 || o.effects.Any(e => Cls(e) == "SendAway"), $"{o.ev} {o.i}: a refusal only where they are sent off");
        C(opts.Count(o => o.effects.Any(e => Cls(e) == "SendAway") && Goodwill(o) > 0 && A(o).cold) == 0, "a visitor sent off with thanks (a stray left with them) is no refusal");

        // A lesson's student, and work beside them or a grave named in the answer, is the beat's colonist.
        foreach (var o in opts)
            foreach (var l in o.effects.Where(e => Cls(e) == "Lesson"))
            {
                string student = l.Element("student")?.Value ?? "A";
                var a = A(o);
                C(a.beat == AfterBeat.Lesson && a.who == student[0], $"{o.ev} {o.i}: the lesson is {student}'s beat");
            }
        foreach (var o in opts.Where(o => Regex.IsMatch(o.label, @"\{A_nameDef\} (beside|at their side|on the rig beside)|beside \{X_objective\}")))
            C(A(o).beat == AfterBeat.Beside || A(o).beat == AfterBeat.Funeral || A(o).beat == AfterBeat.Lesson, $"{o.ev} {o.i}: '{o.label}' has its beat");
        foreach (var o in opts.Where(o => o.ev == "BellFuneral" || o.ev == "BannerRoll" || o.ev == "MossGraveTree"))
            if (o.i == 1) C(A(o).beat == AfterBeat.Funeral && A(o).who == 'A', $"{o.ev} {o.i}: A at the grave with the visitor");

        // Never a memory twice: an answer that already gives the colonist one (to A, to A and B, to everyone).
        foreach (var o in opts)
        {
            var a = A(o);
            if (!PeopleAfterMath.GivesThought(a)) continue;
            foreach (var t in o.effects.Where(e => Cls(e) == "Thought"))
            {
                string target = t.Element("target")?.Value ?? "A";
                bool same = target == "Colony" || target == "AAndB" || target == "Others" && a.who == 'B' || target == a.who.ToString() || target == "CloseToA" && a.who == 'A';
                C(!same, $"{o.ev} {o.i}: the beat's memory isn't given twice ({target})");
            }
        }

        // ================= The deeds: small, and a refusal's soon forgotten =================

        foreach (var o in opts)
        {
            var a = A(o);
            if (a.deed == null) continue;
            C(PeopleAfterMath.Kinds.Contains(a.deed), $"{o.ev} {o.i}: '{a.deed}' is a kind an answer here may note");
            C(PeopleAfterMath.WeightOf(a.deed) < FavourMath.MinSize && !FavourMath.Earns(a.deed, true, PeopleAfterMath.WeightOf(a.deed)), $"{o.ev} {o.i}: a kindness, never a debt of honour");
        }
        C(PeopleAfterMath.CarriedWeight(1) == 6 && PeopleAfterMath.CarriedWeight(9) == PeopleAfterMath.MaxGateWeight && PeopleAfterMath.CarriedWeight(0) == 0
          && PeopleAfterMath.MaxGateWeight < FavourMath.MinSize && PeopleAfterMath.LetCarryWeight < FavourMath.MinSize && PeopleAfterMath.LaidToRestWeight < FavourMath.MinSize,
            "the raiders carried off, the order's litters and the bell's graves: under a debt's size too");
        float years = MemoryMath.YearsRemembered(PeopleAfterMath.TurnedAwayWeight);
        C(years > 0.5f && years <= 1f, $"a refusal's note forgotten in about a year ({years:0.00} of one)");
        C(MemoryMath.YearsRemembered(PeopleAfterMath.WeightOf("traded")) > 1f && MemoryMath.YearsRemembered(PeopleAfterMath.WeightOf(PeopleAfterMath.MetAtGate)) > years,
            "a trade or a welcome remembered longer than a refusal");
        string memory = Read("World", "FactionMemory.cs");
        C(Regex.IsMatch(memory, @"\[""metAtGate""\] = K\(DeedSide\.Favor, 4\)") && Regex.IsMatch(memory, @"\[""nursed""\] = K\(DeedSide\.Favor, 8")
          && Regex.IsMatch(memory, @"\[""letCarry""\] = K\(DeedSide\.Favor, 5") && Regex.IsMatch(memory, @"\[""laidToRest""\] = K\(DeedSide\.Favor, 5")
          && memory.Contains("[\"turnedAway\"] = new DeedKind { side = DeedSide.Wrong, weight = 2, slight = true }"), "the new kinds in the memory, the refusal a slight wrong");
        C(memory.Contains("GodHealth.Deed(k.side == DeedSide.Favor, k.side == DeedSide.Wrong && !k.slight)"), "a slight wrong is no wrong for the moon to return: the refusal costs nothing more");
        C(!memory.Contains("\"turnedAway\"") || !Read("Diplomacy", "RenownMath.cs").Contains("\"turnedAway\"") && !Read("Diplomacy", "PactsHooks.cs").Contains("\"turnedAway\""),
            "nor any renown, nor a pact");

        // ================= What the colony keeps =================

        var thoughts = XDocument.Load(Path.Combine(root, "Defs", "ThoughtDefs", "Rimfolk_Thoughts_PeopleAfter.xml")).Root!.Elements("ThoughtDef").ToDictionary(t => t.Element("defName")!.Value);
        int memories = 0, journals = 0, chronicled = 0, warm = 0, cold = 0;
        foreach (var o in opts)
        {
            var a = A(o);
            var ext = events[o.ev];
            bool hasJournal = !string.IsNullOrEmpty(ext.Element("journal")?.Value);
            bool notable = ext.Element("notable")?.Value != "false";
            if (PeopleAfterMath.Warm(a)) warm++;
            if (a.cold) cold++;
            if (PeopleAfterMath.GivesThought(a))
            {
                memories++;
                C(thoughts.ContainsKey(PeopleAfterMath.ThoughtFor(a.beat)!), $"{o.ev} {o.i}: the {a.beat} memory is defined");
            }
            if (PeopleAfterMath.WritesJournal(a, hasJournal)) journals++;
            if (PeopleAfterMath.Chronicled(a, notable)) chronicled++;
            if (a.gift) C(o.effects.Any(e => Cls(e) == "CarryOut"), $"{o.ev} {o.i}: a gift handed over is something carried out");
        }
        C(warm >= 45 && cold >= 50, $"the warm answers noted ({warm}), the refusals noted lightly ({cold})");
        C(memories >= 30 && journals >= 25 && chronicled >= 1, $"the colony's memories ({memories}), journal lines ({journals}) and the chronicle's gifts and rescues ({chronicled})");
        foreach (var t in thoughts.Values)
        {
            var stage = t.Element("stages")!.Elements("li").Single();
            string desc = stage.Element("description")!.Value;
            C(desc.Contains(" I ") || desc.StartsWith("I ") || desc.Contains(" me") || desc.Contains(" we ") || desc.Contains(" us"), $"{t.Element("defName")!.Value}: in the colonist's own words");
            C(!desc.Contains('—') && !desc.Contains('!'), $"{t.Element("defName")!.Value}: plain words");
        }
        C(thoughts["Rimfolk_After_LittersBloodlust"].Descendants("baseMoodEffect").Single().Value == "-2" && thoughts.Values.Count(t => t.Descendants("baseMoodEffect").Single().Value != "0") == 1,
            "the good ones a small feeling, the bloodlusting's sour one small");
        var pools = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Lines_PeopleAfter.xml")).Root!.Elements().ToDictionary(p => p.Element("defName")!.Value,
            p => p.Descendants("li").Select(l => l.Value).ToList());
        foreach (var beat in opts.Select(A).Where(a => PeopleAfterMath.WritesJournal(a, false)).Select(a => a.beat).Distinct())
            C(pools["Rimfolk_Journal_After"].Count(l => l.StartsWith("[" + PeopleAfterMath.JournalTag(beat) + "]")) >= 2, $"the journal has lines for the {beat}");
        C(PeopleAfterMath.Chronicled(PeopleAfterMath.Parse("code Gift"), false) && !PeopleAfterMath.Chronicled(PeopleAfterMath.Parse("code Gift"), true)
          && !PeopleAfterMath.Chronicled(PeopleAfterMath.Parse("cold"), false) && !PeopleAfterMath.Chronicled(PeopleAfterMath.Parse("traded Lesson A"), false),
            "the chronicle keeps a gift or a rescue it would leave out, nothing else");

        // ================= A refusal remembered softly =================

        const int D = PeopleAfterMath.DayTicks;
        C(!PeopleAfterMath.MaySpeak(D, false, false) && PeopleAfterMath.MaySpeak(3 * D, false, false) && !PeopleAfterMath.MaySpeak(3 * D, true, false) && !PeopleAfterMath.MaySpeak(3 * D, false, true),
            "spoken of once, by a later visitor, and never once put right");
        // Three refusals due; the first people's have no visitor here (or are hostile now): the second is spoken of, not none.
        var dueAll = new[] { true, true, true };
        var here = new[] { false, true, true };
        C(PeopleAfterMath.SpokenOf(3, k => dueAll[k], k => here[k]) == 1 && PeopleAfterMath.SpokenOf(3, k => k == 2, k => here[k]) == 2
          && PeopleAfterMath.SpokenOf(3, k => dueAll[k], k => false) == -1 && PeopleAfterMath.SpokenOf(0, k => true, k => true) == -1,
            "a refusal whose people never come does not hold back another people's");
        string afterSrc = Read("Peoples", "After", "PeopleAfter.cs");
        C(afterSrc.Contains("PeopleAfterMath.SpokenOf(deeds.Count,") && afterSrc.Contains("k => VisitorOf(deeds[k].faction, out _) != null"),
            "the hour asks for a visitor of that people before taking a refusal up");
        C(PeopleAfterMath.WhenKey(2 * D) == "days" && PeopleAfterMath.WhenKey(10 * D) == "season" && PeopleAfterMath.WhenKey(30 * D) == "named", "the other day, earlier this season, last spring");
        foreach (var name in new[] { "Rimfolk_Pool_AfterTurnedAway", "Rimfolk_Pool_AfterWelcomeBack" })
            C(pools[name].Count(l => l.StartsWith("[self]")) >= 6 && pools[name].Count(l => l.StartsWith("[other]")) >= 6 && pools[name].All(l => l.Contains("{NAME}") || l.Contains("{WHEN}") || l.Contains("last time") || l.Contains("Last time")),
                $"{name}: the one turned away, or another of theirs, about that time");
        string after = Read("Peoples", "After", "PeopleAfter.cs");
        C(after.Contains("FactionMemory.Settle(old)") && after.Contains("welcomes.Add((x, old.id, Now + PeopleAfterMath.WelcomeBackAfterTicks))"), "a welcome after a refusal puts it right, and the visitor says so a little later");
        C(after.Contains("o.effects.Add(new DilemmaEffect_PeopleAfter { option = i, onlyIfChosen = a.cold })"), "a refusal's note only when it was the answer given");

        // ================= After a fight: the litters, the bell, the wreck =================

        C(PeopleAfterMath.BookTag(3, 0) == "carried" && PeopleAfterMath.BookTag(0, 2) == "kept" && PeopleAfterMath.BookTag(3, 2) == "both", "the order's book read out as it stands");
        C(PeopleAfterMath.TellsBook(3, 0, 0, 0.9f) && !PeopleAfterMath.TellsBook(3, 0, 3, 0.9f) && PeopleAfterMath.TellsBook(3, 0, 3, 0.1f) && !PeopleAfterMath.TellsBook(0, 0, 0, 0f),
            "a new count always read out, the same now and then, an empty book never");
        foreach (var tag in new[] { "carried", "kept", "both" })
            C(pools["Rimfolk_Pool_AfterOrderBook"].Count(l => l.StartsWith("[" + tag + "]")) >= 6, $"the order's book: lines for {tag}");
        string litters = Read("Peoples", "Events3", "Litters.cs");
        C(litters.Contains("PeopleAfter.Lifted(pawn, Load)") && litters.Contains("go.AddPreTickIntervalAction(delta => PeopleAfter.LitterWalk(pawn, delta))")
          && litters.Contains("PeopleAfter.LittersDone(v, counts, all, order)"), "the litters: a word and dust at the lift, a lamp after dark, what follows when done");
        C(after.Contains("FactionMemory.Note(kv.Key, PeopleAfterMath.CarriedOff, null, PeopleAfterMath.CarriedWeight(kv.Value), kv.Value)")
          && Regex.IsMatch(memory, @"\[""carriedOff""\] = K\(DeedSide\.Favor, 6") && Read("Interplay", "Interplay_World.cs").Contains("\"campHelped\", \"carriedOff\" }") && after.Contains("FactionMemory.Note(order, PeopleAfterMath.LetCarry"),
            "the raiders' people note theirs tended (their raid letters' their:rescued), the order its litters let through");
        C(after.Contains("TraitDefOf.Kind") && after.Contains("TraitDefOf.Bloodlust") && after.Contains("PeoplesF.SayLine(hurt, def, Litters.HurtLine)") && after.Contains("PeoplesF.SayLine(bearer, def, Litters.LiftLine)"),
            "the kind and the bloodlusting feel it, one who was hurt says a line, the bearers a word");
        var littersDef = XDocument.Load(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Events_PeopleEvents3.xml")).Root!.Elements("IncidentDef").Single(d => d.Element("defName")!.Value == "Rimfolk_Evt_SickbedLitters");
        var lines = littersDef.Descendants("lines").Single().Elements("li").Select(l => l.Value).ToList();
        C(lines.Count(l => l.StartsWith("[lift]")) >= 4 && lines.Count(l => l.StartsWith("[hurt]")) >= 3, "the lift's words and the hurt colonist's");
        C(Read("Peoples", "PeoplesD.cs").Contains("PeopleAfter.LaidToRest(f, n);") && Read("Visitors", "Callers.cs").Contains("PeopleSigns.Buried(t.def, t.map, grave);"),
            "the bell's graves: the raiders' people note their dead laid to rest, and the bell is rung over each");
        C(Read("Peoples", "PeoplesD2.cs").Contains("PeopleSigns.WreckStripped(map, at);"), "the wreck's last piece shown, those near looking up");

        // ================= Their moments shown =================

        int moments = 0;
        foreach (var kv in PeopleAfterMath.Moments)
        {
            C(events.ContainsKey(kv.Key) && kv.Value.Length == PeopleAfterMath.Answers[kv.Key].Length, $"{kv.Key}: its moments, answer by answer");
            for (int i = 0; i < kv.Value.Length; i++)
            {
                if (kv.Value[i] == null) continue;
                moments++;
                C(!PeopleAfterMath.For(PeopleAfterMath.Prefix + kv.Key, i)!.cold, $"{kv.Key} {i}: a moment only where they were let in");
                C(PeopleAfterMath.AtPlace(kv.Value[i]) ^ PeopleAfterMath.AfterDark(kv.Value[i]), $"{kv.Key} {i}: at the grave, or after dark");
            }
        }
        foreach (var s in PeopleAfterMath.InCode)
        {
            var parts = s.Split(' ');
            C(events.ContainsKey(parts[0]) && int.Parse(parts[1]) < PeopleAfterMath.Answers[parts[0]].Length, $"{s}: shown in its own code, an answer that exists");
        }
        int gifts = opts.Count(o => A(o).gift);
        moments += PeopleAfterMath.InCode.Length + gifts;
        C(moments >= 25, $"the moments shown ({moments})");
        string signs = Read("Peoples", "After", "PeopleSigns.cs");
        C(signs.Contains("SoundDefOf.TinyBell") && signs.Contains("QWPeople.Rung(map, at)") && signs.Contains("QWSweep.LanternLight(map, at)") && signs.Contains("QWSweep.Glass(map, at)")
          && signs.Contains("QWPeople.Granted(to, false)") && signs.Contains("QWSweep.Wreck("), "Quiet Wonders by name for each");
        C(Regex.Matches(signs, @"FleckMaker\.Throw\w+\(").Count >= 7, "the game's own as the fallback for each");
        C(Read("PlayOut", "PlayOutTracker.cs").Contains("PeopleSigns.Tick(now);") && signs.Contains("if (moments.Count == 0) return;"),
            "a moment waiting is checked on the answers' own pass, and nothing while none waits");
        C(Read("PlayOut", "PlayGroups.cs").Contains("if (given) PeopleSigns.HandedOver(p, to);") && Read("Peoples", "PeoplesD2.cs").Contains("PeopleSigns.StrayHome(pet);")
          && Read("Peoples", "PeoplesE.cs").Contains("PeopleSigns.Seen(map, c, \"CC_After_Watch_Rod\");") && Read("Peoples", "PeoplesF.cs").Contains("PeopleSigns.Seen(map, c, \"CC_After_Watch_Mast\");"),
            "a gift, a stray home, the rod and the mast, where they happen");
        C(PeopleAfterMath.WatchTicks(0f) == 240 && PeopleAfterMath.WatchTicks(1f) == 480 && PeopleAfterMath.WatchTicks(5f) == 480 && PeopleAfterMath.MaxWatchers == 3,
            "a few seconds' look, three at most");
        C(signs.Contains("job.def.casualInterruptible && !job.playerForced") && signs.Contains("p.GetLord() != null") && signs.Contains("p.InBed()") && signs.Contains("GenSight.LineOfSight"),
            "only those free to look and in sight of it, never the player's own orders, a ritual or a bed");
        var misc = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_PeopleAfter_Misc.xml")).Root!.Elements("JobDef").First(j => j.Element("defName")!.Value == "Rimfolk_After_Watch");
        C(misc.Element("defName")!.Value == "Rimfolk_After_Watch" && Read("Peoples", "After", "PeopleSigns.cs").Contains("WatchJobName = \"Rimfolk_After_Watch\"") && misc.Element("casualInterruptible")!.Value == "true" && misc.Element("driverClass")!.Value == "ColonyCouncil.JobDriver_AfterWatch",
            "the look a job of its own that anything can interrupt");

        // ================= The words =================

        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_PeopleAfter.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(after + signs, "\"(CC_After_\\w+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.Count >= 20 && used.All(keyed.ContainsKey), $"every word the code says is keyed ({used.Count})");
        foreach (var k in new[] { PeopleAfterMath.MetAtGate, PeopleAfterMath.TurnedAway, PeopleAfterMath.Nursed, PeopleAfterMath.LetCarry, PeopleAfterMath.LaidToRest, PeopleAfterMath.CarriedOff })
            C(keyed.ContainsKey("CC_Memory_Deed_" + k) && keyed.ContainsKey("CC_Memory_Deed_" + k + "_Many"), $"the deed '{k}' in words, once and more than once");
        foreach (var k in keyed.Where(kv => kv.Key.StartsWith("CC_Memory_Deed_") && kv.Key.EndsWith("_Name")))
            C(k.Value.Contains("{NAME}"), $"{k.Key} names them");
        C(keyed.Where(kv => kv.Key.StartsWith("CC_Memory_Deed_") && kv.Key.EndsWith("_Many")).All(kv => kv.Value.Contains("{COUNT}")), "and counts them");
        C(keyed.Values.All(v => !v.Contains('—') && !v.Contains('!')), "plain words, no em dashes or exclamations");
        C(keyed.Where(kv => kv.Key.StartsWith("CC_After_Watch_")).All(kv => kv.Value.EndsWith(".") && char.IsLower(kv.Value[0]) && kv.Value.Length <= 45), "the Doing lines short, as the game's own");

        // ================= The seams and the save =================

        C(Read("Peoples", "Events3", "PeopleEvents3.cs").Contains("Safe(\"what they remember\", () => PeopleAfter.Hourly(now));"), "the hour rides on the peoples' events' own");
        C(!Regex.IsMatch(after + signs, @"Sched\.|override void (GameComponentTick|MapComponentTick|Tick)\(|\[HarmonyPatch"), "no clock of its own, no Harmony patch");
        C(after.Contains("Scribe_Collections.Look(ref said, \"said\", LookMode.Value)") && after.Contains("while (said.Count > PeopleAfterMath.MaxSaid) said.RemoveAt(0);")
          && after.Contains("said.RemoveAll(id => mem.ById(id) == null)"), "the refusals spoken of saved, capped and let go of with the notes");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"Peoples/After/PeopleAfter.cs:said\""),
            "and modelled in the save's estimate");
        C(!Regex.IsMatch(after + signs + Read("Peoples", "After", "PeopleAfterMath.cs"), @"Harm\.|TakeDamage|AddHediff"), "nothing here hurts anybody");

        Counted = $"{warm} warm answers noted, {cold} refusals noted lightly, {memories} memories, {journals} journal lines, {chronicled} {(chronicled == 1 ? "chronicle line" : "chronicle lines")} plus the litters, {moments} moments shown";
        return n;
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { Root(), "Source", "ColonyCouncil" }.Concat(parts).ToArray()));

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
