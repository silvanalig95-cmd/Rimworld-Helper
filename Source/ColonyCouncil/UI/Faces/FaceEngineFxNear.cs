using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The large portrait's effects that need no open sky (round B of the player's pick of 5 December 2026): a fire's light,
    /// embers, sparks and smoke; the light falling into a room by day and dust in it; and on the person, masked to their
    /// shape, wet from the rain, snow on head and shoulders, the low sun's and the moon's light, and what they go through.
    /// </summary>
    public static partial class FaceEngine
    {
        private static void FxNearScene(Pawn p, Map map, BackdropWhere where, FxView v, ref PortraitFxScene s)
        {
        }

        private static void FxRunNear(FxView v, float dt, bool warm)
        {
        }

        private static void FxSpawnNear(FxView v, PortraitFx fx, int depth, ref FxBit b, bool warm)
        {
        }

        private static bool FxMoveNear(FxView v, PortraitFx fx, int depth, ref FxBit b, float dt) => false;

        private static void FxDrawNear(Rect local, FxView v, PortraitFx fx, int depth, FxPool pool, float dx, float dy)
        {
        }

        private static void FxBehindNear(Rect local, FxView v)
        {
        }

        private static void FxFrontNear(Rect local, FxView v)
        {
        }
    }
}
