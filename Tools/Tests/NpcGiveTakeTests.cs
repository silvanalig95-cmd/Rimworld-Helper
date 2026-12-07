using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// Give and take, the fourth part of the NPC mind (the player's go of 6 December 2026: "Sometimes the Lord giveth,
/// sometimes the Lord taketh away"; Camps/NpcGiveTakeMath.cs, NpcGiveTake.cs, NpcGiveTakeTidy.cs, NpcGiveTakeAsks.cs).
/// Checked: the setting's mark on the land's share; firewood against their fires and the way they get more (felling while
/// the grove stands, old wood, a tree further out, never past a boundary, buying last and once in two days); the game
/// thinned slowing their hunting and sending them fishing; saplings by their ways; what goes on their fire, by how tidy they
/// are; what their packs can't hold and what becomes of it; hands at a fire, at the harvest and in a raid, never from the
/// sour or the fearful; food and medicine asked once; a theft rare, small and never at the light mark; and the mod's side:
/// the hooks in the shared files, what is saved, the jobs and their words, the requests and their letters, the setting.
/// </summary>
public static class NpcGiveTakeTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "give and take: " + what);
        }

        bool Near(float a, float b, float eps = 0.001f) => Math.Abs(a - b) <= eps;

        // ---------------- The mark (G 21) ----------------

        C(Near(NpcGiveTakeMath.MarkFactor(NpcMark.Light), 0.5f) && Near(NpcGiveTakeMath.MarkFactor(NpcMark.Usual), 1f) && Near(NpcGiveTakeMath.MarkFactor(NpcMark.Much), 1.5f),
            "the mark: half, the share, half again");
        C(NpcGiveTakeMath.AtMark(5, 1f, 0.99) == 5 && NpcGiveTakeMath.AtMark(5, 1f, 0.0) == 5, "at the usual mark the day's count is unchanged");
        C(NpcGiveTakeMath.AtMark(5, 0.5f, 0.9) == 2 && NpcGiveTakeMath.AtMark(5, 0.5f, 0.1) == 3, "half of five: two, or three by the roll");
        C(NpcGiveTakeMath.AtMark(4, 1.5f, 0.5) == 6 && NpcGiveTakeMath.AtMark(0, 1.5f, 0.0) == 0 && NpcGiveTakeMath.AtMark(-3, 0.5f, 0.0) == 0, "half again; nothing stays nothing");
        C(NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 5) == 5 && NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 9) == 6 && NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, -1) == 6,
            "at the much mark never beyond the land's share for the day (the player's answer, 6 December 2026)");
        C(NpcGiveTakeMath.AtMark(4, 1.5f, 0.5, 2) == 4 && NpcGiveTakeMath.AtMark(4, 0.5f, 0.5, 9) == 2 && NpcGiveTakeMath.AtMark(4, 1f, 0.5, 1) == 4,
            "the mark never cuts a need over the share, the light mark takes half, the usual mark is unchanged");
        double sum = 0;
        for (int i = 0; i < 1000; i++) sum += NpcGiveTakeMath.AtMark(3, 0.5f, (i + 0.5) / 1000.0);
        C(Math.Abs(sum / 1000 - 1.5) < 0.01, "on average the light mark takes half (" + (sum / 1000).ToString("0.000") + " of 3)");

        // ---------------- Firewood ----------------

        // A campfire: 10 a day of 20 it holds, built up with three logs each time it burns low.
        C(Near(NpcGiveTakeMath.LogsADay(10f, 20f), 1.5f) && Near(NpcGiveTakeMath.LogsADay(0.1f, 100f), 0.25f) && Near(NpcGiveTakeMath.LogsADay(5f, 0f), 0f),
            "a fire's logs a day, their way of feeding it, a quarter of a log at the least; none without a fire");
        C(NpcGiveTakeMath.WoodDays(3, 1.5f) == 2f && NpcGiveTakeMath.WoodDays(5, 0f) >= 90f && NpcGiveTakeMath.WoodDays(-2, 1f) == 0f, "the days their logs last; no fire, never short");
        C(Near(NpcGiveTakeMath.WoodWanted(0.2f), 1f) && Near(NpcGiveTakeMath.WoodWanted(1.5f), 1.5f) && Near(NpcGiveTakeMath.WoodWanted(9f), 2f), "a day's wood at least, two at most");
        C(Near(NpcGiveTakeMath.WoodUrgency(2f, 5f), 0f) && Near(NpcGiveTakeMath.WoodUrgency(0f, 5f), 1f) && Near(NpcGiveTakeMath.WoodUrgency(1f, 5f), 0.5f), "short: none to all");
        C(NpcGiveTakeMath.WayFor(0.2f, 0f, true, true, true, false, 99, true, false) == WoodWay.None, "not short enough: no way needed");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.1f, true, true, true, false, 0, true, false) == WoodWay.FellMore, "the grove still stands and the share allows: more felling first");
        C(NpcGiveTakeMath.WayFor(0.8f, CampMindMath.ThinStarts + 0.05f, true, true, true, false, 0, true, false) == WoodWay.Deadwood, "the grove thinned: old wood before a living tree");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.1f, false, true, true, false, 0, true, false) == WoodWay.Deadwood, "the share used up: old wood");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, true, false, 0, true, false) == WoodWay.FarTree, "no old wood: a tree further out");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, true, true, 0, true, false) == WoodWay.None, "never further out past the colony's boundary");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, false, true, NpcGiveTakeMath.BuyAfterHours, true, false) == WoodWay.Buy
          && NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, false, true, NpcGiveTakeMath.BuyAfterHours - 1, true, false) == WoodWay.None,
            "buying only once short for hours with nothing of their own left to try");
        C(NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, false, false, 99, false, false) == WoodWay.None && NpcGiveTakeMath.WayFor(0.8f, 0.9f, false, false, false, false, 99, true, true) == WoodWay.None,
            "never asked when the colony has no wood to spare, nor twice");
        C(NpcGiveTakeMath.FellsMore(0.2f) == 0 && NpcGiveTakeMath.FellsMore(0.5f) == 1 && NpcGiveTakeMath.FellsMore(0.9f) == 2, "one tree more, two when badly short");
        C(NpcGiveTakeMath.DeadwoodLogs(true) > NpcGiveTakeMath.DeadwoodLogs(false) && NpcGiveTakeMath.DeadwoodADay <= 3 && NpcGiveTakeMath.FarTreesADay == 1 && NpcGiveTakeMath.FarTreesStay <= 4,
            "a burned trunk gives more than a stump; a few a day, one far tree a day and a handful a stay");
        C(NpcGiveTakeMath.FarReach > CampSite_WorkRadius && NpcGiveTakeMath.FarReach < 60f, "a far tree beyond their work's reach, never across the land");
        C(NpcGiveTakeMath.WoodToBuy(1.5f, 0, 3f) == 10 && NpcGiveTakeMath.WoodToBuy(4f, 0, 3f) == 15, "logs to buy: their want and a day more, ten at least");
        C(NpcGiveTakeMath.WoodToBuy(20f, 0, 9f) == 50 && NpcGiveTakeMath.WoodToBuy(1f, 100, 2f) == 10 && NpcGiveTakeMath.WoodToBuy(3f, 2, 2f) % 5 == 0, "fifty at most, in fives");
        C(NpcGiveTakeMath.WoodPrice(20, 1.2f) == 25 && NpcGiveTakeMath.WoodPrice(1, 0.1f) == 5 && NpcGiveTakeMath.WoodPrice(0, 2f) == 0, "the logs' worth in fives, five at least");

        // ---------------- The game thinned ----------------

        C(Near(NpcGiveTakeMath.GameThinned(0, 10), 0f) && Near(NpcGiveTakeMath.GameThinned(5, 15), 0.25f) && Near(NpcGiveTakeMath.GameThinned(4, 0), 1f), "the share of the game they hunted");
        C(Near(NpcGiveTakeMath.HuntFactor(0.1f), 1f) && Near(NpcGiveTakeMath.HuntFactor(0.35f), 0.5f) && Near(NpcGiveTakeMath.HuntFactor(0.6f), 0f), "hunting slows from a fifth and stops at half");
        C(NpcGiveTakeMath.HuntsAfter(2, 0.1f) == 2 && NpcGiveTakeMath.HuntsAfter(2, 0.35f) == 1 && NpcGiveTakeMath.HuntsAfter(3, 0.6f) == 0 && NpcGiveTakeMath.HuntsAfter(0, 0f) == 0,
            "the day's hunts after the thinning");
        C(NpcGiveTakeMath.NoticesGame(0.3f, false, 3) && !NpcGiveTakeMath.NoticesGame(0.3f, true, 3) && !NpcGiveTakeMath.NoticesGame(0.2f, false, 3) && !NpcGiveTakeMath.NoticesGame(0.5f, false, 1),
            "said once, a quarter gone and two hunted at least");
        C(NpcGiveTakeMath.FishMore(2, 0.9f) == 3 && NpcGiveTakeMath.FishMore(2, 0f) == 0, "a catch for each hunt dropped and one more, while short of food");

        // ---------------- Saplings ----------------

        C(Near(NpcGiveTakeMath.PlantChance(true, false, false, false, 4), 1f) && Near(NpcGiveTakeMath.PlantChance(false, true, false, false, 4), 1f),
            "a faith that holds trees dear, or one who cares for the land: always");
        C(NpcGiveTakeMath.PlantChance(false, false, true, false, 4) > NpcGiveTakeMath.PlantChance(false, false, false, true, 4) && NpcGiveTakeMath.PlantChance(false, false, false, true, 4) > 0f
          && Near(NpcGiveTakeMath.PlantChance(false, false, false, false, 9), 0f), "those who leave no trace most often, a tribe now and then, anyone else never");
        C(Near(NpcGiveTakeMath.PlantChance(true, true, true, true, 1), 0f), "not for one tree");
        C(NpcGiveTakeMath.Saplings(5, 10) == 3 && NpcGiveTakeMath.Saplings(30, 99) == NpcGiveTakeMath.SaplingsMost && NpcGiveTakeMath.Saplings(8, 2) == 2 && NpcGiveTakeMath.Saplings(0, 5) == 0,
            "one for two trees, as many as there are spots, six at most");
        C(NpcGiveTakeMath.SaplingGrowth > 0f && NpcGiveTakeMath.SaplingGrowth < 0.2f && NpcGiveTakeMath.PlantFromDaysLeft < 1f, "a young tree, set on their last day");

        // ---------------- What goes on their fire ----------------

        C(!NpcGiveTakeMath.Burns(0, true, CampTidy.Orderly) && !NpcGiveTakeMath.Burns(0, false, CampTidy.Usual), "nothing fresh is burned");
        C(NpcGiveTakeMath.Burns(1, false, CampTidy.Usual) && NpcGiveTakeMath.Burns(2, true, CampTidy.Orderly) && NpcGiveTakeMath.Burns(1, true, CampTidy.Usual), "rotting food and kills, and old bones, by a tidy camp");
        C(NpcGiveTakeMath.Burns(1, true, CampTidy.Careless) && !NpcGiveTakeMath.Burns(1, false, CampTidy.Careless) && !NpcGiveTakeMath.Burns(2, true, CampTidy.Careless),
            "a careless camp burns only a kill rotting by its fire");

        // ---------------- What they can't carry ----------------

        var left = NpcGiveTakeMath.Uncarried(new[] { 0.5f, 2f, 0f, 1f }, new[] { 10, 10, 50, 4 }, 18f);
        C(left.SequenceEqual(new[] { 0, 4, 0, 3 }), "packed in order while there is room; weightless things always go (" + string.Join(",", left) + ")");
        C(NpcGiveTakeMath.Uncarried(new[] { 1f }, new[] { 5 }, 99f)[0] == 0 && NpcGiveTakeMath.Uncarried(new[] { 1f }, new[] { 5 }, -3f)[0] == 5, "all of it with room; none without");
        C(NpcGiveTakeMath.FateOf(true, 500f, true, false) == SurplusFate.Gift, "food they can't carry is left for the colony, never sold");
        C(NpcGiveTakeMath.FateOf(false, 80f, true, false) == SurplusFate.Sell && NpcGiveTakeMath.FateOf(false, 80f, false, true) == SurplusFate.Gift
          && NpcGiveTakeMath.FateOf(false, 20f, true, false) == SurplusFate.Leave, "worth it and the colony can pay: offered; else a gift from the warm, else left");
        C(NpcGiveTakeMath.SalePrice(100f) == 50 && NpcGiveTakeMath.SalePrice(12f) == 10 && NpcGiveTakeMath.SalePrice(0f) == 0, "half its worth, in tens");

        // ---------------- Hands offered ----------------

        C(NpcGiveTakeMath.FireHands(2, 0, 0, 10f, false) == 1 && NpcGiveTakeMath.FireHands(5, 0, 0, 10f, false) == 2 && NpcGiveTakeMath.FireHands(5, 1, 0, 10f, false) == 3,
            "one runs to a fire, two from four hands, one more with a brave one");
        C(NpcGiveTakeMath.FireHands(5, 1, 0, 80f, false) == 0 && NpcGiveTakeMath.FireHands(5, 1, 0, 10f, true) == 0 && NpcGiveTakeMath.FireHands(3, 0, 2, 10f, false) == 0
          && NpcGiveTakeMath.FireHands(0, 0, 0, 0f, false) == 0, "none from a sour camp, one at odds, one mostly fearful, or nobody able");
        C(NpcGiveTakeMath.FireHands(4, 1, 1, 10f, false) <= 3, "never more than are able and willing");
        C(NpcGiveTakeMath.OffersHarvest(true, 3, 2f, 10f, 4, false, false, false, false) && NpcGiveTakeMath.OffersHarvest(true, 2, 2f, 10f, 0, true, false, false, false),
            "the colony's harvest behind: offered by a camp that is warm to it, or has a kind one");
        C(!NpcGiveTakeMath.OffersHarvest(false, 3, 2f, 10f, 9, true, true, false, false) && !NpcGiveTakeMath.OffersHarvest(true, 3, 2f, 10f, 9, true, true, true, false)
          && !NpcGiveTakeMath.OffersHarvest(true, 3, 2f, 10f, 9, true, true, false, true) && !NpcGiveTakeMath.OffersHarvest(true, 1, 2f, 10f, 9, true, true, false, false)
          && !NpcGiveTakeMath.OffersHarvest(true, 3, 0.5f, 10f, 9, true, true, false, false) && !NpcGiveTakeMath.OffersHarvest(true, 3, 2f, 50f, 9, true, true, false, false)
          && !NpcGiveTakeMath.OffersHarvest(true, 3, 2f, 10f, 0, false, false, false, false),
            "never with the harvest in hand, by the reapers who come for it, twice, short-handed, on the first day, sour, or cold");
        C(NpcGiveTakeMath.HarvestHands == 2 && NpcGiveTakeMath.HarvestHours <= 10, "two hands for a day's hours");
        C(Near(NpcGiveTakeMath.BraveChance(0, 0, 3, 4, 10f, 9), 0f) && Near(NpcGiveTakeMath.BraveChance(1, 0, 0, 4, 10f, 9), 0f) && Near(NpcGiveTakeMath.BraveChance(1, 2, 3, 4, 10f, 0), 0f)
          && Near(NpcGiveTakeMath.BraveChance(1, 0, 3, 4, 60f, 0), 0f), "a raid for the brave: only with a brave one armed, not mostly fearful, not sour");
        C(Near(NpcGiveTakeMath.BraveChance(1, 0, 2, 4, 10f, 0), 0.35f) && NpcGiveTakeMath.BraveChance(2, 0, 2, 4, 10f, 9) <= 0.8f && NpcGiveTakeMath.BraveChance(2, 0, 2, 4, 10f, 9) > 0.7f,
            "a third of the time for one brave one, more for two and for time spent together, never sure");

        // ---------------- Help asked ----------------

        C(NpcGiveTakeMath.AsksFood(0.8f, 6, false, 20, 8) && !NpcGiveTakeMath.AsksFood(0.8f, 5, false, 20, 8) && !NpcGiveTakeMath.AsksFood(0.5f, 9, false, 20, 8)
          && !NpcGiveTakeMath.AsksFood(0.8f, 9, true, 20, 8) && !NpcGiveTakeMath.AsksFood(0.8f, 9, false, 4, 8), "food asked: badly short for hours, once, and only of what the colony has");
        C(NpcGiveTakeMath.MealsToAsk(4, 2) >= 3 && NpcGiveTakeMath.MealsToAsk(0, 0) == 3 && NpcGiveTakeMath.MealsToAsk(40, 20) == 20, "a day's meals, three to twenty");
        C(NpcGiveTakeMath.AsksMedicine(1, false, 5, false, 2) && !NpcGiveTakeMath.AsksMedicine(1, true, 5, false, 2) && !NpcGiveTakeMath.AsksMedicine(0, false, 5, false, 1)
          && !NpcGiveTakeMath.AsksMedicine(1, false, 1, false, 2) && !NpcGiveTakeMath.AsksMedicine(1, false, 5, true, 2), "medicine asked: one hurt and none of their own, once, if the colony has it");
        C(NpcGiveTakeMath.MedicineToAsk(1) == 2 && NpcGiveTakeMath.MedicineToAsk(9) == 4, "one for each hurt and one more, four at most");

        // ---------------- A rare theft ----------------

        C(Near(NpcGiveTakeMath.TheftChanceHour(true, true, true, NpcMark.Light, 3f, false), 0f), "never at the light mark");
        C(Near(NpcGiveTakeMath.TheftChanceHour(true, false, false, NpcMark.Usual, 0.2f, false), 0f) && Near(NpcGiveTakeMath.TheftChanceHour(true, false, false, NpcMark.Usual, 3f, true), 0f),
            "not in the first half day, and once a stay");
        C(Near(NpcGiveTakeMath.TheftChanceHour(false, false, false, NpcMark.Much, 3f, false), 0f), "nobody greedy, light-fingered or desperate: never");
        float greedyDay = NpcGiveTakeMath.TheftChanceHour(true, false, false, NpcMark.Usual, 3f, false) * 24f;
        float desperateDay = NpcGiveTakeMath.TheftChanceHour(false, false, true, NpcMark.Usual, 3f, false) * 24f;
        C(Near(greedyDay, NpcGiveTakeMath.GreedyADay) && desperateDay > greedyDay && desperateDay <= 0.1f, "a few in a hundred a day at most, the desperate likeliest");
        C(Near(NpcGiveTakeMath.TheftChanceHour(true, false, false, NpcMark.Much, 3f, false), NpcGiveTakeMath.TheftChanceHour(true, false, false, NpcMark.Usual, 3f, false)),
            "no more often at the much mark than at the usual one (the player's answer, 6 December 2026)");
        C(NpcGiveTakeMath.Desperate(0.95f, false) && NpcGiveTakeMath.Desperate(0.7f, true) && !NpcGiveTakeMath.Desperate(0.7f, false), "desperate: out of food, or refused when they asked");
        C(NpcGiveTakeMath.TheftCount(100, 1f) <= 40 && NpcGiveTakeMath.TheftCount(10, 30f) == 1 && NpcGiveTakeMath.TheftCount(1, 500f) == 1 && NpcGiveTakeMath.TheftCount(8, 1f) == 4
          && NpcGiveTakeMath.TheftCount(0, 1f) == 0, "a little: forty silver's worth at most, never the whole of a big stack");

        // ---------------- Why ----------------

        foreach (var need in new[] { CampNeed.Wood, CampNeed.Burn, CampNeed.Sapling, CampNeed.Help, CampNeed.Room })
            C(NpcGiveTakeMath.WhyKey(need) != null && CampMindMath.WhyKey(need, 1f) == null, "its own words for why: " + need);
        C(NpcGiveTakeMath.WhyKey(CampNeed.Food) == null && NpcGiveTakeMath.WhyKey(CampNeed.None) == null, "the mind's own needs keep their words");

        // ---------------- The mod's side ----------------

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string f) => Regex.Replace(File.ReadAllText(Path.Combine(src, f)), @"//[^\n]*", "");
        string gt = Code("Camps/NpcGiveTake.cs"), tidy = Code("Camps/NpcGiveTakeTidy.cs"), asks = Code("Camps/NpcGiveTakeAsks.cs"), mind = Code("Camps/CampMind.cs"),
            work = Code("Camps/CampWork.cs"), life = Code("Camps/CampLife.cs"), req = Code("Camps/CampRequests.cs"), npc = Code("Camps/NpcMind.cs"),
            settings = Code("CouncilSettings.cs"), catalog = Code("UI/SettingsCatalog.cs");
        string all = gt + tidy + asks;

        C(mind.Contains("GiveTakeHour();") && mind.Contains("ExposeGiveTake();") && mind.Contains("?? NpcGiveTakeMath.WhyKey(need)"), "the hour, the save and the why hooked into the camp's mind");
        C(work.Contains("camp.GiveTakeJob(pawn, part)") && work.Contains("camp.GiveTakeDone(pawn, job)") && work.Contains("NpcGiveTake.Reserves(def)")
          && work.Contains("camp.Serve(pawn, CampNeed.Room,"), "the job, its end, its hold on the target, and the store for goods with no room");
        int I(string what) => work.IndexOf(what, StringComparison.Ordinal);
        int trip = I("camp.TripJob(pawn, part)"), give = I("camp.GiveTakeJob(pawn, part)"), chosen = I("return camp.Chosen(pawn, own, part);"), food = I("FoodNeedJob(camp, pawn, part)");
        C(food >= 0 && trip > food && give > trip && chosen > give, "their give and take after food and a trip, before their own choice");
        C(I("else if (camp.GiveTakeDone(pawn, job)) { }") < I("else camp.LandJobDone(pawn, job);") && I("else if (camp.GiveTakeDone(pawn, job)) { }") > 0, "its jobs ended before the land kinds'");
        C(life.Contains("BraveStands()") && life.Contains("\"CC_GiveTake_BraveStand\"") && Regex.IsMatch(life, @"bool brave = !kind\.fights && !guards && !ally && !defend && !fighting") && life.Contains("defend |= brave;"),
            "a raid for the brave only where the camp would otherwise go");
        C(req.Contains("?? NpcGiveTake.AskByKey(this, key)") && npc.Contains("NpcGiveTake.VisitorsHour();"), "their requests found by key; visitors at a fire each hour");
        C(settings.Contains("public NpcMark npcMark = NpcMark.Usual;") && settings.Contains("Scribe_Values.Look(ref npcMark, \"npcMark\", NpcMark.Usual);")
          && catalog.Contains("Choice(\"npcMark\""), "the setting, saved and in the catalogue with the camps");

        // What is saved.
        foreach (var field in new[] { "giveTakeDay", "gameTold", "woodShortHours", "foodShortHours", "farTrees", "farTreesToday", "deadwoodToday", "burnsToday", "gtTold", "saplingsDecided",
                     "saplingsWanted", "saplingsPlanted", "surplusDone", "salePrice", "saleWords", "harvestOffered", "harvestUntil", "harvestReaped", "foodGiven", "foodAskMeals",
                     "medAskCount", "woodBuyCount", "woodBuyPrice", "woodAskDay", "expectWood", "expectMed", "expectUntil", "stole", "stolenCount", "braveStand", "fireHelping" })
            C(gt.Contains("Scribe_Values.Look(ref " + field + ", \"" + field + "\""), "saved: " + field);
        C(gt.Contains("Scribe_References.Look(ref thief, \"thief\")") && gt.Contains("Scribe_References.Look(ref filcher, \"filcher\")") && gt.Contains("Scribe_Defs.Look(ref stolenDef, \"stolenDef\")")
          && gt.Contains("Scribe_References.Look(ref filchTarget, \"filchTarget\")") && gt.Contains("Scribe_Collections.Look(ref saleIds, \"saleIds\", LookMode.Value)")
          && gt.Contains("saleIds ??= new List<int>()"), "saved: the thief, what they took, the goods for sale (an old save gets an empty list)");

        // Soft: other mods' traits by name; never into danger; a fire's own camp left to its way.
        C(gt.Contains("\"VTE_Brave\"") && gt.Contains("\"VTE_Coward\"") && gt.Contains("\"VTE_Kleptomaniac\"") && gt.Contains("\"VTE_Ecologist\"") && !all.Contains("TraitDefOf.VTE"),
            "Vanilla Traits Expanded's brave, coward, kleptomaniac and ecologist by name, softly");
        C(Regex.Matches(gt, @"MapFacts\.ThreatOn\(map\)").Count >= 2 && gt.Contains("kind.Worker is CampWorker_R4KFireWatchers"), "nobody runs to a fire while danger is on the land; the fire-watchers keep their own way");
        C(gt.Contains("WorkTags.Firefighting") && gt.Contains("NpcGiveTake.Coward(p)") && gt.Contains("NpcMood.Low"), "the fearful, those who can't fight fires and the unhappy stay back");
        C(gt.Contains("p.Faction.HostileTo(faction)"), "the brave stand only against raiders who are their enemies too");
        C(gt.Contains("!ClearOfColony(tree.Position)") && gt.Contains("CampTake.May(tree, this)") && gt.Contains("DesignationOn(tree) != null"), "a far tree never near the colony, marked, or one they may not take");
        C(gt.Contains("p == trader && kind.trader"), "their trader's stock stays in their pack");
        C(gt.Contains("QWSweep.Soil(") && tidy.Contains("QWSweep.Burn(") && tidy.Contains("QWSweep.Soil(") && gt.Contains("FleckMaker.ThrowDustPuff") && tidy.Contains("FleckMaker.ThrowSmoke"),
            "earth turned and smoke going up, Quiet Wonders' with the game's own as the fallback");
        C(tidy.Contains("InnerPawn?.RaceProps?.Animal != true") && tidy.Contains("IsWare(t) || IsProp(t)"), "never one of their own dead, never their wares or props, on the fire");
        C(tidy.Contains("TreeConnection") && tidy.Contains("NaturePrimacy") && tidy.Contains("Trees_Desired") && tidy.Contains("TreeCutting_Prohibited") && tidy.Contains("GetNamedSilentFail(name)"),
            "a faith that holds trees dear read softly, by name");
        C(tidy.Contains("Bearers(false)") && tidy.Contains("CampDayMath.TakeFirst("), "what their packs can't hold, by the order they pack in");
        C(asks.Contains("KeepOut.KeptFrom(p, t.Position)") && asks.Contains("KeepOut.KeptFrom(p, plant.Position)") && asks.Contains("StoreUtility.IsInAnyStorage(t)"),
            "a theft only from the colony's stores, never from a room kept from them; the harvest likewise");
        C(Regex.Matches(asks, @"!InColonysOwnStore\(t\)").Count == 2 && asks.Contains("parent is Zone || parent is Thing b && b.Faction == Faction.OfPlayer") && asks.Contains("c.Owns(t)"),
            "the colony's own stores only: never another camp's shelf or a thing any camp calls its own");
        C(asks.Contains("ColonyCouncil.Tell.CanAsk") && asks.Contains("lastRequestDay = GenDate.DaysPassed;"), "their letters wait for the colony's turn and count as their request");
        C(asks.Contains("BringFound(back)") && asks.Contains("CampAnswers.Carry(c, \"meals\"") && asks.Contains("CampAnswers.Carry(c, \"medicine\"") && asks.Contains("CampAnswers.Carry(c, \"wood\"")
          && asks.Contains("CampAnswers.Pay(c, c.salePrice"), "answers carried out on the map: meals, medicine, logs and silver walked over, what was taken walked back");

        // The jobs, the words, the lines.
        string jobs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampGiveTake.xml"));
        foreach (var def in new[] { "Rimfolk_CampDeadwood", "Rimfolk_CampSapling", "Rimfolk_CampBurn", "Rimfolk_CampHelpReap", "Rimfolk_CampFilch" })
            C(jobs.Contains("<defName>" + def + "</defName>") && gt.Contains("public static JobDef " + def + ";"), "a camp job and its DefOf: " + def);
        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_NpcGiveTake.xml"));
        var keys = new HashSet<string>(Regex.Matches(keyed, @"<(CC_[A-Za-z0-9_]+)>").Cast<Match>().Select(m => m.Groups[1].Value));
        var used = Regex.Matches(all + life, "\"(CC_GiveTake_[A-Za-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        foreach (var k in used)
            C(keys.Contains(k), "words for " + k);
        foreach (var prefix in new[] { "Food", "Medicine", "Wood", "Harvest", "Sale", "Theft" })
            foreach (var part in new[] { "_Title", "_Ask", "_Grant", "_Refuse", "_Done", "_Refused" })
                C(keys.Contains("CC_GiveTake_" + prefix + part), "a request's words: " + prefix + part);
        foreach (var o in new[] { "Light", "Usual", "Much" })
            C(keys.Contains("CC_NpcMark_" + o) && keys.Contains("CC_SetNote_NpcMark_" + o) && keys.Contains("CC_NpcMark_" + o + "_Tip"), "the setting's choice: " + o);
        bool lowerWhy = Regex.Matches(keyed, @"<CC_GiveTake_Why_\w+>([^<]*)<").Cast<Match>().All(m => m.Groups[1].Value.Length > 0 && !char.IsUpper(m.Groups[1].Value[0]) && !m.Groups[1].Value.EndsWith("."));
        C(lowerWhy && Regex.Matches(keyed, @"<CC_GiveTake_Why_").Count == 5, "the why fits inside the Doing line: no capital, no full stop");
        C(!Regex.IsMatch(keyed, @">[^<]*![^<]*<"), "no exclamation marks in the words");
        C(!keyed.Contains("—"), "no long dashes in the words");

        string pool = File.ReadAllText(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_CampGiveTake_Lines.xml"));
        C(pool.Contains("<defName>Rimfolk_Pool_CampGiveTake</defName>") && gt.Contains("\"Rimfolk_Pool_CampGiveTake\""), "their lines' pool");
        foreach (Match m in Regex.Matches(all, "NpcGiveTake\\.Say\\([^;]*?\"([a-z]+)\""))
        {
            string tag = m.Groups[1].Value;
            int lines = Regex.Matches(pool, @"<li>\[(their:\w+,)?" + tag + @"\] ").Count;
            C(lines >= 2, "lines for [" + tag + "] (" + lines + ")");
        }
        return n;
    }

    /// <summary>CampSite.WorkRadius, as the mod has it (CampSite isn't linked here).</summary>
    private const float CampSite_WorkRadius = 26f;
}
