using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using ColonyCouncil;

/// <summary>
/// The review of the colony's practical helpers (docs/review-practical-helpers.md): the room planner, the floor picker, the
/// base review's take-down findings, rooms read by what is in them, the builders and the trees, the animals' small moments.
/// The faults found, each kept fixed: the base review no longer reads a pen's gate as a pointless door (a fence closes a
/// side as a wall does), nor the first lengths of a wall still going up as stubs, nor a door in a wall still going up as
/// pointless, nor the built part of a power line still being laid as an orphan; the floor the player picked gives way when
/// the colony can't lay it, and the planner's choices start fresh in another save; the freezer's airlock is planned with a
/// door and walls the colony can build; the builders' trees forget an earlier save's marks; the colony's hall is found by its
/// tables and games; Quiet Wonders' dust where an animal knocks a stack over.
/// </summary>
public static class ReviewPracticalHelpersTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the practical helpers: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        bool Before(string text, string first, string then)
        {
            int a = text.IndexOf(first, StringComparison.Ordinal), b = text.IndexOf(then, StringComparison.Ordinal);
            return a >= 0 && b > a;
        }

        var review = Code("Building/BaseReview.cs");

        // ================= A pen's gate is a door =================

        // A fence gate stands between two lengths of fence. Fences are walkable (people climb them), so they counted as two
        // more open sides: four open sides, a door "with no wall beside it", offered to be taken down (and taken down by the
        // automation, with "Take down what serves nothing" on). A fence now closes a side as a wall does.
        C(BaseReviewMath.DoorPointless(5, 5, false, false, 4), "the rule itself: a door with four open sides separates nothing (why the fences mattered)");
        C(!BaseReviewMath.DoorPointless(5, 5, false, false, 2), "a gate with fences closing two sides, the open air either side, is left alone");
        C(BaseReviewMath.ClosesSide(false, false, false, true), "a fence closes a door's side");
        C(BaseReviewMath.ClosesSide(true, false, false, false) && BaseReviewMath.ClosesSide(false, true, false, false) && BaseReviewMath.ClosesSide(false, false, true, false),
            "a wall, another door and anything built like a wall close it, as before");
        C(!BaseReviewMath.ClosesSide(false, false, false, false), "open ground doesn't");
        var doors = Between(review, "private static void Doors(", "// ---------------- Walls");
        C(doors.Contains("Closes(ed.def)") && !doors.Contains("ed.def.IsWall || ed.def.IsDoor"), "the doors' finding asks what closes a side, fences among it");
        var closes = Between(review, "internal static bool Closes(", "internal static bool BesideWallToCome(");
        C(closes.Contains("isFence") && closes.Contains("BaseReviewMath.ClosesSide("), "what closes a side reads the game's own mark of a fence");

        // ================= What is still being built is no leftover =================

        // The first lengths of a new wall, built off a standing one while the rest are blueprints or frames, separate nothing
        // yet: by the stubs' rule they are stubs (a run of three or fewer hanging off a proper wall). The player's save had
        // five such walls when it was made (three wall frames, a wall blueprint and a door blueprint beside them).
        var stubs = BaseReviewMath.Stubs(new List<(int x, int z)> { (0, 0), (1, 0) }, c => c == (0, 0));
        C(stubs.Count == 1 && stubs[0].Count == 1 && stubs[0][0] == (1, 0), "the rule itself: a new length hanging off a proper wall reads as a stub (why it needs the look below)");
        var walls = Between(review, "private static void Walls(", "private static bool HoldsSomething(");
        C(walls.Contains("BesideWallToCome(w.Position, map)"), "a run of wall with a wall or door still to come beside it is no stub");
        C(Before(doors, "BesideWallToCome(door.Position, map)", "int open = 0;"), "a door with a wall or door still to come beside it is left alone (a room still going up, a partition)");
        var coming = Between(review, "internal static bool BesideWallToCome(", "internal static bool BuildingOnOrBeside(");
        C(coming.Contains("t is Blueprint || t is Frame") && coming.Contains("entityDefToBuild") && coming.Contains("Closes(td)"),
            "still to come: a blueprint or frame of a wall, door or fence on a cell beside it");
        var conduits = Between(review, "private static void Conduits(", "// ---------------- Pipes");
        var orphan = Between(conduits, "if (!anyUser)", "continue;");
        C(orphan.Contains("BuildingOnOrBeside(t.Position, map)") && orphan.Contains("orphan.AddRange"),
            "a power line still being laid (more of it, or what it is for, a blueprint or frame) is no orphan");
        var beside = Between(review, "internal static bool BuildingOnOrBeside(", "// ---------------- Walls");
        C(beside.Contains("i = -1") && beside.Contains("is Blueprint") && beside.Contains("is Frame"), "on the cell or beside it, any blueprint or frame");
        // The findings' words say what is left out.
        var words = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Base.xml"));
        C(Between(words, "<CC_Base_Doors_Detail>", "</CC_Base_Doors_Detail>").Contains("no wall or fence beside it")
          && Between(words, "<CC_Base_Doors_Detail>", "</CC_Base_Doors_Detail>").Contains("still being built"), "the doors' words: a fence counts as a wall, a door in a wall still being built isn't counted");
        C(Between(words, "<CC_Base_Stubs_Detail>", "</CC_Base_Stubs_Detail>").Contains("still being built"), "the stubs' words: part of a wall still being built isn't counted");
        C(Between(words, "<CC_Base_OrphanConduits_Detail>", "</CC_Base_OrphanConduits_Detail>").Contains("still being laid"), "the orphan conduits' words: a line still being laid isn't counted");
        // The automation takes down only these findings, so it follows them.
        var auto = Code("Building/Automations.cs");
        C(auto.Contains("\"stubs\", \"conduits\", \"orphanconduits\", \"doors\"") && auto.Contains("BaseReview.Deconstruct(map, things)"),
            "the automation's take-downs are the review's own findings, so it leaves the same things standing");

        // ================= The floor the player picked =================

        var cfg = Code("Building/RoomPlanConfig.cs");
        var holds = Between(cfg, "public bool ChosenFloorHolds(", "public TerrainDef Floor(");
        C(holds.Contains("floorChosen") && holds.Contains("floor == null") && holds.Contains("Avail.CanBuild(floor, map)"),
            "a picked floor holds while it is none or one the colony can lay now");
        C(cfg.Contains("public TerrainDef Floor(RoomTemplateDef t, Map map) => ChosenFloorHolds(map) ? floor : t.FloorFor(style, map, theme);"),
            "one it can't lay gives way to the plan's own floor, so no blueprint goes down for it");
        var forCfg = Between(cfg, "public static RoomPlanConfig For(", "public static string ScopeOf(");
        C(forCfg.Contains("configsGame != Current.Game") && forCfg.Contains("configs.Clear()"), "another save loaded: the session's choices start again from the remembered materials");
        C(cfg.Contains("LoadRemembered()"), "the materials remembered in the settings still come back");
        var picker = Code("Building/Window_FloorPicker.cs");
        C(Between(picker, "private TerrainDef CurrentFloor()", "private void Keep(").Contains("cfg.ChosenFloorHolds(map)"),
            "the floor picker shows as chosen what the plan would lay");

        // ================= The freezer's airlock =================

        var airlock = Between(review, "private static Func<SuggestDone> AirlockFix(", "return () => SameRules.Orders(");
        C(airlock.Contains("Avail.CanBuild(doorDef, map)") && airlock.Contains("RoomPlanConfig.DoorOptions(map)"),
            "a freezer door the colony can't build (an ancient one) gives way to the colony's own door for the airlock");
        C(airlock.Contains("MaterialPicker.Pick(doorDef, map, 1, MaterialUse.Door)"), "of a material it has");
        C(airlock.Contains("MaterialPicker.Pick(wallDef, map, 2, MaterialUse.Wall)") && Before(airlock, "MaterialPicker.Pick(wallDef", "GenStuff.DefaultStuffFor(wallDef)"),
            "the airlock's walls, without a wall beside the door to match, are of the stores' material (not wood the colony may not have)");

        // ================= The builders and the trees =================

        C(BuildersTreesMath.Leave(false, true, true, true, 0) && !BuildersTreesMath.Leave(false, true, true, true, BuildersTreesMath.WaitTicks),
            "a tree marked for the cutters waits half a day, then the builder cuts it");
        C(!BuildersTreesMath.Leave(true, true, true, true, 0) && !BuildersTreesMath.Leave(false, true, false, true, 0) && !BuildersTreesMath.Leave(false, true, true, false, 0),
            "never for a build the player ordered, with nothing else free, or with nobody cutting");
        var trees = Code("Building/BuildersTrees.cs");
        C(trees.Contains("game != Current.Game") && trees.Contains("markedAt.Clear()") && trees.Contains("mapState.Clear()"),
            "another save loaded (an earlier one reloaded too): the marks and the look at the map are forgotten");
        C(trees.Contains("now >= s.tick && now - s.tick < 250"), "a look at the map from later than now is not kept (it said a build was free when none was)");
        C(trees.Contains("t <= now ? t : now") && trees.Contains("|| kv.Value > now"), "a mark from later than now counts from now, and is let go");

        // ================= Rooms by what is in them =================

        var hall = Between(Code("Peoples/Events7/WorkThatStays.cs"), "private static Room Hall(", "private static IntVec3 Room(");
        C(hall.Contains("RoomUtil.IsCommonRoom(r)"), "the colony's hall for the sculpture: a dining or rec room by its tables and games, whatever the game shows over it");
        // The private rooms' names are the game's and the player's mods' own room roles (their catalogue).
        var roles = ActiveDefs(root, "RoomRoleDef");
        if (roles.Count > 0)
        {
            var unknown = RoomUseMath.PrivateRoles.Where(r => !roles.Contains(r)).ToList();
            C(unknown.Count == 0, "every private room's name is a room role in the player's active mods" + (unknown.Count > 0 ? " (not: " + string.Join(", ", unknown) + ")" : ""));
        }
        C(RoomUseMath.Private("Bedroom", false) && RoomUseMath.Private("GuestRoom", false) && RoomUseMath.Private(null, true) && !RoomUseMath.Private("WorshipRoom", false),
            "a bedroom, a guest room and a prison cell are private; a temple is not");
        C(RoomUseMath.ReadAs("WorshipRoom", false, true, false) == "DiningRoom" && RoomUseMath.ReadAs("Kitchen", true, true, false) == "Kitchen",
            "a temple with tables reads as a dining room; a kitchen with a table stays a kitchen");

        // ================= Quiet Wonders =================

        var knock = Between(Code("Animals/AnimalNatureJobs.cs"), "var fallen = t.SplitOff(n);", "AnimalTempers.KnockedOver(");
        C(knock.Contains("if (!QWSweep.Dust(map, cell, 0.8f)) FleckMaker.ThrowDustPuff(cell, map, 0.8f);"),
            "an animal knocking a stack over: Quiet Wonders' dust where it spills, the game's own puff as the fallback");

        return n;
    }

    /// <summary>The defNames of a def type in the player's active mods (docs/player-mods/defs.tsv.gz), or none without the catalogue.</summary>
    private static HashSet<string> ActiveDefs(string root, string type)
    {
        var set = new HashSet<string>();
        string path = Path.Combine(root, "docs", "player-mods", "defs.tsv.gz");
        if (!File.Exists(path)) return set;
        using var gz = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
        using var reader = new StreamReader(gz, Encoding.UTF8);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var p = line.Split('\t');
            if (p.Length >= 4 && p[0] == type && p[3] == "yes") set.Add(p[1]);
        }
        return set;
    }
}
