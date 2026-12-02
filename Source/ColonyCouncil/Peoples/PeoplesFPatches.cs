using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonyCouncil
{
    // Release F's game hooks (Peoples/PeoplesF.cs, PeoplesF2.cs), each off with the deeper game hooks (RimfolkPatches.On):
    // the Signal Line's mast warning of a raid a little before it comes, the Deepwell Union's strike stalling its trade
    // (no caravans, nothing sold by its visitors, no trade at its pits), and a citizen's terms with the Last Republic's
    // traders.

    /// <summary>
    /// A raid the storyteller sends to a home whose relay mast sings (not a quest's, not one coming back out of the game's
    /// queue) goes into the game's incident queue a couple of hours on, and the line's warning is told now
    /// (RelayMast.Warn); the storyteller doesn't fire it now. Where no mast sings, a landing party of the Hollow Fleet
    /// camped at the home warns of it the same way, once a stay (Peoples/Events8/LandingParty.cs). The Conclave's watch on the sky (Patch_GlassHold) holds
    /// only the sky's conditions, so the two never hold the same incident. Before any of that, while a warden of the quiet's word on the
    /// void's next threat holds for the home (Peoples/Events9/VoidListens.cs), one of the void's threats the storyteller sends there takes
    /// the form the warden named, when that one can come (nothing is added). A raid another hook already held (the dealings'
    /// watchtower or pen friend, a banner hired) is left to it, so it is never put in the queue twice.
    /// </summary>
    [HarmonyPatch(typeof(Storyteller), nameof(Storyteller.TryFire))]
    public static class Patch_LineMastWarns
    {
        public static bool Prefix(FiringIncident fi, bool queued, ref bool __result, bool __runOriginal)
        {
            if (!__runOriginal) return false;
            // A warden of the quiet's word on the void's next threat (Peoples/Events9/VoidListens.cs): the storyteller's own takes that form.
            if (!queued && RimfolkPatches.On && fi?.def != null)
            {
                try
                {
                    VoidListens.Steer(fi);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("peoples' events 9: the void's word", e);
                }
            }
            if (queued || !RimfolkPatches.On || fi?.def == null || !(fi.def.Worker is IncidentWorker_Raid)) return true;
            try
            {
                // The Fleet's landing party's watch spots it first, where no mast sings (Peoples/Events8/LandingParty.cs).
                if (!RelayMast.Warn(fi) && !LandingParty.Warn(fi)) return true;
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: the mast warns of a raid", e);
                return true;
            }
        }
    }

    /// <summary>A Deepwell Union on strike sends no trader caravan (UnionStrike.Striking).</summary>
    [HarmonyPatch(typeof(IncidentWorker_TraderCaravanArrival), nameof(IncidentWorker_TraderCaravanArrival.FactionCanBeGroupSource))]
    public static class Patch_UnionStrikeCaravans
    {
        public static void Postfix(Faction f, ref bool __result)
        {
            if (!__result || !RimfolkPatches.On) return;
            try
            {
                if (UnionStrike.Striking(f)) __result = false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: a strike's caravans", e);
            }
        }
    }

    /// <summary>The visitors of a Deepwell Union on strike bring nothing to sell: none of them is made a trader.</summary>
    [HarmonyPatch(typeof(IncidentWorker_VisitorGroup), "TryConvertOnePawnToSmallTrader")]
    public static class Patch_UnionStrikeVisitors
    {
        public static bool Prefix(Faction faction, ref bool __result)
        {
            if (!RimfolkPatches.On) return true;
            try
            {
                if (!UnionStrike.Striking(faction)) return true;
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: a strike's visitors", e);
                return true;
            }
        }
    }

    /// <summary>A pit of a Deepwell Union on strike doesn't trade with the colony's caravans.</summary>
    [HarmonyPatch(typeof(Settlement), nameof(Settlement.CanTradeNow), MethodType.Getter)]
    public static class Patch_UnionStrikeTown
    {
        public static void Postfix(Settlement __instance, ref bool __result)
        {
            if (!__result || !RimfolkPatches.On || __instance == null) return;
            try
            {
                if (UnionStrike.Striking(__instance.Faction)) __result = false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: a strike's pits", e);
            }
        }
    }

    /// <summary>A trader of the Last Republic (a caravan's or a visitor's) gives a colony holding its papers a citizen's terms (Papers.Terms).</summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.TradePriceImprovementOffsetForPlayer), MethodType.Getter)]
    public static class Patch_PapersPawnTerms
    {
        public static void Postfix(Pawn __instance, ref float __result)
        {
            if (!RimfolkPatches.On || __instance?.Faction == null || __instance.Faction.IsPlayer) return;
            try
            {
                __result += Papers.Terms(__instance.Faction);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: a citizen's terms with a trader", e);
            }
        }
    }

    /// <summary>A town of the Last Republic gives the colony's caravan a citizen's terms while the colony holds its papers.</summary>
    [HarmonyPatch(typeof(Settlement), nameof(Settlement.TradePriceImprovementOffsetForPlayer), MethodType.Getter)]
    public static class Patch_PapersTownTerms
    {
        public static void Postfix(Settlement __instance, ref float __result)
        {
            if (!RimfolkPatches.On || __instance?.Faction == null) return;
            try
            {
                __result += Papers.Terms(__instance.Faction);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("peoples F: a citizen's terms at a town", e);
            }
        }
    }
}
