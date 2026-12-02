using System;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects for the creatures' moments Rimfolk makes (the player, 2 December 2026, "perhaps they also fit
    /// elsewhere"): PokéWorld's Pokémon at home by their type (embers off a fire type warming a room, a cold vapour off an
    /// ice type, pollen over the crops a grass type helps, sparks at the battery an electric type charges, a soft light
    /// where a psychic type calms someone, splashes and steam where a water type douses a fire, dust at a spar) and its
    /// legendary visitors (their type's own at their feet now and then); A RimWorld of Magic's familiars (their faint light,
    /// a light passing between mage and animal while they bind, sparkles when bound, memory lights when one dies); and dust
    /// behind the herds crossing the land, thick when they stampede. Where the game's own showed before, the call answers
    /// whether it showed anything and the caller shows the game's own when it didn't; the legendary's own and the herds'
    /// dust showed nothing before, so nothing changes without Quiet Wonders there. Only in view, a few at a time; out of view
    /// the call answers true without making anything, so the caller's own isn't made there either (QWSweep.Unseen). The
    /// pure part is <see cref="QWSweepMath"/>.
    /// </summary>
    public static class QWSweepCreatures
    {
        private static readonly Color[] EmberColors = { new Color(1f, 0.45f, 0.12f, 0.85f), new Color(1f, 0.62f, 0.2f, 0.85f) };
        private static readonly Color ColdVapor = new Color(0.78f, 0.9f, 1f, 0.35f);
        private static readonly Color PollenGold = new Color(1f, 0.88f, 0.42f, 0.9f);
        private static readonly Color PaleSpark = new Color(1f, 0.96f, 0.62f, 1f);
        private static readonly Color Lavender = new Color(0.82f, 0.68f, 1f, 0.4f);
        private static readonly Color LavenderSparkle = new Color(0.86f, 0.74f, 1f, 0.9f);
        private static readonly Color FamiliarLight = new Color(0.74f, 0.62f, 1f, 0.3f);
        private static readonly Color FamiliarSparkle = new Color(0.8f, 0.7f, 1f, 0.85f);
        private static readonly Color FamiliarMemory = new Color(0.72f, 0.62f, 0.95f, 0.85f);
        private static readonly Color Water = new Color(0.85f, 0.9f, 1f, 0.65f);

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private static Vector3 Jitter(float r)
        {
            var o = Rand.InsideUnitCircle * r;
            return new Vector3(o.x, 0f, o.y);
        }

        // ================= PokéWorld's Pokémon at home (Integrations/PokeWorldTypes.cs) =================

        /// <summary>A fire type warming the room it rests in: an ember or two going up off it. False when nothing was shown (the game's heat glow then).</summary>
        public static bool Warm(Map map, Pawn mon)
        {
            if (mon == null) return false;
            if (!QWSweep.InView(map, mon.DrawPos)) return QWSweep.Unseen(map);
            bool shown = false;
            for (int i = 0, n = Rand.RangeInclusive(1, 2); i < n; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.Ember, Flat(mon.DrawPos) + Jitter(0.3f), EmberColors[Rand.Range(0, EmberColors.Length)]);
            return shown;
        }

        /// <summary>An ice type cooling the room it rests in: a cold vapour off it. False when nothing was shown (the game's pale glow then).</summary>
        public static bool Cool(Map map, Pawn mon)
        {
            if (mon == null) return false;
            if (!QWSweep.InView(map, mon.DrawPos)) return QWSweep.Unseen(map);
            return QuietWondersFx.Show(map, QWSweepMath.Vapor, Flat(mon.DrawPos) + Jitter(0.2f), ColdVapor, Rand.Range(0.5f, 0.65f));
        }

        /// <summary>A grass type helping the crops round it: pollen drifting up off one of them. False when nothing was shown (the game's green glows then).</summary>
        public static bool Grow(Map map, Vector3 crop)
        {
            if (!QWSweep.InView(map, crop)) return QWSweep.Unseen(map);
            return QuietWondersFx.Show(map, QWSweepMath.Pollen, Flat(crop) + Jitter(0.3f), PollenGold, Rand.Range(0.8f, 1f));
        }

        /// <summary>An electric type charging a battery: sparks at the battery and a pale glint over the Pokémon. False when nothing was shown.</summary>
        public static bool Charge(Map map, Vector3 battery, Vector3 mon)
        {
            if (!QWSweep.Sparks(map, battery, 2)) return false;
            QuietWondersFx.Show(map, QWSweepMath.Glint, Flat(mon) + new Vector3(0f, 0f, 0.3f), PaleSpark);
            return true;
        }

        /// <summary>A psychic type calming someone near a break: a soft light under it and sparkles over the one calmed. False when nothing was shown.</summary>
        public static bool Calm(Map map, Vector3 mon, Vector3 person)
        {
            if (!QWSweep.InView(map, mon) && !QWSweep.InView(map, person)) return QWSweep.Unseen(map);
            bool shown = QuietWondersFx.Show(map, QWSweepMath.Glow, Flat(mon), Lavender, Rand.Range(1f, 1.2f));
            for (int i = 0; i < 2; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.Sparkle, Flat(person) + new Vector3(Rand.Range(-0.3f, 0.3f), 0f, Rand.Range(0.2f, 0.6f)), LavenderSparkle);
            return shown;
        }

        /// <summary>A water type dousing a fire: splashes on it and steam going up. False when nothing was shown (the game's splash then).</summary>
        public static bool Douse(Map map, IntVec3 fire)
        {
            if (!QWSweep.InView(map, fire)) return QWSweep.Unseen(map);
            var at = Flat(fire.ToVector3Shifted());
            var splash = QWLandMath.Made[QWLandMath.PondSplash];
            bool shown = false;
            for (int i = 0; i < 2; i++)
                shown |= QuietWondersFx.ShowWith(map, splash.effect, at + Jitter(0.3f), splash.preset, Water, Rand.Range(1.2f, 1.5f), Vector3.zero);
            if (!shown) return false;
            QWLand.Steam(map, at, 0.6f, 2);
            return true;
        }

        // ================= PokéWorld's legendary visitors (Integrations/PokeWorldVisits.cs) =================

        /// <summary>
        /// A legendary visitor of PokéWorld's: now and then its type's own at its feet while it stays and is in view (embers,
        /// snow, sparks, drips, leaves, sparkles, a wisp, a gust...); with <paramref name="arrived"/>, a few as it comes onto
        /// the land. Showed nothing before; how many now.
        /// </summary>
        public static int Legendary(Pawn p, bool arrived)
        {
            try
            {
                if (p == null || !p.Spawned || p.Dead || !QWSweep.InView(p.Map, p.DrawPos)) return 0;
                if (!arrived && !Rand.Chance(QWSweepMath.LegendChance)) return 0;
                var types = PokeWorldLink.TypesOf(p.def);
                string type = types.Count > 0 ? types[Rand.Range(0, types.Count)] : null;
                string name = QWSweepMath.TypeEffect(type);
                var map = p.Map;
                var feet = Flat(p.DrawPos) + new Vector3(0f, 0f, -0.2f);
                float reach = Mathf.Clamp(Mathf.Sqrt(p.BodySize) * 0.5f, 0.4f, 1.4f);
                int n = 0;
                for (int i = 0, count = arrived ? QWSweepMath.LegendArrives : Rand.RangeInclusive(1, QWSweepMath.LegendStays); i < count; i++)
                {
                    var at = feet + Jitter(reach);
                    bool shown = name == QWSweepMath.Chips[0]
                        ? QWSweep.Stone(map, at.ToIntVec3(), null, 1, 0f)
                        : QuietWondersFx.Show(map, name, at);
                    if (shown) n++;
                }
                return n;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders at a legendary's visit", e);
                return 0;
            }
        }

        // ================= A RimWorld of Magic's familiars (Integrations/MagicFamiliars.cs) =================

        /// <summary>A familiar's faint light wherever it is, and now and then a sparkle off it. False when nothing was shown (the game's tinted glow then).</summary>
        public static bool FamiliarGlow(Map map, Vector3 at)
        {
            if (!QWSweep.InView(map, at)) return QWSweep.Unseen(map);
            if (!QuietWondersFx.Show(map, QWSweepMath.Glow, Flat(at), FamiliarLight, Rand.Range(0.8f, 1f))) return false;
            if (Rand.Chance(0.3f)) QuietWondersFx.Show(map, QWSweepMath.Sparkle, Flat(at) + Jitter(0.3f), FamiliarSparkle, 0.9f);
            return true;
        }

        /// <summary>
        /// While a mage and an animal sit together for the binding: a light passing from the animal to the mage, and a soft
        /// light at each. False when nothing was shown.
        /// </summary>
        public static bool Binding(Map map, Vector3 animal, Vector3 mage)
        {
            if (!QWSweep.InView(map, animal)) return QWSweep.Unseen(map);
            animal = Flat(animal);
            mage = Flat(mage);
            var way = mage - animal;
            var drift = way.sqrMagnitude < 0.01f ? Vector3.zero : way.normalized * QWSweepMath.PassingSpeed(way.magnitude);
            if (!QuietWondersFx.ShowWith(map, QWSweepMath.Sparkle, animal, QWSweepMath.Passing, FamiliarSparkle, 1f, drift)) return false;
            QuietWondersFx.Show(map, QWSweepMath.Glow, animal, FamiliarLight, 1f);
            QuietWondersFx.Show(map, QWSweepMath.Glow, mage, FamiliarLight, 0.8f);
            return true;
        }

        /// <summary>The animal is bound as a mage's familiar: sparkles rising round it and its soft light. False when nothing was shown.</summary>
        public static bool Bound(Map map, Vector3 at)
        {
            if (!QWSweep.InView(map, at)) return QWSweep.Unseen(map);
            at = Flat(at);
            bool shown = false;
            for (int i = 0; i < QWSweepMath.FamiliarBound; i++) shown |= QuietWondersFx.Show(map, QWSweepMath.Sparkle, at + Jitter(0.6f), FamiliarSparkle);
            if (shown) QuietWondersFx.Show(map, QWSweepMath.Glow, at, FamiliarLight, 1.4f);
            return shown;
        }

        /// <summary>A mage's familiar has died: memory lights rising over the mage, in the familiar's colour. False when nothing was shown.</summary>
        public static bool FamiliarLost(Map map, Vector3 mage)
        {
            if (!QWSweep.InView(map, mage)) return QWSweep.Unseen(map);
            mage = Flat(mage);
            bool shown = false;
            for (int i = 0; i < QWSweepMath.FamiliarLost; i++) shown |= QuietWondersFx.Show(map, QWSweepMath.Memory, mage + Jitter(0.6f), FamiliarMemory);
            return shown;
        }

        // ================= Herds crossing the land (Beasts/GreatHerds.cs and the game's own migrations) =================

        /// <summary>
        /// On every other look of the touches' clock (Touches/VisualTouches.cs): dust behind a few of a herd crossing the land
        /// in view on dry ground, more when it stampedes (its group sprinting for the edge). A few puffs a look in all.
        /// </summary>
        public static void Pulse(Map map, CellRect view, int pulses)
        {
            if (!QuietWondersFx.On || map?.lordManager == null || pulses % 2 != 0 || VisualTouches.Wet(map)) return;
            try
            {
                int made = 0;
                var lords = map.lordManager.lords;
                for (int i = 0; i < lords.Count && made < QWSweepMath.MostHerdDust; i++)
                {
                    var lord = lords[i];
                    if (!(lord?.LordJob is LordJob_ExitMapNear) || lord.ownedPawns.Count < QWSweepMath.HerdAtLeast) continue;
                    var herd = lord.ownedPawns;
                    for (int j = 0; j < herd.Count && made < QWSweepMath.MostHerdDust; j++)
                    {
                        var p = herd[j];
                        if (p == null || p.Faction != null || p.RaceProps == null || !p.RaceProps.Animal || !p.Spawned || p.Map != map || p.pather == null || !p.pather.Moving
                            || !view.Contains(p.Position) || !VisualTouches.Dusty(map, p.Position)) continue;
                        bool running = (p.mindState?.duty?.locomotion ?? LocomotionUrgency.Walk) >= LocomotionUrgency.Jog;
                        if (!Rand.Chance(QWSweepMath.HerdDustChance(running)) || !QWPCamps.Dust(map, p)) continue;
                        made++;
                        if (running)
                        {
                            var f = p.Rotation.FacingCell;
                            var back = new Vector3(-f.x, 0f, -f.z);
                            QuietWondersFx.Show(map, QWSweepMath.Kick, Flat(p.DrawPos) + back * 0.3f, null, Mathf.Clamp(Mathf.Sqrt(p.BodySize), 0.8f, 1.8f), back * Rand.Range(0.5f, 0.9f));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("Quiet Wonders behind the herds", e);
            }
        }
    }
}
