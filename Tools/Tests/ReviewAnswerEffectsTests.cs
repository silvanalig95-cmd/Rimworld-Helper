using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of the answers' shared effects (docs/review-answer-effects.md): the library of effects the council's questions,
/// the events, camps and world events answer through, read against the game. The faults found, each kept fixed: a work party
/// for the woodpile marking trees to fell while someone at home holds felling wrong; a work party patching the roofs roofing
/// over a walled yard, a garden or a field; a patch of seed sown over the colony's own crop in its field, the grown plants
/// wiped for seedlings; a feast's answer counting the stores' meals otherwise than the feast serves them; a lesson for a
/// student from outside that never happened; work handed to someone no longer at home to take it.
/// </summary>
public static class ReviewAnswerEffectsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the answers' effects: " + what);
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

        var work = Code("PlayOut/PlayWork.cs");
        var things = Code("PlayOut/OnMapThings.cs");
        var effects = Code("PlayOut/PlayOutEffects.cs");
        var tracker = Code("PlayOut/PlayOutTracker.cs");
        var jobs = Code("PlayOut/PlayOutJobs.cs");
        var plays = Code("PlayOut/PlayOuts.cs");
        var shifts = Code("Dilemmas/AnswerShifts.cs");
        var variety = Code("Dilemmas/DilemmaWorkers_Variety.cs");
        var keys = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_PlayOut.xml"));

        // ---- The woodpile: no tree marked while felling is held wrong at home ----
        var fell = Between(work, "private static Job FellForPile(", "private static Job CarryToHeap(");
        int wrong = fell.IndexOf("R14Events.FellingWrong(map)", StringComparison.Ordinal);
        int mark = fell.IndexOf("AddDesignation(", StringComparison.Ordinal);
        C(wrong >= 0 && mark > wrong && fell.Contains("if (R14Events.FellingWrong(map)) return null;"),
            "a woodpile party marks no tree for felling while anyone at home holds felling wrong (only the feller's own faith was read), as the felling of an answer holds back");

        // ---- The roofs' gaps: only a gap, never a yard or a field ----
        C(RAEMath.RoofGap(20, 4) && RAEMath.RoofGap(100, 1) && RAEMath.RoofGap(9, 2), "a few cells open in a room's roof are a gap to patch");
        C(!RAEMath.RoofGap(20, 5) && !RAEMath.RoofGap(9, 3), "a quarter of the room open or more is the open air, as the game counts a room's warmth (Room.UsesOutdoorTemperature)");
        C(!RAEMath.RoofGap(200, 200) && !RAEMath.RoofGap(60, 60), "a walled yard, garden or pen with no roof at all is no gap (it was roofed over, up to two hundred cells of it)");
        C(!RAEMath.RoofGap(20, 0) && !RAEMath.RoofGap(0, 0), "nothing open, nothing to patch");
        var roofs = Between(work, "private static void MarkRoofs(PlayOut p)", "public static bool Ours(");
        int gap = roofs.IndexOf("RAEMath.RoofGap(room.CellCount, room.OpenRoofCount)", StringComparison.Ordinal);
        int field = roofs.IndexOf("c.GetZone(map) is Zone_Growing || c.GetEdifice(map) is Building_PlantGrower", StringComparison.Ordinal);
        int build = roofs.IndexOf("BuildRoof[c] = true", StringComparison.Ordinal);
        C(gap >= 0 && field > gap && build > field, "the roofs are patched only over a gap, and never over a field or a grower whose light comes through it");

        // ---- Seed and saplings: never over the colony's own crop ----
        C(!RAEMath.PlantKeeps(false, false, false), "wild grass or a weed gives way to a sapling or a seed, as before");
        C(RAEMath.PlantKeeps(true, false, false), "a tree never does, as before");
        C(RAEMath.PlantKeeps(false, true, false), "nor a crop someone sowed: the field's own corn was wiped for a seedling of corn");
        C(RAEMath.PlantKeeps(false, false, true), "nor a plant of the very kind being planted, already growing there");
        var ground = Between(things, "public static bool Ground(ThingDef tree, IntVec3 c, Map map)", "\n        }");
        C(ground.Contains("RAEMath.PlantKeeps(p.def.plant.IsTree, p.sown, p.def == tree)") && !ground.Contains("p.def.plant.IsTree) return false;"),
            "the ground a sapling or a seed goes in reads that rule (only a tree kept it off before)");
        C(ground.Contains("Zone_Growing g && g.GetPlantDefToGrow() == tree") && !ground.Contains("c.GetZone(map) != null ||"),
            "a field set to this very plant is still ground to plant in (the bed of healing herbs, review of round 11)");
        var patch = Between(things, "private static List<IntVec3> Patch(Map map, ThingDef crop, bool outOfWay)", "public static void Fence(");
        C(patch.Contains("b.InBounds(map) && b.GetZone(map) == null && DilemmaEffect_Plant.Ground(crop, b, map)"),
            "the patch \"just outside the fields\" is never in a field (the biggest field's own cells were the richest soil nearest its middle)");

        // ---- The feast's meals counted as the feast counts them ----
        var feast = Between(effects, "public class DilemmaEffect_Feast", "public class DilemmaEffect_Bonfire");
        var costs = Between(feast, "protected override void Costs(", "public DilemmaEffect_Feast()");
        C(costs.Contains("int meals = PlaySpots.CountMeals(ctx.map);") && !costs.Contains("GetCountIn("),
            "a feast's answer says the meals the stores hold as the feast serves them (servings by nutrition, never paste or baby food), not the stores' count of their meals category");
        C(tracker.Contains("meals = PlaySpots.CountMeals(map);"), "the same count the feast reads when it starts");

        // ---- A lesson for a student from outside ----
        C(RAEMath.TeachWhereTheyAre(false, true), "a student from outside with one of the colony to teach them is taught where they are");
        C(!RAEMath.TeachWhereTheyAre(true, true) && !RAEMath.TeachWhereTheyAre(true, false), "one of the colony goes to their teacher, as before (a visiting teacher too)");
        C(!RAEMath.TeachWhereTheyAre(false, false), "with nobody of the colony on either side there's nobody to send");
        var start = Between(tracker, "private void TryStartVisit(PlayOut p, int now)", "LocalTargetInfo target;");
        int swap = start.IndexOf("RAEMath.TeachWhereTheyAre(", StringComparison.Ordinal);
        int fallback = start.IndexOf("v.Faction != Faction.OfPlayer", StringComparison.Ordinal);
        C(swap >= 0 && fallback > swap && start.Contains("(p.visitor, p.other) = (p.other, p.visitor);") && start.Contains("p.mode = PlayOut.Teach;"),
            "the teacher goes out to them before the plan asks whether the one going is the colony's (it fell through there every time)");
        C(plays.Contains("public Pawn Learner => kind == PlayKind.Lesson && mode == Teach ? other : visitor;")
          && plays.Contains("public Pawn Teacher => kind == PlayKind.Lesson && mode == Teach ? visitor : other;"), "the plan says who learns and who teaches");
        var stay = Between(jobs, "private void Stay(int delta)", "public override void ExposeData()");
        C(stay.Contains("(play.Learner ?? pawn).skills?.GetSkill(play.skill)"), "the student learns while it lasts, not the teacher who went to them");
        C(Code("Harm/AnimalHurts.cs").Contains("var learner = p.Learner;"), "the herdmaster's lesson reads the learner the same way");
        C(keys.Contains("<CC_Play_Begin_Teach>") && keys.Contains("<CC_Play_Report_Teach>") && tracker.Contains("\"CC_Play_Begin_Teach\"") && jobs.Contains("\"CC_Play_Report_Teach\""),
            "said as teaching where they are, on the map and in the colonist's report");
        int outsiders = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(f);
            }
            catch (Exception)
            {
                continue;
            }
            outsiders += doc.Descendants("li").Count(li => (string)li.Attribute("Class") == "ColonyCouncil.DilemmaEffect_Lesson"
                                                         && (string)li.Element("student") == "X" && (string)li.Element("teacher") == "A");
        }
        C(outsiders >= 3, "the answers it is for are there: the master builder at the gate, the apprentice taught for a day, the student taken in (" + outsiders + ")");

        // ---- Work handed over only to someone at home ----
        C(RAEMath.CanTakeOver(false, true, true), "one of the colony at home takes the work handed to them");
        C(!RAEMath.CanTakeOver(false, true, false), "never one away on a caravan or at another of the colony's homes: the work stopped for days with nobody doing it");
        C(!RAEMath.CanTakeOver(false, false, true) && !RAEMath.CanTakeOver(true, true, true), "nor one carried off or gone over to another people, nor the dead");
        var hand = Between(shifts, "public bool HandOver(Map map, Pawn from, Pawn to, WorkTypeDef work, float days, string label)", "private void Add(AnswerShift s)");
        int can = hand.IndexOf("if (!CanTake(to, map)) return false;", StringComparison.Ordinal);
        int set = hand.IndexOf("from.workSettings.SetPriority(work, 0);", StringComparison.Ordinal);
        C(can >= 0 && set > can && hand.Contains("RAEMath.CanTakeOver(to.Dead, to.Faction == Faction.OfPlayer, to.MapHeld == map)"),
            "the hand-over is refused before anything is changed");
        C(Between(variety, "public class DilemmaEffect_HandOver", "public override void Describe(").Contains("AnswerShifts.CanTake(ctx.b, ctx.map)"),
            "and the answer's sheet doesn't promise one that won't happen");

        // ---- A slave freed into the colony stays (the player, 3 December 2026) ----
        // The game's emancipation sends a slave who still has a home faction back to it ("The slave will leave the map on
        // foot and return to their home faction"), so the council's "Free them into the colony" doesn't use it.
        var freed = Between(variety, "public class DilemmaEffect_Emancipate", "public static void GoHome(Pawn x)");
        C(freed.Contains("FreeIntoColony(x);") && !freed.Contains("SlaveInteractionModeDefOf.Emancipate") && !freed.Contains("JobDefOf.SlaveEmancipation"),
            "freed into the colony: made a free colonist, not the game's emancipation that sends them home");
        C(freed.Contains("x.guest.SetGuestStatus(null);") && freed.Contains("if (x.Faction != Faction.OfPlayer) x.SetFaction(Faction.OfPlayer);"),
            "the slave's status lifted, the colony's faction kept");
        string newDefs = File.ReadAllText(Path.Combine(root, "Defs", "DilemmaDefs", "Rimfolk_Dilemmas_New.xml"));
        var into = Between(newDefs, "<label>Free {X_nameDef} into the colony</label>", "</effects>");
        C(into.Contains("DilemmaEffect_Visit") && into.Contains("<to>Stranger</to>") && into.Contains("DilemmaEffect_Emancipate"),
            "their friend goes to tell them, on the map");

        return n;
    }
}
