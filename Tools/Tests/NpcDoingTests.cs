using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// What other people are doing, shown when selected (the player, 2 December 2026: "for each NPC, it's not my pawn, to,
/// whenever possible, also see in the bottom left when I select them kind of what action they are doing"). The game writes
/// the job line into the inspect text only for its own people and those it hosts; Rimfolk adds it for everyone else
/// (UI/NpcDoing.cs, UI/NpcDoingMath.cs, Patches/Patch_NpcDoingInspect.cs), in RimHUD's panel and on the hover card for
/// everyone on the map. Checked: the pure rule for when the line is added, its words and where it goes; the patch, applied
/// per class, off with the setting; the setting and its default; every Rimfolk job's report naming only targets its jobs
/// are given; the words for each kind of group Rimfolk brings, and that the game's kinds and duties named exist.
/// </summary>
public static class NpcDoingTests
{
    /// <summary>The game's own lord jobs and duties (1.6, from the reference assemblies), for the words named after them.</summary>
    private static readonly string[] GameLordJobs =
    {
        "LordJob_DefendPoint", "LordJob_ExitMapBest", "LordJob_ExitMapNear", "LordJob_Travel", "LordJob_TravelAndExit", "LordJob_AssaultColony",
        "LordJob_AssaultThings", "LordJob_AssistColony", "LordJob_BegForItems", "LordJob_DefendAndExpandHive", "LordJob_DefendAttackedTraderCaravan",
        "LordJob_DefendBase", "LordJob_EscortPawn", "LordJob_ExitOnShuttle", "LordJob_Kidnap", "LordJob_LoadAndEnterTransporters", "LordJob_ManTurrets",
        "LordJob_MechanoidDefendBase", "LordJob_MechanoidsDefend", "LordJob_Siege", "LordJob_SleepThenMechanoidsDefend", "LordJob_StageThenAttack",
        "LordJob_Steal", "LordJob_TradeWithColony", "LordJob_VisitColony", "LordJob_WaitForEscort"
    };

