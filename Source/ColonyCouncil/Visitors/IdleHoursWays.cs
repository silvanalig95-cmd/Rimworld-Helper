using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class VisitorWaysDefOf
    {
        public static ThoughtDef Rimfolk_VisitorLookedIn;
        public static ThoughtDef Rimfolk_VisitorTookInterest;

        static VisitorWaysDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(VisitorWaysDefOf));
        }
    }

    /// <summary>
    /// Each people's own ways at the colony (content round B1, proposal 1, the player's go of 6 December 2026): a visitor of
    /// one of Rimfolk's peoples spends some of their idle hours at the colony's own things their calling knows, where the
    /// colony has them. The Wheel's people look over worn furniture and benches for what wants mending; the Signal Line's
    /// stand at the comms console, a radio or a mast (at dusk, with none, they watch the hills for the next tower's lamp);
    /// the Deepwell Union's at a drill or a face of rock; the Lattice's beside the colony's mechanoids; the Hollow Fleet's
    /// watch the clear night sky, and by day stand by a shuttle or a ship part; the Sunken Vault's keep under a roof against
    /// a wall; the Last Republic's read the notices on the colony's blackboard; the order's hospitaller looks in on a
    /// colonist in a sickbed, the bell-keeper stands at the colony's graves, the Mossborn by its biggest tree. And the things
    /// of their calling they carry are laid out and seen to (IdleDoing.Kit). The colonist in the sickbed, or a mechanoid's
    /// overseer, takes it kindly when the visitor is liked (a short good thought); a colonist of the calling's own skill,
    /// free and near, may come over to talk shop (the outsiders' talk on work). Nothing is done to the colony's things.
    /// </summary>
    public static partial class IdleHours
    {
        /// <summary>Radios and masts of the player's mods and of Rimfolk's own (docs/player-mods, active), beside the game's comms console.</summary>
        private static readonly HashSet<string> SignalDefs = new HashSet<string>
        {
            "Radio_Industrial", "Radio_Spacer", "GR_CommsTable", "Rimfolk_SignalTower", "Rimfolk_RelayMast", "Rimfolk_PplR8_LineTower"
        };

        /// <summary>Notices the colony keeps: Biotech's blackboard.</summary>
        private static readonly HashSet<string> NoticeDefs = new HashSet<string> { "Blackboard" };

        /// <summary>A shuttle or a ship's part: Royalty's shuttle, Odyssey's passenger shuttle and grav engine, the game's ship parts.</summary>
        private static bool ShipThing(ThingDef d) =>
            d != null && (d.defName == "Shuttle" || d.defName == "PassengerShuttle" || d.defName == "GravEngine" || d.defName == "ShuttleEngine"
                          || d.defName.StartsWith("Ship_", StringComparison.Ordinal));

        /// <summary>Furniture or a bench the Wheel's people would look over: a seat, a bed, a table, a workbench, a shelf.</summary>
        private static bool MendThing(Building b)
        {
            var d = b?.def;
            if (d?.building == null || !d.useHitPoints || b.MaxHitPoints <= 0) return false;
            return d.building.isSittable || d.IsBed || d.IsTable || d.IsWorkTable || d.thingClass == typeof(Building_Storage) || typeof(Building_Storage).IsAssignableFrom(d.thingClass);
        }

        /// <summary>The place for their calling's ways now, if the colony has the thing near them (fills the Look's ways fields).</summary>
        private static void WaysPlace(Look l)
        {
            var f = l.facts;
            if (f == null || f.calling == null || l.indoors || IdleHoursMath.NotFor(IdleDoing.Ways, f) != null) return;
            var kind = IdleHoursMath.WaysOf(f.calling, f.hour);
            if (kind == WaysKind.None) return;
            try
            {
                if (!TryWays(l, kind) && kind == WaysKind.Signal && (IdleHoursMath.Evening(f.hour) || IdleHoursMath.StarHour(f.hour)) && f.clearSky && !f.rain)
                    TryWays(l, WaysKind.Lamp);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' ways: " + kind, e);
                l.waysCell = IntVec3.Invalid;
            }
        }

        private static bool TryWays(Look l, WaysKind kind)
        {
            var map = l.map;
            var p = l.p;
            IntVec3 stand = IntVec3.Invalid, face = IntVec3.Invalid;
            Thing thing = null;
            Pawn who = null;
            switch (kind)
            {
                case WaysKind.Mending:
                {
                    var worn = map.listerBuildings.allBuildingsColonist.Where(b => b.Position.InHorDistOf(l.focus, l.reach + 2f) && MendThing(b)
                                                                                    && IdleHoursMath.WornForWays(b.HitPoints, b.MaxHitPoints) && PlaceOk(l, b) && !ColonyHas(map, b, IntVec3.Invalid));
                    foreach (var b in Spread(l, worn, b => b.Position, 4))
                    {
                        stand = NextTo(l, b);
                        if (!stand.IsValid) continue;
                        thing = b;
                        // A bed's owner is the one whose thing it is.
                        who = (b as Building_Bed)?.OwnersForReading?.FirstOrDefault(o => o != null && o.IsColonist);
                        break;
                    }
                    break;
                }
                case WaysKind.Signal:
                case WaysKind.Notices:
                case WaysKind.Ship:
                {
                    var things = map.listerBuildings.allBuildingsColonist.Where(b => b.Position.InHorDistOf(l.focus, l.reach + 2f)
                        && (kind == WaysKind.Signal ? b is Building_CommsConsole || SignalDefs.Contains(b.def.defName)
                            : kind == WaysKind.Notices ? NoticeDefs.Contains(b.def.defName) : ShipThing(b.def))
                        && PlaceOk(l, b) && !ColonyHas(map, b, IntVec3.Invalid));
                    foreach (var b in Spread(l, things, b => b.Position, 3))
                    {
                        stand = b.def.hasInteractionCell && StandOk(l, b.InteractionCell, false, true) ? b.InteractionCell : NextTo(l, b);
                        if (!stand.IsValid) continue;
                        thing = b;
                        break;
                    }
                    break;
                }
                case WaysKind.Rock:
                {
                    // The colony's drill first; else a face of the land's own rock near them.
                    foreach (var b in map.listerBuildings.allBuildingsColonist.Where(b => b.TryGetComp<CompDeepDrill>() != null && b.Position.InHorDistOf(l.focus, l.reach + 2f)
                                                                                          && PlaceOk(l, b) && !ColonyHas(map, b, IntVec3.Invalid)).Take(3))
                    {
                        stand = NextTo(l, b);
                        if (!stand.IsValid) continue;
                        thing = b;
                        break;
                    }
                    if (thing == null) RockFace(l, out stand, out thing);
                    break;
                }
                case WaysKind.Machines:
                {
                    foreach (var m in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(m => m?.RaceProps != null && m.RaceProps.IsMechanoid && !m.Downed && !m.Dead
                                                                                                    && m.Position.InHorDistOf(l.focus, l.reach + 2f) && Near(l, m.Position, 2f) && !KeepOut.KeptFrom(p, m.Position))
                                 .OrderBy(m => m.Position.DistanceToSquared(p.Position)).Take(3))
                    {
                        stand = NextTo(l, m);
                        if (!stand.IsValid) continue;
                        thing = m;
                        try
                        {
                            who = m.GetOverseer();
                        }
                        catch
                        {
                            who = null;
                        }
                        break;
                    }
                    break;
                }
                case WaysKind.Sickbed:
                {
                    // A colonist laid up in a bed, who doesn't mind the visitor: the hospitaller stands at the bedside a while.
                    foreach (var c in map.mapPawns.FreeColonistsSpawned.Where(c => c.InBed() && Harm.Sickbed(c) && c.Position.InHorDistOf(l.focus, l.reach + 4f)
                                                                                    && (c.relations?.OpinionOf(p) ?? 0) >= 0).Take(3))
                    {
                        stand = Bedside(l, c);
                        if (!stand.IsValid) continue;
                        thing = c;
                        who = c;
                        break;
                    }
                    break;
                }
                case WaysKind.Graves:
                {
                    var graves = map.listerThings.ThingsInGroup(ThingRequestGroup.Grave).OfType<Building_Grave>()
                        .Where(g => g.HasCorpse && g.Faction == Faction.OfPlayer && PlaceOk(l, g, 2f));
                    foreach (var g in Spread(l, graves, g => g.Position, 3))
                    {
                        stand = NextTo(l, g);
                        if (!stand.IsValid) continue;
                        thing = g;
                        break;
                    }
                    break;
                }
                case WaysKind.Tree:
                {
                    Plant best = null;
                    int looked = 0;
                    foreach (var c in GenRadial.RadialCellsAround(l.focus, Math.Min(l.reach, 20f), true))
                    {
                        if (++looked > 1300) break;
                        if (!c.InBounds(map)) continue;
                        var plant = c.GetPlant(map);
                        if (plant?.def?.plant == null || !plant.def.plant.IsTree || plant.LifeStage != PlantLifeStage.Mature || plant.IsBurning()) continue;
                        if (best == null || plant.def.plant.visualSizeRange.max > best.def.plant.visualSizeRange.max) best = plant;
                    }
                    if (best != null)
                    {
                        stand = NextTo(l, best);
                        if (stand.IsValid) thing = best;
                    }
                    break;
                }
                case WaysKind.Walls:
                    stand = WallCell(l, out face);
                    break;
                case WaysKind.Sky:
                    if (!l.facts.clearSky || l.facts.rain) return false;
                    stand = OpenSkyCell(l, false, out face);
                    break;
                case WaysKind.Lamp:
                    stand = OpenSkyCell(l, true, out face);
                    break;
            }
            if (!stand.IsValid) return false;
            l.waysKind = kind;
            l.waysCell = stand;
            l.waysThing = thing;
            l.waysFace = thing != null ? thing.Position : face.IsValid ? face : stand + p.Rotation.FacingCell;
            l.waysWho = who;
            return true;
        }

        /// <summary>A face of the land's own rock near them, and the cell before it to stand on (the Deepwell Union's look at the seam).</summary>
        private static void RockFace(Look l, out IntVec3 stand, out Thing rock)
        {
            stand = IntVec3.Invalid;
            rock = null;
            var map = l.map;
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(l.focus, Math.Min(l.reach, 18f), true))
            {
                if (++looked > 1000) return;
                if (!c.InBounds(map)) continue;
                var e = c.GetEdifice(map);
                if (e?.def?.building == null || !e.def.building.isNaturalRock || c.Fogged(map)) continue;
                foreach (var n in GenAdj.CardinalDirections.Select(dir => c + dir))
                    if (n.InBounds(map) && StandOk(l, n, false))
                    {
                        stand = n;
                        rock = e;
                        return;
                    }
            }
        }

        /// <summary>A cell at the side of the bed someone lies in, inside a sickroom or a bedroom too (the hospitaller's call).</summary>
        private static IntVec3 Bedside(Look l, Pawn patient)
        {
            var map = l.map;
            var bed = RestUtility.CurrentBed(patient);
            if (bed == null) return IntVec3.Invalid;
            foreach (var c in GenAdj.CellsAdjacent8Way(bed).InRandomOrder())
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map) || bed.OccupiedRect().Contains(c)) continue;
                if (c.GetEdifice(map) is Building_Door || c.GetFirstPawn(map) != null || KeepOut.KeptFrom(l.p, c) || ColonyHas(map, null, c)) continue;
                if (l.p.CanReach(c, PathEndMode.OnCell, Danger.Some)) return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>Under a roof against a wall, near them (the Sunken Vault's people), and the room's side to face.</summary>
        private static IntVec3 WallCell(Look l, out IntVec3 face)
        {
            face = IntVec3.Invalid;
            var map = l.map;
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(l.p.Position, Math.Min(12f, l.reach + 4f), true))
            {
                if (++looked > 200) break;
                if (!c.InBounds(map) || !c.Roofed(map) || !StandOk(l, c, false)) continue;
                foreach (var dir in GenAdj.CardinalDirections)
                {
                    var w = c + dir;
                    if (!w.InBounds(map)) continue;
                    var e = w.GetEdifice(map);
                    if (e == null || e is Building_Door || e.def.passability != Traversability.Impassable || e.def.Fillage != FillCategory.Full) continue;
                    face = (c - dir).ClampInsideMap(map);
                    return c;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>
        /// A cell under the open sky near them, to watch from: the night sky (the Hollow Fleet's), or out at the edge of their
        /// reach looking away over the land for a tower's lamp (the Signal Line's at dusk, with no console or mast at the colony).
        /// </summary>
        private static IntVec3 OpenSkyCell(Look l, bool outward, out IntVec3 face)
        {
            face = IntVec3.Invalid;
            var map = l.map;
            int looked = 0;
            var cells = outward
                ? GenRadial.RadialCellsAround(l.focus, Math.Min(l.reach, 12f), true).Where(c => c.DistanceTo(l.focus) >= Math.Min(l.reach, 12f) * 0.6f).InRandomOrder()
                : GenRadial.RadialCellsAround(l.p.Position, Math.Min(10f, l.reach + 2f), true);
            foreach (var c in cells)
            {
                if (++looked > 160) break;
                if (!c.InBounds(map) || c.Roofed(map) || !StandOk(l, c, false)) continue;
                var away = c - l.focus;
                face = outward && away != IntVec3.Zero ? (c + away).ClampInsideMap(map) : (c + IntVec3.North).ClampInsideMap(map);
                return c;
            }
            return IntVec3.Invalid;
        }

        private static Job WaysJob(Look l)
        {
            if (!l.waysCell.IsValid || IdleDefOf.Rimfolk_IdleWays == null) return null;
            var job = JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleWays, l.waysCell, l.waysThing != null ? (LocalTargetInfo)l.waysThing : l.waysFace);
            job.count = (int)l.waysKind;
            if (l.waysWho != null) job.targetC = l.waysWho;
            return job;
        }

        /// <summary>The things of their calling laid out where they rest, a seat or their spot.</summary>
        private static Job KitJob(Look l)
        {
            if (IdleDefOf.Rimfolk_IdleKit == null) return null;
            var cell = RestCell(l, out var face);
            return cell.IsValid ? JobMaker.MakeJob(IdleDefOf.Rimfolk_IdleKit, cell, face) : null;
        }

        // ---------------- As the stint begins ----------------

        /// <summary>Who hears their word at the colony's thing: the one in the sickbed, else one of the colony's people beside them.</summary>
        public static Pawn WaysListener(Pawn x, Job job)
        {
            if (job?.targetC.Thing is Pawn c && c.IsColonist && c.Spawned && c.Awake() && c.Position.InHorDistOf(x.Position, 3f)) return c;
            return Together.Company(x);
        }

        /// <summary>
        /// Their calling's ways or kit begun (the job's Begin): the colonist in the sickbed or a mechanoid's overseer takes it
        /// kindly when they like the visitor or their people are on good terms with the colony; now and then a colonist of the
        /// calling's skill, free and near, comes over to talk shop.
        /// </summary>
        public static void WaysBegun(Pawn x, IdleDoing d, Job job)
        {
            try
            {
                if (d == IdleDoing.Ways && job?.targetC.Thing is Pawn c && c.IsColonist && !c.Dead)
                {
                    var kind = (WaysKind)Math.Max(0, job.count);
                    int goodwill = x.Faction != null && !x.Faction.IsPlayer && x.Faction.HasGoodwill ? x.Faction.PlayerGoodwill : 0;
                    int opinion = c.relations?.OpinionOf(x) ?? 0;
                    // together: the one in the sickbed beside them, a mechanoid's overseer by it, a bed's owner near it.
                    bool there = kind == WaysKind.Sickbed || c.Spawned && c.Map == x.Map && c.Position.InHorDistOf(x.Position, 12f);
                    if (there && IdleHoursMath.TakenKindly(opinion, goodwill))
                        CouncilGameComponent.GiveThought(c, kind == WaysKind.Sickbed ? VisitorWaysDefOf.Rimfolk_VisitorLookedIn : VisitorWaysDefOf.Rimfolk_VisitorTookInterest, x);
                }
                if (Rand.Chance(IdleHoursMath.ShopTalkChance)) TalkShop(x);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors' ways begun", e);
            }
        }

        /// <summary>A colonist of the visitor's calling's own skill, free and near, walks over to talk about the work (the outsiders' talk, on work).</summary>
        private static void TalkShop(Pawn x)
        {
            string calling = Peoples.CallingOf(x.Faction);
            if (calling == null || !PeopleEvents10Math.Arts.TryGetValue(calling, out var art) || art.skill == null) return;
            var skill = DefDatabase<SkillDef>.GetNamedSilentFail(art.skill);
            if (skill == null || x.Map == null) return;
            foreach (var c in x.Map.mapPawns.FreeColonistsSpawned.Where(c => c.Position.InHorDistOf(x.Position, 25f)).OrderBy(c => c.Position.DistanceToSquared(x.Position)).Take(6))
            {
                var s = c.skills?.GetSkill(skill);
                if (s == null || s.TotallyDisabled || !IdleHoursMath.TalksShop(s.Level, s.passion != Passion.None)) continue;
                if (OutsiderTalk.ComeOver(c, x, "work")) return;
            }
        }
    }
}
