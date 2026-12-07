using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A signal fire that sent a request's word says so (the player, 5 December 2026: "I can't take a look at the request
    /// through the bonfire. I don't know whether it's required even to be burning for the request"): its inspect text names
    /// the request, the offers heard so far, and that it only had to be lit and is put out when the request closes; a button
    /// on it opens the request with its offers.
    /// </summary>
    public static class SignalFireMark
    {
        /// <summary>The fire's inspect lines, or null when it holds no open request.</summary>
        public static string InspectLines(Thing fire)
        {
            var r = Services.RequestOfFire(fire);
            if (r == null) return null;
            int heard = 0;
            foreach (var o in r.Heard) heard++;
            string offers = heard == 0 ? Services.W("CC_Svc_Fire_NoOffers") : Services.W("CC_Svc_Fire_Offers", heard.Named("COUNT"));
            return Services.W("CC_Svc_Fire_For", r.about.Named("ABOUT"), Services.People(r.to).Named("PEOPLE")) + "\n" + offers + "\n" + Services.W("CC_Svc_Fire_Note");
        }

        /// <summary>The button on the fire that opens its request, or null.</summary>
        public static Gizmo GizmoFor(Thing fire)
        {
            var r = Services.RequestOfFire(fire);
            if (r == null) return null;
            return new Command_Action
            {
                defaultLabel = Services.W("CC_Svc_Fire_Gizmo"),
                defaultDesc = Services.W("CC_Svc_Fire_Gizmo_Desc", r.about.Named("ABOUT")),
                icon = HiredUi.KindIcon(r.kind),
                action = () => Find.WindowStack.Add(r.kind == HiredWork.Lend ? (Window)new Dialog_LendOffers(r) : new Dialog_BountyOffers(r))
            };
        }
    }

    /// <summary>The signal fire's inspect text names its request.</summary>
    [HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]
    public static class Patch_SignalFireInspect
    {
        public static void Postfix(ThingWithComps __instance, ref string __result)
        {
            if (!RimfolkPatches.On || __instance == null || __instance.def != ThingDefOf.Campfire) return;
            try
            {
                string lines = SignalFireMark.InspectLines(__instance);
                if (lines.NullOrEmpty()) return;
                __result = __result.NullOrEmpty() ? lines : __result.TrimEndNewlines() + "\n" + lines;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("services: the signal fire's text", e);
            }
        }
    }

    /// <summary>The button on a signal fire that opens its request.</summary>
    [HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetGizmos))]
    public static class Patch_SignalFireGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, ThingWithComps __instance)
        {
            if (__result != null)
                foreach (var g in __result)
                    yield return g;
            if (!RimfolkPatches.On || __instance == null || __instance.def != ThingDefOf.Campfire) yield break;
            Gizmo more = null;
            try
            {
                more = SignalFireMark.GizmoFor(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("services: the signal fire's button", e);
            }
            if (more != null) yield return more;
        }
    }
}
