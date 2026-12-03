using System;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A guide for a journey (docs/hired-work.md, "The world and goods"): one of a people's own who knows the land walks in,
    /// waits at the gate for the colony's next caravan and goes with it out of sight, the way hired escorts do
    /// (Services/Escorts.cs: held in the world beside the caravan, on a map beside its people, back with it). With them the
    /// caravan takes less time over each tile (they know the short ways), forages more on the way, and an ambush or a demand on
    /// the road is often led around; one that comes all the same is seen coming, with fewer attackers ready. The colony is
    /// told each time. Paid a day's wage for each day away when back; no caravan set out, a day's wage for coming.
    /// Hooks (the deeper game hooks): the caravan's ticks a tile and its forage, the road's ambushes and demands.
    /// </summary>
    public static class Guides
    {
        private static string W(string key, params NamedArgument[] args) => WorldHire.W(key, args);

        /// <summary>The live guide's contract going with this caravan (away with it, its people among the caravan's), or null.</summary>
        public static ServiceContract With(Caravan cv)
        {
            var b = ServiceBook.Instance;
            if (b == null || cv == null || !cv.IsPlayerControlled) return null;
            foreach (var c in b.contracts)
            {
                if (c == null || c.kind != HiredWork.Guide || c.stage != DealStage.Running || c.away < 0 || c.party.Count == 0) continue;
                if (Hired.Alive(c).Count == 0) continue;
                var pawns = cv.PawnsListForReading;
                for (int i = 0; i < pawns.Count; i++)
                    if (c.party.Contains(pawns[i]))
                        return c;
            }
            return null;
        }

        /// <summary>
        /// What a guide is owed at the end: their day's wage for each day away back with the caravan; half that when the caravan
        /// was lost; one day's wage for coming when no caravan set out; nothing when they are gone or the colony turned on them.
        /// </summary>
        public static int Owed(ServiceContract c, HireEnd end, int days)
        {
            int wage = Hired.Payment(c);
            switch (end)
            {
                case HireEnd.Kept: return HiredWorldMath.GuideOwed(wage, days);
                case HireEnd.CaravanLost: return HiredWorldMath.GuideOwed(wage, days) / 2;
                case HireEnd.NoCaravan: return HiredWorldMath.GuideOwed(wage, 1);
                default: return 0;
            }
        }

        /// <summary>The endings the words know for a guide (others read as gone): back, no caravan, the caravan lost, gone, turned on.</summary>
        public static string EndWord(HireEnd end) =>
            end == HireEnd.Kept || end == HireEnd.NoCaravan || end == HireEnd.CaravanLost || end == HireEnd.Betrayed ? end.ToString() : "Gone";

        /// <summary>The words of a guide's journey over (Escorts.End).</summary>
        public static string EndText(ServiceContract c, HireEnd end, int days, string paid) =>
            W("CC_Far_Guide_End_" + EndWord(end), Services.People(c.people).Named("PEOPLE"), days.Named("DAYS"), paid.Named("PAID"), (c.work?.avoided ?? 0).Named("AVOIDED"),
                (c.work?.warned ?? 0).Named("WARNED"));

        // ================= On the road =================

        /// <summary>An ambush or a demand on the road for a guided caravan: led around now and then (it does not come), else seen coming (fewer ready to attack).</summary>
        public static bool OnTheRoad(IncidentParms parms, bool demand)
        {
            if (!(parms?.target is Caravan cv)) return true;
            var c = With(cv);
            if (c == null) return true;
            var w = c.work ??= new WorkOrder();
            if (HiredWorldMath.LedAround(Rand.Value))
            {
                w.avoided++;
                Inbox.Dirty();
                // apart: told as it happens on the road; the caravan goes on.
                Tell.Message(NewsKind.World, Importance.Notable, c.home, W(demand ? "CC_Far_Guide_LedAroundDemand" : "CC_Far_Guide_LedAround", cv.LabelCap.Named("CARAVAN"),
                    Services.People(c.people).Named("PEOPLE")), new LookTargets(cv), MessageTypeDefOf.PositiveEvent);
                return false;
            }
            w.warned++;
            if (!demand) parms.points = HiredWorldMath.Warned(parms.points);
            Inbox.Dirty();
            // apart: told as it happens on the road; the fight or the demand follows on the map.
            Tell.Message(NewsKind.World, Importance.Notable, c.home, W(demand ? "CC_Far_Guide_WarnedDemand" : "CC_Far_Guide_Warned", cv.LabelCap.Named("CARAVAN"),
                Services.People(c.people).Named("PEOPLE")), new LookTargets(cv), MessageTypeDefOf.CautionInput);
            return true;
        }
    }

    // ================= The game's hooks =================

    /// <summary>A caravan with a guide takes the guide's share of the time over each tile; the caravan's speed explained says why.</summary>
    [HarmonyPatch(typeof(CaravanTicksPerMoveUtility), nameof(CaravanTicksPerMoveUtility.GetTicksPerMove), new[] { typeof(Caravan), typeof(StringBuilder) })]
    public static class Patch_GuideCaravanSpeed
    {
        public static void Postfix(Caravan caravan, StringBuilder explanation, ref int __result)
        {
            if (!RimfolkPatches.On || __result <= 0) return;
            try
            {
                var c = Guides.With(caravan);
                if (c == null) return;
                __result = HiredWorldMath.GuidedTicks(__result);
                if (explanation != null)
                {
                    explanation.AppendLine();
                    explanation.Append("  " + WorldHire.W("CC_Far_Guide_SpeedLine", Services.People(c.people).Named("PEOPLE"), Mathf.RoundToInt(ServiceMath.GuideSpeed * 100f).Named("SHARE")));
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guide: a caravan's speed", e);
            }
        }
    }

    /// <summary>A caravan with a guide forages more on the way (the guide knows what grows where).</summary>
    [HarmonyPatch(typeof(ForagedFoodPerDayCalculator), nameof(ForagedFoodPerDayCalculator.GetForagedFoodCountPerInterval), new[] { typeof(Caravan), typeof(StringBuilder) })]
    public static class Patch_GuideCaravanForage
    {
        public static void Postfix(Caravan caravan, ref float __result)
        {
            if (!RimfolkPatches.On || __result <= 0f) return;
            try
            {
                if (Guides.With(caravan) != null) __result = HiredWorldMath.GuidedForage(__result);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guide: a caravan's forage", e);
            }
        }
    }

    /// <summary>An ambush on the road for a caravan with a guide: led around now and then, else seen coming (Guides.OnTheRoad).</summary>
    [HarmonyPatch(typeof(IncidentWorker_Ambush), "TryExecuteWorker")]
    public static class Patch_GuideAmbush
    {
        public static bool Prefix(IncidentParms parms, ref bool __result)
        {
            if (!RimfolkPatches.On) return true;
            try
            {
                if (Guides.OnTheRoad(parms, false)) return true;
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guide: an ambush on the road", e);
                return true;
            }
        }
    }

    /// <summary>A demand on the road for a caravan with a guide: led around now and then, else seen coming (Guides.OnTheRoad).</summary>
    [HarmonyPatch(typeof(IncidentWorker_CaravanDemand), "TryExecuteWorker")]
    public static class Patch_GuideDemand
    {
        public static bool Prefix(IncidentParms parms, ref bool __result)
        {
            if (!RimfolkPatches.On) return true;
            try
            {
                if (Guides.OnTheRoad(parms, true)) return true;
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guide: a demand on the road", e);
                return true;
            }
        }
    }
}
