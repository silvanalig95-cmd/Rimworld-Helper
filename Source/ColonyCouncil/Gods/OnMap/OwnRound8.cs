using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The content round 8's happening on the land that takes a while (OwnHappeningsBook.land8): Tamiu's cat on the graves,
    /// from the hour it walks out to them until the morning. Nothing but a few references and numbers; no list.
    /// </summary>
    public class R8GLandState : IExposable
    {
        /// <summary>The cat on the graves: where, the cat, the beast it faces and its kind, its stage (1 on its way, 2 sat there), until when, a stray.</summary>
        public Map catMap;
        public Pawn cat, beast;
        public IntVec3 catAt = IntVec3.Invalid;
        public int catStage, catUntil = -1;
        public bool catStray;
        public string beastLabel;

        public void ExposeData()
        {
            Scribe_References.Look(ref catMap, "catMap");
            Scribe_References.Look(ref cat, "cat");
            Scribe_References.Look(ref beast, "beast");
            Scribe_Values.Look(ref catAt, "catAt", IntVec3.Invalid);
            Scribe_Values.Look(ref catStage, "catStage");
            Scribe_Values.Look(ref catUntil, "catUntil", -1);
            Scribe_Values.Look(ref catStray, "catStray");
            Scribe_Values.Look(ref beastLabel, "beastLabel");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (catMap == null || cat == null)) catStage = 0;
        }
    }

    public partial class OwnHappeningsBook
    {
        /// <summary>The content round 8's happening on the land under way (Gods/OnMap/OwnRound8.cs).</summary>
        public R8GLandState land8 = new R8GLandState();

        /// <summary>Saved with the rest of the book (its ExposeData).</summary>
        internal void ExposeRound8()
        {
            Scribe_Deep.Look(ref land8, "land8");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) land8 ??= new R8GLandState();
        }
    }

    /// <summary>
    /// The content round 8's five happenings of the gods on the land (docs/content-round-8-gods-council.md, R8G-1 to R8G-5),
    /// each its own god's, in the frame of the gods' own happenings (OwnHappenings.cs; looked at in the second seven's hour,
    /// OwnSeven.cs):
    /// <list type="bullet">
    /// <item>Murmur, the fish in the rain: in a warm downpour on wet land (or a storm by the water) small fish lie flapping on
    /// the colony's open ground, a handful here and there, for the haulers to bring in.</item>
    /// <item>Tamiu, the cat on the graves: at night a wild beast of prey prowls near the colony's dead; a cat (the colony's,
    /// else a stray) walks out and sits on the grave facing it, and the beast turns and goes off the land.</item>
    /// <item>Hush, the snow banked up: someone of the colony caught out in the hard cold finds the snow piled up round them on
    /// the open side, and the cold in them eases.</item>
    /// <item>Hollin, the clean ground: at dawn in the growing season the poisoned ground (Biotech's pollution) round a living
    /// tree is clean again, and grass is coming up on it.</item>
    /// <item>Ducat, the lost caravan: on a windy day in a dry land the sand blows off a caravan's packs, lost long ago, the
    /// goods of a far people inside them still whole.</item>
    /// </list>
    /// The gods stay unseen: a card's title names the god only where the colony knows it was that god (Gods.CardName), its
    /// words never do; what people say is their own guess (the frame's pool, unnamed, with a doubter's word); the colony's book
    /// keeps it in its witness's words. Each keeps the gods' pace (OwnHappeningsMath.Round8PaceOf) and comes only where its god
    /// acts at the home. None of them hurts anyone.
    /// </summary>
    public static class R8GLand
    {
        private static God G(string key) => OwnHappenings.God(key);

        private static readonly Color Gold = new Color(1f, 0.85f, 0.45f), White = new Color(0.95f, 0.97f, 1f), Green = new Color(0.55f, 1f, 0.6f),
            WaterBlue = new Color(0.6f, 0.78f, 0.95f), Sand = new Color(0.95f, 0.85f, 0.6f);

        private static string Card(string what, params NamedArgument[] args) => TextVariants.Vary("CC_GodR8_" + what + "_Text").Translate(args).Resolve();

        /// <summary>The gods' hour at a home (the second seven's, OwnSeven.cs): each of the five looked at in its own hours.</summary>
        internal static void Hourly(OwnHappeningsBook b, Map map, int now)
        {
            if (b?.land8 == null || map == null || !OwnHappenings.Quiet(map)) return;
            int hour = OwnHappenings.Hour(map);
            if (hour >= OwnHappeningsMath.FishRainFrom && hour <= OwnHappeningsMath.FishRainTo) OwnHappenings.Safe("the fish in the rain", () => FishRainLook(b, map, now));
            if (OwnHappeningsMath.GraveWatchHour(hour) && b.land8.catStage == 0) OwnHappenings.Safe("the cat on the graves", () => GraveWatchLook(b, map, now));
            OwnHappenings.Safe("the snow banked up", () => WindbreakLook(b, map, now));
            if (hour >= OwnHappeningsMath.CleanFrom && hour <= OwnHappeningsMath.CleanTo) OwnHappenings.Safe("the clean ground", () => CleanGroundLook(b, map, now));
            if (hour >= OwnHappeningsMath.CaravanFrom && hour <= OwnHappeningsMath.CaravanTo) OwnHappenings.Safe("the lost caravan", () => LostCaravanLook(b, map, now));
        }

        /// <summary>The steps between the hours: the cat on its way to the graves, and sitting there.</summary>
        internal static void Step(OwnHappeningsBook b, int now)
        {
            if ((b?.land8?.catStage ?? 0) > 0) OwnHappenings.Safe("the cat on the graves, its steps", () => GraveWatchStep(b, now));
        }

        /// <summary>Within its gap since it last came: nothing is looked for on the map at all (the pace would refuse it anyway).</summary>
        private static bool Resting(OwnHappeningsBook b, OwnHappening h, int now) => !OwnHappeningsMath.Free(h, OwnHappenings.DaysSince(b, h, now));

        /// <summary>Those of the colony who hold this god (at least leaning toward it, not in dread of it).</summary>
        private static int Holders(Map map, God g) =>
            g == null ? 0 : map.mapPawns.FreeColonistsSpawned.Count(p => OwnHappenings.Ours(p) && !Worship.Scoffer(p) && PawnGods.HoldOf(p, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(p, g));

        private static bool Holds(Pawn p, God g) => p != null && g != null && PawnGods.HoldOf(p, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(p, g);

        // ================= R8G-1. Murmur: the fish in the rain =================

        /// <summary>Vanilla Fishing Expanded's fish (by name), else the game's own (Odyssey's), as Murmur's fishers take them.</summary>
        private static readonly string[] ModFish = { "VCEF_RawTrout", "VCEF_RawPerch", "VCEF_RawHerring", "VCEF_RawMackerel", "VCEF_RawEel", "VCEF_RawMinnow", "VCEF_RawSprat" };

        private static readonly string[] GameFish = { "Fish_Bass", "Fish_Catfish", "Fish_Cod", "Fish_Flounder", "Fish_Salmon", "Fish_Tilapia" };

        /// <summary>A fish of the player's mods, else of the game's; null without any.</summary>
        public static ThingDef FishDef()
        {
            var defs = ModFish.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).Where(d => d != null).ToList();
            if (defs.Count == 0) defs = GameFish.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).Where(d => d != null).ToList();
            return defs.RandomElementWithFallback();
        }

        private static bool Rain(Map map)
        {
            var w = map?.weatherManager?.curWeather;
            return w != null && w.rainRate > 0.01f && w.snowRate <= 0.01f;
        }

        /// <summary>
        /// Open ground of the colony's: its home ground under the sky, standable, with nothing lying or built on it and no
        /// stockpile, a few cells apart; at most <paramref name="max"/>.
        /// </summary>
        public static List<IntVec3> OpenGround(Map map, int max)
        {
            var list = new List<IntVec3>();
            if (map == null || max <= 0) return list;
            var mid = OwnHappenings.Middle(map);
            foreach (var c in GenRadial.RadialCellsAround(mid, 30f, true).InRandomOrder())
            {
                if (list.Count >= max) break;
                if (!c.InBounds(map) || !map.areaManager.Home[c] || c.Roofed(map) || c.Fogged(map) || !c.Standable(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || t.IsWater || c.GetEdifice(map) != null || c.GetFirstItem(map) != null || map.zoneManager.ZoneAt(c) is Zone_Stockpile) continue;
                if (list.Any(o => o.InHorDistOf(c, 4f))) continue;
                list.Add(c);
            }
            return list;
        }

        private static void FishRainLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Murmur");
            if (g == null || Resting(b, OwnHappening.MurmurFishRain, now)) return;
            var lands = Lands.Of(map);
            var t = OwnHappeningsMath.FishRainTrigger(Rain(map), Flavor.IsStorm(map.weatherManager?.curWeather), map.mapTemperature.OutdoorTemp,
                lands.Contains("jungle") || lands.Contains("swamp"), lands.Contains("coast") || lands.Contains("lake") || lands.Contains("river"));
            if (t == GodPaceMath.Trigger.None || FishDef() == null || !OwnHappenings.Calls(b, OwnHappening.MurmurFishRain, t, g, map, now)) return;
            FishRain(b, g, map, now);
        }

        /// <summary>Fish lie flapping on the colony's open ground, a handful at each of a few places, splashing; the first to see it says so.</summary>
        public static bool FishRain(OwnHappeningsBook b, God g, Map map, int now)
        {
            var def = FishDef();
            var spots = OpenGround(map, Rand.RangeInclusive(OwnHappeningsMath.FishSpotsMin, OwnHappeningsMath.FishSpotsMax));
            if (def == null || spots.Count == 0) return false;
            foreach (var c in spots)
            {
                var fish = ThingMaker.MakeThing(def);
                fish.stackCount = Math.Max(1, Math.Min(def.stackLimit, Rand.RangeInclusive(OwnHappeningsMath.FishStackMin, OwnHappeningsMath.FishStackMax)));
                GenPlace.TryPlaceThing(fish, c, map, ThingPlaceMode.Near);
                if (QWGodFx.WaterSigns(map, c.ToVector3Shifted(), 2, 0.4f) == 0) FleckMaker.WaterSplash(c.ToVector3Shifted(), map, 1.2f, 2f);
                OwnHappenings.Glow(map, c, WaterBlue, 3, 0.8f, 0.35f, "Murmur");
            }
            OwnHappenings.Came(b, OwnHappening.MurmurFishRain, now);
            string label = def.label;
            OwnHappenings.CardOf(g, map, null, "CC_GodR8_FishRain_Title", "CC_GodR8_FishRain_TitleNamed", Card("FishRain", label.Named("FISH"), Homes.Name(map).Named("HOME")),
                new LookTargets(spots.Select(c => new TargetInfo(c, map)).ToArray()), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, spots[0], "r8fishrain", g, label, GodActKind.Blessing, "CC_GodR8_Saw_FishRain", "FISH", label);
            return true;
        }

        // ================= R8G-2. Tamiu: the cat on the graves =================

        /// <summary>Where the colony's dead are: its graves holding one of its people, and the bodies of its people lying out unburied.</summary>
        public static List<IntVec3> Graves(Map map, out List<IntVec3> leftOut)
        {
            leftOut = new List<IntVec3>();
            var graves = new List<IntVec3>();
            if (map == null) return graves;
            foreach (var g in map.listerBuildings.allBuildingsColonist.OfType<Building_Grave>())
                if (g.HasCorpse && g.Corpse?.InnerPawn?.RaceProps?.Humanlike == true)
                    graves.Add(g.Position);
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                if (t is Corpse c && c.Spawned && c.InnerPawn?.RaceProps?.Humanlike == true && c.InnerPawn.Faction == Faction.OfPlayer && !c.Position.Fogged(map))
                    leftOut.Add(c.Position);
            return graves;
        }

        /// <summary>A wild beast of prey prowling near the dead (not hunting mad, not tame), the nearest first.</summary>
        public static Pawn Prowler(Map map, List<IntVec3> places)
        {
            if (map == null || places.NullOrEmpty()) return null;
            return map.mapPawns.AllPawnsSpawned.Where(p => p.RaceProps?.Animal == true && p.RaceProps.predator && p.Faction == null && !p.Dead && !p.Downed && !p.InMentalState
                                                           && !p.Position.Fogged(map) && places.Any(c => p.Position.InHorDistOf(c, OwnHappeningsMath.GraveWatchReach)))
                .OrderBy(p => places.Min(c => p.Position.DistanceToSquared(c))).FirstOrDefault();
        }

        /// <summary>The cell beside a grave on the side the beast is on, where a cat can sit facing it.</summary>
        public static IntVec3 SeatToward(Map map, IntVec3 grave, IntVec3 toward)
        {
            if (map == null || !grave.IsValid) return IntVec3.Invalid;
            foreach (var c in GenAdj.CellsAdjacent8Way(new TargetInfo(grave, map)).OrderBy(c => c.DistanceToSquared(toward)))
                if (c.InBounds(map) && c.Standable(map))
                    return c;
            return IntVec3.Invalid;
        }

        private static void GraveWatchLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Mog");
            if (g == null || Resting(b, OwnHappening.MogGraveWatch, now)) return;
            var graves = Graves(map, out var leftOut);
            if (graves.Count == 0 && leftOut.Count == 0) return;
            var beast = Prowler(map, graves.Concat(leftOut).ToList());
            if (beast == null) return;
            bool nearLeftOut = leftOut.Any(c => beast.Position.InHorDistOf(c, OwnHappeningsMath.GraveWatchReach));
            var place = (nearLeftOut ? leftOut : graves).OrderBy(c => c.DistanceToSquared(beast.Position)).First();
            var seat = SeatToward(map, place, beast.Position);
            bool cat = seat.IsValid && (OwnHappenings.ColonyCat(map, seat) != null || OwnHappenings.StrayCatKind() != null);
            var t = OwnHappeningsMath.GraveWatchTrigger(!nearLeftOut, nearLeftOut, cat);
            if (!OwnHappenings.Calls(b, OwnHappening.MogGraveWatch, t, g, map, now)) return;
            BeginGraveWatch(b, map, beast, place, now);
        }

        /// <summary>A cat (the colony's, else a stray in from the edge) walks out to sit on the grave facing the beast.</summary>
        public static bool BeginGraveWatch(OwnHappeningsBook b, Map map, Pawn beast, IntVec3 place, int now)
        {
            var s = b?.land8;
            if (s == null || beast == null || !beast.Spawned || !place.IsValid || s.catStage != 0) return false;
            var seat = SeatToward(map, place, beast.Position);
            if (!seat.IsValid) return false;
            var cat = OwnHappenings.ColonyCat(map, seat);
            bool stray = cat == null;
            cat ??= OwnHappenings.StrayCat(map, seat);
            if (cat == null) return false;
            OwnHappenings.Lead(cat, seat, GenDate.TicksPerHour * OwnHappeningsMath.GraveWatchHours);
            s.catMap = map;
            s.cat = cat;
            s.beast = beast;
            s.beastLabel = beast.KindLabel;
            s.catAt = seat;
            s.catStage = 1;
            s.catUntil = now + GenDate.TicksPerHour * OwnHappeningsMath.GraveWatchHours;
            s.catStray = stray;
            OwnHappenings.Came(b, OwnHappening.MogGraveWatch, now);
            b.Due(now + 120);
            return true;
        }

        private static void GraveWatchStep(OwnHappeningsBook b, int now)
        {
            var s = b.land8;
            var map = s.catMap;
            var g = G("Mog");
            if (map == null || !map.IsPlayerHome || s.cat == null || s.cat.Dead || !s.cat.Spawned || s.cat.Map != map)
            {
                CatDone(s);
                return;
            }
            if (s.catStage == 1)
            {
                if (!s.cat.Position.InHorDistOf(s.catAt, 1.5f))
                {
                    if (now > s.catUntil)
                    {
                        CatDone(s);
                        return;
                    }
                    if (s.cat.CurJobDef != JobDefOf.Goto) OwnHappenings.Lead(s.cat, s.catAt, GenDate.TicksPerHour);
                    b.Due(now + 120);
                    return;
                }
                // There: it sits on the grave facing the beast, and the beast turns and goes off the land.
                OwnHappenings.Lead(s.cat, s.catAt, GenDate.TicksPerHour * 4);
                OwnHappenings.Glow(map, s.catAt, Gold, 6, 0.8f, 0.4f, "Mog");
                var beast = s.beast;
                if (beast == null || beast.Dead || !beast.Spawned || beast.Map != map || beast.Faction != null || beast.InMentalState)
                {
                    CatDone(s);
                    return;
                }
                try
                {
                    beast.jobs?.EndCurrentJob(JobCondition.InterruptForced);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: the cat on the graves, the beast", e);
                }
                if (beast.mindState != null) beast.mindState.exitMapAfterTick = now;
                s.catStage = 2;
                s.catUntil = now + GenDate.TicksPerHour * 4;
                GraveWatchSeen(b, g, map, s);
                b.Due(now + 600);
                return;
            }
            // Sat there into the small hours; then it goes about its business, a stray back off the land.
            if (now >= s.catUntil)
            {
                CatDone(s);
                return;
            }
            if (!s.cat.Position.InHorDistOf(s.catAt, 2f)) OwnHappenings.Lead(s.cat, s.catAt, GenDate.TicksPerHour);
            b.Due(now + 1200);
        }

        /// <summary>The card, and who saw it: one of the colony awake within sight says so at once, else the first to come by.</summary>
        private static void GraveWatchSeen(OwnHappeningsBook b, God g, Map map, R8GLandState s)
        {
            if (g == null) return;
            string beast = s.beastLabel ?? "";
            OwnHappenings.CardOf(g, map, null, "CC_GodR8_GraveWatch_Title", "CC_GodR8_GraveWatch_TitleNamed", Card("GraveWatch", beast.Named("BEAST"), Homes.Name(map).Named("HOME")),
                new LookTargets(s.cat), LetterDefOf.NeutralEvent);
            var seer = OwnHappenings.Seer(map, s.catAt, 30f);
            if (seer != null && OwnHappenings.Ours(seer))
            {
                OwnHappenings.Say(seer, "r8gravewatch", g, null, beast.Named("WHAT"));
                OwnHappenings.Saw(g, map, s.catAt, GodActKind.Blessing, seer, "CC_GodR8_Saw_GraveWatch", beast.Named("BEAST"));
            }
            else OwnHappenings.Found(b, map, s.catAt, "r8gravewatch", g, beast, GodActKind.Blessing, "CC_GodR8_Saw_GraveWatch", "BEAST", beast);
        }

        private static void CatDone(R8GLandState s)
        {
            if (s.catStray && s.cat != null && !s.cat.Dead) OwnHappenings.SendOff(s.cat, GenDate.TicksPerHour);
            s.catStage = 0;
            s.cat = null;
            s.beast = null;
            s.catMap = null;
            s.catAt = IntVec3.Invalid;
            s.catUntil = -1;
        }

        // ================= R8G-3. Hush: the snow banked up =================

        /// <summary>The coldest of the colony caught out of doors with the game's hypothermia, free of the player's hands; null with none.</summary>
        public static Pawn CaughtOut(Map map) =>
            map?.mapPawns.FreeColonistsSpawned.Where(p => OwnHappenings.Ours(p) && !OwnHappenings.Held(p) && !p.Position.Roofed(map) && HediffDefOf.Hypothermia != null
                                                       && p.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Hypothermia) != null)
                .OrderByDescending(p => p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Hypothermia).Severity).FirstOrDefault();

        private static void WindbreakLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Hush");
            float temp = map.mapTemperature.OutdoorTemp;
            if (g == null || temp > OwnHappeningsMath.WindbreakCold || Resting(b, OwnHappening.HushWindbreak, now)) return;
            var p = CaughtOut(map);
            if (p == null) return;
            float sev = p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Hypothermia).Severity;
            var t = OwnHappeningsMath.WindbreakTrigger(temp, sev, true, Holds(p, g) || Flavor.HumanAge(p) >= 60f);
            if (!OwnHappenings.Calls(b, OwnHappening.HushWindbreak, t, g, map, now)) return;
            Windbreak(b, g, map, p, now);
        }

        /// <summary>
        /// The snow banks up in a half ring round them on the open side (away from the colony, where the wind comes over the land),
        /// and the cold in them eases; they stop in its lee a moment and say so.
        /// </summary>
        public static bool Windbreak(OwnHappeningsBook b, God g, Map map, Pawn p, int now)
        {
            if (p == null || !p.Spawned || p.Map != map) return false;
            var mid = OwnHappenings.Middle(map);
            var dir = (p.Position - mid).ToVector3();
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = new Vector3(0f, 0f, 1f);
            dir.Normalize();
            int laid = 0;
            foreach (var c in GenRadial.RadialCellsAround(p.Position, 2.5f, false))
            {
                if (!c.InBounds(map) || c.Roofed(map) || c.GetEdifice(map) != null) continue;
                var off = (c - p.Position).ToVector3();
                off.y = 0f;
                if (off.magnitude < 1.5f || Vector3.Dot(off.normalized, dir) < 0.3f) continue;
                map.snowGrid.AddDepth(c, OwnHappeningsMath.WindbreakSnow);
                if (QWGodFx.SnowPuff(map, c.ToVector3Shifted()) == 0) FleckMaker.ThrowAirPuffUp(c.ToVector3Shifted(), map);
                if (++laid >= OwnHappeningsMath.WindbreakCells) break;
            }
            var cold = p.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Hypothermia);
            if (cold != null) cold.Severity = OwnHappeningsMath.WindbreakSeverity(cold.Severity);
            OwnHappenings.Glow(map, p.Position, White, 6, 1.2f, 0.4f, "Hush");
            OwnHappenings.Stand(p, (p.Position + IntVec3.FromVector3(dir * 2f)).ClampInsideMap(map), 400);
            OwnHappenings.Came(b, OwnHappening.HushWindbreak, now);
            OwnHappenings.Say(p, "r8windbreak", g);
            OwnHappenings.CardOf(g, map, null, "CC_GodR8_Windbreak_Title", "CC_GodR8_Windbreak_TitleNamed", Card("Windbreak", p.Named("PAWN"), Homes.Name(map).Named("HOME")),
                new LookTargets(p), LetterDefOf.PositiveEvent);
            OwnHappenings.Saw(g, map, p.Position, GodActKind.Blessing, p, "CC_GodR8_Saw_Windbreak");
            return true;
        }

        // ================= R8G-4. Hollin: the clean ground =================

        private static bool Polluting(Map map) => ModsConfig.BiotechActive && map?.pollutionGrid != null && map.pollutionGrid.TotalPollutionPercent > 0f;

        private static List<IntVec3> PoisonedAround(Map map, IntVec3 at) =>
            GenRadial.RadialCellsAround(at, OwnHappeningsMath.CleanReach, true).Where(c => c.InBounds(map) && map.pollutionGrid.IsPolluted(c)).ToList();

        /// <summary>The living tree near the colony with the most poisoned ground round it, and how much; null with none.</summary>
        public static Plant PoisonedTree(Map map, out int poisoned)
        {
            poisoned = 0;
            if (!Polluting(map)) return null;
            var mid = OwnHappenings.Middle(map);
            Plant best = null;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
            {
                if (!(t is Plant p) || !p.Spawned || p.def.plant == null || !p.def.plant.IsTree || p.Growth < 0.5f || p.Blighted || !p.Position.InHorDistOf(mid, 60f) || p.Position.Fogged(map))
                    continue;
                int n = PoisonedAround(map, p.Position).Count;
                if (n <= poisoned) continue;
                poisoned = n;
                best = p;
            }
            return best;
        }

        private static bool Growing(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Spring || s == Season.Summer || s == Season.PermanentSummer;
        }

        private static void CleanGroundLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Hollin");
            if (g == null || !Polluting(map) || !Growing(map) || Resting(b, OwnHappening.HollinCleanGround, now)) return;
            var tree = PoisonedTree(map, out int n);
            var t = OwnHappeningsMath.CleanGroundTrigger(true, true, tree == null ? 0 : n, Holders(map, g));
            if (tree == null || !OwnHappenings.Calls(b, OwnHappening.HollinCleanGround, t, g, map, now)) return;
            CleanGround(b, g, map, tree, now);
        }

        /// <summary>The poisoned ground round the tree clean again (the game's pollution taken off it), grass coming up on some; the first to see it says so.</summary>
        public static bool CleanGround(OwnHappeningsBook b, God g, Map map, Plant tree, int now)
        {
            if (tree == null || !tree.Spawned || !Polluting(map)) return false;
            var cells = PoisonedAround(map, tree.Position).OrderBy(c => c.DistanceToSquared(tree.Position)).ToList();
            cells = cells.Take(OwnHappeningsMath.CleanCells(cells.Count)).ToList();
            if (cells.Count == 0) return false;
            var grass = LandPlants.Pick(map, LandPlants.Grass) ?? DefDatabase<ThingDef>.GetNamedSilentFail("Plant_Grass");
            int i = 0;
            foreach (var c in cells)
            {
                map.pollutionGrid.SetPolluted(c, false);
                if (i++ % OwnHappeningsMath.CleanGrassEvery != 0 || grass == null) continue;
                if (c.GetPlant(map) != null || c.GetEdifice(map) != null || c.GetFirstItem(map) != null || !grass.CanEverPlantAt(c, map)) continue;
                var plant = (Plant)ThingMaker.MakeThing(grass);
                plant.Growth = Rand.Range(0.15f, 0.35f);
                GenSpawn.Spawn(plant, c, map);
            }
            OwnHappenings.Glow(map, tree.Position, Green, 8, 2f, 0.45f, "Hollin");
            OwnHappenings.Came(b, OwnHappening.HollinCleanGround, now);
            string what = tree.def.label, place = StorytellerEvents.Direction(map, tree.Position);
            OwnHappenings.CardOf(g, map, null, "CC_GodR8_CleanGround_Title", "CC_GodR8_CleanGround_TitleNamed",
                Card("CleanGround", what.Named("TREE"), place.Named("PLACE"), Homes.Name(map).Named("HOME")), new LookTargets(tree), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, tree.Position, "r8cleanground", g, what, GodActKind.Blessing, "CC_GodR8_Saw_CleanGround", "TREE", what);
            return true;
        }

        // ================= R8G-5. Ducat: the lost caravan =================

        /// <summary>Open ground out past the colony (not its home ground), dry and empty, where the sand could have covered something; Invalid with none.</summary>
        public static IntVec3 SandSpot(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            var mid = OwnHappenings.Middle(map);
            foreach (var c in GenRadial.RadialCellsAround(mid, OwnHappeningsMath.CaravanFar, true).InRandomOrder())
            {
                if (!c.InBounds(map) || c.DistanceTo(mid) < OwnHappeningsMath.CaravanNear || c.Fogged(map) || c.Roofed(map) || map.areaManager.Home[c] || !c.Standable(map)) continue;
                var t = c.GetTerrain(map);
                if (t == null || t.IsWater || t.layerable || c.GetFirstItem(map) != null || c.GetEdifice(map) != null || c.GetFirstPawn(map) != null) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>The goods in a caravan's packs by the age of a far people (0 tribal to 3 spacer), the game's own by name.</summary>
        public static string[] PackGoods(int age)
        {
            switch (age)
            {
                case 0: return new[] { "Pemmican", "MedicineHerbal", "Silver" };
                case 1: return new[] { "Cloth", "MedicineHerbal", "Silver" };
                case 2: return new[] { "MedicineIndustrial", "ComponentIndustrial", "Chocolate" };
                default: return new[] { "MedicineIndustrial", "ComponentIndustrial", "Silver" };
            }
        }

        /// <summary>The age of a people out in the world other than the colony's own, picked at random (the colony's own age with none).</summary>
        private static int FarAge()
        {
            var f = Find.FactionManager?.AllFactionsVisible.Where(x => x != null && !x.IsPlayer && !x.Hidden && !x.defeated && x.def.humanlikeFaction).RandomElementWithFallback();
            var tech = f?.def?.techLevel ?? Avail.EffectiveTech;
            return tech <= TechLevel.Neolithic ? 0 : tech <= TechLevel.Medieval ? 1 : tech <= TechLevel.Industrial ? 2 : 3;
        }

        private static void LostCaravanLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Ducat");
            if (g == null || OwnHappenings.Raining(map) || Resting(b, OwnHappening.DucatLostCaravan, now)) return;
            float wind = map.windManager?.WindSpeed ?? 0f;
            bool desert = Lands.Of(map).Contains("desert");
            int dry = OwnHappenings.DryRun(map);
            if (OwnHappeningsMath.LostCaravanTrigger(desert, dry, wind, true) == GodPaceMath.Trigger.None) return;
            var at = SandSpot(map);
            var t = OwnHappeningsMath.LostCaravanTrigger(desert, dry, wind, at.IsValid);
            if (!OwnHappenings.Calls(b, OwnHappening.DucatLostCaravan, t, g, map, now)) return;
            LostCaravan(b, g, map, at, now);
        }

        /// <summary>A caravan's packs, lost long ago, lie uncovered on the ground: the goods of a far people's age; the first to see it says so.</summary>
        public static bool LostCaravan(OwnHappeningsBook b, God g, Map map, IntVec3 at, int now)
        {
            if (map == null || !at.IsValid) return false;
            var defs = PackGoods(FarAge()).Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).Where(d => d != null).ToList();
            if (defs.Count == 0) return false;
            var labels = new List<string>();
            foreach (var d in defs)
            {
                int n = OwnHappeningsMath.CaravanCount(d.BaseMarketValue, defs.Count, d.stackLimit);
                if (n <= 0) continue;
                var thing = ThingMaker.MakeThing(d);
                thing.stackCount = n;
                if (GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near)) labels.Add(d.label);
            }
            if (labels.Count == 0) return false;
            // The sand blowing off the packs: Quiet Wonders' dust (sandier on sand), the game's own puffs where it is off.
            if (!QWSweep.Dust(map, at, 1.4f))
                for (int i = 0; i < 6; i++) FleckMaker.ThrowDustPuff(at.ToVector3Shifted() + new Vector3(Rand.Range(-1f, 1f), 0f, Rand.Range(-1f, 1f)), map, 1.2f);
            OwnHappenings.Glow(map, at, Sand, 5, 1f, 0.4f, "Ducat");
            OwnHappenings.Came(b, OwnHappening.DucatLostCaravan, now);
            string goods = labels.ToCommaList(true), place = StorytellerEvents.Direction(map, at);
            OwnHappenings.CardOf(g, map, null, "CC_GodR8_LostCaravan_Title", "CC_GodR8_LostCaravan_TitleNamed",
                Card("LostCaravan", goods.Named("GOODS"), place.Named("PLACE"), Homes.Name(map).Named("HOME")), new LookTargets(new TargetInfo(at, map)), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, at, "r8lostcaravan", g, goods, GodActKind.Blessing, "CC_GodR8_Saw_LostCaravan", "PLACE", place);
            return true;
        }
    }
}
