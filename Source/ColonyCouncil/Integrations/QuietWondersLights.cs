using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders (choco.quietwonders) darkens a room once everyone in it is asleep in bed, and lifts the dark when one of
    /// them wakes, fading a third of the way a second (its QWLife: <c>roomDim</c>, a room's darkness 0 to 1, moved toward 1
    /// for the rooms in <c>asleepRooms</c> and toward 0 for the others, in <c>Draw</c>). The player, 28 November 2026: "this
    /// light transition is kind of a smooth transition, while like a light bulb, if you turn it on and off, it's like an
    /// immediate transition. I think this would make more sense". While the setting is on, a room goes dark at once when
    /// the last one in it is asleep, and light at once when one wakes: before its Draw each frame, its rooms' darkness is set
    /// to where it is heading. Its own look and timing of noticing who sleeps are kept. Found by name; without the mod, or
    /// with fields of another shape, nothing happens.
    /// </summary>
    public static class QuietWondersLights
    {
        public const string PackageId = "choco.quietwonders";
        public const string LifeType = "QuietWonders.QWLife", DrawMethod = "Draw", DimField = "roomDim", AsleepField = "asleepRooms";

        public static bool On => ColonyCouncilMod.Settings?.quietWondersLightSwitch ?? true;

        private static MethodInfo target;
        private static FieldInfo dimField, asleepField;
        private static bool looked, failed;

        /// <summary>Its QWLife.Draw(Map), with the two fields of the shapes Rimfolk knows; else null.</summary>
        public static MethodInfo Target()
        {
            if (looked) return target;
            looked = true;
            try
            {
                var type = GenTypes.GetTypeInAnyAssembly(LifeType);
                if (type == null) return null;
                dimField = AccessTools.Field(type, DimField);
                asleepField = AccessTools.Field(type, AsleepField);
                if (dimField == null || !dimField.IsStatic || dimField.FieldType != typeof(Dictionary<int, float>)
                    || asleepField == null || !asleepField.IsStatic || asleepField.FieldType != typeof(HashSet<int>)) return null;
                target = AccessTools.Method(type, DrawMethod, new[] { typeof(Map) });
                if (target != null && !target.IsStatic) target = null;
            }
            catch (Exception e)
            {
                target = null;
                CouncilLog.ErrorOnce("Quiet Wonders' sleeping rooms: finding them", e);
            }
            return target;
        }

        /// <summary>Each room's darkness set to where it is heading: dark for the rooms asleep, light for the rest.</summary>
        public static void Switch()
        {
            if (failed || dimField == null || asleepField == null) return;
            try
            {
                if (!(dimField.GetValue(null) is Dictionary<int, float> dim) || !(asleepField.GetValue(null) is HashSet<int> asleep)) return;
                foreach (int id in asleep) dim[id] = 1f;
                if (dim.Count > asleep.Count || dim.Keys.Any(k => !asleep.Contains(k)))
                    foreach (int id in dim.Keys.Where(k => !asleep.Contains(k)).ToList())
                        dim[id] = 0f;
            }
            catch (Exception e)
            {
                failed = true;
                CouncilLog.ErrorOnce("Quiet Wonders' sleeping rooms: switching them (its own fade from now)", e);
            }
        }
    }

    /// <summary>Quiet Wonders' sleeping rooms go dark and light at once, like a lamp switched (<see cref="QuietWondersLights"/>).</summary>
    [HarmonyPatch]
    public static class Patch_QuietWondersLights
    {
        public static bool Prepare() => QuietWondersLights.Target() != null;

        public static MethodBase TargetMethod() => QuietWondersLights.Target();

        public static string StandsDownWhy() =>
            GenTypes.GetTypeInAnyAssembly(QuietWondersLights.LifeType) == null ? "Quiet Wonders isn't loaded" : "Quiet Wonders' sleeping rooms aren't the ones Rimfolk knows";

        public static void Prefix()
        {
            if (RimfolkPatches.On && QuietWondersLights.On) QuietWondersLights.Switch();
        }
    }
}
