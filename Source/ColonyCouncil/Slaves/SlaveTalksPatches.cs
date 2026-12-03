using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // The game hooks of the talks that win a slave over (Slaves/SlaveTalks.cs): the slave's inspect line, a line under the
    // slave tab's options, and the rebellion a slave kept after asking to stay free is likelier to start. Ideology only,
    // and only with the deeper game hooks on.

    /// <summary>One line under a slave's inspect string while the talks go on, or their ask waits: "Talks: coming round".</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
    public static class Patch_SlaveTalksInspect
    {
        public static void Postfix(Pawn __instance, ref string __result)
        {
            if (!RimfolkPatches.On || !ModsConfig.IdeologyActive || __instance == null || !__instance.IsSlaveOfColony) return;
            try
            {
                string line = SlaveTalks.InspectLine(__instance);
                if (line.NullOrEmpty()) return;
                __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks inspect line", e);
            }
        }
    }

    /// <summary>
    /// Under the slave tab's options (the game's own list, with "win over" among them): how the talks stand, as a pill in
    /// its colour, and what they rest on in its tooltip, in words only.
    /// </summary>
    [HarmonyPatch(typeof(ITab_Pawn_Visitor), "DoSlaveTab")]
    public static class Patch_SlaveTalksTab
    {
        public static void Postfix(Listing_Standard listing)
        {
            if (!RimfolkPatches.On || !ModsConfig.IdeologyActive || listing == null) return;
            try
            {
                var p = Find.Selector?.SingleSelectedThing as Pawn;
                if (p == null || !SlaveTalks.Shown(p)) return;
                listing.Gap(4f);
                var r = listing.GetRect(UiKit.PillHeight + 2f);
                string label = "CC_SlvT_Tab_Label".Translate().Resolve();
                float lw = Mathf.Min(r.width * 0.4f, UiKit.KeptWidth(label, GameFont.Small) + 4f);
                UiKit.LabelFit(new Rect(r.x, r.y, lw, r.height), label, UiKit.Dim);
                var s = SlaveTalks.StateOf(p);
                string tip = SlaveTalks.Tip(p);
                UiKit.Pill(r.x + lw + 6f, r.y + 1f, SlaveTalks.StateWord(s), SlaveTalks.StateColour(s), Icons.Trust, null, r.width - lw - 6f);
                TooltipHandler.TipRegion(r, tip);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks tab line", e);
            }
        }
    }

    /// <summary>
    /// A slave won over and kept a slave all the same is likelier to rebel while the memory lasts: the game's own mean
    /// time to a rebellion divided by SlaveTalksMath.KeptRebellionFactor (1.5; the game's own factors run from 1.7 to 20).
    /// The game's "won't rebel" stays. On the game's own working out of it, which its cache of each slave's time and its
    /// chance for the whole map both read.
    /// </summary>
    [HarmonyPatch(typeof(SlaveRebellionUtility), "InitiateSlaveRebellionMtbDaysHelper")]
    public static class Patch_SlaveTalksRebellion
    {
        public static void Postfix(Pawn pawn, ref float __result)
        {
            if (!RimfolkPatches.On || __result <= 0f || !ModsConfig.IdeologyActive) return;
            try
            {
                __result = SlaveTalksMath.RebellionMtb(__result, SlaveTalks.KeptAfterAsking(pawn));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks rebellion", e);
            }
        }
    }

    /// <summary>The game's own explanation of a slave's rebellion chance says so too, when it counts.</summary>
    [HarmonyPatch(typeof(SlaveRebellionUtility), nameof(SlaveRebellionUtility.GetSlaveRebellionMtbCalculationExplanation))]
    public static class Patch_SlaveTalksRebellionWhy
    {
        public static void Postfix(Pawn pawn, ref string __result)
        {
            if (!RimfolkPatches.On || !ModsConfig.IdeologyActive || __result.NullOrEmpty()) return;
            try
            {
                if (!SlaveTalks.KeptAfterAsking(pawn) || SlaveRebellionUtility.InitiateSlaveRebellionMtbDays(pawn) <= 0f) return;
                __result += "\n" + "CC_SlvT_RebellionWhy".Translate(SlaveTalksMath.KeptRebellionFactor.ToString("0.#").Named("FACTOR")).Resolve();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("slave talks rebellion explanation", e);
            }
        }
    }
}
