using System;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects in diplomacy (the player's rule since 29 November 2026: "the Quiet Wonders mod should really
    /// also provide you with a ton of visual effects for gods and all other rimfolk occurences"; CLAUDE.md): threads of smoke
    /// and embers from a defence pact's signal fire by the gate; at a feast with guests, dust where a runner goes down at the
    /// race's turn and where a shot of the match lands, a few sparkles round a contest's winner and more round the feast's
    /// champion, a glint where the prize changes hands. Where Rimfolk showed the game's own effect before (the fire's smoke,
    /// the stumble's and the shot's puff), the call answers whether it showed anything and the caller shows the game's own
    /// when it didn't; the sparkles and the glint showed nothing before, so without Quiet Wonders nothing changes there.
    /// Only where the camera can see it (QuietWondersFx), a handful at a time. The pure part is <see cref="QWDiplomacyMath"/>.
    /// A pact's band, a liege's or a vassal's walking in raises the road's dust as a warlord's does (Pacts.Arrive,
    /// VisualTouches.BandArrives).
    /// </summary>
    public static class QWDiplomacy
    {
        private static readonly Color SparkleGold = new Color(1f, 0.9f, 0.62f, 0.9f);
        private static readonly Color GroundDust = new Color(0.8f, 0.72f, 0.6f, 0.7f);
        private static readonly Color SilverGlint = new Color(1f, 0.97f, 0.88f, 0.85f);

        private static bool Here(Pawn p) => p != null && p.Spawned && p.Map != null && p.Map == Find.CurrentMap;

        /// <summary>
        /// The signal fire just lit by the gate: threads of smoke going up from it and a few embers, so its watchers see the
        /// call. How many were shown (none: the game's smoke).
        /// </summary>
        public static int SignalFire(Map map, IntVec3 cell)
        {
            try
            {
                if (!QuietWondersFx.On || map == null || !cell.InBounds(map)) return 0;
                var top = cell.ToVector3Shifted() + new Vector3(0f, 0f, 0.3f);
                int n = 0;
                for (int i = 0; i < QWDiplomacyMath.FireThreads; i++)
                    if (QuietWondersFx.Show(map, QWDiplomacyMath.SmokeThread, top + new Vector3(Rand.Range(-0.15f, 0.15f), 0f, Rand.Range(0f, 0.2f)), null, Rand.Range(1f, 1.3f)))
                        n++;
                if (n > 0) QuietWondersFx.Scatter(map, QWDiplomacyMath.Ember, top, QWDiplomacyMath.FireEmbers, 0.25f);
                return n;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a signal fire", e);
                return 0;
            }
        }

        /// <summary>A runner going down at the race's turn: dust kicked up round their feet. False: the game's puff.</summary>
        public static bool Stumble(Pawn p)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p) || VisualTouches.Wet(p.Map)) return false;
                var feet = p.DrawPos + new Vector3(0f, 0f, -0.3f);
                return QuietWondersFx.Scatter(p.Map, QWDiplomacyMath.RunDust, feet, QWDiplomacyMath.StumbleDust, 0.3f, GroundDust) > 0;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at the race", e);
                return false;
            }
        }

        /// <summary>A shot of the match landing at (or beside) the mark: a puff of dust there, a little more for a miss. False: the game's puff.</summary>
        public static bool ShotLands(Map map, IntVec3 at, bool hit)
        {
            try
            {
                if (!QuietWondersFx.On || map == null || !at.InBounds(map) || !VisualTouches.Dusty(map, at)) return false;
                return QuietWondersFx.Scatter(map, QWDiplomacyMath.Dust, at.ToVector3Shifted(), QWDiplomacyMath.ShotPuffs(hit), 0.35f, GroundDust) > 0;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at the shooting match", e);
                return false;
            }
        }

        /// <summary>A contest won, or the feast's champion named: a few sparkles round them, rising (more for the champion).</summary>
        public static void Won(Pawn p, bool champion)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                var head = p.DrawPos + new Vector3(0f, 0f, 0.35f);
                int count = QWDiplomacyMath.Sparkles(champion);
                for (int i = 0; i < count; i++)
                    QuietWondersFx.Show(p.Map, QWDiplomacyMath.Sparkle, head + new Vector3(Rand.Range(-0.45f, 0.45f), 0f, Rand.Range(-0.35f, 0.3f)), SparkleGold, Rand.Range(0.9f, 1.2f));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a feast's winner", e);
            }
        }

        /// <summary>The prize handed over: a glint or two between the two, where it changes hands.</summary>
        public static void PrizeHanded(Pawn carrier, Pawn champ)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(champ)) return;
                var at = Here(carrier) && carrier.Map == champ.Map ? (carrier.DrawPos + champ.DrawPos) * 0.5f : champ.DrawPos;
                QuietWondersFx.Scatter(champ.Map, QWDiplomacyMath.Glint, at + new Vector3(0f, 0f, 0.2f), QWDiplomacyMath.PrizeGlints, 0.3f, SilverGlint);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at the prize", e);
            }
        }
    }
}
