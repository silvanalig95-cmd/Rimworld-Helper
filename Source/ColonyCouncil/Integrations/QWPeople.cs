using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects at people's moments (the player, 29 November 2026: "A sparkle at an inspiration or a granted
    /// wish, a wisp over the bed of a dream that comes true, petals at a wedding, memory lights at a farewell"): a few
    /// sparkles round someone Rimfolk inspires or whose wish is granted, a wisp over the bed of a dreamer whose dream came
    /// true, petals coming down over a couple just married, memory lights where someone leaves for good, where two say
    /// goodbye at a hand-over, over the bed of one who died in their sleep at the end of a long life, and now and then over a
    /// grave someone remembers at. None of these showed anything before, so without Quiet Wonders, or with its setting off,
    /// nothing changes. Only where the camera can see it (<see cref="QuietWondersFx"/>), a handful at a time, once a moment.
    /// The pure part is <see cref="QWPMath"/>.
    /// </summary>
    public static class QWPeople
    {
        private static readonly Color SparkleGold = new Color(1f, 0.9f, 0.62f, 0.9f);
        private static readonly Color DreamGood = new Color(0.62f, 0.88f, 1f, 0.8f);
        private static readonly Color DreamBad = new Color(0.72f, 0.72f, 0.84f, 0.7f);
        private static readonly Color PetalPink = new Color(0.92f, 0.66f, 0.76f, 0.88f);
        private static readonly Color PetalWhite = new Color(0.93f, 0.92f, 0.9f, 0.88f);
        /// <summary>Quiet Wonders' own memory colours: a grave's, and (warmer) a parting's.</summary>
        private static readonly Color GraveLight = new Color(0.78f, 0.86f, 1f, 0.85f);
        private static readonly Color PartingLight = new Color(1f, 0.9f, 0.82f, 0.85f);

        /// <summary>Spawned on the map being looked at (the helper checks the view itself).</summary>
        private static bool Here(Pawn p) => p != null && p.Spawned && p.Map != null && p.Map == Find.CurrentMap;

        /// <summary>A few sparkles round their head, rising: <paramref name="count"/> of them.</summary>
        private static int Sparkles(Pawn p, int count)
        {
            var head = p.DrawPos + new Vector3(0f, 0f, 0.35f);
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var at = head + new Vector3(Rand.Range(-0.45f, 0.45f), 0f, Rand.Range(-0.35f, 0.3f));
                if (QuietWondersFx.Show(p.Map, QWPMath.Sparkle, at, SparkleGold, Rand.Range(0.9f, 1.25f))) n++;
            }
            return n;
        }

        /// <summary>Rimfolk has just inspired them (a dream, a quirk, a goal reached, a good heart, a council answer): a few sparkles round them.</summary>
        public static void Inspired(Pawn p)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                Sparkles(p, QWPMath.InspiredSparkles);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at an inspiration", e);
            }
        }

        /// <summary>Their wish has just been granted: sparkles round them, more when it inspired them too.</summary>
        public static void Granted(Pawn p, bool inspired)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                Sparkles(p, inspired ? QWPMath.InspiredGrantedSparkles : QWPMath.GrantedSparkles);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a granted wish", e);
            }
        }

        /// <summary>
        /// The count on election day names them the winner of a seat, where they stand among those who came to hear it
        /// (Offices/OfficesElection.cs): a few sparkles round them, as at a granted wish. Nothing showed there before, so
        /// without Quiet Wonders nothing changes.
        /// </summary>
        public static void Elected(Pawn p)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                Sparkles(p, QWPMath.GrantedSparkles);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at an election's winner", e);
            }
        }

        /// <summary>
        /// The dream they had came true: a wisp or two over their bed (over them, if they have none here), pale blue for a
        /// good omen, greyer for a bad one.
        /// </summary>
        public static void DreamCameTrue(Pawn p, bool good)
        {
            try
            {
                if (!QuietWondersFx.On || p == null) return;
                var bed = p.ownership?.OwnedBed;
                Map map;
                Vector3 at;
                if (bed != null && bed.Spawned && bed.Map == Find.CurrentMap)
                {
                    map = bed.Map;
                    // Over the pillow end, where the dreamer's head lies.
                    at = bed.TrueCenter() + bed.Rotation.FacingCell.ToVector3() * 0.4f;
                }
                else if (Here(p))
                {
                    map = p.Map;
                    at = p.DrawPos;
                }
                else return;
                for (int i = 0; i < QWPMath.DreamWisps; i++)
                    QuietWondersFx.ShowWith(map, QWPMath.Wisp, at + new Vector3(Rand.Range(-0.4f, 0.4f), 0f, Rand.Range(-0.3f, 0.3f)), QWPMath.BedWisp, good ? DreamGood : DreamBad);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a dream come true", e);
            }
        }

        /// <summary>Two people just married: petals coming down round each of them, pink and white.</summary>
        public static void Wedding(Pawn a, Pawn b)
        {
            try
            {
                if (!QuietWondersFx.On) return;
                foreach (var p in new[] { a, b })
                {
                    if (!Here(p)) continue;
                    for (int i = 0; i < QWPMath.PetalsEach; i++)
                    {
                        var o = Rand.InsideUnitCircle * 1.3f;
                        QuietWondersFx.ShowWith(p.Map, QWPMath.WeddingPetal, p.DrawPos + new Vector3(o.x, 0f, o.y), QWPMath.Petal, Rand.Chance(0.55f) ? PetalPink : PetalWhite);
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a wedding", e);
            }
        }

        /// <summary>Memory lights rising round a point: <paramref name="count"/> of them, in a grave's colour or a parting's.</summary>
        private static int Lights(Map map, Vector3 at, int count, float radius, bool grave)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * radius;
                if (QuietWondersFx.Show(map, QWPMath.Memory, at + new Vector3(o.x, 0f, o.y), grave ? GraveLight : PartingLight)) n++;
            }
            return n;
        }

        /// <summary>Someone leaves the colony for good, from where they stand now: memory lights rising round them.</summary>
        public static void Farewell(Pawn p)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                Lights(p.Map, p.DrawPos, QWPMath.FarewellLights, 0.8f, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a farewell", e);
            }
        }

        /// <summary>Two say goodbye face to face (one going, one staying): a few memory lights between them.</summary>
        public static void Parting(Pawn a, Pawn b)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(a) || !Here(b) || a.Map != b.Map) return;
                Lights(a.Map, (a.DrawPos + b.DrawPos) * 0.5f, QWPMath.PartingLights, 0.5f, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a parting", e);
            }
        }

        /// <summary>At the end of a long life they die in their sleep: memory lights rising over the bed.</summary>
        public static void LastSleep(Pawn p)
        {
            try
            {
                if (!QuietWondersFx.On || !Here(p)) return;
                Lights(p.Map, p.DrawPos, QWPMath.LastSleepLights, 0.6f, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a last sleep", e);
            }
        }

        /// <summary>
        /// Someone remembers at a grave (a visit, a habit, a vigil, a remembrance; Immersion/Glows.cs): now and then a memory
        /// light rises from it, day or night, as Quiet Wonders' own does over a grave someone visits. Only at a grave, never
        /// a sickbed's vigil.
        /// </summary>
        public static void Remembered(Map map, IntVec3 cell)
        {
            if (!QuietWondersFx.On || map == null || !cell.InBounds(map) || !Rand.Chance(0.4f)) return;
            var grave = cell.GetFirstThing<Building_Grave>(map);
            if (grave == null) return;
            Lights(map, grave.TrueCenter(), 1, 0.45f, true);
        }

        /// <summary>
        /// A bell rung once over a grave, a name read or a tree planted at one (Peoples/After/PeopleSigns.cs): memory lights
        /// rising from it every time, not now and then as at a visit. False when nothing was shown.
        /// </summary>
        public static bool Rung(Map map, Vector3 at, int count = 2) => QuietWondersFx.On && map != null && Lights(map, at, count, 0.45f, true) > 0;

        /// <summary>
        /// One of the colony's own dead mourned at their grave (Peoples/After/PeopleMourn.cs): memory lights rising from it in
        /// the dead's own colour (their favourite, else their people's). False when nothing was shown.
        /// </summary>
        public static bool RememberedIn(Map map, Vector3 at, Color color, int count = 3)
        {
            if (!QuietWondersFx.On || map == null) return false;
            int n = 0;
            var c = new Color(color.r, color.g, color.b, GraveLight.a);
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * 0.45f;
                if (QuietWondersFx.Show(map, QWPMath.Memory, at + new Vector3(o.x, 0f, o.y), c)) n++;
            }
            return n > 0;
        }

        /// <summary>
        /// A candle's low glow at a grave after dark, or a torch's light (<paramref name="torch"/>; Immersion/Glows.cs):
        /// Quiet Wonders' soft glow, fainter than the game's since each lasts longer and two or three overlap; false when it
        /// isn't shown.
        /// </summary>
        public static bool Candle(Map map, Vector3 at, Color color, bool torch = false) =>
            QuietWondersFx.Show(map, QWPMath.Glow, at, new Color(color.r, color.g, color.b, torch ? QWPMath.TorchGlowAlpha : QWPMath.CandleGlowAlpha),
                torch ? Rand.Range(0.95f, 1.15f) : Rand.Range(0.5f, 0.62f));

        /// <summary>A cup raised at a toast (Immersion/Glows.cs): Quiet Wonders' glint over the head; false when it isn't shown.</summary>
        public static bool Cup(Map map, Vector3 at, Color color) => QuietWondersFx.Show(map, QWPMath.Glint, at, color, Rand.Range(0.9f, 1.1f));
    }
}
