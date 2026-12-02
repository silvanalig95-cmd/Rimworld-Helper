using System;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The review of content rounds 12 and 13 after their release (docs/review-rounds-12-to-13.md): the council's questions in every
/// age, the gaps' questions and events, the colonists' own lives, and the lands, read against their notes and the game's own
/// ways. The faults found, each kept fixed: a bed brought in under a roof only into a room it may go to and its wish holding while
/// the bed is carried; the blade handed over counted once it is set down for its new owner, who takes it up where it lies; the
/// hot workshop's search passing over a cooled one; a new field's young trees cut only where felling is not held wrong; a
/// second door never into a prison cell or a freezer; a warm room for the barrels below the heat that spoils the beer.
/// </summary>
public static class ReviewRounds12To13Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of rounds 12 and 13: " + what);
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

        var lands13 = Code("Arcs/Round13Lives.cs");
        var lives12 = Code("Arcs/Round12Lives.cs");
        var events13 = Code("Happenings/Round13LandsEvents.cs");
        var council13 = Code("Dilemmas/DilemmaWorkers_Round13Lands.cs");
        var events12 = Code("Happenings/Round12GapsEvents.cs");

        // ---- A bed under a roof: the rooms it may go to ----
        C(RR12Math.BedRoomRank("Barracks", false) == 0 && RR12Math.BedRoomRank("Barracks", true) == 0, "a barracks first");
        C(RR12Math.BedRoomRank("Bedroom", false) == 1, "then a bedroom whose bed nobody else has");
        C(RR12Math.BedRoomRank("Bedroom", true) < 0, "never someone else's bedroom, which the bed would make a shared one");
        foreach (var ok in new[] { null, "None", "Room", "Storeroom", "Workshop" })
            C(RR12Math.BedRoomRank(ok, false) == 2, "a room of role " + (ok ?? "(none)") + " after those");
        foreach (var no in new[] { "DiningRoom", "RecRoom", "Kitchen", "Hospital", "ThroneRoom", "WorshipRoom", "Laboratory", "PrisonCell", "PrisonBarracks", "Classroom", "Nursery", "Barn",
                     "Tomb", "GuestRoom" })
            C(RR12Math.BedRoomRank(no, false) < 0, "never a " + no + ", which a bed would turn into a bedroom");
        var place = Between(lands13, "private static int Rank(Room r, Building_Bed bed)", "private static Building_Bed Bed(Wish w)");
        C(place.Contains("RR12Math.BedRoomRank(r.Role?.defName, ofAnother)") && place.Contains("ContainedBeds") && place.Contains("OrderBy(x => x.rank)"),
            "the bed's place is read by that rule, the best room first (any room but a kitchen, a cell or a sickroom was taken, someone's own bedroom and the dining room among them)");

        // ---- A bed under a roof: the wish holds while the bed is carried ----
        C(RR12Math.BedWishHolds(true, false, false, true), "packed and on its way, the bed's wish still stands (the game takes the owner off a packed bed)");
        C(RR12Math.BedWishHolds(true, true, false, false) && RR12Math.BedWishHolds(true, false, true, false), "standing, or with a bed of their own, as before");
        C(!RR12Math.BedWishHolds(true, false, false, false) && !RR12Math.BedWishHolds(false, true, true, true), "gone, or away from any map, it falls away");
        var holds = Between(lands13, "private static bool Moving(Wish w)", "private static bool Move(Wish w)");
        C(holds.Contains("Blueprint_Install") && holds.Contains("MiniToInstallOrBuildingToReinstall") && holds.Contains("ThingRequestGroup.MinifiedThing")
          && holds.Contains("carryTracker?.CarriedThing") && holds.Contains("RR12Math.BedWishHolds("),
            "the bed is looked for packed, carried or still marked for its reinstall (the wish fell away the hour the bed was carried)");

        // ---- A blade of their own: handed over ----
        C(RR12Math.BladeHandedOver(true, true, false, false, false, false), "in their hands or pack it is theirs");
        C(RR12Math.BladeHandedOver(false, false, false, false, false, false), "without hand-overs on the map, theirs from the stores");
        C(!RR12Math.BladeHandedOver(false, true, true, true, true, true), "still forbidden, the hand-over is still to come");
        C(RR12Math.BladeHandedOver(false, true, true, false, true, false), "set down at their feet");
        C(RR12Math.BladeHandedOver(false, true, true, false, false, true), "or carried back to the stores since, while they are free to go and take it up");
        C(!RR12Math.BladeHandedOver(false, true, true, false, false, false) && !RR12Math.BladeHandedOver(false, true, false, false, true, true),
            "not while they can't go for it, nor with the blade off the map");
        var gate = Between(lives12, "bool held = arc.other.equipment?.Primary == blade", "private static void Call(");
        C(gate.Contains("RR12Math.BladeHandedOver(") && gate.Contains("CanFetch(arc.other, blade)"), "the story's gate is read by that rule (the hour after, the blade was rarely still at their feet)");
        C(gate.Contains("PlayOuts.CanJoin(pupil)") && gate.Contains("PlayOuts.Interruptible(pupil)") && gate.Contains("!OwnHappenings.Held(pupil)")
          && gate.Contains("pupil.equipment.Primary == null") && gate.Contains("EquipmentUtility.CanEquip(blade, pupil)"),
            "only one with nothing in hand, free, not drafted, in a break or on the player's order goes for it, and only for one they may take up");
        var settle = Between(lives12, "else if (arc.stage == 2)", "catch (Exception e)");
        C(settle.Contains("TakeUp(pupil, blade, !PlayOuts.On)") && settle.Contains("OwnHappenings.Job(pupil, JobMaker.MakeJob(JobDefOf.Equip, blade))"),
            "at their feet they take it up there; elsewhere they walk over and take it up by the game's own work");

        // ---- The workshop in the heat ----
        C(RR12Math.HotShop(35f, false) == RR12Math.HotStep.Take, "a hot workshop with nothing cooling it is the one");
        C(RR12Math.HotShop(35f, true) == RR12Math.HotStep.Skip, "a hot one already cooled is passed over for the next");
        C(RR12Math.HotShop(R13LMath.HotRoom - 0.5f, false) == RR12Math.HotStep.Stop && RR12Math.HotShop(float.NaN, false) == RR12Math.HotStep.Stop,
            "one not hot enough ends the search, the hottest read first");
        var shop = Between(events13, "private static bool HotShopNow(Map map, out R13LFound found)", "// ---------------- E6");
        C(shop.Contains("RR12Math.HotShop(") && shop.Contains("RR12Math.HotStep.Skip) continue;") && !shop.Contains("RoomUtil.RoomContains(room, Avail.IsCooler))) break;"),
            "the search reads by that rule (a cooled workshop still hot hid every other)");

        // ---- New fields' young trees ----
        C(RR12Math.FieldCell(false, false) && RR12Math.FieldCell(false, true) && RR12Math.FieldCell(true, true), "open ground and, where felling is not held wrong, young trees");
        C(!RR12Math.FieldCell(true, false), "never a young tree where someone at home holds felling wrong");
        C(Between(events13, "private static bool ClearingCell(", ";").Contains("FieldGround(map, c, trees)")
          && Between(events13, "public static LandPatch ClearingPatch(", "private static bool ClearingNow").Contains("R8E.TreesAllowed(map)"),
            "the felled ground's field reads the rule");
        C(Between(events13, "public static List<IntVec3> NearCells(", "// ---------------- E5").Contains("FieldGround(map, c, trees)"), "the field this side of the water too");
        C(Between(events13, "case \"grove\":", "default:").Contains("R13LEvents.FieldGround(map, c, trees)"), "and the grove beside the fields");

        // ---- One way out: the second door ----
        C(RR12Math.DoorRoom(false, false, 20f) && RR12Math.DoorRoom(false, true, 15f) && RR12Math.DoorRoom(false, false, -10f), "any room of the colony's but these");
        C(!RR12Math.DoorRoom(true, false, 20f), "never into a prison cell");
        C(!RR12Math.DoorRoom(false, true, -5f), "never into a freezer");
        var door = Between(council13, "public static bool SecondDoor(", "// ====");
        C(door.Contains("RR12Math.DoorRoom(inside.IsPrisonCell") && door.Contains("Outdoors(c - d, map)"), "the far wall's room is read by that rule, the room inside and the open outside");

        // ---- Beer in the cold: a warm room ----
        C(RR12Math.WarmForBarrels(15f, 32f) && RR12Math.WarmForBarrels(R12GMath.WarmFrom, 32f), "warm enough for the beer to work");
        C(!RR12Math.WarmForBarrels(R12GMath.WarmFrom - 1f, 32f) && !RR12Math.WarmForBarrels(32f, 32f) && !RR12Math.WarmForBarrels(40f, 32f),
            "neither too cold nor as hot as spoils it");
        C(RR12Math.WarmForBarrels(40f, float.NaN) && !RR12Math.WarmForBarrels(float.NaN, 32f), "a barrel with no safe range of its own only needs the warmth");
        C(Between(events12, "public static List<IntVec3> WarmCells(", "/// <summary>A fire or heater").Contains("RR12Math.WarmForBarrels(r.Temperature, spoils)")
          && events12.Contains("GetCompProperties<CompProperties_TemperatureRuinable>()?.maxSafeTemperature"),
            "the barrels' room is read by that rule, with the barrel's own safe range");

        return n;
    }
}
