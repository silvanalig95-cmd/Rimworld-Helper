using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The large portrait's effects that need no open sky (round B of the player's pick of 5 December 2026): a fire's light,
    /// embers, sparks and smoke; the light falling into a room by day and dust in it; and on the person, masked to their
    /// shape (<see cref="PortraitPersonMath"/>), the light where they stand, wet from the rain, snow on head and shoulders, the
    /// low sun's, the moon's and a fire's light on their edges, and what they go through (cold, ill, too hot, bleeding,
    /// asleep). Each version moves its own way (the player: "different kind of animations and angles and intervals and
    /// patterns ... And not just the same, so to say, rain pattern over and over again").
    /// </summary>
    public static partial class FaceEngine
    {
        /// <summary>
        /// The person's masks made with their picture: textures white in their strength, drawn in any colour, and the points
        /// drops fall from; and the person's own pixels with how far across they reach, for the lights made from them
        /// (<see cref="FxLit"/>).
        /// </summary>
        private sealed class StagedMasks
        {
            public Texture2D body, top, rimL, rimR, cap, sideL, sideR, head;
            public float[] drips, tops, face, runs;
            public byte[] personPx;
            public int pw, ph;
            public float left, right = 1f;
            /// <summary>Where the picture's layout puts the head, for the skin found round it.</summary>
            public float headU = 0.5f, headV = 0.3f, headShare = 0.3f;
            public readonly Dictionary<string, Texture2D> lit = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> litUsed = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly HashSet<string> litPending = new HashSet<string>(StringComparer.Ordinal), litFailed = new HashSet<string>(StringComparer.Ordinal);
            public bool gone;

            public void Destroy()
            {
                gone = true;
                foreach (var t in new[] { body, top, rimL, rimR, cap, sideL, sideR, head })
                    if (t != null)
                        UnityEngine.Object.Destroy(t);
                foreach (var t in lit.Values)
                    if (t != null)
                        UnityEngine.Object.Destroy(t);
                lit.Clear();
                litUsed.Clear();
                personPx = null;
            }
        }

        /// <summary>How deeply a person is asleep in their portrait's effects now (0 awake), for their breath.</summary>
        private static float FxAsleep(int pawn) => fxViews.TryGetValue(pawn, out var v) ? v.level[(int)PortraitFx.Asleep] : 0f;

        /// <summary>
        /// How many copies of a person's picture are kept made at once (a light from each side, from above, the dark, the skin
        /// as an illness shows on it, a version fading over another); past that the one used longest ago goes.
        /// </summary>
        private const int LitMost = 8;

        /// <summary>
        /// The person lit from one side in a colour at a strength (<see cref="PortraitPersonMath.Lit"/>), made once on a worker
        /// and kept with their picture; null until it is made.
        /// </summary>
        private static Texture2D FxLit(StagedMasks m, bool fromLeft, byte r, byte g, byte b, float k)
        {
            if (m == null || m.gone) return null;
            string key = (fromLeft ? "L" : "R") + r + "," + g + "," + b + "," + Mathf.RoundToInt(k * 100f);
            float left = m.left, right = m.right;
            return FxMade(m, key, (px, w, h) => PortraitPersonMath.Lit(px, w, h, left, right, fromLeft, r, g, b, k));
        }

        /// <summary>The person lit from above in a colour at a strength (<see cref="PortraitPersonMath.LitAbove"/>): lamps all round or overhead.</summary>
        private static Texture2D FxLitAbove(StagedMasks m, byte r, byte g, byte b, float k) =>
            FxMade(m, "A" + r + "," + g + "," + b + "," + Mathf.RoundToInt(k * 100f), (px, w, h) => PortraitPersonMath.LitAbove(px, w, h, r, g, b, k));

        /// <summary>The person's own colours in the dark (<see cref="PortraitPersonMath.Dark"/>).</summary>
        private static Texture2D FxDarkCopy(StagedMasks m) => FxMade(m, "D", (px, w, h) => PortraitPersonMath.Dark(px, w, h));

        /// <summary>The person's skin as an illness shows on it (<see cref="PortraitPersonMath.Skin"/>); null where the skin can't be told.</summary>
        private static Texture2D FxSkin(StagedMasks m, int look)
        {
            if (m == null || m.gone) return null;
            float u = m.headU, hv = m.headV, share = m.headShare;
            return FxMade(m, "S" + look, (px, w, h) => PortraitPersonMath.Skin(px, w, h, u, hv, share, look));
        }

        /// <summary>
        /// A copy of the person's picture made once by <paramref name="make"/> on a worker and kept with their picture by its
        /// <paramref name="key"/>; null until it is made, and for good where it can't be (nothing to show).
        /// </summary>
        private static Texture2D FxMade(StagedMasks m, string key, Func<byte[], int, int, byte[]> make)
        {
            if (m == null || m.gone) return null;
            if (m.lit.TryGetValue(key, out var tex))
            {
                m.litUsed[key] = Time.frameCount;
                return tex;
            }
            if (m.personPx == null || m.litPending.Contains(key) || m.litFailed.Contains(key) || m.litPending.Count > 1) return null;
            var px = m.personPx;
            int w = m.pw, h = m.ph;
            m.litPending.Add(key);
            PortraitStore.Run(() => make(px, w, h), (made, ex) =>
            {
                m.litPending.Remove(key);
                if (ex != null) CouncilLog.ErrorOnce("the large portrait: lighting the person", ex);
                if (m.gone) return;
                if (ex != null || made == null)
                {
                    m.litFailed.Add(key);
                    return;
                }
                while (m.lit.Count >= LitMost)
                {
                    string oldest = null;
                    int when = int.MaxValue;
                    foreach (var kv in m.lit)
                    {
                        int used = m.litUsed.TryGetValue(kv.Key, out int f) ? f : -1;
                        if (used < when)
                        {
                            when = used;
                            oldest = kv.Key;
                        }
                    }
                    if (oldest == null) break;
                    if (m.lit[oldest] != null) UnityEngine.Object.Destroy(m.lit[oldest]);
                    m.lit.Remove(oldest);
                    m.litUsed.Remove(oldest);
                }
                m.lit[key] = PortraitGpu.Make(made, w, h, "RimfolkPortraitLit");
                m.litUsed[key] = Time.frameCount;
            }, false);
            return null;
        }

        /// <summary>What the near effects keep for a person between readings: the fire's side, the light, the snow on them, their blood's colour.</summary>
        private sealed class FxNear
        {
            public float fireSide, fireShow = 1f, glow = 1f, shade, temp = 15f;
            /// <summary>The strongest fire near is a fixture up off the floor (a torch, a lantern, candles): its glow at a lamp's height, not low.</summary>
            public float fireHigh, fireHighTo;
            /// <summary>
            /// A lit lamp's light on them (not a fire): how strong (0 to 1), from which side (-1 left to 1 right, as a fire's),
            /// how much from all round or above rather than one side (0 to 1), its colour; each eased toward what was read.
            /// </summary>
            public float lamp, lampTo, lampSide, lampSideTo, lampAbove, lampAboveTo;
            public Color32 lampColour = new Color32(255, 240, 215, 255);
            /// <summary>Where the picture's layout puts the head (shares across and down the picture), for the dark round the face.</summary>
            public float headU = 0.5f, headV = 0.3f;
            /// <summary>How the worst illness shows on the skin (PortraitEffectsMath.SickLook).</summary>
            public byte sickLook;
            public bool raining, melting;
            public float snowOn;
            public int snowTick = -1;
            public Color32 blood = new Color32(138, 12, 14, 255);
            public StagedMasks masks;
            public int masksFrame = -10;
            /// <summary>The strongest fire near and the lamp lighting them most, as last read; the room's painted hearth lighting them instead (for the window "Effects showing now").</summary>
            public ThingDef fireDef, lampDef;
            /// <summary>A walking god's light on them, stronger than the lamps', and its name as the colony knows it (for the window "Effects showing now").</summary>
            public string godName;
            public bool hearthOnly;
        }

        private static readonly Dictionary<int, FxNear> fxNears = new Dictionary<int, FxNear>();

        private static FxNear FxNearOf(int pawn)
        {
            if (!fxNears.TryGetValue(pawn, out var n))
            {
                if (fxNears.Count > 12) fxNears.Clear();
                n = new FxNear();
                fxNears[pawn] = n;
            }
            return n;
        }

        // ---------------- Reading ----------------

        /// <summary>
        /// With the scene (every two seconds): the sun and the hour wherever they are; with the backdrop alive, the room, a lit
        /// fire near them (in the same room, or in the open with them), the light where they stand, how wet they are and the
        /// snow settled on them; with the effects of what they go through on, those (as their portrait's effects read them).
        /// </summary>
        private static void FxNearScene(Pawn p, Map map, BackdropWhere where, FxView v, bool paintedHearth, ref PortraitFxScene s)
        {
            if (map == null || p == null) return;
            var n = FxNearOf(p.thingIDNumber);
            var wm = map.weatherManager;
            s.skyCut = SkyLight.CutAt(map);
            if (!s.open)
            {
                s.sun = GenCelestial.CurCelestialSunGlow(map);
                s.hour = GenLocalDate.HourFloat(map);
                s.day = GenDate.DaysPassed;
                s.rain = wm?.RainRate ?? 0f;
                s.snow = wm?.SnowRate ?? 0f;
            }
            var pos = p.PositionHeld;
            bool inside = pos.IsValid && pos.InBounds(map);
            n.temp = inside ? GenTemperature.GetTemperatureForCell(pos, map) : s.temp;
            if (BackdropAliveOn && inside)
            {
                s.room = where != null && where.place == BackdropPlace.Room;
                var inRoom = s.room ? pos.GetRoom(map) : null;
                s.skyIn = inRoom != null && !inRoom.PsychologicallyOutdoors && inRoom.OpenRoofCount > 0;
                n.glow = SkyLight.LightAt(p);
                FxFire(p, map, pos, n, ref s);
                FxLamp(map, pos, n, ref s);
                // A hearth painted in the room's backdrop and no lit fire near: a low light from it, in front of them.
                n.hearthOnly = paintedHearth && s.room && s.fire < 0.3f;
                if (n.hearthOnly)
                {
                    s.fire = 0.3f;
                    n.fireSide = 0f;
                }
                n.fireShow = s.open ? 0.45f + 0.55f * Mathf.Clamp01(1f - s.sun) : 0.85f;
                var mem = p.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(ThoughtDefOf.SoakingWet);
                s.wet = PortraitFxMath.WetFrom(mem != null, mem?.age ?? 0, mem?.DurationTicks ?? 0);
                n.raining = s.open && s.rain > 0.15f;
                int now = Find.TickManager.TicksGame;
                float falling = s.open ? s.snow : 0f;
                if (n.snowTick < 0)
                {
                    int spell = wm != null ? now - wm.curWeatherAge : 0;
                    n.snowOn = falling > 0.05f && n.temp < 2f ? Mathf.Clamp01(falling) * Mathf.Clamp01(spell / 2500f) : 0f;
                }
                else
                {
                    float before = n.snowOn;
                    n.snowOn = PortraitFxMath.SnowOn(n.snowOn, falling, n.temp, now - n.snowTick);
                    n.melting = n.snowOn < before - 0.0001f;
                }
                n.snowTick = now;
                s.snowOn = n.snowOn;
            }
            else n.glow = 1f;
            if (PortraitEffects.On(true))
            {
                var e = PortraitEffects.OnPersonLevelsFor(p);
                s.cold = e.cold;
                s.sick = e.sick;
                s.heat = e.heat;
                s.bleed = e.bleed;
                s.asleep = e.asleep;
                n.sickLook = PortraitEffects.SickLookOf(p);
            }
            var bloodColour = p.RaceProps?.BloodDef?.graphicData?.color;
            if (bloodColour.HasValue) n.blood = bloodColour.Value;
        }

        /// <summary>
        /// The strongest lit fire within seven steps (a campfire, a hearth, a brazier, a torch, or a fire burning loose), in the
        /// same room as the person or in the open with them: how strong its light is on them by its size and nearness, whether
        /// it is a big fire (sparks and smoke) or a small one (a torch), and which side of them it is on.
        /// </summary>
        private static void FxFire(Pawn p, Map map, IntVec3 pos, FxNear n, ref PortraitFxScene s)
        {
            var room = pos.GetRoom(map);
            bool open = room == null || room.PsychologicallyOutdoors;
            float best = 0f, big = 0f, side = 0f, weight = 0f, high = 0f;
            ThingDef bestDef = null;
            int cells = GenRadial.NumCellsInRadius(6.9f);
            for (int i = 0; i < cells; i++)
            {
                var c = pos + GenRadial.RadialPattern[i];
                if (!c.InBounds(map)) continue;
                var list = map.thingGrid.ThingsListAtFast(c);
                for (int k = 0; k < list.Count; k++)
                {
                    float size;
                    bool fixture = false;
                    var t = list[k];
                    if (t is Fire f) size = f.fireSize;
                    else if (t is ThingWithComps tc && tc.def.category == ThingCategory.Building && tc.GetComp<CompFireOverlay>() is CompFireOverlay ov)
                    {
                        var fuel = tc.GetComp<CompRefuelable>();
                        if (fuel != null && !fuel.HasFuel) continue;
                        var flick = tc.GetComp<CompFlickable>();
                        if (flick != null && !flick.SwitchIsOn) continue;
                        size = (ov.props as CompProperties_FireOverlay)?.fireSize ?? 1f;
                        fixture = PortraitFxMath.FireUpHigh(tc.def.defName, size);
                    }
                    else continue;
                    var at = RoomOfLight(t, c, map);
                    bool there = open ? at == null || at.PsychologicallyOutdoors : at == room;
                    if (!there) continue;
                    float near = Mathf.Clamp01(1f - GenRadial.RadialPattern[i].LengthHorizontal / 7f);
                    float strength = Mathf.Clamp01(size) * near;
                    if (strength <= 0.01f) continue;
                    if (strength > best)
                    {
                        best = strength;
                        big = Mathf.Clamp01((size - 0.45f) / 0.45f);
                        high = fixture ? 1f : 0f;
                        bestDef = t.def;
                    }
                    side += strength * Mathf.Clamp((c.x - pos.x) / 2.5f, -1f, 1f);
                    weight += strength;
                }
            }
            s.fire = Mathf.Clamp01(best * 1.3f);
            s.fireBig = big;
            n.fireSide = weight > 0f ? side / weight : 0f;
            n.fireHighTo = high;
            n.fireDef = bestDef;
        }

        /// <summary>
        /// The room a light lights: the one it stands in, or for a light on a wall (a wall lamp, a wall torch; the wall's cell is
        /// in no room) the one it faces.
        /// </summary>
        private static Room RoomOfLight(Thing t, IntVec3 c, Map map)
        {
            var at = c.GetRoom(map);
            if (at != null) return at;
            var front = c + t.Rotation.FacingCell;
            return front.InBounds(map) ? front.GetRoom(map) : null;
        }

        /// <summary>How far round them lit lamps are looked for (the game's brightest, a flood light, reaches further; its light is weak out there).</summary>
        private const float LampSearch = 11.9f;

        /// <summary>
        /// The lit lamps whose light reaches them (the game's or any mod's, by its own glow; not a fire, which FxFire reads), in
        /// the same room or in the open with them: how strongly they light them together (each by how near within its glow's
        /// reach), their light's colour (each lamp's own, a red lamp red), which side of them it comes from, and how much from
        /// all round or straight above rather than one side. Daylight in the open or falling into the room outshines them.
        /// </summary>
        private static void FxLamp(Map map, IntVec3 pos, FxNear n, ref PortraitFxScene s)
        {
            var room = pos.GetRoom(map);
            bool open = room == null || room.PsychologicallyOutdoors;
            float dark = 1f, left = 0f, right = 0f, middle = 0f, cr = 0f, cg = 0f, cb = 0f, weight = 0f, strongest = 0f;
            ThingDef mostDef = null;
            int cells = GenRadial.NumCellsInRadius(LampSearch);
            for (int i = 0; i < cells; i++)
            {
                var c = pos + GenRadial.RadialPattern[i];
                if (!c.InBounds(map)) continue;
                var list = map.thingGrid.ThingsListAtFast(c);
                for (int k = 0; k < list.Count; k++)
                {
                    // A building over several cells once, where it stands.
                    if (!(list[k] is ThingWithComps tc) || tc.def.category != ThingCategory.Building || tc.Position != c) continue;
                    var glower = tc.GetComp<CompGlower>();
                    if (glower == null || !glower.Glows || tc.GetComp<CompFireOverlay>() != null) continue;
                    float reach = PortraitFxMath.LampReach(GenRadial.RadialPattern[i].LengthHorizontal, glower.Props.glowRadius);
                    if (reach <= 0.01f) continue;
                    var at = RoomOfLight(tc, c, map);
                    bool there = open ? at == null || at.PsychologicallyOutdoors : at == room;
                    if (!there) continue;
                    if (reach > strongest)
                    {
                        strongest = reach;
                        mostDef = tc.def;
                    }
                    dark *= 1f - reach;
                    float across = Mathf.Clamp((c.x - pos.x) / 2.5f, -1f, 1f);
                    if (across < 0f) left -= reach * across;
                    else right += reach * across;
                    middle += reach * (1f - Mathf.Abs(across));
                    var col = glower.GlowColor;
                    float most = Mathf.Max(1f, Mathf.Max(col.r, Mathf.Max(col.g, col.b)));
                    cr += reach * col.r / most;
                    cg += reach * col.g / most;
                    cb += reach * col.b / most;
                    weight += reach;
                }
            }
            float lamp = 1f - dark;
            // Daylight outshines a lamp: in the open by day, or where the sky falls into the room.
            float day = open || s.skyIn ? Mathf.Clamp01((s.sun - 0.3f) / 0.4f) : 0f;
            lamp *= 1f - 0.8f * day;
            // A walking god near them, its light reaching them (docs/gods-walking.md point 11): its own colour, from its side,
            // not outshone by day as a lamp is.
            n.godName = null;
            if (GodAvatar.Any)
            {
                float god = 0f, gr = 0f, gg = 0f, gb = 0f, gl = 0f, grt = 0f, gm = 0f;
                foreach (var c in GodAvatar.All)
                {
                    var gp = c?.Pawn;
                    if (gp == null || c.disguised || c.look == null || !gp.Spawned || gp.Map != map) continue;
                    var gpos = gp.Position;
                    float radius = Mathf.Clamp(c.look.glowRadius, 2f, 12f);
                    float reach = GodWalkMath.PortraitLight(gpos.DistanceTo(pos), radius, open || s.skyIn ? s.sun : 0f);
                    if (reach <= 0.01f) continue;
                    var at = gpos.GetRoom(map);
                    if (open ? at != null && !at.PsychologicallyOutdoors : at != room) continue;
                    if (reach > god)
                    {
                        n.godName = GodAvatar.ShownName(gp);
                        var col = c.look.glowColor.a > 0f ? c.look.glowColor : c.ColorA;
                        gr = col.r;
                        gg = col.g;
                        gb = col.b;
                        float across = Mathf.Clamp((gpos.x - pos.x) / 2.5f, -1f, 1f);
                        gl = across < 0f ? -across : 0f;
                        grt = across > 0f ? across : 0f;
                        gm = 1f - Mathf.Abs(across);
                        god = reach;
                    }
                }
                if (god > 0f)
                {
                    float most = Mathf.Max(0.01f, Mathf.Max(gr, Mathf.Max(gg, gb)));
                    // The god's light over the lamps' by its strength, its colour leading.
                    if (weight <= 0f)
                    {
                        cr = gr / most;
                        cg = gg / most;
                        cb = gb / most;
                        weight = 1f;
                    }
                    else
                    {
                        float share = god / Mathf.Max(0.01f, god + lamp);
                        cr = Mathf.Lerp(cr / weight, gr / most, share);
                        cg = Mathf.Lerp(cg / weight, gg / most, share);
                        cb = Mathf.Lerp(cb / weight, gb / most, share);
                        weight = 1f;
                    }
                    left += god * gl;
                    right += god * grt;
                    middle += god * gm;
                    lamp = 1f - (1f - lamp) * (1f - god);
                }
            }
            s.lamp = lamp;
            n.lampTo = lamp;
            n.lampDef = mostDef;
            float all = left + right + middle;
            n.lampSideTo = all > 0f ? (right - left) / all : 0f;
            n.lampAboveTo = all > 0f ? middle / all : 0f;
            if (weight > 0f)
                n.lampColour = new Color32((byte)Mathf.RoundToInt(255f * cr / weight), (byte)Mathf.RoundToInt(255f * cg / weight), (byte)Mathf.RoundToInt(255f * cb / weight), 255);
        }

        /// <summary>Where across the picture a fire's light rises from: low on its side, or the middle when it is in front.</summary>
        private static float FireX(FxNear n) => 0.5f + 0.4f * Mathf.Clamp(n.fireSide, -1f, 1f);

        // ---------------- The pieces ----------------

        // How many of each near piece by version, kept here so a frame makes nothing new: embers as many as the preview page's
        // (about fourteen rising each second at a hearth).
        private static readonly int[] fxEmbers = { 26, 40, 14, 26, 28, 30 }, fxSparks = { 6, 14, 10, 8, 22 }, fxPuffs = { 26, 30, 36, 28, 18 }, fxMotes = { 22, 40, 24, 26, 8 };
        private static readonly int[] fxFrost = { 0, 5, 8, 6, 3 }, fxSweatHot = { 5, 8, 0, 6, 4 };

        /// <summary>Sweat on the forehead with a fever (six beads at most), in the fever of chills and fever by turns; none pale or with chills.</summary>
        private static int SweatOf(FxNear n, int pawn)
        {
            if (n.sickLook == PortraitEffectsMath.SickFever) return 6;
            if (n.sickLook == PortraitEffectsMath.SickBoth) return Mathf.RoundToInt(6f * (1f - PortraitEffectsMath.ChillShare(Clock, pawn)));
            return 0;
        }

        /// <summary>The near pools: a fire's embers, sparks and smoke, dust in a room's light, and what falls from the person or shines on them.</summary>
        private static void FxRunNear(FxView v, float dt, bool warm)
        {
            var n = FxNearOf(v.pawn);
            float L(PortraitFx fx) => v.level[(int)fx];
            int V(PortraitFx fx) => v.version[(int)fx];
            FxRun(v, PortraitFx.Embers, Mid, 44, PortraitFxMath.Active(L(PortraitFx.Embers), fxEmbers[V(PortraitFx.Embers) % 6]), dt, warm);
            // Most of them in front of the person, as the preview page drew them all (those behind are mostly hidden by them).
            FxRun(v, PortraitFx.Embers, Near, 30, PortraitFxMath.Active(L(PortraitFx.Embers), V(PortraitFx.Embers) == 2 ? 10 : 26), dt, warm);
            FxRun(v, PortraitFx.Sparks, Near, 24, PortraitFxMath.Active(L(PortraitFx.Sparks), fxSparks[V(PortraitFx.Sparks) % 5]), dt, warm);
            FxRun(v, PortraitFx.Smoke, Mid, 40, PortraitFxMath.Active(L(PortraitFx.Smoke), fxPuffs[V(PortraitFx.Smoke) % 5]), dt, warm);
            FxRun(v, PortraitFx.Motes, Mid, 44, PortraitFxMath.Active(L(PortraitFx.Motes), fxMotes[V(PortraitFx.Motes) % 5]), dt, warm);
            FxRun(v, PortraitFx.Motes, Near, 10, PortraitFxMath.Active(L(PortraitFx.Motes), V(PortraitFx.Motes) == 4 ? 4 : 6), dt, warm);
            // On the person, only while their masks were drawn (a painted picture, shown now).
            bool person = n.masks != null && Time.frameCount - n.masksFrame <= 2;
            int Drips(PortraitFx fx, float level)
            {
                if (!person || n.masks.drips.Length == 0) return 0;
                PortraitFxMath.Drip(V(fx), out float gather, out _, out float perSecond);
                return PortraitFxMath.Active(level, Mathf.CeilToInt(perSecond * (gather + 0.7f)));
            }
            float wet = L(PortraitFx.Wet);
            FxRun(v, PortraitFx.Wet, Near, 20, Drips(PortraitFx.Wet, wet * wet), dt, warm);
            // Rain landing on head and shoulders: small splashes while it falls on them.
            FxRun(v, PortraitFx.Wet, Nearest, 10, person && n.raining && n.masks.tops.Length > 0 ? PortraitFxMath.Active(wet, V(PortraitFx.Wet) == 1 ? 9 : 5) : 0, dt, warm);
            // Drops running down them, as the preview page's: many while the rain falls on them, a few as they dry.
            bool runs = person && n.masks.runs != null && n.masks.runs.Length > 0;
            FxRun(v, PortraitFx.Wet, Mid, 16, runs ? PortraitFxMath.Active(n.raining ? wet : wet * wet * 0.35f, 14) : 0, dt, warm);
            FxRun(v, PortraitFx.SnowCap, Near, 14, n.melting ? Drips(PortraitFx.SnowCap, L(PortraitFx.SnowCap)) : 0, dt, warm);
            FxRun(v, PortraitFx.SnowCap, Nearest, 10, person && !n.melting && n.masks.tops.Length > 0 && V(PortraitFx.SnowCap) % 2 == 0 ? PortraitFxMath.Active(L(PortraitFx.SnowCap), 7) : 0, dt, warm);
            FxRun(v, PortraitFx.Frozen, Nearest, 10, person && n.masks.tops.Length > 0 ? PortraitFxMath.Active(L(PortraitFx.Frozen), fxFrost[V(PortraitFx.Frozen) % 5]) : 0, dt, warm);
            FxRun(v, PortraitFx.Sick, Nearest, 8, person && n.masks.face.Length > 0 ? PortraitFxMath.Active(L(PortraitFx.Sick), SweatOf(n, v.pawn)) : 0, dt, warm);
            FxRun(v, PortraitFx.Hot, Nearest, 10, person && n.masks.face.Length > 0 ? PortraitFxMath.Active(L(PortraitFx.Hot), fxSweatHot[V(PortraitFx.Hot) % 5]) : 0, dt, warm);
            FxRun(v, PortraitFx.Hot, Mid, 12, person && n.masks.tops.Length > 0 && V(PortraitFx.Hot) >= 2 ? PortraitFxMath.Active(L(PortraitFx.Hot), 10) : 0, dt, warm);
            FxRun(v, PortraitFx.Bleeding, Near, 20, Drips(PortraitFx.Bleeding, L(PortraitFx.Bleeding)), dt, warm);
        }

        // The looks the near pieces are made in, kept here so sending a piece makes nothing new.
        private static readonly Color32[][] fxEmberColours =
        {
            new[] { new Color32(255, 150, 50, 255), new Color32(255, 196, 80, 255) }, new[] { new Color32(255, 120, 40, 255), new Color32(255, 170, 60, 255) },
            new[] { new Color32(255, 110, 40, 255), new Color32(255, 80, 30, 255) }, new[] { new Color32(255, 210, 110, 255), new Color32(255, 160, 60, 255) },
            new[] { new Color32(255, 140, 50, 255), new Color32(255, 100, 40, 255) }, new[] { new Color32(255, 180, 70, 255), new Color32(255, 230, 140, 255) }
        };

        private static readonly Color32[] fxSparkColours = { new Color32(255, 236, 170, 255), new Color32(255, 214, 120, 255), new Color32(255, 250, 220, 255) };

        private static readonly Color32[] fxSmokeColours =
            { new Color32(190, 186, 182, 255), new Color32(170, 160, 150, 255), new Color32(176, 184, 196, 255), new Color32(160, 150, 136, 255), new Color32(120, 116, 112, 255) };

        /// <summary>How each near piece comes in, each version its own way of moving.</summary>
        private static void FxSpawnNear(FxView v, PortraitFx fx, int depth, ref FxBit b, bool warm)
        {
            var n = FxNearOf(v.pawn);
            int ver = v.version[(int)fx];
            float t = Clock;
            switch (fx)
            {
                case PortraitFx.Embers:
                {
                    // Rising from the fire's side, low: each version its own climb (slow, quick, drifting wide, spiralling,
                    // leaning in a draught, thrown up in puffs).
                    int ev = ver % 6;
                    b.col = FxPick(fxEmberColours[ev]);
                    float fx0 = FireX(n);
                    b.x = fx0 + FxR(-0.1f, 0.1f);
                    b.y = warm ? FxR(0.3f, 1f) : FxR(0.98f, 1.05f);
                    b.len = b.x;
                    b.life = FxR(2.2f, 4f);
                    b.vx = 0f;
                    b.vy = -FxR(0.06f, 0.1f);
                    b.size = depth == Near ? FxR(0.012f, 0.02f) : FxR(0.006f, 0.012f);
                    b.spin = FxR(1.2f, 2.2f);
                    switch (ev)
                    {
                        case 1:
                            b.vy = -FxR(0.14f, 0.22f);
                            b.life = FxR(1.2f, 2f);
                            b.size *= 0.7f;
                            b.spin = FxR(5f, 8f);
                            break;
                        case 2:
                            b.vy = -FxR(0.03f, 0.05f);
                            b.size *= 1.7f;
                            b.life = FxR(4f, 6f);
                            b.spin = FxR(0.4f, 0.7f);
                            break;
                        case 3:
                            b.spin = FxR(2.5f, 3.5f) * (FxR(0f, 1f) < 0.5f ? -1f : 1f);
                            break;
                        case 4:
                            b.vx = (n.fireSide > 0f ? -1f : 1f) * FxR(0.04f, 0.07f);
                            break;
                        case 5:
                            // Thrown up together every few seconds: each waits for the next puff.
                            if (!warm) b.age = -FxR(0f, 0.25f) - Mathf.Repeat(-t, 2.6f);
                            b.vy = -FxR(0.1f, 0.16f);
                            break;
                    }
                    if (warm) b.age = FxR(0f, b.life * 0.8f);
                    else if (ev != 5) b.age = 0f;
                    b.phase = FxR(0f, 6.283f);
                    b.sprite = (byte)ev;
                    b.alpha = FxR(0.75f, 1f);
                    return;
                }
                case PortraitFx.Sparks:
                {
                    // Quick bright streaks: pops at odd moments, bursts fanning out, a steady crackle, high arcs, a fine spray.
                    int sv = ver % 5;
                    b.x = FireX(n) + FxR(-0.05f, 0.05f);
                    b.y = FxR(0.96f, 1.02f);
                    b.vx = FxR(-0.08f, 0.08f);
                    b.vy = -FxR(0.6f, 0.9f);
                    b.life = FxR(0.4f, 0.7f);
                    b.size = FxR(0.003f, 0.005f);
                    b.col = FxPick(fxSparkColours);
                    b.age = warm ? -FxR(0f, 2f) : -FxR(0f, 1.6f);
                    b.spin = 0.9f;
                    switch (sv)
                    {
                        case 1:
                            b.age = -FxR(0f, 0.12f) - Mathf.Repeat(-t, 2.4f) - (warm ? FxR(0f, 2.4f) : 0f);
                            b.vx = FxR(-0.28f, 0.28f);
                            b.vy = -FxR(0.7f, 1f);
                            break;
                        case 2:
                            b.age = -FxR(0f, 0.3f);
                            b.life = FxR(0.22f, 0.38f);
                            b.vy = -FxR(0.45f, 0.7f);
                            break;
                        case 3:
                            b.vx = FxR(-0.16f, 0.16f);
                            b.vy = -FxR(1f, 1.25f);
                            b.spin = 1.4f;
                            b.life = FxR(0.9f, 1.3f);
                            break;
                        case 4:
                            b.age = -FxR(0f, 0.5f);
                            b.size *= 0.6f;
                            b.vx = FxR(-0.14f, 0.14f);
                            b.life = FxR(0.3f, 0.5f);
                            break;
                    }
                    b.alpha = 1f;
                    b.sprite = (byte)sv;
                    return;
                }
                case PortraitFx.Smoke:
                {
                    // A thread of smoke from the fire, its puffs following one waving line: thin and straight, curling, two
                    // threads, bent by a draught, thick and lazy.
                    int mv = ver % 5;
                    b.len = FireX(n) + (mv == 2 ? (FxR(0f, 1f) < 0.5f ? -0.07f : 0.07f) : 0f);
                    b.y = 0.92f;
                    b.life = mv == 4 ? FxR(6f, 8f) : FxR(4f, 6f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    b.vy = mv == 4 ? 0.07f : mv == 0 ? 0.13f : 0.11f;
                    b.size = mv == 4 ? 0.07f : 0.035f;
                    b.spin = mv == 1 ? 9f : mv == 4 ? 3f : 5f;
                    b.vx = mv == 3 ? (n.fireSide > 0f ? -0.035f : 0.035f) : 0f;
                    b.rot = mv == 1 ? 0.07f : mv == 4 ? 0.05f : mv == 0 ? 0.015f : 0.03f;
                    b.col = fxSmokeColours[mv];
                    b.alpha = mv == 4 ? 0.16f : 0.2f;
                    b.sprite = (byte)mv;
                    FxSmokeAt(v, ref b);
                    return;
                }
                case PortraitFx.Motes:
                {
                    // Dust in the light: wandering, settling slowly, rising in warm air, drifting in a draught and turning to
                    // catch the light, a few big soft ones out of focus.
                    int dv = ver % 5;
                    float shaft = v.level[(int)PortraitFx.WindowLight];
                    if (shaft > 0.1f)
                    {
                        // Mostly in the shaft of light: along its line from the window.
                        PortraitFxMath.Shafts(v.version[(int)PortraitFx.WindowLight], out int side, out _, out float width, out float slant, out _);
                        float along = FxR(0.05f, 0.95f), x0 = side < 0 ? 0.18f : 0.82f;
                        b.x = x0 - side * along * Mathf.Tan(slant * Mathf.Deg2Rad) * 1.2f + FxR(-0.5f, 0.5f) * width;
                        b.y = along * 1.1f - 0.05f;
                    }
                    else if (n.lamp > 0.25f && v.level[(int)PortraitFx.Firelight] < 0.3f)
                    {
                        // In a lamp's light: round where it shines from, thinning away from it.
                        b.x = Mathf.Clamp01(LampX(n) + FxR(-0.3f, 0.3f) * (0.6f + 0.4f * n.lampAbove));
                        b.y = FxR(0.06f, 0.62f);
                    }
                    else
                    {
                        b.x = FxR(0.02f, 0.98f);
                        b.y = FxR(0.05f, 0.95f);
                    }
                    b.life = FxR(6f, 12f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    b.size = depth == Near ? FxR(0.01f, 0.016f) : FxR(0.004f, 0.008f);
                    b.vx = FxR(-0.006f, 0.006f);
                    b.vy = FxR(-0.004f, 0.004f);
                    b.spin = FxR(0.6f, 1.4f);
                    switch (dv)
                    {
                        case 1:
                            b.vy = FxR(0.006f, 0.012f);
                            b.size *= 0.7f;
                            break;
                        case 2:
                            b.vy = -FxR(0.008f, 0.014f);
                            b.spin = FxR(0.5f, 0.9f);
                            break;
                        case 3:
                            b.vx = FxR(0.012f, 0.022f) * (v.pawn % 2 == 0 ? 1f : -1f);
                            b.spin = FxR(2f, 3.5f);
                            break;
                        case 4:
                            b.size *= 3.5f;
                            b.vx *= 0.4f;
                            b.vy *= 0.4f;
                            break;
                    }
                    bool warmLight = v.level[(int)PortraitFx.Firelight] > 0.2f || dv == 2;
                    bool lampLit = shaft <= 0.1f && !warmLight && n.lamp > 0.25f;
                    // In a lamp's light they catch its colour, paled toward white.
                    b.col = lampLit ? new Color32((byte)((n.lampColour.r + 255) / 2), (byte)((n.lampColour.g + 255) / 2), (byte)((n.lampColour.b + 255) / 2), 255)
                        : warmLight ? new Color32(255, 228, 180, 255) : dv == 3 ? new Color32(232, 236, 246, 255) : new Color32(250, 242, 222, 255);
                    b.alpha = dv == 4 ? FxR(0.18f, 0.28f) : FxR(0.45f, 0.8f);
                    b.phase = FxR(0f, 6.283f);
                    b.sprite = (byte)dv;
                    return;
                }
                case PortraitFx.Wet when depth == Mid:
                {
                    // A drop running down them a little way and soaking in, a bright bead with a wet trail above it, as the
                    // preview page's; slower or quicker, each its own.
                    FxAtPoint(n.masks?.runs, ref b, 0.004f);
                    b.life = FxR(1.2f, 2.6f);
                    b.vy = FxR(0.035f, 0.09f);
                    b.age = warm ? FxR(0f, b.life) : -FxR(0f, 0.8f);
                    if (warm) b.y += b.vy * b.age;
                    b.size = FxR(0.009f, 0.013f);
                    b.col = new Color32(232, 242, 255, 255);
                    b.alpha = FxR(0.75f, 0.95f);
                    b.sprite = 14;
                    return;
                }
                case PortraitFx.Wet when depth == Nearest:
                {
                    // A raindrop landing on head or shoulders: a small bright splash.
                    FxAtPoint(n.masks?.tops, ref b, 0.012f);
                    b.life = FxR(0.18f, 0.32f);
                    b.age = -FxR(0f, 0.6f);
                    b.size = FxR(0.008f, 0.014f);
                    b.col = new Color32(230, 240, 255, 255);
                    b.sprite = 10;
                    return;
                }
                case PortraitFx.SnowCap when depth == Nearest:
                case PortraitFx.Frozen:
                {
                    // Glints of ice or powder snow on head and shoulders: each version twinkles at its own pace.
                    FxAtPoint(n.masks?.tops, ref b, 0.02f);
                    b.y += FxR(0f, 0.012f);
                    int gv = ver % 5;
                    b.life = gv == 2 ? FxR(0.25f, 0.45f) : gv == 3 ? FxR(1.2f, 2f) : FxR(0.5f, 0.9f);
                    b.age = -FxR(0f, gv == 4 ? 3f : 1.2f);
                    b.size = FxR(0.012f, 0.02f) * (gv == 3 ? 1.3f : 1f);
                    b.col = fx == PortraitFx.Frozen ? new Color32(214, 236, 255, 255) : new Color32(255, 255, 255, 255);
                    b.sprite = 11;
                    b.rot = FxR(0f, 45f);
                    return;
                }
                case PortraitFx.Sick:
                case PortraitFx.Hot when depth == Nearest:
                {
                    // Beads of sweat on the head: some stay and shine, some run down a little.
                    FxAtPoint(n.masks?.face, ref b, 0.01f);
                    int sv = ver % 5;
                    b.life = FxR(2f, 4f);
                    b.age = warm ? FxR(0f, b.life) : -FxR(0f, 1.5f);
                    b.size = FxR(0.006f, 0.01f);
                    b.vy = sv % 2 == 1 ? FxR(0.004f, 0.01f) : 0f;
                    b.col = new Color32(236, 244, 255, 255);
                    b.sprite = 12;
                    return;
                }
                case PortraitFx.Hot:
                {
                    // The heat coming off them: faint wavering puffs rising from head and shoulders.
                    FxAtPoint(n.masks?.tops, ref b, 0.02f);
                    b.life = FxR(1.5f, 2.5f);
                    b.age = warm ? FxR(0f, b.life) : 0f;
                    b.vy = -FxR(0.05f, 0.09f);
                    b.size = FxR(0.05f, 0.08f);
                    b.col = new Color32(255, 236, 214, 255);
                    b.sprite = 13;
                    b.spin = FxR(2f, 4f);
                    return;
                }
                case PortraitFx.Wet:
                case PortraitFx.SnowCap:
                case PortraitFx.Bleeding:
                {
                    // A drop gathering at a lowest edge (chin, sleeve, brim), then falling: each version gathers and lets go
                    // its own way (straight, a quick trickle, slow fat drops that wobble first, drops that run along the edge,
                    // a fine sprinkle).
                    PortraitFxMath.Drip(ver, out float gather, out float size, out _);
                    FxAtPoint(n.masks?.drips, ref b, 0.006f);
                    b.life = gather * FxR(0.7f, 1.3f);
                    b.age = warm ? FxR(0f, b.life) : -FxR(0f, 0.8f);
                    b.size = size * FxR(0.8f, 1.2f);
                    b.vy = 0f;
                    b.vx = ver % 5 == 3 ? FxR(-0.02f, 0.02f) : 0f;
                    b.spin = 0f;
                    b.col = fx == PortraitFx.Bleeding ? n.blood : fx == PortraitFx.SnowCap ? new Color32(220, 234, 248, 255) : new Color32(196, 214, 236, 255);
                    b.alpha = fx == PortraitFx.Bleeding ? 0.95f : 0.7f;
                    b.sprite = (byte)(20 + ver % 5);
                    return;
                }
            }
        }

        /// <summary>A smoke puff on its thread's waving line: the higher, the wider the wave and the further a draught bends it.</summary>
        private static void FxSmokeAt(FxView v, ref FxBit b)
        {
            float rise = b.vy * b.age;
            b.y = 0.92f - rise;
            b.x = b.len + b.vx * b.age + b.rot * rise * 2.2f * Mathf.Sin(rise * b.spin - Clock * 1.3f + v.pawn % 7);
        }

        /// <summary>A piece set at one of the person's points (shares of the picture), a little to either side; out of sight where there are none.</summary>
        private static void FxAtPoint(float[] points, ref FxBit b, float spread)
        {
            if (points == null || points.Length < 2)
            {
                b.x = -1f;
                b.y = -1f;
                b.len = -1f;
                b.life = 0.01f;
                return;
            }
            int i = fxRnd.Next(points.Length / 2) * 2;
            b.x = points[i] + FxR(-spread, spread);
            b.y = points[i + 1];
            b.len = b.y;
        }

        /// <summary>One step of a near piece; false when it is done. A piece waiting its turn (age below nought) stays where it is.</summary>
        private static bool FxMoveNear(FxView v, PortraitFx fx, int depth, ref FxBit b, float dt)
        {
            float t = Clock;
            b.age += dt;
            if (b.age < 0f) return true;
            switch (fx)
            {
                case PortraitFx.Embers:
                {
                    switch (b.sprite)
                    {
                        case 3:
                        {
                            // Spiralling up round the column it rose from.
                            float r = 0.012f + 0.02f * b.age;
                            b.x = b.len + Mathf.Sin(b.age * b.spin + b.phase) * r;
                            break;
                        }
                        case 2:
                            b.x += (b.vx + Mathf.Sin(t * b.spin + b.phase) * 0.05f) * dt;
                            break;
                        default:
                            b.x += (b.vx + Mathf.Sin(t * b.spin + b.phase) * 0.018f) * dt;
                            break;
                    }
                    b.y += b.vy * dt;
                    // Slowing as they cool.
                    b.vy *= 1f - 0.12f * dt;
                    return b.age < b.life && b.y > -0.05f;
                }
                case PortraitFx.Sparks:
                    b.x += b.vx * dt;
                    b.y += b.vy * dt;
                    b.vy += b.spin * dt;
                    return b.age < b.life;
                case PortraitFx.Smoke:
                {
                    FxSmokeAt(v, ref b);
                    return b.age < b.life && b.y > -0.15f;
                }
                case PortraitFx.Motes:
                {
                    switch (b.sprite)
                    {
                        case 0:
                        case 4:
                            // Wandering: a slow turn now and then.
                            b.vx = Mathf.Clamp(b.vx + FxR(-0.004f, 0.004f) * dt * 4f, -0.008f, 0.008f);
                            b.vy = Mathf.Clamp(b.vy + FxR(-0.004f, 0.004f) * dt * 4f, -0.006f, 0.006f);
                            break;
                        case 2:
                            b.x += Mathf.Sin(t * b.spin + b.phase) * 0.008f * dt;
                            break;
                        default:
                            b.x += Mathf.Sin(t * b.spin * 0.5f + b.phase) * 0.004f * dt;
                            break;
                    }
                    b.x += b.vx * dt;
                    b.y += b.vy * dt;
                    return b.age < b.life;
                }
                case PortraitFx.Wet when depth == Mid:
                    // Running down, slowing a little as it soaks in.
                    b.y += b.vy * (1f - 0.4f * b.age / b.life) * dt;
                    return b.age < b.life;
                case PortraitFx.Wet when depth == Nearest:
                case PortraitFx.SnowCap when depth == Nearest:
                case PortraitFx.Frozen:
                    return b.age < b.life;
                case PortraitFx.Sick:
                case PortraitFx.Hot when depth == Nearest:
                    b.y += b.vy * dt;
                    return b.age < b.life;
                case PortraitFx.Hot:
                    b.y += b.vy * dt;
                    b.x += Mathf.Sin(t * b.spin + b.phase) * 0.02f * dt;
                    return b.age < b.life;
                case PortraitFx.Wet:
                case PortraitFx.SnowCap:
                case PortraitFx.Bleeding:
                {
                    if (b.age < b.life)
                    {
                        // Gathering: running a little along the edge in one version.
                        b.x += b.vx * dt;
                        return true;
                    }
                    // Falling, quicker and quicker.
                    b.vy += 2.6f * dt;
                    b.y += b.vy * dt;
                    return b.y < b.len + 0.6f && b.y < 1.3f;
                }
            }
            return false;
        }

        // ---------------- Drawing: behind and in front ----------------

        /// <summary>Behind the person: a fire's glow on its side (low, or at a torch's height), a lamp's glow on the wall, and the light falling into a room by day.</summary>
        private static void FxBehindNear(Rect local, FxView v)
        {
            var n = FxNearOf(v.pawn);
            FxEach(v, PortraitFx.Firelight, (ver, a) => FxFireGlow(local, v, n, ver, a));
            FxLampGlow(local, n);
            FxEach(v, PortraitFx.WindowLight, (ver, a) => FxShafts(local, v, ver, a));
        }

        /// <summary>Where across the picture a lamp's light comes from: near the side it is on, the middle when it is all round.</summary>
        private static float LampX(FxNear n) => 0.5f + 0.42f * Mathf.Clamp(n.lampSide, -1f, 1f);

        /// <summary>How high on the picture a lamp's or a torch's light is, from the top (the options page's lamp: a little above the head).</summary>
        private const float LampHeight = 0.28f;

        /// <summary>
        /// A lit lamp's glow on the wall behind them, in its own colour, as the options page drew it: round where it shines from
        /// at a lamp's height on its side; lamps all round or overhead a soft light from the top of the picture instead.
        /// </summary>
        private static void FxLampGlow(Rect local, FxNear n)
        {
            if (n.lamp <= 0.01f || GlowTex == null) return;
            float w = local.width, h = local.height, side = 1f - n.lampAbove;
            if (side > 0.02f)
            {
                float d = 1.0f * w;
                GUI.color = FxPaint(n.lampColour, 0.35f * n.lamp * side);
                GUI.DrawTexture(new Rect(local.x + LampX(n) * w - d / 2f, local.y + LampHeight * h - d / 2f, d, d), GlowTex);
            }
            if (n.lampAbove > 0.02f) FxGradient(local, PortraitFxSprites.TopFade, FxPaint(n.lampColour), 0.25f * n.lamp * n.lampAbove, false);
        }

        // Each fire's glow by version: how wide and how tall, in the picture's widths and heights.
        private static readonly float[] fxGlowWide = { 1.5f, 1.2f, 1.4f, 1.1f, 1.7f }, fxGlowTall = { 1.2f, 1.4f, 1.0f, 1.3f, 0.8f };

        /// <summary>
        /// A fire's glow low on its side of the picture, flickering by version (steady, lively, guttering, two fires out of
        /// step, banked low), each with its own shape (low and wide, tall, two glows).
        /// </summary>
        private static void FxFireGlow(Rect local, FxView v, FxNear n, int ver, float a)
        {
            if (GlowTex == null) return;
            PortraitFxMath.FireColour(ver, out byte r, out byte g, out byte bl);
            float w = local.width, h = local.height, fx = FireX(n);
            float flick = PortraitFxMath.FireFlicker(ver, Clock, v.pawn);
            float gw = fxGlowWide[ver % 5] * w, gh = fxGlowTall[ver % 5] * h;
            float wobble = (flick - 0.7f) * 0.03f * w;
            GUI.color = FxPaint(r, g, bl, 0.3f * a * flick * n.fireShow);
            if (n.fireHigh > 0.01f)
            {
                // A torch, a lantern, candles: round where it burns at a lamp's height, as the options page's torch, easing
                // between that and the low glow of a fire on the floor.
                float d = 1.0f * w, y = Mathf.Lerp(local.yMax - gh * 0.45f + gh / 2f, local.y + LampHeight * h, n.fireHigh);
                float size = Mathf.Lerp(gw, d, n.fireHigh), tall = Mathf.Lerp(gh, d, n.fireHigh);
                GUI.DrawTexture(new Rect(local.x + fx * w - size / 2f + wobble, y - tall / 2f, size, tall), GlowTex);
                return;
            }
            GUI.DrawTexture(new Rect(local.x + fx * w - gw / 2f + wobble, local.yMax - gh * 0.45f, gw, gh), GlowTex);
            if (ver % 5 == 3)
            {
                // The second fire, out of step with the first, on the other side.
                float f2 = PortraitFxMath.FireFlicker(ver, Clock + 1.7f, v.pawn + 3);
                GUI.color = FxPaint(r, g, bl, 0.14f * a * f2 * n.fireShow);
                GUI.DrawTexture(new Rect(local.x + (1f - fx) * w - gw * 0.35f, local.yMax - gh * 0.35f, gw * 0.7f, gh * 0.8f), GlowTex);
            }
        }

        private static Texture2D beamTex;

        /// <summary>A shaft of light, made once: soft at its sides, strongest at its top, fading down its length.</summary>
        private static Texture2D Beam()
        {
            if (beamTex != null) return beamTex;
            const int w = 32, h = 128;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float across = Mathf.Abs(x + 0.5f - w / 2f) / (w / 2f);
                float side = 1f - Mathf.SmoothStep(0.45f, 1f, across);
                float along = Mathf.Pow(y / (h - 1f), 0.9f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * side * along));
            }
            beamTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "RimfolkPortraitBeam", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            beamTex.SetPixels32(px);
            beamTex.Apply(false, true);
            return beamTex;
        }

        /// <summary>
        /// The light falling into a room by day in a version (<see cref="PortraitFxMath.Shafts"/>), its colour by the hour (cool
        /// in the morning, warm late), and its own time: a slow breath, a cloud passing over now and then, leaves outside
        /// dappling it, the shaft creeping as the sun moves, steady, and a soft wash that brightens and dims.
        /// </summary>
        private static void FxShafts(Rect local, FxView v, int ver, float a)
        {
            PortraitFxMath.Shafts(ver, out int side, out int count, out float width, out float slant, out float strength);
            float t = Clock, w = local.width, h = local.height;
            float time;
            switch (ver % 6)
            {
                case 1:
                {
                    double c = Mathf.Repeat(t / 19f + v.pawn % 5 * 0.2f, 1f);
                    time = 1f - 0.55f * (float)Math.Max(0, 1 - Math.Abs(c - 0.5) / 0.18);
                    break;
                }
                case 2:
                    time = 0.82f + 0.18f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 2.9f + 1f);
                    break;
                case 4:
                    time = 1f;
                    break;
                default:
                    time = 0.92f + 0.08f * Mathf.Sin(t * 0.3f);
                    break;
            }
            float hour = v.hour;
            var col = hour < 10f ? FxPaint(232, 240, 255) : hour > 15f ? FxPaint(255, 222, 168) : FxPaint(255, 246, 222);
            // As bright as the preview page's shaft (about a quarter at its top), the soft beam fading down its length.
            float alpha = 1.65f * strength * a * time;
            if (count == 0)
            {
                // A wash with no edge: the light from that side over the room.
                col.a = alpha;
                GUI.color = col;
                float d = 1.4f * w;
                GUI.DrawTexture(new Rect(local.x + (side < 0 ? -0.35f : 0.35f) * w + (w - d) / 2f, local.y - 0.25f * h, d, d), PortraitFxSprites.Soft);
                return;
            }
            float creep = ver % 6 == 3 ? Mathf.Sin(t * 0.04f + v.pawn) * 0.04f * w : 0f;
            float x0 = local.x + (side < 0 ? 0.2f : 0.8f) * w + creep;
            float angle = side < 0 ? -slant : slant;
            float bw = width * w, len = 1.45f * h, gap = bw * 1.25f;
            var saved = GUI.matrix;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    float x = x0 - side * i * gap;
                    GUI.matrix = saved;
                    UI.RotateAroundPivot(angle, new Vector2(x, local.y - 0.06f * h));
                    col.a = alpha * (1f - 0.18f * i);
                    GUI.color = col;
                    GUI.DrawTexture(new Rect(x - bw / 2f, local.y - 0.06f * h, bw, len), Beam());
                }
            }
            finally
            {
                GUI.matrix = saved;
            }
        }

        /// <summary>
        /// In front of the person: a fire's warm light over the picture from its side, a broad glow from where it burns as the
        /// preview page's hearth lit the whole picture (from a torch's height for a torch); lamps all round or overhead leaving
        /// the foot of the picture a little darker. The dark and sleep lie on the person themselves (FxOnPerson) and at the
        /// picture's edges (FxEdges), no longer over the whole picture.
        /// </summary>
        private static void FxFrontNear(Rect local, FxView v)
        {
            var n = FxNearOf(v.pawn);
            // The light where they stand, a lamp's and a torch's, eased: walking into the dark, a lamp lit or put out.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            // Either switched off in the window "Effects showing now" (PortraitFxNow.cs) goes over the same moments.
            float shadeTo = BackdropAliveOn && !PortraitFxOff.Shade ? PortraitFxMath.Shade(n.glow) : 0f;
            n.shade = PortraitFxMath.Ease(n.shade, shadeTo, dt, 2f);
            n.lamp = PortraitFxMath.Ease(n.lamp, BackdropAliveOn && !PortraitFxOff.Lamp ? n.lampTo : 0f, dt, 1.5f);
            n.lampSide = PortraitFxMath.Ease(n.lampSide, n.lampSideTo, dt, 1.5f);
            n.lampAbove = PortraitFxMath.Ease(n.lampAbove, n.lampAboveTo, dt, 1.5f);
            n.fireHigh = PortraitFxMath.Ease(n.fireHigh, n.fireHighTo, dt, 1f);
            // The light falling in crosses the person too, as the proposals page's beam lay over them (more faintly than on the wall behind).
            FxEach(v, PortraitFx.WindowLight, (ver, a) => FxShafts(local, v, ver, 0.55f * a));
            FxEach(v, PortraitFx.Firelight, (ver, a) =>
            {
                PortraitFxMath.FireColour(ver, out byte r, out byte g, out byte bl);
                float flick = PortraitFxMath.FireFlicker(ver, Clock, v.pawn);
                FxGradient(local, PortraitFxSprites.SideGlow, FxPaint(r, g, bl), 0.07f * a * flick * n.fireShow, n.fireSide > 0f);
                if (GlowTex == null) return;
                float w = local.width, d = 2.3f * w;
                // From the foot for a fire on the floor, from a torch's height for a torch (smaller, as its light is).
                float y = Mathf.Lerp(local.yMax, local.y + LampHeight * local.height, n.fireHigh);
                d *= 1f - 0.45f * n.fireHigh;
                GUI.color = FxPaint(r, g, bl, 0.3f * a * flick * n.fireShow);
                GUI.DrawTexture(new Rect(local.x + FireX(n) * w - d / 2f, y - d / 2f, d, d), GlowTex);
            });
            // Lamps all round or overhead: the foot of the picture a little darker, as the options page's light from above.
            FxGradient(local, PortraitFxSprites.BottomFade, FxPaint(0, 0, 0), 0.22f * n.lamp * n.lampAbove);
        }

        /// <summary>
        /// The picture sinking into the dark toward its edges round the face (the options page's "Edges into the dark" and
        /// "Breath and edges", the player's picks of 6 December 2026), as dark as it is on and round them
        /// (<see cref="PortraitFxMath.DarkOn"/>): the room's dark or sleep's. What it leaves of the picture's darker corners.
        /// </summary>
        private static float FxEdges(Rect local, FxView v)
        {
            var n = FxNearOf(v.pawn);
            float dark = PortraitFxMath.DarkOn(n.shade, v.level[(int)PortraitFx.Asleep]);
            if (dark <= 0.004f || PortraitFxSprites.EdgesDark == null) return 1f;
            float w = local.width, half = PortraitFxMath.EdgeTexHalf * w;
            // Its middle on the face, a little below the middle of the head.
            float cx = local.x + n.headU * w, cy = local.y + (n.headV + 0.03f) * local.height;
            GUI.color = FxPaint(2, 3, 8, Mathf.Clamp01(dark));
            GUI.DrawTexture(new Rect(cx - half, cy - half, 2f * half, 2f * half), PortraitFxSprites.EdgesDark);
            return 1f - Mathf.Clamp01(dark);
        }

        /// <summary>A fire's and a room's pieces: embers glowing, sparks as short streaks along their flight, smoke puffs, motes catching the light.</summary>
        private static void FxDrawNear(Rect local, FxView v, PortraitFx fx, int depth, FxPool pool, float dx, float dy)
        {
            float w = local.width, h = local.height, t = Clock;
            var bits = pool.bits;
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i];
                if (!b.on || b.age < 0f) continue;
                float cx = local.x + b.x * w + dx, cy = local.y + b.y * h + dy, size = b.size * w;
                switch (fx)
                {
                    case PortraitFx.Embers:
                    {
                        float life = Mathf.Clamp01(1f - b.age / b.life);
                        float glow = b.alpha * life * (0.65f + 0.35f * Mathf.Sin(t * (b.sprite == 1 ? 14f : 5f) + b.phase));
                        if (glow < 0.02f) continue;
                        size = Mathf.Max(size, depth == Near ? 2.4f : 1.8f);
                        // Cooling to a darker red as it rises.
                        var c = FxPaint(b.col);
                        c.g *= 0.55f + 0.45f * life;
                        c.b *= 0.5f + 0.5f * life;
                        c.a = 0.45f * glow;
                        GUI.color = c;
                        GUI.DrawTexture(new Rect(cx - size * 1.6f, cy - size * 1.6f, size * 3.2f, size * 3.2f), PortraitFxSprites.Soft);
                        c.a = glow;
                        GUI.color = c;
                        GUI.DrawTexture(new Rect(cx - size / 2f, cy - size / 2f, size, size), PortraitFxSprites.Dot);
                        break;
                    }
                    case PortraitFx.Sparks:
                    {
                        float life = Mathf.Clamp01(1f - b.age / b.life);
                        float speed = Mathf.Sqrt(b.vx * b.vx + b.vy * b.vy) * h;
                        float len = Mathf.Clamp(speed * 0.05f, size * 2f, 0.06f * h);
                        float angle = Mathf.Atan2(b.vx * w, -b.vy * h) * Mathf.Rad2Deg;
                        var saved = GUI.matrix;
                        UI.RotateAroundPivot(angle, new Vector2(cx, cy));
                        GUI.color = FxPaint(b.col, life);
                        GUI.DrawTexture(new Rect(cx - Mathf.Max(1f, size) / 2f, cy, Mathf.Max(1f, size), len), PortraitFxSprites.Streak);
                        GUI.matrix = saved;
                        break;
                    }
                    case PortraitFx.Smoke:
                    {
                        float k = Mathf.Clamp01(b.age / b.life);
                        float a = b.alpha * Mathf.Clamp01(b.age / 0.6f) * (1f - k);
                        if (a < 0.01f) continue;
                        float s = size * (1f + 2.6f * k);
                        GUI.color = FxPaint(b.col, a);
                        GUI.DrawTexture(new Rect(cx - s / 2f, cy - s / 2f, s, s), PortraitFxSprites.Soft);
                        break;
                    }
                    case PortraitFx.Motes:
                    {
                        float a = b.alpha * FxLife(b);
                        // Turning in the air: a brief catch of the light now and then (often in a draught).
                        float catchLight = b.sprite == 3 ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * b.spin + b.phase)), 6f) : 0.3f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * b.spin * 0.7f + b.phase)), 4f);
                        a *= 0.55f + 0.45f * catchLight + (b.sprite == 3 ? 0.25f : 0f);
                        if (a < 0.01f) continue;
                        GUI.color = FxPaint(b.col, a);
                        GUI.DrawTexture(new Rect(cx - size / 2f, cy - size / 2f, size, size), b.sprite == 4 ? PortraitFxSprites.Bokeh : PortraitFxSprites.Dot);
                        break;
                    }
                }
            }
        }

        // ---------------- Drawing: on the person ----------------

        // The tints and paces on the person by version, kept here so a frame makes nothing new.
        private static readonly Color32[] fxFrozenTints = { new Color32(150, 190, 255, 255), new Color32(120, 140, 170, 255), new Color32(190, 214, 255, 255), new Color32(150, 190, 255, 255), new Color32(170, 180, 196, 255) };
        /// <summary>The slanting sheen's three layers, each half as tall as the one before: half their height, their share of the strength.</summary>
        private static readonly (float half, float share)[] fxSlantLayers = { (0.049f, 0.34f), (0.03f, 0.33f), (0.012f, 0.33f) };

        /// <summary>How fast a version's blood runs down from the cut, in its course a second (the proposals page's: 0.06).</summary>
        private static readonly float[] fxBleedRun = { 0.06f, 0.08f, 0.05f, 0.07f, 0.045f };

        private static readonly float[] fxWetDark = { 0.12f, 0.24f, 0.16f, 0.18f, 0.14f }, fxWetShimmer = { 0.8f, 3.2f, 1.6f, 0f, 0.5f }, fxWetBands = { 0.08f, 0.12f, 0.06f, 0.05f, 0.1f };

        /// <summary>
        /// On the person, inside their lean (called with the picture drawn at <paramref name="at"/>, its texture spread by
        /// <paramref name="uv"/>): each effect masked to their shape. The light where they stand lowered on them as they walk
        /// into the dark; wet and shining; snow on head and shoulders; the low sun's, the moon's and a fire's light on their
        /// edges; frost, a sickly pallor, a flush, blood, sleep; then what falls from them and shines on them.
        /// </summary>
        private static void FxOnPerson(Rect at, Rect uv, Staged s, Pawn p)
        {
            if (s?.masks == null || p == null || Event.current.type != EventType.Repaint) return;
            var v = FxStep(p.thingIDNumber);
            if (v == null) return;
            var n = FxNearOf(p.thingIDNumber);
            n.masks = s.masks;
            n.masksFrame = Time.frameCount;
            n.headU = s.headU;
            n.headV = s.headV;
            PortraitEffects.DrawnOnPerson(p);
            var m = s.masks;
            float t = Clock;
            try
            {
                void Mask(Texture2D tex, Color c, float alpha, float shift = 0f, float lower = 0f)
                {
                    if (tex == null || alpha <= 0.004f) return;
                    c.a = Mathf.Clamp01(alpha);
                    GUI.color = c;
                    GUI.DrawTextureWithTexCoords(shift == 0f && lower == 0f ? at : new Rect(at.x + shift, at.y + lower, at.width, at.height), tex, uv);
                }

                // A light from one side laid over the person at a strength: their picture lit (made once), so the light adds.
                void Light(bool fromLeft, byte r, byte g, byte bl, float k, float alpha)
                {
                    if (alpha <= 0.004f) return;
                    var lit = FxLit(m, fromLeft, r, g, bl, k);
                    if (lit == null) return;
                    GUI.color = FxPaint(255, 255, 255, Mathf.Clamp01(alpha));
                    GUI.DrawTextureWithTexCoords(at, lit, uv);
                }

                // A band of a mask slanting down from right to left across the picture, as the proposals page's sheen ran (a
                // gradient from the top left to the foot right): <paramref name="mid"/> its place along that slant (0 the top
                // left corner, 1 the foot right), drawn in strips across, each soft with three layers.
                void Slant(Texture2D tex, Color c, float alpha, float mid)
                {
                    if (tex == null || alpha <= 0.004f) return;
                    const int strips = 12;
                    // Along the slant at (u, down): (16 u + 25 down) / 41 for a picture four wide and five tall.
                    for (int i = 0; i < strips; i++)
                    {
                        float u0 = i / (float)strips, u1 = (i + 1) / (float)strips, uc = (u0 + u1) / 2f;
                        float down = (41f * mid - 16f * uc) / 25f;
                        float x0 = at.x + (u0 - uv.x) / uv.width * at.width, x1 = at.x + (u1 - uv.x) / uv.width * at.width;
                        foreach (var (half, share) in fxSlantLayers)
                        {
                            float from = Mathf.Clamp01(down - half), to = Mathf.Clamp01(down + half);
                            if (to <= from) continue;
                            float y0 = at.yMax - (1f - from - uv.y) / uv.height * at.height, y1 = at.yMax - (1f - to - uv.y) / uv.height * at.height;
                            c.a = Mathf.Clamp01(alpha * share);
                            GUI.color = c;
                            GUI.DrawTextureWithTexCoords(new Rect(x0, y0, x1 - x0, y1 - y0), tex, new Rect(u0, 1f - to, u1 - u0, to - from));
                        }
                    }
                }

                // The cut, the blood running from it and the stain: at a point on the head and a point low inside the person,
                // both picked by the person and the version; the blood runs down a little further over about seventeen seconds
                // (the version's own pace) and starts again, as the proposals page's.
                void Wound(StagedMasks mk, Color32 bloodColour, int bv, float a)
                {
                    if (mk.face == null || mk.face.Length < 2) return;
                    float pw = at.width / uv.width, ph = at.height / uv.height;
                    float X(float u) => at.x + (u - uv.x) / uv.width * at.width;
                    float Y(float down) => at.yMax - (1f - down - uv.y) / uv.height * at.height;
                    int pick = (int)(PortraitFxMath.Hash(v.pawn, bv, 61) % (uint)(mk.face.Length / 2));
                    float cu = mk.face[pick * 2], cd = mk.face[pick * 2 + 1];
                    float cx = X(cu), cy = Y(cd);
                    var dark = FxPaint(bloodColour, 0.85f * a);
                    // The cut: a short dark line, slanting its version's way.
                    var saved = GUI.matrix;
                    UI.RotateAroundPivot(bv % 2 == 0 ? 18f : -24f, new Vector2(cx, cy));
                    GUI.color = dark;
                    GUI.DrawTexture(new Rect(cx - 0.025f * pw, cy - 0.004f * pw, 0.05f * pw, 0.008f * pw), PortraitFxSprites.Line);
                    GUI.matrix = saved;
                    // The blood running down from it, wavering a little, a thread of drops growing longer.
                    float run = Mathf.Repeat(t * fxBleedRun[bv] + (v.pawn % 5) * 0.2f, 1f);
                    float reach = (0.05f + 0.12f * run) * ph;
                    int beads = 18;
                    for (int i = 0; i <= beads; i++)
                    {
                        float k = i / (float)beads, y = cy + k * reach;
                        float x = cx + Mathf.Sin(k * 3.1f + bv) * 0.008f * pw + k * (bv == 3 ? -0.012f : 0.006f) * pw;
                        float size = Mathf.Max(2f, 0.007f * pw * (1f - 0.35f * k));
                        GUI.color = FxPaint(bloodColour, 0.8f * a * (1f - 0.3f * k));
                        GUI.DrawTexture(new Rect(x - size / 2f, y - size / 2f, size, size), PortraitFxSprites.Dot);
                    }
                    // A dark stain lower on them.
                    if (mk.runs != null && mk.runs.Length >= 2)
                    {
                        int low = 0;
                        for (int i = 2; i + 1 < mk.runs.Length; i += 2)
                            if (mk.runs[i + 1] > mk.runs[low + 1]) low = i;
                        float sx = X(mk.runs[low]), sy = Y(Mathf.Min(0.95f, mk.runs[low + 1] + 0.05f));
                        var stainColour = new Color32((byte)(bloodColour.r * 0.65f), (byte)(bloodColour.g * 0.65f), (byte)(bloodColour.b * 0.65f), 255);
                        saved = GUI.matrix;
                        UI.RotateAroundPivot(23f, new Vector2(sx, sy));
                        GUI.color = FxPaint(stainColour, 0.5f * a);
                        GUI.DrawTexture(new Rect(sx - 0.06f * pw, sy - 0.03f * ph, 0.12f * pw, 0.06f * ph), PortraitFxSprites.Soft);
                        GUI.matrix = saved;
                    }
                }

                // A copy of the person laid over them at a strength: the dark, the skin as an illness shows on it, a lamp's light from above.
                void Copy(Texture2D tex, float alpha)
                {
                    if (tex == null || alpha <= 0.004f) return;
                    GUI.color = FxPaint(255, 255, 255, Mathf.Clamp01(alpha));
                    GUI.DrawTextureWithTexCoords(at, tex, uv);
                }

                // An illness on the skin only (the options page's pale skin, fever and chills, the player's pick of 6 December
                // 2026 in place of the green over the face): pale; warmer and flushed with the pulse, sweat on the forehead
                // (the sweat's pool); pale and cold, a shiver going through them (PortraitEffects.Shake); malaria's chills and
                // fever by turns. Hair, clothes and the backdrop stay as they are. Before the dark, so the dark lies over it.
                float sick = v.level[(int)PortraitFx.Sick];
                if (sick > 0.005f)
                {
                    float pulse = 0.6f + 0.4f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 1.3f)), 3f);
                    switch (n.sickLook)
                    {
                        case PortraitEffectsMath.SickFever:
                            Copy(FxSkin(m, PortraitPersonMath.SkinFever), sick * pulse);
                            break;
                        case PortraitEffectsMath.SickChills:
                            Copy(FxSkin(m, PortraitPersonMath.SkinChills), sick);
                            break;
                        case PortraitEffectsMath.SickBoth:
                        {
                            float chills = PortraitEffectsMath.ChillShare(t, p.thingIDNumber);
                            Copy(FxSkin(m, PortraitPersonMath.SkinChills), sick * chills);
                            Copy(FxSkin(m, PortraitPersonMath.SkinFever), sick * (1f - chills) * pulse);
                            break;
                        }
                        default:
                            Copy(FxSkin(m, PortraitPersonMath.SkinPale), sick);
                            break;
                    }
                }

                // The dark where they stand, or sleep's: their own colours taken down, the dark parts most (the options page's
                // "own colours darkened", the player's pick of 6 December 2026 in place of the blue laid over them), the picture's
                // edges sinking into the dark in front (FxEdges). Until the darkened copy is made, the dark blue as before.
                float dark = PortraitFxMath.DarkOn(n.shade, v.level[(int)PortraitFx.Asleep]);
                if (dark > 0.004f)
                {
                    var darkTex = FxDarkCopy(m);
                    if (darkTex != null) Copy(darkTex, dark);
                    else Mask(m.body, FxPaint(8, 10, 24), 0.6f * dark);
                }

                FxEach(v, PortraitFx.Wet, (ver, a) =>
                {
                    // Soaked darker, a sheen on the edges that shimmers at the version's own pace.
                    int wv = ver % 5;
                    Mask(m.body, wv == 3 ? FxPaint(40, 54, 84) : FxPaint(24, 30, 44), fxWetDark[wv] * a);
                    float shimmer = fxWetShimmer[wv] > 0f ? 0.7f + 0.3f * Mathf.Sin(t * fxWetShimmer[wv] + (wv == 1 ? Mathf.Sin(t * 7f) : 0f)) : 1f;
                    var sheen = wv == 4 ? FxPaint(255, 236, 210) : FxPaint(224, 236, 255);
                    if (wv != 2) Mask(m.top, sheen, 0.35f * a * shimmer);
                    // On the side the rain is driven from (the version that shines on the edges only).
                    bool right = v.windRight;
                    Mask(right ? m.rimL : m.rimR, sheen, (wv == 2 ? 0.4f : 0.18f) * a * shimmer);
                    // Water running over them in five soft bands of sheen slanting down across the person and moving on, as the
                    // proposals page's (0.22 at the brightest, a third of that as they dry), each version at its own pace.
                    float bands = (n.raining ? 1f : 0.35f) * (wv == 2 ? 0.7f : 1f) * a;
                    for (int i = 0; i < 5; i++)
                    {
                        float mid = Mathf.Repeat(t * fxWetBands[wv] + i * 0.2f + (v.pawn % 7) * 0.09f, 1f);
                        Slant(m.body, FxPaint(190, 215, 255), 0.22f * bands, mid);
                    }
                });

                FxEach(v, PortraitFx.SnowCap, (ver, a) =>
                {
                    // Snow lying thick on head and shoulders, with a blue-grey shade under its edge, as the preview page's.
                    int cv = ver % 5;
                    var snow = cv == 3 ? FxPaint(214, 222, 236) : FxPaint(250, 252, 255);
                    // Thicker as it builds up: the layer laid again a little higher for each step of how much lies (the proposals
                    // page's line of snow grew to about 3% of the picture's height).
                    float step = 0.007f * at.height / uv.height;
                    int layers = 1 + Mathf.FloorToInt(Mathf.Clamp01(a) * 3.99f);
                    Mask(m.cap, FxPaint(150, 176, 206), 0.45f * a, 0f, 0.008f * at.height / uv.height);
                    for (int i = layers - 1; i >= 0; i--)
                        Mask(m.cap, snow, (cv == 1 ? 1f : 0.95f) * Mathf.Min(1f, a * 1.5f), 0f, -i * step);
                    Mask(m.top, snow, (cv == 4 ? 0.45f : 0.7f) * a);
                });

                // The light on them as the proposals page lit them: from one side across the person (full near their edge on
                // that side, gone 40% of the way across), added to their own colours as light adds. The low sun from its side
                // (rising on the left, setting on the right); each version its own: steady, broken by leaves, dimmed by passing
                // cloud, bounced back on the other side too, swelling slowly.
                FxEach(v, PortraitFx.SunRim, (ver, a) =>
                {
                    bool morning = PortraitFxMath.Morning(v.hour);
                    PortraitPersonMath.SunLight(ver, morning, out byte r, out byte g, out byte bl);
                    int sv = ver % 5;
                    float time = sv == 1 ? 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(t * 2.3f) * Mathf.Sin(t * 3.7f + 1f))
                        : sv == 2 ? 0.75f + 0.25f * Mathf.Sin(t * 0.25f)
                        : sv == 4 ? 0.85f + 0.15f * Mathf.Sin(t * 0.4f) : 1f;
                    float k = morning ? PortraitPersonMath.DawnLight : PortraitPersonMath.DuskLight;
                    Light(morning, r, g, bl, k, a * time);
                    if (sv == 3) Light(!morning, r, g, bl, k, 0.3f * a * time);
                });

                // The moon's, only under a bright moon well up: from one side in its cold blue, steady or slowly veiled.
                FxEach(v, PortraitFx.MoonRim, (ver, a) =>
                {
                    int mv = ver % 5;
                    PortraitPersonMath.MoonColour(ver, out byte r, out byte g, out byte bl);
                    float time = mv == 4 ? 0.7f + 0.3f * Mathf.Clamp01(Mathf.Sin(t * 0.18f) * 2f) : 1f;
                    // The moon's light on their side, then the night's blue over the person (the page's (20,30,70) at 0.35), as the page draws them.
                    Light(mv % 2 == 1, r, g, bl, PortraitPersonMath.MoonLight, a * time);
                    Mask(m.body, FxPaint(20, 30, 70), PortraitPersonMath.NightOnPerson * a);
                });

                // A fire's, flickering, from its side (both sides for a fire in front of them).
                FxEach(v, PortraitFx.Firelight, (ver, a) =>
                {
                    PortraitFxMath.FireColour(ver, out byte r, out byte g, out byte bl);
                    float flick = PortraitFxMath.FireFlicker(ver, t, p.thingIDNumber) * n.fireShow;
                    float side = n.fireSide;
                    if (side < 0.3f) Light(true, r, g, bl, PortraitPersonMath.FireLight, a * flick * Mathf.Clamp01(0.5f - side));
                    if (side > -0.3f) Light(false, r, g, bl, PortraitPersonMath.FireLight, a * flick * Mathf.Clamp01(0.5f + side));
                });

                // A lit lamp's, in its own colour (the options page's lamp at their side, light from above and at the edge of the
                // light, the player's picks of 6 December 2026): across them from its side, fading 40% of the way; where lamps are
                // all round or overhead, on the top of the head and the shoulders. In the dark beyond its reach (FxOnPerson's dark
                // above) the near side stays lit and the rest falls into shadow.
                if (n.lamp > 0.01f)
                {
                    var lc = n.lampColour;
                    // Its colour in steps of 32, so a person keeps few lit copies.
                    byte Step(byte c) => (byte)Mathf.Min(255, Mathf.RoundToInt(c / 32f) * 32);
                    byte r = Step(lc.r), g = Step(lc.g), bl = Step(lc.b);
                    float side = 1f - n.lampAbove;
                    if (side > 0.02f) Light(n.lampSide < 0f, r, g, bl, PortraitPersonMath.LampLight, n.lamp * side);
                    if (n.lampAbove > 0.02f) Copy(FxLitAbove(m, r, g, bl, PortraitPersonMath.LampAbove), n.lamp * n.lampAbove);
                }

                FxEach(v, PortraitFx.Frozen, (ver, a) =>
                {
                    // Frost thick on their edges and a cold tint, as the preview page's: steady, rime heavy on top, pale,
                    // creeping in and out, shivering.
                    int fv = ver % 5;
                    var ice = FxPaint(226, 240, 255);
                    float shiver = fv == 4 ? Mathf.Sin(t * 41f) * 0.0025f * at.width / uv.width * a : 0f;
                    float creep = fv == 3 ? 0.65f + 0.35f * Mathf.Sin(t * 0.7f) : 1f;
                    Mask(m.body, FxPaint(fxFrozenTints[fv]), (fv == 2 ? 0.22f : 0.14f) * a, shiver);
                    // Frost thick on every edge, as the proposals page's (white at 0.95, creeping in from the outline).
                    Mask(m.top, ice, 0.95f * a * creep, shiver);
                    Mask(m.sideL, ice, 0.35f * a * creep, shiver);
                    Mask(m.sideR, ice, 0.35f * a * creep, shiver);
                    if (fv == 1) Mask(m.cap, ice, 0.5f * a, shiver);
                    Mask(m.rimL, ice, 0.95f * a * creep, shiver);
                    Mask(m.rimR, ice, 0.95f * a * creep, shiver);
                });

                FxEach(v, PortraitFx.Hot, (ver, a) =>
                {
                    // Flushed: steady, with the heartbeat, a shimmer on the edges, flushed and shining, deep red.
                    int hv = ver % 5;
                    float time = hv == 1 ? PortraitEffectsMath.Pulse(t, 1f) : hv == 2 ? 0.8f + 0.2f * Mathf.Sin(t * 4.2f) * Mathf.Sin(t * 1.9f) : 1f;
                    var flush = hv == 4 ? FxPaint(210, 60, 50) : hv == 3 ? FxPaint(255, 140, 60) : FxPaint(230, 96, 64);
                    Mask(m.body, flush, 0.15f * a * time);
                    if (hv == 2 || hv == 3) Mask(m.top, FxPaint(255, 214, 170), 0.25f * a * time);
                });

                FxEach(v, PortraitFx.Bleeding, (ver, a) =>
                {
                    // As the proposals page's: a cut on the head with their blood running down from it and a dark stain lower on
                    // them, in their blood's colour; and a little of it on their edges with each beat (the version's own beat),
                    // pale from what is lost.
                    int bv = ver % 5;
                    var blood = FxPaint(n.blood);
                    float beat = bv == 2 ? PortraitEffectsMath.Pulse(t * 1.6f, a) : bv == 4 ? 0.75f + 0.25f * Mathf.Sin(t * 1.1f) : PortraitEffectsMath.Pulse(t, a);
                    float edge = bv == 1 ? 0.08f : 0.14f;
                    Mask(m.rimL, blood, edge * a * beat);
                    Mask(m.rimR, blood, edge * a * beat);
                    if (bv == 3 || bv == 4) Mask(m.body, FxPaint(220, 214, 206), 0.12f * a);
                    Wound(m, n.blood, bv, a);
                });

                FxDrawOnPerson(at, uv, v);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the large portrait's effects: drawing on the person", e);
            }
            finally
            {
                GUI.color = Color.white;
            }
        }

        /// <summary>What falls from the person and shines on them, placed by their picture's shares and drawn where the picture is.</summary>
        private static void FxDrawOnPerson(Rect at, Rect uv, FxView v)
        {
            float pw = at.width / uv.width, t = Clock;
            float X(float u) => at.x + (u - uv.x) / uv.width * at.width;
            float Y(float down) => at.yMax - (1f - down - uv.y) / uv.height * at.height;
            foreach (var kv in v.pools)
            {
                var fx = (PortraitFx)(kv.Key / 4);
                if (!PortraitFxMath.OnPerson(fx)) continue;
                float level = v.level[(int)fx];
                var bits = kv.Value.bits;
                for (int i = 0; i < bits.Length; i++)
                {
                    ref var b = ref bits[i];
                    if (!b.on || b.age < 0f || b.x < 0f) continue;
                    float cx = X(b.x), cy = Y(b.y), size = b.size * pw;
                    switch (b.sprite)
                    {
                        case 10:
                        {
                            // A splash: a quick bright spot that spreads and goes.
                            float k = Mathf.Clamp01(b.age / b.life);
                            float s = size * (0.6f + 1.4f * k);
                            GUI.color = FxPaint(b.col, 0.7f * (1f - k) * level);
                            GUI.DrawTexture(new Rect(cx - s / 2f, cy - s * 0.35f, s, s * 0.7f), PortraitFxSprites.Soft);
                            break;
                        }
                        case 11:
                        {
                            float k = Mathf.Sin(Mathf.PI * Mathf.Clamp01(b.age / b.life));
                            float s = size * (0.5f + 0.5f * k);
                            GUI.color = FxPaint(b.col, k * k * Mathf.Max(0.4f, level));
                            var saved = GUI.matrix;
                            UI.RotateAroundPivot(b.rot + t * 20f, new Vector2(cx, cy));
                            GUI.DrawTexture(new Rect(cx - s / 2f, cy - s / 2f, s, s), PortraitFxSprites.Star);
                            GUI.matrix = saved;
                            break;
                        }
                        case 12:
                        {
                            // A bead of sweat: a small bright point that comes and goes.
                            float a = FxLife(b) * level * (0.6f + 0.4f * Mathf.Sin(t * 1.3f + b.phase));
                            GUI.color = FxPaint(b.col, 0.8f * a);
                            GUI.DrawTexture(new Rect(cx - size / 2f, cy - size / 2f, size, size), PortraitFxSprites.Dot);
                            break;
                        }
                        case 14:
                        {
                            // A drop running down them: a bright bead with its wet trail above it, gone as it soaks in.
                            float k = Mathf.Clamp01(b.age / b.life);
                            float a = b.alpha * Mathf.Clamp01(b.age / 0.2f) * Mathf.Clamp01((1f - k) / 0.35f) * Mathf.Max(0.5f, level);
                            if (a < 0.01f) continue;
                            float bead = Mathf.Max(2f, size), trail = Mathf.Min(b.age * b.vy, 0.05f) * at.height / uv.height + bead;
                            GUI.color = FxPaint(b.col, 0.5f * a);
                            GUI.DrawTexture(new Rect(cx - Mathf.Max(1f, bead * 0.4f) / 2f, cy - trail, Mathf.Max(1f, bead * 0.4f), trail), PortraitFxSprites.StreakSoft);
                            GUI.color = FxPaint(b.col, a);
                            GUI.DrawTexture(new Rect(cx - bead / 2f, cy - bead / 2f, bead, bead * 1.15f), PortraitFxSprites.Dot);
                            break;
                        }
                        case 13:
                        {
                            float k = Mathf.Clamp01(b.age / b.life);
                            float s = size * (1f + k);
                            GUI.color = FxPaint(b.col, 0.07f * Mathf.Sin(Mathf.PI * k) * level);
                            GUI.DrawTexture(new Rect(cx - s / 2f, cy - s / 2f, s, s), PortraitFxSprites.Soft);
                            break;
                        }
                        default:
                        {
                            // A drop: swelling at the edge (a slow fat drop wobbles as it fills), then falling as a short streak.
                            if (b.age < b.life)
                            {
                                float k = b.age / Mathf.Max(0.01f, b.life);
                                float s = size * (0.4f + 0.6f * k) * (b.sprite == 22 ? 1f + 0.12f * Mathf.Sin(t * 14f + b.phase) : 1f);
                                GUI.color = FxPaint(b.col, b.alpha * Mathf.Clamp01(k * 2f));
                                GUI.DrawTexture(new Rect(cx - s / 2f, cy - s * 0.2f, s, s * 1.15f), PortraitFxSprites.Dot);
                            }
                            else
                            {
                                float len = Mathf.Clamp(b.vy * 0.06f * at.height / uv.height, size, size * 4f);
                                GUI.color = FxPaint(b.col, b.alpha);
                                GUI.DrawTexture(new Rect(cx - size * 0.35f, cy - len, size * 0.7f, len + size * 0.5f), b.sprite == 21 || b.sprite == 24 ? PortraitFxSprites.Streak : PortraitFxSprites.StreakSoft);
                            }
                            break;
                        }
                    }
                }
            }
        }
    }
}
