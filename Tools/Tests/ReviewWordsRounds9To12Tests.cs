using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

/// <summary>
/// The review of the words of content rounds 9 to 12 (docs/review-words-rounds-9-to-12.md), against the player's text rules
/// (CLAUDE.md, "Plain, neutral text", "Every age", "Spoken bubble lines are one sentence", "Events and answers show on the map
/// as accurately as possible"). What one pass fixed by hand, kept by a check: each age's lines in its own means (nothing
/// electric in a tribal or medieval line, no old words or low-tech things in an industrial or spacer one) in the rounds'
/// events, camps, world events, missions, callers and encounters as well as in the council's questions; no old turns
/// (physic, simples, ells, "in good ink", "sits ill") in the rounds' plain or flavour text; no he or she for a person the code
/// names freely; no line where both sides of a question speak in the same memo verb ("A proposes ... B proposes"); a world
/// event's ending that names its event once ("the fever of the marsh fever"); the round 10 quests' and storylines' people
/// talking as people do; the winter rule's words saying the meal orders stay paused until resumed, as the code leaves them;
/// the dusk watch's words saying the gate, where the answer sends its colonist. The colonists' own lives are left out (another
/// piece writes them).
/// </summary>
public static class ReviewWordsRounds9To12Tests
{
    private static readonly HashSet<string> Low = new HashSet<string>
    {
        "tribal", "medieval", "lowtech", "age0", "age1", "theirtribal", "theirmedieval", "theirlowtech", "their:tribal", "their:medieval", "their:lowtech",
    };

    private static readonly HashSet<string> High = new HashSet<string>
    {
        "industrial", "spacer", "!lowtech", "age2", "age3", "theirindustrial", "theirspacer", "theirhightech", "their:industrial", "their:spacer", "their:hightech",
    };

    private static readonly Regex HighOnly = new Regex(
        @"\b(guns?|rifles?|pistols?|electric\w*|batter(y|ies)|radios?|comms|computers?|solar|generators?|turrets?|freezers?|shuttles?|spaceships?|starships?|glitterworlds?|trucks?|engines?|scanners?|sensors?|drones?)\b",
        RegexOptions.IgnoreCase);

    private static readonly Regex OldWords = new Regex(
        @"\b(hath|doth|dost|hast|thee|thou|thy|thine|ye|needeth|meaneth|asketh|saith|unto|verily|nay|aye|methinks|forsooth|wherefore|betwixt|mayhap|as it ought|sits ill|in drink|physic|simples|good ink)\b",
        RegexOptions.IgnoreCase);

    private static readonly Regex LowOnly = new Regex(@"\b(huts?|thatch\w*|wattle|shaman\w*)\b", RegexOptions.IgnoreCase);

    private static readonly Regex OldTurns = new Regex(@"\b(simples|ells|physic|in good ink|drank too deep|is in drink|sits ill|as it ought|counsels)\b", RegexOptions.IgnoreCase);

    private static readonly Regex Pronoun = new Regex(@"\b(he|she|him|his|her|hers|himself|herself|beard|alewife)\b", RegexOptions.IgnoreCase);

    private static readonly Regex Person = new Regex(@"\{(X|A|B|C|PAWN|OTHER|FRIEND)_\w+\}|\{(DEAD|GIVER|HOST)\}");

    private static readonly Regex Memo = new Regex(@"\{[AB]_nameDef\} (proposes|recommends|suggests|requests)\b");

