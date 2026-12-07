using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A craft or machine god standing beside someone of the colony as they make a thing (a crafted piece, a building, a
    /// work of art): the piece comes out one step finer, never past masterwork, once in some hours (GodWalk.CraftGodNear,
    /// docs/gods-walking.md point 2). Off with the deeper game hooks.
    /// </summary>
    [HarmonyPatch(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), new[] { typeof(Pawn), typeof(SkillDef), typeof(bool) })]
    public static class Patch_GodWalkFiner
    {
        public static void Postfix(Pawn pawn, ref QualityCategory __result)
        {
            if (!RimfolkPatches.On || !GodAvatar.Any || pawn?.Map == null || pawn.Faction != Faction.OfPlayer) return;
            try
            {
                var c = GodWalk.CraftGodNear(pawn);
                if (c == null) return;
                var q = (QualityCategory)GodWalkMath.Finer((int)__result);
                if (q == __result) return;
                __result = q;
                GodWalk.Finer(c, pawn, q);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a piece made beside a god", e);
            }
        }
    }
}
