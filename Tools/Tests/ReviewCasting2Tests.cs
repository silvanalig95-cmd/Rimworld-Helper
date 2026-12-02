using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The second part of the review of casting (docs/review-casting.md, "Second part"): the social events, the colony's
/// moments and the outsiders' talk, the camps' good turns, the envoys packing, the goods the events read and the second
/// person an answer needs. The faults found, each kept fixed: the day's social events, two of the council's family
/// questions, the outsiders' talk and the comet's stargazer cast a raised undead or a ghoul; the colony's moments and the
/// moving-on questions cast one walking out to set off, and a gathering pulled them off the road; a baby raised a toast,
/// sat with its mother, gave up its room or admired a try-out; a child outsider was a teen in the talk; a camp's good turn
/// named a child; an envoy packing for the road was cast; about a hundred of the events' own checks read goods already
/// promised as still in the stores; and an answer that needs B to walk, sit with someone or teach could be given after B
/// died.
/// </summary>
public static class ReviewCasting2Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of casting, second part: " + what);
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

        // ---- The social events and the colony's moments: only people, never one setting out ----
        C(Code("Social/SocialEvents.cs").Contains("MapFacts.PeopleOf(map).Where(p => !p.DevelopmentalStage.Baby() && !p.Downed && !p.InMentalState && !p.Drafted).ToList();"),
            "the day's social events cast from the colony's people (a ghoul had a late-night talk; the free colonists were read)");
        C(!Code("Social/FamilyNames.cs").Contains("MapFacts.ResidentsOf(") && !Code("Social/WeddingPlans.cs").Contains("MapFacts.ResidentsOf("),
            "the council's family questions in Social/ (a shared name, a wedding's plans) cast from the colony's people, as its other questions do");
        var wedding = Between(Code("Social/WeddingPlans.cs"), "public class DilemmaWorker_WeddingPlans", "public class DilemmaEffect_PlanWedding");
        C(wedding.Contains("var people = MapFacts.PeopleOf(map);") && wedding.Contains("if (b == null || !people.Contains(b)) continue;"),
            "both of the engaged couple are of the colony's people at home (an undead's betrothed, or one walking out to set off, was asked about)");
        C(Code("Social/WeddingPlans.cs").Contains("var friend = MapFacts.PeopleOf(map).Where(o => o != x && o != y && !o.DevelopmentalStage.Baby() && o.relations != null)"),
            "the friend who raises the toast at a quiet wedding is one of the colony's people, never a baby");
        C(Between(Code("Social/MovingOn.cs"), "public static bool Could(Pawn p)", "public static bool Spare(").Contains("&& !People.SettingOut(p);"),
            "nobody walking out to set off for a season is asked whether they want to leave the colony");
        C(Code("Social/MovingOnHeld.cs").Contains("m.b = MapFacts.PeopleOf(map).Where(o => o != p && !o.DevelopmentalStage.Juvenile() && MovingOnHeld.HasOwnRoom(o)"),
            "the one who gives up their room is a grown-up of the colony's people (a child, a baby or a raised undead with a room was named)");
        var sitter = Between(Code("Social/FamilyLife.cs"), "var sitter =", "if (sitter == null) return;");
        C(sitter.Contains("!s.Downed && !s.InMentalState && !s.DevelopmentalStage.Baby()"),
            "the one who sits with an expecting mother can walk over: never her baby (first as family) or someone in a mental break, with whom nobody came");
        C(Code("Aspirations/GoalRewards.cs").Contains("People.HasInnerLife(o) && !o.DevelopmentalStage.Baby() && o.relations != null")
          && Code("ColonyLife/ModAims.cs").Contains("People.HasInnerLife(o) && !o.DevelopmentalStage.Baby() && o.relations != null"),
            "a toast to a life goal or an aim of a mod's is never raised by a baby (family, often the fondest, it raised the cup at supper)");
        C(Code("ColonyLife/TryOuts.cs").Contains("Together.Can(p, o) && People.HasInnerLife(o) && !o.DevelopmentalStage.Baby()"),
            "the friend who admires a try-out aloud is a person, never a baby");
        C(Between(Code("Touches/VisualTouches.cs"), "private static bool Idle(Pawn p)", "private bool AmbientLine(").Contains("People.HasInnerLife(p)"),
            "the comet's stargazer is one of the colony's people (a raised undead's mood is pinned at full, and it was sent to gaze)");
        C(Code("Social/Talk/TalkScene.cs").Contains("if (p == null || p.Dead || !People.HasInnerLife(p)) continue;"),
            "the colony's talk names no raised undead or ghoul as its newcomer or its best cook");
        C(Code("Strangers/Encounters.cs").Contains("var colonists = MapFacts.PeopleOf(map)") && Code("Strangers/Nuisances.cs").Contains("var colonists = MapFacts.PeopleOf(map)"),
            "the encounters with strangers and the small nuisances cast from the colony's people (never one walking out to set off)");
        var able = Between(Code("Social/Together.cs"), "public static bool Able(Pawn p)", "public static bool Can(");
        C(able.Contains("&& !People.SettingOut(p);"), "no moment between two stops one packing or walking out to set off");

        // ---- The outsiders' talk ----
        C(Between(Code("Outsiders/OutsiderTalk.cs"), "private static bool FreeColonist(Pawn c)", "private static bool FreeOutsider(").Contains("!People.HasInnerLife(c)) return false;")
          && Between(Code("Outsiders/OutsiderAuto.cs"), "private static bool FreeColonist(Pawn c, int now)", "private static bool AtLeisure(").Contains("!People.HasInnerLife(c)) return false;"),
            "the colonist who chats with a visitor, by themselves or at the colony's word, is a person (a raised undead or a ghoul talked with the traders)");
        C(Code("Outsiders/OutsiderOutcomes.cs").Contains("!p.DevelopmentalStage.Baby() && People.HasInnerLife(p) && PlayOuts.CanJoin(p)"),
            "those who come to watch a bout and cheer are people");
        C(ReviewCastingMath.Teen(false, 15f) && !ReviewCastingMath.Teen(true, 8f) && !ReviewCastingMath.Teen(true, 2f) && !ReviewCastingMath.Teen(false, 25f),
            "an outsider is a teen in the talk under twenty and grown past childhood, never a child");
        C(Code("Text/Facts/FactsWho.cs").Contains("else if (ReviewCastingMath.Teen(x.DevelopmentalStage.Juvenile(), age)) f.themTags.Add(\"teen\");"),
            "a child outsider never says a teen's line (\"I'm not a child, whatever they tell you\")");

        // ---- The camps' good turns ----
        var help = new Regex(@"HelpText\([^;]*(colonists\.RandomElement|Colonists\(map\)\.RandomElement)");
        var any = Directory.GetFiles(Path.Combine(src, "Camps"), "*.cs").Where(f => help.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToList();
        C(any.Count == 0, "no camp's good turn names any colonist at all (" + string.Join(", ", any) + ")");
        int named = Directory.GetFiles(Path.Combine(src, "Camps"), "*.cs").Sum(f => Regex.Matches(File.ReadAllText(f), @"IncidentWorker_Happening\.OneToName\(map\)").Count);
        C(named >= 6, "the fishers' and salvagers' good turn, the blessing, the show, the song, the survey and what a camp carried over name a grown-up up and about (" + named + ")");
        C(Code("Camps/Camp.cs").Contains("var colonist = a ?? home?.FirstOrDefault(IncidentWorker_Happening.GrownAndUp) ?? home?.FirstOrDefault(p => !p.DevelopmentalStage.Juvenile());"),
            "a camp's words with nobody named name a grown-up, not the first colonist of all (a baby)");
        C(Code("Camps/CampKinds.cs").Contains("var listener = colonists.Where(c => !c.DevelopmentalStage.Baby() && here.Any(h => Together.Can(h, c)))"),
            "the news of the road is never told to a baby crawling by the camp's fire");

        // ---- Packing for the road ----
        var settingOut = Between(Code("People.cs"), "public static bool SettingOut(Pawn p)", "private static bool deadLooked;");
        C(settingOut.Contains("var queue = p.jobs?.jobQueue;") && settingOut.Contains("if (queue == null || queue.Count == 0) return false;")
          && settingOut.Contains("ReviewCastingMath.SettingOut(q?.job?.def?.defName)"),
            "one packing food for the road with the walk out queued after it (an envoy, a ward) is setting out too; the queue is read only when it holds anything");
        C(Between(Code("PlayOut/PlayOuts.cs"), "public static bool CanJoin(Pawn p)", "public static bool Interruptible(").Contains("if (JourneyBook.Excused(p) || People.SettingOut(p)) return false;"),
            "no gathering, helper or errand takes one packing or walking out to set off (a feast they were asked to before pulled them off the road)");

        // ---- Goods the events read ----
        var carry = Code("PlayOut/PlayCarry.cs");
        C(Between(carry, "public static int Have(Map map, string what, ThingDef def)", "public static int Stocked(").Contains("return Parts(what) != null ? stocked : ReviewCastingMath.Free(stocked, Promised(map, what, def));"),
            "what an event, a letter or a council's own check reads of the stores leaves out what an answer given already promised (worked out once for the check)");
        C(Between(carry, "public static int Stocked(Map map, string what, ThingDef def)", "public static string KeyOf(").Contains("return Stock(map, what, def).Sum(t => t.stackCount);"),
            "the shelves as they stand are still read where the promise is the reader's own");
        var variety = Code("Happenings/Workers_Variety.cs");
        C(variety.Contains("public static int InStores(Map map, ThingDef def) => map == null || def == null ? 0 : ReviewCastingMath.Free(Stocked(map, def), PlayCarry.Promised(map, null, def));"),
            "the events' own count of a thing in the stores leaves out what is promised too");
        C(Code("PlayOut/PlayGroups.cs").Contains("if (PlayCarry.Stocked(p.map, p.what, p.thing) <= 0) t.Fallback(") && Code("PlayOut/PlayGroups.cs").Contains("if (PlayCarry.Stocked(p.map, p.what, p.thing) <= 0) Finish(")
          && !Code("PlayOut/PlayGroups.cs").Contains("PlayCarry.Have("),
            "an errand reads its own goods on the shelves as they stand (its own share would read as gone, and it would give up at once)");
        C(Code("PlayOut/PlayOutGroupEffects.cs").Contains("PlayCarry.Why(map, what, def, PlayCarry.Stocked(map, what, def), need, out int promised)"),
            "an errand's answer weighs the shelves as they stand against what is promised, once");
        var work = Between(Code("Peoples/Events7/WorkThatStays.cs"), "private static bool Fetch(Camp c, WorkState st, int count)", "return true;");
        C(work.Contains("int before = VarietyUtil.Stocked(c.map, mat);") && work.Contains("before - VarietyUtil.Stocked(c.map, mat) >= count"),
            "the stone for a work that stays is looked at before and after its errand as it stands (the promised count would have read the errand's own share as taken, and conjured the stone at the work)");
        C(Code("World/SituationEffects.cs").Contains("return (map == null ? 0 : PlayCarry.Have(map, \"silver\", ThingDefOf.Silver)) < need ?")
          && Code("Dilemmas/DilemmaWorkers_Round11Council.cs").Contains("return VarietyUtil.InStores(ctx.map, ThingDefOf.Silver) < price ?"),
            "a world event's silver paid at the answer and a runner sent for what the colony is short of read the silver no answer promised (they read the game's own count)");
        int readers = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
            .Sum(f => Regex.Matches(File.ReadAllText(f), @"PlayCarry\.Have\(|VarietyUtil\.InStores\(").Count);
        C(readers >= 100, "the events' own checks that now leave out what is promised (" + readers + ")");
        var promised = Between(carry, "public static int Promised(Map map, string what, ThingDef def)", "public static string Why(");
        C(promised.Contains("if (Same(key, keyDef, \"rawfood\", null)) n += PlayCook.Held(p);"), "raw food held for a feast still to be cooked counts as promised");
        C(promised.Contains("if (CourierStock.Particular(t))") && promised.Contains("Same(key, keyDef, x.def.defName, x.def) && !x.IsForbidden(Faction.OfPlayer)") && promised.Contains("n += x.stackCount;"),
            "so do the particular things a courier is still to collect (a neighbour's cargo), counted by their own thing");
        C(promised.Contains("if (p.kind != PlayKind.Carry || !Same(key, keyDef, KeyOf(p.what, p.thing), DefOf(p.what, p.thing))) continue;")
          && promised.Contains("if (Same(key, keyDef, KeyOf(t.what, t.def), DefOf(t.what, t.def))) n += t.LeftToTake;"),
            "an errand's and a courier's own goods are counted as before");
        C(Between(Code("PlayOut/PlayCook.cs"), "public static int Held(PlayOut p)", "public static bool Waits(").Contains("p.cookOver || p.state != PlayState.Pending"),
            "a feast's food is held only while it waits and its pot isn't over (what the feast leaves stays in the stores)");
        C(ReviewCastingMath.FeastHeld(40, 0, 0, 0) == 40, "before the pot is on, all the raw food the answer spent is held");
        C(ReviewCastingMath.FeastHeld(40, 4, 6, 0) == 24 && ReviewCastingMath.FeastHeld(40, 4, 6, 2) == 12 && ReviewCastingMath.FeastHeld(40, 4, 6, 4) == 0,
            "once it is, what the meals on the pot take, less what is cooked");
        C(ReviewCastingMath.FeastHeld(10, 12, 6, 1) == 4 && ReviewCastingMath.FeastHeld(0, 4, 6, 0) == 0 && ReviewCastingMath.FeastHeld(10, 2, 6, 5) == 0,
            "never more than was spent, never below nothing");

        // ---- B gone by the answer ----
        var dilemmas = Code("Dilemmas/Dilemmas.cs");
        C(dilemmas.Contains("public bool bOurs;") && dilemmas.Contains("Scribe_Values.Look(ref bOurs, \"bOurs\");")
          && dilemmas.Contains("ctx.bOurs = ctx.b != null && ctx.b.Faction == Faction.OfPlayer;"),
            "whether B was one of the colony is kept when the question is put, as for A");
        C(dilemmas.Contains("public bool BGone => b != null && ReviewCastingMath.Gone(b.Dead, bOurs, b.Faction == Faction.OfPlayer);"),
            "B is gone when dead, or of the colony at the asking and not now");
        C(ReviewCastingMath.Gone(true, true, true) && ReviewCastingMath.Gone(true, false, false) && ReviewCastingMath.Gone(false, true, false),
            "dead, or left the colony since");
        C(!ReviewCastingMath.Gone(false, true, true) && !ReviewCastingMath.Gone(false, false, false),
            "never one still here or away with a caravan, nor one who was never the colony's (an event's B: only dead counts)");
        var effects = Code("PlayOut/PlayOutEffects.cs");
        var visit = Between(effects, "public class DilemmaEffect_Visit", "public PlayWho who = PlayWho.A;");
        C(visit.Contains("if (NeedsB(ctx) && ctx.BGone) return ReviewCastingMath.BGone.Translate(ctx.b.Named(\"PAWN\")).Resolve();")
          && visit.Contains("public bool NeedsB(DilemmaContext ctx) => PlayOuts.On && ctx?.map != null && (who == PlayWho.B || ToPerson && Whom == PlayWho.B);"),
            "an answer where B walks, or someone walks out to B to sit with them, can't be given once B is gone");
        var lesson = Between(effects, "public class DilemmaEffect_Lesson", "protected override bool Fill(");
        C(lesson.Contains("NeedsB(ctx) && ctx.BGone") && lesson.Contains("PlayOuts.On && ctx?.map != null && (teacher == PlayWho.B || student == PlayWho.B)"), "nor one where B teaches or is taught");
        C(dilemmas.Contains("string why = i == ctx.def.defaultOption ? null : o.effects.Select(e => e.Unavailable(ctx)).FirstOrDefault(r => r != null);"),
            "the default answer can always be given (then nothing is set going), so the letter never traps the player");
        var keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_ReviewCasting.xml"));
        C(keyed.Contains("<CC_RC_BGone>{PAWN}") && ReviewCastingMath.BGone == "CC_RC_BGone", "the greyed answer says who is gone");

        return n;
    }
}
