using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 12, the council's questions in every age (docs/content-round-12-ages.md; the player's rule since 4 November
/// 2026, "nothing is switched off for not being medieval; each feature takes the form of the age", and 2 December 2026, "do
/// another large content expansion &amp; review &amp; improvement"). The second review counted an opening of its own for the
/// tribal and medieval ages on about 190 questions and for the industrial and spacer ages on under 80: the older questions
/// had a low-tech form and fell back to a general one for an electric colony. Now every question with an opening of its own
/// for one age has one for each of the four, read by the game's own rule (LineTags.EraFits with the colony's era tags, as
/// Flavor.AddEraTags gives them); the industrial and spacer forms use no old words and nothing of another age; each new form
/// names only what its question already fills in; and Tools/event_coverage.py's --check holds the rule.
/// </summary>
public static class Round12AgesTests
{
    /// <summary>Questions that can never come in some ages, with why (the same list as Tools/event_coverage.py's AGES_EXEMPT).</summary>
    private static readonly Dictionary<string, string> Exempt = new Dictionary<string, string>
    {
        ["Rimfolk_DlmR8_PowerShort"] = "comes only when the batteries run low, and only an electric colony has batteries",
    };

    private static readonly string[] Ages = { "tribal", "medieval", "industrial", "spacer" };

    private static readonly Regex OldWords = new Regex(
        @"\b(hath|doth|dost|hast|thee|thou|thy|thine|ye|needeth|meaneth|asketh|saith|unto|whilst|verily|nay|aye|methinks|forsooth|wherefore|betwixt|mayhap)\b",
        RegexOptions.IgnoreCase);

    // A short list of what an industrial colony can't make (spacer research and beyond).
    private static readonly Regex SpacerOnly = new Regex(
        @"\b(fabricat\w*|starships?|spaceships?|shuttles?|mechlinks?|mechanitors?|archotech\w*|cryptosleep|nanites?|hologra\w*)\b", RegexOptions.IgnoreCase);

    // A short list of what an electric colony has left behind.
    private static readonly Regex LowOnly = new Regex(@"\b(huts?|thatch\w*|wattle|shaman\w*|sick-pallets?|sick-huts?)\b", RegexOptions.IgnoreCase);

    // A short list of what a colony without electricity can't have (as Flavor.HighTech reads it, in part).
    private static readonly Regex HighOnly = new Regex(
        @"\b(guns?|rifles?|pistols?|electric\w*|batter(y|ies)|radios?|comms|computers?|solar|generators?|turrets?|freezers?|shuttles?|spaceships?|starships?|glitterworlds?)\b",
        RegexOptions.IgnoreCase);

