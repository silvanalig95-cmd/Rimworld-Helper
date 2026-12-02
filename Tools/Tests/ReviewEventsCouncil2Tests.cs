using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The second review of the council's questions and Rimfolk's events as a whole (docs/review-events-council-2.md, measured by
/// Tools/event_coverage.py beside Tools/impact_audit.py and Tools/dilemma_balance.py): the frame's own rules and the
/// coverage report's, kept. A question its moment brings waits out a fight at the home, as the schedule's do, and only one
/// the player's own act brings is asked at once; a question about someone who died or left the colony before the answer
/// falls away and says so; near-duplicates are retired (kept loadable, never drawn), set aside where the better one runs, or
/// share one wait (the subject's memory); summer pieces come in the lands where summer never ends; the love from outside
/// asked to stay has a say of its own; the lambing watch alone is practice; the camps' errands never take one drafted or in a
/// break; every question and event has an opening for every age, and no trigger that can never be true.
/// </summary>
public static class ReviewEventsCouncil2Tests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "second review of the council's questions and the events: " + what);
        }

        if (root == null)
        {
            C(false, "the mod's folder is found");
            return n;
        }

        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));

        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Split('.').Last();

        // ---- The subject's memory and a question whose people are gone: the rules without game types ----
        const int Day = 60000;
        C(!SubjectMemoryMath.Waits(10 * Day, -1, 40f, Day), "the subject's memory: nothing of the group came yet, no wait");
        C(SubjectMemoryMath.Waits(50 * Day, 20 * Day, 40f, Day), "the subject's memory: another of the group came 30 days ago, a 40-day wait still waits");
        C(!SubjectMemoryMath.Waits(61 * Day, 20 * Day, 40f, Day), "the subject's memory: 41 days after, the wait is over");
        C(!SubjectMemoryMath.Waits(10 * Day, 20 * Day, 40f, Day), "the subject's memory: a time after now is another game's, no wait");
        C(!SubjectMemoryMath.Waits(21 * Day, 20 * Day, 0f, Day), "the subject's memory: no wait of its own, no wait");
        C(SubjectMemoryMath.Later(-1, 5) == 5 && SubjectMemoryMath.Later(7, 5) == 7 && SubjectMemoryMath.Later(-1, -1) == -1, "the subject's memory: the later of two times, never standing for nothing");
        C(DilemmaGoneMath.Key(true, true, true) == DilemmaGoneMath.Died && DilemmaGoneMath.Key(true, false, false) == DilemmaGoneMath.Died,
            "a question about someone who died falls away");
        C(DilemmaGoneMath.Key(false, true, false) == DilemmaGoneMath.Left, "a question about someone who has left the colony since falls away");
        C(DilemmaGoneMath.Key(false, true, true) == null, "a question about someone still the colony's (at home, or away with a caravan) stands");
        C(DilemmaGoneMath.Key(false, false, false) == null, "an older save's waiting question (not known to be the colony's) is answered as before");

        // ---- The frame: the fight's wait, the subject's memory, the people gone ----
        var dilemmas = Code("Dilemmas/Dilemmas.cs");
        var tryFire = Between(dilemmas, "public bool TryFire(bool force", "public static bool IsSeasonalCustom");
        C(tryFire.Contains("bool fight = MapFacts.ThreatOn(map);") && tryFire.Contains(".Where(d => !fight || d.Worker.ComesInAFight)"),
            "a question its moment brings (force, and since the review of casting any caller) waits out a fight at the home unless its worker comes in a fight");
        C(tryFire.Contains("EventRecord.Held(EventRecordMath.HeldAskFight)"), "the events record says a question waited out a fight");
        C(tryFire.Contains(".Where(d => force || !SubjectMemory.QuestionWaits(this, d, map))"), "the schedule's questions keep the subject's memory");
        C(dilemmas.Contains("public virtual bool ComesInAFight => false;"), "a question waits out a fight unless its worker says otherwise");
        var all = Directory.GetFiles(Path.Combine(root, "Source", "ColonyCouncil"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText).ToList();
        var inFight = all.SelectMany(s => Regex.Matches(s, @"class (\w+) : DilemmaWorker\s*\{\s*(?:///[^\n]*\n\s*)*public override bool ComesInAFight => true;").Cast<Match>().Select(m => m.Groups[1].Value)).ToList();
        var playersOwn = new[] { "DilemmaWorker_FealtySwear", "DilemmaWorker_FealtyRenounce", "DilemmaWorker_MatchAgainst", "DilemmaWorker_TruceAvenger", "DilemmaWorker_GuestInvite", "DilemmaWorker_KinAsks" };
        C(playersOwn.All(inFight.Contains), "the questions of the player's own act (an oath, a match, a truce, a guest taken in) and kin at the gate come in a fight");
        // (An event's own ComesInAFight, help in a fight, is the storyteller's draw's and protected: not counted here.)
        C(all.Sum(s => Regex.Matches(s, @"public override bool ComesInAFight => true").Count) == playersOwn.Length, "no other question comes in a fight (" + inFight.Count + ")");

        var resolve = Between(dilemmas, "public void Resolve(ChoiceLetter_Dilemma letter", "private static void Let(DilemmaContext ctx)");
        C(resolve.Contains("DilemmaGoneMath.Key(ctx.a.Dead, ctx.aOurs, ctx.a.Faction == Faction.OfPlayer)") && resolve.Contains("Tell.Message(") && resolve.Contains("Let(ctx);"),
            "a question about someone who died or left falls away, says so, and lets go of its people");
        int goneAt = resolve.IndexOf("if (gone != null)", StringComparison.Ordinal);
        C(goneAt > 0 && goneAt < resolve.IndexOf("DilemmaChoices.PickHelpers", StringComparison.Ordinal), "nothing of the answer is done before it falls away");
        C(dilemmas.Contains("ctx.aOurs = ctx.a != null && ctx.a.Faction == Faction.OfPlayer;") && dilemmas.Contains("Scribe_Values.Look(ref aOurs, \"aOurs\");"),
            "whether A was the colony's is set as the question is sent, and saved with it");

        var happening = Code("Happenings/IncidentWorker_Happening.cs");
        var canFire = Between(happening, "protected override bool CanFireNowSub", "protected virtual bool Gates");
        C(canFire.Contains("if (ext.retired) return false;") && canFire.Contains("SubjectMemory.EventWaits(def, ext, map)"),
            "a retired event never fires, and an event keeps the subject's memory");
        C(Between(happening, "public override float BaseChanceThisGame", "protected virtual bool ComesInAFight").Contains("if (Ext?.retired ?? false) return 0f;"),
            "a retired event is never drawn by the storyteller");
        C(Between(happening, "public bool ScenarioCanFire", "public bool ScenarioFire").Contains("ext.retired"), "a retired event never comes for a scenario");
        var memory = Code("Dilemmas/SubjectMemory.cs");
        C(memory.Contains("tracker.LastAsked(q.defName)") && memory.Contains("lastFireTicks"), "the subject's memory reads what the colony already keeps (nothing new saved)");

        // ---- The defs ----
        var questions = new Dictionary<string, XElement>();
        var events = new Dictionary<string, (XElement def, XElement ext)>();
        var variantTexts = new Dictionary<string, List<string>>();
        var situations = new HashSet<string>();
        var secrets = new HashSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(f);
            }
            catch
            {
                continue;
            }
            foreach (var d in doc.Root!.Elements())
            {
                string name = (string)d.Element("defName");
                if (name == null) continue;
                string tag = d.Name.LocalName;
                if (tag == "ColonyCouncil.DilemmaDef") questions[name] = d;
                else if (tag.EndsWith("WorldSituationDef"))
                {
                    situations.Add(name);
                    if (d.Element("kind") != null) situations.Add((string)d.Element("kind"));
                }
                else if (tag.EndsWith("SecretDef")) secrets.Add(name);
                else if (tag == "ColonyCouncil.LetterVariantsDef")
                {
                    string target = (string)d.Element("dilemma") ?? (string)d.Element("incident");
                    if (target == null) continue;
                    if (!variantTexts.TryGetValue(target, out var l)) variantTexts[target] = l = new List<string>();
                    l.AddRange(d.Element("texts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>());
                }
                else if (tag == "IncidentDef")
                {
                    var exts = d.Element("modExtensions")?.Elements("li").ToList() ?? new List<XElement>();
                    var ext = exts.FirstOrDefault(x => Cls(x) == "HappeningExtension");
                    if (ext == null || exts.Any(x => Cls(x) is "StoryText" or "MissionText" or "StorylinePart" or "StorylineCard")) continue;
                    if (Path.GetFileName(f).StartsWith("Rimfolk_Storyline_")) continue;
                    events[name] = (d, ext);
                }
            }
        }
        C(questions.Count >= 360 && events.Count >= 440, "the council's questions and the events are found (" + questions.Count + ", " + events.Count + ")");

        // Retired: kept loadable, never drawn; the better piece is there.
        foreach (var (retired, better) in new[] { ("Council_Evt_PenRaider", "Council_DlmA_PenStalker"), ("Council_Evt_LongestNight", "Council_Dilemma_Midwinter") })
        {
            C(events.TryGetValue(retired, out var r) && (string)r.ext.Element("retired") == "true", retired + " is retired, and still loads");
            C(questions.ContainsKey(better), retired + ": the better piece, " + better + ", is there");
        }
        C(questions.TryGetValue("Council_DlmA_PenStalker", out var stalker) && (string)stalker.Element("stranger")?.Element("predator") == "true",
            "something at the pens: the question kept has a real predator on the map");
        C(questions.TryGetValue("Council_Dilemma_Midwinter", out var midwinter) && (string)midwinter.Element("traditionOption") != null,
            "the longest night: the question kept is the colony's custom, on its calendar");
        C(events.Values.Count(e => (string)e.ext.Element("retired") == "true") == 2, "two events retired, no more without a note");

        // The herd's winter: the older question stands aside where the autumn count runs.
        C(Between(Code("Dilemmas/DilemmaWorkers_YearFour.cs"), "public class DilemmaWorker_HerdTooBig", "public class DilemmaEffect_MarkSlaughter").Contains("if (HerdStory.On && PlayOuts.On) return false;"),
            "too many in the pens stands aside where the autumn count asks the same");

        // The cooldown groups: each of two or more, as read by hand.
        var groups = new Dictionary<string, List<string>>();
        foreach (var kv in questions)
            if (kv.Value.Element("cooldownGroup") is XElement g) (groups.TryGetValue(g.Value, out var l) ? l : groups[g.Value] = new List<string>()).Add(kv.Key);
        foreach (var kv in events)
            if (kv.Value.ext.Element("cooldownGroup") is XElement g) (groups.TryGetValue(g.Value, out var l) ? l : groups[g.Value] = new List<string>()).Add(kv.Key);
        C(groups.All(g => g.Value.Count >= 2), "every cooldown group has two or more (a group of one does nothing): " + string.Join(", ", groups.Where(g => g.Value.Count < 2).Select(g => g.Key)));
        foreach (var (group, members) in new[]
                 {
                     ("herd-winter", new[] { "Rimfolk_DlmY_HerdTooBig", "Rimfolk_Dlm_HerdCount" }),
                     ("old-tree", new[] { "Rimfolk_Evt_R4EOldTree", "Rimfolk_Ties_OldTree" }),
                     ("hunt", new[] { "Council_Dilemma_AutumnHunt", "Rimfolk_Ties_LeanHunt" }),
                     ("star-night", new[] { "Council_Dilemma_StarNight", "Rimfolk_Dlm_WS_FallingStars" }),
                     ("friend-left-out", new[] { "Council_Dilemma_Soc_LeftBehind", "Rimfolk_DlmE_OldFriendLeftOut" }),
                     ("child-asks", new[] { "Rimfolk_Evt_ChildsQuestion", "Council_DlmL_ChildQuestion" }),
                     ("gene-work", new[] { "Rimfolk_Evt_GeneTakenOut", "Rimfolk_Evt_WholeXenogerm", "Rimfolk_Evt_HelixGeneWork" }),
                 })
            C(groups.TryGetValue(group, out var got) && members.All(got.Contains), "the cooldown group " + group + " holds " + string.Join(", ", members));

        // Summer pieces in the lands where summer never ends (the jungle, a hot desert): GenLocalDate says PermanentSummer there.
        var summerOnlyNorth = new HashSet<string> { "Council_Evt_WhiteNights" };
        IEnumerable<string> Seasons(XElement e) => e?.Element("seasons")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>();
        foreach (var name in new[] { "Council_Evt_Hail", "Rimfolk_Evt_LongWalk", "Rimfolk_Evt_RiverNets", "Rimfolk_Evt_StormTower" })
            C(events.TryGetValue(name, out var e) && Seasons(e.ext).Contains("PermanentSummer"), name + " comes where summer never ends");
        var summerGap = questions.Select(kv => (kv.Key, Seasons(kv.Value).ToList())).Concat(events.Select(kv => (kv.Key, Seasons(kv.Value.ext).ToList())))
            .Where(x => x.Item2.Contains("Summer") && !x.Item2.Contains("PermanentSummer") && !summerOnlyNorth.Contains(x.Key)).Select(x => x.Key).ToList();
        C(summerGap.Count == 0, "every summer piece also comes where summer never ends, but the far north's white nights: " + string.Join(", ", summerGap));

        // A sure recruit with a say of its own; the lambing watch alone is practice.
        XElement Answer(string def, string label) => questions.TryGetValue(def, out var q) ? q.Element("options")?.Elements("li").FirstOrDefault(o => (string)o.Element("label") == label) : null;
        foreach (var (def, chance, again) in new[] { ("Council_DlmMove_Love", "0.3", false), ("Council_DlmMove_AgainLove", "0.2", true) })
        {
            var ask = Answer(def, "Ask {X_nameDef} to join the colony");
            var hold = ask?.Element("riskEffects")?.Elements("li").FirstOrDefault(e => Cls(e) == "DilemmaEffect_HoldBack");
            C(ask != null && (string)ask.Element("riskChance") == chance && (string)ask.Element("riskReplaces") == "true" && hold != null && (string)hold.Element("kind") == "love"
              && ((string)hold.Element("again") == "true") == again && ((string)ask.Element("riskOutcome") ?? "").Contains("said no"),
                def + ": asked to join, the partner may say no (" + chance + "), and the longing carries on");
        }
        var alone = Answer("Council_Dilemma_LambingWatch", "{A_nameDef} sits up alone");
        C(alone?.Element("effects")?.Elements("li").Any(e => Cls(e) == "DilemmaEffect_Learn" && (string)e.Element("target") == "A" && (string)e.Element("skill") == "Animals") ?? false,
            "the lambing watch kept alone is practice at Animals, as the watch kept together is");

        // The camps' errands never take one drafted, in a break or on the player's own order.
        C(Between(Code("Camps/CampVariety.cs"), "public class DilemmaEffect_HelpAtHives", "public class JobDriver_HelpAtHives").Contains("OwnHappenings.Held(a)"),
            "helping at the beekeepers' hives never takes one drafted or in a break");
        C(Between(Code("Camps/CampRound2.cs"), "public class DilemmaEffect_TendTheirHerd", "D35. The stone-raisers").Contains("OwnHappenings.Held(a)"),
            "tending the herders' beasts never takes one drafted or in a break");

        // ---- The coverage report's rules: an opening for every age, no trigger that can never be true ----
        var eraNames = new HashSet<string> { "tribal", "medieval", "industrial", "spacer", "lowtech" };
        List<List<string>> TagsOf(string line)
        {
            var m = Regex.Match(line ?? "", @"^\s*\[([^\]]*)\]");
            return m.Success ? m.Groups[1].Value.Split(',').Select(t => t.Split('|').Select(a => a.Trim()).Where(a => a.Length > 0).ToList()).Where(t => t.Count > 0).ToList() : new List<List<string>>();
        }
        bool Fits(string line, string age)
        {
            var era = age == "tribal" || age == "medieval" ? new HashSet<string> { age, "lowtech" } : new HashSet<string> { age };
            foreach (var alts in TagsOf(line))
            {
                if (!alts.All(a => eraNames.Contains(a.TrimStart('!')))) continue;
                if (!alts.Any(a => a.StartsWith("!") ? !era.Contains(a.Substring(1)) : era.Contains(a))) return false;
            }
            return true;
        }
        var noAge = new List<string>();
        foreach (var (name, holder) in questions.Select(kv => (kv.Key, kv.Value)).Concat(events.Where(kv => (string)kv.Value.ext.Element("retired") != "true").Select(kv => (kv.Key, kv.Value.ext))))
        {
            var openings = (holder.Element("texts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>())
                .Concat(variantTexts.TryGetValue(name, out var v) ? v : new List<string>()).ToList();
            foreach (var age in new[] { "tribal", "medieval", "industrial", "spacer" })
                if (!openings.Any(t => Fits(t, age))) noAge.Add(name + " (" + age + ")");
        }
        C(noAge.Count == 0, "every question and event has an opening for every age: " + string.Join(", ", noAge.Take(10)));

        var never = new List<string>();
        float Num(XElement e, string tag, float d) => e?.Element(tag) is XElement x && float.TryParse(x.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : d;
        void Role(string name, XElement r)
        {
            if (r == null) return;
            bool child = (string)r.Element("child") == "true";
            bool adult = (string)r.Element("adult") != "false";
            if (child && Num(r, "minAge", 0) >= 13f) never.Add(name + ": a child of 13 or more");
            if (!child && adult && Num(r, "maxAge", 9999) < 13f) never.Add(name + ": an adult under 13");
            if (Num(r, "minAge", 0) > Num(r, "maxAge", 9999)) never.Add(name + ": minAge above maxAge");
            if (Num(r, "minMood", 0) > Num(r, "maxMood", 1)) never.Add(name + ": minMood above maxMood");
            if (r.Element("tie") != null && (string)r.Element("tie") == (string)r.Element("notTie")) never.Add(name + ": tied and not tied");
        }
        foreach (var kv in questions)
        {
            foreach (var r in new[] { "roleA", "roleB" }) Role(kv.Key, kv.Value.Element(r));
            var colonyIs = kv.Value.Element("colonyIs")?.Elements("li").Select(x => x.Value).ToHashSet() ?? new HashSet<string>();
            if (kv.Value.Element("colonyIsNot")?.Elements("li").Any(x => colonyIs.Contains(x.Value)) ?? false) never.Add(kv.Key + ": colonyIs and colonyIsNot");
            foreach (var s in kv.Value.Element("secrets")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>())
                if (!secrets.Contains(s)) never.Add(kv.Key + ": no secret " + s);
            float threat = Num(kv.Value, "withinDaysOfThreat", 0);
            if (threat > 0f && threat < 0.25f) never.Add(kv.Key + ": the aftermath's questions come six hours after a raid at the earliest");
        }
        foreach (var kv in events)
        {
            foreach (var r in new[] { "colonist", "second" }) Role(kv.Key, kv.Value.ext.Element(r));
            if (Num(kv.Value.ext, "minTemp", -999) > Num(kv.Value.ext, "maxTemp", 999)) never.Add(kv.Key + ": minTemp above maxTemp");
            var seasons = Seasons(kv.Value.ext).ToList();
            foreach (var w in kv.Value.ext.Element("weather")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>())
            {
                var m = Regex.Match(w, @"^\[(\w+)\]");
                if (m.Success && seasons.Count > 0 && !seasons.Any(s => s.Equals(m.Groups[1].Value, StringComparison.OrdinalIgnoreCase))) never.Add(kv.Key + ": weather asked in a season it never comes in");
            }
        }
        C(never.Count == 0, "no trigger that can never be true: " + string.Join("; ", never.Take(10)));

        // ---- The words and the report ----
        var keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_ReviewEventsCouncil2.xml"));
        foreach (var key in new[] { DilemmaGoneMath.Died, DilemmaGoneMath.Left })
        {
            var m = Regex.Match(keyed, "<" + key + ">([^<]*)</" + key + ">");
            C(m.Success && m.Groups[1].Value.Contains("{PAWN}") && m.Groups[1].Value.Contains("{QUESTION}") && !m.Groups[1].Value.Contains("!") && !m.Groups[1].Value.Contains("—"),
                key + ": a plain message naming the colonist and the question");
        }
        var report = File.ReadAllText(Path.Combine(root, "docs", "review-events-council-2.md"));
        C(report.Contains("<!-- event_coverage: begin -->") && report.Contains("<!-- event_coverage: end -->") && File.Exists(Path.Combine(root, "Tools", "event_coverage.py")),
            "the coverage report is written by Tools/event_coverage.py into the review's notes");
        C(report.Contains("not answered for: 0") && report.Contains("Triggers that can never be true: 0") && report.Contains("Pieces with no opening for an age: 0"),
            "the coverage report as written: every near-duplicate answered for, no trigger never true, every age with an opening");
        return n;
    }
}
