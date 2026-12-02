using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// What the content round 9's six happenings of the gods share (docs/content-round-9-world.md, R9W-G1 to R9W-G6): the one
    /// door their chance goes through, who of the colony holds a god, a god's place, and the fires at the colony's edge. Each
    /// comes only for a reason of its god's own on the map (a deed in its domain: young trees planted, a dry spell, a hard cold
    /// night, a fire beaten at the colony's edge, a birth in the herd, work at the forge late), only where someone of the colony
    /// holds that god, more strongly by its place or by two who hold it, on the gods' pace with a low base chance.
    /// </summary>
    public static class R9GGods
    {
        /// <summary>
        /// The chance one of the six comes this hour, for the reason found (its trigger, OwnHappeningsMath.*Trigger): the gods'
        /// pace through the frame's own door (OwnHappenings.Calls: free of its gap, its ramp, its god acting at this home and drawn
        /// nearer, and as much as the god wants to: GodWill, inside OwnHappenings.Due). Every one of the six asks here.
        /// </summary>
        public static bool Calls(OwnHappeningsBook b, OwnHappening h, GodPaceMath.Trigger t, God g, Map map, int now) =>
            OwnHappenings.Calls(b, h, t, g, map, now);

        /// <summary>Those of the colony who hold this god (at least leaning toward it, not in dread of it).</summary>
        public static int Holders(Map map, God g) =>
            g == null || map == null ? 0 : map.mapPawns.FreeColonistsSpawned.Count(p => OwnHappenings.Ours(p) && !Worship.Scoffer(p) && Holds(p, g));

        public static bool Holds(Pawn p, God g) => p != null && g != null && PawnGods.HoldOf(p, g) >= PawnGodsMath.LeansFrom && !PawnGods.Dreads(p, g);

        /// <summary>The god has a place of its own on this map (a shrine, an altar, a sacred tree: GodPlaces).</summary>
        public static bool Place(Map map, God g) => g != null && map != null && GodPlaces.PlacesOf(map, g) > 0;

        /// <summary>The game's fires burning on or near the colony's home ground (outdoors), and the one nearest its middle.</summary>
        public static int FiresNear(Map map, out Thing nearest)
        {
            nearest = null;
            if (map == null || ThingDefOf.Fire == null) return 0;
            var mid = OwnHappenings.Middle(map);
            var home = map.areaManager.Home;
            int n = 0;
            float best = float.MaxValue;
            foreach (var f in map.listerThings.ThingsOfDef(ThingDefOf.Fire))
            {
                // A fire far out on the land is no fire at the colony; enough counted is enough (a wildfire has hundreds).
                if (!f.Spawned || f.Position.Roofed(map) || !f.Position.InHorDistOf(mid, 80f)) continue;
                if (n >= OwnHappeningsMath.FireRainFrom * 4) break;
                bool near = home[f.Position] || GenRadial.RadialCellsAround(f.Position, OwnHappeningsMath.FireRainNear, true).Any(c => c.InBounds(map) && home[c]);
                if (!near) continue;
                n++;
                float d = f.Position.DistanceToSquared(mid);
                if (d < best)
                {
                    best = d;
                    nearest = f;
                }
            }
            return n;
        }
    }

    /// <summary>
    /// The content round 9's three happenings of the gods on the land (R9W-G1 to R9W-G3), each its own god's, in the frame of the
    /// gods' own happenings (OwnHappenings.cs; looked at in the second seven's hour, OwnSeven.cs):
    /// <list type="bullet">
    /// <item>Helios, the saplings taken: at a clear sunrise in the growing season the young trees the colony planted are found
    /// taller, as if a season had gone by for them.</item>
    /// <item>Murmur, the spring on the hillside: in a dry spell a spring rises at dawn on open ground past the colony, a few cells
    /// of clear shallow water.</item>
    /// <item>Tamiu, the stray cat on the doorstep: after a hard cold night a cat is found sitting at one of the colony's doors, and
    /// stays: it is the colony's now.</item>
    /// </list>
    /// The gods stay unseen: a card's title names the god only where the colony knows it was that god (Gods.CardName), its
    /// words never do; what people say is their own guess (the frame's pool, with a doubter's word); the colony's book keeps it
    /// in its witness's words. None of them hurts anyone. Nothing is saved but when each last came (the frame's).
    /// </summary>
    public static class R9GLand
    {
        private static God G(string key) => OwnHappenings.God(key);

        private static readonly Color SunGold = new Color(1f, 0.88f, 0.5f), WaterBlue = new Color(0.6f, 0.78f, 0.95f), Gold = new Color(1f, 0.85f, 0.45f);

        private static string Card(string what, params NamedArgument[] args) => TextVariants.Vary("CC_GodR9_" + what + "_Text").Translate(args).Resolve();

        /// <summary>The gods' hour at a home (the second seven's, OwnSeven.cs): each of the three looked at in its own hours, in a quiet hour.</summary>
        internal static void Hourly(OwnHappeningsBook b, Map map, int now)
        {
            if (b == null || map == null || !OwnHappenings.Quiet(map)) return;
            int hour = OwnHappenings.Hour(map);
            if (hour >= OwnHappeningsMath.SaplingsFrom && hour <= OwnHappeningsMath.SaplingsTo) OwnHappenings.Safe("the saplings taken", () => SaplingsLook(b, map, now));
            if (hour >= OwnHappeningsMath.SpringFrom && hour <= OwnHappeningsMath.SpringTo) OwnHappenings.Safe("the spring on the hillside", () => SpringLook(b, map, now));
            if (hour >= OwnHappeningsMath.StrayFrom && hour <= OwnHappeningsMath.StrayTo) OwnHappenings.Safe("the stray cat on the doorstep", () => StrayCatLook(b, map, now));
        }

        /// <summary>Within its gap since it last came: nothing is looked for on the map at all (the pace would refuse it anyway).</summary>
        private static bool Resting(OwnHappeningsBook b, OwnHappening h, int now) => !OwnHappeningsMath.Free(h, OwnHappenings.DaysSince(b, h, now));

        private static bool HighGround(Map map)
        {
            var l = Lands.Of(map);
            return l.Contains("hills") || l.Contains("mountains");
        }

        // ================= R9W-G1. Helios: the saplings taken =================

        /// <summary>The young trees the colony planted by hand (sown, still young, living), near its middle, the youngest first.</summary>
        public static List<Plant> Planted(Map map)
        {
            var list = new List<Plant>();
            if (map == null) return list;
            var mid = OwnHappenings.Middle(map);
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
                if (t is Plant p && p.Spawned && p.def.plant != null && p.def.plant.IsTree && p.sown && !p.Blighted && p.Growth < OwnHappeningsMath.SaplingYoung
                    && p.Position.InHorDistOf(mid, 60f) && !p.Position.Fogged(map))
                    list.Add(p);
            return list.OrderBy(p => p.Growth).ToList();
        }

        /// <summary>A tree stands on ground the colony felled that is still coming back (the living land's record: a felled patch).</summary>
        public static bool OnFelled(Map map, IEnumerable<Plant> trees)
        {
            var b = LandBook.Of(map);
            if (b == null) return false;
            var felled = b.Patches.Where(x => x != null && x.cause == LandCause.Felled).ToList();
            return felled.Count > 0 && trees.Any(t => felled.Any(x => t.Position.x >= x.x0 && t.Position.x <= x.x1 && t.Position.z >= x.z0 && t.Position.z <= x.z1));
        }

        /// <summary>A clear sunrise in the growing season: spring or summer, no rain falling.</summary>
        private static bool ClearGrowingDawn(Map map)
        {
            var s = GenLocalDate.Season(map);
            return (s == Season.Spring || s == Season.Summer || s == Season.PermanentSummer) && !OwnHappenings.Raining(map);
        }

        private static void SaplingsLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Helios");
            if (g == null || !ClearGrowingDawn(map) || Resting(b, OwnHappening.HeliosSaplings, now)) return;
            var trees = Planted(map);
            var t = OwnHappeningsMath.SaplingsTrigger(true, trees.Count, R9GGods.Holders(map, g), OnFelled(map, trees), R9GGods.Place(map, g));
            if (!R9GGods.Calls(b, OwnHappening.HeliosSaplings, t, g, map, now)) return;
            Saplings(b, g, map, now);
        }

        /// <summary>The young trees the colony planted are found taller at sunrise (a season's growth each, up to a dozen); the first to see it says so.</summary>
        public static bool Saplings(OwnHappeningsBook b, God g, Map map, int now)
        {
            var trees = Planted(map).Take(OwnHappeningsMath.SaplingsMost).ToList();
            if (trees.Count == 0) return false;
            foreach (var p in trees)
            {
                p.Growth = OwnHappeningsMath.SaplingGrown(p.Growth);
                p.DirtyMapMesh(map);
                OwnHappenings.Glow(map, p.Position, SunGold, 3, 0.6f, 0.3f, "Helios");
            }
            OwnHappenings.Came(b, OwnHappening.HeliosSaplings, now);
            string what = trees[0].def.label;
            OwnHappenings.CardOf(g, map, null, "CC_GodR9_Saplings_Title", "CC_GodR9_Saplings_TitleNamed",
                Card("Saplings", what.Named("TREE"), trees.Count.Named("COUNT"), Homes.Name(map).Named("HOME")), new LookTargets(trees.Cast<Thing>()), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, trees[0].Position, "r9saplings", g, what, GodActKind.Blessing, "CC_GodR9_Saw_Saplings", "TREE", what);
            return true;
        }

        // ================= R9W-G2. Murmur: the spring on the hillside =================

        /// <summary>A cell the spring can rise on: natural open ground out past the colony's home, dry, empty, not under a roof.</summary>
        private static bool SpringGround(Map map, IntVec3 c)
        {
            if (!c.InBounds(map) || c.Fogged(map) || c.Roofed(map) || map.areaManager.Home[c] || !c.Standable(map)) return false;
            var t = c.GetTerrain(map);
            if (t == null || t.IsWater || t.layerable || t.passability == Traversability.Impassable) return false;
            return c.GetEdifice(map) == null && c.GetFirstItem(map) == null && c.GetFirstPawn(map) == null && map.zoneManager.ZoneAt(c) == null
                   && !(c.GetPlant(map) is Plant p && (p.def.plant.IsTree || p.sown));
        }

        /// <summary>
        /// Where a spring could rise: on high ground at the foot of a rock face out past the colony (springs come out of hills),
        /// else open ground the same way; Invalid with none.
        /// </summary>
        public static IntVec3 SpringSpot(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            var mid = OwnHappenings.Middle(map);
            IntVec3 open = IntVec3.Invalid;
            foreach (var c in GenRadial.RadialCellsAround(mid, OwnHappeningsMath.SpringFar, true).InRandomOrder())
            {
                if (c.DistanceTo(mid) < OwnHappeningsMath.SpringNear || !SpringGround(map, c)) continue;
                bool byRock = GenAdj.CardinalDirections.Any(d => (c + d).InBounds(map) && (c + d).GetEdifice(map)?.def?.building?.isNaturalRock == true);
                if (byRock) return c;
                if (!open.IsValid) open = c;
            }
            return open;
        }

        private static void SpringLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Murmur");
            if (g == null || OwnHappenings.Raining(map) || Resting(b, OwnHappening.MurmurSpring, now)) return;
            int dry = OwnHappenings.DryRun(map);
            if (dry < OwnHappeningsMath.SpringDryDays) return;
            var at = SpringSpot(map);
            var t = OwnHappeningsMath.SpringTrigger(dry, R9GGods.Holders(map, g), at.IsValid, HighGround(map), R9GGods.Place(map, g));
            if (!R9GGods.Calls(b, OwnHappening.MurmurSpring, t, g, map, now)) return;
            Spring(b, g, map, at, now);
        }

        /// <summary>A spring rises at dawn: a few cells of clear shallow water where the ground was dry, bubbling up; the first to see it says so.</summary>
        public static bool Spring(OwnHappeningsBook b, God g, Map map, IntVec3 at, int now)
        {
            var water = TerrainDefOf.WaterShallow;
            if (map == null || !at.IsValid || water == null) return false;
            var cells = new List<IntVec3> { at };
            int want = Rand.RangeInclusive(OwnHappeningsMath.SpringCellsMin, OwnHappeningsMath.SpringCellsMax);
            foreach (var c in GenAdj.CellsAdjacent8Way(new TargetInfo(at, map)).InRandomOrder())
            {
                if (cells.Count >= want) break;
                if (SpringGround(map, c)) cells.Add(c);
            }
            foreach (var c in cells)
            {
                try
                {
                    c.GetPlant(map)?.Destroy();
                    map.terrainGrid.SetTerrain(c, water);
                    map.snowGrid.SetDepth(c, 0f);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: the spring on the hillside", e);
                    return false;
                }
                if (QWGodFx.WaterSigns(map, c.ToVector3Shifted(), 3, 0.5f) == 0) FleckMaker.WaterSplash(c.ToVector3Shifted(), map, 1f, 2f);
            }
            QuietWondersFx.Play(map, "QW_MarshBubble", at);
            OwnHappenings.Glow(map, at, WaterBlue, 5, 1f, 0.35f, "Murmur");
            OwnHappenings.Came(b, OwnHappening.MurmurSpring, now);
            string place = StorytellerEvents.Direction(map, at);
            OwnHappenings.CardOf(g, map, null, "CC_GodR9_Spring_Title", "CC_GodR9_Spring_TitleNamed",
                Card("Spring", place.Named("PLACE"), OwnHappenings.DryRun(map).Named("DAYS"), Homes.Name(map).Named("HOME")), new LookTargets(new TargetInfo(at, map)), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, at, "r9spring", g, place, GodActKind.Blessing, "CC_GodR9_Saw_Spring", "PLACE", place);
            return true;
        }

        // ================= R9W-G3. Tamiu: the stray cat on the doorstep =================

        /// <summary>The outside cell of one of the colony's doors to the open (a cell beside it under the sky), the nearest the middle first; Invalid with none.</summary>
        public static IntVec3 Doorstep(Map map)
        {
            if (map == null) return IntVec3.Invalid;
            var mid = OwnHappenings.Middle(map);
            foreach (var d in map.listerBuildings.allBuildingsColonist.OfType<Building_Door>().Where(d => d.Spawned).OrderBy(d => d.Position.DistanceToSquared(mid)))
                foreach (var c in GenAdj.CellsAdjacentCardinal(d))
                    if (c.InBounds(map) && !c.Roofed(map) && c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map) == null && c.GetEdifice(map) == null)
                        return c;
            return IntVec3.Invalid;
        }

        private static void StrayCatLook(OwnHappeningsBook b, Map map, int now)
        {
            var g = G("Mog");
            if (g == null || Resting(b, OwnHappening.MogStrayCat, now) || OwnHappenings.StrayCatKind() == null) return;
            float temp = map.mapTemperature.OutdoorTemp;
            if (temp > OwnHappeningsMath.StrayCold) return;
            var at = Doorstep(map);
            var t = OwnHappeningsMath.StrayCatTrigger(temp, at.IsValid, MogsWays.Cats(map, true).Count, R9GGods.Holders(map, g), R9GGods.Place(map, g));
            if (!R9GGods.Calls(b, OwnHappening.MogStrayCat, t, g, map, now)) return;
            StrayCat(b, g, map, at, now);
        }

        /// <summary>
        /// A house cat (any loaded: OwnHappenings.StrayCatKind) is found sitting on the doorstep at dawn after the hard cold night,
        /// and stays: it is the colony's now,
        /// a gold light about it; the first to see it says so.
        /// </summary>
        public static bool StrayCat(OwnHappeningsBook b, God g, Map map, IntVec3 at, int now)
        {
            var kind = OwnHappenings.StrayCatKind();
            if (map == null || !at.IsValid || kind == null) return false;
            Pawn cat;
            try
            {
                cat = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true));
                cat = (Pawn)GenSpawn.Spawn(cat, at, map);
                if (cat.Faction != Faction.OfPlayer) cat.SetFaction(Faction.OfPlayer);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: the stray cat on the doorstep", e);
                return false;
            }
            if (QWGodFx.SnowSparkle(map, at.ToVector3Shifted(), 4, 0.8f) == 0) FleckMaker.ThrowAirPuffUp(at.ToVector3Shifted(), map);
            OwnHappenings.Glow(map, at, Gold, 4, 0.6f, 0.3f, "Mog");
            OwnHappenings.Came(b, OwnHappening.MogStrayCat, now);
            string what = cat.KindLabel;
            OwnHappenings.CardOf(g, map, null, "CC_GodR9_StrayCat_Title", "CC_GodR9_StrayCat_TitleNamed",
                Card("StrayCat", Homes.Name(map).Named("HOME")), new LookTargets(cat), LetterDefOf.PositiveEvent);
            OwnHappenings.Found(b, map, at, "r9straycat", g, what, GodActKind.Blessing, "CC_GodR9_Saw_StrayCat");
            return true;
        }
    }
}
