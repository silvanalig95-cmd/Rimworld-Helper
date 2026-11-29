using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A quest whose words came out unresolved is withdrawn before it is offered (the player, 29 November 2026, with the
    /// game's Hospitality_Joiners quest offered as "ERR: Shelter for [lodgerIndef]" for two of A RimWorld of Magic's seers,
    /// its letters "ERR: [Lodgers0_nameDef]"). Whatever offered it (any storyteller, Rimfolk's ways, another mod), a quest
    /// added not yet accepted whose name or description the game's grammar couldn't resolve
    /// (<see cref="QuestGuardMath.Broken"/>) is hidden, so no letter offers it, and ended quietly, so the people made for it
    /// are let go; one line in the log names the quest, its factions and the kinds of its people, for the cause to be found.
    /// One already accepted is only noted.
    /// </summary>
    public static class QuestGuard
    {
        public static void Check(Quest q)
        {
            if (q == null || (q.State != QuestState.NotYetAccepted && q.State != QuestState.Ongoing)) return;
            if (!QuestGuardMath.Broken(q.name, q.description.RawText)) return;
            string what = (q.root?.defName ?? "?") + " ('" + q.name + "'; factions: " + string.Join(", ", q.InvolvedFactions.Where(f => f != null).Select(f => f.Name + " (" + f.def.defName + ")"))
                          + "; people: " + string.Join(", ", q.QuestLookTargets.Where(t => t.Thing is Pawn).Select(t => ((Pawn)t.Thing).kindDef?.defName ?? "?").Distinct()) + ")";
            if (q.State != QuestState.NotYetAccepted)
            {
                CouncilLog.WarnOnce("the quest " + what + " came out with words the game couldn't resolve; it was already under way, so it is left as it is.");
                return;
            }
            q.hidden = true;
            q.End(QuestEndOutcome.Unknown, false, false);
            CouncilLog.WarnOnce("the quest " + what + " came out with words the game couldn't resolve, and was withdrawn before it was offered.");
        }
    }

    /// <summary>Every quest added is looked over by <see cref="QuestGuard"/>.</summary>
    [HarmonyPatch(typeof(QuestManager), nameof(QuestManager.Add))]
    public static class Patch_QuestGuard
    {
        public static void Postfix(Quest quest)
        {
            if (!RimfolkPatches.On) return;
            try
            {
                QuestGuard.Check(quest);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the quest guard", e);
            }
        }
    }
}
