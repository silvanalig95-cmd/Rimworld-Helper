using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The game's hidden getters that Rimfolk's interface patches read on every frame (the gear tab's colonist for each of
    /// its rows, the guest tab's pawn and the inspect pane's top), made once into direct calls (Harmony's open delegates)
    /// instead of a reflected call each time. A getter the game no longer has answers null (or false), as the reflected
    /// call on a missing getter did before.
    /// </summary>
    public static class GameGetters
    {
        private static readonly Func<ITab_Pawn_Gear, Pawn> GearPawnOf = Make<Func<ITab_Pawn_Gear, Pawn>>(AccessTools.PropertyGetter(typeof(ITab_Pawn_Gear), "SelPawnForGear"));
        private static readonly Func<ITab, Pawn> TabPawnOf = Make<Func<ITab, Pawn>>(AccessTools.PropertyGetter(typeof(ITab), "SelPawn"));
        private static readonly Func<InspectTabBase, float> PaneTopOf = Make<Func<InspectTabBase, float>>(AccessTools.PropertyGetter(typeof(InspectTabBase), "PaneTopY"));

        private static T Make<T>(MethodInfo getter) where T : Delegate
        {
            try
            {
                return getter == null ? null : AccessTools.MethodDelegate<T>(getter);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the game's getters: " + getter?.Name, e);
                return null;
            }
        }

        /// <summary>The colonist the gear tab shows (ITab_Pawn_Gear.SelPawnForGear), or null.</summary>
        public static Pawn GearPawn(ITab_Pawn_Gear tab) => tab != null && GearPawnOf != null ? GearPawnOf(tab) : null;

        /// <summary>The pawn an inspect tab shows (ITab.SelPawn), for a tab of another mod's type too; null otherwise.</summary>
        public static Pawn TabPawn(object tab) => tab is ITab t && TabPawnOf != null ? TabPawnOf(t) : null;

        /// <summary>Where the inspect pane's tabs start (InspectTabBase.PaneTopY); false when it can't be read.</summary>
        public static bool PaneTop(InspectTabBase tab, out float top)
        {
            top = 0f;
            if (tab == null || PaneTopOf == null) return false;
            top = PaneTopOf(tab);
            return true;
        }
    }
}
