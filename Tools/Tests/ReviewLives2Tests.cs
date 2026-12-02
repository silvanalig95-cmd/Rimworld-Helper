using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The second review of the colonists' own lives (docs/review-lives-2.md, Tools/lives_coverage.py): the frames as a whole and
/// content round 11's people piece by piece. Kept: three true duplicates retired in place (weight 0, still loadable) and every
/// frame skipping a retired piece; no trigger that can never be true (a story's least days within its most, no gate timing
/// out before it may open, an age someone can be, every memory a trigger waits on in the player's game, no skill level past
/// 20, a way in for every quirk); no two pieces of one frame the same; the dead trigger names put right. Round 11: the kitchen
/// bed's crop one the growers can sow by the game's own rule, the hound's hunter one the animal takes as its master, a seat
/// going up counting as the seat outside, the warden's own visits to the prisoner, the path's floor that lies on the way, the
/// newcomer asked about once at a time, the gift set in the friend's room.
/// </summary>
public static class ReviewLives2Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "second review of the lives: " + what);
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
        var docs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Select(f => (file: f, doc: XDocument.Load(f))).ToList();
        IEnumerable<XElement> All(string type) =>
            docs.SelectMany(d => d.doc.Root!.Elements()).Where(e => (e.Name.LocalName == type || e.Name.LocalName == "ColonyCouncil." + type) && (string)e.Attribute("Abstract") != "True");
        XElement Def(string type, string name) => All(type).FirstOrDefault(e => (string)e.Element("defName") == name);
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        float F(XElement e, string path, float fallback)
        {
            var node = e;
            foreach (var part in path.Split('/'))
                node = node?.Element(part);
            return node == null || string.IsNullOrWhiteSpace(node.Value) ? fallback : float.Parse(node.Value.Trim(), CultureInfo.InvariantCulture);
        }
        string S(XElement e, string path)
        {
            var node = e;
            foreach (var part in path.Split('/'))
                node = node?.Element(part);
            return node?.Value.Trim() ?? "";
        }
        var allCode = string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var allXml = string.Join("\n", docs.Select(d => File.ReadAllText(d.file)));

        // The game's and the player's active mods' defs (docs/player-mods), and Rimfolk's own.
        var active = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var cols = line.Split('\t');
                if (cols.Length >= 4 && cols[3] == "yes") active.Add(cols[0] + "|" + cols[1]);
            }
        }
        var thoughts = new HashSet<string>(active.Where(x => x.StartsWith("ThoughtDef|")).Select(x => x.Substring(11)));
        thoughts.UnionWith(All("ThoughtDef").Select(Name));
        bool ThoughtExists(string t) => t.EndsWith("*") ? thoughts.Any(x => x.StartsWith(t.TrimEnd('*'), StringComparison.Ordinal)) : thoughts.Contains(t);

        var frames = new[] { "ArcDef", "WishDef", "AspirationDef", "AmbitionDef", "SocialEventDef", "SharedMemoryDef", "QuirkDef", "DreamDef" };

        // ================= Retired in place: true duplicates never come again =================

        var retiredFile = Path.Combine(root, "Tools", "lives_coverage_retired.txt");
        var retired = File.Exists(retiredFile)
            ? File.ReadAllLines(retiredFile).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split(' ')[0]).ToList()
            : new List<string>();
        C(retired.Count == 3, $"three pieces retired as true duplicates ({retired.Count})");
        foreach (var (type, name, kept) in new[]
                 {
                     ("WishDef", "Rimfolk_LivR7_Wish_Cloth", "Rimfolk_Wish_Mending"), ("AspirationDef", "Rimfolk_R9P_Asp_Listened", "Council_Asp2_Orator"),
                     ("AmbitionDef", "Rimfolk_R9P_Amb_BusyBenches", "Rimfolk_R4L_Amb_MakersMonth")
                 })
        {
            var d = Def(type, name);
            C(retired.Contains(name), $"{name}: on the list of the retired");
            C(d != null && F(d, "weight", 1f) <= 0f, $"{name}: still loadable for old saves, of weight 0 so it never comes");
            var k = Def(type, kept);
            C(k != null && F(k, "weight", 1f) > 0f && !retired.Contains(kept), $"{name}: the one it duplicated, {kept}, still comes");
        }
        foreach (var name in retired)
            C(frames.Any(t => Def(t, name) is XElement d && F(d, "weight", 1f) <= 0f), $"{name}: a retired piece is of weight 0");
        C(Def("AspirationDef", "Council_Asp2_Orator")?.Element("sparks")?.Elements("li").Any(x => x.Value == "thought:Rimfolk_R9P_Song") == true,
            "the song by the fire sparks the goal of a voice people follow, as it did the one retired");
        // Every frame skips a piece of weight 0, where it would otherwise weigh one in at zero and the game's weighted pick
        // would fail with nothing else to choose (a sparked goal, the meeting's last pitch, a wish from a dream or a trigger).
        var comp = Code("CouncilGameComponent.cs");
        C(Between(comp, "public Wish TryWishFromDream(", "private static void Safe(").Contains("def.weight <= 0f"), "a retired wish never comes from a dream");
        C(Between(comp, "// Kind colonists speak up for others.", "if (options.Count == 0) return null;").Contains("def.weight <= 0f"), "nor is asked for by a kind colonist for someone else");
        C(Between(comp, "foreach (var def in DefDatabase<WishDef>.AllDefsListForReading)", "// Kind colonists").Contains("if (defFactor <= 0f) continue;"), "nor in the council's own roll");
        C(Between(Code("CouncilDynamics.cs"), "private void CheckTriggers(ColonyState colony, int now)", "CreateWish(pick.def").Contains("def.weight <= 0f"), "nor when something happened that would bring it");
        C(Between(Code("Aspirations/Aspirations.cs"), "private List<(AspirationDef def, string spark, float weight)> Options(Pawn p)", "return result;").Contains("d.weight <= 0f"),
            "a retired life goal is never chosen, sparked or not");
        C(Between(Code("Ambitions/Ambitions.cs"), "public void HoldMeeting(", "var pitches = new List<Pitch>();").Contains("if (def.weight <= 0f) continue;"), "a retired ambition is never pitched");

        // ================= No two pieces of one frame the same =================

        string Xml(XElement e) => e == null ? "" : Regex.Replace(e.ToString(SaveOptions.DisableFormatting), @"\s+", " ");
        var goalSigs = All("AspirationDef").Where(d => !retired.Contains(Name(d)))
            .GroupBy(d => string.Join("|", new[] { "workerClass", "skill", "record", "counter", "office", "feeling", "heartNeed", "tie", "children", "amount", "level", "minAge" }.Select(f => S(d, f))) + Xml(d.Element("who")))
            .Where(g => g.Count() > 1).ToList();
        C(goalSigs.Count == 0, "no two life goals ask the same of the same people: " + string.Join("; ", goalSigs.Select(g => string.Join(", ", g.Select(Name)))));
        var wishSigs = All("WishDef").Where(d => !retired.Contains(Name(d)) && S(d, "workerClass").StartsWith("ColonyCouncil.WishWorker_") && d.Element("wants") != null)
            .GroupBy(d => S(d, "workerClass") + Xml(d.Element("wants"))).Where(g => g.Count() > 1).ToList();
        C(wishSigs.Count == 0, "no two of the XML-driven wishes want the same: " + string.Join("; ", wishSigs.Select(g => string.Join(", ", g.Select(Name)))));
        var ambSigs = All("AmbitionDef").Where(d => !retired.Contains(Name(d)) && d.Element("goals") != null)
            .GroupBy(d => string.Join("", d.Element("goals")!.Elements("li").Select(Xml).OrderBy(x => x))).Where(g => g.Count() > 1).ToList();
        C(ambSigs.Count == 0, "no two ambitions with the same goals: " + string.Join("; ", ambSigs.Select(g => string.Join(", ", g.Select(Name)))));
        // The makers' month and the busy benches counted the same record in the same days; one is left.
        var crafted = All("AmbitionDef").Where(d => !retired.Contains(Name(d)) && d.Descendants("record").Any(x => x.Value == "ThingsCrafted") && F(d, "days", 0f) == 30f).Select(Name).ToList();
        C(crafted.Count == 1, "one ambition of things crafted in a month (" + string.Join(", ", crafted) + ")");
        var deeds = All("AspirationDef").Where(d => !retired.Contains(Name(d)) && S(d, "deed").Length > 0 && !S(d, "deed").Contains("{")).GroupBy(d => S(d, "deed")).Where(g => g.Count() > 1).ToList();
        C(deeds.Count == 0, "no two life goals told on the Story tab in the same words: " + string.Join("; ", deeds.Select(g => g.Key)));

        // ================= No trigger that can never be true =================

        foreach (var arc in All("ArcDef"))
        {
            float least = 0f;
            int i = 0;
            foreach (var st in arc.Element("stages")?.Elements("li") ?? Enumerable.Empty<XElement>())
            {
                var g = st.Element("gate");
                if (g == null)
                {
                    i++;
                    continue;
                }
                float lo = F(g, "minDays", 1f);
                float need = S(g, "kind") is "" or "Time" ? Math.Max(lo, F(g, "days", 3f)) : lo;
                least += need;
                C(F(g, "timeoutDays", 30f) >= need || S(g, "timeoutPasses") == "true" || g.Element("or") != null,
                    $"{Name(arc)}: stage {i} may open before it times out");
                C(F(g, "level", 0f) <= 20f, $"{Name(arc)}: stage {i} waits for a skill level someone can reach");
                i++;
            }
            C(least <= F(arc, "maxDays", 60f), $"{Name(arc)}: its stages' least days ({least}) within its most ({F(arc, "maxDays", 60f)})");
        }
        int roles = 0, lists = 0;
        foreach (var type in frames)
            foreach (var d in All(type))
            {
                foreach (var role in new[] { "who", "dreamer", "roleA", "roleB" })
                {
                    var r = d.Element(role);
                    if (r == null) continue;
                    roles++;
                    C(F(r, "minAge", 0f) <= F(r, "maxAge", 9999f), $"{Name(d)}: {role}, an age someone can be");
                    C(S(r, "child") != "true" || F(r, "minAge", 0f) < 13f, $"{Name(d)}: {role}, a child of an age children are");
                    foreach (var t in r.Element("thoughts")?.Elements("li") ?? Enumerable.Empty<XElement>())
                        C(ThoughtExists(t.Value.Trim()), $"{Name(d)}: {role} waits on the memory {t.Value.Trim()}, which is in the player's game");
                }
                foreach (var listName in new[] { "afterThoughts", "aMemories", "bMemories" })
                    foreach (var t in d.Element(listName)?.Elements("li") ?? Enumerable.Empty<XElement>())
                    {
                        lists++;
                        C(ThoughtExists(t.Value.Trim()), $"{Name(d)}: after the memory {t.Value.Trim()}, which is in the player's game");
                    }
                foreach (var t in d.Element("triggers")?.Elements("li").SelectMany(x => x.Element("thoughts")?.Elements("li") ?? Enumerable.Empty<XElement>()) ?? Enumerable.Empty<XElement>())
                {
                    lists++;
                    C(ThoughtExists(t.Value.Trim()), $"{Name(d)}: comes up after the memory {t.Value.Trim()}, which is in the player's game");
                }
                foreach (var s in d.Element("sparks")?.Elements("li").Select(x => x.Value.Trim()).Where(x => x.StartsWith("thought:")) ?? Enumerable.Empty<string>())
                {
                    lists++;
                    C(ThoughtExists(s.Substring(8)), $"{Name(d)}: sparked by {s}, which is in the player's game");
                }
            }
        C(roles > 300 && lists > 300, $"the roles and the memories triggers wait on are read ({roles}, {lists})");
        foreach (var g in All("AspirationDef").Where(d => S(d, "workerClass").Contains("AspirationWorker_Skill")))
            C(F(g, "level", 15f) <= 20f, $"{Name(g)}: a skill level someone can reach");
        foreach (var a in All("AmbitionDef"))
            foreach (var li in a.Element("goals")?.Elements("li") ?? Enumerable.Empty<XElement>())
                C(F(li, "level", 0f) <= 20f, $"{Name(a)}: its goal's skill level can be reached");
        foreach (var q in All("QuirkDef"))
        {
            bool trigger = new[] { "afterThoughts", "afterSeen", "whileIll" }.Any(x => q.Element(x)?.Elements("li").Any() == true)
                           || new[] { "afterBattle", "afterDowned", "afterOmen", "byNature", "afterHurt" }.Any(x => S(q, x) == "true");
            bool practice = q.Element("practice")?.Elements("li").Any() == true;
            bool byName = allCode.Contains("\"" + Name(q) + "\"") || allXml.Contains("<quirk>" + Name(q) + "</quirk>");
            C(trigger || practice || byName, $"{Name(q)}: something brings the quirk");
            C(S(q, "onlyFromPractice") != "true" || practice, $"{Name(q)}: a quirk only from its work names the work");
        }
        // The dead names put right: the wish for something new to do came up after a memory the game doesn't have.
        var fun = Def("WishDef", "Council_Wish_RecreationVariety");
        var funThoughts = fun?.Element("triggers")?.Descendants("thoughts").SelectMany(x => x.Elements("li")).Select(x => x.Value).ToList() ?? new List<string>();
        C(funThoughts.Contains("NeedOutdoors") && funThoughts.Contains("Council_DlmS_CabinFever") && !funThoughts.Contains("CabinFever"),
            "something new to do for fun comes up with cabin fever: the game's cooped-up mood or the council's own");
        C(!allXml.Contains("<li>MyFriendDied</li>"), "no moment waits on a friend's death by a memory the game doesn't have");
        C(File.Exists(Path.Combine(root, "Tools", "lives_coverage.py")) && File.ReadAllText(Path.Combine(root, "docs", "review-lives-2.md")).Contains("<!-- lives_coverage: begin -->"),
            "the coverage report and its measured part");

        // ================= Round 11's people =================

        var r11 = Code("Arcs/Round11People.cs");
        // The kitchen bed: a crop the growers can sow here by the game's own rule.
        C(R11PMath.CropAllowed(true, false, false, false) && !R11PMath.CropAllowed(false, false, false, false) && !R11PMath.CropAllowed(true, true, false, false)
          && !R11PMath.CropAllowed(true, false, true, false) && !R11PMath.CropAllowed(true, false, false, true),
            "the bed's crop: one the game lets a zone be set to, never one for poisoned ground, the dark or a cave");
        C(Between(r11, "private static bool Sowable(", "public static ThingDef Crop(").Contains("Command_SetPlantToGrow.IsPlantAvailable(d, map)")
          && Between(r11, "public static ThingDef Crop(", "private static bool GoodGround(").Contains("!Sowable(d, map)"),
            "the bed's and the new field's crop read through the game's own rule for a growing zone");
        // The hound: a hunter the animal takes as its master.
        var hound = Between(r11, "public class R11PArcWorker_Hound", "public class R11PEffect_Hound");
        C(hound.Contains("TrainableUtility.CanBeMaster(p, a)"), "the hound's hunter is one the animal can take as its master (the game's own rule)");
        C(Between(r11, "public class R11PEffect_Hound", "public class R11PArcWorker_Seat").Contains("TrainableUtility.CanBeMaster(p, pet)"), "and only then made its master");
        // The seat: one going up counts.
        C(Between(r11, "public static bool SeatOutside(", "public static IntVec3 SeatCell(").Contains("ThingRequestGroup.BuildingFrame"), "a seat going up counts as the seat outside");
        // Talked round: the warden's own visits to this prisoner.
        var talked = Def("ArcDef", "Rimfolk_R11P_Arc_TalkedRound");
        var firstGate = talked?.Element("stages")?.Elements("li").FirstOrDefault()?.Element("gate");
        C(S(firstGate, "kind") == "Custom", "talked round waits on the warden's own visits (the record of chats is with anyone)");
        var tr = Between(r11, "public class R11PArcWorker_TalkedRound", "// Wishes");
        C(tr.Contains("R11PMath.WardenChat(def?.defName)") && tr.Contains("pi.Concerns(x) || !pi.Concerns(arc.pawn)") && tr.Contains("if (arc.stage == 0) return x.IsPrisonerOfColony && Visited(arc, x);"),
            "the visits counted are the game's warden's chats between the two, from the play log");
        C(R11PMath.WardenChat("BuildRapport") && R11PMath.WardenChat("RecruitAttempt") && !R11PMath.WardenChat("Chitchat") && !R11PMath.WardenChat(null), "a warden's chat is wearing down resistance or a try to recruit");
        C(!R11PMath.TalkedEnough(1) && R11PMath.TalkedEnough(2), "two visits are the first visits");
        string key = R11PMath.ChatsKey(1, 4021, 37.5f);
        C(R11PMath.ReadChats(key, out int ch, out int seen, out float rec) && ch == 1 && seen == 4021 && Math.Abs(rec - 37.5f) < 0.01f, "what the story keeps of the visits reads back (" + key + ")");
        C(!R11PMath.ReadChats(null, out ch, out seen, out rec) && ch == 0 && seen == -1 && rec == 0f && !R11PMath.ReadChats("nearly", out _, out _, out _),
            "an older story's tag reads as nothing counted");
        // The path: the floor that lies on the way, only those cells named.
        C(R11PMath.PathFloorScore(12, false, 50f) > R11PMath.PathFloorScore(8, true, 1f), "the floor that lies on more of the way first (soft ground takes no stone)");
        C(R11PMath.PathFloorScore(10, true, 30f) > R11PMath.PathFloorScore(10, false, 1f) && R11PMath.PathFloorScore(10, false, 2f) > R11PMath.PathFloorScore(10, false, 20f),
            "then stone, then the cheapest");
        C(R11PMath.PathFloorScore(0, true, 1f) <= 0f, "and none that lies on none of it");
        var path = Between(r11, "public class R11PWishWorker_Path", "public class R11PWishWorker_ShowRound");
        C(path.Contains("var layable = floor == null") && path.Contains("R11PMath.PathWorth(way.Count, layable.Count)") && path.Contains("LifeNewMath.Encode(layable.Select"),
            "the path wish names only the cells its floor can be laid on, and enough of them to be met");
        C(path.Contains("c.GetTerrain(map)?.affordances?.Contains(need)") && !path.Contains("DilemmaEffect_SoftGround.Floor"), "its floor chosen by the ground's own footing");
        // The newcomer: asked about once at a time.
        var show = Between(r11, "public class R11PWishWorker_ShowRound", "public class R11PWishWorker_WildFruit");
        C(show.Contains("private static bool AskedAbout(Pawn o) => CouncilGameComponent.Instance?.OpenWishes.Any(w => w.other == o)") && show.Contains("&& !AskedAbout(o)"),
            "a newcomer already the one an open wish is about isn't sent for again");
        // The gift: handed over, then set in the friend's room.
        var gift = Between(r11, "public class R11PWishWorker_Gift", "// Effects for the round's callers");
        C(gift.Contains("!(t is MinifiedThing && t.IsForbidden(Faction.OfPlayer))"), "the gift is met once it is out of the hand-over");
        C(gift.Contains("public override void OnMet(Wish w)") && gift.Contains("GenConstruct.PlaceBlueprintForInstall(piece, cell, map, rot, Faction.OfPlayer)")
          && gift.Contains("InstallBlueprintUtility.ExistingBlueprintFor(m) == null") && gift.Contains("R9PArcWorker_Hall.HasArt(room)"),
            "then planned for the friend's own room, for the colony's own people to set up");
        var words = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round11_People.xml"));
        C(Regex.IsMatch(words, @"<CC_R11P_GiftToRoom>[^<—!]+</CC_R11P_GiftToRoom>"), "its message, plain");
        return n;
    }
}
