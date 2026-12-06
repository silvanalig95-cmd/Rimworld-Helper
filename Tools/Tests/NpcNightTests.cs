using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The people staying on the map, NPC mind 3 (Source/ColonyCouncil/Visitors/NpcNightMath.cs, NpcNights.cs, NpcShopMath.cs,
/// NpcShop.cs; Camps/CampDoctor.cs): their nights by their means (a guest bed rented, else what they carry laid out at dusk
/// and packed at first light, a small fire and the watch's turns), their day with the same mind (the trader minding the
/// trade, guards taking turns, a hungry beast fed, something they need bought at the colony's market or from Hospitality's
/// shopping area), the camps' use of the colony's things (a game, an altar, a seat at its table, its doctor for silver);
/// and the code's seams: the hour's pass, the saved nights, the words, the jobs and the mods named.
/// </summary>
public static class NpcNightTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "NPC mind 3: " + what);
        }

        NightFacts N(Action<NightFacts> set = null)
        {
            var f = new NightFacts();
            set?.Invoke(f);
            return f;
        }
        IdleFacts F(Action<IdleFacts> set = null)
        {
            var f = new IdleFacts { group = IdleGroup.GameVisit, role = IdleRole.Plain, age = 2, hour = 14, temperature = 20f, canTalk = true, canHandle = true, canSee = true };
            set?.Invoke(f);
            return f;
        }
        ShopFacts S(Action<ShopFacts> set = null)
        {
            var f = new ShopFacts();
            set?.Invoke(f);
            return f;
        }

        // ---------------- What they sleep on (point 13) ----------------
        C(NpcNightMath.FormFor(N(f => f.rent = true)) == NightForm.GuestBed, "a guest bed rented comes first");
        C(NpcNightMath.FormFor(N(f => f.age = 0)) == NightForm.Furs && NpcNightMath.FormFor(N(f => { f.age = 0; f.couple = true; })) == NightForm.Furs, "a tribe sleeps on furs on the ground");
        C(NpcNightMath.FormFor(N(f => { f.age = 1; f.tentOn = true; })) == NightForm.Tent, "any medieval group pitches a tent (the player's answer, 6 December 2026)");
        C(NpcNightMath.FormFor(N(f => { f.age = 1; f.tentOn = false; })) != NightForm.Tent
          && NpcNightMath.FormFor(N(f => { f.age = 1; f.tentOn = true; f.child = true; })) != NightForm.Tent, "no tent without the mod, none for a child");
        C(NpcNightMath.FormFor(N(f => { f.age = 1; f.stoneOn = true; })) == NightForm.StoneBedroll
          && NpcNightMath.FormFor(N(f => { f.age = 1; f.stoneOn = true; f.couple = true; })) == NightForm.DoubleStoneBedroll, "a medieval people's stone-framed bedrolls, a double for two");
        C(NpcNightMath.FormFor(N(f => f.age = 1)) == NightForm.Bedroll, "the game's bedroll when Alpha Memes is off");
        C(NpcNightMath.FormFor(N(f => f.age = 2)) == NightForm.Bedroll && NpcNightMath.FormFor(N(f => { f.age = 2; f.couple = true; })) == NightForm.DoubleBedroll,
          "an industrial people's bedroll, a double one for two who sleep together");
        C(NpcNightMath.FormFor(N(f => { f.age = 3; f.stoneOn = true; f.tentOn = true; })) == NightForm.Bedroll, "a spacer's bedroll, never the medieval forms");
        C(NpcNightMath.FormFor(N(f => { f.age = 2; f.couple = true; f.child = true; })) == NightForm.Bedroll, "a child sleeps alone");
        C(NpcNightMath.FormFor(null) == NightForm.None, "nothing known: nothing laid out");
        C(NpcNightMath.Fallback(NightForm.Tent) == NightForm.Bedroll && NpcNightMath.Fallback(NightForm.StoneBedroll) == NightForm.Bedroll
          && NpcNightMath.Fallback(NightForm.DoubleStoneBedroll) == NightForm.DoubleBedroll && NpcNightMath.Fallback(NightForm.Furs) == NightForm.Furs,
          "the game's own in place of a mod's that is off");
        C(NpcNightMath.Shared(NightForm.DoubleBedroll) && NpcNightMath.Shared(NightForm.DoubleStoneBedroll) && !NpcNightMath.Shared(NightForm.Tent) && !NpcNightMath.Shared(NightForm.Bedroll),
          "two share only a double");
        C(!NpcNightMath.Laid(NightForm.GuestBed) && !NpcNightMath.Laid(NightForm.None) && NpcNightMath.Laid(NightForm.Furs) && NpcNightMath.Laid(NightForm.Tent),
          "a rented bed is the colony's, never laid out or packed");
        C(NpcNightMath.DefName(NightForm.GuestBed) == null && NpcNightMath.DefName(NightForm.None) == null, "nothing spawned for a rented bed");
        C(NpcNightMath.StuffFor(NightForm.Furs, 0).SequenceEqual(NpcNightMath.FurStuff) && NpcNightMath.StuffFor(NightForm.StoneBedroll, 1).SequenceEqual(NpcNightMath.StoneStuff)
          && NpcNightMath.StuffFor(NightForm.Bedroll, 3)[0] == "Synthread" && NpcNightMath.StuffFor(NightForm.Bedroll, 2)[0] == "Cloth",
          "made of their people's stuff: furs, stone, synthread, cloth");

        // Every def and stuff named is in the player's active mods (docs/player-mods), the base game's among them.
        var active = new HashSet<string>();
        string defsGz = Path.Combine(root, "docs", "player-mods", "defs.tsv.gz");
        if (File.Exists(defsGz))
            using (var z = new GZipStream(File.OpenRead(defsGz), CompressionMode.Decompress))
            using (var r = new StreamReader(z))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    var c = line.Split('\t');
                    if (c.Length >= 4 && c[3] == "yes") active.Add(c[1]);
                }
            }
        C(active.Count > 0, "the player's mod catalogue was read");
        var named = Enum.GetValues(typeof(NightForm)).Cast<NightForm>().Select(NpcNightMath.DefName).Where(x => x != null)
            .Concat(NpcNightMath.FurStuff).Concat(NpcNightMath.StoneStuff).Concat(new[] { "Cloth", "Synthread", "Leather_Plain" }).Distinct().ToList();
        foreach (var d in named) C(active.Contains(d), $"{d}: in the player's active mods");

        // ---------------- When ----------------
        C(Enumerable.Range(19, 4).All(NpcNightMath.LayHour) && !NpcNightMath.LayHour(18) && !NpcNightMath.LayHour(23) && !NpcNightMath.LayHour(12), "laid out at dusk, seven till eleven");
        C(Enumerable.Range(6, 4).All(NpcNightMath.PackHour) && !NpcNightMath.PackHour(5) && !NpcNightMath.PackHour(10), "packed at first light, six till ten");
        C(NpcNightMath.NightHour(23) && NpcNightMath.NightHour(3) && NpcNightMath.NightHour(19) && !NpcNightMath.NightHour(6) && !NpcNightMath.NightHour(14), "the night runs dusk to first light");
        C(NpcNightMath.TicksToDawn(19, 0) == 11 * 2500 && NpcNightMath.TicksToDawn(2, 0) == 4 * 2500 && NpcNightMath.TicksToDawn(5, 2499) == 1, "the time to first light");
        C(NpcNightMath.Overnight(-1, 20, 0) && NpcNightMath.Overnight(10 * 2500, 20, 0) && !NpcNightMath.Overnight(3 * 2500, 20, 0),
          "only a group staying the night lays out a bed; one leaving in the night doesn't");
        C(NpcNightMath.ClearFrom > NpcNightMath.PackTo && NpcNightMath.PackTo <= NpcNightMath.LayFrom, "what's still out is put away by early afternoon, before the next dusk");

        // ---------------- The fire and the watch ----------------
        C(NpcNightMath.FireFor(2, 1, false) && !NpcNightMath.FireFor(1, 1, false) && !NpcNightMath.FireFor(4, 3, false) && !NpcNightMath.FireFor(4, 1, true),
          "a small fire for two grown-ups or more, not for spacers, not beside a fire of their own");
        for (int g = 1; g <= 6; g++)
        {
            int guards = g;
            C(Enumerable.Range(0, 24).All(h => Enumerable.Range(0, guards).Count(i => NpcNightMath.GuardOnDuty(i, guards, h, 3)) == (guards == 1 ? (h >= 6 && h < 22 ? 1 : 0) : (guards + 1) / 2)),
                $"{guards} guards: half of them on watch at a time (one alone by day)");
            if (guards > 1)
                C(Enumerable.Range(0, guards).All(i => Enumerable.Range(0, 24).Any(h => NpcNightMath.GuardOnDuty(i, guards, h, 3)) && Enumerable.Range(0, 24).Any(h => !NpcNightMath.GuardOnDuty(i, guards, h, 3))),
                    $"{guards} guards: each takes a turn and each has time off");
        }
        C(!NpcNightMath.GuardOnDuty(-1, 3, 12, 0) && !NpcNightMath.GuardOnDuty(3, 3, 12, 0) && !NpcNightMath.GuardOnDuty(0, 0, 12, 0), "nobody else is a guard on duty");

        // ---------------- Rent and time ----------------
        C(NpcNightMath.Fee(-1) == NpcNightMath.FallbackFee && NpcNightMath.Fee(0) == 0 && NpcNightMath.Fee(25) == 25, "the bed's own fee, else a fair price; a free bed is free");
        foreach (NightForm f in Enum.GetValues(typeof(NightForm)))
        {
            var (lo, hi) = NpcNightMath.LayTicks(f, false);
            var (plo, phi) = NpcNightMath.PackTicks(f, false);
            C(lo >= 60 && lo < hi && hi <= 2500 && plo < phi && phi <= hi, $"{f}: laid out in a little while, packed quicker");
        }
        C(NpcNightMath.LayTicks(NightForm.Tent, false).min > NpcNightMath.LayTicks(NightForm.Bedroll, false).max
          && NpcNightMath.LayTicks(NightForm.Furs, false).max < NpcNightMath.LayTicks(NightForm.Bedroll, false).max, "a tent pitched longest, furs thrown down quickest");
        C(NpcNightMath.LineChance > 0f && NpcNightMath.LineChance <= 0.25f, "a spoken line now and then, not each time (the player's answer)");
        C(NpcNightMath.MaxBeds >= 8 && NpcNightMath.MaxNights >= 8, "room for a big caravan and a few groups");

        // ---------------- Their day (point 14) ----------------
        C(IdleHoursMath.NotFor(IdleDoing.Mind, F(f => f.role = IdleRole.Trader)) == null && IdleHoursMath.NotFor(IdleDoing.Mind, F()) != null, "only the trader minds the trade");
        C(IdleHoursMath.Weight(IdleDoing.Mind, F(f => f.role = IdleRole.Trader)) > IdleHoursMath.Weight(IdleDoing.Mind, F(f => { f.role = IdleRole.Trader; f.hour = 2; })),
          "the trader keeps to the trade by day, less in the small hours");
        C(IdleHoursMath.Weight(IdleDoing.Watch, F(f => f.onWatch = true)) >= 5f && IdleHoursMath.Weight(IdleDoing.Watch, F()) == 0f, "their turn on watch first, none off it");
        C(IdleHoursMath.NotFor(IdleDoing.Watch, F(f => { f.onWatch = true; f.child = true; })) != null, "no child on watch");
        C(IdleHoursMath.NotFor(IdleDoing.Sleep, F(f => { f.group = IdleGroup.Caravan; f.onWatch = true; })) != null, "nobody sleeps on their turn on watch");
        C(IdleHoursMath.ForWaiting(IdleDoing.Watch), "a party at the gate keeps a watch by its fire too");
        C(IdleHoursMath.Moment(IdleDoing.Watch, false, false, IdleHoursMath.WatchNight) == "nightwatch" && IdleHoursMath.Moment(IdleDoing.Watch, false, false, IdleHoursMath.WatchDay) == "guard"
          && IdleHoursMath.Moment(IdleDoing.Animal, false, false, IdleHoursMath.AnimalFeed) == "feed" && IdleHoursMath.Moment(IdleDoing.Animal, false, false, IdleHoursMath.AnimalBrush) == "animal",
          "the moments of a watch and of an animal fed or brushed");
        C(IdleHoursMath.Weight(IdleDoing.Animal, F(f => { f.animal = true; f.hungryAnimal = true; f.ownFeed = true; })) > 2f * IdleHoursMath.Weight(IdleDoing.Animal, F(f => f.animal = true)),
          "a hungry beast and feed to give it: seen to first");

        // What they need to buy.
        C(NpcShopMath.NeedOf(S(f => f.food = 0.3f)) == BuyNeed.Meal && NpcShopMath.NeedOf(S(f => { f.food = 0.3f; f.ownFood = true; })) == BuyNeed.None,
          "getting hungry with no food of their own: a meal");
        C(NpcShopMath.NeedOf(S(f => f.hungryAnimal = true)) == BuyNeed.Feed && NpcShopMath.NeedOf(S(f => { f.hungryAnimal = true; f.ownFeed = true; })) == BuyNeed.None,
          "a hungry beast and no feed: feed");
        C(NpcShopMath.NeedOf(S(f => { f.hour = 19; f.roll = 0.1f; })) == BuyNeed.Drink && NpcShopMath.NeedOf(S(f => { f.hour = 19; f.roll = 0.9f; })) == BuyNeed.None
          && NpcShopMath.NeedOf(S(f => { f.hour = 12; f.roll = 0.1f; })) == BuyNeed.None && NpcShopMath.NeedOf(S(f => { f.hour = 19; f.roll = 0.1f; f.drugsAllowed = false; })) == BuyNeed.None
          && NpcShopMath.NeedOf(S(f => { f.hour = 19; f.roll = 0.1f; f.ownDrink = true; })) == BuyNeed.None, "a drink some evenings, where their ways allow, with none of their own");
        C(NpcShopMath.NeedOf(S(f => { f.food = 0.1f; f.hungryAnimal = true; f.child = true; })) == BuyNeed.None, "a child buys nothing; the grown buy for them");
        C(NpcShopMath.NeedOf(S(f => { f.food = 0.3f; f.hungryAnimal = true; })) == BuyNeed.Meal, "their own hunger first");
        foreach (BuyNeed b in Enum.GetValues(typeof(BuyNeed)))
            C(b == BuyNeed.None ? NpcShopMath.GoodsOf(b) == TradeGoods.None : NpcShopMath.NeedFor(NpcShopMath.GoodsOf(b)) == b, $"{b}: goods and need go both ways");
        C(NpcShopMath.HowMany(BuyNeed.Meal, 0, 10) == 1 && NpcShopMath.HowMany(BuyNeed.Feed, 2, 100) == 2 * NpcShopMath.FeedPerAnimal && NpcShopMath.HowMany(BuyNeed.Feed, 3, 5) == 5
          && NpcShopMath.HowMany(BuyNeed.None, 3, 5) == 0, "one meal, a little feed for each hungry beast, no more than there is");
        C(NpcShopMath.Price(2.4f, 3) == 8 && NpcShopMath.Price(0.1f, 1) == 1 && NpcShopMath.Price(5f, 0) == 0, "paid at its worth, rounded up, a silver at least");
        C(NpcShopMath.Affordable(4, 3f, 10) == 3 && NpcShopMath.Affordable(4, 3f, 2) == 0 && NpcShopMath.Affordable(4, 0f, 1) == 4 && NpcShopMath.Affordable(0, 1f, 99) == 0,
          "as many as their purse pays for");
        C(IdleHoursMath.Weight(IdleDoing.Buy, F(f => { f.need = BuyNeed.Meal; f.shop = true; })) > 0f && IdleHoursMath.Weight(IdleDoing.Buy, F(f => f.need = BuyNeed.Meal)) == 0f
          && IdleHoursMath.Weight(IdleDoing.Buy, F(f => { f.need = BuyNeed.Meal; f.shop = true; f.hour = 2; })) == 0f, "they go to buy only when the colony has it, and not at night");
        C(IdleHoursMath.NotFor(IdleDoing.Buy, F(f => f.child = true)) != null && IdleHoursMath.NotFor(IdleDoing.Buy, F(f => f.role = IdleRole.Trader)) != null
          && IdleHoursMath.NotFor(IdleDoing.Buy, F(f => f.onWatch = true)) != null && IdleHoursMath.NotFor(IdleDoing.Buy, F(f => f.group = IdleGroup.Hospitality)) == null
          && IdleHoursMath.NotFor(IdleDoing.Buy, F(f => f.group = IdleGroup.Feast)) != null && IdleHoursMath.NotFor(IdleDoing.Buy, F()) == null,
          "not a child, the trader, one on watch or a feast's guests; Hospitality's guests too, beside its own shopping (the player's answer, 6 December 2026)");

        // ---------------- The camps and the colony's things (point 11) ----------------
        C(NpcShopMath.ColonyTableChance(false) > NpcShopMath.ColonyTableChance(true) && NpcShopMath.ColonyTableChance(true) > 0f && NpcShopMath.ColonyTableChance(false) < 0.5f,
          "now and then at the colony's table, more often with no table of their own");
        C(NpcShopMath.ColonyGameChance > 0f && NpcShopMath.ColonyGameChance < 0.5f && NpcShopMath.ColonyAltarChance > 0f && NpcShopMath.ColonyAltarChance <= 0.5f && NpcShopMath.ColonyReach >= 30f,
          "the colony's games and altar now and then, within a walk");
        C(NpcShopMath.DoctorFee(0f, 0) == 5 && NpcShopMath.DoctorFee(10f, 10) == 29 && NpcShopMath.DoctorFee(10f, 20) > NpcShopMath.DoctorFee(10f, 5) && NpcShopMath.DoctorFee(10f, 99) == NpcShopMath.DoctorFee(10f, 20),
          "the doctor's fee: the medicine's worth and the doctor's skill, five silver at least");

        // ---------------- The code's seams ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string nights = File.ReadAllText(Path.Combine(src, "Visitors", "NpcNights.cs"));
        string shop = File.ReadAllText(Path.Combine(src, "Visitors", "NpcShop.cs"));
        string idle = File.ReadAllText(Path.Combine(src, "Visitors", "IdleHours.cs"));
        string jobs = File.ReadAllText(Path.Combine(src, "Visitors", "IdleHoursJobs.cs"));
        string mind = File.ReadAllText(Path.Combine(src, "Camps", "NpcMind.cs"));
        string work = File.ReadAllText(Path.Combine(src, "Visitors", "VisitorWork.cs"));
        string trade = File.ReadAllText(Path.Combine(src, "Visitors", "VisitorTrade.cs"));
        string doctor = File.ReadAllText(Path.Combine(src, "Camps", "CampDoctor.cs"));
        string campWork = File.ReadAllText(Path.Combine(src, "Camps", "CampWork.cs"));
        string rhythm = File.ReadAllText(Path.Combine(src, "Camps", "CampRhythm.cs"));
        C(Regex.IsMatch(mind, @"Scribe_Collections\.Look\(ref nights, ""nights"", LookMode\.Deep\)") && Regex.IsMatch(mind, @"NpcNights\.Hour\(book,"),
          "the nights are saved in the people's book and kept in its hourly pass");
        C(Regex.IsMatch(nights, @"Scribe_Collections\.Look\(ref beds, ""beds"", LookMode\.Deep\)") && Regex.IsMatch(nights, @"Scribe_Collections\.Look\(ref watch, ""watch"", LookMode\.Reference\)"),
          "each night's beds and watch saved");
        C(Regex.IsMatch(nights, @"n\.seen != now\)\.ToList\(\)\) Clear\(book, n\)") && Regex.IsMatch(nights, @"Destroy\(DestroyMode\.Vanish\)"),
          "a group gone or setting off takes its night with it: nothing left behind");
        C(Regex.IsMatch(nights, @"GetNamedSilentFail\(""VFEC_Tent""\)") && Regex.IsMatch(nights, @"GetNamedSilentFail\(""AM_StoneBedroll""\)") && Regex.IsMatch(nights, @"NpcNightMath\.Fallback\(form\)"),
          "the mods' beds by name, softly, the game's own in their place");
        C(Regex.IsMatch(nights, @"""QW_Ember""") && Regex.IsMatch(nights, @"""QW_Dust""") && Regex.IsMatch(nights, @"""QW_Smoke""") && Regex.IsMatch(nights, @"QuietWondersFx\.Show\(map, name, at\)\) return;\s*if \(fire\) FleckMaker"),
          "Quiet Wonders' effects where they fit, the game's own when it is off");
        C(Regex.IsMatch(nights, @"\[HarmonyPatch\(typeof\(JobGiver_GetRest\), ""TryGiveJob""\)\]") && Regex.IsMatch(work, @"NpcNights\.JobFor\(pawn\) \?\? NpcNights\.SleepJob\(pawn\)"),
          "they lie down in their own bed at night, not on the ground");
        C(Regex.IsMatch(idle, @"NpcNights\.NightOf\(p\) != null && WhyNot\(p, out _, out _\) == null") && Regex.IsMatch(idle, @"case IdleDoing\.Sleep:[\s\S]{0,300}NpcNights\.SleepJob\(p\)"),
          "their night's jobs in their idle hours, before the next look");
        C(Regex.IsMatch(idle, @"NpcNights\.GuardOnDuty\(p, lord\) \? IdleRole\.Guard : IdleRole\.Plain") && Regex.IsMatch(idle, @"f\.onWatch = role == IdleRole\.Guard \|\| NpcNights\.OnFireWatch\(p\)"),
          "a caravan's guards take turns; off watch they do as the others do");
        C(Regex.IsMatch(shop, @"""Hospitality\.CompGuest""") && Regex.IsMatch(shop, @"""shoppingArea_int""") && Regex.IsMatch(shop, @"ModsConfig\.IsActive\(Guests\.Mod\)"),
          "Hospitality's shopping area read by name, nothing without the mod");
        C(Regex.IsMatch(shop, @"VisitorTrade\.NeedJob\(p, goods\)") && Regex.IsMatch(trade, @"if \(NeedOf\(p, out var need\)\)") && Regex.IsMatch(trade, @"NpcShop\.Had\(p, sale\.def"),
          "the colony's market sells for a need, and what was bought is had");
        C(Regex.IsMatch(shop, @"p\.inventory\.RemoveCount\(ThingDefOf\.Silver, price\)[\s\S]{0,300}GenPlace\.TryPlaceThing\(coin, cell, map"),
          "paid for: the silver set down where it lay, for the colony");
        C(Regex.IsMatch(jobs, @"if \(d == IdleDoing\.Buy\) yield return Toils_General\.Do\(\(\) => NpcShop\.Bought\(pawn, job\)\)") && Regex.IsMatch(jobs, @"Form == IdleHoursMath\.AnimalFeed\) yield return Toils_General\.Do\(Fed\)"),
          "a stint to buy ends in the purchase, one to feed in the beast fed");
        C(Regex.IsMatch(campWork, @"CampDoctor\.AskJob\(camp, pawn\)") && Regex.IsMatch(campWork, @"NpcShop\.CampMealJob\(camp, pawn\)") && Regex.IsMatch(campWork, @"IdleHours\.ColonySeat\(pawn,")
          && Regex.IsMatch(campWork, @"def == CampDefOf\.Council_CampEat \|\| def == CampDefOf\.Council_CampEatColony\) EatMeal"),
          "a camp asks for the colony's doctor, buys a meal, eats at the colony's table");
        C(Regex.IsMatch(rhythm, @"IdleHours\.WantJob\(p, IdleDoing\.Game, null, NpcShopMath\.ColonyReach\)") && Regex.IsMatch(rhythm, @"IdleHours\.WantJob\(p, IdleDoing\.Pray, null, NpcShopMath\.ColonyReach\)"),
          "a camp's people at the colony's games and its altar of their faith");
        C(Regex.IsMatch(doctor, @"\[HarmonyPatch\(typeof\(TendUtility\), nameof\(TendUtility\.DoTend\)\)\]") && Regex.IsMatch(doctor, @"doctor\.Faction != Faction\.OfPlayer \|\| !CampDoctor\.Asked\(patient\)")
          && Regex.IsMatch(doctor, @"class WorkGiver_TendCamper : WorkGiver_Scanner"), "the colony's doctor tends the camp's hurt who asked, paid for each tend");

        // ---------------- The defs and the words ----------------
        var nightDefs = XDocument.Load(Path.Combine(root, "Defs", "Misc", "Rimfolk_NpcNights.xml")).Root!;
        C(nightDefs.Elements("JobDef").Any(j => (string)j.Element("defName") == "Rimfolk_NightLay" && (string)j.Element("driverClass") == "ColonyCouncil.JobDriver_NightLay")
          && nightDefs.Elements("JobDef").Any(j => (string)j.Element("defName") == "Rimfolk_NightPack" && (string)j.Element("driverClass") == "ColonyCouncil.JobDriver_NightPack"),
          "the jobs to lay out and pack up");
        C(nightDefs.Elements("WorkGiverDef").Any(w => (string)w.Element("giverClass") == "ColonyCouncil.WorkGiver_TendCamper" && (string)w.Element("workType") == "Doctor"),
          "tending a camp's hurt is Doctor work");
        var campDefs = XDocument.Load(Path.Combine(root, "Defs", "CampDefs", "Council_Camp_Misc.xml")).Root!;
        C(campDefs.Elements("JobDef").Any(j => (string)j.Element("defName") == "Council_CampEatColony"), "the meal at the colony's table has its job");

        var keyed = new Dictionary<string, string>();
        foreach (var file in new[] { "Rimfolk_NpcNights.xml", "Rimfolk_VisitorIdle.xml" })
        {
            var path = Path.Combine(root, "Languages", "English", "Keyed", file);
            if (!File.Exists(path)) continue;
            foreach (var e in XDocument.Load(path).Root!.Elements()) keyed[e.Name.LocalName] = e.Value;
        }
        var used = new HashSet<string>();
        foreach (var text in new[] { nights, shop, doctor, jobs })
            foreach (Match m in Regex.Matches(text, "\"((CC_NpcNight|CC_NpcShop|CC_CampDoctor|CC_Idle_Report)_\\w+)\"(?!\\s*\\+)"))
                used.Add(m.Groups[1].Value);
        foreach (var need in new[] { "Meal", "Drink", "Feed" }) used.Add("CC_NpcShop_Why_" + need);
        foreach (var k in used.OrderBy(x => x)) C(keyed.ContainsKey(k), $"{k}: has its words");
        foreach (var kv in keyed.Where(kv => kv.Key.StartsWith("CC_NpcNight") || kv.Key.StartsWith("CC_NpcShop") || kv.Key.StartsWith("CC_CampDoctor")))
            C(!kv.Value.Contains("!") && !kv.Value.Contains("—"), $"{kv.Key}: plain words, no exclamation or long dash");

        // A line or two for each moment of theirs, one plain sentence each.
        string poolFile = Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Pool_VisitorIdle.xml");
        var lines = File.Exists(poolFile) ? XDocument.Load(poolFile).Descendants("li").Select(li => li.Value).ToList() : new List<string>();
        int Said(string moment) => lines.Count(l => Regex.IsMatch(l, @"^\[" + moment + @"(,|\])"));
        var moments = new HashSet<string> { "trade", "guard", "nightwatch", "buy", "feed" };
        foreach (Match m in Regex.Matches(nights + shop, @"Say\(p, ""(\w+)""\)")) moments.Add(m.Groups[1].Value);
        foreach (Match m in Regex.Matches(nights, @"""(laytent|layfurs|laybed)""")) moments.Add(m.Groups[1].Value);
        foreach (var m in moments.OrderBy(x => x)) C(Said(m) >= 2, $"[{m}]: two lines or more to say");
        return n;
    }
}
