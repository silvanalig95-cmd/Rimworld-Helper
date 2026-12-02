using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects at the heart's moments on the map (the player's rule of 29 November 2026, Quiet Wonders' effects
    /// for every Rimfolk occurrence; the review of the heart, the decrees and harm, 2 December 2026): a soft light round
    /// someone whose day off begins and whose worn-out day ran its course, and a few sparkles over someone a kind word was
    /// said to (the good side's release, Heart/GoodRelease.cs). Each shows only where the camera can see it; without Quiet
    /// Wonders, or with its setting off, the game's own sign shows instead (the meditation sign for rest, the heart for a
    /// kind word). Nothing here is saved; a fault here never stops the moment itself.
    /// </summary>
    public static class QWHeart
    {
        /// <summary>The day off's and the worn-out day's light: warm, as a lamp's.</summary>
        private static readonly Color RestLight = new Color(1f, 0.88f, 0.7f, 0.5f);
        /// <summary>The kind word's sparkles: a soft rose.</summary>
        private static readonly Color KindRose = new Color(1f, 0.78f, 0.8f, 0.9f);

        /// <summary>How many sparkles a kind word shows over the one who hears it.</summary>
        public const int KindSparkles = 3;

        private static bool Here(Pawn p) => p != null && p.Spawned && p.Map != null && p.Map == Find.CurrentMap;

        /// <summary>A soft light round them, and a sparkle or two rising: true when Quiet Wonders showed it.</summary>
        private static bool Light(Pawn p, int sparkles)
        {
            if (!QuietWondersFx.On) return false;
            bool shown = QuietWondersFx.Show(p.Map, QWPMath.Glow, p.DrawPos, RestLight, 0.9f);
            for (int i = 0; i < sparkles; i++)
            {
                var at = p.DrawPos + new Vector3(Rand.Range(-0.35f, 0.35f), 0f, Rand.Range(0.1f, 0.45f));
                shown |= QuietWondersFx.Show(p.Map, QWPMath.Sparkle, at, RestLight, Rand.Range(0.8f, 1f));
            }
            return shown;
        }

        /// <summary>Their day off begins: a soft light round them, else the game's sign of rest.</summary>
        public static void DayOff(Pawn p)
        {
            try
            {
                if (!Here(p)) return;
                if (!Light(p, 1)) FleckMaker.ThrowMetaIcon(p.Position, p.Map, FleckDefOf.Meditating);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a day off", e);
            }
        }

        /// <summary>Their worn-out day ran its course and they feel lighter: a soft light round them, else the game's sign of rest.</summary>
        public static void LetItOut(Pawn p)
        {
            try
            {
                if (!Here(p)) return;
                if (!Light(p, 2)) FleckMaker.ThrowMetaIcon(p.Position, p.Map, FleckDefOf.Meditating);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a worn-out day's end", e);
            }
        }

        /// <summary>A kind word said to <paramref name="other"/>: a few rose sparkles over them, else the game's heart.</summary>
        public static void KindWord(Pawn speaker, Pawn other)
        {
            try
            {
                if (!Here(other)) return;
                int shown = 0;
                if (QuietWondersFx.On)
                {
                    var head = other.DrawPos + new Vector3(0f, 0f, 0.35f);
                    for (int i = 0; i < KindSparkles; i++)
                    {
                        var at = head + new Vector3(Rand.Range(-0.35f, 0.35f), 0f, Rand.Range(-0.25f, 0.25f));
                        if (QuietWondersFx.Show(other.Map, QWPMath.Sparkle, at, KindRose, Rand.Range(0.85f, 1.1f))) shown++;
                    }
                }
                if (shown == 0) FleckMaker.ThrowMetaIcon(other.Position, other.Map, FleckDefOf.Heart);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a kind word", e);
            }
        }
    }
}