    private static readonly string[] GameDuties =
    {
        "Kidnap", "Steal", "TakeWoundedGuest", "Sapper", "Breaching", "AssaultColony", "HuntEnemiesIndividual", "HuntDownColonists", "ManClosestTurret",
        "LoadAndEnterTransporters", "EnterTransporterAndDefendSelf", "Escort", "DefendAndExpandHive", "DefendHiveAggressively", "ExitMapBest",
        "ExitMapRandom", "ExitMapBestAndDefendSelf", "ExitMapNearDutyTarget", "Defend", "WanderClose", "TravelOrWait", "TravelOrLeave"
    };

    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "what other people are doing: " + what);
        }

        // ---------------- The pure rule: when the line is added ----------------
        C(NpcDoingMath.GameShows(true, false, false) && NpcDoingMath.GameShows(false, true, false), "the game shows it for its own people and those it hosts");
        C(!NpcDoingMath.GameShows(true, false, true), "not during a mental break, whose own line stands there");
        C(!NpcDoingMath.GameShows(false, false, false), "and leaves it out for everyone else");
        C(!NpcDoingMath.ShouldAdd(true, true, false, true, true, false, false), "a colonist is left as the game shows them");
        C(!NpcDoingMath.ShouldAdd(true, true, false, true, false, true, false), "a prisoner or a guest of the colony too");
        C(NpcDoingMath.ShouldAdd(true, true, false, true, false, false, false), "a visitor, a trader, a camper, a raider or a wild animal gets the line");
        C(!NpcDoingMath.ShouldAdd(true, true, false, true, false, false, true), "not in a mental break (the game names the break for anyone)");
        C(!NpcDoingMath.ShouldAdd(false, true, false, true, false, false, false), "nothing with the setting off");
        C(!NpcDoingMath.ShouldAdd(true, false, false, true, false, false, false) && !NpcDoingMath.ShouldAdd(true, true, true, true, false, false, false)
          && !NpcDoingMath.ShouldAdd(true, true, false, false, false, false, false), "nothing for the dead, someone off the map or anything without jobs");

        C(NpcDoingMath.IsPlain("Wait_Wander") && NpcDoingMath.IsPlain("GotoWander") && NpcDoingMath.IsPlain("Wait") && NpcDoingMath.IsPlain("Goto") && NpcDoingMath.IsPlain(null),
            "standing, waiting, wandering and walking (or no job) say little of their own");
        C(!NpcDoingMath.IsPlain("Council_CampSit") && !NpcDoingMath.IsPlain("Rimfolk_IdleFire") && !NpcDoingMath.IsPlain("HaulToCell"), "a real task is said in its own words");
        C(NpcDoingMath.IsLeaving("ExitMapBest") && NpcDoingMath.IsLeaving("ExitMapRandom") && NpcDoingMath.IsLeaving("Rimfolk_CarrierLeave") && !NpcDoingMath.IsLeaving("Defend")
          && !NpcDoingMath.IsLeaving(null), "the game's exit duties and Rimfolk's riders on their way out read as leaving");

        // ---------------- The words ----------------
        C(NpcDoingMath.Compose("Visiting the colony", "wandering.") == "Visiting the colony: wandering.", "a group's words before a plain job's");
        C(NpcDoingMath.Compose(null, "sitting by the camp fire.") == "Sitting by the camp fire.", "a task alone, capitalized as the game writes it");
        C(NpcDoingMath.Compose("Leaving", null) == "Leaving." && NpcDoingMath.Compose("Leaving.", "") == "Leaving.", "a group's words alone end with one full stop");
        C(NpcDoingMath.HudLine("Activity", "At their camp: standing.") == "Activity: <b>At their camp: standing</b>",
            "in RimHUD's panel, as its own Activity line: the word, then the line in bold without its full stop");
        C(NpcDoingMath.HudLine(null, "Leaving.") == "Activity: <b>Leaving</b>" && NpcDoingMath.HudLine("Aktivität", " Leaving. ") == "Aktivität: <b>Leaving</b>",
            "RimHUD's own word when it has one, else Activity");
        C(NpcDoingMath.HudLine("Activity", null) == null && NpcDoingMath.HudLine("Activity", " . ") == null, "nothing to say, no line in RimHUD's panel");
        C(NpcDoingMath.Compose(null, null) == null && NpcDoingMath.Compose("  ", "") == null, "nothing to say, no line");
        C(NpcDoingMath.Compose("Attending party", "standing.") == "Attending party: standing.", "the lord's own report goes first, as the game writes it for its own");
        C(NpcDoingMath.AlreadyShown("Equipped: club\nWandering.", "wandering.") && !NpcDoingMath.AlreadyShown("Equipped: club", "wandering.")
          && !NpcDoingMath.AlreadyShown("Equipped: club", "") && !NpcDoingMath.AlreadyShown(null, "wandering."),
            "where the text already says it (a game version or a mod that shows it), it isn't said twice");

        // ---------------- Where it goes ----------------
        const string Carry = "Carrying:", Equip = "Equipped:", Line = "Hauling wood.";
        C(NpcDoingMath.Insert("Equipped: club\nCarrying: wood\nNot recruitable", Line, Carry, Equip) == "Equipped: club\nCarrying: wood\nHauling wood.\nNot recruitable",
            "under what they carry, where the game puts its own colonists' line");
        C(NpcDoingMath.Insert("Equipped: club\nLodger", Line, Carry, Equip) == "Equipped: club\nHauling wood.\nLodger", "under what they hold when they carry nothing");
        C(NpcDoingMath.Insert("Milk fullness: 40%", Line, Carry, Equip) == "Milk fullness: 40%\nHauling wood.", "at the end otherwise");
        C(NpcDoingMath.Insert("Carrying: wood", Line, Carry, Equip) == "Carrying: wood\nHauling wood.", "after the last line");
        C(NpcDoingMath.Insert("Equipped: club\r\nLodger", Line, Carry, Equip) == "Equipped: club\nHauling wood.\r\nLodger", "a line ending \\r\\n kept whole");
        C(NpcDoingMath.Insert("", Line, Carry, Equip) == Line && NpcDoingMath.Insert(null, Line, Carry, Equip) == Line, "the line alone in an empty text");
        C(NpcDoingMath.Insert("Equipped: club", null, Carry, Equip) == "Equipped: club", "no line, the text unchanged");
        C(NpcDoingMath.Insert("Equipped: club\nLodger", Line, null, null) == "Equipped: club\nLodger\nHauling wood.", "without the game's words for those lines, at the end");

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));

        // ---------------- The patch: per class, off with the setting, cheap ----------------
        string patch = Code("Patches/Patch_NpcDoingInspect.cs");
        C(patch.Contains("[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]") && patch.Contains("public static class Patch_NpcDoingInspect")
          && patch.Contains("public static void Postfix(Pawn __instance, ref string __result)"), "a postfix on the game's inspect text, a [HarmonyPatch] class of its own");
        C(patch.Contains("[HarmonyPriority(Priority.First)]"), "first among the postfixes, so other mods' lines come after it as before");
        C(Regex.IsMatch(patch, @"Postfix\(Pawn __instance, ref string __result\)\s*\{\s*if \(!NpcDoing\.On \|\| !NpcDoing\.Applies\(__instance\)\) return;"),
            "the first thing it does is stand aside when off, or for the colony's own");
        string patches = Code("Patches/RimfolkPatches.cs");
        C(patches.Contains("GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0") && patches.Contains("harmony.CreateClassProcessor(type).Patch()"),
            "applied per class by RimfolkPatches.ApplyAll");
        string doing = Code("UI/NpcDoing.cs");
        C(doing.Contains("public static bool On => RimfolkPatches.On && (ColonyCouncilMod.Settings?.othersDoing ?? true);"), "on with the setting and the deeper game hooks");
        C(doing.Contains("NpcDoingMath.ShouldAdd(true, p.Spawned, p.Dead, p.jobs != null, p.Faction != null && p.Faction.IsPlayer,")
          && doing.Contains("p.HostFaction != null && p.HostFaction.IsPlayer, p.InMentalState)"), "the game's own rule read from the pawn as the pure rule has it");
        C(doing.Contains("int frame = Time.frameCount;") && doing.Contains("built.TryGetValue(p.thingIDNumber, out var b) && b.frame == frame"),
            "the job's report read at most once a frame for each pawn (the inspect text is asked for several times a frame)");
        C(doing.Contains("dutyWords.TryGetValue(duty, out keys)") && doing.Contains("lordWords.TryGetValue(t, out var keys)"), "the group's words looked up once for each duty and kind of group");
        C(doing.Contains("NpcDoingMath.AlreadyShown(text, b.line) || NpcDoingMath.AlreadyShown(text, b.job)"), "nothing added where the text already says it");
        C(!doing.Contains("GetJobReport("), "built from the lord's report and the job's own, not from a game method that may hold the game's rule inside it");

        // ---------------- The setting ----------------
        string settings = Code("CouncilSettings.cs");
        C(settings.Contains("public bool othersDoing = true;") && settings.Contains("Scribe_Values.Look(ref othersDoing, \"othersDoing\", true);"), "saved, on by default");
        var row = SettingsCatalog.Find("othersDoing");
        C(row != null && row.page == SettingsPage.HowTold && row.section == "CC_SetSec_OnTheMap" && row.kind == SettingKind.Toggle && row.needs == "deepHooks",
            "a switch on How you're told, On the map and in the game's tabs, needing the deeper game hooks");
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_OthersDoing.xml"));
        var words = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(keyed, @"<(CC_[A-Za-z0-9_]+)>(.*?)</\1>")) words[m.Groups[1].Value] = m.Groups[2].Value;
        C(words.TryGetValue("CC_Settings_OthersDoing", out var label) && label == "Show what other people are doing", "its name, in the player's words");
        C(words.ContainsKey("CC_Settings_OthersDoing_Tip") && words.ContainsKey("CC_SetNote_OthersDoing") && words.ContainsKey("CC_Hud_Doing"), "its tooltip and note, and RimHUD's label");
        C(!keyed.Contains("—") && !Regex.IsMatch(Regex.Replace(keyed, "<!--.*?-->", "", RegexOptions.Singleline), @"!\s*<"), "plain words: no em dash, no exclamation");

        // ---------------- The group's words ----------------
        var groupWords = words.Where(kv => kv.Key.StartsWith("CC_Doing_")).ToList();
        C(groupWords.Count >= 40, $"words for the groups ({groupWords.Count})");
        foreach (var kv in groupWords)
        {
            C(kv.Value.Length > 0 && kv.Value.Length <= 40 && char.IsUpper(kv.Value[0]) && !kv.Value.EndsWith(".") && !kv.Value.Contains(":"),
                kv.Key + " is a short phrase the job's words follow (\"" + kv.Value + "\")");
        }
        C(words.ContainsKey(NpcDoingMath.LeavingKey), "the words for anyone leaving");
        foreach (var kv in groupWords.Where(kv => kv.Key.StartsWith(NpcDoingMath.DutyKeyPrefix)))
        {
            string duty = kv.Key.Substring(NpcDoingMath.DutyKeyPrefix.Length);
            if (duty.EndsWith(NpcDoingMath.AwaySuffix)) duty = duty.Substring(0, duty.Length - NpcDoingMath.AwaySuffix.Length);
            bool ours = duty.StartsWith("Rimfolk_") || duty.StartsWith("Council_");
            C(ours ? Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).Any(f => File.ReadAllText(f).Contains("<defName>" + duty + "</defName>"))
                   : GameDuties.Contains(duty), "the duty " + duty + " exists");
            C(!NpcDoingMath.IsLeaving(duty), "the duty " + duty + " isn't one of those read as leaving anyway");
        }
        foreach (var kv in groupWords.Where(kv => kv.Key.EndsWith(NpcDoingMath.AwaySuffix)))
            C(words.ContainsKey(kv.Key.Substring(0, kv.Key.Length - NpcDoingMath.AwaySuffix.Length)), kv.Key + " has its words for the colony's home map");

        // Every kind of group Rimfolk brings has words: its own report (a gathering, the meeting, the election), its own
        // words, or those of the game's kind it is made from.
        var allCode = string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var lords = Regex.Matches(allCode, @"public class (LordJob_\w+) : (LordJob_\w+|LordJob)\b").Cast<Match>().Select(m => (name: m.Groups[1].Value, parent: m.Groups[2].Value)).ToList();
        C(lords.Count >= 15, $"Rimfolk's kinds of group found ({lords.Count})");
        foreach (var (name, parent) in lords)
        {
            int at = allCode.IndexOf("public class " + name + " ");
            int end = allCode.IndexOf("\n    }", at);
            string body = end > at ? allCode.Substring(at, end - at) : "";
            bool report = body.Contains("public override string GetReport(Pawn pawn)");
            bool own = words.ContainsKey(NpcDoingMath.LordKey(name));
            bool fromParent = words.ContainsKey(NpcDoingMath.LordKey(parent));
            C(report || own || fromParent, name + " says what its people are there for (its own report, or words for it or the kind it is made from)");
        }
        foreach (var kv in groupWords.Where(kv => kv.Key.StartsWith(NpcDoingMath.LordKeyPrefix)))
        {
            string type = kv.Key.Substring(NpcDoingMath.LordKeyPrefix.Length);
            if (type.EndsWith(NpcDoingMath.AwaySuffix)) type = type.Substring(0, type.Length - NpcDoingMath.AwaySuffix.Length);
            C(lords.Any(l => l.name == type) || GameLordJobs.Contains(type), "the kind of group " + type + " exists (Rimfolk's or the game's)");
        }

        // ---------------- Rimfolk's jobs read well for someone who isn't the colony's ----------------
        var parents = new Dictionary<string, string>();
        var jobs = new List<(string def, string report, string parent, string file)>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            string xml = File.ReadAllText(f);
            foreach (Match m in Regex.Matches(xml, @"<JobDef\b([^>]*)>(.*?)</JobDef>", RegexOptions.Singleline))
            {
                string attrs = m.Groups[1].Value, body = m.Groups[2].Value;
                string report = Regex.Match(body, @"<reportString>(.*?)</reportString>", RegexOptions.Singleline).Groups[1].Value.Trim();
                string parent = Regex.Match(attrs, @"ParentName=""(\w+)""").Groups[1].Value;
                string name = Regex.Match(attrs, @"\bName=""(\w+)""").Groups[1].Value;
                if (name.Length > 0) parents[name] = report.Length > 0 ? report : null;
                string def = Regex.Match(body, @"<defName>(\w+)</defName>").Groups[1].Value;
                if (def.Length > 0) jobs.Add((def, report, parent, Path.GetFileName(f)));
            }
        }
        C(jobs.Count >= 400, $"Rimfolk's jobs found ({jobs.Count})");
        string Report((string def, string report, string parent, string file) j) =>
            j.report.Length > 0 ? j.report : j.parent.Length > 0 && parents.TryGetValue(j.parent, out var r) ? r : null;
        foreach (var j in jobs)
        {
            string r = Report(j);
            C(!string.IsNullOrEmpty(r), j.def + " (" + j.file + ") says what they're doing");
            if (string.IsNullOrEmpty(r)) continue;
            C(!Regex.IsMatch(r, @"\{|\bTarget(?![ABC]\b)") && !Regex.IsMatch(r, @"\byou(r)?\b", RegexOptions.IgnoreCase),
                j.def + "'s words name no one the game can't fill in and don't speak to the player (\"" + r + "\")");
            C(char.IsLower(r[0]) || r.StartsWith("Target"), j.def + "'s words start in lower case, as the game's do (it capitalizes them)");
            // Each place in the code that makes this job directly gives it the targets its words name.
            int need = r.Contains("TargetC") ? 3 : r.Contains("TargetB") ? 2 : r.Contains("TargetA") ? 1 : 0;
            if (need == 0) continue;
            foreach (Match m in Regex.Matches(allCode, @"MakeJob\(\s*[\w.]*\b" + j.def + @"\b"))
            {
                int open = allCode.IndexOf('(', m.Index);
                int depth = 0, args = 1, i = open;
                for (; i < allCode.Length; i++)
                {
                    char ch = allCode[i];
                    if (ch == '(' || ch == '[' || ch == '{') depth++;
                    else if (ch == ')' || ch == ']' || ch == '}')
                    {
                        depth--;
                        if (depth == 0) break;
                    }
                    else if (ch == ',' && depth == 1) args++;
                }
                C(args - 1 >= need, j.def + " is made with the target" + (need > 1 ? "s" : "") + " its words name (\"" + r + "\")");
            }
        }

        // ---------------- RimHUD and the hover card ----------------
        string hud = Code("Integrations/RimHudMore.cs");
        string hudDefs = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Council_RimHUD_More.xml"));
        C(hud.Contains("public static class RimHud_Doing") && hud.Contains("!NpcDoing.Applies(pawn)") && hud.Contains("NpcDoing.LineFor(pawn)"),
            "RimHUD's panel (it stands in for the inspect text) has the same line, blank for the colony's own");
        C(Regex.IsMatch(hud, @"return \(null, NpcDoingMath\.HudLine\(word, line\)") && hud.Contains("\"RimHUD.Model.Info.Activity\".TryTranslate("),
            "drawn as RimHUD's own Activity line: no label (RimHUD then writes it from the left), RimHUD's own word, in bold");
        C(hudDefs.Contains("<defClass>ColonyCouncil.RimHud_Doing</defClass>") && Regex.IsMatch(hudDefs, @"<RimHUD\.CustomValueDef MayRequire=""jaxe\.rimhud"">\s*<defName>Council_Hud_Doing</defName>"),
            "its widget def, loaded only with RimHUD");
        string mods = File.ReadAllText(Path.Combine(root, "docs", "player-mods", "mods.tsv"));
        C(Regex.IsMatch(mods, @"^jaxe\.rimhud\tRimHUD\t\d+\tyes", RegexOptions.Multiline), "RimHUD is in the player's list, so its panel needs the widget");
        C(Enum.GetNames(typeof(HoverWho)).SequenceEqual(new[] { "Colonists", "Everyone", "All" }), "the hover card's choice of whom gains everyone on the map, the saved choices kept");
        var who = SettingsCatalog.Find("hoverWho");
        C(who != null && who.options.SequenceEqual(new[] { "Colonists", "Everyone", "All" }), "and the settings offer it");
        string panels = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Panels.xml"));
        C(panels.Contains("<CC_HoverWho_All>") && panels.Contains("<CC_SetNote_HoverWho_All>"), "with its words");
        string card = Code("Hud/HudHoverCard.cs"), look = Code("Hud/Look/HudHoverCardLook.cs"), concerns = Code("Hud/HudConcerns.cs");
        C(card.Contains("return Ours(p) || S.hoverWho == HoverWho.All;") && card.Contains("if (S.hoverWho == HoverWho.Colonists) return false;"),
            "the card for anyone on the map only with that choice");
        C(card.Contains("if (ours && p.needs?.mood != null) c.mood = HudMood.For(p);") && card.Contains("if (ours && S.hoverConcerns)")
          && look.Contains("if (ours && p.needs?.mood != null)") && look.Contains("if (ours && S.hoverConcerns)"), "anyone else's card has no mood and no concerns, in both looks");
        C(card.Contains("c.doing = ours ? HudConcerns.Doing(p) : HudConcerns.DoingOther(p);") && look.Contains("c.doing = ours ? HudConcerns.Doing(p) : HudConcerns.DoingOther(p);")
          && concerns.Contains("return NpcDoing.LineFor(p);"), "what they're doing in the same words as the inspect pane");
        return n;
    }
}
