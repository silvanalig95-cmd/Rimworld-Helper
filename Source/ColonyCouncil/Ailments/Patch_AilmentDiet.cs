using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A colonist ate something: noted for ailments (fruit and vegetables against scurvy, sweets for toothache). Only
    /// reads what was eaten. Without this hook (deeper game hooks off) the diet isn't known: scurvy never starts, and
    /// toothache only comes with the years.
    /// </summary>
    [HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
    public static class Patch_AilmentDiet
    {
        public static void Postfix(Thing __instance, Pawn ingester)
        {
            if (!RimfolkPatches.On || ingester == null || __instance?.def == null || ingester.Faction != Faction.OfPlayer || !ingester.RaceProps.Humanlike) return;
            try
            {
                AilmentTracker.Instance?.Notify_Ate(ingester, __instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailment meal hook", e);
            }
        }
    }

    /// <summary>
    /// Once the defs are loaded: the appendix operation gets the game's surgery outcomes, and a doctor who has just taken
    /// on a serious case is likelier to ask the council for a stocked infirmary (the wish's own conditions still apply:
    /// it only comes up when medicine is short).
    /// </summary>
    [StaticConstructorOnStartup]
    public static class AilmentStartup
    {
        static AilmentStartup()
        {
            try
            {
                // The appendix operation fails the way the game's own operations do.
                var appendix = DefDatabase<RecipeDef>.GetNamedSilentFail("Council_Surgery_RemoveAppendix");
                var removePart = DefDatabase<RecipeDef>.GetNamedSilentFail("RemoveBodyPart");
                if (appendix != null && appendix.surgeryOutcomeEffect == null)
                    appendix.surgeryOutcomeEffect = removePart?.surgeryOutcomeEffect;
                if (appendix != null && removePart != null) HumanlikeOperable(appendix, removePart);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailments: appendix operation", e);
            }
            try
            {
                var wish = DefDatabase<WishDef>.GetNamedSilentFail("Council_Wish_Infirmary");
                if (wish == null || AilmentDefOf.Council_Ail_HardCase == null) return;
                wish.triggers ??= new List<WishTrigger>();
                wish.triggers.Add(new WishTrigger
                {
                    key = "illness",
                    thoughts = new List<string> { AilmentDefOf.Council_Ail_HardCase.defName },
                    freshHours = 72,
                    boost = 4f
                });
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailments: infirmary wish", e);
            }
        }

        /// <summary>
        /// The appendix operation on every humanlike body the game operates on (a creepjoiner of Anomaly's, another mod's
        /// people): its def names only the baseliner, and anyone else who caught appendicitis could only be tended, though
        /// the letter says any doctor can take it out. A race the game removes body parts from takes it too. Read from the
        /// race's own list and the operation's, never through the race's cached list of all its operations, which another
        /// mod may still be adding to.
        /// </summary>
        private static void HumanlikeOperable(RecipeDef appendix, RecipeDef like)
        {
            appendix.recipeUsers ??= new List<ThingDef>();
            var cache = AccessTools.Field(typeof(ThingDef), "allRecipesCached");
            foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (d.race == null || !d.race.Humanlike || appendix.recipeUsers.Contains(d)) continue;
                if (!(d.recipes?.Contains(like) ?? false) && !(like.recipeUsers?.Contains(d) ?? false)) continue;
                appendix.recipeUsers.Add(d);
                cache?.SetValue(d, null);
            }
        }
    }
}
