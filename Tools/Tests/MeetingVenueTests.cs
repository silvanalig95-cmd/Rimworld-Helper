using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The council's meetings and votes held at the colony's own table (the player, 5 December 2026, with the save Eastern
/// Menistan: "the council vote message appeared on top, and then I clicked it, and then this is where it led me, as if
/// here is where the council vote would happen, which is not at all where all my stuff is ... and I think also the events
/// don't happen then sometimes"). The save: the election's spot (185, 85) "around the dining table" was the first cell of
/// an old ruin's kitchen south of the walls (x 185 to 194, z 85 to 94; a steel table, stools, stoves and a corpse, none
/// of them the colony's), which the game names a dining room by its table; the colony's own dining room (x 165 to 172, z
/// 122 to 126, its table, chairs, chess table, lectern and drum) only serves as one. The ruin shares a wall and a door with
/// the building where the wasp drones were, which is why the gatherings there broke up.
/// </summary>
public static class MeetingVenueTests
{
    private record R(string Name, string Role, int Tables, int Cells);

    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "meetings at the colony's own table: " + what);
        }

        // A place the colony can call its people to.
        C(RoomUseMath.ColonysPlace(true, 0), "the open air is anyone's to gather in");
        C(!RoomUseMath.ColonysPlace(false, 0), "a room with nothing of the colony's in it or around it (an old ruin's) is not");
        C(RoomUseMath.ColonysPlace(false, 1) && RoomUseMath.ColonysPlace(false, 12), "a room with a table, a spot, a wall or a door of the colony's is");

        // The save's rooms, as the venue reads them: the ruin's kitchen came first (named a dining room, the larger), now
        // only the colony's own dining room counts.
        var rooms = new List<R>
        {
            new R("the ruin's kitchen south of the walls", "DiningRoom", 0, 100),
            new R("the colony's dining room, shown as a temple", "WorshipRoom", 1, 40),
        };
        var ranks = rooms.Select(r => RoomUseMath.Rank(r.Role == "DiningRoom", RoomUseMath.ServesAsDining(r.Tables, RoomUseMath.Private(r.Role, false)))).ToList();
        var order = RoomUseMath.Order(ranks, rooms.Select(r => r.Cells).ToList()).Select(i => rooms[i].Name).ToList();
        C(order.SequenceEqual(new[] { "the colony's dining room, shown as a temple" }), "the save's dining rooms: the colony's own, the ruin's left out (" + string.Join(", ", order) + ")");

        string S(params string[] p) => File.ReadAllText(Path.Combine(new[] { root, "Source", "ColonyCouncil" }.Concat(p).ToArray()));

        // RoomUtil: what counts as the colony's.
        string util = S("RoomUtil.cs");
        int filter = util.IndexOf("t.Faction != Faction.OfPlayer) continue;", StringComparison.Ordinal);
        int own = util.IndexOf("u.own++;", StringComparison.Ordinal);
        C(filter > 0 && own > filter, "a room's own count is of the colony's built things only, walls and doors with them");
        C(util.Contains("public static bool ColonysPlace(IntVec3 c, Map map)") && util.Contains("RoomUseMath.ColonysPlace(open, open ? 0 : UseOf(room).own)"),
            "the colony's place by the room's own count, the open air always");
        C(util.Contains("public static bool IsDiningRoom(Room room) => DiningRank(room) >= 0;")
          && util.Contains("RoomUseMath.Rank(RecRoom != null && room.Role == RecRoom, ServesAsRec(room)) >= 0"),
            "a dining or rec room anywhere in Rimfolk is one with the colony's tables or games, whatever the game names it");

        // The venue.
        string meeting = S("Ambitions", "CouncilMeeting.cs");
        string find = Between(meeting, "private static bool FindVenue(Map map, Pawn chair, bool strict", "// ---------------- Talking");
        C(find.Contains("&& RoomUtil.ColonysPlace(c, map);"), "every venue the council looks at is the colony's");
        C(find.Contains("t.Faction == Faction.OfPlayer && room.ContainsCell(t.Position)") && find.Contains("if (table == null) continue;"),
            "around the dining table means the colony's own table in that room");
        C(!find.Contains("room.Cells.FirstOrDefault(x => x.Standable(map))"), "never a room's first cell for want of a table (the ruin's corner, (185, 85))");
        C(find.Contains("FreeCellNear(table.Position, map, room)") && find.Contains("x.GetRoom(map) == room"), "the spot beside the table, in the same room, not through its wall");
        C(find.Contains("c.InBounds(map) && !c.Roofed(map) && Ok(c)"), "the open-air fallback looks at roofed cells no further");
        C(meeting.Contains("public static bool SpotHolds(Map map, IntVec3 spot, Pawn chair)") && Between(meeting, "public static bool SpotHolds", ";").Contains("RoomUtil.ColonysPlace(spot, map)"),
            "a saved spot holds only while it is the colony's");

        // A spot saved before the fix is looked for again, before anyone is called to it.
        string amb = S("Ambitions", "Ambitions.cs");
        C(amb.Contains("private static bool VenueStillGood(CouncilMeeting m, Pawn chair) => !m.venue.NullOrEmpty() && CouncilMeeting.SpotHolds(m.map, m.spot, chair);"),
            "a meeting starts at the colony's place, or finds it first");
        string remind = Between(amb, "m.reminded = true;", "Tell.Message(");
        C(remind.Contains("!RoomUtil.ColonysPlace(m.spot, m.map)") && remind.Contains("CouncilMeeting.FindVenue(m.map, m.chair, out var spot, out var venue)"),
            "the hour's reminder points where the council will sit");
        string elect = S("Offices", "OfficesElection.cs");
        C(Between(elect, "private string WhyNotGather(", "private static bool EveningOver").Contains("if (!CouncilMeeting.SpotHolds(map, e.spot, chair))"),
            "the hustings and the count gather at the colony's place, or find it first");
        string polls = Between(elect, "private void CallToPolls(Election e)", "[Unsaved] private bool pollsAnnounced;");
        C(polls.Contains("|| !RoomUtil.ColonysPlace(e.spot, map))") && polls.Contains("if (e.spot.IsValid && spot != e.spot) pollsAnnounced = false;"),
            "the polls move to the colony's table and the message about them goes out again, pointing there");
        int moved = polls.IndexOf("pollsAnnounced = false;", StringComparison.Ordinal), said = polls.IndexOf("if (!pollsAnnounced)", StringComparison.Ordinal);
        C(moved > 0 && said > moved, "the polls' place is settled before the message is sent");
        string vote = S("Offices", "ElectionGathering.cs");
        C(vote.Contains("(!e.spot.IsValid || e.spot == at)") && vote.Contains("!Open(pawn, job.targetA.Cell)"), "a voter on the way to the old place turns back, and is called to the new one");

        // Every message about a meeting or the vote points at the venue they name.
        C(Regex.Matches(amb, @"new LookTargets\(new TargetInfo\(m\.spot, m\.map\)\)").Count >= 2 && amb.Contains("new LookTargets(new TargetInfo(spot, map))"),
            "the meeting's announcement, reminder and summons point at its spot");
        C(Regex.Matches(elect, @"new LookTargets\(new TargetInfo\(e\.spot, (e\.)?map\)\)").Count >= 4, "the election's letter, hustings, polls and count point at its spot");

        // No meeting is promised while the colony works at an ambition: the clock slides it a day at a time until the
        // ambition ends, so "Council meeting in 14 hours" never came.
        C(MeetingMath.TicksUntilMeeting(-1, 1000, false) == -1, "no meeting set, none shown");
        C(MeetingMath.TicksUntilMeeting(61000, 1000, false) == 60000, "with no ambition under way, the time until it");
        C(MeetingMath.TicksUntilMeeting(61000, 1000, true) == -1 && MeetingMath.TicksUntilMeeting(500, 1000, true) == -1, "with an ambition under way, none is due");
        C(amb.Contains("public int TicksUntilMeeting => MeetingMath.TicksUntilMeeting(nextMeetingTick, Find.TickManager.TicksGame, active != null);"),
            "the council's own count goes by it");
        C(amb.Contains("if (active != null && now >= nextMeetingTick) nextMeetingTick = now + GenDate.TicksPerDay;"), "(the clock that slides it, as it was)");
        C(S("Hud", "HudCouncil.cs").Contains("(called || (until >= 0 && until <= GenDate.TicksPerDay * 7))")
          && S("UI", "InboxProviders.cs").Contains("if (!called && (until < 0 || until > GenDate.TicksPerDay * 7)) continue;"),
            "the council panel's coming line and This week leave out a meeting that is not due");
        return n;
    }

    private static string Between(string s, string from, string to)
    {
        int a = s.IndexOf(from, StringComparison.Ordinal);
        if (a < 0) return "";
        int b = s.IndexOf(to, a + from.Length, StringComparison.Ordinal);
        return b < 0 ? s.Substring(a) : s.Substring(a, b - a);
    }
}
