using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>One piece of a group held to be moved: the building, how it stood when picked, and what holds it.</summary>
    public class GroupPiece
    {
        public Building thing;
        /// <summary>Where and how it stood when the group was picked up.</summary>
        public GroupMoveMath.Piece at;
        /// <summary>The piece it stands on or hangs on, when that is in the group too; null for one standing on its own.</summary>
        public GroupPiece host;
        /// <summary>Selected by the player; otherwise it came along with its host, and goes only with it.</summary>
        public bool picked;
        /// <summary>Hung on a wall (the game's wall attachments, or a mod's): taken down before its wall goes and hung again after.</summary>
        public bool hangs;
        /// <summary>Something hung on this piece that can't come along: the piece stays, or the game would take it down with the wall.</summary>
        public Thing heldBy;
    }

    /// <summary>Where one piece would go with the group put down at a cell, and whether it fits there.</summary>
    public class GroupTarget
    {
        public GroupPiece piece;
        public IntVec3 cell;
        public Rot4 rot;
        /// <summary>It would stand exactly where it stands now: nothing to order.</summary>
        public bool unmoved;
        public bool fits = true;
        /// <summary>Why it doesn't fit, as part of a sentence ("a granite wall is in the way").</summary>
        public string why;
    }

    /// <summary>The group put down at one cell and turn: every piece's place and whether it fits.</summary>
    public class GroupPlan
    {
        public IntVec3 at;
        public int quarters;
        public List<GroupTarget> targets = new List<GroupTarget>();

        public int Fit => targets.Count(t => t.fits);
        public int WontFit => targets.Count(t => !t.fits);
        /// <summary>Pieces that fit and would actually move.</summary>
        public int Moving => targets.Count(t => t.fits && !t.unmoved);
    }

    /// <summary>
    /// Moving a group of things together (the player, 3 December 2026: the table, its eight chairs and the pots on it, picked
    /// up as one and set down elsewhere "one-on-one", turned as a whole, with the game's own reinstall orders). What the
    /// group is, where each piece would go and whether it fits by the game's own placing check, and the orders for what
    /// fits. The pure rules (turning, offsets, the words) are in <see cref="GroupMoveMath"/>; the button, the held group and
    /// its ghosts in <see cref="Designator_MoveTogether"/>; what waits for what in <see cref="GroupMoves"/>; the game hooks in
    /// Building/GroupMovePatches.cs.
    ///
    /// A piece may land where another piece of the group still stands (the group set down one cell over). Those cells count
    /// as free, and the game's builders, finding the old piece in the way, would deconstruct it
    /// (GenConstruct.HandleBlockingThingJob, and 1.6's WorkGiver_DeconstructForBlueprint): the hooks give them an uninstall
    /// instead, so it is packed and carried to its own new place, never taken apart. Without both hooks in place, the
    /// group's own cells count as taken, so nothing is ordered onto a piece that still stands.
    ///
    /// Something hung on a wall is taken down first (the game's uninstall order), the wall is moved once nothing hangs on
    /// it, and the thing is hung again once the wall stands at its new place: the game takes down whatever hangs on a wall
    /// that goes.
    /// </summary>
    public static class GroupMove
    {
        /// <summary>The game's own rule for its Reinstall button: a building of the colony's that can be packed up (MinifyEverything widens this), not marked to be taken apart.</summary>
        public static bool CanMove(Thing t)
        {
            if (!(t is Building b) || !b.Spawned || b.Map == null || b.Faction != Faction.OfPlayer || b.def == null || !b.def.Minifiable) return false;
            return b.Map.designationManager.DesignationOn(b, DesignationDefOf.Deconstruct) == null;
        }

        /// <summary>
        /// Builders may set a group's piece down where another of its pieces still stands only while both of the hooks that
        /// turn their deconstructing into an uninstall are in place.
        /// </summary>
        public static bool SafeOverOwn =>
            !GroupMoveGuard.Broken && RimfolkPatches.Applied.Contains(nameof(Patch_GroupMoveUninstallBlocker))
            && RimfolkPatches.Applied.Contains(nameof(Patch_GroupMoveUninstallForBlueprint));

        // ---------------- The group ----------------

        /// <summary>
        /// The group from what is selected: every building the colony can move, and what stands on or hangs on them that can
        /// be moved too, even if not selected.
        /// </summary>
        public static List<GroupPiece> Pick(IList<object> selected, Map map)
        {
            var pieces = new List<GroupPiece>();
            var byThing = new Dictionary<Thing, GroupPiece>();
            if (selected == null || map == null) return pieces;
            GroupPiece Add(Building b, bool picked)
            {
                var p = new GroupPiece { thing = b, picked = picked, at = PieceOf(b) };
                pieces.Add(p);
                byThing[b] = p;
                return p;
            }
            foreach (var o in selected)
                if (o is Building b && b.Map == map && !byThing.ContainsKey(b) && CanMove(b))
                    Add(b, true);
            // What stands on or hangs on them comes along; looked at for what came along too (a pot on a table on a dais).
            for (int i = 0; i < pieces.Count && i < 500; i++)
            {
                var host = pieces[i];
                foreach (var (rider, hangs) in Riders(host.thing, map))
                {
                    if (byThing.TryGetValue(rider, out var known))
                    {
                        // Selected itself, and hung on a wall that moves too: it must come off first all the same.
                        if (hangs && known.host == null && known != host)
                        {
                            known.host = host;
                            known.hangs = true;
                        }
                        continue;
                    }
                    if (!CanMove(rider))
                    {
                        if (hangs) host.heldBy ??= rider;
                        continue;
                    }
                    var p = Add(rider, false);
                    p.host = host;
                    p.hangs = hangs;
                }
            }
            return pieces;
        }

        public static GroupMoveMath.Piece PieceOf(Building b) =>
            new GroupMoveMath.Piece(b.Position.x, b.Position.z, b.def.size.x, b.def.size.z, b.Rotation.AsInt, b.def.rotatable);

        /// <summary>
        /// What stands on a building or hangs on it: a building above the floor that is not itself an edifice and lies wholly
        /// on its cells (a pot on a table; not a conduit, a pipe or a rug), and what is hung on it as a wall (the game's own
        /// attachments, GenConstruct.GetAttachedBuildings, and anything hung that faces it from a cell beside it).
        /// </summary>
        public static List<(Building b, bool hangs)> Riders(Building host, Map map)
        {
            var list = new List<(Building, bool)>();
            if (host == null || map == null || !host.Spawned) return list;
            var rect = host.OccupiedRect();
            var seen = new HashSet<Thing> { host };
            foreach (var c in rect)
            {
                if (!c.InBounds(map)) continue;
                foreach (var t in c.GetThingList(map))
                    if (t is Building b && !seen.Contains(b) && StandsOn(b, rect))
                    {
                        seen.Add(b);
                        list.Add((b, Hangs(b.def)));
                    }
            }
            List<Thing> attached = null;
            try
            {
                attached = GenConstruct.GetAttachedBuildings(host);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together: what hangs on a wall", e);
            }
            if (attached != null)
                foreach (var t in attached)
                    if (t is Building b && b.Spawned && !seen.Contains(b))
                    {
                        seen.Add(b);
                        list.Add((b, true));
                    }
            foreach (var c in rect.AdjacentCellsCardinal)
            {
                if (!c.InBounds(map)) continue;
                foreach (var t in c.GetThingList(map))
                    if (t is Building b && !seen.Contains(b) && Hangs(b.def) && rect.Contains(c + b.Rotation.FacingCell))
                    {
                        seen.Add(b);
                        list.Add((b, true));
                    }
            }
            return list;
        }

        /// <summary>A building that stands on another's cells: above the floor, not an edifice, wholly within them.</summary>
        private static bool StandsOn(Building b, CellRect host)
        {
            if (b.def.IsEdifice() || b.def.altitudeLayer <= AltitudeLayer.FloorEmplacement) return false;
            foreach (var c in b.OccupiedRect())
                if (!host.Contains(c)) return false;
            return true;
        }

        /// <summary>Hung on a wall: the game's own attachments (building.isAttachment), or a mod's placeworker that hangs it on one.</summary>
        public static bool Hangs(ThingDef d)
        {
            if (d?.building == null) return false;
            if (WallLights.IsAttached(d)) return true;
            if (d.placeWorkers != null)
                foreach (var t in d.placeWorkers)
                    if (t != null && (t.Name.IndexOf("OnWall", StringComparison.OrdinalIgnoreCase) >= 0 || t.Name.IndexOf("WallMounted", StringComparison.OrdinalIgnoreCase) >= 0))
                        return true;
            return false;
        }

        private static bool WallWorker(PlaceWorker pw)
        {
            if (pw == null) return false;
            if (pw is Placeworker_AttachedToWall) return true;
            string n = pw.GetType().Name;
            return n.IndexOf("AttachedToWall", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("OnWall", StringComparison.OrdinalIgnoreCase) >= 0
                   || n.IndexOf("WallMounted", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ---------------- Where it would go, and whether it fits ----------------

        /// <summary>
        /// The group put down with its middle (<paramref name="midX"/>, <paramref name="midZ"/>) on <paramref name="at"/>,
        /// turned by <paramref name="quarters"/>: each piece's place, and whether it fits by the game's own placing check for
        /// a reinstall. The group's own cells count as free; a piece that doesn't fit stays where it is, and the others are
        /// looked at again without its cells, until nothing changes.
        /// </summary>
        public static GroupPlan Plan(List<GroupPiece> pieces, int midX, int midZ, IntVec3 at, int quarters, Map map)
        {
            var plan = new GroupPlan { at = at, quarters = GroupMoveMath.Norm(quarters) };
            if (pieces == null || map == null) return plan;
            var byPiece = new Dictionary<GroupPiece, GroupTarget>();
            foreach (var p in pieces)
            {
                if (p.thing == null || p.thing.Destroyed || !p.thing.Spawned || p.thing.Map != map) continue;
                var s = GroupMoveMath.Place(p.at, midX, midZ, at.x, at.z, quarters);
                var t = new GroupTarget { piece = p, cell = new IntVec3(s.x, 0, s.z), rot = new Rot4(s.rot), unmoved = GroupMoveMath.Unmoved(p.at, s) };
                plan.targets.Add(t);
                byPiece[p] = t;
            }
            var moving = new HashSet<Thing>(plan.targets.Select(t => (Thing)t.piece.thing));
            for (int round = 0; round < 8; round++)
            {
                bool changed = false;
                foreach (var t in plan.targets)
                {
                    if (!t.fits) continue;
                    var p = t.piece;
                    string why = null;
                    try
                    {
                        if (p.host != null && (!p.picked || p.hangs) && !(byPiece.TryGetValue(p.host, out var h) && h.fits))
                            why = p.picked ? null : "CC_GroupMove_Why_WithHost".Translate(Definite(p.host.thing)).Resolve();
                        if (why == null && p.heldBy != null) why = "CC_GroupMove_Why_HeldBy".Translate(Definite(p.heldBy)).Resolve();
                        if (why == null && !t.unmoved)
                        {
                            GroupTarget hostT = p.hangs && p.host != null && byPiece.TryGetValue(p.host, out var ht) && ht.fits && !ht.unmoved ? ht : null;
                            why = Check(p, t, hostT, moving, map);
                        }
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("moving together: whether a piece fits", e);
                        why = "CC_GroupMove_Why_Cannot".Translate().Resolve();
                    }
                    if (why == null) continue;
                    t.fits = false;
                    t.why = why;
                    moving.Remove(p.thing);
                    changed = true;
                }
                // A wall moves only with everything hung on it: the game takes down whatever hangs on a wall that goes.
                foreach (var t in plan.targets)
                {
                    if (!t.fits || t.unmoved) continue;
                    var stuck = plan.targets.FirstOrDefault(r => !r.fits && r.piece.hangs && r.piece.host == t.piece);
                    if (stuck == null) continue;
                    t.fits = false;
                    t.why = "CC_GroupMove_Why_HeldBy".Translate(Definite(stuck.piece.thing)).Resolve();
                    moving.Remove(t.piece.thing);
                    changed = true;
                }
                // Two of the group's own pieces never on one cell (a piece that can't turn keeps its own footprint), save one
                // standing on the other as it does now; the later one stays.
                for (int i = 0; i < plan.targets.Count; i++)
                {
                    var a = plan.targets[i];
                    if (!a.fits) continue;
                    var ra = GenAdj.OccupiedRect(a.cell, a.rot, a.piece.thing.def.size);
                    for (int j = i + 1; j < plan.targets.Count; j++)
                    {
                        var c = plan.targets[j];
                        if (!c.fits || c.unmoved && a.unmoved || OnTop(a.piece, c.piece) || OnTop(c.piece, a.piece)) continue;
                        if (!ra.Overlaps(GenAdj.OccupiedRect(c.cell, c.rot, c.piece.thing.def.size))) continue;
                        var later = c.unmoved ? a : c;
                        later.fits = false;
                        later.why = "CC_GroupMove_Why_Crowded".Translate().Resolve();
                        moving.Remove(later.piece.thing);
                        changed = true;
                        if (later == a) break;
                    }
                }
                if (!changed) break;
            }
            return plan;
        }

        /// <summary>One piece stands on the other (a pot on a table), not hung on it.</summary>
        private static bool OnTop(GroupPiece rider, GroupPiece host) => rider.host == host && !rider.hangs;

        /// <summary>
        /// Whether one piece fits at its place, null if it does, else why not: the game's own check for a reinstall
        /// (GenConstruct.CanPlaceBlueprintAt), with the piece itself and the group's other moving pieces and their old orders
        /// treated as gone. Where the group's own pieces lie under the new place, or a hung thing's wall is still to come,
        /// the game's checks are gone through one by one with them left out, as the game's own check may not leave them out.
        /// </summary>
        private static string Check(GroupPiece p, GroupTarget t, GroupTarget hostT, HashSet<Thing> moving, Map map)
        {
            var b = p.thing;
            var def = b.def;
            bool safe = SafeOverOwn;
            bool Own(Thing x) =>
                x != null && x != b && ((safe && moving.Contains(x)) || (x is Blueprint_Install bi && OrderFor(bi, moving)));
            var r = GenConstruct.CanPlaceBlueprintAt_NewTemp(def, t.cell, t.rot, map, false, b, b, b.Stuff, false, false, false, Own);
            if (r.Accepted) return null;
            var rect = GenAdj.OccupiedRect(t.cell, t.rot, def.size);
            // Nothing of the group's near (under it, or close enough for a work spot): the game's own answer stands.
            if (hostT == null && !AnyOwn(rect.ExpandedBy(3), map, Own)) return Why(r, b, rect, map, Own);
            return OneByOne(b, t, hostT, rect, map, Own);
        }

        /// <summary>An old reinstall order of one of the group's moving pieces: it is called off when the group is put down.</summary>
        private static bool OrderFor(Blueprint_Install bi, HashSet<Thing> moving)
        {
            try
            {
                var who = bi.MiniToInstallOrBuildingToReinstall;
                return who != null && (moving.Contains(who) || moving.Contains(who.GetInnerIfMinified()));
            }
            catch
            {
                return false;
            }
        }

        private static bool AnyOwn(CellRect rect, Map map, Predicate<Thing> own)
        {
            foreach (var c in rect)
            {
                if (!c.InBounds(map)) continue;
                foreach (var x in c.GetThingList(map))
                    if (own(x)) return true;
            }
            return false;
        }

        /// <summary>The game's placing checks one by one, with the group's own pieces left out and a hung thing's wall taken as standing at its new place.</summary>
        private static string OneByOne(Building b, GroupTarget t, GroupTarget hostT, CellRect rect, Map map, Predicate<Thing> own)
        {
            var def = b.def;
            var stuff = b.Stuff;
            foreach (var c in rect)
                if (!c.InBounds(map) || c.InNoBuildEdgeArea(map)) return "CC_GroupMove_Why_Edge".Translate().Resolve();
            if (t.cell.Fogged(map)) return "CC_GroupMove_Why_Fog".Translate().Resolve();
            foreach (var c in rect)
                foreach (var x in c.GetThingList(map))
                {
                    if (x == b || own(x)) continue;
                    if (x.Position == t.cell && x.Rotation == t.rot && (x.def == def || x.def.entityDefToBuild == def)) return "CC_GroupMove_Why_Same".Translate().Resolve();
                    if (!GenConstruct.CanPlaceBlueprintOver(def, x.def, stuff, x.Stuff)) return InTheWay(x);
                }
            if (!GenConstruct.CanBuildOnTerrain(def, t.cell, map, t.rot, b, stuff)) return "CC_GroupMove_Why_Ground".Translate().Resolve();
            if (def.hasInteractionCell)
            {
                var ir = GenConstruct.InteractionCellStandable(def, t.cell, t.rot, map, b);
                if (!ir.Accepted && !OwnOn(ThingUtility.InteractionCellWhenAt(def, t.cell, t.rot, map), map, own)) return Reason(ir);
            }
            var nr = GenConstruct.NotBlockingAnyInteractionCells(def, t.cell, t.rot, map, b);
            if (!nr.Accepted && BlocksAnothersSpot(rect, b, map, own)) return Reason(nr);
            if (def.PlaceWorkers != null)
                foreach (var pw in def.PlaceWorkers)
                {
                    if (hostT != null && WallWorker(pw)) continue;
                    var pr = pw.AllowsPlacing(def, t.cell, t.rot, map, b, b);
                    if (!pr.Accepted) return Reason(pr);
                }
            if (hostT != null)
            {
                var wall = GenAdj.OccupiedRect(hostT.cell, hostT.rot, hostT.piece.thing.def.size);
                if (!wall.Contains(t.cell + t.rot.FacingCell) && !wall.Contains(t.cell)) return "CC_GroupMove_Why_NoWall".Translate().Resolve();
            }
            return null;
        }

        private static bool OwnOn(IntVec3 c, Map map, Predicate<Thing> own)
        {
            if (!c.InBounds(map)) return false;
            foreach (var x in c.GetThingList(map))
                if (own(x)) return true;
            return false;
        }

        /// <summary>Another building's work spot, not one of the group's, would be covered.</summary>
        private static bool BlocksAnothersSpot(CellRect rect, Building b, Map map, Predicate<Thing> own)
        {
            foreach (var c in rect.ExpandedBy(4))
            {
                if (!c.InBounds(map)) continue;
                foreach (var x in c.GetThingList(map))
                    if (x != b && x.def.hasInteractionCell && x.Spawned && !own(x) && x.Position == c && rect.Contains(x.InteractionCell)) return true;
            }
            return false;
        }

        /// <summary>Why the game's check said no, in a few words: what is in the way when something is, else the game's own reason.</summary>
        private static string Why(AcceptanceReport r, Building b, CellRect rect, Map map, Predicate<Thing> own)
        {
            foreach (var c in rect)
            {
                if (!c.InBounds(map)) continue;
                foreach (var x in c.GetThingList(map))
                    if (x != b && !own(x) && !GenConstruct.CanPlaceBlueprintOver(b.def, x.def, b.Stuff, x.Stuff)) return InTheWay(x);
            }
            return Reason(r);
        }

        private static string Reason(AcceptanceReport r)
        {
            string s = GroupMoveMath.Clause(r.Reason);
            return s.NullOrEmpty() ? "CC_GroupMove_Why_Cannot".Translate().Resolve() : s;
        }

        private static string InTheWay(Thing x)
        {
            string what = x is Blueprint || x is Frame
                ? "CC_GroupMove_Planned".Translate(x.def.entityDefToBuild?.label ?? x.def.label).Resolve()
                : x.LabelNoCount;
            return "CC_GroupMove_Why_InTheWay".Translate(Find.ActiveLanguageWorker.WithIndefiniteArticle(what)).Resolve();
        }

        public static string Definite(Thing x) => x == null ? "" : Find.ActiveLanguageWorker.WithDefiniteArticle(x.LabelShort);

        // ---------------- Putting it down ----------------

        /// <summary>
        /// The orders for every piece that fits: the game's own reinstall order (GenConstruct.PlaceBlueprintForReinstall),
        /// after calling off any it had; a hung thing taken down first and its wall waiting for it. Says what was ordered
        /// and what stays. Returns how many were ordered.
        /// </summary>
        public static int Carry(GroupPlan plan, Map map)
        {
            if (plan == null || map == null) return 0;
            var moves = GroupMoves.Of(map);
            var go = plan.targets.Where(t => t.fits && !t.unmoved && t.piece.thing != null && t.piece.thing.Spawned).ToList();
            var stay = plan.targets.Where(t => !t.fits).ToList();
            // A wall with something hung on it that moves along waits for it to be taken down.
            var walls = new HashSet<GroupPiece>(go.Where(t => t.piece.hangs && t.piece.host != null && go.Any(h => h.piece == t.piece.host)).Select(t => t.piece.host));
            // The old orders first, so that none of them stands where another piece is put down.
            foreach (var t in go)
                InstallBlueprintUtility.CancelBlueprintsFor(t.piece.thing);
            int ordered = 0;
            Thing first = null;
            foreach (var t in go)
            {
                var b = t.piece.thing;
                try
                {
                    bool hungOnMoving = t.piece.hangs && t.piece.host != null && walls.Contains(t.piece.host);
                    if (moves == null && (hungOnMoving || walls.Contains(t.piece)))
                    {
                        // Nothing to wait with: a wall and what hangs on it stay, as the game would take down what hangs.
                        t.fits = false;
                        t.why = "CC_GroupMove_Why_Cannot".Translate().Resolve();
                        stay.Add(t);
                        continue;
                    }
                    if (hungOnMoving)
                    {
                        var wall = go.First(h => h.piece == t.piece.host);
                        moves.TakeDown(b, t.piece.host.thing, t.cell, t.rot, wall.cell, wall.rot);
                        first ??= b;
                        ordered++;
                        continue;
                    }
                    if (walls.Contains(t.piece))
                    {
                        moves.WaitForHung(b, t.cell, t.rot);
                        first ??= b;
                        ordered++;
                        continue;
                    }
                    string why = Order(b, t.cell, t.rot, map);
                    if (why == null)
                    {
                        moves?.Ordered(b, t.cell, t.rot);
                        first ??= b;
                        ordered++;
                    }
                    else
                    {
                        t.fits = false;
                        t.why = why;
                        stay.Add(t);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("moving together: ordering a piece", e);
                    t.fits = false;
                    t.why = "CC_GroupMove_Why_Cannot".Translate().Resolve();
                    stay.Add(t);
                }
            }
            Tell(ordered, stay, first, map);
            return ordered;
        }

        /// <summary>
        /// The game's own reinstall order for one piece; null when placed, else why not. Nothing the order's placing would
        /// sweep away is ever there: should the game's spawning take away anything real under the new place, the piece stays.
        /// </summary>
        public static string Order(Building b, IntVec3 cell, Rot4 rot, Map map)
        {
            var bpDef = b.def.installBlueprintDef;
            if (bpDef == null) return "CC_GroupMove_Why_Cannot".Translate().Resolve();
            bool Real(Thing x)
            {
                if (x == b || x is Blueprint || x is Frame) return false;
                var cat = x.def.category;
                return cat == ThingCategory.Building || cat == ThingCategory.Item || cat == ThingCategory.Pawn || cat == ThingCategory.Plant;
            }
            if (GenSpawn.WouldWipeAnythingWith(cell, rot, bpDef, map, Real))
            {
                Thing lost = null;
                foreach (var c in GenAdj.OccupiedRect(cell, rot, b.def.size))
                    if (lost == null && c.InBounds(map))
                        lost = c.GetThingList(map).FirstOrDefault(x => Real(x) && GenSpawn.SpawningWipes(bpDef, x.def));
                return lost != null ? InTheWay(lost) : "CC_GroupMove_Why_Cannot".Translate().Resolve();
            }
            InstallBlueprintUtility.CancelBlueprintsFor(b);
            var dm = map.designationManager;
            // The reinstall order picks it up itself.
            var d = dm.DesignationOn(b, DesignationDefOf.Uninstall);
            if (d != null) dm.RemoveDesignation(d);
            if (GenConstruct.PlaceBlueprintForReinstall(b, cell, map, rot, Faction.OfPlayer) == null) return "CC_GroupMove_Why_Cannot".Translate().Resolve();
            FleckMaker.ThrowMetaPuffs(GenAdj.OccupiedRect(cell, rot, b.def.size), map);
            return null;
        }

        /// <summary>The message after a click: what was ordered, and what stays where it is and why.</summary>
        private static void Tell(int ordered, List<GroupTarget> stay, Thing one, Map map)
        {
            var reasons = stay.Select(t => t.why ?? "").ToList();
            string why = GroupMoveMath.Commonest(reasons, out _, out int others);
            if (others > 0) why = "CC_GroupMove_AndMore".Translate(why).Resolve();
            string what = ordered == 1 && one != null
                ? Definite(one)
                : GroupMoveMath.CountKey(ordered).Translate(ordered).Resolve();
            if (why.NullOrEmpty()) why = "CC_GroupMove_Why_Cannot".Translate().Resolve();
            string text = ordered == 0
                ? "CC_GroupMove_DoneNone".Translate(why).Resolve()
                : stay.Count > 0
                    ? GroupMoveMath.DoneKey(stay.Count).Translate(what, GroupMoveMath.StayKey(stay.Count).Translate(stay.Count).Resolve(), why).Resolve()
                    : GroupMoveMath.DoneKey(0).Translate(what).Resolve();
            var look = stay.Count > 0 ? new LookTargets(stay.Where(t => t.piece.thing != null && t.piece.thing.Spawned).Select(t => (Thing)t.piece.thing))
                : null;
            Messages.Message(text.CapitalizeFirst(), look, stay.Count > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, false);
        }

        /// <summary>
        /// Whether a building a builder would take apart to make room for an order must be kept whole: one of a group still
        /// to be moved, or anything with a reinstall order of its own (it is waiting to be moved; taking it apart would lose
        /// it). <paramref name="notNow"/>: a wall that still has something hung on it that moves with it, which must not be
        /// taken up at all yet.
        /// </summary>
        public static bool KeepWhole(Thing t, out bool notNow)
        {
            notNow = false;
            if (!(t is Building b) || !b.Spawned || b.Map == null || b.Faction != Faction.OfPlayer || !b.def.Minifiable) return false;
            // Marked by the player to be taken apart: that order stands.
            if (b.Map.designationManager.DesignationOn(b, DesignationDefOf.Deconstruct) != null) return false;
            var moves = GroupMoves.Of(b.Map);
            if (moves != null && moves.StillHung(b))
            {
                notNow = true;
                return true;
            }
            return (moves != null && moves.Has(b)) || InstallBlueprintUtility.ExistingBlueprintFor(b) != null;
        }
    }

    /// <summary>One piece of a group move still under way, as the map's <see cref="GroupMoves"/> keeps it.</summary>
    public class GroupMoveEntry : IExposable
    {
        public Thing thing;
        /// <summary>A hung thing: the wall it goes back on, and where that wall goes.</summary>
        public Thing wall;
        public IntVec3 wallCell;
        public Rot4 wallRot;
        public IntVec3 cell;
        public Rot4 rot;
        /// <summary>One of GroupMoveMath's stages.</summary>
        public int stage;
        public int tick;

        public void ExposeData()
        {
            Scribe_References.Look(ref thing, "thing");
            Scribe_References.Look(ref wall, "wall");
            Scribe_Values.Look(ref wallCell, "wallCell");
            Scribe_Values.Look(ref wallRot, "wallRot");
            Scribe_Values.Look(ref cell, "cell");
            Scribe_Values.Look(ref rot, "rot");
            Scribe_Values.Look(ref stage, "stage");
            Scribe_Values.Look(ref tick, "tick");
        }
    }

    /// <summary>
    /// A map's group moves under way: each piece ordered until it stands at its new place (so a builder who finds it in
    /// another's way packs it up instead of taking it apart), and what waits: a hung thing taken down first, its wall
    /// moved once nothing hangs on it, the thing hung again once the wall stands. Looked at in the furniture moves' pass
    /// (<see cref="Sched.RareRearrange"/>) while anything is under way; an entry is gone once done, called off, or after
    /// <see cref="GroupMoveMath.MaxDays"/> days.
    /// </summary>
    public class GroupMoves : MapComponent
    {
        public List<GroupMoveEntry> entries = new List<GroupMoveEntry>();

        public GroupMoves(Map map) : base(map)
        {
        }

        public static GroupMoves Of(Map map) => map?.GetComponent<GroupMoves>();

        public bool Has(Thing t)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].thing == t) return true;
            return false;
        }

        /// <summary>A wall that something moving with it still hangs on: it must not be taken up yet.</summary>
        public bool StillHung(Thing wall)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.wall == wall && e.stage == GroupMoveMath.StageTakeDown && e.thing != null && e.thing.Spawned) return true;
            }
            return false;
        }

        private GroupMoveEntry Entry(Thing t)
        {
            var e = entries.FirstOrDefault(x => x.thing == t);
            if (e == null)
            {
                e = new GroupMoveEntry { thing = t };
                entries.Add(e);
            }
            e.tick = Find.TickManager.TicksGame;
            return e;
        }

        public void Ordered(Thing t, IntVec3 cell, Rot4 rot)
        {
            var e = Entry(t);
            e.cell = cell;
            e.rot = rot;
            e.stage = GroupMoveMath.StageOrdered;
            e.wall = null;
        }

        public void WaitForHung(Thing t, IntVec3 cell, Rot4 rot)
        {
            var e = Entry(t);
            e.cell = cell;
            e.rot = rot;
            e.stage = GroupMoveMath.StageWallWaits;
            e.wall = null;
        }

        /// <summary>A hung thing to come off its wall first: the game's uninstall order, then hung again once the wall stands at its new place.</summary>
        public void TakeDown(Thing t, Thing wall, IntVec3 cell, Rot4 rot, IntVec3 wallCell, Rot4 wallRot)
        {
            var e = Entry(t);
            e.cell = cell;
            e.rot = rot;
            e.wall = wall;
            e.wallCell = wallCell;
            e.wallRot = wallRot;
            e.stage = GroupMoveMath.StageTakeDown;
            var dm = map.designationManager;
            if (dm.DesignationOn(t, DesignationDefOf.Uninstall) == null) dm.AddDesignation(new Designation(t, DesignationDefOf.Uninstall));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                entries ??= new List<GroupMoveEntry>();
                entries.RemoveAll(e => e == null || e.thing == null);
            }
        }

        public override void MapComponentTick()
        {
            if (entries.Count == 0 || !Sched.Every(Find.TickManager.TicksGame, Sched.RareTicks, Sched.RareRearrange)) return;
            using var clock = PassClock.Time(Pass.RareRearrange);
            Work();
        }

        /// <summary>One look over the moves under way: what has arrived is let go, what waited and can go now is ordered.</summary>
        public void Work()
        {
            try
            {
                int now = Find.TickManager.TicksGame;
                var dm = map.designationManager;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    if (i >= entries.Count) continue;
                    var e = entries[i];
                    var t = e.thing;
                    if (t == null || t.Destroyed)
                    {
                        entries.RemoveAt(i);
                        continue;
                    }
                    if (now - e.tick > GroupMoveMath.MaxDays * GenDate.TicksPerDay)
                    {
                        if (e.stage == GroupMoveMath.StageHangBack) Packed(e);
                        entries.RemoveAt(i);
                        continue;
                    }
                    switch (e.stage)
                    {
                        case GroupMoveMath.StageOrdered:
                        case GroupMoveMath.StageTakeDown:
                        {
                            // A hung thing whose uninstall order was called off stays, and so does its wall.
                            bool hasOrder = e.stage == GroupMoveMath.StageOrdered ? OrderOf(t) != null : dm.DesignationOn(t, DesignationDefOf.Uninstall) != null;
                            int next = GroupMoveMath.NextStage(e.stage, t.Spawned, Arrived(t, e.cell, e.rot), hasOrder);
                            if (next < 0) entries.RemoveAt(i);
                            else e.stage = next;
                            break;
                        }
                        case GroupMoveMath.StageWallWaits:
                            WallWaits(e, i);
                            break;
                        case GroupMoveMath.StageHangBack:
                            HangBack(e, i);
                            break;
                        default:
                            entries.RemoveAt(i);
                            break;
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together", e);
            }
        }

        private bool Arrived(Thing t, IntVec3 cell, Rot4 rot) => t.Spawned && t.Map == map && t.Position == cell && t.Rotation == rot;

        /// <summary>Its reinstall or install order, wherever it is now (standing, or packed).</summary>
        private static Blueprint_Install OrderOf(Thing t)
        {
            var bp = InstallBlueprintUtility.ExistingBlueprintFor(t);
            if (bp == null && t.ParentHolder is MinifiedThing m) bp = InstallBlueprintUtility.ExistingBlueprintFor(m);
            return bp;
        }

        /// <summary>A wall waiting for what hangs on it: moved once all of it is down, or left where it is if any of it stays.</summary>
        private void WallWaits(GroupMoveEntry e, int i)
        {
            var wall = e.thing;
            // Packed already: a builder took it up to make room for another piece of the group.
            var packed = !wall.Spawned ? wall.ParentHolder as MinifiedThing : null;
            if (!wall.Spawned && (packed == null || packed.Destroyed))
            {
                entries.RemoveAt(i);
                return;
            }
            if (wall.Spawned && wall.Map != map)
            {
                entries.RemoveAt(i);
                return;
            }
            bool waiting = false;
            foreach (var h in entries)
                if (h.wall == wall && h.stage == GroupMoveMath.StageTakeDown && h.thing != null && h.thing.Spawned) waiting = true;
            if (waiting) return;
            string why;
            if (packed != null)
            {
                // Its install order once it lies packed (or is being carried: wait for it to be set down).
                if (!packed.Spawned || packed.Map != map) return;
                var r = GenConstruct.CanPlaceBlueprintAt(wall.def, e.cell, e.rot, map, false, packed, wall, wall.Stuff);
                why = r.Accepted
                    ? GenConstruct.PlaceBlueprintForInstall(packed, e.cell, map, e.rot, Faction.OfPlayer) != null ? null : "CC_GroupMove_Why_Cannot".Translate().Resolve()
                    : GroupMoveMath.Clause(r.Reason) is string s && s.Length > 0 ? s : "CC_GroupMove_Why_Cannot".Translate().Resolve();
            }
            else
            {
                // Something still hangs on it that isn't being taken down (its order called off): the wall stays.
                Thing still = GroupMove.Riders((Building)wall, map).Where(r => r.hangs).Select(r => (Thing)r.b).FirstOrDefault();
                why = still != null ? "CC_GroupMove_Why_HeldBy".Translate(GroupMove.Definite(still)).Resolve() : Fits(wall, e.cell, e.rot);
                if (why == null) why = GroupMove.Order((Building)wall, e.cell, e.rot, map);
            }
            if (why == null)
            {
                e.stage = GroupMoveMath.StageOrdered;
                return;
            }
            entries.RemoveAt(i);
            var look = packed != null ? new LookTargets(packed) : new LookTargets(wall);
            ColonyCouncil.Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_GroupMove_Stays".Translate(GroupMove.Definite(wall), why).Resolve().CapitalizeFirst(),
                look, MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>Whether a piece fits now at its place, with the moves under way here counted as gone: null if it does.</summary>
        private string Fits(Thing t, IntVec3 cell, Rot4 rot)
        {
            bool Own(Thing x) => x != null && x != t && ((GroupMove.SafeOverOwn && Has(x)) || (x is Blueprint_Install bi && SafeOrderOf(bi) == t));
            var r = GenConstruct.CanPlaceBlueprintAt_NewTemp(t.def, cell, rot, map, false, t, t, t.Stuff, false, false, false, Own);
            return r.Accepted ? null : (GroupMoveMath.Clause(r.Reason) is string s && s.Length > 0 ? s : "CC_GroupMove_Why_Cannot".Translate().Resolve());
        }

        private static Thing SafeOrderOf(Blueprint_Install bi)
        {
            try
            {
                return bi.MiniToInstallOrBuildingToReinstall?.GetInnerIfMinified();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>A hung thing taken down: hung again once its wall stands at its new place.</summary>
        private void HangBack(GroupMoveEntry e, int i)
        {
            var t = e.thing;
            if (t.Spawned)
            {
                // Put up again already, by the player or someone else.
                entries.RemoveAt(i);
                return;
            }
            var mini = t.ParentHolder as MinifiedThing;
            if (mini == null || !mini.Spawned || mini.Map != map)
            {
                // Being carried: wait. Put away somewhere else: said, and let go.
                if (mini != null && mini.ParentHolder is Pawn_CarryTracker) return;
                if (mini != null && !mini.Destroyed) Packed(e);
                entries.RemoveAt(i);
                return;
            }
            var wall = e.wall;
            bool wallThere = wall != null && Arrived(wall, e.wallCell, e.wallRot);
            bool wallComing = wall != null && !wall.Destroyed && entries.Any(x => x.thing == wall);
            if (!wallThere)
            {
                if (wallComing) return;
                Packed(e);
                entries.RemoveAt(i);
                return;
            }
            var r = GenConstruct.CanPlaceBlueprintAt(t.def, e.cell, e.rot, map, false, mini, t, t.Stuff);
            if (r.Accepted && GenConstruct.PlaceBlueprintForInstall(mini, e.cell, map, e.rot, Faction.OfPlayer) != null)
            {
                e.stage = GroupMoveMath.StageOrdered;
                e.wall = null;
                return;
            }
            Packed(e);
            entries.RemoveAt(i);
        }

        private void Packed(GroupMoveEntry e)
        {
            var at = e.thing?.ParentHolder is MinifiedThing m && m.Spawned ? new LookTargets(m) : null;
            ColonyCouncil.Tell.Message(NewsKind.Colony, Importance.Notable, map,
                "CC_GroupMove_Packed".Translate(GroupMove.Definite(e.thing), GroupMove.Definite(e.wall)).Resolve().CapitalizeFirst(), at, MessageTypeDefOf.NeutralEvent);
        }
    }
}
