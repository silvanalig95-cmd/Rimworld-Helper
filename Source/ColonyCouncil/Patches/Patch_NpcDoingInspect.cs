using System;
using HarmonyLib;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// What someone who isn't the colony's is doing, in their inspect text at the bottom left (UI/NpcDoing.cs). The game
    /// writes that line inside Pawn.GetInspectString only for its own people and those it hosts (prisoners, guests), and
    /// not during a mental break; this adds it for everyone else, in the same place (under what they carry or hold) and in
    /// the same words. The colony's own people, prisoners and guests are left as the game shows them, and nothing is added
    /// where the text already says it. First among the postfixes, so lines other mods add come after it as they did.
    /// Off with the setting or the deeper game hooks.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
    public static class Patch_NpcDoingInspect
    {
        [HarmonyPriority(Priority.First)]
        public static void Postfix(Pawn __instance, ref string __result)
        {
            if (!NpcDoing.On || !NpcDoing.Applies(__instance)) return;
            try
            {
                __result = NpcDoing.AddTo(__result, __instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("what other people are doing: the inspect line", e);
            }
        }
    }
}
