using System;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The quest guard (Source/ColonyCouncil/Story/QuestGuard.cs, QuestGuardMath.cs; the player, 29 November 2026, a quest
/// offered as "ERR: Shelter for [lodgerIndef]"): words the game couldn't resolve are told apart from a quest's own, and a
/// broken offer is withdrawn quietly before any letter.
/// </summary>
public static class QuestGuardTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "quest guard: " + what);
        }
        C(QuestGuardMath.Broken("ERR: Shelter for [lodgerIndef]", "ERR: [Lodgers0_nameDef]"), "the player's quest: its name and description unresolved");
        C(QuestGuardMath.Broken("Shelter for two seers", "ERR: [Lodgers0_nameDef]") && QuestGuardMath.Broken(" ERR: x", ""), "either one unresolved is enough");
        C(!QuestGuardMath.Broken("Shelter for two seers", "Two seers ask for shelter.") && !QuestGuardMath.Broken("The Errant Knight", "An errand") && !QuestGuardMath.Broken(null, null),
            "a quest's own words, even one starting with \"Err\", are left alone");
        string code = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Story", "QuestGuard.cs"));
        C(code.Contains("[HarmonyPatch(typeof(QuestManager), nameof(QuestManager.Add))]") && code.Contains("if (!RimfolkPatches.On) return;"),
            "every quest added is looked over, a hook off with the deeper hooks");
        C(code.Contains("q.hidden = true;") && code.Contains("q.End(QuestEndOutcome.Unknown, false, false);") && code.Contains("q.State != QuestState.NotYetAccepted"),
            "a broken offer hidden (no letter) and ended without a letter; one under way only noted");
        C(code.Contains("CouncilLog.WarnOnce("), "one line in the log naming it, for the cause");
        return n;
    }
}
