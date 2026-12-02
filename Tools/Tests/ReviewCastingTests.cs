using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of how the council's questions, the events, camps and world events pick their people and their moment
/// (docs/review-casting.md). The faults found, each kept fixed: the council's questions cast a raised undead or a ghoul (they
/// read the colony's free colonists, not its people with an inner life); an event, a camp or a world event with no role of
/// its own named someone down in a sickbed or in a mental break as the one who met the visitors; a seat's holder in a mental
/// break spoke in its question; a colonist walking out to set off for a season was cast meanwhile; a question asked without
/// force (the kin in the cells, the help sent home, a camp's trouble) came in the middle of a raid; a baby could be the
/// convalescent up too soon, and read a teen's lines; and two answers given within hours promised the same goods.
/// </summary>
public static class ReviewCastingTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of casting: " + what);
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

        var dilemmas = Code("Dilemmas/Dilemmas.cs");
        var facts = Code("Lean/MapFacts.cs");
        var happening = Code("Happenings/IncidentWorker_Happening.cs");

        // ---- Only people with an inner life are cast in the council's questions ----
        C(Between(dilemmas, "public virtual bool TryCast(Map map, out DilemmaContext ctx)", "public virtual void AddTags(").Contains("var pawns = MapFacts.PeopleOf(map);"),
            "the council's own way of casting (most of its questions) reads the colony's people with an inner life, not its free colonists (a raised undead or a ghoul was asked about)");
        string[] councilFiles =
        {
            "Strangers/Strangers.cs", "Nature/StrangeTreeCouncil.cs", "Nature/LandCouncil.cs", "Animals/AnimalDilemmas.cs", "Social/FamilyGuardians.cs",
            "CouncilLife/EverydayQuestions.cs", "CouncilLife/StepDown.cs"
        };
        var residents = Directory.GetFiles(Path.Combine(src, "Dilemmas"), "*.cs").Select(f => Path.GetRelativePath(src, f)).Concat(councilFiles)
            .Where(f => Code(f).Contains("MapFacts.ResidentsOf(")).ToList();
        C(residents.Count == 0, "no council question's own casting reads the free colonists without the inner life (" + string.Join(", ", residents) + ")");
        var allows = Between(dilemmas, "public bool Allows(Pawn p, Pawn a)", "public class DilemmaOption");
        C(allows.IndexOf("if (!People.HasInnerLife(p) || People.SettingOut(p)) return false;", StringComparison.Ordinal) > allows.IndexOf("MapFacts.QuestLodger(p)) return false;", StringComparison.Ordinal)
          && allows.Contains("MapFacts.QuestLodger(p)) return false;"),
            "every role, whatever list its worker casts from (the coming of age's teacher and a secret's other read the free colonists), takes only a person, never one setting out");
        C(dilemmas.Contains("public IEnumerable<Pawn> Colonists => map == null ? Enumerable.Empty<Pawn>() : MapFacts.PeopleOf(map);"),
            "everyone at home, the others and an answer's helper are drawn from the same people (the helper who sat up with the sick could be a raised undead)");
        C(Between(dilemmas, "private int Interval()", "public bool TryFire(").Contains("p.needs?.mood != null && People.HasInnerLife(p) && Ours(p)"),
            "the schedule's mood of the colony leaves out a raised undead, whose mood is pinned at full and brought the questions sooner");
        C(Code("Dilemmas/DilemmaWorkers_Variety3.cs").Contains("MapFacts.PeopleOf(map).Where(IncidentWorker_Happening.GrownAndUp).ToList();"),
            "the grown-ups the newer questions and events cast (VarietyThree.Grown) are people, up and in their right mind");

        // ---- Never one walking out to set off ----
        C(ReviewCastingMath.SettingOut("Rimfolk_PEv2_SetOut") && ReviewCastingMath.SettingOut("Rimfolk_EnvoySetOut") && ReviewCastingMath.SettingOut("Rimfolk_RiderSetOut"),
            "a season away or a far errand, an envoy to a town and the post's rider walking to the edge are setting out");
        C(!ReviewCastingMath.SettingOut(null) && !ReviewCastingMath.SettingOut("Goto") && !ReviewCastingMath.SettingOut("Council_PlayOutCarry"),
            "nothing else is (an errand's walk to the gate, an ordinary walk)");
        var jobDefs = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories).SelectMany(f =>
        {
            try
            {
                return XDocument.Load(f).Descendants("JobDef").Select(d => (string)d.Element("defName")).Where(x => x != null).ToList();
            }
            catch (Exception)
            {
                return new System.Collections.Generic.List<string>();
            }
        }).ToHashSet();
        var missing = ReviewCastingMath.SetOutJobs.Where(j => !jobDefs.Contains(j)).ToList();
        C(missing.Count == 0, "every job of setting out is one of the mod's own jobs (" + string.Join(", ", missing) + ")");
        C(Between(Code("People.cs"), "public static bool SettingOut(Pawn p)", "private static bool deadLooked;").Contains("if (ReviewCastingMath.SettingOut(p.CurJobDef?.defName)) return true;"),
            "one of the colony on such a job is setting out (and one with it queued after packing: the second part)");
        C(Between(facts, "private List<Pawn> PeopleNow()", "// ---------------- The colony").Contains("if (People.HasInnerLife(from[i]) && !People.SettingOut(from[i]))"),
            "the people at home the questions and events cast leave out one walking to the edge (the season's colonist was asked about as they left)");

        // ---- An event's own one: up and in their right mind ----
        C(ReviewCastingMath.MayBeNamed(false, false, false), "a grown-up up and about may be named by an event");
        C(!ReviewCastingMath.MayBeNamed(true, false, false), "never a child, as before");
        C(!ReviewCastingMath.MayBeNamed(false, true, false), "never someone down (in a sickbed after a raid, named as the one who went to the gate)");
        C(!ReviewCastingMath.MayBeNamed(false, false, true), "never someone in a mental break");
        C(happening.Contains("public static bool GrownAndUp(Pawn p) => p != null && ReviewCastingMath.MayBeNamed(p.DevelopmentalStage.Juvenile(), p.Downed, p.InMentalState);")
          && happening.Contains("ctx.a = ext.colonist != null ? PickA(pawns, ext) : pawns.Where(GrownAndUp).RandomElementWithFallback();"),
            "an event with no role of its own names one up and in their right mind");
        var bare = new Regex(@"Colonists\((ctx\.)?map\)\.Where\(p => !p\.DevelopmentalStage\.Juvenile\(\)\)");
        var left = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !f.EndsWith("Debug.cs", StringComparison.Ordinal) && bare.IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName).ToList();
        C(left.Count == 0, "no event, camp or world event names any grown-up at all, down or in a break (" + string.Join(", ", left) + ")");
        int named = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
            .Sum(f => Regex.Matches(File.ReadAllText(f), @"\.Where\((IncidentWorker_Happening\.)?GrownAndUp\)|IncidentWorker_Happening\.OneToName\(map\)").Count);
        C(named >= 37, "the events, camps and world events that had (" + named + ")");
        C(happening.Contains("return pawns.Where(GrownAndUp).RandomElementWithFallback() ?? pawns.Where(p => !p.DevelopmentalStage.Juvenile()).RandomElementWithFallback();"),
            "a world event, which goes ahead whoever is at home, names one up and about first, and any grown-up as before when nobody is (never nobody at all)");
        C(Code("Happenings/Workers_Visitors2.cs").Contains("protected static List<Pawn> Grown(Map map) => Colonists(map).Where(GrownAndUp).ToList();"),
            "the visitors' grown-ups are too");
        C(Between(Code("Offices/SeatCalls.cs"), "public static Pawn HolderFor(DilemmaContext ctx)", "public static void AddTags(").Contains("h.Downed || h.InMentalState) return null;"),
            "a seat's holder in a mental break doesn't speak in its question");

        // ---- A question waits out a fight, whoever asks ----
        var tryFire = Between(dilemmas, "public bool TryFire(bool force", "public static bool IsSeasonalCustom");
        C(tryFire.Contains("bool fight = MapFacts.ThreatOn(map);") && !tryFire.Contains("force && MapFacts.ThreatOn(map)"),
            "a question asked without force (the kin in the cells, the help sent home, a camp's trouble) waits out a fight too; it came in the middle of a raid");
        var family = Between(Code("Social/Family.cs"), "private static void KinAmongRaiders(", "private static readonly HashSet<int> asked");
        int wait = family.IndexOf("if (MapFacts.ThreatOn(map)) return;", StringComparison.Ordinal);
        int add = family.IndexOf("if (asked.Contains(x.thingIDNumber)) continue;", StringComparison.Ordinal);
        C(wait >= 0 && add > wait, "a raider of a colonist's kin taken in the fight is looked at once it is over, not marked as looked at while the question waits");

        // ---- Babies ----
        C(Between(Code("Health/HealthWorkers.cs"), "public class DilemmaWorker_Convalescent", "public class DilemmaWorker_FamilySurgery").Contains("ctx.a.DevelopmentalStage.Baby()) return false;"),
            "a baby is never the convalescent up and about too soon (carrying sacks, sneaking out to play)");
        C(Code("Flavor.cs").Contains("else if (p.ageTracker != null && !p.DevelopmentalStage.Baby() && HumanAge(p) < 20f) tags.Add(\"teen\");"),
            "a baby never reads a teen's lines (under twenty years and not a child: a baby was a teen)");

        // ---- Goods promised twice ----
        C(ReviewCastingMath.Owed(60, 0, 0) == 60 && ReviewCastingMath.Owed(60, 20, 0) == 40, "an errand still owes what it hasn't handed over");
        C(ReviewCastingMath.Owed(60, 0, 60) == 0 && ReviewCastingMath.Owed(60, 20, 30) == 10,
            "less what is in the carrier's hands, off the shelves already (or it would count twice while carried)");
        C(ReviewCastingMath.Owed(60, 80, 0) == 0 && ReviewCastingMath.Owed(0, 0, 5) == 0, "never below nothing");
        C(ReviewCastingMath.Free(100, 60) == 40 && ReviewCastingMath.Free(50, 60) == 0 && ReviewCastingMath.Free(50, 0) == 50, "what is free is what the stores hold less what is promised");
        C(ReviewCastingMath.Why(100, 0, 60) == null && ReviewCastingMath.Why(100, 40, 60) == null, "an answer with enough left is given as before");
        C(ReviewCastingMath.Why(100, 60, 60) == ReviewCastingMath.Promised,
            "a second answer within hours of the first can't give the same silver: what is left is too little (the first answer's errand or courier has yet to take its share)");
        C(ReviewCastingMath.Why(40, 0, 60) == ReviewCastingMath.Short && ReviewCastingMath.Why(40, 30, 60) == ReviewCastingMath.Short,
            "too little in the stores at all says so, as before");
        var carry = Code("PlayOut/PlayCarry.cs");
        var promised = Between(carry, "public static int Promised(Map map, string what, ThingDef def)", "public static string Why(");
        C(promised.Contains("if (p == null || p.state == PlayState.Done || p.map != map) continue;") && promised.Contains("if (p.kind != PlayKind.Carry || !Same(key, keyDef, KeyOf(p.what, p.thing), DefOf(p.what, p.thing))) continue;")
          && promised.Contains("ReviewCastingMath.Owed(p.amount, p.tally,"),
            "what an errand still to happen or under way owes, of the same goods on the same map");
        C(promised.Contains("if (t == null || t.settled || !t.Takes || t.map != map) continue;") && promised.Contains("if (Same(key, keyDef, KeyOf(t.what, t.def), DefOf(t.what, t.def))) n += t.LeftToTake;"),
            "and what a courier still to come, or fetching the rest, has yet to take (an errand's courier waiting at the gate is counted by the errand)");
        C(Between(carry, "public static string KeyOf(string what, ThingDef def)", "public static int Promised(").Contains("var d = DefOf(what, def);"),
            "goods are counted by one word: silver as silver whichever answer says it");
        C(Between(Code("PlayOut/PlayOutGroupEffects.cs"), "public class DilemmaEffect_CarryOut", "public override void Apply(").Contains("PlayCarry.Why(map, what, def, PlayCarry.Stocked(map, what, def), need, out int promised)"),
            "an errand's answer is greyed out by what is left");
        C(Between(dilemmas, "public class DilemmaEffect_Consume", "public override bool ChanceEach").Contains("PlayCarry.Why(ctx.map, what, what.NullOrEmpty() ? ctx.thing : null, Have(ctx), need, out int promised)"),
            "so is an answer that takes goods from the stores");
        C(Code("Dilemmas/DilemmaChoices.cs").Contains("PlayCarry.Why(ctx.map, what, null, Have(ctx), need, out promised)"),
            "and one that asks for so much in the stores");
        C(Between(carry, "public static int Stocked(Map map, string what, ThingDef def)", "public static string KeyOf(").Contains("return Stock(map, what, def).Sum(t => t.stackCount);"),
            "the stores' own count is kept for the errand itself, which would see its own share as gone (PlayCarry.Stocked: the second part made PlayCarry.Have leave out what is promised)");
        var keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_ReviewCasting.xml"));
        C(keyed.Contains("<CC_RC_Promised>") && keyed.Contains("{0}") && keyed.Contains("{1}") && keyed.Contains("{2}") && ReviewCastingMath.Promised == "CC_RC_Promised",
            "the greyed answer says how much is promised already");

        return n;
    }
}
