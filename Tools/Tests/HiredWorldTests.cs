using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Hired help with the world and goods on the request board (Source/ColonyCouncil/Services/Scouts.cs, Guides.cs,
/// Messengers.cs, Orders.cs, Commissions.cs, WorldHire.cs; docs/hired-work.md, "The world and goods"): the pure rules
/// (HiredWorldMath: scouts' range, wages, fee and chance of finding a place; a guide's wage and what they change on a
/// journey; a messenger's price, haste and the road's risks; an order's price by the town's own and how rare the goods are
/// in the region, half ahead and what is owed on delivery; a commissioned piece's price, days, the second half by what came
/// and the odds of its quality by the craftsman's skill, as the game rolls it), the knobs in ServiceMath's one block, and the
/// wiring: the kinds saved at the end, the words for every age and ending, the defs, the game's own site-making, quality roll
/// and caravan hooks, hired people never the colony's, the board's tiles and cards, the save, the Almanac, the preview.
/// </summary>
public static class HiredWorldTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "hired world and goods: " + what);
        }
        const int Day = ServiceMath.DayTicks;
        var world = new[] { HiredWork.Scouts, HiredWork.Guide, HiredWork.Messenger, HiredWork.Order, HiredWork.Commission };

        // ================= The kinds =================

        foreach (var k in world) C(HiredWorldMath.IsWorld(k) && !HandsMath.IsHands(k), "a kind of the world and goods: " + k);
        C(!HiredWorldMath.IsWorld(HiredWork.Tamer) && !HiredWorldMath.IsWorld(HiredWork.Guards) && !HiredWorldMath.IsWorld(HiredWork.Escort) && !HiredWorldMath.IsWorld(HiredWork.Bounty),
            "the kinds before them are not");
        C(HiredWorldMath.Travels(HiredWork.Guide) && !HiredWorldMath.Travels(HiredWork.Scouts) && HiredWorldMath.Goods(HiredWork.Order) && HiredWorldMath.Goods(HiredWork.Commission)
          && !HiredWorldMath.Goods(HiredWork.Messenger), "a guide goes with a caravan; an order and a piece are paid for as goods");

        // ================= Scouts =================

        C(Math.Abs(HiredWorldMath.ScoutRange(7) - 10.5f) < 0.01f && HiredWorldMath.ScoutRange(12) > HiredWorldMath.ScoutRange(4) && HiredWorldMath.ScoutRange(0) > 0f,
            "seven days out, about ten tiles from the colony; longer, further");
        C(HiredWorldMath.ScoutWages(2, 1, 7) == 126 && HiredWorldMath.ScoutFindFee(1) == 40, $"two medieval scouts out seven days: 126 silver and 40 for a find ({HiredWorldMath.ScoutWages(2, 1, 7)})");
        C(HiredWorldMath.ScoutWages(1, 0, 4) < HiredWorldMath.ScoutWages(1, 3, 4) && HiredWorldMath.ScoutFindFee(0) < HiredWorldMath.ScoutFindFee(3) && HiredWorldMath.ScoutWages(0, 9, 0) >= 1,
            "dearer by their people's age; every age has a price");
        C(HiredWorldMath.ScoutOwed(126, 40, true) == 166 && HiredWorldMath.ScoutOwed(126, 40, false) == 126, "the fee only for a place found; the days out paid either way");
        float ruins = HiredWorldMath.ScoutFindChance(ScoutSeek.Ruins, 1, 4, false);
        C(Math.Abs(ruins - 0.55f) < 0.001f && ruins < HiredWorldMath.ScoutFindChance(ScoutSeek.QuestSite, 1, 4, false), "ruins are the hardest to find, a quest's site the easiest");
        C(HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 3, 4, false) > HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 1, 4, false)
          && HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 1, 12, false) > HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 1, 4, false)
          && HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 1, 4, true) > HiredWorldMath.ScoutFindChance(ScoutSeek.Herd, 1, 4, false),
            "more scouts, more days and a people whose ways fit find more");
        C(HiredWorldMath.ScoutFindChance(ScoutSeek.QuestSite, 9, 99, true) <= ServiceMath.ScoutFindMost && ServiceMath.ScoutFindMost < 1f
          && HiredWorldMath.ScoutFindChance(ScoutSeek.Ruins, 0, 0, false) > 0f, "never sure: a chance of finding nothing");
        C(ServiceMath.ScoutDays.Length == 3 && ServiceMath.ScoutDays[0] < ServiceMath.ScoutDays[1] && ServiceMath.ScoutDays[1] < ServiceMath.ScoutDays[2]
          && ServiceMath.ScoutFindBySeek.Length == Enum.GetValues(typeof(ScoutSeek)).Length, "the days on offer and a chance for each thing sought");

        // ================= A guide =================

        C(HiredWorldMath.GuideDayWage(1) == 12 && HiredWorldMath.GuideOwed(12, 10) == 120, "a medieval guide on a ten-day journey: 120 silver");
        C(HiredWorldMath.GuideOwed(12, 0) == 12 && HiredWorldMath.GuideOwed(-5, 3) == 0, "a day's wage at least for coming; never below nothing");
        C(HiredWorldMath.GuideDayWage(0) < HiredWorldMath.GuideDayWage(3), "dearer by their people's age");
        C(HiredWorldMath.GuidedTicks(100) == 85 && HiredWorldMath.GuidedTicks(1) == 1 && HiredWorldMath.GuidedTicks(0) == 0 && HiredWorldMath.GuidedTicks(-1) == -1,
            "the caravan takes less time over each tile, never none");
        C(Math.Abs(HiredWorldMath.GuidedForage(10f) - 13f) < 0.01f && HiredWorldMath.GuidedForage(float.NaN) == 0f && HiredWorldMath.GuidedForage(-3f) == 0f, "it forages more");
        C(HiredWorldMath.LedAround(0.1f) && !HiredWorldMath.LedAround(0.5f) && !HiredWorldMath.LedAround(float.NaN), "an ambush or a demand led around half the time, never by chance of a bad number");
        C(Math.Abs(HiredWorldMath.Warned(100f) - 80f) < 0.01f && HiredWorldMath.Warned(float.NaN) == 0f, "one that comes all the same is seen coming, a little weaker");
        C(ServiceMath.GuideSpeed < 1f && ServiceMath.GuideAvoid < 1f && ServiceMath.GuideWarnedPoints < 1f && ServiceMath.GuideForage > 1f, "a guide helps, never makes a journey safe");

        // ================= A messenger =================

        C(HiredWorldMath.MessengerPrice(1, 4f, 2) == 60, $"a medieval messenger four days off with two letters: 60 silver ({HiredWorldMath.MessengerPrice(1, 4f, 2)})");
        C(HiredWorldMath.MessengerPrice(1, 8f, 1) > HiredWorldMath.MessengerPrice(1, 2f, 1) && HiredWorldMath.MessengerPrice(1, 2f, 4) > HiredWorldMath.MessengerPrice(1, 2f, 1)
          && HiredWorldMath.MessengerPrice(3, 2f, 1) > HiredWorldMath.MessengerPrice(0, 2f, 1) && HiredWorldMath.MessengerPrice(1, float.NaN, 1) >= 10,
            "a longer road, more letters and a later age cost more");
        C(Math.Abs(HiredWorldMath.MessengerDays(5f) - 4f) < 0.01f && HiredWorldMath.MessengerDays(0.1f) == 0.5f, "faster than the post, half a day at least");
        C(Math.Abs(HiredWorldMath.MessengerDelayChance(0f, false) - ServiceMath.MessengerDelayChance) < 0.001f
          && HiredWorldMath.MessengerDelayChance(10f, true) > HiredWorldMath.MessengerDelayChance(10f, false) && HiredWorldMath.MessengerDelayChance(10f, false) > HiredWorldMath.MessengerDelayChance(1f, false)
          && HiredWorldMath.MessengerDelayChance(999f, true) <= 0.5f, "held up now and then, more on a long road and in winter");
        C(HiredWorldMath.MessengerLossChance(4f, false) > 0f && HiredWorldMath.MessengerLossChance(4f, false) < HiredWorldMath.MessengerDelayChance(4f, false)
          && HiredWorldMath.MessengerLossChance(999f, true) <= 0.25f, "lost with what they carry, rarely");
        C(HiredWorldMath.WarnGoodwill(true) > HiredWorldMath.WarnGoodwill(false) && HiredWorldMath.WarnGoodwill(false) > 0, "a warning brought: goodwill, an ally's more");
        C(HiredWorldMath.MayWarn(-1, 0) && !HiredWorldMath.MayWarn(0, 29 * Day) && HiredWorldMath.MayWarn(0, (int)(ServiceMath.WarnGapDays * Day)), "not the same people warned again soon");

        // ================= An order for goods =================

        C(HiredWorldMath.OrderGoodsPrice(380f, 2, false, false) == 532, $"200 steel from a steady town: 532 silver ({HiredWorldMath.OrderGoodsPrice(380f, 2, false, false)})");
        C(HiredWorldMath.OrderGoodsPrice(380f, 2, true, false) == 745 && HiredWorldMath.OrderGoodsPrice(380f, 2, false, true) == 505, "dearer when rare in the region, a twentieth less half ahead");
        C(HiredWorldMath.OrderGoodsPrice(380f, 0, false, false) > HiredWorldMath.OrderGoodsPrice(380f, 4, false, false) && HiredWorldMath.OrderGoodsPrice(0f, 2, true, false) == 0
          && HiredWorldMath.OrderGoodsPrice(float.NaN, 2, false, false) == 0, "a struggling town asks more; nothing for nothing");
        C(HiredWorldMath.OrderRoadFee(100f, false, 1, 10f) == 50 && HiredWorldMath.OrderRoadFee(100f, true, 1, 10f) < 50 && HiredWorldMath.OrderRoadFee(100f, false, 1, 40f) > 50,
            "the road: two medieval carriers ten tiles off, 50 silver; pack animals carry more; further, dearer");
        C(Math.Abs(HiredWorldMath.OrderDays(12f) - 2f) < 0.01f && HiredWorldMath.OrderDays(0f) > ServiceMath.OrderGatherDays, "a day to gather it and the road here");
        C(HiredWorldMath.Rare(300, 200, 3) && !HiredWorldMath.Rare(1000, 200, 3) && HiredWorldMath.Rare(5000, 10, 1), "rare: the region holds little more than asked, or one town alone has it");
        C(HiredWorldMath.OrderMostCount(2.66f) == 1503 && HiredWorldMath.OrderMostCount(0f) == 0 && HiredWorldMath.OrderMostCount(9000f) == 1, "one order comes to so much silver at most");
        C(HiredWorldMath.Half(533) == 267 && HiredWorldMath.Half(0) == 0 && HiredWorldMath.Half(1) == 1, "half up front, rounded up");
        C(HiredWorldMath.OrderOwed(532, 200, 200, 266) == 266 && HiredWorldMath.OrderOwed(532, 200, 130, 0) == 346 && HiredWorldMath.OrderOwed(532, 200, 100, 300) == 0
          && HiredWorldMath.OrderOwed(0, 200, 200, 0) == 0, "paid on delivery for what came, less what was paid ahead; a part lost on the road not paid");

        // ================= A commissioned piece =================

        C(Math.Abs(ServiceMath.CommissionMarkup - CallerMath.CommissionFactor) < 0.0001f, "made to order at what the colony itself asks for a commission (folded into the colony's own commissions' factor)");
        C(HiredWorldMath.QualityFactor(2) == 1f && HiredWorldMath.QualityFactor(6) == 5f && HiredWorldMath.QualityFactor(-1) == 0.5f && HiredWorldMath.QualityFactor(9) == 5f
          && ServiceMath.QualityValue.Length == 7, "the game's own factors on worth by quality, awful to legendary");
        C(Math.Abs(HiredWorldMath.PieceWorth(100f, 5) - 250f) < 0.01f && HiredWorldMath.PieceWorth(float.NaN, 3) == 0f, "a masterwork is worth two and a half normal ones");
        C(HiredWorldMath.CommissionPrice(255f, 3, 10) == 450, $"a steel longsword hoped good, by a craftsman of 10: 450 silver ({HiredWorldMath.CommissionPrice(255f, 3, 10)})");
        C(HiredWorldMath.CommissionPrice(255f, 3, 16) > HiredWorldMath.CommissionPrice(255f, 3, 6) && HiredWorldMath.CommissionPrice(255f, 5, 10) > HiredWorldMath.CommissionPrice(255f, 3, 10)
          && HiredWorldMath.CommissionPrice(0f, 3, 10) == 0 && HiredWorldMath.CommissionPrice(1f, 0, 0) >= 10, "a better hand and a higher hope cost more; nothing for nothing");
        C(HiredWorldMath.CommissionDays(40000f, 2) == ServiceMath.CommissionDaysLeast && Math.Abs(HiredWorldMath.CommissionDays(100000f, 4) - 7f) < 0.01f
          && HiredWorldMath.CommissionDays(1e9f, 2) == ServiceMath.CommissionDaysMost && HiredWorldMath.CommissionDays(float.NaN, 2) == ServiceMath.CommissionDaysLeast,
            "the days by the work, a day more for each step of care hoped, within bounds");
        C(HiredWorldMath.SecondHalf(400, 200, 3, 3) == 200 && HiredWorldMath.SecondHalf(400, 200, 3, 5) == 200 && HiredWorldMath.SecondHalf(400, 200, 3, 2) == 120
          && HiredWorldMath.SecondHalf(400, 200, 3, 0) == 0 && HiredWorldMath.SecondHalf(400, 200, 3, -1) == 200, "the second half: as agreed, less for a worse piece, never more for a better one");
        for (int s = 0; s <= 20; s++)
        {
            var odds = HiredWorldMath.QualityOdds(s);
            C(odds.Length == 7 && Math.Abs(odds.Sum() - 1f) < 0.01f && odds.All(o => o >= 0f) && odds[6] == 0f, $"the quality odds of a maker of {s}: all of it, never legendary");
        }
        float Mean(int s) => HiredWorldMath.QualityOdds(s).Select((o, q) => o * q).Sum();
        C(Mean(0) < Mean(6) && Mean(6) < Mean(10) && Mean(10) < Mean(16) && Mean(16) < Mean(20), "a better hand makes better pieces");
        float good10 = HiredWorldMath.AtLeast(10, 3);
        C(good10 > 0.5f && good10 < 0.65f, $"a maker of 10 makes good or better a little over half the time, as the game rolls it ({good10:0.00})");
        C(HiredWorldMath.AtLeast(16, 3) > HiredWorldMath.AtLeast(6, 3) && HiredWorldMath.AtLeast(20, 5) < 0.3f && Math.Abs(HiredWorldMath.AtLeast(8, 0) - 1f) < 0.01f
          && HiredWorldMath.AtLeast(4, 6) == 0f, "a masterwork rare even from a master; legendary never");
        C(ServiceMath.CraftSkillLeast >= 0 && ServiceMath.CraftSkillMost <= 20 && ServiceMath.CraftSkillLeast < ServiceMath.CraftSkillMost, "the craftsman's skill within the game's");

        // ================= Who answers =================

        float answer = ServiceMath.AnswerChance(TakerWhy.Calling, 0, false, 4f, false, 2, 3);
        foreach (var k in world)
            C(HiredWorldMath.FindChance(answer, k) < answer && HiredWorldMath.FindChance(answer, k) > 0f && HiredWorldMath.FindChance(0f, k) == 0f && HiredWorldMath.FindChance(float.NaN, k) == 0f
              && HiredWorldMath.FindChance(5f, k) <= 0.9f, "the right people are not always to be found, never sure: " + k);
        C(HiredWorldMath.FindChance(answer, HiredWork.Commission) < HiredWorldMath.FindChance(answer, HiredWork.Messenger), "a craftsman for a piece is harder to find than a messenger");
        C(HiredWorldMath.Ask(TakerWhy.Calling, 1f, true) > HiredWorldMath.Ask(TakerWhy.Calling, 0f, false) && HiredWorldMath.Ask(TakerWhy.Calling, float.NaN, false) > 0f,
            "their asking against the fair price: give or take a tenth, now and then dear");
        C(HiredWorldMath.Fits(HiredWork.Scouts, PeoplesMath.Hunters, null) && HiredWorldMath.Fits(HiredWork.Guide, PeoplesMath.Pilgrims, null)
          && HiredWorldMath.Fits(HiredWork.Messenger, PeoplesMath.Brokers, null) && HiredWorldMath.Fits(HiredWork.Order, PeoplesMath.Traders, null)
          && HiredWorldMath.Fits(HiredWork.Commission, PeoplesMath.Artisans, null) && !HiredWorldMath.Fits(HiredWork.Commission, PeoplesMath.Traders, null),
            "whose ways fit: hunters know the land, pilgrims the roads, brokers carry word, traders sell, artisans make");
        C(HiredWorldMath.Fits(HiredWork.Order, null, "TradersGuild") && !HiredWorldMath.Fits(HiredWork.Order, null, "Empire") && !HiredWorldMath.Fits(HiredWork.Order, null, null),
            "the player's mods' peoples by name");
        foreach (var k in world) C(HiredWorldMath.Callings.ContainsKey(k) && HiredWorldMath.ModPeoples.ContainsKey(k), "callings and the mods' peoples for " + k);
        foreach (var kv in HiredWorldMath.Callings)
        foreach (var calling in kv.Value)
            C(PeoplesMath.IsCalling(calling), "a calling Rimfolk's peoples have: " + calling);
        var active = File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "factions.tsv")).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length > 2 && p[2] == "yes")
            .Select(p => p[0]).ToHashSet();
        foreach (var kv in HiredWorldMath.ModPeoples)
        foreach (var def in kv.Value)
            C(active.Contains(def), "a mod's people named for " + kv.Key + " is in the player's active list: " + def);

        // ================= The knobs =================

        string svc = Path.Combine(root, "Source", "ColonyCouncil", "Services");
        string math = File.ReadAllText(Path.Combine(svc, "ServiceMath.cs"));
        string wmath = File.ReadAllText(Path.Combine(svc, "HiredWorldMath.cs"));
        int knobs = math.IndexOf("Balance: the knobs", StringComparison.Ordinal), price = math.IndexOf("================= The price", StringComparison.Ordinal);
        int block = math.IndexOf("---------------- The world and goods", StringComparison.Ordinal);
        C(block > knobs && block < price, "the world and goods' knobs in a block of their own within the one place");
        foreach (var k in new[] { "ScoutDayWageByAge", "ScoutFindFeeByAge", "ScoutsMost", "ScoutDays", "ScoutTilesPerDay", "ScoutFindBySeek", "ScoutMoreEach", "ScoutLongerEach",
                     "ScoutCallingMore", "ScoutFindMost", "ScoutSiteDays", "ScoutRuinsLootLeast", "GuideDayWageByAge", "GuideSpeed", "GuideAvoid", "GuideWarnedPoints", "GuideForage",
                     "MessengerFeeByAge", "MessengerDayWageByAge", "MessengerPerLetter", "MessengerHaste", "MessengerDelayChance", "MessengerDelayDays", "MessengerLossChance",
                     "MessengerLettersMost", "MessengerWordTiles", "MessengerWordDays", "WarnGoodwill", "WarnAllyGoodwill", "WarnGapDays", "WarnNearTiles", "OrderRare", "OrderRareStock",
                     "OrderAhead", "OrderGatherDays", "OrderMost", "CommissionMarkup", "QualityValue", "CraftSkillLeast", "CraftSkillMost", "CraftWorkPerDay", "CommissionDaysLeast",
                     "CommissionDaysMost", "QualityCareDays", "PieceWorthMost", "ScoutFind", "GuideFind", "MessengerFind", "OrderFind", "CommissionFind", "MaxWorldContracts" })
        {
            int at = math.IndexOf(" " + k + " =", StringComparison.Ordinal);
            if (at < 0) at = math.IndexOf(" " + k + ",", StringComparison.Ordinal);
            C(at > block && at < price, "a knob in the world and goods' block: " + k);
        }
        C(!Regex.IsMatch(wmath, @"const (float|int) "), "the rules read the knobs, they keep none of their own");

        // ================= The wiring =================

        C((int)HiredWork.Scouts == 9 && (int)HiredWork.Guide == 10 && (int)HiredWork.Messenger == 11 && (int)HiredWork.Order == 12 && (int)HiredWork.Commission == 13,
            "the new kinds saved at the end: older saves load");
        C((int)ScoutSeek.QuestSite == 4 && (int)MessageErrand.Warning == 2 && (int)PieceKind.Furniture == 3 && (int)HireEnd.Robbed == 12, "what is sought, carried and made saved by number; no new endings");
        var files = new[] { "Scouts.cs", "Guides.cs", "Messengers.cs", "Orders.cs", "Commissions.cs", "WorldHire.cs", "WorldBoard.cs", "WorldWindow.cs" }
            .ToDictionary(f => f, f => File.ReadAllText(Path.Combine(svc, f)));
        string worldAll = string.Join("\n", files.Values);
        string all = string.Join("\n", Directory.GetFiles(svc, "*.cs").Select(File.ReadAllText));

        // The words.
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_HiredWorld.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all, "\"(CC_Far_[A-Za-z_]*[A-Za-z])\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        C(used.Count > 120, $"the words read ({used.Count})");
        foreach (var k in used) C(keyed.ContainsKey(k), "a word for " + k);
        foreach (var k in world.Select(w => w.ToString()))
        {
            foreach (var age in new[] { "tribal", "medieval", "industrial", "spacer" }) C(keyed.ContainsKey("CC_Far_Who_" + k + "_" + age), "every age by the answering people's: " + k + " " + age);
            foreach (var part in new[] { "CC_Far_Ask_" + k, "CC_Far_Ask_" + k + "_Line", "CC_Far_Ask_" + k + "_Act", "CC_Far_Win_Title_" + k, "CC_Far_Win_Intro_" + k, "CC_Far_Win_Nobody_" + k,
                         "CC_Far_Win_After_" + k, "CC_Far_Kind_" + k, "CC_Far_EndLabel_" + k, "CC_Far_TakeFor_Tip_" + k, "CC_Far_Card_OnTheirWay_" + k, "CC_Far_Card_Sketch_" + k })
                C(keyed.ContainsKey(part), "a word for " + part);
        }
        C(keyed["CC_Far_Who_Scouts_tribal"].Contains("trackers") && keyed["CC_Far_Who_Scouts_medieval"].Contains("outriders") && keyed["CC_Far_Who_Messenger_medieval"].Contains("herald")
          && keyed["CC_Far_Who_Messenger_industrial"].Contains("courier") && keyed["CC_Far_Who_Commission_medieval"].Contains("smith") && keyed["CC_Far_Who_Guide_spacer"].Contains("navigator"),
            "tribal trackers, medieval outriders, a herald and a guild smith, an industrial courier, a spacer navigator");
        foreach (var e in new[] { "Done", "Kept", "Dismissed", "Idle", "Unpaid", "Losses", "Betrayed", "Robbed", "Gone" }) C(keyed.ContainsKey("CC_Far_End_" + e), "how it ended, said: " + e);
        foreach (var s in Enum.GetNames(typeof(ScoutSeek)))
        foreach (var part in new[] { "CC_Far_Seek_", "CC_Far_Scouts_Found_", "CC_Far_Win_Seek_" })
            C(keyed.ContainsKey(part + s), "a thing sought said: " + part + s);
        foreach (var e in Enum.GetNames(typeof(MessageErrand)))
        foreach (var part in new[] { "CC_Far_Errand_", "CC_Far_Line_Messenger_", "CC_Far_Messenger_SetOut_", "CC_Far_Messenger_Lost_" })
            C(keyed.ContainsKey(part + e), "a messenger's errand said: " + part + e);
        foreach (var p in Enum.GetNames(typeof(PieceKind))) C(keyed.ContainsKey("CC_Far_Piece_" + p), "a kind of piece said: " + p);
        foreach (var rest in new[] { "Send_Comms", "Send_Fire", "WordOut", "OfferCame", "Taken", "Withdrawn", "NotSent", "LapsedOffers", "LapsedNobody", "Report_Call" })
            C(keyed.ContainsKey("CC_Far_" + rest), "the frame's step said for the world and goods: " + rest);
        foreach (var kv in keyed)
        {
            C(!kv.Value.Contains("—") && !kv.Value.Contains("!"), "no dashes or exclamations: " + kv.Key);
            C(!Regex.IsMatch(kv.Value, @"\b\d+ (hours?|days?) (left|remaining)\b|\{[A-Z]+\} (hours?|days?) (left|remaining)"), "no countdown: " + kv.Key);
            C(!Regex.IsMatch(kv.Value, @"\b(favour|favor)\b", RegexOptions.IgnoreCase), "no god's favour: " + kv.Key);
            if (kv.Key.StartsWith("CC_Far_Line_"))
                C(Regex.Matches(kv.Value, @"[.?]").Count == 1 && (kv.Value.EndsWith(".") || kv.Value.EndsWith("?")), "one sentence: " + kv.Value);
        }

        // The defs: the places scouts mark, made by the game's own site-making.
        string defs = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Rimfolk_HiredWorld.xml"));
        foreach (var part in new[] { "Rimfolk_ScoutedRuins", "Rimfolk_ScoutedHerd" })
            C(defs.Contains("<defName>" + part + "</defName>") && defs.Contains("<linkWithSite>" + part + "</linkWithSite>"), "a place scouts mark and its map: " + part);
        C(Regex.Matches(defs, "<workerClass>ColonyCouncil.SitePartWorker_Scouted</workerClass>").Count == 2 && files["Scouts.cs"].Contains("class SitePartWorker_Scouted")
          && files["Scouts.cs"].Contains("class GenStep_Scouted"), "their worker and their map's step");
        string scouts = files["Scouts.cs"];
        C(scouts.Contains("SiteMaker.MakeSite(") && scouts.Contains("StartTimeout(ServiceMath.ScoutSiteDays") && scouts.Contains("SitePartDefOf.BanditCamp"),
            "a place made by the game's own site-making, gone in time unless visited; an enemy camp the game's own");
        C(!Regex.IsMatch(worldAll, @"QuestUtility\.|QuestGen\.|Find\.QuestManager\.Add|GenerateQuest"), "scouts never add a quest themselves");

        // The guide: the escorts' way, the game's own caravan.
        string guides = files["Guides.cs"];
        foreach (var hook in new[] { "typeof(CaravanTicksPerMoveUtility)", "typeof(ForagedFoodPerDayCalculator)", "typeof(IncidentWorker_Ambush)", "typeof(IncidentWorker_CaravanDemand)" })
            C(guides.Contains("[HarmonyPatch(" + hook), "a guide's hook on the game's own journey: " + hook);
        C(Regex.Matches(guides, @"if \(!RimfolkPatches\.On").Count == 4, "every hook only with the deep hooks on");
        C(files["WorldHire.cs"].Contains("case HiredWork.Guide: Escorts.Arrive(c)") && File.ReadAllText(Path.Combine(svc, "Escorts.cs")).Contains("HiredWork.Guide"),
            "a guide comes and goes with the caravan as escorts do");

        // A messenger: the post's own letters, a request's word, a warning.
        string messengers = files["Messengers.cs"];
        C(messengers.Contains("Outbox.Carried(") && messengers.Contains("PostMath.MayTake("), "the colony's letters taken as any carrier takes them");
        C(File.ReadAllText(Path.Combine(svc, "Services.cs")).Contains("!Messengers.Carrying(r)"), "a request whose word they carry stays open");

        // Goods: the couriers' frame, the game's own quality roll.
        string orders = files["Orders.cs"], commissions = files["Commissions.cs"];
        C(orders.Contains("Couriers.Make(") && orders.Contains("Couriers.Exchange(") && orders.Contains("HandsMath.LossChance("), "an order brought by their courier, the road's risk the carriers'");
        C(commissions.Contains("QualityUtility.GenerateQualityCreatedByPawn(") && commissions.Contains("SetQuality(q, ArtGenerationContext.Outsider)") && commissions.Contains("Couriers.Exchange("),
            "a piece's quality by the game's own roll for the craftsman's skill, never by the price");
        C(commissions.Contains("GenStuff.AllowedStuffsFor(") && commissions.Contains("DefDatabase<ThingDef>.AllDefs") && commissions.Contains("Peoples.TechOf("),
            "pieces from every mod's things, in materials the game allows, within the maker's age");
        // The review of 7 December 2026: the piece at the gate was named with the quality hoped for ("a steel longsword of good
        // quality. It came out poor, worse than hoped").
        C(commissions.Contains("PieceName(piece, stuff).Named(\"PIECE\")") && commissions.Contains("HopedWord(w).Named(\"HOPED\")")
          && keyed["CC_Far_Commission_Done_Worse"].Contains("{HOPED}") && keyed["CC_Far_Commission_Done_Better"].Contains("{HOPED}") && keyed["CC_Far_Piece"].Contains("{QUALITY}"),
            "the piece at the gate named by what it is, the quality it came out at and the one hoped for said apart");

        // Hired people never the colony's; no new clock.
        C(!Regex.IsMatch(worldAll, @"\.SetFaction\(") && !worldAll.Contains("drafter.Drafted = true") && !worldAll.Contains("Guards.TakeIn(") && !worldAll.Contains("SetGuestStatus(Faction.OfPlayer"),
            "hired people are never the colony's to command, nor taken in");
        string hired = File.ReadAllText(Path.Combine(svc, "Hired.cs"));
        C(hired.Contains("WorldHire.Hour(c, now)") && hired.Contains("WorldHire.Owing("), "in the services' own pass, no new clock");
        C(!Regex.IsMatch(worldAll, @"override void (GameComponentTick|Tick|MapComponentTick|WorldComponentTick)\(") && !Regex.IsMatch(worldAll, @"Sched\.Rare[A-Z]"), "no per-tick scans; no new offset");
        C(files["WorldHire.cs"].Contains("VisualTouches.BandArrives("), "those who come to the gate raise Quiet Wonders' dust as they walk in");

        // The board and the windows: looks.
        string board = File.ReadAllText(Path.Combine(svc, "HiredBoard.cs"));
        foreach (var k in world) C(board.Contains("Far(HiredWork." + k), "a tile on the board for " + k);
        C(board.Contains("new Dialog_HireWorld(map, kind)") && board.Contains("WorldBoard.Card(") && board.Contains("CC_Far_Week_UnderWay") && board.Contains("CC_Far_Board_Title"),
            "a group of its own; the tiles open the request window; contracts as cards; in This week");
        string wb = files["WorldBoard.cs"], ww = files["WorldWindow.cs"];
        C(wb.Contains("RegionMap.Where(") && wb.Contains("UiKit.Steps(") && wb.Contains("Widgets.ThingIcon(") && wb.Contains("HandsUi.CountChip(") && wb.Contains("UiKit.FactionChip(")
          && wb.Contains("HiredUi.Band("), "the cards: a world-map sketch, the trip's steps, goods and the piece by their own icons, the people by theirs");
        C(ww.Contains("WorldBoard.Sketch(") && ww.Contains("WorldBoard.Odds(") && ww.Contains("Widgets.ThingIcon(") && ww.Contains("HiredUi.PriceBar(") && ww.Contains("HiredUi.Likely(")
          && ww.Contains("UiKit.FactionChip(") && ww.Contains("HandsUi.CountChip("), "the request window: the sketch, the quality odds as a bar, things by their icons, the price's parts, likelihood");
        C(File.ReadAllText(Path.Combine(svc, "BountyWindow.cs")).Contains("CC_Far_Offer_AtLeast"), "a craftsman's offer shows the odds of the quality hoped for");

        // The save.
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        C(estimate.Contains("Services/ServiceBook.cs:letters"), "the save's model of letters");
        string book = File.ReadAllText(Path.Combine(svc, "ServiceBook.cs"));
        C(book.Contains("Scribe_Values.Look(ref quality, \"quality\", 2)") && book.Contains("Scribe_Values.Look(ref qualityGot, \"qualityGot\", -1)")
          && book.Contains("Scribe_Values.Look(ref foundTile, \"foundTile\", -1)") && book.Contains("Scribe_Values.Look(ref requestOf, \"requestOf\", -1)")
          && book.Contains("letters ??= new List<int>()"), "older saves load with their defaults");

        // The Almanac, the notes, the preview.
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Diplomacy.xml"));
        C(almanac.Contains("<heading>Hired help with the world and goods</heading>"), "the Almanac's section on hiring for the world and goods");
        C(File.ReadAllText(Path.Combine(root, "docs", "hired-work.md")).Contains("## The world and goods"), "the notes on the world and goods");
        C(File.Exists(Path.Combine(root, "docs", "services-world-preview.png")) && File.Exists(Path.Combine(root, "Tools", "services_world_preview.py")), "a preview image of the group and a request window");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
