using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The review of content round 14 after its release (docs/review-round-14.md): faith, drink and the neighbours, read against its
/// notes and the game's own ways. The faults found, each kept fixed: a drug policy of one's own that took more than drink for
/// pleasure; the seed lent folded into the courier who brings it back ten days on; an hour for prayer asked again once one was
/// given; a role of the faith offered while the game holds it inactive; a dessert or cannibal coffee ordered as the feast's soft
/// drink, and a bill's batches counted as cups; the guest let pray never staying the night the words promise; the woodcutters'
/// trees and the faith that forbids felling read otherwise than the felling reads them, and their felling with the woodcutters
/// gone; the meat given to the hunters taken of one kind, human meat first if the stores held most of it.
/// </summary>
public static class ReviewRound14Tests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of content round 14: " + what);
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

        var code = Code("Happenings/Round14Events.cs");
        var couriers = Code("Couriers/Couriers.cs");
        var toasts = Code("Integrations/ToastDrinks.cs");
        var defs = XDocument.Load(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round14_Events.xml")).Root;

        // ---- Going to bed drunk: a policy theirs but for drink ----
        var social = new RR14Math.DrugEntry(true, true, false, 1f);
        var none = new RR14Math.DrugEntry(false, true, false, 1f);
        C(!RR14Math.SameButDrink(false, social, none), "another drug's pleasure taken away (the colony's No drugs for one on Social drugs, whose smokeleaf it stops) is not theirs but for drink");
        C(RR14Math.SameButDrink(true, social, none), "a drink's pleasure turned off, its habit kept, is");
        C(!RR14Math.SameButDrink(true, social, new RR14Math.DrugEntry(true, true, false, 1f)), "a policy that still gives drink for pleasure is not");
        C(!RR14Math.SameButDrink(true, social, new RR14Math.DrugEntry(false, false, false, 1f)), "nor one that stops feeding a habit");
        var daily = new RR14Math.DrugEntry(true, true, true, 1f);
        C(!RR14Math.SameButDrink(true, daily, none) && RR14Math.SameButDrink(true, daily, new RR14Math.DrugEntry(false, true, true, 1f)),
            "a drink on a schedule (One drink per day) keeps its schedule, as the card says");
        C(!RR14Math.SameButDrink(true, daily, new RR14Math.DrugEntry(false, true, true, 3f)), "at the same frequency");
        C(RR14Math.SameButDrink(false, none, none) && RR14Math.SameButDrink(false, daily, daily), "anything else exactly as theirs");
        var policy = Between(code, "public class DilemmaEffect_R14OwnPolicy", "public class DilemmaEffect_R14Away");
        C(policy.Contains("RR14Math.SameButDrink(R12GCouncil.Drink(t.drug), Entry(t), Entry(o))") && policy.Contains("d != current && Dry(d) && SameButDrink(d, current)")
          && !policy.Contains("Alike("), "the policy is chosen by that rule over every line (one line off was let through, so Social drugs became No drugs)");
        C(policy.Contains("ctx.a.Dead") && policy.Contains("a.Dead"), "never set for one who has died since the card");

        // ---- Seed lent: the courier who brings it back is a visit of its own ----
        int now = 1000000;
        C(CourierMath.SameVisit(now + 3 * CourierMath.TicksPerHour, now + 9 * CourierMath.TicksPerHour), "two trips of one answer coming hours apart are one visit, as before");
        C(!CourierMath.SameVisit(now + 3 * CourierMath.TicksPerHour, now + 10 * CourierMath.TicksPerDay), "the loan brought back ten days on is never joined to one who comes for the seed now");
        C(CourierMath.SameVisit(now, now + CourierMath.TicksPerDay) && !CourierMath.SameVisit(now, now + CourierMath.TicksPerDay + 1) && CourierMath.SameVisit(int.MaxValue, int.MaxValue),
            "within a day, no further");
        var register = Between(couriers, "private static CourierTrip Register(CourierTrip t)", "if (waiting != null)");
        C(register.Contains("CourierMath.SameVisit(x.due, t.due)") && register.Contains("var same ="),
            "the couriers' joining of one answer's trips reads that rule (with the visitor gone or the setting for answers on the map off, the seed was taken only when the loan came back)");
        var loan = Between(code, "public class DilemmaEffect_R14Loan", "public class DilemmaEffect_R14Fell");
        C(loan.IndexOf("Couriers.DeliverTrip(", StringComparison.Ordinal) >= 0 && loan.IndexOf("Couriers.DeliverTrip(", StringComparison.Ordinal) < loan.IndexOf("Couriers.TakeFor(", StringComparison.Ordinal)
          && loan.IndexOf("trip.due = ", StringComparison.Ordinal) < loan.IndexOf("Couriers.TakeFor(", StringComparison.Ordinal),
            "the return is set for its day before the seed goes, so nothing is lent that nobody would bring back");

        // ---- An hour for prayer: asked once ----
        C(!RR14Math.EveningHourKept(new[] { "Anything", "Work", "Anything" }) && !RR14Math.EveningHourKept(new[] { "Sleep", "Work", "Work" }) && !RR14Math.EveningHourKept(null),
            "working (or asleep) through the evening's prayer hours, they are still owed one");
        C(RR14Math.EveningHourKept(new[] { "Work", "Joy", "Work" }) && RR14Math.EveningHourKept(new[] { "Meditate", "Work", "Work" }),
            "with one of them off work already (the event's own hour, or the player's), no second hour is asked of them");
        C(code.Contains("RR14Math.EveningHourKept(R14Math.PrayerHours.Select(h => p.timetable.GetAssignment(h)?.defName))"), "read from their timetable at the prayer hours");
        var keepers = Between(code, "public static List<Pawn> Keepers(Map map, Ideo faith)", "private static bool PrayerHourNow");
        C(keepers.Contains("!HourKept(p)"), "the believers the event counts are only those who keep no evening hour yet (once 18:00 was given, it came again for 19:00, then 17:00)");
        var hourNow = Between(code, "private static bool PrayerHourNow", "public static int HourOf(");
        C(hourNow.Contains("var all = Keepers(map, null);") && hourNow.Contains("all.Count(p => Working(p, h))") && hourNow.Contains("keepers.Count(p => Working(p, h))"),
            "without Ideology the same, everyone grown who keeps no evening hour yet");
        C(Between(code, "public class DilemmaEffect_R14PrayerHour", "public override string Unavailable").Contains("!R14Events.HourKept(p)"),
            "and the answer gives no second hour, A's alone included");

        // ---- A role of the faith left empty: only an active one ----
        C(RR14Math.RoleOffered(true, true, 2), "an empty role the game holds active, with two who could take it");
        C(!RR14Math.RoleOffered(true, false, 5), "never one the game holds inactive (too few believers): its holder would get none of its powers");
        C(!RR14Math.RoleOffered(false, true, 5) && !RR14Math.RoleOffered(true, true, 1), "nor one held, or with one who could take it");
        var role = Between(code, "private static bool EmptyRoleNow", "// ================= Faith: two faiths, one quarrel");
        C(role.Contains("RR14Math.RoleOffered(true, Active(r), fit.Count)") && code.Contains("return r.Active;"), "the event reads the game's own activity of the role");
        C(Between(code, "public static Precept_Role RoleOf(DilemmaContext ctx)", "public static List<WorkTypeDef> WorkLost").Contains("Empty(r) && Active(r)"),
            "and the answer is greyed once it is no longer active");
        var name = Between(code, "public class DilemmaEffect_R14NameRole", "public class DilemmaEffect_R14Sway");
        C(name.Contains("role.Assign(p, true)") && name.Contains("if (!role.IsAssigned(p)) return;")
          && name.IndexOf("IsAssigned", StringComparison.Ordinal) < name.IndexOf("CC_R14_RoleNamed", StringComparison.Ordinal),
            "the naming is told only once the game holds them in the role");

        // ---- A brew for the feast: a drink, never a dessert or one made from people; batches, not cups ----
        C(RR14Math.SoftDrink(true, true, false), "tea, coffee, soda: a fluid a teetotaler may have");
        C(!RR14Math.SoftDrink(false, true, false), "never Vanilla Cooking Expanded's desserts, which the game files as social drugs a teetotaler may have");
        C(!RR14Math.SoftDrink(true, true, true), "never Vanilla Brewing Expanded's cannibal coffee, made from people");
        C(!RR14Math.SoftDrink(true, false, false), "nor one with alcohol");
        C(RR14Math.Batches(12, 1) == 12 && RR14Math.Batches(12, 5) == 3 && RR14Math.Batches(11, 5) == 3 && RR14Math.Batches(1, 4) == 1 && RR14Math.Batches(7, 0) == 7 && RR14Math.Batches(0, 5) == 0,
            "the bill is done as many times as makes at least the cups wanted");
        var bench = Between(code, "public static bool SoftDrinkBill(", "// ================= Drink: a cup every night");
        C(bench.Contains("SoftDrink(x.ProducedThingDef)") && bench.Contains("b.CurrentlyUsableForBills()"), "the bench's recipe is read by that rule, at a bench that can take bills now");
        C(code.Contains("(d.ingestible.foodType & FoodTypeFlags.Fluid) != 0") && code.Contains("d.ingestible.sourceDef?.race?.Humanlike == true"), "the drink a fluid, never from people");
        var soft = Between(code, "public class DilemmaEffect_R14SoftDrink", "public class DilemmaEffect_R14OwnPolicy");
        C(soft.Contains("RR14Math.Batches(Count(ctx), per)") && soft.Contains("R12LLives.Bill(bench, recipe, batches, null)") && soft.Contains("cups.Named(\"N\")"),
            "the bill counts batches, and the card and message say the cups they make (the cups wanted were the bill's count, five cups a batch made five times as much)");
        C(Between(toasts, "public static bool IsToastDrink(ThingDef d)", "private static List<Thing> Drinks(").Contains("(ing.foodType & FoodTypeFlags.Fluid) == 0) return false;"),
            "a drink at a toast, and the feast's count of cups in store, is a fluid: no dessert raised or counted as a cup");

        // ---- A guest of another faith: the night the words promise ----
        var guest = Between(code, "public class DilemmaEffect_R14GuestSway", "public class DilemmaEffect_R14NameRole");
        C(guest.Contains("PlayStrangers.StayTheNight(x)") && guest.Contains("PlayOuts.On && x != null && x.Spawned && x.Map == ctx.map"),
            "the guest let pray stays the night by the colony's wall, as the answer says (the visit ended at its own hour, sometimes before the prayers)");
        var faithGuest = defs.Elements("IncidentDef").First(e => (string)e.Element("defName") == "Rimfolk_Evt_R14_FaithGuest");
        var pray = faithGuest.Descendants("options").First().Elements("li").First();
        C(((string)pray.Element("outcome")).Contains("sleeping by the gate") && pray.Descendants("li").Any(l => ((string)l.Attribute("Class") ?? "").EndsWith("DilemmaEffect_R14GuestSway")),
            "on the answer whose words have them sleep by the gate");

        // ---- The neighbours' woodcutters ----
        C(code.Contains("public static bool FellingWrong(Map map) => MapFacts.ResidentsOf(map).Any(p => Beliefs.Forbids(p, Belief.NoTreeCutting));"),
            "felling held wrong by anyone of the colony at home (a child, a slave, one laid up), as the felling itself reads it (only the grown and up were asked, and the felling then left logs with no tree cut)");
        C(Between(code, "public static int TreesNear(Map map)", "public static bool FellingWrong").Contains("DilemmaEffect_Felled.Fellable(t, map)"),
            "the trees counted are those the felling would take (sown, special or fogged trees were counted)");
        var fell = Between(code, "public class DilemmaEffect_R14Fell", "public class DilemmaEffect_R14SellLogs");
        C(fell.Contains("Couriers.InPerson(ctx.stranger, map)") && fell.Contains("\"CC_Stranger_Gone\""),
            "greyed once the woodcutters have gone on (the trees fell at once by A, with nobody swinging an axe)");

        // ---- A hunt with the neighbours: the meat given instead ----
        var hunt = defs.Elements("IncidentDef").First(e => (string)e.Element("defName") == "Rimfolk_Evt_R14_SharedHunt");
        var give = hunt.Descendants("options").First().Elements("li").ElementAt(1).Descendants("li").First(l => ((string)l.Attribute("Class") ?? "").EndsWith("DilemmaEffect_CarryOut"));
        C((string)give.Element("what") == "meat" && (string)give.Element("count") == "30",
            "the meat given is any raw meat in the stores, human and insect meat last (it was the one kind the stores held most of, human meat first if that was it, and greyed with thirty spread over kinds)");
        C(!code.Contains("MeatInStore("), "no reading of one kind of meat left");

        return n;
    }
}
