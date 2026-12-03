using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The game hooks for moving a group of things together (Building/GroupMove.cs): the button on what is selected, the
    /// builders' uninstall in place of taking a piece apart, and the mouse wheel turning the held group instead of zooming.
    /// </summary>
    public static class GroupMoveGuard
    {
        /// <summary>
        /// Set when a guard hook failed: from then on the group's own cells count as taken, so nothing is ordered onto a piece
        /// that still stands.
        /// </summary>
        public static bool Broken;

        /// <summary>
        /// A builder's job to take apart something in the way of an order (the game's deconstruct, or 1.6's deconstruct for a
        /// blueprint), turned into the game's own uninstall when the thing must be kept whole (<see cref="GroupMove.KeepWhole"/>):
        /// it is packed and carried to its own new place instead. A wall something still hangs on gets no job yet. Every
        /// other job is returned as it was.
        /// </summary>
        public static Job Swap(Job job)
        {
            if (job == null) return null;
            bool takeApart = job.def == JobDefOf.Deconstruct || job.def == JobDefOf.DeconstructForBlueprint;
            if (!takeApart) return job;
            var t = job.targetA.Thing;
            bool keep = GroupMove.KeepWhole(t, out bool notNow);
            switch (GroupMoveMath.BlockerJob(takeApart, keep, notNow))
            {
                case GroupMoveMath.BlockerWait:
                    return null;
                case GroupMoveMath.BlockerUninstall:
                    var un = JobMaker.MakeJob(JobDefOf.Uninstall, t);
                    un.ignoreDesignations = true;
                    return un;
                default:
                    return job;
            }
        }
    }

    /// <summary>
    /// A builder who finds one of a moving group's pieces (or anything with a reinstall order of its own) in the way of an
    /// order uninstalls it instead of taking it apart (GenConstruct.HandleBlockingThingJob). Always on, whatever the deeper
    /// hooks setting: it only ever keeps a thing whole.
    /// </summary>
    [HarmonyPatch(typeof(GenConstruct), nameof(GenConstruct.HandleBlockingThingJob))]
    public static class Patch_GroupMoveUninstallBlocker
    {
        public static void Postfix(ref Job __result)
        {
            if (GroupMoveGuard.Broken || __result == null) return;
            try
            {
                __result = GroupMoveGuard.Swap(__result);
            }
            catch (Exception e)
            {
                GroupMoveGuard.Broken = true;
                CouncilLog.ErrorOnce("moving together: keeping a piece in the way whole", e);
            }
        }
    }

    /// <summary>The same for the game's own pass that clears the way for blueprints (WorkGiver_DeconstructForBlueprint).</summary>
    [HarmonyPatch(typeof(WorkGiver_DeconstructForBlueprint), nameof(WorkGiver_DeconstructForBlueprint.JobOnThing))]
    public static class Patch_GroupMoveUninstallForBlueprint
    {
        public static void Postfix(ref Job __result)
        {
            if (GroupMoveGuard.Broken || __result == null) return;
            try
            {
                __result = GroupMoveGuard.Swap(__result);
            }
            catch (Exception e)
            {
                GroupMoveGuard.Broken = true;
                CouncilLog.ErrorOnce("moving together: keeping a piece in the way whole", e);
            }
        }
    }

    /// <summary>
    /// The "Move together" button on what is selected, once for the lot: on the first selected building the colony can
    /// move, when two or more are selected, or one with something on it that comes along.
    /// </summary>
    [HarmonyPatch(typeof(Building), nameof(Building.GetGizmos))]
    public static class Patch_GroupMoveGizmo
    {
        private static int frame = -1;
        private static Thing carrier;
        private static int count;
        private static bool show;
        private static KeyBindingDef key;
        private static bool keyLooked;

        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Building __instance)
        {
            if (__result != null)
                foreach (var g in __result)
                    yield return g;
            if (!RimfolkPatches.On || __instance == null) yield break;
            Gizmo more = null;
            try
            {
                more = Gizmo(__instance);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together: the button", e);
            }
            if (more != null) yield return more;
        }

        /// <summary>Who carries the button, and whether it shows, worked out once a frame for the whole selection.</summary>
        private static void Look()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            carrier = null;
            count = 0;
            show = false;
            var sel = Find.Selector?.SelectedObjects;
            if (sel == null || sel.Count == 0) return;
            for (int i = 0; i < sel.Count; i++)
                if (sel[i] is Building b && GroupMove.CanMove(b))
                {
                    carrier ??= b;
                    count++;
                }
            if (carrier == null) return;
            show = count >= 2;
            if (!show)
                foreach (var (b, _) in GroupMove.Riders((Building)carrier, carrier.Map))
                    if (GroupMove.CanMove(b))
                    {
                        show = true;
                        break;
                    }
        }

        private static Gizmo Gizmo(Building b)
        {
            if (b.Faction != Faction.OfPlayer || !b.Spawned) return null;
            Look();
            if (!show || carrier != b) return null;
            if (!keyLooked)
            {
                keyLooked = true;
                key = DefDatabase<KeyBindingDef>.GetNamedSilentFail("Council_Key_MoveTogether");
            }
            return new Command_MoveTogether
            {
                count = count,
                defaultLabel = "CC_GroupMove_Label".Translate().CapitalizeFirst(),
                defaultDesc = "CC_GroupMove_Desc".Translate(),
                icon = TexCommand.Install,
                hotKey = key,
                action = Designator_MoveTogether.Begin
            };
        }
    }

    /// <summary>
    /// The mouse wheel turns a held group instead of zooming the camera: the wheel's event is used up before the camera's
    /// own handling sees it (CameraDriver.CameraDriverOnGUI), except over a window, where the wheel scrolls the window.
    /// </summary>
    [HarmonyPatch(typeof(CameraDriver), nameof(CameraDriver.CameraDriverOnGUI))]
    public static class Patch_GroupMoveWheel
    {
        public static void Prefix()
        {
            try
            {
                var ev = Event.current;
                if (ev == null || ev.type != EventType.ScrollWheel) return;
                var held = Designator_MoveTogether.Held;
                if (held == null || Find.WindowStack?.GetWindowAt(UI.MousePositionOnUIInverted) != null) return;
                held.Wheel(ev.delta.y);
                ev.Use();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together: the mouse wheel", e);
            }
        }
    }

    /// <summary>
    /// The camera keeps its zoom for a frame in which the wheel turned while a group is held, should the camera read the
    /// wheel another way than by its event (CameraDriver.Update).
    /// </summary>
    [HarmonyPatch(typeof(CameraDriver), nameof(CameraDriver.Update))]
    public static class Patch_GroupMoveKeepZoom
    {
        private static readonly AccessTools.FieldRef<CameraDriver, float> desired = Field();

        private static AccessTools.FieldRef<CameraDriver, float> Field()
        {
            try
            {
                return AccessTools.FieldRefAccess<CameraDriver, float>("desiredSize");
            }
            catch
            {
                return null;
            }
        }

        public static void Prefix(CameraDriver __instance, out float __state)
        {
            __state = -1f;
            if (desired == null || __instance == null || Input.mouseScrollDelta.y == 0f) return;
            try
            {
                if (Designator_MoveTogether.Held != null) __state = desired(__instance);
            }
            catch
            {
                __state = -1f;
            }
        }

        public static void Postfix(CameraDriver __instance, float __state)
        {
            if (__state < 0f || desired == null || __instance == null) return;
            desired(__instance) = __state;
        }
    }
}
