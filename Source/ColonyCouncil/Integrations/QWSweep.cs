using System;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects in the rest of Rimfolk's occurrences (the player, 2 December 2026: "are quiet wonders also
    /// considered for all kinsd of occurences besides gods? perhaps they also fit elsewhere"; their rule since 29 November,
    /// CLAUDE.md): the storyteller's events and the dangers on the map, the answers' play-outs (a pyre, a fire laid, a stash
    /// burned, a likeness smashed), the peoples' events and their work, the old powers' knocking under the ground, and the
    /// founder's grave. Each call answers whether it showed anything, and the caller shows the game's own effect when it
    /// didn't (without Quiet Wonders or with its setting off), as before; where nothing showed before, nothing shows without
    /// it. Only on the map being looked at, within the camera's view, a handful at a time, once a moment or on the caller's
    /// own interval; out of the view nothing is made, and the call answers true so the caller's own isn't made there either
    /// (<see cref="Unseen"/>). No words, nothing of the gods. The creatures' part is <see cref="QWSweepCreatures"/>, the
    /// pure part <see cref="QWSweepMath"/>.
    /// </summary>
    public static class QWSweep
    {
        private static readonly Color Earth = new Color(0.75f, 0.68f, 0.58f, 0.45f);
        private static readonly Color Sand = new Color(0.94f, 0.88f, 0.74f, 0.45f);
        private static readonly Color AshDust = new Color(0.52f, 0.5f, 0.48f, 0.5f);
        private static readonly Color AshFleck = new Color(0.36f, 0.35f, 0.34f, 1f);
        private static readonly Color Charred = new Color(0.22f, 0.18f, 0.15f, 1f);
        private static readonly Color Plaster = new Color(0.78f, 0.75f, 0.7f, 1f);
        private static readonly Color Water = new Color(0.85f, 0.9f, 1f, 0.65f);
        private static readonly Color SmokeGrey = new Color(0.6f, 0.6f, 0.6f, 0.45f);
        private static readonly Color[] EmberColors = { new Color(1f, 0.45f, 0.12f, 0.85f), new Color(1f, 0.62f, 0.2f, 0.85f), new Color(1f, 0.78f, 0.35f, 0.85f) };
        private static readonly Color Copper = new Color(1f, 0.68f, 0.42f, 0.85f);
        private static readonly Color Vial = new Color(0.72f, 0.88f, 1f, 0.32f);
        private static readonly Color LampLight = new Color(1f, 0.8f, 0.5f, 0.3f);
        private static readonly Color Lantern = new Color(1f, 0.78f, 0.45f, 1f);
        private static readonly Color Snow = new Color(1f, 1f, 1f, 0.7f);
        private static readonly Color GreenLeaf = new Color(0.46f, 0.62f, 0.27f, 1f);
        private static readonly Color GraveLight = new Color(0.78f, 0.86f, 1f, 0.85f);

        // ================= Where it can be seen =================

        /// <summary>
        /// Quiet Wonders on and the point within the camera's view of the map being looked at (the world not shown): only
        /// then is anything made.
        /// </summary>
        internal static bool InView(Map map, Vector3 at)
        {
            if (!QuietWondersFx.On || map == null || map != Find.CurrentMap || Find.CameraDriver == null) return false;
            try
            {
                if (WorldRendererUtility.WorldRendered) return false;
                return Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(at.ToIntVec3());
            }
            catch
            {
                return false;
            }
        }

        internal static bool InView(Map map, IntVec3 cell) => cell.IsValid && InView(map, cell.ToVector3Shifted());

        /// <summary>
        /// What a helper here answers for a point out of the camera's view: with Quiet Wonders on and the map the one looked
        /// at, true, though nothing was made: nobody would see it, so the caller's own effect (the game's dust puff, its
        /// sparks) isn't made there either. Otherwise false, as before: the caller's own effect.
        /// </summary>
        internal static bool Unseen(Map map) => QuietWondersFx.On && map != null && map == Find.CurrentMap;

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

        private static bool Sandy(Map map, IntVec3 c) => c.InBounds(map) && c.GetTerrain(map)?.defName?.IndexOf("Sand", StringComparison.OrdinalIgnoreCase) >= 0;

        private static Color Shade(Color c, float a = 1f)
        {
            float s = Rand.Range(0.85f, 1.15f);
            return new Color(Mathf.Clamp01(c.r * s), Mathf.Clamp01(c.g * s), Mathf.Clamp01(c.b * s), a);
        }

        /// <summary>The natural rock at a cell or beside it (its colour for the chips), or null for plain stone.</summary>
        internal static ThingDef RockNear(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid) return null;
            foreach (var d in GenAdj.AdjacentCellsAndInside)
            {
                var c = cell + d;
                if (c.InBounds(map) && c.GetEdifice(map) is Building b && b.def.building != null && b.def.building.isNaturalRock) return b.def;
            }
            return null;
        }

        // ================= Earth =================

        /// <summary>
        /// A puff of dust where something is worked, set down or taken up (sandier on sand), in place of the game's dust
        /// puff of the same size. False when nothing was shown.
        /// </summary>
        public static bool Dust(Map map, IntVec3 cell, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            var tint = Sandy(map, cell) ? Sand : Earth;
            float scale = Mathf.Clamp(size, 0.5f, 1.6f);
            bool shown = false;
            for (int i = 0, n = size >= 1f ? 2 : 1; i < n; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.Dust, at + Jitter(0.3f * scale), tint, scale);
            return shown;
        }

        /// <summary>Dust kicked up at the feet (a spar, a drill, a beast put through its paces, one snapping as it circles). False when nothing was shown.</summary>
        public static bool Kick(Map map, IntVec3 cell, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            var tint = Sandy(map, cell) ? Sand : Earth;
            float scale = Mathf.Clamp(size * 1.4f, 0.6f, 1.8f);
            bool shown = false;
            for (int i = 0; i < 2; i++)
            {
                var o = Jitter(0.35f);
                shown |= QuietWondersFx.Show(map, QWSweepMath.Kick, at + o + new Vector3(0f, 0f, -0.25f), tint, scale, o * Rand.Range(0.8f, 1.4f));
            }
            return shown;
        }

        /// <summary>
        /// Earth turned: crumbs of soil dropping and a clod or two thrown, with a little dust (sowing, planting, digging, the
        /// ground lifting at a tree's foot or giving way underfoot). False when nothing was shown.
        /// </summary>
        public static bool Soil(Map map, IntVec3 cell, float size, int clods = 1)
        {
            if (!InView(map, cell)) return Unseen(map);
            bool shown = QWLand.Crumbs(map, cell, clods);
            if (size >= 0.7f) shown |= QuietWondersFx.Show(map, QWSweepMath.Dust, Flat(cell.ToVector3Shifted()) + Jitter(0.2f), Earth, Mathf.Clamp(size * 0.7f, 0.5f, 1f));
            return shown;
        }

        /// <summary>
        /// The ground heaving from beneath: clods and crumbs thrown and a cloud of dust (the old powers' knock under the
        /// ground and the thing coming up, stones come up in a field). False when nothing was shown.
        /// </summary>
        public static bool Heave(Map map, IntVec3 cell, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            bool shown = QWLand.Crumbs(map, cell, Mathf.Clamp(Mathf.RoundToInt(2f * size), 1, 5));
            var at = Flat(cell.ToVector3Shifted());
            for (int i = 0, n = size >= 1.5f ? 3 : 2; i < n; i++)
            {
                var o = Jitter(0.5f);
                shown |= QuietWondersFx.Show(map, QWSweepMath.Dust, at + o, Earth, Mathf.Clamp(size * 0.7f, 0.7f, 1.6f), o * 0.6f);
            }
            return shown;
        }

        /// <summary>
        /// Stone coming down or broken: chips of the rock thrown and lying a moment, and its dust, as Quiet Wonders' mining
        /// makes them (a rockfall, a den dug open, work torn down, a chisel, a stone set). Plain stone with no rock given. False
        /// when nothing was shown.
        /// </summary>
        public static bool Stone(Map map, IntVec3 cell, ThingDef rock, int chips, float dust)
        {
            if (!InView(map, cell)) return Unseen(map);
            return QWLand.RockFall(map, cell, rock, chips, dust);
        }

        /// <summary>Rock coming down at a dig: its chips thrown and lying a moment, its dust, and the sound of it. False when nothing was shown.</summary>
        public static bool Rockfall(Map map, IntVec3 cell, ThingDef rock)
        {
            if (!Stone(map, cell, rock, QWSweepMath.ChipsRockfall, 1.6f)) return false;
            QuietWondersFx.Play(map, QWSweepMath.RockSound, cell);
            return true;
        }

        /// <summary>
        /// Grit trickling down off a rock face that creaks, or dust off a roof under too much snow: a few crumbs dropping and
        /// fine dust hanging. With <paramref name="sound"/>, the sound of it. False when nothing was shown.
        /// </summary>
        public static bool Trickle(Map map, IntVec3 cell, ThingDef rock, bool sound = false)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            var tone = rock != null ? QWLand.RockColour(rock) : Plaster;
            bool shown = false;
            for (int i = 0, n = Rand.RangeInclusive(2, 3); i < n; i++)
                shown |= QuietWondersFx.ShowWith(map, QWSweepMath.Crumb, at + Jitter(0.4f), QWSweepMath.Trickle, Shade(tone));
            for (int i = 0; i < 2; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.Mote, at + Jitter(0.5f), new Color(tone.r, tone.g, tone.b, 0.8f));
            if (shown && sound) QuietWondersFx.Play(map, QWSweepMath.GritSound, cell);
            return shown;
        }

        /// <summary>
        /// Pieces flying off something broken (a fence come down, a likeness smashed): chips in the colour of what it was
        /// made of, thrown and lying a moment, and dust. False when nothing was shown.
        /// </summary>
        public static bool Wreck(Map map, IntVec3 cell, ThingDef stuff, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            var tone = stuff?.stuffProps != null ? stuff.stuffProps.color : new Color(QWLandMath.StoneR, QWLandMath.StoneG, QWLandMath.StoneB);
            return Chips(map, Flat(cell.ToVector3Shifted()), tone, Mathf.Clamp(Mathf.RoundToInt(3f * size), 2, 5)) | Dust(map, cell, size);
        }

        /// <summary>Chips in a colour thrown up and away from a point every way (QWPCamps' spade's chips, any way).</summary>
        private static bool Chips(Map map, Vector3 at, Color tone, int count)
        {
            bool shown = false;
            for (int i = 0; i < count; i++)
            {
                float a = Rand.Range(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                shown |= QuietWondersFx.ShowWith(map, QWSweepMath.Chips[Rand.Range(0, QWSweepMath.Chips.Length)], at + dir * Rand.Range(0.05f, 0.3f), QWPMath.Chip,
                    Shade(tone), 1f, dir * Rand.Range(0.4f, 1f));
            }
            return shown;
        }

        /// <summary>
        /// Dust round the foot of something just set up or built (a mast, a rod, a post, a hull, a well, a carving), in a
        /// ring and moving outward. False when nothing was shown.
        /// </summary>
        public static bool Set(Map map, IntVec3 cell, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            var tint = Sandy(map, cell) ? Sand : Earth;
            bool shown = false;
            for (int i = 0, n = size >= 1.2f ? 4 : 3; i < n; i++)
            {
                var o = Rand.InsideUnitCircle.normalized * Rand.Range(0.3f, 0.6f);
                var away = new Vector3(o.x, 0f, o.y);
                shown |= QuietWondersFx.Show(map, QWSweepMath.Dust, at + away, tint, Mathf.Clamp(size * 0.8f, 0.6f, 1.4f), away * Rand.Range(0.4f, 0.7f));
            }
            return shown;
        }

        /// <summary>Stone laid as a road: dust, and a chip of its stone now and then. False when nothing was shown.</summary>
        public static bool Paved(Map map, IntVec3 cell, float size)
        {
            if (!Dust(map, cell, size)) return false;
            if (Rand.Chance(0.5f)) Chips(map, Flat(cell.ToVector3Shifted()), new Color(QWLandMath.StoneR, QWLandMath.StoneG, QWLandMath.StoneB), QWSweepMath.ChipsWork);
            return true;
        }

        /// <summary>Cutting at burnt wood: ash dust and a chip of charred wood. False when nothing was shown.</summary>
        public static bool CharredCut(Map map, IntVec3 cell, float size)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            bool shown = QuietWondersFx.Show(map, QWSweepMath.Dust, at + Jitter(0.25f), AshDust, Mathf.Clamp(size, 0.5f, 1.2f));
            if (Rand.Chance(0.6f)) shown |= Chips(map, at, Charred, 1);
            return shown;
        }

        /// <summary>Ash scattered on the ice at a cell: grey flecks dropping and a little grey dust. False when nothing was shown.</summary>
        public static bool AshStrewn(Map map, IntVec3 cell)
        {
            if (!InView(map, cell)) return Unseen(map);
            var at = Flat(cell.ToVector3Shifted());
            bool shown = QuietWondersFx.ShowWith(map, QWSweepMath.Crumb, at + Jitter(0.4f), QWSweepMath.Trickle, Shade(AshFleck));
            if (Rand.Chance(0.5f)) shown |= QuietWondersFx.Show(map, QWSweepMath.Dust, at + Jitter(0.3f), AshDust, 0.6f);
            return shown;
        }

        // ================= Fire =================

        /// <summary>
        /// Something burning or just burnt: embers going up and a thread of smoke or two (a stash burned, a fire lit, a torch
        /// held to something). False when nothing was shown.
        /// </summary>
        public static bool Burn(Map map, Vector3 at, float size, int embers)
        {
            // Out of view, false as before: the game's smoke in its place lingers long enough to be seen by whoever looks there next.
            if (!InView(map, at)) return false;
            at = Flat(at);
            bool shown = false;
            for (int i = 0, n = size >= 1f ? 2 : 1; i < n; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.SmokeThread, at + Jitter(0.2f), SmokeGrey, Mathf.Clamp(size, 0.7f, 1.4f),
                    new Vector3(Rand.Range(-0.04f, 0.04f), 0f, Rand.Range(0.22f, 0.36f)));
            if (!shown) return false;
            Embers(map, at, embers);
            return true;
        }

        /// <summary>Embers going up off a fire. False when nothing was shown.</summary>
        public static bool Embers(Map map, Vector3 at, int count)
        {
            if (!InView(map, at)) return Unseen(map);
            at = Flat(at);
            bool shown = false;
            for (int i = 0; i < count; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.Ember, at + new Vector3(Rand.Range(-0.25f, 0.25f), 0f, Rand.Range(-0.05f, 0.25f)), EmberColors[Rand.Range(0, EmberColors.Length)]);
            return shown;
        }

        /// <summary>Smoke rising (a smoulder in the dry grass, a pyre burning), and now and then an ember. False when nothing was shown.</summary>
        public static bool Smoke(Map map, Vector3 at, float size)
        {
            // Out of view, false as before: the game's smoke in its place lingers long enough to be seen by whoever looks there next.
            if (!InView(map, at)) return false;
            at = Flat(at);
            if (!QuietWondersFx.Show(map, QWSweepMath.Smoke, at + Jitter(0.2f), SmokeGrey, Mathf.Clamp(size, 0.7f, 1.6f))) return false;
            if (Rand.Chance(0.3f)) Embers(map, at, 1);
            return true;
        }

        /// <summary>A light struck or a fire coaxed alight: a spark and an ember. False when nothing was shown.</summary>
        public static bool Kindle(Map map, Vector3 at)
        {
            if (!InView(map, at)) return Unseen(map);
            at = Flat(at);
            return QuietWondersFx.Show(map, QWSweepMath.Spark, at + Jitter(0.15f)) | Embers(map, at, 1);
        }

        // ================= Metal and power =================

        /// <summary>
        /// Sparks at metal or power work (a mast or a rod set up, a mech mended or linked, a frame built, salvage cut), and
        /// now and then a glint. False when nothing was shown.
        /// </summary>
        public static bool Sparks(Map map, Vector3 at, int count = QWSweepMath.SparksWork)
        {
            if (!InView(map, at)) return Unseen(map);
            at = Flat(at);
            bool shown = false;
            for (int i = 0; i < count; i++) shown |= QuietWondersFx.Show(map, QWSweepMath.Spark, at + Jitter(0.25f));
            if (shown && Rand.Chance(0.4f)) QuietWondersFx.Show(map, QWSweepMath.Glint, at + Jitter(0.2f) + new Vector3(0f, 0f, 0.2f));
            return shown;
        }

        /// <summary>The Line's work on the wire: sparks at the mast and a glint of the copper. False when nothing was shown.</summary>
        public static bool Wire(Map map, Vector3 at)
        {
            if (!Sparks(map, at, 2)) return false;
            QuietWondersFx.Show(map, QWSweepMath.Glint, Flat(at) + Jitter(0.2f) + new Vector3(0f, 0f, 0.3f), Copper);
            return true;
        }

        /// <summary>The Conclave's glass at work: a spark at the rod and the pale glow of the vials. False when nothing was shown.</summary>
        public static bool Glass(Map map, Vector3 at)
        {
            if (!Sparks(map, at, 1)) return false;
            QuietWondersFx.Show(map, QWSweepMath.Glow, Flat(at), Vial, Rand.Range(0.9f, 1.1f));
            return true;
        }

        /// <summary>Mending by lamplight: sparks at the work and the soft glow of the lamp they work by. False when nothing was shown.</summary>
        public static bool Lamp(Map map, Vector3 work, Vector3 lamp)
        {
            if (!Sparks(map, work, 2)) return false;
            QuietWondersFx.Show(map, QWSweepMath.Glow, Flat(lamp), LampLight, Rand.Range(0.8f, 1f));
            return true;
        }

        /// <summary>A lantern carried through the dark: Quiet Wonders' soft light, as a torch's (QWPeople.Candle). False when nothing was shown.</summary>
        public static bool LanternLight(Map map, Vector3 at) => InView(map, at) ? QWPeople.Candle(map, at, Lantern, true) : Unseen(map);

        // ================= Water =================

        /// <summary>
        /// Water splashing at a point (seals at play, water poured out, a fish landed, something pulled out of the water, a
        /// lantern set on it): its splash, more for a bigger one, and a ring where it is water. False when nothing was shown.
        /// </summary>
        public static bool Splash(Map map, Vector3 at, float size)
        {
            if (!InView(map, at)) return Unseen(map);
            at = Flat(at);
            var splash = QWLandMath.Made[QWLandMath.PondSplash];
            bool shown = false;
            for (int i = 0, n = size >= 1.4f ? 3 : size >= 1f ? 2 : 1; i < n; i++)
                shown |= QuietWondersFx.ShowWith(map, splash.effect, at + Jitter(0.3f * Mathf.Max(1f, size)), splash.preset, Water, Mathf.Clamp(size, 0.7f, 1.5f), Vector3.zero);
            var c = at.ToIntVec3();
            if (shown && c.InBounds(map) && c.GetTerrain(map)?.IsWater == true) QuietWondersFx.Show(map, QWSweepMath.Ripple, at, null, Rand.Range(0.8f, 1.1f), Vector3.zero);
            return shown;
        }

        /// <summary>A hull let down into the water: splashes all round it and rings on the water. False when nothing was shown.</summary>
        public static bool Launch(Map map, IntVec3 at)
        {
            if (!InView(map, at)) return Unseen(map);
            var mid = Flat(at.ToVector3Shifted());
            var splash = QWLandMath.Made[QWLandMath.PondSplash];
            bool shown = false;
            for (int i = 0; i < QWSweepMath.LaunchSplashes; i++)
            {
                var o = Rand.InsideUnitCircle.normalized * Rand.Range(0.8f, 1.5f);
                shown |= QuietWondersFx.ShowWith(map, splash.effect, mid + new Vector3(o.x, 0f, o.y), splash.preset, Water, Rand.Range(1.3f, 1.8f), Vector3.zero);
            }
            if (!shown) return false;
            for (int i = 0; i < 2; i++) QuietWondersFx.Show(map, QWSweepMath.Ripple, mid + Jitter(1f), null, Rand.Range(1f, 1.3f), Vector3.zero);
            return true;
        }

        // ================= Snow =================

        /// <summary>Snow thrown down off a roof by a shovel: a few puffs of it falling away. False when nothing was shown.</summary>
        public static bool SnowThrown(Map map, Vector3 at)
        {
            if (!InView(map, at)) return Unseen(map);
            at = Flat(at);
            bool shown = false;
            for (int i = 0; i < 2; i++)
                shown |= QuietWondersFx.Show(map, QWSweepMath.SnowPuff, at + Jitter(0.3f), Snow, Rand.Range(0.9f, 1.2f),
                    new Vector3(Rand.Range(-0.3f, 0.3f), 0f, Rand.Range(-0.5f, -0.2f)));
            return shown;
        }

        // ================= Trees, crops and leaves =================

        /// <summary>Leaves coming down round a point, green, or turned in autumn. How many.</summary>
        private static int Leaves(Map map, Vector3 at, int count, float radius, bool autumn)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
                if (QuietWondersFx.ShowWith(map, QWSweepMath.Leaf, at + Jitter(radius), QWSweepMath.TreeLeaf, autumn ? (Color?)null : Shade(GreenLeaf))) n++;
            return n;
        }

        /// <summary>A tree without leaves now (in the cold, or stripped); one that can't be read counts as bare, so no leaves.</summary>
        private static bool Bare(Plant tree)
        {
            try
            {
                return tree == null || tree.LeaflessNow;
            }
            catch
            {
                return true;
            }
        }

        private static bool Autumn(Map map) => GenLocalDate.Season(map) == Season.Fall;

        /// <summary>A tree coming down: its leaves (none off a bare one), dust and earth torn up at its foot. False when nothing was shown.</summary>
        public static bool Felled(Map map, IntVec3 at, Plant tree)
        {
            if (!InView(map, at)) return Unseen(map);
            bool shown = Heave(map, at, 1.5f);
            if (!Bare(tree)) shown |= Leaves(map, Flat(at.ToVector3Shifted()), QWSweepMath.LeavesFelled, 1.4f, Autumn(map)) > 0;
            return shown;
        }

        /// <summary>A tree leaning in the wind: a leaf or two shaken off its crown (none off a bare one). False when nothing was shown.</summary>
        public static bool Shaken(Map map, Plant tree)
        {
            if (tree == null || !tree.Spawned || Bare(tree)) return false;
            if (!InView(map, tree.Position)) return Unseen(map);
            return Leaves(map, Flat(tree.DrawPos) + new Vector3(0f, 0f, 0.4f), QWSweepMath.LeavesShaken, 0.8f, Autumn(map)) > 0;
        }

        /// <summary>A seedling pulled up, or a crop flattened underfoot: earth and a green leaf. False when nothing was shown.</summary>
        public static bool Uprooted(Map map, IntVec3 cell)
        {
            if (!Soil(map, cell, 0.5f, 1)) return false;
            Leaves(map, Flat(cell.ToVector3Shifted()), 1, 0.3f, false);
            return true;
        }

        // ================= Remembrance =================

        /// <summary>Memory lights rising off a grave: <paramref name="count"/> of them. How many.</summary>
        public static int Remembered(Map map, Vector3 at, int count)
        {
            if (!InView(map, at)) return 0;
            at = Flat(at);
            int n = 0;
            for (int i = 0; i < count; i++)
                if (QuietWondersFx.Show(map, QWSweepMath.Memory, at + Jitter(0.45f), GraveLight)) n++;
            return n;
        }
    }
}