    private static readonly Regex Stiff = new Regex(@"\b(I will|I am|we will|do not|does not|that is|I had not|you will|will not)\b", RegexOptions.IgnoreCase);

    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the words of content rounds 9 to 12: " + what);
        }

        if (root == null)
        {
            C(false, "the mod's folder is found");
            return n;
        }

        // A line's tags (its first [..] block, each alternative of each tag) and its words without them.
        (HashSet<string> alts, string body) Split(string text)
        {
            var m = Regex.Match(text, @"^\[([^\]]*)\]\s*");
            var alts = new HashSet<string>(m.Success
                ? m.Groups[1].Value.Split(',').SelectMany(t => t.Split('|')).Select(a => a.Trim().ToLowerInvariant())
                : Enumerable.Empty<string>());
            return (alts, m.Success ? text.Substring(m.Length) : text);
        }
        IEnumerable<string> Texts(XDocument doc) => doc.Descendants().Where(e => !e.HasElements).Select(e => e.Value.Trim()).Where(t => t.Contains(' '));

        var all = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).ToDictionary(f => f, f => XDocument.Load(f));
        var rounds = all.Where(kv => Regex.IsMatch(Path.GetFileName(kv.Key), @"Round(9|10|11|12)_") && !Regex.IsMatch(Path.GetFileName(kv.Key), @"_Lives_|_Together_|_Dreams"))
            .ToDictionary(kv => kv.Key, kv => kv.Value);
        C(rounds.Count >= 24, $"the rounds' files are read, the colonists' own lives left out ({rounds.Count})");

        // ---- Each age's lines in its own means, in every kind of piece the rounds wrote ----
        var wrong = new List<string>();
        int aged = 0;
        foreach (var (file, doc) in rounds)
            foreach (var t in Texts(doc))
            {
                var (alts, body) = Split(t);
                bool low = alts.Overlaps(Low) && !alts.Overlaps(High), high = alts.Overlaps(High) && !alts.Overlaps(Low);
                if (low || high) aged++;
                if (low && HighOnly.IsMatch(body)) wrong.Add(Path.GetFileName(file) + ": something electric in a low-tech line, " + HighOnly.Match(body).Value);
                if (high && OldWords.IsMatch(body)) wrong.Add(Path.GetFileName(file) + ": an old word in an electric age's line, " + OldWords.Match(body).Value);
                if (high && LowOnly.IsMatch(body)) wrong.Add(Path.GetFileName(file) + ": a low-tech thing in an electric age's line, " + LowOnly.Match(body).Value);
            }
        C(aged >= 550, $"the rounds' lines of one age are read ({aged})");
        C(wrong.Count == 0, "each age's lines in its own means: " + string.Join("; ", wrong.Take(8)));

        // ---- No old turns in the industrial and spacer lines of any piece (the council's questions' new openings among them) ----
        var oldHigh = new List<string>();
        foreach (var (file, doc) in all)
            foreach (var t in Texts(doc))
            {
                var (alts, body) = Split(t);
                if (alts.Overlaps(High) && !alts.Overlaps(Low) && OldWords.IsMatch(body)) oldHigh.Add(Path.GetFileName(file) + ": " + OldWords.Match(body).Value);
            }
        C(oldHigh.Count == 0, "no old turn in an industrial or spacer line anywhere: " + string.Join("; ", oldHigh.Take(8)));

        // ---- Plain or flavour, no old turns in the rounds' text (the medieval voice is the letters' and the faiths') ----
        var turns = rounds.SelectMany(kv => Texts(kv.Value).Where(t => OldTurns.IsMatch(t)).Select(t => Path.GetFileName(kv.Key) + ": " + OldTurns.Match(t).Value)).ToList();
        C(turns.Count == 0, "no old turns (physic, simples, ells, in good ink, sits ill, counsels): " + string.Join("; ", turns.Take(8)));

        // ---- No he or she for a person the code names freely ----
        var gendered = rounds.SelectMany(kv => Texts(kv.Value).Where(t => Person.IsMatch(t) && Pronoun.IsMatch(Split(t).body))
            .Select(t => Path.GetFileName(kv.Key) + ": '" + Pronoun.Match(Split(t).body).Value + "' in " + t.Substring(0, Math.Min(70, t.Length)))).ToList();
        C(gendered.Count == 0, "no he, she, her or beard for a person named by a placeholder (their pronoun placeholders instead): " + string.Join("; ", gendered.Take(6)));

        // ---- No line where both sides speak in the same memo verb, anywhere ----
        var memo = all.SelectMany(kv => Texts(kv.Value).Where(t =>
        {
            var verbs = Memo.Matches(t).Select(m => m.Groups[1].Value).ToList();
            return verbs.Count >= 2 && verbs.Distinct().Count() == 1;
        }).Select(t => Path.GetFileName(kv.Key) + ": " + t.Substring(0, Math.Min(80, t.Length)))).ToList();
        C(memo.Count == 0, "no line where A and B both 'propose', 'recommend', 'suggest' or 'request': " + string.Join("; ", memo.Take(6)));

        // ---- A world event's ending names its event once ----
        var doubled = rounds.SelectMany(kv => Texts(kv.Value).Where(t => Regex.IsMatch(t, @"\bThe (fire|fever|herbs|wool) of \{NAME\}"))).ToList();
        C(doubled.Count == 0, "no ending that names its event twice ('the fever of the marsh fever'): " + string.Join("; ", doubled.Take(4)));

        // ---- The round 10 quests' and storylines' people talk as people do: one sentence, contracted ----
        var spoken = new List<string>();
        foreach (var (file, doc) in rounds.Where(kv => kv.Key.Contains("Round10_Quests_Lines") || kv.Key.Contains("Round10_Storylines")))
        {
            foreach (var li in doc.Descendants("lines").SelectMany(l => l.Descendants("li")))
                spoken.Add(Split(li.Value.Trim()).body);
        }
        C(spoken.Count >= 38, $"the quests' and storylines' spoken lines are read ({spoken.Count})");
        var long_ = spoken.Where(s => s.Length > 90 || Regex.IsMatch(s.TrimEnd('.', '?', '!'), @"[.?!]\s+[A-Z{]")).ToList();
        C(long_.Count == 0, "each spoken line one sentence, 90 characters at most: " + string.Join("; ", long_.Take(4)));
        var stiff = spoken.Where(s => Stiff.IsMatch(s)).ToList();
        C(stiff.Count == 0, "spoken lines contracted, as people talk ('I'll', 'don't', 'that's'): " + string.Join("; ", stiff.Take(4)));

        // ---- What the words promise, what the code does ----
        string events12 = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Happenings", "Round12GapsEvents.cs"));
        string keyed12 = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round12_Gaps.xml"));
        string defs12 = File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round12_EventsGaps.xml"));
        var setKey = XDocument.Parse(keyed12).Root!.Element("CC_R12G_PlainMealsSet")?.Value ?? "";
        C(events12.Contains("b.suspended = true") && !events12.Contains("suspended = false") && !setKey.Contains("until the thaw") && setKey.Contains("resumed"),
            "the winter rule pauses the meal orders and nothing resumes them, and its message says they stay paused until resumed");
        C(defs12.Contains("stay paused until someone takes them up again"), "the winter rule's answer says the same");
        var dark = XDocument.Parse(defs12).Descendants("IncidentDef").First(d => d.Element("defName")?.Value == "Rimfolk_Evt_R12G_DarkDoor");
        var watch = dark.Descendants("li").First(li => li.Element("label")?.Value == "A watch at the gate at dusk");
        C(watch.Descendants("li").Any(e => (string)e.Attribute("Class") == "ColonyCouncil.DilemmaEffect_Visit" && e.Element("to")?.Value == "Gate")
          && (watch.Element("outcome")?.Value ?? "").Contains("gate"), "the dusk watch sends its colonist to the gate, and its words say the gate");

        return n;
    }
}
