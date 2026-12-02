using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of content rounds 8 to 10 (docs/review-rounds-8-to-10.md): the events, callers, camps, world events, the gods'
/// happenings, the council's questions, the colonists' own lives, the quests at home and the two storylines of releases
/// 0.344.0 to 0.361.0, read against what changed under them since. The faults found, each kept fixed: the prospector's look
/// for a seam inside the game's radial pattern (it logged an error each time on high ground); the cat in the stores never
/// after a beast that bursts when it dies or one hunters leave be; a lesson a visitor gives one of the colony's animals never
/// makes the visitor its master; the old fighter's weapon set down from anyone's hands and the quest never open for good;
/// the seam's share by what came out of it, never the colony's own stock; the master's last visit an heir's only with the
/// master there; the jungle cut back without the yard's grass; the lights switched off for a short night on again at first
/// light; the well-diggers' fee back when no well stands; guests and a camp up late only when they were there through the
/// night; the firebreak's trees left while someone at home holds felling wrong; any house cat of the player's mods for the
/// gods' strays; Quiet Wonders at the round's own gods' happenings and the lost caravan's sand.
/// </summary>
public static class ReviewRounds8To10Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of rounds 8 to 10: " + what);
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
        string Words(string file) => File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", file));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        // ---- The game's radial pattern holds about 56 cells of radius: a wider look logs an error every time ----
        const float Radial = 56f;
        C(R8EMath.OreReach <= Radial, "the prospector's seam is looked for inside the game's radial pattern (it was 60, an error each look on high ground)");
        var events8 = Code("Happenings/Round8Events.cs");
        C(events8.Contains("Mathf.Min(R8EMath.OreReach, GenRadial.MaxRadialPatternRadius - 1f)"), "and its look is held inside the pattern whatever the number");
        foreach (var (name, r) in new[]
                 {
                     ("the mahouts' water", R8CMath.BatheReach), ("the well's edge of the home ground", R8CMath.SiteBeyondHome), ("the seam story's look", R8LMath.SeamReach),
                     ("a fresh kill", R8LMath.KillNear), ("the ruins away from home", R9PMath.RuinsFromHome), ("the cellar's rock", R9WMath.RockReach),
                     ("the lost caravan's sand", OwnHappeningsMath.CaravanFar), ("the spring on the hillside", OwnHappeningsMath.SpringFar),
                     ("the clean ground", OwnHappeningsMath.CleanReach), ("the fire at the colony's edge", OwnHappeningsMath.FireRainNear)
                 })
            C(r > 0f && r <= Radial, $"{name}: a radial look of {r} cells, inside the game's pattern");
        // Every look of the rounds' own code with its radius written in place, inside the pattern too.
        var roundFiles = new[]
        {
            "Happenings/Round8Events.cs", "Camps/CampRound8.cs", "World/Variety/WorldRound8.cs", "Gods/OnMap/OwnRound8.cs", "Gods/OnMap/Between/BetweenRound8.cs",
            "Dilemmas/DilemmaWorkers_Round8.cs", "Arcs/Round8Lives.cs", "Arcs/Round9People.cs", "Happenings/Round9World.cs", "Dilemmas/DilemmaWorkers_Round9World.cs",
            "Gods/OnMap/OwnRound9.cs", "Gods/OnMap/Between/BetweenRound9.cs", "World/Variety/WorldRound9.cs", "Camps/CampRound9World.cs", "Missions/R10QQuests.cs",
            "Missions/Workers_MissionR10Q.cs", "Missions/Workers_MissionR10Q2.cs", "Storylines/StorylineMaster.cs", "Storylines/StorylineDeserter.cs"
        };
        int literal = 0;
        foreach (var f in roundFiles)
            foreach (Match m in Regex.Matches(Code(f), @"RadialCellsAround\([^,()]+(?:\([^()]*\))?, (\d+(?:\.\d+)?)f"))
            {
                literal++;
                C(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) <= Radial, $"{f}: a radial look of {m.Groups[1].Value} cells written in place, inside the pattern");
            }
        C(literal >= 5, "the rounds' radial looks with their radius in place are read (" + literal + ")");

        // ---- The cat in the stores: never after a beast that bursts, nor one hunters leave be ----
        C(OwnHappeningsMath.MouserPrey(0.2f, true, false), "a rat on the colony's ground is the cat's to catch");
        C(!OwnHappeningsMath.MouserPrey(0.2f, true, true) && !OwnHappeningsMath.MouserPrey(0.2f, false, false),
            "never a boomrat (its death a blast and a fire in the stores), never one the game's hunters leave be");
        C(!OwnHappeningsMath.MouserPrey(OwnHappeningsMath.MouserBodyMax + 0.1f, true, false) && !OwnHappeningsMath.MouserPrey(float.NaN, true, false), "never one too big for a cat");
        var between8 = Code("Gods/OnMap/Between/BetweenRound8.cs");
        C(between8.Contains("OwnHappeningsMath.MouserPrey(p.BodySize, p.RaceProps.canBePredatorPrey, Bursts(p))") && between8.Contains("deathAction?.workerClass?.Name.IndexOf(\"Explosion\""),
            "the vermin are read by that rule: the game's own prey flag and a death that is a blast");

        // ---- A lesson a visitor gives the colony's animal never makes the visitor its master ----
        var camps8 = Code("Camps/CampRound8.cs");
        var keep = Between(camps8, "public static void TrainKeepingMaster(", "\n        }");
        C(keep.Contains("var before = a.playerSettings?.Master;") && keep.Contains("a.training.Train(td, trainer);")
          && keep.Contains("if (after != before && after != null && after.Faction != a.Faction) a.playerSettings.Master = before;"),
            "a step of a lesson by someone not of the colony leaves the animal the master it had (the game makes whoever finishes obedience the master)");
        C(camps8.Contains("R8CCamps.TrainKeepingMaster(a, td, trainer)") && Code("Visitors/Callers.cs").Contains("R8CCamps.TrainKeepingMaster(a, td, vet)"),
            "the horse-breakers' schooling and the visiting trainer's lessons both keep the master");
        C(camps8.Contains("\"CC_R8C_School_RefundStrayed\"") && Words("Rimfolk_Round8_CampsWorld.xml").Contains("<CC_R8C_School_RefundStrayed>"),
            "an animal that would not stay at the breakers' camp is told as such, not as never brought");

        // ---- The old fighter's weapon: set down from anyone's hands, and the quest never open for good ----
        C(!R10QMath.MendStuck(0) && !R10QMath.MendStuck(R10QMath.DayTicks - 1) && R10QMath.MendStuck(R10QMath.DayTicks) && !R10QMath.MendStuck(-5000),
            "a weapon out of reach a whole day past the days is taken as it is");
        var q1 = Code("Missions/Workers_MissionR10Q.cs");
        var unstick = Between(q1, "private static void Unstick(Thing w)", "\n        }\n");
        C(unstick.Contains("Pawn_EquipmentTracker eq") && unstick.Contains("!eq.pawn.Drafted") && unstick.Contains("eq.TryDropEquipment(weapon, out _, eq.pawn.Position, true)"),
            "taken up as someone's own weapon, it is set down at their feet, kept aside again, once they are no longer drafted");
        var mend = Between(q1, "private void Mend(Mission m, Map map, int now)", "private static void Unstick");
        C(mend.Contains("if (!drafted && R10QMath.MendStuck(now - m.deadline)) Done(m, map, true, end);"),
            "the mending ends even with the weapon somewhere it can't be set down from, never out of a drafted one's hands");

        // ---- The seam's share: by what came out of the seam, never the colony's own stock ----
        C(R10QMath.SeamDue(9, 12, 0) == 9 && R10QMath.SeamDue(9, 12, 12) == 0 && R10QMath.SeamDue(9, 12, 6) == 5 && R10QMath.SeamDue(9, 12, 11) == 1,
            "their share is the share of the seam dug out (all of it dug out: all of it; none dug: nothing)");
        C(R10QMath.SeamDue(9, 0, 0) == 0 && R10QMath.SeamDue(0, 12, 0) == 0 && R10QMath.SeamDue(9, 12, 20) == 0, "nothing owed with no seam or no share");
        var share = Between(q1, "private void Share(Mission m, Map map)", "public override void Release");
        C(share.Contains("int due = R10QMath.SeamDue(g.count, m.target, R10Q.SeamLeft(map, m.cell, Ore(m)));") && share.Contains("int take = Mathf.Min(due, Missions.Count(map, g.what));"),
            "their carts take what the seam gave, from the stores, and no more");
        C(R10QMath.SeamOutcome(R10QMath.SeamDue(9, 12, 12), 9, true) == SeamEnd.None, "an undug seam is never told as dug, whatever the colony keeps of the ore");

        // ---- The master's last visit: the heir's ending only with the master there ----
        C(MasterFlow.Heir(true, false) && !MasterFlow.Heir(true, true) && !MasterFlow.Heir(false, false), "a fine piece and the master here: the heir; the master unable to come: remembered");
        C(Code("Storylines/StorylineMaster.cs").Contains("bool heir = MasterFlow.Heir(s.Has(\"fine\"), s.Has(\"noMaster\"));"),
            "the last visit's ending reads it (else the letter told of the master's evening at the colony when only their people came)");
        C(!Code("Storylines/Flows/MasterFlow.cs").Contains("after the master died at home"), "the flow's own notes say what the third part does");

        // ---- The jungle at the walls: bushes, vines and young trees, never the yard's grass ----
        var growth = Between(events8, "public static List<Plant> Overgrowth(Map map, int max)", ".Take(");
        C(growth.Contains("LandPlants.ClassOf(p.def) != LandPlants.Grass"), "the jungle cut back takes no grass from the yard, as its letter tells of vines, bushes and young trees");

        // ---- The lights switched off for a short night come on again at first light ----
        C(R8GCouncilMath.HoursToMorning(18) == 12 && R8GCouncilMath.HoursToMorning(21) == 9 && R8GCouncilMath.HoursToMorning(16) == 14,
            "asked in the evening, the lights are on again at the coming first light");
        C(R8GCouncilMath.HoursToMorning(5) == 25 && R8GCouncilMath.HoursToMorning(3) == 3 && R8GCouncilMath.HoursToMorning(6) == 24, "never on again a moment after they went off");
        var timed = Code("PlayOut/OnMapTimed.cs");
        C(timed.Contains("R8GLights\n    }") && timed.Contains("case TimedKind.R8GLights: return R8GLightsBack.Step(k, now);") && timed.Contains("R8GLightsBack.End(k);"),
            "the lights kept on the map till morning (the frame's own timed things: saved, looked at, ended)");
        var council8 = Code("Dilemmas/DilemmaWorkers_Round8.cs");
        var lightsOut = Between(council8, "public class DilemmaEffect_R8GLightsOut", "public static class R8GLightsBack");
        C(lightsOut.Contains("kind = TimedKind.R8GLights") && lightsOut.Contains("until = R8GLightsBack.Morning(map)"), "switching them off keeps them for the morning");
        var back = Between(council8, "public static class R8GLightsBack", "// R8G-C9");
        C(back.Contains("if (t == null || !t.Spawned || t.Map != k.map || Wanted(t)) continue;") && back.Contains("Want(t, true);"),
            "at first light each still off is marked to be switched on by hand, one already on left as it is");
        var words8 = Words("Rimfolk_Round8_GodsCouncil.xml");
        C(words8.Contains("switched off by hand for the night, and on again at first light") && words8.Contains("<CC_R8G_LightsBack>"), "the answer's words say it is for the night");

        // ---- The well-diggers: the fee back when no well stands ----
        var leaving = Between(camps8, "public override void Leaving(Camp c)", "public override void AddMarks");
        C(leaving.Contains("st.turns > 0 ? \"CC_R8C_Well_RefundUnfinished\" : \"CC_R8C_Well_Refund\"") && !leaving.Contains("if (st.turns > 0) return;"),
            "begun and left unfinished, the colony's silver is carried back (it kept the silver and gave nothing)");
        C(Words("Rimfolk_Round8_CampsWorld.xml").Contains("<CC_R8C_Well_RefundUnfinished>"), "and it is said");

        // ---- Guests and a camp up late: only those here through the night ----
        C(R8EMath.HereOvernight(9 * 2500, 7) && !R8EMath.HereOvernight(9 * 2500 - 1, 7) && R8EMath.HereOvernight(0, R8EMath.NightFrom),
            "on the map since the night began (a trader come at first light kept nobody awake)");
        C(events8.Contains("R8EMath.HereOvernight(now - x.spawnedTick, hour)") && events8.Contains("c.arrivedTick < 0 || !R8EMath.HereOvernight(now - c.arrivedTick, hour)"),
            "both troubles read when the guests and the camp came");

        // ---- The snow road leaves the snow-clearing area when it is over ----
        var q2 = Code("Missions/Workers_MissionR10Q2.cs");
        var road = Between(q2, "public class HappeningWorker_MissionR10QSnowRoad", "public override LookTargets Targets");
        C(road.Contains("public override void Release(Mission m)") && road.Contains("if (area[c] && (home == null || !home[c]))") && road.Contains("area[c] = false;"),
            "the road's cells out of the snow-clearing area once the quest is over (its cleaners no longer walk to the edge of the land after every snowfall), the home area's left as they are");
        C(File.ReadAllText(Path.Combine(root, "Defs", "MissionDefs", "Rimfolk_Round10_Quests.xml")).Contains("Once it is over, the road is taken out of the snow-clearing area again."),
            "and the terms say so");

        // ---- The cellar and the seam are never dug through a wall of the colony's home ----
        var council9 = Code("Dilemmas/DilemmaWorkers_Round9World.cs");
        var opens = Between(council9, "public static bool OpensOnto(Map map, IntVec3 c, Room only, out Room side)", "\n        }\n");
        C(opens.Contains("if (!n.InBounds(map) || !n.Standable(map)) continue;") && opens.Contains("else if (room != side) return true;"),
            "rock that borders open ground of two places (a room and the outside, two rooms) is a wall between them");
        var cellar = Between(council9, "public static List<IntVec3> CellarCells(Map map, int max)", "// ---------------- C5");
        C(cellar.Contains("OpensOnto(map, c, null, out from) || from == null") && cellar.Contains("OpensOnto(map, c, from, out _)"),
            "the cold room is dug into the hill from one side only, never through a wall of a mountain home (two layers of it included)");
        var questsCode = Code("Missions/R10QQuests.cs");
        C(questsCode.Contains("if (SeamRock(map, rock).Count < cells) continue;") && questsCode.Contains("foreach (var c in SeamRock(map, spot).Take(n).ToList())")
          && Between(questsCode, "public static List<IntVec3> SeamRock(Map map, IntVec3 spot)", "public static List<IntVec3> PlaceSeam").Contains("!R9WCouncil.OpensOnto(map, x, side, out _)"),
            "the prospector's seam lies only in rock that opens onto the face's own side, never into another room or a cave");

        // ---- The travellers' fire takes no more logs than it holds ----
        C(R8GCouncilMath.FireLogs(30, 20f) == 20 && R8GCouncilMath.FireLogs(30, 50f) == 30 && R8GCouncilMath.FireLogs(30, float.NaN) == 30 && R8GCouncilMath.FireLogs(30, 0f) == 30,
            "the travellers' fire takes the logs it can burn (the game's campfire holds twenty; ten more vanished from the stores)");
        C(council8.Contains("private int Logs => R8GCouncilMath.FireLogs(wood,") && council8.Contains("int logs = Logs, need = logs;"), "the fire's answer reads it, in its words and its taking");

        // ---- The firebreak leaves its trees while someone at home holds felling wrong ----
        C(Between(q2, "public static bool Cuttable(Map map, Plant p)", "public static int Plants").Contains("!R8E.TreesAllowed(map)"),
            "the firebreak's strip marks no tree for cutting while someone at home holds felling wrong, as the jungle cut back does");

        // ---- The gods' strays: any house cat of the player's mods ----
        C(OwnHappeningsMath.HouseCat("Cat", "cat", 0.32f) && OwnHappeningsMath.HouseCat("AEXP_CatAbyssinian", "abyssinian cat", 0.32f)
          && OwnHappeningsMath.HouseCat("AEXP_CatNorwegianForest", "norwegian forest cat", 0.66f), "the game's cat and the mods' breeds are house cats");
        C(!OwnHappeningsMath.HouseCat("Cat_Scimitar", "scimitar cat", 1.3f) && !OwnHappeningsMath.HouseCat("BotchJob_UndeadCat", "undead cat", 0.4f)
          && !OwnHappeningsMath.HouseCat("Lynx", "lynx", 0.7f), "never a great hunting cat, an undead one or a wild cat of another name");
        var racesPath = Path.Combine(root, "docs", "player-mods", "races.tsv");
        if (File.Exists(racesPath))
        {
            int cats = File.ReadAllLines(racesPath).Skip(1).Select(l => l.Split('\t')).Count(c => c.Length > 5 && c[2] == "yes" && c[4] == "animal"
                && OwnHappeningsMath.HouseCat(c[0], c[3], float.TryParse(c[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var b) ? b : float.NaN));
            C(cats >= 2, "the player's enabled mods bring house cats beside the game's (" + cats + ")");
        }
        var seven = Code("Gods/OnMap/OwnSeven.cs");
        C(seven.Contains("public static PawnKindDef StrayCatKind()") && seven.Contains("OwnHappeningsMath.HouseCat(k.race.defName, k.race.label, k.race.race.baseBodySize)")
          && Between(seven, "public static Pawn StrayCat(Map map, IntVec3 toward)", "GenSpawn").Contains("var kind = StrayCatKind();"), "a stray in from the edge is any of them");
        var own9 = Code("Gods/OnMap/OwnRound9.cs");
        C(Between(own9, "public static bool StrayCat(", "GenSpawn").Contains("var kind = OwnHappenings.StrayCatKind();") && !own9.Contains("GetNamedSilentFail(\"Cat\")"),
            "the cat on the doorstep is any of them too");

        // ---- Quiet Wonders at round 8's own happenings of the gods ----
        var own8 = Code("Gods/OnMap/OwnRound8.cs");
        foreach (var god in new[] { "Murmur", "Mog", "Hush", "Hollin", "Ducat" })
            C(Regex.IsMatch(own8, @"OwnHappenings\.Glow\([^;]*, """ + god + @"""\);"), $"{god}'s happening shows the god's own look where Quiet Wonders is on");
        C(own8.Contains("if (!QWSweep.Dust(map, at, 1.4f))"), "the sand blowing off the lost caravan's packs is Quiet Wonders' dust, the game's puffs as the fallback");

        return n;
    }
}
