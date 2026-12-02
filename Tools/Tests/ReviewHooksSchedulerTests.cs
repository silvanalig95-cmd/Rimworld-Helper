using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of Rimfolk's hooks into the game and its clock (2 December 2026, docs/review-hooks-scheduler.md): every
/// transpiler fails softly and says so (the game's method left as it was, said once in the log, the self-check listing the
/// hook as not applied or as working another way); every hook on another mod's method stands down with its reason; no
/// catch in a hook hides a failure without a word; no log key holds a colonist's name, a tick or a place, so a fault is
/// said once and not once per colonist; no periodic pass keeps a tick of the hour of its own outside Sched; and the fixes
/// the review made, each kept.
/// </summary>
public static class ReviewHooksSchedulerTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the hooks and the clock: " + what);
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
        var files = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Replace('\\', '/').Contains("/obj/") && !f.Replace('\\', '/').Contains("/bin/"))
            .ToDictionary(f => Path.GetRelativePath(src, f).Replace('\\', '/'), File.ReadAllText);

        // ================= Every hook class, read from the source =================

        // Read with the comments blanked (each character kept in its place), so a doc comment's words never pass for code;
        // the raw body is kept beside it for what the comments say.
        var code = files.ToDictionary(kv => kv.Key, kv => BlankComments(kv.Value));
        var hooks = new List<(string file, string name, string body)>();
        var rawBodies = new Dictionary<string, string>();
        var targets = new Dictionary<string, string>();
        foreach (var (file, text) in code)
            foreach (Match m in Regex.Matches(text, @"\bclass\s+(\w+)[^{;]*\{"))
            {
                string attributes = HarmonyAttributes(text, m.Index);
                if (attributes == null) continue;
                int open = m.Index + m.Length - 1, close = MatchBrace(text, open);
                hooks.Add((file, m.Groups[1].Value, text.Substring(open, close - open + 1)));
                rawBodies[m.Groups[1].Value] = files[file].Substring(open, close - open + 1);
                var target = Regex.Match(attributes, @"HarmonyPatch\((.+?)\)\]", RegexOptions.Singleline);
                if (target.Success) targets[m.Groups[1].Value] = Regex.Replace(target.Groups[1].Value, @"\s+", "");
            }
        C(hooks.Count >= 500, $"every Harmony hook class read ({hooks.Count})");
        C(hooks.Select(h => h.name).Distinct().Count() == hooks.Count, "each hook class has a name of its own");

        // ================= Transpilers: soft, said once, never shown as applied when they found nothing =================

        var transpilers = hooks.Where(h => Regex.IsMatch(h.body, @"\bTranspiler\s*\(")).ToList();
        C(transpilers.Count >= 6, $"the transpilers found ({transpilers.Count})");
        foreach (var (file, name, body) in transpilers)
        {
            C(body.Contains("RimfolkPatches.Transpiled(nameof(" + name + ")"), $"{name} ({file}) reports whether it found the game's code it changes");
            C(Regex.IsMatch(body, @"catch \(Exception \w+\)"), $"{name} catches a failure of its own, so another mod's later patch of the same method never fails through it");
            C(!body.Contains("MoveLabelsTo(") && !body.Contains("MoveBlocksTo("),
                $"{name} copies the game's labels rather than moving them, so the instructions can be handed back as they were");
            C(!Regex.IsMatch(body, @"\byield return\b"), $"{name} works on a list, so it knows whether it found its code before it hands it back");
        }
        var patches = Code("Patches/RimfolkPatches.cs");
        C(patches.Contains("public static void Transpiled(string patchClass, bool found, string withoutIt, bool fallback = false)")
          && patches.Contains("if (toldUnmatched.Add(patchClass)) Log.Warning(\"[Rimfolk] \" + withoutIt);") && patches.Contains("Unmatched.Remove(patchClass);"),
            "a transpiler that found nothing is said once in the log, and forgotten when a later run finds its code");
        C(Regex.IsMatch(patches, @"if \(Unmatched\.TryGetValue\(type\.Name, out var miss\) && !miss\.fallback\)\s*\{\s*Failed\.Add\(type\.Name\);"),
            "a hook whose transpiler found nothing, with no other way to work, is counted as not applied");
        var selfCheck = Code("UI/SelfCheck.cs");
        C(selfCheck.Contains("RimfolkPatches.Applied.Where(n => !unmatched.ContainsKey(n))") && selfCheck.Contains("\"Working another way: \"")
          && selfCheck.Contains("RimfolkPatches.Failed.Concat(RimfolkPatches.Applied.Where(n => unmatched.TryGetValue(n, out var m) && !m.fallback))"),
            "the self-check never lists a hook whose transpiler found nothing as applied, even when it missed only after another mod patched the method");

        // ================= Hooks on other mods: a Prepare and a reason to stand down =================

        // A Prepare that only checks the game's own method: when it says no, the hook is rightly listed as failed.
        var gameOnly = new HashSet<string> { "Patch_RoleClothesChoose", "Patch_RoleClothesPool", "Patch_SaintsWord", "Patch_NeedsTabMoodSummary", "Patch_FaceEngineRedrawn" };
        foreach (var (file, name, body) in hooks)
        {
            bool prepare = Regex.IsMatch(body, @"\bbool Prepare\s*\(");
            bool why = body.Contains("StandsDownWhy()");
            bool byName = Regex.IsMatch(body, @"AccessTools\.TypeByName\(|GenTypes\.GetTypeInAnyAssembly\(|ModsConfig\.IsActive\(|People\.ModActive\(");
            if (Regex.IsMatch(body, @"\bTargetMethods?\s*\(") && byName)
                C(prepare && why, $"{name} ({file}) finds another mod's method by name: patched only with its mod, and standing down with its reason without it");
            if (prepare && !why)
            {
                C(gameOnly.Contains(name), $"{name} ({file}) has a Prepare and says why it stands down (the self-check lists it as standing down, not as failed)");
                C(!byName, $"{name}'s Prepare checks only the game's own method");
            }
        }

        // ================= One method, several hooks that hold it back =================

        // A prefix that holds back the game's method (an incident put in the queue for later) stands aside when an earlier one
        // already did, so the same thing is never held twice (a raid queued by two warnings would have come twice).
        var skippers = hooks.Where(h => targets.ContainsKey(h.name) && Regex.IsMatch(h.body, @"static bool Prefix\("))
            .GroupBy(h => targets[h.name]).Where(g => g.Count() > 1).ToList();
        C(skippers.Any(g => g.Key.Contains("Storyteller.TryFire")), "the storyteller's fire read with its several prefixes");
        foreach (var g in skippers)
            foreach (var (file, name, body) in g)
                C(Regex.IsMatch(body, @"bool __runOriginal\)\s*\{\s*if \(!__runOriginal\) return false;"),
                    $"{name} ({file}) stands aside when another of Rimfolk's prefixes on {g.Key} already held the game's method back");

        // ================= No silent catch inside a hook =================

        foreach (var (file, name, _) in hooks)
            foreach (Match m in Regex.Matches(rawBodies[name], @"catch(\s*\([^)]*\))?\s*\{(?<inside>[^{}]*)\}"))
            {
                string inside = m.Groups["inside"].Value;
                if (inside.Trim().Length > 0 && !Regex.IsMatch(inside, @"^\s*(//[^\n]*\s*)+$")) continue;
                C(inside.Contains("//"), $"an empty catch in {name} ({file}) says what stands in its place");
            }
        C(Regex.IsMatch(Code("Harm/HuntsBite.cs"), @"catch \(Exception e\)\s*\{\s*//[^\n]*\n\s*CouncilLog\.ErrorOnce\(""the hunts' game turning: its chance"", e\);"),
            "the hunts' turning chance says once when it fails, the game's own chance standing");

        // ================= Log keys: a fault said once, not once per colonist =================

        var changing = new Regex(@"\bLabelShort\b|\bLabelCap\b|\bNameShortColored\b|\bNameFullColored\b|\bThingID\b|\bthingIDNumber\b|\bTicksGame\b|\bTicksAbs\b|\.Position\b|GetUniqueLoadID\(|\bnow\b|\btick\b");
        // The words inside a plain string are the message's own; what is joined to them is what changes.
        string Joined(string arg) => Regex.Replace(arg, @"(?<![$@])""(?:[^""\\]|\\.)*""", "\"\"");
        int keys = 0;
        foreach (var (file, text) in code)
        {
            foreach (Match m in Regex.Matches(text, @"CouncilLog\.(ErrorOnce|WarnOnce)\("))
            {
                keys++;
                string first = FirstArgument(text, m.Index + m.Length);
                C(!changing.IsMatch(Joined(first)), $"the log key in {file} holds no name, tick or place: {first}");
            }
            foreach (Match m in Regex.Matches(text, @"(?<!Council)Log\.(ErrorOnce|WarningOnce)\("))
            {
                var args = Arguments(text, m.Index + m.Length);
                if (args.Count < 2) continue;
                C(!changing.IsMatch(Joined(args[1])), $"the game's once-log key in {file} holds no name, tick or place: {args[1]}");
            }
        }
        C(keys > 3000, $"every once-log read ({keys})");
        var mod = Code("ColonyCouncilMod.cs");
        int about = mod.IndexOf("public static void ErrorOnce(string context, Exception e, string about)", StringComparison.Ordinal);
        C(about > 0 && mod.IndexOf("(\"ColonyCouncil\" + context).GetHashCode()", about, StringComparison.Ordinal) > about,
            "a colonist's name goes in the first message only, the key from the context alone");
        foreach (var (file, context) in new[]
                 {
                     ("ColonistBar/BarBadges.cs", "colonist bar badges"), ("Harm/HarmFour.cs", "harm four: a colonist's hour"), ("Harm/HarmFive.cs", "harm five: a colonist's hour"),
                     ("Harm/HarmSix.cs", "harm six: a colonist's hour"), ("Harm/HarmSeven.cs", "harm seven: a colonist's hour"), ("Harm/WorkHurts.cs", "harm: a colonist's work"),
                     ("Hud/HudWork.cs", "work panel: a colonist"), ("Hud/HudHealth.cs", "health panel: a colonist"), ("Social/Autonomy.cs", "autonomy: a colonist")
                 })
            C(Regex.IsMatch(Code(file), @"CouncilLog\.ErrorOnce\(""" + Regex.Escape(context) + @""", \w+, p\.LabelShort\);"), $"{file} says a fault once, with the first colonist it failed for");
        C(Regex.IsMatch(Code("Ambitions/Ambitions.cs"), @"catch \(System\.Exception e\)\s*\{\s*//[^\n]*\n\s*CouncilLog\.ErrorOnce\(""ambition helped by a wish: the wish's room"", e\);"),
            "a wish's room that can't be read for the ambition is said once, not hidden for good");

        // ================= The fixes to the hooks =================

        C(Code("Integrations/GuestHelp.cs").Contains("internal static bool MinorDoctor(Pawn p) => p != null && p.Faction != null && !p.Faction.IsPlayer && Any && Strangers.IsHospitalityGuest(p);"),
            "a guest's tending is kept to minor conditions only while guests help out (their settings and the deeper game hooks)");
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        var medicine = Code("Health/MedicineChoicePatches.cs");
        foreach (var cls in new[] { "Patch_SmartMedicineJob", "Patch_SmartMedicineSearch" })
            C(Between(medicine, "public static class " + cls, "\n    }\n").Contains("CouncilLog.ErrorOnce(\"medicine by what is treated: "), $"{cls}'s own reading is caught and said once");
        C(Between(Code("Colonies/HandOverPatches.cs"), "public static class Patch_HandOverGizmo", "private static Gizmo Button").Contains("CouncilLog.ErrorOnce(\"hand-over: the settlement's button\", e);"),
            "the hand-over's button, asked each frame, is caught and said once");
        C(Between(Code("Journeys/RoadFood.cs"), "public static class Patch_RoadFoodButton", "\n    }\n").Contains("CouncilLog.ErrorOnce(\"the food policy on the road: the caravan's button\", e);"),
            "the road food's button, asked each frame, is caught and said once");
        C(Between(Code("Gods/Presence/GodPresenceOwnPatches.cs"), "internal static float Factor(Plant p", "internal static PresencePlant Kind").Contains("CouncilLog.ErrorOnce(\"gods: a presence's hand on the plants\", ex);"),
            "a presence's growth, asked for every plant, is caught and said once");
        C(Between(Code("Integrations/MadeForWear.cs"), "public static class Patch_MadeForWearNextJob", "public static void Postfix").Contains("[HarmonyPriority(Priority.VeryLow)]")
          && Between(Code("Integrations/GiddyUpRideOut.cs"), "public static class Patch_RideOutNextJob", "public static void Postfix").Contains("[HarmonyPriority(Priority.Last)]"),
            "a piece made for someone is put on before riding out is decided, so a beast is only sent for the job a colonist ends up with");
        C(Code("Immersion/MoodBubbleText.cs").Contains("!RimfolkPatches.On || !(ColonyCouncilMod.Settings?.moodBubbleText ?? true)")
          && Code("UI/WorldEventsCorner.cs").Contains("s.worldEventsCorner && RimfolkPatches.On"), "the mood bubbles' words and the world events above the letters stand down with the deeper game hooks");
        var magic = Code("Peoples/Magic/PeoplesMagicPatches.cs");
        C(Regex.Matches(magic, @"public static string StandsDownWhy\(\) => PeoplesMagic\.Loaded \? """" : ""A RimWorld of Magic isn't loaded"";").Count == 2,
            "the peoples' magic hooks stand down without A RimWorld of Magic, not listed as failed");

        // ================= The clock =================

        foreach (var (file, text) in code)
            foreach (Match m in Regex.Matches(text, @"override void (GameComponentTick|MapComponentTick|WorldComponentTick)\(\)\s*\{"))
            {
                int open = m.Index + m.Length - 1;
                string body = text.Substring(open, MatchBrace(text, open) - open + 1);
                foreach (Match t in Regex.Matches(body, @"%\s*(GenDate\.TicksPerHour|Sched\.HourTicks|HourTicks|2500)\s*(==|!=)\s*([\w.]+)"))
                    C(t.Groups[3].Value.StartsWith("Sched."), $"{file}'s tick keeps to a tick of the hour in Sched, not one of its own ({t.Value})");
            }
        var links = Code("Integrations/ModLinks.cs");
        C(links.Contains("if (!Sched.Hourly(now, Sched.Health)) return;") && links.Contains("using var clock = PassClock.Time(Pass.ModLinks);") && !links.Contains("917"),
            "the links with other mods run on the health stories' tick of the hour, timed on the clock, no longer on a tick of their own that fell on the news' tick of the cycle");
        C(PassTable.All.Any(p => p.pass == Pass.ModLinks && p.slot == nameof(Sched.Health) && p.period == Sched.HourTicks && p.offset == Sched.Health),
            "the clock's table has the links' pass on Sched.Health");
        C(File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Clock.xml")).Contains("<CC_Clock_Pass_ModLinks>"), "the links' pass has its name on the clock");
        var camp = Between(Code("Camps/CampTracker.cs"), "public override void GameComponentTick()", "foreach (var c in All.ToList())");
        int every = camp.IndexOf("Sched.Every(now, Sched.RareTicks, Sched.RareCamp)", StringComparison.Ordinal), any = camp.IndexOf("homes.Any(", StringComparison.Ordinal);
        C(every >= 0 && any > every, "the camps' look over the homes comes after the tick of the cycle, not on every tick");

        // ================= The review's page =================

        string page = Path.Combine(root, "docs", "review-hooks-scheduler.md");
        C(File.Exists(page), "the review's page is kept");
        if (File.Exists(page))
        {
            string doc = File.ReadAllText(page);
            C(doc.Contains("| File | Hook | Target | Kind | Gate | Status |"), "its table of the hooks");
            foreach (var (_, name, _) in transpilers) C(doc.Contains(name), $"the page names the transpiler {name}");
        }
        return n;
    }

    /// <summary>The text with every comment's characters turned to spaces (line ends kept), strings left as they are.</summary>
    private static string BlankComments(string s)
    {
        var b = new System.Text.StringBuilder(s);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"')
            {
                i = StringEnd(s, i);
                continue;
            }
            if (c == '\'')
            {
                int e = i + 1;
                while (e < s.Length && s[e] != '\'')
                {
                    if (s[e] == '\\') e++;
                    e++;
                }
                i = e;
                continue;
            }
            if (c == '/' && i + 1 < s.Length && (s[i + 1] == '/' || s[i + 1] == '*'))
            {
                int end = s[i + 1] == '/' ? s.IndexOf('\n', i) : s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                end = end < 0 ? s.Length : s[i + 1] == '/' ? end : end + 2;
                for (int k = i; k < end; k++)
                    if (s[k] != '\n' && s[k] != '\r') b[k] = ' ';
                i = end - 1;
            }
        }
        return b.ToString();
    }

    /// <summary>The attributes of the class declared at <paramref name="at"/> when one is a HarmonyPatch (any form, any line), or null.</summary>
    private static string HarmonyAttributes(string s, int at)
    {
        int k = at;
        string all = "";
        bool harmony = false;
        while (true)
        {
            int j = k;
            while (true)
            {
                while (j > 0 && char.IsWhiteSpace(s[j - 1])) j--;
                var w = Regex.Match(s.Substring(Math.Max(0, j - 12), j - Math.Max(0, j - 12)), @"(public|static|internal|sealed|abstract|partial|private)$");
                if (w.Success)
                {
                    j -= w.Length;
                    continue;
                }
                break;
            }
            if (j == 0 || s[j - 1] != ']') return harmony ? all : null;
            int depth = 0, q = j - 1;
            for (; q >= 0; q--)
            {
                if (s[q] == ']') depth++;
                else if (s[q] == '[' && --depth == 0) break;
            }
            if (q < 0) return harmony ? all : null;
            string one = s.Substring(q, j - q);
            if (one.Contains("HarmonyPatch")) harmony = true;
            all = one + all;
            k = q;
        }
    }

    /// <summary>The index of the brace that closes the one at <paramref name="open"/>, past strings, characters and comments.</summary>
    private static int MatchBrace(string s, int open)
    {
        int depth = 0;
        for (int i = open; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
            {
                int e = s.IndexOf('\n', i);
                i = e < 0 ? s.Length : e;
                continue;
            }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
            {
                int e = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = e < 0 ? s.Length : e + 1;
                continue;
            }
            if (c == '"')
            {
                i = StringEnd(s, i);
                continue;
            }
            if (c == '\'')
            {
                int e = i + 1;
                while (e < s.Length && s[e] != '\'')
                {
                    if (s[e] == '\\') e++;
                    e++;
                }
                i = e;
                continue;
            }
            if (c == '{') depth++;
            else if (c == '}' && --depth == 0) return i;
        }
        return s.Length - 1;
    }

    private static int StringEnd(string s, int i)
    {
        bool verbatim = i > 0 && (s[i - 1] == '@' || i > 1 && s[i - 2] == '@');
        for (int e = i + 1; e < s.Length; e++)
        {
            if (verbatim)
            {
                if (s[e] != '"') continue;
                if (e + 1 < s.Length && s[e + 1] == '"')
                {
                    e++;
                    continue;
                }
                return e;
            }
            if (s[e] == '\\')
            {
                e++;
                continue;
            }
            if (s[e] == '"') return e;
        }
        return s.Length - 1;
    }

    /// <summary>The call's arguments from just after its opening bracket, split at the top level.</summary>
    private static List<string> Arguments(string s, int from)
    {
        var args = new List<string>();
        int depth = 0, start = from;
        for (int i = from; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"')
            {
                i = StringEnd(s, i);
                continue;
            }
            if (c == '(' || c == '[' || c == '{') depth++;
            else if (c == ')' || c == ']' || c == '}')
            {
                if (depth == 0)
                {
                    args.Add(s.Substring(start, i - start).Trim());
                    return args;
                }
                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                args.Add(s.Substring(start, i - start).Trim());
                start = i + 1;
            }
        }
        return args;
    }

    private static string FirstArgument(string s, int from)
    {
        var args = Arguments(s, from);
        return args.Count > 0 ? args[0] : "";
    }
}
