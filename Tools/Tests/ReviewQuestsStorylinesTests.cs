using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the quests at home and the storylines (docs/review-quests-storylines.md): the bugs found, each kept fixed,
/// and the parts given what their words and the common rules already asked. A storyline whose ending waits on a fight can no
/// longer fade into itself without end; no part's mission stays under way for good; the beast, the gate's fight and every
/// storyline fight sit within the shared harm budget and leave it resting after them; a beast walled in ends its part and stays;
/// the dream's light is the god's own to give; the sick still in bed go home when well; a vault card lost falls to its default;
/// the quest guard knows the grammar's mark from a shouted name; Quiet Wonders where the beast comes and the relic is laid.
/// </summary>
public static class ReviewQuestsStorylinesTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the quests and storylines: " + what);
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
        List<string> Lis(string defsFile, string defName, string list)
        {
            var doc = XDocument.Load(Path.Combine(root, "Defs", defsFile));
            var def = doc.Root!.Elements().FirstOrDefault(e => (string?)e.Element("defName") == defName);
            return def?.Descendants(list).SelectMany(l => l.Elements("li")).Select(e => e.Value).ToList() ?? new List<string>();
        }

        // ================= Bugs =================

        // ---- A fading that waits on a fight can't fade into itself without end ----
        // End refused (a fight on the map) waits; Wait past twenty days faded it; a fading refused for the same fight waited
        // again, and with the twenty days already past faded again, inside itself, until the game ran out of stack.
        C(!StorylineMath.GivenUp(480) && StorylineMath.GivenUp(481), "past twenty days of waiting, it is given up");
        C(StorylineMath.CloseWithoutScene("end:faded", 500) && !StorylineMath.CloseWithoutScene("end:share", 500) && !StorylineMath.CloseWithoutScene("end:faded", 100),
            "only a fading that itself waited too long closes without its scene");
        var lines = Code("Storylines/Storylines.cs");
        var wait = Between(lines, "private static void Wait(Storyline s, int now, int hours)", "/// <summary>The next part offered now");
        C(wait.Contains("if (StorylineMath.CloseWithoutScene(s.next, s.tries)) Close(s, StorylineMath.Faded, Context(s, s.Map));") && wait.Contains("else End(s, StorylineMath.Faded, s.Map);"),
            "waiting too long fades it once, and a fading already waiting closes, never fading again");
        var end = Between(lines, "public static void End(Storyline s, string key, Map map)", "/// <summary>The ending's letter");
        C(end.Contains("Close(s, key, ctx);") && end.Contains("private static void Close(Storyline s, string key, HappeningContext ctx)") && end.Contains("if (s == null || !s.Running) return;"),
            "an ending kept, told and its people let go in one place, once");
        var factor = Code("Storylines/StorylineFactor.cs");
        var faded = Between(factor, "case StorylineMath.Faded:", "Close(s, \"lapsed\");");
        C(faded.Contains("if (!StorylineMath.GivenUp(s.tries)) return false;") && faded.Contains("else Fetch(s, map, 0, false);"),
            "the factor's fading waits out a fight only so long; past it, what is hers stays and her record is closed");

        // ---- No part's mission stays under way for good ----
        C(StorylineMath.OverdueDays >= 8f && !StorylineMath.Overdue(0, 99999999) && !StorylineMath.Overdue(60000, 60000 + 10 * 60000)
          && StorylineMath.Overdue(60000, 60000 + 10 * 60000 + 1), "a part ten days past its time is overdue, never one without a time");
        var step = Between(lines, "public static void Step(Storyline s, int now)", "private static void MissionLost(Storyline s)");
        C(step.Contains("else if (m.state == MissionState.Active && StorylineMath.Overdue(m.deadline, now)) Missions.Finish(m, MissionState.Failed, \"ended\", null);"),
            "a part under way long past its time is ended (its own cleanup runs), so no part holds every other mission back for good");
        var vault = Code("Storylines/StorylineVault.cs");
        var vcase = Between(vault, "case 3:", "case 4:");
        C(vcase.Contains("Answered(m, s, StorylineKit.Context(s, m, map), 0, true);") && Between(vault, "m.stage = 3;", "if (!StorylineKit.Ask(Card").Contains("m.lastLook = now;"),
            "the vault's card lost without an answer falls to its default (kept sealed), as every other part's card does");

        // ---- A quest at home never waits on a pack for good ----
        // The messenger's letter, the keepsake found and the cache from the ruins were collected only once set down; kept in
        // someone's pack (a hauling mod's, an unload never finished), the quest waited for them without end.
        C(HomeQuestsMath.HeldTooLongTicks == 60000 && !HomeQuestsMath.HeldTooLong(1000, 61000) && HomeQuestsMath.HeldTooLong(1000, 61001) && !HomeQuestsMath.HeldTooLong(-1, 999999),
            "a day past the time their people came for it, a thing still in a pack is too long");
        var home = Code("Missions/Workers_MissionHome.cs");
        var home2 = Code("Missions/Workers_MissionHome2.cs");
        var home5 = Code("Missions/Workers_MissionHome5.cs");
        C(Between(home, "/// <summary>Their people come for the letter and bring the colony's reward", "m.stage = 4;").Contains("if (HomeQuestsMath.HeldTooLong(m.due, now)) Done(m, map, true);"),
            "the wounded messenger's letter kept in a pack is taken and paid for at once");
        C(home2.Contains("if (HomeQuestsMath.HeldTooLong(m.due, now)) Returned(m, map, true);") && home5.Contains("if (HomeQuestsMath.HeldTooLong(m.due, now)) Returned(m, map, true);"),
            "the keepsake and the ruins' cache kept in a pack are taken and paid for at once");

        // ---- The beast: within the shared harm budget, and never stuck on the land ----
        var beast = Code("Storylines/StorylineBeast.cs");
        C(beast.Contains("public static bool FightsOn => Harm.On && Harm.SystemOn(HarmKinds.StoryFight.system);")
          && beast.Contains("public static bool MayCome() => FightsOn && Harm.Roll(HarmKinds.StoryFight, 1f);")
          && beast.Contains("HarmBook.Instance?.Came(HarmKinds.StoryFight, now)"), "the beast's coming is one roll of the shared harm budget's storyline fights, and rests the kind after");
        C(Regex.IsMatch(beast, @"protected override bool Possible\(Map map\) =>\s*IncidentWorker_Happening\.FightsPossible && BeastRules\.FightsOn"),
            "the beast's storyline doesn't start with the storylines' fights off");
        var comes = Between(beast, "class HappeningWorker_BeastComes", "/// <summary>It comes onto the land");
        C(comes.Contains("if (!BeastRules.MayCome())") && comes.Contains("s.Set(\"turned\");") && comes.Contains("else BeastRules.Came(now);"),
            "held back, it turns aside before it reaches the land; come, the budget remembers it");
        C(comes.Contains("if (s.Has(\"fled\") || s.Has(\"leaving\"))") && comes.Contains("if (now >= m.due + GenDate.TicksPerDay)") && comes.Contains("s.Set(\"stays\");"),
            "a beast that fled or was leaving and can't get off the land ends its part a day later and stays, calm");
        C(comes.Contains("s.flags.Remove(\"turned\");") && comes.Contains("s.flags.Remove(\"stays\");") && comes.Contains("s.flags.Remove(\"roused\");"),
            "how it went last time is cleared once the colony takes the next coming on");
        var arrive = Between(beast, "private bool Arrive(Mission m, Storyline s, Map map)", "public override LookTargets Targets");
        C(arrive.Contains("bool stayed = s.y != null && !s.y.Dead && !s.y.Discarded && s.y.Spawned && s.y.Map == map && s.y.Faction == null;") && arrive.Contains("if (stayed) s.Set(\"roused\");"),
            "a beast that stayed on the land turns on the colony again where it is, never a second one made");
        var between = Between(beast, "public override void Hourly(Storyline s, Map map, int now)", "/// <summary>Its people are at war");
        C(between.Contains("if (s.missionId >= 0 || s.next != \"beast\" || s.y == null || s.y.Discarded) return;") && between.Contains("Storylines.End(s, \"killed\", map);"),
            "a beast that stayed and was killed or tamed there ends it, honoured, never a second one sent after it");
        C(arrive.Contains("if (!QWSweep.Kick(map, beast.Position,") && arrive.Contains("FleckMaker.ThrowDustPuffThick("), "Quiet Wonders' dust as the beast comes, the game's own puff kept as the fallback");
        var bEnds = Lis("MissionDefs/Rimfolk_Storyline_Beast.xml", "Rimfolk_Storyline_BeastComes", "ends");
        C(bEnds.Any(l => l.StartsWith("[left,turned,!last]")) && bEnds.Any(l => l.StartsWith("[driven|left,stays,!last]")) && bEnds.Any(l => l.StartsWith("[left,!turned,!stays,!last]"))
          && bEnds.Any(l => l.StartsWith("[driven,!stays,!last]")), "the beast's ends say what happened: turned aside, stayed on the land, or left it");
        var bTexts = Lis("MissionDefs/Rimfolk_Storyline_Beast.xml", "Rimfolk_Storyline_BeastComes", "texts");
        var bNotes = Lis("MissionDefs/Rimfolk_Storyline_Beast.xml", "Rimfolk_Storyline_BeastComes", "notes");
        C(bTexts.Any(l => l.StartsWith("[back,turned]")) && bTexts.Any(l => l.StartsWith("[back,stays]")) && bNotes.Any(l => l.StartsWith("[came,roused,help]")) && bNotes.Any(l => l.StartsWith("[came,!roused,help]")),
            "its next coming is told as it is: after turning aside, or from where it stayed");

        // ---- Every fight a storyline brings, within the budget and remembered ----
        var quarrel = Code("Storylines/StorylineQuarrel.cs");
        C(quarrel.Contains("Harm.On && Harm.SystemOn(HarmKinds.StoryFight.system) ? Harm.Chance(HarmKinds.StoryFight, baseChance) : 0f")
          && quarrel.Contains("if (QuarrelRules.Forces(QuarrelFlow.ForceChance(QuarrelRules.Defenders(map), fighters.Count))) Force(m, s, map, fighters, now);")
          && !quarrel.Contains("Rand.Chance(QuarrelFlow.ForceChance("), "the fighters force the gate within the shared harm budget, never at a chance of their own");
        C(Between(quarrel, "private void Force(", "public override void Describe").Contains("HarmBook.Instance?.Came(HarmKinds.StoryFight, now);")
          && quarrel.Contains("float chance = QuarrelRules.ForceChanceNow("), "the gate's fight rests the kind after, and the card's warning reads the chance the budget gives");
        C(Between(Code("Storylines/StorylineRaiders.cs"), "public static List<Pawn> Raid(", "public override void Hourly").Contains("HarmBook.Instance?.Came(HarmKinds.StoryFight, Find.TickManager.TicksGame);"),
            "the raiders' raids (the test and the price refused) rest the kind after, as the budget's other kinds do");
        C(Between(vault, "private bool Machine(", "public override void Describe").Contains("HarmBook.Instance?.Came(HarmKinds.StoryFight, Find.TickManager.TicksGame);"),
            "the machine in the sealed case rests the kind after");

        // ---- The sick still in bed when the part ends go home when well ----
        var sick = Code("Storylines/StorylineSickness.cs");
        var release = Between(sick, "class HappeningWorker_SicknessSick", "public override LookTargets Targets");
        C(release.Contains("TakenIn.Add(p, s?.giver ?? p.Faction, p.Map, TakenInMath.Wounded, m.place);") && release.Contains("p.HostFaction == Faction.OfPlayer"),
            "the town's sick still in the colony's beds when the part ends are looked after and walk home when well");

        // ---- The quest guard: the grammar's mark, not a shouted name ----
        C(QuestGuardMath.Broken("ERR", null) && QuestGuardMath.Broken("ERR: Shelter for [lodgerIndef]", null) && QuestGuardMath.Broken("ERR [x]", null),
            "the grammar's mark is caught, alone or followed by its words");
        C(!QuestGuardMath.Broken("ERRANT KNIGHT", "ERRAND OF THE BELL") && !QuestGuardMath.Broken("ERR2 relay", null), "a title that only begins with those capitals is left alone");

        // ================= The dream's light: the god's own to give =================

        C(StorylineMath.Outcomes(DreamFlow.Key, "watch").SequenceEqual(new[] { "seen", "quiet", "unwatched" }), "the watch can be kept and nothing come");
        var quiet = StorylineMath.Next(DreamFlow.Key, "watch", "quiet", 1, 0.5f);
        C(quiet.part == "offering" && quiet.flag == "nowatch" && !StorylineMath.Flow(DreamFlow.Key).Failed("quiet"), "a quiet watch is kept, not failed, and the dream comes back all the same");
        C(DreamFlow.SignChance == 1f && DreamFlow.WatchTicks == 5000, "the sign's chance before the god's will, and the whole watch in ticks");
        var dream = Code("Storylines/StorylineDream.cs");
        // The light is a sign of the god's, so its will is asked as for a sign (Gods/GodIntentions.cs).
        C(dream.Contains("m.stage = GodWill.Roll(DreamRules.GodOf(s), map, DreamFlow.SignChance, GodBeat.Sign, GodIntentionsMath.DreamFits) ? 1 : 2;")
          && dream.Contains("if (m.stage == 1) GodIntentions.Happened(DreamRules.GodOf(s), map, GodBeat.Sign, GodIntentionsMath.DreamFits);") && dream.Contains("if (m.tally >= DreamFlow.WatchTicks)")
          && dream.Contains("End(m, MissionState.Done, \"quiet\", new LookTargets(place), watcher.LabelShort);"), "whether the light comes is rolled once with the god's will on it, and a quiet watch is kept to its end");
        var dEnds = Lis("MissionDefs/Rimfolk_Storyline_Dream.xml", "Rimfolk_Storyline_DreamWatch", "ends");
        var dSaid = Lis("MissionDefs/Rimfolk_Storyline_Dream.xml", "Rimfolk_Storyline_DreamWatch", "lines");
        C(dEnds.Any(l => l.StartsWith("[quiet]")) && Lis("MissionDefs/Rimfolk_Storyline_Dream.xml", "Rimfolk_Storyline_DreamWatch", "endTitles").Any(l => l.StartsWith("[quiet]"))
          && dSaid.Any(l => l.StartsWith("[quiet]")), "a quiet watch has its letter, its title and its line");
        var said = dSaid.First(l => l.StartsWith("[quiet]"));
        C(Regex.Matches(said.Substring(said.IndexOf(']') + 1).Trim(), @"[.?]").Count == 1, "its line said aloud is one sentence");
        var outcomes = XDocument.Load(Path.Combine(root, "Defs", "StorylineDefs", "Rimfolk_Storylines_Round3.xml")).Descendants("outcomes").SelectMany(o => o.Elements("li")).Select(e => e.Value);
        C(outcomes.Any(l => l.StartsWith("[watch,outcome:quiet]")), "the World page's words for a quiet watch");
        var newWords = dEnds.Concat(dSaid).Concat(bEnds).Concat(bTexts).Concat(bNotes).Select(w => Regex.Replace(w, @"^\[[^\]]*\]\s*", "")).ToList();
        C(newWords.All(w => !w.Contains('—') && !w.Contains('!')) && newWords.All(w => !Regex.IsMatch(w, @"\{(NAME|GOD)\} (wants|is pleased|is angry)|favour", RegexOptions.IgnoreCase)),
            "plain words: no em dashes or exclamation marks, nothing of a god's mind");

        // ================= Quiet Wonders where the relic is laid =================

        var relic = Code("Storylines/StorylineRelic.cs");
        C(relic.Contains("if (!QWSweep.LanternLight(map, glow)) FleckMaker.ThrowFireGlow(glow, map, 0.5f);"),
            "the keeper's lamp lit where the relic is laid at the shrine, the game's own small fire glow kept as the fallback, nothing like a sign");

        return n;
    }
}