    private static readonly Regex Placeholder = new Regex(@"\{[A-Za-z0-9_]+\}");

    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 12, the council's questions in every age: " + what);
        }

        if (root == null)
        {
            C(false, "the mod's folder is found");
            return n;
        }

        // ---- The colony's era tags, as Flavor.AddEraTags gives them: its age, and lowtech before electricity ----
        HashSet<string> Era(string age) => age == "tribal" || age == "medieval" ? new HashSet<string> { age, "lowtech" } : new HashSet<string> { age };
        C(AgesMath.Tag(WorldAge.Tribal) == "tribal" && AgesMath.Tag(WorldAge.Medieval) == "medieval" && AgesMath.Tag(WorldAge.Industrial) == "industrial"
          && AgesMath.Tag(WorldAge.Spacer) == "spacer", "the ages' tags are the ones the lines are written for");
        bool Fits(string line, string age) => LineTags.EraFits(LineTags.Parse(line), Era(age));
        bool HasEra(string line) => LineTags.Parse(line).era != null;
        C(Fits("[industrial] x", "industrial") && !Fits("[industrial] x", "spacer") && Fits("[!lowtech] x", "spacer") && !Fits("[!lowtech] x", "medieval")
          && Fits("[lowtech] x", "tribal") && Fits("[industrial,drought] x", "industrial") && !HasEra("[drought] x") && HasEra("[spacer,winter] x"),
            "the game's rule: an [industrial] line for an industrial colony only, [!lowtech] for both electric ages, a moment's tag beside the age's");

        // ---- Every council question, with the openings LetterVariantsDefs add to it ----
        var questions = new Dictionary<string, XElement>();
        var openings = new Dictionary<string, List<string>>();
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
                string tag = d.Name.LocalName;
                string name = (string)d.Element("defName") ?? "";
                List<string> Of(string key)
                {
                    if (!openings.TryGetValue(key, out var l)) openings[key] = l = new List<string>();
                    return l;
                }
                // An abstract parent (the paths' and the new ages' bases) is no question of its own.
                if (tag == "ColonyCouncil.DilemmaDef" && name.Length > 0 && (string)d.Attribute("Abstract") != "True")
                {
                    questions[name] = d;
                    Of(name).AddRange(d.Element("texts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>());
                }
                else if (tag == "ColonyCouncil.LetterVariantsDef" && (string)d.Element("dilemma") is string target && target.Length > 0)
                    Of(target).AddRange(d.Element("texts")?.Elements("li").Select(x => x.Value) ?? Enumerable.Empty<string>());
            }
        }
        C(questions.Count >= 360, "the council's questions are read (" + questions.Count + ")");

        // ---- Every question with an opening of its own for one age has one for each of the four ----
        var own = questions.Keys.ToDictionary(q => q, q => new HashSet<string>(Ages.Where(a =>
        {
            var fit = openings[q].Where(t => Fits(t, a)).ToList();
            return fit.Count > 0 && fit.Any(HasEra);
        })));
        var partial = own.Where(kv => kv.Value.Count > 0 && kv.Value.Count < 4 && !Exempt.ContainsKey(kv.Key)).Select(kv => kv.Key + " (none for " + string.Join(", ", Ages.Where(a => !kv.Value.Contains(a))) + ")").ToList();
        C(partial.Count == 0, "every question with an opening of its own for one age has one for each of the four: " + string.Join("; ", partial.Take(10)));
        C(questions.Keys.All(q => Ages.All(a => openings[q].Any(t => Fits(t, a)))), "every question has an opening that fits each age");
        int all4 = own.Count(kv => kv.Value.Count == 4);
        int industrial = own.Count(kv => kv.Value.Contains("industrial")), spacer = own.Count(kv => kv.Value.Contains("spacer"));
        int tribal = own.Count(kv => kv.Value.Contains("tribal")), medieval = own.Count(kv => kv.Value.Contains("medieval"));
        C(all4 >= 192 && industrial >= 192 && spacer >= 192 && Math.Abs(industrial - tribal) <= 5 && Math.Abs(spacer - medieval) <= 5,
            $"the industrial and spacer ages as well kept as the tribal and medieval ones (tribal {tribal}, medieval {medieval}, industrial {industrial}, spacer {spacer}, all four {all4})");
        int ownIndustrial = questions.Keys.Count(q => openings[q].Any(t => Regex.IsMatch(t, @"^\[industrial[\],]")));
        int ownSpacer = questions.Keys.Count(q => openings[q].Any(t => Regex.IsMatch(t, @"^\[spacer[\],]")));
        C(ownIndustrial >= 125 && ownSpacer >= 125, $"an opening written for each of the two electric ages on its own, not only the one [!lowtech] line ({ownIndustrial} industrial, {ownSpacer} spacer)");
        foreach (var (name, why) in Exempt)
            C(questions.ContainsKey(name) && own[name].Contains("industrial") && own[name].Contains("spacer") && !openings[name].Any(t => Fits(t, "tribal") && HasEra(t)),
                name + ": exempt, " + why);
        C(File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Dilemmas", "DilemmaWorkers_Round8.cs")).Contains("R8GCouncil.Power(map)"),
            "the question of the power at night reads the batteries, so it never comes without them");

        // ---- The industrial and spacer forms: no old words, nothing of another age; the low-tech forms nothing electric ----
        var wrong = new List<string>();
        foreach (var (q, lines) in openings)
            foreach (var t in lines.Where(HasEra))
            {
                bool high = Fits(t, "industrial") || Fits(t, "spacer"), low = Fits(t, "tribal") || Fits(t, "medieval");
                string bare = LineTags.Parse(t).text;
                if (high && !low && OldWords.IsMatch(bare)) wrong.Add(q + ": an old word, " + OldWords.Match(bare).Value);
                if (high && !low && LowOnly.IsMatch(bare)) wrong.Add(q + ": a low-tech thing in an electric colony, " + LowOnly.Match(bare).Value);
                if (Fits(t, "industrial") && !Fits(t, "spacer") && SpacerOnly.IsMatch(bare)) wrong.Add(q + ": a spacer thing in an industrial colony, " + SpacerOnly.Match(bare).Value);
                if (low && !high && HighOnly.IsMatch(bare)) wrong.Add(q + ": an electric thing in a colony without electricity, " + HighOnly.Match(bare).Value);
            }
        C(wrong.Count == 0, "each age's openings in its own means: " + string.Join("; ", wrong.Take(10)));

        // ---- Each age's form names only what its question fills in, in plain words ----
        var unknown = new List<string>();
        var unplain = new List<string>();
        foreach (var (q, d) in questions)
        {
            var known = new HashSet<string>();
            foreach (var t in openings[q].Where(t => !Regex.IsMatch(t, @"^\[(industrial|spacer)[\],]"))) known.UnionWith(Placeholder.Matches(t).Select(m => m.Value));
            foreach (var x in d.Element("options")?.Descendants() ?? Enumerable.Empty<XElement>())
                if (!x.HasElements) known.UnionWith(Placeholder.Matches(x.Value).Select(m => m.Value));
            var roles = new HashSet<string>(known.Where(k => k.Contains('_')).Select(k => k.Substring(1, k.IndexOf('_') - 1)));
            foreach (var t in openings[q].Where(t => Regex.IsMatch(t, @"^\[(industrial|spacer)[\],]")))
            {
                foreach (var p in Placeholder.Matches(t).Select(m => m.Value).Where(p => !known.Contains(p)))
                {
                    int u = p.IndexOf('_');
                    bool pawnWord = u > 0 && roles.Contains(p.Substring(1, u - 1)) && new[] { "pronoun", "objective", "possessive", "nameDef", "labelShort" }.Contains(p.Substring(u + 1, p.Length - u - 2));
                    if (!pawnWord) unknown.Add(q + ": " + p);
                }
                string bare = LineTags.Parse(t).text;
                if (bare.Contains('—') || bare.Contains('!') || Regex.IsMatch(bare, @"\bin (\d+|a|two|three|four|five) (days?|hours?)\b|\d+ (days?|hours?)\b")
                    || Regex.IsMatch(bare, @"(^|[.?]\s+|\\n)\{[A-Z]+_(pronoun|possessive|objective)\}"))
                    unplain.Add(q + ": " + bare.Substring(0, Math.Min(60, bare.Length)));
            }
        }
        C(unknown.Count == 0, "the industrial and spacer forms name only what their question fills in: " + string.Join("; ", unknown.Take(10)));
        C(unplain.Count == 0, "the industrial and spacer forms in plain words: no dash of that kind, no exclamation, no countdown, no sentence begun with a pronoun: " + string.Join("; ", unplain.Take(5)));

        // ---- A question whose openings all speak to a moment has its age forms for each moment ----
        var rite = openings.TryGetValue("Rimfolk_Ties_HardSeasonRite", out var riteLines) ? riteLines : new List<string>();
        C(new[] { "[industrial,drought]", "[industrial,winter]", "[spacer,drought]", "[spacer,winter]" }.All(t => rite.Any(l => l.StartsWith(t))),
            "the rite in a hard season: an industrial and a spacer form for the drought and for the cold, as its other openings are");
        var customs = new[] { "Council_Dilemma_RainWelcome", "Council_Dilemma_TreeSinging" };
        C(customs.All(c => new[] { "[tribal]", "[medieval]", "[industrial]", "[spacer]" }.All(t => openings[c].Any(l => l.StartsWith(t)))),
            "the rain welcome and the tree-singing, which had only a tribal form, have the medieval one too");

        // ---- The coverage tool holds the rule, and the notes say what was done ----
        string tool = File.ReadAllText(Path.Combine(root, "Tools", "event_coverage.py"));
        C(tool.Contains("AGES_EXEMPT") && tool.Contains("def partial_ages(res)") && Exempt.Keys.All(tool.Contains) && Regex.IsMatch(tool, @"""--check"" in args and \([^)]*partial\)"),
            "Tools/event_coverage.py --check fails on a question with some ages' own openings but not all four, the same few exempt");
        string notes = Path.Combine(root, "docs", "content-round-12-ages.md");
        C(File.Exists(notes) && File.ReadAllText(notes).Contains("Rimfolk_DlmR8_PowerShort") && File.ReadAllText(notes).Contains("event_coverage.py"),
            "the round's notes: what was written, per file, and what could not take a form and why");
        return n;
    }
}
