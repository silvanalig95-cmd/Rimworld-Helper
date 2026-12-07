using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Hired work and skills on the request board (Source/ColonyCouncil/Services/Hands*.cs, Haulers.cs; docs/hired-work.md,
/// "Work and skills"): the pure rules (HandsMath: a crew's rate by age and skill and the work's price, the day wages, the
/// harvest's share, a town's prices and the carriers' cut and fee and the road's risk, what a lesson teaches and that it is
/// no shortcut, a tamer's fees and odds, how often the right person is found and whose ways fit), the knobs in ServiceMath's
/// one block, and the wiring: the kinds saved at the end, the words for every age and ending, the defs, the game's own jobs
/// for each work, hired people never the colony's, joining only by the letter, the board's tiles and cards, the save, the
/// Almanac, the preview.
/// </summary>
public static class HiredWorkTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "hired work: " + what);
        }
        const int Day = ServiceMath.DayTicks;

        // ================= The kinds =================

        C(HandsMath.IsHands(HiredWork.Builders) && HandsMath.IsHands(HiredWork.Tamer) && !HandsMath.IsHands(HiredWork.Guards) && !HandsMath.IsHands(HiredWork.Bounty),
            "work and skills are the kinds after the defence ones");
        C(HandsMath.Stays(HiredWork.Doctor) && !HandsMath.Stays(HiredWork.Haulers) && HandsMath.One(HiredWork.Teacher) && !HandsMath.One(HiredWork.Builders),
            "carriers only come for the load; a doctor, a master and a tamer come alone");

        // ================= Skill and a building crew =================

        C(Math.Abs(HandsMath.SkillFactor(10) - 1f) < 0.001f && HandsMath.SkillFactor(6) < 1f && HandsMath.SkillFactor(14) > 1f
          && HandsMath.SkillFactor(0) >= ServiceMath.SkillRateLow && HandsMath.SkillFactor(20) <= ServiceMath.SkillRateHigh, "a better hand asks more, within bounds");
        C(HandsMath.SkillRoll(6, 14, false, 0f) == 6 && HandsMath.SkillRoll(6, 14, false, 0.999f) == 14 && HandsMath.SkillRoll(6, 14, true, 0f) == 6 + ServiceMath.CallingSkill
          && HandsMath.SkillRoll(18, 20, true, 0.99f) == 20 && HandsMath.SkillRoll(6, 14, false, float.NaN) >= 6, "who comes is skilled within the bounds; a people whose ways fit sends a better one");
        C(HandsMath.BuildRate(0, 10) < HandsMath.BuildRate(1, 10) && HandsMath.BuildRate(1, 10) < HandsMath.BuildRate(2, 10) && HandsMath.BuildRate(2, 10) < HandsMath.BuildRate(3, 10)
          && HandsMath.BuildRate(1, 14) > HandsMath.BuildRate(1, 10), "a crew's rate by their age and skill");
        int room = HandsMath.ForWork(12000f, HandsMath.BuildRate(1, 10));
        C(room == 34, $"three medieval masons for a room of 12,000 work: about 34 silver ({room})");
        C(HandsMath.BuildRate(1, 10) < 3.6f, "a crew asks less than the game's own worth of the work (3.6 a 1000)");
        C(HandsMath.ForWork(0f, 2.8f) == 0 && HandsMath.ForWork(10f, 2.8f) == 1 && HandsMath.ForWork(float.NaN, 2f) == 0 && HandsMath.ForWork(5000f, 0f) == 0,
            "no work, nothing; any work, a silver at least");
        C(HandsMath.WorkOwing(12000f, 2.8f, 20) == 14 && HandsMath.WorkOwing(1000f, 2.8f, 50) == 0, "what is owed is the work's price less what was paid, never below nothing");
        C(!HandsMath.IdleTooLong(-1, 99 * Day) && !HandsMath.IdleTooLong(0, Day) && HandsMath.IdleTooLong(0, (int)(ServiceMath.IdleDays * Day)), "a crew with nothing to do goes home in time");

        // ================= Wages by the day =================

        C(HandsMath.HandsDayWage(4, 1) * 10 == 400, $"four medieval harvest hands for ten days: 400 silver ({HandsMath.HandsDayWage(4, 1) * 10})");
        C(HandsMath.HandsDayWage(1, 1) < HiredMath.DayWageEach(1), "a hand's day costs less than a guard's");
        C(HandsMath.DoctorDayWage(1, 10) * 5 == 90 && HandsMath.SurgeryFee(1) == 25, "a medieval barber-surgeon for five days: 90 silver, 25 an operation");
        C(HandsMath.MedicineDose(10f) == 13 && HandsMath.MedicineDose(0f) >= 1, "the doctor's own medicine is charged a dose at its worth and a third");
        C(HandsMath.MasterDayWage(1, 12) == 15 && HandsMath.MasterDayWage(1, 16) > HandsMath.MasterDayWage(1, 12) && HandsMath.MasterDayWage(1, 16) * 7 >= 120
          && HandsMath.MasterDayWage(1, 16) * 7 <= 140, $"a medieval master of 16 for seven days: about 130 silver ({HandsMath.MasterDayWage(1, 16) * 7})");
        C(HandsMath.DoctorDayWage(-3, 10) == HandsMath.DoctorDayWage(0, 10) && HandsMath.DoctorDayWage(9, 10) == HandsMath.DoctorDayWage(3, 10), "an age out of range is read as the nearest");

        // ================= The harvest's share =================

        float carry = 0f;
        int s1 = HandsMath.Share(10, ref carry);
        C(s1 == 1 && Math.Abs(carry) < 0.001f, "a tenth of ten is one");
        carry = 0f;
        int s2 = HandsMath.Share(5, ref carry) + HandsMath.Share(5, ref carry);
        C(s2 == 1, "a part of a unit is carried to the next crop, nothing lost to rounding");
        carry = 0.95f;
        C(HandsMath.Share(1, ref carry) <= 1 && HandsMath.Share(0, ref carry) == 0, "never more than was reaped");

        // ================= Carriers =================

        C(HandsMath.Carriers(0f, false) == 1 && HandsMath.Carriers(120f, false) == 2 && HandsMath.Carriers(120f, true) == 1 && HandsMath.Carriers(9999f, false) == ServiceMath.CarriersMost,
            "carriers by the load's weight, fewer with pack animals, five at most");
        C(Math.Abs(HandsMath.TripDays(12f) - 3f) < 0.01f && HandsMath.TripDays(30f) > HandsMath.TripDays(12f), "the trip: the road there and back and a day in the town");
        int sale = HandsMath.TownPrice(300f, 2, false), cut = HandsMath.Cut(sale, ServiceMath.HaulCut);
        C(sale == 195 && cut == 29 && sale - cut == 166, $"300 silver of goods sold in a steady town: 195 there, 29 their cut, 166 back ({sale}, {cut})");
        C(HandsMath.TownPrice(300f, 0, false) < sale && HandsMath.TownPrice(300f, 4, false) > sale && HandsMath.TownPrice(300f, 2, true) > 300 && HandsMath.TownPrice(300f, 0, true) > HandsMath.TownPrice(300f, 4, true),
            "a struggling town pays less and asks more; a town asks more than goods are worth");
        C(HandsMath.TownPrice(0f, 2, false) == 0 && HandsMath.Cut(0, 0.15f) == 0, "nothing for nothing");
        C(HandsMath.HaulFee(1, 0, 1f) >= 10 && HandsMath.HaulFee(3, 1, 24f) % 10 == 0 && HandsMath.HaulFee(3, 1, 40f) > HandsMath.HaulFee(3, 1, 10f), "a trip's fee by the carriers and the road, to tens");
        C(HandsMath.LossChance(40f, false) > HandsMath.LossChance(5f, false) && HandsMath.LossChance(10f, true) > HandsMath.LossChance(10f, false) && HandsMath.LossChance(10f, false) < 0.2f,
            "the road's risk: a longer road and winter make a loss likelier, never likely");
        // The review of 7 December 2026: a load of one was lost whole, told as "sold the rest" or "brings the rest".
        C(HandsMath.Lost(10) == 4 && HandsMath.Lost(2) == 1 && HandsMath.Lost(1) == 0 && HandsMath.Lost(0) == 0 && HandsMath.Lost(-3) == 0,
            "part of a load lost, never all of it");

        // ================= Lessons =================

        C(Math.Abs(HandsMath.LessonXpPerHour(16, 4) - ServiceMath.LessonXpPerHour) < 0.01f && HandsMath.LessonXpPerHour(16, 14) == 0f && HandsMath.LessonXpPerHour(16, 20) == 0f
          && HandsMath.LessonXpPerHour(16, 10) > 0f && HandsMath.LessonXpPerHour(16, 10) < HandsMath.LessonXpPerHour(16, 6), "the further below the master, the more a student learns; nothing past the master");
        float dayXp = HandsMath.LessonDayXp(16, 4);
        C(Math.Abs(dayXp - 350f) < 1f, $"a student of 4 with a master of 16: about 350 a day ({dayXp})");
        // The game's own curve for a level: 1000 at 0, 10,000 at 9 (SkillRecord.XpForLevelUpCurve): level 4 to 5 takes about 5000.
        C(5000f / dayXp > 7f, "no shortcut to mastery: more than a week of lessons a level, even far below the master");
        C(HandsMath.MasterLevelFor(0) == ServiceMath.MasterSkillLeast && HandsMath.MasterLevelFor(8) == 16 && HandsMath.MasterLevelFor(15) == 20, "the master asked for stands well above the best student");

        // ================= Taming and training =================

        C(HandsMath.TameFee(1, 0.5f) == 35 && HandsMath.TameFee(1, 0.9f) > HandsMath.TameFee(1, 0.5f) && HandsMath.TrainFee(1) == 12, "a medieval tamer: 35 for a middling beast, wilder dearer, 12 a skill learnt");
        C(HandsMath.WildnessFactor(1f) == 0f && Math.Abs(HandsMath.WildnessFactor(0.5f) - 1f) < 0.001f && HandsMath.WildnessFactor(0f) == 2f, "the wildest can't be tamed; a tamer beast is easy");
        C(HandsMath.TameChance(0.5f, 1f) == 0.5f && HandsMath.TameChance(2f, 2f) <= 0.95f && HandsMath.TameChance(float.NaN, 1f) == 0f, "one try's odds: the tamer's own chance by the wildness, never sure");
        C(HandsMath.TrainChance(0.3f, 0.2f) > HandsMath.TrainChance(0.3f, 0.9f) && HandsMath.TrainChance(0f, 1f) >= 0.05f && HandsMath.TrainChance(5f, 0f) <= 0.95f, "training's odds by the trainer and the beast");

        // ================= Who answers =================

        float answer = ServiceMath.AnswerChance(TakerWhy.Calling, 0, false, 4f, false, 2, 3);
        foreach (var k in new[] { HiredWork.Builders, HiredWork.Harvest, HiredWork.Haulers, HiredWork.Doctor, HiredWork.Teacher, HiredWork.Tamer })
            C(HandsMath.FindChance(answer, k) < answer && HandsMath.FindChance(answer, k) > 0f && HandsMath.FindChance(0f, k) == 0f && HandsMath.FindChance(float.NaN, k) == 0f
              && HandsMath.FindChance(5f, k) <= 0.9f, "the right people are not always to be found, never sure: " + k);
        C(HandsMath.FindChance(answer, HiredWork.Teacher) < HandsMath.FindChance(answer, HiredWork.Harvest), "a master who teaches is harder to find than harvest hands");
        C(HandsMath.Fits(HiredWork.Builders, PeoplesMath.Artisans, null, null) && HandsMath.Fits(HiredWork.Harvest, PeoplesMath.Herders, null, null)
          && HandsMath.Fits(HiredWork.Haulers, PeoplesMath.Traders, null, null) && HandsMath.Fits(HiredWork.Doctor, PeoplesMath.Healers, null, null)
          && HandsMath.Fits(HiredWork.Tamer, PeoplesMath.Tamers, null, null) && HandsMath.Fits(HiredWork.Teacher, PeoplesMath.Mercenaries, null, "Shooting")
          && !HandsMath.Fits(HiredWork.Teacher, PeoplesMath.Mercenaries, null, "Cooking") && !HandsMath.Fits(HiredWork.Doctor, PeoplesMath.Salvagers, null, null),
            "whose ways fit: a builders' guild, farmers, traders, a healers' order, beast-tamers, a master's own calling");
        C(HandsMath.Fits(HiredWork.Haulers, null, "TradersGuild", null) && !HandsMath.Fits(HiredWork.Haulers, null, "Empire", null), "the player's mods' peoples by name");
        foreach (var kv in HandsMath.Callings)
        foreach (var calling in kv.Value)
            C(PeoplesMath.IsCalling(calling), "a calling Rimfolk's peoples have: " + calling);
        var active = File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "factions.tsv")).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length > 2 && p[2] == "yes")
            .Select(p => p[0]).ToHashSet();
        foreach (var kv in HandsMath.ModPeoples)
        foreach (var def in kv.Value)
            C(active.Contains(def), "a mod's people named for " + kv.Key + " is in the player's active list: " + def);

        // ================= The knobs =================

        string svc = Path.Combine(root, "Source", "ColonyCouncil", "Services");
        string math = File.ReadAllText(Path.Combine(svc, "ServiceMath.cs"));
        string hmath = File.ReadAllText(Path.Combine(svc, "HandsMath.cs"));
        int knobs = math.IndexOf("Balance: the knobs", StringComparison.Ordinal), price = math.IndexOf("================= The price", StringComparison.Ordinal);
        foreach (var k in new[] { "HandDayWageByAge", "BuildRateByAge", "SkillRateStep", "HarvestShare", "DoctorDayWageByAge", "SurgeryFeeByAge", "OwnMedicineMarkup", "MasterDayWageByAge",
                     "TameFeeByAge", "TrainFeeByAge", "HaulCut", "HaulTilesPerDay", "BuildersMost", "HandSkillLeast", "LessonXpPerHour", "LessonGapLeast", "TameTries", "BuildFind",
                     "HarvestDays", "IdleDays", "HandsJoinAfterDays", "MaxHandsContracts" })
        {
            int at = math.IndexOf(" " + k + " =", StringComparison.Ordinal);
            if (at < 0) at = math.IndexOf(" " + k + ",", StringComparison.Ordinal);
            C(at > knobs && at < price, "a knob in the one block: " + k);
        }
        C(!Regex.IsMatch(hmath, @"const (float|int) "), "the rules read the knobs, they keep none of their own");

        // ================= The wiring =================

        C((int)HiredWork.Builders == 3 && (int)HiredWork.Harvest == 4 && (int)HiredWork.Haulers == 5 && (int)HiredWork.Doctor == 6 && (int)HiredWork.Teacher == 7 && (int)HiredWork.Tamer == 8,
            "the new kinds saved at the end: older saves load");
        C((int)ServicePay.Share == 3 && (int)ServicePayWhen.ByWork == 4 && (int)ServicePayWhen.PerPiece == 5 && (int)HireEnd.Done == 10 && (int)HireEnd.Idle == 11 && (int)HireEnd.Robbed == 12,
            "the new terms and endings saved at the end");
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        var hands = new[] { "Hands.cs", "HandsWork.cs", "HandsJobs.cs", "HandsCamp.cs", "HandsUi.cs", "HandsWindow.cs", "HandsBoard.cs", "Haulers.cs" }
            .ToDictionary(f => f, f => File.ReadAllText(Path.Combine(svc, f)));
        string handsAll = string.Join("\n", hands.Values);
        string all = string.Join("\n", Directory.GetFiles(svc, "*.cs").Select(File.ReadAllText));

        // The words.
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_HiredWork.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all, "\"(CC_Work_[A-Za-z_]*[A-Za-z])\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.Count > 150, $"the words read ({used.Count})");
        foreach (var k in used) C(keyed.ContainsKey(k), "a word for " + k);
        var kinds = new[] { "Builders", "Harvest", "Haulers", "Doctor", "Teacher", "Tamer" };
        foreach (var k in kinds)
        {
            foreach (var age in new[] { "tribal", "medieval", "industrial", "spacer" }) C(keyed.ContainsKey("CC_Work_Who_" + k + "_" + age), "every age by the answering people's: " + k + " " + age);
            foreach (var part in new[] { "CC_Work_Ask_" + k, "CC_Work_Ask_" + k + "_Line", "CC_Work_Ask_" + k + "_Act", "CC_Work_Win_Title_" + k, "CC_Work_Win_Intro_" + k, "CC_Work_Kind_" + k,
                         "CC_Work_EndLabel_" + k, "CC_Work_TakeFor_Tip_" + k })
                C(keyed.ContainsKey(part), "a word for " + part);
            if (k != "Haulers")
                foreach (var part in new[] { "CC_Work_Arrived_" + k, "CC_Work_ArrivedLabel_" + k, "CC_Work_Line_Arrive_" + k }) C(keyed.ContainsKey(part), "a word for " + part);
        }
        C(keyed["CC_Work_Who_Builders_medieval"].Contains("masons") && keyed["CC_Work_Who_Doctor_medieval"].Contains("barber-surgeon") && keyed["CC_Work_Who_Doctor_industrial"].Contains("doctor")
          && keyed["CC_Work_Who_Doctor_spacer"].Contains("medic") && keyed["CC_Work_Who_Harvest_tribal"].Contains("harvest hands"),
            "tribal hands and healers, medieval masons and a barber-surgeon, industrial workers and a doctor, spacer technicians and a medic");
        foreach (var e in new[] { "Done", "Kept", "Dismissed", "Idle", "Unpaid", "Losses", "Betrayed", "Robbed", "Gone" })
        {
            C(keyed.ContainsKey("CC_Work_End_" + e) && keyed.ContainsKey("CC_Work_Line_End_" + e), "how it ended, said: " + e);
            if (e != "Done" && e != "Robbed") C(keyed.ContainsKey("CC_Work_Haul_End_" + e), "carriers' ending said: " + e);
        }
        // The player's report of 6 December 2026: a master hired to teach walked off the map within hours, sent to the middle
        // of the colony's buildings, which was a wall; the game's travel duty walks anyone who can't reach their spot off the map.
        string pace = File.ReadAllText(Path.Combine(src, "Pace.cs"));
        C(pace.Contains("Reachable();") && pace.Contains("p.CanReach(c, PathEndMode.OnCell, MaxDanger(p))") && pace.Contains("SetDestination(near)")
          && pace.Contains("SetDestination(p.Position)") && pace.Contains("if (p != null && !Reaches(p, FlagLoc)) UpdateAllDuties();"),
            "a group on an errand goes to a spot it can reach (one near it, or where it stands), never off the map for a wall in the way");
        C(hands["HandsCamp.cs"].Contains("var at = Open(post, lord.Map);"), "hired hands keep about open ground near their post, not a wall");
        C(keyed.ContainsKey("CC_Work_End_Left") && hands["Hands.cs"].Contains("end == HireEnd.Gone && Hired.Alive(c).Count > 0 ? \"Left\""),
            "hired help gone from the land: fallen or left, said apart");
        C(keyed.ContainsKey("CC_Work_End_Joined") && keyed["CC_Work_End_Joined"].Contains("joined the colony") && !keyed["CC_Work_End_Joined"].Contains("did not live"),
            "the last of them taken into the colony: said as joined, not as fallen");
        // The review of 7 December 2026: carriers out on the road when the colony left (or lost) its land came back to no gate,
        // and the trip's end threw each hour, never ending; a gift's fee the stores couldn't cover was told as paid, and their
        // people remembered a contract kept.
        string haul = hands["Haulers.cs"];
        C(haul.Contains("if (c.home == null || !Find.Maps.Contains(c.home))") && haul.Contains("End(c, HireEnd.Gone, W(\"CC_Work_Haul_End_HomeGone\"")
          && haul.IndexOf("CC_Work_Haul_End_HomeGone", StringComparison.Ordinal) < haul.IndexOf("if (w.back >= 0 && now >= w.back) Back(c);", StringComparison.Ordinal),
            "carriers whose colony left its land end there, before coming back to no gate");
        C(!keyed["CC_Work_Haul_End_Done_Deliver"].Contains("{FEE}") && !keyed["CC_Work_Haul_End_Robbed_Deliver"].Contains("{FEE}") && keyed["CC_Work_Haul_FeePaid"].Contains("{FEE}")
          && keyed["CC_Work_Haul_FeeShort"].Contains("paid short") && haul.Contains("paidInFull ? \"CC_Work_Haul_FeePaid\" : \"CC_Work_Haul_FeeShort\"")
          && haul.Contains("end == HireEnd.Done && paidInFull) FactionMemory.Note(f, \"contractKept\"") && haul.Contains("done && !paidInFull) FactionMemory.Note(f, \"contractBroken\""),
            "a gift's fee said paid only when it was, and paid short remembered as broken");
        foreach (var errand in new[] { "Sell", "Deliver", "Buy" })
        foreach (var part in new[] { "CC_Work_Haul_End_Done_", "CC_Work_Haul_End_Robbed_", "CC_Work_Haul_SetOut_", "CC_Work_Done_Haul_", "CC_Work_About_Haul_", "CC_Work_Win_Errand_" })
            C(keyed.ContainsKey(part + errand), "a carriers' errand said: " + part + errand);
        foreach (var rest in new[] { "Send_Comms", "Send_Fire", "WordOut", "OfferCame", "Taken", "Withdrawn", "NotSent", "LapsedOffers", "LapsedNobody", "Report_Call" })
            C(keyed.ContainsKey("CC_Work_" + rest), "the frame's step said for work: " + rest);
        foreach (var w in new[] { "Bond", "PeopleGone", "DebtOfLife" }) C(keyed.ContainsKey("CC_Work_Stay_" + w), "a reason to stay worth a story: " + w);
        foreach (var kv in keyed)
        {
            C(!kv.Value.Contains("—") && !kv.Value.Contains("!"), "no dashes or exclamations: " + kv.Key);
            C(!Regex.IsMatch(kv.Value, @"\b\d+ (hours?|days?) (left|remaining)\b|\{[A-Z]+\} (hours?|days?) (left|remaining)"), "no countdown: " + kv.Key);
            if (kv.Key.StartsWith("CC_Work_Line_"))
                C(Regex.Matches(kv.Value, @"[.?]").Count == 1 && (kv.Value.EndsWith(".") || kv.Value.EndsWith("?")), "one sentence: " + kv.Value);
        }

        // The defs: the duty, the jobs, their camp.
        string defs = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Rimfolk_HiredHands.xml"));
        int fight = defs.IndexOf("JobGiver_AIFightEnemies", StringComparison.Ordinal), own = defs.IndexOf("ColonyCouncil.JobGiver_HiredGuard", StringComparison.Ordinal);
        var radius = Regex.Match(defs, @"<targetAcquireRadius>(\d+)</targetAcquireRadius>");
        C(defs.Contains("<defName>Rimfolk_HiredHandPost</defName>") && fight > 0 && own > fight && radius.Success && int.Parse(radius.Groups[1].Value) <= 12,
            "at work: the game's own fight only against what comes right at them, then their own choice; never out after raiders");
        foreach (var job in new[] { "Build", "Reap", "Tend", "Surgery", "Teach", "Lesson", "Tame", "Train" })
            C(defs.Contains("<defName>Rimfolk_Hired" + job + "</defName>") && defs.Contains("ColonyCouncil.JobDriver_Hired" + job) && hands["HandsJobs.cs"].Contains("class JobDriver_Hired" + job),
                "a job of theirs: " + job);
        var camp = XDocument.Load(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampKinds_HandsOnContract.xml")).Root!.Elements("ColonyCouncil.CampKindDef").FirstOrDefault();
        C(camp != null && (string?)camp.Element("defName") == "Rimfolk_Camp_HandsOnContract" && (string?)camp.Element("fights") == "false" && (string?)camp.Element("weight") == "0"
          && (string?)camp.Element("joinChance") == "0" && (string?)camp.Element("workerClass") == "ColonyCouncil.CampWorker_HiredHands" && (string?)camp.Element("tensionPerDay") == "0",
            "their own camp: never comes by itself, never fights for the colony, never joins by the camp's own roll, paid only by the contract");

        // The game's own work, by someone not of the colony.
        string work = hands["HandsWork.cs"], jobs = hands["HandsJobs.cs"];
        C(jobs.Contains("frame.CompleteConstruction(pawn)") && jobs.Contains("StatDefOf.ConstructionSpeed") && jobs.Contains("HandsWork.Worked(pawn"),
            "builders: the game's own construction, the work counted for their pay");
        C(work.Contains("frame.SetFactionDirect(Faction.OfPlayer)") && work.Contains("\"MakeSolidThing\""), "a blueprint laid out as the colony's own frame, never the builders' people's");
        C(work.Contains("JobDefOf.HaulToContainer") && work.Contains("StoreUtility.IsInAnyStorage(x)") && work.Contains("!x.IsForbidden(Faction.OfPlayer)"),
            "the colony's materials from its stores only, carried by the game's hauling");
        C(work.Contains("plant.PlantCollected(p, PlantDestructionMode.Cut)") && work.Contains("HaulAIUtility.HaulToCellStorageJob(") && work.Contains("StatDefOf.PlantHarvestYield"),
            "harvest hands: the game's own reaping and hauling to the stores");
        C(work.Contains("TendUtility.DoTend(doctor, x, med)") && work.Contains("HealthAIUtility.FindBestMedicine(") && work.Contains("MedicalCareUtility.AllowsMedicine("),
            "a doctor: the game's own tend, the colony's medicine as its setting allows");
        C(work.Contains("bill.Notify_IterationCompleted(doctor, ings)") && work.Contains("ConsumeIngredient(") && jobs.Contains("Notify_BillWorkStarted(pawn)"),
            "operations: the game's own bill, its ingredients and its own risks");
        C(work.Contains("rec.Learn(xp)") && work.Contains("rec.LearnRateFactor()") && work.Contains("PlayOuts.CanJoin(s)"), "lessons: the game's own learning, passion and the day's limit; only students free to come");
        C(work.Contains("StatDefOf.TameAnimalChance") && work.Contains("manhunterOnTameFailChance") && work.Contains("R8CCamps.TrainKeepingMaster(") && work.Contains("TrainableUtility.TrainedTooRecently("),
            "a tamer: the game's own odds and risks, the game's wait between tries, the animal keeping its master");
        C(!handsAll.Contains("InteractionDefOf.TameAttempt"), "never the game's taming talk, which would tame the beast for the tamer's own people");
        C(Regex.Matches(all, @"\.SetFaction\(").Count == 1 && work.Contains("a.SetFaction(colony)"), "the only faction changed is a tamed animal's, to the colony's");
        C(!all.Contains("drafter.Drafted = true") && !all.Contains("guest.SetGuestStatus(Faction.OfPlayer"), "hired people are never the colony's to command");
        C(hands["Hands.cs"].Contains("Guards.AskToStay(c, here, now, ServiceMath.HandsJoinAfterDays)") && Regex.Matches(all, @"Guards\.TakeIn\(").Count == 1,
            "joining only by the letter's answer, never bought, after long enough");
        C(hands["Haulers.cs"].Contains("Couriers.Collect(") && hands["Haulers.cs"].Contains("Couriers.PaySilver(") && hands["Haulers.cs"].Contains("Couriers.Deliver("),
            "carriers through the couriers' frame: they come for the load and bring back the silver or the goods");
        C(hands["Hands.cs"].Contains("VisualTouches.BandArrives(home, pawns)"), "hired hands raise Quiet Wonders' dust as they walk in");
        C(work.Contains("MapFacts.ThreatOn(p.Map)") && jobs.Contains("MapFacts.ThreatOn(pawn.Map)"), "they keep out of a fight on the land: no work while it goes on");

        // No new clock, no per-tick scan.
        string hired = File.ReadAllText(Path.Combine(svc, "Hired.cs"));
        C(hired.Contains("Hands.Hour(c, now)") && hired.Contains("Haulers.Hour(c, now)"), "in the services' own pass, no new clock");
        C(!Regex.IsMatch(handsAll, @"override void (GameComponentTick|Tick|MapComponentTick)\(") && !Regex.IsMatch(handsAll, @"Sched\.Rare[A-Z]"), "no per-tick scans; no new offset");

        // The board and the windows: looks.
        string board = File.ReadAllText(Path.Combine(svc, "HiredBoard.cs"));
        foreach (var k in kinds) C(board.Contains("Work(HiredWork." + k), "a tile on the board for " + k);
        C(board.Contains("new Dialog_HireHands(map, kind)") && board.Contains("HandsBoard.Card(") && board.Contains("CC_Work_Week_UnderWay"), "the tiles open the request window; contracts as cards; in This week");
        C(hands["HandsUi.cs"].Contains("\"UI/Designators/Harvest\"") && hands["HandsUi.cs"].Contains("\"UI/Designators/Tame\"") && hands["HandsUi.cs"].Contains("HiredUi.IconOf(ThingDefOf.Wall)")
          && hands["HandsUi.cs"].Contains("SkillIcon("), "looks: the game's own icons for the work and the skills");
        C(hands["HandsBoard.cs"].Contains("HandsUi.StudentRow(") && hands["HandsBoard.cs"].Contains("HandsUi.AnimalChip(") && hands["HandsBoard.cs"].Contains("UiKit.Steps(")
          && hands["HandsBoard.cs"].Contains("HandsUi.CountChip(") && hands["HandsBoard.cs"].Contains("HiredUi.Band(") && hands["HandsBoard.cs"].Contains("HiredUi.Morale(")
          && hands["HandsBoard.cs"].Contains("HandsUi.Progress("), "the cards: the band, the work done as a bar, materials short as chips, students' bars, animals' pills, a trip's steps");
        C(hands["HandsWindow.cs"].Contains("HandsUi.CountChip(") && hands["HandsWindow.cs"].Contains("HiredUi.PriceBar(") && hands["HandsWindow.cs"].Contains("HiredUi.Likely(")
          && hands["HandsWindow.cs"].Contains("UiKit.Portrait(") && hands["HandsWindow.cs"].Contains("HandsUi.SkillIcon("), "the request window: chips by the game's icons, the price's parts, likelihood as dots, portraits");
        C(File.ReadAllText(Path.Combine(svc, "BountyWindow.cs")).Contains("HandsUi.SkillChip("), "an offer shows the skill of who they send");
        C(hands["HandsCamp.cs"].Contains("[HarmonyPatch(typeof(Blueprint_Build), nameof(Blueprint_Build.GetGizmos))]") && hands["HandsCamp.cs"].Contains("[HarmonyPatch(typeof(Frame), nameof(Frame.GetGizmos))]"),
            "the blueprint's button for marked blueprints");

        // The save.
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var field in new[] { "buildMarks", "students", "learnt", "tries" }) C(estimate.Contains("Services/ServiceBook.cs:" + field), "the save's model of " + field);
        string book = File.ReadAllText(Path.Combine(svc, "ServiceBook.cs"));
        C(Regex.Matches(book, @"Scribe_Deep\.Look\(ref work, ""work""\)").Count == 2, "the work kept with the request and the contract");
        C(book.Contains("Scribe_Values.Look(ref ownMedicine, \"ownMedicine\", true)") && book.Contains("Scribe_Values.Look(ref lastWorked, \"lastWorked\", -1)")
          && book.Contains("Scribe_Values.Look(ref age, \"age\", -1)"), "older saves load with their defaults");

        // The Almanac, the notes, the preview.
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Diplomacy.xml"));
        C(almanac.Contains("<heading>Hired work and skills</heading>"), "the Almanac's section on hiring work and skills");
        C(File.ReadAllText(Path.Combine(root, "docs", "hired-work.md")).Contains("## Work and skills"), "the notes on hired work and skills");
        C(File.Exists(Path.Combine(root, "docs", "services-work-preview.png")) && File.Exists(Path.Combine(root, "Tools", "services_work_preview.py")), "a preview image of the board and a request window");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
