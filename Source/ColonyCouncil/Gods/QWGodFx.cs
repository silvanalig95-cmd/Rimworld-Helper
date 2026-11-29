using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Quiet Wonders' effects for the gods (the player, 29 November 2026: "the Quiet Wonders mod should really also provide you
    /// with a ton of visual effects for gods and all other rimfolk occurences"; the pure part is QWGodsMath): each god's own
    /// where it acts (its domain's: butterflies, bees and petals for the Wild, moths, fireflies and wisps for the Night, memory
    /// lights and mist for the Dead, bubbles, ripples and a leaping fish for the Waters, embers and sparks for the Hearth and
    /// the Craft...), the soft ring of light and the drifting lights at a shrine, embers off a burnt offering and glints off
    /// silver given, memory lights and low mist over the graves, and each festival's own. Each is something seen on the map,
    /// where the camera looks (QuietWondersFx checks it), a few at a time; nothing names a god. Every call answers how many
    /// it showed, so the caller shows the game's own effect when none did: without Quiet Wonders, or with the setting off.
    /// </summary>
    public static class QWGodFx
    {
        /// <summary>Quiet Wonders is loaded and its effects are on in Rimfolk's moments.</summary>
        public static bool On => QuietWondersFx.On;

        private static bool Night(Map map) => map.skyManager.CurSkyGlow < 0.4f;

        private static bool Water(Map map, IntVec3 c) => c.GetTerrain(map)?.IsWater == true;

        /// <summary>
        /// A few of <paramref name="names"/> scattered round a point, each where it fits (none of the open sky's under a roof,
        /// the water's own on water, fireflies at night, the large ones once); the lights in <paramref name="tint"/>. How many showed.
        /// </summary>
        public static int Scatter(Map map, IReadOnlyList<string> names, Vector3 at, int count, float radius, Color? tint = null, float size = 1f)
        {
            if (!On || map == null || names == null || names.Count == 0 || count <= 0) return 0;
            bool night = Night(map), single = false;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Rand.InsideUnitCircle * radius;
                var p = at + new Vector3(o.x, 0f, o.y);
                var c = p.ToIntVec3();
                if (!c.InBounds(map)) continue;
                var fit = QWGodsMath.Fit(names, c.Roofed(map), Water(map, c), night);
                if (single) fit.RemoveAll(QWGodsMath.Single);
                if (fit.Count == 0) continue;
                string name = fit[Rand.Range(0, fit.Count)];
                if (QWGodsMath.Single(name)) single = true;
                if (QuietWondersFx.Show(map, name, p, QWGodsMath.Tints(name) ? tint : null, size)) n++;
            }
            return n;
        }

        // ================= Each god's own =================

        /// <summary>A god's own effects where it acts, in its colour (its darker one and its wrath's effects when <paramref name="dark"/>).</summary>
        public static int God(Map map, God g, Vector3 at, int count, float radius, bool dark = false)
        {
            if (g == null) return 0;
            var names = dark ? QWGodsMath.Dark(g.Key, g.domain.ToString()) : QWGodsMath.Of(g.Key, g.domain.ToString());
            return Scatter(map, names, at, count, radius, dark ? g.colour2 : g.colour);
        }

        /// <summary>A god's own effects by its key (one of the fifteen, or a people's god by name), in the colour given.</summary>
        public static int God(Map map, string key, Vector3 at, int count, float radius, Color? tint, bool dark = false)
        {
            if (!On || key.NullOrEmpty()) return 0;
            var g = Gods.ByKey(key);
            string domain = g != null ? g.domain.ToString() : GodDef.Of(key)?.domain.ToString();
            if (domain == null) return 0;
            var names = dark ? QWGodsMath.Dark(key, domain) : QWGodsMath.Of(key, domain);
            return Scatter(map, names, at, count, radius, tint ?? g?.colour);
        }

        /// <summary>A domain's effects (a shown god's look: GodLookDef.domain).</summary>
        public static int Domain(Map map, string domain, Vector3 at, int count, float radius, Color? tint) =>
            Scatter(map, QWGodsMath.Domain(domain), at, count, radius, tint);

        // ================= Small things, each as it is =================

        /// <summary>A soft light at a place in a colour: sparkles rising, and a glow on the ground for the larger ones.</summary>
        public static int Lights(Map map, Vector3 at, Color c, int count, float spread, float scale = 0.45f)
        {
            if (!On || map == null) return 0;
            float size = Mathf.Clamp(scale / 0.4f, 0.6f, 1.5f);
            int n = Scatter(map, new[] { "QW_Sparkle" }, at, Mathf.Max(1, (count + 1) / 2), spread, c, size);
            if (count >= 4 && n > 0 && QuietWondersFx.Show(map, "QW_Glow", at, new Color(c.r, c.g, c.b, 0.3f), size)) n++;
            return n;
        }

        /// <summary>A machine's sparks, and a glint off it.</summary>
        public static int Sparks(Map map, Vector3 at, int count)
        {
            int n = Scatter(map, new[] { "QW_Spark" }, at, count, 0.35f);
            if (n > 0 && Rand.Chance(0.5f) && QuietWondersFx.Show(map, "QW_Glint", at, new Color(0.8f, 0.92f, 1f))) n++;
            return n;
        }

        /// <summary>Steam rising (warm breath from the rock, a pot), with a thread of smoke.</summary>
        public static int Steam(Map map, Vector3 at, int count, float radius = 0.5f)
        {
            int n = Scatter(map, new[] { "QW_Steam" }, at, count, radius);
            if (n > 0 && Rand.Chance(0.5f) && QuietWondersFx.Show(map, "QW_SmokeThread", at)) n++;
            return n;
        }

        /// <summary>Water's own where it is shown: bubbles, ripples and a leaping fish on water, drips and a splash on dry ground.</summary>
        public static int WaterSigns(Map map, Vector3 at, int count, float radius) =>
            Scatter(map, QWGodsMath.Domain("Waters"), at, count, radius);

        /// <summary>Glints off silver or gold.</summary>
        public static int Glints(Map map, Vector3 at, int count, float radius, Color? tint = null) =>
            Scatter(map, QWGodsMath.Silver, at, count, radius, tint ?? new Color(1f, 0.95f, 0.82f));

        /// <summary>Embers rising and a thread of smoke: something burnt.</summary>
        public static int Embers(Map map, Vector3 at, int count, float radius) => Scatter(map, QWGodsMath.Burnt, at, count, radius);

        /// <summary>A puff of snow where frost forms.</summary>
        public static int SnowPuff(Map map, Vector3 at) => Scatter(map, new[] { "QW_SnowPuff" }, at, 1, 0.1f);

        /// <summary>Snow glittering: drifting flakes under the open sky, a white sparkle where there is a roof.</summary>
        public static int SnowSparkle(Map map, Vector3 at, int count, float radius) =>
            Scatter(map, new[] { "QW_SnowBokeh", "QW_Sparkle" }, at, count, radius, new Color(0.92f, 0.96f, 1f));

        /// <summary>Things drifting from one place toward another (leaves and seeds on no wind).</summary>
        public static bool Drift(Map map, string name, Vector3 from, Vector3 to, float speed, Color? tint = null)
        {
            if (!On || map == null) return false;
            var c = from.ToIntVec3();
            if (!c.InBounds(map) || QWGodsMath.Outdoors(name) && c.Roofed(map)) return false;
            var dir = to - from;
            dir.y = 0f;
            var v = dir.sqrMagnitude > 0.01f ? dir.normalized * speed : Vector3.zero;
            return QuietWondersFx.Show(map, name, from, QWGodsMath.Tints(name) ? tint : null, 1f, v);
        }

        // ================= Shrines and offerings =================

        /// <summary>A soft ring of light on the ground in a colour, held a while.</summary>
        public static bool Ring(Map map, Vector3 at, Color c, float size = 1f) =>
            QuietWondersFx.ShowWith(map, QWGodsMath.Ring, at, QWGodsMath.Own["Ring"], new Color(c.r, c.g, c.b, 0.28f), size, Vector3.zero);

        /// <summary>
        /// At a shrine while someone prays: now and then the soft ring of light on the ground, and a light or two drifting up off
        /// it, in its god's colour.
        /// </summary>
        public static int Shrine(Map map, Vector3 at, Color c, bool ring)
        {
            if (!On || map == null) return 0;
            int n = ring && Ring(map, at, c) ? 1 : 0;
            n += Scatter(map, QWGodsMath.ShrineLights, at, 2, 0.6f, c);
            return n;
        }

        /// <summary>
        /// An offering set down at a god's place: glints off silver or gold, and embers rising off it where the place is a lit
        /// fire (a brazier, a campfire, a hearth given to the god), as an offering burnt. Nothing else (the game shows nothing
        /// there of its own). How many showed.
        /// </summary>
        public static int Laid(Thing offering, Thing place, bool silver)
        {
            if (!On || offering == null || !offering.Spawned) return 0;
            var map = offering.Map;
            int n = silver ? Glints(map, offering.DrawPos, 3, 0.3f) : 0;
            if (Burning(place)) n += Embers(map, place.TrueCenter(), 5, 0.35f);
            return n;
        }

        /// <summary>A place that is a lit fire: it burns fuel now and gives light and heat.</summary>
        public static bool Burning(Thing t)
        {
            if (!(t is ThingWithComps tw) || !tw.Spawned) return false;
            var fuel = tw.GetComp<CompRefuelable>();
            var glow = tw.GetComp<CompGlower>();
            return fuel != null && fuel.HasFuel && glow != null && glow.Glows && tw.GetComp<CompHeatPusher>() != null;
        }

        // ================= The dead =================

        /// <summary>Memory lights rising over a grave or the dead, as Quiet Wonders lights them on a death's anniversary.</summary>
        public static int Memory(Map map, Vector3 at, int count, float spread)
        {
            if (!On || map == null) return 0;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var p = at + new Vector3(Rand.Range(-spread, spread), 0f, Rand.Range(-spread * 1.3f, spread * 1.3f));
                if (QuietWondersFx.ShowWith(map, QWGodsMath.Memory, p, QWGodsMath.Own["Grave"], null, 1f, new Vector3(Rand.Range(-0.03f, 0.03f), 0f, Rand.Range(0.12f, 0.2f)))) n++;
            }
            return n;
        }

        /// <summary>A funeral of the game's own (Ideology's rites, any named for a funeral) ended at a grave: memory lights rising off it.</summary>
        public static int Funeral(RimWorld.LordJob_Ritual rite)
        {
            if (!On || rite == null) return 0;
            string name = (rite.Ritual?.def?.defName ?? "") + "|" + (rite.Ritual?.sourcePattern?.defName ?? "");
            if (name.IndexOf("Funeral", System.StringComparison.OrdinalIgnoreCase) < 0 || !(rite.selectedTarget.Thing is Building_Grave g) || !g.Spawned) return 0;
            return Memory(g.Map, g.TrueCenter(), 4, 0.5f);
        }

        /// <summary>A eulogy said over one of the colony's dead who lies in a grave on a map: memory lights rising off it.</summary>
        public static int Eulogy(Pawn dead)
        {
            if (!On || !(dead?.Corpse?.ParentHolder is Building_Grave g) || !g.Spawned) return 0;
            return Memory(g.Map, g.TrueCenter(), 3, 0.45f);
        }

        private static readonly Dictionary<int, int> remembered = new Dictionary<int, int>();

        /// <summary>
        /// Someone remembering at a grave (a visit, a day of remembrance, the mourners after a burial: VisualTouches.Candle):
        /// now and then a memory light rising off it, every few seconds at most for each grave. Quiet Wonders' own visits to a
        /// grave (the game's JobDriver_VisitGrave) and its anniversaries it lights itself; these are Rimfolk's own.
        /// </summary>
        public static int Remembering(Map map, IntVec3 cell)
        {
            if (!On || map == null || !cell.IsValid || !cell.InBounds(map)) return 0;
            int now = Find.TickManager.TicksGame;
            int key = map.uniqueID * 1000003 + map.cellIndices.CellToIndex(cell);
            if (remembered.TryGetValue(key, out int next) && now < next) return 0;
            if (remembered.Count > 64) remembered.Clear();
            remembered[key] = now + Rand.Range(240, 420);
            // Only over a grave (a vigil by a sick bed passes the bed's cell, and shows nothing here).
            var grave = cell.GetFirstThing<Building_Grave>(map);
            return grave == null || !grave.HasCorpse ? 0 : Memory(map, grave.TrueCenter(), 1, 0.4f);
        }

        /// <summary>A low mist lying over a grave under the open sky.</summary>
        public static bool GraveMist(Map map, IntVec3 grave)
        {
            if (!On || map == null || !grave.InBounds(map) || grave.Roofed(map)) return false;
            var at = grave.ToVector3Shifted() + new Vector3(Rand.Range(-0.6f, 0.6f), 0f, Rand.Range(-0.6f, 0.6f));
            return QuietWondersFx.ShowWith(map, QWGodsMath.Mist, at, QWGodsMath.Own["LowMist"], null, 1f, new Vector3(Rand.Range(-0.05f, 0.05f), 0f, Rand.Range(0f, 0.02f)));
        }

        // ================= The festivals =================

        /// <summary>A festival's own effects round a place (QWGodsMath.Feast).</summary>
        public static int Feast(Map map, string god, Vector3 at, int count, float radius, Color? tint = null) =>
            Scatter(map, QWGodsMath.Feast(god), at, count, radius, tint);
    }
}
