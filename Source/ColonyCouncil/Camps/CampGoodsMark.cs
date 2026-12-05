using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A camp's goods keep no red cross (the player, 5 December 2026: "just hide disallow cross above them while still
    /// keeping the same the setting, so to say, active"): they stay forbidden to the colony and the camp still re-forbids
    /// them if they are allowed (Camp.Upkeep), but the mark isn't drawn over them. Their inspect text says whose they are.
    /// </summary>
    public static class CampGoodsMark
    {
        private static int frame = -1;
        private static Map frameMap;
        private static readonly List<Camp> owners = new List<Camp>();

        /// <summary>The camp on this thing's map that holds it as theirs, or null. Cheap enough for every frame: the map's camps are gathered once a frame.</summary>
        public static Camp OwnerOf(Thing t)
        {
            var map = t?.MapHeld;
            if (map == null) return null;
            if (Time.frameCount != frame || map != frameMap)
            {
                frame = Time.frameCount;
                frameMap = map;
                owners.Clear();
                var tracker = CampTracker.Instance;
                if (tracker != null)
                    foreach (var c in tracker.All)
                        if (c.map == map) owners.Add(c);
            }
            for (int i = 0; i < owners.Count; i++)
                if (owners[i].Owns(t)) return owners[i];
            return null;
        }

        /// <summary>The inspect line for a camp's goods: whose they are.</summary>
        public static string InspectLine(Thing t)
        {
            var c = OwnerOf(t);
            if (c == null) return null;
            return "CC_Camp_GoodsTheirs".Translate(c.Label.Named("NAME"), (c.faction?.Name ?? "").Named("FACTION")).Resolve();
        }
    }

    /// <summary>No forbidden cross over a camp's goods (still forbidden).</summary>
    [HarmonyPatch(typeof(OverlayDrawer), "RenderForbiddenOverlay")]
    public static class Patch_CampGoodsNoCross
    {
        public static bool Prefix(Thing t) => !RimfolkPatches.On || CampGoodsMark.OwnerOf(t) == null;
    }

    /// <summary>No large forbidden cross over a camp's bigger goods either.</summary>
    [HarmonyPatch(typeof(OverlayDrawer), "RenderForbiddenBigOverlay")]
    public static class Patch_CampGoodsNoBigCross
    {
        public static bool Prefix(Thing t) => !RimfolkPatches.On || CampGoodsMark.OwnerOf(t) == null;
    }

    /// <summary>A camp's goods say whose they are in their inspect text, since the cross is gone.</summary>
    [HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]
    public static class Patch_CampGoodsInspect
    {
        public static void Postfix(ThingWithComps __instance, ref string __result)
        {
            if (!RimfolkPatches.On || __instance is Pawn || __instance.def.category != ThingCategory.Item) return;
            string line = CampGoodsMark.InspectLine(__instance);
            if (line.NullOrEmpty()) return;
            __result = __result.NullOrEmpty() ? line : __result.TrimEndNewlines() + "\n" + line;
        }
    }
}
