using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects at the camps and for those who come in (the player, 29 November 2026: "Smoke threads and
    /// embers over camp fires; the snow crew's snow puffs, the beach-seiners' splashes, the well-diggers' dust and rock
    /// chips; dust as a caravan comes in"). Where Rimfolk showed the game's own effect before (a camp's or a gathering's
    /// fire, the haul's splash, a camp walking in, a warlord's band, a snow figure, a carved stone set up), the call answers
    /// whether it showed anything and the caller shows the game's own when it didn't. The work at the round 8 camps and the
    /// visitors' and couriers' caravans showed nothing of their own before, so without Quiet Wonders nothing changes there.
    /// Run on <see cref="VisualTouches"/>' look (twice a second at most, the map being looked at, cells in view), a few
    /// at a time. The pure part is <see cref="QWPMath"/>.
    /// </summary>
    public static class QWPCamps
    {
        private static readonly Color SmokeGrey = new Color(0.62f, 0.62f, 0.62f, 0.42f);
        private static readonly Color[] EmberColors = { new Color(1f, 0.45f, 0.12f, 0.85f), new Color(1f, 0.62f, 0.2f, 0.85f), new Color(1f, 0.78f, 0.35f, 0.85f) };
        private static readonly Color Snow = new Color(1f, 1f, 1f, 0.7f);
        private static readonly Color Water = new Color(0.85f, 0.9f, 1f, 0.65f);
        private static readonly Color Earth = new Color(0.75f, 0.68f, 0.58f, 0.45f);
        private static readonly Color Soil = new Color(0.55f, 0.48f, 0.4f, 1f);
        private static readonly Color RoadDust = new Color(0.86f, 0.78f, 0.64f, 0.4f);
        private static readonly Color SandDust = new Color(0.94f, 0.88f, 0.74f, 0.4f);

        // ---------------- A camp's fire, a gathering's fire ----------------

        /// <summary>
        /// A thread of smoke from the top of a lit fire and an ember or two going up from it, more often after dark
        /// (Touches/VisualTouches.cs, FireSmoke). False when Quiet Wonders showed nothing: the game's smoke and sparks then.
        /// </summary>
        public static bool FireSmoke(Thing fire, Map map, Vector3 top, bool dark)
        {
            if (!QuietWondersFx.On || fire == null || map == null) return false;
            var drift = new Vector3(Rand.Range(-0.04f, 0.04f), 0f, Rand.Range(0.22f, 0.36f));
            if (!QuietWondersFx.Show(map, QWPMath.SmokeThread, top, SmokeGrey, Rand.Range(0.9f, 1.2f), drift)) return false;
            if (Rand.Chance(QWPMath.EmberChance(dark)))
            {
                int n = Rand.RangeInclusive(1, 2);
                for (int i = 0; i < n; i++)
                    QuietWondersFx.Show(map, QWPMath.Ember, fire.DrawPos + new Vector3(Rand.Range(-0.22f, 0.22f), 0f, Rand.Range(-0.05f, 0.2f)), EmberColors[Rand.Range(0, EmberColors.Length)]);
            }
            return true;
        }

        // ---------------- Each look ----------------

        /// <summary>
        /// Each look of the touches' clock (Touches/VisualTouches.cs): the work at the round 8 camps (the snow crew's
        /// shovels, the seiners in the shallows, the well-diggers' spades), and every other look the dust behind caravans
        /// coming in (a camp's beasts, visitors with a pack animal or a herd, couriers with their pack animal or on their beasts).
        /// </summary>
        public static void Pulse(Map map, CellRect view, int pulses)
        {
            if (!QuietWondersFx.On || map == null) return;
            try
            {
                var camps = CampTracker.VisitorsAt(map);
                foreach (var c in camps)
                {
                    if (c == null || c.map != map || !c.Active || c.Hostile) continue;
                    string kind = c.kind?.defName;
                    if (kind == R8CCamps.SnowCrew) SnowCrew(c, map, view);
                    else if (kind == R8CCamps.Seiners) Seiners(c, map, view);
                    else if (kind == R8CCamps.WellDiggers) Diggers(c, map, view);
                }
                if (pulses % 2 == 0) Caravans(map, view, camps);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at the camps", e);
            }
        }

        /// <summary>At their work, where it's done: on the cell they stand on, not walking to it.</summary>
        private static bool AtWork(Pawn p, CellRect view, string jobDef) =>
            p?.CurJob != null && p.CurJobDef?.defName == jobDef && p.pather != null && !p.pather.Moving && p.Position == p.CurJob.targetA.Cell && view.Contains(p.Position);

        /// <summary>The snow crew's shovels (the game's own snow clearing): snow thrown up off the cell they clear.</summary>
        private static void SnowCrew(Camp c, Map map, CellRect view)
        {
            var clear = CampWorker_R8CSnowCrew.Clear;
            if (clear == null) return;
            int made = 0;
            foreach (var p in CampRound3.Up(c))
            {
                if (made >= QWPMath.MostWork) break;
                if (p.CurJobDef != clear || p.pather == null || p.pather.Moving || !view.Contains(p.Position) || !Rand.Chance(0.5f)) continue;
                var cell = p.CurJob.targetA.Cell;
                if (!cell.InBounds(map)) continue;
                // Thrown on past the shoveller, away from them.
                var away = (cell.ToVector3Shifted() - p.DrawPos).normalized;
                var drift = away * Rand.Range(0.25f, 0.5f) + new Vector3(Rand.Range(-0.15f, 0.15f), 0f, Rand.Range(0f, 0.15f));
                if (QuietWondersFx.Show(map, QWPMath.SnowPuff, cell.ToVector3Shifted() + new Vector3(Rand.Range(-0.3f, 0.3f), 0f, Rand.Range(-0.3f, 0.3f)), Snow, Rand.Range(0.8f, 1.1f), drift))
                    made++;
            }
        }

        /// <summary>The seiners wading with their net: splashes round them, a ring on the water now and then.</summary>
        private static void Seiners(Camp c, Map map, CellRect view)
        {
            int made = 0;
            foreach (var p in CampRound3.Up(c))
            {
                if (made >= QWPMath.MostWork) break;
                if (!AtWork(p, view, "Rimfolk_R8C_CampNet") || p.Position.GetTerrain(map)?.IsWater != true || !Rand.Chance(0.5f)) continue;
                var toward = p.CurJob.targetB.IsValid ? (p.CurJob.targetB.Cell.ToVector3Shifted() - p.DrawPos).normalized * 0.35f : Vector3.zero;
                if (QuietWondersFx.Show(map, QWPMath.Splash, p.DrawPos + toward + new Vector3(Rand.Range(-0.4f, 0.4f), 0f, Rand.Range(-0.3f, 0.2f)), Water, Rand.Range(1.4f, 1.9f), Vector3.zero))
                    made++;
                if (Rand.Chance(0.25f)) QuietWondersFx.Show(map, QWPMath.Ripple, p.DrawPos + new Vector3(0f, 0f, -0.2f), null, Rand.Range(0.8f, 1f), Vector3.zero);
            }
        }

        /// <summary>The well-diggers' spades: dust off the hole they dig, and rock chips thrown up out of it.</summary>
        private static void Diggers(Camp c, Map map, CellRect view)
        {
            int made = 0;
            foreach (var p in CampRound3.Up(c))
            {
                if (made >= QWPMath.MostWork) break;
                if (!AtWork(p, view, CampWorker_R8CWellDiggers.DigJob) || !Rand.Chance(0.45f)) continue;
                var hole = p.CurJob.targetB.IsValid ? p.CurJob.targetB.Cell : p.Position;
                if (!hole.InBounds(map)) continue;
                if (DigAt(map, hole.ToVector3Shifted(), p.DrawPos, Rand.RangeInclusive(1, 2)) > 0) made++;
            }
        }

        /// <summary>A spade's cut at a hole: a puff of dust and a few chips thrown up and away from the digger.</summary>
        private static int DigAt(Map map, Vector3 hole, Vector3 from, int chips)
        {
            int n = 0;
            var away = hole - from;
            away.y = 0f;
            away = away.sqrMagnitude < 0.01f ? new Vector3(0f, 0f, 1f) : away.normalized;
            if (Rand.Chance(0.6f) && QuietWondersFx.Show(map, QWPMath.BuildDust, hole + new Vector3(Rand.Range(-0.25f, 0.25f), 0f, Rand.Range(-0.2f, 0.2f)), Earth, Rand.Range(0.7f, 0.9f),
                    away * Rand.Range(0.15f, 0.3f) + new Vector3(Rand.Range(-0.1f, 0.1f), 0f, Rand.Range(0f, 0.1f))))
                n++;
            for (int i = 0; i < chips; i++)
            {
                var side = new Vector3(-away.z, 0f, away.x) * Rand.Range(-0.6f, 0.6f);
                var shade = Rand.Range(0.85f, 1.15f);
                var color = new Color(Mathf.Clamp01(Soil.r * shade), Mathf.Clamp01(Soil.g * shade), Mathf.Clamp01(Soil.b * shade), 1f);
                if (QuietWondersFx.ShowWith(map, QWPMath.RockChips[Rand.Range(0, QWPMath.RockChips.Length)], hole + new Vector3(Rand.Range(-0.2f, 0.2f), 0f, Rand.Range(-0.2f, 0.2f)), QWPMath.Chip,
                        color, 1f, away * Rand.Range(0.4f, 1f) + side))
                    n++;
            }
            return n;
        }

        // ---------------- Caravans coming in ----------------

        /// <summary>The dust behind those walking in: a camp's beasts, visitors and couriers who come as a caravan. A few a look in all.</summary>
        private static void Caravans(Map map, CellRect view, List<Camp> camps)
        {
            if (VisualTouches.Wet(map)) return;
            int made = 0;
            foreach (var c in camps)
            {
                // The camp's people raise their own dust on the road (Immersion/EventTouches.cs); here their beasts.
                if (c == null || c.phase != CampPhase.Coming || c.herd == null) continue;
                foreach (var a in c.herd)
                    if (made < QWPMath.MostDust && Walking(a, map, view) && Rand.Chance(0.45f) && Dust(map, a)) made++;
            }
            var visits = VisitorTracker.Instance?.trips;
            if (visits != null)
                foreach (var t in visits)
                {
                    if (made >= QWPMath.MostDust) break;
                    if (t == null || t.map != map || t.state != VisitState.Coming || !QWPMath.Caravan(t.pack, t.livestock, t.count)) continue;
                    foreach (var p in t.Party)
                        if (made < QWPMath.MostDust && Walking(p, map, view) && Rand.Chance(0.45f) && Dust(map, p)) made++;
                }
            var trips = CourierTracker.Instance?.trips;
            if (trips != null)
                foreach (var t in trips)
                {
                    if (made >= QWPMath.MostDust) break;
                    if (t == null || t.map != map || t.state != CourierState.Coming) continue;
                    int mounts = 0;
                    foreach (var m in t.mounts)
                        if (m != null) mounts++;
                    if (!QWPMath.CourierCaravan(t.animal != null, mounts)) continue;
                    foreach (var p in t.people)
                        if (made < QWPMath.MostDust && Walking(p, map, view) && Rand.Chance(0.45f) && Dust(map, p)) made++;
                    if (made < QWPMath.MostDust && Walking(t.animal, map, view) && Rand.Chance(0.45f) && Dust(map, t.animal)) made++;
                }
        }

        private static bool Walking(Pawn p, Map map, CellRect view) =>
            p != null && !p.Dead && p.Spawned && p.Map == map && p.pather != null && p.pather.Moving && view.Contains(p.Position) && VisualTouches.Dusty(map, p.Position);

        /// <summary>
        /// A low cloud of dust behind someone walking in on a dry road (sandier on sand), bigger behind a big beast. False
        /// when Quiet Wonders showed nothing (the caller's own dust, if it had any).
        /// </summary>
        public static bool Dust(Map map, Pawn p)
        {
            if (!QuietWondersFx.On || p == null || !p.Spawned || p.Map != map) return false;
            var f = p.Rotation.FacingCell;
            var back = new Vector3(-f.x, 0f, -f.z);
            var at = p.DrawPos + back * 0.3f + new Vector3(Rand.Range(-0.15f, 0.15f), 0f, -0.25f);
            bool sand = p.Position.GetTerrain(map)?.defName?.IndexOf("Sand", StringComparison.OrdinalIgnoreCase) >= 0;
            float size = Mathf.Clamp(Mathf.Sqrt(p.BodySize), 0.7f, 1.6f);
            var drift = back * Rand.Range(0.1f, 0.25f) + new Vector3(Rand.Range(-0.08f, 0.08f), 0f, Rand.Range(0f, 0.08f));
            if (!QuietWondersFx.ShowWith(map, QWPMath.BuildDust, at, QWPMath.RoadDust, sand ? SandDust : RoadDust, size, drift)) return false;
            if (Rand.Chance(0.35f)) QuietWondersFx.Show(map, QWPMath.RunDust, at, sand ? SandDust : RoadDust, size, back * Rand.Range(0.4f, 0.8f));
            return true;
        }

        // ---------------- Single moments ----------------

        /// <summary>
        /// Water worked at once (the seiners' haul, a well's water reached): splashes over a cell or two and a ring or two on
        /// the water; with <paramref name="haul"/>, the sound of fish in the net. How many were shown (none: the game's splash).
        /// </summary>
        public static int SplashBurst(Map map, IntVec3 at, bool haul)
        {
            if (!QuietWondersFx.On || map == null || !at.InBounds(map)) return 0;
            int n = 0, count = haul ? QWPMath.HaulSplashes : QWPMath.WellSplashes;
            var mid = at.ToVector3Shifted();
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * (haul ? 1.5f : 0.8f);
                if (QuietWondersFx.Show(map, QWPMath.Splash, mid + new Vector3(o.x, 0f, o.y), Water, Rand.Range(1.5f, 2.1f), Vector3.zero)) n++;
            }
            if (n == 0) return 0;
            for (int i = 0; i < 2; i++)
            {
                var o = Rand.InsideUnitCircle * 0.8f;
                QuietWondersFx.Show(map, QWPMath.Ripple, mid + new Vector3(o.x, 0f, o.y), null, Rand.Range(0.9f, 1.2f), Vector3.zero);
            }
            if (haul) QuietWondersFx.Play(map, QWPMath.FishSound, at);
            return n;
        }

        /// <summary>A snow figure stands where they made it (the snow carvers): snow puffs round it. How many (none: the game's white puff).</summary>
        public static int SnowBurst(Map map, Vector3 at)
        {
            if (!QuietWondersFx.On || map == null) return 0;
            int n = 0;
            for (int i = 0; i < QWPMath.SnowFigurePuffs; i++)
            {
                var o = Rand.InsideUnitCircle.normalized * Rand.Range(0.2f, 0.5f);
                if (QuietWondersFx.Show(map, QWPMath.SnowPuff, at + new Vector3(o.x, 0f, o.y), Snow, Rand.Range(1f, 1.3f), new Vector3(o.x, 0f, o.y) * Rand.Range(0.6f, 1f)))
                    n++;
            }
            return n;
        }

        /// <summary>Carved stone set down where it stands (the stone carvers): dust round its foot and a chip or two. How many (none: the game's puff).</summary>
        public static int StoneBurst(Map map, IntVec3 at)
        {
            if (!QuietWondersFx.On || map == null || !at.InBounds(map)) return 0;
            int n = 0;
            var mid = at.ToVector3Shifted();
            for (int i = 0; i < QWPMath.StoneDust; i++)
            {
                var o = Rand.InsideUnitCircle.normalized * Rand.Range(0.3f, 0.6f);
                if (QuietWondersFx.Show(map, QWPMath.BuildDust, mid + new Vector3(o.x, 0f, o.y), Earth, 1f, new Vector3(o.x, 0f, o.y) * Rand.Range(0.4f, 0.7f))) n++;
            }
            if (n > 0) n += DigAt(map, mid, mid + new Vector3(0f, 0f, -1f), 2);
            return n;
        }
    }
}
