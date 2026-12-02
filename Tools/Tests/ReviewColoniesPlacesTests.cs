using System;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The review of the colonies, scenarios, places and the post (docs/review-colonies-places.md): many homes and the newcomers,
/// a colony handed over and the town it becomes, the scenario parts and a scenario's start, the colony's names for its
/// places, the post and the colony's own rider. The faults found, each kept fixed: the hand-over's "taken along" for the
/// prisoners and slaves does what it says (offered with a caravan the player forms, named in its letter and chosen in the
/// game's window with those who go); the newcomers' passage is paid only once the place is looked at, and a newcomers-only
/// founding with nowhere left to found is called off; no newcomers are called to a home in space, and the first night's fire
/// is never laid out in vacuum; the colony's rider coming in at any home of the colony's delivers the answer; letters in the
/// mailbag of a home given up go to the seat's; mail added past the most never throws; a town's former colonists walk in
/// only at a home on the ground, and its letters go to the home those who went went to; nobody dead and gone, no home and no
/// people the game no longer has, is saved by reference; blood is one part of being close, never the whole; the wards are
/// the colony's own people's children; Quiet Wonders where the mail is set down, a place is named and a town's token changes
/// hands; the mailbag's pane is worked out twice a second, not every frame.
/// </summary>
public static class ReviewColoniesPlacesTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the colonies, places and the post: " + what);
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
        bool Before(string text, string first, string then)
        {
            int a = text.IndexOf(first, StringComparison.Ordinal), b = text.IndexOf(then, StringComparison.Ordinal);
            return a >= 0 && b > a;
        }

        // ================= The hand-over's prisoners and slaves =================

        // "Taken along by those who go, in the caravan you form" was offered with every way of going and read by nothing: the
        // plan kept the choice and the town set everyone free all the same.
        C(HandOverMath.CaptivesMayGo(true, false) && !HandOverMath.CaptivesMayGo(false, false) && !HandOverMath.CaptivesMayGo(true, true),
            "the rule: taken along only in a caravan the player forms, never by the journey planner or a founding party");
        C(HandOverMath.CaptivesFate(CaptiveFate.Go, true, false) == CaptiveFate.Go && HandOverMath.CaptivesFate(CaptiveFate.Go, false, false) == CaptiveFate.Free
          && HandOverMath.CaptivesFate(CaptiveFate.Free, true, false) == CaptiveFate.Free, "a choice that can't be kept is kept as set free");
        var window = Code("Colonies/HandOverWindow.cs");
        C(window.Contains("HandOverMath.CaptivesFate(captives, where == HandOverWhere.Caravan, founding != null)") && window.Contains("captives = Captives,"),
            "the window keeps the fate that can be kept in the plan");
        C(window.Contains("if (c == CaptiveFate.Go && !along) continue;") && window.Contains("CC_HandOver_CaptivesOnlyCaravan"),
            "and offers taking them along only with a caravan the player forms, saying why otherwise");
        var letters = Code("Colonies/FoundingLetters.cs");
        var caravanAsk = Between(letters, "public static void AskHandOverCaravan(", "public static void AskTakeBack(");
        C(caravanAsk.Contains("plan.captives == CaptiveFate.Go ? HandOvers.Captives(home)") && caravanAsk.Contains("CC_HandOver_CaravanCaptives"),
            "the caravan's letter names the prisoners and slaves to take along");
        var formChoice = Between(letters, "new DiaOption(\"CC_HandOver_Choice_FormCaravan\"", "yield return Option_Postpone;");
        C(formChoice.Contains("HandOvers.FormCaravan(map, HandOvers.TakenAlong(plan, map))") && !formChoice.Contains("new Dialog_FormCaravan(map)"),
            "its button opens the game's window with those who go (and the prisoners and slaves taken along) chosen in it");
        var handOvers = Code("Colonies/HandOvers.cs");
        var form = Between(handOvers, "public static void FormCaravan(", "private static JourneyPlan PlanJourney(");
        C(form.Contains("Find.WindowStack.Add(d);") && Before(form, "Find.WindowStack.Add(d);", "FormTransferables.GetValue(d)") && form.Contains("t.CanAdjustTo(t.MaxCount).Accepted")
          && form.Contains("catch (Exception e)"), "chosen after the window has made its list, each as far as the game allows, and the window opens as ever if its list isn't found");
        C(handOvers.Contains("AccessTools.Field(typeof(Dialog_FormCaravan), \"transferables\")"), "the game's own list of the window, read by name");
        var takenAlong = Between(handOvers, "public static List<Pawn> TakenAlong(", "private static readonly");
        C(takenAlong.Contains("p.Map == home") && takenAlong.Contains("plan.captives == CaptiveFate.Go"), "those who go still here, and the captives only when chosen");
        var hoWords = Words("Rimfolk_HandOver.xml");
        C(hoWords.Contains("<CC_HandOver_CaravanCaptives>") && Between(hoWords, "<CC_HandOver_CaravanCaptives>", "</CC_HandOver_CaravanCaptives>").Contains("{CAPTIVES}")
          && hoWords.Contains("<CC_HandOver_CaptivesOnlyCaravan>"), "the words");

        // ================= The newcomers =================

        // The passage was paid before the place was looked at: a place taken since kept the silver and lost the newcomers chosen,
        // and a newcomers-only founding stayed under way for good, holding every other founding back.
        var foundings = Code("Colonies/Foundings.cs");
        var come = Between(foundings, "public static void NewcomersCome(", "private static void Arrive(");
        C(Before(come, "TileWhyNot(tile)", "PayPassage(payFrom, price)") && Before(come, "FoundingMath.NewcomersWalkIn(MapFacts.InVacuum(map))", "PayPassage(payFrom, price)"),
            "where they are to come is looked at before anything is paid");
        C(Before(come, "TileWhyNot(tile)", "plan.newcomersChosen = true;") && come.Contains("plan.means == FoundingMeans.Newcomers && plan.stage == FoundingStage.Going) CallOff(plan);"),
            "nothing is marked chosen first, and newcomers alone with nowhere to found call the founding off");
        C(!FoundingMath.NewcomersWalkIn(true) && FoundingMath.NewcomersWalkIn(false), "the rule: newcomers walk in only to a home on the ground");
        var standing = Between(foundings, "private static void Standing(FoundingPlan plan)", "// ================= Asking to move");
        C(standing.Contains("bool walkIn = FoundingMath.NewcomersWalkIn(MapFacts.InVacuum(map));") && standing.Contains("NewcomersOn && walkIn)")
          && standing.Contains("|| !walkIn ||") && standing.Contains("CC_Found_NewcomersVacuum"),
            "no newcomers are called to a new colony in space (a gravship's landing in orbit), and the call is let go with the reason");
        var night = Between(foundings, "private static void FirstNight(", "// ================= The old colony abandoned");
        C(night.Contains("PlayOuts.On && tracker != null && !MapFacts.InVacuum(map)"), "the first night's fire is never laid out in the open in vacuum (the words and the mood there)");
        C(Words("Rimfolk_FreshStart.xml").Contains("<CC_Found_NewcomersVacuum>{PLACE} is in space"), "the words");

        // ================= The colony's own rider =================

        // A rider on the way back counted only their own home's map: one sent on to another home, or whose home was given up
        // while away, came in and kept the answer for good (watched every 250 ticks, never delivered).
        C(RiderPackMath.HomeAgain(true, true) && RiderPackMath.HomeAgain(false, true) && !RiderPackMath.HomeAgain(false, false), "the rule: home at any of the colony's homes");
        var riders = Code("Post/OwnRiders.cs");
        var back = Between(riders, "case RideStage.Back:", "/// <summary>At the town:");
        C(back.Contains("RiderPackMath.HomeAgain(p.Map == ride.home, Homes.IsHome(p.Map))") && back.Contains("ride.home = p.Map;") && Before(back, "ride.home = p.Map;", "Home(book, ride, l, p);"),
            "the answer opens at the home they came in at");
        C(back.Contains("var to = HomeFor(ride);") && riders.Contains("ride.home != null && Homes.IsHome(ride.home) ? ride.home : HappeningTracker.HomeMap()"),
            "with their own home gone, they make for the seat on the ground");
        C(Between(riders, "private static void Homeward(", "/// <summary>Home with the answer").Contains("var to = HomeFor(ride);"), "turning for home too");

        // ================= Letters in a home given up =================

        C(PostMath.Rehomed(false) && !PostMath.Rehomed(true), "the rule: a letter in a mailbag of a home that is no longer the colony's moves");
        var outbox = Code("Post/Outbox.cs");
        var rehome = Between(outbox, "public static void Hourly(int now)", "/// <summary>Taken out of the outbox again");
        C(rehome.Contains("l.stage != LetterStage.Outbox") && rehome.Contains("PostMath.Rehomed(l.map != null && Homes.IsHome(l.map))") && rehome.Contains("l.map = seat;")
          && rehome.Contains("if (!l.packed) l.packedBy = null;"), "to the seat's mailbag, kept for a caravan that packed it");
        C(Code("World/Notables.cs").Contains("Outbox.Hourly(now);"), "on the post's hour");

        // ================= The mail =================

        var mailIn = Code("Post/MailIn.cs");
        var add = Between(mailIn, "public static int Add(", "public static bool FromAbroad(");
        C(!add.Contains(".First(i => i.carrier == null)") && add.Contains("FirstOrDefault(i => i.carrier == null)") && add.Contains("if (oldest != null) Messenger(oldest);"),
            "mail past the most waiting never throws while every one of them is being carried in");
        var delivered = Between(mailIn, "public static void Delivered(", "public static void Hand(");
        C(delivered.Contains("QWSweep.Dust(carrier.Map, carrier.Position, 0.5f)") && delivered.Contains("FleckMaker.ThrowDustPuff(carrier.Position, carrier.Map, 0.5f)"),
            "Quiet Wonders' dust where the bag is set down, the game's own puff without it");
        C(PostMath.PaneStale(0f, PostMath.PaneSeconds) && !PostMath.PaneStale(1f, 1f + PostMath.PaneSeconds / 2f) && PostMath.PaneStale(5f, 1f),
            "the mailbag's pane is worked out again after half a second, or when the clock went back");
        var bag = Code("Post/Building_Mailbag.cs");
        C(Between(bag, "public override string GetInspectString()", "private string Pane()").Contains("PostMath.PaneStale(paneAt, t)"), "the mailbag's pane is kept between frames");

        // ================= A town the colony was =================

        var after = Code("Colonies/TownsAfter.cs");
        C(after.Contains("Homes.IsHome(kin.MapHeld) && !MapFacts.InVacuum(kin.MapHeld) ? kin.MapHeld : HappeningTracker.HomeMap()"),
            "one welcomed home walks in at a home on the ground (never from the edge of one in space)");
        var letterHome = Between(after, "public static Map LetterHome(", "/// <summary>Why a homecoming");
        C(letterHome.Contains("Homes.MapOf(rec.wentTo)") && letterHome.Contains("HappeningTracker.HomeMap()"),
            "a town's letters go to the home those who went went to (kept at the hand-over and read by nothing before)");
        C(Between(after, "internal static void Letter(", "public const int MailId").Contains("var home = LetterHome(rec);")
          && Between(after, "private static void Days(", "// ================= Trade").Contains("var home = LetterHome(rec);"), "its letters and invitations both");
        C(Between(Code("Colonies/TownLife.cs"), "private static void Gate(", "var town = rec.Town;").Contains("var home = HappeningTracker.HomeMap();"),
            "its people giving it up come to the colony's gate on the ground");

        // ================= Saved references =================

        var founding = Code("Colonies/HomesFounding.cs");
        C(Before(founding, "party.RemoveAll(p => p == null || p.Discarded);", "Scribe_Collections.Look(ref party, \"party\", LookMode.Reference);")
          && founding.Contains("asks.RemoveAll(a => a?.pawn == null || a.pawn.Discarded || a.asked);"), "a founding's party and the questions about moving keep nobody dead and gone");
        var handOver = Code("Colonies/HomesHandOver.cs");
        C(Before(handOver, "going.RemoveAll(p => p == null || p.Discarded);", "Scribe_Collections.Look(ref going, \"going\", LookMode.Reference);")
          && handOver.Contains("if (head != null && head.Discarded) head = null;") && handOver.Contains("staying.RemoveAll(p => p == null || p.Discarded);"),
            "a hand-over keeps nobody dead and gone");
        var postBook = Code("Post/PostBook.cs");
        C(postBook.Contains("if (map != null && !Find.Maps.Contains(map)) map = null;") && postBook.Contains("if (from != null && !PostBook.FactionKept(from)) from = null;")
          && postBook.Contains("if (mount != null && mount.Discarded) mount = null;") && postBook.Contains("if (home != null && !Find.Maps.Contains(home)) home = null;"),
            "the post keeps no home, people or beast the game no longer has");
        C(Between(letters, "public override void ExposeData()", "Scribe_Values.Look(ref ask, \"ask\");").Contains("if (pawn != null && pawn.Discarded) pawn = null;"),
            "nor do the fresh start's letters");

        // ================= The colony is the family =================

        // A brother one couldn't stand was missed for a season, and a parent one hated pulled three times as hard as a friend.
        C(FoundingMath.OwnTie(true, -50) && FoundingMath.OwnTie(false, FoundingMath.KinOpinion) && !FoundingMath.OwnTie(false, FoundingMath.KinOpinion - 1),
            "the rule: a partner always, a parent or child only when the two get on");
        C(!FoundingMath.Close(false, false, true, -40) && FoundingMath.Close(false, false, true, 30) && FoundingMath.Close(false, false, false, FoundingMath.CloseOpinion),
            "a sibling they can't stand is not missed for being family; a friend still is");
        C(Between(foundings, "private static FoundingTies TiesOf(", "public static bool Kin(").Contains("FoundingMath.OwnTie(LovePartnerRelationUtility.LovePartnerRelationExists(p, o), opinion)"),
            "the founding wish counts one's own by the rule");
        C(Between(after, "public static Pawn KinInColony(", "internal static bool Homecomings(").Contains("FoundingMath.OwnTie(spouse, p.relations.OpinionOf(c))"),
            "and so does a former colonist's reason to come home");
        C(Words("Rimfolk_FreshStart.xml").Contains("a partner, or a child or parent they get on with"), "the reasons' words say so");

        // ================= Every age =================

        var wards = Between(Code("Scenarios/ScenarioParts.cs"), "public class ScenPart_CouncilWards", "public override void Setup(");
        C(wards.Contains("Faction.OfPlayer.def?.basicMemberKind") && wards.Contains("foreach (var kind in WardKinds(own))") && wards.Contains("yield return PawnKindDefOf.Colonist;"),
            "the children in the colony's care are its own people's (a tribe's in a tribe's clothes), the game's colonist kind where that can't make a child");

        // ================= Quiet Wonders =================

        C(Between(Code("Places/PlaceNames.cs"), "internal static NamedPlace Give(", "private static bool Free(").Contains("QWSweep.Remembered(map, cell.ToVector3Shifted(), PlaceNameMath.NamedLights)")
          && PlaceNameMath.NamedLights > 0 && PlaceNameMath.NamedLights <= 4, "memory lights rising where a place is named, a few");
        C(Between(handOvers, "private static void Token(", "private static Pawn Giver(").Contains("QWPeople.Elected(head);"), "sparkles round the town's new head as the token changes hands");
        return n;
    }
}
