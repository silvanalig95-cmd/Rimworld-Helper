using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Moving a group of things together (the player, 3 December 2026: the table, its eight chairs and the pots, picked up as
/// one, turned as a whole with Q and E or the mouse wheel, and set down with the game's own reinstall orders for what fits).
/// The pure rules (Building/GroupMoveMath.cs): the game's footprint rule and its reverse, turning about the group's middle
/// (four turns, a 2x1 table with its chairs still facing it, a 3x2 bench on an uneven middle, a piece that can't turn), the
/// wheel, the words, the stages of a move under way, and a builder's job for a piece in the way, with a run of builders
/// over a group set down on its own old cells that never takes a piece apart. Then the game side as written: the button,
/// the blueprints, the uninstall hooks, the wheel and the keys, the texts, the save and the Almanac.
/// </summary>
public static class GroupMoveTests
{
    private static readonly (int dx, int dz)[] Facing = { (0, 1), (1, 0), (0, -1), (-1, 0) };

    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "moving together: " + what);
        }

        // ---------------- The game's footprint ----------------

        C(GroupMoveMath.Occupied(10, 10, 0, 2, 1).Equals(new GroupMoveMath.Box(10, 10, 2, 1)) && GroupMoveMath.Occupied(10, 10, 2, 2, 1).Equals(new GroupMoveMath.Box(9, 10, 2, 1))
          && GroupMoveMath.Occupied(10, 10, 1, 2, 1).Equals(new GroupMoveMath.Box(10, 9, 1, 2)) && GroupMoveMath.Occupied(10, 10, 3, 2, 1).Equals(new GroupMoveMath.Box(10, 10, 1, 2)),
            "a 2x1 table covers its cells by the game's rule in each facing (GenAdj.OccupiedRect)");
        C(GroupMoveMath.Occupied(5, 5, 2, 1, 1).Equals(new GroupMoveMath.Box(5, 5, 1, 1)) && GroupMoveMath.Occupied(5, 5, 0, 3, 3).Equals(new GroupMoveMath.Box(4, 4, 3, 3)),
            "a 1x1 thing and a 3x3 one cover the same cells whichever way they face");
        bool inverse = true;
        for (int sx = 1; sx <= 4; sx++)
            for (int sz = 1; sz <= 4; sz++)
                for (int rot = 0; rot < 4; rot++)
                    for (int cx = -3; cx <= 3; cx++)
                        for (int cz = -2; cz <= 2; cz++)
                        {
                            var box = GroupMoveMath.Occupied(cx, cz, rot, sx, sz);
                            GroupMoveMath.CentreFor(box, rot, sx, sz, out int bx, out int bz);
                            if (bx != cx || bz != cz) inverse = false;
                        }
        C(inverse, "the centre found for a rect is the one the game would put there, for every size up to 4x4 and every facing");
        C(GroupMoveMath.Norm(-1) == 3 && GroupMoveMath.Norm(5) == 1 && GroupMoveMath.FloorDiv(-3, 2) == -2 && GroupMoveMath.FloorDiv(3, 2) == 1,
            "facings kept to 0..3 and halves rounded down, also below zero");

        // ---------------- A 2x1 table with its chairs ----------------

        var dining = new List<GroupMoveMath.Piece>
        {
            new GroupMoveMath.Piece(10, 10, 2, 1, 0), // the table
            new GroupMoveMath.Piece(10, 11, 1, 1, 2), new GroupMoveMath.Piece(11, 11, 1, 1, 2), // chairs north of it, facing south
            new GroupMoveMath.Piece(10, 9, 1, 1, 0), new GroupMoveMath.Piece(11, 9, 1, 1, 0), // chairs south of it, facing north
            new GroupMoveMath.Piece(9, 10, 1, 1, 1), // a chair at its west end, facing east
        };
        GroupMoveMath.Middle(dining.Select(p => p.Covers).ToList(), out int midX, out int midZ);
        C(midX == 10 && midZ == 10, "the group's middle is the middle cell of what it covers (" + midX + "," + midZ + ")");
        bool stillFacing = true, noOverlap = true, middleUnder = true, sameShape = true;
        for (int q = 0; q < 4; q++)
        {
            var spots = dining.Select(p => GroupMoveMath.Place(p, midX, midZ, 30, 40, q)).ToList();
            var table = spots[0].covers;
            for (int i = 1; i < spots.Count; i++)
            {
                var (fx, fz) = Facing[spots[i].rot];
                if (!table.Contains(spots[i].x + fx, spots[i].z + fz)) stillFacing = false;
            }
            for (int i = 0; i < spots.Count; i++)
                for (int j = i + 1; j < spots.Count; j++)
                    if (spots[i].covers.Overlaps(spots[j].covers)) noOverlap = false;
            if (!GroupMoveMath.Around(spots.Select(s => s.covers).ToList()).Contains(30, 40)) middleUnder = false;
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                var again = GroupMoveMath.Occupied(s.x, s.z, s.rot, dining[i].sizeX, dining[i].sizeZ);
                if (!again.Equals(s.covers)) sameShape = false;
            }
        }
        C(stillFacing, "turned any way, every chair still faces the table");
        C(noOverlap, "turned any way, no two pieces share a cell");
        C(middleUnder, "the group's middle stays under the mouse in every turn");
        C(sameShape, "each piece's new centre and facing cover exactly its new cells by the game's rule");
        var east = dining.Select(p => GroupMoveMath.Place(p, midX, midZ, 30, 40, 1)).ToList();
        C(east[0].rot == 1 && east[0].covers.Equals(new GroupMoveMath.Box(30, 39, 1, 2)) && east[1].rot == 3 && east[1].x == 31 && east[1].z == 40,
            "a quarter turn clockwise lays the table north to south and turns the north chairs to face it from the east");
        C(dining.Select(p => GroupMoveMath.Place(p, midX, midZ, midX, midZ, 0)).Select((s, i) => GroupMoveMath.Unmoved(dining[i], s)).All(x => x),
            "put down where it stands, unturned, nothing moves");
        C(dining.Select(p => GroupMoveMath.Place(p, midX, midZ, 30, 40, 4)).Zip(dining.Select(p => GroupMoveMath.Place(p, midX, midZ, 30, 40, 0)), (a, b) => a.x == b.x && a.z == b.z && a.rot == b.rot).All(x => x),
            "four quarter turns are no turn at all");

        // Four single turns, each about the turned layout's own middle, bring the layout back as it was (shifted at most).
        var layout = dining.ToList();
        for (int k = 0; k < 4; k++)
        {
            GroupMoveMath.Middle(layout.Select(p => p.Covers).ToList(), out int mx, out int mz);
            layout = layout.Select(p =>
            {
                var s = GroupMoveMath.Place(p, mx, mz, mx, mz, 1);
                return new GroupMoveMath.Piece(s.x, s.z, p.sizeX, p.sizeZ, s.rot, p.rotatable);
            }).ToList();
        }
        int ox = layout[0].x - dining[0].x, oz = layout[0].z - dining[0].z;
        C(layout.Select((p, i) => p.x - ox == dining[i].x && p.z - oz == dining[i].z && p.rot == dining[i].rot).All(x => x) && Math.Abs(ox) <= 1 && Math.Abs(oz) <= 1,
            "four turns one after another give back the same layout, every piece in its place and facing (moved " + ox + "," + oz + ")");

        // ---------------- A 3x2 bench on an uneven middle ----------------

        var workshop = new List<GroupMoveMath.Piece>
        {
            new GroupMoveMath.Piece(4, 4, 3, 2, 0), // a 3x2 bench
            new GroupMoveMath.Piece(4, 3, 1, 1, 0), // a stool at its work spot
            new GroupMoveMath.Piece(7, 4, 1, 2, 0), // a 1x2 shelf beside it
        };
        GroupMoveMath.Middle(workshop.Select(p => p.Covers).ToList(), out int wmx, out int wmz);
        bool rigid = true, swapped = true;
        for (int q = 0; q < 4; q++)
        {
            var spots = workshop.Select(p => GroupMoveMath.Place(p, wmx, wmz, 0, 0, q)).ToList();
            for (int i = 0; i < workshop.Count; i++)
            {
                var want = GroupMoveMath.TurnBox(workshop[i].Covers.Shift(-wmx, -wmz), q);
                if (!spots[i].covers.Equals(want)) rigid = false;
                var c = workshop[i].Covers;
                if (q % 2 == 1 ? spots[i].covers.w != c.h || spots[i].covers.h != c.w : spots[i].covers.w != c.w || spots[i].covers.h != c.h) swapped = false;
            }
            for (int i = 0; i < spots.Count; i++)
                for (int j = i + 1; j < spots.Count; j++)
                    if (spots[i].covers.Overlaps(spots[j].covers)) noOverlap = false;
        }
        C(rigid, "a 3x2 bench, its stool and a 1x2 shelf turn as one rigid block about an uneven middle");
        C(swapped && noOverlap, "their sides swap on a quarter turn and nothing comes to overlap");
        var stool = GroupMoveMath.Place(workshop[1], wmx, wmz, 0, 0, 2);
        var bench = GroupMoveMath.Place(workshop[0], wmx, wmz, 0, 0, 2);
        var (sfx, sfz) = Facing[stool.rot];
        C(bench.covers.Contains(stool.x + sfx, stool.z + sfz), "turned half round, the stool still faces its bench");

        // A piece that can't turn keeps its facing and its own footprint, set on the middle of where it would lie.
        var fixedBench = new GroupMoveMath.Piece(4, 4, 3, 2, 0, false);
        var fb = GroupMoveMath.Place(fixedBench, wmx, wmz, 0, 0, 1);
        var turnedBox = GroupMoveMath.TurnBox(fixedBench.Covers.Shift(-wmx, -wmz), 1);
        double cxT = turnedBox.x + (turnedBox.w - 1) / 2.0, czT = turnedBox.z + (turnedBox.h - 1) / 2.0;
        double cxF = fb.covers.x + (fb.covers.w - 1) / 2.0, czF = fb.covers.z + (fb.covers.h - 1) / 2.0;
        C(fb.rot == 0 && fb.covers.w == 3 && fb.covers.h == 2 && Math.Abs(cxT - cxF) <= 0.5 && Math.Abs(czT - czF) <= 0.5,
            "a piece that can't turn keeps its facing and its 3x2 footprint, within half a cell of the middle of its turned place");

        C(GroupMoveMath.OwnCell(dining.Select(p => p.Covers).ToList(), 11, 10) && !GroupMoveMath.OwnCell(dining.Select(p => p.Covers).ToList(), 12, 10),
            "the group's own cells are told from the others");

        // ---------------- The wheel ----------------

        C(GroupMoveMath.WheelTurn(3f, 10f, 0f) == 1 && GroupMoveMath.WheelTurn(-1f, 10f, 0f) == -1 && GroupMoveMath.WheelTurn(0f, 10f, 0f) == 0,
            "the wheel scrolled down turns clockwise, up the other way, and nothing for no scroll");
        C(GroupMoveMath.WheelTurn(3f, 10.05f, 10f) == 0 && GroupMoveMath.WheelTurn(3f, 10.01f + GroupMoveMath.WheelGapSeconds, 10f) == 1,
            "a run of small scrolls (a touchpad) turns once per short moment, not into a spin");
        C(GroupMoveMath.Degrees(1) == 90 && GroupMoveMath.Degrees(-1) == 270 && GroupMoveMath.Degrees(4) == 0, "the turn in degrees for the note");

        // ---------------- The stages of a move under way ----------------

        C(GroupMoveMath.NextStage(GroupMoveMath.StageOrdered, true, true, true) == -1 && GroupMoveMath.NextStage(GroupMoveMath.StageOrdered, false, false, true) == GroupMoveMath.StageOrdered
          && GroupMoveMath.NextStage(GroupMoveMath.StageOrdered, true, false, false) == -1,
            "an ordered piece is watched until it stands at its new place, and let go once its order is called off");
        C(GroupMoveMath.NextStage(GroupMoveMath.StageTakeDown, false, false, false) == GroupMoveMath.StageHangBack
          && GroupMoveMath.NextStage(GroupMoveMath.StageTakeDown, true, false, true) == GroupMoveMath.StageTakeDown
          && GroupMoveMath.NextStage(GroupMoveMath.StageTakeDown, true, false, false) == -1,
            "a hung thing waits on its wall until it is taken down, then to be hung again; its uninstall called off, it stays");
        C(GroupMoveMath.NextStage(GroupMoveMath.StageWallWaits, true, false, false) == GroupMoveMath.StageWallWaits
          && GroupMoveMath.NextStage(GroupMoveMath.StageHangBack, false, false, false) == GroupMoveMath.StageHangBack && GroupMoveMath.MaxDays == 15,
            "a wall waiting and a thing to hang again are decided by the game side, and nothing is watched past 15 days");

        // ---------------- A builder's job for a piece in the way ----------------

        C(GroupMoveMath.BlockerJob(true, true, false) == GroupMoveMath.BlockerUninstall && GroupMoveMath.BlockerJob(true, true, true) == GroupMoveMath.BlockerWait
          && GroupMoveMath.BlockerJob(true, false, false) == GroupMoveMath.BlockerAsIs && GroupMoveMath.BlockerJob(false, true, false) == GroupMoveMath.BlockerAsIs,
            "a piece kept whole is uninstalled, never taken apart; a wall with something still hung on it gets no job yet; anything else is as the game has it");
        int takenApart = 0, lost = 0, runs = 0, unfinished = 0;
        var rng = new Random(20261203);
        foreach (var (group, dx, dz, q) in new[]
                 {
                     (dining, -1, 0, 0), (dining, 0, 1, 0), (dining, 1, 0, 1), (dining, 0, 0, 2), (workshop, -1, 0, 0), (workshop, 0, -1, 3),
                     (Enumerable.Range(0, 8).Select(i => new GroupMoveMath.Piece(i, 0, 1, 1, 2)).ToList(), -1, 0, 0),
                     (Enumerable.Range(0, 8).Select(i => new GroupMoveMath.Piece(i, 0, 1, 1, 2)).ToList(), 0, 0, 2),
                 })
            for (int order = 0; order < 40; order++)
            {
                runs++;
                var r = Builders(group, dx, dz, q, rng);
                takenApart += r.takenApart;
                lost += r.lost;
                if (!r.done) unfinished++;
            }
        C(takenApart == 0 && lost == 0, "builders over a group set down on its own old cells (one cell over, turned in place) never take a piece apart or lose one (" + runs + " runs)");
        C(unfinished == 0, "and every piece ends at its new place, whatever order the builders take the orders in");

        // ---------------- The words ----------------

        var keyed = Keyed(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_GroupMove.xml"));
        string W(string key, params object[] args) => keyed.TryGetValue(key, out var s) ? string.Format(s, args) : "<" + key + ">";
        string sample = W(GroupMoveMath.DoneKey(2), W(GroupMoveMath.CountKey(11), 11), W(GroupMoveMath.StayKey(2), 2), W("CC_GroupMove_Why_InTheWay", "a wall"));
        C(sample == "Ordered 11 things to be moved; 2 stay where they are: a wall is in the way.", "the message after a click reads as the player's example (\"" + sample + "\")");
        C(W(GroupMoveMath.DoneKey(0), W(GroupMoveMath.CountKey(8), 8)) == "Ordered 8 things to be moved." && W(GroupMoveMath.StayKey(1), 1) == "1 stays where it is",
            "all moved, and one staying, read plainly");
        C(GroupMoveMath.Clause("Space already occupied.") == "space already occupied" && GroupMoveMath.Clause("AI core must be near a wall.") == "AI core must be near a wall"
          && GroupMoveMath.Clause("  ") == "" && GroupMoveMath.Clause(null) == "",
            "the game's own reasons go into the sentence without their full stop, a name or abbreviation kept capital");
        var reasons = new List<string> { "a wall is in the way", "it can't be placed there", "a wall is in the way", "a wall is in the way", "it only moves with the table", "it only moves with the table" };
        string most = GroupMoveMath.Commonest(reasons, out int count, out int others);
        C(most == "a wall is in the way" && count == 3 && others == 2, "the message names the reason most pieces share and knows there are others");
        var grouped = GroupMoveMath.Grouped(reasons, 2);
        C(grouped.Count == 2 && grouped[0] == ("a wall is in the way", 3) && grouped[1] == ("it only moves with the table", 2), "the note lists the reasons most shared first, at most as many as it has room for");
        var used = new HashSet<string>();
        foreach (var f in new[] { "Building/GroupMove.cs", "Building/Designator_MoveTogether.cs", "Building/GroupMovePatches.cs", "Building/GroupMoveMath.cs" })
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(src, f)), "\"(CC_GroupMove_\\w+)\""))
                used.Add(m.Groups[1].Value);
        var missing = used.Where(k => !keyed.ContainsKey(k)).ToList();
        C(used.Count >= 25 && missing.Count == 0, "every word the code asks for is in the language file (" + used.Count + " keys" + (missing.Count > 0 ? "; missing " + string.Join(", ", missing) : "") + ")");
        C(keyed.Values.All(v => !v.Contains("—") && !v.Contains("!")), "no em dashes and no exclamation marks");
        C(keyed.TryGetValue("CC_GroupMove_Note_Keys", out var keysLine) && keysLine.Contains("{0}") && keysLine.Contains("{1}") && keysLine.Contains("wheel"),
            "the note names the game's own rotate keys and the wheel");

        // ---------------- The game side, as written ----------------

        string move = File.ReadAllText(Path.Combine(src, "Building", "GroupMove.cs"));
        string des = File.ReadAllText(Path.Combine(src, "Building", "Designator_MoveTogether.cs"));
        string hooks = File.ReadAllText(Path.Combine(src, "Building", "GroupMovePatches.cs"));
        C(move.Contains("GenConstruct.PlaceBlueprintForReinstall(b, cell, map, rot, Faction.OfPlayer)") && move.Contains("InstallBlueprintUtility.CancelBlueprintsFor(")
          && move.Contains("GenConstruct.PlaceBlueprintForInstall(mini, e.cell, map, e.rot, Faction.OfPlayer)"),
            "the click places the game's own reinstall orders, calling off any a piece had, and a hung thing is hung again with the game's install order");
        C(move.Contains("GenConstruct.CanPlaceBlueprintAt_NewTemp(def, t.cell, t.rot, map, false, b, b, b.Stuff, false, false, false, Own)")
          && Regex.Matches(move, @"GenConstruct\.CanPlaceBlueprintOver\(").Count >= 2 && move.Contains("GenConstruct.CanBuildOnTerrain(") && move.Contains("pw.AllowsPlacing("),
            "green or red by the game's own placing check, the piece and the group's own moving pieces left out");
        C(move.Contains("if (GenSpawn.WouldWipeAnythingWith(cell, rot, bpDef, map, Real))") && move.Contains("GenSpawn.SpawningWipes(bpDef, x.def)"),
            "an order is never placed where the game's spawning would sweep away anything real: that piece stays");
        C(!Regex.IsMatch(move + des + hooks, @"new Designation\([^)]*Deconstruct") && !Regex.IsMatch(move + des + hooks, @"MakeJob\(JobDefOf\.Deconstruct"),
            "nothing in the group move ever marks a thing to be taken apart or makes a job to take one apart");
        C(hooks.Contains("[HarmonyPatch(typeof(GenConstruct), nameof(GenConstruct.HandleBlockingThingJob))]")
          && hooks.Contains("[HarmonyPatch(typeof(WorkGiver_DeconstructForBlueprint), nameof(WorkGiver_DeconstructForBlueprint.JobOnThing))]")
          && hooks.Contains("JobMaker.MakeJob(JobDefOf.Uninstall, t)") && hooks.Contains("un.ignoreDesignations = true;")
          && hooks.Contains("job.def == JobDefOf.Deconstruct || job.def == JobDefOf.DeconstructForBlueprint") && hooks.Contains("GroupMoveMath.BlockerJob(takeApart, keep, notNow)"),
            "a builder finding a piece in the way of an order (either of the game's two ways) uninstalls it instead of taking it apart");
        C(Regex.Matches(hooks, @"if \(GroupMoveGuard\.Broken \|\| __result == null\) return;").Count == 2 && !Between(hooks, "public static class Patch_GroupMoveUninstallBlocker", "public static class Patch_GroupMoveGizmo").Contains("RimfolkPatches.On"),
            "the two uninstall hooks are on whatever the deeper hooks setting, as they only ever keep a thing whole");
        C(move.Contains("!GroupMoveGuard.Broken && RimfolkPatches.Applied.Contains(nameof(Patch_GroupMoveUninstallBlocker))")
          && move.Contains("RimfolkPatches.Applied.Contains(nameof(Patch_GroupMoveUninstallForBlueprint))") && move.Contains("(safe && moving.Contains(x))"),
            "the group's own cells count as free only while both hooks are in place; otherwise a piece still standing there blocks");
        C(move.Contains("DesignationOn(b, DesignationDefOf.Deconstruct) != null) return false;") && move.Contains("InstallBlueprintUtility.ExistingBlueprintFor(b) != null"),
            "a thing the player marked to be taken apart keeps that order; anything with a reinstall order of its own is kept whole");
        C(move.Contains("if (!(t is Building b) || !b.Spawned || b.Map == null || b.Faction != Faction.OfPlayer || b.def == null || !b.def.Minifiable) return false;"),
            "what can be moved is what the game's Reinstall button is for: a building of the colony's that packs up");
        C(move.Contains("GenConstruct.GetAttachedBuildings(host)") && move.Contains("rect.Contains(c + b.Rotation.FacingCell)") && move.Contains("b.def.IsEdifice() || b.def.altitudeLayer <= AltitudeLayer.FloorEmplacement"),
            "what hangs on a selected wall and what stands on a selected piece come along");
        C(move.Contains("dm.AddDesignation(new Designation(t, DesignationDefOf.Uninstall))") && move.Contains("moves.WaitForHung(b, t.cell, t.rot)") && move.Contains("if (waiting) return;"),
            "something hung on a wall comes off first with the game's uninstall order, and its wall waits for it");
        C(des.Contains("RotateControls.FromKeys()") && File.ReadAllText(Path.Combine(src, "Defense", "RotateControls.cs")).Contains("KeyBindingDefOf.Designator_RotateRight.KeyDownEvent")
          && des.Contains("RotateControls.Draw(leftX, bottomY, Turn)"),
            "Q and E (the game's rotate keys) and its rotate buttons turn the group");
        C(hooks.Contains("[HarmonyPatch(typeof(CameraDriver), nameof(CameraDriver.CameraDriverOnGUI))]") && hooks.Contains("ev.type != EventType.ScrollWheel") && hooks.Contains("held.Wheel(ev.delta.y);")
          && hooks.Contains("ev.Use();") && hooks.Contains("GetWindowAt(UI.MousePositionOnUIInverted) != null) return;"),
            "the wheel's event turns a held group and is used up before the camera zooms; over a window it scrolls the window");
        C(hooks.Contains("[HarmonyPatch(typeof(CameraDriver), nameof(CameraDriver.Update))]") && hooks.Contains("FieldRefAccess<CameraDriver, float>(\"desiredSize\")") && hooks.Contains("desired(__instance) = __state;"),
            "and the camera keeps its zoom in a frame the wheel turned a held group, however it reads the wheel");
        C(des.Contains("GhostDrawer.DrawGhostThing(") && des.Contains("Designator_Place.CanPlaceColor : Designator_Place.CannotPlaceColor") && des.Contains("GenDraw.DrawFieldEdges(was, WasColor)"),
            "the held group is the game's own ghosts, green or red, with where it stood outlined faintly");
        C(des.Contains("soundSucceeded = SoundDefOf.Designate_PlaceBuilding;") && des.Contains("Find.DesignatorManager.Deselect();"),
            "the click plays the game's placing sound and lets the group go");
        C(hooks.Contains("[HarmonyPatch(typeof(Building), nameof(Building.GetGizmos))]") && hooks.Contains("if (!show || carrier != b) return null;") && hooks.Contains("icon = TexCommand.Install")
          && hooks.Contains("GetNamedSilentFail(\"Council_Key_MoveTogether\")") && des.Contains("public override string TopRightLabel => count > 1 ? count.ToString() : null;"),
            "one button for the whole selection, the game's Reinstall icon with the count in its corner, and a key of its own");
        var keyDef = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_GroupMoveKeys.xml")).Descendants("KeyBindingDef").FirstOrDefault();
        C(keyDef != null && (string)keyDef.Element("defName") == "Council_Key_MoveTogether" && (string)keyDef.Attribute("ParentName") == "Council_KeyBase"
          && keyDef.Element("defaultKeyCodeA") == null && keyDef.Element("defaultKeyCodeB") == null,
            "the key is under Rimfolk in Options, Keyboard, with no key until the player picks one");

        // ---------------- The save and the Almanac ----------------

        C(move.Contains("Scribe_Collections.Look(ref entries, \"entries\", LookMode.Deep);") && move.Contains("Scribe_References.Look(ref thing, \"thing\");")
          && move.Contains("Scribe_References.Look(ref wall, \"wall\");") && move.Contains("entries.RemoveAll(e => e == null || e.thing == null);"),
            "the moves under way are saved by reference and cleared of what is gone on load");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"Building/GroupMove.cs:entries\": (\"fixed\""),
            "the save's size model knows them: a few per map, gone once done");
        C(move.Contains("Sched.Every(Find.TickManager.TicksGame, Sched.RareTicks, Sched.RareRearrange)") && move.Contains("if (entries.Count == 0 ||"),
            "looked at in the furniture moves' pass, only while any are under way");
        string alm = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_RoomPlans.xml"));
        C(alm.Contains("<heading>Moving things together</heading>") && alm.Contains("never taken apart") && alm.Contains("the wheel turns it and doesn't zoom"),
            "the Almanac's room planning page says how to move things together");
        C(File.Exists(Path.Combine(root, "docs", "group-move-preview.png")) && File.Exists(Path.Combine(root, "Tools", "group_move_preview.py")),
            "a preview of the held group and its note is kept (docs/group-move-preview.png)");
        return n;
    }

    /// <summary>
    /// Builders carrying out a group's orders, in a random order: each order whose new cells are free has its piece
    /// uninstalled where it stands (if it still stands) and installed; an order whose new cells hold another of the group's
    /// pieces gets that piece's job from <see cref="GroupMoveMath.BlockerJob"/>. Counts the pieces taken apart and lost,
    /// and whether every piece ended at its new place.
    /// </summary>
    private static (int takenApart, int lost, bool done) Builders(List<GroupMoveMath.Piece> group, int dx, int dz, int q, Random rng)
    {
        GroupMoveMath.Middle(group.Select(p => p.Covers).ToList(), out int mx, out int mz);
        var target = group.Select(p => GroupMoveMath.Place(p, mx, mz, mx + dx, mz + dz, q)).ToList();
        // Where each stands now: its old cells, packed (null), or its new cells; and whether it is still there at all.
        var at = group.Select(p => (GroupMoveMath.Box?)p.Covers).ToList();
        var done = new bool[group.Count];
        var gone = new bool[group.Count];
        int takenApart = 0;
        for (int i = 0; i < group.Count; i++)
            if (GroupMoveMath.Unmoved(group[i], target[i])) done[i] = true;
        for (int step = 0; step < 400 && done.Contains(false); step++)
        {
            int i = rng.Next(group.Count);
            if (done[i] || gone[i]) continue;
            int blocker = -1;
            for (int j = 0; j < group.Count; j++)
                if (j != i && at[j].HasValue && at[j].Value.Overlaps(target[i].covers))
                {
                    blocker = j;
                    break;
                }
            if (blocker >= 0)
            {
                // The game would take the piece in the way apart; every piece of the group is kept whole.
                switch (GroupMoveMath.BlockerJob(true, true, false))
                {
                    case GroupMoveMath.BlockerUninstall:
                        at[blocker] = null;
                        break;
                    case GroupMoveMath.BlockerAsIs:
                        takenApart++;
                        gone[blocker] = true;
                        at[blocker] = null;
                        break;
                }
                continue;
            }
            // Uninstalled where it stands (the game's own reinstall does this), carried and installed.
            at[i] = target[i].covers;
            done[i] = true;
        }
        return (takenApart, gone.Count(g => g), done.All(d => d));
    }

    private static Dictionary<string, string> Keyed(string path)
    {
        var d = new Dictionary<string, string>();
        foreach (var e in XDocument.Load(path).Root.Elements()) d[e.Name.LocalName] = e.Value;
        return d;
    }

    private static string Between(string s, string from, string to)
    {
        int a = s.IndexOf(from, StringComparison.Ordinal);
        if (a < 0) return "";
        int b = s.IndexOf(to, a + from.Length, StringComparison.Ordinal);
        return b < 0 ? s.Substring(a) : s.Substring(a, b - a);
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
