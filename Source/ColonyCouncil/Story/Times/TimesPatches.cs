using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The times' lean on an event's chance where the storyteller draws it (Times.EventLean): the game's, every DLC's and
    /// mod's events, and Rimfolk's own (their chance builds on this one, so they are leaned here once; Rimfolk's own timer
    /// leans them in its own draw, HappeningTracker.Weight, where this is not called). An event with no chance of its own
    /// (one that only comes through a chain) stays at none. Nothing with the setting off or the deeper game hooks off.
    /// </summary>
    [HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.BaseChanceThisGame), MethodType.Getter)]
    public static class Patch_Times_EventLean
    {
        public static void Postfix(IncidentWorker __instance, ref float __result)
        {
            if (__result <= 0f || !RimfolkPatches.On || !Times.On) return;
            try
            {
                var def = __instance?.def;
                if (def != null) __result *= Times.EventLean(def);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: an event's chance", e);
            }
        }
    }

    /// <summary>
    /// One of the colony's people dying while a time runs: who, when and how (TimesTracker.DeathOf), so its turn and its
    /// ending count only the dead that were its own. Read before the death (what killed them), kept only once they are
    /// really dead (another mod may stop a death). Off with the deeper game hooks.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_Times_Death
    {
        public static void Prefix(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit, out TimeDeath __state)
        {
            __state = null;
            if (!RimfolkPatches.On || __instance == null || __instance.Dead || !__instance.IsColonist) return;
            try
            {
                if (TimesTracker.Instance?.KeepsDead == true) __state = TimesTracker.DeathOf(__instance, dinfo, exactCulprit);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: a death", e);
            }
        }

        public static void Postfix(Pawn __instance, TimeDeath __state)
        {
            if (__state == null || __instance == null || !__instance.Dead) return;
            try
            {
                TimesTracker.Instance?.NoteDeath(__state);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: a death", e);
            }
        }
    }

    /// <summary>An event that came at a home: what came lately, and the time's own story (TimesTracker.Noted). Off with the deeper game hooks.</summary>
    [HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.TryExecute))]
    public static class Patch_Times_Came
    {
        public static void Postfix(IncidentWorker __instance, IncidentParms parms, bool __result)
        {
            if (!__result || !RimfolkPatches.On || __instance?.def == null) return;
            try
            {
                if (parms?.target is Map map) TimesTracker.Noted(__instance.def, map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the times: an event that came", e);
            }
        }
    }
}
