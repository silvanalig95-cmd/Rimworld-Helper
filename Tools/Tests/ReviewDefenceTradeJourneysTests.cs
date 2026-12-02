using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of the defence, trade, couriers and journeys (docs/review-defence-trade-journeys.md,
/// Tools/defence_trade_journeys_audit.py): the bugs found, each kept fixed, and Quiet Wonders' effects where the couriers and
/// the journeys show something on the map. A ruin's door of nobody's is open ground to raiders, never a shut door to break
/// (the player's own map stands in a ruined town with 28 of them); the journey's question at the gate can't be put away
/// unanswered, and is asked again should it be gone; a sale paid in full by the gate for goods the stores no longer held
/// has the payment for what was missing taken back; relief, a work's share, the stall's fee or a granted request the porters
/// found short of comes to nothing rather than counting as sent; a rider lost in loading takes their beast's place with
/// them; a journey's destination gone is said; dust where a load is set down, memory lights where a party is seen off.
/// </summary>
public static class ReviewDefenceTradeJourneysTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the defence, trade, couriers and journeys: " + what);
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
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"<(CC_[A-Za-z0-9_]+)>(.*?)</\1>", RegexOptions.Singleline))
                keyed[m.Groups[1].Value] = m.Groups[2].Value;
        string Key(string k) => keyed.TryGetValue(k, out var v) ? v : null;
        bool Plain(string text) => text != null && !text.Contains("—") && !text.Contains("!") && !Regex.IsMatch(text, @"\b(god|gods)\b", RegexOptions.IgnoreCase)
                                   && !Regex.IsMatch(text, @"\bin \d+ (days|hours)\b");

        // ================= Bugs =================

        // ---- A ruin's door of nobody's is open ground to raiders ----
        // Before: the survey read every door on the map as one of the colony's, shut to raiders, so a ruin's houses' doors
        // (the player's colony stands in a ruined town: 28 doors of nobody's on its map) turned the ways in aside, stood as
        // gates in the gaps and could make the colony walled in. Raiders open a door of nobody's (canOpenFactionlessDoors).
        C(DefenseMath.DoorKind(true, true) == DefenseMath.Door, "the colony's own door is a door (shut to raiders unless held open or a line's)");
        C(DefenseMath.DoorKind(false, false) == DefenseMath.Open, "a door of nobody's (a ruin's) is open ground: anyone opens it, raiders too");
        C(DefenseMath.DoorKind(true, false) == DefenseMath.Other, "another people's door is shut to raiders and not the colony's to hold or have broken");
        {
            // A pocket of home walled in all round, one way in through the wall at (30, 41).
            const int W = 60;
            int door = 41 * W + 30;
            DefenseMath.MapGrid Pocket(char gate) => DefenseTests.Map(W, W, (x, z) =>
            {
                if (z >= 50) return '.';
                if (x >= 28 && x <= 32 && z >= 42 && z <= 49) return '.';
                if (z == 41 && x >= 20 && x <= 40) return x == 30 ? gate : 'W';
                if (x >= 20 && x <= 40 && z >= 20 && z <= 40) return x >= 25 && x <= 35 && z >= 25 && z <= 35 ? (x == 30 && z == 30 ? 'c' : 'h') : '.';
                return '#';
            });
            var ours = DefenseMath.Analyse(Pocket('D'));
            C(ours.BreakAll && ours.walks > 0 && ours.walked.All(w => w.Contains(door)), "the colony's shut door in its only way in: raiders have to break in there, as before");
            var ruin = Pocket('.');
            ruin.kind[door] = DefenseMath.DoorKind(false, false);
            var r = DefenseMath.Analyse(ruin);
            C(!r.BreakAll && r.TotalBreak == 0 && !r.enclosed, "a ruin's door there instead: nobody breaks in, and the colony isn't walled in");
            C(r.walks > 0 && r.walked.All(w => w.Contains(door)) && DefenseMath.DoorsToBreak(r.dist[45 * W + 30]) == 0,
                "every way in walks through the ruin's door, breaking no door");
            C(r.chokes.Count > 0 && r.chokes[0].doors == 0, "the ruin's door is no gate in the gap (a gap there is open, to be held)");
        }
        var survey = Code("Defense/DefenseSurvey.cs");
        var kindAt = Between(survey, "public static byte KindAt(", "// ---------------- Threats");
        C(kindAt.Contains("DefenseMath.DoorKind(owner != null, owner == player)") && !Regex.IsMatch(kindAt, @"IsDoor\)\s*return\s+DefenseMath\.Door\s*;"),
            "the survey reads a door by whose it is (DefenseMath.DoorKind), never every door as shut");
        C(kindAt.Contains("var owner = ed.Faction ?? DoorOwnerBeneath(map, c, ed);")
          && Between(survey, "private static Faction DoorOwnerBeneath(", "public static byte KindAt(").Contains("b.Faction != null && b.def.passability != Traversability.Standable"),
            "a door of nobody's that is part of a bigger door of the colony's (a mod's door over several cells) is the colony's, not a ruin's");
        C(kindAt.Contains("if (door != DefenseMath.Open) return door;") && kindAt.Contains("return DefenseMath.Open;"), "a ruin's door is walked over as the ground it stands on");
        C(Code("Defense/DefenseLines.cs").Contains("x.GetEdifice(map) is Building_Door d && d.Faction == Faction.OfPlayer"),
            "a line made on a gap takes the colony's own door there as its gate, not a ruin's");
        C(Code("Defense/DefenseLineFacts.cs").Contains("ed.def.IsDoor ? ed.Faction != null : ed.def.passability == Traversability.Impassable"),
            "a line's gap counts as closed by a door only when it isn't a ruin's of nobody's");

        // ---- The journey's question at the gate can't be put away unanswered ----
        // Before: the letter (who isn't ready: wait an hour, leave without them, call it off) went with a right click like
        // any other, and the travellers stood at the gate for good, excused from work (and, in a hard frost, in the cold).
        var journeys = Code("Journeys/Journeys.cs");
        var letter = Between(journeys, "public class ChoiceLetter_Journey", "public override IEnumerable<DiaOption> Choices");
        C(letter.Contains("public override bool CanDismissWithRightClick => ArchivedOnly || Live == null;"),
            "the question stays while it waits for an answer; once over (set off, called off), it can be put away");
        C(!JourneyMath.AskAgain(true, -1, 1000, 2500) && JourneyMath.AskAgain(false, -1, 1000, 2500), "with the letter in the stack nobody is asked twice; without it, asked again");
        C(!JourneyMath.AskAgain(false, 1000, 1000 + 2499, 2500) && JourneyMath.AskAgain(false, 1000, 1000 + 2500, 2500), "asked again at most once an hour");
        var run = Code("Journeys/JourneyRun.cs");
        var rare = Between(run, "public static void Rare(JourneyBook book, JourneyPlan plan)", "// ---------------- The day before");
        C(rare.Contains("plan.stage == JourneyStage.Asking && JourneyMath.AskAgain(Asked(plan), plan.askedAt, now, HourTicks)") && rare.Contains("Hour(plan);"),
            "still waiting at the gate with nobody asked (put away before, or taken off by another mod): the colony is asked again");
        C(Between(run, "private static void Hour(JourneyPlan plan)", "private static void RemoveLetters(").Contains("plan.askedAt = NowAbs;"), "the time it was asked is kept for that");
        C(journeys.Contains("[Unsaved] public int askedAt = -1;"), "and not saved (a loaded game's letter is in its own stack)");

        // ---- A sale paid in full by the gate, the goods gone from the stores: the payment for what was missing goes back ----
        // Before: porters set the payment down first, then took what the stores held; with the goods used or sold meanwhile
        // (a supply contract's season, a sale by an answer, a request), the colony kept both the payment and the goods.
        C(CourierMath.PayBack(200, 50, 50) == 0, "all handed over: nothing goes back");
        C(CourierMath.PayBack(200, 50, 0) == 200, "nothing left in the stores: the whole payment goes back");
        C(CourierMath.PayBack(200, 50, 20) == 120, "20 of 50 handed over: 120 of the 200 go back");
        C(CourierMath.PayBack(10, 3, 1) == 6, "rounded down: the odd coin stays the colony's");
        C(CourierMath.PayBack(0, 50, 0) == 0 && CourierMath.PayBack(200, 0, 0) == 0, "nothing paid, or nothing to take: nothing goes back");
        var couriers = Code("Couriers/Couriers.cs");
        foreach (var name in new[] { "public static bool Exchange(", "public static CourierTrip CollectOrder(", "public static bool CollectThings(" })
            C(Between(couriers, name, "\n        }\n").Contains("NotePay(pay)"), name.Split('(')[0].Split(' ').Last() + " records what it is paid with");
        C(Between(couriers, "private static CourierTrip Register(", "private static bool CanMerge(").Contains("same.AddPay(t);"), "one visit for two keeps both payments");
        var trip = Code("Couriers/CourierTrip.cs");
        C(trip.Contains("Scribe_Defs.Look(ref payDef, \"payDef\");") && trip.Contains("Scribe_Values.Look(ref payCount, \"payCount\");"), "the payment is saved with the trip");
        C(trip.Contains("if (pay.Any(x => x == null || x.def != def)) return;"), "a payment of several kinds isn't shared out (nothing goes back)");
        var tracker = Code("Couriers/CourierTracker.cs");
        var settle = Between(tracker, "private void Settle(CourierTrip t, CourierEnd end)", "public void Notify_Lost(");
        int outAt = settle.IndexOf("CourierMath.SettleOutgoing(end)", StringComparison.Ordinal);
        int backAt = settle.IndexOf("CourierMath.PayBack(t.payCount, t.amount, t.taken)", StringComparison.Ordinal);
        int takeAt = settle.IndexOf("CourierStock.TakeNow(t, left)", StringComparison.Ordinal);
        C(outAt >= 0 && takeAt > outAt && backAt > takeAt && settle.Contains("PlayCarry.Take(map, null, t.payDef, back)"),
            "on settling (only where the rest is taken the old way, never when the colony hurt them or the map is gone), after the rest is taken: the payment's share goes back from the stores");
        C(settle.Contains("CourierWords.PaidBack(t, paidBack)") && Code("Couriers/CourierWords.cs").Contains("if (t == null || t.quiet || count <= 0 || t.payDef == null) return;"),
            "and a message says so (none for a quiet trip)");
        foreach (var k in new[] { "CC_Courier_PaidBack", "CC_Courier_PaidBackAway" })
        {
            var text = Key(k);
            C(text != null && text.Contains("payment") && text.Contains("stores") && (k.EndsWith("Away") ? text.Contains("{0}") && text.Contains("{1}") && text.Contains("{2}") : text.Contains("{3}")),
                k + " has its words: who, how much went back, and of what was agreed");
            C(Plain(text), k + ": plain words, no em dash, exclamation mark, god or countdown");
        }

        // ---- Relief, a work's share, the stall's fee or a granted request found short comes to nothing ----
        // Before: once the porters' trip settled, the dealing counted it as sent (relief's goodwill and the town's fortune,
        // the work begun, the market's better terms, the favour done), whatever they found in the stores.
        C(DealingMath.Sent(30, 30) && DealingMath.Sent(30, 31) && !DealingMath.Sent(30, 29) && !DealingMath.Sent(30, 0) && DealingMath.Sent(0, 0),
            "sent only when all that was agreed was taken");
        var dealings = Code("Dealings/Dealings.cs");
        var step = Between(dealings, "private static void Step(Dealing d, int now)", "// ---------------- A supply contract's season");
        int shortAt = step.IndexOf("!DealingMath.Sent(trip.amount, trip.taken)", StringComparison.Ordinal);
        int collectedAt = step.IndexOf("Collected(d, home);", StringComparison.Ordinal);
        C(shortAt >= 0 && collectedAt > shortAt && step.Contains("CourierMath.SettleOutgoing(trip.end) && !DealingMath.Sent(trip.amount, trip.taken)")
          && step.Contains("Short(d, home, DefDatabase<ThingDef>.GetNamedSilentFail(d.goods ?? \"\") ?? trip.def, trip.taken);"),
            "a settled trip short of what was agreed ends the dealing short (where the rest was taken the old way), before it is counted as sent");
        var shortFn = Between(dealings, "private static void Short(Dealing d, Map home, ThingDef def, int sent = 0)", "/// <summary>What the colony sent is with them");
        C(shortFn.Contains("\"CC_Deal_ShortPart\"") && shortFn.Contains(".Named(\"SENT\")") && shortFn.Contains("\"CC_Deal_Short\""), "part taken: its own words; none: the words as before");
        var part = Key("CC_Deal_ShortPart");
        C(part != null && part.Contains("{COUNCIL}") && part.Contains("{SENT}") && part.Contains("{GOODS}") && Plain(part), "CC_Deal_ShortPart names the council, what was taken and what was agreed, in plain words");
        C(CourierMath.LetGo(10000, -1, false) && !CourierMath.LetGo(10000, 9000, true) && CourierMath.LetGo(9000 + CourierMath.KeepEndedTicks, 9000, true)
          && CourierMath.LetGo(9000 + CourierMath.MaxKeepTicks + 1, 9000, false) && !CourierMath.LetGo(9000 + CourierMath.MaxKeepTicks, 9000, false),
            "a trip that ended is kept a couple of hours at least (its people gone or not), so the dealing's hour reads how it went");
        C(tracker.Contains("trips.RemoveAll(t => t.state == CourierState.Done && CourierMath.LetGo(now, t.endTick, AllGone(t)));"), "the tracker lets trips go by that rule");

        // ---- A rider lost in loading takes their beast's place with them ----
        {
            var people = new List<string> { "a", null, "c" };
            var mounts = new List<string> { "ma", "mb", null };
            CourierMath.DropLost(people, mounts);
            C(people.SequenceEqual(new[] { "a", "c" }) && mounts.Count == 3 && mounts[0] == "ma" && mounts[1] == null && mounts[2] == "mb",
                "the lost rider's beast leaves their place (c still walks, not on b's beast), and goes past the people, riderless, to be sent off");
            var p2 = new List<string> { null, "b" };
            var m2 = new List<string> { null, "mb" };
            CourierMath.DropLost(p2, m2);
            C(p2.SequenceEqual(new[] { "b" }) && m2.SequenceEqual(new[] { "mb" }), "a lost walker leaves no gap behind");
        }
        C(trip.Contains("CourierMath.DropLost(people, mounts);") && !trip.Contains("people.RemoveAll(p => p == null);"), "the trip's people are tidied after a load that way");

        // ---- A journey's destination gone is said ----
        C(run.Contains("public static bool DestGone(JourneyPlan plan)") && Between(run, "public static void BeginPreparing(", "private static void SetSlot(").Contains("\"CC_Journey_DestGone\"")
          && Between(run, "public static void Depart(", "private static void SeeOff(").Contains("\"CC_Journey_DestGoneOff\""),
            "a day ahead the player hears the planned town is gone (while it can be changed), and the setting-off says where they head");
        foreach (var k in new[] { "CC_Journey_DestGone", "CC_Journey_DestGoneOff" })
            C(Key(k) != null && Key(k).Contains("{0}") && Key(k).Contains("no longer there") && Plain(Key(k)), k + ": names the place, in plain words");

        // ================= Quiet Wonders =================

        var qw = Code("Couriers/QWCouriers.cs");
        C(qw.Contains("if (placed == null || placed.Count == 0 || !QuietWondersFx.On) return;") && qw.Contains("QWSweep.Dust(thing.Map, thing.Position, 0.6f)")
          && qw.Contains("if (done.Count >= MostCells) break;") && qw.Contains("public const int MostCells = 3;"),
            "a load set down by the mailbag: a little dust on its first few cells, only with Quiet Wonders (nothing showed there before)");
        C(tracker.Contains("if (n > 0) QWCouriers.SetDown(setDown);") && tracker.Contains("QWCouriers.SetDown(placed);"), "for a porter's load and for an event's visitor's alike");
        var seeOff = Between(run, "private static void SeeOff(", "// ---------------- Plans made and changed");
        C(seeOff.Contains("QWPeople.Farewell(p)") && seeOff.Contains(".Take(JourneyMath.FarewellLightsMost)") && seeOff.Contains("QWPeople.Parting(traveller, p)")
          && seeOff.Contains("JourneyMath.PartingNear("), "a party seen off: memory lights round a founding party leaving for good, between a traveller and each who sees them off near them");
        C(seeOff.IndexOf("if (Speech.On)", StringComparison.Ordinal) > 0 && !seeOff.Contains("if (!Speech.On) return;"), "the lights don't wait on the words over their heads being on");
        C(JourneyMath.PartingNear(0, 0, 6, 8) && !JourneyMath.PartingNear(0, 0, 7, 8), "near enough: within ten cells");
        C(JourneyMath.FarewellLightsMost >= 1 && JourneyMath.FarewellLightsMost <= 6, "a handful at most");
        C(Code("Integrations/QWPCamps.cs").Contains("QWPMath.CourierCaravan(t.animal != null, mounts)"), "porters walking in with a pack animal or on mounts raise Quiet Wonders' road dust already");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
