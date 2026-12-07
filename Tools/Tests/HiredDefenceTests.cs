using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Hired guards and escorts, and the request board (Source/ColonyCouncil/Services/; docs/hired-work.md): the pure rules
/// (HiredMath: the wage by their people's age and how they live, the season's discount, how many may be asked for and a
/// people can spare, how often the right people are found, when wages fall due, their spirits, renewing and giving up, a
/// hopeless fight, what is owed as it ends, and how rarely one of them asks to stay), the knobs in ServiceMath's one block,
/// and the wiring: the kinds saved at the end, the camp kind, the duty, the watch, the letter, the words, the hooks into the
/// caravans, the board as the council window's fifth view, the bounty's button only on a beast that is a danger now, the
/// dealings' guards pointing to the board, and the save.
/// </summary>
public static class HiredDefenceTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "hired defence: " + what);
        }
        const int Day = ServiceMath.DayTicks, Hour = ServiceMath.HourTicks;

        // ================= The wage =================

        C(HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false) == 45, $"three medieval guards in the colony's beds: 45 silver a day ({HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false)})");
        C(HiredMath.GuardDayWage(3, 1, GuardLiving.Camp, false) > HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false), "their own camp, feeding themselves, is dearer than the colony's beds");
        C(HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, true) > HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false), "mercenaries ask more for the same work");
        C(HiredMath.GuardDayWage(3, 0, GuardLiving.Beds, false) < HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false)
          && HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false) < HiredMath.GuardDayWage(3, 2, GuardLiving.Beds, false)
          && HiredMath.GuardDayWage(3, 2, GuardLiving.Beds, false) < HiredMath.GuardDayWage(3, 3, GuardLiving.Beds, false), "a better-armed age costs more: tribal, medieval, industrial, spacer");
        C(HiredMath.GuardDayWage(3, -4, GuardLiving.Beds, false) == HiredMath.GuardDayWage(3, 0, GuardLiving.Beds, false)
          && HiredMath.GuardDayWage(3, 9, GuardLiving.Beds, false) == HiredMath.GuardDayWage(3, 3, GuardLiving.Beds, false) && HiredMath.GuardDayWage(0, 1, GuardLiving.Beds, false) >= 1,
            "an age out of range is read as the nearest; never a wage of nothing");
        C(HiredMath.GuardDayWage(6, 1, GuardLiving.Beds, false) == 2 * HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false), "the wage goes by the fighters");
        int season = HiredMath.Period(45, ServicePayWhen.PerSeason);
        C(season == 610 && season < 45 * HiredMath.SeasonDays && HiredMath.Period(45, ServicePayWhen.PerDay) == 45, $"a season ahead is a tenth less than by the day, to tens ({season})");
        C(Math.Abs(HiredMath.DayOf(season, ServicePayWhen.PerSeason) - 45) <= 1 && HiredMath.DayOf(45, ServicePayWhen.PerDay) == 45, "a day's wage read back from a payment");
        C(HiredMath.EscortDayWage(3, 1, false) == 54 && HiredMath.EscortDayWage(3, 1, false) > HiredMath.GuardDayWage(3, 1, GuardLiving.Beds, false), "an escort's day away is dearer than a guard's (the road's risk)");
        C(45 * HiredMath.SeasonDays >= 600, "a season of three guards costs something real: more than a bounty's least price several times over");
        C(HiredMath.Asking(45, TakerWhy.Ally, 0.5f, false, ServicePayWhen.PerDay) < HiredMath.Asking(45, TakerWhy.Peace, 0.5f, false, ServicePayWhen.PerDay)
          && HiredMath.Asking(45, TakerWhy.Peace, 0.5f, true, ServicePayWhen.PerDay) > HiredMath.Asking(45, TakerWhy.Peace, 0.5f, false, ServicePayWhen.PerDay),
            "an ally asks less, a mere neighbour more, a dear answer half again");
        C(HiredMath.Asking(610, TakerWhy.Mercenaries, 0.3f, false, ServicePayWhen.PerSeason) % 10 == 0 && HiredMath.Asking(0, TakerWhy.Peace, 0.5f, false, ServicePayWhen.PerDay) >= 1,
            "a season's asking to tens; never nothing");
        C(HiredMath.Renewed(45, 80f) < 45 && HiredMath.Renewed(45, 50f) == 45, "guards in good spirits renew for a little less");

        // ================= How many =================

        C(HiredMath.AskMost(0f) == ServiceMath.GuardsLeast && HiredMath.AskMost(100000f) == 4 && HiredMath.AskMost(1e7f) == ServiceMath.GuardsMost && HiredMath.AskMost(float.NaN) == 2,
            "the colony may ask for two, one more each step of wealth, six at most");
        C(HiredMath.SendMost(1) == 3 && HiredMath.SendMost(3) == 4 && HiredMath.SendMost(6) == 6, "a small people spares few");
        C(HiredMath.Sends(6, 1, 0.9f) == 3 && HiredMath.Sends(6, 1, 0.1f) == 2 && HiredMath.Sends(2, 5, 0.1f) == 2 && HiredMath.Sends(1, 5, 0.1f) == 1 && HiredMath.Sends(4, 5, 0.9f) == 4,
            "they send what was asked as far as they can spare, now and then one fewer, never fewer than two");

        // ================= Who answers =================

        float bounty = ServiceMath.AnswerChance(TakerWhy.Mercenaries, 0, false, 4f, false, 2, 3);
        C(HiredMath.FindChance(bounty, HiredWork.Guards, false) < bounty && HiredMath.FindChance(bounty, HiredWork.Guards, true) < HiredMath.FindChance(bounty, HiredWork.Guards, false)
          && HiredMath.FindChance(bounty, HiredWork.Escort, false) < bounty && HiredMath.FindChance(bounty, HiredWork.Bounty, false) == bounty,
            "the right people are not always to be found: fewer take guards than a bounty, fewer still an open-ended watch");
        C(HiredMath.FindChance(0f, HiredWork.Guards, false) == 0f && HiredMath.FindChance(float.NaN, HiredWork.Guards, false) == 0f && HiredMath.FindChance(5f, HiredWork.Escort, false) <= 0.9f,
            "never sure, never from nobody");

        // ================= Time and pay =================

        C(HiredMath.PayTicks(ServicePayWhen.PerDay) == ServiceMath.PayEveryDays * Day && HiredMath.PayTicks(ServicePayWhen.PerSeason) == HiredMath.SeasonDays * Day,
            "by the day settled every few days; by the season each season");
        C(HiredMath.DaysOwed(-1, Day) == 0 && HiredMath.DaysOwed(0, 0) == 0 && HiredMath.DaysOwed(0, Hour) == 1 && HiredMath.DaysOwed(0, 3 * Day) == 3 && HiredMath.DaysOwed(0, 3 * Day + 2 * Hour) == 4,
            "days served counted whole, a part of a day as one");
        C(!HiredMath.UnpaidTooLong(-1, 99 * Day) && !HiredMath.UnpaidTooLong(0, 10 * Hour) && HiredMath.UnpaidTooLong(0, ServiceMath.UnpaidGraceHours * Hour), "a missed wage waits a day, then they go");
        C(!HiredMath.TermOver(-1, 999 * Day) && !HiredMath.TermOver(15 * Day, 10 * Day) && HiredMath.TermOver(15 * Day, 15 * Day), "a season's term ends; an open-ended one never by itself");
        C(HiredMath.TermWord(0, 15 * Day, Day) == "early" && HiredMath.TermWord(0, 15 * Day, 8 * Day) == "half" && HiredMath.TermWord(0, 15 * Day, 14 * Day) == "late"
          && HiredMath.TermWord(0, -1, 5 * Day) == "open", "how far a term has gone in words, never a count of days");

        // ================= Their spirits =================

        float m = ServiceMath.MoraleStart;
        C(HiredMath.Day(m, true, false, true, false) > m && HiredMath.Day(m, false, true, true, false) < m && HiredMath.Day(m, true, false, false, true) < m,
            "a bed and a meal raise their spirits; a night on the floor or a day hungry lower them");
        C(HiredMath.Morale(95f, 20f) == 100f && HiredMath.Morale(5f, -20f) == 0f && HiredMath.Morale(float.NaN, 0f) == ServiceMath.MoraleStart, "spirits stay within 0 and 100");
        C(HiredMath.Morale(m, ServiceMath.MoraleMissed) < ServiceMath.RenewAt + 5f && ServiceMath.MoraleComrade < ServiceMath.MoraleMissed + 5f,
            "a missed wage and a comrade lost weigh heavily");
        C(HiredMath.MoraleWord(80f) == "good" && HiredMath.MoraleWord(50f) == "content" && HiredMath.MoraleWord(30f) == "grumbling" && HiredMath.MoraleWord(10f) == "sour", "spirits in words");
        C(HiredMath.Renews(ServiceMath.RenewAt) && !HiredMath.Renews(ServiceMath.RenewAt - 1f) && HiredMath.Quits(ServiceMath.QuitBelow - 1f) && !HiredMath.Quits(ServiceMath.QuitBelow),
            "content enough, they renew; sour, they give it up");
        C(!HiredMath.TooManyLost(3, 1) && HiredMath.TooManyLost(3, 2) && HiredMath.TooManyLost(4, 2) && !HiredMath.TooManyLost(0, 0), "half of them fallen, they end it");
        C(HiredMath.Hopeless(1000f, 300f) && !HiredMath.Hopeless(600f, 300f) && !HiredMath.Hopeless(0f, 0f) && !HiredMath.Hopeless(float.NaN, 100f), "a fight three times their side's strength is hopeless");
        // The review of 7 December 2026: the last of a band (a lone doctor, master or tamer, or a guard the last one standing)
        // taken into the colony was counted fallen an hour later ("has died", their spirits down) and the contract ended as if
        // they had not lived through it.
        C(HiredMath.Fell(0, 3, 2) == 1 && HiredMath.Fell(2, 3, 2) == 2 && HiredMath.Fell(0, HiredMath.ServingAfterJoin(1), 0) == 0
          && HiredMath.Fell(0, HiredMath.ServingAfterJoin(3), 2) == 0 && HiredMath.Fell(-1, 0, -1) == 0, "one who joined the colony is never counted fallen");
        C(HiredMath.ServingAfterJoin(1) == 0 && HiredMath.ServingAfterJoin(4) == 3 && HiredMath.ServingAfterJoin(0) == 0
          && HiredMath.Came(HiredMath.ServingAfterJoin(4), 1) == 4 && HiredMath.Came(-1, -1) == 0, "those who came are those serving and those who joined");
        C(HiredMath.Goodwill(HireEnd.Joined, true) == 0 && (int)HireEnd.Joined == 13, "the last of them joined: neither kept nor broken, the ending saved at the end");

        // ================= How it ends =================

        C(HiredMath.Goodwill(HireEnd.Kept, true) > 0 && HiredMath.Goodwill(HireEnd.Kept, false) < 0 && HiredMath.Goodwill(HireEnd.Unpaid, true) < 0
          && HiredMath.Goodwill(HireEnd.Betrayed, true) < HiredMath.Goodwill(HireEnd.Unpaid, true) && HiredMath.Goodwill(HireEnd.Quit, true) == 0,
            "their people remember: a contract kept, unpaid, turned on");
        C(HiredMath.EscortOwed(HireEnd.Kept, 3, 0, 54, 5, true) == 390 && HiredMath.EscortOwed(HireEnd.CaravanLost, 3, 0, 54, 5, true) < 390
          && HiredMath.EscortOwed(HireEnd.NoCaravan, 3, 0, 54, 0, true) == 120 && HiredMath.EscortOwed(HireEnd.Betrayed, 3, 0, 54, 5, true) == 0,
            "escorts paid the days away and their fee; half the days for a caravan lost; the fee alone for none; nothing turned on");
        C(HiredMath.EscortOwed(HireEnd.Gone, 3, 3, 54, 5, true) > HiredMath.EscortOwed(HireEnd.Gone, 3, 0, 54, 5, true) && HiredMath.EscortOwed(HireEnd.Kept, 3, 0, 12, 5, false) == 60
          && HiredMath.EscortOwed(HireEnd.NoCaravan, 3, 0, 12, 0, false) == 0, "a part for the fallen; goods by the day alone");

        // ================= Staying with the colony =================

        C(!HiredMath.MayAskToStay(10f, 80f, true, false, -1, 100 * Day) && !HiredMath.MayAskToStay(40f, 40f, true, false, -1, 100 * Day)
          && !HiredMath.MayAskToStay(40f, 80f, false, false, -1, 100 * Day) && !HiredMath.MayAskToStay(40f, 80f, true, true, -1, 100 * Day)
          && !HiredMath.MayAskToStay(40f, 80f, true, false, 90 * Day, 100 * Day) && HiredMath.MayAskToStay(40f, 80f, true, false, -1, 100 * Day),
            "only after long service, in good spirits, with a reason, once a contract, and seldom at the colony");
        int asks = 0;
        for (int i = 0; i < 1000; i++) if (HiredMath.JoinRoll(i / 1000f)) asks++;
        C(asks == 50 && ServiceMath.JoinWeekly <= 0.05f, $"rarely: a weekly chance of one in twenty at most ({asks} in 1000)");
        C(HiredMath.Bond(ServiceMath.JoinBond) && !HiredMath.Bond(ServiceMath.JoinBond - 1), "a bond strong enough to stay for");

        // ================= The knobs in one place =================

        string svc = Path.Combine(root, "Source", "ColonyCouncil", "Services");
        string math = File.ReadAllText(Path.Combine(svc, "ServiceMath.cs"));
        string hmath = File.ReadAllText(Path.Combine(svc, "HiredMath.cs"));
        int knobs = math.IndexOf("Balance: the knobs", StringComparison.Ordinal), price = math.IndexOf("================= The price", StringComparison.Ordinal);
        foreach (var k in new[] { "GuardDayWageByAge", "CampExtra", "SeasonDiscount", "RenewDiscount", "MercenaryWage", "EscortFactor", "GuardsLeast", "WealthPerGuard", "GuardFind", "PayEveryDays",
                     "MoraleStart", "MoraleHoused", "LosesTooMany", "JoinAfterDays", "JoinBond", "EscortWaitDays", "MaxGuardContracts" })
        {
            int at = math.IndexOf(" " + k + " =", StringComparison.Ordinal);
            if (at < 0) at = math.IndexOf(" " + k + ",", StringComparison.Ordinal);
            C(at > knobs && at < price, "a knob in the one block: " + k);
        }
        C(!Regex.IsMatch(hmath, @"const (float|int) (Wage|Camp|Season(?!Days)|Morale|Join)"), "the rules read the knobs, they don't keep their own");

        // ================= The wiring =================

        C((int)HiredWork.Bounty == 0 && (int)HiredWork.Guards == 1 && (int)HiredWork.Escort == 2 && (int)ServicePayWhen.PerSeason == 3, "the new kinds saved at the end: older saves load");
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string all = string.Join("\n", Directory.GetFiles(svc, "*.cs").Select(File.ReadAllText));
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Hired.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all + File.ReadAllText(Path.Combine(src, "UI", "MainTabWindow_Defenses.cs")) + File.ReadAllText(Path.Combine(src, "Dealings", "Dealings.cs")),
            "\"((?:CC_Hire|CC_Tab_Hired)[A-Za-z_]*)\"").Select(mt => mt.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        C(used.Count > 100, $"the words read ({used.Count})");
        foreach (var k in used) C(keyed.ContainsKey(k), "a word for " + k);
        foreach (var rest in new[] { "Send_Comms", "Send_Fire", "WordOut", "OfferCame", "Taken", "Withdrawn", "NotSent", "LapsedOffers", "LapsedNobody", "Report_Call" })
            C(keyed.ContainsKey("CC_Hire_" + rest), "the frame's step said for hired help: " + rest);
        foreach (HiredWork k in new[] { HiredWork.Guards, HiredWork.Escort })
            C(keyed.ContainsKey("CC_Hire_Why_OneOpen_" + k) && keyed.ContainsKey("CC_Hire_Why_OneLive_" + k), "one at a time, said: " + k);
        foreach (HireEnd e in Enum.GetValues(typeof(HireEnd)))
            C(keyed.ContainsKey("CC_Hire_Guards_End_" + e) && keyed.ContainsKey("CC_Hire_Escort_End_" + e), "how it ended, said: " + e);
        foreach (var e in new[] { "Kept", "Dismissed", "Unpaid", "Quit", "Losses" }) C(keyed.ContainsKey("CC_Hire_Line_End_" + e), "a guard's last word: " + e);
        foreach (var e in new[] { "Kept", "NoCaravan", "CaravanLost", "Gone" }) C(keyed.ContainsKey("CC_Hire_Line_Escort_" + e), "an escort's last word: " + e);
        foreach (var w in new[] { "good", "content", "grumbling", "sour" }) C(keyed.ContainsKey("CC_Hire_Morale_" + w), "spirits said: " + w);
        foreach (var w in new[] { "early", "half", "late", "open" }) C(keyed.ContainsKey("CC_Hire_Term_" + w), "a term said: " + w);
        foreach (var w in new[] { "tribal", "medieval", "industrial", "spacer" })
            C(keyed.ContainsKey("CC_Hire_Fighters_" + w) && keyed.ContainsKey("CC_Hire_Line_Arrive_" + w), "every age by the answering people's: " + w);
        C(keyed["CC_Hire_Fighters_tribal"].Contains("warriors") && keyed["CC_Hire_Fighters_medieval"].Contains("men-at-arms") && keyed["CC_Hire_Fighters_industrial"].Contains("mercenaries"),
            "warriors of a tribe, men-at-arms, mercenaries");
        foreach (var w in new[] { "Bond", "PeopleGone", "DebtOfLife" }) C(keyed.ContainsKey("CC_Hire_Stay_" + w), "a reason to stay worth a story: " + w);
        foreach (var w in new[] { "hiredUnpaid", "hiredQuit", "hiredLosses" }) C(keyed.ContainsKey("CC_Camp_End_" + w), "their camp's going said: " + w);
        foreach (var kv in keyed)
        {
            C(!kv.Value.Contains("—") && !kv.Value.Contains("!"), "no dashes or exclamations: " + kv.Key);
            C(!Regex.IsMatch(kv.Value, @"\b\d+ (hours?|days?) (left|remaining)\b|\{[A-Z]+\} (hours?|days?) (left|remaining)"), "no countdown: " + kv.Key);
            if (kv.Key.StartsWith("CC_Hire_Line_"))
                C(Regex.Matches(kv.Value, @"[.?]").Count == 1 && (kv.Value.EndsWith(".") || kv.Value.EndsWith("?")), "one sentence: " + kv.Value);
        }

        // The camp of their own, the post in the colony's beds, the watch, the letter.
        var camps = XDocument.Load(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampKinds_GuardsOnContract.xml")).Root!;
        var kind = camps.Elements("ColonyCouncil.CampKindDef").FirstOrDefault(e => (string?)e.Element("defName") == "Rimfolk_Camp_GuardsOnContract");
        C(kind != null && (string?)kind.Element("fights") == "true" && (string?)kind.Element("weight") == "0" && (string?)kind.Element("joinChance") == "0"
          && (string?)kind.Element("workerClass") == "ColonyCouncil.CampWorker_HiredGuards" && kind.Element("work") == null && (string?)kind.Element("tensionPerDay") == "0",
            "their own camp fights, never comes by itself, never joins by the camp's own roll, and is paid only by the contract");
        C(kind?.Element("works")?.Elements("li").Any(e => e.Value == "Hunt") == true, "a camp of their own feeds itself off the land");
        string defs = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Rimfolk_HiredWork.xml"));
        int fight = defs.IndexOf("JobGiver_AIFightEnemies", StringComparison.Ordinal), own = defs.IndexOf("ColonyCouncil.JobGiver_HiredGuard", StringComparison.Ordinal);
        C(defs.Contains("<defName>Rimfolk_HiredGuardPost</defName>") && fight > 0 && own > fight, "at their post: the game's own fight first, then their own choice");
        C(defs.Contains("<defName>Rimfolk_HiredWatch</defName>") && defs.Contains("ColonyCouncil.JobDriver_HiredWatch"), "the watch at the gate is a job");
        C(defs.Contains("<letterClass>ColonyCouncil.ChoiceLetter_HiredStay</letterClass>"), "a letter asks when one of them would stay");
        string guards = File.ReadAllText(Path.Combine(svc, "Guards.cs")), billets = File.ReadAllText(Path.Combine(svc, "GuardBillets.cs")), escorts = File.ReadAllText(Path.Combine(svc, "Escorts.cs"));
        C(billets.Contains("Hosting.Meal(") && billets.Contains("ClaimBedIfNonMedical") && billets.Contains("c.roughToday = true") && billets.Contains("Bounties.BeastDanger"),
            "in the colony's beds: its meals, a bed claimed (the floor noted), beasts that threaten it");
        C(billets.Contains("AllowSatisfyLongNeeds => false"), "their meals and beds are their own choice's, not the game's");
        C(guards.Contains("HiredMath.Hopeless(") && guards.Contains("LordJob_Camp.MemoGuard") && guards.Contains("GuardBillets.Hold(c)"), "a hopeless fight held back from, in a camp or at the post");
        C(guards.Contains("OutsiderTend.Send(") && File.ReadAllText(Path.Combine(svc, "GuardBillets.cs")).Contains("Rimfolk_TendOutsider"), "the colony's doctor on asking; their own tend a comrade down");
        C(Regex.Matches(all, @"Guards\.TakeIn\(").Count == 1 && File.ReadAllText(Path.Combine(svc, "HiredStay.cs")).Contains("Guards.TakeIn(c, who)"),
            "joining only by the letter's answer, never bought");
        C(guards.Contains("c.fighters = HiredMath.ServingAfterJoin(c.fighters);") && guards.Contains("c.joined++;") && guards.Contains("Hands.End(c, HireEnd.Joined)")
          && guards.Contains("else End(c, HireEnd.Joined)") && guards.Contains("HiredMath.Came(c.fighters, c.joined).Named(\"COUNT\")")
          && File.ReadAllText(Path.Combine(svc, "Hands.cs")).Contains("end == HireEnd.Joined ? \"Joined\"") && File.ReadAllText(Path.Combine(svc, "ServiceBook.cs")).Contains("Scribe_Values.Look(ref joined, \"joined\")")
          && Regex.Matches(all, @"HiredMath\.Fell\(c\.fellSeen, c\.fighters, Hired\.Alive\(c\)\.Count\)").Count == 2,
            "the last of them taken in ends the contract as joined, said apart, never as fallen");
        C(!all.Contains("drafter.Drafted = true") && !Regex.IsMatch(all, @"SetFaction\(Faction\.OfPlayer") && !all.Contains("guest.SetGuestStatus(Faction.OfPlayer"),
            "hired people are never the colony's to command");
        C(guards.Contains("CampAnswers.Carry(") || File.ReadAllText(Path.Combine(svc, "Hired.cs")).Contains("CampAnswers.Carry("), "wages carried out to their camp's fire");
        C(File.ReadAllText(Path.Combine(svc, "Hired.cs")).Contains("new DilemmaEffect_CarryOut"), "wages carried out to them in the colony");
        C(all.Contains("VisualTouches.BandArrives(home, pawns)") && Regex.Matches(all, @"VisualTouches\.BandArrives").Count >= 3, "guards and escorts raise Quiet Wonders' dust as they walk in");

        // Escorts: how they travel with a caravan.
        foreach (var hook in new[] { @"typeof\(CaravanMaker\), nameof\(CaravanMaker\.MakeCaravan\)", @"typeof\(CaravanEnterMapUtility\), nameof\(CaravanEnterMapUtility\.Enter\)",
                     @"typeof\(MapDeiniter\), nameof\(MapDeiniter\.Deinit\)", @"typeof\(Caravan\), nameof\(Caravan\.GetInspectString\)" })
            C(Regex.IsMatch(escorts, @"\[HarmonyPatch\(" + hook), "an escort's hook: " + hook.Replace("\\", ""));
        C(escorts.Contains("PawnDiscardDecideMode.KeepForever") && escorts.Contains("ForcefullyKeptPawns.Remove(p)") && escorts.Contains("Arrivals.Release(p)"),
            "held in the world with the caravan, kept, and let go when it ends");
        C(!escorts.Contains("caravan.AddPawn") && !escorts.Contains(".AddPawn(p, ") && !escorts.Contains("SetGuestStatus"), "never put into the colony's caravan as its own");
        C(escorts.Contains("graph.StartingToil = wait;") && escorts.Contains("graph.AddToil(escortToil);"), "the escort group's toils in a fixed order, for a saved game");

        // The board: the council window's fifth view (the Defense window's second until 3 December 2026; HiredMoveTests).
        C(PagesMath.PagesIn(RimfolkWindow.Council, "Hired").SequenceEqual(new[] { "Hired" }) && PagesMath.ViewsOf(RimfolkWindow.Council).Count <= PagesMath.MaxViews,
            "the board is the council window's fifth view");
        C(PagesMath.ArticleOf("Hired") != null && FramedWindowsMath.TryKey("Hire", out _), "its \"?\" opens the Almanac; the request window has its frame");
        string window = File.ReadAllText(Path.Combine(src, "UI", "MainTabWindow_Council.cs"));
        C(window.Contains("case \"Hired\": HiredBoard.Draw(") && window.Contains("Nav.Observe(RimfolkWindow.Council, page"), "the window draws the board and keeps its place in back and forward");
        string board = File.ReadAllText(Path.Combine(svc, "HiredBoard.cs")), ui = File.ReadAllText(Path.Combine(svc, "HiredUi.cs"));
        C(ui.Contains("ThingDefOf.Silver") && ui.Contains("FactionChip(") && ui.Contains("UiKit.Portrait(") && ui.Contains("UiKit.Pill(") && ui.Contains("PriceBar("),
            "looks: silver by its icon, peoples by theirs, a band's portraits, pills, a price's parts");
        C(board.Contains("HiredUi.Band(") && board.Contains("HiredUi.Morale(") && board.Contains("HiredUi.Term(") && board.Contains("Inbox.Register("), "contracts as cards; in This week");
        C(File.ReadAllText(Path.Combine(svc, "BountyWindow.cs")).Contains("HiredUi.Likely(") && File.ReadAllText(Path.Combine(svc, "BountyWindow.cs")).Contains("HiredUi.PriceBar("),
            "the bounty's window redone: likelihood as dots, the price's parts as a bar");

        // The bounty's button only on a beast that is a danger now.
        C(!BountyMath.BeastThreat(false, false, false) && BountyMath.BeastThreat(true, false, false) && BountyMath.BeastThreat(false, true, false) && BountyMath.BeastThreat(false, false, true),
            "a beast a danger now: hostile, hunting the colony's own, or one that attacked them");
        C(File.ReadAllText(Path.Combine(svc, "Bounties.cs")).Contains("p.RaceProps.Animal && BeastDanger(p)"), "the button on a beast only while it is a danger");

        // One way of hiring guards: the dealings point to the board.
        C(File.ReadAllText(Path.Combine(src, "Dealings", "Dealings.cs")).Contains("\"CC_Hire_Deal_OnBoard\""), "a town's guard detail by letter points to the board");

        // The clock and the save.
        C(File.ReadAllText(Path.Combine(svc, "Services.cs")).Contains("Hired.Rare(b, now, Sched.Every(now, Sched.HourTicks, Sched.RareServices))"), "in the services' own pass, no new clock");
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var field in new[] { "pawns", "beds", "party", "guardBeds" }) C(estimate.Contains("Services/ServiceBook.cs:" + field), "the save's model of " + field);
        string book = File.ReadAllText(Path.Combine(svc, "ServiceBook.cs"));
        C(book.Contains("Scribe_Values.Look(ref morale, \"morale\", ServiceMath.MoraleStart)") && book.Contains("Scribe_Values.Look(ref termEnd, \"termEnd\", -1)"), "older saves load with their defaults");
        C(File.ReadAllText(Path.Combine(src, "Dilemmas", "AnswerMath.cs")).Contains("(\"hired\", ChronicleKind.World, \"ChoiceLetter_HiredStay\")"), "the answer to one who asks to stay is recorded");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
