using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The colony's hired work and its first kind, the bounty on enemies on the land (Source/ColonyCouncil/Services/;
/// docs/bounties.md): the frame's balance knobs and rules (the price by the danger and the fighters' wages, who answers and
/// how likely, what they ask, the time things take, goods as pay), the bounty's own (the enemy's kind and who comes for it,
/// the spoils, how a hunt ends and what is paid, the enemies that stay and the offer unasked), and the wiring: the defs,
/// the duty, the keys, the hooks into the war band, the signal fire and the promised goods, the clock and the save.
/// </summary>
public static class BountyTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "bounties: " + what);
        }
        const int Day = ServiceMath.DayTicks, Hour = ServiceMath.HourTicks;

        // ================= The price =================

        // The player's three wasps (25 points each): three hunters, a day's road, the danger and their wages.
        C(BountyMath.Fighters(75f) == 3 && BountyMath.Fighters(2000f) == 7 && BountyMath.Fighters(float.NaN) == 3, "three hunters at least, seven at most");
        C(BountyMath.Price(75f, BountyMath.UsualTiles) == 200, $"three wasps cost about 200 silver ({BountyMath.Price(75f, BountyMath.UsualTiles)})");
        C(BountyMath.Price(0f, 0f) >= ServiceMath.MinPrice && BountyMath.Price(100000f, 200f) == ServiceMath.MaxPrice && BountyMath.Price(float.NaN, float.NaN) >= ServiceMath.MinPrice,
            "never below the least price nor above the most");
        C(BountyMath.Price(600f, 8f) > BountyMath.Price(150f, 8f) && BountyMath.Price(300f, 30f) > BountyMath.Price(300f, 4f), "more dangerous enemies and a longer road cost more");
        C(ServiceMath.Price(500f, 4, 8f) % 10 == 0 && ServiceMath.Generous(200) == 300 && ServiceMath.Generous(160) == 240, "rounded to tens; half again as much");
        C(ServiceMath.Wages(3, 8f) == 150f && ServiceMath.Wages(0, 8f) == 0f, "a fee and a day's wage each for the road there and back");
        C(BountyMath.BandThreat(75f) == 300f && BountyMath.BandThreat(1000f) == 2200f && BountyMath.BandThreat(5000f) == 3000f, "the band comes strong enough, within reason");

        // ================= Who answers =================

        C(ServiceMath.BaseChance(TakerWhy.Ally, 0) > ServiceMath.BaseChance(TakerWhy.Mercenaries, 0) && ServiceMath.BaseChance(TakerWhy.Mercenaries, 0) > ServiceMath.BaseChance(TakerWhy.Calling, 0)
          && ServiceMath.BaseChance(TakerWhy.Calling, 0) > ServiceMath.BaseChance(TakerWhy.OldFoe, 0) && ServiceMath.BaseChance(TakerWhy.OldFoe, 0) > ServiceMath.BaseChance(TakerWhy.Peace, 100),
            "an ally first, then mercenaries, a calling that fits, an old foe, a mere neighbour");
        C(ServiceMath.BaseChance(TakerWhy.None, 100) == 0f && ServiceMath.BaseChance(TakerWhy.Peace, 100) > ServiceMath.BaseChance(TakerWhy.Peace, 0)
          && Math.Abs(ServiceMath.BaseChance(TakerWhy.Peace, -50) - ServiceMath.PeaceLeast) < 1e-5f, "a neighbour by its goodwill");
        float near = ServiceMath.AnswerChance(TakerWhy.Calling, 50, false, 4f, false, 2, 3);
        C(near > ServiceMath.AnswerChance(TakerWhy.Calling, 50, false, 30f, false, 2, 3) && near > ServiceMath.AnswerChance(TakerWhy.Calling, 50, false, 4f, true, 2, 3)
          && near > ServiceMath.AnswerChance(TakerWhy.Calling, 50, false, 4f, false, 0, 3) && near > ServiceMath.AnswerChance(TakerWhy.Calling, 50, false, 4f, false, 2, 1)
          && near < ServiceMath.AnswerChance(TakerWhy.Calling, 50, true, 4f, false, 2, 3), "fewer from far off, in winter, from a struggling town or a small people; more for a generous price");
        bool neverSure = true;
        foreach (TakerWhy why in Enum.GetValues(typeof(TakerWhy)))
        foreach (float tiles in new[] { 0f, 6f, 20f, 60f, float.NaN })
        foreach (int fortune in new[] { -1, 0, 4, 9 })
        {
            float c = ServiceMath.AnswerChance(why, 100, true, tiles, false, fortune, 9);
            if (c > ServiceMath.MostChance || c >= 1f || c < 0f || float.IsNaN(c)) neverSure = false;
        }
        C(neverSure, "an answer is never sure");
        C(ServiceMath.DistanceFactor(0f) == 1f && ServiceMath.DistanceFactor(ServiceMath.FarTiles + 10f) == ServiceMath.FarLeast && ServiceMath.DistanceFactor(20f) < 1f
          && ServiceMath.FortuneFactor(-1) == 1f && ServiceMath.FortuneFactor(2) == 1f && ServiceMath.FortuneFactor(0) < 1f, "the road and a town's fortune");
        C(ServiceMath.Likely(0.7f) == "likely" && ServiceMath.Likely(0.3f) == "may" && ServiceMath.Likely(0.1f) == "unlikely", "the chance in words, never a number");

        // 0.419.4, the player: "I haven't had any of them come ... don't make it so challenging that there's almost no offers available".
        C(ServiceMath.AnswerChance(TakerWhy.Peace, 0, false, 20f, false, 2, 2) >= 0.25f, $"a plain neighbour at peace a day or two away may answer ({ServiceMath.AnswerChance(TakerWhy.Peace, 0, false, 20f, false, 2, 2):0.00})");
        C(ServiceMath.AnswerChance(TakerWhy.Ally, 50, false, 20f, false, 2, 2) >= 0.75f, "an ally near enough is likely to answer");
        C(BountyMath.Why(true, false, false, -20, false, false, false, false) == TakerWhy.Peace && BountyMath.Why(true, false, false, BountyMath.LeastGoodwill - 1, false, false, false, false) == TakerWhy.None,
            "a people a little cool toward the colony still takes paid work; a cold one doesn't");
        C(ServiceMath.LikeliestAnyway(false, 2, false, 0.5f) && !ServiceMath.LikeliestAnyway(true, 2, false, 0.1f) && !ServiceMath.LikeliestAnyway(false, 0, false, 0.1f)
          && !ServiceMath.LikeliestAnyway(false, 2, true, 0.1f) && !ServiceMath.LikeliestAnyway(false, 2, false, 0.95f),
            "when nobody reached answered, the likeliest most often does all the same (not for a messenger's further word, not with nobody reached)");
        C(ServiceMath.FireTiles >= 35f, "a signal fire is seen a little further off");

        // What they ask.
        C(ServiceMath.Asking(200, TakerWhy.Ally, 0.5f, 0f, false) < ServiceMath.Asking(200, TakerWhy.Peace, 0.5f, 0f, false), "an ally asks less than a mere neighbour");
        C(ServiceMath.Asking(200, TakerWhy.Mercenaries, 0.5f, 0f, true) == 300 && ServiceMath.Asking(200, TakerWhy.Mercenaries, 0.5f, 50f, false) == 250,
            "a dear offer asks half again as much; a longer road adds the wages");
        C(ServiceMath.Dear(0.1f) && !ServiceMath.Dear(0.9f) && !ServiceMath.Dear(float.NaN), "now and then a dear offer");

        // Why they would take it.
        C(BountyMath.Why(false, false, false, 50, true, true, true, true) == TakerWhy.None, "nobody who can't send fighters");
        C(BountyMath.Why(true, true, false, 50, false, true, false, false) == TakerWhy.None && BountyMath.Why(true, false, true, 50, true, false, true, false) == TakerWhy.None,
            "nobody at war with the colony or a friend of the enemy's people");
        C(BountyMath.Why(true, false, false, 50, true, false, true, true) == TakerWhy.Ally && BountyMath.Why(true, false, false, -40, false, true, false, false) == TakerWhy.Mercenaries
          && BountyMath.Why(true, false, false, -30, false, false, true, true) == TakerWhy.None && BountyMath.Why(true, false, false, 10, false, false, true, true) == TakerWhy.Calling
          && BountyMath.Why(true, false, false, 10, false, false, false, true) == TakerWhy.OldFoe && BountyMath.Why(true, false, false, 10, false, false, false, false) == TakerWhy.Peace,
            "the strongest reason first; mercenaries work for anyone at peace, others only with goodwill");

        // ================= The enemy =================

        C(BountyMath.KindOf(false, false, false, true) == EnemyKind.Machines && BountyMath.KindOf(false, true, false, false) == EnemyKind.Machines
          && BountyMath.KindOf(true, false, false, false) == EnemyKind.People && BountyMath.KindOf(false, false, true, false) == EnemyKind.Beasts
          && BountyMath.KindOf(false, false, false, false) == EnemyKind.Other, "machines, people, beasts");
        C(BountyMath.CallingFor(EnemyKind.Machines) == PeoplesMath.Salvagers && BountyMath.CallingFor(EnemyKind.Beasts) == PeoplesMath.Hunters && BountyMath.CallingFor(EnemyKind.People) == null,
            "salvagers for machines, hunters for beasts");
        C(BountyMath.DangerousBeast(true, 70f, false) && !BountyMath.DangerousBeast(true, 30f, false) && !BountyMath.DangerousBeast(false, 200f, false) && BountyMath.DangerousBeast(false, 10f, true),
            "a predator big enough, or one hostile now");
        C(BountyMath.SpoilsFit(EnemyKind.Machines, TakerWhy.Calling, true) && BountyMath.SpoilsFit(EnemyKind.Beasts, TakerWhy.Calling, true) && BountyMath.SpoilsFit(EnemyKind.People, TakerWhy.OldFoe, true)
          && !BountyMath.SpoilsFit(EnemyKind.Machines, TakerWhy.Calling, false) && !BountyMath.SpoilsFit(EnemyKind.Machines, TakerWhy.Mercenaries, true) && !BountyMath.SpoilsFit(EnemyKind.People, TakerWhy.Peace, true),
            "the parts, the hide and meat, an old foe's gear; nothing when nothing remains");
        C(BountyMath.GoodsFit(TakerWhy.Calling) && !BountyMath.GoodsFit(TakerWhy.Mercenaries) && !BountyMath.GoodsFit(TakerWhy.None), "goods instead of silver, but mercenaries are paid in silver");
        C(BountyMath.GroupKey("Faction_12", "Drone_Wasp") == "p:Faction_12" && BountyMath.GroupKey(null, "Bear_Grizzly") == "r:Bear_Grizzly", "groups by their people, else by their kind of beast");

        // ================= How a hunt ends =================

        C(BountyMath.Owed(BountyEnd.Done, 2, 200, ServicePay.Silver) == 200 && BountyMath.Owed(BountyEnd.GaveUp, 0, 200, ServicePay.Silver) == 0
          && BountyMath.Owed(BountyEnd.GaveUp, 2, 200, ServicePay.Silver) == 60 && BountyMath.Owed(BountyEnd.Fled, 9, 200, ServicePay.Silver) == 100,
            "paid in full when done; a part for those who fell, half at most");
        C(BountyMath.Owed(BountyEnd.NoWay, 3, 200, ServicePay.Silver) == 0 && BountyMath.Owed(BountyEnd.Gone, 0, 200, ServicePay.Silver) == 0 && BountyMath.Owed(BountyEnd.Betrayed, 1, 200, ServicePay.Silver) == 0,
            "nothing for no way, nobody to hunt, or a contract the colony broke");
        C(BountyMath.Owed(BountyEnd.Done, 0, 1, ServicePay.Spoils) == 1 && BountyMath.Owed(BountyEnd.GaveUp, 3, 1, ServicePay.Spoils) == 0 && BountyMath.Owed(BountyEnd.GaveUp, 1, 45, ServicePay.Goods) == 7,
            "the spoils only when done; goods rounded up");
        C(BountyMath.Goodwill(BountyEnd.Done, true) > 0 && BountyMath.Goodwill(BountyEnd.Done, false) < 0 && BountyMath.Goodwill(BountyEnd.Betrayed, true) < BountyMath.Goodwill(BountyEnd.Done, false)
          && BountyMath.Goodwill(BountyEnd.NoWay, true) == 0, "their people remember being paid, paid short or turned on");
        C(BountyMath.GiveUpDays >= 2f && BountyMath.GiveUpDays <= 5f && BountyMath.NoWayHours >= 4 && BountyMath.NoWayHours <= 24, "days at it before they give up, hours looking for a way");

        // ================= Enemies that stay =================

        C(BountyMath.Stayed(0, -1, 5000) == 0 && BountyMath.Stayed(10, 0, Hour) == 10 + Hour && BountyMath.Stayed(10, 0, Day * 5) == 10 + Hour * 2 && BountyMath.Stayed(10, 500, 400) == 10,
            "counted only while they stay; a gap counts an hour or two at most");
        C(!BountyMath.MayOffer(9 * Day, -1, -1, 100 * Day) && BountyMath.MayOffer(10 * Day, -1, -1, 100 * Day), "ten days on the land before anyone comes");
        C(!BountyMath.MayOffer(20 * Day, 80 * Day, -1, 100 * Day) && BountyMath.MayOffer(20 * Day, 60 * Day, -1, 100 * Day) && !BountyMath.MayOffer(20 * Day, -1, 95 * Day, 100 * Day),
            "not again for the same group within a month, nor soon at the colony");
        C(BountyMath.OfferRoll(0.01f) && !BountyMath.OfferRoll(0.5f) && !BountyMath.OfferRoll(float.NaN) && BountyMath.OfferDaily <= 0.15f, "once a day, a small chance: rare, as the game's own events");
        // The expected wait after ten days: about 1 / OfferDaily days, so a month or so of a group staying brings one in most games.
        C(1f / BountyMath.OfferDaily >= 7f && 1f / BountyMath.OfferDaily <= 20f, "an offer comes in a week or two after the ten days");

        // ================= Time and goods =================

        C(ServiceMath.AnswerHours(10f, true) < ServiceMath.AnswerHours(10f, false) && ServiceMath.AnswerHours(100f, false) == 18f && ServiceMath.AnswerHours(0f, true) == 1f,
            "an answer by comms comes sooner than one to a fire");
        C(ServiceMath.ArriveHours(0f) == 4f && ServiceMath.ArriveHours(200f) == 36f && ServiceMath.ArriveHours(float.NaN) == 10f, "their band walks in some hours to a day or two later");
        C(!ServiceMath.Closes(-1, 10 * Day) && !ServiceMath.Closes(0, 2 * Day) && ServiceMath.Closes(0, 3 * Day), "a request closes some days after its word went out");
        C(ServiceMath.GoodsCount(200, 3.2f) == 63 && ServiceMath.GoodsCount(0, 5f) == 0 && ServiceMath.GoodsCount(10, 0f) == 0, "goods worth the price, rounded up");
        C(ServiceMath.GoodsFit(200, 3.2f, 100) && !ServiceMath.GoodsFit(200, 3.2f, 50) && !ServiceMath.GoodsFit(2000, 0.5f, 99999), "goods the stores hold, a fair load");
        C(ServiceMath.Part(200, 0.3f, true) == 60 && ServiceMath.Part(45, 0.15f, false) == 7 && ServiceMath.Part(200, 1.5f, true) == 200 && ServiceMath.Part(200, 0f, true) == 0, "a part of a price");
        C(ServiceMath.MaxOpen == 1, "one bounty at a time for now");

        // ================= The knobs in one place =================

        string svc = Path.Combine(root, "Source", "ColonyCouncil", "Services");
        string math = File.ReadAllText(Path.Combine(svc, "ServiceMath.cs"));
        string bmath = File.ReadAllText(Path.Combine(svc, "BountyMath.cs"));
        C(math.Contains("Balance: the knobs") && bmath.Contains("ServiceMath.Price(") && !Regex.IsMatch(bmath, @"const float (DangerPerPoint|FeeEach|DayWage)"), "the price and the answers' knobs live in the frame's math");

        // ================= The wiring =================

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string all = string.Join("\n", Directory.GetFiles(svc, "*.cs").Select(File.ReadAllText));
        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Services.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = Regex.Matches(all, "\"(CC_Svc_[A-Za-z_]+)\"").Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).Distinct().ToList();
        C(used.Count > 60, $"the words read ({used.Count})");
        foreach (var k in used) C(keyed.ContainsKey(k), "a word for " + k);
        foreach (BountyEnd e in Enum.GetValues(typeof(BountyEnd))) C(keyed.ContainsKey("CC_Svc_Bounty_End_" + e), "how a hunt ends, said: " + e);
        C(keyed.ContainsKey("CC_Svc_Bounty_End_GaveUpNothing") && keyed.ContainsKey("CC_Svc_Bounty_End_FledNothing") && keyed.ContainsKey("CC_Svc_Bounty_EndLabel_Done") && keyed.ContainsKey("CC_Svc_Bounty_EndLabel_Not"),
            "a hunt that ends with nothing owed says so");
        foreach (TakerWhy w in Enum.GetValues(typeof(TakerWhy))) C(keyed.ContainsKey("CC_Svc_Reason_" + w), "why they would, said: " + w);
        foreach (var l in new[] { "likely", "may", "unlikely" }) C(keyed.ContainsKey("CC_Svc_Likely_" + l), "the chance in words: " + l);
        C(keyed.ContainsKey("CC_Clock_Pass_RareServices") && keyed.ContainsKey("CC_Clock_Pass_EnemyStays"), "the clock names its passes");
        foreach (var kv in keyed)
        {
            C(!kv.Value.Contains("—") && !kv.Value.Contains("!"), "no dashes or exclamations: " + kv.Key);
            C(!Regex.IsMatch(kv.Value, @"\b\d+ (hours?|days?) (left|remaining)\b"), "no countdown: " + kv.Key);
        }

        // The offer brought unasked.
        var events = XDocument.Load(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Events_BountyOffer.xml")).Root!;
        var ev = events.Elements("IncidentDef").FirstOrDefault(e => (string?)e.Element("defName") == "Rimfolk_Evt_BountyOffer");
        C(ev != null && (string?)ev.Element("workerClass") == "ColonyCouncil.HappeningWorker_BountyOffer" && (string?)ev.Element("baseChance") == "0", "the offer comes only from the stay, never from the storyteller");
        var ext = ev?.Element("modExtensions")?.Element("li");
        var options = ext?.Element("options")?.Elements("li").ToList() ?? new List<XElement>();
        C(options.Count == 3 && (string?)ext?.Element("defaultOption") == "2", "pay, the spoils, or send them away; sent away by default");
        C(options.All(o => o.Element("effects")?.Elements("li").Any(e => (string?)e.Attribute("Class") == "ColonyCouncil.DilemmaEffect_BountyOffer") == true), "every answer is the offer's own");
        C(options.Count == 3 && options[0].ToString().Contains("<pay>Silver</pay>") && options[1].ToString().Contains("<pay>Spoils</pay>") && options[2].ToString().Contains("<refuse>true</refuse>"),
            "never free: silver or the spoils");
        var texts = ext?.Element("texts")?.Elements("li").Select(e => e.Value).ToList() ?? new List<string>();
        foreach (var tag in new[] { "machines", "beasts", "people", "other", "hire" }) C(texts.Any(t => t.StartsWith("[" + tag) || t.Contains("," + tag + "]") || t.Contains("," + tag + ",")), "an opening for " + tag);
        C(texts.Any(t => !Regex.IsMatch(t, @"^\[[^\]]*(tribal|medieval|industrial|spacer|lowtech)")), "openings for every age");
        var lines = ext?.Element("lines")?.Elements("li").Select(e => e.Value).ToList() ?? new List<string>();
        foreach (var tag in new[] { "taken", "sentaway", "arrive", "done", "gaveup", "noway" }) C(lines.Any(l => l.StartsWith("[" + tag + "]")), "a line said: " + tag);
        foreach (var l in lines)
        {
            string said = l.Substring(l.IndexOf(']') + 1).Trim();
            C(Regex.Matches(said, @"[.?]").Count == 1 && (said.EndsWith(".") || said.EndsWith("?")), "one sentence: " + said);
        }
        foreach (var tag in new[] { "\"arrive\"", "\"done\"", "\"gaveup\"", "\"noway\"", "\"taken\"", "\"sentaway\"" }) C(all.Contains(tag), "the code says " + tag);

        // The call, the duty, the hooks.
        string jobs = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Rimfolk_Services.xml"));
        C(jobs.Contains("<defName>Rimfolk_ServiceCall</defName>") && jobs.Contains("ColonyCouncil.JobDriver_ServiceCall"), "the call over the comms console is a job");
        string duty = File.ReadAllText(Path.Combine(root, "Defs", "Misc", "Rimfolk_WarBand.xml"));
        int bt = duty.IndexOf("JobGiver_BountyTargets", StringComparison.Ordinal), fight = duty.IndexOf("JobGiver_AIFightEnemies", StringComparison.Ordinal),
            with = duty.IndexOf("JobGiver_WarBandWithColony", StringComparison.Ordinal);
        C(bt > fight && fight > 0 && bt < with, "a bounty's hunters fight what is near, then go for its enemies before following the colony's drafted");
        string warCamp = File.ReadAllText(Path.Combine(src, "Camps", "WarCamp.cs"));
        C(warCamp.Contains("Bounties.BandHour(b, tracker)") && warCamp.Contains("\"contract\"") && warCamp.Contains("MakeFightersFor"), "the war band hands a bounty's hunt to it and keeps its contract");
        C(File.ReadAllText(Path.Combine(src, "Diplomacy", "PactCalls.cs")).Contains("Services.FireLit(map, by, fire)"), "a signal fire sends a bounty's word too");
        C(File.ReadAllText(Path.Combine(src, "PlayOut", "PlayCarry.cs")).Contains("Services.Held(map)"), "the silver held for a bounty counts as promised");
        C(File.ReadAllText(Path.Combine(src, "UI", "DefensePanel.cs")).Contains("BountyPanels.DefenseSection"), "the Defenses page lists the enemies on the land");
        C(Regex.Matches(File.ReadAllText(Path.Combine(svc, "BountyPanels.cs")), @"\[HarmonyPatch\(typeof\((Pawn|ThingWithComps)\), nameof\(\w+\.GetGizmos\)\)\]").Count == 2, "the button on an enemy pawn and on a mech cluster's building");
        C(FramedWindowsMath.TryKey("Bounty", out _) && FramedWindowsMath.TryKey("BountyOffers", out _), "the windows have their frames");
        C(!all.Contains("drafter.Drafted = true") && !Regex.IsMatch(all, @"SetFaction\(Faction\.OfPlayer"), "the hunters are never the colony's to command, nor join it");
        C(all.Contains("VisualTouches.BandArrives"), "their band raises Quiet Wonders' dust as it walks in, the game's where it is off");

        // The clock and the save.
        C(Sched.RareOffsets.Contains(Sched.RareServices) && Sched.RareServices < Sched.RareTicks, "the hired work's pass on a tick of its own");
        C(PassTable.All.Any(p => p.pass == Pass.RareServices && p.period == Sched.RareTicks) && PassTable.All.Any(p => p.pass == Pass.EnemyStays && p.period == Sched.HourTicks && p.offset == Sched.RareServices),
            "the stay counted once an hour inside it");
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var field in new[] { "requests", "contracts", "stays", "offers", "targets" }) C(estimate.Contains("Services/ServiceBook.cs:" + field), "the save's model of " + field);
        C(warCamp.Contains("Scribe_Values.Look(ref contract, \"contract\", -1)"), "an older save's war band loads with no contract");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root!;
    }
}
