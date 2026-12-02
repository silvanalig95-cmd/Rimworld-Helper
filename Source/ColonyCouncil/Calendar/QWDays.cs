using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects at the colony's own days and its faith (CLAUDE.md, "Quiet Wonders' effects"): a sparkle over the
    /// one a gift is handed to on a day of gifts (Calendar/CalendarKeeping.cs), a few round those in view as a day or a custom
    /// becomes one of the colony's traditions, and at the end of a good ideoligion evening (Faith/FaithEvenings.cs) a soft glow
    /// at the altar it was held at (over its speaker without one) and a sparkle over each listener it left less sure of their
    /// own. None of these showed anything before, so without Quiet Wonders, or with its setting off, nothing changes. Only
    /// where the camera can see it (<see cref="QuietWondersFx"/>), a handful at a time, once a moment. Its effects by the names
    /// of <see cref="QWPMath"/>, each checked against the player's mods.
    /// </summary>
    public static class QWDays
    {
        private static readonly Color Gold = new Color(1f, 0.9f, 0.62f, 0.9f);
        private static readonly Color AltarGlow = new Color(1f, 0.86f, 0.62f, 0.5f);
        private static readonly Color Thoughtful = new Color(0.78f, 0.82f, 1f, 0.85f);

        /// <summary>How many: one sparkle a gift; two round each of three at a tradition born; the evening's glows, more for a fine one.</summary>
        public const int GiftSparkles = 1, TraditionPeople = 3, TraditionSparkles = 2, EveningGlows = 2, FineEveningGlows = 3;

        /// <summary>Spawned on the map being looked at (the helper checks the view itself).</summary>
        private static bool Here(Pawn p) => p != null && p.Spawned && p.Map != null && p.Map == Find.CurrentMap;

        private static void Sparkles(Pawn p, int count, Color color)
        {
            var head = p.DrawPos + new Vector3(0f, 0f, 0.35f);
            for (int i = 0; i < count; i++)
                QuietWondersFx.Show(p.Map, QWPMath.Sparkle, head + new Vector3(Rand.Range(-0.4f, 0.4f), 0f, Rand.Range(-0.3f, 0.3f)), color, Rand.Range(0.9f, 1.2f));
        }

        /// <summary>A gift handed over on a day of gifts, the giver beside the one it is for: a sparkle over them.</summary>
        public static void Gift(Pawn taker)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(taker)) return;
                Sparkles(taker, GiftSparkles, Gold);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a gift on a day of gifts", e);
            }
        }

        /// <summary>A day or a custom has just become one of the colony's traditions: a few sparkles round some of those in view.</summary>
        public static void TraditionBorn(IEnumerable<Pawn> colonists)
        {
            try
            {
                if (!QuietWondersFx.On || colonists == null) return;
                foreach (var p in colonists.Where(Here).InRandomOrder().Take(TraditionPeople))
                    Sparkles(p, TraditionSparkles, Gold);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a tradition born", e);
            }
        }

        /// <summary>
        /// A good ideoligion evening is over: a soft glow at the altar it was held at (or over its speaker), and a sparkle over
        /// each listener of another ideoligion it moved. A poor evening shows nothing.
        /// </summary>
        public static void Evening(Map map, Thing altar, Pawn speaker, List<Pawn> moved, bool fine)
        {
            try
            {
                if (!QuietWondersFx.On || map == null || map != Find.CurrentMap) return;
                Vector3? at = altar != null && altar.Spawned && altar.Map == map ? altar.TrueCenter() : Here(speaker) && speaker.Map == map ? speaker.DrawPos : (Vector3?)null;
                if (at.HasValue)
                {
                    int glows = fine ? FineEveningGlows : EveningGlows;
                    for (int i = 0; i < glows; i++)
                    {
                        var o = Rand.InsideUnitCircle * 0.5f;
                        QuietWondersFx.Show(map, QWPMath.Glow, at.Value + new Vector3(o.x, 0f, o.y), AltarGlow, Rand.Range(0.8f, 1.1f));
                    }
                }
                if (moved == null) return;
                foreach (var p in moved)
                    if (Here(p) && p.Map == map)
                        Sparkles(p, 1, Thoughtful);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at an ideoligion evening", e);
            }
        }
    }
}
